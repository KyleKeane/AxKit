using System.Net;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// The certificate axChat makes for the llama.cpp server it starts (SPEC.md CH-10.1; batch C5, the maintainer's
/// answer of 2026-12-01: https to every server, this computer included): self-signed, for 127.0.0.1 and ::1, an ECDSA
/// P-256 key, valid for a year (<see cref="Make"/>); kept with its private key in one file encrypted for the Windows
/// account and <see cref="Purpose"/> (DPAPI through <see cref="UserSecret"/>), made again when it is unreadable or has
/// less than <see cref="RenewBefore"/> left (<see cref="LoadOrMake"/>). At each start its key and certificate are
/// written as PEM files into a folder of their own that only the account may open (<see cref="ServerKeyFiles"/>),
/// handed to the server with <c>--ssl-key-file</c> and <c>--ssl-cert-file</c>, and removed as soon as the server
/// answered and at every other end of the start. axChat trusts this certificate alone for its server, by its
/// fingerprint (<see cref="ServerTrust"/>); nothing is asked.
/// </summary>
public static class ServerCertificate
{
    /// <summary>The purpose the kept certificate is protected for (DPAPI's extra entropy).</summary>
    public const string Purpose = "axChat server certificate";

    /// <summary>How long a certificate made is valid.</summary>
    public static readonly TimeSpan Life = TimeSpan.FromDays(365);

    /// <summary>A kept certificate with less than this left is made again, so that a start never meets one that ends while the server runs.</summary>
    public static readonly TimeSpan RenewBefore = TimeSpan.FromDays(30);

    /// <summary>The certificate's subject.</summary>
    public const string Subject = "CN=axChat server on this computer";

    /// <summary>What F7, Safety, says of the certificate's key: where it is kept and how long its files live.</summary>
    public const string SafetyWords = "axChat speaks https to the server with a certificate of its own, kept encrypted for your account; its key files are written for each start alone, in a folder only your account may open, and removed as soon as the server answered";

    /// <summary>The words of a start refused because the certificate could not be read, made or kept.</summary>
    public const string NotKeptWords = "axChat's certificate for its server could not be made or kept, so the server was not started";

    /// <summary>A new certificate with its private key: self-signed, for 127.0.0.1 and ::1, for a server's use alone, valid from five minutes before <paramref name="now"/> for <see cref="Life"/>.</summary>
    public static X509Certificate2 Make(DateTimeOffset now)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(Subject, key, HashAlgorithmName.SHA256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        names.AddIpAddress(IPAddress.IPv6Loopback);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        // The server's use alone (1.3.6.1.5.5.7.3.1).
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        return request.CreateSelfSigned(now.AddMinutes(-5), now + Life);
    }

    /// <summary>The certificate and its private key as PEM text, the certificate first.</summary>
    public static (string Certificate, string Key) Pem(X509Certificate2 certificate)
    {
        using var key = certificate.GetECDsaPrivateKey() ?? throw new InvalidOperationException("The certificate has no private key");
        return (certificate.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem());
    }

    /// <summary>The certificate read back from <see cref="Pem"/>'s two texts joined by a line break (a PEM block ends at one); null when they are not one.</summary>
    public static X509Certificate2? FromText(string text)
    {
        // The first PEM block is the certificate, the rest the key, as Pem wrote them.
        if (!PemEncoding.TryFind(text, out var first))
        {
            return null;
        }

        try
        {
            return X509Certificate2.CreateFromPem(text.AsSpan()[first.Location], text.AsSpan(first.Location.End.Value));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    /// <summary>Whether a kept certificate still serves at <paramref name="now"/>: begun, with at least <see cref="RenewBefore"/> left, and axChat's own kind.</summary>
    public static bool StillGood(X509Certificate2 certificate, DateTimeOffset now) =>
        certificate.NotBefore.ToUniversalTime() <= now.UtcDateTime
        && certificate.NotAfter.ToUniversalTime() - now.UtcDateTime >= RenewBefore
        && certificate.Subject == Subject
        && certificate.HasPrivateKey;

    /// <summary>
    /// The certificate kept in <paramref name="file"/>, or a new one made and kept there when there is none, it cannot
    /// be read for this account, or it is no longer <see cref="StillGood"/>; null when a new one could not be kept.
    /// </summary>
    public static X509Certificate2? LoadOrMake(string file, DateTimeOffset now)
    {
        try
        {
            if (File.Exists(file) && UserSecret.Unprotect(File.ReadAllText(file), Purpose) is { } text && FromText(text) is { } kept)
            {
                if (StillGood(kept, now))
                {
                    return kept;
                }

                kept.Dispose();
            }

            var made = Make(now);
            var (certificate, key) = Pem(made);
            // Data written, the server's certificate: the folder of axKit's local files, made if it is not there yet.
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            // Data written, the server's certificate: made for the server axChat starts, with its key, encrypted for this Windows account (C5).
            SafeFile.WriteAllText(file, UserSecret.Protect(certificate + "\n" + key, Purpose));
            return made;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or InvalidOperationException)
        {
            return null;
        }
    }
}

/// <summary>
/// The key files of one start of axChat's server (CH-10.1, batch C5): the certificate's private key and the
/// certificate as PEM, in a folder made for this start alone under <c>AppPaths.ChatServerStartFolder</c>, its access
/// list only this Windows account (inheritance cut off), removed whole by <see cref="Dispose"/>: as soon as the server
/// answered its health, and at every other end of the start (a refusal, a server that ended or did not answer, a
/// window closed meanwhile, an exception). The folder's name is set before anything is written, so that a failure
/// half way still removes what was written (the lesson of batch C2's key file: assign before any return).
/// </summary>
public sealed class ServerKeyFiles : IDisposable
{
    private ServerKeyFiles(string folder)
    {
        Folder = folder;
        KeyFile = Path.Combine(folder, "server-key.pem");
        CertificateFile = Path.Combine(folder, "server-certificate.pem");
    }

    public string Folder { get; }

    public string KeyFile { get; }

    public string CertificateFile { get; }

    /// <summary>Whether the folder is gone (removed, or never made).</summary>
    public bool Gone => !Directory.Exists(Folder);

    /// <summary>The certificate's two files written into a new folder under <paramref name="parent"/> that only this Windows account may open; on a failure what was written is removed and the exception goes on.</summary>
    public static ServerKeyFiles Write(X509Certificate2 certificate, string parent)
    {
        // Named by this process's id first, so that another window's sweep passes it over while this one runs (L5).
        var name = $"{Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture)}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant()}";
        var files = new ServerKeyFiles(Path.Combine(parent, name));
        try
        {
            var (certificateText, keyText) = ServerCertificate.Pem(certificate);
            // Data written, the server's key files: the folder that holds each start's own, made if it is not there yet.
            Directory.CreateDirectory(parent);
            var me = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("Windows did not name this account");
            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(me, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            // Data written, the server's key files: a folder of this start alone, only this Windows account let in (C5).
            new DirectoryInfo(files.Folder).Create(security);
            // Data written, the server's key files: the certificate's private key, for the server's start alone (C5).
            File.WriteAllText(files.KeyFile, keyText);
            // Data written, the server's key files: the certificate, for the server's start alone (C5).
            File.WriteAllText(files.CertificateFile, certificateText);
            return files;
        }
        catch
        {
            files.Dispose();
            throw;
        }
    }

    /// <summary>The folder and its files removed; again, nothing.</summary>
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Folder))
            {
                // Data written, the server's key files: removed as soon as the server answered, and at every other end of its start (C5).
                Directory.Delete(Folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left for the next start's sweep (ServerKeyFiles.Sweep).
        }
    }

    /// <summary>How old a start's folder is before any sweep removes it, whoever made it: far longer than a start waits for its server's answer (two minutes).</summary>
    public static readonly TimeSpan LeftOverAge = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The folders an earlier start left under <paramref name="parent"/> (axKit ended before it could remove them)
    /// removed, but <paramref name="keep"/>; at each start, before its own are written. A folder is named by the
    /// process that made it (<see cref="Write"/>): one whose process still runs is another window's start and stays,
    /// unless it is older than <see cref="LeftOverAge"/> (a process id used again); one of another name (an earlier
    /// version's) goes at that age too. Each folder on its own: one that cannot be removed now is tried at the next
    /// start, and the others still go (the second look at 3923521d, L5). <paramref name="running"/> tells whether a
    /// process id runs (Windows' answer when not given).
    /// </summary>
    public static void Sweep(string parent, string? keep = null, Func<int, bool>? running = null)
    {
        running ??= Runs;
        string[] folders;
        try
        {
            folders = Directory.Exists(parent) ? Directory.GetDirectories(parent) : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        foreach (var folder in folders)
        {
            try
            {
                if (string.Equals(folder, keep, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var old = DateTime.UtcNow - Directory.GetCreationTimeUtc(folder) > LeftOverAge;
                var name = Path.GetFileName(folder);
                var dash = name.IndexOf('-', StringComparison.Ordinal);
                var ownerRuns = dash > 0 && int.TryParse(name.AsSpan(0, dash), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var owner) && running(owner);
                var named = dash > 0 && name[..dash].All(char.IsAsciiDigit);
                if (old || (named && !ownerRuns))
                {
                    // Data written, the server's key files: a start's folder left behind, removed at a later start (C5).
                    Directory.Delete(folder, recursive: true);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // This one is tried again at the next start; the others go on.
            }
        }
    }

    /// <summary>Whether a process of that id runs on this computer.</summary>
    private static bool Runs(int id)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(id);
            return !process.HasExited;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return ex is System.ComponentModel.Win32Exception;
        }
    }
}

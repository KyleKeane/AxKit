using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace AxChat.Core;

/// <summary>How a server's certificate stands (SPEC.md CH-7.2, batch C5).</summary>
public enum TrustState
{
    /// <summary>Windows verified it: it chains to an authority this computer trusts and names the server.</summary>
    Verified,

    /// <summary>It is the one trusted for the address (pinned), whatever Windows says of it.</summary>
    Pinned,

    /// <summary>Windows could not verify it and none is trusted for the address: the user is asked once.</summary>
    Unknown,

    /// <summary>Another certificate than the one trusted for the address: refused, never asked again.</summary>
    Changed,
}

/// <summary>A server's certificate as the connection saw it: its SHA-256 fingerprint (small hexadecimal letters), its subject, its dates, what Windows found wrong with it, how it stands, and the fingerprint trusted for the address (null for none).</summary>
public sealed record SeenCertificate(string Fingerprint, string Subject, DateTime NotBefore, DateTime NotAfter, SslPolicyErrors Errors, TrustState State, string? Pinned);

/// <summary>
/// The trust of the chat servers' certificates (SPEC.md CH-7.2; batch C5, the maintainer's answer of 2026-12-01): a
/// certificate Windows verifies is taken; one it cannot (self-signed, an authority it does not know, a name that does
/// not match) stops the connection before anything is sent, and the window asks once, "Trust this certificate for
/// host?", with its fingerprint; a trusted fingerprint is kept with the connection (<see cref="KeptConnection.Certificate"/>,
/// sealed in the settings) and pinned here, so that a later different certificate for that address is refused with
/// both fingerprints said (<see cref="ChangedWords"/>), never asked again, until the user removes the old one in the
/// connection's form. The server axChat starts is pinned to its own certificate (<see cref="ServerCertificate"/>).
/// One instance a window, handed to its clients (<c>AxKitHttp.ForChat</c>) as <see cref="Check"/>; the pins and the
/// certificates refused are kept by the address's host and port. Never a check that takes every certificate.
/// </summary>
public sealed class ServerTrust
{
    private readonly ConcurrentDictionary<string, string> _pins = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _own = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, SeenCertificate> _refused = new(StringComparer.Ordinal);

    /// <summary>The key of an address here: its scheme's host and port, in small letters.</summary>
    public static string KeyOf(Uri address) => $"{address.IdnHost.ToLowerInvariant()}:{address.Port.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>The fingerprint the user trusted for an address from now on; an empty or unsound one takes the pin away.</summary>
    public void Pin(Uri address, string? fingerprint)
    {
        if (IsFingerprint(fingerprint))
        {
            _pins[KeyOf(address)] = fingerprint!;
        }
        else
        {
            _pins.TryRemove(KeyOf(address), out _);
        }
    }

    /// <summary>
    /// The certificate of the server axChat starts, trusted for its address while it runs (CH-10.1; the second look at
    /// 3923521d, L6): above the user's pin for that address, never kept with a connection (<see cref="UserPinOf"/>).
    /// </summary>
    public void PinOwn(Uri address, string fingerprint)
    {
        if (IsFingerprint(fingerprint))
        {
            _own[KeyOf(address)] = fingerprint;
        }
    }

    /// <summary>The server axChat started ended: its certificate is no longer trusted for its address (a later server's own pin there is left).</summary>
    public void UnpinOwn(Uri address, string fingerprint) =>
        _own.TryRemove(new KeyValuePair<string, string>(KeyOf(address), fingerprint));

    /// <summary>The fingerprint trusted for an address, axChat's own server's first, or null.</summary>
    public string? PinOf(Uri address) => _own.TryGetValue(KeyOf(address), out var own) ? own : UserPinOf(address);

    /// <summary>The fingerprint the user trusted for an address, or null: what a connection keeps.</summary>
    public string? UserPinOf(Uri address) => _pins.TryGetValue(KeyOf(address), out var pin) ? pin : null;

    /// <summary>The certificate the last connection to an address refused, or null when its last one was taken.</summary>
    public SeenCertificate? Refused(Uri address) => _refused.TryGetValue(KeyOf(address), out var seen) ? seen : null;

    /// <summary>
    /// The refusal noted for an address forgotten, before a new request to it (the second look at 3923521d, M2): a
    /// request that fails before any certificate is shown (the server down, a name not found) leaves none, so that it
    /// is never taken for the certificate.
    /// </summary>
    public void ForgetRefused(Uri address) => _refused.TryRemove(KeyOf(address), out _);

    /// <summary>
    /// The check of a connection's certificate, as the HTTP client asks it before anything is sent: true for a
    /// certificate Windows verified with no pin for the address, or the pinned one; false otherwise, the certificate
    /// noted for the question (<see cref="Refused"/>).
    /// </summary>
    public bool Check(HttpRequestMessage request, X509Certificate2? certificate, X509Chain? chain, SslPolicyErrors errors)
    {
        // The request learns that its certificate was checked, and whether it was refused, so that a failed handshake is
        // said as what it was (C5c, M1; the second look at 1efae85d, L3).
        request.Options.Set(CheckedKey, true);
        var taken = Decided(request, certificate, errors);
        request.Options.Set(RefusedKey, !taken);
        // A refusal for want of a certificate is said as that, never as one not trusted (the second look at 3f36a19a, L6).
        request.Options.Set(NoCertificateKey, certificate is null);
        return taken;
    }

    private bool Decided(HttpRequestMessage request, X509Certificate2? certificate, SslPolicyErrors errors)
    {
        if (request.RequestUri is not { } address)
        {
            return false;
        }

        var key = KeyOf(address);
        if (certificate is null)
        {
            _refused.TryRemove(key, out _);
            return false;
        }

        var fingerprint = Fingerprint(certificate);
        var pinned = PinOf(address);
        var state = Decide(fingerprint, pinned, errors);
        if (state is TrustState.Verified or TrustState.Pinned)
        {
            _refused.TryRemove(key, out _);
            return true;
        }

        _refused[key] = new SeenCertificate(fingerprint, certificate.Subject, certificate.NotBefore, certificate.NotAfter, errors, state, pinned);
        return false;
    }

    private static readonly HttpRequestOptionsKey<bool> CheckedKey = new("axChat.certificateChecked");

    private static readonly HttpRequestOptionsKey<bool> RefusedKey = new("axChat.certificateRefused");

    private static readonly HttpRequestOptionsKey<bool> NoCertificateKey = new("axChat.noCertificate");

    /// <summary>Whether <see cref="Check"/> was given no certificate for the request (the second look at 3f36a19a, L6): said as <see cref="ChatErrors.NoCertificate"/>.</summary>
    public static bool GaveNoCertificate(HttpRequestMessage request) => request.Options.TryGetValue(NoCertificateKey, out var none) && none;

    /// <summary>Whether <see cref="Check"/> ran for the request: its secure handshake reached the server's certificate (the second look at 28cff993, C5c, M1).</summary>
    public static bool Checked(HttpRequestMessage request) => request.Options.TryGetValue(CheckedKey, out var ran) && ran;

    /// <summary>
    /// Whether <see cref="Check"/> refused the request's certificate (the second look at 1efae85d, L3): only then is a
    /// failed handshake said as a certificate not trusted; one that failed after the certificate was taken (the server
    /// asked for a client certificate, or sent an alert) is a secure connection that failed.
    /// </summary>
    public static bool RefusedFor(HttpRequestMessage request) => request.Options.TryGetValue(RefusedKey, out var refused) && refused;

    /// <summary>How a certificate stands: the pin decides where there is one; else Windows' verdict.</summary>
    public static TrustState Decide(string fingerprint, string? pinned, SslPolicyErrors errors) =>
        pinned is { Length: > 0 } ? (string.Equals(fingerprint, pinned, StringComparison.Ordinal) ? TrustState.Pinned : TrustState.Changed)
        : errors == SslPolicyErrors.None ? TrustState.Verified
        : TrustState.Unknown;

    /// <summary>A certificate's SHA-256 fingerprint, of its whole encoded form, in small hexadecimal letters.</summary>
    public static string Fingerprint(X509Certificate2 certificate) =>
        Convert.ToHexString(certificate.GetCertHash(HashAlgorithmName.SHA256)).ToLowerInvariant();

    /// <summary>Whether a text is a fingerprint as <see cref="Fingerprint"/> writes it.</summary>
    public static bool IsFingerprint(string? text) => text is { Length: 64 } && text.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    /// <summary>A fingerprint as it is read aloud: groups of four, "1a2b 3c4d ..."; sixteen groups.</summary>
    public static string Grouped(string fingerprint) =>
        string.Join(' ', Enumerable.Range(0, fingerprint.Length / 4).Select(i => fingerprint.Substring(i * 4, 4)));

    /// <summary>The question's title (CH-7.2).</summary>
    public static string QuestionTitle(string host) => $"Trust this certificate for {host}?";

    /// <summary>The answers, the refusing one first: trusting is the choice that needs care (a refusal-first question).</summary>
    public static readonly IReadOnlyList<string> Answers = ["Do not trust", "Trust this certificate"];

    /// <summary>The question's words: what Windows found, that the connection stopped, the fingerprint in groups, the subject and the dates, and what trusting does.</summary>
    public static string QuestionWords(string host, SeenCertificate seen) =>
        $"Windows could not verify the certificate of {host}: {Why(seen.Errors)}. The connection was stopped before the request went out. "
        + $"Trust it only if it is your own server's: compare its fingerprint with the one the server shows. Its SHA-256 fingerprint is {Grouped(seen.Fingerprint)}. "
        + $"It names {seen.Subject}, and is valid from {Day(seen.NotBefore)} to {Day(seen.NotAfter)}. "
        + "Trusted, it is kept with this connection, and a different certificate for it later is refused. The list starts on Do not trust, since trusting is the choice that needs care.";

    /// <summary>The words of a certificate other than the one trusted for the address: both fingerprints, and how to accept a new one.</summary>
    public static string ChangedWords(string host, SeenCertificate seen) =>
        $"The certificate of {host} is not the one you trusted for it, so the connection was stopped before the request went out. "
        + $"The trusted one's fingerprint is {Grouped(seen.Pinned ?? string.Empty)}; this one's is {Grouped(seen.Fingerprint)}. "
        + "If you changed the server's certificate yourself, remove the trusted one in Session, Connections, in the connection's form, and connect again";

    /// <summary>What Windows found wrong, in words.</summary>
    public static string Why(SslPolicyErrors errors) =>
        errors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable) ? "the server gave none"
        : errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch) && errors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors) ? "it names another server, and no authority Windows trusts vouches for it"
        : errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch) ? "it names another server"
        : "no authority Windows trusts vouches for it (a certificate the server made itself, or an authority Windows does not know)";

    private static string Day(DateTime when) => when.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}

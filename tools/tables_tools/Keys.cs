using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tables;

/// <summary>A row of trusted-keys.json: what the key signs (<see cref="Keys.ForYes"/> or <see cref="Keys.ForMark"/>), the public key as SubjectPublicKeyInfo in base64, and the days it counts from and until.</summary>
public sealed record PublicKey(string Id, string Use, string Public, string? From = null, string? Until = null);

/// <summary>
/// The two keys: one signs each yes, the other each mark. ECDSA P-256, in yes.key and mark.key of the folder, protected
/// by Windows for the current user. A private key is never printed, and no message of a fault holds any of it.
/// </summary>
public sealed class Keys(string folder)
{
    public const string ForYes = "yes";
    public const string ForMark = "mark";

    /// <summary>Makes both keys and gives their public halves; refused when there is one of them.</summary>
    public PublicKey[] Make()
    {
        Links.Refuse(folder);
        if (File.Exists(FileOf(ForYes)) || File.Exists(FileOf(ForMark)))
        {
            throw new Fault("there is a key already, and a second one is not made");
        }

        var made = new List<string>();
        try
        {
            return [Make(ForYes, made), Make(ForMark, made)];
        }
        catch
        {
            // One key alone, or half a one, would keep the pair from ever being made.
            made.ForEach(File.Delete);
            throw;
        }
    }

    /// <summary>The rows of trusted-keys.json, from its text. A member that is missing or unknown is a fault.</summary>
    public static PublicKey[] Trusted(string text)
    {
        PublicKey[]? rows;
        try
        {
            rows = JsonSerializer.Deserialize<TrustedKeys>(text, Strict)?.Keys;
        }
        catch (JsonException)
        {
            rows = null;
        }

        return rows is not null && rows.All(row => row?.Use is ForYes or ForMark) ? rows : throw new Fault("the trusted keys do not read");
    }

    private static readonly JsonSerializerOptions Strict = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private sealed record TrustedKeys(PublicKey[] Keys);

    /// <summary>One key made; its file joins the list once it is there, before anything is written into it.</summary>
    private PublicKey Make(string use, List<string> made)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var open = key.ExportPkcs8PrivateKey();
        byte[] closed;
        try
        {
            closed = WindowsProtection.Close(open);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(open);
        }

        // The current user alone, nothing inherited, and so from the file's first moment.
        var access = new FileSecurity();
        access.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
        Directory.CreateDirectory(folder);
        using (var file = new FileInfo(FileOf(use)).Create(FileMode.CreateNew, FileSystemRights.Write, FileShare.None, 4096, FileOptions.WriteThrough, access))
        {
            made.Add(FileOf(use));
            file.Write(closed);
        }

        var shown = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        return new PublicKey(IdOf(shown), use, shown);
    }

    private string FileOf(string use) => Path.Combine(folder, use + ".key");

    /// <summary>The signature, in base64, over the text's UTF-8 bytes with SHA-256.</summary>
    public string Sign(string use, string text)
    {
        if (!File.Exists(FileOf(use)))
        {
            throw new Fault("there is no key");
        }

        var open = WindowsProtection.Open(File.ReadAllBytes(FileOf(use))) ?? throw new Fault("the key does not open");
        try
        {
            using var key = ECDsa.Create();
            key.ImportPkcs8PrivateKey(open, out _);
            return Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(text), HashAlgorithmName.SHA256));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(open);
        }
    }

    /// <summary>The id of the key of this use whose signature this is, or null; a key of the other use never fits. The days of a key are the caller's to judge.</summary>
    public static string? Verify(string use, string text, string signature, IEnumerable<PublicKey> publicKeys)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        foreach (var trusted in publicKeys.Where(one => one.Use == use))
        {
            try
            {
                using var key = ECDsa.Create();
                key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(trusted.Public), out _);
                if (trusted.Id == IdOf(trusted.Public) && key.VerifyData(bytes, Convert.FromBase64String(signature), HashAlgorithmName.SHA256))
                {
                    return trusted.Id;
                }
            }
            catch (Exception unread) when (unread is FormatException or CryptographicException)
            {
                // What does not read as a key or as a signature fits nothing.
            }
        }

        return null;
    }

    /// <summary>A key's id: the first 16 signs of the digest of its base64 text.</summary>
    private static string IdOf(string shown) => Digest.Of(Encoding.UTF8.GetBytes(shown))[..16];
}

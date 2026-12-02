using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// A connection kept by its name (SPEC.md CH-2.4), in the settings: the dialect's name, the address, the model and the
/// system prompt (CH-5.1), the prompt encrypted (the second look at C4, H2), never a key (CH-7.3: <see cref="ChatKeys"/>) and never a message. <see cref="Started"/> marks the connection to
/// the llama.cpp server axChat itself starts (CH-10), whose address is a new port at every start and so is not kept.
/// </summary>
public sealed class KeptConnection
{
    public string Name { get; set; } = string.Empty;

    public string Dialect { get; set; } = string.Empty;

    /// <summary>The address as <see cref="AddressRule"/> made it plain; empty for the server axChat starts.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>The model, its id as the server gave it; empty for none.</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>The connection to the llama.cpp server axChat starts itself.</summary>
    public bool Started { get; set; }

    /// <summary>
    /// The SHA-256 fingerprint of the certificate the user trusted for this connection's server when Windows could not
    /// verify it (CH-7.2, batch C5; <see cref="ServerTrust"/>), small hexadecimal letters; empty for none (Windows
    /// verifies the server's, or it is the server axChat starts, whose own certificate it knows). Sealed in the settings
    /// (<see cref="ChatSettings"/>'s seal), so that a pin changed outside axKit is not used; removed in the
    /// connection's form (Forget the trusted certificate).
    /// </summary>
    public string Certificate { get; set; } = string.Empty;

    /// <summary>
    /// The system prompt sent before every conversation on this connection (CH-5.1; Session, Connections), empty at
    /// first. In memory alone: the settings file holds it only encrypted, as <see cref="SealedSystemPrompt"/> (the
    /// second look at C4, H2).
    /// </summary>
    [JsonIgnore]
    public string SystemPrompt
    {
        get => _systemPrompt;
        set => _systemPrompt = value ?? string.Empty;
    }

    /// <summary>
    /// The system prompt as the settings file holds it: encrypted for this Windows account and <see cref="PromptPurpose"/>
    /// (DPAPI through <see cref="UserSecret"/>), as base64; null for none. Written by <see cref="Seal"/> at each save,
    /// read by <see cref="Unseal"/> at the load; never plain text on disk, so never in a <c>.bad</c> copy either.
    /// </summary>
    public string? SealedSystemPrompt { get; set; }

    /// <summary>The purpose the system prompt is protected for (DPAPI's extra entropy, the second look at C4, L5).</summary>
    public const string PromptPurpose = "axChat system prompt";

    private string _systemPrompt = string.Empty;

    /// <summary>The text <see cref="SealedSystemPrompt"/> holds, so that a save seals again only a prompt that changed (the settings' merge compares the file's members).</summary>
    private string? _sealedText;

    /// <summary>
    /// The system prompt encrypted into <see cref="SealedSystemPrompt"/> before a save: none for an empty prompt; the
    /// blob as it was while the prompt is unchanged.
    /// </summary>
    public void Seal()
    {
        if (_systemPrompt.Length == 0)
        {
            SealedSystemPrompt = null;
            _sealedText = null;
            return;
        }

        if (SealedSystemPrompt is null || _sealedText != _systemPrompt)
        {
            // Data written, the settings: the system prompt encrypted for this Windows account before the settings are saved (H2).
            SealedSystemPrompt = UserSecret.Protect(_systemPrompt, PromptPurpose);
            _sealedText = _systemPrompt;
        }
    }

    /// <summary>
    /// The system prompt read from the file at the load: decrypted from <see cref="SealedSystemPrompt"/>; one this
    /// account cannot read, or one too long, is none, and is not written again. A plain <c>systemPrompt</c> of batch C4
    /// (never released) is not read: the next save writes the connection without it (the second look at C4b, L-b).
    /// </summary>
    public void Unseal()
    {
        var text = SealedSystemPrompt is { } sealedText ? UserSecret.Unprotect(sealedText, PromptPurpose) : null;
        if (text is null || Connections.SystemPromptProblem(text) is not null)
        {
            _systemPrompt = string.Empty;
            SealedSystemPrompt = null;
            _sealedText = null;
            return;
        }

        _systemPrompt = text;
        _sealedText = SealedSystemPrompt is null ? null : text;
    }
}

/// <summary>
/// The kept connections (SPEC.md CH-2.4, CH-2.5, CH-1.3), pure: the name a connection gets at first (the dialect's and
/// the address's host, "llama.cpp server, 127.0.0.1"; "llama.cpp server, started by axChat" for the server axChat
/// starts), a connection kept or brought up to date after it answered, renamed, removed and found by its name, and a
/// list read from a settings file made sound. The list is the settings' own (<see cref="ChatSettings.Connections"/>).
/// </summary>
public static class Connections
{
    /// <summary>The name of the connection to the server axChat starts.</summary>
    public const string StartedName = "llama.cpp server, started by axChat";

    /// <summary>The longest name kept.</summary>
    public const int MaxNameLength = 200;

    /// <summary>The longest system prompt kept; a longer one from a settings file is dropped.</summary>
    public const int MaxSystemPromptLength = 32 * 1024;

    /// <summary>Why a system prompt cannot be kept, or null: one too long.</summary>
    public static string? SystemPromptProblem(string prompt) =>
        prompt.Length > MaxSystemPromptLength ? $"The system prompt is too long: {MaxSystemPromptLength} characters at most" : null;

    /// <summary>The name a connection gets at first: the dialect's and the address's host.</summary>
    public static string FirstName(string dialect, Uri address) => $"{dialect}, {address.Host}";

    /// <summary>The kept connection of that name (any case), or null.</summary>
    public static KeptConnection? Find(IReadOnlyList<KeptConnection> kept, string name) =>
        kept.FirstOrDefault(connection => string.Equals(connection.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A connection that answered, kept (CH-2.4): one to the same dialect and address (to the server axChat starts, when
    /// <paramref name="started"/>) is brought up to date with the model and keeps its name; another is added under its
    /// first name, a number after it when the name is taken. Either way it keeps <paramref name="certificate"/>, the
    /// fingerprint trusted for its server (empty for none; never for the server axChat starts). Returns the kept
    /// connection's name.
    /// </summary>
    public static string Keep(List<KeptConnection> kept, string dialect, string address, string model, bool started, string certificate = "")
    {
        certificate = started || !ServerTrust.IsFingerprint(certificate) ? string.Empty : certificate;
        var same = started
            ? kept.FirstOrDefault(connection => connection.Started)
            : kept.FirstOrDefault(connection => !connection.Started && string.Equals(connection.Dialect, dialect, StringComparison.OrdinalIgnoreCase)
                && AddressRule.Check(connection.Address).Address is { } one && AddressRule.Check(address).Address is { } other && AddressRule.Same(one, other));
        if (same is not null)
        {
            same.Model = model;
            same.Dialect = dialect;
            same.Certificate = certificate;
            return same.Name;
        }

        var first = started ? StartedName : AddressRule.Check(address).Address is { } checkedAddress ? FirstName(dialect, checkedAddress) : dialect;
        var name = first;
        for (var number = 2; Find(kept, name) is not null; number++)
        {
            name = $"{first} {number}";
        }

        kept.Add(new KeptConnection { Name = name, Dialect = dialect, Address = started ? string.Empty : address, Model = model, Started = started, Certificate = certificate });
        return name;
    }

    /// <summary>Renames a kept connection (Session, Connections): null when done, else why not (an empty name, one too long, one another connection has).</summary>
    public static string? Rename(List<KeptConnection> kept, string name, string newName)
    {
        if (RenameProblem(kept, name, newName) is { } problem)
        {
            return problem;
        }

        Find(kept, name)!.Name = newName.Trim();
        return null;
    }

    /// <summary>Why a kept connection cannot take the new name, or null; nothing is changed.</summary>
    public static string? RenameProblem(IReadOnlyList<KeptConnection> kept, string name, string newName)
    {
        newName = newName.Trim();
        if (Find(kept, name) is not { } connection)
        {
            return $"No connection is kept by the name {name}";
        }

        if (newName.Length == 0)
        {
            return "Type a name for the connection";
        }

        if (newName.Length > MaxNameLength || newName.Any(char.IsControl))
        {
            return "The name is too long or holds a character a name cannot have";
        }

        if (Find(kept, newName) is { } other && !ReferenceEquals(other, connection))
        {
            return $"Another connection is named {newName}";
        }

        return null;
    }

    /// <summary>Removes a kept connection; true when one had that name.</summary>
    public static bool Remove(List<KeptConnection> kept, string name) =>
        Find(kept, name) is { } connection && kept.Remove(connection);

    /// <summary>The kept connections to the server at an address's host and port (<see cref="ServerTrust.KeyOf"/>), an https address; the server axChat starts never among them.</summary>
    public static IEnumerable<KeptConnection> OnServer(IEnumerable<KeptConnection> kept, Uri address) =>
        kept.Where(connection => !connection.Started && AddressRule.Check(connection.Address).Address is { } one
            && string.Equals(ServerTrust.KeyOf(one), ServerTrust.KeyOf(address), StringComparison.Ordinal));

    /// <summary>
    /// The certificate the kept connections to an address's server trust (CH-7.2; the second look at 3923521d, M3):
    /// one per host and port, as the window pins it; empty for none.
    /// </summary>
    public static string CertificateFor(IEnumerable<KeptConnection> kept, Uri address) =>
        OnServer(kept, address).Select(connection => connection.Certificate).FirstOrDefault(certificate => certificate.Length > 0) ?? string.Empty;

    /// <summary>Every kept connection to an address's server given the same trusted certificate, or none for an empty or unsound one: one pin per host and port (M3).</summary>
    public static void ShareCertificate(IEnumerable<KeptConnection> kept, Uri address, string certificate)
    {
        foreach (var connection in OnServer(kept, address))
        {
            connection.Certificate = ServerTrust.IsFingerprint(certificate) ? certificate : string.Empty;
        }
    }

    /// <summary>
    /// The trusted certificates of connections to one server's host and port that disagree, all taken away (M3: a file
    /// of an earlier build or written by hand), so that no pin is a choice between them and the next connection asks;
    /// true when there were some.
    /// </summary>
    public static bool UseNoDisagreeing(List<KeptConnection> kept)
    {
        var found = false;
        foreach (var connection in kept.Where(connection => connection.Certificate.Length > 0).ToList())
        {
            if (AddressRule.Check(connection.Address).Address is { } address
                && OnServer(kept, address).Any(other => other.Certificate.Length > 0 && other.Certificate != connection.Certificate))
            {
                ShareCertificate(kept, address, string.Empty);
                found = true;
            }
        }

        return found;
    }

    /// <summary>
    /// The list of a settings file made sound: an entry without a name, with a name taken before it, a name too long, an
    /// address the form would refuse, or a second connection to the server axChat starts, is left out.
    /// </summary>
    public static List<KeptConnection> Sound(IEnumerable<KeptConnection?>? kept)
    {
        var sound = new List<KeptConnection>();
        foreach (var connection in kept ?? [])
        {
            if (connection is null)
            {
                continue;
            }

            connection.Name = (connection.Name ?? string.Empty).Trim();
            connection.Dialect ??= string.Empty;
            connection.Address ??= string.Empty;
            connection.Model ??= string.Empty;
            if (connection.SealedSystemPrompt is not null || connection.SystemPrompt.Length == 0)
            {
                // A file's connection: its prompt decrypted (H2); a plain one is never read (L-b).
                connection.Unseal();
            }
            else if (SystemPromptProblem(connection.SystemPrompt) is not null)
            {
                connection.SystemPrompt = string.Empty;
            }
            // C5: a fingerprint as axChat writes it, or none.
            connection.Certificate = connection.Started || !ServerTrust.IsFingerprint(connection.Certificate) ? string.Empty : connection.Certificate;
            var bad = connection.Name.Length == 0 || connection.Name.Length > MaxNameLength || connection.Name.Any(char.IsControl)
                || Find(sound, connection.Name) is not null
                || connection.Model.Length > ChatSettings.MaxAddressLength
                || (connection.Started ? sound.Any(other => other.Started) : AddressRule.Read(connection.Address).Address is null || connection.Address.Length > ChatSettings.MaxAddressLength);
            if (!bad)
            {
                if (connection.Started)
                {
                    connection.Address = string.Empty;
                }

                sound.Add(connection);
            }
        }

        return sound;
    }
}

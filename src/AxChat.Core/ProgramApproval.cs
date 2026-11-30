using System.Security.Cryptography;
using System.Text;

namespace AxChat.Core;

/// <summary>Whether the server's files on disk are the ones the user approved: approved, never approved yet, or changed since.</summary>
public enum ApprovalState
{
    Approved,
    NotApproved,
    Changed,
}

/// <summary>One file of the server's code as approved: its name in the program's folder and its SHA-256 (<see cref="ProgramApproval.Of"/>).</summary>
public sealed record ServerFile(string Name, string Sha256);

/// <summary>
/// The approval of the server's code (docs/axChat/local-system.md section 6; SPEC.md CH-10.6; the third look at C3,
/// H-d): not the program alone, which in b12810 is a launcher of 10 KB that loads <c>llama-server-impl.dll</c>, and
/// through it <c>llama.dll</c>, <c>ggml*.dll</c> and the rest of its folder, but the program and every library in its
/// folder (<see cref="HeldProgram"/>), each by its name and SHA-256, the program first. The set is said as one
/// fingerprint (<see cref="Fingerprint"/>), the list read on request (<see cref="ListWords"/>); it is kept in the settings
/// when the user chooses the program or approves it, and before each start the files are read again and started only
/// when they are the set approved; a file added, removed or changed asks again (<see cref="QuestionWords"/>, which names
/// what changed). Pure but for <see cref="Of"/>, which reads a stream the caller opened and holds.
/// </summary>
public static class ProgramApproval
{
    /// <summary>The most names a question lists of each kind of change before it says how many more.</summary>
    public const int NamesSaid = 5;

    /// <summary>The SHA-256 of what the stream holds from where it stands, as 64 small hexadecimal letters.</summary>
    public static string Of(Stream stream) => Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();

    /// <summary>Whether a text is a SHA-256 as <see cref="Of"/> writes it.</summary>
    public static bool IsHash(string text) => text.Length == 64 && text.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    /// <summary>
    /// Whether a list is a set of files as axChat writes it: at least the program, each a plain file name (no folder,
    /// no stream, at most 255 letters) with a hash as <see cref="Of"/> writes it, no name twice in any case.
    /// </summary>
    public static bool IsSound(IReadOnlyList<ServerFile>? files) =>
        files is { Count: > 0 }
        && files.All(file => file is { Name.Length: > 0 and <= 255, Sha256: { } hash } && file.Name.IndexOfAny(['\\', '/', ':', '\0']) < 0 && file.Name is not ("." or "..") && IsHash(hash))
        && files.Select(file => file.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == files.Count;

    /// <summary>
    /// The fingerprint of a set: the SHA-256 of a line per file, the program's first, then the libraries' by their names
    /// in any case, each its kind, its name in capitals and its SHA-256; a file added, removed, renamed or changed
    /// changes it. Empty for a set that is not sound.
    /// </summary>
    public static string Fingerprint(IReadOnlyList<ServerFile> files)
    {
        if (!IsSound(files))
        {
            return string.Empty;
        }

        var text = new StringBuilder();
        text.Append("program\t").Append(files[0].Name.ToUpperInvariant()).Append('\t').Append(files[0].Sha256).Append('\n');
        foreach (var library in files.Skip(1).OrderBy(file => file.Name.ToUpperInvariant(), StringComparer.Ordinal))
        {
            text.Append("library\t").Append(library.Name.ToUpperInvariant()).Append('\t').Append(library.Sha256).Append('\n');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()))).ToLowerInvariant();
    }

    /// <summary>The state of the set <paramref name="current"/> against <paramref name="approved"/> (empty, or not sound, for none).</summary>
    public static ApprovalState State(IReadOnlyList<ServerFile> approved, IReadOnlyList<ServerFile> current) =>
        !IsSound(approved) ? ApprovalState.NotApproved
        : string.Equals(Fingerprint(approved), Fingerprint(current), StringComparison.Ordinal) ? ApprovalState.Approved
        : ApprovalState.Changed;

    /// <summary>A hash in short, as said: its first eight letters in two groups of four ("1a2b 3c4d"); "none" for none.</summary>
    public static string Short(string hash) => IsHash(hash) ? hash[..4] + " " + hash[4..8] : "none";

    /// <summary>What changed between two sets, in words: the files changed, added and removed by name ("llama.dll changed; ggml-cuda.dll added"), at most <see cref="NamesSaid"/> of each kind and how many more.</summary>
    public static string ChangeWords(IReadOnlyList<ServerFile> approved, IReadOnlyList<ServerFile> current)
    {
        var before = approved.ToDictionary(file => file.Name, file => file.Sha256, StringComparer.OrdinalIgnoreCase);
        var now = current.ToDictionary(file => file.Name, file => file.Sha256, StringComparer.OrdinalIgnoreCase);
        var changed = current.Where(file => before.TryGetValue(file.Name, out var hash) && hash != file.Sha256).Select(file => file.Name).ToList();
        var added = current.Where(file => !before.ContainsKey(file.Name)).Select(file => file.Name).ToList();
        var removed = approved.Where(file => !now.ContainsKey(file.Name)).Select(file => file.Name).ToList();
        var parts = new[] { Names(changed, "changed"), Names(added, "added"), Names(removed, "removed") }.Where(part => part.Length > 0).ToList();
        return parts.Count == 0 ? "the program was chosen anew" : string.Join("; ", parts);
    }

    /// <summary>
    /// The words of the question before a start of a set not approved, or changed since (SPEC.md CH-10.6): what changed,
    /// the fingerprint in short then and now, the fingerprint in full, the question, and then the files, each with its
    /// SHA-256, on lines of their own, to be read on request.
    /// </summary>
    public static string QuestionWords(ApprovalState state, IReadOnlyList<ServerFile> approved, IReadOnlyList<ServerFile> current)
    {
        var program = current[0].Name;
        var libraries = current.Count - 1;
        var fingerprint = Fingerprint(current);
        return (state == ApprovalState.Changed
                ? $"{program} or a library in its folder has changed since you approved them: {ChangeWords(approved, current)}. Their fingerprint began {Short(Fingerprint(approved))} then and begins {Short(fingerprint)} now. A new build of llama.cpp changes it; so would anything else that changed these files. "
                : $"axChat starts only a server program you approved, with every library in its folder, and {program} with its {Libraries(libraries)} is not approved yet. ")
            + $"Their fingerprint, the SHA-256 of every file's name and SHA-256, is {fingerprint}. Approve them and start only if you put this build there yourself. No starts nothing. The files follow, each with its SHA-256."
            + "\r\n" + ListWords(current);
    }

    /// <summary>The files of a set, one a line: its name, then its SHA-256.</summary>
    public static string ListWords(IReadOnlyList<ServerFile> files) =>
        string.Join("\r\n", files.Select(file => $"{file.Name}, SHA-256 {file.Sha256}"));

    /// <summary>The line written into the conversation when a set is approved: the program, how many libraries, the fingerprint in full.</summary>
    public static string ApprovedWords(IReadOnlyList<ServerFile> files) =>
        $"The server program {files[0].Name} is approved with the {Libraries(files.Count - 1)} in its folder: their fingerprint is {Fingerprint(files)}";

    /// <summary>"1 library", "28 libraries".</summary>
    public static string Libraries(int count) => count == 1 ? "1 library" : $"{count} libraries";

    private static string Names(IReadOnlyList<string> names, string verb) =>
        names.Count == 0 ? string.Empty
        : string.Join(", ", names.Take(NamesSaid)) + (names.Count > NamesSaid ? $" and {names.Count - NamesSaid} more" : string.Empty) + " " + verb;
}

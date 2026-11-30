using System.Security.Cryptography;

namespace AxChat.Core;

/// <summary>Whether the server program on disk is the one the user approved: approved, never approved yet, or changed since.</summary>
public enum ApprovalState
{
    Approved,
    NotApproved,
    Changed,
}

/// <summary>
/// The approval of the server program (docs/axChat/local-system.md section 6; SPEC.md CH-10.6): its SHA-256 taken when
/// the user chooses it (Session, Choose the server program), said, and kept in the settings; before each start the
/// file is read again and started only when it is the one approved, else the user is asked again (a new build of
/// llama.cpp changes it, and so would anything else that changed the file). Pure but for <see cref="Of"/>, which
/// reads a stream the caller opened (and holds open across the start, so that the file cannot change between the
/// check and the start).
/// </summary>
public static class ProgramApproval
{
    /// <summary>The SHA-256 of what the stream holds from where it stands, as 64 small hexadecimal letters.</summary>
    public static string Of(Stream stream) => Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();

    /// <summary>Whether a text is a SHA-256 as <see cref="Of"/> writes it.</summary>
    public static bool IsHash(string text) => text.Length == 64 && text.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    /// <summary>The state of a program whose SHA-256 is <paramref name="current"/>, against <paramref name="approved"/> (empty for none).</summary>
    public static ApprovalState State(string approved, string current) =>
        !IsHash(approved) ? ApprovalState.NotApproved
        : string.Equals(approved, current, StringComparison.Ordinal) ? ApprovalState.Approved
        : ApprovalState.Changed;

    /// <summary>A hash in short, as said: its first eight letters in two groups of four ("1a2b 3c4d"); "none" for none.</summary>
    public static string Short(string hash) => IsHash(hash) ? hash[..4] + " " + hash[4..8] : "none";

    /// <summary>The words of the question before a start of a program not approved, or changed since (SPEC.md CH-10.6).</summary>
    public static string QuestionWords(ApprovalState state, string file, string approved, string current) =>
        (state == ApprovalState.Changed
            ? $"{file} has changed since you approved it: its SHA-256 began {Short(approved)} then and begins {Short(current)} now. A new build of llama.cpp changes it; so would anything else that changed the file. "
            : $"axChat starts only a server program you approved, and {file} is not approved yet. ")
        + $"Its SHA-256 is {current}. Approve it and start it only if you put this build there yourself. No starts nothing.";
}

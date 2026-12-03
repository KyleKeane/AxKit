using AxKit.Core;

namespace AxClaude.Core.Streaming;

/// <summary>
/// The trust of the folders Claude Code works in over its stream (docs/axClaude/stream-mode.md SM-7.1; the
/// maintainer's decision CC-D5 of 2026-12-01, docs/axChatLocal/claude-code-source.md): Claude Code's own screen asks before
/// it works in a folder it has not seen, its stream does not, so the window asks; a "yes, I trust this folder" is
/// remembered for that folder, and the window asks again only for a folder not yet trusted, or one whose trust the user
/// forgot. Since 2026-12-02 each yes is an agreement in the bundle's consent file (bundle AX-11.5a, <see cref="Consent"/>):
/// the app axClaude, the target "Claude Code in the folder" and the folder's full path, read fresh at every decision.
/// Until then it was the list <c>trustedFolders</c> of axClaude.json, which is passed over now. Tested in
/// <c>FolderTrustTests</c>.
/// </summary>
public static class FolderTrust
{
    /// <summary>The app the agreements are kept under: axClaude's own name, also for axHelp's conversation, which is an axClaude window.</summary>
    public static string App => Dispatch.Of(Dispatch.AxClaude).Name;

    /// <summary>What the yes is for, in the words About, Licence lists it with: one folder whatever a separator at its end.</summary>
    public static string Target(string folder) => "Claude Code in the folder " + folder.TrimEnd('\\', '/');

    /// <summary>Whether the folder is trusted: the consent file read now.</summary>
    public static bool IsTrusted(string consentFile, string folder) => Consent.Given(consentFile, App, Target(folder));

    /// <summary>The yes kept; whether the consent file took it.</summary>
    public static bool Trust(string consentFile, string folder, string version, DateTime when) =>
        Consent.Record(consentFile, App, Target(folder), version, when);

    /// <summary>The trust taken back; whether the consent file took it.</summary>
    public static bool Forget(string consentFile, string folder) => Consent.Withdraw(consentFile, App, Target(folder));
}

namespace AxKit.Core;

/// <summary>
/// The trust of the folders Claude Code works in over its stream (docs/axChatCloud/stream-mode.md SM-7.1; the
/// maintainer's decision CC-D5, docs/axChatLocal/claude-code-source.md): Claude Code's own screen asks before it works
/// in a folder it has not seen, its stream does not, so axChatCloud's window asks; a "yes, I trust this folder" is
/// remembered for that folder, and the window asks again only for a folder not yet trusted, or one whose trust the user
/// forgot. Each yes is an agreement in the bundle's consent file (bundle AX-11.5a, <see cref="Consent"/>): the app
/// axChatCloud's consent name (<see cref="App"/>), the target "Claude Code in the folder" and the folder's full path, read fresh at every decision. axChatCloud's
/// window and axHelp, which trusts its own working folder before it starts its conversation there (docs/axHelp/SPEC.md
/// HE-2.1), use it. Tested in <c>FolderTrustTests</c>.
/// </summary>
public static class FolderTrust
{
    /// <summary>
    /// The app the agreements are kept under: axChatCloud's consent name (<see cref="Consent.ChatCloudApp"/>, "axClaude",
    /// kept byte for byte through the rename; AX-11.5), also for axHelp's conversation, which is an axChatCloud window.
    /// </summary>
    public static string App => Dispatch.Of(Dispatch.AxChatCloud).ConsentApp;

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

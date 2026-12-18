namespace AxKit.Core;

/// <summary>
/// Full permission for Claude Code in a folder (docs/axChatCloud/SPEC.md FR-14.7; the maintainer's decision of
/// 2026-12-18): while it is given, axChatCloud's window answers every permission question Claude Code asks there yes by
/// itself, and says so each time. One consent per folder, kept exactly as <see cref="FolderTrust"/> keeps the folder's
/// trust: an agreement in the bundle's consent file (bundle AX-11.5a, <see cref="Consent"/>) under axChatCloud's consent
/// name (<see cref="App"/>), the target "Full permission for Claude Code in the folder" and the folder's full path, a
/// second target of the same app. Switching it off withdraws the agreement. Tested in <c>FullPermissionTests</c>.
/// </summary>
public static class FullPermission
{
    /// <summary>The app the agreements are kept under: axChatCloud's consent name, as the folder's trust (<see cref="FolderTrust.App"/>).</summary>
    public static string App => FolderTrust.App;

    /// <summary>What the yes is for, in the words About, Licence lists it with: one folder whatever a separator at its end.</summary>
    public static string Target(string folder) => "Full permission for Claude Code in the folder " + folder.TrimEnd('\\', '/');

    /// <summary>Whether full permission is given in the folder: the consent file read now.</summary>
    public static bool IsGiven(string consentFile, string folder) => Consent.Given(consentFile, App, Target(folder));

    /// <summary>The yes kept; whether the consent file took it.</summary>
    public static bool Give(string consentFile, string folder, string version, DateTime when) =>
        Consent.Record(consentFile, App, Target(folder), version, when); // Data written, consent: the full permission the user gave in a folder.

    /// <summary>Full permission taken back; whether the consent file took it.</summary>
    public static bool Withdraw(string consentFile, string folder) => Consent.Withdraw(consentFile, App, Target(folder));
}

using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The reminder before an access layer first connects to a program or service (docs/axKit/SPEC.md AX-11.4, AX-11.5):
/// a notice in the window with one check box and two buttons, once per app and program, kept in
/// <see cref="AppPaths.ConsentFile"/>. Install it now (AX-2.9) and Add axKit to Claude Code ask the same way.
/// </summary>
public abstract partial class AxKitForm
{
    /// <summary>
    /// The programs agreed to in this window since it opened: an agreement counts for the session even when the file
    /// could not be written (a read-only profile, a full disk), where the same notice would otherwise come back for
    /// ever; the user is asked again next time, as <see cref="Consent"/> says.
    /// </summary>
    private readonly HashSet<string> _agreed = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// True when the user has agreed to <paramref name="target"/> for this app, so that the caller goes on. Otherwise the
    /// reminder is shown and false comes back: Connect (Enter, once the box is checked) records the agreement and runs
    /// <paramref name="connect"/>, the caller itself, which then comes through here and goes on; Not now (Escape) runs
    /// <paramref name="notNow"/>, which says how to connect later. One check, here, for a connection and for Install it
    /// now alike (the overload takes the title and the button); a caller that checked first as well would make this
    /// one dead.
    /// </summary>
    protected internal bool HasConsent(ConsentTarget target, Action connect, Action notNow) =>
        HasConsent(target, $"Before {AppName} connects to {target.Program}", "&Connect", connect, notNow);

    /// <summary>
    /// The App this window's agreements are kept under in the consent file (AX-11.5): its app's
    /// <see cref="App.ConsentApp"/>, which is the app's name except where the app was renamed after the user agreed
    /// (axChatCloud keeps <see cref="Consent.ChatCloudApp"/>, "axClaude"); the window's name for a window of no app.
    /// Only the key: the reminder's words say <see cref="AppName"/>.
    /// </summary>
    protected internal string ConsentApp => Dispatch.ByName(AppName)?.ConsentApp ?? AppName;

    /// <summary>The same check with the question's title and button given, for a consent that is not a connection (Install it now).</summary>
    /// <param name="app">The app the agreement is recorded under: this window's (<see cref="ConsentApp"/>) unless the caller is a service every window shares (AI help, docs/axKit/ai-help.md AH-1.2).</param>
    protected internal bool HasConsent(ConsentTarget target, string title, string button, Action connect, Action notNow, string? app = null)
    {
        var key = app ?? ConsentApp;
        if (_agreed.Contains(key + "/" + target.Program) || Consent.Given(AppPaths.ConsentFile, key, target.Program))
        {
            return true;
        }

        ShowNotice(ConsentNotice(target, title, button, connect, notNow, app));
        return false;
    }

    /// <summary>The check box's sentence (AX-11.4).</summary>
    internal static string ConsentBox(string who, string program) =>
        $"I understand that {who} is only an access layer, and that following the terms of {program} is up to me";

    /// <summary>
    /// The notice of AX-11.4, a plain reminder: what the access layer does, whose program does the work and under whose
    /// terms, with their address when one is known, the check box, and two buttons. <paramref name="action"/> names the
    /// default button (Connect, Install), which keeps the agreement for the window, hands its record to the pool and runs <paramref name="go"/>, under
    /// <paramref name="app"/> or this window's <see cref="ConsentApp"/>; the words name <paramref name="app"/> or
    /// <see cref="AppName"/>.
    /// </summary>
    private Notice ConsentNotice(ConsentTarget target, string title, string action, Action go, Action notNow, string? app = null)
    {
        var who = app ?? AppName;
        var key = app ?? ConsentApp;
        var text =
            $"A reminder: {who} is only an access layer. It shows what {target.Name} does and passes your commands to it; {target.Name} is not part of axKit.\n" +
            $"{target.Work}\n" +
            $"Its terms are {target.Terms}, between you and its maker{(target.TermsUrl.Length > 0 ? ": " + target.TermsUrl : "; no address is known for them.")}\n" +
            "axKit is a set of personal tools shared as they are, not a product or a service (Help, About, Licence).";
        return new Notice(title, text,
        [
            new OverlayChoice(action, () =>
            {
                // The agreement counts for the window from this line on, so the caller goes on at once, in the user's
                // own moment, and the file is written off the window's thread (root rule 3): a file another window
                // holds is waited for there, never here. A file that does not take it is logged by Consent.Record;
                // then, and when the window is closed before the write is through, the user is asked again next time.
                _agreed.Add(key + "/" + target.Program);
                Do(() => Task.Run(() => Consent.Record(AppPaths.ConsentFile, key, target.Program, BundleInfo.Version, DateTime.Now)));
                go();
            }, IsDefault: true),
            new OverlayChoice("&Not now", notNow, IsCancel: true),
        ])
        {
            Consent = ConsentBox(who, target.Name),
            // A shell of the user's own is recorded without its command line (ConsentTarget.Recorded).
            Recorded = target.RecordedTitle(title),
        };
    }
}

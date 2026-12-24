using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// A question a console window asks before it ends or restarts its program in the middle of something: the
/// notice's title, its text, and the label of the button that leaves things as they are ("&amp;Keep working").
/// </summary>
public sealed record ConsoleQuestion(string Title, string Text, string Keep);

/// <summary>
/// The console window's session (docs/axKit/framework.md FW-4.2): the question before closing, the restart with its
/// question, and the switch to another folder. When a question is asked and what it says are the app's, since only
/// the app knows what its program is in the middle of; the buttons, what they do and the order of the steps are here.
/// </summary>
public abstract partial class ConsoleForm
{
    // ---- closing (axChatCloud FR-1.7, axTerminal AT-1.7) ----

    /// <summary>
    /// The question before the window closes with the program in the middle of something, or null to close now: a
    /// console window always says which. The app writes the whole text, with what closing does after an update that
    /// waits for a restart (<see cref="AxKitForm.RestartPending"/>); the asking and its buttons are the conversation
    /// window's (<see cref="ConversationForm.AskedBeforeClosing"/>).
    /// </summary>
    protected abstract override ConsoleQuestion? ClosingQuestion();

    // ---- the restart (axChatCloud FR-1.8, axTerminal AT-1.6) ----

    /// <summary>The question before a restart ends what the program is doing, or null to restart at once (the program has ended, or nothing runs in it).</summary>
    protected abstract ConsoleQuestion? RestartQuestion();

    /// <summary>The program stopped and started again, with the app's system line; "Restarting" has been said.</summary>
    protected abstract void RestartNow();

    /// <summary>The restart command: the question first while the app has one, Restart now or no question restarts.</summary>
    protected void RestartProgram()
    {
        if (RestartQuestion() is { } question)
        {
            // Held by time all the same (Notice.ByUser, AX-6.4): its default ends what the program is doing.
            ShowNotice(Notice.Ask(question.Title, question.Text, "&Restart now", RestartSaid, question.Keep).ByUser());
            return;
        }

        RestartSaid();
    }

    private void RestartSaid()
    {
        Announce("Restarting", false);
        RestartNow();
    }

    // ---- the folder (axChatCloud FR-8, axTerminal AT-1.5) ----

    /// <summary>What the folder picker says it is for: "Choose the project folder for Claude".</summary>
    protected abstract string FolderPickerText { get; }

    /// <summary>The bundle's folder picker (one of the few separate windows, AX-7.2), on <paramref name="start"/> or the user's profile; null when it was cancelled.</summary>
    protected string? PickFolder(string? start) =>
        ChooseFolder(FolderPickerText, start ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>The folder made the window's: the app keeps it, with what follows it there (the title, the folder left behind into Recently closed, AX-9.4), and calls <see cref="MarkFolderSet"/> first.</summary>
    protected abstract void SetFolder(string folder);

    /// <summary>
    /// Whether the window's folder was not set by the user's own hands: from the start, a folder given to the start of a
    /// window a run through axKit Tools started (<see cref="ToolDoor.StartedForTool"/>; the user's own remembered folder,
    /// opened when none was given, is his: <see cref="MarkStartFolder"/>), and afterwards a folder set inside a run
    /// through the tools. The program's start in that folder then remembers nothing of it (<c>KeepRecent</c>'s
    /// <c>namedForTool</c>); a folder the user sets himself, the same one again included, is remembered as always.
    /// </summary>
    protected bool FolderNotSetByUser { get; private set; }

    /// <summary>For the app's constructor, once, as the start's folder is chosen: <paramref name="given"/> is whether the start was given a folder (its command line), and only such a folder in a window a run through axKit Tools started is not the user's (<see cref="FolderNotSetByUser"/>).</summary>
    protected void MarkStartFolder(bool given) => FolderNotSetByUser = given && ToolDoor.StartedForTool;

    /// <summary>For the app's <see cref="SetFolder"/>, first: the folder set now is the user's own outside a run through axKit Tools, and not his inside one (<see cref="FolderNotSetByUser"/>).</summary>
    protected void MarkFolderSet() => FolderNotSetByUser = ToolDoor.SettingsClosed;

    /// <summary>The folder's mark for Recently closed as the window closes (<see cref="FolderNotSetByUser"/>); the folder left behind by <see cref="SetFolder"/> passes the mark it had, read before <see cref="MarkFolderSet"/>.</summary>
    protected override bool PathInHandNotNamedByUser => FolderNotSetByUser;

    /// <summary>The program started again in the folder just set, with the app's system line for it.</summary>
    protected abstract void StartInFolder(string folder);

    /// <summary>
    /// Open recent folder, and the app's own ways to another folder (axChatCloud FR-8.1 and FR-8.3, axTerminal AT-1.5):
    /// the program again in that folder, after "Folder name"; a folder that is gone says so and nothing changes.
    /// </summary>
    protected void SwitchFolder(string folder)
    {
        // A run through axKit Tools starts the program only in a place the judgement lets it reach, as the same list's
        // "in new window" does; the refusal is said by the door.
        if (ToolDoor.PathCheck(folder) is not null)
        {
            return;
        }

        if (!Directory.Exists(folder))
        {
            Fail("The folder no longer exists: " + folder);
            return;
        }

        SetFolder(folder);
        Announce($"Folder {PathName.Of(folder)}", false);
        StartInFolder(folder);
    }
}

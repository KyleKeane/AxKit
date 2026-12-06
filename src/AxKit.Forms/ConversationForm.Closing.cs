namespace AxKit.Forms;

/// <summary>
/// The conversation window's question before closing (axChatCloud FR-1.7, axTerminal AT-1.7, axChatLocal CH-4.9):
/// moved here from <see cref="ConsoleForm"/> on 2026-12-06, on its second use, when axChatLocal, a conversation
/// window without a program in a console, came to ask before closing with a message not sent. When the question is
/// asked and what it says are the app's (<see cref="ClosingQuestion"/>); the buttons and what they do are here.
/// </summary>
public abstract partial class ConversationForm
{
    private bool _closeConfirmed;

    /// <summary>
    /// The question before the window closes in the middle of something, or null to close now (the default: a window
    /// that has nothing to lose, axCalc). The app writes the whole text, with what closing does after an update that
    /// waits for a restart (<see cref="AxKitForm.RestartPending"/>).
    /// </summary>
    protected virtual ConsoleQuestion? ClosingQuestion() => null;

    /// <summary>
    /// The user's own close (Alt+F4) while the app has a question for it: true when the window asked first, and the
    /// close is cancelled; the window's <c>OnFormClosing</c> asks this before it stops anything. Windows' own close and
    /// Close all windows ask nothing. Close anyway closes without asking again (<see cref="CloseConfirmed"/>); the
    /// other button keeps the window, and after Update and restart keeps the installed update for the next start and
    /// says so (bundle AX-3.5).
    /// </summary>
    protected bool AskedBeforeClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason != CloseReason.UserClosing || _closeConfirmed || ClosingQuestion() is not { } question)
        {
            return false;
        }

        ShowNotice(Notice.Ask(question.Title, question.Text, "&Close anyway", CloseConfirmed, question.Keep, KeepWorkingAfterUpdate));
        e.Cancel = true;
        return true;
    }

    /// <summary>Whether the closing question was answered with Close anyway: the close under way is that one (axChatCloud's window that hides on closing closes for real then, FR-9.6).</summary>
    protected bool CloseWasConfirmed => _closeConfirmed;

    /// <summary>The Close anyway of the closing question: the window closes without asking again.</summary>
    protected void CloseConfirmed()
    {
        _closeConfirmed = true;
        Close();
    }
}

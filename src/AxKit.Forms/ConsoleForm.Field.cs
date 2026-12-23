using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The console window's field and a line taken into it (docs/axKit/framework.md FW-4.2). Enter in the field sends,
/// Escape there is a guard that only speaks, Ctrl+Enter sends as Enter does, and Enter on a line of the view takes
/// the line into the field. What is sent, what the guard says and what a taken line looks like in the field are the
/// app's.
/// </summary>
public abstract partial class ConsoleForm
{
    /// <summary>Enter in the field, and Ctrl+Enter there: what the field holds goes to the program.</summary>
    protected abstract void SendField();

    /// <summary>The name of the command on Ctrl+Enter in the field: "Send the message", "Send the command".</summary>
    protected abstract string SendFieldName { get; }

    /// <summary>
    /// What Escape in the field says. Escape is a reflex key for screen reader users, and the program under the
    /// window would take it as its own (Claude as an interrupt, a shell as an edit of its line): in the field it
    /// is a guard that sends nothing and says which key does send it.
    /// </summary>
    protected abstract string EscapeGuardText { get; }

    /// <summary>A key of the field that is the app's own, asked before Enter and Escape (axTerminal's history on Ctrl+Up and Ctrl+Down); true when the app took it.</summary>
    protected virtual bool OnFieldKey(Keys key) => false;

    /// <summary>
    /// The field's text with a line of the view taken into it, and what is said: the app's shape of it (axChatCloud
    /// quotes the line between its markers after a blank line and says its number; axTerminal puts the line on a
    /// line of its own, to run or edit). <paramref name="existing"/> is the field's text without its last line ends.
    /// </summary>
    protected abstract (string Field, string Said) WithLine(string existing, int number, int count, string line);

    /// <summary>The field as <see cref="TakeLine"/> will make it, for the question a run through axKit Tools asks: the same call.</summary>
    protected override string? FieldWithChosenLine(int number, int count, string line) => Taken(number, count, line).Field;

    /// <summary>A line taken into the field as it stands now (<see cref="WithLine"/> over its text without its last line ends): what <see cref="TakeLine"/> puts there, and what the question names.</summary>
    private (string Field, string Said) Taken(int number, int count, string line) => WithLine(Input.Text.TrimEnd('\r', '\n'), number, count, line);

    /// <summary>
    /// Why a line cannot be taken into the field while something stands in the field's place, said instead (axChatCloud:
    /// Claude's question, behind which the line would land unseen); null, the default, when what stands there is
    /// closed for the line (axTerminal).
    /// </summary>
    protected virtual string? LineRefusedWhileAreaOpen => null;

    /// <summary>The field's keys and the view's Enter wired, and Ctrl+Enter as a command; called once as the window is made.</summary>
    private void WireField()
    {
        Input.KeyDown += OnFieldKeyDown;
        Transcript.LineChosen += TakeLine;
        // Ctrl+Enter, the bundle's main action (AX-8.10 rule 3): in the field it sends, exactly as Enter does.
        // Both pass the field's hold where the Enter is taken (FieldTakesEnter; docs/axKit/SPEC.md AX-6.4).
        AddKey(KeyKind.Acts, new Command(SendFieldName, BundleKeys.MainAction, SendFieldUnlessHeld) { When = () => Input.Focused, Mark = CommandMark.Act });
    }

    /// <summary>
    /// The field sent, unless the field holds its Enter for a moment because the window itself has just put the
    /// focus back into it from a question that arrived by itself (<see cref="ConversationForm.FieldTakesEnter"/>):
    /// the press is then heard and nothing is sent.
    /// </summary>
    private void SendFieldUnlessHeld()
    {
        if (FieldTakesEnter())
        {
            SendField();
        }
    }

    private void OnFieldKeyDown(object? sender, KeyEventArgs e)
    {
        if (OnFieldKey(e.KeyData))
        {
            e.Handled = e.SuppressKeyPress = true;
            return;
        }

        switch (e.KeyData)
        {
            case ConsoleKeys.Send:
                // Enter sends; Shift+Enter is the field's own new line.
                e.Handled = e.SuppressKeyPress = true;
                SendFieldUnlessHeld();
                break;
            case ConsoleKeys.Guard:
                e.SuppressKeyPress = true;
                Announce(EscapeGuardText, true);
                break;
                // Plain Up and Down only move the caret: text appearing in the field on an arrow key would confuse the reading.
        }
    }

    /// <summary>
    /// Enter on a line of the view, and the Context menu's item for it: the line goes into the field as the app
    /// shapes it (<see cref="WithLine"/>), and the focus goes there with the caret at the end. The view's caret
    /// stays where it is, so that the key to the view comes back to the same line. While the places cannot be gone
    /// to (<see cref="PlacesRefused"/>: axTerminal's screen view stands over the field), the words say so and
    /// nothing is put anywhere: from the Context menu the item is still reached then.
    /// </summary>
    private void TakeLine(int number, int count, string text)
    {
        if (PlacesRefused is { } why)
        {
            Announce(why, true);
            return;
        }

        if (Area.Current is not null)
        {
            if (LineRefusedWhileAreaOpen is { } refused)
            {
                Announce(refused, true);
                return;
            }

            // A request (an AI assistant's) is never emptied unanswered: refused, and it stays (the one guard).
            if (OwnListRefused())
            {
                return;
            }

            CloseArea();
        }

        var (field, said) = Taken(number, count, text);
        SetFieldText(field);
        Announce(said, true);
        GoTo(BottomControl);
    }

    /// <summary>The field's text replaced, the caret after its last character: a line taken, a command recalled or handed over, ready to edit or send.</summary>
    protected void SetFieldText(string text)
    {
        Input.Text = text;
        Input.Select(Input.TextLength, 0);
    }

    /// <summary>
    /// The places as the first items of the window's Navigation menu (AX-8.14): the field on Alt+1, the view on
    /// Alt+2 and the latest of what the program said on Alt+3 (AX-8.18 rule 3). The app gives the three labels, which
    /// name its field and its view ("&amp;Message field", "&amp;Conversation", "&amp;Latest response").
    /// </summary>
    protected void AddPlaceItems(ToolStripMenuItem menu, string field, string view, string latest)
    {
        Add(menu, new Command(field, ConsoleKeys.GoToField, () => GoToPlace(() => GoTo(BottomControl))) { Mark = CommandMark.Open });
        Add(menu, new Command(view, ConsoleKeys.GoToView, () => GoToPlace(() => GoTo(Transcript))) { Mark = CommandMark.Open });
        Add(menu, new Command(latest, ConsoleKeys.Latest, () => GoToPlace(Transcript.JumpToLatestResponse)) { Mark = CommandMark.Open });
    }

    /// <summary>A place gone to, or, while <see cref="PlacesRefused"/> says why not, those words said and nothing moved.</summary>
    private void GoToPlace(Action go)
    {
        if (PlacesRefused is { } why)
        {
            Announce(why, true);
            return;
        }

        go();
    }

    /// <summary>
    /// Why the places cannot be gone to now, said instead of going; null, the default, when they can. axTerminal: a
    /// full-screen program's screen stands where the field and the view were (its SPEC.md AT-9.10).
    /// </summary>
    protected virtual string? PlacesRefused => null;
}

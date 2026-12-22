using System.Text.RegularExpressions;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// Every edit control of the bundle is <c>AxKit.Forms/AxKitTextBox</c> (docs/axKit/SPEC.md AX-8.9), which has no
/// length cap and the bundle's page and paragraph keys built in, so that a new field gets them by being made and
/// nothing else. Read off the sources: a plain <c>TextBox</c> made in an app or the shared pieces fails here, and so
/// does a second subscription of <c>EditKeys.Handle</c>, which would move the caret twice.
/// </summary>
[Trait("Holds", "accessibility")]
public sealed class TextBoxTests
{
    [Fact]
    public void Every_edit_control_is_the_bundles_text_box()
    {
        var root = SourceTexts.RepositoryRoot();
        var made = new List<string>();
        var subscribed = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var isTheComponent = relative.EndsWith(Path.Combine("AxKit.Forms", "AxKitTextBox.cs"), StringComparison.OrdinalIgnoreCase);
            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                // "TextBox _field = new()", "TextBox Input { get; } = new()", "new TextBox {", "class X : TextBox":
                // a plain text box made or derived from. "AxKitTextBox" has no word boundary before "TextBox".
                if (!isTheComponent && Regex.IsMatch(line, @"\bTextBox\s+\w+\s*(?:\{\s*get;\s*\}\s*)?=\s*new\b|\bnew\s+TextBox\s*[({]|:\s*TextBox\b"))
                {
                    made.Add($"{relative}:{number}: {line.Trim()}");
                }

                if (!isTheComponent && line.Contains("EditKeys.Handle"))
                {
                    subscribed.Add($"{relative}:{number}: {line.Trim()}");
                }
            }
        }

        Assert.True(made.Count == 0, "A plain TextBox where the bundle's AxKitTextBox belongs (AX-8.9): " + string.Join("; ", made));
        Assert.True(subscribed.Count == 0, "EditKeys.Handle subscribed outside AxKitTextBox, which handles the keys itself; the caret would move twice: " + string.Join("; ", subscribed));
    }

    /// <summary>
    /// The text field's keys and its view are one shared piece (AX-8.19, AX-8.9, the maintainer's ask of 2026-11-30:
    /// "changed at the core element of the system"): no window makes a text control of another kind (a rich text box, a
    /// class of its own on <c>TextBoxBase</c>), and no file but the shared piece's own acts on the line, paragraph and
    /// new line keys or moves the view of a text without word wrap. A window that handled Ctrl+Up itself would give its
    /// text another meaning of the key.
    /// </summary>
    [Fact]
    public void Every_text_field_gets_the_line_paragraph_and_view_keys_from_the_shared_piece()
    {
        var root = SourceTexts.RepositoryRoot();
        // Where the keys are defined, handled, named for the key test and the crawl, or given up (a form's fields), and
        // where the automation channel reads the view.
        var allowed = new[] { "BundleKeys.cs", "EditKeys.cs", "AxKitTextBox.cs", "AxKitForm.Modes.cs", "AxKitForm.Places.cs", "FormControls.cs", "AxKitForm.cs" };
        var keys = new Regex(@"\bBundleKeys\.(LineUp|LineDown|ParagraphUp|ParagraphDown|ParagraphStart|ParagraphEnd|NewLineAfterParagraph|NewLineAtEnd)\b|\bEditKeys\.(Move|NewLine|KeepView|ViewLeft|View)\b");
        var otherKind = new Regex(@"\bRichTextBox\b|:\s*TextBoxBase\b");
        // The same keys written out (Keys.Control | Keys.Up), compared by value, not by name; a key table (a file named
        // ...Keys.cs) is KeyTests' to hold.
        var written = new Regex(@"\bKeys\.\w+(?:\s*\|\s*Keys\.\w+)+");
        Keys[] textKeys = [BundleKeys.LineUp, BundleKeys.LineDown, BundleKeys.ParagraphUp, BundleKeys.ParagraphDown, BundleKeys.ParagraphStart, BundleKeys.ParagraphEnd, BundleKeys.NewLineAfterParagraph, BundleKeys.NewLineAtEnd];
        var found = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var shared = relative.StartsWith(Path.Combine("src", "AxKit.Forms"), StringComparison.OrdinalIgnoreCase) && allowed.Contains(Path.GetFileName(file));
            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                var code = line.TrimStart();
                if (code.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (otherKind.IsMatch(line) || (!shared && keys.IsMatch(line))
                    || (!shared && !file.EndsWith("Keys.cs", StringComparison.Ordinal) && written.Matches(line).Any(match => KeysValue(match.Value) is { } value && textKeys.Contains(value))))
                {
                    found.Add($"{relative}:{number}: {code}");
                }
            }
        }

        Assert.True(found.Count == 0, "A text field's keys or view handled outside the shared piece (AX-8.19, AX-8.9): " + string.Join("; ", found));
    }

    /// <summary>The value of a written-out key, "Keys.Control | Keys.Up"; null when a part is no name of <see cref="Keys"/>.</summary>
    private static Keys? KeysValue(string written)
    {
        var value = Keys.None;
        foreach (var part in written.Split('|'))
        {
            if (!Enum.TryParse<Keys>(part.Trim()["Keys.".Length..], out var key))
            {
                return null;
            }

            value |= key;
        }

        return value;
    }

    /// <summary>The bundle's text box with its focus handler reachable: what Windows calls when the focus arrives.</summary>
    private sealed class Field : AxKitTextBox
    {
        public void FocusArrives() => OnGotFocus(EventArgs.Empty);

        /// <summary>The caret or a selection put where the user's own keys put it: by the EDIT control's message, never through the text box's Select, which WinForms takes for the program's own selection.</summary>
        public void UserSelects(int start, int end) => SendMessageW(Handle, 0x00B1, start, end);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern nint SendMessageW(nint window, int message, nint wParam, nint lParam);
    }

    /// <summary>
    /// AX-7 rule 1 (the maintainer's report of 2026-12-02): a field keeps its caret when the focus leaves and comes
    /// back. WinForms' own text box selects everything when the focus arrives with nothing selected, once after each
    /// time code set its text: the message field emptied after a send, then typed in, had all of it selected at the
    /// next Tab into it. A selection of the user's and one the window made on purpose stay as they are.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_field_keeps_its_caret_and_selection_when_the_focus_arrives(bool multiline)
    {
        using var field = new Field { Multiline = multiline };
        _ = field.Handle;

        // The text set by code, as a window empties or fills a field; then the user's own caret, in the middle.
        field.Text = "one two three";
        field.UserSelects(8, 8);
        field.FocusArrives();
        Assert.Equal((8, 0), (field.SelectionStart, field.SelectionLength));

        // The same after the text was set again, and with the caret at the very start, where WinForms' own box selects all too.
        field.Text = "four five";
        field.UserSelects(0, 0);
        field.FocusArrives();
        Assert.Equal((0, 0), (field.SelectionStart, field.SelectionLength));

        // A selection the user made is kept.
        field.Text = "one two three";
        field.UserSelects(4, 7);
        field.FocusArrives();
        Assert.Equal((4, 3), (field.SelectionStart, field.SelectionLength));

        // And so is the whole value a form selects on purpose before the focus comes (FormControls.FocusFirst).
        field.Text = "one two three";
        field.SelectAll();
        field.FocusArrives();
        Assert.Equal((0, 13), (field.SelectionStart, field.SelectionLength));
    }

    /// <summary>
    /// AX-8.10 rule 2 (the maintainer's choice of 2026-12-04, "Select it every time"): Tab or Shift+Tab into a form's
    /// field of one line that holds a value selects all of it, a hidden one included; never a field of several lines,
    /// whose text one key would replace, and an empty field has nothing to select. That the move was a Tab is the
    /// window's to know (<c>AxKitForm.MovingByTab</c>), held by axTask's script 18.
    /// </summary>
    [Fact]
    public void A_forms_field_of_one_line_with_a_value_is_selected_on_Tab()
    {
        using var form = new FormControls();
        var name = form.AddText("Type the name", "Kitchen");
        var hidden = form.AddText("Type the key", "secret");
        hidden.UseSystemPasswordChar = true;
        var empty = form.AddText("Type the folder");
        var notes = form.AddLines("Type the notes", 3, "First line");

        Assert.True(FormControls.SelectsOnTab(name));
        Assert.True(FormControls.SelectsOnTab(hidden));
        Assert.False(FormControls.SelectsOnTab(empty));
        Assert.False(FormControls.SelectsOnTab(notes));
    }

    /// <summary>
    /// AX-7.3d (the maintainer's choice of 2026-12-17): the text box's own copy and cut messages, which the key, the
    /// context menu and a menu item all send, are said once the control has handled them; only with a selection,
    /// never in a password field, only for the user's own message, and the word alone in a sensitive app. The words
    /// are <c>CopySaid</c>'s (<c>CopySaidTests</c>); here the call that hands them the window's state.
    /// </summary>
    [Fact]
    public void A_copy_or_cut_is_said_with_a_selection_never_in_a_password_field_and_bare_in_a_sensitive_app()
    {
        const string file = "src/AxKit.Forms/AxKitTextBox.cs";
        var handle = SourceTexts.Member(file, "private void HandleMessage(ref Message m)");
        var refusal = handle.IndexOf("EventDoor.Raise(EventKind.Refused);", StringComparison.Ordinal);
        var copy = handle.IndexOf("if (m.Msg is WM_COPY or WM_CUT)", StringComparison.Ordinal);
        Assert.True(refusal >= 0 && copy > refusal, "The copy and cut messages are taken after navigation mode's refusal of a cut, never before it.");

        var body = SourceTexts.Member(file, "private void HandleCopyOrCut(ref Message m)");
        Assert.Contains("var selected = SelectionLength > 0 && !UseSystemPasswordChar && PasswordChar == '\\0' && UsersOwn ? SelectedText : null;", body, StringComparison.Ordinal);
        Assert.Contains("base.WndProc(ref m);", body, StringComparison.Ordinal);
        // The EDIT control's cut sends the control its own copy on the way: that copy is not said as the user's.
        Assert.Contains("if (_cutting)", body, StringComparison.Ordinal);
        Assert.Contains("_cutting = cut;", body, StringComparison.Ordinal);
        // A cut that took nothing out (a read-only text) and a copy that put nothing on the clipboard say nothing.
        Assert.Contains("if (cut ? TextLength == length : PrivateClipboard.Sequence == clipboard)", body, StringComparison.Ordinal);
        // The window says the line, with the word alone for the recent actions; without a window of axKit's, the word alone.
        Assert.Contains("window.Announce(EventKind.Done, CopySaid.Line(word, selected, window.Sensitive), word, true);", body, StringComparison.Ordinal);
        Assert.Contains("EventDoor.SayOn(EventKind.Done, this, CopySaid.Line(word, selected, sensitive: true), true);", body, StringComparison.Ordinal);
        // The caret and the selection are the control's: nothing here moves them.
        Assert.DoesNotContain("Select(", body, StringComparison.Ordinal);
        Assert.DoesNotContain("SelectionStart =", body, StringComparison.Ordinal);

        Assert.Contains("private bool UsersOwn => Focused || (FindForm() is { ContainsFocus: true } form && form.ActiveControl == this);", SourceTexts.Member(file, "private bool UsersOwn"), StringComparison.Ordinal);
    }

    /// <summary>
    /// AX-8.9: a window that puts the user's own caret back where it was (a search that found nothing, a notice's text
    /// set again, a notice shown again after Find) reads whether his key left it at the end of a wrapped row before the
    /// caret moves, and hands that to PlaceCaret; otherwise End's place would come back at the start of the next row,
    /// and the next Down would pass a row by.
    /// </summary>
    [Theory]
    [InlineData("src/AxKit.Forms/TextEditorForm.cs", "private void ShowFindFirstInEditor()", "var atRowEnd = _editor.CaretLeftAtRowEnd;", "_editor.Select(0, 0);", "_editor.PlaceCaret(start, atRowEnd);")]
    [InlineData("src/AxKit.Forms/OverlayPanel.cs", "public void SetBody(string text)", "var atRowEnd = _text.CaretLeftAtRowEnd;", "SetText();", "_text.PlaceCaret(Math.Min(caret, _text.TextLength), atRowEnd);")]
    [InlineData("src/AxKit.Forms/AxKitForm.Find.cs", "private void ShowFindInNotice()", "var atRowEnd = Overlay.Body is AxKitTextBox { CaretLeftAtRowEnd: true };", "ShowNotice(back);", "AxKitTextBox.PlaceCaretIn(Overlay.Body, caret, atRowEnd);")]
    public void A_caret_put_back_keeps_the_end_of_a_wrapped_row_the_user_left_it_at(string file, string signature, string read, string moved, string placed)
    {
        var body = SourceTexts.Member(file, signature);
        var at = body.IndexOf(read, StringComparison.Ordinal);
        var move = body.IndexOf(moved, StringComparison.Ordinal);
        var back = body.IndexOf(placed, StringComparison.Ordinal);
        Assert.True(at >= 0 && move > at && back > move, $"{file}, {signature}: whether the caret stands at the end of a wrapped row is read before the caret moves and handed to PlaceCaret as it is put back.");
    }

    /// <summary>
    /// AX-7.3d: the box never sends itself a copy or a cut for a purpose of its own, which would be said as the user's.
    /// </summary>
    [Fact]
    public void The_text_box_sends_itself_no_copy_or_cut()
    {
        var text = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitTextBox.cs"));
        Assert.DoesNotMatch(@"SendMessage\w*\([^;]*\bWM_(COPY|CUT)\b", text);
        Assert.DoesNotMatch(@"\b(Copy|Cut)\(\)", text);
    }

    /// <summary>
    /// AX-7.3d, RP-4.2: the copy's line holds the first words of the user's text, so it is said and never recorded with
    /// them: the recent actions get the word alone, through the window base's one overload that records other words
    /// than it says, and none of the three places that say the line writes a log line.
    /// </summary>
    [Fact]
    public void The_recent_actions_and_the_log_never_hold_the_copied_text()
    {
        // The window base: the overload records the words it is given in place of those it says.
        var announce = SourceTexts.Member("src/AxKit.Forms/AxKitForm.Notices.cs", "protected internal bool Announce(EventKind kind, string text, string recorded, bool interrupt)");
        Assert.Contains("_recordedAs = recorded;", announce, StringComparison.Ordinal);
        Assert.Contains("_recordedAs = null;", announce, StringComparison.Ordinal);
        var speak = SourceTexts.Member("src/AxKit.Forms/AxKitForm.Notices.cs", "internal bool Speak(string text, bool interrupt)");
        Assert.Contains("Recent.Add(RecentActionKind.Said, _recordedAs ?? text, DateTime.UtcNow);", speak, StringComparison.Ordinal);

        // Each place that says the line: the window's recorded word, or the view's own words, which are never recorded.
        var box = SourceTexts.Member("src/AxKit.Forms/AxKitTextBox.cs", "private void HandleCopyOrCut(ref Message m)");
        var view = SourceTexts.Member("src/AxKit.Forms/TranscriptView.cs", "private void CopySelection()");
        var details = SourceTexts.Member("src/AxKit.Forms/TextEditorForm.Viewer.cs", "private void CopyDetail()");
        Assert.Contains("public bool Announce(EventKind kind, string text, bool interrupt) => EventDoor.SayOn(kind, this, text, interrupt);", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "TranscriptView.cs")), StringComparison.Ordinal);
        Assert.Contains("Announce(EventKind.Done, CopySaid.Line(CopySaid.Copied, value, Sensitive), CopySaid.Copied, true);", details, StringComparison.Ordinal);
        foreach (var body in new[] { box, view, details })
        {
            Assert.DoesNotMatch(@"\bLog\.", body);
            Assert.DoesNotMatch(@"\bRecent\.", body);
        }

        // What the recent actions then hold is the word alone, never a word of the text.
        var recent = new AxKit.Core.RecentActions();
        var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        recent.Add(AxKit.Core.RecentActionKind.Said, AxKit.Core.CopySaid.Copied, now);
        recent.Add(AxKit.Core.RecentActionKind.Said, AxKit.Core.CopySaid.Cut, now);
        Assert.Equal([$"just now, said: {AxKit.Core.CopySaid.Copied}", $"just now, said: {AxKit.Core.CopySaid.Cut}"], recent.Lines(now));
    }

    [Fact]
    public void A_written_out_key_is_read_by_its_value()
    {
        Assert.Equal(BundleKeys.LineUp, KeysValue("Keys.Up | Keys.Control"));
        Assert.Equal(BundleKeys.ParagraphStart, KeysValue("Keys.Control | Keys.Prior"));
        Assert.Equal(BundleKeys.NewLineAfterParagraph, KeysValue("Keys.Alt | Keys.Enter"));
        Assert.Null(KeysValue("Keys.Control | Keys.Nothing"));
    }
}

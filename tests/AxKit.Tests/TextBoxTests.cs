using System.Text.RegularExpressions;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// Every edit control of the bundle is <c>AxKit.Forms/AxKitTextBox</c> (docs/axKit/SPEC.md AX-8.9), which has no
/// length cap and the bundle's page and paragraph keys built in, so that a new field gets them by being made and
/// nothing else. Read off the sources: a plain <c>TextBox</c> made in an app or the shared pieces fails here, and so
/// does a second subscription of <c>EditKeys.Handle</c>, which would move the caret twice.
/// </summary>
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
    /// "changed at the core element of the system"): no window makes a text control of another kind (a rich text box,
    /// a class of its own on <c>TextBoxBase</c>), and no file but the shared piece's own acts on the line, paragraph and
    /// new line keys or moves the view of a text without word wrap. A window that handled Ctrl+Up itself, as the
    /// conversation's view did until then, would give its text another meaning of the key.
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
        // The same keys written out (Keys.Control | Keys.Up), compared by value, not by name (the second look at K1,
        // L4); a key table (a file named ...Keys.cs) is KeyTests' to hold.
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

    [Fact]
    public void A_written_out_key_is_read_by_its_value()
    {
        Assert.Equal(BundleKeys.LineUp, KeysValue("Keys.Up | Keys.Control"));
        Assert.Equal(BundleKeys.ParagraphStart, KeysValue("Keys.Control | Keys.Prior"));
        Assert.Equal(BundleKeys.NewLineAfterParagraph, KeysValue("Keys.Alt | Keys.Enter"));
        Assert.Null(KeysValue("Keys.Control | Keys.Nothing"));
    }
}

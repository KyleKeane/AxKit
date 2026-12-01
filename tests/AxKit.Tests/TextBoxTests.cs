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

    [Fact]
    public void A_written_out_key_is_read_by_its_value()
    {
        Assert.Equal(BundleKeys.LineUp, KeysValue("Keys.Up | Keys.Control"));
        Assert.Equal(BundleKeys.ParagraphStart, KeysValue("Keys.Control | Keys.Prior"));
        Assert.Equal(BundleKeys.NewLineAfterParagraph, KeysValue("Keys.Alt | Keys.Enter"));
        Assert.Null(KeysValue("Keys.Control | Keys.Nothing"));
    }
}

using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// Security rule SR-81 on the windows' own path: a hidden field's text (a password) is read out to a program as
/// "protected", as NVDA reads it. The two places a program reads a window's text through are run here on real text
/// boxes, never shown: the value of a control (<c>WindowReading.ValueOf</c>, which a window's state, a list's row and
/// the automation channel read) and the text answer of axKit Tools (<c>McpChannel.TextAnswer</c>), which the channel's
/// text request gives its main text to, as its source is read for. The text typed into the boxes here is a test's
/// own and never appears in a failure: the assertions name the rule, not the answer.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class HiddenFieldTests
{
    private const string Rule = "Security rule SR-81: A hidden field's text (a password) is never read out to a program";

    /// <summary>The text typed into the hidden boxes: a test's own, never a real password.</summary>
    private const string Typed = "test-master-1";

    private static readonly Assembly Forms = typeof(AxKitForm).Assembly;

    private static string? ValueOf(Control control) =>
        (string?)Forms.GetType("AxKit.Forms.WindowReading", throwOnError: true)!.GetMethod("ValueOf", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [control]);

    private static string TextAnswer(TextBoxBase box) =>
        JsonSerializer.Serialize(Forms.GetType("AxKit.Forms.McpChannel", throwOnError: true)!.GetMethod("TextAnswer", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [box, null]));

    /// <summary>The two kinds of hidden box Windows Forms has: the system's password character, and a character of the window's own.</summary>
    private static IEnumerable<TextBox> HiddenBoxes() =>
    [
        new TextBox { UseSystemPasswordChar = true, Text = Typed, AccessibleName = "Master password" },
        new TextBox { PasswordChar = '*', Text = Typed, AccessibleName = "Master password" },
    ];

    [Fact]
    public void A_hidden_fields_value_is_read_as_protected()
    {
        foreach (var box in HiddenBoxes())
        {
            using (box)
            {
                Assert.True(ValueOf(box) == "protected", Rule + ": WindowReading.ValueOf gives a hidden field's text.");
            }
        }

        using var plain = new TextBox { Text = "plain words", AccessibleName = "Name" };
        Assert.Equal("plain words", ValueOf(plain));
    }

    [Fact]
    public void A_hidden_main_text_is_answered_to_axKit_Tools_as_protected()
    {
        foreach (var box in HiddenBoxes())
        {
            using (box)
            {
                var answer = TextAnswer(box);
                Assert.True(answer.Contains("\"text\":\"protected\"", StringComparison.Ordinal) && !answer.Contains(Typed, StringComparison.Ordinal), Rule + ": McpChannel.TextAnswer gives a hidden field's text.");
            }
        }

        using var plain = new TextBox { Multiline = true, Text = "plain words", AccessibleName = "Notes" };
        Assert.Contains("\"text\":\"plain words\"", TextAnswer(plain), StringComparison.Ordinal);

        // The channel's text request answers through it, its main text and the field in focus beside it never read whole.
        var text = Regex.Replace(SourceTexts.Member("src/AxKit.Forms/McpChannel.cs", "private object Text()", bodyOnly: true), @"//[^\n]*", string.Empty);
        Assert.True(text.Contains("return TextAnswer(box, field);", StringComparison.Ordinal) && !text.Contains(".Text", StringComparison.Ordinal) && text.Contains("WindowReading.IsSecret(focused) ? 0 : WindowReading.LogicalLine(focused)", StringComparison.Ordinal),
            Rule + ": McpChannel.Text answers otherwise than through TextAnswer.");
    }
}

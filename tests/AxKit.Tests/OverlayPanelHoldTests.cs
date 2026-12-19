using System.Reflection;
using System.Windows.Forms;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// A notice's rules for a key that answers (<see cref="OverlayPanel"/>, <see cref="KeyHold"/>; docs/axKit/SPEC.md
/// AX-6.4), on the panel itself with its buttons, a clock of the test's own and the key messages Windows sends
/// (<see cref="KeyMessages"/>). The panel stands in a form that is no window of its own, so nothing comes on screen;
/// the form is there because it is the window that presses its default button for Enter and its cancel button for
/// Escape, and does so for the keys with Shift as well: were the panel to look for the plain keys alone, Shift+Enter
/// and Shift+Escape would answer a notice inside its hold, and as repeats. Held where the keys are read, with Shift or
/// without, and once more where a button runs, whatever pressed it.
/// </summary>
[Trait("Holds", "answers")]
public sealed class OverlayPanelHoldTests : IDisposable
{
    /// <summary>A clock the test moves.</summary>
    private long _now = 100_000;

    /// <summary>How often a held press was heard.</summary>
    private int _heard;

    /// <summary>The texts of the buttons that ran, in order.</summary>
    private readonly List<string> _chosen = [];

    private readonly Form _window = new() { TopLevel = false };
    private readonly OverlayPanel _panel;

    public OverlayPanelHoldTests()
    {
        _panel = new OverlayPanel(() => _now, () => _heard++);
        _panel.Chosen += choice => _chosen.Add(choice.Text);
        _window.Controls.Add(_panel);
    }

    public void Dispose() => _window.Dispose();

    /// <summary>The notice in the panel as the window base shows it: the panel on view, Enter and Escape on its default and cancel buttons.</summary>
    private void Show(Notice notice)
    {
        _panel.Populate(notice);
        _panel.Visible = true;
        // No window of its own: it is parked, and nothing comes on screen.
        _window.Visible = true;
        _window.AcceptButton = _panel.DefaultButton;
        _window.CancelButton = _panel.CancelButton;
        Assert.NotEqual(0, _panel.Body.Handle);
    }

    /// <summary>A question of the window's own, whose buttons keep their letters (not one an AI's request shows).</summary>
    private static Notice Question() => new("Open the releases page?", "A new version is out.",
    [
        new OverlayChoice("&No", IsDefault: true, IsCancel: true),
        new OverlayChoice("&Open"),
    ]);

    private static Notice TwoWays() => Notice.Ask("Update", "A new version.", "&Install", () => { }, "&Later");

    private Button ButtonOf(string text) => AllControls(_panel).OfType<Button>().First(button => button.Text == text);

    private static IEnumerable<Control> AllControls(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(AllControls(child)));

    /// <summary>The gate: a button pressed by code, as a click, a letter with Alt or UI Automation's Invoke presses it, does nothing inside the hold, and is heard.</summary>
    [Fact]
    public void A_button_pressed_inside_the_hold_does_nothing_whatever_pressed_it()
    {
        Show(Question().ByItself());
        ButtonOf("&Open").PerformClick();
        ButtonOf("&No").PerformClick();
        _panel.PressDefault();
        _panel.PressMain();
        // The button's own letter, as the character Alt and the letter type.
        KeyMessages.Type(_panel.Body, 'o', alt: true);
        Assert.Empty(_chosen);
        Assert.Equal(5, _heard);

        _now += KeyHold.DefaultMs;
        ButtonOf("&Open").PerformClick();
        Assert.Equal(["&Open"], _chosen);
        Assert.Equal(5, _heard);
    }

    /// <summary>
    /// Shift+Enter and Shift+Escape, which the window takes for Enter and Escape. Inside the hold they answer nothing
    /// and are heard, as the plain keys; after it a press of either answers.
    /// </summary>
    [Theory]
    [InlineData(Keys.Enter, "&Install")]
    [InlineData(Keys.Shift | Keys.Enter, "&Install")]
    [InlineData(Keys.Escape, "&Later")]
    [InlineData(Keys.Shift | Keys.Escape, "&Later")]
    public void Enter_and_Escape_with_Shift_or_without_wait_for_the_hold(Keys key, string button)
    {
        Show(TwoWays().ByItself());
        Assert.True(KeyMessages.Press(_panel.Body, key));
        _now += KeyHold.DefaultMs - 1;
        Assert.True(KeyMessages.Press(_panel.Body, key));
        Assert.Empty(_chosen);
        Assert.Equal(2, _heard);

        _now += 1;
        KeyMessages.Press(_panel.Body, key);
        Assert.Equal([button], _chosen);
        Assert.Equal(2, _heard);
    }

    /// <summary>A repeat is not a press: none of the keys that answer does anything as the repeat of a key held down, held or not, and none is heard.</summary>
    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Shift | Keys.Enter)]
    [InlineData(Keys.Escape)]
    [InlineData(Keys.Shift | Keys.Escape)]
    [InlineData(Keys.Control | Keys.Enter)]
    [InlineData(Keys.Alt | Keys.I)]
    public void A_repeat_of_a_key_that_answers_never_answers_a_notice(Keys key)
    {
        Show(TwoWays().ByItself());
        for (var i = 0; i < 60; i++)
        {
            Assert.True(KeyMessages.Press(_panel.Body, key, repeat: true));
            _now += 33;
        }

        Assert.Empty(_chosen);
        Assert.Equal(0, _heard);

        // The same holds for a notice the user opened, which has no hold at all.
        Show(TwoWays().ByUser(defaultLosesNothing: "a test of a notice the user opened"));
        Assert.True(KeyMessages.Press(_panel.Body, key, repeat: true));
        Assert.Empty(_chosen);
    }

    /// <summary>Space on a button presses it, so it is held and its repeat is dropped; in the text it is no answer and is left alone.</summary>
    [Fact]
    public void Space_is_held_on_a_button_and_left_alone_in_the_text()
    {
        Show(TwoWays().ByItself());
        Assert.True(KeyMessages.Press(ButtonOf("&Install"), Keys.Space));
        Assert.Equal(1, _heard);
        Assert.False(KeyMessages.Press(_panel.Body, Keys.Space));
        Assert.Equal(1, _heard);
        _now += KeyHold.DefaultMs;
        Assert.True(KeyMessages.Press(ButtonOf("&Install"), Keys.Space, repeat: true));
        Assert.Empty(_chosen);
    }

    /// <summary>
    /// The hold counts again from when the focus comes back into the notice (R1): the window became the active one
    /// again, or the focus entered the panel from outside it. Only for a notice that arrived by itself.
    /// </summary>
    [Fact]
    public void A_notice_that_arrived_by_itself_holds_again_when_the_focus_comes_back()
    {
        Show(TwoWays().ByItself());
        _now += 60_000;
        KeyMessages.Press(_panel.Body, Keys.Enter, repeat: true);
        typeof(Control).GetMethod("OnEnter", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_panel, [EventArgs.Empty]);
        Assert.True(KeyMessages.Press(_panel.Body, Keys.Enter));
        Assert.Empty(_chosen);
        Assert.Equal(1, _heard);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Equal(["&Install"], _chosen);

        // A notice the user opened starts no hold when shown and none when the focus comes back.
        _chosen.Clear();
        _now += 60_000;
        Show(TwoWays().ByUser(defaultLosesNothing: "a test of a notice the user opened"));
        typeof(Control).GetMethod("OnEnter", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_panel, [EventArgs.Empty]);
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Equal(["&Install"], _chosen);
        Assert.Equal(1, _heard);
    }

    /// <summary>
    /// The notices that let what an AI asked through axKit Tools happen (docs/axKit/mcp.md MC-7.3): the question of a
    /// run, in its notice form, and <c>axkit_open</c>'s "Open axTask?". Their buttons carry no letter, so that no typed
    /// character answers them, Alt or not (a letter presses any other notice's button with Alt);
    /// Enter or Space on a button answers, after the hold. Any other notice keeps its letters
    /// (<see cref="A_button_pressed_inside_the_hold_does_nothing_whatever_pressed_it"/>).
    /// </summary>
    [Theory]
    [InlineData(AxKit.Core.Mcp.McpRun.YesButton, AxKit.Core.Mcp.McpRun.NoButton, 'y', 'n')]
    [InlineData(AxKit.Core.Mcp.McpRun.OpenButton, AxKit.Core.Mcp.McpRun.NotOpenButton, 'o', 'n')]
    public void No_typed_letter_answers_a_notice_that_lets_an_AIs_request_happen(string yesText, string noText, char yesLetter, char noLetter)
    {
        Assert.DoesNotContain('&', yesText);
        Assert.DoesNotContain('&', noText);
        Notice Asked() => new Notice("Run it?", "An AI assistant asks to run Save.",
        [
            new OverlayChoice(yesText, StaysOpen: true),
            new OverlayChoice(noText, IsDefault: true, IsCancel: true),
        ]).ByItself();
        Show(Asked());
        var no = ButtonOf(noText);
        var yes = ButtonOf(yesText);
        _now += KeyHold.DefaultMs;
        foreach (var control in new Control[] { no, yes, _panel.Body })
        {
            foreach (var letter in new[] { yesLetter, noLetter, char.ToUpperInvariant(yesLetter), '2' })
            {
                KeyMessages.Press(control, (Keys)char.ToUpperInvariant(letter));
                KeyMessages.Type(control, letter);
                KeyMessages.Press(control, Keys.Alt | (Keys)char.ToUpperInvariant(letter));
                KeyMessages.Type(control, letter, alt: true);
            }
        }

        Assert.Empty(_chosen);
        Assert.Equal(0, _heard);

        // The keys were live all along: Enter in the text answers with the default, No.
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Equal([noText], _chosen);

        // The one way left to say yes: Enter or Space on the Yes button, after the hold.
        foreach (var key in new[] { Keys.Enter, Keys.Space })
        {
            _chosen.Clear();
            _now += 60_000;
            Show(Asked());
            yes = ButtonOf(yesText);
            // The focus on Yes, as Tab takes it there: the window makes the button with the focus its default.
            _window.ActiveControl = yes;
            KeyMessages.Focus(yes);
            _now += KeyHold.DefaultMs;
            KeyMessages.Press(yes, key);
            if (key == Keys.Space)
            {
                KeyMessages.Release(yes, key);
            }

            Assert.Equal([yesText], _chosen);
        }
    }

    /// <summary>The window shows those notices with these buttons and no others: no button of the window's part of axKit Tools carries a letter.</summary>
    [Fact]
    public void The_window_builds_those_notices_from_the_letterless_buttons()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        foreach (var button in new[] { "McpRun.YesButton", "McpRun.NoButton", "McpRun.OpenButton", "McpRun.NotOpenButton" })
        {
            Assert.Contains("new OverlayChoice(" + button, source, StringComparison.Ordinal);
        }

        Assert.DoesNotMatch(@"new OverlayChoice\(\s*""", source);
        var report = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "ReportFlow.cs"));
        Assert.Contains("drafter is null ? \"&Send\" : McpReport.DraftSendButton", report, StringComparison.Ordinal);
        Assert.DoesNotContain('&', AxKit.Core.Mcp.McpReport.DraftSendButton);
    }

    /// <summary>
    /// A letter presses a notice's button only with Alt (docs/axKit/SPEC.md AX-6.4): with the focus on a button or on
    /// the check box, a plain letter that is a button's letter presses
    /// nothing, where Windows would press that button; in the text field it is typed, as ever; with Alt it presses the
    /// button from wherever the focus is in the notice.
    /// </summary>
    [Fact]
    public void A_letter_presses_a_notices_button_only_with_Alt()
    {
        Show((Question() with { Consent = "I understand" }).ByUser());
        var no = ButtonOf("&No");
        var box = AllControls(_panel).OfType<CheckBox>().Single();
        foreach (var control in new Control[] { no, ButtonOf("&Open"), box })
        {
            foreach (var letter in new[] { 'o', 'O', 'n', 'N' })
            {
                KeyMessages.Type(control, letter);
            }
        }

        Assert.Empty(_chosen);
        Assert.Equal(0, _heard);

        // In a field the letter is typed: the field's own character, never a button's.
        Show(TwoWays() with { Input = new OverlayInput("Name", "Name", string.Empty, "Type something first") });
        var field = AllControls(_panel).OfType<TextBox>().Single(text => text.AccessibleName == "Name");
        _now += KeyHold.DefaultMs;
        KeyMessages.Type(field, 'l');
        Assert.Equal("l", _panel.InputText);
        Assert.Empty(_chosen);

        // With Alt the letter presses its button, from a button and from the field alike.
        KeyMessages.Type(field, 'l', alt: true);
        Assert.Equal(["&Later"], _chosen);
        _chosen.Clear();
        KeyMessages.Type(ButtonOf("&Later"), 'i', alt: true);
        Assert.Equal(["&Install"], _chosen);

        // The character after its key down: the key down's Alt counts when the keyboard's state no longer holds it
        // (a key the window scripts post), and a key down without Alt leaves its character a plain one.
        _chosen.Clear();
        Show(TwoWays().ByUser(defaultLosesNothing: "a test of a notice the user opened"));
        var later = ButtonOf("&Later");
        KeyMessages.Press(later, Keys.I);
        KeyMessages.Type(later, 'i');
        Assert.Empty(_chosen);
        KeyMessages.Press(later, Keys.Alt | Keys.I);
        KeyMessages.Type(later, 'i');
        Assert.Equal(["&Install"], _chosen);
    }

    /// <summary>A letter the notice gives a meaning (axChatCloud's side answer: c copies) is heard and not asked about while the hold runs, and never asked about as a repeat.</summary>
    [Fact]
    public void A_letter_of_the_notices_own_waits_for_the_hold_and_never_repeats()
    {
        var letters = new List<char>();
        Show((Notice.Plain("Side answer", "Forty-two.") with
        {
            Letter = letter =>
            {
                letters.Add(letter);
                return letter == 'c';
            },
        }).ByItself());
        KeyMessages.Press(_panel.Body, Keys.C);
        Assert.Empty(letters);
        Assert.Equal(1, _heard);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(_panel.Body, Keys.C, repeat: true);
        Assert.Empty(letters);
        KeyMessages.Press(_panel.Body, Keys.C);
        Assert.Equal(['c'], letters);
        Assert.Equal(1, _heard);
    }

    /// <summary>
    /// Whether a notice arrived by itself (its chime) cannot be handed a value worked out: the one way to say it is
    /// <see cref="Notice.ByItself"/>, the property has no setter a caller can reach, and no file of the sources writes
    /// it. Were it worked out from whether the user had acted lately or had asked for the check, a notice that came by
    /// itself just after the user's own key would have no hold. The hold is every notice's but one the user opened
    /// (<see cref="NoticeHoldTests"/>).
    /// </summary>
    [Fact]
    public void Whether_a_notice_holds_is_never_a_value_worked_out()
    {
        var property = typeof(Notice).GetProperty(nameof(Notice.Unprompted))!;
        Assert.False(property.SetMethod?.IsPublic ?? false, "Notice.Unprompted can be set by a caller again: the hold of a notice must not be a value worked out.");
        Assert.False(new Notice("t", "x", [OverlayChoice.Close]).Unprompted);
        Assert.True(Notice.Plain("t", "x").ByItself().Unprompted);
        // Whatever is changed about a notice afterwards, the chime included, it stays one that arrived by itself.
        Assert.True((Notice.Plain("t", "x").ByItself() with { Silent = true }).Unprompted);

        var root = SourceTexts.RepositoryRoot();
        var writers = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.EndsWith("OverlayPanel.cs", StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(file).Contains("Unprompted =", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file));
        Assert.Empty(writers);
    }

    /// <summary>
    /// A run through axKit Tools fills a notice's field with its text through <c>Fill</c>, which is
    /// <see cref="OverlayPanel.SetInputText"/> and then the default button: the text replaces what the field opened
    /// with (axFile's path fields open holding the folder shown, AF-3.3, AF-4.13), never lands after it, and the caret
    /// is at its end.
    /// </summary>
    [Fact]
    public void A_text_put_in_the_field_replaces_what_it_opened_with()
    {
        Show(new Notice("Move to folder", "x", [new OverlayChoice("&Move", IsDefault: true), new OverlayChoice("&Cancel", IsCancel: true)])
        {
            Input = new OverlayInput("Folder:", "Folder", @"C:\here\", "Type a name"),
        }.ByUser());
        Assert.Equal(@"C:\here\", _panel.InputText);
        _panel.SetInputText(@"D:\there");
        Assert.Equal(@"D:\there", _panel.InputText);
        Assert.Equal(@"D:\there".Length, _panel.InputCaret);
        var fill = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "OverlayPanel.cs"));
        var at = fill.IndexOf("internal void Fill(string text)", StringComparison.Ordinal);
        Assert.True(at >= 0, "OverlayPanel.Fill is gone: the fill of a run's text is no longer held here.");
        Assert.Contains("SetInputText(text);", fill[at..Math.Min(fill.Length, at + 200)], StringComparison.Ordinal);
    }
}

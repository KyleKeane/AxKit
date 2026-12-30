using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// A sentence with named holes (<see cref="TextHoles"/>): every hole filled in one pass, nothing that comes in read
/// for holes, a hole without its value never shown; and the first sentences filled by it, the F1 text's that take
/// the app's name, word for word as they stood before (2026-12-30).
/// </summary>
public sealed class TextHolesTests
{
    [Theory]
    [InlineData("no hole at all", "no hole at all")]
    [InlineData("{app}'s list, in place of {where}", "axThing's list, in place of the text")]
    [InlineData("{app} and {app} again}", "axThing and axThing again}")]
    [InlineData("{where}{app}", "the textaxThing")]
    public void Every_hole_takes_the_value_of_its_name(string sentence, string expected)
    {
        Assert.Equal(expected, TextHoles.Fill(sentence, ("app", "axThing"), ("where", "the text")));
    }

    [Fact]
    public void A_value_with_a_brace_is_not_read_for_holes()
    {
        Assert.Equal("{where} in {app} {", TextHoles.Fill("{app} in {where}", ("app", "{where}"), ("where", "{app} {")));
    }

    [Theory]
    [InlineData("{ap}'s list")]
    [InlineData("{app} in {where}")]
    [InlineData("{app }'s list")]
    [InlineData("{}")]
    [InlineData("{app}'s list {app")]
    public void A_hole_without_its_value_fails(string sentence)
    {
        Assert.Throws<ArgumentException>(() => TextHoles.Fill(sentence, ("app", "axThing")));
    }

    /// <summary>
    /// The section for a name that is no app's is compared line by line in <see cref="BundleHelpTests"/>. An app's is
    /// that text with its name, an access layer's with its one line more, and the sentences that take the name are
    /// the words of before.
    /// </summary>
    [Theory]
    [InlineData("axCalc", "")]
    [InlineData("axPass", "axPass, access layer for KeePassXC: axPass only shows what KeePassXC does and passes your commands to it; KeePassXC does the work under its maker's terms, which are yours to follow. Help, About, Licence has the reminders\r\n")]
    public void The_F1_sentences_that_take_the_apps_name_are_the_words_of_before(string app, string layerLine)
    {
        const string lineBefore = "In this text: h and Shift+H move by heading, 1 to 6 by level. Ctrl+F finds, F3 and Shift+F3 the next and the previous match\r\n";
        var section = BundleHelp.Section(app, ["A line of the app's"]);
        Assert.Equal(BundleHelp.Section("axThing", ["A line of the app's"]).Replace("axThing", app, StringComparison.Ordinal).Replace(lineBefore, lineBefore + layerLine, StringComparison.Ordinal), section);
        Assert.Contains("\r\n  How to do a task: Help, User guide is " + app + "'s guide; with AI help on, Ask about this window answers from the steps of " + app + "'s tasks.\r\n", section);
        Assert.Contains("\r\n  Alt: the menu. Alt+F4: close " + app + "\r\n", section);
        Assert.Equal(
            "\r\n\r\n## Notices\r\n  " + app + "'s questions, errors and help texts appear inside the window, in place of the panes.\r\n  Tab moves between the text, a field and the buttons. Enter chooses the main button. Escape closes the notice. In a notice's text, h, 1 to 6 and Ctrl+F work as in this one",
            BundleHelp.NoticesSection(app, "the panes"));
    }
}

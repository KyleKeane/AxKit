using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>The text form of the hand-over between a starting process and an app's open window (docs/axMedia/SPEC.md AM-1.3).</summary>
public sealed class AppMessageTests
{
    [Fact]
    public void The_verb_and_the_paths_go_round_as_lines()
    {
        var text = AppMessage.Format(AppMessage.Play, [@"C:\Music\Dune\01 One.mp3", @"C:\Music\Dune\02 Two.mp3"]);
        Assert.Equal("play\nC:\\Music\\Dune\\01 One.mp3\nC:\\Music\\Dune\\02 Two.mp3", text);
        var message = AppMessage.Parse(text)!;
        Assert.Equal(AppMessage.Play, message.Verb);
        Assert.Equal([@"C:\Music\Dune\01 One.mp3", @"C:\Music\Dune\02 Two.mp3"], message.Paths);
    }

    [Fact]
    public void A_message_carries_whether_its_sender_was_started_for_a_tool_and_one_without_the_mark_is_not()
    {
        // MC-7.0: the window that takes the paths of a start for a run through axKit Tools remembers none of them.
        var text = AppMessage.Format(AppMessage.Play, [@"C:\Music\Dune"], forTool: true);
        Assert.Equal("play " + AppMessage.ForToolMark + "\nC:\\Music\\Dune", text);
        var marked = AppMessage.Parse(text)!;
        Assert.Equal(AppMessage.Play, marked.Verb);
        Assert.Equal([@"C:\Music\Dune"], marked.Paths);
        Assert.True(marked.ForTool);

        var open = AppMessage.Parse(AppMessage.Format(AppMessage.Open, [@"C:\notes.md"], forTool: true) + "\r\n\0")!;
        Assert.Equal((AppMessage.Open, true), (open.Verb, open.ForTool));

        // The user's own start, and a message of an older version, which has no mark: not for a tool.
        Assert.Equal("open\nC:\\notes.md", AppMessage.Format(AppMessage.Open, [@"C:\notes.md"], forTool: false));
        Assert.False(AppMessage.Parse(AppMessage.Format(AppMessage.Open, [@"C:\notes.md"], forTool: false))!.ForTool);
        Assert.False(AppMessage.Parse("add\nC:\\Music\\Dune")!.ForTool);
        Assert.False(AppMessage.Parse(AppMessage.Format(AppMessage.Add, []))!.ForTool);
        // The mark is the word after the verb alone, never a path.
        Assert.False(AppMessage.Parse("open\n" + AppMessage.ForToolMark)!.ForTool);
    }

    [Theory]
    [InlineData(AppMessage.Play, true)]
    [InlineData(AppMessage.Add, true)]
    [InlineData(AppMessage.Open, true)]
    [InlineData(AppMessage.Show, false)]
    [InlineData(AppMessage.Message, false)]
    [InlineData(AppMessage.Selection, false)]
    [InlineData(AppMessage.End, false)]
    [InlineData(AppMessage.Said, false)]
    [InlineData(AppMessage.Door, false)]
    public void Only_a_verb_that_hands_over_a_place_carries_the_mark(string verb, bool carries)
    {
        // A window of an earlier version knows no mark: a verb that hands over nothing to remember never carries it.
        Assert.Equal(carries, AppMessage.CarriesPlace(verb));
        var text = AppMessage.Format(verb, ["one line"], forTool: true);
        Assert.Equal(carries ? verb + " " + AppMessage.ForToolMark + "\none line" : verb + "\none line", text);
        Assert.Equal((verb, carries), (AppMessage.Parse(text)!.Verb, AppMessage.Parse(text)!.ForTool));
    }

    [Fact]
    public void A_message_may_have_no_paths_and_tolerates_line_ends_and_the_terminator()
    {
        var add = AppMessage.Parse("add")!;
        Assert.Equal(AppMessage.Add, add.Verb);
        Assert.Empty(add.Paths);
        var open = AppMessage.Parse("open\r\nC:\\notes.md\r\n\0")!;
        Assert.Equal(AppMessage.Open, open.Verb);
        Assert.Equal([@"C:\notes.md"], open.Paths);
        Assert.Null(AppMessage.Parse(string.Empty));
        Assert.Null(AppMessage.Parse("\n\nC:\\x"));
    }

    [Fact]
    public void A_play_or_an_open_takes_the_focus_and_an_add_does_not()
    {
        Assert.True(AppMessage.TakesFocus(AppMessage.Play));
        Assert.True(AppMessage.TakesFocus(AppMessage.Open));
        Assert.False(AppMessage.TakesFocus(AppMessage.Add));
        // A window that hides on closing (axChatCloud FR-9.6): "show" brings it to the front, and so may "end", which asks before anything is lost.
        Assert.True(AppMessage.TakesFocus(AppMessage.Show));
        Assert.True(AppMessage.TakesFocus(AppMessage.End));
        var show = AppMessage.Parse(AppMessage.Format(AppMessage.Show, []));
        Assert.Equal("show", show?.Verb);
        Assert.Empty(show!.Paths);
    }

    /// <summary>The receiving window's check of a hand-over's sender: it must name a window, and that window must be in reach of this test run; which program file sent it is not asked.</summary>
    [Fact]
    public void A_hand_over_is_taken_only_from_a_sender_that_names_a_window_in_reach()
    {
        Assert.Null(AppMessage.SenderRefusal(namesWindow: true, windowInReach: true));
        Assert.Equal("the hand-over names no sending window", AppMessage.SenderRefusal(namesWindow: false, windowInReach: false));
        Assert.Equal("the hand-over's sending window is not of this test run", AppMessage.SenderRefusal(namesWindow: true, windowInReach: false));
    }

    /// <summary>The window a hand-over goes to, from lists of the test's own: no window of the computer is listed or reached.</summary>
    [Fact]
    public void Nothing_is_sent_to_an_app_that_is_not_in_the_bundle_or_has_no_window()
    {
        // A name that is no app of the bundle: the windows are not even listed.
        Assert.Equal((nint)0, AppMessage.NewestWindow("AxNothing", () => throw new InvalidOperationException("listed")));
        Assert.Equal((nint)0, AppMessage.NewestWindow("axPreview", () => []));
        Assert.Equal((nint)0, AppMessage.NewestWindow("axPreview", () => [new AxKitWindow(7, @"notes.md, axDown, C:\work\notes.md")]));
        // The app's newest window, the first in Z order, whatever lies above it.
        IReadOnlyList<AxKitWindow> open =
        [
            new AxKitWindow(7, @"notes.md, axDown, C:\work\notes.md"),
            new AxKitWindow(8, @"a.png, axPreview, C:\work\a.png"),
            new AxKitWindow(9, @"b.png, axPreview, C:\work\b.png"),
        ];
        Assert.Equal((nint)8, AppMessage.NewestWindow("axPreview", () => open));
    }
}

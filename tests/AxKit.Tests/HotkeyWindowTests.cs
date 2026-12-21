using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The hotkey window's decisions (docs/axStart/SPEC.md AS-1.1, AS-3.5, docs/axKit/mcp.md MC-4.6), by table: what it
/// does as another program comes to the front, whether it lies on top of every program, and which presses that waited
/// for the window it answers. HotkeyForm calls them
/// (SensitiveDoorTests reads that in the source).
/// </summary>
public sealed class HotkeyWindowTests
{
    [Theory]
    // Hidden: nothing, whatever else holds.
    [InlineData(false, false, false, AnotherProgramInFront.Nothing)]
    [InlineData(false, true, false, AnotherProgramInFront.Nothing)]
    [InlineData(false, false, true, AnotherProgramInFront.Nothing)]
    [InlineData(false, true, true, AnotherProgramInFront.Nothing)]
    // Shown, nothing open: it hides, as the Start menu does.
    [InlineData(true, false, false, AnotherProgramInFront.Hide)]
    // A notice of its own keeps it, and nothing else happens.
    [InlineData(true, true, false, AnotherProgramInFront.Nothing)]
    // The door open keeps it up, notice or none, and the program in front is remembered (CP-D3).
    [InlineData(true, false, true, AnotherProgramInFront.KeepUp)]
    [InlineData(true, true, true, AnotherProgramInFront.KeepUp)]
    public void Another_program_in_front_hides_the_window_only_when_nothing_keeps_it(bool visible, bool noticeOpen, bool doorOpen, AnotherProgramInFront expected)
    {
        Assert.Equal(expected, HotkeyWindow.WhenAnotherProgramIsInFront(visible, noticeOpen, doorOpen));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void The_window_is_on_top_of_every_program_only_while_its_door_is_closed(bool doorOpen, bool onTop)
    {
        Assert.Equal(onTop, HotkeyWindow.OnTop(doorOpen));
    }

    // AS-1.1: the presses of the keys that came before the window was ready, by their ids; the window's own key is 1,
    // the keys beside it 2 and on, as HotkeyForm numbers them.
    private const int Own = 1;

    [Theory]
    // Nothing pressed: nothing answered.
    [InlineData(new int[0], false, new int[0])]
    // One press of the window's own key after a hidden start: one showing.
    [InlineData(new[] { Own }, false, new[] { Own })]
    // Two presses: one showing, not a showing and a hide.
    [InlineData(new[] { Own, Own }, false, new[] { Own })]
    [InlineData(new[] { Own, Own, Own }, false, new[] { Own })]
    // The start shows the window itself: the own key's press would only hide it, and is not answered.
    [InlineData(new[] { Own }, true, new int[0])]
    [InlineData(new[] { Own, Own }, true, new int[0])]
    // A key beside the window's own is answered once, whether the start shows the window or not.
    [InlineData(new[] { 2, 2 }, false, new[] { 2 })]
    [InlineData(new[] { 2 }, true, new[] { 2 })]
    // Each key once, in the order it was first pressed.
    [InlineData(new[] { 3, Own, 2, Own, 3 }, false, new[] { 3, Own, 2 })]
    [InlineData(new[] { 3, Own, 2, Own, 3 }, true, new[] { 3, 2 })]
    public void A_press_that_waited_for_the_window_is_answered_once(int[] pressed, bool startShows, int[] answered)
    {
        Assert.Equal(answered, HotkeyWindow.WaitedPresses(pressed, Own, startShows));
    }
}

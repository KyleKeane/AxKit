using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The hotkey window's two decisions (docs/axStart/SPEC.md AS-3.5, docs/axKit/mcp.md MC-4.6; the closing look at
/// 322f76d5, M1), by table: what it does as another program comes to the front, and whether it lies on top of every
/// program. HotkeyForm calls them (SensitiveDoorTests reads that in the source).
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
}

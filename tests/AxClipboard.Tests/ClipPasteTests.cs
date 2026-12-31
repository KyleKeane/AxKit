using AxClipboard.Core;

namespace AxClipboard.Tests;

/// <summary>The decision before a paste (docs/axClipboard/SPEC.md CP-4.1, CP-D3): Ctrl+V only into the window the user came from.</summary>
public sealed class ClipPasteTests
{
    [Theory]
    [InlineData(0x1234, 0x1234, true)]
    [InlineData(0x1234, 0x5678, false)]
    [InlineData(0x1234, 0, false)]
    [InlineData(0, 0, false)]
    [InlineData(0, 0x5678, false)]
    public void Ctrl_V_goes_only_to_the_window_the_user_came_from(long cameFrom, long inFront, bool sends) =>
        Assert.Equal(sends, ClipPaste.SendsCtrlV((nint)cameFrom, (nint)inFront));
}

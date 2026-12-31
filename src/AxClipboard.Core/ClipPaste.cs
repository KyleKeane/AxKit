namespace AxClipboard.Core;

/// <summary>
/// The decision before a paste (SPEC.md CP-4.1, CP-D3): once the window has hidden and its pause has passed, Ctrl+V is
/// sent only when the window the user came from is the one in front; otherwise nothing is typed and the text waits on
/// the clipboard. Pure: the two window handles come in.
/// </summary>
public static class ClipPaste
{
    /// <summary>
    /// Whether Ctrl+V is sent: <paramref name="cameFrom"/>, the window in front when axClipboard was shown (none is 0),
    /// is <paramref name="inFront"/>, the window in front now. No window to come back to sends nothing.
    /// </summary>
    public static bool SendsCtrlV(nint cameFrom, nint inFront) => cameFrom != 0 && inFront == cameFrom;
}

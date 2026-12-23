using AxKit.Forms;

namespace AxPreview;

/// <summary>
/// axPreview's window-specific keys (SPEC.md AP-3.2; bundle AX-8). The viewer's keys of the shell (new window, open,
/// reload, the clipboard's picture, edit in the editor, go to line, word wrap, the line number, the Details list's
/// copy and open) are
/// <c>AxKit.Forms.EditorKeys.Viewer</c>; the navigation letters are axDown's (docs/axDown/SPEC.md §9),
/// <c>AxKit.Forms.MarkdownKeys</c>, so that a file read here and edited there is under the same keys (G2);
/// <see cref="All"/> includes both. The bundle-wide keys (F1, find, Ctrl+S, text size, the controls) are
/// <c>AxKit.Forms.BundleKeys</c>.
/// </summary>
public static class AxPreviewKeys
{
    /// <summary>Every key of the window with its name, the shell's viewer keys first, for the collision test and the F1 text.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All = [..EditorKeys.Viewer, ..MarkdownKeys.Named];

    /// <summary>The navigation keys as pairs, one per kind, for the shell.</summary>
    public static IReadOnlyList<TextJump> Jumps => MarkdownKeys.Jumps;
}

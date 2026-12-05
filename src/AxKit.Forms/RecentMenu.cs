using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The "Open recent …" submenu every window has (axChatCloud FR-8.1, axDown AD-4.1, axGIT AG-6.1; the Window menu's
/// shape, AX-9.5): the paths that still exist as "1. name (path)", with the number as the mnemonic, or one enabled
/// item that says there are none, since a disabled item is skipped by the keyboard and NVDA would read nothing.
/// </summary>
public static class RecentMenu
{
    /// <param name="paths">Newest first; those on a local drive that do not exist any more are left out (a path on a share is listed without the check, which could wait for the network, <see cref="LocalPaths"/>).</param>
    /// <param name="exists">Whether a path is still there: <see cref="File.Exists"/> for files, <see cref="Directory.Exists"/> for folders.</param>
    /// <param name="name">The short name shown before the path.</param>
    /// <param name="mark">What choosing an item does, for the AI tools: open for a file or folder shown; act where it starts a program (a console's folder, which starts Claude Code or a shell again, MC-3.1).</param>
    /// <param name="noneLabel">The one item when nothing is left, with its mnemonic ("&amp;No recent files").</param>
    public static void Fill(ToolStripMenuItem menu, IEnumerable<string> paths, Func<string, bool> exists, Func<string, string> name, string noneLabel, CommandMark mark, Action<string> open) =>
        FillItems(menu, [.. paths.Where(path => LocalPaths.ExistsQuickly(path, exists))], target => $"{name(target)} ({target})", noneLabel, mark, open);

    /// <summary>
    /// <see cref="Fill"/> for names that are no paths (axChatLocal's saved connections, CH-2.1): each as "1. name", in
    /// the order given, nothing left out, or the one item that says there are none.
    /// </summary>
    public static void FillNames(ToolStripMenuItem menu, IReadOnlyList<string> names, string noneLabel, CommandMark mark, Action<string> open) =>
        FillItems(menu, names, name => name, noneLabel, mark, open);

    /// <summary>The submenu's items, "1. label" with the number as the mnemonic and an ampersand of the label doubled (<see cref="AxKitWindows.Label"/>), each choosing its target.</summary>
    private static void FillItems(ToolStripMenuItem menu, IReadOnlyList<string> targets, Func<string, string> label, string noneLabel, CommandMark mark, Action<string> open)
    {
        menu.DropDownItems.Clear();
        for (var i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            // What choosing one does is the caller's to say (docs/axKit/app-kit.md AK-2.5): open for a file or folder shown,
            menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem(AxKitWindows.Label(i, label(target)), null, (_, _) => open(target)), mark));
        }

        NoneWhenEmpty(menu, noneLabel);
    }

    /// <summary><see cref="Fill"/> for the folders of a recent list: Directory.Exists and the folder's name (<see cref="PathName.Of"/>).</summary>
    public static void FillFolders(ToolStripMenuItem menu, IEnumerable<string> folders, string noneLabel, CommandMark mark, Action<string> open) =>
        Fill(menu, folders, Directory.Exists, PathName.Of, noneLabel, mark, open);

    /// <summary>
    /// An empty submenu gets one item that says so and does nothing, enabled (AX-9.5): WinForms skips disabled items
    /// when the keyboard moves through a menu, so a submenu of only a disabled "(none)" opened with nothing selected
    /// and left the screen reader with nothing to read. The Window menu's lists use it too.
    /// </summary>
    public static void NoneWhenEmpty(ToolStripMenuItem menu, string text)
    {
        if (menu.DropDownItems.Count == 0)
        {
            // Says only that the list is empty: no entry for the palette or the AI tools, which would run nothing.
            menu.DropDownItems.Add(CommandPalette.NoEntry(new ToolStripMenuItem(text)));
        }
    }
}

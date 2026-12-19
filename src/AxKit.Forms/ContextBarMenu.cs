using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The bar's Context menu (docs/axKit/SPEC.md AX-9.11, B-19): what acts on the thing the user is on, its items those
/// of the window's menu for that thing (axTask's List, Item or Field; axProcess's Process, Service or Startup by
/// view). The window builds those menus, never places them on the bar, and hands them here;
/// <see cref="Fill"/> moves the items of the one <c>current</c> names into Context and puts the ones shown before back
/// into their own menu. Those menus stay off the bar and disabled, so that an item held there is never offered: every
/// reader reads the bar alone (<see cref="CommandPalette.Entries"/>), which refreshes Context first. Context refreshes
/// as it opens, as the palette reads it and as it is read through axKit Tools, so that it always follows the focus. It is never
/// empty: with nothing to act on it holds one enabled item that says so.
///
/// Context acts on what the keys act on (AX-8.16; the maintainer's word of 2026-12-19): while rows are selected its
/// first line says so ("3 selected entries", <see cref="Selected"/>), made as the line for nothing to act on is, and an
/// item for one row alone (<see cref="CommandPalette.ForOneRow"/>) is there and unavailable.
/// </summary>
public sealed class ContextBarMenu
{
    /// <summary>The letter of Context on the bar (C), for Shift+F10, the Applications key and a right click.</summary>
    public const char Letter = 'C';

    private readonly Func<ToolStripMenuItem?> _current;
    private readonly Func<string> _nothingText;

    /// <summary>The menu that holds Context's one item while there is nothing to act on.</summary>
    private readonly ToolStripMenuItem _nothing = new() { Enabled = false };

    private readonly ToolStripMenuItem _nothingItem;

    /// <summary>The menu whose items Context holds now; null before the first fill.</summary>
    private ToolStripMenuItem? _shown;

    /// <param name="current">The menu for what the user is on now, one of <paramref name="menus"/>; null for nothing to act on.</param>
    /// <param name="nothing">What Context's one item says then, and says again when chosen: "Nothing selected".</param>
    /// <param name="say">The window's announcement, for that item.</param>
    /// <param name="menus">Every menu whose items Context may hold; none of them is placed on the bar.</param>
    public ContextBarMenu(Func<ToolStripMenuItem?> current, Func<string> nothing, Action<string> say, params ToolStripMenuItem[] menus)
    {
        _current = current;
        _nothingText = nothing;
        foreach (var menu in menus)
        {
            // Off the bar and disabled: nothing reads or opens it, only Context, which takes its items.
            menu.Enabled = false;
        }

        // Says only that there is nothing to act on.
        _nothingItem = CommandPalette.Marked(new ToolStripMenuItem(string.Empty, null, (_, _) => say(nothing())), CommandMark.Read);
        _nothing.DropDownItems.Add(_nothingItem);
        // Says only what Context acts on while rows are selected; made as the line above is, so that it is read first.
        _selectedItem = CommandPalette.Marked(new ToolStripMenuItem(string.Empty, null, (_, _) => say(_selectedText ?? string.Empty)), CommandMark.Read);
        Menu = CommandPalette.RefreshedOnOpening(new ToolStripMenuItem("&Context"), Fill);
        Fill();
    }

    /// <summary>The bar's Context menu.</summary>
    public ToolStripMenuItem Menu { get; }

    /// <summary>
    /// Context's first line while rows are selected ("3 selected entries"), null otherwise; while it is not null an
    /// item for one row alone is unavailable. None by default: a window without a selection.
    /// </summary>
    public Func<string?>? Selected { get; init; }

    /// <summary>The first line while rows are selected, and the separator under it.</summary>
    private readonly ToolStripMenuItem _selectedItem;

    private readonly ToolStripSeparator _selectedSeparator = new();

    /// <summary>What the first line says now; null while it is not shown.</summary>
    private string? _selectedText;

    /// <summary>
    /// The items of the menu for what the user is on moved into Context, those shown before put back (nothing moves
    /// when it is the same menu); then the first line for selected rows, and the items for one row alone available
    /// only while there is none.
    /// </summary>
    public void Fill()
    {
        var current = _current() ?? _nothing;
        _nothingItem.Text = "&" + _nothingText();
        Menu.DropDownItems.Remove(_selectedItem);
        Menu.DropDownItems.Remove(_selectedSeparator);
        if (!ReferenceEquals(current, _shown))
        {
            var shownItems = Menu.DropDownItems.Cast<ToolStripItem>().ToArray();
            _shown?.DropDownItems.AddRange(shownItems);
            Menu.DropDownItems.AddRange(current.DropDownItems.Cast<ToolStripItem>().ToArray());
            _shown = current;
        }

        _selectedText = ReferenceEquals(current, _nothing) ? null : Selected?.Invoke();
        foreach (var item in Menu.DropDownItems.OfType<ToolStripMenuItem>().Where(CommandPalette.IsForOneRow))
        {
            item.Enabled = _selectedText is null;
        }

        if (_selectedText is not null)
        {
            _selectedItem.Text = "&" + _selectedText;
            Menu.DropDownItems.Insert(0, _selectedSeparator);
            Menu.DropDownItems.Insert(0, _selectedItem);
        }
    }
}

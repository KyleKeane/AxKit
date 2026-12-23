using System.Runtime.CompilerServices;
using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The window's menu bar as every reader takes it (docs/axKit/app-kit.md AK-2.5, docs/axKit/SPEC.md AX-10): the entries
/// the command palette, axKit Tools and the automated checks all read, and what each menu item says of itself for
/// them. The notice and its keys are the window base's (<see cref="AxKitForm"/>); the lines and the search are
/// <see cref="Palette"/>, tested.
///
/// What an item says of itself is one record per item (<see cref="ItemInfo"/>), kept beside the item and never in its
/// Tag: its mark, whether it is withheld from axKit Tools, whether it is no entry at all, what refreshes it before
/// it is read, and the key it shows as a value (<see cref="Keyed"/>, docs/axKit/user-workflows.md WF-2.1). In the
/// Tag, a second refresh would replace the first.
/// </summary>
public static class CommandPalette
{
    /// <summary>The keys in the palette's field (AX-10.4), which act there only, as axStart's do in its field.</summary>
    public const Keys NextMatch = Keys.Down;

    public const Keys PreviousMatch = Keys.Up;
    public const Keys FirstMatch = Keys.Control | Keys.Home;
    public const Keys LastMatch = Keys.Control | Keys.End;

    /// <summary>
    /// One item of the menu bar as every reader takes it (AK-2.5). <paramref name="Path"/> is the menus from the bar
    /// down ("Session", "Open recent file"). An entry is known by its name and its menus: the item itself may be made
    /// again whenever its menu is refreshed, so a reader that acts later finds the entry again (<see cref="Find"/>).
    /// </summary>
    public sealed record MenuEntry(ToolStripMenuItem Item, string Name, IReadOnlyList<string> Path, string? Key, bool Checked)
    {
        /// <summary>The menus as one text, "Session, Open recent file", as the palette and axKit Tools name them.</summary>
        public string Menu => string.Join(", ", Path);

        /// <summary>The item's key as a value (<see cref="KeyOf"/>), beside <see cref="Key"/>, the text the menu shows; none for an item that only shows a text.</summary>
        public Keys KeyData => KeyOf(Item);
    }

    /// <summary>What one menu item says of itself for the readers.</summary>
    private sealed class ItemInfo
    {
        /// <summary>What choosing it does beyond reading; null when nobody said, which axKit Tools take as act.</summary>
        public CommandMark? Mark { get; set; }

        /// <summary>Why it is never offered to axKit Tools, nor anything under it (AK-2.6, exception 3); null for an item they may see.</summary>
        public WithheldReason? Withheld { get; set; }

        /// <summary>The text the item takes (<see cref="TakingText"/>).</summary>
        public TextTaken Text { get; set; }

        /// <summary>No entry, nor anything under it: a list slow to fill, or the line that says a list is empty.</summary>
        public bool NoEntry { get; set; }

        /// <summary>What makes the menu's items current, run before it is read, in the order they were attached.</summary>
        public List<Action> Refreshes { get; } = [];

        /// <summary>The key the item shows, as a value; none when nobody gave one (<see cref="Keyed"/>).</summary>
        public Keys Key { get; set; }

        /// <summary>What the item carries when it runs, in words and raw, read at the moment of asking (<see cref="Carrying"/>); null when it carries nothing past its target.</summary>
        public Func<AxKit.Core.Mcp.RunPayload>? Payload { get; set; }

        /// <summary>The item acts on the one row in focus alone (<see cref="ForOneRow"/>).</summary>
        public bool OneRow { get; set; }

        /// <summary>The item acts on no selection (<see cref="ActsOnNoSelection"/>).</summary>
        public bool NoTarget { get; set; }

        /// <summary>The item is a choice of named values whose check the window keeps (<see cref="AsChoice"/>).</summary>
        public bool Choice { get; set; }

        /// <summary>The item moves the caret or the row it reads from (<see cref="Moving"/>).</summary>
        public bool Moves { get; set; }
    }

    private static readonly ConditionalWeakTable<ToolStripItem, ItemInfo> Infos = [];

    private static ItemInfo? InfoOf(ToolStripItem item) => Infos.TryGetValue(item, out var info) ? info : null;

    /// <summary>
    /// Gives an item its mark (AK-2.5): a command's own (<see cref="AxKitForm"/>'s Add), change for a setting, open for a
    /// recent file or window, read for an item that only says something, act for what starts a program or reaches past
    /// the window. Returns the item.
    /// </summary>
    public static ToolStripMenuItem Marked(ToolStripMenuItem item, CommandMark mark)
    {
        Infos.GetOrCreateValue(item).Mark = mark;
        // Every item that does something states its mark here, so the menu that holds it is where its pick is
        // written into the window's recent actions (RP-4.1, WritePicks): the menu it is in now and any it is put in.
        item.OwnerChanged -= WritePicksOfOwner;
        item.OwnerChanged += WritePicksOfOwner;
        WritePicks(item.Owner);
        return item;
    }

    /// <summary>The menus whose picks are written (<see cref="WritePicks"/>), each once.</summary>
    private static readonly ConditionalWeakTable<ToolStrip, object> Written = [];

    private static void WritePicksOfOwner(object? sender, EventArgs e) => WritePicks((sender as ToolStripItem)?.Owner);

    /// <summary>
    /// The one place where a menu pick is written into its window's recent actions (docs/axKit/reports.md RP-4.1;
    /// docs/axKit/command-language.md section 8 (a) 3): the menu's <c>ItemClicked</c>, which
    /// WinForms raises for every click of an item, the user's own and every <c>PerformClick</c> of axKit's
    /// (<c>AxKitForm.ClickFor</c>: the palette, the automation channel, axKit Tools), before the item's own click, so
    /// that the command is written ahead of what it says. A menu that only opens a submenu is no pick.
    /// </summary>
    private static void WritePicks(ToolStrip? menu)
    {
        if (menu is null || Written.TryGetValue(menu, out _))
        {
            return;
        }

        Written.Add(menu, new object());
        menu.ItemClicked += (_, e) =>
        {
            if (e.ClickedItem is ToolStripMenuItem { HasDropDownItems: false } picked && WindowOf(menu) is { } form)
            {
                form.WritePick(picked);
            }
        };
    }

    /// <summary>The axKit window a menu belongs to: up through its owner items to the bar, or a context menu's control; null for any other.</summary>
    private static AxKitForm? WindowOf(ToolStrip menu)
    {
        var strip = menu;
        while (strip is ToolStripDropDown { OwnerItem.Owner: { } owner })
        {
            strip = owner;
        }

        return (strip is ContextMenuStrip { SourceControl: { } source } ? source.FindForm() : strip.FindForm()) as AxKitForm;
    }

    /// <summary>The menus over an item as their texts, the bar's first ("&amp;Session", "Open &amp;recent file").</summary>
    internal static List<string> MenusOf(ToolStripMenuItem item) => [.. Owners(item).Select(owner => owner.Text ?? string.Empty)];

    /// <summary>The key an item shows, as the menu shows it; null for none.</summary>
    internal static string? KeyTextOf(ToolStripMenuItem item) =>
        item.ShortcutKeyDisplayString ?? (item.ShortcutKeys != Keys.None ? BundleKeys.Text(item.ShortcutKeys) : null);

    /// <summary>
    /// An item's mark; act for one that was never given one, so that a run through axKit Tools asks the user before it runs anything
    /// whose effect no one stated (AK-2.6, exception 2).
    /// </summary>
    public static CommandMark MarkOf(ToolStripItem item) => InfoOf(item)?.Mark ?? CommandMark.Act;

    /// <summary>Whether the item states its mark: for the check that every entry of a built window does.</summary>
    public static bool StatesMark(ToolStripItem item) => InfoOf(item)?.Mark is not null;

    /// <summary>
    /// Gives an item the key it shows, as a value (docs/axKit/user-workflows.md WF-2.1), where its display text is set:
    /// the window base's <c>Item</c> for every command and every item it makes, and by hand for an item that sets its
    /// own text from a real key (Send a report, Say the status). The text a menu shows is never parsed for a key. An
    /// item whose text describes a place ("Enter in the message field", "Alt+F4"), or whose key is the focused
    /// control's own and not the window's (the editor shell's Cut, Copy, Paste and Select all), is given none. Returns
    /// the item.
    /// </summary>
    public static ToolStripMenuItem Keyed(ToolStripMenuItem item, Keys key)
    {
        Infos.GetOrCreateValue(item).Key = key;
        return item;
    }

    /// <summary>An item's key as a value: the one it was given (<see cref="Keyed"/>), else its own <c>ShortcutKeys</c> when that is set, else none.</summary>
    public static Keys KeyOf(ToolStripItem item)
    {
        if (InfoOf(item)?.Key is { } key && key != Keys.None)
        {
            return key;
        }

        return item is ToolStripMenuItem menuItem ? menuItem.ShortcutKeys : Keys.None;
    }

    /// <summary>
    /// Declares what an item carries when it runs (docs/axKit/mcp.md MC-7.3a): the exact
    /// text it sends, the key, the tool and its arguments, in words made by <c>McpRun</c>'s payload words, read at
    /// the moment the question for a run through axKit Tools is asked, so that the user hears what will be sent and F7 reads it
    /// whole, with the raw payload beside the words for the user's Yes to compare. A <see cref="Command"/> declares it
    /// with its <c>Payload</c>. Returns the item.
    /// </summary>
    public static ToolStripMenuItem Carrying(ToolStripMenuItem item, Func<AxKit.Core.Mcp.RunPayload> payload)
    {
        Infos.GetOrCreateValue(item).Payload = payload;
        return item;
    }

    /// <summary>What the item carries now (<see cref="Carrying"/>); null for an item that declared nothing.</summary>
    public static AxKit.Core.Mcp.RunPayload? PayloadOf(ToolStripItem item) => InfoOf(item)?.Payload?.Invoke();

    /// <summary>
    /// Declares that an item acts on no selection (MC-7.3): what it does is the window's own state, not the row in
    /// focus (axPass's Undo, which undoes the newest change wherever it was), so the question for a run through axKit
    /// Tools names no target and the user's Yes is not refused because the selection moved. Returns the item.
    /// </summary>
    public static ToolStripMenuItem ActsOnNoSelection(ToolStripMenuItem item)
    {
        Infos.GetOrCreateValue(item).NoTarget = true;
        return item;
    }

    /// <summary>
    /// Declares that an item of a row's menu acts on the row in focus alone (Rename, Open, Properties; AX-8.16): while
    /// rows are selected, Context, which then acts on them, holds it unavailable (<see cref="ContextBarMenu"/>), so that
    /// neither the palette nor axKit Tools offer it. Its key is unchanged. Returns the item.
    /// </summary>
    public static ToolStripMenuItem ForOneRow(ToolStripMenuItem item)
    {
        Infos.GetOrCreateValue(item).OneRow = true;
        return item;
    }

    /// <summary>Whether the item acts on the row in focus alone (<see cref="ForOneRow"/>).</summary>
    public static bool IsForOneRow(ToolStripItem item) => InfoOf(item)?.OneRow == true;

    /// <summary>Whether the item acts on the window's selection, which the question names (every item but those of <see cref="ActsOnNoSelection"/>).</summary>
    public static bool ActsOnSelection(ToolStripItem item) => InfoOf(item)?.NoTarget != true;

    /// <summary>
    /// Withholds a menu or an item from axKit Tools, with everything under it (AK-2.6, exception 3: the switches of axKit
    /// Tools themselves), for <paramref name="why"/>, one of the closed list of <see cref="WithheldReason"/>, which the
    /// command inventory writes on the item's row and <c>tools\withheld.ps1</c> prints (mcp.md MC-7.0, *The catalogue*).
    /// Returns the item.
    /// </summary>
    public static ToolStripMenuItem NeverForAxKitTools(ToolStripMenuItem item, WithheldReason why)
    {
        Infos.GetOrCreateValue(item).Withheld = why;
        return item;
    }

    /// <summary>Whether a program may see and run the item through axKit Tools: neither it nor a menu over it is withheld.</summary>
    public static bool ForAxKitTools(ToolStripMenuItem item) => WithheldWhy(item) is null;

    /// <summary>Why the item is withheld from axKit Tools: its own reason, else the nearest withheld menu's over it; null when neither it nor a menu over it is withheld.</summary>
    public static WithheldReason? WithheldWhy(ToolStripMenuItem item)
    {
        if (InfoOf(item)?.Withheld is { } own)
        {
            return own;
        }

        var owners = Owners(item);
        for (var i = owners.Count - 1; i >= 0; i--)
        {
            if (InfoOf(owners[i])?.Withheld is { } over)
            {
                return over;
            }
        }

        return null;
    }

    /// <summary>
    /// Declares the text an item takes (<see cref="TextTaken"/>): what its click opens a field for, which a run through
    /// axKit Tools may fill (mcp.md MC-7.9). Data alone, for the command inventory; a <see cref="Command"/> declares it with
    /// its <c>Text</c>. Returns the item.
    /// </summary>
    public static ToolStripMenuItem TakingText(ToolStripMenuItem item, TextTaken text)
    {
        Infos.GetOrCreateValue(item).Text = text;
        return item;
    }

    /// <summary>The text an item takes (<see cref="TakingText"/>); none for an item that declared nothing.</summary>
    public static TextTaken TextOf(ToolStripItem item) => InfoOf(item)?.Text ?? TextTaken.None;

    /// <summary>
    /// Declares that an item is a choice of named values whose check the window keeps itself: a setting turned on and
    /// off (Word wrap, Keep a log of events), or one value of a group of which one is checked (<see cref="ChoiceItems{T}"/>
    /// gives it to each of its items; a shell, a wait). Data alone, for the command inventory's <c>choice</c>
    /// (<see cref="IsChoice"/>; docs/axKit/app-kit.md AK-2.7): what the item does and says is unchanged. Returns the item.
    /// </summary>
    public static ToolStripMenuItem AsChoice(ToolStripMenuItem item)
    {
        Infos.GetOrCreateValue(item).Choice = true;
        return item;
    }

    /// <summary>
    /// Whether an item is a choice of named values, the input kind "choice" of <c>docs/axKit/api.json</c>: a check item
    /// that flips on its click (a setting's <c>Toggle</c>), or one declared so where it is made (<see cref="AsChoice"/>).
    /// What the item is, never whether it is checked now.
    /// </summary>
    public static bool IsChoice(ToolStripMenuItem item) => item.CheckOnClick || InfoOf(item)?.Choice == true;

    /// <summary>
    /// Declares that an item moves the caret or the row it reads from (Find, a heading, Go to line, a search's level),
    /// whatever its mark says: read stays the gate's word for what it changes (security rule SR-7), and what it gives
    /// back is the place (the command inventory's <c>moves</c>, docs/axKit/app-kit.md AK-2.7). Data alone: what the item
    /// does and says is unchanged. <see cref="AxKitForm"/>'s Add gives it to a command that states <c>Moves</c>. Returns the item.
    /// </summary>
    public static ToolStripMenuItem Moving(ToolStripMenuItem item)
    {
        Infos.GetOrCreateValue(item).Moves = true;
        return item;
    }

    /// <summary>Whether an item moves the caret or the row it reads from (<see cref="Moving"/>).</summary>
    public static bool Moves(ToolStripMenuItem item) => InfoOf(item)?.Moves == true;

    /// <summary>
    /// Keeps an item, and everything under it, out of the entries (AX-10.2): a submenu whose items are made as it opens
    /// and are slow to make (the drives, Open with), or the one line that says a list is empty, which does nothing.
    /// The menu itself and its keys work as ever. Returns the item.
    /// </summary>
    public static ToolStripMenuItem NoEntry(ToolStripMenuItem item)
    {
        Infos.GetOrCreateValue(item).NoEntry = true;
        return item;
    }

    /// <summary>
    /// Attaches <paramref name="refresh"/> to a menu whose items are made or change as it opens (Open recent, the Window
    /// menu's lists, axFile's Undo named after what it would undo, a check read from a file), so that it runs as the
    /// menu opens and before any reader reads the menu (AX-10.2). A menu may have several, each attached where its
    /// items are made; all run, in order. Returns the item.
    /// </summary>
    public static ToolStripMenuItem RefreshedOnOpening(ToolStripMenuItem item, Action refresh)
    {
        item.DropDownOpening += (_, _) => refresh();
        Infos.GetOrCreateValue(item).Refreshes.Add(refresh);
        return item;
    }

    /// <summary>
    /// Every enabled item of the menu bar that does something, in menu order, each menu refreshed first as on opening
    /// (AX-10.2): the one list the palette and axKit Tools read (AK-2.5). Read while the menu bar is enabled: an item
    /// of a disabled bar counts as disabled, so a window showing a notice has no entries.
    /// </summary>
    public static List<MenuEntry> Entries(MenuStrip? menu)
    {
        var entries = new List<MenuEntry>();
        if (menu is not null)
        {
            Collect(menu.Items, [], entries);
        }

        return entries;
    }

    /// <summary>
    /// The entry of that name under those menus as the bar stands now, or null: how a reader that found an entry in one
    /// moment acts on it in another. The item found before may have been made again by
    /// a refresh, renamed (axFile's Undo) or disabled since.
    /// </summary>
    public static MenuEntry? Find(MenuStrip? menu, string name, string menus) =>
        Entries(menu).FirstOrDefault(entry => entry.Name == name && entry.Menu == menus);

    /// <summary>
    /// The entries as the palette's lines (AX-10.2), each handing its item and its name to <paramref name="click"/>,
    /// which is the window's one click (<c>AxKitForm.ClickFor</c>: the click, and a checked setting's new state said
    /// after it, "Word wrap, checked"). An entry whose item was made again since the palette read it is found again by
    /// its name; one that is gone says so through <paramref name="say"/>.
    /// </summary>
    public static List<PaletteEntry> Commands(MenuStrip? menu, Action<string> say, Action<ToolStripMenuItem, string> click) =>
        Entries(menu).Select(entry => new PaletteEntry(Palette.Text(entry.Name, [.. entry.Path], entry.Key, entry.Checked), () =>
        {
            // An item no longer in a menu was replaced when its list was filled again.
            var item = entry.Item.Owner is not null ? entry.Item : Find(menu, entry.Name, entry.Menu)?.Item;
            if (item is null)
            {
                say($"{entry.Name} is not available now");
                return;
            }

            click(item, entry.Name);
        })).ToList();

    /// <summary>The menu items over an item, the bar's first.</summary>
    private static List<ToolStripMenuItem> Owners(ToolStripMenuItem item)
    {
        var owners = new List<ToolStripMenuItem>();
        for (var owner = item.OwnerItem as ToolStripMenuItem; owner is not null; owner = owner.OwnerItem as ToolStripMenuItem)
        {
            owners.Insert(0, owner);
        }

        return owners;
    }

    private static void Collect(ToolStripItemCollection items, List<string> path, List<MenuEntry> entries)
    {
        // A copy: a refresh below may make a menu's items again while they are walked.
        foreach (var item in items.Cast<ToolStripItem>().ToList())
        {
            if (item is not ToolStripMenuItem menuItem || !menuItem.Available || !menuItem.Enabled)
            {
                continue;
            }

            var info = InfoOf(menuItem);
            if (info?.NoEntry == true)
            {
                continue;
            }

            // What the menu would show on opening, before its items are read; a menu the user has open is read as it
            // stands, since making its items again would take the one the user is on.
            if (info is not null && !menuItem.DropDown.Visible)
            {
                foreach (var refresh in info.Refreshes)
                {
                    refresh();
                }
            }

            var name = MenuText.Plain(menuItem.Text ?? string.Empty);
            if (menuItem.HasDropDownItems)
            {
                path.Add(name);
                Collect(menuItem.DropDownItems, path, entries);
                path.RemoveAt(path.Count - 1);
                continue;
            }

            // The bar's own items (Session, Actions) only open their menus.
            if (path.Count == 0)
            {
                continue;
            }

            entries.Add(new MenuEntry(menuItem, name, [.. path], KeyTextOf(menuItem), menuItem.Checked));
        }
    }
}

using System.Windows.Forms;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The menu bar as every reader takes it (docs/axKit/app-kit.md AK-2.5, AK-2.6):
/// the entries of a built menu bar, what each item says of itself, and an entry found again by its name. On menu items
/// alone: no window is shown.
/// </summary>
public sealed class CommandPaletteTests
{
    private static (MenuStrip Bar, ToolStripMenuItem Session) Bar()
    {
        var bar = new MenuStrip();
        var session = new ToolStripMenuItem("&Session");
        bar.Items.Add(session);
        return (bar, session);
    }

    private static ToolStripMenuItem Item(string text) => new(text, null, (_, _) => { });

    /// <summary>
    /// A choice (docs/axKit/app-kit.md AK-2.7) is what an item is: a check item that flips on its click, as a setting's
    /// Toggle makes it, one whose check the window keeps and that says so where it is made (AsChoice, as Word wrap and
    /// Keep a log of events do), or one value of a group, as ChoiceItems makes each; an item checked by hand that
    /// declares nothing is none, and whether an item is checked now changes nothing.
    /// </summary>
    [Fact]
    public void A_choice_is_a_check_item_or_one_value_of_a_group_whatever_is_checked()
    {
        var toggle = new ToolStripMenuItem("Say &new line") { CheckOnClick = true, Checked = false };
        var wordWrap = CommandPalette.AsChoice(new ToolStripMenuItem("Word &wrap") { Checked = true });
        var menu = new ToolStripMenuItem("&Theme");
        var choices = new ChoiceItems<int>(menu, [(1, "&Light"), (2, "&Dark")], 1, _ => { });
        var byHand = new ToolStripMenuItem("Sort by &date") { Checked = true };

        Assert.True(CommandPalette.IsChoice(toggle));
        Assert.True(CommandPalette.IsChoice(wordWrap));
        wordWrap.Checked = false;
        Assert.True(CommandPalette.IsChoice(wordWrap));
        Assert.All(menu.DropDownItems.Cast<ToolStripMenuItem>(), item => Assert.True(CommandPalette.IsChoice(item)));
        Assert.False(CommandPalette.IsChoice(byHand));
        Assert.False(CommandPalette.IsChoice(Item("&Find...")));
        choices.Check(2);
        Assert.All(menu.DropDownItems.Cast<ToolStripMenuItem>(), item => Assert.True(CommandPalette.IsChoice(item)));
    }

    /// <summary>An item moves (docs/axKit/app-kit.md AK-2.7) only where it says so where it is made; its mark stays its own.</summary>
    [Fact]
    public void An_item_moves_only_where_it_is_declared_and_keeps_its_mark()
    {
        var find = CommandPalette.Moving(CommandPalette.Marked(Item("&Find..."), CommandMark.Read));
        Assert.True(CommandPalette.Moves(find));
        Assert.Equal(CommandMark.Read, CommandPalette.MarkOf(find));
        Assert.False(CommandPalette.Moves(CommandPalette.Marked(Item("&What is playing"), CommandMark.Read)));
    }

    [Fact]
    public void An_entry_has_its_plain_name_its_menus_and_its_key_and_the_bar_s_own_items_are_none()
    {
        var (bar, session) = Bar();
        var sub = new ToolStripMenuItem("Open &recent file");
        sub.DropDownItems.Add(Item("&1. notes.md (C:\\notes.md)"));
        session.DropDownItems.Add(new ToolStripMenuItem("Save &as...", null, (_, _) => { }) { ShortcutKeyDisplayString = "Ctrl+Shift+S" });
        session.DropDownItems.Add(sub);
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(new ToolStripMenuItem("&Disabled") { Enabled = false });

        var entries = CommandPalette.Entries(bar);
        Assert.Equal(["Save as", "1. notes.md (C:\\notes.md)"], entries.Select(entry => entry.Name));
        Assert.Equal("Session", entries[0].Menu);
        Assert.Equal("Ctrl+Shift+S", entries[0].Key);
        Assert.Equal("Session, Open recent file", entries[1].Menu);
    }

    [Fact]
    public void Every_refresh_attached_to_a_menu_runs_before_it_is_read_in_the_order_attached()
    {
        // The second refresh on a menu replaced the first, which then never ran for the palette.
        var (bar, session) = Bar();
        var first = new ToolStripMenuItem("Say &new line", null, (_, _) => { });
        var second = new ToolStripMenuItem("Sound on &headings", null, (_, _) => { });
        session.DropDownItems.Add(first);
        session.DropDownItems.Add(second);
        var order = new List<string>();
        CommandPalette.RefreshedOnOpening(session, () =>
        {
            order.Add("first");
            first.Checked = true;
        });
        CommandPalette.RefreshedOnOpening(session, () =>
        {
            order.Add("second");
            second.Checked = true;
        });

        var entries = CommandPalette.Entries(bar);
        Assert.Equal(["first", "second"], order);
        Assert.All(entries, entry => Assert.True(entry.Checked));
    }

    [Fact]
    public void A_list_made_as_its_menu_is_read_is_among_the_entries_and_its_empty_line_is_not()
    {
        var (bar, session) = Bar();
        var recent = new ToolStripMenuItem("Open &recent file");
        session.DropDownItems.Add(recent);
        var paths = new List<string>();
        // The menu holds a line from the start, as the apps' do (an empty submenu is no submenu to WinForms).
        void Fill() => RecentMenu.Fill(recent, paths, _ => true, path => path, "&No recent files", CommandMark.Open, _ => { });
        Fill();
        CommandPalette.RefreshedOnOpening(recent, Fill);

        // The line that says the list is empty runs nothing, and is no entry.
        Assert.Empty(CommandPalette.Entries(bar));

        paths.Add("C:\\a.md");
        var entry = Assert.Single(CommandPalette.Entries(bar));
        Assert.Equal("1. C:\\a.md (C:\\a.md)", entry.Name);
        Assert.Equal(CommandMark.Open, CommandPalette.MarkOf(entry.Item));
    }

    [Fact]
    public void A_recent_list_states_the_mark_its_caller_gives()
    {
        // A console's recent folder starts Claude Code or a shell again, and says act.
        var recent = new ToolStripMenuItem("Open &recent folder");
        RecentMenu.Fill(recent, ["C:\\proj"], _ => true, path => path, "&No recent folders", CommandMark.Act, _ => { });
        Assert.Equal(CommandMark.Act, CommandPalette.MarkOf(recent.DropDownItems[0]));
    }

    [Fact]
    public void An_item_that_states_no_mark_is_act_and_one_that_states_it_keeps_it()
    {
        var plain = Item("&Export");
        Assert.False(CommandPalette.StatesMark(plain));
        Assert.Equal(CommandMark.Act, CommandPalette.MarkOf(plain));
        var read = CommandPalette.Marked(Item("&Version"), CommandMark.Read);
        Assert.True(CommandPalette.StatesMark(read));
        Assert.Equal(CommandMark.Read, CommandPalette.MarkOf(read));
    }

    [Fact]
    public void A_withheld_menu_withholds_everything_under_it_from_axKit_Tools_and_nothing_from_the_palette()
    {
        var (bar, session) = Bar();
        var tools = CommandPalette.NeverForAxKitTools(new ToolStripMenuItem("axKit &Tools"), WithheldReason.ToolsDoor);
        var run = Item("axKit Tools can &control this app");
        tools.DropDownItems.Add(run);
        var save = Item("&Save");
        session.DropDownItems.Add(tools);
        session.DropDownItems.Add(save);

        Assert.False(CommandPalette.ForAxKitTools(run));
        Assert.True(CommandPalette.ForAxKitTools(save));
        Assert.Equal(2, CommandPalette.Entries(bar).Count);
    }

    [Fact]
    public void A_withheld_item_s_own_reason_comes_before_its_menus_and_the_nearest_menu_s_before_one_further_up()
    {
        // The catalogue's reason (mcp.md MC-7.0): the inventory writes the item's own reason, not the menu's over it.
        var (_, session) = Bar();
        var options = CommandPalette.NeverForAxKitTools(new ToolStripMenuItem("&Options"), WithheldReason.Setting);
        var text = CommandPalette.NeverForAxKitTools(new ToolStripMenuItem("&Text"), WithheldReason.Template);
        var own = CommandPalette.NeverForAxKitTools(Item("&Paste"), WithheldReason.Clipboard);
        var under = Item("&Font");
        var plain = Item("&Theme on");
        text.DropDownItems.Add(own);
        text.DropDownItems.Add(under);
        options.DropDownItems.Add(text);
        options.DropDownItems.Add(plain);
        session.DropDownItems.Add(options);

        Assert.Equal(WithheldReason.Clipboard, CommandPalette.WithheldWhy(own));
        Assert.Equal(WithheldReason.Template, CommandPalette.WithheldWhy(under));
        Assert.Equal(WithheldReason.Setting, CommandPalette.WithheldWhy(plain));
        Assert.Null(CommandPalette.WithheldWhy(Item("&Save")));
    }

    [Fact]
    public void A_menu_marked_as_no_entry_is_left_out_with_everything_under_it()
    {
        var (bar, session) = Bar();
        var drives = CommandPalette.NoEntry(new ToolStripMenuItem("&Drives"));
        drives.DropDownItems.Add(Item("&This PC"));
        session.DropDownItems.Add(drives);
        session.DropDownItems.Add(Item("&Save"));
        Assert.Equal(["Save"], CommandPalette.Entries(bar).Select(entry => entry.Name));
    }

    [Fact]
    public void An_entry_is_found_again_by_its_name_and_menus_after_its_list_was_made_anew_and_not_once_it_is_gone()
    {
        // What runs later is the live item of that name, never the one found before.
        var (bar, session) = Bar();
        var recent = new ToolStripMenuItem("Open &recent file");
        session.DropDownItems.Add(recent);
        var paths = new List<string> { "C:\\a.md" };
        void Fill() => RecentMenu.Fill(recent, paths, _ => true, path => path, "&No recent files", CommandMark.Open, _ => { });
        Fill();
        CommandPalette.RefreshedOnOpening(recent, Fill);

        var found = Assert.Single(CommandPalette.Entries(bar));
        var again = CommandPalette.Find(bar, found.Name, found.Menu);
        Assert.NotNull(again);
        Assert.NotSame(found.Item, again.Item);
        Assert.NotNull(again.Item.Owner);

        paths.Clear();
        Assert.Null(CommandPalette.Find(bar, found.Name, found.Menu));
        Assert.Null(CommandPalette.Find(bar, found.Name, "Session"));
    }

    [Fact]
    public void A_palette_line_runs_the_live_item_and_says_so_when_it_is_gone()
    {
        var (bar, session) = Bar();
        var recent = new ToolStripMenuItem("Open &recent file");
        session.DropDownItems.Add(recent);
        var paths = new List<string> { "C:\\a.md" };
        var opened = new List<string>();
        void Fill() => RecentMenu.Fill(recent, paths, _ => true, path => path, "&No recent files", CommandMark.Open, opened.Add);
        Fill();
        CommandPalette.RefreshedOnOpening(recent, Fill);
        var said = new List<string>();

        // The click is the window's (AxKitForm.ClickFor); here, the item's own.
        var line = Assert.Single(CommandPalette.Commands(bar, said.Add, (item, _) => item.PerformClick()));
        // The list is made anew before the line runs, as a reading through axKit Tools or the menu's opening does.
        Fill();
        line.Run();
        Assert.Equal(["C:\\a.md"], opened);

        paths.Clear();
        Fill();
        line.Run();
        Assert.Equal(["C:\\a.md"], opened);
        Assert.Equal(["1. C:\\a.md (C:\\a.md) is not available now"], said);
    }

    [Fact]
    public void An_item_keeps_the_key_it_was_given()
    {
        // docs/axKit/user-workflows.md WF-2.1: the key an item shows is held as a value where its text is set, and
        // read as a value; the text the menu shows is never parsed for it.
        var (bar, session) = Bar();
        var find = new ToolStripMenuItem("&Find...", null, (_, _) => { }) { ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Find) };
        Assert.Same(find, CommandPalette.Keyed(find, BundleKeys.Find));
        session.DropDownItems.Add(find);
        // An item that has WinForms' own shortcut says that one.
        var save = new ToolStripMenuItem("&Save", null, (_, _) => { }) { ShortcutKeys = Keys.Control | Keys.S };
        session.DropDownItems.Add(save);

        Assert.Equal(BundleKeys.Find, CommandPalette.KeyOf(find));
        Assert.Equal(Keys.Control | Keys.S, CommandPalette.KeyOf(save));
        var entries = CommandPalette.Entries(bar);
        Assert.Equal(["Find", "Save"], entries.Select(entry => entry.Name));
        Assert.Equal(BundleKeys.Find, entries[0].KeyData);
        Assert.Equal("Ctrl+F", entries[0].Key);
        Assert.Equal(Keys.Control | Keys.S, entries[1].KeyData);
        Assert.Equal("ctrl+f", BundleKeys.Chord(entries[0].KeyData));

        // The key given is the one read, whatever the item shows or has besides.
        CommandPalette.Keyed(save, Keys.F2);
        Assert.Equal(Keys.F2, CommandPalette.KeyOf(save));
    }

    [Fact]
    public void An_item_given_no_key_has_none()
    {
        var (bar, session) = Bar();
        // A text that describes a place is a key text and no key: nothing reads a key out of it.
        var send = new ToolStripMenuItem("&Send", null, (_, _) => { }) { ShortcutKeyDisplayString = "Enter in the message field" };
        var exit = new ToolStripMenuItem("E&xit", null, (_, _) => { }) { ShortcutKeyDisplayString = "Alt+F4" };
        var plain = CommandPalette.Marked(Item("User &guide"), CommandMark.Read);
        session.DropDownItems.Add(send);
        session.DropDownItems.Add(exit);
        session.DropDownItems.Add(plain);

        Assert.All(CommandPalette.Entries(bar), entry => Assert.Equal(Keys.None, entry.KeyData));
        Assert.Equal(Keys.None, CommandPalette.KeyOf(send));
        Assert.Equal("Alt+F4", CommandPalette.Entries(bar)[1].Key);
        Assert.Equal(string.Empty, BundleKeys.Chord(CommandPalette.KeyOf(exit)));
        // A separator is no menu item and has no key either.
        Assert.Equal(Keys.None, CommandPalette.KeyOf(new ToolStripSeparator()));
    }
}

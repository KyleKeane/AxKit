using System.Text.RegularExpressions;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// What a program may choose in a window through axKit Tools (docs/axKit/mcp.md MC-6.5, MC-7): never the command palette, whose field
/// chooses any command of the window, nor the bundle's own menus, Window and axKit, whose items reach past the window;
/// and whatever a tool's run sets off is asked at the gate as the tool's. The first is read in the command inventory,
/// which the window runs write from what each window lists; the second in the sources, since what it guards against is
/// a way in that nobody meant.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class ToolsWithheldTests
{
    /// <summary>
    /// In every app's rows of docs/axKit/window-commands.json, the entries that open the palette and every entry of
    /// the axKit and Window menus are withheld from the tools (ai false). A row the tools may see there is a door the
    /// next run of the inventory found open.
    /// </summary>
    [Fact]
    public void No_app_lists_the_palette_or_the_bundles_menus_to_the_tools()
    {
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "window-commands.json")));
        var open = new List<string>();
        var apps = 0;
        foreach (var app in document.RootElement.GetProperty("apps").EnumerateArray())
        {
            apps++;
            var name = app.GetProperty("app").GetString();
            foreach (var row in app.GetProperty("commands").EnumerateArray())
            {
                var label = row.GetProperty("label").GetString()!;
                var menu = row.GetProperty("menu").GetString()!;
                var palette = label == "Command palette";
                var bundle = menu == "Window" || menu.StartsWith("Window, ", StringComparison.Ordinal) || menu == "axKit" || menu.StartsWith("axKit, ", StringComparison.Ordinal);
                if ((palette || bundle) && row.GetProperty("ai").GetBoolean())
                {
                    open.Add($"{name}: {label} ({menu})");
                }
            }
        }

        Assert.True(apps >= AxKit.Core.Dispatch.Apps.Count, "the inventory holds every app");
        Assert.True(open.Count == 0, "These rows are offered to axKit Tools; the palette and the axKit and Window menus are withheld (AxKitForm.CreateHelpMenu, PlaceMenuBar). Write the inventory again after the change:\n" + string.Join("\n", open));
    }

    /// <summary>The commands that write the window's document or its contents to a file (mcp.md MC-7.0), by their labels in the inventory.</summary>
    private static readonly string[] DocumentWrites =
    [
        "Save", "Save as", "Save a copy", "Save history", "Save conversation as text", "Export conversation", "Export transcript",
        "Save repository hooks as text",
    ];

    /// <summary>
    /// The rules of MC-7.0 in the inventory (mcp.md): no setting is offered to the tools (a setting is the user's), and
    /// no row that writes the window's document to a file, by the table above or by a label that starts with Save or
    /// Export, is marked change or read: each is act, asked first with the full path. The settings are every row under
    /// Options, every row under a submenu of a program's menu (a top menu that is none of <c>AxKitForm.BarMenus</c>,
    /// AX-9.1: axChatCloud's Claude Code menu holds Claude Code's settings in its submenus) and the rows of
    /// <see cref="KeptSettings"/>.
    /// </summary>
    [Fact]
    public void No_option_is_offered_to_the_tools_and_every_save_and_export_is_act()
    {
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "window-commands.json")));
        var bar = AxKit.Forms.AxKitForm.BarMenus.Select(menu => menu.Replace("&", string.Empty, StringComparison.Ordinal)).ToList();
        var wrong = new List<string>();
        var saves = 0;
        var programSettings = 0;
        foreach (var app in document.RootElement.GetProperty("apps").EnumerateArray())
        {
            var name = app.GetProperty("app").GetString();
            foreach (var row in app.GetProperty("commands").EnumerateArray())
            {
                var label = row.GetProperty("label").GetString()!;
                var menu = row.GetProperty("menu").GetString()!;
                var mark = row.GetProperty("mark").GetString();
                var top = menu.Split(", ")[0];
                var options = menu == "Options" || menu.StartsWith("Options, ", StringComparison.Ordinal);
                var program = menu.Contains(", ", StringComparison.Ordinal) && !bar.Contains(top);
                programSettings += program ? 1 : 0;
                if ((options || program || KeptSettings.Contains(label)) && row.GetProperty("ai").GetBoolean())
                {
                    wrong.Add($"{name}: {label} ({menu}) is offered to the tools");
                }

                var writes = DocumentWrites.Contains(label) || label.StartsWith("Save ", StringComparison.Ordinal) || label.StartsWith("Export ", StringComparison.Ordinal);
                if (writes)
                {
                    saves++;
                    if (mark is "change" or "read")
                    {
                        wrong.Add($"{name}: {label} ({menu}) is marked {mark}");
                    }
                }
            }
        }

        Assert.True(saves > 0, "the inventory holds the saves and exports");
        Assert.True(programSettings > 0, "the inventory holds the settings of a program's menu");
        Assert.True(wrong.Count == 0, "Options is withheld whole (AxKitForm.PlaceMenuBar), a program's menu withholds its settings submenus where it makes them (CommandPalette.NeverForAxKitTools, axChatCloud's MainForm.CreateClaudeCodeMenu), and a save or an export is act (CommandMark.Act where it is made). Write the inventory again after the change:\n" + string.Join("\n", wrong));
    }

    /// <summary>
    /// The settings kept outside Options and a program's submenus, by their labels: Forget this folder's trust and
    /// Full permission in this folder write axChatCloud's agreements in the consent file, and Forget this session's
    /// remembered answers changes what the window answers by itself (mcp.md MC-7.0, security record SR-103).
    /// </summary>
    private static readonly string[] KeptSettings = ["Forget this folder's trust", "Forget this session's remembered answers", "Full permission in this folder"];

    /// <summary>Each of <see cref="KeptSettings"/> has its row in the inventory: a label changed in the window and not here would leave its row unjudged.</summary>
    [Fact]
    public void Every_kept_setting_has_its_row_in_the_inventory()
    {
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "window-commands.json")));
        var labels = document.RootElement.GetProperty("apps").EnumerateArray()
            .SelectMany(app => app.GetProperty("commands").EnumerateArray())
            .Select(row => row.GetProperty("label").GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        Assert.All(KeptSettings, label => Assert.Contains(label, labels));
    }

    /// <summary>
    /// A click axKit makes while a tool's run is under way is asked at the gate as the tool's; a click made as
    /// another's (the palette's, were it to run with a tool's text) would ask nothing. ClickFor, the one place axKit
    /// clicks a menu item, starts with it; a tool's run marks its click and the fill of what the click opened
    /// (InToolRun); the palette never opens inside one; and no other menu item is clicked by axKit's code (the notice's
    /// buttons are its own, NativeMenu's choice is the user's own in Windows' popup menu).
    /// </summary>
    [Fact]
    public void What_a_tools_run_sets_off_is_asked_at_the_gate_as_the_tools()
    {
        var root = SourceTexts.RepositoryRoot();
        var forms = Path.Combine(root, "src", "AxKit.Forms");
        var commands = File.ReadAllText(Path.Combine(forms, "AxKitForm.Commands.cs")).ReplaceLineEndings("\n");
        var click = SourceTexts.MemberOfText(commands,"private void ClickFor(");
        var gate = click.IndexOf("_toolRun is { } runner", StringComparison.Ordinal);
        Assert.True(gate >= 0 && gate < click.IndexOf("PerformClick()", StringComparison.Ordinal), "ClickFor asks first whether a tool's run is under way");
        Assert.Contains("McpRun.SecondCommandRefusal(runner, CommandPalette.MarkOf(item), CommandPalette.ForAxKitTools(item))", click, StringComparison.Ordinal);
        Assert.Contains("origin = CommandOrigin.ToolCaller;", click, StringComparison.Ordinal);

        var mcp = File.ReadAllText(Path.Combine(forms, "AxKitForm.Mcp.cs")).ReplaceLineEndings("\n");
        Assert.Contains("InToolRun(client, state, () => ClickFor(CommandOrigin.ToolCaller, item, label, client, text));", SourceTexts.MemberOfText(mcp, "private void RunForMcp("), StringComparison.Ordinal);
        var fill = SourceTexts.MemberOfText(mcp, "private void FillForMcp(");
        Assert.Contains("InToolRun(client, state, () => Overlay.Fill(text));", fill, StringComparison.Ordinal);
        Assert.Contains("InToolRun(client, state, () => area.Fill(text));", fill, StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(fill, @"\.Fill\(text\)").Count);

        var paletteFile = File.ReadAllText(Path.Combine(forms, "AxKitForm.Palette.cs")).ReplaceLineEndings("\n");
        var palette = SourceTexts.MemberOfText(paletteFile, "protected void ShowCommandPalette()");
        var refused = palette.IndexOf("_toolRun is not null", StringComparison.Ordinal);
        Assert.True(refused >= 0 && refused < palette.IndexOf("MenuLines(", StringComparison.Ordinal), "the palette refuses to open inside a tool's run before it reads a command");

        // The palette's Run posts its click: the runner is taken at the call and carried with the post, since the flag
        // is put back before a posted click runs.
        var run = SourceTexts.MemberOfText(paletteFile, "private void RunPaletteEntry()");
        var taken = run.IndexOf("var runner = _toolRun;", StringComparison.Ordinal);
        Assert.True(taken >= 0 && taken < run.IndexOf("BeginInvoke(", StringComparison.Ordinal), "RunPaletteEntry takes the runner before it posts the click");
        // Inside the post: the tool's run carries its runner; the user's own runs as the user's command (AX-6.4).
        var posted = run[run.IndexOf("BeginInvoke(", StringComparison.Ordinal)..];
        Assert.Contains("InToolRun(runner, state, entry.Run);", posted, StringComparison.Ordinal);
        Assert.Contains("AsUsersCommand(entry.Run);", posted, StringComparison.Ordinal);
        Assert.DoesNotContain("BeginInvoke(entry.Run)", run, StringComparison.Ordinal);

        // The only clicks of a menu item axKit's code makes, and the one caller of each kind.
        var clicks = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(".PerformClick()", StringComparison.Ordinal) && !lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    clicks.Add($"{Path.GetFileName(file)}: {lines[i].Trim()}");
                }
            }
        }

        Assert.Equal(
            [
                "AxKitForm.Commands.cs: item.PerformClick();",
                "NativeMenu.cs: items[id - 1].PerformClick();",
                "OverlayPanel.cs: button.PerformClick();",
                "OverlayPanel.cs: public void PressDefault() => DefaultButton?.PerformClick();",
            ],
            clicks.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The gate's function for a click inside a tool's run (McpRun.SecondCommandRefusal, which ClickFor asks with the
    /// item's mark and whether it is withheld), on menu items as the windows make them: with a runner set, an act item
    /// and a withheld one are refused in the words the user hears, and a plain one runs as the tool's; with none, the
    /// click is whoever's it is.
    /// </summary>
    [Fact]
    public void A_click_inside_a_run_is_refused_unless_the_tool_could_run_it_itself()
    {
        var act = CommandPalette.Marked(new System.Windows.Forms.ToolStripMenuItem("&Delete"), AxKit.Core.CommandMark.Act);
        var read = CommandPalette.Marked(new System.Windows.Forms.ToolStripMenuItem("Say the &status"), AxKit.Core.CommandMark.Read);
        var withheld = CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new System.Windows.Forms.ToolStripMenuItem("Command &palette..."), AxKit.Core.CommandMark.Read), AxKit.Core.WithheldReason.Palette);
        var unmarked = new System.Windows.Forms.ToolStripMenuItem("&Run it");
        static string? Gate(string? runner, System.Windows.Forms.ToolStripMenuItem item) =>
            AxKit.Core.Mcp.McpRun.SecondCommandRefusal(runner, CommandPalette.MarkOf(item), CommandPalette.ForAxKitTools(item));

        Assert.Equal("it was chosen inside an AI assistant's run, and it acts outside the window, which only you choose", Gate("Claude Code", act));
        Assert.Equal("it was chosen inside an AI assistant's run, and it acts outside the window, which only you choose", Gate("Claude Code", unmarked));
        Assert.Equal("it was chosen inside an AI assistant's run, and it is never run through axKit Tools", Gate("Claude Code", withheld));
        Assert.Null(Gate("Claude Code", read));
        Assert.Null(Gate(null, act));
        Assert.Null(Gate(null, withheld));
    }

    /// <summary>The withholding itself, where each is made: the palette's item, and the Window and axKit menus whole.</summary>
    [Fact]
    public void The_palette_and_the_bundles_menus_are_withheld_where_they_are_made()
    {
        var form = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs")).ReplaceLineEndings("\n");
        Assert.Contains("help.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item(\"Command &palette...\", ShowCommandPalette,", form, StringComparison.Ordinal);
        // Options with them: settings are the user's. A program's menu stands before them (AX-9.1); the window withholds
        // its settings submenus where it makes them (axChatCloud's MainForm.CreateClaudeCodeMenu).
        Assert.Contains("bar.Items.AddRange([session, actions, navigation, context]);", form, StringComparison.Ordinal);
        Assert.Contains("bar.Items.AddRange([CommandPalette.NeverForAxKitTools(options, WithheldReason.Setting), CommandPalette.NeverForAxKitTools(windowMenu, WithheldReason.AcrossWindows), CommandPalette.NeverForAxKitTools(CreateAxKitMenu(), WithheldReason.AcrossWindows), help]);", form,StringComparison.Ordinal);
    }
}

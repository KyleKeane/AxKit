using AxAutomate.Core;
using AxKit.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The closed list of the commands a tool runs unasked (UnaskedCommands, docs/axKit/mcp.md MC-7.0): the rule on small
/// inventories, the list's format, and the repository's inventory held to <c>docs/axKit/unasked-commands.json</c>.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class UnaskedCommandsTests
{
    /// <summary>
    /// Known and reported, not yet decided (2026-12-16): commands that run unasked for axKit Tools and are left out of
    /// the list, since none of them is a view, an undo or harmless; each waits on the maintainer's decision (act, open,
    /// or never for the tools). The list only shrinks: a command decided is taken off here in the same change.
    /// </summary>
    private static readonly (string App, string Name)[] NotYetDecided =
    [
        // Runs git through ProcessRun, which the door to a program refuses in a tool's unasked run (MC-D7).
        ("axGIT", "Refresh"),
        ("axGIT", "Repository hooks"),
        ("axGIT", "Show diff"),
        // Runs keepassxc-cli with the master password on its input.
        ("axPass", "Refresh"),
        // For a picture, starts Windows PowerShell to read its text.
        ("axPreview", "Reload"),
        // Opens a form whose server is kept in the settings, which the settings door refuses in a tool's run; no
        // Ctrl+Z of a tool takes it back (axMCP's Undo is act).
        ("axMCP", "Add server"),
    ];

    private static ListedCommand Row(string label, string menu, string mark, bool ai = true, bool keyOnly = false) =>
        new(label, menu, string.Empty, [], string.Empty, mark, null, keyOnly, ai, string.Empty);

    private static UnaskedCommand Entry(string name, string mark, string kind, params string[] apps) =>
        new(name, mark, apps, kind, "why");

    [Fact]
    public void A_read_or_change_command_a_tool_may_run_is_unasked_and_no_other()
    {
        IReadOnlyList<InventoryApp> apps =
        [
            new("axDown",
            [
                Row("&Find...", "Navigation", "read"),
                Row("Bold", "Actions, Format", "change"),
                Row("&Open...", "Session", "open"),
                Row("Save", "Session", "act"),
                Row("Paste", "Actions", "change", ai: false),
            ]),
        ];
        Assert.Equal([new UnaskedRow("axDown", "Find", "read"), new UnaskedRow("axDown", "Bold", "change")], UnaskedCommands.Unasked(apps));
    }

    [Fact]
    public void An_unasked_command_is_named_as_its_app_names_it()
    {
        IReadOnlyList<InventoryApp> apps =
        [
            new("axDown", [Row("Heading", "Navigation, Next", "read"), Row("Heading", "Navigation, Previous", "read")]),
            new("axPass", [Row("Lock", "Session", "change"), Row("Lock", "", "change", keyOnly: true)]),
        ];
        Assert.Equal(
            [new UnaskedRow("axDown", "Heading, Navigation, Next", "read"), new UnaskedRow("axDown", "Heading, Navigation, Previous", "read"), new UnaskedRow("axPass", "Lock", "change")],
            UnaskedCommands.Unasked(apps));
    }

    [Fact]
    public void An_unasked_command_without_its_entry_for_its_app_is_a_problem()
    {
        UnaskedRow[] found = [new("axDown", "Bold", "change"), new("axJSON", "Format", "change")];
        UnaskedCommand[] listed = [Entry("Bold", "change", "undo", "axDown"), Entry("Format", "change", "undo", "axDown")];
        var problems = UnaskedCommands.Problems(found, listed);
        Assert.Contains("Format in axJSON runs unasked for axKit Tools and nobody judged it: add it to docs/axKit/unasked-commands.json with its kind and reason, or mark it open or act", problems);
        Assert.Contains(problems, line => line.StartsWith("Format is listed for axDown in docs/axKit/unasked-commands.json and no longer runs unasked there", StringComparison.Ordinal));
        Assert.Equal(2, problems.Count);
    }

    [Fact]
    public void A_listed_app_where_the_command_no_longer_runs_unasked_is_a_problem()
    {
        UnaskedRow[] found = [new("axClip", "Hide", "change")];
        UnaskedCommand[] listed = [Entry("Hide", "change", "harmless", "axClip", "axHelp"), Entry("Gone", "read", "view", "axCalc")];
        var problems = UnaskedCommands.Problems(found, listed);
        Assert.Equal(2, problems.Count);
        Assert.StartsWith("Hide is listed for axHelp in docs/axKit/unasked-commands.json and no longer runs unasked there", problems[0], StringComparison.Ordinal);
        Assert.StartsWith("Gone is listed for axCalc", problems[1], StringComparison.Ordinal);
    }

    [Fact]
    public void A_mark_that_is_not_the_inventory_s_is_a_problem()
    {
        UnaskedRow[] found = [new("axTask", "Rename", "change")];
        var problems = UnaskedCommands.Problems(found, [Entry("Rename", "read", "view", "axTask")]);
        Assert.Equal(["Rename in axTask is marked change and listed as read in docs/axKit/unasked-commands.json: judge it again under its new mark and write the mark there"], problems);
    }

    [Fact]
    public void An_entry_without_reason_of_another_kind_without_apps_out_of_order_or_twice_is_a_problem()
    {
        UnaskedRow[] found = [new("axCalc", "Find", "read"), new("axDown", "Find", "read"), new("axDown", "Bold", "change")];
        UnaskedCommand[] listed =
        [
            new("Find", "read", ["axDown", "axCalc"], "view", "moves the caret"),
            new("Find", "read", ["axDown"], "view", "again"),
            new("Bold", "change", ["axDown"], "edit", " "),
            new("Empty", "read", [], "view", "why"),
        ];
        var problems = UnaskedCommands.Problems(found, listed);
        Assert.Contains("Find is listed more than once for axDown", problems);
        Assert.Contains("Find is listed with its apps out of order: axCalc, axDown", problems);
        Assert.Contains("Bold is listed without its reason", problems);
        Assert.Contains("Bold is listed with the kind \"edit\", which is none of view, undo, harmless", problems);
        Assert.Contains("Empty is listed without its apps", problems);
        Assert.Equal(5, problems.Count);
    }

    [Fact]
    public void The_list_is_read_and_its_format_held()
    {
        var read = UnaskedCommands.Read("""{"format": "axkit-unasked-commands 1", "commands": [{"name": "Lock", "mark": "change", "apps": ["axPass"], "kind": "harmless", "reason": "the safe way"}]}""");
        Assert.Single(read);
        Assert.Equal(("Lock", "change", "harmless", "the safe way"), (read[0].Name, read[0].Mark, read[0].Kind, read[0].Reason));
        Assert.Equal(["axPass"], read[0].Apps);
        Assert.Throws<FormatException>(() => UnaskedCommands.Read("""{"format": "other", "commands": []}"""));
        Assert.Throws<FormatException>(() => UnaskedCommands.Read("""{"format": "axkit-unasked-commands 1"}"""));
    }

    [Fact]
    public void Every_command_a_tool_runs_unasked_is_judged_in_the_list()
    {
        // docs/axKit/mcp.md MC-7.0 (the lock-down of 2026-12-03): a tool does unasked only what views the window, hides or
        // locks it, and what Ctrl+Z undoes inside it; the list says which command is which, and why.
        var root = Root();
        var apps = CommandInventory.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "window-commands.json")));
        var listed = UnaskedCommands.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "unasked-commands.json")));
        var found = UnaskedCommands.Unasked(apps).Where(row => !NotYetDecided.Any(known => Same(known.App, row.App) && Same(known.Name, row.Name))).ToList();
        Assert.Empty(UnaskedCommands.Problems(found, listed));
    }

    [Fact]
    public void A_command_not_yet_decided_still_runs_unasked_and_is_not_in_the_list()
    {
        // The list of commands not yet decided keeps nothing that was decided: one that is marked otherwise now, or
        // that the list judges, is taken off it.
        var root = Root();
        var apps = CommandInventory.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "window-commands.json")));
        var listed = UnaskedCommands.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "unasked-commands.json")));
        var unasked = UnaskedCommands.Unasked(apps);
        foreach (var (app, name) in NotYetDecided)
        {
            Assert.True(unasked.Any(row => Same(row.App, app) && Same(row.Name, name)), $"{name} in {app} no longer runs unasked: take it off NotYetDecided");
            Assert.False(listed.Any(entry => Same(entry.Name, name) && entry.Apps.Any(one => Same(one, app))), $"{name} in {app} is judged in the list: take it off NotYetDecided");
        }
    }

    private static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    private static string Root()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AxKit.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("No repository above the tests.");
        }

        return root;
    }
}

using AxAutomate.Core;
using AxKit.Core;

namespace AxAutomate.Tests;

/// <summary>
/// What the scripts reach of the command inventory (<see cref="Coverage"/>, docs/axKit/local-help.md LH-3.3,
/// <c>tools/coverage.ps1</c>): the walk by script, section and step, each step's command found as the workflow pages
/// find it, a chord several rows hold counting every one of them apart, the rows every app has, the page's numbers and
/// lines, and what the check refuses. Pure: the repository's own scripts and inventory are the script's to read.
/// </summary>
public sealed class CoverageTests
{
    private static ListedCommand Row(string label, string menu, string key, string keyText = "", string mark = "read", bool keyOnly = false) =>
        new(label, menu, key, [], keyText, mark, Checked: null, KeyOnly: keyOnly, Ai: true, Now: string.Empty);

    /// <summary>
    /// axDown with a key two rows share (Ctrl+N), a key alone of a menu row's label (Rename, F2), a row with a key
    /// text alone (Cut) and one no script reaches (Save as); axCalc; both with the same Command palette, a row every
    /// app has.
    /// </summary>
    private static readonly IReadOnlyList<InventoryApp> Inventory =
    [
        new("axDown",
        [
            Row("Find", "Navigation", "ctrl+f", "Ctrl+F"),
            Row("Save as", "Session", "ctrl+shift+s", "Ctrl+Shift+S", "act"),
            Row("New file", "Session", "ctrl+n", "Ctrl+N", "change"),
            Row("Cut", "Context", string.Empty, "Ctrl+X", "act"),
            Row("Copy", "Context", "ctrl+c", "Ctrl+C", "act"),
            Row("Word wrap", "Options", string.Empty, string.Empty, "change"),
            Row("Rename", "Actions", "f2", "F2", "change"),
            Row("Command palette", "Help", "f1", "F1"),
            Row("New item", string.Empty, "ctrl+n", "Ctrl+N", "change", keyOnly: true),
            Row("Rename", string.Empty, "f2", "F2", "change", keyOnly: true),
        ]),
        new("axCalc",
        [
            Row("Clear history", "Actions", "ctrl+shift+delete", "Ctrl+Shift+Delete", "act"),
            Row("Command palette", "Help", "f1", "F1"),
        ]),
    ];

    private static readonly ReferenceScript Down = new("tests/scripts/axDown/01-work.txt",
    [
        "# Workflow: Work in axDown",
        "start down {temp}\\a.md",
        "keys f1",
        "# Goal: Find a word",
        "do Find",
        "type word",
        "keys enter",
        "# Goal: Make a file",
        "keys ctrl+n",
        "menu Word wrap",
        "keys f2",
        "# Check: Copy is said",
        "keys ctrl+c ctrl+x",
        "menu 1. a.md",
        "adopt",
        "keys ctrl+s",
    ]);

    private static readonly ReferenceScript Calc = new("tests/scripts/axCalc/01-count.txt",
    [
        "# Workflow: Count",
        "start calc",
        "keys ctrl+shift+delete",
    ]);

    private static readonly ReferenceScript Tools = new("tests/scripts/mcp/01-ask.txt",
    [
        "# Workflow: Ask Claude",
        "start calc",
        "mcp call axkit_windows",
    ]);

    private static IReadOnlyList<CoveredScript> Walked(params ReferenceScript[] scripts) => Coverage.Walk(scripts, Inventory);

    private static StepCommand At(CoveredScript script, int line) =>
        Assert.Single(script.Sections.SelectMany(section => section.Steps).Single(step => step.Line == line).Commands);

    [Fact]
    public void A_script_is_walked_by_its_setup_goals_and_checks_with_each_steps_command()
    {
        var script = Assert.Single(Walked(Down));

        Assert.Equal("axDown", script.App);
        Assert.Equal("Work in axDown", script.Workflow);
        Assert.Equal(2, script.Goals);
        Assert.Equal(1, script.Checks);
        Assert.Equal([SectionKind.Setup, SectionKind.Goal, SectionKind.Goal, SectionKind.Check], script.Sections.Select(section => section.Kind));
        Assert.Equal(["", "Find a word", "Make a file", "Copy is said"], script.Sections.Select(section => section.Title));

        // A do by its name, a menu by its text, a chord with Ctrl or a function key by the row that holds it, in the
        // window of the step's app; typing and a plain key run none.
        Assert.Equal("Command palette", Assert.Single(At(script, 3).Rows).Label);
        Assert.Equal("Find", Assert.Single(At(script, 5).Rows).Label);
        Assert.Empty(script.Sections[1].Steps.Single(step => step.Line == 6).Commands);
        Assert.Empty(script.Sections[1].Steps.Single(step => step.Line == 7).Commands);
        Assert.Equal("Word wrap", Assert.Single(At(script, 10).Rows).Label);
        Assert.Equal("axDown", At(script, 10).App);
    }

    [Fact]
    public void A_chord_two_rows_hold_names_both_and_a_key_text_alone_is_no_chord()
    {
        var script = Assert.Single(Walked(Down));

        Assert.Equal(["New file", "New item"], At(script, 9).Rows.Select(row => row.Label).Order(StringComparer.Ordinal));

        // Ctrl+X is Cut's key text and no chord of a row: the press names nothing, as on the workflow pages.
        var copyAndCut = script.Sections[3].Steps.Single(step => step.Line == 13).Commands;
        Assert.Equal("Copy", Assert.Single(Assert.Single(copyAndCut).Rows).Label);

        // A key alone whose label a menu row has is passed over: F2 is Rename's menu row.
        Assert.Equal("Actions", Assert.Single(At(script, 11).Rows).Menu);
    }

    [Fact]
    public void A_menu_text_no_row_answers_and_a_window_not_known_name_no_row()
    {
        var script = Assert.Single(Walked(Down));

        var entry = At(script, 14);
        Assert.Equal("menu 1. a.md", entry.Through);
        Assert.Equal("axDown", entry.App);
        Assert.Empty(entry.Rows);

        // After adopt the window's app cannot be read off the lines: the command key is kept, with no app and no row.
        var unknown = At(script, 16);
        Assert.Null(unknown.App);
        Assert.Empty(unknown.Rows);
    }

    [Fact]
    public void The_chord_rows_of_an_app_and_the_menu_text_rows_hold_what_the_single_finders_find()
    {
        Assert.Equal(2, CommandInventory.ChordRows(Inventory, "axDown", "Ctrl+N").Count);
        Assert.Null(CommandInventory.OfChord(Inventory, "axDown", "ctrl+n"));
        Assert.Equal("Find", CommandInventory.OfChord(Inventory, "axDown", "ctrl+f")?.Label);
        Assert.Empty(CommandInventory.ChordRows(Inventory, null, "ctrl+f"));
        Assert.Equal("Rename", Assert.Single(CommandInventory.ChordRows(Inventory, "axDown", "f2")).Label);

        Assert.Equal(["Copy", "Command palette"], CommandInventory.MenuTextRows(Inventory, "axDown", "Co").Select(row => row.Label));
        Assert.Null(CommandInventory.OfMenuText(Inventory, "axDown", "Co"));
        Assert.Equal("Copy", CommandInventory.OfMenuText(Inventory, "axDown", "Cop")?.Label);
    }

    [Fact]
    public void The_page_counts_each_app_and_says_apart_the_shared_keys_the_keys_alone_and_the_rows_every_app_has()
    {
        var page = Coverage.Page(Walked(Down, Calc, Tools), Inventory, onlyApp: null, unreached: false);
        var lines = page.Split('\n');

        Assert.EndsWith("\n", page);
        Assert.Contains("## axDown", lines);
        Assert.Contains("Scripts 1, goals 2, checks 1.", lines);
        Assert.Contains("Commands 10, 1 of them rows every app has: read 2, change 5, act 3; never run for a tool 0.", lines);
        Assert.Contains("Reached 8, 1 of them rows every app has; in a goal 6; only by a key or a menu text several commands share: 2; "
            + "only from the scripts of another folder: 0; keys alone reached with the menu item of their name: 1.", lines);
        Assert.Contains("Not reached 2, 0 of them rows every app has.", lines);
        Assert.Contains(lines, line => line.StartsWith("Steps of its scripts not counted: a menu item or a command the inventory does not hold under that name 1 ", StringComparison.Ordinal)
            && line.EndsWith("in a window the script's lines do not name 1.", StringComparison.Ordinal));

        // axCalc's Command palette is axCalc's own to reach: axDown's F1 does not reach it.
        Assert.Contains("## axCalc", lines);
        Assert.Contains("Reached 1, 0 of them rows every app has; in a goal 1; only by a key or a menu text several commands share: 0; only from the scripts of another folder: 0.", lines);

        Assert.Contains(lines, line => line.StartsWith("The folder tests/scripts/mcp: scripts 1, goals 1, checks 0;", StringComparison.Ordinal)
            && line.EndsWith("calls of axKit Tools, counted under no app: 1.", StringComparison.Ordinal));
        Assert.Contains("Rows that every app has: 1, reached in at least one app: 1.", lines);
        Assert.Equal("All apps: scripts 3, goals 4, checks 1, commands 12, reached 9, not reached 3.", lines[^2]);
        Assert.DoesNotContain("What the page cannot read:", lines);
    }

    [Fact]
    public void Unreached_lists_each_row_as_the_commands_page_writes_it_by_its_first_menu_and_an_app_alone_on_its_own()
    {
        var page = Coverage.Page(Walked(Down, Calc, Tools), Inventory, onlyApp: "axDown", unreached: true);
        var lines = page.Split('\n');

        Assert.DoesNotContain("## axCalc", lines);
        var at = Array.IndexOf(lines, "### Session");
        Assert.True(at > 0);
        Assert.Equal("- Save as. Menu: Session. Key: Ctrl+Shift+S. Mark: act.", lines[at + 1]);
        Assert.Equal("### Context", lines[at + 3]);
        Assert.Equal("- Cut. Menu: Context. Key: Ctrl+X. Mark: act.", lines[at + 4]);

        // The last lines are for every app, whichever app the page shows.
        Assert.Equal("All apps: scripts 3, goals 4, checks 1, commands 12, reached 9, not reached 3.", lines[^2]);
    }

    [Fact]
    public void The_check_refuses_a_do_step_no_row_finds_and_an_app_without_scripts_and_never_a_menu_entry()
    {
        Assert.Empty(Coverage.Problems(Walked(Down, Calc), Inventory));

        var unknown = new ReferenceScript("tests/scripts/axDown/02-unknown.txt", ["# Workflow: W", "start down", "do Fnid", "adopt", "do Nothing at all"]);
        var problems = Coverage.Problems(Walked(unknown), Inventory);

        Assert.Equal(3, problems.Count);
        Assert.Equal("axCalc has commands in the inventory and no script in tests/scripts/axCalc.", problems[0]);
        Assert.Equal("tests/scripts/axDown/02-unknown.txt, line 3: do Fnid: no row of axDown in the inventory has that name once.", problems[1]);
        Assert.StartsWith("tests/scripts/axDown/02-unknown.txt, line 5: do Nothing at all: no app's rows find it once", problems[2], StringComparison.Ordinal);

        // A page that cannot read a step says so at its end.
        Assert.Contains("What the page cannot read:", Coverage.Page(Walked(unknown), Inventory, null, unreached: false).Split('\n'));
    }

    [Fact]
    public void Rows_every_app_has_are_those_whose_line_of_the_inventory_is_the_same_in_each()
    {
        Assert.Single(Coverage.EveryApp(Inventory));
        Assert.Empty(Coverage.EveryApp([Inventory[0]]));
        Assert.Equal("axCalc", Coverage.AppNamed(Inventory, "calc"));
        Assert.Equal("axDown", Coverage.AppNamed(Inventory, "AXDOWN"));
        Assert.Null(Coverage.AppNamed(Inventory, "nothing"));
    }
}

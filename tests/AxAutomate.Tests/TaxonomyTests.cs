using System.Text.Json;
using AxAutomate.Core;
using AxKit.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The tasks a person does at a computer as a hierarchy (<see cref="Taxonomy"/>, <c>docs/axKit/taxonomy.json</c>,
/// <c>tools/taxonomy.ps1</c>): the repository's file holds (every task of <c>computer-tasks.json</c> and every goal of
/// the window scripts placed once, ids unique and of their parent, each way, rung and reach from its closed list) and its
/// page is current; and, on small files of their own, each fault the check names, the ways and the lowest rung computed
/// from a goal's steps, and the links. That the page is current is also <c>tools/taxonomy.ps1 -Check</c>'s, in
/// <c>tools/pages.ps1 -Check</c>.
/// </summary>
[Trait("Holds", "documents")]
public sealed class TaxonomyTests
{
    // ---- the repository ----

    private static string Root => SourceTexts.RepositoryRoot();

    private static string Read(string path) => File.ReadAllText(Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar)));

    private static IReadOnlyList<InventoryApp> RepositoryInventory() => CommandInventory.Read(Read("docs/axKit/window-commands.json"));

    private static List<ReferenceScript> RepositoryScripts()
    {
        var folder = Path.Combine(Root, "tests", "scripts");
        return [.. Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .Select(path => new ReferenceScript(path, File.ReadAllLines(Path.Combine(Root, path))))];
    }

    private static List<(string Id, string Title)> RepositoryTasks() => [.. RepositoryReaches().Select(task => (task.Id, task.Title))];

    private static List<(string Id, string Title, string Reach)> RepositoryReaches()
    {
        using var document = JsonDocument.Parse(Read("docs/axKit/computer-tasks.json"));
        return [.. document.RootElement.GetProperty("tasks").EnumerateArray().Select(task =>
            (task.GetProperty("id").GetString()!, task.GetProperty("title").GetString()!, task.GetProperty("axKit").GetProperty("reach").GetString()!))];
    }

    [Fact]
    public void Every_task_is_as_far_reached_as_computer_tasks_json_says_of_the_tasks_it_holds()
    {
        var file = Taxonomy.Read(Read(Taxonomy.FilePath))!;
        var reaches = RepositoryReaches();

        Assert.Empty(Taxonomy.ReachDisagreements(file, [.. reaches.Select(task => (task.Id, task.Reach))]));
        // Not by looking at nothing: the list says some tasks are reached in part.
        Assert.Contains(reaches, task => task.Reach == "in part");
    }

    [Fact]
    public void The_ids_and_the_workflows_placed_whole_hold_to_the_baseline()
    {
        var file = Taxonomy.Read(Read(Taxonomy.FilePath))!;
        var baseline = Taxonomy.ReadBaseline(Read(Taxonomy.BaselinePath));
        Assert.NotNull(baseline);
        var walked = Coverage.Walk(RepositoryScripts(), RepositoryInventory());

        Assert.Empty(Taxonomy.BaselineProblems(file, walked, baseline));
        Assert.True(baseline.Ids.Count >= Taxonomy.Ids(file).Count(), "the baseline holds fewer ids than the file.");
        Assert.NotEmpty(baseline.Whole);
        Assert.Equal(Taxonomy.WriteBaseline(baseline), Read(Taxonomy.BaselinePath).Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Fact]
    public void Every_link_of_the_page_to_the_benchmark_names_a_row_it_has()
    {
        var headings = File.ReadAllLines(Path.Combine(Root, "docs", "why", "benchmark.md"))
            .Where(line => line.StartsWith("### ", StringComparison.Ordinal)).Select(line => Taxonomy.Slug(line[4..])).ToHashSet(StringComparer.Ordinal);
        var links = System.Text.RegularExpressions.Regex.Matches(Read(Taxonomy.PagePath), @"\(benchmark\.md#([^)]+)\)").Select(match => match.Groups[1].Value).ToList();

        Assert.True(links.Count >= 73, $"the page links {links.Count} rows of the benchmark.");
        Assert.All(links, anchor => Assert.True(headings.Contains(anchor), $"benchmark.md has no heading for #{anchor}."));
    }

    [Fact]
    public void The_file_places_every_computer_task_and_every_script_goal_once_with_ids_and_lists_that_hold()
    {
        var file = Taxonomy.Read(Read(Taxonomy.FilePath));
        Assert.NotNull(file);
        var inventory = RepositoryInventory();
        var walked = Coverage.Walk(RepositoryScripts(), inventory);
        var tasks = RepositoryTasks();

        Assert.Empty(Taxonomy.Problems(file, walked, [.. tasks.Select(task => task.Id)], inventory));

        // Not by looking at nothing: the file places every task of the list and as many goals as the scripts have.
        Assert.Equal(tasks.Count, Taxonomy.Tasks(file).Sum(task => task.ComputerTasks.Count));
        var goals = walked.Sum(script => script.Sections.Count(section => section.Kind == SectionKind.Goal));
        Assert.True(goals > 800, $"the scripts have {goals} goals: the walk read too few.");
        Assert.Equal(goals, Taxonomy.WaysOf(walked).Count);
    }

    [Fact]
    public void The_page_is_what_the_file_the_scripts_and_the_inventory_give()
    {
        var file = Taxonomy.Read(Read(Taxonomy.FilePath))!;
        var inventory = RepositoryInventory();
        var scripts = RepositoryScripts();
        var page = Taxonomy.Page(file, Coverage.Walk(scripts, inventory), inventory, RepositoryTasks(), Reference.Pages(scripts, inventory));

        Assert.Equal(page, Read(Taxonomy.PagePath).Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Fact]
    public void Every_link_of_the_page_to_a_workflow_page_names_a_heading_that_page_has()
    {
        var inventory = RepositoryInventory();
        var pages = Reference.Pages(RepositoryScripts(), inventory);
        foreach (var link in Taxonomy.Anchors(pages).Values)
        {
            var hash = link.IndexOf('#', StringComparison.Ordinal);
            var name = link[..hash].Replace("../axKit/workflows/", Reference.PagesFolder + "/", StringComparison.Ordinal);
            var page = Assert.Single(pages, page => page.Path == name);
            var slugs = page.Text.Split('\n').Where(line => line.StartsWith('#')).Select(line => Taxonomy.Slug(line.TrimStart('#'))).ToList();
            var anchor = link[(hash + 1)..];
            var dash = anchor.LastIndexOf('-');
            Assert.True(slugs.Contains(anchor) || (dash > 0 && int.TryParse(anchor[(dash + 1)..], out _) && slugs.Contains(anchor[..dash])), $"{link} names no heading of {name}.");
        }
    }

    // ---- small files of their own ----

    private static ListedCommand Row(string label, string menu, string key, bool keyOnly = false, bool ai = true, string keyText = "") =>
        new(label, menu, key, [], keyText, "read", Checked: null, KeyOnly: keyOnly, Ai: ai, Now: string.Empty);

    /// <summary>axDown with Find (a key and a menu item), Word wrap (a menu item without a key), Rename (a key with no menu item) and the rows the rungs name.</summary>
    private static readonly IReadOnlyList<InventoryApp> Inventory =
    [
        new("axDown",
        [
            Row("Find", "Navigation", "ctrl+f"),
            Row("Word wrap", "Options", string.Empty),
            Row("Rename", string.Empty, "f2", keyOnly: true, ai: false),
            Row("Command palette", "Help", "f1", keyText: "F1"),
            Row("Ask about this window", "axKit, Claude", "shift+f1", keyText: "Shift+F1"),
            Row("axHelp, access layer for Claude Code", "axKit, Access layers", "ctrl+shift+f9", keyText: "Ctrl+Shift+F9"),
        ]),
    ];

    private static readonly ReferenceScript Script = new("tests/scripts/axDown/01-work.txt",
    [
        "# Workflow: Work in axDown",
        "start down {temp}\\a.md",
        "# Goal: Move through the text",
        "keys down down end",
        "type word",
        "# Goal: Find a word",
        "do Find",
        "type word",
        "keys enter",
        "# Goal: Wrap the lines",
        "menu Word wrap",
        "# Goal: Rename it",
        "keys f2",
        "# Goal: Jump by a letter",
        "keys h",
        "# Goal: Press an unknown name",
        "do Nothing of that name",
        "# Goal: Only look",
        "expect said hello",
        "# Check: Nothing else",
        "keys ctrl+s",
    ]);

    private static IReadOnlyList<CoveredScript> Walked() => Coverage.Walk([Script], Inventory);

    private static GoalWays Goal(string title) => Assert.Single(Taxonomy.WaysOf(Walked()), goal => goal.Goal == title);

    [Fact]
    public void Each_goal_gets_its_ways_from_its_steps_and_the_inventory_and_a_check_is_no_goal()
    {
        Assert.Equal(7, Taxonomy.WaysOf(Walked()).Count);

        // The arrows and typing alone: navigation. Its page is no way.
        Assert.Equal(["navigation"], Goal("Move through the text").Ways);

        // A command with a key and a menu item, beside typing: a shortcut, a menu and the palette, not navigation alone;
        // not axHelp step by step, since typing is no command.
        Assert.Equal(["shortcut", "menu", "palette"], Goal("Find a word").Ways);

        // A menu item without a key, open to axKit Tools: the menu, the palette and axHelp step by step, no shortcut.
        Assert.Equal(["menu", "palette", "axhelp"], Goal("Wrap the lines").Ways);

        // A key with no menu item, closed to axKit Tools: a shortcut alone.
        Assert.Equal(["shortcut"], Goal("Rename it").Ways);

        // A letter of the place: a shortcut, never a menu.
        Assert.Equal(["shortcut"], Goal("Jump by a letter").Ways);

        // A command the inventory does not find: no way is claimed.
        Assert.Empty(Goal("Press an unknown name").Ways);

        // No step of input: on no page, so no way at all.
        Assert.Empty(Goal("Only look").Ways);
    }

    [Fact]
    public void A_goal_stands_on_its_page_when_it_has_a_step_of_input_and_that_is_no_way()
    {
        Assert.True(Goal("Move through the text").OnPage);
        Assert.True(Goal("Press an unknown name").OnPage);
        Assert.False(Goal("Only look").OnPage);
        Assert.All(Taxonomy.WaysOf(Walked()), goal => Assert.Equal(goal.AxHelpRuns, goal.Ways.Contains("axhelp")));
    }

    [Fact]
    public void Each_goal_is_counted_at_the_highest_rung_its_steps_need_and_AI_help_apart()
    {
        // Plain keys and keys of the place: the keys of the window alone.
        Assert.Equal("keys", Goal("Move through the text").Rung);
        Assert.Equal("keys", Goal("Jump by a letter").Rung);
        // Typing and a menu item: the menu bar, the higher of the two.
        Assert.Equal("menu", Goal("Find a word").Rung);
        Assert.Equal("menu", Goal("Wrap the lines").Rung);
        // A key with no menu item: the palette, which lists those keys.
        Assert.Equal("palette", Goal("Rename it").Rung);
        // A step the walk does not match: a gap of the reading, so no rung, and the step named with its cause.
        Assert.Equal(string.Empty, Goal("Press an unknown name").Rung);
        Assert.Equal([new UnmatchedStep("do Nothing of that name", "inventory")], Goal("Press an unknown name").Unmatched);
        // On no page: no rung at all, and no step unmatched.
        Assert.Equal(string.Empty, Goal("Only look").Rung);
        Assert.Empty(Goal("Only look").Unmatched);
        Assert.Empty(Goal("Find a word").Unmatched);
    }

    /// <summary>Steps of each cause: a numbered entry, a shell of the computer, a command not listed, and two steps in a window the script adopts.</summary>
    private static readonly ReferenceScript Causes = new("tests/scripts/axDown/02-causes.txt",
    [
        "# Workflow: Steps the walk does not match",
        "start down {temp}\\a.md",
        "# Goal: Open a recent file by its number",
        "menu 1. notes.md",
        "# Goal: Switch to a shell of the computer",
        "menu Windows PowerShell",
        "# Goal: Hide the toolbar",
        "menu Hide the toolbar",
        "# Goal: Wrap the lines of a window taken over",
        "adopt",
        "menu Word wrap",
        "keys ctrl+a",
    ]);

    [Fact]
    public void Each_step_the_walk_does_not_match_is_given_its_cause()
    {
        var walked = Coverage.Walk([Causes], Inventory);
        var named = new List<TaxonomyNamedStep> { new("axDown", "menu Windows PowerShell", "a shell of the computer") };
        GoalWays Of(string title, IReadOnlyList<TaxonomyNamedStep>? names = null) => Assert.Single(Taxonomy.WaysOf(walked, names), goal => goal.Goal == title);

        Assert.Equal([new UnmatchedStep("menu 1. notes.md", "numbered")], Of("Open a recent file by its number").Unmatched);
        Assert.Equal([new UnmatchedStep("menu Windows PowerShell", "inventory")], Of("Switch to a shell of the computer").Unmatched);
        Assert.Equal([new UnmatchedStep("menu Windows PowerShell", "named")], Of("Switch to a shell of the computer", named).Unmatched);
        Assert.Equal([new UnmatchedStep("menu Hide the toolbar", "inventory")], Of("Hide the toolbar", named).Unmatched);
        // After adopt the script names no app: Word wrap, a row of axDown, is not asked for, nor Ctrl+A.
        Assert.Equal([new UnmatchedStep("menu Word wrap", "adopted"), new UnmatchedStep("keys ctrl+a", "adopted")], Of("Wrap the lines of a window taken over").Unmatched);
        Assert.All(Taxonomy.WaysOf(walked, named), goal => Assert.Equal(string.Empty, goal.Rung));
    }

    [Fact]
    public void A_named_step_names_a_step_left_unmatched_as_a_command_the_inventory_does_not_list()
    {
        var named = Good.Replace("\"activities\": [", "\"namedSteps\": [ { \"app\": \"axDown\", \"step\": \"do Nothing of that name\", \"why\": \"W\" } ], \"activities\": [", StringComparison.Ordinal);
        Assert.Empty(ProblemsOf(named));
        Assert.Equal("named", Assert.Single(Taxonomy.WaysOf(Walked(), Taxonomy.Read(named)!.NamedSteps), goal => goal.Goal == "Press an unknown name").Unmatched[0].Cause);

        // A step the walk matches, and a named step without its why.
        Assert.Contains(ProblemsOf(named.Replace("\"do Nothing of that name\"", "\"do Find\"", StringComparison.Ordinal)),
            problem => problem.Contains("is no step of that app the walk leaves unmatched", StringComparison.Ordinal));
        Assert.Contains(ProblemsOf(named.Replace("\"why\": \"W\"", "\"why\": \"\"", StringComparison.Ordinal)),
            problem => problem.Contains("lacks its app, its step or its why", StringComparison.Ordinal));
    }

    [Fact]
    public void A_task_a_specification_states_whole_is_stated_and_its_line_says_so()
    {
        var stated = Good.Replace("\"title\": \"Not yet\", \"reach\": \"not yet\"", "\"title\": \"Not yet\", \"reach\": \"stated\", \"spec\": \"SPEC X-1\"", StringComparison.Ordinal);
        Assert.Empty(ProblemsOf(stated));
        var page = Taxonomy.Page(Taxonomy.Read(stated)!, Walked(), Inventory, [("T01", "Scanning the inbox"), ("A.1.1", "Extracting the actions")], Reference.Pages([Script], Inventory));
        Assert.Contains("- Not yet: stated, as SPEC X-1 states it whole; no window script walks it yet.", page, StringComparison.Ordinal);
        Assert.Contains("Tasks: 3: reaches 1, stated 1, in part 1, not yet 0.", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_write_of_the_pages_never_confirms_the_baseline()
    {
        // Only a person confirms a goal added to a workflow placed whole: tools/pages.ps1 never passes the switch.
        var pages = Read("tools/pages.ps1");
        Assert.DoesNotContain("-Confirm", pages, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("--confirm", pages, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("--confirm", Read("tools/taxonomy.ps1"), StringComparison.Ordinal);
    }

    [Fact]
    public void AxHelp_could_run_a_goal_only_when_every_step_is_a_command_open_to_axKit_Tools()
    {
        Assert.True(Goal("Wrap the lines").AxHelpRuns);
        // Typing beside the command, and a key no tool may press.
        Assert.False(Goal("Find a word").AxHelpRuns);
        Assert.False(Goal("Rename it").AxHelpRuns);
    }

    private const string Good = """
        {
          "format": "axkit-taxonomy 1",
          "ways": [
            { "id": "navigation", "name": "N", "what": "W" }, { "id": "shortcut", "name": "N", "what": "W" },
            { "id": "menu", "name": "N", "what": "W" }, { "id": "palette", "name": "N", "what": "W" }, { "id": "axhelp", "name": "N", "what": "W" }
          ],
          "rungs": [
            { "id": "keys", "name": "The keys of the window alone", "label": "", "menu": "", "what": "W" },
            { "id": "menu", "name": "The menu bar", "label": "", "menu": "", "what": "W" },
            { "id": "palette", "name": "The command palette", "label": "Command palette", "menu": "Help", "what": "W" },
            { "id": "ask-window", "name": "Ask about this window", "label": "Ask about this window", "menu": "axKit, Claude", "what": "W" },
            { "id": "axhelp", "name": "axHelp", "label": "axHelp, access layer for Claude Code", "menu": "", "what": "W" }
          ],
          "moments": [ { "id": "named-goal", "question": "How?", "rungs": ["menu", "palette", "ask-window"] } ],
          "activities": [
            { "id": "documents", "title": "Read and write", "goals": [
              { "id": "documents.write", "title": "Write text", "tasks": [
                { "id": "documents.write.find", "title": "Find", "reach": "reaches", "computerTasks": ["T01"], "scripts": [
                  { "workflow": "Work in axDown", "goals": ["Move through the text", "Find a word", "Wrap the lines", "Rename it"] },
                  { "workflow": "Work in axDown", "goals": ["Jump by a letter", "Press an unknown name", "Only look"] } ] },
                { "id": "documents.write.part", "title": "In part", "reach": "in part", "computerTasks": ["A.1.1"], "through": "documents.write.find" },
                { "id": "documents.write.none", "title": "Not yet", "reach": "not yet" }
              ] } ] }
          ]
        }
        """;

    private static readonly string[] TaskIds = ["T01", "A.1.1"];

    private static IReadOnlyList<string> ProblemsOf(string json) => Taxonomy.Problems(Taxonomy.Read(json)!, Walked(), TaskIds, Inventory);

    [Fact]
    public void A_file_that_holds_has_no_problem()
    {
        Assert.Empty(ProblemsOf(Good));
    }

    [Fact]
    public void The_rungs_without_AI_stand_in_the_codes_order()
    {
        var swapped = Good.Replace("{ \"id\": \"keys\", \"name\"", "{ \"id\": \"swap\", \"name\"", StringComparison.Ordinal)
            .Replace("{ \"id\": \"menu\", \"name\"", "{ \"id\": \"keys\", \"name\"", StringComparison.Ordinal)
            .Replace("{ \"id\": \"swap\", \"name\"", "{ \"id\": \"menu\", \"name\"", StringComparison.Ordinal);

        Assert.Contains(ProblemsOf(swapped), problem => problem.Contains("out of the code's order", StringComparison.Ordinal));
    }

    private const string Baseline = """
        {
          "format": "axkit-taxonomy-baseline 1",
          "ids": ["documents", "documents.write", "documents.write.find", "documents.write.none", "documents.write.part"],
          "retired": [],
          "whole": []
        }
        """;

    private static IReadOnlyList<string> BaselineProblemsOf(string json, string baseline) =>
        Taxonomy.BaselineProblems(Taxonomy.Read(json)!, Walked(), Taxonomy.ReadBaseline(baseline)!);

    /// <summary>The good file with its one task's goals placed as a whole workflow.</summary>
    private static readonly string Whole = Good.Replace(
        "{ \"workflow\": \"Work in axDown\", \"goals\": [\"Move through the text\", \"Find a word\", \"Wrap the lines\", \"Rename it\"] },", string.Empty, StringComparison.Ordinal)
        .Replace("{ \"workflow\": \"Work in axDown\", \"goals\": [\"Jump by a letter\", \"Press an unknown name\", \"Only look\"] }", "{ \"workflow\": \"Work in axDown\" }", StringComparison.Ordinal);

    [Fact]
    public void A_file_that_holds_to_its_baseline_has_no_problem_and_a_write_keeps_the_baseline_as_it_is()
    {
        Assert.Empty(BaselineProblemsOf(Good, Baseline));
        var baseline = Taxonomy.ReadBaseline(Baseline)!;
        Assert.Equal(baseline.Ids, Taxonomy.Grown(Taxonomy.Read(Good)!, Walked(), baseline).Ids);
        Assert.Equal(Taxonomy.WriteBaseline(baseline), Taxonomy.WriteBaseline(Taxonomy.ReadBaseline(Taxonomy.WriteBaseline(baseline))!));
        Assert.Empty(Taxonomy.ReadBaseline(null)!.Ids);
        Assert.Null(Taxonomy.ReadBaseline("{ \"format\": \"another\" }"));
    }

    [Theory]
    // A new id not taken in; an id renamed (the old one gone, unretired); a retired id used again or without why.
    [InlineData("\"id\": \"documents.write.none\"", "\"id\": \"documents.write.never\"", "", "", "is not in the baseline")]
    [InlineData("\"id\": \"documents.write.none\"", "\"id\": \"documents.write.never\"", "", "", "is in the file no more")]
    [InlineData("", "", "\"retired\": []", "\"retired\": [{ \"id\": \"documents.write.none\", \"why\": \"Merged.\" }]", "is retired and in the file again")]
    [InlineData("", "", "\"retired\": []", "\"retired\": [{ \"id\": \"documents.write.gone\", \"why\": \"\" }]", "lacks its why, or was never in the baseline")]
    // A merged task's id retired with the id that holds it now, which must be one of the file.
    [InlineData("\"id\": \"documents.write.none\"", "\"id\": \"documents.write.never\"", "\"retired\": []", "\"retired\": [{ \"id\": \"documents.write.none\", \"why\": \"Merged.\", \"replacedBy\": \"documents.write.nowhere\" }]", "is replaced by 'documents.write.nowhere', which is no id of the file")]
    public void Each_fault_of_the_baseline_is_named(string find, string put, string baselineFind, string baselinePut, string expected)
    {
        var file = find.Length == 0 ? Good : Good.Replace(find, put, StringComparison.Ordinal);
        var baseline = baselineFind.Length == 0 ? Baseline : Baseline.Replace(baselineFind, baselinePut, StringComparison.Ordinal);

        Assert.Contains(BaselineProblemsOf(file, baseline), problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void A_merged_task_retired_with_the_id_that_holds_it_has_no_problem()
    {
        var file = Good.Replace("\"id\": \"documents.write.none\"", "\"id\": \"documents.write.never\"", StringComparison.Ordinal);
        var baseline = Baseline.Replace("\"documents.write.part\"]", "\"documents.write.part\", \"documents.write.never\"]", StringComparison.Ordinal)
            .Replace("\"retired\": []", "\"retired\": [{ \"id\": \"documents.write.none\", \"why\": \"Merged.\", \"replacedBy\": \"documents.write.find\" }]", StringComparison.Ordinal);

        Assert.Empty(BaselineProblemsOf(file, baseline));
        var read = Taxonomy.ReadBaseline(baseline)!;
        Assert.Equal("documents.write.find", Assert.Single(read.Retired).ReplacedBy);
        Assert.Contains("\"replacedBy\": \"documents.write.find\"", Taxonomy.WriteBaseline(read), StringComparison.Ordinal);
    }

    [Fact]
    public void A_goal_added_to_a_workflow_placed_whole_is_named_until_Confirm_takes_it_in()
    {
        Assert.Contains("{ \"workflow\": \"Work in axDown\" }", Whole, StringComparison.Ordinal);
        var file = Taxonomy.Read(Whole)!;
        Assert.Empty(Taxonomy.Problems(file, Walked(), TaskIds, Inventory));
        var counted = Baseline.Replace("\"whole\": []", "\"whole\": [{ \"workflow\": \"Work in axDown\", \"goals\": 7 }]", StringComparison.Ordinal);
        Assert.Empty(BaselineProblemsOf(Whole, counted));

        // The workflow had six goals when the baseline confirmed it: the seventh is named.
        var older = Baseline.Replace("\"whole\": []", "\"whole\": [{ \"workflow\": \"Work in axDown\", \"goals\": 6 }]", StringComparison.Ordinal);
        Assert.Contains(BaselineProblemsOf(Whole, older), problem => problem.Contains("has 7 goals and the baseline 6", StringComparison.Ordinal));
        Assert.Contains(BaselineProblemsOf(Whole, Baseline), problem => problem.Contains("has 7 goals and the baseline none", StringComparison.Ordinal));
        // tools/taxonomy.ps1 -Confirm takes it in (Grown is what -Confirm writes).
        var grown = Taxonomy.Grown(file, Walked(), Taxonomy.ReadBaseline(older)!);
        Assert.Equal([new TaxonomyWhole("Work in axDown", 7)], grown.Whole);
        // A workflow no longer placed whole is named too.
        Assert.Contains(BaselineProblemsOf(Good, counted), problem => problem.Contains("is so placed no more", StringComparison.Ordinal));
    }

    [Fact]
    public void A_task_whose_reach_differs_from_the_computer_task_it_holds_is_named()
    {
        var file = Taxonomy.Read(Good)!;
        Assert.Empty(Taxonomy.ReachDisagreements(file, [("T01", "reaches"), ("A.1.1", "in part")]));
        Assert.Contains(Taxonomy.ReachDisagreements(file, [("T01", "not yet"), ("A.1.1", "in part")]),
            problem => problem.Contains("which computer-tasks.json says is 'not yet'", StringComparison.Ordinal));
    }

    [Fact]
    public void A_file_of_another_format_is_not_read()
    {
        Assert.Null(Taxonomy.Read(Good.Replace("axkit-taxonomy 1", "axkit-taxonomy 2", StringComparison.Ordinal)));
        Assert.Null(Taxonomy.Read("not json"));
    }

    [Theory]
    // A computer task placed twice, and one never.
    [InlineData("\"computerTasks\": [\"A.1.1\"], \"through\"", "\"computerTasks\": [\"T01\"], \"through\"", "is placed 2 times")]
    [InlineData("\"computerTasks\": [\"A.1.1\"], \"through\"", "\"computerTasks\": [\"A.1.2\"], \"through\"", "which is no task of computer-tasks.json")]
    // A goal of a script never placed, one placed twice, and one no script has.
    [InlineData("\"Jump by a letter\", ", "", "is placed under no task")]
    [InlineData("\"Jump by a letter\", ", "\"Find a word\", ", "is placed 2 times")]
    [InlineData("\"Jump by a letter\", ", "\"Jump by two letters\", ", "which that script does not have")]
    [InlineData("\"workflow\": \"Work in axDown\", \"goals\": [\"Move", "\"workflow\": \"Work in axWord\", \"goals\": [\"Move", "the label of no script")]
    // A whole workflow beside its goals placed one by one.
    [InlineData("{ \"workflow\": \"Work in axDown\", \"goals\": [\"Jump by a letter\", \"Press an unknown name\", \"Only look\"] }", "{ \"workflow\": \"Work in axDown\" }", "placed whole once, or goal by goal")]
    // Ids twice, or not of their parent.
    [InlineData("\"id\": \"documents.write.none\"", "\"id\": \"documents.write.part\"", "is twice")]
    [InlineData("\"id\": \"documents.write.none\"", "\"id\": \"files.write.none\"", "its id is not 'documents.write.'")]
    [InlineData("\"id\": \"documents\", \"title\"", "\"id\": \"Documents\", \"title\"", "not a name in lower case")]
    // A goal's title that names a key.
    [InlineData("\"title\": \"Write text\"", "\"title\": \"Press Ctrl+S to save\"", "names a key")]
    // A reach not of the list, and a reach the goals do not bear out.
    [InlineData("\"reach\": \"not yet\"", "\"reach\": \"almost\"", "has the reach 'almost'")]
    [InlineData("\"reach\": \"not yet\"", "\"reach\": \"reaches\"", "has neither goals of the scripts nor a through")]
    [InlineData("\"through\": \"documents.write.find\"", "\"through\": \"documents.write.none\"", "which is no task with goals of the scripts")]
    [InlineData("\"title\": \"Not yet\", \"reach\": \"not yet\"", "\"title\": \"Not yet\", \"reach\": \"not yet\", \"through\": \"documents.write.find\"", "is not reached yet and has")]
    // A spec: only for a task reached in part, and alone.
    [InlineData("\"title\": \"Not yet\", \"reach\": \"not yet\"", "\"title\": \"Not yet\", \"reach\": \"not yet\", \"spec\": \"SPEC X-1\"", "is not reached yet and has")]
    [InlineData("\"title\": \"Not yet\", \"reach\": \"not yet\"", "\"title\": \"Not yet\", \"reach\": \"in part\"", "nor a through nor a spec")]
    [InlineData("\"title\": \"Not yet\", \"reach\": \"not yet\"", "\"title\": \"Not yet\", \"reach\": \"reaches\", \"spec\": \"SPEC X-1\"", "reaches by a spec alone")]
    [InlineData("\"through\": \"documents.write.find\"", "\"through\": \"documents.write.find\", \"spec\": \"SPEC X-1\"", "more than one of goals of the scripts, a through and a spec")]
    // Stated: a spec alone, never without one, nor beside goals or a through.
    [InlineData("\"title\": \"Not yet\", \"reach\": \"not yet\"", "\"title\": \"Not yet\", \"reach\": \"stated\"", "is stated and has no spec")]
    [InlineData("\"reach\": \"in part\", \"computerTasks\": [\"A.1.1\"], \"through\"", "\"reach\": \"stated\", \"spec\": \"SPEC X-1\", \"computerTasks\": [\"A.1.1\"], \"through\"", "is stated and has no spec, or has goals of the scripts or a through")]
    // The ways not the code's closed list; a moment's rung not in the list; a rung the code needs missing; a rung's row no app has.
    [InlineData("{ \"id\": \"axhelp\", \"name\": \"N\", \"what\": \"W\" }", "{ \"id\": \"voice\", \"name\": \"N\", \"what\": \"W\" }", "the code computes")]
    [InlineData("\"rungs\": [\"menu\", \"palette\", \"ask-window\"]", "\"rungs\": [\"menu\", \"palette\", \"oracle\"]", "names the rung 'oracle'")]
    [InlineData("\"rungs\": [\"menu\", \"palette\", \"ask-window\"]", "\"rungs\": [\"menu\", \"menu\"]", "names a rung twice")]
    [InlineData("{ \"id\": \"menu\", \"name\": \"The menu bar\"", "{ \"id\": \"bar\", \"name\": \"The menu bar\"", "the rung 'menu', which the code gives goals")]
    [InlineData("\"label\": \"Command palette\", \"menu\": \"Help\"", "\"label\": \"Command palette\", \"menu\": \"View\"", "which no app of the inventory has")]
    [InlineData("{ \"id\": \"ask-window\", \"name\"", "{ \"id\": \"ask-us\", \"name\"", "the rung 'ask-window', which the code gives goals")]
    // A moment's rungs out of the file's order, and the rungs without AI out of the code's.
    [InlineData("\"rungs\": [\"menu\", \"palette\", \"ask-window\"]", "\"rungs\": [\"palette\", \"menu\"]", "out of the file's order")]
    public void Each_fault_is_named(string find, string put, string expected)
    {
        Assert.Contains(find, Good, StringComparison.Ordinal);
        var problems = ProblemsOf(Good.Replace(find, put, StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void The_page_counts_the_ways_and_the_rungs_and_links_each_goal_and_each_benchmark_row()
    {
        var walked = Walked();
        var pages = Reference.Pages([Script], Inventory);
        var page = Taxonomy.Page(Taxonomy.Read(Good)!, walked, Inventory, [("T01", "Scanning the inbox"), ("A.1.1", "Extracting the actions")], pages);

        Assert.Contains("- Activities: 1. Goals: 1. Tasks: 3: reaches 1, stated 0, in part 1, not yet 1.", page, StringComparison.Ordinal);
        Assert.Contains("- Goals of the window scripts placed: 7.", page, StringComparison.Ordinal);
        Assert.Contains("- By way, of those goals: N 1, N 3, N 2, N 2, N 1.", page, StringComparison.Ordinal);
        Assert.Contains("- On a workflow page, which AI help reads: 6. That is no way of its own:", page, StringComparison.Ordinal);
        Assert.Contains("- By the lowest rung of help that needs no AI: The keys of the window alone 2, The menu bar 2, The command palette 1, a step the walk does not match to a row of the inventory 1, no rung 1.", page, StringComparison.Ordinal);
        Assert.Contains("- With a step the walk does not match to a row of the inventory: 1. A gap of the reading, not of the person:", page, StringComparison.Ordinal);
        Assert.Contains("- On no rung at all, without such a step: 1.", page, StringComparison.Ordinal);
        Assert.Contains("### A command the inventory does not list yet: 1", page, StringComparison.Ordinal);
        Assert.Contains("- Press an unknown name (axDown, \"Work in axDown\"): `do Nothing of that name`.", page, StringComparison.Ordinal);
        Assert.DoesNotContain("AI help alone", page, StringComparison.Ordinal);
        Assert.Contains("1. The keys of the window alone: no key and no menu item, in every window.", page, StringComparison.Ordinal);
        // The palette's key and where it is, read from the inventory; the menu bar's key is Windows' own.
        Assert.Contains("3. The command palette: F1, the Help menu, in 1 of 1 apps.", page, StringComparison.Ordinal);
        Assert.Contains("2. The menu bar: Alt, Windows' own key, in every window.", page, StringComparison.Ordinal);
        Assert.Contains("[T01, Scanning the inbox](benchmark.md#t01-scanning-the-inbox)", page, StringComparison.Ordinal);
        Assert.Contains("[Find a word](../axKit/workflows/axDown.md#find-a-word)", page, StringComparison.Ordinal);
        Assert.Contains("- In part: in part, by the goals of \"Find\". 7 goals of the scripts.", page, StringComparison.Ordinal);
        Assert.Contains("- Not yet: not yet.", page, StringComparison.Ordinal);
        Assert.EndsWith("\n", page, StringComparison.Ordinal);
    }

    [Fact]
    public void An_anchor_is_made_as_GitHub_makes_it_and_a_heading_met_again_is_numbered()
    {
        Assert.Equal("t07-finding-a-half-remembered-document", Taxonomy.Slug("T07: Finding a half-remembered document"));
        Assert.Equal("b21-organising-research-materials-into-folders", Taxonomy.Slug("B.2.1: Organising research materials into folders"));
        Assert.Equal("hear-claudes-reply", Taxonomy.Slug("Hear Claude's reply"));

        var anchors = Taxonomy.Anchors([new ReferencePage("docs/axKit/workflows/axStart.md", "# axStart: workflows\n\n## Find a program\n\n### Quit axStart\n\n## Find an app\n\n### Quit axStart\n\n## Whole\n\n1. Press F1.\n")]);
        Assert.Equal("../axKit/workflows/axStart.md#quit-axstart", anchors["Find a program\nQuit axStart"]);
        Assert.Equal("../axKit/workflows/axStart.md#quit-axstart-1", anchors["Find an app\nQuit axStart"]);
        // A script with no goal line is one goal under its workflow's heading.
        Assert.Equal("../axKit/workflows/axStart.md#whole", anchors["Whole\nWhole"]);
    }
}

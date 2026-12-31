using AxWorkflow.Core;
using AxKit.Core;

namespace AxWorkflow.Tests;

/// <summary>
/// The lint of the window scripts (<see cref="ScriptLint"/>, tools/lint-scripts.ps1): it reads stand-in scripts and
/// plays nothing; a clean script has no fault, and each kind of fault is found on its line, one test a kind, by the
/// rule the tests or the runner already hold. That the repository's scripts lint clean is not held here: the lint is
/// run on the scripts a work changed, at the hand-back.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class ScriptLintTests
{
    private const string Path = "tests/scripts/axDown/05-example.txt";

    private static ListedCommand Row(string label, string menu, string key) =>
        new(label, menu, key, [], string.Empty, "read", Checked: null, KeyOnly: false, Ai: true, Now: string.Empty);

    /// <summary>axDown's Find and Go to line, with their keys.</summary>
    private static readonly IReadOnlyList<InventoryApp> Inventory =
        [new("axDown", [Row("Find", "Navigation", "ctrl+f"), Row("Go to line", "Navigation", "ctrl+g")])];

    /// <summary>A script that breaks no rule: a setup, a goal with its input steps, a check after it.</summary>
    private static readonly string[] Clean =
    [
        "# Workflow: Find a word",
        "# axDown, a stand-in for the lint.",
        "file find.md apple",
        "start down {temp}\\find.md",
        "expect focus find.md",
        "",
        "# Goal: Find a word in the text",
        "do Find",
        "type apple",
        "keys enter",
        "expect focus find.md",
        "# Check: A word that is not there is said as not found",
        "do Find",
        "type pear",
        "keys enter",
        "expect said Not found",
    ];

    private static IReadOnlyList<LintFault> Lint(string[] lines, string path = Path, string[]? folder = null, IReadOnlyList<GoalCount>? baseline = null) =>
        ScriptLint.Faults([new LintScript(path, lines, folder ?? [System.IO.Path.GetFileName(path)])], Inventory, baseline);

    private static LintFault One(IReadOnlyList<LintFault> faults, string kind)
    {
        var fault = Assert.Single(faults);
        Assert.Equal(kind, fault.Kind);
        return fault;
    }

    [Fact]
    public void A_clean_script_has_no_fault()
    {
        Assert.Empty(Lint(Clean));
    }

    [Fact]
    public void A_fault_is_one_line_with_its_file_and_line()
    {
        var fault = new LintFault(Path, 7, ScriptLint.Title, "the title is twice.");
        Assert.Equal("tests/scripts/axDown/05-example.txt, line 7: title: the title is twice.", fault.Say());
    }

    [Fact]
    public void A_step_the_runner_does_not_know_or_would_refuse_is_found()
    {
        string[] lines = [.. Clean[..10], "press enter", "wait soon", "iffound keys enter", .. Clean[10..]];
        var faults = Lint(lines);

        Assert.All(faults, fault => Assert.Equal(ScriptLint.Step, fault.Kind));
        Assert.Equal([11, 12, 13], faults.Select(fault => fault.Line));
        Assert.Contains("\"press\" is no step the runner knows", faults[0].Text, StringComparison.Ordinal);
        Assert.Contains("needs a whole number of milliseconds", faults[1].Text, StringComparison.Ordinal);
        Assert.Contains("iffound without a try before it", faults[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_number_another_script_of_the_folder_has_is_found_and_a_letter_makes_a_number_of_its_own()
    {
        var fault = One(Lint(Clean, folder: ["05-example.txt", "05-other.txt", "12-last.txt"]), ScriptLint.Number);
        Assert.Equal(1, fault.Line);
        Assert.Contains("its number 5 is 05-other.txt's too", fault.Text, StringComparison.Ordinal);
        Assert.Contains("13 is the next", fault.Text, StringComparison.Ordinal);

        Assert.Empty(Lint(Clean, folder: ["05-example.txt", "05b-other.txt", "5c-more.txt"]));
    }

    [Fact]
    public void A_check_put_inside_a_goal_is_found()
    {
        // The check's line came after the goal's line and before its steps: the goal holds no step of its own.
        string[] lines = [.. Clean[..7], "# Check: The field is there", "expect focus find.md", "do Find", "type apple", "keys enter"];
        var fault = One(Lint(lines), ScriptLint.CheckInGoal);
        Assert.Equal(7, fault.Line);
        Assert.Contains("before the check of line 8", fault.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_goal_the_baseline_counts_that_the_script_lost_is_found()
    {
        // The baseline holds a goal by its title that the script renamed: GoalCounts.Lowered names it.
        IReadOnlyList<GoalCount> baseline = [new("Find a word", "Find the word", Path, 3)];
        var fault = One(Lint(Clean, baseline: baseline), ScriptLint.CheckInGoal);
        Assert.Contains("no script has this goal now", fault.Text, StringComparison.Ordinal);

        Assert.Empty(Lint(Clean, baseline: [new("Find a word", "Find a word in the text", Path, 3)]));
    }

    [Fact]
    public void A_goal_that_only_looks_is_found()
    {
        string[] lines = [.. Clean, "# Goal: See the text", "expect focus find.md"];
        var fault = One(Lint(lines), ScriptLint.EmptyGoal);
        Assert.Equal(17, fault.Line);
    }

    [Fact]
    public void A_section_title_twice_is_found_in_any_case()
    {
        string[] lines = [.. Clean, "# Goal: find a word in the text", "do Go to line", "type 1", "keys enter"];
        var fault = One(Lint(lines), ScriptLint.Title);
        Assert.Equal(17, fault.Line);
        Assert.Contains("is line 7's too", fault.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_do_step_naming_no_command_of_the_inventory_is_found()
    {
        string[] lines = [.. Clean[..7], "do Fnid", .. Clean[8..]];
        var fault = One(Lint(lines), ScriptLint.Do);
        Assert.Equal(8, fault.Line);
        Assert.StartsWith("do Fnid: no row of axDown", fault.Text, StringComparison.Ordinal);

        // Without an inventory the rule says nothing.
        Assert.Empty(ScriptLint.Faults([new LintScript(Path, lines, ["05-example.txt"])], [], null));
    }

    [Fact]
    public void A_start_of_the_real_Claude_Code_in_a_script_not_live_is_found()
    {
        const string Chat = "tests/scripts/axChatCloud/05-example.txt";
        string[] lines = ["# Workflow: Start a conversation", "mkdir st", "start chatcloud {temp}\\st", "# Goal: Say yes", "keys enter"];
        var fault = One(Lint(lines, Chat), ScriptLint.Live);
        Assert.Equal(3, fault.Line);

        // The stand-in's program, or a needs line that names a live need, is no fault; --claude after a bare -- is Claude Code's own.
        Assert.Empty(Lint(["# Workflow: W", "start chatcloud {temp}\\st --claude {temp}\\claude.cmd", "# Goal: G", "keys enter"], Chat));
        Assert.Empty(Lint(["# Workflow: W", "# Needs: Claude Code signed in and the network.", "start chatcloud {temp}\\st", "# Goal: G", "wait 1100", "keys enter"], Chat));
        Assert.Single(Lint(["# Workflow: W", "start chatcloud {temp}\\st -- --claude x", "# Goal: G", "keys enter"], Chat));
    }

    [Fact]
    public void A_key_that_answers_a_notice_too_soon_in_a_live_or_nvda_script_is_found()
    {
        const string Nvda = "tests/nvda-scripts/axDown-example.txt";
        string[] lines =
        [
            "# Workflow: Answer a question",
            "start down {temp}\\find.md",
            "# Goal: Answer it",
            "keys ctrl+o",
            "expect said Open axDown?",
            "wait 500",
            "keys tab",
            "keys enter",
        ];
        var fault = One(Lint(lines, Nvda), ScriptLint.NoticeWait);
        Assert.Equal(8, fault.Line);
        Assert.Contains("seen on line 5 after 500 ms", fault.Text, StringComparison.Ordinal);

        // A wait of 1100 ms in all, the moves between them, is none; nor is the same script on the hidden desktop alone,
        // though a step of the NVDA tier makes a script of tests/scripts one of NVDA's.
        string[] waited = [.. lines[..6], "keys tab", "wait 600", "keys enter"];
        Assert.Empty(Lint(waited, Nvda));
        Assert.Empty(Lint(lines, Path));
        Assert.Single(Lint([.. lines, "spoken"], Path));

        // A notice the user opened with a command of their own holds no key.
        string[] own = ["# Workflow: W", "start down", "# Goal: G", "menu Version", "expect state \"notice\":\"axKit", "keys escape"];
        Assert.Empty(Lint(own, Nvda));

        // A notice seen first in the words said before its state: the wait counts from there, and only its first answering key is held.
        string[] earlier = ["# Workflow: W", "start down", "# Goal: G", "keys f1", "expect spoken Report to axKit, form", "wait 1500", "type s", "expect state \"notice\":\"Report to axKit\"", "keys space"];
        Assert.Empty(Lint(earlier, Nvda));
    }
}

using System.Diagnostics;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The coordinator's page for taking a unit in (<c>tools/intake.ps1</c>; the maintainer's words of 2026-12-27), run by
/// Windows PowerShell on a copy of <c>tests/fixtures/intake</c>: the hand-back's verdict and failing checks, the
/// report's three parts, the files outside the unit's, each flag and note numbered with its answer and the unit's tool
/// calls, in that order and of that unit alone; each of the three answers (item, reflect, drop) one line appended
/// beside the report, a reflection also one line in the reflection backlog, and nothing else written; a new tool
/// without its why refused; -Answered naming each flag and note without one; -Backlog grouped by what each spec
/// improves, the new tools last; a usage error writing nothing.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class IntakeScriptTests
{
    private static ProcessResult Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "intake.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "intake.ps1 did not end");
        return result;
    }

    private static string[] LinesOf(ProcessResult result) =>
        result.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    /// <summary>The fixtures copied into the folder, the record of u7 naming the copied report; the report's path.</summary>
    private static string Fixtures(TempFolder folder)
    {
        var source = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "fixtures", "intake");
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(folder.Path, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }

        var report = Path.Combine(folder.Path, "reports", "u7.md");
        var recordFile = Path.Combine(folder.Path, "hand-back", "agent-x.json");
        var record = JsonNode.Parse(File.ReadAllText(recordFile))!.AsObject();
        record["report"] = report;
        File.WriteAllText(recordFile, record.ToJsonString());

        // The priorities list the answers' items are found in: two items, each a file with its schema and Title.
        foreach (var title in new[] { "a first item", "the page of what a change touches" })
        {
            Directory.CreateDirectory(Path.Combine(folder.Path, "priorities"));
            File.WriteAllText(Path.Combine(folder.Path, "priorities", title + ".json"), new JsonObject { ["schema"] = "item 1", ["Title"] = title }.ToJsonString());
        }

        return report;
    }

    private static string Backlog(TempFolder folder) => Path.Combine(folder.Path, "reflection", "backlog.jsonl");

    private static string[] Places(TempFolder folder) =>
        ["-HandBackFolder", Path.Combine(folder.Path, "hand-back"), "-UsageLog", Path.Combine(folder.Path, "usage.jsonl"), "-BacklogFile", Backlog(folder), "-ListsFolder", Path.Combine(folder.Path, "priorities")];

    [Fact]
    public void The_page_says_the_verdict_the_reports_parts_the_files_outside_each_flag_and_note_and_the_tool_calls_in_order()
    {
        using var folder = new TempFolder("intake");
        Fixtures(folder);

        var page = Run(["u7", .. Places(folder)]);
        var other = Run(["u8", .. Places(folder)]);

        Assert.True(page.ExitCode == 0, page.Output + page.Error);
        Assert.Equal(
            [
                "Intake of u7.",
                "The hand-back: refused, of the worktree agent-x at 2026-12-27T10:00:00+00:00.",
                "  Refused: files: 2 changed file(s) not the unit's: docs/stray.md, tools/other.ps1; take each back, or ask the coordinator to name it in the unit.",
                @"  Refused: test-1: .\test.ps1 AxKit -Class StandInTests failed (exit 1): its file names each failing test.",
                "Decisions the brief did not make:",
                "  - The stand-in prints one line a file.",
                "  - Its exit code is 3 when nothing is found.",
                "Not verified:",
                "  none",
                "Looks wrong, not touched:",
                "  - tools/other.ps1 sorts by the culture's rules.",
                "Files outside the unit's: 2.",
                "  docs/stray.md",
                "  tools/other.ps1",
                "Flags and notes: 3, 2 without an answer.",
                "  1. Flag (repeated) by agent-x: Three calls of show to find one heading. Steps: show, show, show. Answer: the item 'a heading read in one call'.",
                "  2. Note by agent-x, related to the item 'the page of what a change touches': Unit u9 changes the same script. Answer: none yet.",
                "  3. Flag (missing-tool) by agent-x: No tool lists the units in flight. Answer: none yet.",
                "Tool calls: 6: show 3, run_tests 2, touches 1.",
                "  Failed: 1 (run_tests 1).",
                "  The longest: run_tests, 184.3 s.",
            ],
            LinesOf(page));
        Assert.DoesNotContain("hand_back", page.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("Changed files", page.Printed, StringComparison.Ordinal);

        // Another unit's record and calls are its own: its hand-back ok, no file outside, no report there, one call.
        Assert.True(other.ExitCode == 0, other.Output + other.Error);
        Assert.Contains("The hand-back: ok, of the worktree agent-y", other.Printed, StringComparison.Ordinal);
        Assert.Contains("Files outside the unit's: none.", other.Printed, StringComparison.Ordinal);
        Assert.Contains("Flags and notes: none.", other.Printed, StringComparison.Ordinal);
        Assert.Contains("Tool calls: 1: hand_back 1.", other.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("Refused:", other.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_of_the_three_answers_is_a_line_beside_the_report_a_reflection_also_one_in_the_backlog_and_answered_names_each_without_one()
    {
        using var folder = new TempFolder("intake");
        var report = Fixtures(folder);
        var answers = Path.Combine(folder.Path, "reports", "u7.answers.jsonl");
        var frictions = Path.Combine(folder.Path, "reports", "u7.frictions.jsonl");
        var frictionsBefore = File.ReadAllText(frictions);
        var reportBefore = File.ReadAllText(report);
        var filesBefore = Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
        const string NewSpec = "a tool that lists the units in flight because wave.ps1 -Status reads the builds list, not the units folder";

        var open = Run(["u7", "-Answered", .. Places(folder)]);
        var newWithoutWhy = Run(["u7", "-Answer", "3", "-Reflect", "new: a tool that lists the units in flight", .. Places(folder)]);
        var dropped = Run(["u7", "-Answer", "3", "-Drop", "the units are in wave.ps1 -Status", .. Places(folder)]);
        var first = Run(["u7", "-Answer", "2", "-Item", "a first item", .. Places(folder)]);
        var later = Run(["u7", "-Answer", "2", "-Item", "the page of what a change touches", .. Places(folder)]);
        var reflected = Run(["u7", "-Answer", "3", "-Reflect", "new: " + NewSpec, .. Places(folder)]);
        var improved = Run(["u7", "-Answer", "1", "-Reflect", "show: one call reads a heading by its words", .. Places(folder)]);
        var closed = Run(["u7", "-Answered", .. Places(folder)]);
        var page = Run(["u7", .. Places(folder)]);
        var backlog = Run(["-Backlog", .. Places(folder)]);

        Assert.Equal(1, open.ExitCode);
        Assert.Equal(
            [
                "Unanswered: 2. Note by agent-x, related to the item 'the page of what a change touches': Unit u9 changes the same script.",
                "Unanswered: 3. Flag (missing-tool) by agent-x: No tool lists the units in flight.",
                @"intake: 2 of 3 flag(s) and note(s) have no answer: .\tools\intake.ps1 u7 -Answer <n> -Reflect '<improves>: <spec>', or -Item '<words of the item written or noted>', or -Drop '<why>'.",
            ],
            LinesOf(open));
        Assert.Equal(2, newWithoutWhy.ExitCode);
        Assert.Contains("a new tool is the last answer: say why no existing tool fits", newWithoutWhy.Printed, StringComparison.Ordinal);
        Assert.True(dropped.ExitCode == 0, dropped.Output + dropped.Error);
        Assert.StartsWith("Answered 3 of 3: dropped, the units are in wave.ps1 -Status. Kept in ", dropped.Printed, StringComparison.Ordinal);
        Assert.True(first.ExitCode == 0 && later.ExitCode == 0, first.Output + later.Output);
        Assert.True(reflected.ExitCode == 0 && improved.ExitCode == 0, reflected.Output + improved.Output);
        Assert.StartsWith("Answered 1 of 3: to the reflection backlog, improving show. Kept in ", improved.Printed, StringComparison.Ordinal);
        Assert.Equal(0, closed.ExitCode);
        Assert.Equal("intake: every flag and note has its answer (3).", closed.Printed.Trim());

        // The answers file: the fixture's line and one a call that answered, each of its own form.
        var lines = File.ReadAllLines(answers);
        Assert.Equal(6, lines.Length);
        var drop = JsonNode.Parse(lines[1])!.AsObject();
        Assert.Equal(["time", "n", "drop"], drop.Select(pair => pair.Key));
        Assert.Equal(3, drop["n"]!.GetValue<int>());
        var item = JsonNode.Parse(lines[3])!.AsObject();
        Assert.Equal(["time", "n", "item"], item.Select(pair => pair.Key));
        Assert.Equal("the page of what a change touches", item["item"]!.GetValue<string>());
        var reflect = JsonNode.Parse(lines[4])!.AsObject();
        Assert.Equal(["time", "n", "reflect", "improves"], reflect.Select(pair => pair.Key));
        Assert.Equal(("new", NewSpec), (reflect["improves"]!.GetValue<string>(), reflect["reflect"]!.GetValue<string>()));

        // The backlog: one line a reflection, with the flag's unit, agent, kind and words; none for the refused one.
        var waiting = File.ReadAllLines(Backlog(folder)).Select(text => JsonNode.Parse(text)!.AsObject()).ToList();
        Assert.Equal(2, waiting.Count);
        Assert.Equal(["time", "unit", "agent", "kind", "words", "spec", "improves"], waiting[0].Select(pair => pair.Key));
        Assert.Equal(
            ("u7", "agent-x", "missing-tool", "No tool lists the units in flight", NewSpec, "new"),
            (waiting[0]["unit"]!.GetValue<string>(), waiting[0]["agent"]!.GetValue<string>(), waiting[0]["kind"]!.GetValue<string>(), waiting[0]["words"]!.GetValue<string>(), waiting[0]["spec"]!.GetValue<string>(), waiting[0]["improves"]!.GetValue<string>()));
        Assert.Equal(("repeated", "show"), (waiting[1]["kind"]!.GetValue<string>(), waiting[1]["improves"]!.GetValue<string>()));

        Assert.Contains("  1. Flag (repeated) by agent-x: Three calls of show to find one heading. Steps: show, show, show. Answer: to the reflection backlog, improving show: one call reads a heading by its words.", LinesOf(page));
        Assert.Contains("  2. Note by agent-x, related to the item 'the page of what a change touches': Unit u9 changes the same script. Answer: the item 'the page of what a change touches'.", LinesOf(page));
        Assert.Contains("  3. Flag (missing-tool) by agent-x: No tool lists the units in flight. Answer: to the reflection backlog, a new tool: " + NewSpec + ".", LinesOf(page));
        Assert.DoesNotContain("a first item", page.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("dropped", page.Printed, StringComparison.Ordinal);

        // The backlog for the reflection phase: grouped by what each spec improves, the new tools last though "new"
        // comes before "show" in the characters' order.
        Assert.True(backlog.ExitCode == 0, backlog.Output + backlog.Error);
        Assert.Equal(
            [
                "The reflection backlog: 2 friction(s), 1 improving 1 existing tool(s), 1 asking a new one.",
                "show (1):",
                "  2. u7, repeated: Three calls of show to find one heading. Spec: one call reads a heading by its words.",
                "A new tool (1):",
                "  1. u7, missing-tool: No tool lists the units in flight. Spec: " + NewSpec + ".",
                "0 settled, 2 open",
            ],
            LinesOf(backlog));

        // The answers file and the backlog are the files written: the frictions file and the report as they were.
        Assert.Equal(frictionsBefore, File.ReadAllText(frictions));
        Assert.Equal(reportBefore, File.ReadAllText(report));
        Assert.Equal(filesBefore.Append(Backlog(folder)).Order(StringComparer.Ordinal), Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void An_item_answer_names_an_item_of_the_list_else_it_is_refused_with_its_words_and_writes_nothing()
    {
        using var folder = new TempFolder("intake");
        Fixtures(folder);
        var answers = Path.Combine(folder.Path, "reports", "u7.answers.jsonl");
        var before = File.ReadAllText(answers);

        var missing = Run(["u7", "-Answer", "2", "-Item", "an item no list holds", .. Places(folder)]);
        var held = Run(["u7", "-Answer", "2", "-Item", "PAGE of what", .. Places(folder)]);

        Assert.Equal(1, missing.ExitCode);
        Assert.Contains("no item's title holds 'an item no list holds'", missing.Printed, StringComparison.Ordinal);
        Assert.True(held.ExitCode == 0, held.Output + held.Error);
        Assert.Equal(before.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Length + 1, File.ReadAllLines(answers).Length);
    }

    [Fact]
    public void A_settled_entry_leaves_the_backlog_page_by_its_commit_or_its_drop_the_later_line_for_an_n_wins_and_the_count_ends_the_page()
    {
        using var folder = new TempFolder("intake");
        Fixtures(folder);
        Assert.Equal(0, Run(["u7", "-Answer", "1", "-Reflect", "show: one call reads a heading", .. Places(folder)]).ExitCode);
        Assert.Equal(0, Run(["u7", "-Answer", "3", "-Reflect", "bring.ps1: says why it refuses", .. Places(folder)]).ExitCode);
        var settled = Path.Combine(folder.Path, "reflection", "backlog-settled.jsonl");

        var wrongFirst = Run(["-Settle", "1", "-Drop", "first thought", .. Places(folder)]);
        var byCommit = Run(["-Settle", "1", "-Commit", "ABCD1234ef", .. Places(folder)]);
        var beyond = Run(["-Settle", "3", "-Drop", "no third entry", .. Places(folder)]);
        var page = Run(["-Backlog", .. Places(folder)]);

        Assert.True(wrongFirst.ExitCode == 0 && byCommit.ExitCode == 0, wrongFirst.Output + byCommit.Output);
        Assert.Equal(2, beyond.ExitCode);
        var lines = File.ReadAllLines(settled);
        Assert.Equal(2, lines.Length);
        var first = JsonNode.Parse(lines[0])!.AsObject();
        Assert.Equal(["time", "n", "drop"], first.Select(pair => pair.Key));
        var commit = JsonNode.Parse(lines[1])!.AsObject();
        Assert.Equal(["time", "n", "commit"], commit.Select(pair => pair.Key));
        Assert.Equal(("ABCD1234ef", 1), (commit["commit"]!.GetValue<string>(), commit["n"]!.GetValue<int>()));
        Assert.Equal(
            [
                "The reflection backlog: 1 friction(s), 1 improving 1 existing tool(s), 0 asking a new one.",
                "bring.ps1 (1):",
                "  2. u7, missing-tool: No tool lists the units in flight. Spec: says why it refuses.",
                "1 settled, 1 open",
            ],
            LinesOf(page));
    }

    [Fact]
    public void A_reading_is_appended_to_readings_jsonl_beside_the_backlog_and_a_later_line_for_the_same_reading_is_a_new_line()
    {
        using var folder = new TempFolder("intake");
        Fixtures(folder);
        var readings = Path.Combine(folder.Path, "reflection", "readings.jsonl");

        var first = Run(["u7", "-Reading", "1", "-High", "0", "-Normal", "2", "-Low", "3", "-ToMain", "no", .. Places(folder)]);
        var again = Run(["u7", "-Reading", "1", "-High", "0", "-Normal", "0", "-Low", "1", "-ToMain", "yes", .. Places(folder)]);

        Assert.True(first.ExitCode == 0 && again.ExitCode == 0, first.Output + first.Error + again.Output + again.Error);
        var lines = File.ReadAllLines(readings);
        Assert.Equal(2, lines.Length);
        var one = JsonNode.Parse(lines[0])!.AsObject();
        Assert.Equal(["time", "unit", "reading", "high", "normal", "low", "toMain"], one.Select(pair => pair.Key));
        Assert.Matches(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$", one["time"]!.GetValue<string>());
        Assert.Equal(("u7", 1, 0, 2, 3, false), (one["unit"]!.GetValue<string>(), one["reading"]!.GetValue<int>(), one["high"]!.GetValue<int>(), one["normal"]!.GetValue<int>(), one["low"]!.GetValue<int>(), one["toMain"]!.GetValue<bool>()));
        var two = JsonNode.Parse(lines[1])!.AsObject();
        Assert.Equal((1, 0, 1, true), (two["reading"]!.GetValue<int>(), two["normal"]!.GetValue<int>(), two["low"]!.GetValue<int>(), two["toMain"]!.GetValue<bool>()));
        Assert.False(File.Exists(Backlog(folder)), "a reading wrote to the backlog");
    }

    [Fact]
    public void A_reading_with_a_count_that_is_no_whole_number_a_missing_one_or_a_ToMain_that_is_no_yes_or_no_is_refused_and_writes_nothing()
    {
        using var folder = new TempFolder("intake");
        Fixtures(folder);
        var readings = Path.Combine(folder.Path, "reflection", "readings.jsonl");

        var refusals = new (string[] Arguments, string Says)[]
        {
            (["u7", "-Reading", "1", "-High", "x", "-Normal", "0", "-Low", "0", "-ToMain", "yes"], "-High is a whole number from 0; read 'x'"),
            (["u7", "-Reading", "1", "-High", "0", "-Normal", "1.5", "-Low", "0", "-ToMain", "yes"], "-Normal is a whole number from 0; read '1.5'"),
            (["u7", "-Reading", "1", "-High", "0", "-Normal", "0", "-Low", "-1", "-ToMain", "yes"], "-Low is a whole number from 0; read '-1'"),
            (["u7", "-Reading", "one", "-High", "0", "-Normal", "0", "-Low", "0", "-ToMain", "yes"], "-Reading is a whole number from 0; read 'one'"),
            (["u7", "-Reading", "0", "-High", "0", "-Normal", "0", "-Low", "0", "-ToMain", "yes"], "-Reading is the number of the reading, from 1"),
            (["u7", "-High", "0", "-Normal", "0", "-Low", "0", "-ToMain", "yes"], "-Reading is missing"),
            (["u7", "-Reading", "1", "-Normal", "0", "-Low", "0", "-ToMain", "yes"], "-High is missing"),
            (["u7", "-Reading", "1", "-High", "0", "-Low", "0", "-ToMain", "yes"], "-Normal is missing"),
            (["u7", "-Reading", "1", "-High", "0", "-Normal", "0", "-ToMain", "yes"], "-Low is missing"),
            (["u7", "-Reading", "1", "-High", "0", "-Normal", "0", "-Low", "0"], "-ToMain is yes or no"),
            (["u7", "-Reading", "1", "-High", "0", "-Normal", "0", "-Low", "0", "-ToMain", "maybe"], "-ToMain is yes or no"),
            (["-Reading", "1", "-High", "0", "-Normal", "0", "-Low", "0", "-ToMain", "yes"], "with a unit and nothing else"),
        };
        foreach (var (arguments, says) in refusals)
        {
            var result = Run([.. arguments, .. Places(folder)]);
            Assert.True(result.ExitCode == 2, string.Join(' ', arguments) + ": " + result.Output + result.Error);
            Assert.Contains(says, result.Printed, StringComparison.Ordinal);
        }

        Assert.False(File.Exists(readings), "a refusal wrote a reading");
    }

    [Fact]
    public void A_usage_error_is_refused_and_writes_nothing()
    {
        using var folder = new TempFolder("intake");
        Fixtures(folder);
        var answers = Path.Combine(folder.Path, "reports", "u7.answers.jsonl");
        var before = File.ReadAllText(answers);

        var refusals = new (string[] Arguments, string Says)[]
        {
            (["-Answered"], "intake: name the unit"),
            (["u7", "-Answer", "4", "-Item", "an item"], "there is no flag or note 4: the report has 3"),
            (["u7", "-Answer", "0", "-Item", "an item"], "-Answer takes the number of a flag or note"),
            (["u7", "-Answer", "2", "-Item", "an item", "-Drop", "a why"], "answer with one of the three"),
            (["u7", "-Answer", "2", "-Reflect", "show: a spec", "-Drop", "a why"], "answer with one of the three"),
            (["u7", "-Answer", "2"], "answer with one of the three"),
            (["u7", "-Item", "an item"], "give its number with them"),
            (["u7", "-Answer", "2", "-Item", "an item", "-Answered"], "give one of the two"),
            (["u7", "-Answer", "3", "-Reflect", "new: a tool that lists the units in flight"], "say why no existing tool fits"),
            (["u7", "-Answer", "3", "-Reflect", "a spec that names nothing it improves"], "a reflection names what it improves first"),
            (["-Backlog", "-Answered"], "-Backlog prints the reflection backlog alone"),
            (["u7", "-Answer", "3", "-Reflect", "bring.ps1 -Clear: removes a worktree"], "improves is one name with no space, such as bring.ps1: read 'bring.ps1 -Clear'"),
            (["-Settle", "1", "-Commit", "abcd1234"], "there is no entry 1 in the backlog"),
            (["-Settle", "1"], "settle an entry with one of the two"),
            (["-Settle", "1", "-Commit", "abcd", "-Drop", "why"], "settle an entry with one of the two"),
            (["-Settle", "1", "-Commit", "xyz1"], "four to forty hexadecimal characters"),
            (["-Settle", "1", "-Commit", "abc"], "four to forty hexadecimal characters"),
        };
        foreach (var (arguments, says) in refusals)
        {
            var result = Run([.. arguments, .. Places(folder)]);
            Assert.True(result.ExitCode == 2, string.Join(' ', arguments) + ": " + result.Output + result.Error);
            Assert.Contains(says, result.Printed, StringComparison.Ordinal);
        }

        Assert.Equal(before, File.ReadAllText(answers));
        Assert.False(File.Exists(Backlog(folder)), "a refusal wrote to the backlog");
    }
}

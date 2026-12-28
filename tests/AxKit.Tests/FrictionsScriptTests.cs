using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/frictions.ps1</c>, the friction review and the table of named inventories, run by Windows PowerShell on the
/// made-up records of <c>tests/fixtures/frictions</c> and on copies of the two tables in temporary folders, never on the
/// real transcripts, records or priorities list: every kind counted from its sources since the moment given, the page
/// written as printed, no path, address or token in an excerpt, the tools never called printed apart, the pilot's
/// measures, a spot fix only for a liability of the closed list, the inventories by moment, and each fault of a table
/// (the scores table among them) named by the check.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class FrictionsScriptTests
{
    private static string Root => SourceTexts.RepositoryRoot();

    private static string Fixtures => Path.Combine(Root, "tests", "fixtures", "frictions");

    private static string RealFrictions => Path.Combine(Root, "docs", "axKit", "frictions.json");

    private static string RealInventories => Path.Combine(Root, "docs", "axKit", "inventories.json");

    private static ProcessResult Frictions(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(Root, "tools", "frictions.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the script did not end");
        return result;
    }

    private static string Text(ProcessResult result) => (result.Output ?? string.Empty).ReplaceLineEndings("\n");

    private static string[] Lines(ProcessResult result) => Text(result).Split('\n');

    /// <summary>A priorities list holding an open item for every title the real inventories table names, but those left out, and those given as done.</summary>
    private static string PlantList(TempFolder folder, string[]? leftOut = null, string[]? done = null)
    {
        var list = Path.Combine(folder.Path, "priorities");
        Directory.CreateDirectory(list);
        var table = JsonNode.Parse(File.ReadAllText(RealInventories))!;
        var titles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in table["inventories"]!.AsArray())
        {
            if (row!["item"] is JsonNode item) { titles.Add(item.GetValue<string>()); }
            if (row["enforced"]?["item"] is JsonNode held) { titles.Add(held.GetValue<string>()); }
        }

        var number = 0;
        foreach (var title in titles.Where(title => leftOut is null || !leftOut.Contains(title)))
        {
            var item = new JsonObject { ["schema"] = "list.json", ["Title"] = title, ["Done"] = done is not null && done.Contains(title) };
            File.WriteAllText(Path.Combine(list, $"item-{++number}.json"), item.ToJsonString());
        }

        return list;
    }

    private static string FirstTitle()
    {
        var table = JsonNode.Parse(File.ReadAllText(RealInventories))!;
        return table["inventories"]!.AsArray().Select(row => row!["enforced"]?["item"]).First(item => item is not null)!.GetValue<string>();
    }

    [Fact]
    public void The_inventory_counts_every_kind_of_the_fixtures_since_the_moment_and_writes_the_page_it_prints()
    {
        using var folder = new TempFolder("frictions-page");
        var notes = Path.Combine(folder.Path, "notes");
        var result = Frictions("-Inventory", "-Since", "2026-12-01", "-From", Fixtures, "-Notes", notes);
        Assert.Equal(0, result.ExitCode);
        var lines = Lines(result);

        // The counts the fixtures' README gives: each record before the first of December is left out.
        Assert.Contains("### guard-refusal: 2 (coordinator-transcripts 1, builder-transcripts 1)", lines);
        Assert.Contains("### permission-refusal: 2 (coordinator-transcripts 1, builder-transcripts 1)", lines);
        Assert.Contains("### tool-retried: 3 (coordinator-transcripts 2, builder-transcripts 1)", lines);
        Assert.Contains("### hand-back-refused: 2 (hand-back-records 1, hand-back-refusals 1)", lines);
        Assert.Contains("### bring-refused: 3 (coordinator-transcripts 1, bring-record 2)", lines);
        Assert.Contains("### red-build: 1 (github-runs 1)", lines);
        Assert.Contains("### slot-wait: 1 (time-log 1)", lines);
        Assert.Contains("### coordinator-rescue: 2 (coordinator-transcripts 2)", lines);
        Assert.Contains("### tool-failed: 2 (usage-log 2)", lines);
        Assert.Contains("### awkward: 2 (contributor-flags 2)", lines);
        Assert.Contains("### repeated: 0", lines);
        Assert.Contains("### brittle: 1 (contributor-flags 1)", lines);
        Assert.Contains("### missing-tool: 1 (contributor-flags 1)", lines);
        Assert.Contains(lines, line => line.StartsWith("- guard-log: no record yet; the proposal: ", StringComparison.Ordinal));

        // The tools never called are printed apart, after the kinds: a tool called in the span is not among them.
        var neverAt = Array.IndexOf(lines, "## Tools never called");
        Assert.True(neverAt > Array.IndexOf(lines, "### missing-tool: 1 (contributor-flags 1)"), "the tools never called come after the kinds");
        Assert.Contains(NeverCalledLine(), lines);
        Assert.DoesNotContain(lines, line => line.StartsWith("- dev: ", StringComparison.Ordinal) && line.Contains("hand_back", StringComparison.Ordinal));

        // Every example names its source and its date, and its excerpt is at most 120 characters.
        var examples = lines.Where(line => line.StartsWith("- ", StringComparison.Ordinal) && line.Contains(", 2026-", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(examples);
        foreach (var example in examples)
        {
            Assert.Matches("^- [a-z-]+, \\d{4}-\\d\\d-\\d\\d: .+$", example);
            Assert.True(example[(example.IndexOf(": ", StringComparison.Ordinal) + 2)..].Length <= 120, example);
        }

        // The page written to the notes folder is the page printed.
        var written = Directory.GetFiles(notes, "phase-close-*.md");
        Assert.Single(written);
        var printed = Text(result);
        var page = File.ReadAllText(written[0]).ReplaceLineEndings("\n");
        Assert.StartsWith(page.TrimEnd('\n'), printed, StringComparison.Ordinal);
        Assert.Contains("Written to the notes folder: frictions\\" + Path.GetFileName(written[0]), lines);
    }

    [Fact]
    public void The_inventory_without_a_moment_counts_the_old_records_too()
    {
        using var folder = new TempFolder("frictions-all");
        var result = Frictions("-Inventory", "-From", Fixtures, "-Notes", Path.Combine(folder.Path, "notes"));
        Assert.Equal(0, result.ExitCode);
        var lines = Lines(result);
        Assert.Contains("### guard-refusal: 3 (coordinator-transcripts 2, builder-transcripts 1)", lines);
        Assert.Contains("### red-build: 2 (github-runs 2)", lines);
        Assert.Contains("### slot-wait: 2 (time-log 2)", lines);
        Assert.Contains("### tool-failed: 3 (usage-log 3)", lines);
        Assert.Contains("### repeated: 1 (contributor-flags 1)", lines);
    }

    /// <summary>The line of the development server's tools that the fixtures' usage log never calls since December, from the real table.</summary>
    private static string NeverCalledLine()
    {
        var called = new[] { "next_assignment", "read_brief", "run_tests", "write_report", "hand_back" };
        var table = JsonNode.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "dev-mcp.json")))!;
        var never = table["servers"]!["dev"]!["tools"]!.AsArray().Select(tool => tool!["name"]!.GetValue<string>()).Where(name => !called.Contains(name));
        return "- dev: " + string.Join(", ", never) + ".";
    }

    [Fact]
    public void The_pilot_prints_its_measures_from_the_usage_log_the_flags_and_the_records()
    {
        var result = Frictions("-Pilot", "-Since", "2026-12-01", "-From", Fixtures);
        Assert.Equal(0, result.ExitCode);
        var lines = Lines(result);

        // The share of each contributor's steps done through the server's tools, by the scores table's server steps.
        Assert.Contains("- u5-made-up (c5): 5 of 5 steps through the server's tools.", lines);
        Assert.Contains("- u6-made-up (c6): 3 of 5 steps through the server's tools; not through them: run the tests of what changed (run_tests), write the report (write_report).", lines);
        Assert.Contains("In all: 8 of 10 steps, 80 percent.", lines);

        // The failures by tool: an exit code other than 0; a call with no script is no failure.
        Assert.Contains("- run_tests (dev): 1 of 2 calls failed.", lines);
        Assert.Contains("- hand_back (dev): 1 of 3 calls failed.", lines);
        Assert.Contains("- read_brief (dev): 0 of 2 calls failed.", lines);

        // The flags by kind, and the kind two agents flagged, with each agent's words.
        Assert.Contains("- awkward: 2, from 2 agent(s).", lines);
        Assert.Contains("- repeated: 0.", lines);
        Assert.Contains("- missing-tool: 1, from 1 agent(s).", lines);
        Assert.Contains(lines, line => line.StartsWith("- awkward: c5: the failing test's name", StringComparison.Ordinal) && line.Contains("; c6: the brief's files", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.StartsWith("- brittle: c5", StringComparison.Ordinal));

        // The tools never called, and the hand-backs per unit, from the usage log and the records.
        Assert.Contains(NeverCalledLine(), lines);
        Assert.Contains("- u5-made-up: 2 hand-back call(s), held at call 2; no hand-back record; not brought.", lines);
        Assert.Contains("- u6-made-up: 1 hand-back call(s), held at call 1; no hand-back record; not brought.", lines);
        Assert.Contains("- u1-made-up: no hand-back call through the server; its record's last verdict refused; not brought.", lines);
        Assert.Contains("- u2-made-up: no hand-back call through the server; its record's last verdict ok; brought.", lines);

        // What came before the moment is left out; without a moment it is counted.
        Assert.DoesNotContain("u0-old", result.Output, StringComparison.Ordinal);
        var everything = Frictions("-Pilot", "-From", Fixtures);
        Assert.Equal(0, everything.ExitCode);
        Assert.Contains("- repeated: 1, from 1 agent(s).", Lines(everything));
        Assert.Contains("- run_tests (dev): 2 of 3 calls failed.", Lines(everything));
    }

    [Fact]
    public void No_account_path_address_token_or_key_reaches_the_page()
    {
        using var folder = new TempFolder("frictions-leak");
        // Built from parts, so that the privacy scan finds none of them in this file.
        var account = "C:\\" + "Users\\Someone\\a.txt";
        var address = "someone" + "@" + "example.org";
        var token = "gh" + "p_" + new string('k', 30) + "1234567";
        var key = "-----BEGIN " + "PRIVATE KEY-----";
        var refusal = "PreToolUse:PowerShell hook error: [x claude-guard.ps1]: axKit's guard (G6): " + account + " " + address + " " + token + " " + key + " body";
        var written = "C:\\" + "Users\\Someone\\AppData\\Local\\Temp\\axkit-work\\once.ps1";
        var lines = new[]
        {
            JsonSerializer.Serialize(new { type = "assistant", timestamp = "2026-12-20T10:00:00.000Z", message = new { content = new object[] { new { type = "tool_use", id = "x1", name = "PowerShell", input = new { command = "git push" } } } } }),
            JsonSerializer.Serialize(new { type = "user", timestamp = "2026-12-20T10:00:01.000Z", message = new { content = new object[] { new { type = "tool_result", tool_use_id = "x1", is_error = true, content = refusal } } } }),
            JsonSerializer.Serialize(new { type = "assistant", timestamp = "2026-12-20T10:01:00.000Z", message = new { content = new object[] { new { type = "tool_use", id = "x2", name = "Write", input = new { file_path = written, content = "x" } } } } }),
        };
        var from = Path.Combine(folder.Path, "from");
        folder.File(Path.Combine("from", "projects", "s.jsonl"), string.Join('\n', lines) + "\n");
        // A contributor's flag whose words name an account path, an address and a token: cleaned as every excerpt is.
        var flag = JsonSerializer.Serialize(new { time = "2026-12-20T10:02:00Z", unit = "u1", agent = "c1", kind = "brittle", words = "it broke on " + account + " " + address + " " + token, steps = "" });
        folder.File(Path.Combine("from", "reports", "u1.frictions.jsonl"), flag + "\n");

        var notes = Path.Combine(folder.Path, "notes");
        var result = Frictions("-Inventory", "-Since", "2026-12-01", "-From", from, "-Notes", notes);
        Assert.Equal(0, result.ExitCode);
        var page = File.ReadAllText(Directory.GetFiles(notes, "*.md").Single());
        foreach (var text in new[] { Text(result), page })
        {
            Assert.Contains("### guard-refusal: 1", text, StringComparison.Ordinal);
            Assert.Contains("C:\\Users\\<user>\\a.txt <email> <token> <private key>", text, StringComparison.Ordinal);
            Assert.Contains("Write: C:\\Users\\<user>\\AppData", text, StringComparison.Ordinal);
            Assert.Contains("### brittle: 1", text, StringComparison.Ordinal);
            Assert.Contains("words: it broke on C:\\Users\\<user>\\a.txt <email> <token>", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Someone", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("example.org", text, StringComparison.Ordinal);
            Assert.DoesNotContain("p_kkkk", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PRIVATE KEY", text, StringComparison.Ordinal);
            Assert.DoesNotContain("body", text, StringComparison.Ordinal);
            Assert.Empty(Redaction.Find(text));
        }
    }

    [Fact]
    public void A_spot_fix_is_refused_for_a_kind_outside_the_liabilities_and_filed_for_one_inside()
    {
        var refused = Frictions("-Liability", "-Kind", "slow-tests", "-Words", "the tests are slow");
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("Refused: slow-tests is not a liability of docs/axKit/frictions.json.", refused.Output, StringComparison.Ordinal);
        Assert.Contains("main-red, holder-broken, exposure, user-data, all-blocked", refused.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("item.ps1 new", refused.Output, StringComparison.Ordinal);

        var filed = Frictions("-Liability", "-Kind", "main-red", "-Words", "main's build fails in one test's file");
        Assert.Equal(0, filed.ExitCode);
        Assert.Contains("Liability main-red: GitHub's build of main is red.", Lines(filed));
        Assert.Contains(".\\tools\\item.ps1 new -Title 'Liability, main-red: main''s build fails in one test''s file' -App axKit -Priority High", filed.Output, StringComparison.Ordinal);

        Assert.Equal(2, Frictions("-Liability", "-Kind", "main-red").ExitCode);
    }

    [Fact]
    public void The_inventory_is_taken_only_at_a_moment_the_table_gives_this_script()
    {
        var result = Frictions("-Inventory", "-From", Fixtures, "-Moment", "release");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("frictions: -Moment is one of: phase-close, pilot-round", result.Output, StringComparison.Ordinal);
        Assert.Equal(2, Frictions("-Inventory", "-Check").ExitCode);
    }

    [Fact]
    public void The_inventories_are_printed_by_moment_in_the_tables_order()
    {
        var result = Frictions("-Inventories");
        Assert.Equal(0, result.ExitCode);
        var lines = Lines(result);
        var table = JsonNode.Parse(File.ReadAllText(RealInventories))!;
        var headings = table["moments"]!.AsArray().Select(moment => lines.ToList().FindIndex(line => line.StartsWith("## " + moment!["id"]!.GetValue<string>() + ": ", StringComparison.Ordinal))).ToList();
        Assert.DoesNotContain(-1, headings);
        Assert.Equal(headings.OrderBy(index => index), headings);
        foreach (var row in table["inventories"]!.AsArray())
        {
            Assert.Contains(lines, line => line.Contains($" ({row!["id"]!.GetValue<string>()}). Tool: ", StringComparison.Ordinal));
        }

        Assert.Contains(lines, line => line.StartsWith("- The process inventory and integration (major-process-inventory). Tool: unbuilt, its item: ", StringComparison.Ordinal));
    }

    [Fact]
    public void The_real_tables_hold_when_every_item_they_name_is_open()
    {
        using var folder = new TempFolder("frictions-check");
        var result = Frictions("-Check", "-Lists", PlantList(folder));
        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Matches("frictions: the tables hold: \\d+ kinds from \\d+ sources, \\d+ liabilities; \\d+ inventories at 6 moments\\.", result.Output);
    }

    [Fact]
    public void An_item_missing_from_the_list_or_done_fails_the_check()
    {
        using var folder = new TempFolder("frictions-items");
        var title = FirstTitle();
        var missing = Frictions("-Check", "-Lists", PlantList(folder, leftOut: [title]));
        Assert.Equal(1, missing.ExitCode);
        Assert.Contains($"no item of the priorities list holds \"{title}\".", missing.Output, StringComparison.Ordinal);

        using var other = new TempFolder("frictions-done");
        var done = Frictions("-Check", "-Lists", PlantList(other, done: [title]));
        Assert.Equal(1, done.ExitCode);
        Assert.Contains($"its item \"{title}\" is done: say what builds or holds it now.", done.Output, StringComparison.Ordinal);

        using var none = new TempFolder("frictions-nolist");
        var absent = Frictions("-Check", "-Lists", Path.Combine(none.Path, "no-list"));
        Assert.Equal(0, absent.ExitCode);
        Assert.Contains("Item titles not checked: the priorities list is not beside this repository.", Lines(absent));
    }

    [Theory]
    [InlineData("moment-unknown", "its moment \"weekly\" is not one of the table's moments.")]
    [InlineData("tool-missing", "its tool tools/no-such-tool.ps1 is no script of the repository")]
    [InlineData("heading-missing", "docs/axKit/working-process.md has no heading, id or key \"No such heading\".")]
    [InlineData("unheld-without-item", "unheld, and names no open item (care is never a holder).")]
    [InlineData("enforcer-missing", "its enforcer tools/no-such-enforcer.ps1 is not in the repository.")]
    [InlineData("test-missing", "no test class NoSuchTests under tests.")]
    [InlineData("hook-words-missing", ".claude/settings.json does not hold \"no such words in the settings\".")]
    [InlineData("moment-without-row", "the moment spare has no inventory.")]
    [InlineData("moment-by-time", "the key \"every\" decides by a count or by time")]
    [InlineData("rule-unknown", "the rule \"guess\" is not one of:")]
    [InlineData("pattern-unread", "the pattern does not read")]
    [InlineData("frictions-moments", "has moments of its own; the moments are rows of docs/axKit/inventories.json.")]
    [InlineData("rule-on-wrong-source", "the rule number-above-zero reads a record, and the source does not.")]
    [InlineData("kind-twice", "the id guard-refusal is written twice.")]
    [InlineData("source-unused", "the source spare-log feeds no kind.")]
    [InlineData("also-tool-missing", "its tool tools/no-such-tool.ps1 -Pilot is no script of the repository.")]
    [InlineData("score-points-fraction", "docs/axKit/scores.json: the kind brought: its points are a whole number.")]
    [InlineData("score-kind-missing", "docs/axKit/scores.json: the kind server-steps, which tools/scores.ps1 earns, is missing.")]
    [InlineData("score-kind-unknown", "docs/axKit/scores.json: the kind calls-made is none that tools/scores.ps1 earns")]
    [InlineData("score-why-missing", "docs/axKit/scores.json: the kind brought says why it earns its points.")]
    [InlineData("retired-unknown-kind", "a retired line of the unit u1-made-up names the kind \"slow\", which is no kind of the flags")]
    [InlineData("server-step-unknown", "the server step run_everything is no tool of the development server of docs/axKit/dev-mcp.json.")]
    [InlineData("flag-kind-not-a-friction", "the flag kind shy is no kind of docs/axKit/frictions.json.")]
    [InlineData("stability-missing", "docs/axKit/scores.json: has no block stability")]
    [InlineData("stability-key-missing", "docs/axKit/scores.json: the block stability has no key backlogShrinking.")]
    [InlineData("stability-rate-out-of-range", "stability firstTryAtLeast is a number from 0 to 1.")]
    [InlineData("stability-rounds-fraction", "stability rounds is a whole number of at least 1.")]
    [InlineData("stability-highs-negative", "stability readerHighsAtMost is a whole number of at least 0.")]
    [InlineData("stability-flag-not-boolean", "stability flagsPerUnitRising is true or false.")]
    public void The_check_names_each_fault_of_a_table(string fault, string expected)
    {
        using var folder = new TempFolder("frictions-fault");
        var frictions = JsonNode.Parse(File.ReadAllText(RealFrictions))!.AsObject();
        var inventories = JsonNode.Parse(File.ReadAllText(RealInventories))!.AsObject();
        var scores = JsonNode.Parse(File.ReadAllText(RealScores))!.AsObject();
        var rows = inventories["inventories"]!.AsArray();
        var first = rows[0]!.AsObject();
        switch (fault)
        {
            case "moment-unknown": first["moment"] = "weekly"; break;
            case "tool-missing": first["tool"] = "tools/no-such-tool.ps1"; break;
            case "heading-missing": first["governs"] = new JsonArray(new JsonObject { ["file"] = "docs/axKit/working-process.md", ["section"] = "No such heading" }); break;
            case "unheld-without-item": first["enforced"] = new JsonObject { ["kind"] = "unheld" }; break;
            case "enforcer-missing": first["enforced"] = new JsonObject { ["kind"] = "script", ["holder"] = "tools/no-such-enforcer.ps1", ["how"] = "refuses" }; break;
            case "test-missing": first["enforced"] = new JsonObject { ["kind"] = "test", ["holder"] = "NoSuchTests", ["how"] = "fails" }; break;
            case "hook-words-missing": first["enforced"] = new JsonObject { ["kind"] = "hook", ["holder"] = ".claude/settings.json", ["contains"] = "no such words in the settings", ["how"] = "runs it" }; break;
            case "moment-without-row": inventories["moments"]!.AsArray().Add(new JsonObject { ["id"] = "spare", ["sentence"] = "A moment with no inventory." }); break;
            case "moment-by-time": inventories["moments"]![0]!.AsObject()["every"] = 7; break;
            case "rule-unknown": frictions["kinds"]![0]!["found"]![0]!.AsObject()["rule"] = "guess"; break;
            case "pattern-unread": frictions["kinds"]![0]!["found"]![0]!.AsObject()["pattern"] = "(unclosed"; break;
            case "frictions-moments": frictions["moments"] = new JsonArray(); break;
            case "rule-on-wrong-source": SlotWait(frictions)["found"]![0]!.AsObject()["source"] = "coordinator-transcripts"; break;
            case "kind-twice": frictions["kinds"]!.AsArray().Add(frictions["kinds"]![0]!.DeepClone()); break;
            case "source-unused": frictions["sources"]!.AsArray().Add(new JsonObject { ["id"] = "spare-log", ["what"] = "A log no kind reads.", ["reads"] = "time-log", ["how"] = "Not at all." }); break;
            case "also-tool-missing": first["alsoTools"] = new JsonArray("tools/frictions.ps1 -Pilot", "tools/no-such-tool.ps1 -Pilot"); break;
            case "score-points-fraction": ScoreKind(scores, "brought")["points"] = 2.5; break;
            case "score-kind-missing": scores["kinds"]!.AsArray().Remove(ScoreKind(scores, "server-steps")); break;
            case "score-kind-unknown": scores["kinds"]!.AsArray().Add(new JsonObject { ["id"] = "calls-made", ["points"] = 1, ["why"] = "Volume." }); break;
            case "score-why-missing": ScoreKind(scores, "brought").Remove("why"); break;
            case "retired-unknown-kind": scores["retired"] = new JsonArray(new JsonObject { ["unit"] = "u1-made-up", ["kind"] = "slow", ["tool"] = "tools/test.ps1" }); break;
            case "server-step-unknown": scores["serverSteps"]!.AsArray().Add(new JsonObject { ["tool"] = "run_everything", ["step"] = "everything at once" }); break;
            case "flag-kind-not-a-friction": scores["flagKinds"]!.AsArray().Add("shy"); break;
            case "stability-missing": scores.Remove("stability"); break;
            case "stability-key-missing": scores["stability"]!.AsObject().Remove("backlogShrinking"); break;
            case "stability-rate-out-of-range": scores["stability"]!.AsObject()["firstTryAtLeast"] = 1.5; break;
            case "stability-rounds-fraction": scores["stability"]!.AsObject()["rounds"] = 2.5; break;
            case "stability-highs-negative": scores["stability"]!.AsObject()["readerHighsAtMost"] = -1; break;
            case "stability-flag-not-boolean": scores["stability"]!.AsObject()["flagsPerUnitRising"] = "no"; break;
            default: throw new ArgumentException(fault);
        }

        var frictionsFile = folder.File("frictions.json", frictions.ToJsonString());
        var inventoriesFile = folder.File("inventories.json", inventories.ToJsonString());
        var scoresFile = folder.File("scores.json", scores.ToJsonString());
        var result = Frictions("-Check", "-Table", frictionsFile, "-InventoryTable", inventoriesFile, "-ScoreTable", scoresFile, "-Lists", PlantList(folder));
        Assert.Equal(1, result.ExitCode);
        Assert.Contains(expected, result.Output, StringComparison.Ordinal);
        Assert.Contains("fault(s) in the tables.", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_retired_line_of_a_flag_kind_and_tools_beside_the_row_hold_the_check()
    {
        using var folder = new TempFolder("frictions-retired");
        var scores = JsonNode.Parse(File.ReadAllText(RealScores))!.AsObject();
        scores["retired"] = new JsonArray(new JsonObject { ["unit"] = "u1-made-up", ["kind"] = "awkward", ["tool"] = "tools/touches.ps1" });
        var inventories = JsonNode.Parse(File.ReadAllText(RealInventories))!.AsObject();
        inventories["inventories"]![0]!.AsObject()["alsoTools"] = new JsonArray("tools/frictions.ps1 -Pilot", "tools/scores.ps1 -All");
        var result = Frictions("-Check", "-InventoryTable", folder.File("inventories.json", inventories.ToJsonString()), "-ScoreTable", folder.File("scores.json", scores.ToJsonString()), "-Lists", PlantList(folder));
        Assert.True(result.ExitCode == 0, result.Output);
        var kinds = scores["kinds"]!.AsArray().Count;
        var steps = scores["serverSteps"]!.AsArray().Count;
        Assert.Contains($"Scores: {kinds} kinds, {steps} server steps, 1 flag(s) retired (docs/axKit/scores.json).", Lines(result));

        // The same line without what retired it is a fault.
        scores["retired"]![0]!.AsObject().Remove("tool");
        var refused = Frictions("-Check", "-ScoreTable", folder.File("scores-no-tool.json", scores.ToJsonString()), "-Lists", PlantList(folder));
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("a retired line of the unit u1-made-up says what tool or check retired it.", refused.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_health_table_is_held_in_form_and_each_fault_of_it_is_named()
    {
        using var folder = new TempFolder("frictions-health");
        var list = PlantList(folder);
        var real = File.ReadAllText(Path.Combine(Root, "docs", "axKit", "health.json"));
        var held = Frictions("-Check", "-HealthTable", folder.File("health-real.json", real), "-Lists", list);
        Assert.Equal(0, held.ExitCode);

        string Faulted(string name, Action<JsonNode> spoil)
        {
            var table = JsonNode.Parse(real)!;
            spoil(table);
            var result = Frictions("-Check", "-HealthTable", folder.File(name + ".json", table.ToJsonString()), "-Lists", list);
            Assert.Equal(1, result.ExitCode);
            return result.Output ?? string.Empty;
        }

        Assert.Contains("docs/axKit/health.json: has no key sigma.", Faulted("no-sigma", table => table.AsObject().Remove("sigma")), StringComparison.Ordinal);
        Assert.Contains("window is a number above 0.", Faulted("zero-window", table => table["window"] = 0), StringComparison.Ordinal);
        Assert.Contains("trendZ is a number above 0.", Faulted("text-z", table => table["trendZ"] = "high"), StringComparison.Ordinal);
        Assert.Contains("minimumRounds is a number above 0.", Faulted("negative", table => table["minimumRounds"] = -4), StringComparison.Ordinal);
        Assert.Contains("the indicator first-try has the chart \"q\"", Faulted("chart", table => table["indicators"]![0]!["chart"] = "q"), StringComparison.Ordinal);
        Assert.Contains("the indicator flags-per-unit has good \"sideways\"", Faulted("good", table => table["indicators"]![1]!["good"] = "sideways"), StringComparison.Ordinal);
        Assert.Contains("the indicator red-builds has the source \"github\"", Faulted("source", table => table["indicators"]![5]!["source"] = "github"), StringComparison.Ordinal);
        Assert.Contains("the indicator reader-highs says why it is watched.", Faulted("why", table => table["indicators"]![3]!.AsObject().Remove("why")), StringComparison.Ordinal);
        Assert.Contains("indicators is missing or empty.", Faulted("none", table => table["indicators"] = new JsonArray()), StringComparison.Ordinal);
        // The methods block: each method there once, its words said, its parameters numbers above 0.
        Assert.Contains("methods is missing or empty.", Faulted("no-methods", table => table.AsObject().Remove("methods")), StringComparison.Ordinal);
        Assert.Contains("the method kalman is there 0 times, not once.", Faulted("no-kalman", table => table["methods"]!.AsArray().RemoveAt(1)), StringComparison.Ordinal);
        Assert.Contains("the method cusum is there 2 times, not once.", Faulted("two-cusum", table => table["methods"]!.AsArray().Add(table["methods"]![0]!.DeepClone())), StringComparison.Ordinal);
        Assert.Contains("the method return says what it watches.", Faulted("no-watches", table => table["methods"]![2]!.AsObject().Remove("watches")), StringComparison.Ordinal);
        Assert.Contains("the method ews says what a reading means.", Faulted("no-reading", table => table["methods"]![3]!.AsObject().Remove("reading")), StringComparison.Ordinal);
        Assert.Contains("the method cusum has the parameter h, which is a number above 0.", Faulted("zero-h", table => table["methods"]![0]!["parameters"]!["h"] = 0), StringComparison.Ordinal);
        Assert.Contains("the method queue has no parameters.", Faulted("no-parameters", table => table["methods"]![4]!["parameters"] = new JsonObject()), StringComparison.Ordinal);
    }

    /// <summary>A folder of the shape -From reads, with the units given: (unit, round or null, worktree, tries, flags, readings as high/normal/low/toMain).</summary>
    private static string PlantRounds(TempFolder folder, string stamp, (string Unit, int? Round, string Worktree, int Tries, int Flags, int[]? Reading)[] units, string[]? backlog = null, string[]? settled = null)
    {
        var from = Path.Combine(folder.Path, "from-" + stamp);
        foreach (var part in new[] { "units", "hand-back", "reports", "reflection" }) { Directory.CreateDirectory(Path.Combine(from, part)); }
        var readings = new List<string>();
        var at = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        foreach (var unit in units)
        {
            var file = new JsonObject { ["unit"] = unit.Unit };
            if (unit.Round is int round) { file["round"] = round; }
            File.WriteAllText(Path.Combine(from, "units", unit.Unit + ".json"), file.ToJsonString());
            var record = new JsonObject { ["unit"] = unit.Unit, ["worktree"] = unit.Worktree, ["at"] = at.AddDays(unit.Round ?? 0).ToString("o"), ["verdict"] = "ok", ["tries"] = unit.Tries };
            File.WriteAllText(Path.Combine(from, "hand-back", unit.Worktree + ".json"), record.ToJsonString());
            var flags = Enumerable.Range(0, unit.Flags).Select(n => new JsonObject { ["time"] = at.ToString("o"), ["unit"] = unit.Unit, ["kind"] = "awkward", ["words"] = "w" + n }.ToJsonString());
            File.WriteAllLines(Path.Combine(from, "reports", unit.Unit + ".frictions.jsonl"), flags);
            if (unit.Reading is { } r) { readings.Add(new JsonObject { ["time"] = at.ToString("o"), ["unit"] = unit.Unit, ["reading"] = "reader-1", ["high"] = r[0], ["normal"] = r[1], ["low"] = r[2], ["toMain"] = r[3] }.ToJsonString()); }
        }

        File.WriteAllLines(Path.Combine(from, "reflection", "readings.jsonl"), readings);
        File.WriteAllLines(Path.Combine(from, "reflection", "backlog.jsonl"), backlog ?? []);
        File.WriteAllLines(Path.Combine(from, "reflection", "backlog-settled.jsonl"), settled ?? []);
        return from;
    }

    private static string BacklogLine(int day) => new JsonObject { ["time"] = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc).AddDays(day).ToString("o"), ["n"] = day }.ToJsonString();

    private static (string, int?, string, int, int, int[]?)[] ThreeRounds(int[]? readingOfLast = null) =>
    [
        ("u7a", 7, "contrib-r7-1", 1, 1, null), ("u7b", 7, "contrib-r7-2", 1, 1, null),
        ("u8a", 8, "contrib-r8-1", 1, 1, null), ("u8b", 8, "contrib-r8-2", 1, 1, null),
        ("u9a", 9, "contrib-r9-1", 1, 1, readingOfLast), ("u9b", 9, "contrib-r9-2", 1, 1, null),
    ];

    [Fact]
    public void A_round_with_a_High_from_a_reader_is_not_stable_and_the_condition_is_named()
    {
        using var folder = new TempFolder("frictions-high");
        var from = PlantRounds(folder, "high", ThreeRounds([1, 2, 3, 1]));
        var result = Frictions("-Pilot", "-From", from);
        Assert.Equal(0, result.ExitCode);
        var lines = Lines(result);
        Assert.Contains("## By round", lines);
        Assert.Contains("- Round 9: 2 unit(s); first try 2 of 2; flags per unit 1; refused tries per unit 0; readings 1 (High 1, Normal 2, Low 3), not to main 1; backlog opened 0, settled 0.", lines);
        Assert.Contains("- Round 8: 2 unit(s); first try 2 of 2; flags per unit 1; refused tries per unit 0; readings 0 (High 0, Normal 0, Low 0), not to main 0; backlog opened 0, settled 0.", lines);
        Assert.True(Array.IndexOf(lines, "## By round") > Array.IndexOf(lines, "## Hand-backs per unit"), "the part comes after the others");
        Assert.True(Array.FindIndex(lines, line => line.StartsWith("- Round 7:", StringComparison.Ordinal)) < Array.FindIndex(lines, line => line.StartsWith("- Round 8:", StringComparison.Ordinal)), "the lowest round first");
        Assert.Contains("Stable by the last 3 rounds: no: readers' Highs above 0 in round 9", lines);
    }

    [Fact]
    public void Three_rounds_that_hold_every_condition_are_stable_and_fewer_are_not_yet_judged()
    {
        using var folder = new TempFolder("frictions-stable");
        var backlog = new[] { BacklogLine(7), BacklogLine(8), BacklogLine(9) };
        var settled = new[] { BacklogLine(7), BacklogLine(8), BacklogLine(9) };
        var stable = PlantRounds(folder, "stable", ThreeRounds(), backlog, settled);
        var result = Frictions("-Pilot", "-From", stable);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Stable by the last 3 rounds: yes", Lines(result));
        Assert.Contains("- Round 8: 2 unit(s); first try 2 of 2; flags per unit 1; refused tries per unit 0; readings 0 (High 0, Normal 0, Low 0), not to main 0; backlog opened 1, settled 1.", Lines(result));

        var two = PlantRounds(folder, "two", ThreeRounds().Skip(2).ToArray());
        Assert.Contains("Stable by the last 3 rounds: not yet judged: 2 of 3 rounds", Lines(Frictions("-Pilot", "-From", two)));
    }

    [Fact]
    public void A_round_is_not_stable_by_its_first_tries_its_flags_rising_or_its_backlog_and_each_is_named()
    {
        using var folder = new TempFolder("frictions-unstable");
        var units = new (string, int?, string, int, int, int[]?)[]
        {
            ("u7a", 7, "contrib-r7-1", 1, 0, null), ("u7b", 7, "contrib-r7-2", 1, 0, null),
            ("u8a", 8, "contrib-r8-1", 1, 1, null), ("u8b", 8, "contrib-r8-2", 1, 1, null),
            ("u9a", 9, "contrib-r9-1", 3, 2, null), ("u9b", 9, "contrib-r9-2", 1, 2, null),
        };
        var from = PlantRounds(folder, "unstable", units, [BacklogLine(8), BacklogLine(9), BacklogLine(9)], [BacklogLine(8), BacklogLine(9)]);
        var lines = Lines(Frictions("-Pilot", "-From", from));
        Assert.Contains("- Round 9: 2 unit(s); first try 1 of 2; flags per unit 2; refused tries per unit 1; readings 0 (High 0, Normal 0, Low 0), not to main 0; backlog opened 2, settled 1.", lines);
        var verdict = lines.Single(line => line.StartsWith("Stable by the last 3 rounds: no:", StringComparison.Ordinal));
        Assert.Contains("first try under 0.9 of the units in round 9", verdict, StringComparison.Ordinal);
        Assert.Contains("flags per unit rising", verdict, StringComparison.Ordinal);
        Assert.Contains("backlog not shrinking (more opened than settled in round 9)", verdict, StringComparison.Ordinal);
    }

    [Fact]
    public void A_unit_with_no_round_goes_on_one_line_and_a_worktree_named_for_its_round_gives_it()
    {
        using var folder = new TempFolder("frictions-noround");
        var units = new (string, int?, string, int, int, int[]?)[]
        {
            ("ux", null, "agent-zz", 1, 0, null), ("uy", null, "agent-yy", 1, 0, null), ("uw", null, "contrib-r4-2", 1, 0, null),
        };
        var from = PlantRounds(folder, "noround", units);
        var lines = Lines(Frictions("-Pilot", "-From", from));
        Assert.Contains("- No round: ux, uy.", lines);
        Assert.Contains(lines, line => line.StartsWith("- Round 4: 1 unit(s); first try 1 of 1;", StringComparison.Ordinal));
        Assert.Contains("Stable by the last 3 rounds: not yet judged: 1 of 3 rounds", lines);
    }

    private static string RealScores => Path.Combine(Root, "docs", "axKit", "scores.json");

    private static JsonObject ScoreKind(JsonObject scores, string id) =>
        scores["kinds"]!.AsArray().Select(kind => kind!.AsObject()).Single(kind => kind["id"]!.GetValue<string>() == id);

    private static JsonObject SlotWait(JsonObject frictions) =>
        frictions["kinds"]!.AsArray().Select(kind => kind!.AsObject()).Single(kind => kind["id"]!.GetValue<string>() == "slot-wait");
}

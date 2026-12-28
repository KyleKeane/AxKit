using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/scores.ps1</c>, the pilot's scores, run by Windows PowerShell on the made-up records of
/// <c>tests/fixtures/scores</c> and its file of trajectories in a temporary folder, never on the real records: one
/// line per unit with its calls in order and the events of <c>docs/axKit/scores.json</c> it earned, its score the sum
/// of the table's points; a builder without usage lines scored from its records alone; points for outcomes, never for
/// the number of calls; a flag's points only once its friction is retired; one unit's line written in place; and a
/// table the script cannot score by refused.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class ScoresScriptTests
{
    private static string Root => SourceTexts.RepositoryRoot();

    private static string Fixtures => Path.Combine(Root, "tests", "fixtures", "scores");

    private static string RealScores => Path.Combine(Root, "docs", "axKit", "scores.json");

    private static ProcessResult Scores(params string[] arguments) => Script("scores.ps1", arguments);

    private static ProcessResult Script(string name, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(Root, "tools", name) }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the script did not end");
        return result;
    }

    private static string[] Lines(ProcessResult result) => (result.Output ?? string.Empty).ReplaceLineEndings("\n").Split('\n');

    /// <summary>The trajectories of the file, by unit, in the file's order.</summary>
    private static List<JsonObject> Trajectories(string file) =>
        File.ReadAllLines(file).Where(line => line.Trim().Length > 0).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();

    private static JsonObject Of(List<JsonObject> lines, string unit) => lines.Single(line => line["unit"]!.GetValue<string>() == unit);

    private static string[] Events(JsonObject line) => line["events"]!.AsArray().Select(one => one!["kind"]!.GetValue<string>()).ToArray();

    private static int Score(JsonObject line) => line["score"]!.GetValue<int>();

    /// <summary>The points the real table gives a kind.</summary>
    private static int Points(string kind) =>
        JsonNode.Parse(File.ReadAllText(RealScores))!["kinds"]!.AsArray().Single(row => row!["id"]!.GetValue<string>() == kind)!["points"]!.GetValue<int>();

    private static string Signed(int points) => points >= 0 ? "+" + points : points.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>A copy of the real table with retired lines for the flags of u1-alpha (awkward) and of u2-beta (missing-tool, a kind it never flagged).</summary>
    private static string RetiredTable(TempFolder folder)
    {
        var table = JsonNode.Parse(File.ReadAllText(RealScores))!.AsObject();
        table["retired"] = new JsonArray(
            new JsonObject { ["unit"] = "u1-alpha", ["kind"] = "awkward", ["tool"] = "tools/touches.ps1" },
            new JsonObject { ["unit"] = "u2-beta", ["kind"] = "missing-tool", ["tool"] = "tools/show.ps1" });
        return folder.File("scores.json", table.ToJsonString());
    }

    [Fact]
    public void All_writes_one_trajectory_line_per_unit_with_its_calls_in_order_and_its_score_by_the_table()
    {
        using var folder = new TempFolder("scores-all");
        var output = Path.Combine(folder.Path, "trajectories.jsonl");
        var result = Scores("-All", "-Since", "2026-12-01", "-From", Fixtures, "-Out", output);
        Assert.True(result.ExitCode == 0, result.Output);
        var lines = Trajectories(output);

        // One line a unit, in the order of their names; the unit before the moment is left out.
        Assert.Equal(new[] { "u1-alpha", "u2-beta", "u3-gamma", "u4-delta", "u5-epsilon" }, lines.Select(line => line["unit"]!.GetValue<string>()).ToArray());
        Assert.DoesNotContain("u0-old", File.ReadAllText(output), StringComparison.Ordinal);

        // u1-alpha: its calls in order, its flag, and every event of the table it earned, its score their points' sum.
        var first = Of(lines, "u1-alpha");
        Assert.Equal(new[] { "next_assignment", "read_brief", "show", "run_tests", "run_tests", "write_report", "hand_back" }, first["calls"]!.AsArray().Select(call => call!["tool"]!.GetValue<string>()).ToArray());
        Assert.Equal(1, first["calls"]![3]!["exit"]!.GetValue<int>());
        Assert.Null(first["calls"]![1]!["exit"]);
        Assert.Equal("awkward", first["flags"]![0]!["kind"]!.GetValue<string>());
        Assert.Equal(new[] { "hand-back-first", "brought", "test-seen-failing", "server-steps" }, Events(first));
        var firstScore = Points("hand-back-first") + Points("brought") + Points("test-seen-failing") + Points("server-steps");
        Assert.Equal(firstScore, Score(first));
        Assert.Equal("sonnet", first["model"]!.GetValue<string>());
        Assert.Equal("builder", first["role"]!.GetValue<string>());
        Assert.Contains($"u1-alpha (c1, sonnet, builder): score {firstScore}: hand-back-first {Signed(Points("hand-back-first"))}, brought {Signed(Points("brought"))}, test-seen-failing {Signed(Points("test-seen-failing"))}, server-steps {Signed(Points("server-steps"))}.", Lines(result));

        // u2-beta: held at the third call, brought and mended by hand; no run of the tests, so no server-steps.
        var second = Of(lines, "u2-beta");
        Assert.Equal(new[] { "hand-back-later", "brought", "bring-mended" }, Events(second));
        Assert.Equal(Points("hand-back-later") + Points("brought") + Points("bring-mended"), Score(second));
        Assert.True(second["mended"]!.GetValue<bool>());

        // u5-epsilon: held at the second call; a check "faults" is no fault tried, so no test-seen-failing.
        var fifth = Of(lines, "u5-epsilon");
        Assert.Equal(new[] { "hand-back-second", "server-steps" }, Events(fifth));
        Assert.DoesNotContain("test-seen-failing", Events(fifth));
        Assert.False(fifth["brought"]!.GetValue<bool>());

        Assert.Contains($"scores: 5 unit(s) scored by docs/axKit/scores.json; their trajectories written to {output}.", Lines(result));
    }

    [Fact]
    public void A_builder_without_usage_lines_gets_its_line_from_the_hand_back_and_bring_records()
    {
        using var folder = new TempFolder("scores-builder");
        var output = Path.Combine(folder.Path, "trajectories.jsonl");
        Assert.Equal(0, Scores("-All", "-Since", "2026-12-01", "-From", Fixtures, "-Out", output).ExitCode);
        var line = Of(Trajectories(output), "u3-gamma");
        Assert.Empty(line["calls"]!.AsArray());
        Assert.Equal("b3", line["agent"]!.GetValue<string>());
        Assert.Equal("agent-b3", line["worktree"]!.GetValue<string>());
        Assert.Equal("opus", line["model"]!.GetValue<string>());
        var handBacks = line["handBacks"]!.AsObject();
        Assert.Null(handBacks["calls"]);
        Assert.Equal("record", handBacks["countedFrom"]!.GetValue<string>());
        Assert.Equal("ok", handBacks["verdict"]!.GetValue<string>());
        Assert.Equal(new[] { "brought", "test-seen-failing" }, Events(line));
        Assert.DoesNotContain(Events(line), kind => kind.StartsWith("hand-back-", StringComparison.Ordinal) || kind == "server-steps");
        Assert.Equal(Points("brought") + Points("test-seen-failing"), Score(line));
    }

    private static string Record(string unit, string verdict, string? tries, string at) =>
        "{\"unit\":\"" + unit + "\",\"worktree\":\"agent-" + unit + "\",\"at\":\"" + at + "\",\"verdict\":\"" + verdict + "\"" +
        (tries is null ? string.Empty : ",\"tries\":" + tries) + ",\"checks\":[]}";

    [Fact]
    public void A_unit_with_no_hand_back_call_takes_its_hand_back_points_from_the_tries_of_its_newest_ok_record()
    {
        using var folder = new TempFolder("scores-tries");
        var from = Path.Combine(folder.Path, "from");
        var records = new Dictionary<string, string>
        {
            ["one"] = Record("t-one", "ok", "1", "2026-12-20T10:00:00+00:00"),
            ["two"] = Record("t-two", "ok", "2", "2026-12-20T10:00:00+00:00"),
            ["three"] = Record("t-three", "ok", "3", "2026-12-20T10:00:00+00:00"),
            ["refused"] = Record("t-refused", "refused", "1", "2026-12-20T10:00:00+00:00"),
            ["none"] = Record("t-none", "ok", null, "2026-12-20T10:00:00+00:00"),
            ["called"] = Record("t-called", "ok", "3", "2026-12-20T10:00:00+00:00"),
        };
        foreach (var (name, text) in records)
        {
            folder.File(Path.Combine("from", "hand-back", name + ".json"), text);
        }

        // A newer refused record does not hide the older ok one: the newest ok record is the one read.
        folder.File(Path.Combine("from", "hand-back", "one-later.json"), Record("t-one", "refused", "2", "2026-12-21T10:00:00+00:00"));
        // t-called has a hand_back call through the server that ended 0 at the first call, though its record says three tries.
        folder.File(
            Path.Combine("from", "usage-dev-mcp.jsonl"),
            "{\"time\":\"2026-12-20T09:00:00Z\",\"server\":\"dev\",\"tool\":\"next_assignment\",\"agent\":\"c9\",\"unit\":\"t-called\",\"ms\":9,\"exit\":0,\"error\":false}\n" +
            "{\"time\":\"2026-12-20T09:30:00Z\",\"server\":\"dev\",\"tool\":\"hand_back\",\"agent\":\"c9\",\"unit\":\"t-called\",\"ms\":9,\"exit\":0,\"error\":false}\n");

        var output = Path.Combine(folder.Path, "trajectories.jsonl");
        var result = Scores("-All", "-From", from, "-Out", output);
        Assert.True(result.ExitCode == 0, result.Output);
        var lines = Trajectories(output);

        Assert.Equal(new[] { "hand-back-first" }, Events(Of(lines, "t-one")));
        Assert.Equal(new[] { "hand-back-second" }, Events(Of(lines, "t-two")));
        Assert.Equal(new[] { "hand-back-later" }, Events(Of(lines, "t-three")));
        Assert.Empty(Events(Of(lines, "t-refused")));
        Assert.Empty(Events(Of(lines, "t-none")));
        Assert.Equal("record", Of(lines, "t-one")["handBacks"]!["countedFrom"]!.GetValue<string>());
        Assert.Equal(Points("hand-back-first"), Score(Of(lines, "t-one")));

        var called = Of(lines, "t-called");
        Assert.Equal(new[] { "hand-back-first" }, Events(called));
        Assert.Equal("usage log", called["handBacks"]!["countedFrom"]!.GetValue<string>());
    }

    [Fact]
    public void Points_go_to_outcomes_never_to_the_number_of_calls()
    {
        using var folder = new TempFolder("scores-volume");
        var output = Path.Combine(folder.Path, "trajectories.jsonl");
        Assert.Equal(0, Scores("-All", "-Since", "2026-12-01", "-From", Fixtures, "-Out", output).ExitCode);
        var lines = Trajectories(output);
        var few = Of(lines, "u1-alpha");
        var many = Of(lines, "u4-delta");
        Assert.True(many["calls"]!.AsArray().Count > 2 * few["calls"]!.AsArray().Count, "u4-delta makes more than twice u1-alpha's calls");
        Assert.Equal(Score(few), Score(many));
        Assert.Equal(Events(few), Events(many));

        // A hand_back call refused before its script ran (its exit null) is no hand-back: the one after it is the first.
        var handBacks = many["handBacks"]!.AsObject();
        Assert.Equal(1, handBacks["calls"]!.GetValue<int>());
        Assert.Equal(1, handBacks["heldAt"]!.GetValue<int>());
        Assert.DoesNotContain("hand-back-second", Events(many));
    }

    [Fact]
    public void A_flags_points_wait_until_its_friction_is_retired()
    {
        using var folder = new TempFolder("scores-retired");
        var plain = Path.Combine(folder.Path, "plain.jsonl");
        Assert.Equal(0, Scores("-All", "-Since", "2026-12-01", "-From", Fixtures, "-Out", plain).ExitCode);
        var before = Of(Trajectories(plain), "u1-alpha");
        Assert.DoesNotContain("flag-retired", Events(before));

        var retired = Path.Combine(folder.Path, "retired.jsonl");
        Assert.Equal(0, Scores("-All", "-Since", "2026-12-01", "-From", Fixtures, "-Out", retired, "-Table", RetiredTable(folder)).ExitCode);
        var lines = Trajectories(retired);
        var after = Of(lines, "u1-alpha");
        Assert.Contains("flag-retired", Events(after));
        Assert.Equal(Score(before) + Points("flag-retired"), Score(after));
        Assert.Equal("tools/touches.ps1", after["events"]!.AsArray().Single(one => one!["kind"]!.GetValue<string>() == "flag-retired")!["retiredBy"]!.GetValue<string>());

        // A retired line of a kind the unit never flagged earns it nothing.
        Assert.DoesNotContain("flag-retired", Events(Of(lines, "u2-beta")));
    }

    [Fact]
    public void Unit_writes_its_own_line_in_place_and_keeps_the_other_units_lines()
    {
        using var folder = new TempFolder("scores-unit");
        var other = "{\"unit\":\"zz-other\",\"score\":7}";
        var output = folder.File("trajectories.jsonl", other + "\n{\"unit\":\"u2-beta\",\"score\":99}\n");
        var result = Scores("-Unit", "u2-beta", "-From", Fixtures, "-Out", output);
        Assert.True(result.ExitCode == 0, result.Output);
        var lines = File.ReadAllLines(output).Where(line => line.Length > 0).ToList();
        Assert.Equal(2, lines.Count);
        Assert.Equal(other, lines[0]);
        var line = JsonNode.Parse(lines[1])!.AsObject();
        Assert.Equal("u2-beta", line["unit"]!.GetValue<string>());
        Assert.Equal(Points("hand-back-later") + Points("brought") + Points("bring-mended"), Score(line));
        Assert.DoesNotContain("\"score\":99", File.ReadAllText(output), StringComparison.Ordinal);
        Assert.Contains("scores: the unit's trajectory written to " + output + ", the other units' lines kept.", Lines(result));

        // A unit no record names is refused and the file left as it was; neither -Unit nor -All is a usage error.
        var written = File.ReadAllText(output);
        var unknown = Scores("-Unit", "u9-none", "-From", Fixtures, "-Out", output);
        Assert.Equal(1, unknown.ExitCode);
        Assert.Contains("scores: no record names the unit u9-none", unknown.Output, StringComparison.Ordinal);
        Assert.Equal(written, File.ReadAllText(output));
        Assert.Equal(2, Scores("-From", Fixtures, "-Out", output).ExitCode);
    }

    private const string Helper = "pilot-records.ps1";

    /// <summary>The names of the functions a script's text defines.</summary>
    private static string[] Functions(string script) =>
        Regex.Matches(script, @"(?im)(?:^|[;{}])[ \t]*function[ \t]+([A-Za-z0-9-]+)").Select(match => match.Groups[1].Value).ToArray();

    /// <summary>What a script lacks or repeats of the helper: no dot-source of it, or a function of it defined again.</summary>
    private static List<string> HelperFaults(string script, string[] helperFunctions)
    {
        var faults = new List<string>();
        if (!Regex.IsMatch(script, @"(?m)^\. \(Join-Path \$PSScriptRoot '" + Regex.Escape(Helper) + @"'\)"))
        {
            faults.Add("does not dot-source " + Helper);
        }

        faults.AddRange(Functions(script).Intersect(helperFunctions, StringComparer.OrdinalIgnoreCase).Select(name => "defines " + name + " again"));
        return faults;
    }

    [Fact]
    public void Both_scripts_read_the_pilots_records_through_one_helper()
    {
        var helper = Functions(File.ReadAllText(Path.Combine(Root, "tools", Helper)));
        Assert.Contains("Read-JsonLines", helper);
        Assert.Contains("Get-HandBacks", helper);
        // What a unit earns is scores.ps1's own: the helper reads records and scores nothing.
        Assert.DoesNotContain("Get-UnitEvents", helper);
        foreach (var script in new[] { "scores.ps1", "frictions.ps1" })
        {
            var faults = HelperFaults(File.ReadAllText(Path.Combine(Root, "tools", script)), helper);
            Assert.True(faults.Count == 0, script + ": " + string.Join(", ", faults));
        }

        // The counterexample: a script that reads the records by itself is named for both faults.
        var own = "$x = 1\nfunction get-value($Dictionary, [string]$Name) { return $null }\n";
        Assert.Equal(new[] { "does not dot-source " + Helper, "defines get-value again" }, HelperFaults(own, helper));
    }

    [Fact]
    public void A_related_note_is_counted_as_a_flag_kind_of_its_own_and_the_table_with_it_holds()
    {
        using var folder = new TempFolder("scores-related");
        folder.File(
            Path.Combine("from", "reports", "u1.frictions.jsonl"),
            """{"time":"2026-12-20T10:00:00Z","unit":"u1","agent":"agent-x","kind":"related","item":"a title","words":"Unit u9 changes the same script","steps":""}""" + "\n");

        var pilot = Script("frictions.ps1", "-Pilot", "-Since", "2026-12-01", "-From", Path.Combine(folder.Path, "from"));
        var check = Script("frictions.ps1", "-Check");

        Assert.Equal(0, pilot.ExitCode);
        Assert.Contains("- related: 1, from 1 agent(s).", Lines(pilot));
        // related is no friction, so the review's table needs no kind for it.
        Assert.True(check.ExitCode == 0, check.Output + check.Error);

        // The counterexample: any other flag kind the review's table lacks is still refused.
        var table = JsonNode.Parse(File.ReadAllText(RealScores))!.AsObject();
        table["flagKinds"]!.AsArray().Add("shy");
        var refused = Script("frictions.ps1", "-Check", "-ScoreTable", folder.File("shy.json", table.ToJsonString()));
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("the flag kind shy is no kind of docs/axKit/frictions.json.", refused.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_kind_of_the_table_is_earned_by_the_fixtures_and_a_table_without_one_is_refused()
    {
        using var folder = new TempFolder("scores-kinds");
        var output = Path.Combine(folder.Path, "trajectories.jsonl");
        Assert.Equal(0, Scores("-All", "-From", Fixtures, "-Out", output, "-Table", RetiredTable(folder)).ExitCode);
        var earned = Trajectories(output).SelectMany(Events).ToHashSet(StringComparer.Ordinal);
        var kinds = JsonNode.Parse(File.ReadAllText(RealScores))!["kinds"]!.AsArray().Select(row => row!["id"]!.GetValue<string>()).ToList();
        Assert.All(kinds, kind => Assert.Contains(kind, earned));

        // A table without a kind the script earns, or with points that are no whole number, is refused.
        var table = JsonNode.Parse(File.ReadAllText(RealScores))!.AsObject();
        var rows = table["kinds"]!.AsArray();
        rows.Remove(rows.Single(row => row!["id"]!.GetValue<string>() == "brought"));
        var refused = Scores("-All", "-From", Fixtures, "-Out", output, "-Table", folder.File("no-brought.json", table.ToJsonString()));
        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("gives no whole number of points to: brought;", refused.Output, StringComparison.Ordinal);

        var fraction = JsonNode.Parse(File.ReadAllText(RealScores))!.AsObject();
        fraction["kinds"]!.AsArray().Single(row => row!["id"]!.GetValue<string>() == "server-steps")!.AsObject()["points"] = 1.5;
        Assert.Equal(2, Scores("-All", "-From", Fixtures, "-Out", output, "-Table", folder.File("fraction.json", fraction.ToJsonString())).ExitCode);
    }
}

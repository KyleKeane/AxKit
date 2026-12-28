using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The assignment queue (<c>tools/assign.ps1</c>), run by Windows PowerShell in a repository of the test's own with
/// unit files, briefs, hand-back records and a list "builds" of its own: -Next gives the first ready unit of the role,
/// by Order then name, to one agent and prints one JSON line, or the line of none with why (exit 3); asks made at the
/// same moment from separate processes never get one unit twice nor two units whose files meet; a taken unit past its
/// Hours without a hand-back goes back with -Expire, one without Hours never; -Release and -Refuse; and a wave's start
/// counts a taken unit in flight.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class AssignScriptTests
{
    /// <summary>The scripts the queue runs and dot-sources, copied from the repository.</summary>
    private static readonly string[] Scripts =
    [
        "assign.ps1", "wave.ps1", "brief.ps1", "siblings.ps1", "ordinal.ps1", "tracking-lines.ps1", "bring-record.ps1",
        "hand-back-record.ps1", "items.ps1", "test-slot.ps1",
    ];

    /// <summary>The list "builds" in the queue's form: the list.json handed over with the queue.</summary>
    private const string ListConfig = """
        {
          "format": "axkit-list 2",
          "details": { "Notes": "A stand-in of the builds." },
          "item fields": [
            { "title": "Unit", "type": "text", "value": "" },
            { "title": "State", "type": "choice", "value": "briefed", "options": [ "briefed", "ready", "taken", "running", "handed back", "brought", "committed", "pushed", "refused" ] },
            { "title": "Since", "type": "datetime", "value": "" },
            { "title": "Order", "type": "number", "value": "" },
            { "title": "Role", "type": "text", "value": "" },
            { "title": "Strand", "type": "text", "value": "" },
            { "title": "Hours", "type": "number", "value": "" },
            { "title": "Taken by", "type": "text", "value": "" },
            { "title": "Taken at", "type": "text", "value": "" },
            { "title": "Worktree", "type": "text", "value": "" },
            { "title": "Commit", "type": "text", "value": "" },
            { "title": "Why", "type": "text", "value": "" },
            { "title": "Item", "type": "text", "value": "" },
            { "title": "Model", "type": "text", "value": "" },
            { "title": "Type", "type": "text", "value": "" },
            { "title": "Class", "type": "choice", "value": "ordinary", "options": [ "ordinary", "trust" ] },
            { "title": "Files", "type": "longtext", "value": "" },
            { "title": "Tests", "type": "text", "value": "" },
            { "title": "Scripts", "type": "text", "value": "" },
            { "title": "Done when", "type": "longtext", "value": "" },
            { "title": "Base", "type": "text", "value": "" },
            { "title": "Done", "type": "check", "value": false }
          ],
          "actions": []
        }
        """;

    private static ProcessResult Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        return result;
    }

    private static void Write(string folder, string name, string text)
    {
        var path = Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>A repository on main whose first commit holds the scripts, with origin/main at it, and the list's list.json; its base.</summary>
    private static (string Repository, string Base) Make(TempFolder folder)
    {
        var repository = Path.Combine(folder.Path, "repository");
        Directory.CreateDirectory(repository);
        Assert.Equal(0, Git(repository, "init", "-q", "-b", "main").ExitCode);
        Git(repository, "config", "user.name", "test");
        Git(repository, "config", "user.email", "test");
        Git(repository, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var script in Scripts)
        {
            Write(repository, "tools/" + script, File.ReadAllText(Path.Combine(tools, script)));
        }

        Write(repository, "src.txt", "one\n");
        Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository, "commit", "-q", "-m", "The first commit").ExitCode);
        Assert.Equal(0, Git(repository, "update-ref", "refs/remotes/origin/main", "HEAD").ExitCode);
        folder.File(Path.Combine("lists", "builds", "list.json"), ListConfig);
        return (repository, Git(repository, "rev-parse", "HEAD").Printed.Trim());
    }

    private static string Units(TempFolder folder) => Path.Combine(folder.Path, "units");

    private static string Briefs(TempFolder folder) => Path.Combine(folder.Path, "briefs");

    private static string Records(TempFolder folder) => Path.Combine(folder.Path, "records");

    private static string Builds(TempFolder folder) => Path.Combine(folder.Path, "lists", "builds");

    private static string Tree(TempFolder folder, string name) => Path.Combine(folder.Path, "trees", name);

    /// <summary>A unit file as tools/brief.ps1 writes it, with its brief beside it; hours only when given.</summary>
    private static void Unit(TempFolder folder, string name, string commit, string type, double? hours, params string[] files)
    {
        var unit = new Dictionary<string, object>
        {
            ["unit"] = name,
            ["item"] = "An item of the test",
            ["model"] = "opus",
            ["type"] = type,
            ["class"] = "ordinary",
            ["files"] = files,
            ["tests"] = new[] { "SomeTests" },
            ["scripts"] = Array.Empty<string>(),
            ["doneWhen"] = $"the {name} part is built",
            ["base"] = commit,
        };
        if (hours is { } limit)
        {
            unit["hours"] = limit;
        }

        folder.File(Path.Combine("units", name + ".json"), JsonSerializer.Serialize(unit));
        folder.File(Path.Combine("briefs", "brief-" + name + ".md"), $"# Brief: {name}\n\nUnit: {name}\n");
    }

    private static string[] Common(TempFolder folder) =>
        ["-UnitsFolder", Units(folder), "-Folder", Briefs(folder), "-Lists", Builds(folder), "-RecordFolder", Records(folder)];

    private static ProcessResult Run(string repository, string script, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", script) }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, script + " did not end");
        return result;
    }

    private static ProcessResult Assign(TempFolder folder, string repository, params string[] arguments) =>
        Run(repository, "assign.ps1", arguments.Concat(Common(folder)).ToArray());

    private static ProcessResult Next(TempFolder folder, string repository, string agent, string role = "builder") =>
        Assign(folder, repository, "-Next", "-Role", role, "-Agent", agent, "-Worktree", Tree(folder, agent));

    /// <summary>The one line -Next prints, as JSON; the output holds that line and nothing else.</summary>
    private static JsonElement OneLine(ProcessResult result)
    {
        var lines = result.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.True(lines.Length == 1, "-Next printed more than one line: " + result.Printed + result.Error);
        return JsonDocument.Parse(lines[0]).RootElement;
    }

    /// <summary>The list's entries by their Unit.</summary>
    private static Dictionary<string, (string File, JsonElement Entry)> Entries(TempFolder folder) =>
        Directory.GetFiles(Builds(folder), "*.json")
            .Where(file => Path.GetFileName(file) != "list.json")
            .Select(file => (File: file, Entry: JsonDocument.Parse(File.ReadAllText(file)).RootElement))
            .ToDictionary(one => one.Entry.GetProperty("Unit").GetString()!, one => one);

    /// <summary>An entry's file with one field set to a text, as a person writes it in axTask.</summary>
    private static void SetField(string file, string field, string value)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        node[field] = value;
        File.WriteAllText(file, node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string[] Lines(ProcessResult result) => result.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    [Fact]
    public void Next_passes_over_the_asking_worktrees_own_changes_and_holds_a_unit_back_for_another_worktrees()
    {
        using var folder = new TempFolder("assign-script");
        var (repository, commit) = Make(folder);
        Unit(folder, "u-own", commit, "builder", null, "tools/own.ps1");
        Unit(folder, "u-other", commit, "builder", null, "tools/other.ps1");
        Assert.Equal(0, Git(repository, "worktree", "add", "-q", "-b", "own-branch", Tree(folder, "agent-own")).ExitCode);
        Assert.Equal(0, Git(repository, "worktree", "add", "-q", "-b", "other-branch", Tree(folder, "agent-else")).ExitCode);
        // The asking worktree changed u-own's file and left it uncommitted; another worktree changed u-other's.
        Write(Tree(folder, "agent-own"), "tools/own.ps1", "changed\n");
        // The other one's head is past the base, so no unit is matched to it: its open change alone holds u-other back.
        Write(Tree(folder, "agent-else"), "elsewhere.txt", "x\n");
        Assert.Equal(0, Git(Tree(folder, "agent-else"), "add", "-A").ExitCode);
        Assert.Equal(0, Git(Tree(folder, "agent-else"), "commit", "-q", "-m", "Elsewhere").ExitCode);
        Write(Tree(folder, "agent-else"), "tools/other.ps1", "changed\n");

        var own = Next(folder, repository, "agent-own");
        Assert.True(own.ExitCode == 0, own.Printed + own.Error);
        Assert.Equal("u-own", OneLine(own).GetProperty("unit").GetString());

        // The counterexample: the same ask from a worktree that changed nothing is held back for the other's file.
        Assert.Equal(0, Git(repository, "worktree", "add", "-q", "-b", "idle-branch", Tree(folder, "agent-idle")).ExitCode);
        var idle = Next(folder, repository, "agent-idle");
        Assert.True(idle.ExitCode == 3, idle.Printed + idle.Error);
        Assert.Contains("u-other is held back", OneLine(idle).GetProperty("why").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Next_gives_the_first_ready_unit_of_the_role_by_order_then_name_once_and_says_why_when_none_is_ready()
    {
        using var folder = new TempFolder("assign-script");
        var (repository, commit) = Make(folder);
        Unit(folder, "u-alpha", commit, "builder", null, "tools/a.ps1 (new)");
        Unit(folder, "u-beta", commit, "builder", null, "tools/b.ps1");
        Unit(folder, "u-gamma", commit, "builder", null, "tools/a.ps1, the same file as u-alpha's");
        Unit(folder, "u-scribe", commit, "writer", null, "docs/w.md");
        Unit(folder, "u-plain", commit, "general-purpose", null, "tools/p.ps1");
        // The coordinator's Order puts u-beta before the names' order.
        Assert.Equal(0, Assign(folder, repository, "-Status").ExitCode);
        SetField(Entries(folder)["u-beta"].File, "Order", "1");
        var before = DateTimeOffset.UtcNow.AddSeconds(-2);

        var first = Next(folder, repository, "agent-one");
        var second = Next(folder, repository, "agent-two");
        var none = Next(folder, repository, "agent-three");

        Assert.True(first.ExitCode == 0, first.Printed + first.Error);
        var given = OneLine(first);
        Assert.Equal("u-beta", given.GetProperty("unit").GetString());
        Assert.Equal(Path.Combine(Briefs(folder), "brief-u-beta.md"), given.GetProperty("brief").GetString());
        Assert.Equal(Path.Combine(Units(folder), "u-beta.json"), given.GetProperty("unitFile").GetString());
        Assert.Equal(Path.Combine(folder.Path, "reports", "u-beta.md"), given.GetProperty("report").GetString());
        var takenAt = DateTimeOffset.Parse(given.GetProperty("takenAt").GetString()!, CultureInfo.InvariantCulture);
        Assert.InRange(takenAt, before, DateTimeOffset.UtcNow.AddSeconds(2));
        Assert.EndsWith("Z", given.GetProperty("takenAt").GetString(), StringComparison.Ordinal);
        Assert.True(second.ExitCode == 0, second.Printed + second.Error);
        Assert.Equal("u-alpha", OneLine(second).GetProperty("unit").GetString());
        // None ready: u-gamma meets the taken u-alpha, and u-plain is of no role.
        Assert.True(none.ExitCode == 3, none.Printed + none.Error);
        var why = OneLine(none);
        Assert.Equal(JsonValueKind.Null, why.GetProperty("unit").ValueKind);
        Assert.Equal("None ready for the role builder: u-gamma is held back, tools/a.ps1 is in the unit u-gamma and the unit u-alpha, taken.", why.GetProperty("why").GetString());

        var entries = Entries(folder);
        Assert.Equal("taken", entries["u-beta"].Entry.GetProperty("State").GetString());
        Assert.Equal("agent-one", entries["u-beta"].Entry.GetProperty("Taken by").GetString());
        Assert.Equal(given.GetProperty("takenAt").GetString(), entries["u-beta"].Entry.GetProperty("Taken at").GetString());
        Assert.Equal(Tree(folder, "agent-one"), entries["u-beta"].Entry.GetProperty("Worktree").GetString());
        Assert.Equal("builder", entries["u-beta"].Entry.GetProperty("Role").GetString());
        Assert.Equal(string.Empty, entries["u-plain"].Entry.GetProperty("Role").GetString());

        // The same agent asking again from its worktree is given its unit again; another agent there is refused.
        var again = Next(folder, repository, "agent-one");
        Assert.True(again.ExitCode == 0, again.Printed + again.Error);
        Assert.Equal(given.GetRawText(), OneLine(again).GetRawText());
        var intruder = Assign(folder, repository, "-Next", "-Role", "builder", "-Agent", "agent-nine", "-Worktree", Tree(folder, "agent-one"));
        Assert.Equal(1, intruder.ExitCode);
        Assert.Equal(string.Empty, intruder.Printed.Trim());
        Assert.Contains("holds the unit u-beta, taken by agent-one", intruder.Error, StringComparison.Ordinal);

        // The writer's role has its own unit; a role, a worktree or a list that is not there is refused with exit 1.
        Assert.Equal("u-scribe", OneLine(Next(folder, repository, "agent-four", "writer")).GetProperty("unit").GetString());
        var role = Next(folder, repository, "agent-five", "reader");
        Assert.Equal(1, role.ExitCode);
        Assert.Contains("-Role is builder or writer", role.Error, StringComparison.Ordinal);
        var relative = Assign(folder, repository, "-Next", "-Role", "builder", "-Agent", "agent-six", "-Worktree", "trees\\agent-six");
        Assert.Equal(1, relative.ExitCode);
        Assert.Contains("is not a full path", relative.Error, StringComparison.Ordinal);
        File.Delete(Path.Combine(Builds(folder), "list.json"));
        var unlisted = Next(folder, repository, "agent-seven");
        Assert.Equal(1, unlisted.ExitCode);
        Assert.Contains("has no list.json", unlisted.Error, StringComparison.Ordinal);
        Assert.Equal(2, Assign(folder, repository, "-Next", "-Status").ExitCode);
    }

    /// <summary>
    /// Separate PowerShell processes, held at one gate and let go at the same moment, each ask for units until none is
    /// ready, many rounds over a fresh list: no unit is given twice, and of each pair of units that share a file one
    /// alone is given, every unit free of a pair given once.
    /// </summary>
    [Theory]
    [InlineData(2, 6)]
    [InlineData(8, 3)]
    public async Task Asks_at_the_same_moment_never_get_one_unit_twice_nor_two_units_whose_files_meet(int processes, int rounds)
    {
        using var folder = new TempFolder("assign-race");
        var (repository, commit) = Make(folder);
        var pairs = processes;
        var singles = 2;
        var paired = new List<(string One, string Two)>();
        for (var i = 1; i <= pairs; i++)
        {
            Unit(folder, $"u-pair{i}a", commit, "builder", null, $"tools/pair{i}.ps1", $"tools/only{i}a.ps1");
            Unit(folder, $"u-pair{i}b", commit, "builder", null, $"tools/pair{i}.ps1 (the same file)", $"tools/only{i}b.ps1");
            paired.Add(($"u-pair{i}a", $"u-pair{i}b"));
        }

        for (var i = 1; i <= singles; i++)
        {
            Unit(folder, $"u-single{i}", commit, "builder", null, $"tools/single{i}.ps1");
        }

        var script = Path.Combine(repository, "tools", "assign.ps1");
        for (var round = 1; round <= rounds; round++)
        {
            foreach (var entry in Directory.GetFiles(Builds(folder), "*.json").Where(file => Path.GetFileName(file) != "list.json"))
            {
                File.Delete(entry);
            }

            var gateName = $"Local\\axkit-assign-test-{Guid.NewGuid():N}";
            var readyName = gateName + "-ready";
            using var gate = new EventWaitHandle(false, EventResetMode.ManualReset, gateName);
            using var ready = new Semaphore(0, processes, readyName);
            var runs = new List<Task<ProcessResult>>();
            for (var p = 1; p <= processes; p++)
            {
                var agent = $"r{round}p{p}";
                var command = $"$gate = [Threading.EventWaitHandle]::OpenExisting('{gateName}'); [void]([Threading.Semaphore]::OpenExisting('{readyName}')).Release(); [void]$gate.WaitOne(); "
                    + "for ($i = 0; $i -lt 12; $i++) { "
                    + $"& '{script}' -Next -Role builder -Agent \"{agent}-$i\" -Worktree (Join-Path '{Path.Combine(folder.Path, "trees")}' \"{agent}-$i\") "
                    + $"-UnitsFolder '{Units(folder)}' -Folder '{Briefs(folder)}' -Lists '{Builds(folder)}' -RecordFolder '{Records(folder)}'; "
                    + "$code = $LASTEXITCODE; [Console]::Out.WriteLine(\"exit $code\"); if ($code -ne 0) { break } }";
                var start = new ProcessStartInfo(SystemPrograms.PowerShell);
                foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
                {
                    start.ArgumentList.Add(argument);
                }

                runs.Add(Task.Run(() => ProcessRun.Run(start, [], ScriptLimit.ForOneStart)));
            }

            for (var p = 0; p < processes; p++)
            {
                Assert.True(ready.WaitOne(ScriptLimit.ForOneStart), "a process did not reach the gate");
            }

            gate.Set();
            var finished = await Task.WhenAll(runs);

            var given = new List<string>();
            foreach (var run in finished)
            {
                Assert.False(run.TimedOut, "an ask did not end");
                var lines = run.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
                Assert.True(lines.Length % 2 == 0 && lines.Length >= 2, "an ask printed other than one line and its exit: " + run.Printed + run.Error);
                for (var at = 0; at < lines.Length; at += 2)
                {
                    var answer = JsonDocument.Parse(lines[at]).RootElement;
                    var last = at == lines.Length - 2;
                    Assert.Equal(last ? "exit 3" : "exit 0", lines[at + 1]);
                    if (!last)
                    {
                        given.Add(answer.GetProperty("unit").GetString()!);
                    }
                    else
                    {
                        Assert.Equal(JsonValueKind.Null, answer.GetProperty("unit").ValueKind);
                    }
                }
            }

            Assert.True(given.Count == given.Distinct(StringComparer.Ordinal).Count(), $"round {round}: a unit was given twice: {string.Join(", ", given.Order(StringComparer.Ordinal))}");
            foreach (var (one, two) in paired)
            {
                Assert.True(given.Contains(one) ^ given.Contains(two), $"round {round}: of {one} and {two}, which share a file, exactly one is given: {string.Join(", ", given.Order(StringComparer.Ordinal))}");
            }

            Assert.Equal(pairs + singles, given.Count);
            var taken = Entries(folder).Values.Where(one => one.Entry.GetProperty("State").GetString() == "taken").Select(one => one.Entry.GetProperty("Unit").GetString()!);
            Assert.Equal(given.Order(StringComparer.Ordinal), taken.Order(StringComparer.Ordinal));
        }
    }

    [Fact]
    public void Expire_gives_back_a_taken_unit_past_its_hours_without_a_hand_back_and_one_without_hours_never()
    {
        using var folder = new TempFolder("assign-script");
        var (repository, commit) = Make(folder);
        Unit(folder, "u-timed", commit, "builder", 2, "tools/t.ps1");
        Unit(folder, "u-fresh", commit, "builder", 5, "tools/f.ps1");
        Unit(folder, "u-open", commit, "builder", null, "tools/o.ps1");
        Unit(folder, "u-handed", commit, "builder", 1, "tools/h.ps1");
        // u-handed is worked in a real worktree, and handed back.
        var handed = Path.Combine(folder.Path, "wt-hand");
        Assert.Equal(0, Git(repository, "worktree", "add", "-q", "-b", "wt-hand", handed).ExitCode);
        foreach (var agent in new[] { "agent-f", "agent-h", "agent-o", "agent-t" })
        {
            var worktree = agent == "agent-h" ? handed : Tree(folder, agent);
            var taken = Assign(folder, repository, "-Next", "-Role", "builder", "-Agent", agent, "-Worktree", worktree);
            Assert.True(taken.ExitCode == 0, taken.Printed + taken.Error);
        }

        Write(handed, "tools/h.ps1", "exit 0\n");
        HandedBack(folder, repository, handed, "u-handed", commit);
        var entries = Entries(folder);
        Assert.Equal("agent-t", entries["u-timed"].Entry.GetProperty("Taken by").GetString());
        var longAgo = DateTimeOffset.UtcNow.AddHours(-3).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        SetField(entries["u-timed"].File, "Taken at", longAgo);
        SetField(entries["u-handed"].File, "Taken at", longAgo);
        SetField(entries["u-open"].File, "Taken at", DateTimeOffset.UtcNow.AddHours(-1000).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));

        var status = Assign(folder, repository, "-Status");

        Assert.True(status.ExitCode == 0, status.Printed + status.Error);
        var lines = Lines(status);
        Assert.Contains(lines, line => line.StartsWith("u-open: taken (by agent-o, at ", StringComparison.Ordinal) && line.EndsWith(", no Hours: never expires)", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("u-timed: taken (by agent-t, at ", StringComparison.Ordinal) && line.EndsWith(", past: -Expire gives it back)", StringComparison.Ordinal));
        Assert.Contains("u-handed: handed back (worktree wt-hand)", lines);

        var expire = Assign(folder, repository, "-Expire");

        Assert.True(expire.ExitCode == 0, expire.Printed + expire.Error);
        Assert.Equal(
            [
                $"u-timed: taken by agent-t at {longAgo}, its 2 hours passed without a hand-back: given back, now ready",
                "expire: 1 given back, 1 taken within their Hours, 1 taken without Hours (never expire).",
            ],
            Lines(expire));
        var after = Entries(folder);
        Assert.Equal("ready", after["u-timed"].Entry.GetProperty("State").GetString());
        Assert.Equal(string.Empty, after["u-timed"].Entry.GetProperty("Taken by").GetString());
        Assert.Equal(string.Empty, after["u-timed"].Entry.GetProperty("Worktree").GetString());
        Assert.Equal("taken", after["u-open"].Entry.GetProperty("State").GetString());
        Assert.Equal("handed back", after["u-handed"].Entry.GetProperty("State").GetString());
        Assert.Equal(2, after["u-timed"].Entry.GetProperty("Hours").GetDouble());
        Assert.Equal("u-timed", OneLine(Next(folder, repository, "agent-z")).GetProperty("unit").GetString());

        // The coordinator gives a taken unit back; one not taken is refused. A refused unit is never offered again.
        var release = Assign(folder, repository, "-Release", "-Unit", "u-fresh");
        Assert.True(release.ExitCode == 0, release.Printed + release.Error);
        Assert.EndsWith(": given back by the coordinator, now ready", Lines(release)[^1], StringComparison.Ordinal);
        var notTaken = Assign(folder, repository, "-Release", "-Unit", "u-fresh");
        Assert.Equal(1, notTaken.ExitCode);
        Assert.Contains("u-fresh is ready, not taken", notTaken.Error, StringComparison.Ordinal);
        Assert.Equal(1, Assign(folder, repository, "-Refuse", "-Unit", "u-fresh").ExitCode);
        var refuse = Assign(folder, repository, "-Refuse", "-Unit", "u-fresh", "-Why", "its files are parted");
        Assert.True(refuse.ExitCode == 0, refuse.Printed + refuse.Error);
        Assert.Equal("refused", Entries(folder)["u-fresh"].Entry.GetProperty("State").GetString());
        Assert.Equal("its files are parted", Entries(folder)["u-fresh"].Entry.GetProperty("Why").GetString());
        var noMore = Next(folder, repository, "agent-y");
        Assert.Equal(3, noMore.ExitCode);
        Assert.Contains("u-fresh: refused (its files are parted)", Lines(Run(repository, "wave.ps1", "-Status", "-UnitsFolder", Units(folder), "-RecordFolder", Records(folder), "-Lists", Builds(folder))));
    }

    [Fact]
    public void A_wave_counts_a_taken_unit_in_flight_and_refuses_a_brief_whose_files_meet_it()
    {
        using var folder = new TempFolder("assign-script");
        var (repository, commit) = Make(folder);
        Unit(folder, "u-taken", commit, "builder", null, "tools/t.ps1");
        Assert.Equal(0, Next(folder, repository, "agent-one").ExitCode);
        folder.File("wave-briefs/brief-clash.md", "# Brief: clash\n\nUnit: u-clash\nItem: an item\nModel: Opus\nClass: ordinary\nFiles: tools/t.ps1\nTests: SomeTests\nDone when: it is built\nNot in this round: none\n");
        folder.File("wave-briefs/brief-apart.md", "# Brief: apart\n\nUnit: u-apart\nItem: an item\nModel: Opus\nClass: ordinary\nFiles: tools/other.ps1\nTests: SomeTests\nDone when: it is built\nNot in this round: none\n");
        var slots = new[] { $"AxKit.AssignTest.{Guid.NewGuid():N}.1" };

        ProcessResult Start(string brief) => Run(repository, "wave.ps1", brief, "-Folder", Path.Combine(folder.Path, "wave-briefs"), "-UnitsFolder", Units(folder), "-RecordFolder", Records(folder), "-Lists", Builds(folder), "-SlotNames", slots[0]);

        var clash = Start("clash");
        var apart = Start("apart");

        Assert.Equal(1, clash.ExitCode);
        Assert.Contains("tools/t.ps1 is in the brief clash (unit u-clash) and the unit u-taken, taken", clash.Printed, StringComparison.Ordinal);
        Assert.Contains("builders in flight: 0 running, 1 taken (u-taken), 0 handed back", clash.Printed, StringComparison.Ordinal);
        Assert.True(apart.ExitCode == 0, apart.Printed + apart.Error);
    }

    /// <summary>A hand-back record of the worktree that holds: written by the record's own functions, of its state now.</summary>
    private static void HandedBack(TempFolder folder, string repository, string worktree, string unit, string commit)
    {
        var tools = Path.Combine(repository, "tools");
        var command = $". '{Path.Combine(tools, "ordinal.ps1")}'; . '{Path.Combine(tools, "hand-back-record.ps1")}'; $w = '{worktree}'; "
            + $"Write-HandBackRecord (Get-HandBackPath $w '{Records(folder)}') ([ordered]@{{ unit = '{unit}'; worktree = (Split-Path -Leaf $w); base = '{commit[..8]}'; "
            + "head = (Get-WorktreeHead $w); state = (Get-WorktreeState $w); at = '2026-12-25T10:00:00+00:00'; verdict = 'ok'; checks = @(); report = '' })";
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the hand-back record was not written");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
    }

    /// <summary>DM-10.5: a unit file that says "contributor": false is passed over by -Next, named when it is the only unit ready, shown as "ready, for a builder" by -Status; a unit file without the field is given as before.</summary>
    [Fact]
    public void Next_passes_over_a_unit_for_a_builder_of_the_coordinators_names_it_when_alone_and_gives_a_unit_without_the_field()
    {
        using var folder = new TempFolder("assign-script");
        var (repository, commit) = Make(folder);
        Unit(folder, "u-a-cord", commit, "builder", null, "tools/a.ps1");
        Unit(folder, "u-b-plain", commit, "builder", null, "tools/b.ps1");
        Unit(folder, "u-c-old", commit, "builder", null, "tools/c.ps1");
        var unitFile = Path.Combine(Units(folder), "u-a-cord.json");
        var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(unitFile))!.AsObject();
        node["contributor"] = false;
        File.WriteAllText(unitFile, node.ToJsonString());
        var plainFile = Path.Combine(Units(folder), "u-b-plain.json");
        var plain = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(plainFile))!.AsObject();
        plain["contributor"] = true;
        File.WriteAllText(plainFile, plain.ToJsonString());

        var status = Assign(folder, repository, "-Status");
        Assert.True(status.ExitCode == 0, status.Printed + status.Error);
        Assert.Contains(Lines(status), line => line.StartsWith("u-a-cord: ready, for a builder", StringComparison.Ordinal));
        Assert.Contains("u-b-plain: ready", Lines(status));

        Assert.Equal("u-b-plain", OneLine(Next(folder, repository, "agent-one")).GetProperty("unit").GetString());
        Assert.Equal("u-c-old", OneLine(Next(folder, repository, "agent-two")).GetProperty("unit").GetString());
        var alone = Next(folder, repository, "agent-three");
        Assert.True(alone.ExitCode == 3, alone.Printed + alone.Error);
        Assert.Contains("u-a-cord is for a builder of the coordinator's, never a contributor (DM-10.5)", OneLine(alone).GetProperty("why").GetString(), StringComparison.Ordinal);
        Assert.Equal("ready", Entries(folder)["u-a-cord"].Entry.GetProperty("State").GetString());
    }
}

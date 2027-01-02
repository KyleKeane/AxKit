using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.Core.Contracts;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/decisions.ps1</c>, run by Windows PowerShell on a small register of the test's own: what the search prints
/// and in which order, a replaced row followed to the one that stands, a decision added only when the near rows are
/// answered for and never from a linked worktree, and each fault of the check planted once and named with its row, a
/// committed row that changed among them. The repository's own register is run through the check, its closed list of
/// tags is held to the tables of the contracts, and words of one meaning find the same of its rows.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed partial class DecisionsScriptTests
{
    private const string None = "No decision on this.";
    private const string NotAll = "No row holds all these words.";
    private const string Open = "Not decided, ask or choose:";
    private const string Near = "Near:";
    private const string OldHead = "Old text, not a decision:";
    private static readonly string[] NoAnswer =
    [
        "No approved decision holds these words. Before a question to the maintainer, search as spec/when-no-answer.md says:",
        @"the old program stands whole at the tag before-clean-point, .\tools\decisions.ps1 -Old <words>.",
    ];

    private const string NothingWritten = "refused, nothing was written.";
    private const string InWorktree = "Write it in your report under Decisions.";

    private static readonly string First = Row(1, "lamp-red", "Is the lamp red?", "Yes, red.", date: "2026-01-01", state: "replaced", replacedBy: "D-2");
    private static readonly string Second = Row(2, "lamp-green", "Which colour now?", "Green.", date: "2026-02-01", state: "replaced", replacedBy: "D-3");
    private static readonly string Third = Row(3, "lamp-blue", "And the colour at last?", "Blue.", date: "2026-03-01", held: "yes", where: "docs/lamps.md, Blue", related: "\"D-4\"");
    private static readonly string Fourth = Row(4, "chair-legs", "How many legs?", "Four, of \\\"oak\\\".", date: "2026-04-01", weight: "high", area: "chairs", tags: "\"app:list\", \"piece:row\"");
    private static readonly string Fifth = Row(5, "chair-colour", "What colour is a chair?", "Brown, as built.", date: "2026-05-01", state: "candidate", whose: "program", basis: "implied", area: "chairs", tags: "\"piece:row\"");

    /// <summary>A row in the register's form, each member with a value the check accepts unless another is given.</summary>
    private static string Row(
        int id,
        string topic,
        string question,
        string answer,
        string date = "2026-01-01",
        string state = "approved",
        string whose = "maintainer",
        string basis = "said",
        string home = "rule",
        string held = "no",
        string where = "",
        string weight = "normal",
        string related = "",
        string replacedBy = "",
        string area = "lamps",
        string tags = "\"app:list\"",
        string beside = "",
        string link = "",
        string asked = "") =>
        $$"""    {"id": "D-{{id}}", "topic": "{{topic}}", "area": "{{area}}", "tags": [{{tags}}], "question": "{{question}}", "answer": "{{answer}}", "link": [{{link}}], "why": "So it was wished.", "state": "{{state}}", "whose": "{{whose}}", "basis": "{{basis}}", "date": "{{date}}", "home": "{{home}}", "held": "{{held}}", "where": "{{where}}", "weight": "{{weight}}", "related": [{{related}}], "replacedBy": "{{replacedBy}}"{{(beside.Length == 0 ? "" : $", \"beside\": [{beside}]")}}{{(asked.Length == 0 ? "" : $", \"asked\": \"{asked}\"")}}}""";

    private static string Register(int next, params string[] rows) =>
        $"{{\r\n  \"about\": \"A register.\",\r\n  \"next\": {next},\r\n  \"tags\": [\r\n"
        + "    {\"tag\": \"app:list\", \"words\": \"the lists\"},\r\n    {\"tag\": \"app:all\", \"words\": \"every app\"},\r\n    {\"tag\": \"piece:row\", \"words\": \"a row\"}\r\n"
        + $"  ],\r\n  \"decisions\": [\r\n{string.Join(",\r\n", rows)}\r\n  ]\r\n}}\r\n";

    private static TempFolder Repository(string register)
    {
        var repository = new TempFolder("decisions-script");
        repository.File("spec/decisions.json", register);
        repository.File("docs/lamps.md", "## Blue\n\nBlue.\n");
        return repository;
    }

    /// <summary>The usual register with a contract table, a JSON table and a page beside it, as the repository has them.</summary>
    private static TempFolder WithPlaces()
    {
        var repository = Usual();
        repository.File(LampTable, Lamps);
        repository.File("docs/axKit/rules.json", """{ "about": "x", "rules": [{ "id": "one-lamp", "value": "One lamp a room", "layers": [] }] }""");
        repository.File("docs/axKit/pages/lamps.md", "# Lamps\n\n## Rooms, halls\n\nA hall has three.\nAnd more.\n");
        return repository;
    }

    private const string LampTable = "src/AxKit.Core/Contracts/LampTable.cs";

    private const string Lamps = """
        public static class LampTable
        {
            public static IReadOnlyList<LampRow> Rows { get; } =
            [
                new(LampId.HallLight, Colour.Violet,
                    Bright.Most),
                // A note of the next row.
                new(LampId.Door, Colour.Grey),
            ];
        }
        """;

    private static TempFolder Usual() => Repository(Register(6, First, Second, Third, Fourth, Fifth));

    private static ProcessResult Start(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{program} did not end");
        return result;
    }

    /// <summary>The script on that folder's register; what it printed, and it ended with this exit code.</summary>
    private static string Run(TempFolder repository, int exitCode, params string[] arguments) =>
        RunAt(Path.Combine(repository.Path, "spec", "decisions.json"), exitCode, arguments);

    private static string RunAt(string register, int exitCode, params string[] arguments)
    {
        var script = Path.Combine(SourceTexts.RepositoryRoot(), "tools", "decisions.ps1");
        var result = Start(SystemPrograms.PowerShell, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, "-File", register, .. arguments]);
        Assert.True(result.ExitCode == exitCode, $"exit code {result.ExitCode}, not {exitCode}: {result.Printed}{result.Error}");
        return result.Printed;
    }

    private static string OwnRegister { get; } = Path.Combine(SourceTexts.RepositoryRoot(), "spec", "decisions.json");

    private static string Text(TempFolder repository) => File.ReadAllText(Path.Combine(repository.Path, "spec", "decisions.json"));

    private static string[] Lines(string printed) => printed.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static void Git(TempFolder repository, params string[] arguments) =>
        Assert.Equal(0, Start("git", ["-C", repository.Path, "-c", "user.name=test", "-c", "user.email=test", .. arguments]).ExitCode);

    private static void Commit(TempFolder repository)
    {
        Git(repository, "init", "--quiet");
        Git(repository, "add", "--all");
        Git(repository, "commit", "--quiet", "-m", "one");
    }

    /// <summary>The check of a register of these rows, which is to refuse with this sentence.</summary>
    private static void Refused(string register, string sentence)
    {
        using var repository = Repository(register);
        Assert.Contains(sentence, Run(repository, 1, "-Check"), StringComparison.Ordinal);
    }

    /// <summary>A decision of the maintainer's given by options, with these added.</summary>
    private static string[] Adding(string topic, string question, string answer, params string[] more) =>
    [
        "-Add", "-Topic", topic, "-Area", "lamps", "-Question", question, "-Answer", answer, "-Why", "So it was wished.",
        "-Whose", "maintainer", "-Basis", "said", "-Date", "2026-06-01", "-Home", "rule", "-Tag", "app:list", .. more,
    ];

    [Fact]
    public void A_hit_on_a_replaced_row_leads_to_the_one_that_stands_which_is_printed_once_in_three_lines()
    {
        using var repository = Usual();

        // All three lamps hold the word, and two of them are replaced.
        Assert.Equal(
            ["D-3. Blue.", "The maintainer, 2026-03-01, replaces D-2 of 2026-02-01, replaces D-1 of 2026-01-01. Why: So it was wished.", "Held: docs/lamps.md, Blue"],
            Lines(Run(repository, 0, "LAMP")));
        // And the word of the oldest alone leads there as well, but for who asks for the replaced ones.
        Assert.StartsWith("D-3. Blue.", Run(repository, 0, "red"), StringComparison.Ordinal);
        Assert.StartsWith("D-1. Yes, red.", Run(repository, 0, "red", "-State", "replaced"), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_word_by_its_stem_the_approved_first_the_newest_first_then_the_candidates_then_the_near_rows()
    {
        using var repository = Usual();

        // "wished" is in every row's why, so every row that stands is there, and none is near beside them.
        var all = Lines(Run(repository, 0, "wishes"));
        Assert.Equal(["D-4. Four, of \"oak\".", "D-3. Blue.", Open, "D-5. Brown, as built."], all.Where(line => line.StartsWith("D-", StringComparison.Ordinal) || line == Open));
        Assert.Contains("Held nowhere yet. Home: rule.", all);
        Assert.Contains("The program (implied), 2026-05-01. Why: So it was wished.", all);
        Assert.DoesNotContain(Near, all);

        // Words in quotes are words all the same. What holds a part of them alone is near, a line each.
        Assert.StartsWith("D-4.", Run(repository, 0, "chairs leg"), StringComparison.Ordinal);
        Assert.Equal([NotAll, Near, "D-4. How many legs? Four, of \"oak\".", .. NoAnswer], Lines(Run(repository, 0, "legs", "zebra")));
        Assert.Equal([None, .. NoAnswer], Lines(Run(repository, 0, "zebra")));
    }

    [Fact]
    public void An_area_a_state_and_tags_narrow_the_rows_with_words_or_alone()
    {
        using var repository = Usual();

        static IEnumerable<string> Ids(string printed) => Lines(printed).Where(line => line.StartsWith("D-", StringComparison.Ordinal)).Select(line => line.Split('.')[0]);

        Assert.Equal(["D-4", "D-5"], Ids(Run(repository, 0, "-Area", "chairs")));
        Assert.Equal(["D-5"], Ids(Run(repository, 0, "-State", "candidate")));
        Assert.Equal(["D-4", "D-5"], Ids(Run(repository, 0, "-Tag", "piece:row")));
        Assert.Equal(["D-4"], Ids(Run(repository, 0, "-Tag", "piece:row,app:list")));
        Assert.Equal(["D-5"], Ids(Run(repository, 0, "colour", "-Tag", "piece:row")));
        Assert.Contains("there is no tag app:shelf", Run(repository, 2, "-Tag", "app:shelf"), StringComparison.Ordinal);
        Assert.Equal(["app:list, 2: the lists", "app:all, 0: every app", "piece:row, 2: a row"], Lines(Run(repository, 0, "-Tags")).Skip(1));
    }

    [Fact]
    public void A_row_whole_the_unheld_and_the_counts_are_printed_as_asked()
    {
        using var repository = Usual();

        var whole = Run(repository, 0, "-Id", "D-3");
        Assert.Contains("Question: And the colour at last?", whole, StringComparison.Ordinal);
        Assert.Contains("Related: D-4, chair-legs", whole, StringComparison.Ordinal);
        Assert.Contains("What stands is D-3: Blue.", Run(repository, 0, "-Id", "D-1"), StringComparison.Ordinal);
        Assert.Contains("no row has the id D-9", Run(repository, 1, "-Id", "D-9"), StringComparison.Ordinal);

        // The candidate no place holds is not listed: nothing is owed to it.
        Assert.Equal(["rule, 1:", "D-4, high. Four, of \"oak\"."], Lines(Run(repository, 0, "-Unheld", "-Weight", "high")).Skip(1));
        Assert.DoesNotContain("D-4", Run(repository, 0, "-Unheld", "-Weight", "low"), StringComparison.Ordinal);

        var counts = Run(repository, 0, "-Count");
        Assert.Contains("5 decisions: 2 approved, 1 candidates, 2 replaced.", counts, StringComparison.Ordinal);
        Assert.Contains("rule: approved 2, candidate 1, replaced 2.", counts, StringComparison.Ordinal);
    }

    [Fact]
    public void A_search_without_an_approved_hit_says_where_to_search_next_and_no_other_does()
    {
        using var repository = Usual();

        Assert.Equal(NoAnswer, Lines(Run(repository, 0, "brown"))[^2..]);
        Assert.DoesNotContain(NoAnswer[0], Run(repository, 0, "brown", "-State", "candidate"), StringComparison.Ordinal);
        Assert.DoesNotContain(NoAnswer[0], Run(repository, 0, "lamp"), StringComparison.Ordinal);
        Assert.DoesNotContain(NoAnswer[0], Run(repository, 0, "-Area", "cellars"), StringComparison.Ordinal);
    }

    [Fact]
    public void Old_reads_the_tag_of_the_old_program_once_git_has_it()
    {
        using var repository = Usual();
        repository.File("docs/axOld/page.md", "The old lamp of axOld.");
        Commit(repository);

        Assert.Contains("git has no commit", Run(repository, 1, "-Old", "lamp"), StringComparison.Ordinal);
        Git(repository, "tag", "before-clean-point");
        repository.File("docs/axOld/page.md", "The late lamp of axOld.");
        Git(repository, "commit", "--quiet", "--all", "-m", "two");
        Assert.Equal([OldHead, "docs/axOld/page.md, line 1: The old lamp of axOld."], Lines(Run(repository, 0, "-Old", "lamp")));
    }

    [Fact]
    public void A_row_called_held_names_a_file_that_is_there_or_waits_by_name()
    {
        static string Held(string place) => Register(6, First, Second, Third, Fourth.Replace("\"held\": \"no\", \"where\": \"\"", $"\"held\": \"part\", \"where\": \"{place}\"", StringComparison.Ordinal), Fifth);

        foreach (var (place, lack) in new[]
        {
            ("the page of chairs", "names no file"),
            ("docs/gone.md, chairs", "names docs/gone.md, which is not there"),
            ("docs/lamps.md, line 4", "leans on a line number, which moves"),
            ("docs/lamps.md", "names a file alone, with no heading and no id that it has"),
            ("docs/lamps.md, Green", "names a file alone, with no heading and no id that it has"),
            ("docs/../docs/lamps.md, Blue", "names docs/../docs/lamps.md, a path that leads out of the repository"),
            ("/docs/lamps.md, Blue", "names /docs/lamps.md, a path that leads out of the repository"),
            ("SPEC", "names docs/axKit/SPEC.md, which is not there"),
        })
        {
            using var repository = Usual();
            var before = Text(repository);
            Assert.Contains($"the place '{place}' {lack}", Run(repository, 1, "-Held", "D-4", "-Where", place), StringComparison.Ordinal);
            Assert.Equal(before, Text(repository));

            repository.File("spec/decisions.json", Held(place));
            Assert.Contains($"D-4 is called held and has no link, and its place ('{place}') {lack}", Run(repository, 1, "-Check"), StringComparison.Ordinal);
            repository.File("tools/Core/waiting.json", """{ "rows": [{ "law": "decision-held", "ids": ["decision D-4"] }] }""");
            Run(repository, 0, "-Check");
            repository.File("tools/Core/waiting.json", """{ "rows": [] }""");
            repository.File("tools/Core/gaps.json", """{ "gaps": [{ "kind": "place", "ids": ["D-4"] }] }""");
            Run(repository, 0, "-Check");
            repository.File("spec/decisions.json", Held("docs/lamps.md, Blue"));
            Assert.Contains("D-4 waits in tools/Core/gaps.json under the kind place, and its place lacks nothing now", Run(repository, 1, "-Check"), StringComparison.Ordinal);
        }

        // A row not checked, and one with a link, are held to the same; a row a rule names needs no words.
        using var others = WithPlaces();
        others.File("spec/decisions.json", Held("").Replace("\"part\"", "\"not checked\"", StringComparison.Ordinal));
        Assert.Contains("D-4 is called not checked and has no link, and its place ('') names no file", Run(others, 1, "-Check"), StringComparison.Ordinal);
        others.File("docs/axKit/rules.json", """{ "rules": [{ "id": "one-lamp", "decisions": ["D-4"] }] }""");
        Run(others, 0, "-Check");
        others.File("spec/decisions.json", Held("the chairs").Replace("\"answer\": \"Four, of \\\"oak\\\".\", \"link\": []", "\"answer\": \"\", \"link\": [\"LampTable:Door\"]", StringComparison.Ordinal));
        Assert.Contains("D-4 is called held, and its place ('the chairs') names no file", Run(others, 1, "-Check"), StringComparison.Ordinal);

        using var meant = WithPlaces();
        meant.File("spec/decisions.json", Held("LampTable, Door"));
        var loose = Lines(Run(meant, 0, "-LoosePlaces"));
        Assert.Contains("D-4, part: no link, and its words name a file that is there; could link: LampTable:Door. Where: LampTable, Door", loose);
        Assert.Equal("2 decisions are called held and have no link.", loose[^1]);
    }

    [Fact]
    public void An_approved_decision_changes_on_the_maintainers_recorded_yes_alone()
    {
        using var repository = Usual();
        Commit(repository);
        var before = Text(repository);

        var asked = Lines(Run(repository, 2, Adding("lamp-white", "And now?", "White.", "-Replaces", "D-3")));
        Assert.Contains("Ask the maintainer first, in a question that shows the old words and the new ones:", asked);
        Assert.Contains("D-3 says now: Blue.", asked);
        Assert.Contains("lamp-white would say: White.", asked);
        Assert.Contains("replaces no approved row", Run(repository, 1, Adding("tea", "Tea?", "No.", "-AskedOn", "2026-06-02")), StringComparison.Ordinal);
        Assert.Equal(before, Text(repository));

        // A yes comes after the words it changes, and not after today.
        var tomorrow = DateTime.Now.AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains("D-6 has '2026-02-28' under asked, before the day of D-3, 2026-03-01", Run(repository, 1, Adding("lamp-white", "And now?", "White.", "-Replaces", "D-3", "-AskedOn", "2026-02-28")), StringComparison.Ordinal);
        Assert.Contains("a day that is still to come", Run(repository, 1, Adding("lamp-white", "And now?", "White.", "-Replaces", "D-3", "-AskedOn", tomorrow)), StringComparison.Ordinal);
        Assert.Equal(before, Text(repository));

        // Written by hand without the day, and with one that is none.
        var older = Third.Replace("\"approved\"", "\"replaced\"", StringComparison.Ordinal).Replace("\"replacedBy\": \"\"", "\"replacedBy\": \"D-6\"", StringComparison.Ordinal);
        repository.File("spec/decisions.json", Register(7, First, Second, older, Fourth, Fifth, Row(6, "lamp-white", "And now?", "White.")));
        Assert.Contains("and D-6 took its place without the maintainer's recorded yes", Run(repository, 1, "-Check"), StringComparison.Ordinal);
        repository.File("spec/decisions.json", Register(7, First, Second, older, Fourth, Fifth, Row(6, "lamp-white", "And now?", "White.", asked: "June")));
        Assert.Contains("D-6 has 'June' under asked", Run(repository, 1, "-Check"), StringComparison.Ordinal);

        // A row that was there before, with the yes of another change, is no yes to this one.
        var white = Row(6, "lamp-white", "And now?", "White.", asked: "2026-06-02");
        repository.File("spec/decisions.json", Register(7, First, Second, older, Fourth, Fifth, white));
        Run(repository, 0, "-Check");
        Git(repository, "commit", "--quiet", "--all", "-m", "two");
        var chair = Fourth.Replace("\"approved\"", "\"replaced\"", StringComparison.Ordinal).Replace("\"replacedBy\": \"\"", "\"replacedBy\": \"D-6\"", StringComparison.Ordinal);
        repository.File("spec/decisions.json", Register(7, First, Second, older, chair, Fifth, white));
        Assert.Contains("D-6 took its place without the maintainer's recorded yes, since it was there before", Run(repository, 1, "-Check"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_contract_row_changes_only_with_the_decision_that_leads_to_it()
    {
        using var repository = WithPlaces();
        Run(repository, 0, "-Link", "D-3", "-To", "LampTable:Door");
        Assert.Contains("Not compared: git gives no commit here", Run(repository, 0, "-Check"), StringComparison.Ordinal);
        Commit(repository);

        // A row no decision leads to is not this check's.
        repository.File(LampTable, Lamps.Replace("Violet", "Amber", StringComparison.Ordinal));
        Assert.Contains("Compared with HEAD alone", Run(repository, 0, "-Check"), StringComparison.Ordinal);

        repository.File(LampTable, Lamps.Replace("Grey", "White", StringComparison.Ordinal));
        var changed = Run(repository, 1, "-Check");
        Assert.Contains("LampTable:Door says something else than at ", changed, StringComparison.Ordinal);
        Assert.Contains("and D-3, which it holds, did not change", changed, StringComparison.Ordinal);

        // A link of the decision to another place changes nothing of this one.
        var linked = Text(repository);
        repository.File("spec/decisions.json", linked.Replace("[\"LampTable:Door\"]", "[\"LampTable:Door\", \"LampTable:HallLight\"]", StringComparison.Ordinal));
        Assert.Contains("and D-3, which it holds, did not change", Run(repository, 1, "-Check"), StringComparison.Ordinal);
        repository.File("spec/decisions.json", linked);

        string[] white = ["-Add", "-Topic", "door-white", "-Area", "lamps", "-Question", "And the door?", "-Why", "W.", "-Whose", "maintainer", "-Basis", "said", "-Date", "2026-06-01", "-Home", "rule", "-Tag", "app:list"];
        Run(repository, 0, [.. white, "-Link", "LampTable:Door", "-Replaces", "D-3", "-AskedOn", "2026-06-02"]);
        Run(repository, 0, "-Check");
    }

    [Fact]
    public void The_rows_no_decision_names_are_printed_by_their_table()
    {
        using var repository = WithPlaces();
        Run(repository, 0, "-Link", "D-3", "-To", "LampTable:Door");

        Assert.Equal("LampTable, 2 rows, 1 left; no decision approved the table whole: HallLight", Lines(Run(repository, 0, "-LooseRows"))[0]);
        Assert.Contains("1 rows of 1 contract tables are named by no approved decision (-LooseRows).", Run(repository, 0, "-Check"), StringComparison.Ordinal);

        const string Contract = """{ "rules": [], "contracts": [{ "id": "lamps", "decisions": ["D-4"], "files": ["LampTable"]SINCE }] }""";
        repository.File("docs/axKit/rules.json", Contract.Replace("SINCE", string.Empty, StringComparison.Ordinal));
        Assert.StartsWith("LampTable, 2 rows, 1 left; the table was approved whole by D-4: HallLight", Run(repository, 0, "-LooseRows"), StringComparison.Ordinal);
        repository.File("docs/axKit/rules.json", Contract.Replace("SINCE", ", \"since\": [\"LampTable\"]", StringComparison.Ordinal));
        Assert.Contains("no decision approved the table whole", Run(repository, 0, "-LooseRows"), StringComparison.Ordinal);
    }

    [Fact]
    public void Old_searches_the_two_commits_and_says_first_that_it_is_no_decision()
    {
        using var repository = Usual();
        repository.File("docs/axOld/page.md", "The old lamp of axOld.\nAnother line.");
        repository.File("docs/axChatCloud/page.md", "The early lamp of the chat.");
        repository.File("tests/lamp.txt", "The lamp of a test.");
        Commit(repository);
        Git(repository, "tag", "one");
        repository.File("docs/axChatCloud/page.md", string.Concat(Enumerable.Repeat("The late lamp of the chat.\n", 40)));
        Git(repository, "commit", "--quiet", "--all", "-m", "two");
        Git(repository, "tag", "two");

        string[] commits = ["-OldCommit", "one", "-OldChatCommit", "two"];
        var lines = Lines(Run(repository, 0, ["-Old", "LAMP", "the", .. commits]));
        Assert.Equal(OldHead, lines[0]);
        Assert.Equal("docs/axOld/page.md, line 1: The old lamp of axOld.", lines[1]);
        Assert.Equal(29, lines.Count(line => line.StartsWith("docs/axChatCloud/page.md, line ", StringComparison.Ordinal)));
        Assert.Equal("11 more lines hold them: give more words.", lines[^1]);
        Assert.DoesNotContain(lines, line => line.Contains("early", StringComparison.Ordinal) || line.Contains("test", StringComparison.Ordinal));

        Assert.Equal([OldHead, "Nothing holds these words."], Lines(Run(repository, 0, ["-Old", "zebra", .. commits])));
        Assert.Contains("git has no commit none", Run(repository, 1, "-Old", "lamp", "-OldCommit", "none"), StringComparison.Ordinal);
    }

    [Fact]
    public void Add_takes_the_id_from_next_marks_the_older_row_and_keeps_every_other_byte()
    {
        using var repository = Usual();

        var printed = Run(repository, 0, Adding("lamp-white", "And now?", "White, \"warm\" \\ soft.", "-Replaces", "D-3", "-AskedOn", "2026-06-02"));

        Assert.Contains("added D-6, approved, replaces D-3: White, \"warm\" \\ soft.", printed, StringComparison.Ordinal);
        var older = Row(3, "lamp-blue", "And the colour at last?", "Blue.", date: "2026-03-01", state: "replaced", held: "yes", where: "docs/lamps.md, Blue", related: "\"D-4\"", replacedBy: "D-6");
        var newer = Row(6, "lamp-white", "And now?", "White, \\\"warm\\\" \\\\ soft.", date: "2026-06-01", related: "\"D-3\"", asked: "2026-06-02");
        Assert.Equal(Register(7, First, Second, older, Fourth, Fifth, newer), Text(repository));
        Assert.StartsWith("D-6.", Run(repository, 0, "red"), StringComparison.Ordinal);
        Run(repository, 0, "-Check");
    }

    [Fact]
    public void Add_writes_nothing_beside_a_near_row_until_the_call_says_what_it_is()
    {
        using var repository = Usual();
        var before = Text(repository);

        // It is near the red lamp, which was replaced, so that what stands for it has to be answered for.
        var near = Run(repository, 2, Adding("lamp-red-at-night", "Is the lamp red at night?", "Yes."));
        Assert.Contains("D-3. Blue.", near, StringComparison.Ordinal);
        Assert.Contains("nothing was written. Say for each row above what it is", near, StringComparison.Ordinal);
        Assert.Equal(before, Text(repository));
        Assert.Contains("go together", Run(repository, 2, Adding("lamp-red-at-night", "Is the lamp red at night?", "Yes.", "-Beside", "D-3")), StringComparison.Ordinal);

        Run(repository, 0, Adding("lamp-red-at-night", "Is the lamp red at night?", "Yes.", "-Beside", "D-3", "-BesideWhy", "By day it is blue."));
        var newer = Row(6, "lamp-red-at-night", "Is the lamp red at night?", "Yes.", date: "2026-06-01", related: "\"D-3\"", beside: "{\"id\": \"D-3\", \"why\": \"By day it is blue.\"}");
        Assert.Equal(Register(7, First, Second, Third, Fourth, Fifth, newer), Text(repository));
        Assert.Contains("Stands beside: D-3, lamp-blue. Both hold: By day it is blue.", Run(repository, 0, "-Id", "D-6"), StringComparison.Ordinal);
        Run(repository, 0, "-Check");

        // What is said already is not added again, nor a second approved row of one topic.
        Assert.Contains("nothing is added", Run(repository, 1, Adding("other", "Is the lamp red at night?", "Yes.")), StringComparison.Ordinal);
        Assert.Contains("D-7 has the topic 'chair-legs' of D-4, and both are approved", Run(repository, 1, Adding("chair-legs", "Is it three?", "No.", "-Beside", "D-4", "-BesideWhy", "So.")), StringComparison.Ordinal);
    }

    [Fact]
    public void Add_reads_long_texts_from_a_file_and_works_the_state_out()
    {
        using var repository = Usual();
        var entries = repository.File("entries.json", """
            [
              { "topic": "ab", "area": "x", "question": "Ab?", "answer": "Cd.", "why": "A reason.", "whose": "assistant", "basis": "told", "home": "piece:List", "tags": ["piece:row", "app:list"], "related": ["D-4"] },
              { "topic": "ef", "area": "x", "question": "Ef?", "answer": "Gh.", "why": "B reason.", "whose": "maintainer", "basis": "said", "date": "2026-07-01", "home": "plan", "tags": ["app:all"], "where": "docs/lamps.md, Blue" }
            ]
            """);

        var printed = Run(repository, 0, "-Add", "-EntryFile", entries);

        Assert.Contains("added D-6, candidate: Cd.", printed, StringComparison.Ordinal);
        Assert.Contains("added D-7, approved: Gh.", printed, StringComparison.Ordinal);
        var text = Text(repository);
        Assert.Contains("\"next\": 8,", text, StringComparison.Ordinal);
        Assert.Contains("\"tags\": [\"piece:row\", \"app:list\"], \"question\": \"Ab?\"", text, StringComparison.Ordinal);
        Assert.Contains("\"held\": \"no\", \"where\": \"\", \"weight\": \"normal\", \"related\": [\"D-4\"], ", text, StringComparison.Ordinal);
        Assert.Contains("\"held\": \"yes\", \"where\": \"docs/lamps.md, Blue\", \"weight\": \"normal\", \"related\": [], ", text, StringComparison.Ordinal);
        Run(repository, 0, "-Check");
    }

    [Fact]
    public void Add_refuses_what_the_check_refuses_and_writes_nothing()
    {
        using var repository = Usual();
        var before = Text(repository);

        string Add(int exitCode, string answer, string whose, params string[] more) => Run(
            repository, exitCode, ["-Add", "-Topic", "tea", "-Area", "lamps", "-Question", "Tea?", "-Answer", answer, "-Why", "W.", "-Whose", whose, "-Basis", "said", "-Home", "rule", .. more]);

        var tooLong = Add(1, new string('a', 201), "maintainer", "-Date", "2026-06-01", "-Tag", "app:list");
        Assert.Contains("D-6 has an answer of 201 characters: at most 200", tooLong, StringComparison.Ordinal);
        Assert.Contains(NothingWritten, tooLong, StringComparison.Ordinal);
        Assert.Contains("'somebody' under whose", Add(1, "A.", "somebody", "-Tag", "app:list"), StringComparison.Ordinal);
        Assert.Contains("says no tags, date", Add(1, "A.", "maintainer"), StringComparison.Ordinal);
        Assert.Contains("D-6 has the tag 'app:shelf'", Add(1, "A.", "assistant", "-Tag", "app:shelf"), StringComparison.Ordinal);
        Assert.Contains("D-1 was replaced already; D-3 stands", Add(1, "A.", "assistant", "-Tag", "app:list", "-Replaces", "D-1"), StringComparison.Ordinal);
        Assert.Contains("a candidate replaces no approved row", Add(1, "A.", "assistant", "-Tag", "app:list", "-Replaces", "D-4"), StringComparison.Ordinal);
        // A text without its quotes leaves words over.
        Assert.Contains("these words belong to no option: it is", Add(2, "Yes", "maintainer", "it", "is"), StringComparison.Ordinal);

        Assert.Equal(before, Text(repository));
    }

    [Fact]
    public void Held_and_Retag_write_into_the_one_row_and_refuse_what_does_not_hold()
    {
        using var repository = Usual();

        Run(repository, 0, "-Held", "D-4", "-Where", "docs/lamps.md, Blue, chairs");
        Run(repository, 0, "-Retag", "D-5", "-Tag", "app:list,piece:row");

        var held = Row(4, "chair-legs", "How many legs?", "Four, of \\\"oak\\\".", date: "2026-04-01", held: "yes", where: "docs/lamps.md, Blue, chairs", weight: "high", area: "chairs", tags: "\"app:list\", \"piece:row\"");
        var after = Register(6, First, Second, Third, held, Fifth.Replace("[\"piece:row\"]", "[\"app:list\", \"piece:row\"]", StringComparison.Ordinal));
        Assert.Equal(after, Text(repository));
        Assert.Contains("D-1 was replaced; D-3 stands.", Run(repository, 1, "-Held", "D-1", "-Where", "a page"), StringComparison.Ordinal);
        Assert.Contains("say the place", Run(repository, 2, "-Held", "D-4"), StringComparison.Ordinal);
        Assert.Contains("D-4 has app:all and another app", Run(repository, 1, "-Retag", "D-4", "-Tag", "app:all,app:list"), StringComparison.Ordinal);
        Assert.Equal(after, Text(repository));
    }

    [Fact]
    public void A_linked_row_has_no_answer_and_the_search_says_the_places_words_as_they_stand()
    {
        using var repository = WithPlaces();

        Run(repository, 0, "-Link", "D-3", "-To", "LampTable:HallLight, pages/lamps.md#Rooms, halls");

        var linked = Row(3, "lamp-blue", "And the colour at last?", string.Empty, date: "2026-03-01", held: "yes", where: "docs/lamps.md, Blue", related: "\"D-4\"", link: "\"LampTable:HallLight\", \"pages/lamps.md#Rooms, halls\"");
        Assert.Equal(Register(6, First, Second, linked, Fourth, Fifth), Text(repository));
        string[] printed = ["D-3. And the colour at last?", "In LampTable, HallLight: new(LampId.HallLight, Colour.Violet, Bright.Most)", "In pages/lamps.md, Rooms, halls: A hall has three."];
        // It is found by a word that the table alone has, one inside a name too, and by what stood in its answer no more.
        Assert.Equal(printed, Lines(Run(repository, 0, "violet")).Take(3));
        Assert.Equal(printed, Lines(Run(repository, 0, "light")).Take(3));
        Assert.Equal([None, .. NoAnswer], Lines(Run(repository, 0, "blue", "-Area", "chairs")));
        Assert.Contains(printed[1], Run(repository, 0, "-Id", "D-3"), StringComparison.Ordinal);
        Run(repository, 0, "-Check");

        // The table changes and the search says the new words; the row goes, and the check names it.
        repository.File(LampTable, Lamps.Replace("Violet", "Amber", StringComparison.Ordinal));
        Assert.Contains("new(LampId.HallLight, Colour.Amber, Bright.Most)", Run(repository, 0, "lamp"), StringComparison.Ordinal);
        Assert.Contains("change it there", Run(repository, 1, "-Unlink", "D-3", "-Answer", "Amber."), StringComparison.Ordinal);
        repository.File(LampTable, Lamps.Replace("HallLight", "Hall", StringComparison.Ordinal));
        Assert.Contains("D-3 has the link 'LampTable:HallLight', and no such row or heading is there", Run(repository, 1, "-Check"), StringComparison.Ordinal);
    }

    [Fact]
    public void Links_are_set_for_many_rows_or_for_none_and_by_Add_in_place_of_an_answer()
    {
        using var repository = WithPlaces();
        var before = Text(repository);

        string Links(int exitCode, string lines) => Run(repository, exitCode, "-LinksFile", repository.File("links.jsonl", lines));

        const string Good = "{\"id\": \"D-4\", \"link\": [\"rules.json:one-lamp\"]}\n";
        Assert.Contains("D-3 has the link 'LampTable:Cellar'", Links(1, Good + "{\"id\": \"D-3\", \"link\": [\"LampTable:Cellar\"]}"), StringComparison.Ordinal);
        Assert.Contains("D-1 was replaced", Links(1, Good + "{\"id\": \"D-1\", \"link\": [\"LampTable:Door\"]}"), StringComparison.Ordinal);
        Assert.Equal(before, Text(repository));

        Assert.Contains("D-4: In rules.json, one-lamp: value: One lamp a room", Links(0, Good + "{\"id\": \"D-3\", \"link\": [\"LampTable:Door\"]}\n"), StringComparison.Ordinal);
        Assert.Equal(2, Regex.Count(Text(repository), "\"answer\": \"\", \"link\": \\[\""));

        string[] tea = ["-Add", "-Topic", "tea", "-Area", "x", "-Question", "Tea?", "-Why", "W.", "-Whose", "maintainer", "-Basis", "said", "-Date", "2026-06-01", "-Home", "rule", "-Tag", "app:list"];
        Assert.Contains("says no answer", Run(repository, 1, tea), StringComparison.Ordinal);
        Assert.Contains("D-6 has an answer beside its link", Run(repository, 1, [.. tea, "-Answer", "No.", "-Link", "rules.json:one-lamp"]), StringComparison.Ordinal);
        // The place's words make it near to the row that has the same place.
        Assert.Contains("D-4. How many legs?", Run(repository, 2, [.. tea, "-Link", "rules.json:one-lamp"]), StringComparison.Ordinal);
        Run(repository, 0, [.. tea, "-Link", "rules.json:one-lamp", "-Beside", "D-4", "-BesideWhy", "So."]);
        Assert.Contains("\"question\": \"Tea?\", \"answer\": \"\", \"link\": [\"rules.json:one-lamp\"]", Text(repository), StringComparison.Ordinal);
        Run(repository, 0, "-Check");
    }

    [Fact]
    public void A_link_may_lead_to_a_table_or_a_page_of_spec()
    {
        using var repository = WithPlaces();
        repository.File("spec/measured.json", "{ \"results\": [{ \"id\": \"glow\", \"what\": \"It glows an hour\" }] }");
        repository.File("spec/every-room.md", "# Every room\n\n## 1. Light, and dark\n\n1.1 A lamp each.\n");

        Assert.Contains("no such row or heading is there", Run(repository, 1, "-Link", "D-3", "-To", "spec/every-room.md#2. Doors"), StringComparison.Ordinal);
        Assert.Contains("no such row or heading is there", Run(repository, 1, "-Link", "D-3", "-To", "every-room.md#1. Light, and dark"), StringComparison.Ordinal);
        var linked = Run(repository, 0, "-Link", "D-3", "-To", "spec/every-room.md#1. Light, and dark, spec/measured.json:glow");

        Assert.Contains("In every-room.md, 1. Light, and dark: 1.1 A lamp each.", linked, StringComparison.Ordinal);
        Assert.Contains("In measured.json, glow: what: It glows an hour", linked, StringComparison.Ordinal);
        Run(repository, 0, "-Check");
    }

    [Fact]
    public void An_answer_goes_only_where_a_link_came_and_comes_back_once_its_place_went()
    {
        using var repository = WithPlaces();
        Commit(repository);

        repository.File("spec/decisions.json", Register(6, First, Second, Third.Replace("\"Blue.\"", "\"\"", StringComparison.Ordinal), Fourth, Fifth));
        var emptied = Run(repository, 1, "-Check");
        Assert.Contains("D-3 says no answer and has no link", emptied, StringComparison.Ordinal);
        Assert.Contains("D-3 has another answer than at ", emptied, StringComparison.Ordinal);

        repository.File("spec/decisions.json", Register(6, First, Second, Third, Fourth, Fifth));
        Run(repository, 0, "-Link", "D-3", "-To", "LampTable:Door");
        Run(repository, 0, "-Check");
        Git(repository, "commit", "--quiet", "--all", "-m", "two");

        // An answer beside a place that is there is refused by hand as by the tool; once the place is gone it is an answer.
        repository.File("spec/decisions.json", Register(6, First, Second, Third, Fourth, Fifth));
        Assert.Contains("D-3 has another answer than at ", Run(repository, 1, "-Check"), StringComparison.Ordinal);
        repository.File(LampTable, Lamps.Replace("Door", "Gate", StringComparison.Ordinal));
        Run(repository, 0, "-Check");
        Git(repository, "checkout", "--quiet", "--", "spec");
        Assert.Contains("D-3: Grey.", Run(repository, 0, "-Unlink", "D-3", "-Answer", "Grey."), StringComparison.Ordinal);
        Run(repository, 0, "-Check");
    }

    [Fact]
    public void Confirm_approves_candidates_in_place_on_the_day_said_all_or_none()
    {
        var sixth = Row(6, "tea", "Tea?", "No.", state: "candidate", whose: "assistant", basis: "told");
        using var repository = Repository(Register(7, First, Second, Third, Fourth, Fifth, sixth));
        Commit(repository);
        var before = Text(repository);

        Assert.Contains("no row has the id D-9", Run(repository, 1, "-Confirm", "D-5,D-9"), StringComparison.Ordinal);
        Assert.Contains("D-1 was replaced; D-3 stands", Run(repository, 1, "-Confirm", "D-5,D-1"), StringComparison.Ordinal);
        Assert.Contains("D-4 is approved already", Run(repository, 1, "-Confirm", "D-5,D-4"), StringComparison.Ordinal);
        Assert.Contains("D-5 has the date 'May'", Run(repository, 1, "-Confirm", "D-5", "-Date", "May"), StringComparison.Ordinal);
        Assert.Equal(before, Text(repository));

        Run(repository, 0, "-Confirm", "D-5,D-6", "-Date", "2026-08-01");
        var fifth = Fifth.Replace("\"candidate\"", "\"approved\"", StringComparison.Ordinal).Replace("\"implied\"", "\"said\"", StringComparison.Ordinal).Replace("2026-05-01", "2026-08-01", StringComparison.Ordinal);
        Assert.Equal(Register(7, First, Second, Third, Fourth, fifth, Row(6, "tea", "Tea?", "No.", whose: "assistant", date: "2026-08-01")), Text(repository));
        Run(repository, 0, "-Check");

        // Confirmed and then replaced before the commit: it keeps the day it was said on.
        Run(repository, 0, Adding("tea-now", "Tea after noon?", "Yes.", "-Replaces", "D-6", "-AskedOn", "2026-08-02", "-Beside", "D-3", "-BesideWhy", "A lamp is no tea."));
        Run(repository, 0, "-Check");
    }

    [Fact]
    public void Begin_puts_the_first_copy_in_place_byte_for_byte_and_never_over_one()
    {
        using var repository = new TempFolder("decisions-begin");
        var target = Path.Combine(repository.Path, "spec", "decisions.json");
        repository.File("docs/lamps.md", "## Blue\n\nBlue.\n");
        var faulty = repository.File("faulty.json", Register(2, Row(1, "t", "Q?", "A.", home: "shelf")));
        var good = repository.File("good.json", Register(6, First, Second, Third, Fourth, Fifth));
        Commit(repository);

        Assert.Contains("D-1 has the home 'shelf'", Run(repository, 1, "-Begin", faulty), StringComparison.Ordinal);
        Assert.Contains("is not there", Run(repository, 1, "-Begin", faulty + "x"), StringComparison.Ordinal);
        Git(repository, "worktree", "add", "--quiet", "linked");
        var linked = Path.Combine(repository.Path, "linked", "spec", "decisions.json");
        Assert.Contains(InWorktree, RunAt(linked, 1, "-Begin", good), StringComparison.Ordinal);
        Assert.False(File.Exists(target) || File.Exists(linked));

        Run(repository, 0, "-Begin", good);
        Assert.Equal(File.ReadAllBytes(good), File.ReadAllBytes(target));

        var other = repository.File("other.json", Register(2, Row(1, "t", "Q?", "A.")));
        Assert.Contains("is there already", Run(repository, 1, "-Begin", other), StringComparison.Ordinal);
        Assert.Equal(File.ReadAllBytes(good), File.ReadAllBytes(target));
    }

    [Fact]
    public void Nothing_is_written_in_a_linked_worktree_and_the_main_checkout_may()
    {
        using var repository = Usual();
        Commit(repository);
        Git(repository, "worktree", "add", "--quiet", "linked");
        var linked = Path.Combine(repository.Path, "linked", "spec", "decisions.json");
        var before = File.ReadAllText(linked);

        Assert.Contains(InWorktree, RunAt(linked, 1, Adding("lamp-white", "And now?", "White.", "-Replaces", "D-3")), StringComparison.Ordinal);
        Assert.Contains(InWorktree, RunAt(linked, 1, "-Held", "D-4", "-Where", "a page"), StringComparison.Ordinal);
        Assert.Contains(InWorktree, RunAt(linked, 1, "-Retag", "D-4", "-Tag", "app:list"), StringComparison.Ordinal);
        Assert.Contains(InWorktree, RunAt(linked, 1, "-Confirm", "D-5"), StringComparison.Ordinal);
        Assert.Contains(InWorktree, RunAt(linked, 1, "-Link", "D-4", "-To", "LampTable:Door"), StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllText(linked));
        // Searching is for everybody.
        Assert.StartsWith("D-3.", RunAt(linked, 0, "lamp"), StringComparison.Ordinal);

        Run(repository, 0, "-Held", "D-4", "-Where", "docs/lamps.md, Blue");
    }

    [Fact]
    public void A_committed_row_neither_goes_nor_changes_its_words_and_no_id_is_used_again()
    {
        using var repository = Usual();
        Commit(repository);

        void Changed(string register, string sentence)
        {
            repository.File("spec/decisions.json", register);
            Assert.Contains(sentence, Run(repository, 1, "-Check"), StringComparison.Ordinal);
        }

        Changed(Register(6, First, Second, Third.Replace("\"D-4\"", string.Empty, StringComparison.Ordinal), Fifth), "D-4 is gone, and it was there at ");
        Changed(Register(6, First, Second, Third, Fourth.Replace("How many", "How few", StringComparison.Ordinal), Fifth), "D-4 has another question than at ");
        Changed(Register(6, First, Second, Third, Fourth.Replace("\"approved\"", "\"candidate\"", StringComparison.Ordinal), Fifth), "D-4 was approved at ");
        Changed(Register(6, First, Second, Third, Fourth, Fifth.Replace("\"candidate\"", "\"approved\"", StringComparison.Ordinal)), "D-5 was a candidate at ");
        // The basis and the day of a row change only as it is confirmed, never of one that was approved.
        Changed(Register(6, First, Second, Third, Fourth.Replace("\"said\"", "\"told\"", StringComparison.Ordinal), Fifth), "D-4 has another basis than at ");
        Changed(Register(6, First, Second, Third, Fourth.Replace("2026-04-01", "2026-04-02", StringComparison.Ordinal), Fifth), "D-4 has another date than at ");
        Changed(Register(6, First, Second, Third, Fourth, Fifth.Replace("2026-05-01", "2026-05-02", StringComparison.Ordinal)), "D-5 has another date than at ");
        Changed(Register(5, First, Second, Third, Fourth, Fifth), "has the next 5, and it was 6 at ");
        Changed(Register(7, First, Second, Third, Fourth, Fifth, Row(6, "tea", "Tea?", "No.", whose: "assistant", basis: "told")), "D-6 is new and approved: that is the maintainer's word alone");

        // What may differ does, and a row that replaces joins.
        var older = Third.Replace("\"approved\"", "\"replaced\"", StringComparison.Ordinal).Replace("\"replacedBy\": \"\"", "\"replacedBy\": \"D-6\"", StringComparison.Ordinal);
        var moved = Fourth.Replace("\"home\": \"rule\"", "\"home\": \"plan\"", StringComparison.Ordinal).Replace(", \"piece:row\"", string.Empty, StringComparison.Ordinal);
        repository.File("spec/decisions.json", Register(7, First, Second, older, moved, Fifth, Row(6, "lamp-white", "And now?", "White.", asked: "2026-06-02")));
        Run(repository, 0, "-Check");

        // An id that was given once, whose row stands in no commit compared, is not given again.
        repository.File("spec/decisions.json", Register(8, First, Second, Third, Fourth, Fifth));
        Git(repository, "commit", "--quiet", "--all", "-m", "two");
        Changed(Register(8, First, Second, Third, Fourth, Fifth, Row(7, "tea", "Tea?", "No.")), "D-7 is new, and its id was given before ");

        // What is committed already is held to what the branch shares with origin/main, as a push is.
        repository.File("spec/decisions.json", Register(8, First, Second, Third, Fourth, Fifth));
        Git(repository, "update-ref", "refs/remotes/origin/main", "HEAD");
        repository.File("spec/decisions.json", Register(8, First, Second, Third, Fourth.Replace("How many", "How few", StringComparison.Ordinal), Fifth));
        Git(repository, "commit", "--quiet", "--all", "-m", "three");
        Assert.Contains("D-4 has another question than at ", Run(repository, 1, "-Check"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_check_names_the_row_of_each_wrong_member_value_id_and_tag()
    {
        Refused(Register(2, Row(1, "t", "Q?", "A.")[..^1]), "D-1 (line 10) does not parse as JSON");
        Refused(Register(2, Row(1, "t", "Q?", "A.").Replace("\"weight\"", "\"wait\"", StringComparison.Ordinal)), "D-1 has the member 'wait', which no row has");
        Refused(Register(2, Row(1, "t", "Q?", "A.").Replace(", \"weight\": \"normal\"", string.Empty, StringComparison.Ordinal)), "D-1 has no 'weight'");
        Refused(Register(2, Row(1, "t", "Q?", "A.").Replace("\"normal\"", "3", StringComparison.Ordinal)), "D-1 has a 'weight' that is no text");
        Refused(Register(2, Row(1, "t", "Q?", "A.", state: "ask")), "D-1 has the state ask: a question is no row");
        Refused(Register(2, Row(1, "t", "Q?", "A.", home: "shelf")), "D-1 has the home 'shelf'");
        Refused(Register(2, Row(1, "t", "Q?", "A.", date: "2026-13-01")), "D-1 has the date '2026-13-01'");
        Refused(Register(2, Row(1, "t", "Q?", string.Empty)), "D-1 says no answer");
        Refused(Register(2, Row(1, "t", "Q?", "A.", link: "\"LampTable:Door\"")), "D-1 has an answer beside its link");
        Refused(Register(2, Row(1, "t", "Q?", string.Empty, link: "\"LampTable:Door\"")), "D-1 has the link 'LampTable:Door', and no such row or heading is there");
        Refused(Register(2, Row(1, "t", "Q?", "A.", whose: "program", basis: "implied")), "D-1 is approved and the program's");
        Refused(Register(2, Row(1, "t", "Q?", "A."), Row(1, "u", "Q?", "B.")), "D-1 stands twice");
        Refused(Register(3, Row(1, "t", "Q?", "A."), Row(2, "t", "Q?", "B.")), "D-2 has the topic 't' of D-1, and both are approved");
        Refused(Register(1, Row(1, "t", "Q?", "A.")), "D-1 is not below next");
        Refused(Register(2, Row(1, "t", "Q?", "A.")).Replace("{\"id\"", "{\r\n\"id\"", StringComparison.Ordinal), "each row stands whole on one line");
        Refused(Register(2, Row(1, "t", "Q?", "A.", tags: string.Empty)), "D-1 has no tag");
        Refused(Register(2, Row(1, "t", "Q?", "A.", tags: "\"app:shelf\"")), "D-1 has the tag 'app:shelf', which the list at the top does not have");
        Refused(Register(2, Row(1, "t", "Q?", "A.")).Replace("app:all", "shelf:all", StringComparison.Ordinal), "The list of tags has 'shelf:all'");
    }

    [Fact]
    public void The_check_names_the_row_of_each_wrong_link_and_of_what_is_private_without_printing_it()
    {
        Refused(Register(2, Row(1, "t", "Q?", "A.", related: "\"D-7\"")), "D-1 names D-7 under related, and no row has that id");
        Refused(Register(2, Row(1, "t", "Q?", "A.", beside: "{\"id\": \"D-7\", \"why\": \"So.\"}")), "D-1 names 'D-7' under beside, and no row has that id");
        Refused(Register(2, Row(1, "t", "Q?", "A.", state: "replaced", replacedBy: "D-7")), "D-1 names D-7 under replacedBy, and no row has that id");
        Refused(Register(2, Row(1, "t", "Q?", "A.", state: "replaced")), "D-1 is replaced and names no row that replaced it");
        Refused(Register(3, Row(1, "t", "Q?", "A.", replacedBy: "D-2"), Row(2, "u", "Q?", "B.")), "D-1 names D-2 under replacedBy and its state is approved");
        Refused(
            Register(3, Row(1, "t", "Q?", "A.", state: "replaced", replacedBy: "D-2"), Row(2, "u", "Q?", "B.", state: "replaced", replacedBy: "D-1")),
            "D-2 is replaced in a circle that comes back to it");

        // Built from parts, so that the repository's own scan does not find these samples in this file.
        foreach (var secret in new[] { "someone" + "@" + "example.com", "C:\\\\" + "Users\\\\Someone\\\\x", "gh" + "p_" + new string('a', 30) })
        {
            using var repository = Repository(Register(2, Row(1, "t", "Q?", $"See {secret} there.")));
            var printed = Run(repository, 1, "-Check");
            Assert.Contains("D-1 (line 10) holds an e-mail address, an account's path, a token or a key", printed, StringComparison.Ordinal);
            Assert.DoesNotContain(secret, printed, StringComparison.Ordinal);
        }
    }

    private const string WordTable = "src/AxKit.Core/Contracts/WordTable.cs";

    private const string Words = """
        public static class WordTable
        {
            public static readonly IReadOnlyList<WordRow> Rows =
            [
                // ---- The first ----
                new(WordId.Lantern, "lantern", "a lamp that is carried",
                    [Never("hand torch"), InOneSense("glim", "a small lamp")], ["piece:row"], "LampTable:Door"),
                new(WordId.Season, "season", "a part of the year",
                    [], ["app:list"], "pages/lamps.md#Rooms, halls"),
                new(WordId.Party, "party", "an evening with lamps",
                    [InOneSense("season", "a row of evenings"), InOneSense("Ask", "the button")], ["app:list"], "rules.json:one-lamp"),
            ];
        }
        """;

    /// <summary>The register with its places and the table of words, and these rows after the usual five.</summary>
    private static TempFolder WithWords(params string[] more)
    {
        var repository = WithPlaces();
        repository.File(WordTable, Words);
        repository.File("spec/decisions.json", Register(6 + more.Length, [First, Second, Third, Fourth, Fifth, .. more]));
        return repository;
    }

    [Fact]
    public void An_old_word_leads_to_the_present_one_and_each_finds_what_was_written_with_the_other()
    {
        using var repository = WithWords(Row(6, "torch-handle", "Has the hand torch a handle?", "Yes."), Row(7, "lantern-glass", "Has the lantern a glass?", "No."));

        static IEnumerable<string> Ids(IEnumerable<string> lines) => lines.Where(line => line.StartsWith("D-", StringComparison.Ordinal)).Select(line => line.Split('.')[0]);

        var old = Lines(Run(repository, 0, "hand", "torches"));
        Assert.Equal("Hand torch is now lantern: a lamp that is carried.", old[0]);
        Assert.Equal(["D-7", "D-6"], Ids(old));
        Assert.Equal(["D-7", "D-6"], Ids(Lines(Run(repository, 0, "lanterns"))));
        Assert.Equal(["Glim is now lantern: a lamp that is carried.", "D-7. No."], Lines(Run(repository, 0, "glim")).Take(2));

        // A word that is right in another sense says the sense and finds itself alone; a name is met only as it is written.
        Assert.Equal(["Season, for a row of evenings, is now party: an evening with lamps.", None, .. NoAnswer], Lines(Run(repository, 0, "season")));
        Assert.StartsWith("Ask is now party:", Run(repository, 0, "Ask"), StringComparison.Ordinal);
        Assert.DoesNotContain("is now", Run(repository, 0, "ask"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_word_and_its_decision_name_each_other_and_its_place_and_tags_are_there()
    {
        var linked = Row(6, "lantern-word", "What is a lamp that is carried called?", string.Empty, link: "\"WordTable:Lantern\"");
        using var repository = WithWords(linked, Row(7, "tea", "Tea?", "No."));

        void Table(string old, string now) => repository.File(WordTable, Words.Replace(old, now, StringComparison.Ordinal));
        void Named(string decision) => Table("\"LampTable:Door\"", $"\"LampTable:Door\", \"{decision}\"");
        void Fault(string sentence) => Assert.Contains(sentence, Run(repository, 1, "-Check"), StringComparison.Ordinal);

        // A word without a decision is counted, and is no fault.
        Assert.Contains("3 words of WordTable name no decision yet; written for: Lantern D-6.", Run(repository, 0, "-Check"), StringComparison.Ordinal);
        Named("D-6");
        Assert.Contains("2 words of WordTable name no decision yet.", Run(repository, 0, "-Check"), StringComparison.Ordinal);

        Named("D-9");
        Fault("WordTable:Lantern names D-9, and no row has that id");
        Named("D-1");
        Fault("WordTable:Lantern names D-1, which was replaced: name D-3");
        Named("D-7");
        Fault("WordTable:Lantern names D-7, whose link does not lead back");
        Fault("D-6 leads to WordTable:Lantern, which names D-7");

        Table("LampTable:Door", "LampTable:Cellar");
        Fault("WordTable:Lantern has the place 'LampTable:Cellar', and no such row or heading is there");
        Table("piece:row", "piece:shelf");
        Fault("WordTable:Lantern has the tag 'piece:shelf'");
        Table("\"a lamp that is carried\"", "Words.Lamp");
        Fault("WordTable:Lantern does not read");
        // tools/decision-words.json has earcon and sound in one group.
        Table("InOneSense(\"glim\", \"a small lamp\")], ", "Never(\"earcon\")], ");
        repository.File(WordTable, File.ReadAllText(Path.Combine(repository.Path, WordTable)).Replace("\"lantern\"", "\"sound\"", StringComparison.Ordinal));
        Fault("has 'earcon' and 'sound' in one group");
    }

    private static string Sign(string question, string to, params string[] also) =>
        $$"""{ "question": "{{question}}", "also": [{{string.Join(", ", also.Select(one => $"\"{one}\""))}}], "tags": ["app:list"], "to": "{{to}}" }""";

    private static readonly string[] Signs =
    [
        Sign("What do I call this?", "WordTable", "what is the word for this"),
        Sign("Which lamps are there?", "LampTable"),
        Sign("Which key does this, is this key free?", "rules.json", "which shortcut does it"),
        Sign("Which sound or event is this?", "pages/lamps.md", "which sound plays"),
        Sign("Who decided this, and why?", "spec", "was this decided"),
        Sign("What is still open?", "tools/open.ps1 -All", "what is left to do"),
    ];

    private static string PutSigns(TempFolder repository, int exitCode, params string[] signs) =>
        Run(repository, exitCode, "-SignpostsFile", repository.File("signs.json", $"[{string.Join(",\n", signs)}]"));

    private static TempFolder WithSigns()
    {
        var repository = WithWords();
        repository.File("tools/open.ps1", "# Open.");
        return repository;
    }

    [Fact]
    public void Signposts_are_put_in_place_whole_or_not_at_all_and_a_plain_question_finds_its_own_first()
    {
        using var repository = WithSigns();
        var before = Text(repository);
        Assert.Contains("The signposts are not there yet", Run(repository, 0, "-Check"), StringComparison.Ordinal);
        Assert.Contains("leads to nothing that is there", PutSigns(repository, 1, [.. Signs, Sign("Where?", "ShelfTable")]), StringComparison.Ordinal);
        Assert.Equal(before, Text(repository));

        PutSigns(repository, 0, [.. Signs, Sign("Where is the door?", "LampTable")]);
        PutSigns(repository, 0, Signs);
        Assert.DoesNotContain("signposts", Run(repository, 0, "-Check"), StringComparison.Ordinal);
        Assert.Equal(before, Regex.Replace(Text(repository), "  \"signposts\": \\[.*?\r\n  \\],\r\n", string.Empty, RegexOptions.Singleline));
        Assert.Equal(6, Lines(Run(repository, 0, "-Signposts")).Length);

        foreach (var (asked, to) in new[]
        {
            ("what is the right word for the thing with a handle", "WordTable. What do I call this?"),
            ("which hotkey opens the door", "rules.json. Which key does this, is this key free?"),
            ("what earcon plays when a lamp goes out", "pages/lamps.md. Which sound or event is this?"),
            ("who decided that", "spec. Who decided this, and why?"),
            ("is anything still open", "tools/open.ps1 -All. What is still open?"),
        })
        {
            Assert.StartsWith($"Look in: {to}", Run(repository, 0, asked), StringComparison.Ordinal);
        }

        Assert.Equal(2, Lines(Run(repository, 0, "-Tag", "app:list")).Count(line => line.StartsWith("Look in: ", StringComparison.Ordinal)));
        Assert.DoesNotContain("Look in", Run(repository, 0, "zebra"), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_contract_table_and_file_of_the_specification_has_a_signpost_and_the_list_never_goes()
    {
        using var repository = WithSigns();

        Assert.Contains("No signpost leads to LampTable", PutSigns(repository, 1, [.. Signs.Where(sign => !sign.Contains("LampTable", StringComparison.Ordinal))]), StringComparison.Ordinal);
        Assert.Contains("No signpost leads to spec/decisions.json", PutSigns(repository, 1, [.. Signs.Where(sign => !sign.Contains("\"spec\"", StringComparison.Ordinal))]), StringComparison.Ordinal);
        Assert.Contains("has the tag 'app:shelf'", PutSigns(repository, 1, [.. Signs[1..], Signs[0].Replace("app:list", "app:shelf", StringComparison.Ordinal)]), StringComparison.Ordinal);
        Assert.Contains("asks what another asks", PutSigns(repository, 1, [.. Signs, Signs[0]]), StringComparison.Ordinal);
        Assert.Contains("has the members", PutSigns(repository, 1, [.. Signs[1..], Signs[0].Replace("\"also\"", "\"more\"", StringComparison.Ordinal)]), StringComparison.Ordinal);

        PutSigns(repository, 0, Signs);
        Commit(repository);
        // A helper of the contracts without a list of rows is no table; a new table fails until it has its signpost.
        repository.File("src/AxKit.Core/Contracts/Chord.cs", "public static class Chord { public static IReadOnlyList<Chord> Of(int one) => []; }");
        Run(repository, 0, "-Check");
        var shelf = repository.File("src/AxKit.Core/Contracts/ShelfTable.cs", Lamps.Replace("LampTable", "ShelfTable", StringComparison.Ordinal));
        Assert.Contains("No signpost leads to ShelfTable", Run(repository, 1, "-Check"), StringComparison.Ordinal);
        File.Delete(shelf);

        repository.File("spec/decisions.json", Register(6, First, Second, Third, Fourth, Fifth));
        Assert.Contains("has no signposts, and it had them at ", Run(repository, 1, "-Check"), StringComparison.Ordinal);

        Git(repository, "worktree", "add", "--quiet", "linked");
        Assert.Contains(InWorktree, RunAt(Path.Combine(repository.Path, "linked", "spec", "decisions.json"), 1, "-SignpostsFile", Path.Combine(repository.Path, "signs.json")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_repositorys_own_register_passes_the_check() =>
        Assert.Contains("The register of decisions holds.", RunAt(OwnRegister, 0, "-Check"), StringComparison.Ordinal);

    [Fact]
    public void An_approved_row_a_contract_table_holds_is_counted_while_it_has_no_link()
    {
        using var repository = Repository(Register(3, Row(1, "t", "Q?", "A.", home: "contract:LampTable", held: "yes", where: "docs/lamps.md, Blue"), Row(2, "u", "R?", "B.", home: "contract:LampTable")));
        Assert.Contains("1 rows wait for their link.", Run(repository, 0, "-Check"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("erase login", "delete password")]
    [InlineData("shortcut refused", "hotkey denied")]
    [InlineData("directory launch", "folder start")]
    [InlineData("earcon caution", "sound warning")]
    [InlineData("internet backup", "online copy")]
    public void Words_of_one_meaning_find_the_same_rows_of_the_repositorys_register(string one, string other)
    {
        var found = RunAt(OwnRegister, 0, one);
        Assert.Contains("D-", found, StringComparison.Ordinal);
        Assert.Equal(RunAt(OwnRegister, 0, other), found);
    }

    /// <summary>
    /// The tags of the apps, the windows and the pieces are the rows of the contracts, both ways, so that one renamed or
    /// added there fails here until the register follows. Apart from them stand the two tags of no app, and after the
    /// pieces the parts beneath them, which no table lists.
    /// </summary>
    [Fact]
    public void The_tags_of_apps_windows_and_pieces_are_those_of_the_contracts()
    {
        using var register = JsonDocument.Parse(File.ReadAllText(OwnRegister));
        var tags = register.RootElement.GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("tag").GetString()!).ToList();
        string[] Of(string kind) => [.. tags.Where(tag => tag.StartsWith(kind, StringComparison.Ordinal)).Select(tag => tag[kind.Length..])];

        Assert.Equal(Enum.GetNames<AppId>().Select(Dashed).Order(StringComparer.Ordinal), Of("app:").Except(["all", "later"]).Order(StringComparer.Ordinal));

        var windows = Enum.GetNames<Core.Contracts.WindowType>().Select(Dashed).ToList();
        Assert.Equal(windows, Of("window:"));
        const string Window = "Window";
        var pieces = Enum.GetNames<PieceId>().ToList();
        Assert.Equal(windows, pieces.Where(piece => piece.EndsWith(Window, StringComparison.Ordinal)).Select(piece => Dashed(piece[..^Window.Length])));
        var others = pieces.Where(piece => !piece.EndsWith(Window, StringComparison.Ordinal)).Select(Dashed).ToList();
        Assert.Equal(others, Of("piece:").Take(others.Count));
    }

    private static string Dashed(string name) => WordStart().Replace(name, "-").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex WordStart();
}

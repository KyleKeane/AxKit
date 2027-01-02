using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/chain.ps1</c>, run by Windows PowerShell on a small chain of the test's own: each kind of gap is one line
/// and the last line is the count, a broken id fails the check and names itself, a gap that waits nowhere by name fails it
/// and so does a name that is no gap any more, what was unheld leaves only for a check, and one rule or one decision is
/// walked to its checks.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class ChainScriptTests
{
    private const string Waiting = "tools/Core/gaps.json";
    private const string OldReason = "They are old.";

    /// <summary>The gaps the usual chain has, as they wait by name.</summary>
    private static readonly string Kept = string.Join(
        ",\n",
        Group("decision", OldReason, "D-2"),
        Group("link", OldReason, "D-3, in no rule"),
        Group("rule", OldReason, "quiet, no decision", "quiet, neither served nor tested"),
        Group("security-rule", OldReason, "SR-1, D-4 replaced", "SR-2, held by nothing"),
        Group("practice", OldReason, "light-it, G1", "light-it, unheld: that somebody is there"),
        Group("unheld", OldReason, "one-lamp, now to step 4: the cellar"),
        Group("finding", OldReason, "F1, a thing no script sees"));

    private static string Group(string kind, string reason, params string[] ids) =>
        $"    {{ \"kind\": \"{kind}\", \"item\": \"the lamps\",\n      \"reason\": \"{reason}\",\n      \"ids\": [\n{string.Join(",\n", ids.Select(id => $"        \"{id}\""))}\n      ] }}";

    private static string List(string groups, string left = "") => $"{{\n  \"about\": \"The gaps.\",\n  \"left\": [{left}\n  ],\n  \"gaps\": [\n{groups}\n  ]\n}}\n";

    private static TempFolder Repository(string? kept = null, string serves = "one-lamp", string check = "tools/lamp.ps1", string who = "builder", string names = "\"D-1\"")
    {
        var repository = new TempFolder("chain-script");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var script in new[] { "chain.ps1", "ordinal.ps1", "hand-back-record.ps1" })
        {
            repository.File("tools/" + script, File.ReadAllText(Path.Combine(tools, script)));
        }

        repository.File(Waiting, List(kept ?? Kept));
        repository.File("tools/hooks/claude-guard.json", """{ "rows": [{ "id": "G1" }] }""");
        repository.File("docs/axKit/roles.json", """{ "actors": [{ "id": "builder" }] }""");
        repository.File("spec/decisions.json", """
            { "decisions": [
              { "id": "D-1", "topic": "lamp-blue", "state": "approved", "home": "rule", "held": "yes", "link": [] },
              { "id": "D-2", "topic": "chair-legs", "state": "approved", "home": "app:list", "held": "no", "link": [] },
              { "id": "D-3", "topic": "hall-lamp", "state": "approved", "home": "rule", "held": "part", "link": [] },
              { "id": "D-4", "topic": "lamp-red", "state": "replaced", "replacedBy": "D-1", "home": "rule", "held": "no", "link": [] }
            ] }
            """);
        repository.File("docs/axKit/rules.json", $$"""
            { "rules": [
              { "id": "one-lamp", "rule": "One lamp a room.", "decisions": [ {{names}} ], "others": [{ "kind": "script", "name": "tools/lamp.ps1" }, { "kind": "care", "name": "the eye" }], "release6": { "unheld": [{ "when": "now to step 4", "what": "the cellar", "item": "x" }] } },
              { "id": "quiet", "rule": "No noise.", "decisions": "none: nobody said", "others": [{ "kind": "guard", "name": "G1" }], "release6": {} }
            ] }
            """);
        repository.File("docs/axKit/security.json", """
            { "rules": [
              { "id": "SR-1", "under": "one-lamp", "rule": "No bare wire.", "decisions": [ "D-4" ], "heldBy": [ "WireTests" ] },
              { "id": "SR-2", "under": "one-lamp", "rule": "No loose plug.", "decisions": [ "D-1" ], "heldBy": [] }
            ] }
            """);
        repository.File("docs/axKit/process.json", $$"""
            { "moments": [{ "id": "evening", "steps": [
              { "id": "light-it", "serves": [ "{{serves}}" ], "check": [ "{{check}}: it is lit", "G1: no noise", "unheld: that somebody is there" ], "who": [ "{{who}}" ] }
            ] }] }
            """);
        repository.File("tests/Lamp.Tests/LampTests.cs", "[Trait(\"Holds\", \"one-lamp\")]\npublic class LampTests { [Fact] public void Lit() { } }\n");
        return repository;
    }

    private static ProcessResult Chain(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "chain.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "chain.ps1 did not end");
        return result;
    }

    private static string[] Lines(ProcessResult result) => result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n');

    [Fact]
    public void Every_kind_of_gap_is_one_line_and_the_last_line_is_the_count()
    {
        using var repository = Repository();

        var all = Chain(repository);
        var one = Chain(repository, "-Kind", "practice");

        Assert.True(all.ExitCode == 0, all.Printed + all.Error);
        Assert.Equal(
            [
                "decision D-2: approved, and no place holds it (chair-legs; home: app:list)",
                "link D-3: approved, its home is a rule, and no rule names it (hall-lamp)",
                "rule quiet: names no decision (nobody said)",
                "rule quiet: no practice serves it and no test class holds it",
                "security-rule SR-1: names D-4, which D-1 replaced",
                "security-rule SR-2: nothing holds it",
                "practice light-it: its check G1 holds none of the rules it serves (one-lamp)",
                "practice light-it: unheld: that somebody is there",
                "unheld one-lamp: now to step 4: the cellar. Item: x",
            ],
            Lines(all)[..9]);
        Assert.Contains("decisions held in part: 1", all.Printed, StringComparison.Ordinal);
        Assert.Equal("chain: 9 gaps", Lines(all)[^1]);
        Assert.Equal("chain: 2 gaps", Lines(one)[^1]);
        Assert.DoesNotContain("decision D-2", one.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_gap_waits_by_its_name_with_a_reason_and_an_item_and_leaves_the_list_once_it_is_closed()
    {
        using var same = Repository();
        using var swapped = Repository(Kept.Replace("\"D-2\"", "\"D-9\"", StringComparison.Ordinal));
        using var bare = Repository(Kept.Replace("\"item\": \"the lamps\",\n      \"reason\": \"They are old.\",\n      \"ids\": [\n        \"D-2\"", "\"item\": \"\",\n      \"reason\": \"They are old.\",\n      \"ids\": [\n        \"D-2\"", StringComparison.Ordinal));

        var held = Chain(same, "-Check");
        // One closed and another opened: the number is the same, the names are not.
        var other = Chain(swapped, "-Check");

        Assert.True(held.ExitCode == 0, held.Printed + held.Error);
        Assert.Contains("Not compared: git gives no commit here", held.Printed, StringComparison.Ordinal);
        Assert.Equal(
            "The chain holds: 4 decisions, 4 rules, 1 practices, no broken id, and 10 gaps that wait by name (decision 1, link 1, rule 2, security-rule 2, practice 2, unheld 1, finding 1, place 0).",
            Lines(held)[^1]);
        Assert.Equal(1, other.ExitCode);
        Assert.Contains("decision D-2: approved, and no place holds it (chair-legs; home: app:list): a new gap. Close it, or name it in tools/Core/gaps.json under the kind decision", other.Printed, StringComparison.Ordinal);
        Assert.Contains("decision D-9: waits in tools/Core/gaps.json and is no gap any more: take it out", other.Printed, StringComparison.Ordinal);
        Assert.Contains("a group of the kind decision without a reason or an item", Chain(bare, "-Check").Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Mend_takes_out_what_is_closed_and_nothing_else()
    {
        var more = Kept.Replace("\"quiet, no decision\"", "\"quiet, no decision\",\n        \"loud, no decision\"", StringComparison.Ordinal) + ",\n" + Group("link", "Another \\\"reason\\\".", "D-9, SR-1");
        using var repository = Repository(more);

        var mended = Chain(repository, "-Mend");

        Assert.Equal("2 closed gaps taken out of tools/Core/gaps.json.", Lines(mended)[^1]);
        Assert.Equal(List(Kept), File.ReadAllText(Path.Combine(repository.Path, Waiting)));
        Assert.Equal(0, Chain(repository, "-Check").ExitCode);
    }

    [Fact]
    public void What_was_unheld_leaves_only_for_a_check_and_a_new_name_has_a_reason_of_its_own()
    {
        using var repository = Repository();
        Commit(repository);
        var rules = Path.Combine(repository.Path, "docs", "axKit", "rules.json");
        var before = File.ReadAllText(rules);
        const string Cellar = "{ \"when\": \"now to step 4\", \"what\": \"the cellar\", \"item\": \"x\" }";
        var without = Kept.Replace(Group("unheld", OldReason, "one-lamp, now to step 4: the cellar") + ",\n", string.Empty, StringComparison.Ordinal);

        Assert.Contains("Compared with HEAD alone", Chain(repository, "-Check").Printed, StringComparison.Ordinal);

        File.WriteAllText(rules, before.Replace(Cellar, string.Empty, StringComparison.Ordinal));
        repository.File(Waiting, List(without));
        var gone = Chain(repository, "-Check");
        Assert.Equal(1, gone.ExitCode);
        Assert.Contains("rule one-lamp: what was unheld at ", gone.Printed, StringComparison.Ordinal);
        Assert.Contains("no check that is new since names it", gone.Printed, StringComparison.Ordinal);

        // A test class that holds the rule since then takes its place only where it says these words, over two lines too.
        const string Class = "[Trait(\"Holds\", \"one-lamp\")]\npublic class CellarTests { [Fact] public void Lit() { } }\n";
        repository.File("tests/Lamp.Tests/CellarTests.cs", Class);
        Assert.Contains("no check that is new since names it", Chain(repository, "-Check").Printed, StringComparison.Ordinal);
        repository.File("tests/Lamp.Tests/CellarTests.cs", "/// A lamp in the\n/// cellar.\n" + Class);
        var held = Chain(repository, "-Check");
        Assert.True(held.ExitCode == 0, held.Printed + held.Error);

        // So does a holder the rule names, by what it says it holds.
        File.Delete(Path.Combine(repository.Path, "tests", "Lamp.Tests", "CellarTests.cs"));
        const string Script = "{ \"kind\": \"script\", \"name\": \"tools/lamp.ps1\" }";
        foreach (var (what, code) in new[] { ("the stairs", 1), ("a lamp in the cellar", 0) })
        {
            File.WriteAllText(rules, before.Replace(Cellar, string.Empty, StringComparison.Ordinal).Replace(Script, $"{Script}, {{ \"kind\": \"script\", \"name\": \"tools/cellar.ps1\", \"what\": \"{what}\" }}", StringComparison.Ordinal));
            Assert.Equal(code, Chain(repository, "-Check").ExitCode);
        }

        // Another part of the rule is not the same part in other words.
        File.WriteAllText(rules, before.Replace("the cellar", "every roof", StringComparison.Ordinal));
        repository.File(Waiting, List(without + ",\n" + Group("unheld", "The roof is new.", "one-lamp, now to step 4: every roof")));
        Assert.Contains("put it back: now to step 4: the cellar", Chain(repository, "-Check").Printed, StringComparison.Ordinal);

        // Said in other words it waits under its new name, and not under a reason that was there before.
        File.WriteAllText(rules, before.Replace("the cellar", "the cellar and the stairs", StringComparison.Ordinal));
        const string Stairs = "one-lamp, now to step 4: the cellar and the stairs";
        repository.File(Waiting, List(without + ",\n" + Group("unheld", OldReason, Stairs)));
        Assert.Contains("waits in tools/Core/gaps.json under a reason that was there at ", Chain(repository, "-Check").Printed, StringComparison.Ordinal);
        repository.File(Waiting, List(without + ",\n" + Group("unheld", "The stairs are new.", Stairs)));
        var reworded = Chain(repository, "-Check");
        Assert.True(reworded.ExitCode == 0, reworded.Printed + reworded.Error);
    }

    [Theory]
    [InlineData("a linked row", "\"link\": []", "\"link\": [ \"KeyTable:Chair\" ]", "\"held\": \"yes\", \"link\": [ \"KeyTable:Chair\" ]")]
    [InlineData("a row a rule names", "\"link\": []", "\"link\": []", "\"held\": \"part\", \"link\": []")]
    [InlineData("not checked", "\"link\": []", "\"link\": []", "\"held\": \"not checked\", \"link\": []")]
    [InlineData("no home", "\"link\": []", "\"link\": []", "\"held\": \"no\", \"link\": [], \"home\": \"none\"")]
    public void A_decision_nothing_held_leaves_the_gaps_only_for_a_new_place(string way, string link, string before, string after)
    {
        using var repository = Repository(names: way == "a row a rule names" ? "\"D-1\", \"D-2\"" : "\"D-1\"");
        var register = Path.Combine(repository.Path, "spec", "decisions.json");
        var original = File.ReadAllText(register);
        const string Chair = "\"topic\": \"chair-legs\", \"state\": \"approved\", \"home\": \"app:list\", \"held\": \"no\", ";
        var then = original.Replace(Chair + link, Chair + before, StringComparison.Ordinal);
        File.WriteAllText(register, then);
        Commit(repository);

        void Put(string held)
        {
            var home = held.Contains("\"home\"", StringComparison.Ordinal) ? string.Empty : "\"home\": \"app:list\", ";
            File.WriteAllText(register, then.Replace(Chair + before, "\"topic\": \"chair-legs\", \"state\": \"approved\", " + home + held, StringComparison.Ordinal));
        }

        Put(after);
        repository.File(Waiting, List(Kept.Replace(Group("decision", OldReason, "D-2") + ",\n", string.Empty, StringComparison.Ordinal)));
        var left = Chain(repository, "-Check");
        Assert.Equal(1, left.ExitCode);
        Assert.Contains("decision D-2: nothing held it at ", left.Printed, StringComparison.Ordinal);

        foreach (var place in new[] { "\"held\": \"yes\", \"where\": \"docs/chairs.md, Legs\", " + before, "\"held\": \"part\", \"link\": [ \"KeyTable:Leg\" ]" })
        {
            Put(place);
            var held = Chain(repository, "-Check");
            Assert.True(held.ExitCode == 0, way + held.Printed + held.Error);
        }
    }

    [Fact]
    public void A_finding_goes_only_into_the_list_of_those_that_left_with_its_reason()
    {
        using var repository = Repository();
        Commit(repository);
        var without = Kept.Replace(",\n" + Group("finding", OldReason, "F1, a thing no script sees"), string.Empty, StringComparison.Ordinal);

        repository.File(Waiting, List(without));
        Assert.Contains("finding F1, a thing no script sees: waited at ", Chain(repository, "-Check").Printed, StringComparison.Ordinal);
        repository.File(Waiting, List(without, "\n    { \"id\": \"F1, a thing no script sees\", \"reason\": \"\" }"));
        Assert.Contains("an entry of \"left\" without its id or its reason", Chain(repository, "-Check").Printed, StringComparison.Ordinal);
        repository.File(Waiting, List(without, "\n    { \"id\": \"F1, a thing no script sees\", \"reason\": \"LampTests sees it.\" }"));
        var left = Chain(repository, "-Check");
        Assert.True(left.ExitCode == 0, left.Printed + left.Error);
    }

    [Fact]
    public void A_name_is_whole_and_no_two_gaps_have_one()
    {
        var part = "the plug alone, and not the wire that leads to it from the wall, nor the wall itself behind the lamp";
        using var repository = Repository(Kept + ",\n" + Group("security-rule", "Seen in part.", "SR-1, seen in part: " + part));
        var security = Path.Combine(repository.Path, "docs", "axKit", "security.json");
        File.WriteAllText(security, File.ReadAllText(security).Replace("\"heldBy\": [ \"WireTests\" ]", $"\"heldBy\": [ \"WireTests\" ], \"checkSees\": \"{part}\"", StringComparison.Ordinal));
        var whole = Chain(repository, "-Check");
        Assert.True(whole.ExitCode == 0, whole.Printed + whole.Error);

        var process = Path.Combine(repository.Path, "docs", "axKit", "process.json");
        const string Somebody = "\"unheld: that somebody is there\"";
        File.WriteAllText(process, File.ReadAllText(process).Replace(Somebody, $"{Somebody}, {Somebody}", StringComparison.Ordinal));
        Assert.Contains("practice light-it, unheld: that somebody is there: two gaps have this name", Chain(repository, "-Check").Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Mend_refuses_a_list_in_another_form_and_more_than_a_third_at_once()
    {
        var closed = Group("link", "Another.", "D-9, SR-1");
        foreach (var (list, said) in new[]
        {
            (List(Kept + ",\n" + closed).Replace("  \"gaps\": [\n", "  \"gaps\":\n  [\n", StringComparison.Ordinal), "is not in the form this script writes"),
            (List(Kept + ",\n" + closed).Replace("\n  ]\n}\n", "\n  ],\n  \"more\": []\n}\n", StringComparison.Ordinal), "is not in the form this script writes"),
            (List(Kept + ",\n" + Group("link", "Another.", "D-8, SR-1", "D-9, SR-1")), "2 names of the kind link would go at once, more than a third of them"),
        })
        {
            using var repository = Repository();
            repository.File(Waiting, list);
            var mended = Chain(repository, "-Mend");
            Assert.Equal(1, mended.ExitCode);
            Assert.Contains(said, mended.Printed, StringComparison.Ordinal);
            Assert.Equal(list, File.ReadAllText(Path.Combine(repository.Path, Waiting)));
        }
    }

    [Fact]
    public void Head_alone_is_said_only_without_a_shared_commit()
    {
        using var repository = Repository();
        Commit(repository);
        Assert.Contains("Compared with HEAD alone", Chain(repository, "-Check").Printed, StringComparison.Ordinal);

        // At the shared commit itself there is one commit to compare with, and nothing is unseen.
        Git(repository, "update-ref", "refs/remotes/origin/main", "HEAD");
        Assert.DoesNotContain("ompared", Chain(repository, "-Check").Printed, StringComparison.Ordinal);
    }

    private static void Commit(TempFolder repository)
    {
        foreach (var words in new string[][] { ["init", "--quiet"], ["add", "--all"], ["commit", "--quiet", "-m", "one"] })
        {
            Git(repository, words);
        }
    }

    private static void Git(TempFolder repository, params string[] words)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository.Path, "-c", "user.name=test", "-c", "user.email=test" }.Concat(words))
        {
            start.ArgumentList.Add(argument);
        }

        Assert.Equal(0, ProcessRun.Run(start, [], ScriptLimit.ForOneStart).ExitCode);
    }

    [Theory]
    [InlineData("serves", "practice light-it: serves no-such, which is no rule")]
    [InlineData("check", "practice light-it: names the check tools/no-such.ps1, which is no test class")]
    [InlineData("who", "practice light-it: names the role nobody, which docs/axKit/roles.json does not have")]
    [InlineData("names", "rule one-lamp: names D-99, which is no decision")]
    [InlineData("none", "rule one-lamp: has no member decisions")]
    public void A_broken_id_fails_the_check_and_names_itself(string fault, string said)
    {
        using var repository = fault switch
        {
            "serves" => Repository(serves: "no-such"),
            "check" => Repository(check: "tools/no-such.ps1"),
            "who" => Repository(who: "nobody"),
            "names" => Repository(names: "\"D-99\""),
            _ => Repository(names: string.Empty),
        };

        var result = Chain(repository, "-Check");

        Assert.True(result.ExitCode == 1, result.Printed + result.Error);
        Assert.Contains(said, result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_decision_may_link_to_a_value_and_not_to_a_name_that_is_neither()
    {
        using var repository = Repository();
        var rules = Path.Combine(repository.Path, "docs", "axKit", "rules.json");
        var register = Path.Combine(repository.Path, "spec", "decisions.json");
        File.WriteAllText(rules, File.ReadAllText(rules).Replace("{ \"rules\": [", "{ \"values\": [{ \"id\": \"light\" }], \"rules\": [", StringComparison.Ordinal));
        var before = File.ReadAllText(register);
        const string HallLamp = "\"held\": \"part\", \"link\": []";

        File.WriteAllText(register, before.Replace(HallLamp, "\"held\": \"yes\", \"link\": [ \"rules.json:light\" ]", StringComparison.Ordinal));
        var value = Chain(repository);
        File.WriteAllText(register, before.Replace(HallLamp, "\"held\": \"yes\", \"link\": [ \"rules.json:dark\" ]", StringComparison.Ordinal));
        var neither = Chain(repository, "-Check");

        Assert.Equal(0, value.ExitCode);
        Assert.DoesNotContain("D-3", value.Printed, StringComparison.Ordinal);
        Assert.Equal(1, neither.ExitCode);
        Assert.Contains("decision D-3: its link names dark, which is no rule", neither.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void One_rule_and_one_decision_are_walked_to_their_checks()
    {
        using var repository = Repository();

        var rule = Chain(repository, "-Rule", "one-lamp");
        var decision = Chain(repository, "-Decision", "D-1");
        var unknown = Chain(repository, "-Rule", "two-lamps");

        Assert.Equal(
            [
                "rule one-lamp: One lamp a room.", "decision: D-1 lamp-blue, approved", "practices: light-it",
                "check: tools/lamp.ps1", "check: Lamp.Tests/LampTests", "unheld one-lamp: now to step 4: the cellar. Item: x", "chain: 1 gaps",
            ],
            Lines(rule));
        Assert.StartsWith("decision D-1 (lamp-blue), approved", decision.Printed, StringComparison.Ordinal);
        Assert.Contains("practices: light-it", decision.Printed, StringComparison.Ordinal);
        Assert.Contains("security-rule SR-2: No loose plug.", decision.Printed, StringComparison.Ordinal);
        Assert.Equal(2, unknown.ExitCode);
    }
}

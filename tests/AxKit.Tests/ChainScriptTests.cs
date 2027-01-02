using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/chain.ps1</c>, run by Windows PowerShell on a small chain of the test's own: each kind of gap is one line
/// and the last line is the count, a broken id fails the check and names itself, more gaps than are kept fail it and
/// fewer do not, and one rule or one decision is walked to its checks.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class ChainScriptTests
{
    /// <summary>The gaps the usual chain has, as its process.json keeps them.</summary>
    private const string Kept = "\"decision\": 1, \"link\": 1, \"rule\": 2, \"security-rule\": 2, \"practice\": 2";

    private static TempFolder Repository(string kept = Kept, string serves = "one-lamp", string check = "tools/lamp.ps1", string who = "builder", string names = "\"D-1\"")
    {
        var repository = new TempFolder("chain-script");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var script in new[] { "chain.ps1", "ordinal.ps1" })
        {
            repository.File("tools/" + script, File.ReadAllText(Path.Combine(tools, script)));
        }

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
              { "id": "one-lamp", "rule": "One lamp a room.", "decisions": [ {{names}} ], "others": [{ "kind": "script", "name": "tools/lamp.ps1" }, { "kind": "care", "name": "the eye" }], "release6": {} },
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
            { "gaps": { {{kept}} }, "moments": [{ "id": "evening", "steps": [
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
            ],
            Lines(all)[..8]);
        Assert.Contains("decisions held in part: 1", all.Printed, StringComparison.Ordinal);
        Assert.Equal("chain: 8 gaps", Lines(all)[^1]);
        Assert.Equal("chain: 2 gaps", Lines(one)[^1]);
        Assert.DoesNotContain("decision D-2", one.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void The_check_passes_on_the_gaps_that_are_kept_says_when_there_are_fewer_and_fails_when_there_are_more()
    {
        using var same = Repository();
        using var fewer = Repository(Kept.Replace("\"link\": 1", "\"link\": 4", StringComparison.Ordinal));
        using var more = Repository(Kept.Replace("\"decision\": 1", "\"decision\": 0", StringComparison.Ordinal));
        using var without = Repository("\"decision\": 1");

        var held = Chain(same, "-Check");
        var lower = Chain(fewer, "-Check");
        var grown = Chain(more, "-Check");
        var unnamed = Chain(without, "-Check");

        Assert.True(held.ExitCode == 0, held.Printed + held.Error);
        Assert.Equal("The chain holds: 4 decisions, 4 rules, 1 practices, no broken id, 8 gaps, no more than are kept.", Lines(held)[^1]);
        Assert.Equal(0, lower.ExitCode);
        Assert.Contains("lower the number in \"gaps\" of docs/axKit/process.json to 1", lower.Printed, StringComparison.Ordinal);
        Assert.Equal(1, grown.ExitCode);
        Assert.Contains("gaps of the kind decision: 1, and 0 are kept", grown.Printed, StringComparison.Ordinal);
        Assert.Equal(1, unnamed.ExitCode);
        Assert.Contains("gaps of the kind link: 1, and docs/axKit/process.json keeps no number for it", unnamed.Printed, StringComparison.Ordinal);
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
                "check: tools/lamp.ps1", "check: Lamp.Tests/LampTests", "chain: whole",
            ],
            Lines(rule));
        Assert.StartsWith("decision D-1 (lamp-blue), approved", decision.Printed, StringComparison.Ordinal);
        Assert.Contains("practices: light-it", decision.Printed, StringComparison.Ordinal);
        Assert.Contains("security-rule SR-2: No loose plug.", decision.Printed, StringComparison.Ordinal);
        Assert.Equal(2, unknown.ExitCode);
    }
}

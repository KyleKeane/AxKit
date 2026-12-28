using System.Diagnostics;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A contributor's note of related work of the plan (<c>tools/flag-friction.ps1 -Kind related</c>, the development
/// server's flag_friction with its item; the maintainer's word of 2026-12-27), run by Windows PowerShell on a scratch report: one line
/// beside the report with the field item; the item required for related and refused for every other kind, a refusal
/// writing nothing; a flag of another kind keeping its line as it was, with no item.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class FlagFrictionScriptTests
{
    private static string Script => Path.Combine(SourceTexts.RepositoryRoot(), "tools", "flag-friction.ps1");

    private static ProcessResult Run(params string[] arguments) => RunScript(Script, arguments);

    private static ProcessResult RunScript(string script, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "flag-friction.ps1 did not end");
        return result;
    }

    private static JsonObject Line(string text) => JsonNode.Parse(text)!.AsObject();

    [Fact]
    public void A_kind_added_to_the_table_is_taken_and_one_not_in_it_is_refused()
    {
        using var folder = new TempFolder("flag-friction-kinds");
        // A copy of the script beside a table of its own, with a kind the real table lacks and without most it has.
        var script = folder.File(Path.Combine("tools", "flag-friction.ps1"), File.ReadAllText(Script));
        folder.File(Path.Combine("docs", "axKit", "scores.json"), """{ "flagKinds": ["awkward", "shy"] }""");
        var report = Path.Combine(folder.Path, "reports", "u1.md");

        var added = RunScript(script, "-Kind", "shy", "-Words", "A step hid", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);
        var absent = RunScript(script, "-Kind", "brittle", "-Words", "It broke twice", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);

        Assert.True(added.ExitCode == 0, added.Output + added.Error);
        Assert.Equal(2, absent.ExitCode);
        Assert.Contains("the kind is one of awkward, shy, not 'brittle'.", absent.Output);
        var line = Line(Assert.Single(File.ReadAllLines(Path.Combine(folder.Path, "reports", "u1.frictions.jsonl"))));
        Assert.Equal("shy", line["kind"]!.GetValue<string>());
    }

    [Fact]
    public void A_related_note_is_one_line_beside_the_report_with_its_item_and_a_flag_keeps_its_line_without_one()
    {
        using var folder = new TempFolder("flag-friction");
        var report = Path.Combine(folder.Path, "reports", "u1.md");
        var frictions = Path.Combine(folder.Path, "reports", "u1.frictions.jsonl");

        var noted = Run("-Kind", "related", "-Item", "the page of what a change touches", "-Words", "Unit u4 changes the same script", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);
        var flagged = Run("-Kind", "repeated", "-Words", "Three calls of show to find one heading", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);

        Assert.True(noted.ExitCode == 0, noted.Output + noted.Error);
        Assert.Contains("Noted (related to 'the page of what a change touches') in ", noted.Output);
        Assert.Contains("Go on with the work.", noted.Output);
        Assert.True(flagged.ExitCode == 0, flagged.Output + flagged.Error);
        var lines = File.ReadAllLines(frictions);
        Assert.Equal(2, lines.Length);
        var note = Line(lines[0]);
        Assert.Equal(["time", "unit", "agent", "kind", "item", "words", "steps"], note.Select(pair => pair.Key));
        Assert.Equal("related", note["kind"]!.GetValue<string>());
        Assert.Equal("the page of what a change touches", note["item"]!.GetValue<string>());
        Assert.Equal("Unit u4 changes the same script", note["words"]!.GetValue<string>());
        var flag = Line(lines[1]);
        Assert.Equal(["time", "unit", "agent", "kind", "words", "steps"], flag.Select(pair => pair.Key));
        Assert.False(flag.ContainsKey("item"));

        // The report itself is not written: the frictions file is the one file beside it.
        Assert.Equal([frictions], Directory.GetFiles(Path.GetDirectoryName(report)!));
    }

    [Fact]
    public void A_related_note_without_its_item_and_an_item_with_another_kind_are_refused_and_write_nothing()
    {
        using var folder = new TempFolder("flag-friction");
        var report = Path.Combine(folder.Path, "reports", "u1.md");

        var noItem = Run("-Kind", "related", "-Words", "Unit u4 changes the same script", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);
        var blankItem = Run("-Kind", "related", "-Item", "  ", "-Words", "Unit u4 changes the same script", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);
        var itemOfFlag = Run("-Kind", "brittle", "-Item", "the page of what a change touches", "-Words", "It broke twice", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);
        var offList = Run("-Kind", "relation", "-Item", "the page of what a change touches", "-Words", "It is related", "-Unit", "u1", "-Agent", "agent-x", "-Report", report);

        Assert.Equal(2, noItem.ExitCode);
        Assert.Contains("a note of the kind related names the plan's item in one line", noItem.Output);
        Assert.Equal(2, blankItem.ExitCode);
        Assert.Equal(2, itemOfFlag.ExitCode);
        Assert.Contains("-Item goes with the kind related alone, not with brittle.", itemOfFlag.Output);
        Assert.Equal(2, offList.ExitCode);
        Assert.Contains("the kind is one of awkward, repeated, brittle, missing-tool, related, not 'relation'.", offList.Output);
        Assert.False(Directory.Exists(Path.GetDirectoryName(report)), "a refusal wrote a file");
    }
}

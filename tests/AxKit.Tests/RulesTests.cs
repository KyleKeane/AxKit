using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// What a rule says of itself is looked up, on a small repository of the test's own: <c>tools/rules.ps1 -Check</c> goes
/// to each place where a rule is stated and names the rule whose place is not there, and <c>tools/owed.ps1 -Check</c>
/// refuses a hearing that left <c>owed.json</c> without being done, and <c>tools/bring.ps1</c> keeps what both sides say of
/// those that left.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class RulesTests
{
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

    [Fact]
    public void A_rule_is_stated_where_its_file_has_that_rule_section_paragraph_moment_heading_and_number()
    {
        using var repository = new TempFolder("rules-stated");
        foreach (var script in new[] { "rules.ps1", "ordinal.ps1" })
        {
            repository.File("tools/" + script, File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", script)));
        }

        repository.File("tools/hooks/claude-guard.json", "{ \"rows\": [] }");
        repository.File("tests/Lamp.Tests/LampTests.cs", "public class LampTests { }");
        repository.File("docs/lamps.md", "# Lamps\n\n1. One a room.\n2. None in the cellar.\n\n## 3. Halls\n\n- **LP-4.1** Three.\n\n## Doors\n\n1. Shut.\n");
        repository.File("docs/moments.json", "{ \"moments\": [{ \"id\": \"evening\" }] }");

        var places = new (string Stated, string Fault)[]
        {
            ("docs/lamps.md, rules 1 and 2", ""),
            ("docs/lamps.md, rule 99", "docs/lamps.md has no rule 99"),
            ("docs/lamps.md, rules 1 to 3", "docs/lamps.md has no rule 3"),
            ("docs/lamps.md, section 3; LP-4.1", ""),
            ("docs/lamps.md, section 4", "docs/lamps.md has no section 4"),
            ("docs/lamps.md, LP-4.2", "docs/lamps.md has no paragraph LP-4.2"),
            ("docs/lamps.md, Doors, 1; docs/moments.json, the moment evening", ""),
            ("docs/lamps.md, Doors, 2", "docs/lamps.md has no 2 under 'Doors'"),
            ("docs/lamps.md, Windows", "docs/lamps.md has no heading 'Windows'"),
            ("docs/moments.json, the moment morning", "docs/moments.json has no moment morning"),
            ("docs/gone.md", "docs/gone.md is not in the repository"),
            ("docs/../docs/lamps.md", "'docs/../docs/lamps.md' leads out of the repository"),
            ("docs/lamps.md; /docs/lamps.md", "'/docs/lamps.md' leads out of the repository"),
            ("C:/docs/lamps.md", "'C:/docs/lamps.md' leads out of the repository"),
            ("the maintainer, 2027-01-02", ""),
            ("the maintainer, in words", "'the maintainer, in words' has no day"),
        };
        repository.File("docs/axKit/rules.json", "{ \"rules\": [" + string.Join(", ", places.Select((place, at) => $"{{ \"id\": \"r{at}\", \"kind\": \"k\", \"rule\": \"x\", \"stated\": \"{place.Stated}\" }}")) + "] }");

        // The rest of so small a map has its own faults, which are not looked at.
        var printed = Start(SystemPrograms.PowerShell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "rules.ps1"), "-Check").Printed;
        for (var at = 0; at < places.Length; at++)
        {
            if (places[at].Fault.Length == 0)
            {
                Assert.DoesNotContain($"The rule 'r{at}' is stated where nothing is", printed, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains($"The rule 'r{at}' is stated where nothing is: {places[at].Fault}.", printed, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void A_bring_keeps_the_lines_of_both_sides_that_say_what_was_done()
    {
        static string Owed(string owed, params string[] left) => $"{{\n  \"owed\": [\n    \"{owed}\"\n  ],\n  \"left\": [\n{string.Join(",\n", left.Select(one => $"    \"{one}\""))}{(left.Length > 0 ? "\n" : "")}  ]\n}}\n";
        using var repository = new TempFolder("bring-left");
        Assert.Equal(0, Start("git", "-C", repository.Path, "init", "--quiet").ExitCode);
        string Stored(string name, string text)
        {
            var hash = Start("git", "-C", repository.Path, "hash-object", "-w", repository.File(name, text));
            Assert.Equal(0, hash.ExitCode);
            return hash.Printed.Trim();
        }

        // The functions of the script alone, with its own row of the list: the script itself starts a bring.
        var script = repository.File("join.ps1", """
            param([string]$Source, [string]$Folder, [string]$Base, [string]$Ours, [string]$Theirs)
            $tree = [Management.Automation.Language.Parser]::ParseFile($Source, [ref]$null, [ref]$null)
            foreach ($one in $tree.FindAll({ $args[0] -is [Management.Automation.Language.FunctionDefinitionAst] }, $false)) { . ([scriptblock]::Create($one.Extent.Text)) }
            . ([scriptblock]::Create($tree.Find({ $args[0] -is [Management.Automation.Language.AssignmentStatementAst] -and $args[0].Left.Extent.Text -eq '$entryLists' }, $false).Extent.Text))
            $root = $Folder
            $merged = Merge-EntryFile ([pscustomobject]@{ Path = 'docs/axKit/owed.json'; Base = $Base; Ours = $Ours; Theirs = $Theirs }) $entryLists[0]
            "reason: $($merged.Reason)"
            """);
        string Join(string wasThere, string here, string there)
        {
            repository.File("docs/axKit/owed.json", here);
            var joined = Start(SystemPrograms.PowerShell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, Path.Combine(SourceTexts.RepositoryRoot(), "tools", "bring.ps1"), repository.Path, Stored("a", wasThere), Stored("b", here), Stored("c", there));
            Assert.Equal("reason:", joined.Printed.Trim());
            return TrackingScriptRun.Text(repository, "docs/axKit/owed.json");
        }

        Assert.Equal(Owed("x", "one", "mine", "theirs"), Join(Owed("x"), Owed("x", "one", "mine"), Owed("x", "one", "theirs")));
        // One side pruned a line and both added one; and the first bring, where the side before had no such list.
        Assert.Equal(Owed("x", "mine", "one", "theirs"), Join(Owed("x", "one"), Owed("x", "mine"), Owed("x", "one", "theirs")));
        const string Without = "{\n  \"owed\": [\n    \"x\"\n  ]\n}\n";
        Assert.Equal(Owed("x", "theirs"), Join(Without, Without, Owed("x", "theirs")));
    }

    [Fact]
    public void An_owed_hearing_leaves_only_once_it_is_done()
    {
        using var repository = TrackingScriptRun.Repository("owed-left", "owed.ps1", "hand-back-record.ps1");
        const string Owed = "docs/axKit/owed.json";
        const string One = "    \"hearing: the first sentence\"";
        const string Two = "    \"live: the second sentence\"";
        static string File(string entries, string left) => "{\r\n  \"about\": \"A sentence.\",\r\n  \"owed\": [\r\n" + entries + "  ],\r\n  \"left\": [\r\n" + left + "  ]\r\n}\r\n";
        repository.File("docs/axKit/cases.json", "{\"rows\": []}\n");
        repository.File("docs/axKit/workflow-record.json", "{\"goals\": []}\n");
        repository.File("docs/axKit/nvda-test-record.md", "# The NVDA test record\n");
        repository.File(Owed, File(One + ",\r\n" + Two + "\r\n", ""));
        Assert.Contains("Not compared: git gives no commit here", TrackingScriptRun.Run(repository, "owed.ps1", "-Check").Printed, StringComparison.Ordinal);
        foreach (var words in new string[][] { ["init", "--quiet"], ["add", "--all"], ["commit", "--quiet", "-m", "one"] })
        {
            Assert.Equal(0, Start("git", ["-C", repository.Path, "-c", "user.name=test", "-c", "user.email=test", .. words]).ExitCode);
        }

        // Taken out by hand, one or all of them.
        repository.File(Owed, File(Two + "\r\n", ""));
        var one = TrackingScriptRun.Run(repository, "owed.ps1", "-Check");
        Assert.Equal(1, one.ExitCode);
        Assert.Contains("an entry is gone and nothing says that it was done", one.Printed, StringComparison.Ordinal);
        Assert.Contains("hearing: the first sentence", one.Printed, StringComparison.Ordinal);
        repository.File(Owed, File("", ""));
        Assert.Equal(1, TrackingScriptRun.Run(repository, "owed.ps1", "-Check").ExitCode);

        // Done and changed through the tool.
        repository.File(Owed, File(One + ",\r\n" + Two + "\r\n", ""));
        Assert.Equal(0, TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "first").ExitCode);
        Assert.Equal(0, TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "second", "-Words", "the second, mended").ExitCode);
        var after = TrackingScriptRun.Run(repository, "owed.ps1", "-Check");
        Assert.True(after.ExitCode == 0, after.Printed + after.Error);
        Assert.Matches("\"\\d{4}-\\d{2}-\\d{2}, done: hearing: the first sentence\",\\s+\"\\d{4}-\\d{2}-\\d{2}, changed: live: the second sentence\"", TrackingScriptRun.Text(repository, Owed));
    }
}

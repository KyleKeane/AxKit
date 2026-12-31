using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The checklist of a release (<c>tools/release-steps.ps1</c>), run by Windows PowerShell in a repository of the
/// test's own with copies of the script, <c>docs/axKit/process.json</c> and the empty record: a step recorded shows
/// done; <c>-Check</c> fails while a step owed before release.ps1 goes on is not recorded, and once more when a commit
/// changes a file under src after the record (a document's commit does not); a step the moment does not have, a step
/// no person records and an empty <c>-How</c> are refused; <c>-Summary</c> names a step owed after the tag. And, on the
/// real files, every step of the moment done by hand has its record, and release.ps1 refuses through <c>-Check</c>.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "release-checklist")]
public sealed class ReleaseStepsScriptTests
{
    private const string RecordFile = "docs/axKit/release-record.json";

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

    /// <summary>A repository whose first commit holds the script, its helper, the procedure, the empty record, a file under src and a document.</summary>
    private static TempFolder Repository()
    {
        var repository = new TempFolder("release-steps");
        Assert.Equal(0, Git(repository.Path, "init", "-q").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        Git(repository.Path, "config", "core.autocrlf", "false");
        var root = SourceTexts.RepositoryRoot();
        foreach (var name in new[] { "tools/release-steps.ps1", "tools/ordinal.ps1", "docs/axKit/process.json", RecordFile })
        {
            repository.File(name, File.ReadAllText(Path.Combine(root, name.Replace('/', Path.DirectorySeparatorChar))));
        }
        repository.File("src/App/A.cs", "class A {}\n");
        repository.File("docs/notes.md", "notes\n");
        Commit(repository, "The first commit");
        return repository;
    }

    private static void Commit(TempFolder repository, string message)
    {
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", message).ExitCode);
    }

    private static ProcessResult Steps(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "release-steps.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "release-steps.ps1 did not end");
        return result;
    }

    private static ProcessResult Record(TempFolder repository, string step, string how)
    {
        var result = Steps(repository, "-Version", "6.1.0", "-Done", step, "-How", how);
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        return result;
    }

    private static string Text(TempFolder repository, string name) =>
        File.ReadAllText(Path.Combine(repository.Path, name.Replace('/', Path.DirectorySeparatorChar)));

    [Fact]
    public void A_step_recorded_shows_done_with_its_day_its_commit_and_what_was_seen()
    {
        using var repository = Repository();
        var head = Git(repository.Path, "rev-parse", "HEAD").Printed.Trim();

        var recorded = Steps(repository, "-Version", "6.1.0", "-Name", "Ember", "-Done", "audit", "-How", "Read every change since 6.0.0; nothing found.");
        var page = Steps(repository, "-Version", "6.1.0");

        Assert.True(recorded.ExitCode == 0, recorded.Printed + recorded.Error);
        Assert.Contains("Recorded: release 6.1.0 Ember, the step audit", recorded.Printed);
        var record = Text(repository, RecordFile);
        Assert.Contains($"\"commit\": \"{head}\"", record);
        Assert.Contains("\"name\": \"Ember\"", record);
        Assert.True(page.ExitCode == 0, page.Printed + page.Error);
        Assert.Contains("# The checklist of release 6.1.0 Ember", page.Printed);
        Assert.Matches(@"1\. audit: done \d{4}-\d{2}-\d{2}: Read every change since 6\.0\.0; nothing found\.", page.Printed);
        Assert.Contains("2. window-checks: held by release.ps1.", page.Printed);
        Assert.Contains("4. open-work: owed. When it is done: tools\\release-steps.ps1 -Version 6.1.0 -Done open-work", page.Printed);
        Assert.Contains("store: owed, after the tag.", page.Printed);

        // A second record of the same step takes the place of the first.
        Record(repository, "audit", "A second look.");
        Assert.Single(Regex.Matches(Text(repository, RecordFile), "\"step\": \"audit\""));
        Assert.Contains("audit: done", Steps(repository, "-Version", "6.1.0").Printed);
        Assert.Contains("A second look.", Steps(repository, "-Version", "6.1.0").Printed);
    }

    [Fact]
    public void Check_fails_while_a_step_owed_before_the_release_is_not_recorded_and_names_it()
    {
        using var repository = Repository();
        Record(repository, "audit", "Read.");
        Record(repository, "open-work", "Swept.");
        Record(repository, "planted-faults", "Every fault planted; each check failed on its own.");
        Record(repository, "friction-review", "Every kind with entries given its verdict.");
        Record(repository, "reflection", "Told; his answer is on the list.");

        var owed = Steps(repository, "-Version", "6.1.0", "-Check");
        Record(repository, "new-app-check", "The new-app script's app built and passed.");
        var current = Steps(repository, "-Version", "6.1.0", "-Check");

        Assert.Equal(1, owed.ExitCode);
        Assert.Contains("new-app-check: owed. When it is done: tools\\release-steps.ps1 -Version 6.1.0 -Done new-app-check", owed.Printed);
        Assert.DoesNotContain("audit: owed", owed.Printed);
        Assert.Contains("1 of 6 step(s) owed", owed.Printed);
        // The Store's step comes after the tag and does not hold the release.
        Assert.True(current.ExitCode == 0, current.Printed + current.Error);
        Assert.Contains("every step owed before release.ps1 goes on is recorded and current", current.Printed);
    }

    [Fact]
    public void A_commit_under_src_after_the_record_makes_it_owed_again_and_a_document_does_not()
    {
        using var repository = Repository();
        Record(repository, "audit", "Read.");
        Record(repository, "open-work", "Swept.");
        Record(repository, "planted-faults", "Planted.");
        Record(repository, "friction-review", "Reviewed.");
        Record(repository, "reflection", "Told.");
        Record(repository, "new-app-check", "Passed.");
        Commit(repository, "The record");

        repository.File("docs/notes.md", "notes, more of them\n");
        repository.File("src/App/notes.md", "a notes file under src\n");
        Commit(repository, "Documents");
        var afterDocuments = Steps(repository, "-Version", "6.1.0", "-Check");

        repository.File("src/App/A.cs", "class A { int b; }\n");
        Commit(repository, "Code");
        var afterCode = Steps(repository, "-Version", "6.1.0", "-Check");

        Assert.True(afterDocuments.ExitCode == 0, afterDocuments.Printed + afterDocuments.Error);
        Assert.Equal(1, afterCode.ExitCode);
        Assert.Contains("audit: owed again: src changed after it was recorded (1 commit, the newest", afterCode.Printed);
        Assert.Contains("reflection: owed again", afterCode.Printed);
        Assert.Contains("6 of 6 step(s) owed", afterCode.Printed);

        // Recorded again on the new commit, the step is current once more.
        Record(repository, "audit", "Read again.");
        var again = Steps(repository, "-Version", "6.1.0", "-Check");
        Assert.Equal(1, again.ExitCode);
        Assert.DoesNotContain("audit:", again.Printed);
        Assert.Contains("5 of 6 step(s) owed", again.Printed);
    }

    [Fact]
    public void An_unknown_step_a_step_no_person_records_an_empty_how_and_uncommitted_code_are_refused()
    {
        using var repository = Repository();
        var before = Text(repository, RecordFile);

        var unknown = Steps(repository, "-Version", "6.1.0", "-Done", "no-such-step", "-How", "Done.");
        var held = Steps(repository, "-Version", "6.1.0", "-Done", "window-checks", "-How", "Done.");
        var withoutHow = Steps(repository, "-Version", "6.1.0", "-Done", "audit");
        var blankHow = Steps(repository, "-Version", "6.1.0", "-Done", "audit", "-How", "   ");
        repository.File("src/App/A.cs", "class A { int c; }\n");
        var uncommitted = Steps(repository, "-Version", "6.1.0", "-Done", "audit", "-How", "Read.");

        Assert.Equal(2, unknown.ExitCode);
        Assert.Contains("has no step 'no-such-step'", unknown.Printed);
        Assert.Equal(2, held.ExitCode);
        Assert.Contains("the step window-checks is not recorded by hand", held.Printed);
        Assert.Equal(2, withoutHow.ExitCode);
        Assert.Contains("-How is empty", withoutHow.Printed);
        Assert.Equal(2, blankHow.ExitCode);
        Assert.Contains("-How is empty", blankHow.Printed);
        Assert.Equal(2, uncommitted.ExitCode);
        Assert.Contains("src holds 1 change(s) not committed", uncommitted.Printed);
        Assert.Equal(before, Text(repository, RecordFile));
    }

    [Fact]
    public void Summary_names_a_step_owed_after_the_tag()
    {
        using var repository = Repository();

        var empty = Steps(repository, "-Summary");
        Record(repository, "audit", "Read.");
        Commit(repository, "The record");
        var inHand = Steps(repository, "-Summary");
        Assert.Equal(0, Git(repository.Path, "tag", "v6.1.0").ExitCode);
        var owed = Steps(repository, "-Summary");
        Record(repository, "store", "Submitted; certification passed.");
        var done = Steps(repository, "-Summary");

        Assert.True(empty.ExitCode == 0, empty.Printed + empty.Error);
        Assert.Equal("release steps: the record holds no release yet: ok", empty.Printed.Trim());
        Assert.Equal(0, inHand.ExitCode);
        Assert.Contains("release 6.1.0 is in hand, not tagged yet", inHand.Printed);
        Assert.EndsWith(": ok", inHand.Printed.Trim());
        Assert.Equal(1, owed.ExitCode);
        Assert.StartsWith("release steps: release 6.1.0: the step store is not recorded", owed.Printed.Trim());
        Assert.Equal(0, done.ExitCode);
        Assert.Equal("release steps: release 6.1.0: every step after the tag is recorded: ok", done.Printed.Trim());
    }

    [Fact]
    public void Without_a_version_the_page_is_of_the_changelog_section_not_yet_tagged()
    {
        using var repository = Repository();
        repository.File("CHANGELOG.md", "# Changelog\n\n## Unreleased\n\n## 6.1.0 Ember\n\n- axKit: a line.\n\n## 6.0.0 Ash\n\n- axKit: a line.\n");
        Commit(repository, "The changelog");

        var inHand = Steps(repository);
        Assert.Equal(0, Git(repository.Path, "tag", "v6.1.0").ExitCode);
        var released = Steps(repository);

        Assert.True(inHand.ExitCode == 0, inHand.Printed + inHand.Error);
        Assert.Contains("# The checklist of release 6.1.0 Ember", inHand.Printed);
        Assert.Equal(2, released.ExitCode);
        Assert.Contains("Which release is in hand cannot be told", released.Printed);
        Assert.Contains("6.1.0, is released", released.Printed);
    }

    [Fact]
    public void Every_step_of_the_release_moment_done_by_hand_has_its_record()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "process.json")));
        var moment = document.RootElement.GetProperty("moments").EnumerateArray().Single(m => m.GetProperty("id").GetString() == "release");
        var kinds = new List<string>();
        foreach (var step in moment.GetProperty("steps").EnumerateArray())
        {
            var id = step.GetProperty("id").GetString();
            Assert.True(step.TryGetProperty("record", out var record), $"The step {id} of the moment release has no field record.");
            var kind = record.GetString() ?? string.Empty;
            Assert.Contains(kind, new[] { string.Empty, "before", "after" });
            if (Regex.IsMatch(step.GetProperty("enforced").GetString() ?? string.Empty, @"\bby hand\b"))
            {
                Assert.True(kind.Length > 0, $"The step {id} is done by hand and has no record.");
            }
            kinds.Add(kind);
        }
        Assert.Contains("before", kinds);
        Assert.Contains("after", kinds);
    }

    /// <summary>The scaffold's check runs before each release, never at a push (the maintainer, 2026-12-30): a step of the release moment, recorded by hand, and its row of rules.json says the release runs it.</summary>
    [Fact]
    public void The_scaffolds_check_is_a_step_of_the_release_and_of_no_push()
    {
        var root = SourceTexts.RepositoryRoot();
        using var process = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "docs", "axKit", "process.json")));
        var steps = process.RootElement.GetProperty("moments").EnumerateArray()
            .SelectMany(moment => moment.GetProperty("steps").EnumerateArray(), (moment, step) => (Moment: moment.GetProperty("id").GetString(), Step: step))
            .Where(pair => pair.Step.GetProperty("script").GetString() == "tools/check-new-app.ps1")
            .ToList();
        var only = Assert.Single(steps);
        Assert.Equal("release", only.Moment);
        Assert.Equal("new-app-check", only.Step.GetProperty("id").GetString());
        Assert.Equal("before", only.Step.GetProperty("record").GetString());

        using var rules = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "docs", "axKit", "rules.json")));
        var row = Assert.Single(
            rules.RootElement.GetProperty("rules").EnumerateArray()
                .SelectMany(rule => rule.TryGetProperty("others", out var others) ? others.EnumerateArray().ToList() : []),
            other => other.GetProperty("name").GetString() == "tools/check-new-app.ps1");
        Assert.Equal("release", row.GetProperty("when").GetString());

        foreach (var push in new[] { "tools/push-check.ps1", "tools/hooks/pre-push", "tools/pages.ps1" })
        {
            Assert.DoesNotContain("check-new-app", File.ReadAllText(Path.Combine(root, push.Replace('/', Path.DirectorySeparatorChar))), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Release_ps1_refuses_through_the_check_of_the_checklist_in_the_release_and_its_rehearsal()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "release.ps1"));

        Assert.Contains("function Get-ReleaseStepProblem", script);
        Assert.Contains(@"& (Join-Path $root 'tools\release-steps.ps1') -Version $ofVersion -Check", script);
        Assert.Matches(@"Write-Check '[^']*' \(Get-ReleaseStepProblem \$rehearsed\)", script);
        Assert.Contains("Stop-OnProblem (Get-ReleaseStepProblem $Version)", script);
    }
}

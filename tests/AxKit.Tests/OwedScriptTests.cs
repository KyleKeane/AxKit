using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/owed.ps1</c> add, change and done, on a small <c>owed.json</c> of the test's own: one entry is written as
/// text with every other byte kept, and what the file's check refuses (a kind off the list, a script that is not
/// there, words that hold in none or in several entries) is refused first. And the page, in a git repository of the
/// test's own: a hearing heard by a script leaves only while the script has not changed since its pass with NVDA.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class OwedScriptTests
{
    private const string Head = "{\r\n  \"about\": \"A sentence.\",\r\n  \"owed\": [\r\n";
    private const string Tail = "  ]\r\n}\r\n";
    private const string One = "    \"hearing: the first sentence, said \\\"so\\\"\"";
    private const string Two = "    \"live: the second sentence\"";

    private static TempFolder Repository()
    {
        var repository = TrackingScriptRun.Repository("owed-script", "owed.ps1");
        repository.File("docs/axKit/owed.json", Head + One + ",\r\n" + Two + "\r\n" + Tail);
        return repository;
    }

    [Fact]
    public void Add_appends_one_entry_with_its_kind_and_keeps_every_other_byte()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "window", "-Words", "a window script of \"quotes\" and a back\\slash");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("owed: added window: a window script of \"quotes\" and a back\\slash (3 entries).", result.Printed, StringComparison.Ordinal);
        var added = "    \"window: a window script of \\\"quotes\\\" and a back\\\\slash\"";
        Assert.Equal(Head + One + ",\r\n" + Two + ",\r\n" + added + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    [Fact]
    public void Add_refuses_a_kind_off_the_list_a_script_that_is_not_there_and_an_entry_already_written()
    {
        using var repository = Repository();
        var before = TrackingScriptRun.Text(repository, "docs/axKit/owed.json");

        var kind = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "test", "-Words", "a sentence");
        Assert.Equal(1, kind.ExitCode);
        Assert.Contains("-Type must be hearing, live or window", kind.Printed, StringComparison.Ordinal);

        var script = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "hearing", "-Words", "a sentence (heard by tests/scripts/axX/none.txt)");
        Assert.Equal(1, script.ExitCode);
        Assert.Contains("names the script tests/scripts/axX/none.txt, which is not there", script.Printed, StringComparison.Ordinal);

        var twice = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "live", "-Words", "the second sentence");
        Assert.Equal(1, twice.ExitCode);
        Assert.Contains("an entry of these words is already there", twice.Printed, StringComparison.Ordinal);

        Assert.Equal(before, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    [Fact]
    public void Change_rewrites_the_one_entry_that_holds_the_words_and_keeps_its_kind_without_a_type()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "SECOND", "-Words", "the second sentence, now longer");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("owed: changed live: the second sentence, now longer (2 entries).", result.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + One + ",\r\n    \"live: the second sentence, now longer\"\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    [Fact]
    public void Change_and_add_do_not_write_the_kind_a_second_time_when_the_words_start_with_it()
    {
        using var repository = Repository();

        var changed = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "second", "-Words", "live: the second, once");
        Assert.Equal(0, changed.ExitCode);
        Assert.Contains("owed: changed live: the second, once (2 entries).", changed.Printed, StringComparison.Ordinal);

        var added = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "window", "-Words", "window: a third, once");
        Assert.Equal(0, added.ExitCode);
        Assert.Contains("owed: added window: a third, once (3 entries).", added.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("live: live:", TrackingScriptRun.Text(repository, "docs/axKit/owed.json"), StringComparison.Ordinal);
        Assert.DoesNotContain("window: window:", TrackingScriptRun.Text(repository, "docs/axKit/owed.json"), StringComparison.Ordinal);
    }

    [Fact]
    public void Change_with_append_adds_words_at_the_end_before_a_heard_by_and_goes_with_change_alone()
    {
        using var repository = Repository();
        repository.File("tests/scripts/axX/01-said.txt", "# Workflow: Say it\n");
        Assert.Equal(0, TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "first", "-Words", "the first sentence (heard by tests/scripts/axX/01-said.txt)").ExitCode);

        var heard = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "first", "-Append", ", said twice");
        Assert.Equal(0, heard.ExitCode);
        var plain = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "second", "-Append", "(no script can hear it: a real program)");
        Assert.Equal(0, plain.ExitCode);
        Assert.Equal(Head + "    \"hearing: the first sentence, said twice (heard by tests/scripts/axX/01-said.txt)\",\r\n"
            + "    \"live: the second sentence (no script can hear it: a real program)\"\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));

        var before = TrackingScriptRun.Text(repository, "docs/axKit/owed.json");
        var withWords = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "second", "-Words", "a sentence", "-Append", "more");
        Assert.Equal(1, withWords.ExitCode);
        Assert.Contains("owed: -Append goes with change alone, in place of -Words.", withWords.Printed, StringComparison.Ordinal);
        var added = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "live", "-Append", "more");
        Assert.Equal(1, added.ExitCode);
        Assert.Equal(before, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    [Fact]
    public void Done_takes_out_the_one_entry_and_refuses_words_that_hold_in_none_or_in_several()
    {
        using var repository = Repository();

        var none = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "nothing like it");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("owed: no entry holds 'nothing like it'.", none.Printed, StringComparison.Ordinal);

        var several = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "sentence");
        Assert.Equal(1, several.ExitCode);
        Assert.Contains("owed: 2 entries hold 'sentence', say more of its words or give -Line:", several.Printed, StringComparison.Ordinal);
        Assert.Contains("  line 4: hearing: the first sentence", several.Printed, StringComparison.Ordinal);
        Assert.Contains("  line 5: live: the second sentence", several.Printed, StringComparison.Ordinal);

        var wrongLine = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "first", "-Line", "5");
        Assert.Equal(1, wrongLine.ExitCode);
        Assert.Contains("owed: no entry holds 'first' at line 5.", wrongLine.Printed, StringComparison.Ordinal);

        var byLine = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Line", "5", "-Words", "the second, by its line");
        Assert.Equal(0, byLine.ExitCode);
        Assert.Contains("owed: changed live: the second, by its line (2 entries).", byLine.Printed, StringComparison.Ordinal);

        var result = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "first");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("owed: taken out, done hearing: the first sentence, said \"so\" (1 entries).", result.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + "    \"live: the second, by its line\"\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    private const string HeardScript = "tests/nvda-scripts/axX-said.txt";

    private static ProcessResult Git(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository.Path }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        return result;
    }

    private static void Commit(TempFolder repository, string message)
    {
        Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository, "commit", "-q", "-m", message).ExitCode);
    }

    /// <summary>The workflow record with the script's one check passed with NVDA at the commit given.</summary>
    private static void RecordPass(TempFolder repository, string commit) =>
        repository.File("docs/axKit/workflow-record.json", "{\"goals\": [{\"workflow\": \"Hear it\", \"goal\": \"Hear the sentence\", \"script\": \""
            + HeardScript + "\", \"tiers\": {\"nvda\": {\"last\": {\"result\": \"passed\", \"version\": \"6.0.0\", \"commit\": \"" + commit
            + "\", \"date\": \"2026-12-22\"}}}}]}\n");

    [Fact]
    public void A_heard_entry_leaves_only_while_its_script_has_not_changed_since_its_pass_with_NVDA()
    {
        using var repository = TrackingScriptRun.Repository("owed-leave", "owed.ps1");
        Assert.Equal(0, Git(repository, "init", "-q").ExitCode);
        Git(repository, "config", "user.name", "test");
        Git(repository, "config", "user.email", "test");
        Git(repository, "config", "core.autocrlf", "false");
        repository.File("docs/axKit/cases.json", "{\"rows\": []}\n");
        repository.File("docs/axKit/nvda-test-record.md", "# The NVDA test record\n");
        repository.File("docs/axKit/owed.json", Head + "    \"hearing: the sentence said (heard by " + HeardScript + ")\"\r\n" + Tail);
        repository.File(HeardScript, "# Workflow: Hear it\n# Class: refinement\n\n# Check: Hear the sentence\nexpect spoken said\n");
        RecordPass(repository, "0");
        Commit(repository, "The script");
        var first = Git(repository, "rev-parse", "--short", "HEAD").Printed.Trim();

        // A pass at the script's commit, recorded in a commit of the record alone: heard.
        RecordPass(repository, first);
        Commit(repository, "The pass recorded");
        var heard = TrackingScriptRun.Run(repository, "owed.ps1");
        Assert.True(heard.ExitCode == 0, heard.Printed + heard.Error);
        Assert.Contains($"- the sentence said. Heard: `{HeardScript}` passed with NVDA at {first}.", heard.Printed, StringComparison.Ordinal);

        // The script changed and not committed: the pass no longer counts.
        repository.File(HeardScript, "# Workflow: Hear it\n# Class: refinement\n\n# Check: Hear the sentence\nexpect spoken said, and more\n");
        var unsaved = TrackingScriptRun.Run(repository, "owed.ps1");
        Assert.Contains($"- the sentence said (leaves when `{HeardScript}` has passed with NVDA again: it changed after its pass and is not committed).", unsaved.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("Heard:", unsaved.Printed, StringComparison.Ordinal);

        // Committed after the pass: still owed, with the commit that changed it.
        Commit(repository, "The script mended");
        var mended = Git(repository, "rev-parse", "--short", "HEAD").Printed.Trim();
        var after = TrackingScriptRun.Run(repository, "owed.ps1");
        Assert.Contains($"- the sentence said (leaves when `{HeardScript}` has passed with NVDA again: it changed at {mended}, after its pass at {first}).", after.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("Heard:", after.Printed, StringComparison.Ordinal);

        // A pass at the change: heard again.
        RecordPass(repository, mended);
        var again = TrackingScriptRun.Run(repository, "owed.ps1");
        Assert.Contains($"- the sentence said. Heard: `{HeardScript}` passed with NVDA at {mended}.", again.Printed, StringComparison.Ordinal);

        // A pass at a commit git does not know rules out no change: the entry stays.
        RecordPass(repository, "abcdef1");
        var unknown = TrackingScriptRun.Run(repository, "owed.ps1");
        Assert.Contains($"- the sentence said (leaves when `{HeardScript}` has passed with NVDA again: its pass at abcdef1 is a commit git does not know here).", unknown.Printed, StringComparison.Ordinal);
    }
}

using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/proposals.ps1</c>, on a small repository and a small folder of proposals of the test's own: the open ones
/// are listed with what holds each, the stale ones are named, and apply makes one replace.ps1 call a file, writes
/// nothing when one pair does not hold and marks the proposal applied only after it was.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class ProposalsScriptTests
{
    private static TempFolder Repository()
    {
        var repository = TrackingScriptRun.Repository("proposals-script", "proposals.ps1", "replace.ps1", "work-folders.ps1");
        repository.File("a.txt", "one\r\ntwo\r\nthree\r\n");
        repository.File("sub/b.json", "{\n  \"timeout\": 15,\n  \"x\": 1\n}\n");
        Proposal(repository, "p-a", "a.txt", "a.txt", "two\\nthree", "TWO\\nTHREE");
        return repository;
    }

    private static string Meta(string target, string how) =>
        "{ \"target\": \"" + target + "\", \"why\": \"a reason\", \"item\": \"an item\", \"test\": \"a test\", " + how + " }";

    /// <summary>A proposal of one pair, the pairs file written by hand as JSON.</summary>
    private static void Proposal(TempFolder repository, string name, string target, string file, string old, string replacement)
    {
        repository.File("proposals/" + name + "/proposal.json", Meta(target, "\"pairs\": \"pairs.json\""));
        repository.File("proposals/" + name + "/pairs.json", "[ { \"file\": \"" + file + "\", \"old\": \"" + old + "\", \"new\": \"" + replacement + "\" } ]");
    }

    private static ProcessResult Run(TempFolder repository, params string[] arguments) =>
        TrackingScriptRun.Run(repository, "proposals.ps1", arguments.Concat(["-Folder", Path.Combine(repository.Path, "proposals")]).ToArray());

    [Fact]
    public void List_prints_the_open_proposals_with_their_item_and_test_and_names_a_broken_one()
    {
        using var repository = Repository();
        repository.File("proposals/p-done/proposal.json", Meta("a.txt", "\"pairs\": \"pairs.json\""));
        repository.File("proposals/p-done/applied.json", "{}");
        repository.File("proposals/skills/x/SKILL.md", "a skill");

        var result = Run(repository, "-List");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("proposals: 1 open in", result.Printed, StringComparison.Ordinal);
        Assert.Contains("p-a  target: a.txt  item: an item  test: a test", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("p-done", result.Printed, StringComparison.Ordinal);
        Assert.Contains("not in this form (no proposal.json): skills", result.Printed, StringComparison.Ordinal);

        repository.File("proposals/p-bad/proposal.json", "{ \"target\": \"a.txt\", \"why\": \"w\", \"item\": \"i\" }");
        var broken = Run(repository, "-List");
        Assert.Equal(1, broken.ExitCode);
        Assert.Contains("p-bad  BROKEN: no test; it holds one of \"pairs\", \"whole\" or \"files\"", broken.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Stale_names_a_pair_whose_old_text_is_gone_and_a_new_file_already_there()
    {
        using var repository = Repository();
        Assert.Equal(0, Run(repository, "-Stale").ExitCode);

        Proposal(repository, "p-gone", "a.txt", "a.txt", "not in the file", "x");
        repository.File("proposals/p-whole/proposal.json", Meta("a.txt", "\"whole\": \"new.txt\""));
        repository.File("proposals/p-whole/new.txt", "the whole new file");

        var result = Run(repository, "-Stale");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("p-gone  stale:", result.Printed, StringComparison.Ordinal);
        Assert.Contains("a.txt: old text not found: not in the file", result.Printed, StringComparison.Ordinal);
        Assert.Contains("p-whole  stale:", result.Printed, StringComparison.Ordinal);
        Assert.Contains("a.txt is there already", result.Printed, StringComparison.Ordinal);
        Assert.Contains("2 of 3 open stale or broken.", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Apply_makes_the_replacements_keeps_the_line_ends_and_marks_the_proposal_applied_once()
    {
        using var repository = Repository();
        // Two files in one proposal: one call each.
        repository.File("proposals/p-two/proposal.json", Meta("a.txt and sub/b.json", "\"pairs\": \"pairs.json\""));
        repository.File("proposals/p-two/pairs.json",
            "[ { \"file\": \"a.txt\", \"old\": \"one\", \"new\": \"ONE\" }, { \"file\": \"sub/b.json\", \"old\": \"15,\\n  \\\"x\\\"\", \"new\": \"30,\\n  \\\"x\\\"\" } ]");

        var result = Run(repository, "apply", "p-two");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("p-two applied to 2 file(s).", result.Printed, StringComparison.Ordinal);
        Assert.Equal("ONE\r\ntwo\r\nthree\r\n", TrackingScriptRun.Text(repository, "a.txt"));
        Assert.Equal("{\n  \"timeout\": 30,\n  \"x\": 1\n}\n", TrackingScriptRun.Text(repository, "sub/b.json"));
        Assert.True(File.Exists(Path.Combine(repository.Path, "proposals", "p-two", "applied.json")));

        var again = Run(repository, "apply", "p-two");
        Assert.Equal(1, again.ExitCode);
        Assert.Contains("p-two was applied already.", again.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Apply_of_a_stale_proposal_writes_nothing_and_leaves_it_open()
    {
        using var repository = Repository();
        repository.File("proposals/p-half/proposal.json", Meta("a.txt and sub/b.json", "\"pairs\": \"pairs.json\""));
        repository.File("proposals/p-half/pairs.json",
            "[ { \"file\": \"a.txt\", \"old\": \"one\", \"new\": \"ONE\" }, { \"file\": \"sub/b.json\", \"old\": \"missing words\", \"new\": \"x\" } ]");

        var result = Run(repository, "apply", "p-half");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("p-half is stale, nothing written:", result.Printed, StringComparison.Ordinal);
        Assert.Equal("one\r\ntwo\r\nthree\r\n", TrackingScriptRun.Text(repository, "a.txt"));
        Assert.False(File.Exists(Path.Combine(repository.Path, "proposals", "p-half", "applied.json")));
    }

    [Fact]
    public void Apply_of_a_whole_file_puts_it_at_the_target_and_refuses_a_target_that_is_there()
    {
        using var repository = Repository();
        repository.File("proposals/p-new/proposal.json", Meta("tools/hooks/new.ps1", "\"whole\": \"new.ps1\""));
        repository.File("proposals/p-new/new.ps1", "# the new file\n");

        var result = Run(repository, "apply", "p-new");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Equal("# the new file\n", TrackingScriptRun.Text(repository, "tools/hooks/new.ps1"));

        // Several new files, each at its own target, and no target of the proposal's own.
        repository.File("proposals/p-many/proposal.json",
            "{ \"why\": \"w\", \"item\": \"i\", \"test\": \"t\", \"files\": [ { \"file\": \"one.md\", \"target\": \".claude/agents/one.md\" }, { \"file\": \"two.md\", \"target\": \".claude/agents/two.md\" } ] }");
        repository.File("proposals/p-many/one.md", "first\n");
        repository.File("proposals/p-many/two.md", "second\n");
        Assert.Contains("target: .claude/agents/one.md, .claude/agents/two.md", Run(repository, "-List").Printed, StringComparison.Ordinal);
        Assert.Equal(0, Run(repository, "apply", "p-many").ExitCode);
        Assert.Equal("second\n", TrackingScriptRun.Text(repository, ".claude/agents/two.md"));

        repository.File("proposals/p-there/proposal.json", Meta("a.txt", "\"whole\": \"new.ps1\""));
        repository.File("proposals/p-there/new.ps1", "# other\n");
        var refused = Run(repository, "apply", "p-there");
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("a.txt is there already", refused.Printed, StringComparison.Ordinal);
        Assert.Equal("one\r\ntwo\r\nthree\r\n", TrackingScriptRun.Text(repository, "a.txt"));
    }

    private const string Management = "axkit-management/.process/proposals/";

    private const string Work = "temp/axkit-work/proposals/";

    /// <summary>
    /// A run without -Folder: the checkout is the folder "repo" of the test's own, so that the management folder is
    /// beside it, and the script's temporary folder is "temp", so that no folder of this computer is read.
    /// </summary>
    private static ProcessResult RunBoth(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        var temp = Path.Combine(repository.Path, "temp");
        Directory.CreateDirectory(temp);
        start.Environment["TEMP"] = temp;
        start.Environment["TMP"] = temp;
        string[] first = ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "proposals.ps1")];
        foreach (var argument in first.Concat(arguments).Concat(["-Repository", Path.Combine(repository.Path, "repo")]))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "proposals.ps1 did not end");
        return result;
    }

    /// <summary>A proposal of one new file, in one of the two folders.</summary>
    private static void NewFile(TempFolder repository, string folder, string name)
    {
        repository.File(folder + name + "/proposal.json", Meta(name + ".txt", "\"whole\": \"new.txt\""));
        repository.File(folder + name + "/new.txt", "from " + name + "\n");
    }

    [Fact]
    public void Without_a_folder_both_folders_are_read_and_a_proposal_of_the_work_folder_alone_is_listed_and_applied()
    {
        using var repository = Repository();
        repository.File("repo/a.txt", "one\n");
        NewFile(repository, Work, "p-work");

        var alone = RunBoth(repository, "-List");
        Assert.True(alone.ExitCode == 0, alone.Printed + alone.Error);
        Assert.Contains("p-work  target: p-work.txt", alone.Printed, StringComparison.Ordinal);

        NewFile(repository, Management, "p-kept");
        var listed = RunBoth(repository, "-List");
        Assert.Contains("proposals: 2 open in", listed.Printed, StringComparison.Ordinal);
        Assert.Contains("p-kept  target: p-kept.txt", listed.Printed, StringComparison.Ordinal);
        Assert.Contains(Path.Combine("axkit-management", ".process", "proposals"), listed.Printed, StringComparison.Ordinal);
        Assert.Contains(Path.Combine("axkit-work", "proposals"), listed.Printed, StringComparison.Ordinal);
        Assert.Contains("0 of 2 open stale or broken.", RunBoth(repository, "-Stale").Printed, StringComparison.Ordinal);

        var applied = RunBoth(repository, "apply", "p-work");
        Assert.True(applied.ExitCode == 0, applied.Printed + applied.Error);
        Assert.Contains(Path.Combine("axkit-work", "proposals"), applied.Printed, StringComparison.Ordinal);
        Assert.Equal("from p-work\n", TrackingScriptRun.Text(repository, "repo/p-work.txt"));
        Assert.True(File.Exists(Path.Combine(repository.Path, Work, "p-work", "applied.json")));
        Assert.Contains("proposals: 1 open in", RunBoth(repository, "-List").Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void One_name_in_both_folders_is_refused_by_name_and_a_folder_given_is_read_alone()
    {
        using var repository = Repository();
        repository.File("repo/a.txt", "one\n");
        NewFile(repository, Management, "p-same");
        NewFile(repository, Work, "p-same");

        foreach (string[] arguments in new string[][] { ["-List"], ["-Stale"], ["apply", "p-same"] })
        {
            var refused = RunBoth(repository, arguments);
            Assert.True(refused.ExitCode == 2, refused.Printed + refused.Error);
            Assert.Contains("refused, two proposals are named p-same", refused.Printed, StringComparison.Ordinal);
        }

        Assert.False(File.Exists(Path.Combine(repository.Path, "repo", "p-same.txt")));

        var one = RunBoth(repository, "-List", "-Folder", Path.Combine(repository.Path, Work));
        Assert.True(one.ExitCode == 0, one.Printed + one.Error);
        Assert.Contains("proposals: 1 open in", one.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_call_without_a_verb_or_a_switch_and_apply_without_a_name_are_usage_errors()
    {
        using var repository = Repository();

        Assert.Equal(2, Run(repository).ExitCode);
        Assert.Equal(2, Run(repository, "apply").ExitCode);
        Assert.Equal(1, Run(repository, "apply", "p-none").ExitCode);
    }
}

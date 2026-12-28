using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The prompt an agent is started with (<c>tools/brief.ps1</c>), run by Windows PowerShell in a repository of the
/// test's own with a folder of briefs of its own: a builder's prompt names its brief, the pushed commit its worktree
/// stands on, the section of the rules and the plain form of a command, and says first which model starts it; a
/// brief that is not there or names no model, and a commit not pushed, give no prompt; a reader's prompt names the
/// worktree and the commit it started from and says that nothing is changed.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class BriefScriptTests
{
    private const string Required = "Unit: u1\nItem: a thing\nClass: ordinary\nFiles: tools/brief.ps1, tools/siblings.ps1\nTests: the script's own\nDone when: it is built\nNot in this round: none\n";

    private const string Brief = "# Brief: a thing to build\n\n" + Required + "Model: Sonnet. Touches one file.\n\n## The report\n\nShort.\n";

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

    /// <summary>A repository whose one commit holds the script and its helper, with origin/main at that commit when <paramref name="pushed"/>.</summary>
    private static TempFolder Repository(bool pushed = true)
    {
        var repository = new TempFolder("brief-script");
        Assert.Equal(0, Git(repository.Path, "init", "-q", "-b", "main").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        Git(repository.Path, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var script in new[] { "brief.ps1", "siblings.ps1", "tracking-lines.ps1", "ordinal.ps1", "bring-record.ps1", "hand-back-record.ps1" })
        {
            repository.File("tools/" + script, File.ReadAllText(Path.Combine(tools, script)));
        }
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The first commit").ExitCode);
        if (pushed)
        {
            Assert.Equal(0, Git(repository.Path, "update-ref", "refs/remotes/origin/main", "HEAD").ExitCode);
        }

        return repository;
    }

    private static string Head(TempFolder repository) => Git(repository.Path, "rev-parse", "HEAD").Printed.Trim()[..8];

    private static ProcessResult Run(TempFolder repository, TempFolder briefs, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        var first = new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "brief.ps1") };
        foreach (var argument in first.Concat(arguments).Concat(["-Folder", briefs.Path, "-UnitsFolder", Path.Combine(briefs.Path, "units")]))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "brief.ps1 did not end");
        return result;
    }

    [Fact]
    public void A_builders_prompt_names_its_model_first_then_the_brief_the_pushed_commit_and_the_rules()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-a-thing.md", Brief);

        var result = Run(repository, briefs, "a-thing");

        Assert.Equal(0, result.ExitCode);
        // The two files of Files are in the repository, each named for the coordinator with what it is.
        Assert.Contains("# In Files, already in the repository: tools/brief.ps1: Prints the prompt an agent is started with", result.Printed, StringComparison.Ordinal);
        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n').Where(line => !line.StartsWith("# In Files, already in the repository: ", StringComparison.Ordinal)).ToArray();
        Assert.StartsWith("# For the Agent tool: a builder on the model sonnet, in a worktree of its own", lines[0], StringComparison.Ordinal);
        Assert.Equal(string.Empty, lines[1]);
        Assert.Contains(Path.Combine(briefs.Path, "brief-a-thing.md"), result.Printed, StringComparison.Ordinal);
        Assert.Contains($"Your worktree should stand on the commit {Head(repository)} of main", result.Printed, StringComparison.Ordinal);
        Assert.Contains("docs/axKit/working-process.md, section 3", result.Printed, StringComparison.Ordinal);
        Assert.Contains("is not tried again in any other form", result.Printed, StringComparison.Ordinal);
        Assert.Contains("the script alone in the command", result.Printed, StringComparison.Ordinal);
        Assert.Contains("never another whole project: .\\test.ps1 AxKit whole only where touches.ps1 gives that line", result.Printed, StringComparison.Ordinal);
        Assert.Contains("run only the scripts you wrote or changed, each once, by its file", result.Printed, StringComparison.Ordinal);
        Assert.Contains("never a folder and never another app's scripts", result.Printed, StringComparison.Ordinal);
        Assert.Contains("Do not commit", result.Printed, StringComparison.Ordinal);
        Assert.Contains("search tests\\nvda-scripts for its words", result.Printed, StringComparison.Ordinal);
        Assert.Contains("names the test classes that read that file's source", result.Printed, StringComparison.Ordinal);
        // The standing words the coordinator added by hand at every start, now the tool's own.
        Assert.Contains("The maintainer may be at this computer", result.Printed, StringComparison.Ordinal);
        Assert.Contains("no window on his desktop, no key sent, no sound, NVDA not started or stopped", result.Printed, StringComparison.Ordinal);
        Assert.Contains(".\\tools\\toolbox.ps1 -For builder prints them", result.Printed, StringComparison.Ordinal);
        // The brief has a section "The report" and states no length: its form is named, and no length.
        Assert.Contains("Your one report, as your last message, in the form of the brief's section \"The report\"", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain(" words, in the form", result.Printed, StringComparison.Ordinal);

        // The name is taken with its "brief-" and its ".md" too.
        Assert.Equal(result.Printed, Run(repository, briefs, "brief-a-thing.md").Printed);
    }

    [Fact]
    public void A_builders_prompt_takes_the_reports_length_and_the_window_scripts_the_brief_names()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-windows.md", "# Brief: windows\n\n" + Required + "Model: Opus.\n\nRun tests/scripts/axCalc/01-basics.txt and tests\\scripts\\axTask\\26-the-day.txt beside yours. Keep the log under 99 words.\n\n## The report\n\nUnder 300 words, as usual.\n\n## After\n\nUnder 7 words.\n");

        var result = Run(repository, briefs, "windows");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("and the ones your brief names (tests\\scripts\\axCalc\\01-basics.txt, tests\\scripts\\axTask\\26-the-day.txt), each once, by its file", result.Printed, StringComparison.Ordinal);
        // The length is the one of the section "The report" alone: not the 99 before it, not the 7 after it.
        Assert.Contains("Your one report, as your last message, under 300 words, in the form of the brief's section \"The report\"", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("under 99 words", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("under 7 words", result.Printed, StringComparison.Ordinal);

        // An "Under n words" with no section "The report" sets no length (the standing form, none stated).
        briefs.File("brief-loose.md", "# Brief: loose\n\n" + Required.Replace("Unit: u1", "Unit: loose", StringComparison.Ordinal) + "Model: Opus.\n\nThe report, under 300 words, as usual.\n");
        var loose = Run(repository, briefs, "loose");
        Assert.Equal(0, loose.ExitCode);
        Assert.Contains("Your one report, as your last message: what you built, file by file;", loose.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("300 words", loose.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_writers_prompt_has_a_writers_standing_words_and_a_builders_has_not()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        repository.File(".claude/agents/writer.md", "A writer.\n");
        briefs.File("brief-docs.md", Brief.Replace("Unit: u1", "Unit: docs", StringComparison.Ordinal) + "Type: writer\n");
        briefs.File("brief-code.md", Brief.Replace("Unit: u1", "Unit: code", StringComparison.Ordinal) + "Type: nobody\n");

        var writer = Run(repository, briefs, "docs");
        Assert.Equal(0, writer.ExitCode);
        Assert.StartsWith("# For the Agent tool: a writer on the model sonnet, in a worktree of its own, in the background, agent type writer;", writer.Printed, StringComparison.Ordinal);
        Assert.Contains("You are a writer for axKit", writer.Printed, StringComparison.Ordinal);
        Assert.Contains("You change documents and tables, never code", writer.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", writer.Printed, StringComparison.Ordinal);

        var builder = Run(repository, briefs, "code");
        Assert.Equal(0, builder.ExitCode);
        Assert.Contains("You are a builder for axKit", builder.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a writer", builder.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("never code", builder.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_heading_the_brief_names_after_a_files_path_that_the_file_lacks_is_said_for_the_coordinator()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        repository.File("docs/axKit/commands.md", "# Commands\n\n## The assistant's tools\n\nText.\n");
        briefs.File(
            "brief-headings.md",
            "# Brief: headings\n\n" + Required.Replace("Unit: u1", "Unit: headings", StringComparison.Ordinal).Replace("tools/siblings.ps1\n", "tools/siblings.ps1, docs/axKit/commands.md\n", StringComparison.Ordinal) +
            "Model: Opus.\n\nRead `docs/axKit/commands.md`, \"The assistant's tools\" and docs/axKit/commands.md, \"No such heading\", then docs/axKit/commands.md, `A paragraph that is not there`, and `tools/brief.ps1`, `tools/siblings.ps1`.\n");

        var result = Run(repository, briefs, "headings");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n').Where(line => !line.StartsWith("# In Files, already in the repository: ", StringComparison.Ordinal)).ToArray();
        Assert.Equal("# Not in the repository: docs/axKit/commands.md, heading No such heading", lines[1]);
        Assert.Equal("# Not in the repository: docs/axKit/commands.md, heading A paragraph that is not there", lines[2]);
        Assert.Equal(string.Empty, lines[3]);
        // The heading that is there, and a second path in backquotes, are no finding.
        Assert.DoesNotContain("heading The assistant's tools", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("heading tools/", result.Printed, StringComparison.Ordinal);
    }

    /// <summary>
    /// The names a brief gives that the repository lacks (2026-12-23: a test class DocMenus, a type, a base commit that
    /// were not there) are said for the coordinator under the first line, one line each, before the prompt; a name that
    /// is there is not, and nothing is refused.
    /// </summary>
    [Fact]
    public void A_builders_prompt_names_for_the_coordinator_the_paths_classes_and_commits_the_brief_gives_that_are_not_there()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        var head = Git(repository.Path, "rev-parse", "HEAD").Printed.Trim();
        briefs.File("brief-names.md", $"# Brief: names\n\n{Required}Model: Opus.\n\nChange tools/brief.ps1 and tools\\no-such.ps1. Run DocMenusTests. The base is commit deadbee0, and commit {head[..8]} is there.\n");

        var result = Run(repository, briefs, "names");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n').Where(line => !line.StartsWith("# In Files, already in the repository: ", StringComparison.Ordinal)).ToArray();
        Assert.StartsWith("# For the Agent tool: a builder on the model opus", lines[0], StringComparison.Ordinal);
        Assert.Equal(
            [
                "# Not in the repository: the path tools\\no-such.ps1 (new by the brief's own words, or mend the brief before the start).",
                "# Not in the repository: the test class DocMenusTests (new by the brief's own words, or mend the brief before the start).",
                "# Not in the repository: the commit deadbee0 (new by the brief's own words, or mend the brief before the start).",
            ],
            lines[1..4]);
        // After them the one path outside the brief's Files, and then the prompt.
        Assert.Equal("# Named in the brief, not in its Files: tools/no-such.ps1 (Brief: names)", lines[4]);
        Assert.Equal(string.Empty, lines[5]);
        Assert.DoesNotContain("Not in the repository: the path tools/brief.ps1", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("Not in the repository: the commit " + head[..8], result.Printed, StringComparison.Ordinal);
    }

    /// <summary>
    /// A path the brief names outside its Files line, which the line does not cover, is said for the coordinator (the
    /// slip of 2026-12-28: a file allowed in "Not in this round" and missing from Files, refused at the hand-back).
    /// </summary>
    [Fact]
    public void A_path_the_brief_names_that_its_Files_do_not_cover_is_said_for_the_coordinator_in_the_briefs_order()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        var required = Required
            .Replace("tools/siblings.ps1\n", "tools/siblings.ps1, docs/guide/**\n", StringComparison.Ordinal)
            .Replace("it is built", @"tools/named.ps1 and .\run.ps1 are changed; `tools/brief.ps1`, docs\guide\a\b.md and docs/axKit/owed.json too; %TEMP%\axkit-work\units\u1.json and ..\axkit-management\priorities\x.md are read", StringComparison.Ordinal)
            .Replace("Not in this round: none", "Not in this round: tools/left.ps1; tools/maybe.ps1 (change only if counting needs it).", StringComparison.Ordinal);
        briefs.File("brief-outside.md", "# Brief: outside\n\n" + required + "Model: Opus.\n\n## Why\n\ntools/left.ps1 and docs/why.md say so, and tools/named.ps1 again.\n");

        var result = Run(repository, briefs, "outside");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n');
        Assert.Equal(
            [
                "# Named in the brief, not in its Files: tools/named.ps1 (Done when)",
                "# Named in the brief, not in its Files: run.ps1 (Done when)",
                "# Named in the brief, not in its Files: tools/maybe.ps1 (Not in this round, allowed if)",
                "# Named in the brief, not in its Files: docs/why.md (Why)",
            ],
            lines.Where(line => line.StartsWith("# Named in the brief", StringComparison.Ordinal)));
        // Left out without an "if", covered by a pattern, or under %TEMP%: none is named.
        foreach (var none in new[] { "tools/left.ps1 (", "docs/guide/a/b.md (", "%TEMP%/axkit-work/units/u1.json (" })
        {
            Assert.DoesNotContain("not in its Files: " + none, result.Printed, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// DM-10.5 at the brief: a stand-in table of the development server and scripts that dot-source one another. A unit
    /// on test.ps1, or on a helper it dot-sources, loses run_tests and is for a builder of the coordinator's (contributor
    /// false); a script a tool starts with &amp; is not in its set; an unrelated script gives a line for its own tool and
    /// contributor true; a formula such as P/(P + r) names no path; an existing Files path is named with its synopsis.
    /// </summary>
    [Fact]
    public void A_unit_on_the_script_of_run_tests_or_a_helper_it_dot_sources_loses_the_tool_and_is_for_the_coordinators_builder()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        repository.File("docs/axKit/dev-mcp.json", """
            { "servers": { "dev": { "tools": [
              { "name": "run_tests", "kind": "script", "script": "test.ps1" },
              { "name": "hand_back", "kind": "script", "script": "tools/hand-back.ps1" },
              { "name": "show", "kind": "script", "script": "tools/show.ps1" },
              { "name": "read_brief", "kind": "brief", "script": null }
            ] } } }
            """);
        repository.File("test.ps1", "param()\n. (Join-Path $PSScriptRoot 'tools\\testhelp.ps1')\n");
        repository.File("tools/testhelp.ps1", "# a helper\n");
        repository.File("tools/hand-back.ps1", "param()\n& (Join-Path $PSScriptRoot 'other.ps1')\n");
        repository.File("tools/other.ps1", "# started with &\n");
        repository.File("tools/show.ps1", "<#\n.SYNOPSIS\n  Shows a thing.\n#>\n");
        repository.File("tools/unrelated.ps1", "# unrelated\n");

        string Unit(string name, string files, string doneWhen = "it is built")
        {
            briefs.File($"brief-{name}.md", "# Brief: x\n\n" + Required.Replace("Unit: u1", "Unit: " + name, StringComparison.Ordinal).Replace("Files: tools/brief.ps1, tools/siblings.ps1", "Files: " + files, StringComparison.Ordinal).Replace("it is built", doneWhen, StringComparison.Ordinal) + "Model: Sonnet.\n");
            var result = Run(repository, briefs, name);
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            return result.Printed;
        }

        bool Contributor(string name) => System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(briefs.Path, "units", name + ".json"))).RootElement.GetProperty("contributor").GetBoolean();

        const string Loses = "# Tools this unit loses on the development server (DM-4.5): ";
        const string ForCoordinator = "# For a builder of the coordinator's, never a contributor (DM-10.5)";

        var onTest = Unit("on-test", "test.ps1");
        Assert.Contains(Loses + "run_tests (test.ps1)", onTest, StringComparison.Ordinal);
        Assert.DoesNotContain(Loses + "hand_back", onTest, StringComparison.Ordinal);
        Assert.Contains(ForCoordinator, onTest, StringComparison.Ordinal);
        Assert.False(Contributor("on-test"));

        var onHelper = Unit("on-helper", "tools/testhelp.ps1");
        Assert.Contains(Loses + "run_tests (tools/testhelp.ps1)", onHelper, StringComparison.Ordinal);
        Assert.Contains(ForCoordinator, onHelper, StringComparison.Ordinal);
        Assert.False(Contributor("on-helper"));

        // A script hand-back.ps1 starts with & is not in its set, and an unrelated one is in none.
        var unrelated = Unit("on-unrelated", "tools/other.ps1, tools/unrelated.ps1");
        Assert.DoesNotContain(Loses, unrelated, StringComparison.Ordinal);
        Assert.DoesNotContain(ForCoordinator, unrelated, StringComparison.Ordinal);
        Assert.True(Contributor("on-unrelated"));

        // A tool that is neither run_tests nor hand_back: its line, and the unit stays a contributor's.
        var onShow = Unit("on-show", "tools/show.ps1", "P/(P + r) is the fraction");
        Assert.Contains(Loses + "show (tools/show.ps1)", onShow, StringComparison.Ordinal);
        Assert.DoesNotContain(ForCoordinator, onShow, StringComparison.Ordinal);
        Assert.True(Contributor("on-show"));
        Assert.DoesNotContain("P/", onShow.Replace("P/(P + r)", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.DoesNotContain("not in its Files: P/", onShow, StringComparison.Ordinal);
        Assert.Contains("# In Files, already in the repository: tools/show.ps1: Shows a thing.", onShow, StringComparison.Ordinal);
    }

    [Fact]
    public void Built_removes_a_brief_only_when_its_git_holds_it_as_it_is_and_names_a_brought_worktree_free()
    {
        using var repository = Repository();
        using var management = new TempFolder("brief-management");
        Assert.Equal(0, Git(management.Path, "init", "-q", "-b", "main").ExitCode);
        Git(management.Path, "config", "user.name", "test");
        Git(management.Path, "config", "user.email", "test");
        Git(management.Path, "config", "core.autocrlf", "false");
        management.File(".process/brief-done.md", Brief);
        management.File(".process/brief-changed.md", Brief);
        Assert.Equal(0, Git(management.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(management.Path, "commit", "-q", "-m", "Briefs").ExitCode);
        management.File(".process/brief-changed.md", Brief + "A line more.\n");
        management.File(".process/brief-new.md", Brief);
        var folder = Path.Combine(management.Path, ".process");

        ProcessResult Built(params string[] arguments)
        {
            var start = new ProcessStartInfo(SystemPrograms.PowerShell);
            foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "brief.ps1") }.Concat(arguments).Concat(["-Folder", folder]))
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.False(result.TimedOut, "brief.ps1 did not end");
            return result;
        }

        // Not committed, or changed since: kept, and said why.
        var fresh = Built("-Built", "new");
        Assert.Equal(1, fresh.ExitCode);
        Assert.Contains("Kept brief-new.md: its repository's git does not hold it.", fresh.Printed, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(folder, "brief-new.md")));
        var changed = Built("-Built", "brief-changed.md");
        Assert.Equal(1, changed.ExitCode);
        Assert.Contains("Kept brief-changed.md: it differs from what its repository's git holds.", changed.Printed, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(folder, "brief-changed.md")));
        Assert.Equal(2, Built("-Built", "not-there").ExitCode);

        // A worktree with work, not in the record of brings: not free to go.
        var worktree = Path.Combine(repository.Path, ".claude", "worktrees", "agent-one");
        Assert.Equal(0, Git(repository.Path, "worktree", "add", "-q", "-b", "worktree-agent-one", worktree).ExitCode);
        File.WriteAllText(Path.Combine(worktree, "work.txt"), "work\n");
        Assert.Equal(0, Git(worktree, "add", "-A").ExitCode);
        Assert.Equal(0, Git(worktree, "commit", "-q", "-m", "The work").ExitCode);
        var held = Built("-Built", "done", "-Worktree", "agent-one");
        Assert.Equal(0, held.ExitCode);
        Assert.Contains("Removed brief-done.md: git holds it as it was", held.Printed, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(folder, "brief-done.md")));
        Assert.Contains("Worktree agent-one (branch worktree-agent-one): not free to go: the record of brings does not hold it.", held.Printed, StringComparison.Ordinal);

        // Once the record holds it at the commit its branch stands on: free to go, and nothing removed.
        var head = Git(worktree, "rev-parse", "HEAD").Printed.Trim();
        var record = "{\n  \"about\": \"The brings.\",\n  \"brought\": [\n    {\"worktree\": \"agent-one\", \"stood\": \"x\", \"head\": \"" + head + "\", \"time\": \"2026-12-22T10:00:00+01:00\", \"item\": \"work\", \"settled\": \"here\"}\n  ]\n}\n";
        File.WriteAllText(Path.Combine(repository.Path, ".git", "axkit-brought.json"), record);
        Assert.Equal(0, Git(management.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(management.Path, "commit", "-q", "-m", "More").ExitCode);
        var free = Built("-Built", "new", "-Worktree", "agent-one");
        Assert.Equal(0, free.ExitCode);
        Assert.Contains("Worktree agent-one and its branch worktree-agent-one are free to go", free.Printed, StringComparison.Ordinal);
        Assert.True(Directory.Exists(worktree));
        Assert.Equal(0, Git(repository.Path, "rev-parse", "--verify", "-q", "worktree-agent-one").ExitCode);

        // A change of its own in the worktree: not free.
        File.WriteAllText(Path.Combine(worktree, "work.txt"), "more work\n");
        var busy = Built("-Built", "changed", "-Worktree", "agent-one");
        Assert.Contains("not free to go: it holds 1 change(s) not committed", busy.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Built_refuses_a_name_that_could_leave_the_folder_of_the_briefs()
    {
        // The phase's reading of 2026-12-22: "..\..\HANDOFF" resolved to .process\HANDOFF.md, which git held unchanged,
        // and -Built deleted it. A name with \, / or .. is refused, and the file stays.
        using var repository = Repository();
        using var management = new TempFolder("brief-management");
        Assert.Equal(0, Git(management.Path, "init", "-q", "-b", "main").ExitCode);
        Git(management.Path, "config", "user.name", "test");
        Git(management.Path, "config", "user.email", "test");
        Git(management.Path, "config", "core.autocrlf", "false");
        management.File(".process/HANDOFF.md", "Notes.\n");
        management.File(".process/brief-done.md", Brief);
        management.File("brief-outside.md", Brief);
        Assert.Equal(0, Git(management.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(management.Path, "commit", "-q", "-m", "Notes and briefs").ExitCode);
        var folder = Path.Combine(management.Path, ".process");

        ProcessResult Built(string name)
        {
            var start = new ProcessStartInfo(SystemPrograms.PowerShell);
            foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "brief.ps1"), "-Built", name, "-Folder", folder })
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.False(result.TimedOut, "brief.ps1 did not end");
            return result;
        }

        foreach (var name in new[] { @"..\..\HANDOFF", "../../HANDOFF", "..", @"..\brief-outside", "../brief-outside" })
        {
            var refused = Built(name);
            Assert.Equal(2, refused.ExitCode);
            Assert.Contains("Refused: a brief's name holds no \\, / or ..", refused.Printed, StringComparison.Ordinal);
        }

        Assert.True(File.Exists(Path.Combine(folder, "HANDOFF.md")));
        Assert.True(File.Exists(Path.Combine(management.Path, "brief-outside.md")));
        // A brief's own name still works.
        Assert.Equal(0, Built("done").ExitCode);
        Assert.False(File.Exists(Path.Combine(folder, "brief-done.md")));
    }

    [Fact]
    public void No_prompt_without_the_brief_without_its_model_or_from_a_commit_not_pushed()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-no-model.md", "# Brief: a thing\n\n" + Required + "The model: any.\n");
        briefs.File("brief-a-thing.md", Brief);

        var missing = Run(repository, briefs, "not-written");
        Assert.Equal(2, missing.ExitCode);
        Assert.Contains("No brief of that name: brief-not-written.md", missing.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", missing.Printed, StringComparison.Ordinal);

        var unnamed = Run(repository, briefs, "no-model");
        Assert.Equal(2, unnamed.ExitCode);
        Assert.Contains("missing: Model:", unnamed.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", unnamed.Printed, StringComparison.Ordinal);

        using var ahead = Repository(pushed: false);
        var unpushed = Run(ahead, briefs, "a-thing");
        Assert.Equal(1, unpushed.ExitCode);
        Assert.Contains("push first", unpushed.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", unpushed.Printed, StringComparison.Ordinal);
    }

    /// <summary>
    /// A brief without a required line (Unit, Item, Model, Class, Files, Tests, Done when, Not in this round) is refused
    /// with each missing line named; a whole one writes its unit file, names the agent type and ends with the hand-back.
    /// </summary>
    [Fact]
    public void A_brief_missing_required_lines_is_refused_naming_each_and_a_whole_one_writes_its_unit_file()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-bare.md", "# Brief: bare\n\nModel: Opus.\nUnit: bare\nFiles: tools/brief.ps1\n");

        var refused = Run(repository, briefs, "bare");

        Assert.Equal(2, refused.ExitCode);
        foreach (var line in new[] { "Item:", "Class:", "Tests:", "Done when:", "Not in this round:" })
        {
            Assert.Contains("missing: " + line, refused.Printed, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("missing: Unit:", refused.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("missing: Files:", refused.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("missing: Model:", refused.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", refused.Printed, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(briefs.Path, "units", "bare.json")));

        repository.File(".claude/agents/builder.md", "An agent.\n");
        briefs.File("brief-whole.md", Brief.Replace("Unit: u1", "Unit: whole", StringComparison.Ordinal) + "Type: builder\n");
        var whole = Run(repository, briefs, "whole");

        Assert.Equal(0, whole.ExitCode);
        var unitPath = Path.Combine(briefs.Path, "units", "whole.json");
        Assert.StartsWith("# For the Agent tool: a builder on the model sonnet, in a worktree of its own, in the background, agent type builder;", whole.Printed, StringComparison.Ordinal);
        var lastLine = whole.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n')[^1];
        var reportPath = Path.Combine(briefs.Path, "reports", "whole.md");
        Assert.Contains(".\\tools\\hand-back.ps1 -Unit " + unitPath + " -Report " + reportPath, lastLine, StringComparison.Ordinal);
        foreach (var part in new[] { "Decisions the brief did not make", "Not verified", "Looks wrong, not touched", "Changelog" })
        {
            Assert.Contains(part, lastLine, StringComparison.Ordinal);
        }
        var unit = System.Text.Json.JsonDocument.Parse(File.ReadAllText(unitPath)).RootElement;
        Assert.Equal("whole", unit.GetProperty("unit").GetString());
        Assert.Equal("a thing", unit.GetProperty("item").GetString());
        Assert.Equal("sonnet", unit.GetProperty("model").GetString());
        Assert.Equal("builder", unit.GetProperty("type").GetString());
        Assert.Equal("ordinary", unit.GetProperty("class").GetString());
        Assert.Equal(2, unit.GetProperty("files").GetArrayLength());
        Assert.Equal("the script's own", unit.GetProperty("tests")[0].GetString());
        Assert.Equal("it is built", unit.GetProperty("doneWhen").GetString());
        Assert.Equal(Git(repository.Path, "rev-parse", "HEAD").Printed.Trim(), unit.GetProperty("base").GetString());

        // No agent file of that type: general-purpose.
        briefs.File("brief-plain.md", Brief.Replace("Unit: u1", "Unit: plain", StringComparison.Ordinal) + "Type: nobody\n");
        Assert.Contains("agent type general-purpose;", Run(repository, briefs, "plain").Printed, StringComparison.Ordinal);
    }

    /// <summary>
    /// The queue's optional lines: "Hours:" goes into the unit file as a number and "Strand:" as its text; a brief
    /// without them writes neither (no time limit is picked for it); hours that are no number above nought are refused.
    /// </summary>
    [Fact]
    public void The_optional_lines_Hours_and_Strand_go_into_the_unit_file_and_hours_that_are_no_number_are_refused()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-timed.md", Brief.Replace("Unit: u1", "Unit: timed", StringComparison.Ordinal) + "Hours: 2.5\nStrand: spine.\n");
        briefs.File("brief-untimed.md", Brief.Replace("Unit: u1", "Unit: untimed", StringComparison.Ordinal));
        briefs.File("brief-vague.md", Brief.Replace("Unit: u1", "Unit: vague", StringComparison.Ordinal) + "Hours: a few\n");
        briefs.File("brief-nought.md", Brief.Replace("Unit: u1", "Unit: nought", StringComparison.Ordinal) + "Hours: 0\n");

        var timed = Run(repository, briefs, "timed");
        var untimed = Run(repository, briefs, "untimed");
        var vague = Run(repository, briefs, "vague");
        var nought = Run(repository, briefs, "nought");

        Assert.Equal(0, timed.ExitCode);
        var unit = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(briefs.Path, "units", "timed.json"))).RootElement;
        Assert.Equal(2.5, unit.GetProperty("hours").GetDouble());
        Assert.Equal("spine", unit.GetProperty("strand").GetString());
        Assert.Equal(0, untimed.ExitCode);
        var plain = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(briefs.Path, "units", "untimed.json"))).RootElement;
        Assert.False(plain.TryGetProperty("hours", out _), "a brief without Hours is given no time limit");
        Assert.False(plain.TryGetProperty("strand", out _));
        foreach (var refused in new[] { vague, nought })
        {
            Assert.Equal(2, refused.ExitCode);
            Assert.Contains("The brief's line \"Hours:\" is a number of hours above nought", refused.Printed, StringComparison.Ordinal);
            Assert.DoesNotContain("You are a builder", refused.Printed, StringComparison.Ordinal);
        }

        Assert.False(File.Exists(Path.Combine(briefs.Path, "units", "vague.json")));
    }

    /// <summary>
    /// "Round: n" goes into the unit file as a number, a brief without it writes none, -Widen keeps it, and a round
    /// that is no whole number from 1 is refused with the other wrong lines (exit 2), nothing written.
    /// </summary>
    [Fact]
    public void The_Round_line_goes_into_the_unit_file_as_a_number_survives_Widen_and_a_bad_round_is_refused()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-ninth.md", Brief.Replace("Unit: u1", "Unit: ninth", StringComparison.Ordinal) + "Round: 9\n");
        briefs.File("brief-unrounded.md", Brief.Replace("Unit: u1", "Unit: unrounded", StringComparison.Ordinal));

        var ninth = Run(repository, briefs, "ninth");
        var unrounded = Run(repository, briefs, "unrounded");

        Assert.Equal(0, ninth.ExitCode);
        var unit = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(briefs.Path, "units", "ninth.json"))).RootElement;
        Assert.Equal(System.Text.Json.JsonValueKind.Number, unit.GetProperty("round").ValueKind);
        Assert.Equal(9, unit.GetProperty("round").GetInt32());
        Assert.Equal(0, unrounded.ExitCode);
        var plain = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(briefs.Path, "units", "unrounded.json"))).RootElement;
        Assert.False(plain.TryGetProperty("round", out _), "a brief without Round writes no round");

        Assert.Equal(0, Run(repository, briefs, "ninth", "-Widen", "-Files", "src/New.cs").ExitCode);
        var widened = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(briefs.Path, "units", "ninth.json"))).RootElement;
        Assert.Equal(9, widened.GetProperty("round").GetInt32());

        foreach (var bad in new[] { "0", "-1", "two", "1.5", "9 9" })
        {
            var name = "bad" + Math.Abs(bad.GetHashCode());
            briefs.File($"brief-{name}.md", Brief.Replace("Unit: u1", "Unit: " + name, StringComparison.Ordinal).Replace("Done when: it is built\n", "", StringComparison.Ordinal) + "Round: " + bad + "\n");
            var refused = Run(repository, briefs, name);
            Assert.Equal(2, refused.ExitCode);
            Assert.Contains("missing: Round: a whole number from 1", refused.Printed, StringComparison.Ordinal);
            Assert.Contains("missing: Done when:", refused.Printed, StringComparison.Ordinal);
            Assert.False(File.Exists(Path.Combine(briefs.Path, "units", name + ".json")));
        }
    }

    [Fact]
    public void Widen_adds_each_new_path_to_the_unit_file_and_the_briefs_Files_line_and_keeps_the_base()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        var text = Brief.Replace("tools/siblings.ps1\n", "tools/siblings.ps1.\n", StringComparison.Ordinal);
        var brief = briefs.File("brief-u1.md", text);
        Assert.Equal(0, Run(repository, briefs, "u1").ExitCode);
        var unitPath = Path.Combine(briefs.Path, "units", "u1.json");
        var started = Git(repository.Path, "rev-parse", "HEAD").Printed.Trim();
        // A commit in hand that is not origin/main's: no prompt from here, and the widening all the same.
        repository.File("later.txt", "later\n");
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "A later commit").ExitCode);

        var result = Run(repository, briefs, "u1", "-Widen", "-Files", "tools/brief.ps1,src\\New.cs,docs/new.md");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("Widened u1: src/New.cs\nWidened u1: docs/new.md", result.Printed.ReplaceLineEndings("\n").TrimEnd('\n'));
        var unit = System.Text.Json.JsonDocument.Parse(File.ReadAllText(unitPath)).RootElement;
        Assert.Equal(["tools/brief.ps1", "tools/siblings.ps1", "src/New.cs", "docs/new.md"], unit.GetProperty("files").EnumerateArray().Select(one => one.GetString()));
        Assert.Equal(started, unit.GetProperty("base").GetString());
        Assert.Equal(text.Replace("tools/siblings.ps1.", "tools/siblings.ps1, src/New.cs, docs/new.md.", StringComparison.Ordinal), File.ReadAllText(brief));
    }

    [Fact]
    public void Widen_refuses_an_unknown_unit_a_path_outside_and_no_paths_and_writes_nothing()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        var brief = briefs.File("brief-u1.md", Brief);
        var unbuilt = briefs.File("brief-unbuilt.md", Brief);
        Assert.Equal(0, Run(repository, briefs, "u1").ExitCode);
        var unitPath = Path.Combine(briefs.Path, "units", "u1.json");
        var written = File.ReadAllText(unitPath);

        foreach (var refused in new[]
        {
            Run(repository, briefs, "unknown", "-Widen", "-Files", "src/New.cs"),
            Run(repository, briefs, "unbuilt", "-Widen", "-Files", "src/New.cs"),
            Run(repository, briefs, "u1", "-Widen", "-Files", "src/New.cs,README.md"),
            Run(repository, briefs, "u1", "-Widen", "-Files", "tools/../README.md"),
            Run(repository, briefs, "u1", "-Widen"),
        })
        {
            Assert.Equal(2, refused.ExitCode);
            Assert.DoesNotContain("Widened", refused.Printed, StringComparison.Ordinal);
            Assert.DoesNotContain("You are a builder", refused.Printed, StringComparison.Ordinal);
        }

        Assert.Equal(written, File.ReadAllText(unitPath));
        Assert.Equal(Brief, File.ReadAllText(brief));
        Assert.Equal(Brief, File.ReadAllText(unbuilt));
        Assert.False(File.Exists(Path.Combine(briefs.Path, "units", "unbuilt.json")));
        Assert.False(File.Exists(Path.Combine(briefs.Path, "units", "unknown.json")));
    }

    [Fact]
    public void A_readers_prompt_names_the_worktree_and_the_commit_it_started_from_and_changes_nothing()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-a-thing.md", Brief);
        var started = Head(repository);
        var worktree = Path.Combine(repository.Path, ".claude", "worktrees", "agent-one");
        Assert.Equal(0, Git(repository.Path, "worktree", "add", "-q", "-b", "worktree-agent-one", worktree).ExitCode);
        // The checkout goes on after the builder started: the reader still reads against the commit of the start.
        repository.File("later.txt", "later\n");
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "A later commit").ExitCode);

        var result = Run(repository, briefs, "a-thing", "-Reader", "agent-one");

        Assert.Equal(0, result.ExitCode);
        Assert.StartsWith("# For the Agent tool: a second reader, without a worktree", result.Printed, StringComparison.Ordinal);
        Assert.Contains("You change nothing", result.Printed, StringComparison.Ordinal);
        Assert.Contains($"against the commit {started} it started from", result.Printed, StringComparison.Ordinal);
        Assert.Contains("agent-one", result.Printed, StringComparison.Ordinal);
        Assert.Contains("whether the work may come to main as it is", result.Printed, StringComparison.Ordinal);

        var unknown = Run(repository, briefs, "a-thing", "-Reader", "agent-none");
        Assert.Equal(2, unknown.ExitCode);
        Assert.Contains("No worktree of that name", unknown.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_readers_prompt_carries_the_briefs_section_for_it_reads_a_commit_and_a_later_round_reads_the_mends_alone()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-a-thing.md", Brief + "\n## For the second reader\n\nLook first at the guard's rows.\nThen at the tests.\n\n## After\n\nNot the reader's.\n");
        var commit = Head(repository);

        var first = Run(repository, briefs, "a-thing", "-Reader", commit);
        Assert.Equal(0, first.ExitCode);
        Assert.Contains($"The work: the commit {commit} of this repository, its own changes against its first parent: git show --stat {commit}", first.Printed, StringComparison.Ordinal);
        Assert.Contains("What the brief asks of its second reader, in its own words:", first.Printed, StringComparison.Ordinal);
        Assert.Contains("Look first at the guard's rows.", first.Printed, StringComparison.Ordinal);
        Assert.Contains("Then at the tests.", first.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("Not the reader's.", first.Printed, StringComparison.Ordinal);
        Assert.Contains("What to look for, in this order", first.Printed, StringComparison.Ordinal);

        // A later round needs the last reading's findings, and reads the mends alone against them.
        var without = Run(repository, briefs, "a-thing", "-Reader", commit, "-Round", "2");
        Assert.Equal(2, without.ExitCode);
        Assert.Contains("give them in a file with -Findings <file>", without.Printed, StringComparison.Ordinal);
        var findings = briefs.File("findings.txt", "High: a thing.\n");
        var second = Run(repository, briefs, "a-thing", "-Reader", commit, "-Round", "2", "-Findings", findings);
        Assert.Equal(0, second.ExitCode);
        Assert.Contains($"This is reading 2 of the commit {commit}, of the mends alone. The findings of the last reading are in {findings}: read that file first.", second.Printed, StringComparison.Ordinal);
        Assert.Contains("closed, not closed, or made worse", second.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("What to look for, in this order", second.Printed, StringComparison.Ordinal);

        // Neither a worktree nor a commit.
        var neither = Run(repository, briefs, "a-thing", "-Reader", "no-such-thing");
        Assert.Equal(2, neither.ExitCode);
    }
}

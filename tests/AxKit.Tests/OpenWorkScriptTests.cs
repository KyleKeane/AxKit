using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/open-work.ps1</c>'s part "Open items a commit names", run by Windows PowerShell on copies of the script
/// and its helpers in a repository of the test's own, with a management folder of the test's own beside it (never the
/// real ones): with <c>-Release</c> every open item of that release that a commit of main names on its item line is
/// listed with the number of commits and the newest one, the item named longest ago first; an item no commit names,
/// an item of another release, and a line "Item: none" are not; without <c>-Release</c> the part is not there.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "items")]
public sealed class OpenWorkScriptTests
{
    private static ProcessResult Run(string program, IEnumerable<string> arguments, string? commitDay = null)
    {
        var start = new ProcessStartInfo(program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        if (commitDay is not null)
        {
            start.Environment["GIT_COMMITTER_DATE"] = commitDay + "T12:00:00";
            start.Environment["GIT_AUTHOR_DATE"] = commitDay + "T12:00:00";
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{program} did not end");
        return result;
    }

    private static ProcessResult Git(string repository, string? day, params string[] arguments) =>
        Run("git", new[] { "-C", repository, "-c", "user.name=tester", "-c", "user.email=tester", "-c", "commit.gpgsign=false" }.Concat(arguments), day);

    private static void Commit(string repository, string day, string message)
    {
        Assert.Equal(0, Git(repository, day, "commit", "-q", "--allow-empty", "-m", message).ExitCode);
    }

    private static void Item(TempFolder parent, string title, string release, bool done = false) =>
        parent.File(Path.Combine("axkit-management", "priorities", title + ".json"),
            $"{{ \"schema\": \"list.json\", \"Title\": \"{title}\", \"Done\": {(done ? "true" : "false")}, \"Release\": \"{release}\", \"Priority\": \"Normal\" }}\n");

    /// <summary>A repository "axkit" with the scripts, an empty plan and a main branch, beside an "axkit-management" with five items.</summary>
    private static (TempFolder Parent, string Repository) Plant()
    {
        var parent = new TempFolder("open-work");
        var repository = Path.Combine(parent.Path, "axkit");
        var root = SourceTexts.RepositoryRoot();
        foreach (var name in new[] { "ordinal.ps1", "siblings.ps1", "work-folders.ps1", "items.ps1", "open-work.ps1" })
        {
            parent.File(Path.Combine("axkit", "tools", name), File.ReadAllText(Path.Combine(root, "tools", name)));
        }

        // owed.ps1 is run for its one line; the planted one says none.
        parent.File(Path.Combine("axkit", "tools", "owed.ps1"), "Write-Host '0 owed'\n");
        parent.File(Path.Combine("axkit", "docs", "axKit", "plan.md"), "# Plan\n");
        parent.File(Path.Combine("axkit", "src", "empty.txt"), "x\n");
        parent.File(Path.Combine("axkit-management", "priorities", "list.json"), "{ \"format\": \"axkit-list 2\", \"item fields\": [] }\n");
        parent.File(Path.Combine("axkit-management", "asks", "list.json"), "{ \"format\": \"axkit-list 2\", \"item fields\": [] }\n");
        parent.File(Path.Combine("axkit-management", "outside-reports", "list.json"), "{ \"format\": \"axkit-list 2\", \"item fields\": [] }\n");
        Item(parent, "Alpha work", "6.1.0");
        Item(parent, "Beta thing", "6.1.0");
        Item(parent, "Gamma untouched", "6.1.0");
        Item(parent, "Delta later", "6.2.0");
        Item(parent, "Epsilon closed", "6.1.0", done: true);

        Assert.Equal(0, Git(repository, null, "init", "-q", "-b", "main").ExitCode);
        Assert.Equal(0, Git(repository, null, "add", "-A").ExitCode);
        Commit(repository, "2026-01-01", "The first commit\n\nItem: none, the plant");
        Commit(repository, "2026-01-02", "Beta begins\n\nItem: Beta thing");
        Commit(repository, "2026-01-03", "Alpha begins\n\nItem: Alpha work");
        Commit(repository, "2026-01-04", "Delta, Epsilon\n\nItem: Delta later\nItem done: Epsilon closed");
        Commit(repository, "2026-01-05", "Alpha ends\n\nItem done: Alpha work");
        return (parent, repository);
    }

    private static ProcessResult OpenWork(string repository, params string[] arguments) =>
        Run(SystemPrograms.PowerShell, new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", "open-work.ps1") }.Concat(arguments));

    [Fact]
    public void With_a_release_an_open_item_a_commit_names_is_listed_with_its_count_and_newest_commit_the_longest_ago_first()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            var newestAlpha = Git(repository, null, "rev-parse", "--short=7", "HEAD").Printed.Trim();
            var result = OpenWork(repository, "-Release", "6.1.0");
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            var text = result.Output!.ReplaceLineEndings("\n");

            Assert.Contains("- Open items a commit names, for 6.1.0:", text, StringComparison.Ordinal);
            var beta = text.IndexOf("  - Beta thing: named by 1 commit(s), the newest 2026-01-02 ", StringComparison.Ordinal);
            var alpha = text.IndexOf($"  - Alpha work: named by 2 commit(s), the newest 2026-01-05 {newestAlpha}", StringComparison.Ordinal);
            Assert.True(beta >= 0, text);
            Assert.True(alpha >= 0, text);
            Assert.True(beta < alpha, "the item named longest ago comes first");
            Assert.Contains("  - 2 in all:", text, StringComparison.Ordinal);

            // Not named by any commit, of another release, finished, or only named by "Item: none": not in the part.
            var part = text[text.IndexOf("Open items a commit names", StringComparison.Ordinal)..];
            part = part[..part.IndexOf("\n## ", StringComparison.Ordinal)];
            Assert.DoesNotContain("Gamma untouched", part, StringComparison.Ordinal);
            Assert.DoesNotContain("Delta later", part, StringComparison.Ordinal);
            Assert.DoesNotContain("Epsilon closed", part, StringComparison.Ordinal);

            // A list without the fields of a project's work has nothing of them missing.
            Assert.Contains("- The plan's fields, for 6.1.0 (docs/axList/SPEC.md section 5a):\n  - None missing.\n", text, StringComparison.Ordinal);
        }
    }

    /// <summary>An item of the planted list with the fields of a project's work, written over the planted one of that title.</summary>
    private static void WorkItem(TempFolder parent, string folder, string title, string release, bool done = false, string order = "\"\"", string next = "", string waitsOn = "", string outcome = "", string stage = "") =>
        parent.File(Path.Combine(folder, title + ".json"),
            $$"""{ "schema": "list.json", "Title": "{{title}}", "Done": {{(done ? "true" : "false")}}, "Priority": "Normal", "Release": "{{release}}", "Stage": "{{stage}}", "Order": {{order}}, "Next step": "{{next}}", "Waits on": "{{waitsOn}}", "Outcome": "{{outcome}}" }""" + "\n");

    [Fact]
    public void With_a_release_the_plans_fields_that_are_missing_or_disagree_are_named()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            var priorities = Path.Combine("axkit-management", "priorities");
            parent.File(Path.Combine(priorities, "list.json"), """
                { "format": "axkit-list 2", "item fields": [
                  { "title": "Done", "type": "check", "value": false },
                  { "title": "Priority", "type": "choice", "value": "", "options": [ "High", "Normal", "Low" ] },
                  { "title": "Release", "type": "choice", "value": "", "options": [ "6.1.0", "6.2.0" ] },
                  { "title": "Order", "type": "number", "value": "" },
                  { "title": "Next step", "type": "choice", "value": "", "options": [ "Build", "Measure", "Design together", "Your decision", "Your hearing", "Your step", "Waits" ] },
                  { "title": "Waits on", "type": "link", "value": "" },
                  { "title": "Outcome", "type": "choice", "value": "", "options": [ "Built", "Dropped", "Not a fault", "Merged" ] }
                ] }
                """);
            WorkItem(parent, priorities, "Alpha work", "6.1.0", order: "1", next: "Your decision");
            WorkItem(parent, priorities, "Beta thing", "6.1.0", order: "2", next: "Build");
            WorkItem(parent, priorities, "Kappa waits", "6.1.0", order: "3", next: "Waits", waitsOn: "Delta later.json");
            WorkItem(parent, priorities, "Lambda waits well", "6.2.0", order: "1", next: "Waits", waitsOn: "Alpha work.json");
            WorkItem(parent, priorities, "Eta closed well", "6.1.0", done: true, order: "4", next: "Build", outcome: "Built");
            WorkItem(parent, Path.Combine("axkit-management", "Archive", "priorities"), "Theta archived", "6.1.0", done: true);
            parent.File(Path.Combine("axkit-management", "asks", "Decide the beta.json"),
                """{ "schema": "list.json", "Title": "Decide the beta.", "Item": "Beta thing", "Kind": "Decision", "Asked": "2026-01-01", "Done": false }""" + "\n");

            var result = OpenWork(repository, "-Release", "6.1.0");
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            var text = result.Output!.ReplaceLineEndings("\n");
            var part = text[text.IndexOf("- The plan's fields, for 6.1.0", StringComparison.Ordinal)..];
            part = part[..part.IndexOf("\n## ", StringComparison.Ordinal)].TrimEnd();
            Assert.Equal(
                """
                - The plan's fields, for 6.1.0 (docs/axList/SPEC.md section 5a):
                  - No Next step: Gamma untouched
                  - No Order: Gamma untouched
                  - Next step Your decision, and no ask of it is open: Alpha work
                  - 1 ask(s) of it open, and its Next step is Build: Beta thing
                  - Waits on an item of the later release 6.2.0: Kappa waits
                  - Done without an Outcome: Epsilon closed
                  - Done without an Outcome: Theta archived
                  - 7 in all: each is set with tools\item.ps1 (set, ask, answered, done -Outcome) before the release (docs/axKit/working-process.md section 6).
                """.ReplaceLineEndings("\n"), part);
        }
    }

    /// <summary>
    /// <c>tools/items.ps1</c> Get-WorkedOpenItems, which <c>tools/push-check.ps1</c> says at a push: the open items
    /// the messages' "Item:" lines work on, each once, in the order first named, with the first Done when line of its
    /// notes; never an item a line "Item done:" names, a finished item, or a line "Item: none".
    /// </summary>
    [Fact]
    public void The_open_items_a_push_works_on_are_named_once_with_their_done_when_line()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            parent.File(Path.Combine("axkit-management", "priorities", "Beta thing.json"),
                """{ "schema": "list.json", "Title": "Beta thing", "Done": false, "Release": "6.1.0", "Priority": "Normal", "Notes": "Some words.\nDone when: the beta is built.\nDone when: a second line." }""" + "\n");
            var tools = Path.Combine(repository, "tools").Replace("'", "''");
            var lists = Path.Combine(parent.Path, "axkit-management", "priorities").Replace("'", "''");
            var command = $". '{tools}\\items.ps1'; $items = Get-ListItems '{lists}'; "
                + "$messages = @(\"Beta begins`n`nItem: Beta thing\", \"Plant`n`nItem: none, the plant\", \"Delta ends`n`nItem done: Delta later\", "
                + "\"Epsilon`n`nItem: Epsilon closed\", \"Gamma`n`nItem: Gamma untouched.\", \"Beta again`n`nItem: Beta thing\"); "
                + "Get-WorkedOpenItems $items $messages | ForEach-Object { [Console]::Out.WriteLine(\"$($_.Title)|$($_.DoneWhen)\") }";
            var result = Run(SystemPrograms.PowerShell, new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command });
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            Assert.Equal("Beta thing|the beta is built.\nGamma untouched|", result.Output!.ReplaceLineEndings("\n").Trim());
        }
    }

    [Fact]
    public void With_a_release_the_checks_of_the_order_of_work_are_among_the_plans_fields()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            var priorities = Path.Combine("axkit-management", "priorities");
            parent.File(Path.Combine(priorities, "list.json"), """
                { "format": "axkit-list 2", "item fields": [
                  { "title": "Done", "type": "check", "value": false },
                  { "title": "Priority", "type": "choice", "value": "", "options": [ "High", "Normal", "Low" ] },
                  { "title": "Release", "type": "choice", "value": "", "options": [ "6.1.0", "6.2.0" ] },
                  { "title": "Stage", "type": "choice", "value": "", "options": [ "1 burn-down", "2 locks", "3.a keys" ] },
                  { "title": "Order", "type": "number", "value": "" },
                  { "title": "Next step", "type": "choice", "value": "", "options": [ "Build", "Measure", "Design together", "Your decision", "Your hearing", "Your step", "Waits" ] },
                  { "title": "Waits on", "type": "link", "value": "" },
                  { "title": "Outcome", "type": "choice", "value": "", "options": [ "Built", "Dropped", "Not a fault", "Merged" ] }
                ] }
                """);
            WorkItem(parent, priorities, "Alpha work", "6.1.0", order: "1", next: "Build", waitsOn: "Beta thing.json", stage: "2 locks");
            WorkItem(parent, priorities, "Beta thing", "6.1.0", order: "1", next: "Measure", stage: "3.a keys");
            WorkItem(parent, priorities, "Kappa twin", "6.1.0", order: "1", next: "Measure", stage: "3.a keys");

            var result = OpenWork(repository, "-Release", "6.1.0");
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            var text = result.Output!.ReplaceLineEndings("\n");
            var part = text[text.IndexOf("- The plan's fields, for 6.1.0", StringComparison.Ordinal)..];
            part = part[..part.IndexOf("\n## ", StringComparison.Ordinal)].TrimEnd();
            Assert.Equal(
                """
                - The plan's fields, for 6.1.0 (docs/axList/SPEC.md section 5a):
                  - No Next step: Gamma untouched
                  - No Order: Gamma untouched
                  - No Stage, and release 6.1.0 has stages: Gamma untouched
                  - Waits on an open item of the later stage 3.a keys: Alpha work
                  - Next step Build while the item it waits on is open: Alpha work
                  - Order 1 held by 2 items of stage 3.a keys: Beta thing; Kappa twin
                  - Done without an Outcome: Epsilon closed
                  - 7 in all: each is set with tools\item.ps1 (set, ask, answered, done -Outcome) before the release (docs/axKit/working-process.md section 6).
                """.ReplaceLineEndings("\n"), part);
        }
    }

    [Fact]
    public void Without_a_release_the_page_has_no_such_part()
    {
        var (parent, repository) = Plant();
        using (parent)
        {
            var result = OpenWork(repository);
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            Assert.DoesNotContain("Open items a commit names", result.Output, StringComparison.Ordinal);
        }
    }
}

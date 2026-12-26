namespace AxKit.Tests;

/// <summary>
/// The repository's git hooks (tools/hooks, installed with <c>git config core.hooksPath tools/hooks</c>) are there and
/// in the shape git needs: read off the sources, as <see cref="ReleaseWorkflowTests"/> reads the workflows. The
/// commit-msg hook is what keeps the priorities list's bookkeeping from depending on memory (the root CLAUDE.md, rule
/// 9): a commit names its item, and the script marks it started or done.
/// </summary>
[Trait("Holds", "git")]
[Trait("Holds", "items")]
public sealed class HookTests
{
    [Theory]
    [InlineData("pre-push", "tools/sync-repos.ps1")]
    [InlineData("commit-msg", "tools/item-of-commit.ps1")]
    public void A_hook_is_a_shell_script_with_unix_line_ends_that_runs_its_script(string hook, string script)
    {
        var root = SourceTexts.RepositoryRoot();
        var bytes = File.ReadAllBytes(Path.Combine(root, "tools", "hooks", hook));
        var text = System.Text.Encoding.UTF8.GetString(bytes);
        Assert.StartsWith("#!/bin/sh\n", text, StringComparison.Ordinal);
        // sh does not read CRLF; .gitattributes keeps the folder's files with LF.
        Assert.DoesNotContain("\r", text, StringComparison.Ordinal);
        Assert.Contains(script, text, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(root, script.Replace('/', Path.DirectorySeparatorChar))), $"{script} is missing");
        Assert.Contains("tools/hooks/* text eol=lf", File.ReadAllText(Path.Combine(root, ".gitattributes")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_commit_hook_refuses_a_message_without_its_item_and_marks_the_item()
    {
        var root = SourceTexts.RepositoryRoot();
        // The hook passes the script's exit code on: nothing after the script's line, and no "exit 0".
        var hook = File.ReadAllText(Path.Combine(root, "tools", "hooks", "commit-msg"));
        Assert.DoesNotContain("exit 0", hook, StringComparison.Ordinal);
        Assert.EndsWith("</dev/null\n", hook, StringComparison.Ordinal);

        var script = File.ReadAllText(Path.Combine(root, "tools", "item-of-commit.ps1"));
        // The three forms of the line, the two marks, and the pass for a clone without the lists. The reading of the
        // item lines is one function of tools/items.ps1, which tools/open-work.ps1 uses too.
        Assert.Contains("Get-CommitItemLines $lines", script, StringComparison.Ordinal);
        Assert.Contains("Item( done)?:", File.ReadAllText(Path.Combine(root, "tools", "items.ps1")), StringComparison.Ordinal);
        Assert.Contains("'Started'", script, StringComparison.Ordinal);
        Assert.Contains("Set-ItemValue $document 'Done' $true", script, StringComparison.Ordinal);
        Assert.Contains("needs its reason", script, StringComparison.Ordinal);
        Assert.Contains("if (-not (Test-Path -LiteralPath $Lists))", script, StringComparison.Ordinal);
        // Windows PowerShell 5.1 reads a script without a byte order mark as ANSI: the script stays ASCII.
        Assert.DoesNotContain(script, c => c > 127);

        // The rule that the hook enforces is written where every session reads it.
        Assert.Contains("item-of-commit", File.ReadAllText(Path.Combine(root, "CLAUDE.md")), StringComparison.Ordinal);
    }

    /// <summary>
    /// The order of work held at the commit (the tooling plan of 2026-12-25, unit 11): the hook asks the commit's own
    /// index what it changes under src before it writes anything, and the tags, the close of a stage and the items a
    /// closing frees are tools/items.ps1's, one function each, which tools/item.ps1 uses too. Its behaviour is
    /// <see cref="ItemScriptTests"/>'s, against stand-in lists.
    /// </summary>
    [Fact]
    public void The_commit_hook_holds_the_order_of_work_and_the_close_of_a_stage_through_the_lists_one_reading()
    {
        var root = SourceTexts.RepositoryRoot();
        var script = File.ReadAllText(Path.Combine(root, "tools", "item-of-commit.ps1"));
        var items = File.ReadAllText(Path.Combine(root, "tools", "items.ps1"));
        var item = File.ReadAllText(Path.Combine(root, "tools", "item.ps1"));

        // Asked of the commit's own index (Get-StagedAnswer, AXKIT_COMMIT_INDEX), and before the first write.
        Assert.Contains("Get-StagedAnswer @('-c', 'core.quotepath=false', 'diff', '--cached', '--name-only')", script, StringComparison.Ordinal);
        var order = script.IndexOf("# ---- The order of work, asked before anything is written ----", StringComparison.Ordinal);
        Assert.True(order > 0 && order < script.IndexOf("Save-ListItem $item.File", StringComparison.Ordinal), "the order of work is asked after the first write");
        // Code under src is every file there but a note; the solo unit holds everything there.
        Assert.Contains("$srcCode = @($underSrc | Where-Object { $_ -notmatch '\\.md$' })", script, StringComparison.Ordinal);

        // One function each, in tools/items.ps1, used by the hook and by item.ps1.
        foreach (var used in new[] { "Test-ItemTag", "Get-UnitTags", "Get-GateRefusal", "Get-FreedLines", "Enter-ListLock" })
        {
            Assert.Contains(used, script, StringComparison.Ordinal);
        }

        foreach (var used in new[] { "Test-ItemTag", "Get-GateRefusal", "Get-FreedLines" })
        {
            Assert.Contains(used, item, StringComparison.Ordinal);
        }

        Assert.Contains("(Join-Path $Tools 'trace.ps1') -Gate $stage -Lists $Lists", items, StringComparison.Ordinal);

        // The closed list of tags is written once, in tools/items.ps1.
        const string kinds = "'#design', '#table', '#build', '#rename', '#measure', '#decision', '#hearing', '#gate'";
        const string flags = "'#critical-path', '#parallel', '#solo', '#carried', '#trust', '#private'";
        Assert.Contains(kinds, items, StringComparison.Ordinal);
        Assert.Contains(flags, items, StringComparison.Ordinal);
        foreach (var other in Directory.GetFiles(Path.Combine(root, "tools"), "*.ps1", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(other).Equals("items.ps1", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = File.ReadAllText(other);
            Assert.False(text.Contains(kinds, StringComparison.Ordinal) || text.Contains(flags, StringComparison.Ordinal), $"{other} writes the closed list of tags a second time");
        }

        // Windows PowerShell 5.1 reads a script without a byte order mark as ANSI: the scripts stay ASCII.
        Assert.DoesNotContain(items, c => c > 127);
        Assert.DoesNotContain(item, c => c > 127);
    }

    [Fact]
    public void Every_push_says_where_the_reports_and_the_list_disagree()
    {
        var root = SourceTexts.RepositoryRoot();
        var check = File.ReadAllText(Path.Combine(root, "tools", "reports-check.ps1"));
        // The three disagreements, and the words that tie an item to its reports.
        Assert.Contains("Reports: new:", check, StringComparison.Ordinal);
        Assert.Contains("Reports: close it:", check, StringComparison.Ordinal);
        Assert.Contains("Reports: item open:", check, StringComparison.Ordinal);
        Assert.Contains("AxKit-reports issues? ", check, StringComparison.Ordinal);
        // It reads and says; it never closes a report or writes an item.
        Assert.DoesNotContain("issue close", check, StringComparison.Ordinal);
        Assert.DoesNotContain("WriteAllText", check, StringComparison.Ordinal);
        Assert.DoesNotContain(check, c => c > 127);

        // The push runs it after the two repositories, and its exit code is not the push's.
        var sync = File.ReadAllText(Path.Combine(root, "tools", "sync-repos.ps1"));
        var at = sync.IndexOf("reports-check.ps1'", StringComparison.Ordinal);
        Assert.True(at > 0, "tools/sync-repos.ps1 does not run tools/reports-check.ps1");
        Assert.Contains("if ($script:failed) { exit 1 }", sync[at..], StringComparison.Ordinal);

        Assert.Contains("reports-check", File.ReadAllText(Path.Combine(root, "CLAUDE.md")), StringComparison.Ordinal);
    }
}

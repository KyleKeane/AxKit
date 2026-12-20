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

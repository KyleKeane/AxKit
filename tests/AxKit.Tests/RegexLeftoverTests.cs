using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// No document holds what a regular expression's replacement left behind (batch K3f, L5): the merge be6e642a of
/// 2026-11-11 put "$1" in front of step "1a." of docs/axTask/nvda-test-plan.md, where a group's reference was written
/// as its text, and step 1 was lost with it unseen for three weeks. A dollar sign and a digit at a line's start, in
/// any Markdown file a commit can carry, is that leftover.
/// </summary>
public sealed partial class RegexLeftoverTests
{
    [Fact]
    public void No_document_starts_a_line_with_a_replacements_group_reference()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in MarkdownFiles(root))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (GroupReference().IsMatch(lines[i]))
                {
                    found.Add($"{Path.GetRelativePath(root, file)}:{i + 1}");
                }
            }
        }

        Assert.True(found.Count == 0, "A line that starts with a dollar sign and a digit, a regular expression's leftover (write the text that was meant): " + string.Join("; ", found));
    }

    /// <summary>The Markdown files outside build output, git's own folder, the agents' worktrees and the maintainer's own notes (docs/background_info, never committed).</summary>
    private static IEnumerable<string> MarkdownFiles(string root)
    {
        string[] skipped = ["bin", "obj", ".git", ".vs", "publish", "artifacts", "TestResults"];
        string[] skippedPaths = [Path.Combine(root, ".claude", "worktrees"), Path.Combine(root, "docs", "background_info")];
        var pending = new Stack<string>([root]);
        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            foreach (var sub in Directory.EnumerateDirectories(dir))
            {
                if (!skipped.Contains(Path.GetFileName(sub), StringComparer.OrdinalIgnoreCase)
                    && !skippedPaths.Contains(sub, StringComparer.OrdinalIgnoreCase))
                {
                    pending.Push(sub);
                }
            }

            foreach (var file in Directory.EnumerateFiles(dir, "*.md"))
            {
                yield return file;
            }
        }
    }

    [GeneratedRegex(@"^\s*\$\d")]
    private static partial Regex GroupReference();
}

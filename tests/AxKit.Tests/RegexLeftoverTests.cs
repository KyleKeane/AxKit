using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// No file holds what a regular expression's replacement left behind (batch K3f, L5; K3g, L6): the merge be6e642a of
/// 2026-11-11 put "$1" in front of step "1a." of docs/axTask/nvda-test-plan.md, where a group's reference was written
/// as its text, and step 1 was lost with it unseen for three weeks; on 2026-12-01 a perl replacement read "$1" followed
/// by a digit as another group. A group's reference written as text is that leftover: in a Markdown file outside
/// code, "$1" at a line's start or after a list marker, "$1" followed by a letter or a hyphen ("$1-", "$11a"),
/// "${1}" or "$&amp;" anywhere; in a JSON file the same; in a PowerShell script any of them outside a single-quoted
/// string and not escaped with a backtick (a replacement written in a script is quoted, a leftover is not).
/// </summary>
public sealed partial class RegexLeftoverTests
{
    [Fact]
    public void No_file_holds_a_replacements_group_reference_as_text()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in Files(root))
        {
            var lines = File.ReadAllLines(file);
            var markdown = file.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
            var script = file.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase);
            var fence = string.Empty;
            for (var i = 0; i < lines.Length; i++)
            {
                if (markdown && FenceOf(lines[i], ref fence))
                {
                    continue;
                }

                if (Leftover(lines[i], markdown, script))
                {
                    found.Add($"{Path.GetRelativePath(root, file)}:{i + 1}");
                }
            }
        }

        Assert.True(found.Count == 0, "A regular expression's leftover, a group's reference written as text (write the text that was meant): " + string.Join("; ", found));
    }

    [Theory]
    [InlineData("$1a. Step one", true)]
    [InlineData("- $1 the item", true)]
    [InlineData("12. $2 the item", true)]
    [InlineData("the words $1- after", true)]
    [InlineData("the words $11a after", true)]
    [InlineData("the words ${1} after", true)]
    [InlineData("the words $& after", true)]
    [InlineData("a symbol before a digit (\"$5\") is none", false)]
    [InlineData("perl read `$14` as group 14", false)]
    [InlineData("costs $50 or more", false)]
    public void A_markdown_line_is_a_leftover_by_its_shape_outside_inline_code(string line, bool leftover)
    {
        Assert.Equal(leftover, Leftover(line, markdown: true, script: false));
    }

    [Theory]
    [InlineData("    $1Name = 3", true)]
    [InlineData("$text = $text -replace 'a(b)', '$1'", false)]
    [InlineData("$text = [regex]::Replace($text, '(x)', \"`$1|$Verb]\")", false)]
    [InlineData("$text = \"$1 and more\"", true)]
    public void A_script_line_is_a_leftover_outside_its_single_quoted_strings(string line, bool leftover)
    {
        Assert.Equal(leftover, Leftover(line, markdown: false, script: true));
    }

    [Fact]
    public void Fenced_code_in_a_markdown_file_is_skipped()
    {
        var fence = string.Empty;
        string[] lines = ["text", "```powershell", "$1 = 2", "```", "after"];
        var skipped = lines.Select(line => FenceOf(line, ref fence)).ToArray();
        Assert.Equal([false, true, true, true, false], skipped);
    }

    /// <summary>Whether the line is a group's reference left as text, by the rules of its kind of file.</summary>
    private static bool Leftover(string line, bool markdown, bool script)
    {
        if (markdown)
        {
            line = InlineCode().Replace(line, string.Empty);
        }

        if (script)
        {
            line = SingleQuoted().Replace(line, "''");
            return ScriptReference().IsMatch(line);
        }

        return LineStart().IsMatch(line) || Anywhere().IsMatch(line);
    }

    /// <summary>Whether a Markdown line is inside a fenced code block or one of its fences; <paramref name="fence"/> holds the open fence's run.</summary>
    private static bool FenceOf(string line, ref string fence)
    {
        var trimmed = line.TrimStart(' ', '\t');
        var run = FenceRun().Match(trimmed).Value;
        if (fence.Length == 0)
        {
            fence = run;
            return run.Length > 0;
        }

        if (run.Length >= fence.Length && run[0] == fence[0] && trimmed.TrimEnd().Length == run.Length)
        {
            fence = string.Empty;
        }

        return true;
    }

    /// <summary>The Markdown, JSON and PowerShell files outside build output, git's own folder, the agents' worktrees and the maintainer's own notes (docs/background_info, never committed).</summary>
    private static IEnumerable<string> Files(string root)
    {
        string[] skipped = ["bin", "obj", ".git", ".vs", "publish", "artifacts", "TestResults"];
        string[] skippedPaths = [Path.Combine(root, ".claude", "worktrees"), Path.Combine(root, "docs", "background_info")];
        string[] patterns = ["*.md", "*.json", "*.ps1"];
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

            foreach (var file in patterns.SelectMany(pattern => Directory.EnumerateFiles(dir, pattern)))
            {
                yield return file;
            }
        }
    }

    /// <summary>"$1" at a line's start or after a list marker.</summary>
    [GeneratedRegex(@"^\s*(?:(?:[-*+]|\d{1,9}[.)])\s+)?\$\d")]
    private static partial Regex LineStart();

    /// <summary>"$1" followed by a letter or a hyphen, "${1}" or "$&amp;", anywhere in a line.</summary>
    [GeneratedRegex(@"\$\d+[A-Za-z_-]|\$\{\d+\}|\$&")]
    private static partial Regex Anywhere();

    /// <summary>In a script, any group's reference not escaped with a backtick.</summary>
    [GeneratedRegex(@"(?<!`)(?:\$\d|\$\{\d+\}|\$&)")]
    private static partial Regex ScriptReference();

    [GeneratedRegex(@"`[^`]*`")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"'[^']*'")]
    private static partial Regex SingleQuoted();

    [GeneratedRegex(@"^(`{3,}|~{3,})")]
    private static partial Regex FenceRun();
}

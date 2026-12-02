using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// No file holds what a regular expression's replacement left behind (batch K3f, L5; K3g, L6): the merge be6e642a of
/// 2026-11-11 put "$1" in front of step "1a." of docs/axTask/nvda-test-plan.md, where a group's reference was written
/// as its text, and step 1 was lost with it unseen for three weeks; on 2026-12-01 a perl replacement read "$1" followed
/// by a digit as another group. A group's reference written as text is that leftover: in a Markdown file outside
/// code (fenced or indented, as MarkdownBlocks reads it), "$1" at a line's start or after a list marker followed by a
/// letter, a full stop or the line's end ("$1a.", not the price "$5 a month"), "$1" followed by a letter or a hyphen
/// that no digit follows ("$1-", "$11a", not "$5-10"), "${1}" or "$&amp;" anywhere; in a JSON file the same; in a
/// PowerShell script any of them outside a single-quoted string and not escaped with a backtick (a replacement written
/// in a script is quoted, a leftover is not), its here-strings read as a whole (the second look at 28cff993, L2).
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
            var kinds = markdown ? MarkdownKinds(lines) : script ? ScriptKinds(lines) : lines.Select(_ => LineKind.Text).ToArray();
            for (var i = 0; i < lines.Length; i++)
            {
                if (kinds[i] != LineKind.Skipped && Leftover(lines[i], markdown, script, expandable: kinds[i] == LineKind.Expandable))
                {
                    found.Add($"{Path.GetRelativePath(root, file)}:{i + 1}");
                }
            }
        }

        Assert.True(found.Count == 0, "A regular expression's leftover, a group's reference written as text (write the text that was meant): " + string.Join("; ", found));
    }

    [Theory]
    [InlineData("$1a. Step one", true)]
    [InlineData("- $1a the item", true)]
    [InlineData("12. $2", true)]
    [InlineData("the words $1- after", true)]
    [InlineData("the words $11a after", true)]
    [InlineData("the words ${1} after", true)]
    [InlineData("the words $& after", true)]
    [InlineData("a symbol before a digit (\"$5\") is none", false)]
    [InlineData("perl read `$14` as group 14", false)]
    [InlineData("costs $50 or more", false)]
    // The second look at 28cff993, L2: a price at a line's start, or a range of prices, is no leftover.
    [InlineData("- $5 a month", false)]
    [InlineData("$100 is the price", false)]
    [InlineData("1. $20 per seat", false)]
    [InlineData("costs $5-10", false)]
    [InlineData("$1", true)]
    [InlineData("- $2.", true)]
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
    public void Code_in_a_markdown_file_is_skipped_fenced_and_indented()
    {
        string[] lines = ["text", "```powershell", "$1 = 2", "```", "after", "", "    $1Name = 3", "", "last"];
        Assert.Equal(
            [LineKind.Text, LineKind.Skipped, LineKind.Skipped, LineKind.Skipped, LineKind.Text, LineKind.Text, LineKind.Skipped, LineKind.Text, LineKind.Text],
            MarkdownKinds(lines));
    }

    /// <summary>The second look at 28cff993, L2: a script's here-string is read as a whole, a literal one skipped and an expandable one read without its apostrophes taken for quotes.</summary>
    [Fact]
    public void A_scripts_here_strings_are_read_as_a_whole()
    {
        string[] lines = ["$a = @'", "it's $1 here, it's literal", "'@", "$b = @\"", "it's $1 here, it's expanded", "\"@", "$c = 1"];
        var kinds = ScriptKinds(lines);
        Assert.Equal([LineKind.Text, LineKind.Skipped, LineKind.Skipped, LineKind.Text, LineKind.Expandable, LineKind.Text, LineKind.Text], kinds);
        Assert.False(Leftover(lines[1], markdown: false, script: true) && kinds[1] != LineKind.Skipped);
        Assert.True(Leftover(lines[4], markdown: false, script: true, expandable: true));
        // Read a line at a time, the apostrophes of "it's" took the reference for a quoted one.
        Assert.False(Leftover(lines[4], markdown: false, script: true));
    }

    /// <summary>How a line of a file is read: as text of its kind, skipped (code, a literal here-string) or as an expandable here-string's text.</summary>
    private enum LineKind
    {
        Text,
        Skipped,
        Expandable,
    }

    /// <summary>Whether the line is a group's reference left as text, by the rules of its kind of file; <paramref name="expandable"/>, a line inside a script's expandable here-string, where an apostrophe quotes nothing.</summary>
    private static bool Leftover(string line, bool markdown, bool script, bool expandable = false)
    {
        if (markdown)
        {
            line = InlineCode().Replace(line, string.Empty);
        }

        if (script)
        {
            line = expandable ? line : SingleQuoted().Replace(line, "''");
            return ScriptReference().IsMatch(line);
        }

        return LineStart().IsMatch(line) || Anywhere().IsMatch(line);
    }

    /// <summary>A Markdown file's lines, code skipped, fenced and indented, as axDown reads it (<see cref="AxKit.Core.MarkdownBlocks"/>).</summary>
    private static LineKind[] MarkdownKinds(string[] lines) =>
        [.. AxKit.Core.MarkdownBlocks.Read(string.Join('\n', lines)).Select(line => line.Code == AxKit.Core.LineCode.None ? LineKind.Text : LineKind.Skipped)];

    /// <summary>A script's lines, its here-strings read as a whole: a literal one's lines and its closing line skipped, an expandable one's lines read as such.</summary>
    private static LineKind[] ScriptKinds(string[] lines)
    {
        var kinds = new LineKind[lines.Length];
        var open = string.Empty;
        for (var i = 0; i < lines.Length; i++)
        {
            if (open.Length > 0)
            {
                var closes = lines[i].StartsWith(open, StringComparison.Ordinal);
                kinds[i] = open == "'@" || closes ? (open == "'@" ? LineKind.Skipped : LineKind.Text) : LineKind.Expandable;
                open = closes ? string.Empty : open;
                continue;
            }

            var opening = HereStringOpening().Match(lines[i]);
            open = opening.Success ? opening.Groups[1].Value + "@" : string.Empty;
        }

        return kinds;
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

    /// <summary>"$1" at a line's start or after a list marker, followed by a letter, a full stop or the line's end ("$1a.", "$1"; not "$5 a month").</summary>
    [GeneratedRegex(@"^\s*(?:(?:[-*+]|\d{1,9}[.)])\s+)?\$\d(?:[A-Za-z.]|\s*$)")]
    private static partial Regex LineStart();

    /// <summary>"$1" followed by a letter or a hyphen that no digit follows ("$1-", not "$5-10"), "${1}" or "$&amp;", anywhere in a line.</summary>
    [GeneratedRegex(@"\$\d+(?:[A-Za-z_]|-(?!\d))|\$\{\d+\}|\$&")]
    private static partial Regex Anywhere();

    /// <summary>In a script, any group's reference not escaped with a backtick.</summary>
    [GeneratedRegex(@"(?<!`)(?:\$\d|\$\{\d+\}|\$&)")]
    private static partial Regex ScriptReference();

    [GeneratedRegex(@"`[^`]*`")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"'[^']*'")]
    private static partial Regex SingleQuoted();

    /// <summary>A here-string's opening at a line's end, "@'" or "@\"", not a quoted "@" ("'@'").</summary>
    [GeneratedRegex(@"(?<!['""])@(['""])\s*$")]
    private static partial Regex HereStringOpening();
}

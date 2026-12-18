using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Which kinds run when opened (security rule SR-71), as Windows itself says; and the viewer's one hand-over of its
/// file to Windows, read off the sources, which asks that first and opens nothing that would run.
/// </summary>
[Trait("Holds", "trust")]
public class DangerousFilesTests
{
    [Theory]
    [InlineData(@"C:\x\tool.exe")]
    [InlineData(@"C:\x\invoice.lnk")]
    [InlineData(@"C:\x\run.cmd")]
    [InlineData(@"C:\x\script.vbs")]
    [InlineData(@"C:\x\page.hta")]
    [InlineData(@"C:\x\SETUP.MSI")]
    public void Programs_scripts_and_shortcuts_run_when_opened(string path) => Assert.True(DangerousFiles.RunsWhenOpened(path));

    [Theory]
    [InlineData(@"C:\x\notes.txt")]
    [InlineData(@"C:\x\photo.png")]
    [InlineData(@"C:\x\song.mp3")]
    [InlineData(@"C:\x\no-extension")]
    public void Documents_and_media_do_not(string path) => Assert.False(DangerousFiles.RunsWhenOpened(path));

    /// <summary>A start that hands a file to the Windows shell: its program found by the file's kind.</summary>
    private static readonly Regex ShellStart = new(@"new ProcessStartInfo\((?<path>\w+)\)\s*\{[^}]*UseShellExecute = true", RegexOptions.CultureInvariant);

    /// <summary>
    /// Every hand-over of a file to the Windows shell in the editor shell's files (the viewer's among them), as "file:line
    /// member" with what is wrong: the member does not ask <see cref="DangerousFiles.RunsWhenOpened"/> of the very path
    /// before the start, and return when it runs. Comment lines are none.
    /// </summary>
    private static List<string> OpensThatMayRun(IEnumerable<(string File, string[] Lines)> sources)
    {
        var problems = new List<string>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (ShellStart.Match(WriteSites.CodeOf(lines[i])) is not { Success: true } start)
                {
                    continue;
                }

                var (member, from) = WriteSites.MemberAt(lines, i);
                var body = string.Join("\n", lines[from..i].Select(WriteSites.CodeOf));
                var asked = body.IndexOf($"if (DangerousFiles.RunsWhenOpened({start.Groups["path"].Value}))", StringComparison.Ordinal);
                if (asked < 0 || body.IndexOf("return;", asked, StringComparison.Ordinal) < 0)
                {
                    problems.Add($"{file}:{i + 1} {member}");
                }
            }
        }

        return problems;
    }

    [Fact]
    public void The_viewer_never_hands_Windows_a_file_that_would_run()
    {
        var root = SourceTexts.RepositoryRoot();
        var sources = WriteSites.Sources(root).Where(source => Regex.IsMatch(source.File, @"^src/AxKit\.Forms/TextEditorForm(\.\w+)?\.cs$")).ToList();
        Assert.Contains(sources, source => source.File == "src/AxKit.Forms/TextEditorForm.Viewer.cs");
        Assert.Contains(sources.SelectMany(source => source.Lines), line => ShellStart.IsMatch(WriteSites.CodeOf(line)));

        var problems = OpensThatMayRun(sources);

        Assert.True(problems.Count == 0, "Security rule SR-71: A viewer never opens a file that would run when opened: a file handed to the Windows shell without DangerousFiles.RunsWhenOpened of that path, and a return, before it: " + string.Join("; ", problems));
    }

    [Fact]
    public void A_hand_over_without_the_question_or_with_it_after_the_start_is_found()
    {
        string[] lines =
        [
            "    private void Asked(string path)",
            "    {",
            "        if (DangerousFiles.RunsWhenOpened(path))",
            "        {",
            "            return;",
            "        }",
            "        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();",
            "    }",
            "    private void NotAsked(string path)",
            "    {",
            "        // if (DangerousFiles.RunsWhenOpened(path)) in a comment is none",
            "        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();",
            "    }",
            "    private void AskedAfter(string path)",
            "    {",
            "        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();",
            "        if (DangerousFiles.RunsWhenOpened(path))",
            "        {",
            "            return;",
            "        }",
            "    }",
            "    private void AskedOfAnother(string path, string other)",
            "    {",
            "        if (DangerousFiles.RunsWhenOpened(other))",
            "        {",
            "            return;",
            "        }",
            "        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();",
            "    }",
            "    private void NoShell(string path)",
            "    {",
            "        Process.Start(new ProcessStartInfo(path) { UseShellExecute = false })?.Dispose();",
            "    }",
        ];

        Assert.Equal(["src/Planted.cs:12 NotAsked", "src/Planted.cs:16 AskedAfter", "src/Planted.cs:28 AskedOfAnother"], OpensThatMayRun([("src/Planted.cs", lines)]));
    }
}

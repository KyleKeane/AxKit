using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The stack (the root CLAUDE.md, Stack and constraints; docs/axKit/SPEC.md AX-7.1, B-10): WinForms alone, with its native
/// Win32 controls that NVDA reads reliably, and nothing from outside .NET: no NuGet package, no WPF, no web view.
/// Read off the project files and the sources, as <see cref="LayoutTests"/> reads the references. The test projects
/// are the one exception: xunit and its runner are packages, named once in tests/Directory.Build.props and held by
/// the lock files.
/// </summary>
public sealed partial class StackTests
{
    [Fact]
    public void No_project_outside_the_tests_takes_a_package_or_WPF()
    {
        var root = SourceTexts.RepositoryRoot();
        var problems = new List<string>();
        foreach (var file in FilesOutsideTests(root, "*.csproj", "*.props", "*.targets"))
        {
            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                if (Forbidden().IsMatch(line))
                {
                    problems.Add($"{Path.GetRelativePath(root, file)}:{number}: {line.Trim()}");
                }
            }
        }

        Assert.True(problems.Count == 0, "A package, WPF or a web view in a project that ships or builds axKit (zero third-party dependencies, WinForms alone): " + string.Join("; ", problems));
    }

    [Fact]
    public void No_source_outside_the_tests_makes_a_web_view()
    {
        var root = SourceTexts.RepositoryRoot();
        var problems = new List<string>();
        foreach (var file in FilesOutsideTests(root, "*.cs"))
        {
            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                if (!line.TrimStart().StartsWith("//", StringComparison.Ordinal) && WebView().IsMatch(line))
                {
                    problems.Add($"{Path.GetRelativePath(root, file)}:{number}: {line.Trim()}");
                }
            }
        }

        Assert.True(problems.Count == 0, "A web view (NVDA reads native controls reliably; a browser inside a window it does not): " + string.Join("; ", problems));
    }

    /// <summary>
    /// No built program or package is committed (the hard blocks, 2026-12-03): nothing comes into the repository that
    /// was not built from its sources. Every tracked file is asked of git; a copy without git's history (git archive)
    /// is read from the disk, the folders git ignores left out. There is no exception today: the Windows SDK's
    /// packaging tools of <c>tools/sdk</c> are fetched by <c>tools/get-sdk-tools.ps1</c> and ignored, and the build's
    /// output is in bin, obj and publish.
    /// </summary>
    [Fact]
    public void No_tracked_file_is_a_program_or_a_package()
    {
        var root = SourceTexts.RepositoryRoot();
        string[] kinds = [".dll", ".exe", ".nupkg", ".snupkg", ".msi", ".jar"];
        var found = TrackedFiles(root).Where(file => kinds.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)).ToList();
        Assert.True(found.Count == 0, "A program or a package is committed (axKit takes nothing that is not built from its sources; build it, or fetch it with a script as tools/get-sdk-tools.ps1 does): " + string.Join(", ", found));
    }

    /// <summary>The repository's files as git tracks them; without git, the files on disk outside what git ignores.</summary>
    private static List<string> TrackedFiles(string root)
    {
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo("git");
            foreach (var argument in new[] { "-C", root, "ls-files", "-z" })
            {
                start.ArgumentList.Add(argument);
            }

            // Outside call, program, git: lists the files this repository tracks.
            var result = AxKit.Core.ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
            if (!result.Stopped && result.ExitCode == 0 && result.Output.Length > 0)
            {
                return [.. result.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries)];
            }
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // No git on this computer: the disk is read below.
        }

        var separator = Path.DirectorySeparatorChar;
        string[] ignored = ["bin", "obj", ".git", ".vs", "publish", "artifacts", "TestResults", "sdk", "manual_tests"];
        return [.. Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file))
            .Where(file => !file.Split(separator).Any(part => ignored.Contains(part, StringComparer.OrdinalIgnoreCase)))];
    }

    /// <summary>The files of the patterns under <c>src</c> and <c>tools</c>, and those in the repository's root folder itself; build output left out.</summary>
    private static IEnumerable<string> FilesOutsideTests(string root, params string[] patterns)
    {
        var separator = Path.DirectorySeparatorChar;
        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.GetFiles(root, pattern, SearchOption.TopDirectoryOnly))
            {
                yield return file;
            }

            foreach (var folder in new[] { "src", "tools" })
            {
                foreach (var file in Directory.GetFiles(Path.Combine(root, folder), pattern, SearchOption.AllDirectories))
                {
                    if (!file.Contains($"{separator}obj{separator}", StringComparison.Ordinal) && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal)
                        && !file.Contains($"{separator}tools{separator}sdk{separator}", StringComparison.Ordinal))
                    {
                        yield return file;
                    }
                }
            }
        }
    }

    [GeneratedRegex(@"<PackageReference\b|<UseWPF\b|WebView", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();

    /// <summary>WinForms' browser control and WebView2, as a type made or declared.</summary>
    [GeneratedRegex(@"\b(WebBrowser|WebView2?)\b")]
    private static partial Regex WebView();
}

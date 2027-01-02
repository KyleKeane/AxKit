using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The stack (the root CLAUDE.md, Stack and constraints; docs/axKit/SPEC.md AX-7.1, B-10): WinForms alone, with its native
/// Win32 controls that NVDA reads reliably, and nothing from outside .NET: no NuGet package, no WPF, no web view.
/// Read off the project files and the sources, as <see cref="LayoutTests"/> reads the references. The test projects
/// are the one exception: xunit and its runner are packages, named once in tests/Directory.Build.props and held by
/// the lock files.
/// </summary>
[Trait("Holds", "stack")]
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
    /// No built program, package or file of a neural network's weights is committed (the hard blocks, 2026-12-03; the models, 2027-01-01): nothing comes into the repository that
    /// was not built from its sources. Every tracked file is asked of git; a copy without git's history (git archive)
    /// is read from the disk, the folders git ignores left out. There is no exception today: the Windows SDK's
    /// packaging tools of <c>tools/sdk</c> are fetched by <c>tools/get-sdk-tools.ps1</c> and ignored, and the build's
    /// output is in bin, obj and publish.
    /// </summary>
    [Fact]
    public void No_tracked_file_is_a_program_or_a_package()
    {
        var root = SourceTexts.RepositoryRoot();
        string[] kinds = [".dll", ".exe", ".nupkg", ".snupkg", ".msi", ".jar", ".gguf", ".onnx", ".safetensors"];
        var found = TrackedFiles(root).Where(file => kinds.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)).ToList();
        Assert.True(found.Count == 0, "A program, a package or a model is committed (axKit holds no neural network and takes nothing that is not built from its sources; build it, or fetch it with a script as tools/get-sdk-tools.ps1 does): " + string.Join(", ", found));
    }

    /// <summary>
    /// Where packages come from and what a build can reach, read off every tracked project, props, targets and MSBuild
    /// response file (each of these can reach a restore or a build, which neither AXKIT001 nor the word check above
    /// sees). No file sets the restore's sources, its extra sources, its package folder or its locked mode (that one is
    /// tests/Directory.Build.props' own, set to true); the one nuget.config is the root's; a project reference or an
    /// import names a file inside the repository (the one form that is not a plain path is tests/Directory.Build.props'
    /// import of the root's props); and no top folder's name starts with "tests" but tests itself, since the build's
    /// own refusal exempts that folder alone. What no file shows is not held here: the same settings given on a command
    /// line (-p:) or as environment variables (the guard refuses the two restore options of the commands page's own
    /// forms, G5).
    /// </summary>
    [Fact]
    public void No_project_file_changes_where_packages_come_from_or_reaches_outside_the_repository()
    {
        var root = SourceTexts.RepositoryRoot();
        var full = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var tracked = TrackedFiles(root).Select(file => file.Replace('\\', '/')).ToList();
        string[] kinds = [".csproj", ".props", ".targets", ".rsp"];
        const string LockedModeFile = "tests/Directory.Build.props";
        const string RootPropsImport = "$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))";
        var problems = new List<string>();
        foreach (var file in tracked.Where(file => kinds.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)))
        {
            var path = Path.Combine(root, file);
            if (!File.Exists(path))
            {
                continue;
            }

            var text = File.ReadAllText(path);
            var settings = file == LockedModeFile ? text.Replace("<RestoreLockedMode>true</RestoreLockedMode>", string.Empty, StringComparison.Ordinal) : text;
            foreach (Match setting in RestoreSetting().Matches(settings))
            {
                problems.Add($"{file} names {setting.Value} (the restore's sources, package folder and locked mode are set in nuget.config and {LockedModeFile} alone)");
            }

            var folder = Path.GetDirectoryName(path)!;
            foreach (Match reference in ReferenceOrImport().Matches(text))
            {
                var value = reference.Groups["path"].Value;
                if (file == LockedModeFile && value == RootPropsImport)
                {
                    continue;
                }

                var written = value.Replace("$(MSBuildThisFileDirectory)", folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    .Replace("$(MSBuildProjectDirectory)", folder, StringComparison.OrdinalIgnoreCase);
                if (written.Contains("$(", StringComparison.Ordinal) || written.Contains('%'))
                {
                    problems.Add($"{file}: the {reference.Groups["kind"].Value} {value} cannot be read as a path (write a path inside the repository)");
                    continue;
                }

                var target = Path.GetFullPath(Path.Combine(folder, written));
                if (!target.StartsWith(full, StringComparison.OrdinalIgnoreCase))
                {
                    problems.Add($"{file}: the {reference.Groups["kind"].Value} {value} lies outside the repository");
                }
            }
        }

        foreach (var file in tracked)
        {
            if (Path.GetFileName(file).Equals("nuget.config", StringComparison.OrdinalIgnoreCase) && file != "nuget.config")
            {
                problems.Add($"{file} is a second nuget.config (the root's names the one source, nuget.org)");
            }

            var top = file.Split('/')[0];
            if (file.Contains('/', StringComparison.Ordinal) && top.StartsWith("tests", StringComparison.OrdinalIgnoreCase) && !top.Equals("tests", StringComparison.OrdinalIgnoreCase))
            {
                problems.Add($"{file} is in the folder {top}, whose name starts like tests (Directory.Build.targets exempts tests\\ alone)");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Distinct(StringComparer.Ordinal)));
    }

    /// <summary>The repository's files as git tracks them; without git, the files on disk outside what git ignores. Also <see cref="FormerNameTests"/>'s.</summary>
    internal static List<string> TrackedFiles(string root)
    {
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo("git");
            foreach (var argument in new[] { "-C", root, "ls-files", "-z" })
            {
                start.ArgumentList.Add(argument);
            }

            // Outside call, program, git: lists the files this repository tracks.
            var result = AxKit.Core.ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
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

    /// <summary>The settings of NuGet's restore that change where packages come from or how they are held.</summary>
    [GeneratedRegex(@"\b(RestoreSources|RestoreAdditionalProjectSources|RestoreLockedMode|RestorePackagesPath)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RestoreSetting();

    /// <summary>A project reference's Include or an import's Project, with the kind and the path.</summary>
    [GeneratedRegex(@"<(?<kind>ProjectReference|Import)\b[^>]*?\b(Include|Project)\s*=\s*""(?<path>[^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex ReferenceOrImport();

    /// <summary>WinForms' browser control and WebView2, as a type made or declared.</summary>
    [GeneratedRegex(@"\b(WebBrowser|WebView2?)\b")]
    private static partial Regex WebView();
}

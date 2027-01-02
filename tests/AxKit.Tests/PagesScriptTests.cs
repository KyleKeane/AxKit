using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The pages and the quick checks in one run (<c>tools/pages.ps1</c>), run by Windows PowerShell in a folder of the
/// test's own with the real script and a stand-in for every script it runs, and a stand-in <c>dotnet</c> on the path
/// that builds nothing: the scripts run side by side, and each one's lines are printed whole and in the order of the
/// script's lists, as when they ran one after the other; a page that is stale and a check that fails are named as
/// before; without -Check the apps page and the menu paths wait for every page to be written; a script that stops
/// with an error stops a write run after the lines of the scripts before it, and a check run goes on and names it
/// (measured 2026-12-20: one after the other they took three minutes and more). A part whose files are not there fails
/// the check run, or is said to rest where its row says so.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "documents")]
public sealed class PagesScriptTests
{
    /// <summary>A part of a run: its script's name, its kind (page, printed or other) and, in a check run, the files it looks at.</summary>
    private sealed record Part(string Name, string Kind, string[] LooksAt);

    /// <summary>
    /// Every part of a check run and of a write run, in the order the run prints them, as the script itself says
    /// (<c>-Parts</c>): a copy of its lists kept here went stale when api-page joined them (2026-12-22).
    /// </summary>
    private static readonly Lazy<Part[]> CheckParts = new(() => PartsOf(check: true));
    private static readonly Lazy<Part[]> WriteParts = new(() => PartsOf(check: false));

    private static Part[] PartsOf(bool check)
    {
        var root = SourceTexts.RepositoryRoot();
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = root };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(root, "tools", "pages.ps1"), "-Parts" })
        {
            start.ArgumentList.Add(argument);
        }

        if (check)
        {
            start.ArgumentList.Add("-Check");
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "pages.ps1 -Parts did not end");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        var parts = Lines(result).Select(line => line.Split(' ')).Select(words => new Part(words[0], words[1], words[2..])).ToArray();
        Assert.NotEmpty(parts);
        Assert.All(parts, part => Assert.Contains(part.Kind, new[] { "page", "printed", "other" }));
        return parts;
    }

    /// <summary>
    /// A script's stand-in: it notes that it ran and with which switch, writes a host line and an output line, and does
    /// what a file of the folder's behave folder named after it says (fail, stop, wait for another to have run, or
    /// count the pages written before it).
    /// </summary>
    private const string StandIn = """
        param([switch]$Check, [string]$BuiltRunnerFolder)
        $root = Split-Path -Parent $PSScriptRoot
        if ((Split-Path -Leaf $root) -eq 'tools') { $root = Split-Path -Parent $root }
        $name = 'NAME'
        $behave = Join-Path $root "behave\$name.txt"
        $how = if (Test-Path -LiteralPath $behave) { (Get-Content -LiteralPath $behave -Raw).Trim() } else { '' }
        if ($how -like 'wait for *') {
            $other = Join-Path $root ('ran\' + $how.Substring(9))
            $until = [DateTime]::UtcNow.AddSeconds(60)
            while (-not (Test-Path -LiteralPath $other) -and [DateTime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 50 }
            if (-not (Test-Path -LiteralPath $other)) { Write-Host "${name}: ran alone" }
        }
        if ($how -eq 'count') { Write-Host "${name}: $(@(Get-ChildItem -LiteralPath (Join-Path $root 'ran') -Filter '*.written' -Recurse).Count) pages written before it" }
        Write-Host "${name}: a host line"
        "${name}: an output line"
        if ($how -eq 'stop') { throw "${name} stopped" }
        if (-not $Check) { Set-Content -LiteralPath (Join-Path $root "ran\$name.written") -Value 'written' }
        Set-Content -LiteralPath (Join-Path $root "ran\$name") -Value "$Check"
        if ($how -eq 'fail') { exit 1 }
        exit 0
        """;

    /// <summary>The folder: the real script and its helpers in tools, a stand-in for each script it runs, and a dotnet that builds nothing.</summary>
    private static TempFolder Folder()
    {
        var folder = new TempFolder("pages-script");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var real in new[] { "pages.ps1", "ordinal.ps1", "run-folder.ps1" })
        {
            folder.File("tools/" + real, File.ReadAllText(Path.Combine(tools, real)));
        }

        // A check run's parts are every script the script runs: a write run's are among them.
        foreach (var part in CheckParts.Value)
        {
            folder.File($"tools/{part.Name}.ps1", StandIn.Replace("NAME", part.Name, StringComparison.Ordinal));
        }

        // What each part looks at: a file there by its path alone, a folder by one file of its own.
        foreach (var path in CheckParts.Value.SelectMany(part => part.LooksAt).Distinct())
        {
            if (Path.HasExtension(path))
            {
                folder.File(path, string.Empty);
            }
            else
            {
                folder.File(path + "/a-file.txt", string.Empty);
            }
        }

        // A part in a folder of its own (the checker of the core) notes its run in one too.
        folder.File("ran/.keep", string.Empty);
        folder.File("ran/Core/.keep", string.Empty);
        // The runner's project is not there, so the script builds the runner for the run alone, with this dotnet,
        // which fails at once and ends no build server of the computer's.
        folder.File("bin-stand-in/dotnet.cmd", "@exit /b 1\r\n");
        return folder;
    }

    private static ProcessResult Pages(TempFolder folder, bool check)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = folder.Path };
        start.Environment["PATH"] = Path.Combine(folder.Path, "bin-stand-in") + ";" + Environment.GetEnvironmentVariable("PATH");
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(folder.Path, "tools", "pages.ps1") })
        {
            start.ArgumentList.Add(argument);
        }

        if (check)
        {
            start.ArgumentList.Add("-Check");
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "pages.ps1 did not end");
        return result;
    }

    private static string[] Lines(ProcessResult result) =>
        [.. result.Printed.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];

    [Fact]
    public void The_scripts_run_side_by_side_and_each_ones_lines_come_whole_in_the_order_of_the_list()
    {
        using var folder = Folder();
        var names = CheckParts.Value.Select(part => part.Name).ToArray();
        // The first script waits until the last has run: one after the other, it would wait in vain and say so.
        folder.File($"behave/{names[0]}.txt", $"wait for {names[^1]}");

        var result = Pages(folder, check: true);

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        var expected = names.SelectMany(name => new[] { $"{name}: a host line", $"{name}: an output line" })
            .Append("Every quick check passed: the pages, the sources of the printed pages, the menu paths, the record of the outside programs, the scripts, the packages, the record of the planted faults.");
        Assert.Equal(expected, Lines(result));
        Assert.All(names, name => Assert.Equal("True", File.ReadAllText(Path.Combine(folder.Path, "ran", name)).Trim()));
    }

    [Fact]
    public void A_stale_page_and_a_failed_check_are_named_as_before()
    {
        using var folder = Folder();
        folder.File("behave/cases.txt", "fail");
        folder.File("behave/touches.txt", "fail");
        folder.File("behave/script-lint.txt", "fail");

        var result = Pages(folder, check: true);

        Assert.Equal(1, result.ExitCode);
        var lines = Lines(result);
        Assert.Equal(
            [
                @"Stale: tools\cases.ps1. Run tools\pages.ps1 (without -Check), which writes every page, and commit what it writes.",
                @"tools\touches.ps1 -Check failed: correct the source its lines name",
                @"tools\script-lint.ps1 -Check failed: correct the scripts as its lines say",
            ],
            lines[^3..]);
        Assert.Contains("packages: an output line", lines);
    }

    [Fact]
    public void Without_check_the_apps_page_and_the_menu_paths_wait_for_every_page_to_be_written()
    {
        using var folder = Folder();
        folder.File("behave/apps-page.txt", "count");
        folder.File("behave/doc-menus.txt", "count");
        folder.File("behave/touches.txt", "fail");

        var result = Pages(folder, check: false);

        Assert.Equal(1, result.ExitCode);
        var lines = Lines(result);
        var written = WriteParts.Value;
        // Every page of a write run is written (workflows writes the key map and the families page itself, so they
        // are not among them): the apps page waits for the others, the menu paths for all of them.
        var pageCount = written.Count(part => part.Kind == "page");
        Assert.Contains($"apps-page: {pageCount - 1} pages written before it", lines);
        Assert.Contains($"doc-menus: {pageCount} pages written before it", lines);
        Assert.Contains(@"tools\touches.ps1 -Check failed.", lines);
        Assert.DoesNotContain("Every page is written.", lines);
        Assert.False(File.Exists(Path.Combine(folder.Path, "ran", "key-map")), "the key map is workflows.ps1's to write");
        Assert.False(File.Exists(Path.Combine(folder.Path, "ran", "families")), "the families page is workflows.ps1's to write");
        Assert.All(
            CheckParts.Value.Where(part => written.All(other => other.Name != part.Name)),
            part => Assert.False(File.Exists(Path.Combine(folder.Path, "ran", part.Name)), $"{part.Name} is no part of a write run, and ran"));
        Assert.All(written, part => Assert.Equal(
            part.Kind == "page" ? "False" : "True", File.ReadAllText(Path.Combine(folder.Path, "ran", part.Name)).Trim()));
        // The order of the lines is the order of the parts: the pages, then the printed pages, then the menu paths.
        Assert.Equal(
            written.Select(part => $"{part.Name}: an output line"),
            lines.Where(line => line.EndsWith(": an output line", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_check_run_goes_on_after_a_script_that_stops_and_names_each_that_stopped_or_failed()
    {
        using var folder = Folder();
        folder.File("behave/apps-page.txt", "stop");
        folder.File("behave/trust.txt", "stop");
        folder.File("behave/rules.txt", "fail");

        var result = Pages(folder, check: true);

        Assert.Equal(1, result.ExitCode);
        var lines = Lines(result);
        // Every other script ran and printed its lines.
        Assert.All(CheckParts.Value, part => Assert.Contains($"{part.Name}: an output line", lines));
        Assert.Equal(
            [
                @"tools\apps-page.ps1 stopped with an error: apps-page stopped",
                @"tools\trust.ps1 stopped with an error: trust stopped",
                @"tools\rules.ps1 -Check failed: correct the source its lines name",
            ],
            lines[^3..]);
    }

    [Fact]
    public void A_part_with_nothing_to_look_at_fails_the_check_and_one_whose_row_rests_says_so()
    {
        // The old windows gone: every part that looks at their code has nothing to look at, and none passes over it.
        const string Window = "src/AxKit.Forms/AxKitForm.cs";
        var without = CheckParts.Value.Where(part => part.LooksAt.Contains(Window)).Select(part => part.Name).ToArray();
        // The tables of these outlive the windows they describe, so their rows name the windows' code too.
        Assert.All(new[] { "cases", "families", "sounds-page", "capabilities" }, name => Assert.Contains(name, without));
        using var folder = Folder();
        File.Delete(Path.Combine(folder.Path, Window));

        var failed = Pages(folder, check: true);

        Assert.Equal(1, failed.ExitCode);
        Assert.Equal(without.Select(name => $@"tools\{name}.ps1 looked at nothing: {Window} is not there"), Lines(failed)[^without.Length..]);
        Assert.All(without, name => Assert.False(File.Exists(Path.Combine(folder.Path, "ran", name)), $"{name} ran with nothing to look at"));
        Assert.All(
            CheckParts.Value.Where(part => !without.Contains(part.Name)),
            part => Assert.True(File.Exists(Path.Combine(folder.Path, "ran", part.Name)), $"{part.Name} did not run"));

        // Each of them given a row that it rests: the run passes and says which were not checked. A row of a part whose
        // files are there (packages) changes nothing: it runs.
        var script = Path.Combine(folder.Path, "tools", "pages.ps1");
        var text = File.ReadAllText(script);
        Assert.Contains("$rests = @{}", text, StringComparison.Ordinal);
        File.WriteAllText(script, text.Replace("$rests = @{}", "$rests = @{ " + string.Join("; ", without.Append("packages").Select(name => $"'{name}' = 'step 5'")) + " }", StringComparison.Ordinal));
        File.Delete(Path.Combine(folder.Path, "ran", "packages"));

        var rested = Pages(folder, check: true);

        Assert.True(rested.ExitCode == 0, rested.Printed + rested.Error);
        var lines = Lines(rested);
        Assert.Contains($@"tools\cases.ps1 looked at nothing: {Window} is not there. It rests until step 5.", lines);
        Assert.Contains($"At rest, so not checked: {string.Join(", ", without)}.", lines);
        Assert.True(File.Exists(Path.Combine(folder.Path, "ran", "packages")), "a row that rests kept a part with its files from running");
    }

    [Fact]
    public void A_part_whose_folder_is_there_and_holds_no_file_fails_the_check()
    {
        const string Scripts = "tests/scripts";
        var without = CheckParts.Value.Where(part => part.LooksAt.Contains(Scripts)).Select(part => part.Name).ToArray();
        Assert.NotEmpty(without);
        using var folder = Folder();
        File.Delete(Path.Combine(folder.Path, Scripts, "a-file.txt"));
        // What a build left behind, and an app's folder with nothing in it, are no file to look at.
        folder.File(Scripts + "/obj/left.txt", string.Empty);
        Directory.CreateDirectory(Path.Combine(folder.Path, Scripts, "axFile"));

        var failed = Pages(folder, check: true);

        Assert.Equal(1, failed.ExitCode);
        Assert.Equal(without.Select(name => $@"tools\{name}.ps1 looked at nothing: {Scripts} holds no file"), Lines(failed)[^without.Length..]);

        // One file deeper down is enough.
        folder.File(Scripts + "/axFile/one.txt", string.Empty);
        var passed = Pages(folder, check: true);
        Assert.True(passed.ExitCode == 0, passed.Printed + passed.Error);
    }

    /// <summary>Every part of a check run has its row of what it looks at, and all of it is there in this repository today.</summary>
    [Fact]
    public void Every_part_of_a_check_run_says_what_it_looks_at()
    {
        var root = SourceTexts.RepositoryRoot();
        Assert.All(CheckParts.Value, part =>
        {
            Assert.True(part.LooksAt.Length > 0, $"{part.Name} has no row in $looksAt of tools/pages.ps1");
            Assert.All(part.LooksAt, path => Assert.True(Path.Exists(Path.Combine(root, path)), $"{part.Name} looks at {path}, which is not there"));
        });
    }

    [Fact]
    public void A_script_that_stops_with_an_error_stops_a_write_run_after_the_lines_before_it()
    {
        using var folder = Folder();
        folder.File("behave/cases.txt", "stop");

        var result = Pages(folder, check: false);

        Assert.NotEqual(0, result.ExitCode);
        var lines = Lines(result);
        Assert.Contains("workflows: an output line", lines);
        Assert.Contains("cases: an output line", lines);
        Assert.DoesNotContain("sounds-page: a host line", lines);
        Assert.DoesNotContain("Every page is written.", lines);
        Assert.Contains("cases stopped", result.Printed + result.Error);
    }

    [Fact]
    public void The_list_of_the_files_written_names_only_files_there_and_every_page_that_says_a_page_script_writes_it()
    {
        // touches.ps1 and doc-menus.ps1 read the generated pages from this one list (-Written); their own lists had
        // drifted (2026-12-21). The list is held to the pages on disk, in this repository, both ways.
        var root = SourceTexts.RepositoryRoot();
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = root };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(root, "tools", "pages.ps1"), "-Written" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "pages.ps1 -Written did not end");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        var patterns = Lines(result);
        Assert.NotEmpty(patterns);
        var files = Directory.GetFiles(Path.Combine(root, "docs"), "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .ToArray();
        var asRegex = patterns.Select(pattern => new System.Text.RegularExpressions.Regex(
            "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace(@"\*", "[^/]*", StringComparison.Ordinal) + "$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToArray();
        for (var index = 0; index < patterns.Length; index++)
        {
            Assert.True(files.Any(asRegex[index].IsMatch), $"pages.ps1 -Written names {patterns[index]}, and no file under docs is so named.");
        }

        var page = new System.Text.RegularExpressions.Regex("Written by `tools/(?:Core/)?[a-z-]+\\.ps1`|`tools/[a-z-]+\\.ps1` writes this page");
        foreach (var file in files.Where(file => file.EndsWith(".md", StringComparison.Ordinal)))
        {
            var head = string.Join("\n", File.ReadLines(Path.Combine(root, file)).Take(6));
            if (page.IsMatch(head))
            {
                Assert.True(asRegex.Any(pattern => pattern.IsMatch(file)), $"{file} says a page script writes it, and pages.ps1 -Written does not name it.");
            }
        }
    }
}

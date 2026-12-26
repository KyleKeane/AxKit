using System.Diagnostics;
using System.Globalization;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>nvda-pass.ps1 -List</c>, on a copy of the script with scripts of the test's own: it prints what a pass would play,
/// each script with its class, and ends before anything is built, checked, spoken or taken, so that <c>-Class</c> and
/// <c>-Only</c> are tested without a pass (docs/axKit/automation.md section 3, "Two classes"), and so are the parts of
/// <c>-Part</c> and <c>-Of</c> (section 3, "The whole pass in parts"), with the copy of the report the pass keeps at its
/// end. The pass itself is never run here.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class NvdaPassListTests
{
    private static TempFolder Repository()
    {
        var repository = new TempFolder("nvda-pass-list");
        var root = SourceTexts.RepositoryRoot();
        repository.File("nvda-pass.ps1", File.ReadAllText(Path.Combine(root, "nvda-pass.ps1")));
        repository.File("tools/spoken-countdown.ps1", File.ReadAllText(Path.Combine(root, "tools", "spoken-countdown.ps1")));
        // The list of the scripts the pass leaves out (docs/axKit/test-build.json's testAlone), read through build-kind.ps1.
        repository.File("tools/build-kind.ps1", File.ReadAllText(Path.Combine(root, "tools", "build-kind.ps1")));
        repository.File("docs/axKit/test-build.json", File.ReadAllText(Path.Combine(root, "docs", "axKit", "test-build.json")));
        repository.File("tests/scripts/axOne/01-open.txt", "# Workflow: Open one\nstart one\n");
        repository.File("tests/scripts/axOne/message.txt", "What a script sends.\n");
        repository.File("tests/scripts/axTwo/01-open.txt", "# Workflow: Open two\nstart two\n");
        repository.File("tests/nvda-scripts/axOne-enter-twice.txt", "# Workflow: Enter twice\n# Class: refinement\n# Needs: the foreground.\nstart one\n");
        repository.File("tests/nvda-scripts/axOne-send.txt", "# Workflow: Send\n# Class: workflow\nstart one\n");
        repository.File("tests/nvda-scripts/axTwo-edge.txt", "# Workflow: Edge\n# Class: refinement\nstart two\n");
        return repository;
    }

    /// <summary>
    /// A repository whose parts are worth cutting: axOne with four scripts (and a file that is no script), axThree with
    /// two, axTwo with one, in that order of their folders, and the three NVDA-only scripts: ten scripts.
    /// </summary>
    private static TempFolder PartsRepository()
    {
        var repository = Repository();
        repository.File("tests/scripts/axOne/02-type.txt", "# Workflow: Type one\nstart one\n");
        repository.File("tests/scripts/axOne/03-read.txt", "# Workflow: Read one\nstart one\n");
        repository.File("tests/scripts/axOne/04-close.txt", "# Workflow: Close one\nstart one\n");
        repository.File("tests/scripts/axThree/01-open.txt", "# Workflow: Open three\nstart three\n");
        repository.File("tests/scripts/axThree/02-close.txt", "# Workflow: Close three\nstart three\n");
        return repository;
    }

    private static (int Code, string[] Lines) Run(TempFolder repository, params string[] arguments) =>
        RunScript(repository, "nvda-pass.ps1", arguments);

    private static (int Code, string[] Lines) RunScript(TempFolder repository, string script, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = repository.Path };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, script) }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{script} did not end");
        return (result.ExitCode, result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));
    }

    /// <summary>The scripts of one part as <c>-List -Part</c> prints them, without the closing line.</summary>
    private static string[] PartScripts(TempFolder repository, int part, int of)
    {
        var (code, lines) = Run(repository, "-List", "-Part", part.ToString(CultureInfo.InvariantCulture), "-Of", of.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(0, code);
        Assert.Equal($"{lines.Length - 1} script(s) part {part} of {of} would play; nothing was started.", lines[^1]);
        return lines[..^1];
    }

    [Fact]
    public void List_prints_every_script_with_its_class_and_starts_nothing()
    {
        using var repository = Repository();

        var (code, lines) = Run(repository, "-List");

        Assert.Equal(0, code);
        Assert.Equal(
            [
                @"axOne\01-open.txt: workflow",
                @"axTwo\01-open.txt: workflow",
                @"zz-nvda\axOne-enter-twice.txt: refinement",
                @"zz-nvda\axOne-send.txt: workflow",
                @"zz-nvda\axTwo-edge.txt: refinement",
                "5 script(s) a pass would play; nothing was started.",
            ],
            lines);
        // Nothing was gathered into a pass's folder of the repository's own.
        Assert.False(Directory.Exists(Path.Combine(repository.Path, "scripts")));
    }

    [Fact]
    public void A_class_keeps_its_scripts_alone_with_an_app_and_with_only()
    {
        using var repository = Repository();

        Assert.Equal(
            [@"zz-nvda\axOne-enter-twice.txt: refinement", @"zz-nvda\axTwo-edge.txt: refinement", "2 script(s) a pass would play; nothing was started."],
            Run(repository, "-Class", "refinement", "-List").Lines);
        Assert.Equal(
            [@"axOne\01-open.txt: workflow", @"zz-nvda\axOne-send.txt: workflow", "2 script(s) a pass would play; nothing was started."],
            Run(repository, "axOne", "-Class", "Workflow", "-List").Lines);
        Assert.Equal(
            [@"zz-nvda\axTwo-edge.txt: refinement", "1 script(s) a pass would play; nothing was started."],
            Run(repository, "-Class", "refinement", "-Only", "*edge*", "-List").Lines);
    }

    [Fact]
    public void A_word_that_is_no_class_is_refused_and_a_class_with_no_script_plays_nothing()
    {
        using var repository = Repository();

        var refused = Run(repository, "-Class", "polish", "-List");
        Assert.Equal(2, refused.Code);
        Assert.Equal(["Not started: polish is no class of the scripts heard with NVDA. The two are workflow and refinement."], refused.Lines);

        var none = Run(repository, "axTwo", "-Class", "refinement", "-Only", "01-*", "-List");
        Assert.Equal(1, none.Code);
        Assert.Equal(["No script of the class refinement matching 01-*."], none.Lines);
    }

    [Fact]
    public void The_parts_hold_every_script_once_in_the_pass_order_and_the_nvda_only_scripts_in_one_part()
    {
        using var repository = PartsRepository();
        var whole = Run(repository, "-List").Lines[..^1];
        Assert.Equal(10, whole.Length);

        // Two parts and three keep the folders whole; five cut a folder, since four folders do not make five parts.
        foreach (var of in new[] { 2, 3, 5 })
        {
            var parts = Enumerable.Range(1, of).Select(part => PartScripts(repository, part, of)).ToList();

            Assert.All(parts, part => Assert.NotEmpty(part));
            Assert.Equal(whole, parts.SelectMany(part => part));
            Assert.Single(parts, part => part.Any(line => line.StartsWith(@"zz-nvda\", StringComparison.Ordinal)));
            Assert.Contains(parts, part => part.Count(line => line.StartsWith(@"zz-nvda\", StringComparison.Ordinal)) == 3);
        }
    }

    [Fact]
    public void List_of_prints_every_part_with_its_count_and_the_same_every_time()
    {
        using var repository = PartsRepository();

        var three = Run(repository, "-List", "-Of", "3");
        Assert.Equal(0, three.Code);
        Assert.Equal(
            [
                "Part 1 of 3: 4 script(s): axOne 4.",
                "Part 2 of 3: 3 script(s): axThree 2, axTwo 1.",
                "Part 3 of 3: 3 script(s): zz-nvda 3.",
                "10 script(s) in 3 parts; nothing was started.",
            ],
            three.Lines);
        Assert.Equal(three.Lines, Run(repository, "-List", "-Of", "3").Lines);

        // Four folders for five parts: the cuts go between scripts, and the NVDA-only scripts stay together.
        Assert.Equal(
            [
                "Part 1 of 5: 3 script(s): axOne 3.",
                "Part 2 of 5: 2 script(s): axOne 1, axThree 1.",
                "Part 3 of 5: 1 script(s): axThree 1.",
                "Part 4 of 5: 1 script(s): axTwo 1.",
                "Part 5 of 5: 3 script(s): zz-nvda 3.",
                "10 script(s) in 5 parts; nothing was started.",
            ],
            Run(repository, "-List", "-Of", "5").Lines);

        // The other options choose the scripts first: the workflows alone, in two parts.
        Assert.Equal(
            ["Part 1 of 2: 4 script(s): axOne 4.", "Part 2 of 2: 4 script(s): axThree 2, axTwo 1, zz-nvda 1.", "8 script(s) in 2 parts; nothing was started."],
            Run(repository, "-Class", "workflow", "-List", "-Of", "2").Lines);
    }

    [Fact]
    public void A_part_beside_only_a_part_outside_the_parts_and_too_many_parts_are_refused()
    {
        using var repository = PartsRepository();

        var only = Run(repository, "-Part", "1", "-Of", "2", "-Only", "*edge*", "-List");
        Assert.Equal(2, only.Code);
        Assert.Equal(["Not started: -Part and -Of split the whole pass and -Only picks scripts by hand; give one or the other."], only.Lines);

        var outside = Run(repository, "-Part", "3", "-Of", "2", "-List");
        Assert.Equal(2, outside.Code);
        Assert.Equal(["Not started: there is no part 3 of 2; the parts are 1 to 2."], outside.Lines);

        var without = Run(repository, "-Part", "2", "-List");
        Assert.Equal(2, without.Code);
        Assert.Equal(["Not started: -Part needs -Of, the number of parts the pass is split into, 1 or more."], without.Lines);

        var many = Run(repository, "-List", "-Of", "11");
        Assert.Equal(2, many.Code);
        Assert.Equal(["Not started: 10 script(s) do not make 11 parts."], many.Lines);

        // The two refinements are both NVDA-only scripts, which stay in one part: they make no two parts.
        var together = Run(repository, "-Class", "refinement", "-List", "-Of", "2");
        Assert.Equal(2, together.Code);
        Assert.Equal(["Not started: 2 script(s) do not make 2 parts."], together.Lines);

        var both = Run(repository, "-Build", "-NoBuild", "-List");
        Assert.Equal(2, both.Code);
        Assert.Equal(["Not started: -Build and -NoBuild say the opposite; give one of them."], both.Lines);
    }

    /// <summary>
    /// The pass plays the published Release, which has none of the window scripts' switches (docs/axKit/test-build.json;
    /// the maintainer's decision of 2026-12-26): each script the list's testAlone names is left out by name, with one
    /// line, whatever -Only or -Class asks, and the parts are cut from what is left.
    /// </summary>
    [Fact]
    public void A_script_the_list_plays_in_Test_alone_is_left_out_with_one_line()
    {
        using var repository = Repository();
        repository.File("tests/scripts/axOne/02-switch.txt", "# Workflow: Switch one\nlaunch one --door words\n");
        repository.File("tests/nvda-scripts/axTwo-switch.txt", "# Workflow: Switch two\n# Class: workflow\nlaunch two --door words\n");
        repository.File("docs/axKit/test-build.json", """
            { "play": "Test", "ship": "Release", "marker": "Marker", "testAlone": [ "tests/scripts/axOne/02-switch.txt", "tests/nvda-scripts/axTwo-switch.txt" ] }
            """);

        var (code, lines) = Run(repository, "-List");

        Assert.Equal(0, code);
        Assert.Equal(
            [
                @"Left out of the pass: axOne\02-switch.txt starts a window with a switch the published Release does not have (docs/axKit/test-build.json); it is played in Test before a release.",
                @"Left out of the pass: zz-nvda\axTwo-switch.txt starts a window with a switch the published Release does not have (docs/axKit/test-build.json); it is played in Test before a release.",
                @"axOne\01-open.txt: workflow",
                @"axTwo\01-open.txt: workflow",
                @"zz-nvda\axOne-enter-twice.txt: refinement",
                @"zz-nvda\axOne-send.txt: workflow",
                @"zz-nvda\axTwo-edge.txt: refinement",
                "5 script(s) a pass would play; nothing was started.",
            ],
            lines);

        var asked = Run(repository, "-Only", "*switch*", "-List");
        Assert.Equal(1, asked.Code);
        Assert.Equal("No script matching *switch*.", asked.Lines[^1]);
    }

    /// <summary>
    /// The list's testAlone is every window script that starts a window with one of the list's switches, and no other
    /// (finding 3 of the reading of 2026-12-26): a line that starts or launches the switch's app with the switch, in
    /// tests/scripts or tests/nvda-scripts. A new script with a switch that the list does not name fails here, before a
    /// pass leaves a refusal on the screen; a listed script that holds no switch fails too.
    /// </summary>
    [Fact]
    public void The_scripts_the_pass_leaves_out_are_those_that_take_a_switch()
    {
        var root = SourceTexts.RepositoryRoot();
        var list = AxKit.Core.JsonText.Parse(File.ReadAllText(Path.Combine(root, "docs", "axKit", "test-build.json")))!;
        var switches = list["switches"]!.AsArray()
            .Select(entry => (Verb: entry!["app"]!.GetValue<string>()[2..].ToLowerInvariant(), Switch: entry!["switch"]!.GetValue<string>()))
            .ToList();
        var scripts = Directory.EnumerateFiles(Path.Combine(root, "tests", "scripts"), "*.txt", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(root, "tests", "nvda-scripts"), "*.txt"));
        var found = new List<string>();
        foreach (var script in scripts)
        {
            var takes = File.ReadLines(script).Select(line => line.Trim()).Where(line => !line.StartsWith('#')).Any(line => switches.Any(entry =>
                System.Text.RegularExpressions.Regex.Match(line, $@"^(?:start|launch)\s+{entry.Verb}\b(?<rest>.*)$") is { Success: true } start
                && System.Text.RegularExpressions.Regex.IsMatch(start.Groups["rest"].Value, $@"(?:^|\s){System.Text.RegularExpressions.Regex.Escape(entry.Switch)}(?:\s|$)")));
            if (takes)
            {
                found.Add(Path.GetRelativePath(root, script).Replace('\\', '/'));
            }
        }

        var listed = list["testAlone"]!.AsArray().Select(entry => entry!.GetValue<string>()).ToList();
        var missing = found.Except(listed, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var extra = listed.Except(found, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        Assert.True(missing.Count == 0 && extra.Count == 0,
            $"docs/axKit/test-build.json's testAlone differs from the scripts that take a switch: not listed {string.Join(", ", missing)}; listed and taking none {string.Join(", ", extra)}.");
        Assert.True(found.Count > 10, $"{found.Count} script(s) were found taking a switch: the reading looks at nothing.");
    }

    /// <summary>
    /// The copy of a pass's report (tools/keep-report.ps1, which nvda-pass.ps1 calls at the end of every pass), over a
    /// made-up report: named by the day, the time and the part, written through tools/redact.ps1, and not made from a
    /// report older than the run.
    /// </summary>
    [Fact]
    public void The_report_is_kept_redacted_under_the_day_the_time_and_the_part()
    {
        using var repository = new TempFolder("nvda-pass-report");
        var root = SourceTexts.RepositoryRoot();
        foreach (var tool in new[] { "keep-report.ps1", "redact.ps1", "work-folders.ps1" })
        {
            repository.File("tools/" + tool, File.ReadAllText(Path.Combine(root, "tools", tool)));
        }

        repository.File("keep.ps1", """
            param([string]$Report, [string]$Folder)
            . (Join-Path $PSScriptRoot 'tools\keep-report.ps1')
            $at = [datetime]::new(2026, 12, 22, 3, 15, 0)
            $before = (Get-Date).AddMinutes(-5)
            $after = (Get-Date).AddMinutes(5)
            $name = Get-KeptReportName -Prefix 'nvda-report' -At $at -Part 2 -Of 3
            Write-Output $name
            Write-Output (Get-KeptReportName -Prefix 'nvda-report' -At $at)
            Write-Output (Save-KeptReport -Report $Report -Since $before -Name $name -Folder $Folder)
            Write-Output (Save-KeptReport -Report $Report -Since $after -Name 'later.md' -Folder $Folder)
            """);
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var report = repository.File("report.md", $"# The pass\nPASS axOne\\01-open.txt, read from {profile}\\Desktop\\axone.txt\n");
        var kept = Path.Combine(repository.Path, "kept");

        var (code, lines) = RunScript(repository, "keep.ps1", "-Report", report, "-Folder", kept);

        Assert.Equal(0, code);
        Assert.Equal("nvda-report-20261222-0315-part2of3.md", lines[0]);
        Assert.Equal("nvda-report-20261222-0315.md", lines[1]);
        Assert.StartsWith("Report kept: ", lines[2], StringComparison.Ordinal);
        Assert.EndsWith(@"\kept\nvda-report-20261222-0315-part2of3.md", lines[2], StringComparison.Ordinal);
        Assert.DoesNotContain(profile, lines[2], StringComparison.OrdinalIgnoreCase);
        Assert.Equal("No report kept: this run wrote none.", lines[3]);
        Assert.Equal(4, lines.Length);

        var copy = File.ReadAllText(Path.Combine(kept, "nvda-report-20261222-0315-part2of3.md"));
        Assert.Equal("# The pass\nPASS axOne\\01-open.txt, read from %USERPROFILE%\\Desktop\\axone.txt\n", copy.ReplaceLineEndings("\n"));
        Assert.False(File.Exists(Path.Combine(kept, "later.md")));
    }
}

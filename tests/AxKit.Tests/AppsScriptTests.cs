using System.Diagnostics;
using AxKit.Core;
using AxKit.Core.Contracts;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The list of the apps the scripts share (<c>tools/apps.ps1</c>), run by Windows PowerShell on this repository and on
/// planted ones with none of the old code: while Dispatch.cs is there it is read, and without it the contract table of
/// the apps, every row of it. Two scripts that stand on the list, <c>tools/outside-calls.ps1</c> and
/// <c>tools/window-passes.ps1</c>, are run in such a repository too: each says what is not there and passes over nothing.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class AppsScriptTests
{
    private const string Table = "src/AxKit.Core/Contracts/AppTable.cs";

    private static ProcessResult Start(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{program} {string.Join(' ', arguments)} did not end");
        return result;
    }

    private static ProcessResult Script(string root, string name, params string[] arguments) =>
        Start(SystemPrograms.PowerShell, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(root, "tools", name), .. arguments]);

    /// <summary>The apps the script gives for a root, each as "name verb project".</summary>
    private static ProcessResult Apps(string root) => Start(
        SystemPrograms.PowerShell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command",
        $"$ErrorActionPreference = 'Stop'; . '{Path.Combine(SourceTexts.RepositoryRoot(), "tools", "apps.ps1")}'; try {{ Get-AxKitApps '{root}' | ForEach-Object {{ $_.Name + ' ' + $_.Verb + ' ' + $_.Project }} }} catch {{ $_.Exception.Message; exit 1 }}");

    private static string[] Lines(ProcessResult result)
    {
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        return [.. result.Printed.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];
    }

    private static string Real(string path) => File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), path));

    /// <summary>A repository with the contract table and the tools named, and none of the old code.</summary>
    private static TempFolder WithoutTheOldCode(params string[] tools)
    {
        var folder = new TempFolder("apps-script");
        folder.File(Table, Real(Table));
        foreach (var tool in tools)
        {
            folder.File("tools/" + tool, Real("tools/" + tool));
        }

        return folder;
    }

    [Fact]
    public void While_Dispatch_is_there_the_list_is_its_apps()
    {
        Assert.Equal(Dispatch.Apps.Select(app => $"{app.Name} {app.Verb} {app.Project}"), Lines(Apps(SourceTexts.RepositoryRoot())));
    }

    [Fact]
    public void Without_Dispatch_the_list_is_every_row_of_the_contract_table()
    {
        using var folder = WithoutTheOldCode();

        Assert.Equal(AppTable.Rows.Select(row => $"{row.Name} {row.Word} Ax{row.Name[2..]}"), Lines(Apps(folder.Path)));
    }

    [Fact]
    public void A_row_of_another_form_and_a_repository_without_a_list_stop_the_script()
    {
        using var folder = WithoutTheOldCode();
        folder.File(Table, Real(Table).Replace("new(AppId.File, \"axFile\"", "new AppRow(AppId.File, \"axFile\"", StringComparison.Ordinal));
        var rows = AppTable.Rows.Count;

        var unread = Apps(folder.Path);
        Assert.Equal(1, unread.ExitCode);
        Assert.Contains($"{rows - 1} of the {rows} rows", unread.Printed, StringComparison.Ordinal);

        File.Delete(Path.Combine(folder.Path, Table));
        var none = Apps(folder.Path);
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("No list of the apps", none.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Outside_calls_fail_without_the_door_and_are_counted_only_while_its_row_says_that_it_rests()
    {
        using var folder = WithoutTheOldCode("outside-calls.ps1", "apps.ps1", "ordinal.ps1", "place-patterns.ps1");
        folder.File("docs/axKit/.keep", string.Empty);
        const string Call = "public static class Runner\n{\n    public static void Go()\n    {\n        // Outside call, program, Windows: opens a page.\n        Process.Start(\"a\");\n    }\n}\n";
        const string NoDoor = "No file of src declares AxKit.Core/ToolDoor, so no call was held to it: 1 call(s) ask no door. The door rests until step 9.";
        folder.File("src/AxFile/Runner.cs", Call);

        // The door gone and no row: the call that asks none is refused, and nothing is written.
        var gone = Script(folder.Path, "outside-calls.ps1");
        Assert.Equal(1, gone.ExitCode);
        Assert.Contains("asks no door, and the door is not there", gone.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("so no call was held to it", gone.Printed, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(folder.Path, "docs", "axKit", "outside-calls.md")), "a refused run wrote the page");

        // The row, empty in the repository, says that the door rests.
        var script = Real("tools/outside-calls.ps1");
        Assert.Contains("$doorRests = @{}", script, StringComparison.Ordinal);
        folder.File("tools/outside-calls.ps1", script.Replace("$doorRests = @{}", "$doorRests = @{ 'ToolDoor' = 'step 9' }", StringComparison.Ordinal));

        var written = Script(folder.Path, "outside-calls.ps1");
        Assert.True(written.ExitCode == 0, written.Printed + written.Error);
        Assert.Contains(NoDoor, written.Printed, StringComparison.Ordinal);
        Assert.Contains("**axFile**, `src/AxFile/Runner.cs`", File.ReadAllText(Path.Combine(folder.Path, "docs", "axKit", "outside-calls.md")), StringComparison.Ordinal);
        var current = Script(folder.Path, "outside-calls.ps1", "-Check");
        Assert.True(current.ExitCode == 0, current.Printed + current.Error);
        Assert.Contains(NoDoor, current.Printed, StringComparison.Ordinal);

        // The comment taken off: refused, with or without the door.
        folder.File("src/AxFile/Runner.cs", Call.Replace("// Outside call, program, Windows: opens a page.", "// Opens a page.", StringComparison.Ordinal));
        var bare = Script(folder.Path, "outside-calls.ps1", "-Check");
        Assert.Equal(1, bare.ExitCode);
        Assert.Contains("Process.Start has no 'Outside call, program,", bare.Printed, StringComparison.Ordinal);

        // The door there again, in any file: a call that does not ask it is refused, as ever, whatever the row says.
        folder.File("src/AxFile/Runner.cs", Call);
        folder.File("src/AxKit.Core/Gate.cs", "public static class ToolDoor { }\n");
        var unasked = Script(folder.Path, "outside-calls.ps1", "-Check");
        Assert.Equal(1, unasked.ExitCode);
        Assert.Contains("asks no door", unasked.Printed, StringComparison.Ordinal);

        Directory.Delete(Path.Combine(folder.Path, "src"), recursive: true);
        var nothing = Script(folder.Path, "outside-calls.ps1", "-Check");
        Assert.Equal(1, nothing.ExitCode);
        Assert.Contains("nothing was looked at", nothing.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Window_passes_without_a_window_or_a_record_say_so_and_a_release_still_waits()
    {
        using var folder = WithoutTheOldCode("window-passes.ps1", "window-run.ps1", "apps.ps1", "ordinal.ps1", "build-kind.ps1");
        folder.File("docs/axKit/test-build.json", Real("docs/axKit/test-build.json"));
        folder.File("src/AxRead/ReadForm.cs", "class ReadForm { }\n");
        Assert.Equal(0, Start("git", "-C", folder.Path, "init", "-q", "-b", "main").ExitCode);

        var check = Script(folder.Path, "window-passes.ps1", "-Check");

        Assert.Equal(1, check.ExitCode);
        var lines = check.Printed.Split('\n').Select(line => line.Trim()).ToArray();
        Assert.Contains(@"docs\axKit\workflow-record.json is not there: no pass is recorded.", lines);
        Assert.Contains($"No folder in src, so no window to check, and a release waits for it: {string.Join(", ", AppTable.Rows.Select(row => row.Name).Where(name => name != "axRead"))}.", lines);
        Assert.Contains("axRead has no recorded pass of its window checks: run its scripts with --record.", lines);
        Assert.Contains($"0 app(s) current, {AppTable.Rows.Count} changed", check.Printed, StringComparison.Ordinal);

        // An app with no folder asked for by name: refused with the same line, and nothing is played.
        var only = Script(folder.Path, "window-passes.ps1", "-Run", "-Only", "axFile");
        Assert.Equal(2, only.ExitCode);
        Assert.Equal("No folder in src, so no window to check, and a release waits for it: axFile.", only.Printed.Trim());

        File.Delete(Path.Combine(folder.Path, Table));
        var none = Script(folder.Path, "window-passes.ps1", "-Check");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("No list of the apps is there", none.Printed, StringComparison.Ordinal);
    }
}

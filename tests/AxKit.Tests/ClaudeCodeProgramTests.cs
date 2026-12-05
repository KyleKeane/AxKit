using AxKit.Core;

namespace AxKit.Tests;

/// <summary>Where Claude Code is looked for (axChatCloud FR-1.2, mcp.md MC-6.8), one search for axChatCloud and the AI tools registration.</summary>
public sealed class ClaudeCodeProgramTests
{
    [Fact]
    public void An_explicit_path_is_the_only_place_tried()
    {
        Assert.Equal([@"C:\tools\claude.cmd"], ClaudeCodeProgram.Candidates(@"C:\tools\claude.cmd", @"C:\one;C:\two"));
    }

    [Fact]
    public void The_PATH_folders_come_first_with_both_names_then_the_installer_folder_then_npm()
    {
        var candidates = ClaudeCodeProgram.Candidates(null, @"C:\one;relative;C:\two");
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        Assert.Equal(
        [
            @"C:\one\claude.exe", @"C:\one\claude.cmd",
            @"C:\two\claude.exe", @"C:\two\claude.cmd",
            Path.Combine(profile, ".local", "bin", "claude.exe"),
            Path.Combine(appData, "npm", "claude.cmd"),
        ], candidates);
    }

    [Fact]
    public void Find_takes_the_first_candidate_that_exists_and_a_cmd_earlier_on_the_PATH_wins()
    {
        using var first = new TempFolder("axkit-claude-first");
        using var second = new TempFolder("axkit-claude-second");
        File.WriteAllText(Path.Combine(first.Path, "claude.cmd"), "@echo off");
        File.WriteAllText(Path.Combine(second.Path, "claude.exe"), string.Empty);
        Assert.Equal(Path.Combine(first.Path, "claude.cmd"), ClaudeCodeProgram.Find(null, $"{first.Path};{second.Path}"));
        Assert.Equal(Path.Combine(second.Path, "claude.exe"), ClaudeCodeProgram.Find(null, $"{second.Path};{first.Path}"));
    }

    [Fact]
    public void A_PATH_entry_with_forbidden_characters_is_skipped_not_thrown()
    {
        using var folder = new TempFolder("axkit-claude");
        File.WriteAllText(Path.Combine(folder.Path, "claude.exe"), string.Empty);
        Assert.Equal(Path.Combine(folder.Path, "claude.exe"), ClaudeCodeProgram.Find(null, $"C:\\bad<name;{folder.Path}"));
    }

    /// <summary>
    /// H3 of the second look at 3f36a19a: under a run's guard (the run's folder in AXKIT_NO_REAL_CLAUDE) Claude Code's
    /// one launcher starts the stand-in in that folder and nothing else, with the words of <see cref="ClaudeCodeProgram.NotInRun"/>.
    /// </summary>
    [Fact]
    public void Under_a_runs_guard_only_the_stand_in_in_the_runs_folder_starts()
    {
        using var run = new TempFolder("axkit-claude-run");
        var standIn = Path.Combine(run.Path, "claude.cmd");
        Assert.Null(ClaudeCodeProgram.LineFor(standIn, ["--version"], run.Path).Refusal);
        Assert.Null(ClaudeCodeProgram.LineFor(Path.Combine(run.Path, "sub", "..", "home", "claude.cmd"), [], run.Path + "\\").Refusal);

        string[] real =
        [
            @"D:\tools\bin\claude.exe",
            Path.Combine(run.Path + "-other", "claude.cmd"),
            Path.Combine(run.Path, "..", "claude.exe"),
            "claude.exe",
        ];
        foreach (var program in real)
        {
            var line = ClaudeCodeProgram.LineFor(program, ["-p", "hi"], run.Path);
            Assert.Equal(ClaudeCodeProgram.NotInRun, line.Refusal);
            Assert.Equal(string.Empty, line.FileName);
        }

        // A guard that names no full path lets nothing start; none at all is no guard.
        Assert.NotNull(ClaudeCodeProgram.LineFor(standIn, [], "1").Refusal);
        Assert.Null(ClaudeCodeProgram.LineFor(@"D:\tools\bin\claude.exe", [], null).Refusal);
    }
}

/// <summary>
/// The guard read from the process's environment, as a window of a run has it: a test of its own that runs alone, since
/// it sets a variable of this process that every other launch of Claude Code in the run of the tests would see.
/// </summary>
[Collection(nameof(ProcessEnvironment))]
public sealed class ClaudeCodeGuardTests
{
    [Fact]
    public void A_process_with_the_runs_variable_cannot_start_the_real_Claude_Code()
    {
        using var run = new TempFolder("axkit-claude-run");
        var before = Environment.GetEnvironmentVariable(AutomationEnvironment.NoRealClaudeVariable);
        Environment.SetEnvironmentVariable(AutomationEnvironment.NoRealClaudeVariable, run.Path);
        try
        {
            Assert.Equal(ClaudeCodeProgram.NotInRun, ClaudeCodeProgram.LineFor(@"D:\tools\npm\claude.cmd", ["--version"]).Refusal);
            Assert.Null(ClaudeCodeProgram.LineFor(Path.Combine(run.Path, "claude.cmd"), ["--version"]).Refusal);
        }
        finally
        {
            Environment.SetEnvironmentVariable(AutomationEnvironment.NoRealClaudeVariable, before);
        }
    }
}

/// <summary>Tests that change this process's environment: run alone, after the others.</summary>
[CollectionDefinition(nameof(ProcessEnvironment), DisableParallelization = true)]
public sealed class ProcessEnvironment;

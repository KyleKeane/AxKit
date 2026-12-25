using System.Text;
using AxKit.Core;
using AxTerminal.Core;

namespace AxTerminal.Tests;

[Trait("Holds", "secrets")]
public sealed class ShellLauncherTests
{
    [Fact]
    public void Command_prompt_gets_the_marks_around_its_prompt()
    {
        Assert.Equal("$e]133;D;axkit=n0$e\\$e]133;A;axkit=n0$e\\$e]9;9;$P$e\\$P$G$e]133;B;axkit=n0$e\\", ShellLauncher.CommandPromptWithMarks(null, "n0"));
        Assert.Equal("$e]133;D;axkit=n0$e\\$e]133;A;axkit=n0$e\\$e]9;9;$P$e\\$P$_$G$e]133;B;axkit=n0$e\\", ShellLauncher.CommandPromptWithMarks("$P$_$G", "n0"));
        var env = ShellLauncher.BuildEnvironment(ShellKind.CommandPrompt);
        Assert.StartsWith("$e]133;D", env["PROMPT"]);
        Assert.Equal("cat", env["GIT_PAGER"]);
        Assert.Equal("cat", env["GH_PAGER"]);
        Assert.Equal("xterm-256color", env["TERM"]);
        // Command Prompt does not get bash's prompt command (asserted on the value; the earlier form passed with any other value).
        Assert.NotEqual(ShellLauncher.BashPromptCommand, env.GetValueOrDefault("PROMPT_COMMAND"));
    }

    [Fact]
    public void PowerShell_gets_the_snippet_encoded()
    {
        var encoded = ShellLauncher.EncodedSnippet();
        var decoded = Encoding.Unicode.GetString(Convert.FromBase64String(encoded));
        Assert.Contains("133;A", decoded);
        Assert.Contains("133;B", decoded);
        Assert.Contains("133;D", decoded);
        Assert.Contains("9;9", decoded);
        Assert.Contains("ProgressPreference", decoded);
        Assert.DoesNotContain("`e", decoded);
        // PowerShell's marks travel on its command line, not in the environment: no cmd prompt with marks, no bash prompt command.
        var powerShell = ShellLauncher.BuildEnvironment(ShellKind.WindowsPowerShell);
        Assert.False(powerShell.TryGetValue("PROMPT", out var prompt) && prompt.Contains("133;", StringComparison.Ordinal));
        Assert.NotEqual(ShellLauncher.BashPromptCommand, powerShell.GetValueOrDefault("PROMPT_COMMAND"));
        if (ShellLauncher.BuildCommandLine(ShellKind.WindowsPowerShell) is { } commandLine)
        {
            Assert.EndsWith(" -EncodedCommand " + encoded, commandLine);
        }
    }

    [Fact]
    public void Git_bash_gets_the_marks_through_its_prompt_command()
    {
        var command = ShellLauncher.BuildEnvironment(ShellKind.GitBash)["PROMPT_COMMAND"];
        Assert.Equal(ShellLauncher.BashPromptCommand, command);
        // The exit code is read before anything else can change it; the marks and the directory follow; B goes on PS1.
        Assert.StartsWith("__axkit_code=$?;", command);
        Assert.Contains("133;D;%s", command);
        Assert.Contains("133;A", command);
        Assert.Contains("9;9;%s", command);
        Assert.Contains("PS1=\"$PS1\"", command);
        Assert.Contains("133;B", command);
        Assert.DoesNotContain("\n", command);
        if (ShellLauncher.Find(ShellKind.GitBash) is { } bash)
        {
            Assert.EndsWith(@"\Git\bin\bash.exe", bash, StringComparison.OrdinalIgnoreCase);
            Assert.EndsWith(" --login -i", ShellLauncher.BuildCommandLine(ShellKind.GitBash));
        }
        else
        {
            Assert.Null(ShellLauncher.BuildCommandLine(ShellKind.GitBash));
        }
    }

    /// <summary>
    /// The log never holds the start's secret (SPEC.md AT-8.2): PowerShell's line carries it inside the encoded
    /// snippet, so the line for the log ends at the option; the window hands the console window this line, never the
    /// one it starts.
    /// </summary>
    [Fact]
    public void The_command_line_for_the_log_holds_no_snippet_and_no_secret()
    {
        var logged = ShellLauncher.LoggedCommandLine(ShellKind.WindowsPowerShell);
        Assert.NotNull(logged);
        Assert.EndsWith(" -NoLogo -NoExit -EncodedCommand (the prompt snippet)", logged);
        Assert.DoesNotContain(ShellLauncher.EncodedSnippet(), logged);
        Assert.True(logged.Length < 400, "The line for the log is long: " + logged.Length);
        Assert.Equal(ShellLauncher.BuildCommandLine(ShellKind.CommandPrompt), ShellLauncher.LoggedCommandLine(ShellKind.CommandPrompt));
        Assert.Equal("cmd.exe /k", ShellLauncher.LoggedCommandLine(ShellKind.Custom, " cmd.exe /k "));

        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxTerminal", "TerminalForm.Process.cs"));
        Assert.Contains("\"The shell\", ShellLauncher.LoggedCommandLine(_shell, CustomLine)", window);
        var console = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "ConsoleForm.Process.cs"));
        // Of that line, the log holds the program alone (bundle AX-5.1a): a custom shell's line can hold a token.
        Assert.Contains("LogNames.StartLine(logged)", console);
        Assert.DoesNotContain("options.CommandLine)", console);
    }

    [Fact]
    public void Windows_shells_are_found_and_their_command_lines_built()
    {
        // Every Windows has these two; the command line is the program, with the snippet for PowerShell.
        var powershell = ShellLauncher.BuildCommandLine(ShellKind.WindowsPowerShell);
        Assert.NotNull(powershell);
        Assert.Contains("powershell.exe", powershell, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(" -NoLogo -NoExit -EncodedCommand ", powershell);
        var cmd = ShellLauncher.BuildCommandLine(ShellKind.CommandPrompt);
        Assert.NotNull(cmd);
        Assert.EndsWith("cmd.exe", cmd, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith(Environment.SystemDirectory, cmd.Trim('"'), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Command_prompt_comes_from_System32_whatever_ComSpec_says()
    {
        // SR-45: ComSpec can be pointed at any program by a profile or a program that ran before; axTerminal never reads it.
        var planted = Path.Combine(Path.GetTempPath(), "axkit-test-comspec-" + TempFolder.Run + Guid.NewGuid().ToString("N") + ".exe");
        var before = Environment.GetEnvironmentVariable("ComSpec");
        try
        {
            File.WriteAllText(planted, "not cmd");
            Environment.SetEnvironmentVariable("ComSpec", planted);
            Assert.Equal(SystemPrograms.Cmd, ShellLauncher.Find(ShellKind.CommandPrompt));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ComSpec", before);
            File.Delete(planted);
        }
    }

    /// <summary>
    /// Git Bash is looked for under Program Files as Windows names it (SystemPrograms.ProgramFilesFolders), then in the
    /// user's Programs folder (AT-1.2): never under a folder the ProgramFiles variable names, which the program that
    /// started axKit sets.
    /// </summary>
    [Fact]
    public void Git_bash_is_looked_for_under_program_files_as_windows_names_it()
    {
        var folders = ShellLauncher.GitBashFolders();
        var programFiles = SystemPrograms.ProgramFilesFolders("Git", "bin");
        Assert.Equal(programFiles, folders.Take(programFiles.Count));
        Assert.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Git", "bin"), folders[^1]);

        var planted = Path.Combine(Path.GetTempPath(), "axkit-test-programfiles-" + TempFolder.Run + Guid.NewGuid().ToString("N"));
        var before = Environment.GetEnvironmentVariable("ProgramFiles");
        try
        {
            Directory.CreateDirectory(Path.Combine(planted, "Git", "bin"));
            File.WriteAllText(Path.Combine(planted, "Git", "bin", "bash.exe"), "not bash");
            Environment.SetEnvironmentVariable("ProgramFiles", planted);
            Assert.DoesNotContain(ShellLauncher.GitBashFolders(), folder => folder.StartsWith(planted, StringComparison.OrdinalIgnoreCase));
            Assert.False(ShellLauncher.Find(ShellKind.GitBash) is { } bash && bash.StartsWith(planted, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ProgramFiles", before);
            Directory.Delete(planted, recursive: true);
        }
    }

    [Fact]
    public void Custom_is_the_line_as_typed()
    {
        Assert.Null(ShellLauncher.BuildCommandLine(ShellKind.Custom, "  "));
        Assert.Equal("wsl.exe -d Ubuntu", ShellLauncher.BuildCommandLine(ShellKind.Custom, " wsl.exe -d Ubuntu "));
        Assert.Null(ShellLauncher.Find(ShellKind.Custom));
    }

    [Fact]
    public void Keys_round_trip_and_unknown_is_the_default()
    {
        foreach (var kind in Enum.GetValues<ShellKind>())
        {
            Assert.Equal(kind, ShellLauncher.Parse(ShellLauncher.Key(kind)));
        }

        Assert.Equal(ShellLauncher.DefaultKind(), ShellLauncher.Parse(null));
        Assert.Equal(ShellLauncher.DefaultKind(), ShellLauncher.Parse("fish"));
        Assert.Equal(ShellKind.GitBash, ShellLauncher.Parse("bash"));
        Assert.Equal("Windows PowerShell", ShellLauncher.Describe(ShellKind.WindowsPowerShell));
        Assert.Equal("Git Bash", ShellLauncher.Describe(ShellKind.GitBash));
        Assert.Equal(">> ", ShellLauncher.ContinuationPrompt(ShellKind.WindowsPowerShell));
        Assert.Equal("> ", ShellLauncher.ContinuationPrompt(ShellKind.GitBash));
        Assert.Equal("More? ", ShellLauncher.ContinuationPrompt(ShellKind.CommandPrompt));
        Assert.Null(ShellLauncher.ContinuationPrompt(ShellKind.Custom));
        Assert.True(ShellLauncher.IsKey("custom"));
        Assert.False(ShellLauncher.IsKey("fish"));
        Assert.False(ShellLauncher.IsKey(null));
    }

    /// <summary>
    /// The built-in shells stand in one table, in the order of the menus: every kind but Custom once, the names, words
    /// and menu mnemonics each once, and what the other places say of a shell read from its row.
    /// </summary>
    [Fact]
    public void The_built_in_shells_are_one_table()
    {
        var table = ShellLauncher.BuiltIn;
        Assert.Equal([ShellKind.PowerShell7, ShellKind.WindowsPowerShell, ShellKind.CommandPrompt, ShellKind.GitBash], table.Select(shell => shell.Kind));
        Assert.Equal(table.Count, table.Select(shell => shell.Key).Distinct().Count());
        Assert.Equal(table.Count, table.Select(shell => shell.Name).Distinct().Count());
        Assert.Equal(table.Count, table.Select(shell => ShellMenuLabels.Mnemonic(shell.MenuText)).OfType<char>().Distinct().Count());
        Assert.Null(ShellLauncher.BuiltInOf(ShellKind.Custom));
        Assert.Equal(ShellLauncher.CustomName, ShellLauncher.Describe(ShellKind.Custom));
        Assert.Equal(ShellLauncher.CustomKey, ShellLauncher.Key(ShellKind.Custom));
        foreach (var shell in table)
        {
            Assert.Equal(shell.Name, ShellLauncher.Describe(shell.Kind));
            Assert.Equal(shell.Key, ShellLauncher.Key(shell.Kind));
            Assert.Equal(shell.Kind, ShellLauncher.Parse(shell.Key));
            Assert.True(ShellLauncher.IsKey(shell.Key));
            Assert.Equal(shell.ContinuationPrompt, ShellLauncher.ContinuationPrompt(shell.Kind));
            Assert.Equal(shell.ExtraEnterAfterBlock, ShellTexts.EndsBlockOnEmptyLine(shell.Kind));
            Assert.Equal(shell.Name, MenuText.Plain(shell.MenuText));
        }

        // PowerShell's console host ends a block only on an empty line; the others need no extra Enter, a custom shell none.
        Assert.True(ShellTexts.EndsBlockOnEmptyLine(ShellKind.PowerShell7));
        Assert.True(ShellTexts.EndsBlockOnEmptyLine(ShellKind.WindowsPowerShell));
        Assert.False(ShellTexts.EndsBlockOnEmptyLine(ShellKind.CommandPrompt));
        Assert.False(ShellTexts.EndsBlockOnEmptyLine(ShellKind.GitBash));
        Assert.False(ShellTexts.EndsBlockOnEmptyLine(ShellKind.Custom));
    }
}

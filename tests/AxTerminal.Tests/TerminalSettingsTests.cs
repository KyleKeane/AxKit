using AxTerminal.Core;

namespace AxTerminal.Tests;

public sealed class TerminalSettingsTests
{
    [Fact]
    public void Missing_file_gives_the_defaults()
    {
        var path = Path.Combine(Path.GetTempPath(), "axterminal-tests-" + TempFolder.Run + Guid.NewGuid().ToString("N"), "axTerminal.json");
        var settings = TerminalSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Null(settings.Shell);
        Assert.Equal(ShellLauncher.DefaultKind(), settings.ShellKind);
        Assert.Equal(240, settings.PtyColumns);
        Assert.Equal(50, settings.PtyRows);
        Assert.True(settings.SoundOnBell);
        Assert.True(settings.ClickOnNewLine);
        Assert.False(settings.WorkingMusic);
        Assert.True(settings.AnnounceQuestions);
        // AT-5.1: the word "Done" is said until its switch is turned off.
        Assert.True(settings.AnnounceDone);
        Assert.Equal(OutputSpeechMode.All, settings.OutputSpeech);
        Assert.Equal(20000, settings.MaxTranscriptLines);
    }

    [Fact]
    public void Nonsense_falls_back_and_values_round_trip()
    {
        using var temp = new TempFolder("axterminal-tests");
        var dir = temp.Path;
        var path = Path.Combine(dir, "axTerminal.json");
        File.WriteAllText(path, """{"shell":"fish","ptyColumns":3,"ptyRows":9000,"maxTranscriptLines":5,"recentFolders":["", "C:\\src"],"outputSpeech":7}""");
        var settings = TerminalSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Null(settings.Shell);
        Assert.Equal(240, settings.PtyColumns);
        Assert.Equal(50, settings.PtyRows);
        Assert.Equal(20000, settings.MaxTranscriptLines);
        Assert.Equal(["C:\\src"], settings.RecentFolders);
        Assert.Equal(OutputSpeechMode.All, settings.OutputSpeech);

        Assert.True(settings.Change(path, changed =>
        {
            var terminal = (TerminalSettings)changed;
            terminal.Shell = "cmd";
            terminal.RememberFolder("C:\\work");
            terminal.RememberFolder("C:\\src");
        }));
        var again = TerminalSettings.Load(path, out error);
        Assert.Null(error);
        Assert.Equal(ShellKind.CommandPrompt, again.ShellKind);
        Assert.Equal(OutputSpeechMode.All, again.OutputSpeech);
        Assert.Equal(["C:\\src", "C:\\work"], again.RecentFolders);
        Assert.Equal("C:\\src", again.LastFolder);
    }

    [Fact]
    public void User_shells_round_trip_and_blank_ones_are_dropped()
    {
        using var temp = new TempFolder("axterminal-tests");
        var path = Path.Combine(temp.Path, "axTerminal.json");
        File.WriteAllText(path, """{"userShells":[{"name":"Dev cmd","commandLine":"cmd.exe /k"},{"name":"","commandLine":"x"},{"name":"No line","commandLine":" "},null],"userShellName":"Gone"}""");
        var settings = TerminalSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal([new UserShell("Dev cmd", "cmd.exe /k")], settings.UserShells);
        Assert.Null(settings.UserShellName);

        Assert.True(settings.Change(path, changed =>
        {
            var terminal = (TerminalSettings)changed;
            terminal.UserShells = [.. terminal.UserShells, new UserShell("Plain PowerShell", "powershell -NoProfile")];
            terminal.UserShellName = "plain powershell";
        }));
        Assert.Contains("\"commandLine\": \"powershell -NoProfile\"", File.ReadAllText(path));
        var again = TerminalSettings.Load(path, out error);
        Assert.Null(error);
        Assert.Equal(2, again.UserShells.Count);
        Assert.Equal("plain powershell", again.UserShellName);
        Assert.Equal(new UserShell("Plain PowerShell", "powershell -NoProfile"), again.FindUserShell(again.UserShellName));
    }

    [Fact]
    public void A_new_shell_name_must_be_new_and_not_blank()
    {
        var settings = new TerminalSettings { UserShells = [new UserShell("Dev cmd", "cmd.exe /k")] };
        Assert.Equal("Type a name", settings.RefusedShellName("  "));
        Assert.Equal("A shell named dev CMD is already there", settings.RefusedShellName(" dev CMD "));
        Assert.Equal("A shell named command prompt is already there", settings.RefusedShellName("command prompt"));
        Assert.Equal("A shell named custom is already there", settings.RefusedShellName("custom"));
        Assert.Equal("A shell named Custom shell is already there", settings.RefusedShellName("Custom shell"));
        Assert.Null(settings.RefusedShellName("Node"));
        Assert.Null(settings.FindUserShell(null));
        Assert.Null(settings.FindUserShell("Node"));
    }

    [Fact]
    public void Names_are_trimmed_and_a_name_taken_twice_is_kept_the_first_time()
    {
        using var temp = new TempFolder("axterminal-tests");
        var path = Path.Combine(temp.Path, "axTerminal.json");
        File.WriteAllText(path, """{"userShells":[{"name":"  Dev cmd ","commandLine":" cmd.exe /k "},{"name":"dev CMD","commandLine":"pwsh"},{"name":"Node","commandLine":"node"}]}""");
        var settings = TerminalSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal([new UserShell("Dev cmd", "cmd.exe /k"), new UserShell("Node", "node")], settings.UserShells);
    }

    [Fact]
    public void Removing_the_shell_in_use_falls_back_to_the_default_and_keeps_the_custom_line()
    {
        var settings = new TerminalSettings
        {
            Shell = "custom",
            CustomShell = "cmd.exe /q",
            UserShells = [new UserShell("Dev cmd", "cmd.exe /k"), new UserShell("Node", "node")],
            UserShellName = "Dev cmd",
        };

        Assert.Null(settings.RemoveUserShell("Gone"));
        Assert.Equal(2, settings.UserShells.Count);

        // Another shell than the one in use: the shell stays.
        Assert.Equal(new UserShell("Node", "node"), settings.RemoveUserShell("node"));
        Assert.Equal("custom", settings.Shell);
        Assert.Equal("Dev cmd", settings.UserShellName);

        // The one in use: the machine's default, the custom line untouched.
        Assert.Equal(new UserShell("Dev cmd", "cmd.exe /k"), settings.RemoveUserShell("DEV cmd"));
        Assert.Empty(settings.UserShells);
        Assert.Null(settings.UserShellName);
        Assert.Null(settings.Shell);
        Assert.Equal(ShellLauncher.DefaultKind(), settings.ShellKind);
        Assert.Equal("cmd.exe /q", settings.CustomShell);
    }

    [Fact]
    public void Switch_shell_labels_never_take_a_fixed_item_s_mnemonic()
    {
        // The fixed items of Switch shell (TerminalForm.ShellChoices and BuildMenus).
        string[] fixedItems = ["PowerShell &7", "&Windows PowerShell", "&Command Prompt", "&Git Bash", "C&ustom...", "&Add a shell...", "&Remove a shell", "Install &PowerShell 7...", "Install Git, for Git &Bash..."];
        var taken = fixedItems.Select(ShellMenuLabels.Mnemonic).OfType<char>().ToHashSet();
        Assert.Equal(9, taken.Count);
        var labels = Enumerable.Range(0, 40).Select(i => ShellMenuLabels.Switch(i, new UserShell("S" + i, "x"), taken)).ToList();
        var mnemonics = labels.Select(ShellMenuLabels.Mnemonic).OfType<char>().ToList();
        Assert.Empty(mnemonics.Intersect(taken));
        Assert.Equal(mnemonics.Count, mnemonics.Distinct().Count());
        Assert.Equal("&1. S0 (x)", labels[0]);
        Assert.Equal("7. S6 (x)", labels[6]);
        Assert.Equal("&9. S8 (x)", labels[8]);
        Assert.Equal("10. S9 (x)", labels[9]);
        Assert.Equal("&2. R&&D (a && b)", ShellMenuLabels.Switch(1, new UserShell("R&D", "a & b"), taken));
        Assert.Equal("&1. Remove R&&D", ShellMenuLabels.Remove(0, new UserShell("R&D", "x")));
        Assert.Null(ShellMenuLabels.Mnemonic("R&&D"));
    }

    private static string Saved(TempFolder temp)
    {
        var path = Path.Combine(temp.Path, "axTerminal.json");
        var settings = new TerminalSettings { Shell = "custom", CustomShell = "cmd.exe /k", OutputSpeech = OutputSpeechMode.None };
        settings.UserShells.Add(new UserShell("Dev cmd", "cmd.exe /k"));
        settings.UserShellName = "Dev cmd";
        settings.RememberFolder(@"C:\work");
        SettingsText.Write(path, settings);
        return path;
    }

    [Fact]
    public void The_file_is_plain_data_a_hand_edit_is_used_and_an_old_seal_member_is_passed_over()
    {
        // Bundle AX-5.6: what the file says is used, whoever wrote it; a seal an earlier version wrote means nothing.
        using var temp = new TempFolder("axterminal-tests");
        var path = Saved(temp);
        SettingsText.Change(path, whole =>
        {
            whole["seal"] = "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=";
            whole["userShells"]![0]!["commandLine"] = "pwsh -NoLogo";
            whole["customShell"] = "cmd.exe /q";
        });

        var settings = TerminalSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal("custom", settings.Shell);
        Assert.Equal("cmd.exe /q", settings.CustomShell);
        Assert.Equal([new UserShell("Dev cmd", "pwsh -NoLogo")], settings.UserShells);
        Assert.False(File.Exists(path + ".changed"));
    }

    [Fact]
    public void A_consent_for_one_command_line_is_not_a_consent_for_another()
    {
        // AT-1.6b: the first start of a shell a settings file names asks, for that very command line.
        using var temp = new TempFolder("axterminal-tests");
        var file = Path.Combine(temp.Path, "consent.json");
        var agreed = AxKit.Core.ConsentTarget.CommandLineShell("Dev cmd", "cmd.exe /k");
        AxKit.Core.Consent.Record(file, "axTerminal", agreed.Program, "5.9.0", new DateTime(2026, 11, 16));

        Assert.True(AxKit.Core.Consent.Given(file, "axTerminal", AxKit.Core.ConsentTarget.CommandLineShell("Dev cmd", "cmd.exe /k").Program));
        Assert.False(AxKit.Core.Consent.Given(file, "axTerminal", AxKit.Core.ConsentTarget.CommandLineShell("Dev cmd", @"C:\elsewhere\other.exe").Program));
        Assert.False(AxKit.Core.Consent.Given(file, "axTerminal", AxKit.Core.ConsentTarget.CommandLineShell("Custom shell", "cmd.exe /k").Program));
        // The agreement by name alone, as an earlier version recorded it, is not one for any command line.
        AxKit.Core.Consent.Record(file, "axTerminal", "Custom shell", "5.9.0", new DateTime(2026, 11, 16));
        Assert.False(AxKit.Core.Consent.Given(file, "axTerminal", AxKit.Core.ConsentTarget.CommandLineShell("Custom shell", "pwsh -NoProfile").Program));
        // The question names the command line.
        Assert.Contains("cmd.exe /k", agreed.Program);
        Assert.Contains("cmd.exe /k", agreed.Work);
        // The recent actions, which a report's fuller form and AI help carry, keep the reminder without the command
        // line: it can hold a password given as an option.
        Assert.Equal("Before axTerminal connects to a shell of your own", agreed.RecordedTitle($"Before axTerminal connects to {agreed.Program}"));
        Assert.Null(AxKit.Core.ConsentTarget.Shell("Command Prompt").RecordedTitle("Before axTerminal connects to Command Prompt"));
    }

    [Fact]
    public void A_change_keeps_another_windows_shells()
    {
        // Bundle AX-5.7: this window loaded the file before another window's change.
        using var temp = new TempFolder("axterminal-tests");
        var path = Saved(temp);
        var mine = TerminalSettings.Load(path, out _);
        var other = TerminalSettings.Load(path, out _);
        Assert.True(other.Change(path, changed =>
        {
            var terminal = (TerminalSettings)changed;
            terminal.UserShells = [.. terminal.UserShells, new UserShell("Plain", "powershell -NoProfile")];
            terminal.OutputSpeech = OutputSpeechMode.All;
        }));

        // It changes another setting.
        Assert.True(mine.Change(path, changed => ((TerminalSettings)changed).CustomShell = "pwsh -NoLogo"));

        var now = TerminalSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal("pwsh -NoLogo", now.CustomShell);
        Assert.Equal([new UserShell("Dev cmd", "cmd.exe /k"), new UserShell("Plain", "powershell -NoProfile")], now.UserShells);
        Assert.Equal(OutputSpeechMode.All, now.OutputSpeech);
    }

    [Fact]
    public void A_member_this_version_does_not_know_is_kept()
    {
        // Bundle AX-5.8: a setting a newer version wrote stays in the file through a load and a change.
        using var temp = new TempFolder("axterminal-tests");
        var path = Saved(temp);
        SettingsText.Change(path, whole => whole["aNewerSetting"] = new System.Text.Json.Nodes.JsonObject { ["level"] = 3 });

        var settings = TerminalSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Single(settings.UserShells);
        Assert.True(settings.Change(path, changed => ((TerminalSettings)changed).OutputSpeech = OutputSpeechMode.All));

        var whole = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.Equal(3, whole["aNewerSetting"]!["level"]!.GetValue<int>());
        Assert.False(whole.ContainsKey("otherMembers"));
        Assert.Single(TerminalSettings.Load(path, out error).UserShells);
        Assert.Null(error);
    }
}

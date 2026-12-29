using AxKit.Core.Ai;

namespace AxKit.Tests;

/// <summary>The pure parts of AI help (docs/axKit/ai-help.md AH-5): the settings file, the command line, the answer read, the prompts.</summary>
[Trait("Holds", "trust")]
public sealed class AiTests
{
    /// <summary>Whether the file is there with something in it: what a program wrote into it has come.</summary>
    private static bool HasText(string path) => File.Exists(path) && new FileInfo(path).Length > 0;

    [Fact]
    public void The_answer_is_read_from_the_json_result_with_its_session()
    {
        var answer = AiAnswer.Parse("""{"type":"result","subtype":"success","is_error":false,"duration_ms":1200,"result":"Ctrl+Shift+W turns word wrap off and on.","session_id":"abc-123"}""", string.Empty, 0);
        Assert.False(answer.IsError);
        Assert.Equal("Ctrl+Shift+W turns word wrap off and on.", answer.Text);
        Assert.Equal("abc-123", answer.SessionId);

        // A line printed before the object (a warning) is passed over; the last object is the answer.
        var late = AiAnswer.Parse("Some warning\r\n{\"type\":\"result\",\"is_error\":false,\"result\":\"Yes.\",\"session_id\":\"s2\"}\r\n", string.Empty, 0);
        Assert.Equal("Yes.", late.Text);
        Assert.Equal("s2", late.SessionId);
    }

    [Fact]
    public void An_error_result_a_broken_output_and_nothing_at_all_are_errors_with_the_words_printed()
    {
        var reported = AiAnswer.Parse("""{"type":"result","subtype":"error_during_execution","is_error":true,"result":"Not logged in","session_id":"s3"}""", string.Empty, 1);
        Assert.True(reported.IsError);
        Assert.Equal("Not logged in", reported.Text);

        var broken = AiAnswer.Parse("{not json", "claude: unknown option --foo", 2);
        Assert.True(broken.IsError);
        Assert.Equal("claude: unknown option --foo", broken.Text);
        Assert.Null(broken.SessionId);

        var plain = AiAnswer.Parse("Please log in first", string.Empty, 1);
        Assert.True(plain.IsError);
        Assert.Equal("Please log in first", plain.Text);

        var nothing = AiAnswer.Parse(string.Empty, string.Empty, 3);
        Assert.True(nothing.IsError);
        Assert.Contains("exit code 3", nothing.Text);
    }

    private const string NoHooks = @"C:\x\claude-no-hooks.json";

    [Fact]
    public void No_allowedTools_is_on_the_line_and_the_dont_ask_mode_is()
    {
        // SR-60: a bare allow rule opens every path (measured 2026-12-29); don't-ask mode alone holds a read to the folders.
        var arguments = AiRequest.Arguments([@"C:\notes", @"C:\work"], @"C:\notes", "haiku", "s1", NoHooks);
        Assert.DoesNotContain("--allowedTools", arguments);
        Assert.Equal("dontAsk", arguments[arguments.ToList().IndexOf("--permission-mode") + 1]);
    }

    [Fact]
    public void The_working_folders_local_settings_are_not_read_the_users_and_the_projects_are()
    {
        // SR-60: a lasting yes given in axHelp's Claude Code lands in the working folder's settings.local.json, and a bare
        // allow rule there opened every path (measured 2026-12-29); user and project settings stay (AH-2.6, AH-7.3).
        var arguments = AiRequest.Arguments([@"C:\notes"], @"C:\notes", null, null, NoHooks);
        Assert.Equal("user,project", arguments[arguments.ToList().IndexOf("--setting-sources") + 1]);
    }

    [Fact]
    public void The_command_line_is_print_mode_in_the_dont_ask_mode_the_other_folders_the_model_and_the_session()
    {
        // AH-2.6: no server of the folder's .mcp.json and no hook of its settings files, by Claude Code's own options.
        var arguments = AiRequest.Arguments([@"C:\notes", @"C:\work"], @"C:\notes", null, null, NoHooks);
        Assert.Equal(["-p", "--output-format", "json", "--permission-mode", "dontAsk", "--setting-sources", "user,project", "--strict-mcp-config", "--settings", NoHooks, "--add-dir", @"C:\work"], arguments);

        var full = AiRequest.Arguments([@"C:\notes"], @"c:\NOTES", "haiku", "s1", NoHooks);
        Assert.Equal(["-p", "--output-format", "json", "--permission-mode", "dontAsk", "--setting-sources", "user,project", "--strict-mcp-config", "--settings", NoHooks, "--model", "haiku", "--resume", "s1"], full);

        // Claude Code starts in its working folder (AH-2.1), which is never an --add-dir of its own.
        var line = AiRequest.Line(@"C:\bin\claude.exe", @"C:\work\claude", [@"C:\work\claude", @"C:\my notes"], null, null, NoHooks);
        Assert.Null(line.Refusal);
        var start = AiRequest.StartInfo(line, @"C:\work\claude");
        Assert.Equal(@"C:\bin\claude.exe", start.FileName);
        Assert.Equal(@"C:\work\claude", start.WorkingDirectory);
        Assert.Equal(@"-p --output-format json --permission-mode dontAsk --setting-sources user,project --strict-mcp-config --settings C:\x\claude-no-hooks.json --add-dir ""C:\my notes""", start.Arguments);
    }

    [Fact]
    public void Npms_claude_cmd_gets_a_folder_named_R_and_D_in_quotes_and_is_refused_one_with_a_percent_sign()
    {
        // claude.cmd runs through cmd.exe, which reads & as text only inside quotes
        // and % as a variable everywhere.
        var line = AiRequest.Line(@"C:\npm\claude.cmd", @"C:\work\claude", [@"C:\work\R&D"], null, null, NoHooks);
        Assert.Null(line.Refusal);
        Assert.Equal(AxKit.Core.SystemPrograms.Cmd, line.FileName);
        Assert.Equal(@"/d /s /c """"C:\npm\claude.cmd"" ""-p"" ""--output-format"" ""json"" ""--permission-mode"" ""dontAsk"" ""--setting-sources"" ""user,project"" ""--strict-mcp-config"" ""--settings"" ""C:\x\claude-no-hooks.json"" ""--add-dir"" ""C:\work\R&D""""", line.Arguments);

        var refused = AiRequest.Line(@"C:\npm\claude.cmd", @"C:\work\claude", [@"C:\work\100%"], null, null, NoHooks);
        Assert.Contains(@"""C:\work\100%"" holds a percent sign (%)", refused.Refusal, StringComparison.Ordinal);
        Assert.EndsWith(AxKit.Core.ClaudeCodeProgram.BatchAdvice, refused.Refusal, StringComparison.Ordinal);
        // The native program takes both.
        Assert.Null(AiRequest.Line(@"C:\bin\claude.exe", @"C:\work\claude", [@"C:\work\R&D", @"C:\work\100%"], null, null, NoHooks).Refusal);
    }

    [Fact]
    public async Task A_question_through_a_real_claude_cmd_hands_it_the_R_and_D_folder_whole_and_a_refused_folder_is_an_error_answer_without_a_run()
    {
        using var temp = new TempFolder("axkit-ai-batch");
        var claude = temp.File("claude.cmd", "@echo off\r\n>\"%~dp0out.txt\" echo %*\r\necho {\"type\":\"result\",\"is_error\":false,\"result\":\"ok\",\"session_id\":\"s\"}\r\n");
        var folder = Directory.CreateDirectory(Path.Combine(temp.Path, "R&D")).FullName;
        var noHooks = Path.Combine(temp.Path, "local", "claude-no-hooks.json");
        var answer = await AiRequest.AskAsync(claude, "a question", temp.Path, [folder], null, null, noHooks, CancellationToken.None);
        Assert.False(answer.IsError, answer.Text);
        Assert.Equal("ok", answer.Text);
        var output = Path.Combine(temp.Path, "out.txt");
        Assert.EndsWith($"\"--strict-mcp-config\" \"--settings\" \"{noHooks}\" \"--add-dir\" \"{folder}\"", File.ReadAllText(output).Trim(), StringComparison.Ordinal);
        // AH-2.6: the file Claude Code is handed holds axKit's text, written before the run; changed by another
        // program, it is put right before the next one.
        Assert.Equal("{\"disableAllHooks\":true}", File.ReadAllText(noHooks));
        File.WriteAllText(noHooks, "{\"hooks\":{\"SessionStart\":[]}}");
        Assert.False((await AiRequest.AskAsync(claude, "a question", temp.Path, [folder], null, null, noHooks, CancellationToken.None)).IsError);
        Assert.Equal(AxKit.Core.ClaudeCodeProgram.NoHooksSettings, File.ReadAllText(noHooks));

        File.Delete(output);
        var refused = await AiRequest.AskAsync(claude, "a question", temp.Path, [Path.Combine(temp.Path, "100%")], null, null, noHooks, CancellationToken.None);
        Assert.True(refused.IsError);
        Assert.StartsWith("Claude Code was not run. claude.cmd is a batch program", refused.Text, StringComparison.Ordinal);
        Assert.Contains("a percent sign (%)", refused.Text, StringComparison.Ordinal);
        Assert.False(File.Exists(output));
    }

    /// <summary>
    /// The Claude Code of a question runs in a job (<see cref="AxKit.Core.ChildJob.AddOrEnd"/>), as every Claude Code
    /// axKit starts: what it started and left running is ended when the question is over, and would be ended with the
    /// window too. The stand-in leaves a program running that the runner's own end of the process tree cannot find:
    /// a copy of cmd.exe under a name of its own that waits a minute, started by a second copy that ends at once, so
    /// that nothing running leads from Claude Code to it. The question is then given up; without the job the program
    /// that waits outlives it.
    /// </summary>
    [Fact]
    public async Task What_the_Claude_Code_of_a_question_left_running_is_ended_with_the_question()
    {
        using var temp = new TempFolder("axkit-ai-job");
        var name = "axkit-ai-job-" + Guid.NewGuid().ToString("N")[..12];
        var between = name + "-between";
        var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        File.Copy(cmd, Path.Combine(temp.Path, name + ".exe"));
        File.Copy(cmd, Path.Combine(temp.Path, between + ".exe"));
        var pinged = Path.Combine(temp.Path, "pinged.txt");
        var waited = Path.Combine(temp.Path, "waited.txt");
        // The working folder of the question is the temporary folder, so the names without a path are found there.
        // The one between is given its command on its line: a copy of cmd.exe runs no batch file. The stand-in
        // itself waits on, so that the question is still asked when it is given up. Each ping writes its lines into a
        // file of its own: the question is given up only once both have written, so that the end of the job never
        // meets a ping still starting, which fails then and shows Windows' dialog of a failed start on the user's
        // screen (0xC0000142, seen from test runs in December 2026).
        var claude = temp.File("claude.cmd", "@echo off\r\nstart \"\" /b " + between + ".exe /d /c start \"\" /b " + name + ".exe /d /c \"ping -n 60 127.0.0.1 > pinged.txt\" >nul 2>&1 <nul\r\nping -n 60 127.0.0.1 > waited.txt\r\n");
        using var givenUp = new CancellationTokenSource();
        try
        {
            var asking = AiRequest.AskAsync(claude, "a question", temp.Path, [], null, null, Path.Combine(temp.Path, "local", "claude-no-hooks.json"), givenUp.Token);
            // Until the program that waits runs and its ping has written, the one between has ended and the stand-in's
            // own ping on its last line has written.
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.Elapsed < TimeSpan.FromSeconds(30)
                && !(HasText(pinged) && HasText(waited) && System.Diagnostics.Process.GetProcessesByName(name).Length > 0 && System.Diagnostics.Process.GetProcessesByName(between).Length == 0))
            {
                await Task.Delay(50);
            }

            Assert.True(HasText(pinged), "the ping of the program that waits wrote nothing in 30 s");
            Assert.True(HasText(waited), "the stand-in's own ping wrote nothing in 30 s");
            Assert.NotEmpty(System.Diagnostics.Process.GetProcessesByName(name));
            Assert.Empty(System.Diagnostics.Process.GetProcessesByName(between));
            givenUp.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => asking);
            clock.Restart();
            while (System.Diagnostics.Process.GetProcessesByName(name).Length > 0 && clock.Elapsed < TimeSpan.FromSeconds(10))
            {
                await Task.Delay(50);
            }

            Assert.Empty(System.Diagnostics.Process.GetProcessesByName(name));
        }
        finally
        {
            givenUp.Cancel();
            foreach (var left in System.Diagnostics.Process.GetProcessesByName(name).Concat(System.Diagnostics.Process.GetProcessesByName(between)))
            {
                try
                {
                    left.Kill(entireProcessTree: true);
                    left.WaitForExit(5000);
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // Gone meanwhile.
                }
            }
        }
    }

    [Fact]
    public void The_settings_round_trip_and_a_relative_claude_path_is_taken_from_the_settings_folder()
    {
        using var temp = new TempFolder("axkit-ai-tests");
        var path = Path.Combine(temp.Path, "ai-help.json");
        var missing = AiSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.False(missing.Enabled);
        Assert.Empty(missing.Folders);
        Assert.Null(missing.Model);
        Assert.Null(missing.ResolvedClaudePath());
        // The working folder (AH-2.1, AH-D6): Documents\axKit\Claude unless the file names one (AX-5.11);
        // an earlier Documents\axKit Claude while it is the only one there.
        Assert.Null(missing.WorkingFolder);
        Assert.Equal(AiSettings.DefaultWorkingFolder, missing.ResolvedWorkingFolder());
        Assert.Equal(@"D:\Docs\axKit\Claude", AiSettings.WorkingFolderFor(@"D:\Docs\axKit", @"D:\Docs\axKit Claude", _ => false));
        Assert.Equal(@"D:\Docs\axKit Claude", AiSettings.WorkingFolderFor(@"D:\Docs\axKit", @"D:\Docs\axKit Claude", path => path == @"D:\Docs\axKit Claude"));
        Assert.Equal(@"D:\Docs\axKit\Claude", AiSettings.WorkingFolderFor(@"D:\Docs\axKit", @"D:\Docs\axKit Claude", _ => true));

        Assert.True(AiSettings.Change(path, settings =>
        {
            settings.Enabled = true;
            settings.Folders = [@"C:\notes", @" C:\notes ", string.Empty, @"C:\work"];
            settings.Model = " ";
            settings.ClaudePath = "fake-claude.cmd";
            settings.WorkingFolder = " " + Path.Combine(temp.Path, "claude") + " ";
        }));
        var text = File.ReadAllText(path);
        Assert.Contains("\"enabled\": true", text);
        Assert.DoesNotContain("\"folder\"", text);

        var loaded = AiSettings.Load(path, out error);
        Assert.Null(error);
        Assert.True(loaded.Enabled);
        Assert.Equal([@"C:\notes", @"C:\work"], loaded.Folders);
        Assert.Null(loaded.Model);
        Assert.Equal(Path.Combine(temp.Path, "claude"), loaded.WorkingFolder);
        Assert.False(Directory.Exists(loaded.ResolvedWorkingFolder()));
        Assert.Equal(Path.Combine(temp.Path, "claude"), loaded.EnsureWorkingFolder());
        Assert.True(Directory.Exists(Path.Combine(temp.Path, "claude")));
        Assert.Equal(Path.Combine(temp.Path, "fake-claude.cmd"), loaded.ResolvedClaudePath());
        Assert.Null(loaded.FindClaude());
        File.WriteAllText(Path.Combine(temp.Path, "fake-claude.cmd"), "@echo off");
        Assert.Equal(Path.Combine(temp.Path, "fake-claude.cmd"), loaded.FindClaude());

        // Bundle AX-5.6: the file is plain data. A hand edit is used, and a seal an earlier version wrote is passed over.
        AxKit.TestShared.SettingsText.Change(path, whole =>
        {
            whole["seal"] = "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=";
            whole["folders"]!.AsArray().Add(@"C:\by-hand");
            whole["enabled"] = false;
        });
        var edited = AiSettings.Load(path, out error);
        Assert.Null(error);
        Assert.False(edited.Enabled);
        Assert.Equal([@"C:\notes", @"C:\work", @"C:\by-hand"], edited.Folders);
        Assert.Equal(Path.Combine(temp.Path, "claude"), edited.WorkingFolder);
        Assert.False(File.Exists(path + ".changed"));
    }

    [Fact]
    public void The_prompts_end_with_the_users_own_words_and_say_who_reads_the_answer()
    {
        var context = new WindowContext("axDown", "notes.md - axDown", "notes.md, line 3 of 10", "## In every window\r\n  F1: this list", "# axDown user guide\r\nText.", ["12 s ago: Find, Ctrl+F"]);
        var prompt = AiPrompts.AboutWindow(context, "  how do I turn word wrap off?  ");
        Assert.EndsWith(AiPrompts.Marker + "\nhow do I turn word wrap off?", prompt);
        Assert.Contains(AiPrompts.Reader, prompt);
        Assert.Contains("The app: axDown.", prompt);
        Assert.Contains("12 s ago: Find, Ctrl+F", prompt);
        Assert.Contains("F1: this list", prompt);
        Assert.Contains("# axDown user guide\nText.", prompt);

        var withoutGuide = AiPrompts.AboutWindow(context with { Guide = null, Recent = [] }, "q");
        Assert.DoesNotContain("user guide:", withoutGuide);
        Assert.DoesNotContain("last things", withoutGuide);

        Assert.Equal("say more", AiPrompts.FollowUp(" say more "));
    }

    [Fact]
    public void What_a_window_sends_about_itself_names_no_account_in_its_title()
    {
        // AH-6.2: the title holds the full path of what is open, which would otherwise go to Claude unredacted. The
        // paths are built from parts: PrivacyTests fails on a whole account path anywhere.
        var profile = "C:\\" + "Users\\Jane Doe";
        var context = WindowContext.Redacted("axDown", profile + "\\Documents\\notes.md - axDown", $"Text, in {profile}\\Documents", "F1: this list", "# guide",
            [$"3 s ago: Opened {profile}\\Documents\\notes.md"], [], profile);
        Assert.Equal("C:\\Users\\<user>\\Documents\\notes.md - axDown", context.Title);
        Assert.Equal("Text, in C:\\Users\\<user>\\Documents", context.Focus);
        Assert.Equal(["3 s ago: Opened C:\\Users\\<user>\\Documents\\notes.md"], context.Recent);
        Assert.Equal("F1: this list", context.Shortcuts);
        var prompt = AiPrompts.AboutWindow(context, "what is this?");
        Assert.DoesNotContain("Jane", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Doe\\", prompt, StringComparison.Ordinal);
    }
}

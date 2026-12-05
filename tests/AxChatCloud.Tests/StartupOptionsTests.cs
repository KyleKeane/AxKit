using AxChatCloud.Core;

namespace AxChatCloud.Tests;

/// <summary>The command line (FR-9): the options, their errors, and everything after <c>--</c> passed on verbatim.</summary>
public class StartupOptionsTests
{
    private static readonly string Folder = Path.GetTempPath();

    [Fact]
    public void Everything_after_the_double_dash_goes_to_claude_and_a_bare_one_starts_afresh()
    {
        var options = StartupOptions.Parse([Folder, "--", "--resume", "abc", "--cols"]);
        Assert.Equal(["--resume", "abc", "--cols"], options.ClaudeArgs!);
        Assert.Empty(StartupOptions.Parse([Folder, "--"]).ClaudeArgs!);
        Assert.Null(StartupOptions.Parse([Folder]).ClaudeArgs);
    }

    /// <summary>FR-8.1: the app's own folder and Windows' own are never taken as the project, from the current directory or from the remembered folder.</summary>
    [Fact]
    public void A_message_and_a_title_are_taken_for_axHelps_conversation()
    {
        var options = StartupOptions.Parse([Folder, "--title", "axHelp", "--model", "haiku", "--message", "Screenshot: C:\\a.png"]);
        Assert.Equal("axHelp", options.Title);
        Assert.Equal("haiku", options.Model);
        Assert.Null(options.ClaudeArgs);
        Assert.Equal("Screenshot: C:\\a.png", options.Message);
        Assert.Null(StartupOptions.Parse([Folder]).Title);
        Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--title"]));
    }

    /// <summary>FR-9.6: a window that hides on closing, and its hidden start, which counts only with it and a folder.</summary>
    [Fact]
    public void Hide_on_close_and_a_hidden_start_are_taken_and_hidden_alone_starts_on_view()
    {
        var plain = StartupOptions.Parse([Folder]);
        Assert.False(plain.HideOnClose);
        Assert.False(plain.StartsHidden);

        var hides = StartupOptions.Parse([Folder, "--title", "axHelp", "--hide-on-close"]);
        Assert.True(hides.HideOnClose);
        Assert.False(hides.StartsHidden);

        var hidden = StartupOptions.Parse([Folder, "--hide-on-close", "--hidden"]);
        Assert.True(hidden.StartsHidden);

        // Hidden without hide on close would be a window nothing brings back: it starts on view.
        Assert.False(StartupOptions.Parse([Folder, "--hidden"]).StartsHidden);
        Assert.False((hidden with { Folder = null }).StartsHidden);
        Assert.Contains("--hide-on-close", StartupOptions.Usage);
    }

    /// <summary>FR-9.7 since 2026-11-26: every window gives axKit's AI tools while they are on, so <c>--ai-tools</c> is accepted and changes nothing.</summary>
    [Fact]
    public void The_ai_tools_option_is_accepted_and_changes_nothing()
    {
        Assert.Equal(StartupOptions.Parse([Folder, "--title", "axHelp"]), StartupOptions.Parse([Folder, "--title", "axHelp", "--ai-tools"]));
        Assert.Contains("--ai-tools", StartupOptions.Usage);
    }

    /// <summary>
    /// Claude Code's stream is the one source: <c>--source</c> with its word, from an older restart line or shortcut,
    /// is accepted and changes nothing, since an unknown option stops the start.
    /// </summary>
    [Fact]
    public void The_source_option_is_accepted_with_its_word_and_changes_nothing()
    {
        Assert.Equal(StartupOptions.Parse([Folder, "--title", "axHelp"]), StartupOptions.Parse([Folder, "--source", "screen", "--title", "axHelp"]));
        Assert.Equal(StartupOptions.Parse([Folder]), StartupOptions.Parse([Folder, "--source", "stream"]));
        Assert.DoesNotContain("--source", StartupOptions.Usage);
    }

    /// <summary>FR-9: the console size and <c>--no-ax</c> of Claude Code's screen are accepted as <c>--source</c> is, any word after the size options included, and the usage does not list them.</summary>
    [Fact]
    public void The_screens_console_options_are_accepted_and_change_nothing()
    {
        var plain = StartupOptions.Parse([Folder, "--claude", "claude.cmd"]);
        Assert.Equal(plain, StartupOptions.Parse([Folder, "--cols", "120", "--rows", "40", "--no-ax", "--claude", "claude.cmd"]));
        Assert.Equal(plain, StartupOptions.Parse([Folder, "--cols", "5", "--rows", "wide", "--claude", "claude.cmd"]));
        Assert.Equal("claude.cmd", plain.ClaudePath);
        Assert.DoesNotContain("--cols", StartupOptions.Usage);
        Assert.DoesNotContain("--rows", StartupOptions.Usage);
        Assert.DoesNotContain("--no-ax", StartupOptions.Usage);
    }

    [Fact]
    public void Windows_own_folders_and_the_apps_own_are_never_a_project()
    {
        Assert.True(StartupOptions.IsNeverAProject(Environment.SystemDirectory));
        Assert.True(StartupOptions.IsNeverAProject(Environment.SystemDirectory.ToLowerInvariant() + "\\"));
        Assert.True(StartupOptions.IsNeverAProject(Environment.GetFolderPath(Environment.SpecialFolder.Windows)));
        Assert.True(StartupOptions.IsNeverAProject(AppContext.BaseDirectory));
        Assert.False(StartupOptions.IsNeverAProject(Folder));
    }

    [Fact]
    public void The_folder_is_made_absolute_and_must_exist()
    {
        var options = StartupOptions.Parse([Folder]);
        Assert.Equal(Path.GetFullPath(Folder), options.Folder);
        Assert.Equal(options.Folder, StartupOptions.Parse(["--project", Folder]).Folder);
        var missing = Path.Combine(Folder, "axchatcloud-" + Guid.NewGuid().ToString("N"));
        Assert.Contains("does not exist", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([missing])).Message);
        Assert.Contains("Only one folder", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, Folder])).Message);
    }

    [Fact]
    public void Options_need_their_values_and_an_unknown_one_is_refused()
    {
        Assert.Contains("--claude needs a value", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--claude"])).Message);
        Assert.Contains("--rows needs a value", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--rows"])).Message);
        Assert.Contains("Unknown option --colour", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--colour"])).Message);
    }

    [Fact]
    public void The_recording_path_is_made_absolute()
    {
        var options = StartupOptions.Parse([Folder, "--record", "session.vt"]);
        Assert.True(Path.IsPathRooted(options.RecordPath));
        Assert.EndsWith("session.vt", options.RecordPath);
    }

    /// <summary>
    /// FR-9.1, FR-9.6: after Update and restart the window comes back as the window it was. axHelp's conversation
    /// came back without <c>--ai-tools</c> from 2026-11-15 to 2026-11-22; since 2026-11-26 the option changes nothing
    /// (every window gives the AI tools, FR-9.7), so a restart does not carry it.
    /// </summary>
    [Fact]
    public void A_restart_starts_the_window_another_program_keeps_as_that_window()
    {
        var kept = StartupOptions.Parse([Folder, "--title", "axHelp", "--model", "haiku", "--hide-on-close", "--hidden", "--ai-tools", "--message", "a picture"]);
        var restart = kept.RestartArguments(kept.Folder, messageSent: true);
        Assert.Equal([AxKit.Core.Dispatch.AxChatCloud, kept.Folder!, "--title", "axHelp", "--model", "haiku", "--hide-on-close", "--", "--continue"], restart);

        // Read again as a command line, it is the same window, on view and with an empty field.
        var again = StartupOptions.Parse([.. restart.Skip(1)]);
        Assert.Equal((kept.Folder, "axHelp", "haiku", true), (again.Folder, again.Title, again.Model, again.HideOnClose));
        Assert.False(again.Hidden);
        Assert.Null(again.Message);
        Assert.Equal(["--continue"], again.ClaudeArgs!);
    }

    [Fact]
    public void A_restart_of_a_plain_window_names_its_folder_and_nothing_else()
    {
        var plain = StartupOptions.Parse([Folder]);
        Assert.Equal([AxKit.Core.Dispatch.AxChatCloud, plain.Folder!], plain.RestartArguments(plain.Folder, messageSent: false));
        Assert.Equal([AxKit.Core.Dispatch.AxChatCloud], plain.RestartArguments(null, messageSent: true));
    }

    /// <summary>
    /// Bundle AX-1.1a: the restart line names the present verb, chatcloud; a restart line an older window wrote,
    /// <c>claude</c>, starts the same app with the same arguments, and the usage names both.
    /// </summary>
    [Fact]
    public void A_restart_names_the_present_verb_and_the_verb_before_still_starts_the_window()
    {
        var plain = StartupOptions.Parse([Folder]);
        Assert.Equal("chatcloud", plain.RestartArguments(plain.Folder, messageSent: false)[0]);
        var older = AxKit.Core.Dispatch.Decide(["claude", plain.Folder!, "--", "--continue"]);
        var present = AxKit.Core.Dispatch.Decide([.. plain.RestartArguments(plain.Folder, messageSent: true)]);
        Assert.Equal(present.App, older.App);
        Assert.Equal(present.Arguments, older.Arguments);
        Assert.Contains("Usage: axKit chatcloud [<folder>]", StartupOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("axKit claude ...  the same: the verb before, which still works", StartupOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("axChatCloud ...  the same, as the installed console command (axclaude, the command before, still works)", StartupOptions.Usage, StringComparison.Ordinal);
    }
}

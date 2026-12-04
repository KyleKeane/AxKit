using AxClaude.Core;

namespace AxClaude.Tests;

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

    /// <summary>docs/axClaude/stream-mode.md SM-9.1: the source of one start's window, by its option before the setting; the stream at first (the gate G0, 2026-12-01).</summary>
    [Fact]
    public void The_source_is_the_options_word_and_else_the_settings()
    {
        var screen = new AppSettings { ClaudeSource = AppSettings.SourceScreen, ClaudeSourceChosen = true };
        var stream = new AppSettings { ClaudeSource = AppSettings.SourceStream };

        Assert.Null(StartupOptions.Parse([Folder]).Source);
        Assert.True(StartupOptions.Parse([Folder]).Streams(new AppSettings()));
        Assert.False(StartupOptions.Parse([Folder]).Streams(screen));
        Assert.True(StartupOptions.Parse([Folder]).Streams(stream));
        Assert.True(StartupOptions.Parse([Folder, "--source", "stream"]).Streams(screen));
        Assert.False(StartupOptions.Parse([Folder, "--source", "screen"]).Streams(stream));

        // A word that is neither is refused, and so is the option without its word: a mistyped word starts nothing else.
        Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--source", "Stream"]));
        Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--source", "pipes"]));
        Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--source"]));
        Assert.Contains("--source", StartupOptions.Usage);
    }

    /// <summary>
    /// SM-9.6: in the copy from the Microsoft Store the setting does not choose the stream, which cannot start there
    /// yet, so the default stays the screen; a --source named for one start is still followed, and that window says why.
    /// </summary>
    [Fact]
    public void In_the_Store_copy_the_default_stays_the_screen()
    {
        var stream = new AppSettings { ClaudeSource = AppSettings.SourceStream };

        Assert.False(StartupOptions.Parse([Folder]).Streams(stream, storeCopy: true));
        Assert.False(StartupOptions.Parse([Folder]).Streams(new AppSettings(), storeCopy: true));
        Assert.True(StartupOptions.Parse([Folder]).Streams(stream, storeCopy: false));
        Assert.True(StartupOptions.Parse([Folder, "--source", "stream"]).Streams(new AppSettings(), storeCopy: true));
        Assert.False(StartupOptions.Parse([Folder, "--source", "screen"]).Streams(stream, storeCopy: true));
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
        var missing = Path.Combine(Folder, "axclaude-" + Guid.NewGuid().ToString("N"));
        Assert.Contains("does not exist", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([missing])).Message);
        Assert.Contains("Only one folder", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, Folder])).Message);
    }

    [Fact]
    public void The_console_size_has_bounds_and_options_need_their_values()
    {
        var options = StartupOptions.Parse([Folder, "--cols", "120", "--rows", "40", "--no-ax", "--claude", "claude.cmd"]);
        Assert.Equal(120, options.Columns);
        Assert.Equal(40, options.Rows);
        Assert.True(options.NoAx);
        Assert.Equal("claude.cmd", options.ClaudePath);
        Assert.Contains("--cols must be a number between 20 and 1000", Assert.Throws<ArgumentException>(() => StartupOptions.Parse([Folder, "--cols", "5"])).Message);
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
        // axHelp's conversation names no source: the restart names none either, and the window takes axClaude's own.
        var kept = StartupOptions.Parse([Folder, "--title", "axHelp", "--model", "haiku", "--hide-on-close", "--hidden", "--ai-tools", "--message", "a picture"]);
        var restart = kept.RestartArguments(kept.Folder, messageSent: true);
        Assert.Equal(["claude", kept.Folder!, "--title", "axHelp", "--model", "haiku", "--hide-on-close", "--", "--continue"], restart);

        // Read again as a command line, it is the same window, on view and with an empty field.
        var again = StartupOptions.Parse([.. restart.Skip(1)]);
        Assert.Equal((kept.Folder, "axHelp", "haiku", true, (string?)null), (again.Folder, again.Title, again.Model, again.HideOnClose, again.Source));

        // A source the command line named comes back with the window.
        var screen = StartupOptions.Parse([Folder, "--source", "screen"]);
        Assert.Equal(["claude", screen.Folder!, "--source", "screen"], screen.RestartArguments(screen.Folder, messageSent: false));
        Assert.False(again.Hidden);
        Assert.Null(again.Message);
        Assert.Equal(["--continue"], again.ClaudeArgs!);
    }

    [Fact]
    public void A_restart_of_a_plain_window_names_its_folder_and_nothing_else()
    {
        var plain = StartupOptions.Parse([Folder]);
        Assert.Equal(["claude", plain.Folder!], plain.RestartArguments(plain.Folder, messageSent: false));
        Assert.Equal(["claude"], plain.RestartArguments(null, messageSent: true));
    }

    /// <summary>
    /// The way back from Claude Code's stream to its screen (stream-mode.md SM-9.3) starts the window again as the
    /// window it is, for the other source: its title, its model and hiding on close come along (until 2026-11-27 the
    /// folder alone did, and axHelp's conversation came back as a plain window with another model). The window's own
    /// arguments for Claude Code follow it, which is the caller's to add.
    /// </summary>
    [Fact]
    public void The_same_window_for_the_other_source_keeps_what_makes_it_that_window()
    {
        var stream = StartupOptions.Parse([Folder, "--title", "axHelp", "--model", "haiku", "--hide-on-close", "--source", "stream"]);
        var screen = (stream with { Source = AppSettings.SourceScreen }).RestartArguments(stream.Folder, messageSent: false);
        Assert.Equal(["claude", stream.Folder!, "--title", "axHelp", "--model", "haiku", "--hide-on-close", "--source", "screen"], screen);
    }
}

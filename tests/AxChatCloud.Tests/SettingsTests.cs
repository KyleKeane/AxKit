using AxChatCloud.Core;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Transcript;

namespace AxChatCloud.Tests;

public class SettingsTests
{
    [Fact]
    public void Settings_round_trip_through_the_file()
    {
        var path = Path.Combine(Path.GetTempPath(), "axchatcloud-tests", Guid.NewGuid().ToString("N"), "settings.json");
        try
        {
            var settings = new AppSettings { FontFamily = "Consolas", FontSize = 14, ReplySpeech = ReplySpeechMode.FirstLines, SpeakToolCalls = true, PtyColumns = 200, MarkerTimeStamps = true, JoinWrappedLines = false, WorkingMusic = true, BackgroundAlert = true };
            settings.RememberFolder(@"C:\one");
            settings.RememberFolder(@"C:\two");
            settings.RememberFolder(@"c:\ONE");
            settings.Window = new WindowPlacement { X = 10, Y = 20, Width = 800, Height = 600, Maximized = true };
            SettingsText.Write(path, settings);

            var loaded = AppSettings.Load(path, out var error);
            Assert.Null(error);
            Assert.Equal("Consolas", loaded.FontFamily);
            Assert.Equal(14, loaded.FontSize);
            Assert.Equal(ReplySpeechMode.FirstLines, loaded.ReplySpeech);
            Assert.Contains("\"replySpeech\": \"firstLines\"", File.ReadAllText(path));
            Assert.True(loaded.SpeakToolCalls);
            Assert.Equal(200, loaded.PtyColumns);
            Assert.True(loaded.MarkerTimeStamps);
            Assert.False(loaded.JoinWrappedLines);
            Assert.True(loaded.WorkingMusic);
            Assert.True(loaded.BackgroundAlert);
            Assert.Equal(@"c:\ONE", loaded.LastProjectFolder);
            Assert.Equal([@"c:\ONE", @"C:\two"], loaded.RecentFolders);
            Assert.True(loaded.Window!.Maximized);
            Assert.Equal(800, loaded.Window.Width);
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void Missing_or_broken_file_falls_back_to_defaults()
    {
        var path = Path.Combine(Path.GetTempPath(), "axchatcloud-tests", Guid.NewGuid().ToString("N"), "settings.json");
        var missing = AppSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(240, missing.PtyColumns);
        Assert.True(missing.AnnounceBell);
        Assert.True(missing.JoinWrappedLines);
        Assert.False(missing.MarkerTimeStamps);
        // The defaults of a new install are the maintainer's own options (SPEC.md D10).
        Assert.True(missing.WorkingMusic);
        Assert.True(missing.BackgroundAlert);
        Assert.Equal(ReplySpeechMode.All, missing.ReplySpeech);
        Assert.False(missing.InterruptForQuestions);
        // FR-7.4d: replies are spoken wherever the focus is, until the user turns it off.
        Assert.True(missing.SpeakRepliesWhileReading);
        // A question Claude asks while a message is typed waits behind it (SPEC.md D33, Arrival; his word of 2026-12-19).
        Assert.True(missing.QuestionsWaitWhileTyping);
        // A question that arrives while the conversation is read leaves the focus there (D33, Arrival; his word of 2026-12-22).
        Assert.False(missing.GoToQuestionsWhileReading);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            File.WriteAllText(path, "{ not json");
            var broken = AppSettings.Load(path, out error);
            Assert.NotNull(error);
            Assert.Equal(50, broken.PtyRows);

            File.WriteAllText(path, """{ "ptyColumns": 5, "fontSize": -3, "recentFolders": [" ", "C:\\x"], "window": { "width": 10, "height": 10 } }""");
            var sanitized = AppSettings.Load(path, out error);
            Assert.Null(error);
            Assert.Equal(240, sanitized.PtyColumns);
            Assert.Equal(0, sanitized.FontSize);
            Assert.Equal([@"C:\x"], sanitized.RecentFolders);
            Assert.Null(sanitized.Window);
            // A file that says nothing of the replies gets the default, every line.
            Assert.Equal(ReplySpeechMode.All, sanitized.ReplySpeech);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    /// <summary>
    /// The screen's settings (the source and its mark, the event core and its two switches, the surveys, the feedback
    /// drafts, the progress rows, the question notices, the review's answers and the sessions kept for the screen to
    /// take up): a file of an earlier version that holds them loads without an error, keeps every other setting, and
    /// is written back without them, a stored session id included.
    /// </summary>
    [Fact]
    public void An_old_file_with_the_screens_settings_loads_and_is_written_back_without_them()
    {
        using var temp = new TempFolder("axchatcloud-screen-settings");
        var path = temp.File("axClaude.json", """
            {
              "claudeSource": "screen", "claudeSourceChosen": true, "eventCore": "shadow", "claudeHooks": true,
              "groundInSessionFile": false, "dismissSurveys": true, "openFeedbackDrafts": false, "showProgressRows": true,
              "QuestionNotices": false, "reviewAnswers": true,
              "streamSessions": [{ "folder": "C:\\work", "session": "11111111-1111-4111-8111-111111111111" }],
              "speakToolCalls": true, "claudePath": "C:\\tools\\claude.exe"
            }
            """);
        var loaded = AppSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(loaded.SpeakToolCalls);
        Assert.Equal(@"C:\tools\claude.exe", loaded.ClaudePath);

        Assert.True(loaded.Change(path, settings => ((AppSettings)settings).SpeakToolCalls = false));
        var text = File.ReadAllText(path);
        foreach (var name in new[]
        {
            "claudeSource", "eventCore", "claudeHooks", "groundInSessionFile", "dismissSurveys", "openFeedbackDrafts",
            "showProgressRows", "questionNotices", "reviewAnswers", "streamSessions", "11111111-1111-4111-8111-111111111111",
        })
        {
            Assert.DoesNotContain(name, text, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("claude.exe", text, StringComparison.Ordinal);
        Assert.False(AppSettings.Load(path, out _).SpeakToolCalls);
    }

    /// <summary>
    /// Bundle AX-5.2a, the rename to axChatCloud: the settings file is axChatCloud.json, and axClaude.json, the file of the
    /// name before, is taken over once at the window's start; everything set in it is read, it stays as it was, and a
    /// change goes into the new file alone.
    /// </summary>
    [Fact]
    public void The_settings_of_axClaude_json_are_taken_over_once_into_axChatCloud_json()
    {
        Assert.Equal("axChatCloud.json", Path.GetFileName(AppSettings.DefaultPath));
        Assert.Equal("axClaude.json", Path.GetFileName(AppSettings.FormerPath));
        Assert.Equal(Path.GetDirectoryName(AppSettings.DefaultPath), Path.GetDirectoryName(AppSettings.FormerPath));

        using var temp = new TempFolder("axchatcloud-takeover");
        var old = temp.File("axClaude.json", """{ "speakToolCalls": true, "claudePath": "C:\\tools\\claude.exe", "fontSize": 14 }""");
        var oldText = File.ReadAllText(old);
        var path = Path.Combine(temp.Path, "axChatCloud.json");
        var loaded = AppSettings.LoadTakingOver(old, path, out var error);
        Assert.Null(error);
        Assert.True(loaded.SpeakToolCalls);
        Assert.Equal(@"C:\tools\claude.exe", loaded.ClaudePath);
        Assert.Equal(14, loaded.FontSize);

        Assert.True(loaded.Change(path, settings => ((AppSettings)settings).SpeakToolCalls = false));
        Assert.Equal(oldText, File.ReadAllText(old));
        Assert.False(AppSettings.LoadTakingOver(old, path, out _).SpeakToolCalls);
    }

    /// <summary>Bundle AX-5.2a: a take-over that failed gives the defaults with an error of a file not read, so that the window writes nothing this run.</summary>
    [Fact]
    public void A_take_over_that_failed_gives_the_defaults_as_from_a_file_not_read()
    {
        using var temp = new TempFolder("axchatcloud-takeover");
        var old = temp.File("axClaude.json", """{ "speakToolCalls": true }""");
        var path = Path.Combine(temp.Path, "axChatCloud.json");
        AppSettings loaded;
        string? error;
        using (new FileStream(old, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            loaded = AppSettings.LoadTakingOver(old, path, out error);
        }

        Assert.True(SettingsFile.NotRead(error));
        Assert.False(loaded.SpeakToolCalls);
        Assert.Equal(240, loaded.PtyColumns);
        Assert.False(File.Exists(path));
        Assert.True(AppSettings.LoadTakingOver(old, path, out error).SpeakToolCalls);
        Assert.Null(error);
    }
}

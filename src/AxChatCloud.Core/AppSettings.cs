using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Transcript;

namespace AxChatCloud.Core;

/// <summary>
/// Everything the app remembers between runs. Stored as JSON in <c>%APPDATA%\AxKit\axChatCloud.json</c>, axClaude.json's
/// taken over once (bundle AX-5.2a; see SPEC.md
/// Appendix C) through the bundle's <see cref="SettingsFile"/>. A missing or unreadable file falls
/// back to the defaults. The console fields (the size, the recent folders, the sounds, the signals, the transcript
/// options) are <see cref="ConsoleSettings"/>', shared with axTerminal; the font, the update check and the window's
/// place are <see cref="WindowSettings"/>' (bundle AX-6.5).
/// </summary>
public sealed class AppSettings : ConsoleSettings
{
    /// <summary>
    /// The settings of Claude Code's screen, retired when Claude Code's stream became the one source: an older file
    /// that holds them still loads, and the next change writes it back without them. The kept sessions
    /// (<c>streamSessions</c>) go too: a stored session id leaves the file.
    /// </summary>
    private static readonly string[] ScreenSettings =
    [
        "dismissSurveys", "openFeedbackDrafts", "showProgressRows", "questionNotices", "reviewAnswers", "claudeHooks",
        "groundInSessionFile", "eventCore", "claudeSource", "claudeSourceChosen", "streamSessions",
    ];

    /// <summary>
    /// The defaults of a new install follow the maintainer's own options (his word of 2026-11-21: "we must speak
    /// claude results on by default ... use my current options as defaults"): every line of a reply spoken
    /// (<see cref="ReplySpeech"/>), a question waiting after what is read (<see cref="InterruptForQuestions"/> off),
    /// and, of the console's shared settings, the working music and the louder alert in the background on, which
    /// axTerminal leaves off. A file that exists keeps what it holds.
    /// </summary>
    public AppSettings()
    {
        WorkingMusic = true;
        BackgroundAlert = true;
    }

    public string? LastProjectFolder { get; set; }
    public string? ClaudePath { get; set; }

    public bool AnnounceBell { get; set; } = true;

    /// <summary>How much of a reply is spoken as it arrives (FR-7.4): none, the first line of each message, or all.</summary>
    public ReplySpeechMode ReplySpeech { get; set; } = ReplySpeechMode.All;

    /// <summary>Speak the <c>tool:</c> row of each tool call as it arrives, whatever <see cref="ReplySpeech"/> says (FR-7.4).</summary>
    public bool SpeakToolCalls { get; set; }

    /// <summary>
    /// Speak the reply's lines as they arrive also while the caret is in the conversation (FR-7.4d); on, as before. Off, a line
    /// that arrives while the conversation has the focus is not spoken (its sound still plays), so that it does not talk over
    /// the line being read.
    /// </summary>
    public bool SpeakRepliesWhileReading { get; set; } = true;

    /// <summary>The words that keep a reply line silent (FR-7.4a): a line holding one is shown and not spoken.</summary>
    public List<string> SilentWords { get; set; } = [];

    /// <summary>Say "Ready" when Claude is ready after a start (FR-7.3a; the chime is the sounds' switch).</summary>
    public bool AnnounceReady { get; set; } = true;

    /// <summary>Say "Sent" or "Queued" after a message goes, and "Sent: 3, Yes, once" after an answer, from the list or the message field (FR-7.3a).</summary>
    public bool AnnounceSent { get; set; } = true;

    /// <summary>Say "Responding" when Claude's reply starts (FR-7.3a).</summary>
    public bool AnnounceResponding { get; set; } = true;

    /// <summary>Say "Claude goes on by itself" when a turn begins that the user did not send (FR-7.3b): work in the background ended and Claude Code took it up.</summary>
    public bool AnnounceSelfStarted { get; set; } = true;

    /// <summary>Say "Question closed" when Claude closes what it asked by itself (FR-7.3a).</summary>
    public bool AnnounceQuestionClosed { get; set; } = true;

    /// <summary>Speak Claude Code's own notes, such as "accept edits on" and "Conversation cleared" (FR-7.3a).</summary>
    public bool AnnounceClaudeNotices { get; set; } = true;

    /// <summary>
    /// Say the line "Allowed without asking, ..." each time the window answers a permission question yes by itself, by a
    /// yes for the session or full permission in the folder (FR-14.6, FR-14.7; FR-7.3a's pattern). Off, the line is still
    /// written into the conversation.
    /// </summary>
    public bool AnnounceAllowedUnasked { get; set; } = true;

    /// <summary>A short sound when work in the background starts and when it ends (FR-7.10): rising for a start, falling for an end.</summary>
    public bool SoundOnBackgroundWork { get; set; } = true;

    /// <summary>
    /// The recurring sound while work runs in the background (FR-7.10): slow soft chords, a tone more for each thing
    /// running, with a pause of <see cref="BackgroundChordPauseSeconds"/> between them. The name is from the first
    /// recurring sound and stays, so that a file keeps the user's choice.
    /// </summary>
    public bool BackgroundPulse { get; set; } = true;

    /// <summary>
    /// The pause between two chords: 2, 5, 10 or 20 seconds (<see cref="BackgroundChords.PauseSeconds"/>). The
    /// setting before it, <c>backgroundPulseSeconds</c> (how often the first recurring sound came), is read past
    /// without error and not carried over: every file starts with 2.
    /// </summary>
    public int BackgroundChordPauseSeconds { get; set; } = BackgroundChords.DefaultPauseSeconds;

    /// <summary>Say background work as it starts and ends (FR-7.10): off, since the sounds say it.</summary>
    public bool SayBackgroundWork { get; set; }

    /// <summary>
    /// A question Claude asks takes the focus wherever it is and cuts off what NVDA was reading, a reply included
    /// (D33). Off: the focus moves only from the bottom of the window, and the question waits after what is read.
    /// </summary>
    public bool InterruptForQuestions { get; set; }

    /// <summary>
    /// A question Claude asks by itself while a message is typed waits behind it, unseen, with its sound and one
    /// sentence of its kind, until Enter or Claude's question again shows it; an Enter that shows it sends the message
    /// after the answer (SPEC.md D33, Arrival; the maintainer's word of 2026-12-19, on by default). Off: the question
    /// takes the field's place at once, where the first Enter answers nothing (bundle AX-6.4).
    /// </summary>
    public bool QuestionsWaitWhileTyping { get; set; } = true;

    /// <summary>
    /// axChatCloud's recordings and exported conversations (<c>axchatcloud-…</c>, <c>axclaude-…</c> before the rename) are listed in the project repository's local
    /// exclude file, so git never offers them for a commit (D34). Off removes the lines.
    /// </summary>
    public bool KeepFilesOutOfGit { get; set; } = true;

    /// <summary>The settings file, <c>%APPDATA%\AxKit\axChatCloud.json</c>, named after the app (bundle AX-5.1, AX-5.2a).</summary>
    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxChatCloud).Name);

    /// <summary>The file the app kept its settings in under its former name, axClaude, read once and never written or deleted (bundle AX-5.2a; <see cref="LoadTakingOver"/>).</summary>
    public static string FormerPath => AppPaths.SettingsFile("axClaude");

    /// <summary>Loads the file, or returns defaults. <paramref name="error"/> describes an unreadable file.</summary>
    public static AppSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<AppSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    /// <summary>
    /// The settings at the window's start (bundle AX-5.2a): <paramref name="oldPath"/>, the file of the app's former
    /// name, taken over into <paramref name="path"/> once when <paramref name="path"/> is missing
    /// (<see cref="SettingsFile.TakeOver"/>), then <paramref name="path"/> loaded as <see cref="Load"/> loads it. When the
    /// take-over failed: the defaults, with its error, which reads as a file not read (<see cref="SettingsFile.NotRead"/>,
    /// bundle AX-5.3), so that the window writes nothing this run and the next start tries again.
    /// </summary>
    public static AppSettings LoadTakingOver(string oldPath, string path, out string? error)
    {
        if (SettingsFile.TakeOver(oldPath, path) is { } failed)
        {
            error = failed;
            var defaults = new AppSettings();
            defaults.Sanitize();
            return defaults;
        }

        return Load(path, out error);
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<AppSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axChatCloud's settings file.

    /// <summary>The folder Claude starts in: the last one, and the front of the recent list (FR-8.1).</summary>
    public void RememberFolder(string folder)
    {
        LastProjectFolder = folder;
        RememberRecentFolder(folder);
    }

    private void Sanitize()
    {
        SanitizeConsole();
        // A setting this app itself retired is not one a newer version wrote: it goes with the next change and is not
        // kept with the members this version does not know (bundle AX-5.8). The trusted folders of CC-D5 are agreements
        // in the consent file (AxKit.Core/FolderTrust): an older file's list trusts nothing.
        Retire("backgroundPulseSeconds");
        Retire("trustedFolders");
        foreach (var name in ScreenSettings)
        {
            Retire(name);
        }

        BackgroundChordPauseSeconds = BackgroundChords.SanitizePauseSeconds(BackgroundChordPauseSeconds);
        SilentWords = SpeechFilter.Words(SpeechFilter.Text(SilentWords ?? []));
    }
}

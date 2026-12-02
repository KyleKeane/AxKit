using AxClaude.Core.Transcript;
using AxKit.Core;

namespace AxClaude.Core;

/// <summary>
/// Everything the app remembers between runs. Stored as JSON in <c>%APPDATA%\AxKit\axClaude.json</c> (see SPEC.md
/// Appendix C) through the bundle's <see cref="SettingsFile"/>. A missing or unreadable file falls
/// back to the defaults. The console fields (the size, the recent folders, the sounds, the signals, the transcript
/// options) are <see cref="ConsoleSettings"/>', shared with axTerminal; the font, the update check and the window's
/// place are <see cref="WindowSettings"/>' (bundle AX-6.5).
/// </summary>
public sealed class AppSettings : ConsoleSettings
{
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

    /// <summary>The words that keep a reply line silent (FR-7.4a): a line holding one is shown and not spoken.</summary>
    public List<string> SilentWords { get; set; } = [];

    /// <summary>Say "Ready" when Claude is ready after a start (FR-7.3a; the chime is the sounds' switch).</summary>
    public bool AnnounceReady { get; set; } = true;

    /// <summary>Say "Sent" or "Queued" after a message goes (FR-7.3a).</summary>
    public bool AnnounceSent { get; set; } = true;

    /// <summary>Say "Responding" when Claude's reply starts (FR-7.3a).</summary>
    public bool AnnounceResponding { get; set; } = true;

    /// <summary>Say "Claude goes on by itself" when a turn begins that the user did not send (FR-7.3b): work in the background ended and Claude Code took it up.</summary>
    public bool AnnounceSelfStarted { get; set; } = true;

    /// <summary>Say "Question closed" when Claude closes what it asked by itself (FR-7.3a).</summary>
    public bool AnnounceQuestionClosed { get; set; } = true;

    /// <summary>Speak Claude's own notices, the bracketed rows such as "[accept edits on]", and "Conversation cleared" (FR-7.3a).</summary>
    public bool AnnounceClaudeNotices { get; set; } = true;

    /// <summary>Claude's feedback surveys are dismissed by the app, unheard (D33, 2026-11-12): its Dismiss, or No to the transcript question.</summary>
    public bool DismissSurveys { get; set; }

    /// <summary>A feedback draft Claude queued opens its review by itself once Claude is idle (D33). Off: it waits for /feedback.</summary>
    public bool OpenFeedbackDrafts { get; set; } = true;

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
    /// Show Claude Code's live progress rows in the conversation (FR-7.10; the user's decision of 2026-11-15, "an
    /// option, hidden at first"): the rows of running agents and workflows and the waiting row, never spoken either way.
    /// </summary>
    public bool ShowProgressRows { get; set; }

    /// <summary>
    /// Recognise what Claude waits on and show it in the control area in the message field's place, and keep
    /// messages out of a waiting question (D33, FR-2.10). Off: questions are only announced, as before 1.4.0.
    /// </summary>
    public bool QuestionNotices { get; set; } = true;

    /// <summary>
    /// A question Claude asks takes the focus wherever it is and cuts off what NVDA was reading, a reply included
    /// (D33). Off: the focus moves only from the bottom of the window, and the question waits after what is read.
    /// </summary>
    public bool InterruptForQuestions { get; set; }

    /// <summary>
    /// Show Claude's "Review your answers" after the last of its questions (D33). Off: the app submits the review for
    /// the user, unless it warns that a question has no answer.
    /// </summary>
    public bool ReviewAnswers { get; set; }

    /// <summary>
    /// axClaude's recordings and exported conversations (<c>axclaude-…</c>) are listed in the project repository's local
    /// exclude file, so git never offers them for a commit (D34). Off removes the lines.
    /// </summary>
    public bool KeepFilesOutOfGit { get; set; } = true;

    /// <summary>
    /// Events from Claude Code's hooks (docs/axClaude/events-and-grounding.md EG-9.1; Options, Developer): on, the
    /// settings file with the hooks is passed at a start of Claude Code and the window serves their pipe. Off: neither,
    /// from the next start, and the window works from the marks, the session file and the screen. Off at first (EG-D-9 as amended on 2026-11-15): passing hooks changes how the user's Claude Code runs, so it is his to turn on.
    /// </summary>
    public bool ClaudeHooks { get; set; } = false;

    /// <summary>
    /// Ground the conversation in Claude Code's session file (EG-9.2; Options, Developer): on, the window reads the
    /// file Claude Code keeps for the session, in memory only. Off: no record, and nothing is bound, pinned or moved.
    /// </summary>
    public bool GroundInSessionFile { get; set; } = true;

    /// <summary>The word of <see cref="EventCore"/> that puts every family of the core's decisions back in shadow.</summary>
    public const string EventCoreShadow = "shadow";

    /// <summary>The word of <see cref="EventCore"/> at first: the core is in charge of what the build puts it in charge of.</summary>
    public const string EventCoreOn = "on";

    /// <summary>
    /// The way back without a rebuild (EG-9.6, EG-4.11), set in the file alone: <c>on</c>, the core is in charge of
    /// the families of decisions the build gives it; <c>shadow</c>, the window's own code acts for all of them and the
    /// core only computes beside it. Any other word is read as <c>on</c>.
    /// </summary>
    public string EventCore { get; set; } = EventCoreOn;

    /// <summary>The words of <see cref="ClaudeSource"/>: the stream, which is the source at first, and the screen, the way back.</summary>
    public const string SourceScreen = "screen";
    public const string SourceStream = "stream";

    /// <summary>
    /// What feeds the window (docs/axClaude/stream-mode.md SM-9.1): <c>stream</c>, Claude Code as one process over
    /// pipes, read line by line, the source at first since the gate G0 (2026-12-01); <c>screen</c>, Claude Code in a
    /// pseudo console in screen reader mode, read row by row, the way back (SM-9.3). The screen holds only while
    /// <see cref="ClaudeSourceChosen"/> says the user chose it; any other file is read as the stream. A window is made
    /// for its source and keeps it (SM-9.2), so a change applies to the next window of axClaude. The command line's
    /// <c>--source</c> goes before it for one start.
    /// </summary>
    public string ClaudeSource { get; set; } = SourceStream;

    /// <summary>
    /// Whether <see cref="ClaudeSource"/> is the user's own choice, made with Options, Feed axClaude from the screen
    /// (SM-9.1). A file written before the gate G0 says <c>screen</c> because that was the default, not because anyone
    /// chose it: without this mark it is read as the stream, so that only a user's own choice keeps the screen.
    /// </summary>
    public bool ClaudeSourceChosen { get; set; }

    /// <summary>Whether a word names the stream as the source: that word alone, in any case; everything else is the screen.</summary>
    public static bool IsStream(string? source) => string.Equals(source?.Trim(), SourceStream, StringComparison.OrdinalIgnoreCase);

    /// <summary>How many folders <see cref="StreamSessions"/> keeps, the last used first.</summary>
    public const int KeptStreamSessions = 30;

    /// <summary>
    /// For each folder, the session a window the stream feeds last ran there (docs/axClaude/stream-mode.md SM-8.3),
    /// the last used first: the interactive program's <c>--continue</c> passes over a session the stream began, so a
    /// window the screen feeds takes it up by this id (<c>Streaming/SessionHandover.ForScreen</c>). An id: never shown,
    /// said or logged.
    /// </summary>
    public List<KeptSession> StreamSessions { get; set; } = [];

    /// <summary>The session a window the stream feeds last ran in the folder; null when none is kept.</summary>
    public string? StreamSessionOf(string folder) =>
        StreamSessions.FirstOrDefault(kept => SameFolder(kept.Folder, folder))?.Session;

    /// <summary>
    /// Keeps the session a window the stream feeds runs in the folder, first in the list, over what
    /// <paramref name="saved"/> holds (the list as the settings file has it now, which another window may have
    /// changed since this one read it: the file's members are merged whole, R-62). False, and nothing changed, for
    /// an id that is no session's and for the session already kept first for the folder.
    /// </summary>
    public bool KeepStreamSession(string folder, string session, IReadOnlyList<KeptSession>? saved = null)
    {
        if (!Streaming.SessionHandover.IsSessionId(session) || string.IsNullOrWhiteSpace(folder))
        {
            return false;
        }

        List<KeptSession> kept = [new KeptSession(folder, session), .. (saved ?? StreamSessions).Where(other => other is not null && !SameFolder(other.Folder, folder))];
        kept = kept.Take(KeptStreamSessions).ToList();
        if (kept.SequenceEqual(StreamSessions))
        {
            return false;
        }

        StreamSessions = kept;
        return true;
    }

    private static bool SameFolder(string? one, string? other) =>
        string.Equals(one?.TrimEnd('\\', '/'), other?.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

    public static string DefaultPath => AppPaths.SettingsFile("axClaude");

    /// <summary>Loads the file, or returns defaults. <paramref name="error"/> describes an unreadable file.</summary>
    public static AppSettings Load(string path, out string? error)
    {
        var settings = Read(path, out error, out var opened, out var asRead);
        if (opened)
        {
            // R-62's view after Sanitize (the second look at 07535342, L3): a value put in order on reading, the source
            // of a file before G0 among them, is no change of this window's that would override another's at its next
            // save; a retired member Sanitize took out stays in the view as read, so that the save drops it.
            SettingsFile.TakeView(path, settings, asRead);
        }
        else
        {
            // R-51: the window's own load did not open the file, so no save of this run writes it.
            SettingsFile.PassOver(path);
        }

        return settings;
    }

    /// <summary>
    /// The file as another window left it, read without taking it as this window's view (R-62; the second look at
    /// 07535342, M1: read with Load, a window's next save wrote its own old values over what another window had changed
    /// meanwhile, the user's choice of the source among them), its seal checked and its values put in order as a load
    /// does; null without a file or when it could not be opened. For a list this window changes over the file's own:
    /// the folders' kept sessions, the trusted folders.
    /// </summary>
    public static AppSettings? Saved(string path)
    {
        // Null too while the file could not be opened at the window's load (R-51; the second look at 1efae85d, H1):
        // the window holds the defaults then, and no list of the file's is to be made the window's.
        if (!File.Exists(path) || SettingsFile.PassedOver(path))
        {
            return null;
        }

        var saved = Read(path, out _, out var opened, out _);
        return opened ? saved : null;
    }

    /// <summary>The folders' kept sessions as the file holds them now (<see cref="Saved"/>); null without a file.</summary>
    public static IReadOnlyList<KeptSession>? SavedStreamSessions(string path) => Saved(path)?.StreamSessions;

    /// <summary>The file read, its seal checked and its values put in order, without the view (<see cref="Load"/>, <see cref="Saved"/>); <paramref name="asRead"/>, the settings before they were put in order.</summary>
    private static AppSettings Read(string path, out string? error, out bool opened, out string asRead)
    {
        var settings = SettingsFile.Read<AppSettings>(path, out error, out opened);
        if (!settings.SealHolds(path))
        {
            // The sealed fields the file held are named; the claude path's words, as before, when it held no folder.
            var words = settings.TrustedFolders is not { Count: > 0 } ? ClaudePathNotUsed
                : settings.ClaudePath is null ? TrustedFoldersNotUsed
                : ClaudePathNotUsed + " " + TrustedFoldersNotUsed;
            error = SettingsSeal.Refused(error, words);
            settings.ClaudePath = null;
            settings.TrustedFolders = [];
        }

        asRead = System.Text.Json.JsonSerializer.Serialize(settings, SettingsFile.JsonOptions);
        settings.Sanitize();
        return settings;
    }

    /// <summary>The seal over <see cref="ClaudePath"/> and <see cref="TrustedFolders"/> (bundle AX-5.6, Appendix C): written at every save, checked at every load.</summary>
    public string Seal { get; set; } = string.Empty;

    /// <summary>What the load's error text says when the seal does not check (Appendix C).</summary>
    public const string ClaudePathNotUsed = "The place of Claude Code in axClaude's settings, claudePath, was changed outside axKit and is not used: axClaude looks for Claude Code in the usual places. If it is not found, choose it again with Locate claude.exe in the notice that says so.";

    /// <summary>What the load's error text says when the seal does not check and the file names trusted folders (CC-D5).</summary>
    public const string TrustedFoldersNotUsed = "The folders trusted for Claude Code in axClaude's settings, trustedFolders, were changed outside axKit and are not used: axClaude asks again before Claude Code starts over its stream in each folder.";

    /// <summary>
    /// The folders the user trusted for Claude Code over its stream (docs/axClaude/stream-mode.md SM-7.1; the
    /// maintainer's decision CC-D5 of 2026-12-01), the last trusted first: the window does not ask again for one of
    /// them. Under the seal: a folder written in by another program is not trusted (<see cref="TrustedFoldersNotUsed"/>),
    /// nor is any in a file without a seal. The rule is <c>Streaming/FolderTrust</c>'s. Changed through
    /// <see cref="ChangeTrust"/> alone: every save takes the list the file holds then, with this window's changes made
    /// over it (the second look at 1efae85d, L1), so a list set here by hand over a file that has one is not written.
    /// </summary>
    public List<string> TrustedFolders { get; set; } = [];

    /// <summary>The sealed fields: the program started as Claude Code, then the trusted folders (none adds nothing, so a seal of before CC-D5 still checks).</summary>
    private string SealedText() => SettingsSeal.Text([ClaudePath, .. TrustedFolders ?? []]);

    /// <summary>The file's seal holds: it checks (<see cref="SettingsSeal.Checks"/>), and a file with trusted folders has one at all, since they are newer than every file of before the seal.</summary>
    private bool SealHolds(string path) =>
        !(string.IsNullOrEmpty(Seal) && TrustedFolders is { Count: > 0 })
        && SettingsSeal.Checks(path, Seal, SealedText(), new AppSettings().SealedText());

    /// <summary>Writes the file atomically: a temporary file next to it is moved into place; with its seal.</summary>
    public override void Save(string path)
    {
        Seal = SettingsSeal.Of(path, SealedText());
        // R-62: what another window saved meanwhile is kept, from a file whose seal checks, and sealed anew. The trusted
        // folders are the file's as it is now, read inside the save's mutex, with this window's changes made over them
        // (the second look at 1efae85d, M1 and L1), and are written as that makes them, never taken back by the view
        // (the second look at 3f36a19a, H2).
        if (SettingsFile.Save(path, this,
            file => file.SealHolds(path),
            merged => merged.Seal = SettingsSeal.Of(path, merged.SealedText()),
            own =>
            {
                own.TakeTrusted(Saved(path)?.TrustedFolders);
                own.Seal = SettingsSeal.Of(path, own.SealedText());
            },
            alwaysMine: [TrustedFoldersMember]))
        {
            // Only once they are written (the second look at 3f36a19a, M1): a save that throws (R-63) or passes the file
            // over (R-51) keeps them, to be made again over the file's list at the next take or save.
            _trustChanges.Clear();
            SettingsSeal.Remember(path);
        }
    }

    /// <summary>The JSON name of <see cref="TrustedFolders"/>, the member every save writes as this window made it (<see cref="Save"/>).</summary>
    private const string TrustedFoldersMember = "trustedFolders";

    /// <summary>The folders this window trusted or forgot since its last save, in order (CC-D5): made over the file's list at the save, which may hold another window's changes.</summary>
    private readonly List<(string Folder, bool Trust)> _trustChanges = [];

    /// <summary>
    /// A folder trusted or its trust forgotten (CC-D5): at once in this window's list, and again over the file's list
    /// as it is at the next save (<see cref="Save"/>, inside its mutex), so that another window's trust or forgetting
    /// since is kept and this window's old list never writes a forgotten folder back (the second look at 1efae85d, L1).
    /// </summary>
    public void ChangeTrust(string folder, bool trust)
    {
        _trustChanges.Add((folder, trust));
        TrustedFolders = trust ? Streaming.FolderTrust.Trusted(TrustedFolders, folder) : Streaming.FolderTrust.Forgotten(TrustedFolders, folder);
    }

    /// <summary>
    /// The trusted folders as the settings file holds them now (<paramref name="saved"/>, from <see cref="Saved"/>), with
    /// this window's changes not yet saved made over them, made this window's list (the second look at 1efae85d, M1): a
    /// folder forgotten in another window is not trusted here. Null, no file or one not read at the load, keeps the list.
    /// </summary>
    public void TakeTrusted(IReadOnlyList<string>? saved)
    {
        if (saved is null)
        {
            return;
        }

        var list = saved.ToList();
        foreach (var (folder, trust) in _trustChanges)
        {
            list = trust ? Streaming.FolderTrust.Trusted(list, folder) : Streaming.FolderTrust.Forgotten(list, folder);
        }

        TrustedFolders = list;
    }

    /// <summary>The folder Claude starts in: the last one, and the front of the recent list (FR-8.1).</summary>
    public void RememberFolder(string folder)
    {
        LastProjectFolder = folder;
        RememberRecentFolder(folder);
    }

    private void Sanitize()
    {
        SanitizeConsole();
        // A setting this app itself retired is not one a newer version wrote: it goes with the next save and is not
        // kept with the members this version does not know (bundle AX-5.8).
        OtherMembers?.Remove("backgroundPulseSeconds");
        BackgroundChordPauseSeconds = BackgroundChords.SanitizePauseSeconds(BackgroundChordPauseSeconds);
        SilentWords = SpeechFilter.Words(SpeechFilter.Text(SilentWords ?? []));
        EventCore = string.Equals(EventCore?.Trim(), EventCoreShadow, StringComparison.OrdinalIgnoreCase) ? EventCoreShadow : EventCoreOn;
        // G0 (SM-9.1): the screen only by the user's own choice of it; an old default, a word not known or none is the stream.
        ClaudeSource = ClaudeSourceChosen && string.Equals(ClaudeSource?.Trim(), SourceScreen, StringComparison.OrdinalIgnoreCase) ? SourceScreen : SourceStream;
        // A kept session is put on a command line: only a folder and a session's id, each once, as many as are kept.
        StreamSessions = (StreamSessions ?? [])
            .Where(kept => kept is not null && !string.IsNullOrWhiteSpace(kept.Folder) && Streaming.SessionHandover.IsSessionId(kept.Session))
            .DistinctBy(kept => kept.Folder.TrimEnd('\\', '/'), StringComparer.OrdinalIgnoreCase)
            .Take(KeptStreamSessions)
            .ToList();
        // CC-D5: full paths alone, each once.
        TrustedFolders = Streaming.FolderTrust.Sound(TrustedFolders);
    }
}

/// <summary>A folder and the session a window the stream feeds last ran there (<see cref="AppSettings.StreamSessions"/>).</summary>
public sealed record KeptSession(string Folder, string Session);

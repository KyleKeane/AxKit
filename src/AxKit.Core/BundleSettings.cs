using System.Text.Json;

namespace AxKit.Core;

/// <summary>
/// The settings of the whole bundle (docs/axKit/SPEC.md AX-3.1; the maintainer's answer of 2026-11-24, "One switch for
/// all"): whether the windows ask GitHub for a newer version at start, one switch at the end of Options that every app
/// follows, since every app is the same program file and one version. <c>%APPDATA%\AxKit\bundle.json</c> through
/// <see cref="SettingsFile"/>. An app's own file may hold that app's earlier Check for updates at start (Options,
/// General); the first time the file is not there, the switch starts off if any app had its own turned off, so that no
/// check the user had refused begins (<see cref="FromApps"/>). Read again at every use, since another window may have
/// changed it. It holds the second switch of the bundle, Keep a log of events (<see cref="KeepEventLog"/>), the
/// word said before a list that arrives by itself (<see cref="QuestionWord"/>), the third switch, Say why a
/// command is refused (<see cref="SayWhyRefused"/>), and the fourth, Options, Developer, Detailed log
/// (<see cref="DetailedLog"/>).
/// Tested in <c>tests/AxKit.Tests/BundleSettingsTests</c>.
/// </summary>
public sealed class BundleSettings
{
    public bool CheckForUpdates { get; set; } = true;

    /// <summary>The name of <see cref="CheckForUpdates"/> in the file.</summary>
    public const string CheckForUpdatesMember = "checkForUpdates";

    /// <summary>
    /// Options, Keep a log of events (docs/axKit/events.md section 9 point 5, the maintainer's decision of 2026-11-25): each event's time and kind
    /// written to <see cref="AppPaths.EventLogFile"/>, never its words (<see cref="Events.EventLogger"/>). Off by default.
    /// </summary>
    public bool KeepEventLog { get; set; }

    /// <summary>
    /// Options, Say why a command is refused (docs/axKit/SPEC.md AX-7.3c; the maintainer's rule of 2026-12-21, "refused
    /// sounds should have optional spoken error messages that can be toggled on or off in settings since these are very
    /// important for learning", and his answer "On by default"): the words of every refusal said after the refused
    /// sound. Off, the refused sound alone. The door drops the words (<c>AxKit.Forms/EventDoor</c>), following
    /// <see cref="Events.RefusalWords"/>. On by default; a file without the member, or one that does not read, keeps it on.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyName(SayWhyRefusedMember)]
    public bool SayWhyRefused { get; set; } = true;

    /// <summary>The name of <see cref="SayWhyRefused"/> in the file.</summary>
    public const string SayWhyRefusedMember = "sayWhyRefused";

    /// <summary>
    /// Options, Developer, Detailed log (docs/axKit/SPEC.md AX-5.1a; the maintainer's answer of 2026-12-25 to the data
    /// audit, question 3): on, the logs name files, folders and programs in full, for chasing a fault; off, each is its
    /// kind and the length of its name (<see cref="LogNames"/>). A starting line is never logged beyond its program's name
    /// either way. Off by default; a file without the member, or one that does not read, keeps it off.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyName(DetailedLogMember)]
    public bool DetailedLog { get; set; }

    /// <summary>The name of <see cref="DetailedLog"/> in the file.</summary>
    public const string DetailedLogMember = "detailedLog";

    /// <summary>
    /// Options, Word said before a question (the maintainer's wishes of 2026-12-15 and 2026-12-20; <see cref="QuestionOpening"/>):
    /// the user's own word, said before "Question", "Permission request", "Approval" or "Automation request" as a list
    /// that arrived by itself takes the focus. "Attention" by default; empty says the kind alone. Text the user typed:
    /// the setting is never logged nor sent, and the notice that edits it is withheld from axKit Tools; once said, it
    /// is part of an announcement like every other (the bundle's SPEC AX-9.1 says who can read that).
    /// In the file as <see cref="QuestionWordMember"/>, null until the user saves a word; a value that does not read,
    /// and null, give the word of the former member or the default (<see cref="ReadQuestionWord(string)"/>).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyName(QuestionWordMember)]
    public string? QuestionWord { get; set; }

    /// <summary>The name of <see cref="QuestionWord"/> in the file since the default became "Attention" (2026-12-20).</summary>
    public const string QuestionWordMember = "wordBeforeQuestion";

    /// <summary>
    /// The member the word had before (2026-12-15 to 2026-12-20), kept in the file as it is (<see cref="OtherMembers"/>)
    /// and only read: every change of the file wrote it, the default "Action" among them, so a word there is the
    /// user's own unless it is that default (<see cref="QuestionOpening.FormerDefaultWord"/>).
    /// </summary>
    public const string FormerQuestionWordMember = "questionWord";

    /// <summary>The members of the file this version does not know, kept as they were (AX-5.8).</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, JsonElement>? OtherMembers { get; set; }

    public static string DefaultPath => AppPaths.BundleSettingsFile;

    /// <summary>
    /// The settings from the file; without the file, from what the apps' own files said (<see cref="FromApps"/>). A
    /// file that is there and could not be read at all (held by another program, no JSON object), or whose
    /// <c>checkForUpdates</c> itself did not read, gives no update check: the default is on, and a network contact the
    /// user turned off must not come back through a damaged file (bundle rule 8). A <c>checkForUpdates</c> that read is
    /// the user's own, whatever else in the file did not read (<see cref="SettingsFile.ValueRead"/>).
    /// </summary>
    public static BundleSettings Read(string path, Func<IEnumerable<string?>> appFiles)
    {
        if (File.Exists(path))
        {
            var settings = SettingsFile.Load<BundleSettings>(path, out var error);
            if (!SettingsFile.ValueRead(error, CheckForUpdatesMember))
            {
                settings.CheckForUpdates = false;
            }

            return settings;
        }

        return new BundleSettings { CheckForUpdates = FromApps(appFiles()) };
    }

    /// <summary>The settings as every window reads them: the bundle's file, or the apps' own files of before.</summary>
    public static BundleSettings Read() => Read(DefaultPath, AppFiles);

    /// <summary>
    /// One change of the file (AX-5.7, <see cref="SettingsFile.Change{T}"/>), its update check first as
    /// <see cref="Read(string, Func{IEnumerable{string}})"/> gives it, read again before the change as the change's
    /// sanitizing: from the apps' own files when there is none, off when the file or the switch itself did not read, so
    /// that no change writes back a check the user had refused. As the sanitizing, it is no setting the change made: a
    /// <c>checkForUpdates</c> the file holds that did not read stays in the file as it was (AX-5.3), unless the change
    /// itself sets the switch. The file holds no window place, the one change a run through axKit Tools may write
    /// (docs/axKit/mcp.md MC-7), so a run is refused before anything is read or written. False when nothing was written.
    /// </summary>
    public static bool Change(string path, Func<IEnumerable<string?>> appFiles, Action<BundleSettings> change) =>
        ToolDoor.SettingsCheck() is null
        && SettingsFile.Change<BundleSettings>(path, change, sanitize: settings => settings.CheckForUpdates = Read(path, appFiles).CheckForUpdates); // Data written, bundle-settings: the bundle's settings file.

    /// <summary>
    /// The word said before a question as the file holds it now, cleaned (<see cref="QuestionOpening.Cleaned"/>): read at
    /// every question, never kept for the process's life, so that a change in another window holds at the next question.
    /// A missing file, one that could not be read, a value that is no text and null all give the default
    /// (<see cref="SettingsFile.Load{T}"/>, AX-5.3); an empty text is the user's own and says the kind alone. A file
    /// written before the default became "Attention" has no <see cref="QuestionWordMember"/>: its
    /// <see cref="FormerQuestionWordMember"/> is read then, a text that is not the former default "Action" being the
    /// user's own and staying, "Action" giving the default.
    /// </summary>
    public static string ReadQuestionWord(string path)
    {
        var settings = SettingsFile.Load<BundleSettings>(path, out _);
        return QuestionOpening.Cleaned(settings.QuestionWord ?? FormerWord(settings) ?? QuestionOpening.DefaultWord);
    }

    /// <summary>The word under <see cref="FormerQuestionWordMember"/>, when it is a text other than <see cref="QuestionOpening.FormerDefaultWord"/>; null otherwise.</summary>
    private static string? FormerWord(BundleSettings settings)
    {
        if (settings.OtherMembers is null)
        {
            return null;
        }

        foreach (var (name, value) in settings.OtherMembers)
        {
            if (name.Equals(FormerQuestionWordMember, StringComparison.OrdinalIgnoreCase) && value.ValueKind == JsonValueKind.String
                && value.GetString() is { } former && QuestionOpening.Cleaned(former) != QuestionOpening.FormerDefaultWord)
            {
                return former;
            }
        }

        return null;
    }

    /// <summary>The word said before a question, from the bundle's file (<see cref="ReadQuestionWord(string)"/>).</summary>
    public static string ReadQuestionWord() => ReadQuestionWord(DefaultPath);

    /// <summary>One change of the bundle's file (<see cref="Change(string, Func{IEnumerable{string}}, Action{BundleSettings})"/>).</summary>
    public static bool Change(Action<BundleSettings> change) => Change(DefaultPath, AppFiles, change);

    private static IEnumerable<string?> AppFiles() => AppFileNames().Select(AppPaths.SettingsFile).Select(ReadOrNull);

    /// <summary>
    /// The names of the apps' own files of before (<see cref="AppPaths.SettingsFile"/>): every app's name and every name
    /// it had before (<see cref="Dispatch.FormerNamesOf"/>, AX-1.1a), so that a check refused in axClaude.json stays
    /// refused after the rename to axChatCloud, before axChatCloud.json is there (rule 8).
    /// </summary>
    public static IEnumerable<string> AppFileNames() => Dispatch.Apps.SelectMany(app => Dispatch.FormerNamesOf(app).Prepend(app.Name));

    /// <summary>
    /// The switch as the apps' own files of before give it, each file's text or null for none: on unless one of them
    /// says <c>"checkForUpdates": false</c>. A file that is no JSON counts for nothing; a file that names a member
    /// twice, which its app reads as one that cannot be read (AX-5.3), is looked into all the same, which can only
    /// turn the check off.
    /// </summary>
    public static bool FromApps(IEnumerable<string?> texts)
    {
        foreach (var text in texts)
        {
            if (text is null)
            {
                continue;
            }

            try
            {
                using var document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("checkForUpdates", out var value) && value.ValueKind == JsonValueKind.False)
                {
                    return false;
                }
            }
            catch (JsonException)
            {
                // A file that does not read is the app's to report; it decides nothing here.
            }
        }

        return true;
    }

    private static string? ReadOrNull(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

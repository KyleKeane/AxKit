using System.Text.Json;

namespace AxKit.Core;

/// <summary>
/// The settings of the whole bundle (docs/axKit/SPEC.md AX-3.1; the maintainer's answer of 2026-11-24, "One switch for
/// all"): whether the windows ask GitHub for a newer version at start, one switch at the end of Options (the axKit menu until 2026-11-26) that every app
/// follows, since every app is the same program file and one version. <c>%APPDATA%\AxKit\bundle.json</c> through
/// <see cref="SettingsFile"/>. Until that day each app had its own Check for updates at start (Options, General); the
/// first time the file is not there, the switch starts off if any app had its own turned off, so that no check the user
/// had refused begins (<see cref="FromApps"/>). Read again at every use, since another window may have changed it.
/// Since 2026-11-25 it holds the second switch of the bundle, Keep a log of events (<see cref="KeepEventLog"/>).
/// Tested in <c>tests/AxKit.Tests/BundleSettingsTests</c>.
/// </summary>
public sealed class BundleSettings
{
    public bool CheckForUpdates { get; set; } = true;

    /// <summary>
    /// Options, Keep a log of events (docs/axKit/events.md section 9 point 5, the maintainer's decision of 2026-11-25): each event's time and kind
    /// written to <see cref="AppPaths.EventLogFile"/>, never its words (<see cref="Events.EventLogger"/>). Off by default.
    /// </summary>
    public bool KeepEventLog { get; set; }

    /// <summary>The members of the file this version does not know, kept as they were (AX-5.8).</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, JsonElement>? OtherMembers { get; set; }

    public static string DefaultPath => AppPaths.BundleSettingsFile;

    /// <summary>
    /// The settings from the file; without the file, from what the apps' own files said (<see cref="FromApps"/>). A
    /// file that is there and does not read whole (held by another program, damaged, one value not understood) gives
    /// no update check for that run: the default is on, and a network contact the user turned off must not come back
    /// through a damaged file (bundle rule 8; review, 2026-11-27).
    /// </summary>
    public static BundleSettings Read(string path, Func<IEnumerable<string?>> appFiles)
    {
        if (File.Exists(path))
        {
            var settings = SettingsFile.Load<BundleSettings>(path, out var error);
            if (error is not null)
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
    /// <see cref="Read(string, Func{IEnumerable{string}})"/> gives it, read again inside the change: from the apps' own
    /// files when there is none, off when the file does not read whole, so that no change writes back a check the user
    /// had refused. False when nothing was written.
    /// </summary>
    public static bool Change(string path, Func<IEnumerable<string?>> appFiles, Action<BundleSettings> change) =>
        SettingsFile.Change<BundleSettings>(path, settings =>
        {
            settings.CheckForUpdates = Read(path, appFiles).CheckForUpdates;
            change(settings);
        });

    /// <summary>One change of the bundle's file (<see cref="Change(string, Func{IEnumerable{string}}, Action{BundleSettings})"/>).</summary>
    public static bool Change(Action<BundleSettings> change) => Change(DefaultPath, AppFiles, change);

    private static IEnumerable<string?> AppFiles() => AppFileNames().Select(AppPaths.SettingsFile).Select(ReadOrNull);

    /// <summary>
    /// The names of the apps' own files of before (<see cref="AppPaths.SettingsFile"/>): every app's name and every name
    /// it had before (<see cref="Dispatch.FormerNamesOf"/>, AX-1.1a), so that a check refused in axClaude.json stays
    /// refused after the rename to axChatCloud, before axChatCloud.json is there (rule 8; the second look at the rename,
    /// S3-1).
    /// </summary>
    public static IEnumerable<string> AppFileNames() => Dispatch.Apps.SelectMany(app => Dispatch.FormerNamesOf(app).Prepend(app.Name));

    /// <summary>
    /// The switch as the apps' own files of before give it, each file's text or null for none: on unless one of them
    /// says <c>"checkForUpdates": false</c>. A file that does not read counts for nothing.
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

using AxKit.Core;

namespace AxMedia.Core;

/// <summary>
/// Everything axMedia remembers between runs (SPEC.md AM-7.1), in <c>%APPDATA%\AxKit\axMedia.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font, the update check and the window's place from
/// <see cref="WindowSettings"/>, plus the speed, the seek step, whether each file is said as it starts, and the
/// files and folders added by command. A missing or unreadable file falls back to the defaults.
/// </summary>
public sealed class MediaSettings : WindowSettings
{


    /// <summary>The one unprompted announcement: the name of the next file when the player moves on (AM-4.3, G5).</summary>
    public bool SayEachFile { get; set; } = true;

    /// <summary>The playback speed, kept for the next file and the next window (AM-4.3).</summary>
    public double Speed { get; set; } = 1;

    /// <summary>What Ctrl+Left and Ctrl+Right move by.</summary>
    public int SeekSeconds { get; set; } = 15;

    /// <summary>The files and folders added by command (Add files, Add folder), newest first, for Queue → Open recent (AM-3.2).</summary>
    public List<string> Recent { get; set; } = [];

    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxMedia).Name);

    public static MediaSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<MediaSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<MediaSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axMedia's settings file.

    /// <summary>Puts the path at the front of <see cref="Recent"/>, once, and keeps the list to <see cref="RecentPaths.Max"/>: a plain list; the window makes no change of it while the bundle's switch is off (bundle AX-5.12).</summary>
    public void Remember(string path) => Remember(path, kept: true);

    /// <summary><see cref="Remember(string)"/> with the switch given: not <paramref name="kept"/>, the list is left as it is.</summary>
    public void Remember(string path, bool kept) => RecentPaths.Remember(Recent, path, kept, RecentPaths.Max);

    private void Sanitize()
    {
        SanitizeWindow();
        Speed = MediaFiles.SanitizeSpeed(Speed);
        if (SeekSeconds is < 1 or > 600)
        {
            SeekSeconds = 15;
        }

        Recent = RecentPaths.Sanitize(Recent, RecentPaths.Max);
    }
}

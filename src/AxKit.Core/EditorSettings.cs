namespace AxKit.Core;

/// <summary>
/// Everything an editor window remembers between runs (docs/axDown/SPEC.md AD-8), in <c>%APPDATA%\AxKit\axDown.json</c>
/// (or the app's own file) through the bundle's <see cref="SettingsFile"/>: the font and the window's place from
/// <see cref="WindowSettings"/>, plus the recent files and the switch of the spoken line numbers. The update check is the bundle's, in <c>bundle.json</c>
/// (<see cref="BundleSettings"/>); an older file's <c>checkForUpdates</c> is read once by <see cref="BundleSettings.FromApps"/>. Word wrap is the bundle's, in the theme
/// file's display settings (docs/axKit/theme.md TH-6); a <c>wordWrap</c> key left in the file is ignored.
/// A missing or unreadable file falls back to the defaults.
/// </summary>
public sealed class EditorSettings : WindowSettings
{
    /// <summary>The last files opened or saved under a name, newest first, for File → Open recent file (AD-4.1); at most <see cref="RecentPaths.Max"/>.</summary>
    public List<string> RecentFiles { get; set; } = [];

    /// <summary>
    /// Options, Text, Say line numbers (AD-8, AD-2.9; the maintainer's ask of 2026-12-30): while on, the window says
    /// "Line 12" after a key of the user's takes the caret to another line of the file; off at first.
    /// </summary>
    public bool SayLineNumbers { get; set; }

    /// <summary>Loads the file, or returns defaults. <paramref name="error"/> describes an unreadable file.</summary>
    public static EditorSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<EditorSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<EditorSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: an editor's settings file, its recent files among them.

    /// <summary>Puts the file at the front of <see cref="RecentFiles"/>, once, and keeps the list to <see cref="RecentPaths.Max"/>: a plain list; a window passes the bundle's switch itself (<see cref="RememberFile(string, bool)"/>, AX-5.12), or makes no change while it is off.</summary>
    public void RememberFile(string path) => RememberFile(path, kept: true);

    /// <summary><see cref="RememberFile(string)"/> with the switch given: not <paramref name="kept"/>, the list is left as it is.</summary>
    public void RememberFile(string path, bool kept) => RecentPaths.Remember(RecentFiles, path, kept);

    private void Sanitize()
    {
        SanitizeWindow();
        RecentFiles = RecentPaths.Sanitize(RecentFiles);
    }
}

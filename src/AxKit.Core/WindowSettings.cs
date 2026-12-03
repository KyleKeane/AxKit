namespace AxKit.Core;

/// <summary>
/// What every window of the bundle remembers between runs (docs/axKit/SPEC.md AX-5.3, AX-6.5): the text font and the
/// window's place. The update check at start was each app's until 2026-11-24 and is the bundle's now
/// (<see cref="BundleSettings"/>); an older file's <c>checkForUpdates</c> is kept among the members this version does
/// not know, and is read once by <see cref="BundleSettings.FromApps"/>. Each app's settings class derives from it and adds its own; the file keeps
/// the app's shape, since every property serializes under its own name. The window base (<c>AxKit.Forms/AxKitForm</c>)
/// reads and writes these without knowing the app.
/// </summary>
public abstract class WindowSettings
{
    /// <summary>Null means the Windows system font (which follows the text size setting under Accessibility).</summary>
    public string? FontFamily { get; set; }

    /// <summary>Point size; 0 means the system font size.</summary>
    public float FontSize { get; set; }

    public bool FontBold { get; set; }

    public WindowPlacement? Window { get; set; }

    /// <summary>
    /// The members of the file this version does not know (AX-5.8; repairs.md R-67): a setting a newer version added is
    /// kept as it was and written back at every change. One member is never kept: the <c>seal</c> a version before
    /// 2026-12-02 wrote, which nothing reads any more (<see cref="SanitizeWindow"/>).
    /// </summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? OtherMembers { get; set; }

    /// <summary>
    /// One change of the file (AX-5.7, <see cref="SettingsFile.Change{T}"/>): the file read fresh as its own class, so
    /// that the serializer sees every property, its values put in order as the class's load does, then
    /// <paramref name="change"/> made on it and the file written. False when nothing was written.
    /// </summary>
    public abstract bool Change(string path, Action<WindowSettings> change);

    /// <summary>
    /// <see cref="Change"/>, unless the window's own load could not read the file (<paramref name="loadError"/>,
    /// <see cref="SettingsFile.NotRead"/>): such a window holds the defaults, its changes last until it closes, and
    /// nothing is written, so that its lists never take the place of the file's (AX-5.3; the second look at 6c130610,
    /// H1). False then, as for any change not written.
    /// </summary>
    public bool ChangeIfRead(string path, string? loadError, Action<WindowSettings> change) =>
        !SettingsFile.NotRead(loadError) && Change(path, change);

    /// <summary>The common fields back to their defaults when the file holds nonsense; each class's Sanitize calls it first.</summary>
    protected void SanitizeWindow()
    {
        // The seal of a file from before the seals went (AX-5.6): a member no version knows, which would otherwise be
        // written back for good with the settings a newer version added (the second look at d439333f, L8).
        Retire("seal");

        if (FontSize is < 0 or > 96)
        {
            FontSize = 0;
        }

        if (string.IsNullOrWhiteSpace(FontFamily))
        {
            FontFamily = null;
        }

        if (Window is { } w && (w.Width < 200 || w.Height < 150))
        {
            Window = null;
        }
    }

    /// <summary>
    /// A member an earlier version of this app wrote and no version reads any more (the seal; a yes kept here until it
    /// moved into the consent file, 2026-12-02, AX-11.5a): taken out of the members this version does not know, so that
    /// it is passed over on read and never written back.
    /// </summary>
    protected void Retire(string name)
    {
        if (OtherMembers?.Keys.FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) is { } found)
        {
            OtherMembers.Remove(found);
        }
    }
}

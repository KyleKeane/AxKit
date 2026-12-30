using AxKit.Core;

namespace AxProcess.Core;

/// <summary>
/// Everything axProcess remembers between runs (SPEC.md PR-7.1), in <c>%APPDATA%\AxKit\axProcess.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font, the update check and the window's place from
/// <see cref="WindowSettings"/>, and the order of the Processes view.
/// </summary>
public sealed class ProcessSettings : WindowSettings
{
    public ProcessSort SortBy { get; set; } = ProcessSort.Memory;

    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxProcess).Name);

    public static ProcessSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<ProcessSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<ProcessSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axProcess's settings file.

    private void Sanitize()
    {
        SanitizeWindow();
        if (!Enum.IsDefined(SortBy))
        {
            SortBy = ProcessSort.Memory;
        }
    }
}

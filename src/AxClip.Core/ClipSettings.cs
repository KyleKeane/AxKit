using System.Text.Json;
using AxKit.Core;

namespace AxClip.Core;

/// <summary>
/// Everything axClip remembers between runs (SPEC.md CP-6.1), in <c>%APPDATA%\AxKit\axClip.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font and the update check from <see cref="WindowSettings"/>, the hotkey,
/// Start with Windows and Say the first match while typing from <see cref="HotkeySettings"/>. Never the history, which
/// lives in memory only (CP-D2; the maintainer's decision of 2026-12-03, CP-D5): a file that still holds the kept history
/// of an earlier version loses it at the first start (<see cref="Load"/>).
/// </summary>
public sealed class ClipSettings : HotkeySettings
{
    /// <summary>Ctrl+Shift+Comma (CP-D1, bundle AX-8.11; since 2026-11-24, the maintainer's move that gives Ctrl+Shift+Apostrophe to axAutomate's launcher; Apostrophe since the swap with axTemplate of 2026-11-23 before that).</summary>
    protected override Hotkey DefaultHotkey => new(Hotkey.Control | Hotkey.Shift, 0xBC);

    /// <summary>Windows+Alt+V, the default until 2026-11-14, and Ctrl+Shift+Semicolon, until 2026-11-23 (CP-D1): a file that holds one is taken over to the new default.</summary>
    protected override IReadOnlyList<Hotkey> RetiredDefaults => [new(Hotkey.Windows | Hotkey.Alt, 'V'), new(Hotkey.Control | Hotkey.Shift, 0xBA), new(Hotkey.Control | Hotkey.Shift, 0xDE)];

    public static string DefaultPath => AppPaths.SettingsFile("axClip");

    /// <summary>What the window says once, at its first showing, after <see cref="Load"/> removed a kept history (CP-3.4).</summary>
    public const string KeptHistoryRemovedText = "The kept clipboard history was removed: axClip now keeps its history only while it runs.";

    /// <summary>
    /// The two members of the file through which a version up to 5.10.0 kept the history between runs (Keep history
    /// between runs and the history encrypted for the account): retired, so that they are passed over on read and
    /// never written back (CP-3.4).
    /// </summary>
    public static readonly IReadOnlyList<string> RetiredMembers = ["keepHistory", "protectedHistory"];

    /// <summary>
    /// This load removed a kept history from the file (CP-3.4): the file held one, and the removal was written. Said
    /// once, as the window's start note (<see cref="KeptHistoryRemovedText"/>).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool KeptHistoryRemoved { get; private set; }

    /// <summary>
    /// The file read and put in order. A file that still holds the two retired members (an update from 5.10.0 or a
    /// development build) loses them through one <see cref="SettingsFile.Change{T}"/>, and the copy beside it
    /// (<c>.bad</c>), which can hold an older kept history, is deleted; <see cref="KeptHistoryRemoved"/> when the file
    /// held a history. A load that could not read the file writes and deletes nothing (bundle AX-5.3), and a change not
    /// written is logged and tried again at the next start.
    /// </summary>
    public static ClipSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<ClipSettings>(path, out error);
        var held = HeldHistory(settings);
        var retired = settings.Sanitize();
        if (retired && !SettingsFile.NotRead(error))
        {
            if (SettingsFile.Change<ClipSettings>(path, changed => changed.Sanitize()))
            {
                DeleteCopyBeside(path);
                settings.KeptHistoryRemoved = held;
                Log.Info(held ? "The kept clipboard history was removed from the settings file" : "The retired Keep history setting was removed from the settings file");
            }
            else
            {
                Log.Error("The kept clipboard history could not be removed from the settings file; the next start tries again");
            }
        }

        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<ClipSettings>(path, settings => { settings.Sanitize(); change(settings); });

    /// <summary>Whether the file held a kept history: its <c>protectedHistory</c> member a text with something in it.</summary>
    private static bool HeldHistory(ClipSettings settings) =>
        settings.OtherMembers?.FirstOrDefault(member => string.Equals(member.Key, RetiredMembers[1], StringComparison.OrdinalIgnoreCase)) is { Value: { ValueKind: JsonValueKind.String } value }
        && !string.IsNullOrEmpty(value.GetString());

    /// <summary>The values put in order, on every read, a change's fresh read included; whether a retired member was there.</summary>
    private bool Sanitize()
    {
        SanitizeHotkey();
        var retired = RetiredMembers.Any(name => OtherMembers?.Keys.Any(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) == true);
        foreach (var name in RetiredMembers)
        {
            Retire(name);
        }

        return retired;
    }

    /// <summary>The copy of the file beside it (<c>axClip.json.bad</c>), deleted: it may hold an older kept history.</summary>
    private static void DeleteCopyBeside(string path)
    {
        try
        {
            File.Delete(path + ".bad");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("The copy beside axClip's settings file could not be deleted", ex);
        }
    }
}

using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxStart.Core;

/// <summary>
/// Everything axStart remembers between runs (SPEC.md AS-5.1), in <c>%APPDATA%\AxKit\axStart.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font and the update check from <see cref="WindowSettings"/> (the window's
/// place is not used: the window is centred), the hotkey, Start with Windows and Say the first match while typing
/// from <see cref="HotkeySettings"/>, the two keys that say what they will soon do (AS-4.4), and how often axStart
/// started each program, for the order of the matches. A
/// missing or unreadable file falls back to the defaults.
/// </summary>
public sealed class StartSettings : HotkeySettings
{
    /// <summary>Ctrl+Shift+Space (AS-4.1).</summary>
    protected override Hotkey DefaultHotkey => Hotkey.Default;

    /// <summary>Ctrl+Shift+Period (AS-4.4, the maintainer's word of 2026-12-20, "please use . to be the quick add task"): add a task from anywhere, axTask's form Add a task (its SPEC TK-10).</summary>
    public static Hotkey DefaultAddTaskHotkey => new(Hotkey.Control | Hotkey.Shift, 0xBE);

    /// <summary>
    /// What Add a task's key says when axTask's form did not start (AS-4.4, bundle AX-7.3e, the maintainer's decision of
    /// 2026-12-21): one fixed sentence after the sound of a failure, by a Windows notification from the hidden window;
    /// the reason, Windows' error number, goes to the log alone.
    /// </summary>
    public const string AddTaskNotStarted = "axTask did not start";

    /// <summary>Ctrl+Shift+Slash (AS-4.4, the same word: "a placeholder string spoken on / that says this will soon run an automation"): run an automation from anywhere, not built yet; the key says so.</summary>
    public static Hotkey DefaultAutomationHotkey => new(Hotkey.Control | Hotkey.Shift, 0xBF);

    /// <summary>Add a task's key as text, the file's <c>addTaskHotkey</c>; empty for no key.</summary>
    [JsonPropertyName("addTaskHotkey")]
    public string AddTaskHotkeyText { get; set; } = DefaultAddTaskHotkey.ToString();

    /// <summary>Run an automation's key as text, the file's <c>automationHotkey</c>; empty for no key.</summary>
    [JsonPropertyName("automationHotkey")]
    public string AutomationHotkeyText { get; set; } = DefaultAutomationHotkey.ToString();

    /// <summary>Add a task's key; null while the user gave it to nothing.</summary>
    [JsonIgnore]
    public Hotkey? AddTaskKey => KeyOf(AddTaskHotkeyText, DefaultAddTaskHotkey);

    /// <summary>Run an automation's key; null while the user gave it to nothing.</summary>
    [JsonIgnore]
    public Hotkey? AutomationKey => KeyOf(AutomationHotkeyText, DefaultAutomationHotkey);

    /// <summary>Each program's display name and how often axStart started it (AS-2.2).</summary>
    public Dictionary<string, int> Starts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxStart).Name);

    public static StartSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<StartSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<StartSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axStart's settings file.

    /// <summary>One more start of the program (AS-2.3).</summary>
    public void Started(string name) => Starts[name] = (Starts.TryGetValue(name, out var count) ? count : 0) + 1;

    private void Sanitize()
    {
        SanitizeHotkey();
        AddTaskHotkeyText = AddTaskKey?.ToString() ?? string.Empty;
        AutomationHotkeyText = AutomationKey?.ToString() ?? string.Empty;
        // Read back with the serializer's own comparer: names differing in case only would be added together. No file
        // brings two such names here: one that names a program twice, capitals aside, is not read (bundle AX-5.3).
        var starts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, count) in Starts ?? [])
        {
            if (!string.IsNullOrWhiteSpace(name) && count > 0)
            {
                starts[name] = (starts.TryGetValue(name, out var before) ? before : 0) + count;
            }
        }

        Starts = starts;
    }
}

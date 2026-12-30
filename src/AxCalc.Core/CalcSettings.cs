using AxKit.Core;

namespace AxCalc.Core;

/// <summary>
/// Everything axCalc remembers between runs (SPEC.md AC-9.1), in <c>%APPDATA%\AxKit\axCalc.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font, the update check and the window's place from
/// <see cref="WindowSettings"/>, the angle unit, and, while Keep history is on, the history and the variables.
/// </summary>
public sealed class CalcSettings : WindowSettings
{
    public const int MaxHistory = 500;

    /// <summary>The trigonometric functions in degrees; radians when false (AC-3.3).</summary>
    public bool Degrees { get; set; } = true;

    /// <summary>
    /// Options → Keep history between runs (AC-9.1): off, the file holds no history and no variables. Off at first (bundle
    /// AX-5.12, the maintainer's answer of 2026-12-25): a file that holds it on keeps it on, since every file axCalc
    /// wrote names the member, and only a fresh file starts without the history. A value the file holds that is no
    /// true or false is read as on (<see cref="KeepHistoryReader"/>), as it was read before the default changed, so that
    /// the history it kept is not dropped.
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(KeepHistoryReader))]
    public bool KeepHistory { get; set; }

    /// <summary>The history, oldest first, at most <see cref="MaxHistory"/>.</summary>
    public List<CalcEntry> History { get; set; } = [];

    public Dictionary<string, double> Variables { get; set; } = [];

    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxCalc).Name);

    public static CalcSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<CalcSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<CalcSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axCalc's settings file, its history and variables among them.

    /// <summary>The window's history and variables into the settings, or nothing of them with Keep history off.</summary>
    public void Keep(IEnumerable<CalcEntry> history, IEnumerable<KeyValuePair<string, double>> variables)
    {
        History = KeepHistory ? history.TakeLast(MaxHistory).ToList() : [];
        Variables = KeepHistory ? variables.ToDictionary(pair => pair.Key, pair => pair.Value) : [];
    }

    private void Sanitize()
    {
        SanitizeWindow();
        History = (History ?? []).Where(entry => entry is { Expression: not null, Answer: not null } && double.IsFinite(entry.Value)).TakeLast(MaxHistory).ToList();
        Variables = (Variables ?? []).Where(pair => Calculator.IsVariableName(pair.Key) && double.IsFinite(pair.Value))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        if (!KeepHistory)
        {
            History = [];
            Variables = [];
        }
    }
}

/// <summary>
/// Keep history as the file holds it (<see cref="CalcSettings.KeepHistory"/>, AC-9.1): true and false as they are;
/// anything else, a text, a number, a list or an object, is read as on, which was the default when it was written, so
/// that a later change writes it back as true and keeps the history. Written as true or false.
/// </summary>
public sealed class KeepHistoryReader : System.Text.Json.Serialization.JsonConverter<bool>
{
    public override bool Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
    {
        if (reader.TokenType == System.Text.Json.JsonTokenType.False)
        {
            return false;
        }

        // An object or a list: passed over whole.
        reader.Skip();
        return true;
    }

    public override void Write(System.Text.Json.Utf8JsonWriter writer, bool value, System.Text.Json.JsonSerializerOptions options) =>
        writer.WriteBooleanValue(value);
}

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AxKit.Core;

/// <summary>One colour of a theme (docs/axKit/theme.md TH-1.3): Windows' own colour for the class, or an RGB value.</summary>
public readonly record struct ThemeColor(int? Rgb)
{
    public static readonly ThemeColor System = new(null);

    public bool IsSystem => Rgb is null;
}

/// <summary>
/// The theme file (docs/axKit/theme.md): <c>%APPDATA%\AxKit\theme.json</c>, one for the bundle, with a colour or
/// <c>system</c> for every class of object the windows draw (TH-2), and the display settings (TH-6: the editors' word
/// wrap). Read here, painted by <c>AxKit.Forms.ThemePainter</c>. No file, or <c>system</c> everywhere, is no change at
/// all (AX-7.7). Keys the bundle does not know are kept when the file is written again (TH-1.4); a value not understood
/// is <c>system</c> and counted, for Reload's sentence.
/// </summary>
public sealed class Theme
{
    public const string Format = "axkit-theme 1";

    /// <summary>The classes of object (TH-2), in the file's order; each has <c>.background</c> and <c>.foreground</c>.</summary>
    public static readonly IReadOnlyList<string> Classes =
        ["window", "text", "transcript", "list", "field", "band", "notice", "status", "menu", "button", "titleBar"];

    /// <summary>Every key of the file's <c>colors</c> object: the classes with their two sides.</summary>
    public static readonly IReadOnlyList<string> Keys =
        [.. Classes.SelectMany(name => new[] { name + ".background", name + ".foreground" })];

    private const string SystemWord = "system";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Dictionary<string, ThemeColor> _colors;

    private Theme(bool enabled, string name, bool wordWrap, bool sayNewLine, bool headingSound, bool openingSounds, bool windowSound, Dictionary<string, ThemeColor> colors, IReadOnlyList<string> notUnderstood)
    {
        Enabled = enabled;
        Name = name;
        WordWrap = wordWrap;
        SayNewLine = sayNewLine;
        HeadingSound = headingSound;
        OpeningSounds = openingSounds;
        WindowSound = windowSound;
        _colors = colors;
        NotUnderstood = notUnderstood;
    }

    /// <summary>TH-1.5: false keeps the file and paints nothing of the colours; the display settings (TH-6) hold either way.</summary>
    public bool Enabled { get; }

    /// <summary>TH-6.1: whether the editors wrap long lines, <c>display.wordWrap</c>; on when the file or the key is missing.</summary>
    public bool WordWrap { get; }

    /// <summary>TH-6.5: whether a line break typed into a field is said, "new line" (AX-7.8), <c>display.sayNewLine</c>; on when the file or the key is missing.</summary>
    public bool SayNewLine { get; }

    /// <summary>TH-6.6: whether a move onto a heading plays the heading sound first (AX-7.9), <c>display.headingSound</c>; on when the file or the key is missing.</summary>
    public bool HeadingSound { get; }

    /// <summary>TH-6.7: whether a form, a list to choose from, a field or a text that opens in the window plays the sound of its kind first (AX-7.11), <c>display.openingSounds</c>; on when the file or the key is missing.</summary>
    public bool OpeningSounds { get; }

    /// <summary>TH-6.8: whether a window plays the sound of a window opening as it starts to open (AX-7.11a), <c>display.windowSound</c>; on when the file or the key is missing.</summary>
    public bool WindowSound { get; }

    /// <summary>
    /// TH-6.8 read at a window's start, before any window exists: whether the theme file in <paramref name="path"/>
    /// leaves the sound of a window opening on. On when there is no file, or it is not a theme.
    /// </summary>
    public static bool WindowSoundOn(string path) => Load(path, out _)?.WindowSound ?? true;

    public string Name { get; }

    /// <summary>The keys whose value was not understood, in the file's order (TH-1.4).</summary>
    public IReadOnlyList<string> NotUnderstood { get; }

    /// <summary>The colour of a key, <c>window.background</c>; <see cref="ThemeColor.System"/> for a key missing or not understood.</summary>
    public ThemeColor Color(string key) => _colors.TryGetValue(key, out var colour) ? colour : ThemeColor.System;

    /// <summary>
    /// The theme in <paramref name="path"/>, or null with <paramref name="problem"/> null when there is no file, and
    /// null with the reason when the file is not a theme (TH-1.6).
    /// </summary>
    public static Theme? Load(string path, out string? problem)
    {
        if (!File.Exists(path))
        {
            problem = null;
            return null;
        }

        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problem = ex.Message;
            return null;
        }

        return Read(text, out problem);
    }

    /// <summary>The theme in a file's text; null with the reason when it is not one.</summary>
    public static Theme? Read(string text, out string? problem)
    {
        JsonObject root;
        try
        {
            // A member named twice is refused here, as not JSON, never later at a member asked for.
            root = JsonText.Parse(text, lenient: true) as JsonObject
                ?? throw new JsonException("not a JSON object");
        }
        catch (JsonException ex)
        {
            problem = "not JSON: " + ex.Message;
            return null;
        }

        if (TextOf(root["format"]) is not Format)
        {
            problem = $"not a theme file: its format is not \"{Format}\"";
            return null;
        }

        problem = null;
        var enabled = root["enabled"] is not JsonValue flag || !flag.TryGetValue<bool>(out var value) || value;
        var colors = new Dictionary<string, ThemeColor>(StringComparer.Ordinal);
        var notUnderstood = new List<string>();
        if (root["colors"] is JsonObject given)
        {
            // In the file's order (TH-1.4), so that Reload names the values not understood as the user reads them.
            foreach (var (key, node) in given)
            {
                if (!Keys.Contains(key) || node is null)
                {
                    continue;
                }

                if (TextOf(node) is { } word && string.Equals(word.Trim(), SystemWord, StringComparison.OrdinalIgnoreCase))
                {
                    colors[key] = ThemeColor.System;
                }
                else if (TextOf(node) is { } hex && ParseColor(hex, out var rgb))
                {
                    colors[key] = new ThemeColor(rgb);
                }
                else
                {
                    notUnderstood.Add(key);
                }
            }
        }

        // The display settings (TH-6), after the colours as the template has them; a value that is not true or false is on and counted.
        var display = root["display"] as JsonObject;
        var wordWrap = DisplayFlag(display, "wordWrap", notUnderstood);
        var sayNewLine = DisplayFlag(display, "sayNewLine", notUnderstood);
        var headingSound = DisplayFlag(display, "headingSound", notUnderstood);
        var openingSounds = DisplayFlag(display, "openingSounds", notUnderstood);
        var windowSound = DisplayFlag(display, "windowSound", notUnderstood);
        return new Theme(enabled, TextOf(root["name"]) ?? string.Empty, wordWrap, sayNewLine, headingSound, openingSounds, windowSound, colors, notUnderstood);
    }

    /// <summary>One switch of the display settings: on when the object or the key is missing; on and counted when the value is not true or false.</summary>
    private static bool DisplayFlag(JsonObject? display, string key, List<string> notUnderstood)
    {
        if (display?[key] is not { } node)
        {
            return true;
        }

        if (node is JsonValue value && value.TryGetValue<bool>(out var on))
        {
            return on;
        }

        notUnderstood.Add("display." + key);
        return true;
    }

    /// <summary>A whole file with every class at <c>system</c> (TH-1.2), for Edit theme file when there is none.</summary>
    public static string Template()
    {
        var colors = new JsonObject();
        foreach (var key in Keys)
        {
            colors[key] = SystemWord;
        }

        var root = new JsonObject
        {
            ["format"] = Format,
            ["enabled"] = true,
            ["name"] = "My theme",
            ["colors"] = colors,
            ["display"] = new JsonObject { ["wordWrap"] = true, ["sayNewLine"] = true, ["headingSound"] = true, ["openingSounds"] = true, ["windowSound"] = true },
        };
        return ToText(root);
    }

    /// <summary>
    /// Writes <c>enabled</c> into the file, every other key kept as it is (TH-1.4, TH-1.5); the template first when
    /// there is no file. The reason when the file could not be changed (not JSON, not writable), null when it was.
    /// </summary>
    public static string? SetEnabled(string path, bool enabled) => Write(path, root => root["enabled"] = enabled);

    /// <summary>Writes <c>display.wordWrap</c> (TH-6.1) the same way, the display object made when the file has none.</summary>
    public static string? SetWordWrap(string path, bool wordWrap) => SetDisplay(path, "wordWrap", wordWrap);

    /// <summary>Writes <c>display.sayNewLine</c> (TH-6.5) the same way.</summary>
    public static string? SetSayNewLine(string path, bool sayNewLine) => SetDisplay(path, "sayNewLine", sayNewLine);

    /// <summary>Writes <c>display.headingSound</c> (TH-6.6) the same way.</summary>
    public static string? SetHeadingSound(string path, bool headingSound) => SetDisplay(path, "headingSound", headingSound);

    /// <summary>Writes <c>display.openingSounds</c> (TH-6.7) the same way.</summary>
    public static string? SetOpeningSounds(string path, bool openingSounds) => SetDisplay(path, "openingSounds", openingSounds);

    /// <summary>Writes <c>display.windowSound</c> (TH-6.8) the same way.</summary>
    public static string? SetWindowSound(string path, bool windowSound) => SetDisplay(path, "windowSound", windowSound);

    private static string? SetDisplay(string path, string key, bool on) => Write(path, root =>
    {
        if (root["display"] is not JsonObject display)
        {
            display = new JsonObject();
            root["display"] = display;
        }

        display[key] = on;
    });

    private static string? Write(string path, Action<JsonObject> change)
    {
        try
        {
            JsonObject root;
            if (File.Exists(path))
            {
                if (JsonText.Parse(File.ReadAllText(path), lenient: true) is not JsonObject existing)
                {
                    return "the theme file is not a JSON object";
                }

                root = existing;
            }
            else
            {
                root = (JsonObject)JsonText.Parse(Template())!;
            }

            change(root);
            // The theme is the user's setting (ToolDoor): never changed through axKit Tools.
            ToolDoor.SettingsRefused();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, theme: the user's theme file.
            SafeFile.WriteAllText(path, ToText(root)); // Data written, theme: the user's theme file.
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return ex.Message;
        }
    }

    /// <summary>A hex colour <c>#RRGGBB</c> to its RGB value (TH-1.3); false for anything else.</summary>
    public static bool ParseColor(string text, out int rgb)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 7 && trimmed[0] == '#' && int.TryParse(trimmed.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))
        {
            return true;
        }

        rgb = 0;
        return false;
    }

    private static string ToText(JsonObject root) => root.ToJsonString(Indented).ReplaceLineEndings("\r\n") + "\r\n";

    private static string? TextOf(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
}

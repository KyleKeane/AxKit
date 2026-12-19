using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxTemplate.Core;

/// <summary>
/// Everything axTemplate remembers between runs (SPEC.md TP-7.2), in <c>%APPDATA%\AxKit\axTemplate.json</c> through
/// the bundle's <see cref="SettingsFile"/>, one file for both of its windows: the font, the update check and the
/// browser's place from <see cref="WindowSettings"/>; the launcher's hotkey, Start with Windows and Say the first
/// match while typing from <see cref="HotkeySettings"/>; the launcher's three other keys (TP-1.3); and the names of
/// the templates used last.
/// </summary>
public sealed class TemplateSettings : HotkeySettings
{
    /// <summary>Ctrl+Shift+Semicolon (TP-D1, bundle AX-8.11; the maintainer's swap with axClip of 2026-11-23: templates are used more, so they have the key under the little finger).</summary>
    protected override Hotkey DefaultHotkey => new(Hotkey.Control | Hotkey.Shift, 0xBA);

    /// <summary>Ctrl+Shift+Apostrophe, the default of a development build of 2026-11-23 (no release had it), since 2026-12-19 the key of Search with the selected text: a file that holds it as the launcher's own is taken over.</summary>
    protected override IReadOnlyList<Hotkey> RetiredDefaults => [new(Hotkey.Control | Hotkey.Shift, 0xDE)];

    /// <summary>Ctrl+Shift+Apostrophe, the quote key right of Semicolon (TP-1.3, TP-D11): Search with the selected text or word.</summary>
    public static Hotkey DefaultSearchWithTextHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDE);

    /// <summary>Ctrl+Shift+Left bracket, the key above Semicolon and Apostrophe (TP-1.3, TP-D11): Replace at once.</summary>
    public static Hotkey DefaultReplaceHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDB);

    /// <summary>Ctrl+Shift+Right bracket, right of Left bracket (TP-1.3, TP-D11): New template from the selected text or word.</summary>
    public static Hotkey DefaultNewTemplateHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDD);

    /// <summary>Search with the selected text or word's key as text, the file's <c>searchWithTextHotkey</c>; empty for no key.</summary>
    [JsonPropertyName("searchWithTextHotkey")]
    public string SearchWithTextHotkeyText { get; set; } = DefaultSearchWithTextHotkey.ToString();

    /// <summary>Replace at once's key as text, the file's <c>replaceAtOnceHotkey</c>; empty for no key.</summary>
    [JsonPropertyName("replaceAtOnceHotkey")]
    public string ReplaceHotkeyText { get; set; } = DefaultReplaceHotkey.ToString();

    /// <summary>New template from the selected text or word's key as text, the file's <c>newTemplateHotkey</c>; empty for no key.</summary>
    [JsonPropertyName("newTemplateHotkey")]
    public string NewTemplateHotkeyText { get; set; } = DefaultNewTemplateHotkey.ToString();

    /// <summary>Search with the selected text or word's key; null while the user gave it to nothing.</summary>
    [JsonIgnore]
    public Hotkey? SearchWithTextKey => KeyOf(SearchWithTextHotkeyText, DefaultSearchWithTextHotkey);

    /// <summary>Replace at once's key; null while the user gave it to nothing.</summary>
    [JsonIgnore]
    public Hotkey? ReplaceKey => KeyOf(ReplaceHotkeyText, DefaultReplaceHotkey);

    /// <summary>New template from the selected text or word's key; null while the user gave it to nothing.</summary>
    [JsonIgnore]
    public Hotkey? NewTemplateKey => KeyOf(NewTemplateHotkeyText, DefaultNewTemplateHotkey);

    /// <summary>
    /// A key beside the launcher's own as its text reads (TP-7.2): none for an empty text, a key the user gave to
    /// nothing, which stays so; the key the text names when it can be a hotkey; otherwise <paramref name="fallback"/>,
    /// its default, as the launcher's own hotkey falls back to its own.
    /// </summary>
    public static Hotkey? KeyOf(string? text, Hotkey fallback) =>
        string.IsNullOrWhiteSpace(text) ? null
        : Hotkey.Parse(text) is { } key && key.Refusal() is null ? key
        : fallback;

    /// <summary>The names of the templates used last from the launcher, newest first (TP-3.2): they lead the list of an empty field.</summary>
    public List<string> RecentTemplates { get; set; } = [];

    /// <summary>
    /// The choices of Options, Wait before the clipboard comes back (TP-4.3, TP-D6; the maintainer's answer of
    /// 2026-11-24, "a setting for it"), in milliseconds: how long after the paste key the clipboard's text of before is
    /// given back where the caret's mark cannot be found. A program that pastes late wants a longer one.
    /// </summary>
    public static readonly IReadOnlyList<int> GiveBackChoices = [300, 600, 1000, 2000, 4000];

    /// <summary>The default of <see cref="GiveBackMs"/>.</summary>
    public const int DefaultGiveBackMs = 600;

    /// <summary>How long after the paste the clipboard comes back, one of <see cref="GiveBackChoices"/>.</summary>
    public int GiveBackMs { get; set; } = DefaultGiveBackMs;

    /// <summary>A choice said as the menu and the announcement say it: "0.6 seconds".</summary>
    public static string SaidWait(int milliseconds) =>
        milliseconds % 1000 == 0 ? $"{milliseconds / 1000} second{(milliseconds == 1000 ? "" : "s")}" : (milliseconds / 1000.0).ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture) + " seconds";

    public static string DefaultPath => AppPaths.SettingsFile("axTemplate");

    public static TemplateSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<TemplateSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<TemplateSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axTemplate's settings file.

    private void Sanitize()
    {
        SanitizeHotkey();
        SearchWithTextHotkeyText = SearchWithTextKey?.ToString() ?? string.Empty;
        ReplaceHotkeyText = ReplaceKey?.ToString() ?? string.Empty;
        NewTemplateHotkeyText = NewTemplateKey?.ToString() ?? string.Empty;
        RecentTemplates = [.. (RecentTemplates ?? []).Where(name => !string.IsNullOrWhiteSpace(name)).Take(20)];
        if (!GiveBackChoices.Contains(GiveBackMs))
        {
            GiveBackMs = DefaultGiveBackMs;
        }
    }
}

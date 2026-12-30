using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxTemplate.Core;

/// <summary>
/// Everything axTemplate remembers between runs (SPEC.md TP-7.2), in <c>%APPDATA%\AxKit\axTemplate.json</c> through
/// the bundle's <see cref="SettingsFile"/>, one file for both of its windows: the font, the update check and the
/// browser's place from <see cref="WindowSettings"/>; the launcher's hotkey, Start with Windows and Say the first
/// match while typing from <see cref="HotkeySettings"/>; the launcher's two other keys (TP-1.3); and the names of
/// the templates used last.
/// </summary>
public sealed class TemplateSettings : HotkeySettings
{
    /// <summary>
    /// Ctrl+Shift+Right bracket (TP-1.3, TP-D11, bundle AX-8.11; the maintainer's keys of 2026-12-20: "] as template
    /// search from selection"): the search, the one key that shows the launcher, with the selection taken with it.
    /// </summary>
    protected override Hotkey DefaultHotkey => DefaultSearchHotkey;

    /// <summary>The launcher's own default, Ctrl+Shift+Right bracket, for the texts that name it.</summary>
    public static Hotkey DefaultSearchHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDD);

    /// <summary>
    /// The launcher's former defaults, taken over to <see cref="DefaultHotkey"/> where a file holds one as the
    /// launcher's own: Ctrl+Shift+Apostrophe, a development build's of 2026-11-23 (no release had it) and axHelp's
    /// screenshot since 2026-12-20; Ctrl+Shift+Semicolon, the launcher's own from 2026-11-23 to 2026-12-20 and axHelp's
    /// conversation since. Either kept would take axHelp's key from it.
    /// </summary>
    protected override IReadOnlyList<Hotkey> RetiredDefaults => [new(Hotkey.Control | Hotkey.Shift, 0xDE), new(Hotkey.Control | Hotkey.Shift, 0xBA)];

    /// <summary>Ctrl+Shift+Left bracket, left of Right bracket (TP-1.3, TP-D11): Replace at once.</summary>
    public static Hotkey DefaultReplaceHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDB);

    /// <summary>Ctrl+Shift+Backslash, right of Right bracket on a US keyboard (VK_OEM_5; TP-1.3, TP-D11, the maintainer's keys of 2026-12-20): New template from the selected text or word.</summary>
    public static Hotkey DefaultNewTemplateHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDC);

    /// <summary>
    /// Ctrl+Shift+Right bracket, New template from the text's default until 2026-12-20, now the launcher's own: a file
    /// that holds it for New template is taken over to <see cref="DefaultNewTemplateHotkey"/>, so that the two never
    /// ask for one key.
    /// </summary>
    public static Hotkey RetiredNewTemplateHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDD);

    /// <summary>
    /// The member of Search with the selected text or word, a key of its own until 2026-12-20 (TP-D11: the one search key
    /// takes the selection now): read as a member this version does not know and dropped, never written back.
    /// </summary>
    public const string RetiredSearchWithTextMember = "searchWithTextHotkey";

    /// <summary>Replace at once's key as text, the file's <c>replaceAtOnceHotkey</c>; empty for no key.</summary>
    [JsonPropertyName("replaceAtOnceHotkey")]
    public string ReplaceHotkeyText { get; set; } = DefaultReplaceHotkey.ToString();

    /// <summary>New template from the selected text or word's key as text, the file's <c>newTemplateHotkey</c>; empty for no key.</summary>
    [JsonPropertyName("newTemplateHotkey")]
    public string NewTemplateHotkeyText { get; set; } = DefaultNewTemplateHotkey.ToString();

    /// <summary>Replace at once's key; null while the user gave it to nothing.</summary>
    [JsonIgnore]
    public Hotkey? ReplaceKey => KeyOf(ReplaceHotkeyText, DefaultReplaceHotkey);

    /// <summary>New template from the selected text or word's key; null while the user gave it to nothing.</summary>
    [JsonIgnore]
    public Hotkey? NewTemplateKey => KeyOf(NewTemplateHotkeyText, DefaultNewTemplateHotkey);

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

    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxTemplate).Name);

    public static TemplateSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<TemplateSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<TemplateSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axTemplate's settings file.

    /// <summary>
    /// After loading (TP-7.2): the launcher's own hotkey with its former defaults taken over (<see cref="RetiredDefaults"/>),
    /// New template's former default taken over the same way, Search with the text's member dropped, and each key's text
    /// as the key it reads as. A key of the user's own choosing stays; an empty text stays off.
    /// </summary>
    private void Sanitize()
    {
        SanitizeHotkey();
        Retire(RetiredSearchWithTextMember);
        NewTemplateHotkeyText = TakenOver(NewTemplateHotkeyText, RetiredNewTemplateHotkey, DefaultNewTemplateHotkey) ?? string.Empty;
        ReplaceHotkeyText = ReplaceKey?.ToString() ?? string.Empty;
        NewTemplateHotkeyText = NewTemplateKey?.ToString() ?? string.Empty;
        RecentTemplates = [.. (RecentTemplates ?? []).Where(name => !string.IsNullOrWhiteSpace(name)).Take(20)];
        if (!GiveBackChoices.Contains(GiveBackMs))
        {
            GiveBackMs = DefaultGiveBackMs;
        }
    }
}

using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxHelp.Core;

/// <summary>
/// Everything axHelp remembers between runs (SPEC.md HE-5), in <c>%APPDATA%\AxKit\axHelp.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the conversation's hotkey and Start with Windows from
/// <see cref="HotkeySettings"/>, the screenshot's hotkey, and the font and the update check from
/// <see cref="WindowSettings"/>. The conversation itself is axChatCloud's and Claude Code's, in Claude's working folder
/// (<c>AxKit.Core.Ai.AiSettings.WorkingFolder</c>); nothing of it is kept here. A file written before 5.7.0 carried
/// the last questions as <c>exchanges</c>; they are not read.
/// </summary>
public sealed class HelpSettings : HotkeySettings
{
    /// <summary>How many screenshots the working folder keeps (HE-3.2); the oldest beyond them is deleted as a new one is taken.</summary>
    public const int ScreenshotsKept = AxKit.Core.KeptFiles.PicturesKept;

    /// <summary>Ctrl+Shift+Semicolon (HE-4.1, bundle AX-8.11; the maintainer's move of 2026-12-20, "easier erhonomics for the most frequently used operation"): the conversation.</summary>
    protected override Hotkey DefaultHotkey => new(Hotkey.Control | Hotkey.Shift, 0xBA);

    /// <summary>
    /// The conversation's former defaults (HE-D5), taken over to the new one where a file holds one: Windows+Alt+H, and
    /// Ctrl+Shift+Slash, the question mark's key, until 2026-12-20, axOpen's run an automation since.
    /// </summary>
    protected override IReadOnlyList<Hotkey> RetiredDefaults => [new(Hotkey.Windows | Hotkey.Alt, 'H'), new(Hotkey.Control | Hotkey.Shift, 0xBF)];

    /// <summary>Ctrl+Shift+Apostrophe, right of Semicolon (HE-4.1, bundle AX-8.11; the maintainer's move of 2026-12-20): the screenshot into the conversation.</summary>
    public static Hotkey DefaultScreenshotHotkey => new(Hotkey.Control | Hotkey.Shift, 0xDE);

    /// <summary>
    /// The screenshot's former defaults (HE-D5), taken over as the conversation's are: Windows+Alt+S, Ctrl+Shift+Comma
    /// (axClipboard's since 2026-11-24), and Ctrl+Shift+Period until 2026-12-20, axOpen's add a task since.
    /// </summary>
    public static IReadOnlyList<Hotkey> RetiredScreenshotHotkeys => [new(Hotkey.Windows | Hotkey.Alt, 'S'), new(Hotkey.Control | Hotkey.Shift, 0xBC), new(Hotkey.Control | Hotkey.Shift, 0xBE)];

    /// <summary>The screenshot's hotkey as text, the file's <c>screenshotHotkey</c>; <see cref="ScreenshotKey"/> reads it.</summary>
    [JsonPropertyName("screenshotHotkey")]
    public string ScreenshotHotkeyText { get; set; } = DefaultScreenshotHotkey.ToString();

    /// <summary>The screenshot's hotkey, or its default when the text is not a usable one.</summary>
    [JsonIgnore]
    public Hotkey ScreenshotKey => Hotkey.Parse(ScreenshotHotkeyText) is { } key && key.Refusal() is null ? key : DefaultScreenshotHotkey;

    /// <summary>The fast model a conversation starts with (HE-2.3): Claude Code's alias for its quickest.</summary>
    public const string FastModel = "haiku";

    /// <summary>The models Options, Conversation model offers (HE-2.3), Claude Code's aliases, the fast one first.</summary>
    public static readonly IReadOnlyList<(string Model, string Label)> Models =
    [
        ("haiku", "&Fast (Haiku)"),
        ("sonnet", "&Balanced (Sonnet)"),
        ("opus", "&Strongest (Opus)"),
    ];

    /// <summary>
    /// The conversation's model (HE-2.3), given to Claude Code as <c>--model</c> at its start, so that it is axHelp's
    /// own whatever Claude Code's saved default is; a change counts from the conversation's next start.
    /// </summary>
    public string Model { get; set; } = FastModel;

    /// <summary>The longest model name kept: Claude Code's own names are well under it.</summary>
    public const int MaxModelLength = 100;

    /// <summary>
    /// Whether a text is a model's name (HE-2.3): it starts with a letter or a digit of
    /// ASCII and holds nothing but those, dots, hyphens, underscores and square brackets ("haiku",
    /// "claude-sonnet-4-5", "opus[1m]"), as <c>^[A-Za-z0-9][A-Za-z0-9._\[\]-]*$</c> says. The name goes onto Claude
    /// Code's command line after <c>--model</c>: one that starts with a hyphen would be read as an option, and a
    /// space or a quote has no place there.
    /// </summary>
    public static bool IsModelName(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > MaxModelLength || !char.IsAsciiLetterOrDigit(text[0]))
        {
            return false;
        }

        foreach (var c in text)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '[' or ']' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The model's name as it is kept and given to Claude Code: the text trimmed when it is a model's name (<see cref="IsModelName"/>), otherwise <see cref="FastModel"/>.</summary>
    public static string ModelOrDefault(string? text) => IsModelName(text?.Trim()) ? text!.Trim() : FastModel;

    /// <summary>
    /// Options, Keep the conversation ready in the background (HE-2.7), off at first (HE-D9, the user's decision of
    /// 2026-11-15: by default Claude Code never starts, and so never contacts Anthropic, before the user acts). On,
    /// axHelp started hidden, as at sign-in, starts the conversation's window hidden too, so that Claude Code is
    /// loaded at the first press of the hotkey. The file's <c>keepConversationReady</c>.
    /// </summary>
    [JsonPropertyName("keepConversationReady")]
    public bool KeepConversationReady { get; set; }

    /// <summary>
    /// Whether axHelp starts the conversation hidden as it starts (HE-2.7): only when axHelp itself started hidden,
    /// the setting is on, the user has already agreed to axChatCloud's reminder for Claude Code (Claude Code is never
    /// started before that agreement) and Claude Code is installed. All four, or nothing is started until the hotkey.
    /// </summary>
    public static bool StartsConversationHidden(bool startedHidden, bool keepReady, bool agreed, bool claudeInstalled) =>
        startedHidden && keepReady && agreed && claudeInstalled;

    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxHelp).Name);

    public static HelpSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<HelpSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<HelpSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axHelp's settings file.

    private void Sanitize()
    {
        SanitizeHotkey();
        foreach (var retired in RetiredScreenshotHotkeys)
        {
            ScreenshotHotkeyText = TakenOver(ScreenshotHotkeyText, retired, DefaultScreenshotHotkey) ?? string.Empty;
        }

        ScreenshotHotkeyText = ScreenshotKey.ToString();
        var model = ModelOrDefault(Model);
        if (!string.IsNullOrWhiteSpace(Model) && model != Model.Trim())
        {
            // The text itself is not written: it is what was refused.
            Log.Info($"The conversation's model in the settings file is not a model's name ({Model.Length} characters); the default is used");
        }

        Model = model;
    }

    /// <summary>
    /// The arguments of <c>AxKit.exe chatcloud</c> for the conversation (HE-2.1): the working folder, the title "axHelp",
    /// the model on every start of Claude Code, and the message for its field when there is one; Claude Code continues the folder's last conversation, or starts one, as axChatCloud does by default (FR-9.1).
    /// Always with <c>--hide-on-close</c> (HE-1.3: closing the conversation hides it, axChatCloud FR-9.6). No source: the
    /// conversation is fed as every axChatCloud window is, by Claude Code's stream (docs/axChatCloud/stream-mode.md SM-9.5).
    /// No option for axKit Tools (HE-2.8): every axChatCloud
    /// window gives Claude Code axKit Tools at each of its starts while the user has them on; axHelp itself reads
    /// no setting for it. <paramref name="hidden"/> adds <c>--hidden</c>, the start in the background (HE-2.7).
    /// </summary>
    public static IReadOnlyList<string> ConversationArguments(string folder, string model, string? message, bool hidden = false)
    {
        // HE-2.3: the model is checked here too, so that nothing but a model's name is ever on the command line.
        var arguments = new List<string> { folder, "--title", "axHelp", "--model", ModelOrDefault(model), "--hide-on-close" };
        if (hidden)
        {
            arguments.Add("--hidden");
        }

        if (message is not null)
        {
            arguments.Add("--message");
            arguments.Add(message);
        }

        return arguments;
    }
}

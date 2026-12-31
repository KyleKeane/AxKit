using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The keys that mean the same in every window of axKit (docs/axKit/SPEC.md AX-8.2). Every window reads them from
/// here, so a change is one line; a window's own keys live in its own table (<c>AxDownKeys</c>, <c>AxChatCloudKeys</c>),
/// and the collision test in <c>tests/AxKit.Tests</c> fails when a window key equals one of these. Tab and Shift+Tab,
/// Alt+F4, Alt and F10 are Windows' own and need no constant.
/// </summary>
public static class BundleKeys
{
    /// <summary>
    /// The command palette, palette and help in one (AX-10; the maintainer's decision of 2026-11-26): with nothing
    /// typed, the rules of the keys and the window's keys as the F1 text gives them, then every command; typed text
    /// finds a command by name.
    /// </summary>
    public const Keys CommandPalette = Keys.F1;

    /// <summary>The same palette on a second key (on trial from 2026-11-26; the maintainer's answer of 2026-12-14: both stay).</summary>
    public const Keys CommandPaletteAlso = Keys.Control | Keys.Oemcomma;

    /// <summary>A report to axKit's maintainer, a bug, an idea or feedback (docs/axKit/reports.md RP-2.1).</summary>
    public const Keys Report = Keys.F4;

    /// <summary>A question to Claude about this window, with what the window knows about itself (docs/axKit/ai-help.md AH-6); Windows' own key for help about the thing in front.</summary>
    public const Keys AskClaude = Keys.Shift | Keys.F1;

    /// <summary>
    /// A further key of the same command (AX-8.15): Ctrl+Slash, chosen as the in-window partner of the system-wide
    /// Ctrl+Shift+Slash, axHelp's conversation until 2026-12-20, when that moved to Ctrl+Shift+Semicolon (AX-8.11).
    /// </summary>
    public const Keys AskClaudeAlso = Keys.Control | Keys.OemQuestion;

    /// <summary>
    /// The context menu where the focus is (AX-8.15): whatever Shift+F10 and the Applications key do there,
    /// which stay. The window base runs the window's command on Shift+F10 for it (a list's Context menu), and makes
    /// Windows' own request for a context menu where no command takes that (<c>AxKitForm.ProcessCmdKey</c>).
    /// </summary>
    public const Keys ContextMenu = Keys.Control | Keys.OemPeriod;

    /// <summary>
    /// Say the status (AX-7.10, the user's key of 2026-11-15): the window's status bar as one announcement of axKit's
    /// own, so that the status never depends on NVDA's key for it, NVDA+End (NVDA+Shift+End in NVDA's laptop layout,
    /// where NVDA+End said "blank" over a full bar: the review cursor's end of line on an empty field).
    /// F9 (AX-8.18 rule 5, the maintainer's order: F7 read in full, F8 with details, F9 the status).
    /// </summary>
    public const Keys SayStatus = Keys.F9;

    /// <summary>
    /// Read in full what you are on (AX-8.18 rule 5, AX-7.11; the maintainer's decision of 2026-11-26): in a notice or
    /// a form its text, a form's explanation among them; in a window the window's own reading, which it registers as a
    /// command on this key (an item's every field, axCalc's last answer, axChatCloud's question, axTerminal's state); the
    /// edge sound where there is none.
    /// </summary>
    public const Keys ReadInFull = Keys.F7;

    /// <summary>
    /// The main action of where you are (AX-8.10 rule 3): a form sent from any of its fields, a long text kept from inside its box, a
    /// notice's main button, and in a window its one main action (axMCP's call, axFile's play the
    /// folder, a console window's send), which the window registers as a command on this key; the edge sound where
    /// there is none.
    /// </summary>
    public const Keys MainAction = Keys.Control | Keys.Return;

    /// <summary>
    /// The mode key, "the magic key" (AX-8.13, the user's decision of 2026-11-15): in an editable text of several lines,
    /// edit mode or navigation mode, said each time; in a text that cannot be edited, one line that says so; elsewhere
    /// the edge sound. The user may find it confusing in use: a change of key is this one line. It toggles what the
    /// place can toggle: in a list, which has no mode, a window may give it a toggle of the row's own
    /// (<see cref="OwnInLists"/>; axFile's favorite).
    /// </summary>
    public const Keys ToggleMode = Keys.Control | Keys.Space;

    /// <summary>
    /// The bundle keys a window may give a meaning of its own in a list of its own (AX-8.4a; the maintainer's reading of
    /// 2026-12-19, "ctrl+space should be the add and remove from favorites key since space selects and ctrl+space would
    /// favorite"): the mode key alone. A list has no mode, so the key toggles what the place can toggle, the row's
    /// own switch beside Space's selection; a text and a form keep their modes. A window's table may hold a key of this
    /// list (<c>KeyTests</c>), its command acting only where a list of the window has the focus, and the window base
    /// gives the key to that command there and nowhere else (<see cref="AxKitForm"/>'s mode key).
    /// </summary>
    public static readonly IReadOnlyList<Keys> OwnInLists = [ToggleMode];

    public const Keys NextControl = Keys.Control | Keys.Tab;
    public const Keys PreviousControl = Keys.Control | Keys.Shift | Keys.Tab;
    public const Keys NextControlAlso = Keys.F6;

    public const Keys Find = Keys.Control | Keys.F;
    public const Keys FindNext = Keys.F3;
    public const Keys FindPrevious = Keys.Shift | Keys.F3;

    /// <summary>What the window holds: axChatCloud's conversation as a text file, axDown's file.</summary>
    public const Keys Save = Keys.Control | Keys.S;

    public const Keys LargerText = Keys.Control | Keys.Oemplus;
    public const Keys LargerTextNumpad = Keys.Control | Keys.Add;
    public const Keys SmallerText = Keys.Control | Keys.OemMinus;
    public const Keys SmallerTextNumpad = Keys.Control | Keys.Subtract;

    /// <summary>One screen in an edit control, and to its ends, through <see cref="EditKeys.Page"/>.</summary>
    public const Keys PageUp = Keys.PageUp;
    public const Keys PageDown = Keys.PageDown;

    /// <summary>
    /// The text field's units (AX-8.19, the maintainer's rule of 2026-11-30: Ctrl with an arrow moves by the unit,
    /// Ctrl+Shift by its parent, Ctrl with Page to the parent's edge), through <see cref="EditKeys.Move"/>: the start of
    /// the previous or next logical line; in a form, the previous or next field (AX-8.10).
    /// </summary>
    public const Keys LineUp = Keys.Control | Keys.Up;
    public const Keys LineDown = Keys.Control | Keys.Down;

    /// <summary>The start of the previous or next paragraph (AX-8.19).</summary>
    public const Keys ParagraphUp = Keys.Control | Keys.Shift | Keys.Up;
    public const Keys ParagraphDown = Keys.Control | Keys.Shift | Keys.Down;

    /// <summary>The start or the end of the paragraph the caret is in (AX-8.19).</summary>
    public const Keys ParagraphStart = Keys.Control | Keys.PageUp;
    public const Keys ParagraphEnd = Keys.Control | Keys.PageDown;

    /// <summary>A new line after the paragraph, and at the end of the field, the caret on it (AX-8.19), through <see cref="EditKeys.NewLine"/>.</summary>
    public const Keys NewLineAfterParagraph = Keys.Alt | Keys.Return;
    public const Keys NewLineAtEnd = Keys.Alt | Keys.Shift | Keys.Return;

    /// <summary>Every key above with its name and the app keys as they hold (<see cref="AppLaunchKeys.Current"/>), for the collision test, the key test and the F1 texts.</summary>
    public static IReadOnlyList<(string Name, Keys Key)> All =>
    [
        .. Fixed,
        // AX-8.18 rule 6: Ctrl with a function key opens a standalone app, Ctrl+Shift with one an access layer.
        .. AppLaunchKeys.Current.Select(key => ($"Open {key.App.Name}", LaunchKey(key))),
    ];

    /// <summary>Every key above with its name, the app keys left out: what an app key of the user's own may not be (AX-8.4).</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> Fixed =
    [
        ("Page up", PageUp),
        ("Page down", PageDown),
        ("Previous line; in a form, the previous field", LineUp),
        ("Next line; in a form, the next field", LineDown),
        ("Previous paragraph", ParagraphUp),
        ("Next paragraph", ParagraphDown),
        ("Start of the paragraph", ParagraphStart),
        ("End of the paragraph", ParagraphEnd),
        ("New line after the paragraph", NewLineAfterParagraph),
        ("New line at the end", NewLineAtEnd),
        ("Command palette, with the keys", CommandPalette),
        ("Command palette, as F1", CommandPaletteAlso),
        ("Report", Report),
        ("Ask Claude about this window", AskClaude),
        ("Ask Claude about this window, as Shift+F1", AskClaudeAlso),
        ("The Context menu, as Shift+F10", ContextMenu),
        ("Say the status", SayStatus),
        ("Read in full", ReadInFull),
        ("The main action", MainAction),
        ("Edit mode or navigation mode", ToggleMode),
        ("Next control", NextControl),
        ("Previous control", PreviousControl),
        ("Next control (F6)", NextControlAlso),
        ("Find", Find),
        ("Find next", FindNext),
        ("Find previous", FindPrevious),
        ("Save", Save),
        ("Larger text", LargerText),
        ("Larger text (numpad)", LargerTextNumpad),
        ("Smaller text", SmallerText),
        ("Smaller text (numpad)", SmallerTextNumpad),
    ];

    /// <summary>An app's key (AX-8.18 rule 6) as a key of WinForms: Ctrl, Shift for an access layer, and its function key.</summary>
    public static Keys LaunchKey(AppLaunchKey key) =>
        Keys.Control | (key.Shift ? Keys.Shift : Keys.None) | (Keys)((int)Keys.F1 + key.Number - 1);

    /// <summary>The app a key opens (AX-8.18 rule 6), by the keys that hold (<see cref="AppLaunchKeys.Current"/>); null for a key that opens none.</summary>
    public static App? AppOfLaunchKey(Keys keyData) =>
        AppLaunchKeys.Current.FirstOrDefault(key => LaunchKey(key) == keyData)?.App;

    /// <summary>
    /// The user's app keys file (<see cref="AppPaths.AppKeysFile"/>) read into <see cref="AppLaunchKeys.Current"/>,
    /// once, as a process starts and before any window exists (<c>src/AxKit/Program</c>); an app key of the user's may
    /// be no key of <see cref="Fixed"/>.
    /// </summary>
    public static void LoadAppKeys() =>
        AppLaunchKeys.Load(AppPaths.AppKeysFile, [.. Fixed.Select(key => (key.Name, Chord(key.Key)))]);

    /// <summary>
    /// The system-wide keys (AX-8.11): the background apps' hotkeys as they are at first, which Windows takes from
    /// every program while those apps run, axKit's windows among them. No table, the
    /// bundle's or a window's, may hold one (<c>KeyTests</c>): the key would never reach the window. The hotkeys
    /// themselves are settings (<c>AxKit.Core/HotkeySettings</c>); the test holds these against their defaults.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> SystemWide =
    [
        ("axOpen's search field", Keys.Control | Keys.Shift | Keys.Space),
        ("axOpen's add a task, axList's form Add a task", Keys.Control | Keys.Shift | Keys.OemPeriod),
        ("axOpen's run an automation, said as soon to come", Keys.Control | Keys.Shift | Keys.OemQuestion),
        ("axHelp's conversation", Keys.Control | Keys.Shift | Keys.OemSemicolon),
        ("axHelp's screenshot", Keys.Control | Keys.Shift | Keys.OemQuotes),
        ("axClipboard's search field", Keys.Control | Keys.Shift | Keys.Oemcomma),
        ("axTemplate's search field, with the selected text", Keys.Control | Keys.Shift | Keys.OemCloseBrackets),
        ("axTemplate's replace at once", Keys.Control | Keys.Shift | Keys.OemOpenBrackets),
        ("axTemplate's new template from the selected text or word", Keys.Control | Keys.Shift | Keys.OemPipe),
    ];

    /// <summary>
    /// "Ctrl+Shift+S", "F3", "Ctrl+Plus", "Ctrl+Shift+Period", "Shift+Escape": a key as a menu shows it next to its item, from the tables.
    /// A key of the number row ends in a full stop ("Ctrl+1."): NVDA speaks the shortcut directly before the position
    /// of the item in the menu, and the synthesizer runs "Ctrl+1  1 of 9" together into "Ctrl+11 of 9" (AX-8.5); the
    /// full stop is a pause between the two.
    /// </summary>
    public static string Text(Keys key)
    {
        var parts = new List<string>();
        if (key.HasFlag(Keys.Control))
        {
            parts.Add("Ctrl");
        }

        if (key.HasFlag(Keys.Shift))
        {
            parts.Add("Shift");
        }

        if (key.HasFlag(Keys.Alt))
        {
            parts.Add("Alt");
        }

        var code = key & Keys.KeyCode;
        parts.Add(code switch
        {
            Keys.Oemplus or Keys.Add => "Plus",
            Keys.OemMinus or Keys.Subtract => "Minus",
            Keys.OemPeriod => "Period",
            Keys.Oemcomma => "Comma",
            Keys.OemQuestion => "Slash",
            Keys.OemSemicolon => "Semicolon",
            Keys.OemQuotes => "Apostrophe",
            Keys.OemOpenBrackets => "Left bracket",
            Keys.OemCloseBrackets => "Right bracket",
            // VK_OEM_5, right of Right bracket on a US keyboard; Keys.OemBackslash is the 102-key keyboard's extra key
            // beside the left Shift, which no table holds.
            Keys.OemPipe => "Backslash",
            Keys.Back => "Backspace",
            // The enumeration gives Page Down its other name, Next, and Page Up as one word (in the command inventory,
            // axOpen's and axClipboard's Page down would otherwise read "Next").
            Keys.PageDown => "Page Down",
            Keys.PageUp => "Page Up",
            >= Keys.D0 and <= Keys.D9 => ((char)('0' + (code - Keys.D0))).ToString(),
            _ => code.ToString(),
        });
        var text = string.Join("+", parts);
        return code is >= Keys.D0 and <= Keys.D9 ? text + "." : text;
    }

    /// <summary>
    /// "ctrl+shift+s", "f3", "ctrl+1", "ctrl+enter", "ctrl+plus": a key as data, in the words a script presses it with
    /// (<see cref="AxKit.Core.KeyChord"/>, docs/axKit/user-workflows.md WF-2.2), for the window's list of its commands
    /// (<see cref="AxKitForm.CommandRows"/>). Empty for <see cref="Keys.None"/> and for a key the vocabulary has no
    /// name for; <see cref="Text"/> is what a person reads, this is what a program compares and presses.
    /// </summary>
    public static string Chord(Keys key) =>
        AxKit.Core.KeyChord.Text((int)(key & Keys.KeyCode), key.HasFlag(Keys.Control), key.HasFlag(Keys.Shift), key.HasFlag(Keys.Alt));
}

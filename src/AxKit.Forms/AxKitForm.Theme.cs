using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The theme file on this window (docs/axKit/theme.md TH-3, TH-4, TH-6): the file read as the window is made (so that a
/// window's constructor can take a display setting from it) and again when it has changed by the time the window is
/// activated, painted by <see cref="ThemePainter"/> over the whole window, over a notice as it opens and over a control
/// area as it fills, and the three items of Options, Theme. Without a theme file every window is painted with the
/// classes' defaults (AX-7.7). The file's display settings (TH-6) are here too, since each is read from it: the editors'
/// word wrap (<see cref="WordWrapPreference"/>, <see cref="SetWordWrapPreference"/>); the four switches of Options, Text
/// (Say new line, Sound on headings, Entry sounds, Sound on opening a window); and the sounds and words that ask them,
/// <see cref="SoundOnOpening"/>, <see cref="SoundOnEntry"/>, <see cref="SoundOnHeading"/> with
/// <see cref="FollowHeadings"/>, and <see cref="SayTypedLineBreak"/>.
/// </summary>
public abstract partial class AxKitForm
{
    private readonly ToolStripMenuItem _themeOnItem = CommandPalette.AsChoice(CommandPalette.Marked(new("Theme &on"), CommandMark.Change));
    private Theme? _theme;
    private DateTime _themeStamp;
    private bool _themeProblemLogged;

    /// <summary>Paints <paramref name="root"/> from the theme; the whole window when it is this form.</summary>
    protected void PaintTheme(Control root) => ThemePainter.Apply(root, _theme);

    /// <summary>TH-6.1: whether the editors wrap long lines, from the theme file's display settings; on without a file.</summary>
    protected bool WordWrapPreference => _theme?.WordWrap ?? true;

    /// <summary>
    /// Writes the display setting into the theme file (the template first when there is none) and reads the file
    /// back, so that this window's stamp is current; every other window takes it when next activated (TH-3.2). The
    /// reason when the file could not be changed, null when it was.
    /// </summary>
    protected string? SetWordWrapPreference(bool on)
    {
        if (Theme.SetWordWrap(AppPaths.ThemeFile, on) is { } problem)
        {
            return problem;
        }

        LoadTheme();
        return null;
    }

    /// <summary>
    /// Options, Text, Say new line (AX-7.8, TH-6.5): one item in every window, the bundle's one setting
    /// in the theme file's display settings, as the editors' word wrap is; checked from the file as the menu opens, so
    /// that a change in another window shows here, in the menu and in the palette alike.
    /// </summary>
    private ToolStripMenuItem CreateSayNewLineItem(ToolStripMenuItem textMenu)
    {
        var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("Say &new line", null, (_, _) => ToggleSayNewLine()) { Checked = _theme?.SayNewLine ?? true }, CommandMark.Change));
        CommandPalette.RefreshedOnOpening(textMenu, () => item.Checked = _theme?.SayNewLine ?? true);
        return item;
    }

    private void ToggleSayNewLine()
    {
        var on = !(_theme?.SayNewLine ?? true);
        if (Theme.SetSayNewLine(AppPaths.ThemeFile, on) is { } problem)
        {
            Failed("Theme file", "The theme file could not be changed: " + problem);
            return;
        }

        LoadTheme();
        Announce(MenuText.CheckSaid("Say new line", on), true);
    }

    /// <summary>
    /// Options, Text, Sound on headings (AX-7.9, TH-6.6): the same kind of item as Say new line, the
    /// theme file's <c>display.headingSound</c>.
    /// </summary>
    private ToolStripMenuItem CreateHeadingSoundItem(ToolStripMenuItem textMenu)
    {
        var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("Sound on &headings", null, (_, _) => ToggleHeadingSound()) { Checked = _theme?.HeadingSound ?? true }, CommandMark.Change));
        CommandPalette.RefreshedOnOpening(textMenu, () => item.Checked = _theme?.HeadingSound ?? true);
        return item;
    }

    private void ToggleHeadingSound()
    {
        var on = !(_theme?.HeadingSound ?? true);
        if (Theme.SetHeadingSound(AppPaths.ThemeFile, on) is { } problem)
        {
            Failed("Theme file", "The theme file could not be changed: " + problem);
            return;
        }

        LoadTheme();
        Announce(MenuText.CheckSaid("Sound on headings", on), true);
    }

    /// <summary>
    /// Options, Text, Entry sounds (AX-7.11, TH-6.7): the same kind of item as Sound on headings, the
    /// theme file's <c>display.openingSounds</c>.
    /// </summary>
    private ToolStripMenuItem CreateOpeningSoundsItem(ToolStripMenuItem textMenu)
    {
        var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("&Entry sounds", null, (_, _) => ToggleOpeningSounds()) { Checked = _theme?.OpeningSounds ?? true }, CommandMark.Change));
        CommandPalette.RefreshedOnOpening(textMenu, () => item.Checked = _theme?.OpeningSounds ?? true);
        return item;
    }

    private void ToggleOpeningSounds()
    {
        var on = !(_theme?.OpeningSounds ?? true);
        if (Theme.SetOpeningSounds(AppPaths.ThemeFile, on) is { } problem)
        {
            Failed("Theme file", "The theme file could not be changed: " + problem);
            return;
        }

        LoadTheme();
        Announce(MenuText.CheckSaid("Entry sounds", on), true);
    }

    /// <summary>
    /// Options, Text, Sound on opening a window (AX-7.11a, TH-6.8): the same kind of item as Entry sounds, beside it,
    /// the theme file's <c>display.windowSound</c>.
    /// </summary>
    private ToolStripMenuItem CreateWindowSoundItem(ToolStripMenuItem textMenu)
    {
        var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("Sound on &opening a window", null, (_, _) => ToggleWindowSound()) { Checked = _theme?.WindowSound ?? true }, CommandMark.Change));
        CommandPalette.RefreshedOnOpening(textMenu, () => item.Checked = _theme?.WindowSound ?? true);
        return item;
    }

    private void ToggleWindowSound()
    {
        var on = !(_theme?.WindowSound ?? true);
        if (Theme.SetWindowSound(AppPaths.ThemeFile, on) is { } problem)
        {
            Failed("Theme file", "The theme file could not be changed: " + problem);
            return;
        }

        LoadTheme();
        Announce(MenuText.CheckSaid("Sound on opening a window", on), true);
    }

    /// <summary>
    /// The type of this window, which the sound of its opening says (AX-7.11a; docs/axKit/components.json): the type
    /// of the shared window it is made on, null for a window on none of them.
    /// </summary>
    private WindowType? OpeningType => this switch
    {
        HotkeyForm => WindowType.Hotkey,
        ConversationForm => WindowType.Conversation,
        TextEditorForm => WindowType.Editor,
        ItemForm => WindowType.Navigator,
        _ => null,
    };

    /// <summary>
    /// The sound of this window opening (AX-7.11a), with its app's own figure (<see cref="AppName"/> and the window's
    /// type choose it), when it comes up from out of sight after its start: a hotkey, a
    /// second start's hand-over (<paramref name="throughMute"/>: a window put away is brought up by one). Not while
    /// Sound on opening a window is off, as the theme file says now: a window kept out of sight may have read it long
    /// ago, so a file changed since is asked again, and nothing else of it is taken here (the activation reads and
    /// paints it, TH-3.2).
    /// </summary>
    internal void SoundOnOpening(bool throughMute = false)
    {
        if (EventDoor.Muted && !throughMute)
        {
            return;
        }

        var path = AppPaths.ThemeFile;
        var on = ThemeStamp(path) == _themeStamp ? _theme?.WindowSound ?? true : Theme.WindowSoundOn(path);
        if (on)
        {
            EventDoor.WindowOpened(AppName, OpeningType, throughMute);
        }
    }

    /// <summary>The entry a component asked for in this turn of the window's thread, played once the turn is over; the last asked wins.</summary>
    private EventKind? _entryPending;

    /// <summary>
    /// The focus arrived in a component from outside it (AX-7.11, framework FW-3.8; the maintainer, 2026-11-22:
    /// "as automatic as possible so it is not another coding paradigm that might be forgotten"). The components
    /// call this themselves, from their own focus entry (<see cref="AxKitList"/>, <see cref="AxKitTextBox"/>,
    /// <see cref="FormControls"/>, <see cref="ControlArea"/>'s list); no window does. The sound of the kind plays
    /// once the window's thread has finished what it is doing, so that:
    /// a focus that passes through one component on its way to another sounds only where it ends;
    /// a control inside a form is silent, the form having sounded once for all of them;
    /// and when the same command played another sound just before (a refusal, nothing found, a notice that opened
    /// by itself, a question a program asks), that sound stands alone and the entry is silent.
    /// Not while Entry sounds is off, as the file was read at the window's last activation.
    /// </summary>
    protected internal void SoundOnEntry(Control component, EventKind kind)
    {
        if (component is not FormControls)
        {
            for (var parent = component.Parent; parent is not null; parent = parent.Parent)
            {
                if (parent is FormControls)
                {
                    return;
                }
            }
        }

        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var first = _entryPending is null;
        _entryPending = kind;
        if (first)
        {
            EventDoor.CountTurns();
            _entryTurn = EventDoor.Turn;
            BeginInvoke(PlayEntry);
        }
    }

    /// <summary>The turn of the window's thread in which the pending entry was asked for.</summary>
    private long _entryTurn;

    private void PlayEntry()
    {
        var kind = _entryPending;
        _entryPending = null;
        if (kind is null || IsDisposed || !(_theme?.OpeningSounds ?? true) || EventDoor.SoundedIn(_entryTurn))
        {
            return;
        }

        // Each raised by its name, so that the door and its test know which it was.
        switch (kind)
        {
            case EventKind.FormEntered:
                EventDoor.Raise(EventKind.FormEntered);
                break;
            case EventKind.ListEntered:
                EventDoor.Raise(EventKind.ListEntered);
                break;
            case EventKind.FieldEntered:
                EventDoor.Raise(EventKind.FieldEntered);
                break;
            case EventKind.TextEntered:
                EventDoor.Raise(EventKind.TextEntered);
                break;
        }
    }

    /// <summary>
    /// The user's own key moved onto a heading (AX-7.9): the heading sound, unless Sound on headings is off. Called
    /// on the key, before the control's own move, so that the sound starts before NVDA reads the heading. As the file
    /// was read at the window's last activation, like Say new line.
    /// </summary>
    protected internal void SoundOnHeading()
    {
        if (_theme?.HeadingSound ?? true)
        {
            EventDoor.Raise(EventKind.LandedOnHeading);
        }
    }

    /// <summary>
    /// The heading sound in a text (AX-7.9): when the user's key takes the caret onto a Markdown heading's line, once
    /// per heading, so that a heading wrapped over two rows sounds as the caret reaches it and not again on its second
    /// row. The editors with Markdown headings and every notice's text call it once for their control.
    /// </summary>
    protected internal void FollowHeadings(AxKitTextBox text)
    {
        var last = -1;
        text.UserMovedLine += (_, _) =>
        {
            var here = MarkdownOutline.HeadingLineAt(text.Text, text.SelectionStart);
            if (here >= 0 && here != last)
            {
                SoundOnHeading();
            }

            last = here;
        };
    }

    /// <summary>
    /// A field of this window took a line break from a key (<see cref="AxKitTextBox"/>, AX-7.8): "new line" through
    /// the window's one announcement, unless Say new line is off. It does not interrupt, so that NVDA's own echo of
    /// the word just typed is still heard first.
    /// </summary>
    internal void SayTypedLineBreak()
    {
        // The file as read at the window's last activation (TH-3.2): the setting changes only from a menu of a window
        // in front, so no file is touched on the key itself.
        if (_theme?.SayNewLine ?? true)
        {
            Announce(TypedLineBreak.Said, false);
        }
    }

    /// <summary>
    /// After the theme has been read again and painted (an activation with the file changed, Reload theme, Theme on):
    /// a window that takes a display setting from it applies it here (the editors' word wrap, TH-6.2). Nothing by default.
    /// </summary>
    protected virtual void OnThemeChanged()
    {
    }

    /// <summary>Options, Theme ▸: Edit theme file, Reload theme, Theme on (TH-4).</summary>
    private ToolStripMenuItem CreateThemeMenu()
    {
        var menu = new ToolStripMenuItem("T&heme");
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Edit theme file...", null, (_, _) => EditThemeFile()), CommandMark.Open));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Reload theme", null, (_, _) => ReloadTheme()), CommandMark.Change));
        _themeOnItem.Click += (_, _) => ToggleTheme();
        menu.DropDownItems.Add(_themeOnItem);
        return menu;
    }

    private void LoadTheme()
    {
        var path = AppPaths.ThemeFile;
        _themeStamp = ThemeStamp(path);
        _theme = Theme.Load(path, out var problem);
        if (problem is not null && !_themeProblemLogged)
        {
            Log.Error("The theme file was not read: " + problem);
            _themeProblemLogged = true;
        }

        _themeOnItem.Checked = _theme is { Enabled: true };
    }

    /// <summary>TH-3.2: on activation, a file changed since it was read is read and painted again, silently.</summary>
    private void PaintThemeIfChanged()
    {
        if (ThemeStamp(AppPaths.ThemeFile) != _themeStamp)
        {
            LoadTheme();
            PaintTheme(this);
            OnThemeChanged();
        }
    }

    private static DateTime ThemeStamp(string path) => File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;

    /// <summary>Options, Theme, Reload theme (TH-3.4): the one time the theme speaks.</summary>
    private void ReloadTheme()
    {
        LoadTheme();
        PaintTheme(this);
        OnThemeChanged();
        var path = AppPaths.ThemeFile;
        Announce(_theme switch
        {
            null when !File.Exists(path) => "No theme file: Options, Theme, Edit theme file makes one",
            null => "No theme: the file is not a theme file; the log says why",
            { NotUnderstood.Count: 0 } => "Theme reloaded",
            { NotUnderstood: var keys } => $"Theme reloaded: {keys.Count} {(keys.Count == 1 ? "value" : "values")} not understood, {string.Join(", ", keys)}",
        }, true);
    }

    /// <summary>Options, Theme, Edit theme file (TH-4): the template written when there is no file, then axJSON on it.</summary>
    private void EditThemeFile()
    {
        var path = AppPaths.ThemeFile;
        try
        {
            ToolDoor.SettingsRefused();
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, theme: the user's theme file, made to edit.
                File.WriteAllText(path, Theme.Template()); // Data written, theme: the user's theme file, made to edit.
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Failed("Theme file", "The theme file could not be written: " + ex.Message);
            return;
        }

        WindowMenu.Start(Dispatch.AxJSON, path);
    }

    /// <summary>Options, Theme, Theme on (TH-1.5): the file's switch, written; the template first when there is none.</summary>
    private void ToggleTheme()
    {
        var on = _theme is not { Enabled: true };
        if (Theme.SetEnabled(AppPaths.ThemeFile, on) is { } problem)
        {
            Failed("Theme file", "The theme file could not be changed: " + problem);
            return;
        }

        LoadTheme();
        PaintTheme(this);
        OnThemeChanged();
        Announce(MenuText.CheckSaid("Theme on", on), true);
    }
}

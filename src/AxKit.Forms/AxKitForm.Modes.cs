using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

public abstract partial class AxKitForm
{
    // ---- edit mode and navigation mode (docs/axKit/SPEC.md AX-8.13, the user's decision of 2026-11-15) ----
    //
    // The mode key (BundleKeys.ToggleMode, Ctrl+Space) means one thing in every window, so the window base handles it,
    // for the control the key message is addressed to: an editable text of several lines (AxKitTextBox.HasModes)
    // toggles between edit mode and navigation mode and says which; a text that cannot be edited says TextModes.ReadOnly;
    // a list whose window gave the key a toggle of the row's own there (BundleKeys.OwnInLists, AX-8.4a: axFile's
    // bookmark), and a notice's field whose list of matches takes it for its row (OverlayPanel.FieldTakes: axFile's
    // bookmarks), and a field of one line the window gave the key a command for (axFile's address field), leave it to
    // that command; anything else plays the edge sound. In navigation mode the text hands its keys here before anything else sees
    // them (TakeNavigationKey): the jump letters move, the paragraph keys move (ahead of axTerminal's history on the same
    // keys), and a key that would change the text is refused with the edge sound (TextModes.InNavigation).

    /// <summary>The mode key, from <see cref="ProcessCmdKey"/>; true when the key was taken.</summary>
    private bool TextModeKey(Control? target, Keys keyData)
    {
        if (target is ToolStrip)
        {
            // Menu mode: the keys are the menu's (AX-6.6).
            return false;
        }

        if (keyData == BundleKeys.ToggleMode)
        {
            switch (target)
            {
                case AxKitTextBox field when NoticeOpen && Overlay.FieldTakes(field, keyData):
                    // AX-8.4a: a notice's field with a list of matches under it took the key for that list's row
                    // (axFile's bookmarks), as the list itself would.
                    break;
                case AxKitTextBox { HasModes: true } box:
                    Announce(box.ToggleMode(), true);
                    break;
                case TextBoxBase { ReadOnly: true }:
                    Announce(TextModes.ReadOnly, true);
                    break;
                case AxKitList when ListOwnsKey(keyData) is not null:
                    // AX-8.4a: a list has no mode; the window gave the key a toggle of the row's own there (axFile's
                    // bookmark), which its command list runs after this.
                    return false;
                case AxKitTextBox when !NoticeOpen && ListOwnsKey(keyData) is not null:
                    // AX-8.4a: a field of one line has no mode either; the window gave the key a command for that
                    // field (axFile's address field: the bookmark of the place it names), which its command list runs.
                    return false;
                default:
                    EventDoor.Raise(EventKind.NoCommand, EventSound.Edge);
                    break;
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// The window's command that takes a bundle key of <see cref="BundleKeys.OwnInLists"/> where the focus is now
    /// (AX-8.4a): one on the key whose <see cref="Command.When"/> is given and holds. Asked only while a list or a
    /// field of one line outside a notice has the focus, so that the key gives way there alone; a command on the key
    /// that acts anywhere never takes it from a text or a form. Null for none, and for every other key.
    /// </summary>
    private Command? ListOwnsKey(Keys keyData) =>
        BundleKeys.OwnInLists.Contains(keyData)
            ? _commands.FirstOrDefault(command => command.Key == keyData && command.When is not null && command.When())
            : null;

    /// <summary>
    /// A key down in <paramref name="text"/> in navigation mode, from the text's own <c>ProcessCmdKey</c>, the first to
    /// see the key, ahead of the text box's own shortcuts (Ctrl+Backspace) and the window's commands; true when taken.
    /// <paramref name="repeat"/>: the key is held down and this is its repeat (<see cref="AnswerKeys.IsRepeat"/>).
    /// </summary>
    internal bool TakeNavigationKey(AxKitTextBox text, Keys keyData, bool repeat)
    {
        if (keyData == BundleKeys.ToggleMode)
        {
            return false;
        }

        var modifiers = keyData & Keys.Modifiers;
        // One sound for each plain key (AX-8.13), before anything moves or is said: the tick when the letter's
        // command has somewhere to go, the buzz alone when there is nothing of its kind (the words "No next heading"
        // follow), and further down the bonk for a key with no command at all.
        if (modifiers is Keys.None or Keys.Shift && TextJump.Handle(text, text.NavigationJumps, keyData, Announce, NavigationSound))
        {
            return true;
        }

        // The line and paragraph keys move here ahead of a window's own command on the same key (axTerminal's history),
        // but for those the window gives this text in their place (axDown's headings), which its commands take.
        if (!text.WindowTextKeys.Contains(keyData) && EditKeys.Move(text, keyData))
        {
            return true;
        }

        if (TextModes.InNavigation((int)(keyData & Keys.KeyCode), keyData.HasFlag(Keys.Control), keyData.HasFlag(Keys.Shift), keyData.HasFlag(Keys.Alt)) == NavigationKey.Refused)
        {
            // A plain key that would type has no command here: the blips. An edit refused keeps the edge sound.
            if (TextModes.Unassigned((int)(keyData & Keys.KeyCode), keyData.HasFlag(Keys.Control), keyData.HasFlag(Keys.Alt)))
            {
                EventDoor.Raise(EventKind.NoCommand, EventSound.Unassigned);
            }
            else
            {
                RefuseInNavigationMode(repeat);
            }

            return true;
        }

        return false;
    }

    /// <summary>The sound of a navigation letter's command: the tick when it has somewhere to go, the buzz when it has not.</summary>
    private static void NavigationSound(bool found)
    {
        if (found)
        {
            EventDoor.Raise(EventKind.Taken);
        }
        else
        {
            EventDoor.Raise(EventKind.NothingFound, EventSound.Nothing);
        }
    }

    /// <summary>
    /// A menu command that would change <paramref name="text"/> (Undo, Redo, Cut, Paste, an editor's command on the
    /// whole text): true, with the edge sound and "Navigation mode: press Ctrl+Space to edit" said, while the text is
    /// in navigation mode. The sound is the one the command's key gives there (<see cref="TakeNavigationKey"/>), so a
    /// refusal sounds the same from the menu, from the palette and through axKit Tools.
    /// </summary>
    protected bool RefusedInNavigation(AxKitTextBox text)
    {
        if (!text.NavigationMode)
        {
            return false;
        }

        Refuse(NavigationModeWords);
        return true;
    }

    /// <summary>Why a text in navigation mode takes no change: "Navigation mode: press Ctrl+Space to edit" (AX-8.13).</summary>
    private static string NavigationModeWords => TextModes.Refused(BundleKeys.Text(BundleKeys.ToggleMode));

    /// <summary>
    /// A key or a message that would change a text in navigation mode (AX-8.13), refused: the refused sound and why
    /// (AX-7.3c), through <see cref="Refuse"/>; for the repeat of a key held down the sound alone, since its press
    /// said the words and a held key would say them over and over (one of the closed list of refusals without words,
    /// <c>RefusalWordsTests</c>).
    /// </summary>
    internal void RefuseInNavigationMode(bool repeat)
    {
        if (repeat)
        {
            EventDoor.Raise(EventKind.Refused);
            return;
        }

        Refuse(NavigationModeWords);
    }

    /// <summary>The key test's words for a key of the focused text in navigation mode (AX-8.12): a jump letter, a paragraph key, a refused key; null otherwise.</summary>
    private string? KeyTestInMode(Keys key)
    {
        var focus = Control.FromChildHandle(User32.GetFocus());
        if (key == BundleKeys.ToggleMode)
        {
            return focus switch
            {
                AxKitTextBox { HasModes: true, NavigationMode: true } => "Edit mode or navigation mode: to edit mode",
                AxKitTextBox { HasModes: true } => "Edit mode or navigation mode: to navigation mode",
                TextBoxBase { ReadOnly: true } => "Edit mode or navigation mode: says this text is read only",
                // AX-8.4a: the list's own toggle, the window's command there (axFile's bookmark).
                AxKitList when ListOwnsKey(key) is { } own => MenuText.Plain(own.Label),
                // AX-8.4a: the same in a field of one line the window gave the key a command for (axFile's address field).
                AxKitTextBox when !NoticeOpen && ListOwnsKey(key) is { } own => MenuText.Plain(own.Label),
                _ => "Edit mode or navigation mode: there is no text with modes where you are",
            };
        }

        if (focus is not AxKitTextBox { NavigationMode: true } text)
        {
            return null;
        }

        foreach (var jump in text.NavigationJumps)
        {
            if (key == jump.Next || key == jump.Previous)
            {
                return TextModes.KeyTestJump(jump.Name, key == jump.Previous);
            }
        }

        if (key is BundleKeys.LineUp or BundleKeys.LineDown or BundleKeys.ParagraphUp or BundleKeys.ParagraphDown or BundleKeys.ParagraphStart or BundleKeys.ParagraphEnd
            && !text.WindowTextKeys.Contains(key))
        {
            return BundleKeys.All.First(named => named.Key == key).Name;
        }

        return TextModes.InNavigation((int)(key & Keys.KeyCode), key.HasFlag(Keys.Control), key.HasFlag(Keys.Shift), key.HasFlag(Keys.Alt)) == NavigationKey.Refused
            ? TextModes.KeyTestRefused
            : null;
    }
}

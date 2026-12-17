namespace AxKit.Core;

/// <summary>
/// The hold on the keys that answer (docs/axKit/SPEC.md AX-6.4, "A question that arrives by itself"): for a moment
/// after a question or a notice appears that the user did not open with a command of their own, Enter, Escape, Space
/// and typed keys do nothing in it. The user heard nothing of it yet, and a key that reaches it then was meant for
/// what stood there before: a message being typed, or the question just answered, whose Enter was pressed twice.
/// The one rule, for the question area (<c>AxKit.Forms/ControlArea</c>), the notices
/// (<c>AxKit.Forms/OverlayPanel</c>) and the field a question gives the focus back to
/// (<c>AxKit.Forms/ConversationForm</c>) alike, and the one place it is written:
///
/// 1. What appears by itself holds its answering keys for <see cref="DefaultMs"/> from the moment it is shown,
///    whatever came before. A question that follows the user's own answer arrives by itself too: that the user acted
///    a moment ago says nothing about the new question, which they have not heard (otherwise the second of two files
///    to create is approved by a doubled Enter before a word of it is said). Whether the user
///    acted lately may decide whether a chime plays, never whether the keys are held.
/// 2. A hold that runs is never shortened. There is no way to end one early: <see cref="Start"/> only ever moves the
///    end later. In the question area each control has a hold of its own, new with the control: its moment from when
///    it is shown, and, once its own answer has gone, as long as the window says (three seconds in axChatCloud, so that
///    a second Enter does not send the answer twice). The control shown next inherits nothing of it: what protects a
///    control is its own moment, and what is left of the answer's seconds would only keep the user waiting at a list
///    they have heard.
/// 3. The hold counts again from when the focus arrives. The moment is there so
///    that the user hears what is asked before a key answers it, and NVDA says a question when the focus reaches it,
///    not when it is drawn. So what arrived by itself starts its moment when it is shown and again each time the
///    focus comes to it, whoever moved the focus: the window's own timer (axChatCloud puts the focus on a question a
///    second after it shows it from the conversation, the very moment the hold would end, and an Enter typed in the
///    conversation would answer it unheard), a notice that closes and hands the focus back to the question under
///    it, the window becoming the active one again, a menu that closes, and the user's own focus key. The last is
///    accepted: after F6 or Tab into a question that arrived by itself, its answering keys wait the moment once
///    more. One arrival starts nothing: the focus handed back to a list by
///    the close of notices the user opened from it (an explanation, a help text), since the user heard the list
///    before they left it. A notice does the same when the focus comes back into it. A control or a notice the
///    user opened with a command of their own starts no hold when shown and none when the focus arrives; every
///    other notice holds, whoever made it. The message field, when the window itself
///    puts the focus back into it because a question that arrived by itself has closed, holds its Enter for the
///    moment too: an Enter meant for the question's list would otherwise send whatever the field holds.
/// 4. The hold is asked where an answer is taken, not only where a key is read. In the
///    question area every callback that takes an answer (the list's choice, its Escape, a letter of its own, a typed
///    character, a field's Enter) passes one gate, and in a notice the one method that runs a button, whatever
///    brought it there: Enter, Escape, either with Shift, Space, a letter with Alt, Ctrl+Enter, a click, UI
///    Automation's Invoke. Held, the gate raises the refusal and nothing happens. The code that reads the keys
///    keeps the rule for a repeat; the gate makes a key path that nobody thought of harmless (Shift+Enter and
///    Shift+Escape would otherwise answer a held notice where only the plain keys are looked for).
///
/// Two rules stand beside the hold, in <c>AxKit.Forms/AnswerKeys</c> for both panels: a repeat of a key that answers
/// (the key was down already: Enter, Escape, Space, and in a list a letter or a digit) never answers, held or not, so
/// that a key held down longer than any hold answers nothing that came meanwhile; and a fresh press that a hold takes
/// is heard, as the kind of event Refused. Whatever a held list takes is heard so, Shift with a letter and a
/// punctuation mark included; the keys that only move (the arrows, Page Up and Down, Home, End) are never held.
///
/// Every question of axKit is to become a list that starts on its confirming answer (the maintainer's decision of
/// 2026-11-27, "Enter is always go forward, Escape is go back"): this hold is then the one thing between a doubled or
/// typed-ahead Enter and a yes the user never heard, so nothing is added here that lets a caller switch it off, and
/// a new way of asking is built on the question area or a notice so that it has rules 3 and 4 without writing them.
/// The clock is handed in (the milliseconds of <see cref="Environment.TickCount64"/> in the windows), so that the
/// rule is tested with a clock of the test's own (<c>KeyHoldTests</c>).
/// </summary>
public sealed class KeyHold
{
    /// <summary>The moment the answering keys of what appeared by itself do nothing, in milliseconds.</summary>
    public const int DefaultMs = 1000;

    private long _until;

    // Security rule SR-38: A question or notice that appears by itself is answered only by a key pressed for it after it was there.
    /// <summary>
    /// The keys do nothing until <paramref name="milliseconds"/> after <paramref name="now"/>, or until the end of a
    /// hold that already runs longer than that: a hold is only ever made longer.
    /// </summary>
    public void Start(long now, int milliseconds = DefaultMs) => _until = Math.Max(_until, now + milliseconds);

    /// <summary>Whether the keys are held at <paramref name="now"/>.</summary>
    public bool Holding(long now) => now < _until;
}

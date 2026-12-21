namespace AxKit.Forms;

/// <summary>
/// Which key of the user's a window is handling at this moment, so that a notice it shows knows whether it comes by
/// itself, with no key of the user's handled (<see cref="Notice.ReplacesUnanswered"/>; a fact of the moment, not of
/// the source). The window base's key dispatch runs every key through <see cref="Handle"/>, and every modal loop of a
/// window (the Windows pickers, the shell's dialogs and menu, any ShowDialog) through <see cref="ModalLoop{T}"/>: a
/// key handled inside the loop is the loop's own, and once the loop is over no notice is the first result of the
/// command that opened it (<see cref="LoopEnded"/>; otherwise the Enter that closed Save as, pressed twice, would
/// answer "Save as UTF-8?", <see cref="Notice.AsShown"/>). The message of a key or a menu pick of the user's is marked
/// (<see cref="MarkInput"/>), so that what its handling shows, a control's own key event included, is the user's for
/// as long as that one message is handled, and nothing after it is (<see cref="InInput"/>).
/// </summary>
public sealed class UserKeyMoment
{
    /// <summary>The key whose handling runs now; null at every other time, and for the rest of a key's handling once a modal loop ran inside it.</summary>
    public Keys? Current { get; private set; }

    /// <summary>
    /// Whether a modal loop ended after the user's last key began to be handled: from the loop's end on, for the rest of
    /// the command that ran it, and until the next key of the user's (a click on a menu item after a dialog, with no
    /// key between, counts as after the loop too).
    /// </summary>
    public bool LoopEnded { get; private set; }

    /// <summary>How deep the handling of keys runs now: a key the dialog of a loop hands the window is handled inside the one that opened it.</summary>
    private int _depth;

    /// <summary>How many modal loops run now: inside one, no message is the user's input of the window's (<see cref="InInput"/>).</summary>
    private int _loops;

    /// <summary>Whether a modal loop runs now (<see cref="ModalLoop{T}"/>): nothing shown inside it is the first result of the user's command.</summary>
    public bool InLoop => _loops > 0;

    /// <summary>The number of the message <see cref="MarkInput"/> marked, among those the thread has taken (<see cref="MessageCount.Taken"/>); -1 for none.</summary>
    private long _inputMessage = -1;

    /// <summary>Runs the handling of <paramref name="key"/> with it as <see cref="Current"/>, and gives back what was before it when the handling ends.</summary>
    public bool Handle(Keys key, Func<bool> handling)
    {
        var outer = Current;
        Current = key;
        if (_depth == 0)
        {
            LoopEnded = false;
        }

        _depth++;
        try
        {
            return handling();
        }
        finally
        {
            _depth--;
            Current = outer;
        }
    }

    /// <summary>
    /// The message handled now is a key or a menu pick of the user's: <see cref="InInput"/> for the rest of its
    /// handling. Inside a modal loop it marks nothing: what the loop's own messages run is the loop's.
    /// </summary>
    public void MarkInput()
    {
        if (_loops == 0)
        {
            _inputMessage = MessageCount.Taken;
        }
    }

    /// <summary>
    /// A menu item picked: the user's (<see cref="MarkInput"/>) unless <paramref name="forTool"/>, a click made for a
    /// program through axKit Tools, or any pick while such a run is on: nothing in the rest of that message is the user's.
    /// </summary>
    public void MarkPick(bool forTool)
    {
        if (!forTool)
        {
            MarkInput();
        }
    }

    /// <summary>
    /// The marked message is the user's no more: a loop of Windows' own begins inside it (the system menu, a move or
    /// a size from the keyboard), whose messages pass no filter of the thread (<see cref="MessageCount"/>).
    /// </summary>
    public void EndInput() => _inputMessage = -1;

    /// <summary>
    /// Whether the message handled now is the one <see cref="MarkInput"/> marked: false from the next message the
    /// thread takes (a post, the continuation of an await, a timer's tick, the end of a program, another key), inside a
    /// message another thread sent, and from the start of a modal loop on, inside it and after it.
    /// </summary>
    public bool InInput => _loops == 0 && _inputMessage >= 0 && _inputMessage == MessageCount.Taken && !MessageCount.SentByAnotherThread;

    /// <summary>How deep the user's posted commands run now (<see cref="AsCommand"/>).</summary>
    private int _commandRuns;

    /// <summary>A command run for the user's own choice, posted (the palette's Enter, a window key pressed in a menu): the user's moment (<see cref="IsUsers"/>) for the length of <paramref name="run"/>, up to its first await.</summary>
    public void AsCommand(Action run)
    {
        _commandRuns++;
        try
        {
            run();
        }
        finally
        {
            _commandRuns--;
        }
    }

    /// <summary>
    /// Whether what runs now is the user's own command, in the same breath (docs/axKit/SPEC.md AX-6.4): never inside a
    /// message another thread or program sent, never while a run through axKit Tools is on (<paramref name="forTool"/>),
    /// never inside or after a modal loop; then a key handled now (<see cref="Current"/>), the rest of the message of a
    /// key or a pick marked (<see cref="InInput"/>), or a posted command of the user's (<see cref="AsCommand"/>).
    /// </summary>
    public bool IsUsers(bool forTool) =>
        !MessageCount.SentByAnotherThread && !forTool && !InLoop && (Current is not null || InInput || _commandRuns > 0);

    /// <summary>
    /// A modal loop run inside whatever is handled now: no key of the user's is being handled from its start, and none
    /// is for the rest of the key's handling after it, whatever the keys inside it were (each restores what it found,
    /// which is none); <see cref="LoopEnded"/> from its end. The marked input ends at its start: a loop of Windows' own
    /// takes messages without the count (<see cref="MessageCount"/>).
    /// </summary>
    public T ModalLoop<T>(Func<T> loop)
    {
        Current = null;
        _inputMessage = -1;
        _loops++;
        try
        {
            return loop();
        }
        finally
        {
            _loops--;
            Current = null;
            _inputMessage = -1;
            LoopEnded = true;
        }
    }
}

/// <summary>
/// The messages the window's thread has taken from its queue so far, counted by a message filter on that thread's
/// loop, set up there on its first use: the number changes with every message the loop takes, so that a moment marked
/// by it (<see cref="UserKeyMoment.MarkInput"/>) ends with its own message, whatever was posted meanwhile, even in the
/// instant between the taking of a key and its handling. A modal loop of Windows' own (a picker, the shell's menu)
/// takes messages without the filter, which is why <see cref="UserKeyMoment.ModalLoop{T}"/> ends the moment; a message
/// sent by another thread is handled inside the taking of the next one, which is why <see cref="SentByAnotherThread"/>
/// is asked as well.
/// </summary>
public static class MessageCount
{
    /// <summary>The counter of this thread, set up on its first use.</summary>
    [ThreadStatic]
    private static Counter? t_counter;

    /// <summary>The number of messages this thread's loop has taken.</summary>
    public static long Taken => (t_counter ??= NewCounter()).Taken;

    /// <summary>
    /// The number of key-downs this thread's loop has taken (<see cref="CountsAsKeyDown"/>), which the automation
    /// channel gives a window script with NVDA, so that a key that never reached the window says so
    /// (docs/axKit/automation.md section 3, "A key that did not arrive"). A number alone: nothing keeps which keys.
    /// </summary>
    public static long KeyDowns => (t_counter ??= NewCounter()).KeyDowns;

    /// <summary>
    /// Whether a message is a key-down the count of <see cref="KeyDowns"/> takes: a key's or a system key's, its
    /// repeats too, never a modifier's (Shift, Ctrl, Alt, either Windows key: a key step counts its presses, not the
    /// modifiers it holds with them) nor a typed character's (VK_PACKET, what a script's text is sent as).
    /// </summary>
    public static bool CountsAsKeyDown(int message, nint key) =>
        message is User32.WM_KEYDOWN or WM_SYSKEYDOWN
        && (int)(key.ToInt64() & 0xFFFF) is not (0x10 or 0x11 or 0x12 or >= 0xA0 and <= 0xA5 or 0x5B or 0x5C or VkPacket);

    private const int WM_SYSKEYDOWN = 0x0104;

    /// <summary>The key a character sent as a key press comes as (KEYEVENTF_UNICODE).</summary>
    private const int VkPacket = 0xE7;

    /// <summary>Whether the code running now handles a message another thread or another program sent (Windows' InSendMessage).</summary>
    public static bool SentByAnotherThread => User32.InSendMessage();

    /// <summary>
    /// The count set up on this thread now, once: the window base calls it first in its constructor, so that the
    /// counter is the thread's first filter and sees every message, also one a later filter takes (the menu keys',
    /// the key test's).
    /// </summary>
    public static void Start() => t_counter ??= NewCounter();

    private static Counter NewCounter()
    {
        var counter = new Counter();
        Application.AddMessageFilter(counter);
        return counter;
    }

    /// <summary>
    /// Counts each message, and each key-down apart (<see cref="CountsAsKeyDown"/>), and lets it through; a key message
    /// is handed to <see cref="AnswerKeys.Take"/> as well, so that every Enter the thread takes is the Enter before for
    /// the next, whichever filter, menu or control takes it.
    /// </summary>
    private sealed class Counter : IMessageFilter
    {
        public long Taken { get; private set; }

        public long KeyDowns { get; private set; }

        public bool PreFilterMessage(ref Message m)
        {
            Taken++;
            if (CountsAsKeyDown(m.Msg, m.WParam))
            {
                KeyDowns++;
            }

            AnswerKeys.Take(m);
            return false;
        }
    }
}

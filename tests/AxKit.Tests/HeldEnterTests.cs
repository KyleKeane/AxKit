using System.Reflection;
using System.Windows.Forms;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// An Enter held down in a text is one key, though NVDA sends it on as fresh presses (docs/axKit/SPEC.md AX-6.4,
/// "A repeat never answers"; measured on the maintainer's computer 2026-12-15: Enter held two seconds in axChatCloud's
/// empty message field said "Nothing to send" about fifty times, and closed the Keyboard shortcuts notice it had
/// opened from the menu). The rule by time (<see cref="EnterRun"/>), and the one function every key reader asks
/// (<c>AnswerKeys.IsRepeat</c>, with <c>AnswerKeys.RepeatIsHeard</c> where a repeat is taken; internal, reached as
/// <see cref="ControlAreaHoldTests"/> reaches the area's own), fed here as the thread's first message filter feeds it,
/// with the message times in the test's hand.
/// </summary>
public sealed class HeldEnterTests : IDisposable
{
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_CHAR = 0x0102;
    private const long WasDown = 1L << 30;

    /// <summary>A message time, in milliseconds, which the test moves.</summary>
    private int _time = 5_000_000;

    private readonly Form _window = new() { TopLevel = false };

    /// <summary>The run is the thread's: each test starts, and leaves the thread, with a key other than Enter as the last one taken.</summary>
    public HeldEnterTests() => EndRun();

    public void Dispose()
    {
        EndRun();
        _window.Dispose();
    }

    private static void EndRun() => Note(Message.Create(0, WM_KEYDOWN, (nint)(int)Keys.A, 1), 0);

    // ---- the one place ----

    /// <summary>
    /// No file under <c>src</c> but <c>AnswerKeys.cs</c> reads the repeat mark of a key message by itself: a reader of
    /// the mark alone takes the Enter NVDA sends on from a text for a press. axChatLocal's filter did, and the Enter
    /// that sent a message, held half a second, silenced the whole reply (the second reading of 2026-12-15). A window
    /// asks <c>ConversationForm.IsKeyRepeat</c>, a piece of AxKit.Forms <c>AnswerKeys.IsRepeat</c>.
    /// </summary>
    [Fact]
    public void Only_AnswerKeys_reads_the_repeat_mark_of_a_key_message()
    {
        var root = SourceTexts.RepositoryRoot();
        var readers = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file).Contains("<< 30", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(["src/AxKit.Forms/AnswerKeys.cs"], readers);

        var filter = File.ReadAllText(Path.Combine(root, "src", "AxChatLocal", "ChatForm.cs"));
        Assert.Contains("m.Msg is WmKeyDown or WmSysKeyDown && !IsKeyRepeat(m)", filter, StringComparison.Ordinal);
    }

    // ---- the rule by time ----

    [Fact]
    public void An_Enter_under_a_second_after_the_Enter_before_follows_it_and_one_a_second_or_more_after_does_not()
    {
        Assert.True(EnterRun.Follows(1_000, 1_500));
        Assert.True(EnterRun.Follows(1_000, 1_999));
        Assert.False(EnterRun.Follows(1_000, 2_000));
        Assert.False(EnterRun.Follows(1_000, 2_500));
        // A time before the one noted is no repeat: it reads as weeks later.
        Assert.False(EnterRun.Follows(1_000, 900));

        var run = new EnterRun();
        Assert.Equal(EnterHeld.No, run.Enter(10_000));
        Assert.Equal(EnterHeld.Heard, run.Enter(10_500));
        Assert.Equal(EnterHeld.No, run.Enter(12_000));
    }

    /// <summary>A key held: twenty Enters 33 ms apart are one run, each judged against the one before; after a second's pause Enter is a press again.</summary>
    [Fact]
    public void A_run_of_Enters_stays_a_run_and_ends_after_a_second()
    {
        var run = new EnterRun();
        var time = 77_000;
        Assert.Equal(EnterHeld.No, run.Enter(time));
        for (var i = 1; i < 20; i++)
        {
            time += 33;
            Assert.Equal(EnterHeld.Silent, run.Enter(time));
        }

        time += KeyHold.DefaultMs;
        Assert.Equal(EnterHeld.No, run.Enter(time));
        time += 33;
        Assert.Equal(EnterHeld.Silent, run.Enter(time));
    }

    /// <summary>
    /// An Enter taken as held is heard as a refused key from <see cref="EnterRun.StormMs"/> after the one before: a
    /// person's second press is never swallowed in silence; a held key's repeats, about 30 a second, are silent, and
    /// the first of them, after the keyboard's delay, is heard once.
    /// </summary>
    [Fact]
    public void A_held_Enter_is_heard_from_a_tenth_of_a_second_on_and_silent_in_a_storm()
    {
        Assert.False(EnterRun.Heard(1_000, 1_099));
        Assert.True(EnterRun.Heard(1_000, 1_100));
        Assert.True(EnterRun.Heard(1_000, 1_500));

        var run = new EnterRun();
        run.Enter(50_000);
        Assert.Equal(EnterHeld.Silent, run.Enter(50_099));
        Assert.Equal(EnterHeld.Heard, run.Enter(50_199));
        Assert.Equal(EnterHeld.Heard, run.Enter(50_699));

        // A key held: the first repeat after the keyboard's delay is heard, the rest of the run is not.
        run.OtherKey();
        var time = 60_000;
        run.Enter(time);
        Assert.Equal(EnterHeld.Heard, run.Enter(time += 500));
        for (var i = 0; i < 30; i++)
        {
            Assert.Equal(EnterHeld.Silent, run.Enter(time += 33));
        }
    }

    /// <summary>The message times wrap around about every 49.7 days, and turn negative as signed numbers after 24.8; the gap is read across both.</summary>
    [Fact]
    public void The_gap_is_read_across_the_wrap_of_the_message_time()
    {
        Assert.True(EnterRun.Follows(int.MaxValue - 100, unchecked(int.MaxValue + 400)));
        Assert.True(EnterRun.Follows(-200, 300));
        Assert.True(EnterRun.Follows(-1, 0));
        Assert.False(EnterRun.Follows(int.MaxValue - 100, unchecked(int.MaxValue + 1_000)));
        Assert.True(EnterRun.Heard(int.MaxValue - 50, unchecked(int.MaxValue + 50)));
        Assert.False(EnterRun.Heard(int.MaxValue - 10, unchecked(int.MaxValue + 10)));

        var run = new EnterRun();
        run.Enter(int.MaxValue - 10);
        Assert.Equal(EnterHeld.Silent, run.Enter(unchecked(int.MaxValue + 23)));
    }

    /// <summary>Another key pressed between, or a character typed, ends the run: a held Enter makes nothing but Enters.</summary>
    [Fact]
    public void Another_key_between_ends_the_run()
    {
        var run = new EnterRun();
        run.Enter(1_000);
        run.OtherKey();
        Assert.Equal(EnterHeld.No, run.Enter(1_100));
        Assert.Equal(EnterHeld.Heard, run.Enter(1_300));
    }

    // ---- AnswerKeys.IsRepeat ----

    /// <summary>In a text two unmarked Enters half a second apart are one key held; a second and a half apart, two presses.</summary>
    [Fact]
    public void In_a_text_an_unmarked_Enter_within_a_second_of_the_one_before_is_a_repeat()
    {
        var text = Parked(new TextBox { Multiline = true, ReadOnly = true });
        var first = Down(text, Keys.Enter);
        Note(first, _time);
        Assert.False(IsRepeat(first));

        var second = Down(text, Keys.Enter);
        Note(second, _time += 500);
        Assert.True(IsRepeat(second));

        // Its character is the same key's.
        var character = Char(text, '\r');
        Note(character, _time);
        Assert.True(IsRepeat(character));

        var later = Down(text, Keys.Enter);
        Note(later, _time += 1_500);
        Assert.False(IsRepeat(later));
        var laterCharacter = Char(text, '\r');
        Note(laterCharacter, _time);
        Assert.False(IsRepeat(laterCharacter));

        // A one-line field is a text as well; the Enter before may have gone anywhere (a menu, a list).
        var field = Parked(new TextBox());
        var list = Parked(new ListBox());
        Note(Down(list, Keys.Enter), _time += 2_000);
        var inField = Down(field, Keys.Enter);
        Note(inField, _time += 40);
        Assert.True(IsRepeat(inField));
    }

    /// <summary>A list or a button gets its repeats marked (NVDA re-sends Enter only in a text): there no Enter is judged by time.</summary>
    [Fact]
    public void In_a_list_or_on_a_button_no_Enter_is_a_repeat_by_time()
    {
        foreach (var control in new Control[] { Parked(new ListBox()), Parked(new Button()), Parked(new CheckBox()) })
        {
            Note(Down(control, Keys.Enter), _time += 5_000);
            var second = Down(control, Keys.Enter);
            Note(second, _time += 500);
            Assert.False(IsRepeat(second), control.GetType().Name);
            Assert.False(RepeatIsHeard(second), control.GetType().Name);
        }
    }

    /// <summary>A marked repeat is a repeat anywhere, as before, whatever its time, and is never heard.</summary>
    [Fact]
    public void A_marked_repeat_is_a_repeat_anywhere_and_never_heard()
    {
        foreach (var control in new Control[] { Parked(new TextBox()), Parked(new ListBox()), Parked(new Button()) })
        {
            foreach (var key in new[] { Keys.Enter, Keys.Escape, Keys.Space, Keys.D })
            {
                var repeat = Down(control, key, repeat: true);
                Note(repeat, _time += 60_000);
                Assert.True(IsRepeat(repeat), $"{key} in {control.GetType().Name}");
            }
        }

        var text = Parked(new TextBox());
        Assert.True(IsRepeat(Message.Create(text.Handle, WM_CHAR, 'a', (nint)(WasDown | 1))));

        // In a text, half a second after an Enter: a repeat both by its bit and by its time, and silent.
        Note(Down(text, Keys.Enter), _time += 5_000);
        var marked = Down(text, Keys.Enter, repeat: true);
        Note(marked, _time += 500);
        Assert.True(IsRepeat(marked));
        Assert.False(RepeatIsHeard(marked));
    }

    /// <summary>
    /// A repeat taken by its time alone is heard once for its key-down message, whichever caller asks first and however
    /// many ask; one that came within a tenth of a second is silent; the character that follows makes no sound.
    /// </summary>
    [Fact]
    public void A_repeat_by_time_is_heard_once_per_message_and_not_in_a_storm()
    {
        var text = Parked(new TextBox());
        Note(Down(text, Keys.Enter), _time += 5_000);

        var second = Down(text, Keys.Enter);
        Note(second, _time += 500);
        Assert.True(RepeatIsHeard(second));
        Assert.False(RepeatIsHeard(second));
        var character = Char(text, '\r');
        Note(character, _time);
        Assert.True(IsRepeat(character));
        Assert.False(RepeatIsHeard(character));

        var storm = Down(text, Keys.Enter);
        Note(storm, _time += 99);
        Assert.True(IsRepeat(storm));
        Assert.False(RepeatIsHeard(storm));

        var heard = Down(text, Keys.Enter);
        Note(heard, _time += 100);
        Assert.True(IsRepeat(heard));
        Assert.True(RepeatIsHeard(heard));

        // A fresh press is no repeat and is never heard by this rule.
        var fresh = Down(text, Keys.Enter);
        Note(fresh, _time += 1_000);
        Assert.False(IsRepeat(fresh));
        Assert.False(RepeatIsHeard(fresh));
    }

    /// <summary>
    /// Another key is never a repeat by its time; and the key-down of another key, a modifier's too, or a typed
    /// character between two Enters ends the run: "2, Enter, 3, Enter" typed fast in axCalc, "y, Enter" after a
    /// command's Enter in axTerminal, and the window scripts' typing, which posts characters with no key-down, all act.
    /// A carriage return or a line feed between ends nothing, and key ups end nothing.
    /// </summary>
    [Fact]
    public void Another_key_or_a_typed_character_between_ends_the_run()
    {
        var text = Parked(new TextBox());
        foreach (var key in new[] { Keys.Escape, Keys.Space, Keys.A })
        {
            Note(Down(text, key), _time += 5_000);
            var second = Down(text, key);
            Note(second, _time += 100);
            Assert.False(IsRepeat(second), key.ToString());
        }

        // Enter, another key 100 ms later, Enter 200 ms later: a fresh press. Enter 200 ms after that: a repeat.
        Note(Down(text, Keys.Enter), _time += 5_000);
        Note(Down(text, Keys.D3), _time += 100);
        var afterKey = Down(text, Keys.Enter);
        Note(afterKey, _time += 200);
        Assert.False(IsRepeat(afterKey));
        var again = Down(text, Keys.Enter);
        Note(again, _time += 200);
        Assert.True(IsRepeat(again));

        // A modifier is another key.
        Note(Down(text, Keys.Enter), _time += 5_000);
        Note(Down(text, Keys.ShiftKey), _time += 50);
        var afterShift = Down(text, Keys.Enter);
        Note(afterShift, _time += 50);
        Assert.False(IsRepeat(afterShift));

        // Enter, the character "1" 50 ms later with no key-down (posted, as the window scripts type), Enter 100 ms later: a fresh press.
        Note(Down(text, Keys.Enter), _time += 5_000);
        Note(Char(text, '1'), _time += 50);
        var afterCharacter = Down(text, Keys.Enter);
        Note(afterCharacter, _time += 100);
        Assert.False(IsRepeat(afterCharacter));

        // Enter, a carriage return's character, a key up, Enter 100 ms later: still the key held.
        Note(Down(text, Keys.Enter), _time += 5_000);
        Note(Char(text, '\r'), _time);
        Note(Message.Create(text.Handle, 0x0101, (nint)(int)Keys.Enter, unchecked((nint)(0xC0000000 | 1))), _time += 10);
        var afterReturn = Down(text, Keys.Enter);
        Note(afterReturn, _time += 90);
        Assert.True(IsRepeat(afterReturn));
        Note(Char(text, '\n'), _time);
        var afterLineFeed = Down(text, Keys.Enter);
        Note(afterLineFeed, _time += 100);
        Assert.True(IsRepeat(afterLineFeed));

        // A message the thread did not note (sent past the filter) is judged by its bit alone.
        Assert.False(IsRepeat(Down(Parked(new TextBox()), Keys.Enter)));
    }

    /// <summary>
    /// The thread's first message filter feeds the rule: two Enters it takes with no message taken between share the
    /// thread's message time, and the second is the first one still held; a character it takes between ends the run.
    /// </summary>
    [Fact]
    public void The_threads_first_message_filter_notes_every_Enter_and_every_character()
    {
        MessageCount.Start();
        var text = Parked(new TextBox());
        var first = Down(text, Keys.Enter);
        Application.FilterMessage(ref first);
        var second = Down(text, Keys.Enter);
        Application.FilterMessage(ref second);
        Assert.True(IsRepeat(second));

        var typed = Char(text, '1');
        Application.FilterMessage(ref typed);
        var third = Down(text, Keys.Enter);
        Application.FilterMessage(ref third);
        Assert.False(IsRepeat(third));
    }

    // ---- the notice of the fault ----

    /// <summary>
    /// The fault as measured: Keyboard shortcuts chosen in the menu with Enter, and Enter still held. NVDA's re-sent
    /// Enter comes with a key up before it (the notice's wait for the key's release ends) and no bit 30: a fresh press,
    /// which closed the notice. Judged by time it is the key still held and answers nothing: the first, after the
    /// keyboard's delay, is heard once as refused, the rest of the run is silent; an Enter a second and more after the
    /// last one answers.
    /// </summary>
    [Fact]
    public void A_notice_the_user_opened_with_Enter_is_not_closed_by_NVDAs_re_sent_Enter()
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        // The menu's Enter, taken by the menu.
        var menu = Parked(new ListBox());
        Note(Down(menu, Keys.Enter), _time);
        var notice = Notice.AsShown(Notice.Plain("Keyboard shortcuts", "F1: the palette.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true);
        Assert.True(notice.OpenedByUser);
        Show(panel, notice);

        // NVDA's release of the key, then its press again half a second later, in the notice's text.
        down.Clear();
        KeyMessages.Release(panel.Body, Keys.Enter);
        PressNoted(panel.Body, Keys.Enter, _time += 500);
        Assert.Equal(1, heard);
        now += 500;
        PressNoted(panel.Body, Keys.Enter, _time += 33);
        // Shift going down by the time the message is read does not take the Enter out of its run (NVDA itself sends
        // on plain Enter alone; a Shift key-down of its own would end the run).
        PressNoted(panel.Body, Keys.Shift | Keys.Enter, _time += 33);
        Assert.Empty(chosen);
        Assert.Equal(1, heard);

        // A second and a half after the last Enter, Enter answers.
        now += 1_500;
        PressNoted(panel.Body, Keys.Enter, _time += 1_500);
        Assert.Equal(["&Close"], chosen);
        Assert.Equal(1, heard);
    }

    /// <summary>Ctrl+Enter and Alt+Enter are never a repeat by time: NVDA sends on plain Enter alone, and each is a command of its own. An Enter read with Shift down stays in its run.</summary>
    [Fact]
    public void Enter_with_Ctrl_or_Alt_is_never_a_repeat_by_time_and_with_Shift_is()
    {
        var probe = Parked(new RepeatProbe());
        Note(Down(probe, Keys.Enter), _time += 5_000);
        foreach (var key in new[] { Keys.Control | Keys.Enter, Keys.Alt | Keys.Enter, Keys.Shift | Keys.Enter, Keys.Enter })
        {
            Note(Down(probe, Keys.Enter), _time += 100);
            KeyMessages.Press(probe, key);
        }

        Assert.Equal([false, false, true, true], probe.Repeats);
    }

    /// <summary>A text that asks the function about each key down it is handed, with the modifiers in the keyboard's state as Windows sets them.</summary>
    private sealed class RepeatProbe : TextBox
    {
        public List<bool> Repeats { get; } = [];

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Repeats.Add(IsRepeat(msg));
            return true;
        }
    }

    /// <summary>The question area's field (the user's own words): an Enter still held sends nothing, heard once; one after a second sends.</summary>
    [Fact]
    public void The_question_areas_field_sends_once_for_an_Enter_held_down()
    {
        var heard = 0;
        using var area = new ControlArea(() => 100_000, () => heard++);
        var entered = new List<string>();
        area.ShowField("Your words", focus: false, hold: false, entered.Add, () => entered.Add("escape"));
        var field = (TextBox)area.Current!;
        Assert.NotEqual(0, field.Handle);
        KeyMessages.Type(field, 'a');
        PressNoted(field, Keys.Enter, _time += 5_000);
        PressNoted(field, Keys.Enter, _time += 500);
        PressNoted(field, Keys.Enter, _time += 33);
        Assert.Equal(["a"], entered);
        Assert.Equal(1, heard);
        PressNoted(field, Keys.Enter, _time += 1_000);
        Assert.Equal(["a", "a"], entered);
        Assert.Equal(1, heard);
    }

    // ---- helpers ----

    /// <summary>The key down of <paramref name="key"/> (with Shift, Ctrl or Alt, which reach the function through the keyboard's state) noted at <paramref name="time"/>, then delivered as Windows would.</summary>
    private static void PressNoted(Control control, Keys key, int time)
    {
        Note(Down(control, key & Keys.KeyCode), time);
        KeyMessages.Press(control, key);
    }

    private T Parked<T>(T control)
        where T : Control
    {
        _window.Controls.Add(control);
        Assert.NotEqual(0, control.Handle);
        return control;
    }

    private static void Show(OverlayPanel panel, Notice notice)
    {
        panel.Populate(notice);
        panel.Visible = true;
        var window = (Form)panel.Parent!;
        window.Visible = true;
        window.AcceptButton = panel.DefaultButton;
        window.CancelButton = panel.CancelButton;
        Assert.NotEqual(0, panel.Body.Handle);
    }

    private static Message Down(Control control, Keys key, bool repeat = false) =>
        Message.Create(control.Handle, WM_KEYDOWN, (nint)(int)key, (nint)((repeat ? WasDown : 0) | 1));

    private static Message Char(Control control, char character) => Message.Create(control.Handle, WM_CHAR, character, 1);

    private static readonly Type AnswerKeysType = typeof(OverlayPanel).Assembly.GetType("AxKit.Forms.AnswerKeys", throwOnError: true)!;

    private static void Note(Message message, int time) =>
        AnswerKeysType.GetMethod("Note", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [message, time]);

    private static bool IsRepeat(Message message) =>
        (bool)AnswerKeysType.GetMethod("IsRepeat", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, [message])!;

    private static bool RepeatIsHeard(Message message) =>
        (bool)AnswerKeysType.GetMethod("RepeatIsHeard", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, [message])!;
}

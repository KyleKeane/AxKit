using System.Reflection;
using System.Windows.Forms;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// An Enter held down in a text is one key, though NVDA sends it on as fresh presses (docs/axKit/SPEC.md AX-6.4,
/// "A repeat never answers"; measured on the maintainer's computer 2026-12-15: Enter held two seconds in axChatCloud's
/// empty message field said "Nothing to send" about fifty times, and closed the Keyboard shortcuts notice it had
/// opened from the menu). The rule by time (<see cref="HeldKeyRun"/>: within Windows' repeat delay and the margin of
/// the same key's last key-down or key-up; the times measured on the maintainer's computer 2026-12-22 with NVDA running
/// are its cases), what is said once the key is let go (<see cref="HeldKeyRun.Ended"/>; the maintainer's hearing of
/// 2026-12-15: a second sound at the first repeat, and the words cut off by NVDA at every re-sent press), the one
/// function every key reader asks (<c>AnswerKeys.IsRepeat</c>, with <c>AnswerKeys.RepeatTaken</c> where a repeat is
/// taken; internal, reached as <see cref="ControlAreaHoldTests"/> reaches the area's own), fed here as the thread's
/// first message filter feeds it, with the message times and Windows' repeat delay in the test's hand, and a notice's
/// hold until the keys are let go, which NVDA's re-sent key-up does not end.
/// </summary>
[Trait("Holds", "answers")]
public sealed class HeldEnterTests : IDisposable
{
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_CHAR = 0x0102;
    private const long WasDown = 1L << 30;

    /// <summary>Windows' repeat delay in the tests, its default setting (1) and the maintainer's: 500 ms.</summary>
    private const int Delay = 500;

    /// <summary>The window of the rule at <see cref="Delay"/>: the second, larger than the delay and the margin (600 ms).</summary>
    private const int Window = KeyHold.DefaultMs;

    private const int Enter = (int)Keys.Enter;
    private const int Back = (int)Keys.Back;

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

    /// <summary>
    /// Windows' repeat delay from its setting, a quarter of a second a step, and the window of the rule: the larger of
    /// a second and the delay with the margin. At the settings 0 to 2 (the maintainer's is 1) the second; at 3 the delay
    /// and the margin, 1.1 s.
    /// </summary>
    [Fact]
    public void The_window_is_the_larger_of_a_second_and_Windows_repeat_delay_with_the_margin()
    {
        Assert.Equal(100, HeldKeyRun.MarginMs);
        Assert.Equal([250, 500, 750, 1_000], new[] { 0, 1, 2, 3 }.Select(HeldKeyRun.RepeatDelayMs));
        // A setting outside the range Windows gives is read as its nearest end.
        Assert.Equal(250, HeldKeyRun.RepeatDelayMs(-1));
        Assert.Equal(1_000, HeldKeyRun.RepeatDelayMs(7));
        Assert.Equal([1_000, 1_000, 1_000, 1_100], new[] { 0, 1, 2, 3 }.Select(setting => HeldKeyRun.WindowMs(HeldKeyRun.RepeatDelayMs(setting))));
    }

    [Fact]
    public void A_key_down_within_the_window_of_the_one_before_follows_it_and_one_after_does_not()
    {
        Assert.True(HeldKeyRun.Within(1_000, 1_500, Delay));
        Assert.True(HeldKeyRun.Within(1_000, 1_999, Delay));
        Assert.False(HeldKeyRun.Within(1_000, 2_000, Delay));
        Assert.False(HeldKeyRun.Within(1_000, 2_500, Delay));
        // A time before the one noted is no repeat: it reads as weeks later.
        Assert.False(HeldKeyRun.Within(1_000, 900, Delay));

        var run = new HeldKeyRun();
        Assert.False(run.Down(Enter, 10_000, Delay));
        Assert.True(run.Down(Enter, 10_500, Delay));
        Assert.False(run.Down(Enter, 11_600, Delay));
    }

    /// <summary>
    /// At Windows' longest repeat delay (setting 3, 1 s) the delay and the margin are over the second: the keyboard's
    /// first repeat, some 20 ms after the delay as measured, is still the key held, which a second alone would take for
    /// a press; 1.1 s after the key's last key-up it is a press.
    /// </summary>
    [Fact]
    public void At_the_longest_delay_the_window_is_the_delay_and_the_margin()
    {
        var longest = HeldKeyRun.RepeatDelayMs(3);
        Assert.True(HeldKeyRun.Within(1_000, 2_022, longest));
        Assert.True(HeldKeyRun.Within(1_000, 2_099, longest));
        Assert.False(HeldKeyRun.Within(1_000, 2_100, longest));

        var run = new HeldKeyRun();
        Assert.False(run.Down(Back, 50_000, longest));
        run.Up(Back, 50_004);
        Assert.True(run.Down(Back, 51_022, longest));
        run.Up(Back, 51_026);
        Assert.False(run.Down(Back, 52_126, longest));
    }

    /// <summary>
    /// The times measured on the maintainer's computer 2026-12-22, NVDA running, his own finger (tools/KeyProbe):
    /// a held key in a text arrives as fresh presses, none marked, each with its key-up 2 to 17 ms later; the first
    /// repeat 521 ms after the press, the ones after it 19 to 52 ms apart. Every one of them is the key still held; a
    /// press a full second after the last key-up is a press again; Escape between is another key and ends the run.
    /// </summary>
    [Theory]
    [InlineData(Enter)]
    [InlineData(Back)]
    public void The_measured_held_key_is_one_run_and_a_press_a_second_later_is_a_press(int key)
    {
        var run = new HeldKeyRun();
        var time = 300_000;
        Assert.False(run.Down(key, time, Delay));
        run.Up(key, time + 4);
        var gaps = new[] { 521, 19, 52, 35, 34, 21, 49, 33 };
        var ups = new[] { 2, 17, 4, 8, 12, 3, 4, 8 };
        for (var i = 0; i < gaps.Length; i++)
        {
            time += gaps[i];
            Assert.True(run.Down(key, time, Delay), $"the key-down {gaps[i]} ms after the one before");
            run.Up(key, time + ups[i]);
        }

        // Let go: the next press a full second after the last key-up acts.
        var lastUp = time + ups[^1];
        Assert.False(run.Down(key, lastUp + 1_000, Delay));

        // The same key a moment after another key is a press of its own.
        run.OtherKey();
        Assert.False(run.Down(key, lastUp + 1_040, Delay));

        // Another key of the run's kinds is no repeat of this one.
        Assert.False(run.Down(key == Enter ? Back : Enter, lastUp + 1_080, Delay));
    }

    /// <summary>The window runs from the key's last key-up as well as its last key-down: a key-down 1.5 s after the key-down before and 0.7 s after its key-up is the key still held.</summary>
    [Fact]
    public void The_window_runs_from_the_last_key_up_as_well()
    {
        var run = new HeldKeyRun();
        run.Down(Back, 1_000, Delay);
        run.Up(Back, 1_800);
        Assert.True(run.Down(Back, 2_500, Delay));
        // A key-up of another key moves nothing.
        run.Up(Enter, 3_200);
        Assert.False(run.Down(Back, 3_600, Delay));
    }

    /// <summary>Which keys are judged by time in a text: Enter without Ctrl or Alt, Backspace and Delete without Alt; no other.</summary>
    [Fact]
    public void Enter_Backspace_and_Delete_are_judged_by_time_and_no_other_key()
    {
        Assert.True(HeldKeyRun.Judged(Enter, control: false, alt: false));
        Assert.False(HeldKeyRun.Judged(Enter, control: true, alt: false));
        Assert.False(HeldKeyRun.Judged(Enter, control: false, alt: true));
        foreach (var key in new[] { Back, (int)Keys.Delete })
        {
            Assert.True(HeldKeyRun.Judged(key, control: false, alt: false));
            Assert.True(HeldKeyRun.Judged(key, control: true, alt: false));
            Assert.False(HeldKeyRun.Judged(key, control: false, alt: true));
        }

        foreach (var key in new[] { Keys.Escape, Keys.Space, Keys.A, Keys.Down, Keys.Home, Keys.ShiftKey })
        {
            Assert.False(HeldKeyRun.Judged((int)key, control: false, alt: false), key.ToString());
            Assert.False(HeldKeyRun.IsRunKey((int)key), key.ToString());
        }

        Assert.True(HeldKeyRun.Types(Enter, '\r'));
        Assert.True(HeldKeyRun.Types(Enter, '\n'));
        Assert.True(HeldKeyRun.Types(Back, '\b'));
        Assert.True(HeldKeyRun.Types(Back, 127));
        Assert.False(HeldKeyRun.Types(Back, '\r'));
        Assert.False(HeldKeyRun.Types((int)Keys.Delete, 127));
    }

    /// <summary>A key held: twenty Enters 33 ms apart are one run, each judged against the one before; after a pause as long as the window Enter is a press again.</summary>
    [Fact]
    public void A_run_of_Enters_stays_a_run_and_ends_after_the_window()
    {
        var run = new HeldKeyRun();
        var time = 77_000;
        Assert.False(run.Down(Enter, time, Delay));
        for (var i = 1; i < 20; i++)
        {
            time += 33;
            Assert.True(run.Down(Enter, time, Delay));
        }

        time += Window;
        Assert.False(run.Down(Enter, time, Delay));
        time += 33;
        Assert.True(run.Down(Enter, time, Delay));
    }

    /// <summary>The message times wrap around about every 49.7 days, and turn negative as signed numbers after 24.8; the gap is read across both.</summary>
    [Fact]
    public void The_gap_is_read_across_the_wrap_of_the_message_time()
    {
        Assert.True(HeldKeyRun.Within(int.MaxValue - 100, unchecked(int.MaxValue + 400), Delay));
        Assert.True(HeldKeyRun.Within(-200, 300, Delay));
        Assert.True(HeldKeyRun.Within(-1, 0, Delay));
        Assert.False(HeldKeyRun.Within(int.MaxValue - 100, unchecked(int.MaxValue + 1_000), Delay));

        var run = new HeldKeyRun();
        run.Down(Enter, int.MaxValue - 10, Delay);
        Assert.True(run.Down(Enter, unchecked(int.MaxValue + 23), Delay));
    }

    /// <summary>Another key pressed between, or a character typed, ends the run: a held Enter makes nothing but Enters.</summary>
    [Fact]
    public void Another_key_between_ends_the_run()
    {
        var run = new HeldKeyRun();
        run.Down(Enter, 1_000, Delay);
        run.OtherKey();
        Assert.False(run.Down(Enter, 1_100, Delay));
        Assert.True(run.Down(Enter, 1_300, Delay));
    }

    // ---- what is said once the key is let go ----

    /// <summary>
    /// 3a: words the window gave the screen reader after the run's first Enter and no later than the last repeat taken
    /// were cut off by NVDA at that repeat (it cancels its speech at every key press): they are said again, once. The
    /// maintainer held Enter two seconds in the empty message field and heard "Nothing to send" begun and cut off; a
    /// quick second press is the same run of one repeat.
    /// </summary>
    [Fact]
    public void Words_said_during_the_run_are_said_again_once_the_key_is_let_go()
    {
        var run = new HeldKeyRun();
        var time = 10_000;
        EnterAt(run,time);
        var said = time + 5;
        // The keyboard's delay, then the repeats NVDA sends on, each taken in silence.
        for (var i = 0; i < 30; i++)
        {
            Assert.True(EnterAt(run,time += i == 0 ? 500 : 33));
            run.Taken();
        }

        Assert.True(run.Waiting);
        Assert.Equal(AfterHeldEnter.SayAgain, run.Ended(time + HeldKeyRun.AfterMs, said, noticeShows: false));
        // Once for a run.
        Assert.False(run.Waiting);
        Assert.Equal(AfterHeldEnter.Nothing, run.Ended(time + (2 * HeldKeyRun.AfterMs), said, noticeShows: false));

        // A single quick second press, with a notice showing: the words come first. Words at the very moment of the
        // repeat, and at the very moment of the first Enter, were cut too.
        run.OtherKey();
        EnterAt(run,20_000);
        Assert.True(EnterAt(run,20_300));
        run.Taken();
        Assert.Equal(AfterHeldEnter.SayAgain, run.Ended(20_300 + HeldKeyRun.AfterMs, 20_300, noticeShows: true));
        run.OtherKey();
        EnterAt(run,30_000);
        EnterAt(run,30_300);
        run.Taken();
        Assert.Equal(AfterHeldEnter.SayAgain, run.Ended(30_300 + HeldKeyRun.AfterMs, 30_000, noticeShows: false));
    }

    /// <summary>3b: words given after the last repeat taken were not cut off (a reply that came while the key was down, the words said again a moment ago): nothing is said again.</summary>
    [Fact]
    public void Words_said_after_the_last_repeat_are_not_said_again()
    {
        var run = new HeldKeyRun();
        EnterAt(run,1_000);
        EnterAt(run,1_500);
        run.Taken();
        Assert.Equal(AfterHeldEnter.Nothing, run.Ended(1_500 + HeldKeyRun.AfterMs, 1_501, noticeShows: false));
        EnterAt(run,1_900);
        run.Taken();
        Assert.Equal(AfterHeldEnter.Nothing, run.Ended(1_900 + HeldKeyRun.AfterMs, 1_900 + HeldKeyRun.AfterMs, noticeShows: true));
    }

    /// <summary>
    /// 3c: nothing said since the run began (the words before it are the window's older ones, or there were none):
    /// with a notice showing, the notice reads its text; anywhere else the refused sound once, so that a quick second
    /// press on something that says nothing is not taken in silence.
    /// </summary>
    [Fact]
    public void With_nothing_said_since_the_run_began_a_notice_reads_its_text_and_elsewhere_the_refused_sound_plays()
    {
        var run = new HeldKeyRun();
        EnterAt(run,1_000);
        EnterAt(run,1_500);
        run.Taken();
        Assert.Equal(AfterHeldEnter.ReadNotice, run.Ended(1_500 + HeldKeyRun.AfterMs, 999, noticeShows: true));

        EnterAt(run,1_900);
        run.Taken();
        Assert.Equal(AfterHeldEnter.Refused, run.Ended(1_900 + HeldKeyRun.AfterMs, 999, noticeShows: false));

        EnterAt(run,2_300);
        run.Taken();
        Assert.Equal(AfterHeldEnter.Refused, run.Ended(2_300 + HeldKeyRun.AfterMs, null, noticeShows: false));

        // Words said weeks before read as before the run, not after its last repeat.
        EnterAt(run,2_700);
        run.Taken();
        Assert.Equal(AfterHeldEnter.Refused, run.Ended(2_700 + HeldKeyRun.AfterMs, 1_000 - (20 * 24 * 3_600_000), noticeShows: false));
    }

    /// <summary>The times are read across the wrap of the clock, as the gap between two Enters is.</summary>
    [Fact]
    public void What_is_said_is_read_across_the_wrap_of_the_clock()
    {
        var run = new HeldKeyRun();
        var first = int.MaxValue - 100;
        var repeat = unchecked(first + 400);
        var now = unchecked(repeat + HeldKeyRun.AfterMs);
        foreach (var (said, after) in new (int, AfterHeldEnter)[] { (first + 10, AfterHeldEnter.SayAgain), (unchecked(repeat + 10), AfterHeldEnter.Nothing), (first - 10, AfterHeldEnter.Refused) })
        {
            run.OtherKey();
            EnterAt(run,first);
            Assert.True(EnterAt(run,repeat));
            run.Taken();
            Assert.Equal(after, run.Ended(now, said, noticeShows: false));
        }
    }

    /// <summary>
    /// 4: another key, a typed character, or a fresh Enter after the run ended: the user has moved on, and nothing is
    /// said for the run. An Enter that follows keeps the wait; a run where no repeat was taken (a document's own
    /// Enters) says nothing.
    /// </summary>
    [Fact]
    public void Another_key_or_a_fresh_Enter_ends_the_wait_and_nothing_is_said()
    {
        var run = new HeldKeyRun();
        EnterAt(run,1_000);
        EnterAt(run,1_500);
        run.Taken();
        Assert.True(run.Waiting);
        run.OtherKey();
        Assert.False(run.Waiting);
        Assert.Equal(AfterHeldEnter.Nothing, run.Ended(1_500 + HeldKeyRun.AfterMs, 1_000, noticeShows: true));

        EnterAt(run,5_000);
        EnterAt(run,5_500);
        run.Taken();
        Assert.True(EnterAt(run,5_533));
        Assert.True(run.Waiting);
        Assert.False(EnterAt(run,5_533 + KeyHold.DefaultMs));
        Assert.False(run.Waiting);
        Assert.Equal(AfterHeldEnter.Nothing, run.Ended(6_533 + HeldKeyRun.AfterMs, 5_000, noticeShows: false));

        EnterAt(run,9_000);
        EnterAt(run,9_500);
        Assert.False(run.Waiting);
        Assert.Equal(AfterHeldEnter.Nothing, run.Ended(9_500 + HeldKeyRun.AfterMs, null, noticeShows: false));
    }

    // ---- AnswerKeys.IsRepeat ----

    /// <summary>In a text two unmarked Enters half a second apart are one key held; a second and a half apart, two presses.</summary>
    [Fact]
    public void In_a_text_an_unmarked_Enter_within_the_window_of_the_one_before_is_a_repeat()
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
            RepeatTaken(second);
            Assert.False(Waiting(), control.GetType().Name);
        }
    }

    /// <summary>A marked repeat is a repeat anywhere, as before, whatever its time, and gets nothing new: no sound, and nothing said once the key is let go.</summary>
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

        // In a text, half a second after an Enter: a repeat both by its bit and by its time, and nothing waits.
        Note(Down(text, Keys.Enter), _time += 5_000);
        var marked = Down(text, Keys.Enter, repeat: true);
        Note(marked, _time += 500);
        Assert.True(IsRepeat(marked));
        RepeatTaken(marked);
        Assert.False(Waiting());
    }

    /// <summary>
    /// An unmarked Enter key-down taken by its time alone, where it is taken, starts the wait for the key to be let go
    /// (told twice, the same as once); its character changes nothing; NVDA's further repeats keep the wait; another
    /// key, a typed character or a fresh Enter ends it, and nothing is said for the run (4).
    /// </summary>
    [Fact]
    public void A_repeat_by_time_waits_for_the_key_to_be_let_go_until_another_key_or_a_fresh_Enter()
    {
        var text = Parked(new TextBox());
        Note(Down(text, Keys.Enter), _time += 5_000);

        var second = Down(text, Keys.Enter);
        Note(second, _time += 500);
        Assert.False(Waiting());
        RepeatTaken(second);
        RepeatTaken(second);
        Assert.True(Waiting());
        var character = Char(text, '\r');
        Note(character, _time);
        Assert.True(IsRepeat(character));
        RepeatTaken(character);
        Assert.True(Waiting());

        // NVDA's next re-sent Enter, a key up before it.
        Note(Message.Create(text.Handle, 0x0101, (nint)(int)Keys.Enter, unchecked((nint)(0xC0000000 | 1))), _time += 10);
        var third = Down(text, Keys.Enter);
        Note(third, _time += 23);
        Assert.True(Waiting());
        RepeatTaken(third);

        // Another key: the user has moved on.
        Note(Down(text, Keys.A), _time += 100);
        Assert.False(Waiting());

        // A typed character with no key-down of its own.
        Note(Down(text, Keys.Enter), _time += 5_000);
        var again = Down(text, Keys.Enter);
        Note(again, _time += 300);
        RepeatTaken(again);
        Assert.True(Waiting());
        Note(Char(text, '1'), _time += 50);
        Assert.False(Waiting());

        // A fresh Enter after the run ended.
        Note(Down(text, Keys.Enter), _time += 5_000);
        var held = Down(text, Keys.Enter);
        Note(held, _time += 300);
        RepeatTaken(held);
        Assert.True(Waiting());
        var fresh = Down(text, Keys.Enter);
        Note(fresh, _time += 1_000);
        Assert.False(IsRepeat(fresh));
        Assert.False(Waiting());
        RepeatTaken(fresh);
        Assert.False(Waiting());
    }

    /// <summary>
    /// A key other than Enter, Backspace and Delete is never a repeat by its time; and the key-down of another key, a modifier's too, or a typed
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
    /// which closed the notice. Judged by time it is the key still held and answers nothing, with no sound (the
    /// maintainer's hearing of 2026-12-15: a second sound at the first repeat was ours), and the run waits for the key
    /// to be let go to say what it cut off; an Enter a second and more after the last one answers, and ends the wait.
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
        Assert.Equal(0, heard);
        Assert.True(Waiting());
        now += 500;
        PressNoted(panel.Body, Keys.Enter, _time += 33);
        // Shift going down by the time the message is read does not take the Enter out of its run (NVDA itself sends
        // on plain Enter alone; a Shift key-down of its own would end the run).
        PressNoted(panel.Body, Keys.Shift | Keys.Enter, _time += 33);
        Assert.Empty(chosen);
        Assert.Equal(0, heard);
        Assert.True(Waiting());

        // A second and a half after the last Enter, Enter answers.
        now += 1_500;
        PressNoted(panel.Body, Keys.Enter, _time += 1_500);
        Assert.Equal(["&Close"], chosen);
        Assert.Equal(0, heard);
        Assert.False(Waiting());
    }

    /// <summary>
    /// The fault as measured 2026-12-22 (axTask's script 35 with NVDA, and the maintainer's own finger): Enter held on an
    /// item opens its form, and NVDA sends each repeat on in the form's text as a press and a release; Escape pressed
    /// while Enter is held came 0.7 ms after such a key-up, when nothing says Enter is down. That key-up may be NVDA's,
    /// so the notice's hold until the keys are let go counts Enter as let go only once Windows' repeat delay and the
    /// margin have passed since it with no new key-down: the Escape is refused and heard. A user who lets go and presses
    /// Escape after that time is answered at once.
    /// </summary>
    [Fact]
    public void A_key_up_NVDA_sent_does_not_end_the_hold_until_the_keys_are_let_go()
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        // The list's Enter opens the notice, the key still down.
        var list = Parked(new ListBox());
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true));

        // NVDA's repeats in the notice's text: a press, and its release a few milliseconds later.
        now += 100;
        PressNoted(panel.Body, Keys.Enter, _time += 100);
        ResentRelease(panel.Body, down, ref now, ref _time, 4);
        down.Add(Keys.Enter);
        now += 31;
        PressNoted(panel.Body, Keys.Enter, _time += 31);
        ResentRelease(panel.Body, down, ref now, ref _time, 4);
        var lastUp = now;
        var capLeft = KeyHold.DefaultMs - (int)(lastUp - 100_000L);
        Assert.Empty(chosen);
        Assert.Equal(0, heard);

        // Escape 0.7 ms after the key-up: refused, and heard.
        now += 1;
        PressNoted(panel.Body, Keys.Escape, _time += 1);
        Assert.Empty(chosen);
        Assert.Equal(1, heard);

        // Still held a moment before the window has passed (or the moment of a timed hold, whichever ends first).
        var window = LetGoAfterMs();
        now = lastUp + Math.Min(window, capLeft) - 1;
        PressNoted(panel.Body, Keys.Escape, _time += 300);
        Assert.Empty(chosen);
        Assert.Equal(2, heard);

        // Once it has passed with no new key-down of Enter, Escape closes the notice at once.
        now = lastUp + window;
        PressNoted(panel.Body, Keys.Escape, _time += 300);
        Assert.Equal(["&Close"], chosen);
        Assert.Equal(2, heard);
    }

    /// <summary>
    /// A key whose last key-down went to no text (the list's Enter that opened the notice) is let go at its key-up, as
    /// before: Escape answers at once. One whose last key-down went to the notice's text, marked or not, may have
    /// NVDA's key-up (its first key-down sent on after one it let through comes marked, since Windows still reads the
    /// key down): it is waited for until the time of the repeat rule has passed, or the moment from the notice's
    /// showing, whichever comes first; without NVDA that is a key held past the repeat delay, so at most the rest of
    /// that moment.
    /// </summary>
    [Fact]
    public void A_key_pressed_outside_a_text_is_let_go_at_its_key_up_and_one_marked_in_a_text_by_the_time()
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);
        var notice = Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true);

        // A repeat with bit 30 in the notice's text, then the key-up: Escape held until the moment from the showing ends.
        var list = Parked(new ListBox());
        var shown = now;
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, notice);
        now += 600;
        Note(Down(panel.Body, Keys.Enter, repeat: true), _time += 600);
        KeyMessages.Press(panel.Body, Keys.Enter, repeat: true);
        down.Clear();
        KeyMessages.Release(panel.Body, Keys.Enter);
        now += 1;
        PressNoted(panel.Body, Keys.Escape, _time += 1);
        Assert.Empty(chosen);
        Assert.Equal(1, heard);
        now = shown + KeyHold.DefaultMs;
        PressNoted(panel.Body, Keys.Escape, _time += 400);
        Assert.Equal(["&Close"], chosen);
        Assert.Equal(1, heard);

        // The list's Enter alone, let go before any repeat: Escape at once.
        heard = 0;
        chosen.Clear();
        down.Add(Keys.Enter);
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, notice);
        now += 80;
        down.Clear();
        KeyMessages.Release(panel.Body, Keys.Enter);
        now += 1;
        PressNoted(panel.Body, Keys.Escape, _time += 81);
        Assert.Equal(["&Close"], chosen);
        Assert.Equal(0, heard);
    }

    /// <summary>
    /// The second reader's path: Enter held in a text opens a notice of the user's whose focus is on a button; NVDA's
    /// key-up of the press leaves the key up in Windows' reading, so the keyboard's first repeat, about 521 ms later,
    /// reaches the button with no bit 30, where nothing judges a repeat by time. It is still the key held: no answer
    /// and no sound, and the time after the key-up starts again.
    /// </summary>
    [Fact]
    public void A_key_down_after_a_key_up_NVDA_sent_is_no_press_on_a_button_of_the_notice()
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        // The Enter in a text opens the notice, NVDA sends it on as a press and its release.
        var text = Parked(new TextBox());
        Note(Down(text, Keys.Enter), _time += 5_000);
        Show(panel, Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true));
        ResentRelease(panel.Body, down, ref now, ref _time, 4);

        // The keyboard's first repeat reaches the notice's button unmarked: nothing is chosen, nothing is heard.
        var button = (Button)panel.DefaultButton!;
        down.Add(Keys.Enter);
        now += 517;
        PressNoted(button, Keys.Enter, _time += 517);
        Assert.Empty(chosen);
        Assert.Equal(0, heard);
    }

    /// <summary>
    /// axTask's script 35 with NVDA (2026-12-22) and its step <c>held resent</c> on the run's own desktop: Enter held on
    /// an item opens its form, and a key-up comes after the list's key-down, where nothing says it may be NVDA's, so the
    /// hold until the keys are let go let Enter go there; the key-downs of Enter that kept coming in the form's text, each
    /// with NVDA's key-up, were then repeats of a key no longer waited for, and Escape pressed 0.7 ms after the last
    /// key-up closed the form. A key-down of the key within the repeat rule's time of the key-up that let it go is the
    /// key still held: it is waited for again, within the moment the notice's hold has at most, and Escape is refused and
    /// heard.
    /// </summary>
    [Fact]
    public void A_key_down_within_the_time_of_the_key_up_that_let_the_key_go_waits_for_the_key_again()
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        // The list's Enter opens the notice; a key-up 8 ms later, which lets the key go.
        var list = Parked(new ListBox());
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true));
        ResentRelease(panel.Body, down, ref now, ref _time, 8);

        // The key-downs that keep coming in the notice's text, unmarked, each with its key-up.
        for (var repeat = 0; repeat < 2; repeat++)
        {
            down.Add(Keys.Enter);
            now += 92;
            PressNoted(panel.Body, Keys.Enter, _time += 92);
            ResentRelease(panel.Body, down, ref now, ref _time, 8);
        }

        Assert.Empty(chosen);
        Assert.Equal(0, heard);

        // Escape just after the last key-up: refused, and heard.
        now += 1;
        PressNoted(panel.Body, Keys.Escape, _time += 1);
        Assert.Empty(chosen);
        Assert.Equal(1, heard);

        // The hold is never made longer than the moment from the notice's showing: Escape then closes it.
        now = 100_000L + KeyHold.DefaultMs;
        PressNoted(panel.Body, Keys.Escape, _time += 1_000);
        Assert.Equal(["&Close"], chosen);
    }

    /// <summary>
    /// A key let go and pressed again at once on a button of the notice is a fresh press, as the maintainer decided
    /// (2026-12-02): nothing on a button says a key-up was NVDA's, so only a key-down NVDA may have sent on in a text
    /// waits for the key again.
    /// </summary>
    [Fact]
    public void A_key_let_go_and_pressed_again_on_a_button_answers_at_once()
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        var list = Parked(new ListBox());
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true));
        ResentRelease(panel.Body, down, ref now, ref _time, 80);
        down.Add(Keys.Enter);
        now += 120;
        PressNoted((Control)panel.DefaultButton!, Keys.Enter, _time += 120);
        Assert.Equal(["&Close"], chosen);
        Assert.Equal(0, heard);
    }

    /// <summary>
    /// The same with the first key-down sent on in the text marked as a repeat (NVDA's first press after one it let
    /// through, while Windows still read the key down), its key-up letting the key go: the next key-down within the time
    /// waits for the key again. Enter or Space pressed then answers nothing either.
    /// </summary>
    [Theory]
    [InlineData(Keys.Escape)]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Space)]
    public void A_marked_key_down_and_its_key_up_followed_by_more_key_downs_is_the_key_still_held(Keys pressed)
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        var list = Parked(new ListBox());
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true));

        // A marked key-down in the text and its key-up: the key is let go.
        now += 100;
        Note(Down(panel.Body, Keys.Enter, repeat: true), _time += 100);
        KeyMessages.Press(panel.Body, Keys.Enter, repeat: true);
        ResentRelease(panel.Body, down, ref now, ref _time, 8);

        // An unmarked key-down 92 ms later, with its key-up: the key still held.
        down.Add(Keys.Enter);
        now += 92;
        PressNoted(panel.Body, Keys.Enter, _time += 92);
        ResentRelease(panel.Body, down, ref now, ref _time, 8);

        // A key pressed 0.7 ms later, Escape in the text, Enter and Space on the default button, where nothing judges a
        // repeat by time: nothing is chosen. Escape and Space are heard as held; Enter is the key still held, taken
        // with no sound.
        now += 1;
        PressNoted(pressed == Keys.Escape ? panel.Body : (Control)panel.DefaultButton!, pressed, _time += 1);
        Assert.Empty(chosen);
        Assert.Equal(pressed == Keys.Enter ? 0 : 1, heard);
    }

    /// <summary>
    /// The second reader's gap of 2026-12-22: Enter on a list opens a form the user asked for; about 521 ms later NVDA
    /// sends the first repeat on in the form's text marked (Windows still reads the key down), and its key-up follows a
    /// few milliseconds later. That key-up may be NVDA's: a key pressed before the next key-down, Escape in the text or
    /// Enter on the default button, answers nothing.
    /// </summary>
    [Theory]
    [InlineData(Keys.Escape)]
    [InlineData(Keys.Enter)]
    public void A_key_pressed_after_the_key_up_of_a_marked_key_down_in_a_text_answers_nothing(Keys pressed)
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        var list = Parked(new ListBox());
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true));
        now += 521;
        Note(Down(panel.Body, Keys.Enter, repeat: true), _time += 521);
        KeyMessages.Press(panel.Body, Keys.Enter, repeat: true);
        ResentRelease(panel.Body, down, ref now, ref _time, 8);

        // 10 ms after the key-up, before the next key-down would come.
        now += 10;
        PressNoted(pressed == Keys.Escape ? panel.Body : (Control)panel.DefaultButton!, pressed, _time += 10);
        Assert.Empty(chosen);
        // Escape is heard as held; Enter is the key still held, taken with no sound.
        Assert.Equal(pressed == Keys.Escape ? 1 : 0, heard);
    }

    /// <summary>
    /// The cap for Enter (the third reading of 2026-12-22): Enter held on a list into the form for about 900 ms, its
    /// last key-down in the form's text (marked without NVDA, unmarked with it), then let go: that key-up may be NVDA's,
    /// so Enter on the form's button just before the moment from the notice's showing ends is the key still held, taken
    /// with no sound. Once that moment has passed, with nothing between that asked the hold (a Tab), Enter on the button
    /// answers.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Enter_on_a_button_answers_once_the_moment_from_the_showing_has_passed(bool marked)
    {
        var now = 100_000L;
        var heard = 0;
        var chosen = new List<string>();
        var down = new HashSet<Keys> { Keys.Enter };
        var panel = new OverlayPanel(() => now, () => heard++, () => [.. down]);
        panel.Chosen += choice => chosen.Add(choice.Text);
        _window.Controls.Add(panel);

        var list = Parked(new ListBox());
        var shown = now;
        Note(Down(list, Keys.Enter), _time += 5_000);
        Show(panel, Notice.AsShown(Notice.Plain("Fields of Apples", "Title: Apples.").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true));
        now += 900;
        Note(Down(panel.Body, Keys.Enter, repeat: marked), _time += 900);
        KeyMessages.Press(panel.Body, Keys.Enter, repeat: marked);
        ResentRelease(panel.Body, down, ref now, ref _time, 5);

        // Just before the moment ends: the key still held.
        var button = (Control)panel.DefaultButton!;
        now = shown + KeyHold.DefaultMs - 50;
        PressNoted(button, Keys.Enter, _time += 45);
        Assert.Empty(chosen);
        Assert.Equal(0, heard);

        // Past it, nothing having asked the hold since: Enter answers.
        now = shown + 1_100;
        PressNoted(button, Keys.Enter, _time += 150);
        Assert.Equal(["&Close"], chosen);
        Assert.Equal(0, heard);
    }

    /// <summary>NVDA's release of a key it sent on: the key up in the keyboard's reading, its key-up noted and delivered, <paramref name="after"/> ms after the press.</summary>
    private static void ResentRelease(Control control, HashSet<Keys> down, ref long now, ref int time, int after)
    {
        now += after;
        time += after;
        down.Remove(Keys.Enter);
        Note(Up(control, Keys.Enter), time);
        KeyMessages.Release(control, Keys.Enter);
    }

    /// <summary>
    /// Backspace and Delete in a text, as NVDA sends them on when held (measured 2026-12-22): a key-down 521 ms after
    /// the press, its key-up between, is the key still held, and so are the ones after it; a press a second after the
    /// last key-up acts; in a list nothing is judged by time. Backspace's character goes with its key. Only an Enter's
    /// repeat starts the wait to say what it cut off.
    /// </summary>
    [Fact]
    public void In_a_text_an_unmarked_Backspace_or_Delete_within_the_window_is_a_repeat()
    {
        var text = Parked(new TextBox());
        var list = Parked(new ListBox());
        foreach (var key in new[] { Keys.Back, Keys.Delete })
        {
            var press = Down(text, key);
            Note(press, _time += 5_000);
            Assert.False(IsRepeat(press));
            Note(Up(text, key), _time += 4);
            var first = Down(text, key);
            Note(first, _time += 517);
            Assert.True(IsRepeat(first), key.ToString());
            Note(Up(text, key), _time += 4);
            var next = Down(text, key);
            Note(next, _time += 31);
            Assert.True(IsRepeat(next), key.ToString());

            var again = Down(text, key);
            Note(again, _time += 1_000);
            Assert.False(IsRepeat(again), key.ToString());

            Note(Down(list, key), _time += 5_000);
            var inList = Down(list, key);
            Note(inList, _time += 100);
            Assert.False(IsRepeat(inList), key.ToString());
        }

        Note(Down(text, Keys.Back), _time += 5_000);
        var held = Down(text, Keys.Back);
        Note(held, _time += 40);
        var character = Char(text, '\b');
        Note(character, _time);
        Assert.True(IsRepeat(character));
        RepeatTaken(held);
        Assert.False(Waiting());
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

    /// <summary>The question area's field (the user's own words): an Enter still held sends nothing and makes no sound, and waits for the key to be let go; one after a second sends.</summary>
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
        Assert.Equal(0, heard);
        Assert.True(Waiting());
        PressNoted(field, Keys.Enter, _time += 1_000);
        Assert.Equal(["a", "a"], entered);
        Assert.Equal(0, heard);
        Assert.False(Waiting());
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

    private static Message Up(Control control, Keys key) =>
        Message.Create(control.Handle, WM_KEYUP, (nint)(int)key, unchecked((nint)(0xC0000000 | 1)));

    private static Message Char(Control control, char character) => Message.Create(control.Handle, WM_CHAR, character, 1);

    /// <summary>An Enter key-down of <paramref name="run"/> at <paramref name="time"/>, at the tests' repeat delay.</summary>
    private static bool EnterAt(HeldKeyRun run, int time) => run.Down(Enter, time, Delay);

    private static readonly Type AnswerKeysType = typeof(OverlayPanel).Assembly.GetType("AxKit.Forms.AnswerKeys", throwOnError: true)!;

    /// <summary>A key message noted as the thread's first filter notes it, at <paramref name="time"/> and the tests' repeat delay.</summary>
    private static void Note(Message message, int time) =>
        AnswerKeysType.GetMethod("Note", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [message, time, Delay]);

    /// <summary>How long after a key-up that may be NVDA's a notice counts its key as let go, at Windows' repeat delay as this computer has it.</summary>
    private static int LetGoAfterMs() =>
        (int)AnswerKeysType.GetProperty("LetGoAfterMs", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;

    private static bool IsRepeat(Message message) =>
        (bool)AnswerKeysType.GetMethod("IsRepeat", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, [message])!;

    private static void RepeatTaken(Message message) =>
        AnswerKeysType.GetMethod("RepeatTaken", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, [message]);

    /// <summary>Whether a repeat of the thread's run was taken and the run waits for the key to be let go.</summary>
    private static bool Waiting() =>
        (bool)AnswerKeysType.GetProperty("WaitingForHeldEnter", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
}

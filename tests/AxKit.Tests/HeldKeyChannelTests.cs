using System.Windows.Forms;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The automation channel's side of a key held down and of a key that did not arrive (docs/axKit/automation.md
/// sections 2 and 3): the messages of a held key read as a keyboard's (the first key-down a press, every later one a
/// repeat by the one rule, <c>AnswerKeys.IsRepeat</c>, and the key-up marked as one), the count of key-downs that
/// leaves out the modifiers and typed characters, an answer that gives the count and never which keys, and the line a
/// notice's hold until the keys are let go writes, with how many keys and never which.
/// </summary>
[Trait("Holds", "answers")]
public sealed class HeldKeyChannelTests
{
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_CHAR = 0x0102;
    private const int WM_SYSKEYDOWN = 0x0104;

    [Fact]
    public void A_held_key_s_first_key_down_is_a_press_and_every_later_one_a_repeat()
    {
        var press = Message.Create(0, WM_KEYDOWN, (nint)Keys.Down, HeldKeyParameter(repeat: false, up: false));
        var repeat = Message.Create(0, WM_KEYDOWN, (nint)Keys.Down, HeldKeyParameter(repeat: true, up: false));
        Assert.False(IsRepeat(press));
        Assert.True(IsRepeat(repeat));

        // A repeat count of 1 and the scan code the filter knows a held key by, never the plain keys' marker.
        var parameter = HeldKeyParameter(repeat: true, up: false).ToInt64();
        Assert.Equal(1, parameter & 0xFFFF);
        Assert.Equal(0x7E, (parameter >> 16) & 0xFF);

        // The key-up: the key was down before (bit 30) and goes up (bit 31), as a keyboard's is.
        var up = HeldKeyParameter(repeat: false, up: true).ToInt64();
        Assert.NotEqual(0, up & (1L << 30));
        Assert.NotEqual(0, up & (1L << 31));
        Assert.Equal(0, HeldKeyParameter(repeat: false, up: false).ToInt64() & (3L << 30));
    }

    // The channel and the one rule of a repeat are internal to the window pieces: reached as HeldEnterTests reaches them.
    private static readonly System.Reflection.Assembly Forms = typeof(OverlayPanel).Assembly;

    private static nint HeldKeyParameter(bool repeat, bool up) =>
        (nint)Forms.GetType("AxKit.Forms.AutomationChannel", throwOnError: true)!
            .GetMethod("HeldKeyParameter", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(null, [repeat, up])!;

    private static bool IsRepeat(Message message) =>
        (bool)Forms.GetType("AxKit.Forms.AnswerKeys", throwOnError: true)!
            .GetMethod("IsRepeat", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)!
            .Invoke(null, [message])!;

    [Theory]
    [InlineData(WM_KEYDOWN, Keys.Down, true)]
    [InlineData(WM_KEYDOWN, Keys.Enter, true)]
    [InlineData(WM_KEYDOWN, Keys.F1, true)]
    [InlineData(WM_SYSKEYDOWN, Keys.F, true)]
    [InlineData(WM_KEYDOWN, Keys.ShiftKey, false)]
    [InlineData(WM_KEYDOWN, Keys.ControlKey, false)]
    [InlineData(WM_SYSKEYDOWN, Keys.Menu, false)]
    [InlineData(WM_KEYDOWN, Keys.LShiftKey, false)]
    [InlineData(WM_KEYDOWN, Keys.RMenu, false)]
    [InlineData(WM_KEYDOWN, Keys.LWin, false)]
    [InlineData(WM_KEYDOWN, Keys.Packet, false)]
    [InlineData(WM_KEYUP, Keys.Down, false)]
    [InlineData(WM_CHAR, Keys.A, false)]
    public void The_count_of_key_downs_takes_a_key_s_press_and_its_repeats_and_no_modifier_or_typed_character(int message, Keys key, bool counted)
    {
        Assert.Equal(counted, MessageCount.CountsAsKeyDown(message, (nint)key));
    }

    [Fact]
    public void The_channel_answers_the_count_alone_and_the_hold_s_line_says_how_many_keys()
    {
        Assert.Equal("A notice the user opened waits for 1 key down as it was shown to be let go", OverlayPanel.LetGoLine(1));
        Assert.Equal("A notice the user opened waits for 2 keys down as it was shown to be let go", OverlayPanel.LetGoLine(2));

        var channel = Source("AutomationChannel.cs");
        Assert.Contains("\"keydowns\" => new { taken = MessageCount.KeyDowns },", channel, StringComparison.Ordinal);
        var panel = Source("OverlayPanel.cs");
        Assert.Contains("Log.Info(LetGoLine(_waitingFor.Count));", panel, StringComparison.Ordinal);
        // On the run's desktop the window's reading of the keyboard holds the run's keys alone, written anew at every key
        // the channel posts; and a client that leaves lets go every key it held.
        Assert.Contains("state[key] &= 0x7F;", channel, StringComparison.Ordinal);
        Assert.Contains("SetModifiers(System.Windows.Forms.Keys.None, _held);", channel, StringComparison.Ordinal);
        var converse = channel[channel.IndexOf("private void Converse(", StringComparison.Ordinal)..];
        converse = converse[..converse.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var loop = converse.IndexOf("while (UserPipe.ReadLine(reader)", StringComparison.Ordinal);
        var finallyAt = converse.IndexOf("finally", loop, StringComparison.Ordinal);
        Assert.True(loop >= 0 && finallyAt > loop && converse.IndexOf("_form.Invoke(new Action(LetGoHeld));", StringComparison.Ordinal) > finallyAt, "Converse lets the held keys go in the finally around its read loop, however the client left");
        // The state is written only for a key message the channel posted itself, never for one known by its scan code
        // alone: with NVDA a real key may share a marker's scan code.
        var filter = channel[channel.IndexOf("public bool PreFilterMessage(ref Message m)", StringComparison.Ordinal)..];
        filter = filter[..filter.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.True(filter.IndexOf("!TakePosted(m)", StringComparison.Ordinal) is var taken and >= 0 && taken < filter.IndexOf("SetModifiers(", StringComparison.Ordinal), "the filter asks whether the channel posted the message before it writes the state");
        Assert.Equal(0, channel.Split("PostMessage(Focused(), WM_KEY", StringSplitOptions.None).Length - 1);
        Assert.Equal(0, channel.Split("PostMessage(target, alt", StringSplitOptions.None).Length - 1);
        // The thread's first filter counts them: no second counter of messages.
        Assert.Equal(1, Source("UserKeyMoment.cs").Split("Application.AddMessageFilter(", StringSplitOptions.None).Length - 1);
    }

    private static string Source(string file) =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", file)).ReplaceLineEndings("\n");
}

using KeyProbe;

namespace AxKit.Tests;

/// <summary>
/// The key probe's summary (tools\KeyProbe, ProbeSummary.cs), worked out from made-up lines: a key held with bit 30;
/// a key held as fresh presses with ups between, the async state up or still down in the gaps; a raw break before the
/// release; Escape pressed while Enter is held. And the lines themselves: nothing typed is written. No window is started.
/// </summary>
public sealed class KeyProbeSummaryTests
{
    private const int Backspace = ProbeLines.VkBackspace;
    private const int Enter = ProbeLines.VkEnter;
    private const int Escape = ProbeLines.VkEscape;
    private const long Keyboard = 0x1A2B;

    [Fact]
    public void A_key_held_with_bit_30_has_no_gap_and_no_early_break()
    {
        var lines = new List<string> { ProbeLines.Async(0, Backspace, false), ProbeLines.Async(99, Backspace, true) };
        for (var i = 0; i < 11; i++)
        {
            var ms = 100 + i * 33;
            lines.Add(ProbeLines.Raw(ms - 1, Backspace, false, 0x0E, 0, Keyboard, 0, 0));
            lines.Add(Down(ms, Backspace, bit30: i > 0, asyncDown: true));
        }

        lines.Add(ProbeLines.Raw(499, Backspace, true, 0x0E, 1, Keyboard, 0, 0));
        lines.Add(ProbeLines.Async(499, Backspace, false));
        lines.Add(Up(500, Backspace, asyncDown: false));

        var key = ProbeSummary.Held(ProbeLines.Read(lines), Backspace, "Backspace");

        Assert.Equal(11, key.KeyDowns);
        Assert.Equal(10, key.WithBit30);
        Assert.Equal(0, key.KeyUpsBeforeLast);
        Assert.Equal(0, key.Gaps);
        Assert.False(key.AsyncEverUp);
        Assert.Equal(11, key.RawMakes);
        Assert.Equal(1, key.RawBreaks);
        Assert.Equal(11, key.DeviceMakes);
        Assert.Equal(0, key.BreaksBeforeRelease);
    }

    [Fact]
    public void A_key_held_as_fresh_presses_with_the_async_state_up_between_reads_up_in_every_gap()
    {
        var lines = new List<string> { ProbeLines.Async(0, Enter, false) };
        for (var i = 0; i < 5; i++)
        {
            var ms = 100 + i * 33;
            lines.Add(ProbeLines.Async(ms - 1, Enter, true));
            lines.Add(Down(ms, Enter, bit30: false, asyncDown: true));
            lines.Add(ProbeLines.Async(ms + 3, Enter, false));
            lines.Add(Up(ms + 5, Enter, asyncDown: false));
        }

        var key = ProbeSummary.Held(ProbeLines.Read(lines), Enter, "Enter");

        Assert.Equal(5, key.KeyDowns);
        Assert.Equal(0, key.WithBit30);
        Assert.Equal(4, key.KeyUpsBeforeLast);
        Assert.Equal(4, key.Gaps);
        Assert.Equal(4, key.GapsAsyncUp);
        Assert.True(key.AsyncEverUp);
    }

    [Fact]
    public void A_key_held_as_fresh_presses_with_the_async_state_down_throughout_never_reads_up()
    {
        // The case a mend by the keyboard's state needs: the messages go up and down, the key itself stays down.
        var lines = new List<string> { ProbeLines.Async(0, Enter, false), ProbeLines.Async(99, Enter, true) };
        for (var i = 0; i < 5; i++)
        {
            var ms = 100 + i * 33;
            lines.Add(Down(ms, Enter, bit30: false, asyncDown: true));
            lines.Add(Up(ms + 5, Enter, asyncDown: i != 4));
        }

        lines.Add(ProbeLines.Async(240, Enter, false));

        var key = ProbeSummary.Held(ProbeLines.Read(lines), Enter, "Enter");

        Assert.Equal(4, key.KeyUpsBeforeLast);
        Assert.Equal(4, key.Gaps);
        Assert.Equal(0, key.GapsAsyncUp);
        Assert.False(key.AsyncEverUp);
    }

    [Fact]
    public void The_release_the_sampler_sees_before_the_last_key_up_is_not_an_up_inside_the_hold()
    {
        var lines = new List<string>
        {
            ProbeLines.Async(0, Backspace, false),
            ProbeLines.Async(99, Backspace, true),
            Down(100, Backspace, bit30: false, asyncDown: true),
            Down(133, Backspace, bit30: true, asyncDown: true),
            ProbeLines.Async(160, Backspace, false),
            Up(162, Backspace, asyncDown: false),
        };

        var key = ProbeSummary.Held(ProbeLines.Read(lines), Backspace, "Backspace");

        Assert.False(key.AsyncEverUp);
    }

    [Fact]
    public void A_raw_break_from_a_program_before_the_keyboard_s_release_is_counted()
    {
        var lines = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            var ms = 100 + i * 33;
            lines.Add(ProbeLines.Raw(ms, Backspace, false, 0x0E, 0, Keyboard, 0, 0));
            lines.Add(ProbeLines.Raw(ms + 1, Backspace, false, 0x0E, 0, 0, 0, 0));
            lines.Add(ProbeLines.Raw(ms + 2, Backspace, true, 0x0E, 1, 0, 0, 0));
        }

        lines.Add(ProbeLines.Raw(400, Backspace, true, 0x0E, 1, Keyboard, 0, 0));

        var key = ProbeSummary.Held(ProbeLines.Read(lines), Backspace, "Backspace");

        Assert.Equal(12, key.RawMakes);
        Assert.Equal(7, key.RawBreaks);
        Assert.Equal(6, key.DeviceMakes);
        Assert.Equal(1, key.DeviceBreaks);
        Assert.Equal(6, key.BreaksBeforeRelease);
    }

    [Fact]
    public void Without_a_device_the_last_break_is_the_release()
    {
        // Every key sent by a program (--send): the breaks before the last came before the release.
        var lines = new List<string>();
        for (var i = 0; i < 3; i++)
        {
            lines.Add(ProbeLines.Raw(100 + i * 33, Enter, false, 0x1C, 0, 0, 0, 0));
            lines.Add(ProbeLines.Raw(101 + i * 33, Enter, true, 0x1C, 1, 0, 0, 0));
        }

        var key = ProbeSummary.Held(ProbeLines.Read(lines), Enter, "Enter");

        Assert.Equal(0, key.DeviceMakes);
        Assert.Equal(2, key.BreaksBeforeRelease);
    }

    [Fact]
    public void Escape_while_Enter_is_held_is_judged_by_raw_input_by_the_async_state_and_by_the_messages()
    {
        // NVDA's re-sent Enter went down and up as a press; the keyboard's Enter is still down when Escape comes.
        var lines = new List<string>
        {
            ProbeLines.Async(0, Enter, false),
            ProbeLines.Raw(99, Enter, false, 0x1C, 0, Keyboard, 0, 0),
            ProbeLines.Async(99, Enter, true),
            Down(100, Enter, bit30: false, asyncDown: true),
            Up(102, Enter, asyncDown: true),
            ProbeLines.Raw(150, Escape, false, 0x01, 0, Keyboard, 0, 0),
            Down(151, Escape, bit30: false, asyncDown: true),
            ProbeLines.Raw(180, Escape, true, 0x01, 1, Keyboard, 0, 0),
            Up(181, Escape, asyncDown: false),
            ProbeLines.Raw(300, Enter, true, 0x1C, 1, Keyboard, 0, 0),
            ProbeLines.Async(300, Enter, false),
        };

        var escape = ProbeSummary.Escape(ProbeLines.Read(lines));

        Assert.Equal(new EscapeDuringEnter(1, 1, 1, 0), escape);
    }

    [Fact]
    public void No_Escape_and_no_key_give_their_one_sentence_each()
    {
        var sentences = ProbeSummary.Sentences(["# nothing pressed"]);

        Assert.Equal(3, sentences.Count);
        Assert.Equal(ProbeSummary.EscapeSentence(new EscapeDuringEnter(0, 0, 0, 0)), sentences[2]);
    }

    [Fact]
    public void The_summary_is_one_line_per_finding_from_the_lines_alone()
    {
        var lines = new List<string>
        {
            ProbeLines.Sent(99, Backspace, up: false),
            Down(100, Backspace, bit30: false, asyncDown: true),
            ProbeLines.Sent(149, Backspace, up: true),
            Up(150, Backspace, asyncDown: false),
            Down(200, Enter, bit30: false, asyncDown: true),
            Up(250, Enter, asyncDown: false),
            Down(220, Escape, bit30: false, asyncDown: true),
        };

        var sentences = ProbeSummary.Sentences(lines);
        var read = ProbeLines.Read(lines);
        var expected = ProbeSummary.HeldSentences(ProbeSummary.Held(read, Backspace, "Backspace"))
            .Concat(ProbeSummary.HeldSentences(ProbeSummary.Held(read, Enter, "Enter")))
            .Append(ProbeSummary.EscapeSentence(ProbeSummary.Escape(read)));

        Assert.Equal(expected, sentences);
        Assert.Equal(7, sentences.Count);
        Assert.All(sentences, sentence => Assert.DoesNotContain("\n", sentence, StringComparison.Ordinal));
        Assert.Equal(1, ProbeSummary.Held(read, Backspace, "Backspace").Sent);
        Assert.Equal(new EscapeDuringEnter(1, 0, 1, 1), ProbeSummary.Escape(read));
    }

    [Fact]
    public void A_key_or_a_character_outside_the_measured_ones_is_written_as_other()
    {
        var down = ProbeLines.Message(10, ProbeLines.KeyDown, "line", 0x41, 0x001E0001, 1234, 0, 0, 0);
        var character = ProbeLines.Char(11, "line", 'a');
        var raw = ProbeLines.Raw(9, 0x41, false, 0x1E, 0, Keyboard, 0, 1);

        Assert.Equal(-1, ProbeLines.Parse(down)!.Vk);
        Assert.DoesNotContain("lparam", down, StringComparison.Ordinal);
        Assert.DoesNotContain("0x41", down, StringComparison.Ordinal);
        Assert.Equal("other", ProbeLines.Parse(character)!.Fields["code"]);
        Assert.DoesNotContain("scan", raw, StringComparison.Ordinal);
        Assert.Equal(-1, ProbeLines.Parse(raw)!.Vk);
    }

    [Fact]
    public void A_message_line_splits_its_lParam()
    {
        // A key-up of Enter: repeat 1, scan 0x1C, extended 0, bit 30 and bit 31 set.
        var line = ProbeLines.Parse(ProbeLines.Message(5, ProbeLines.KeyUp, "multi", Enter, 0xC01C0001, 77, ProbeLines.ProbeMark, 1, 0))!;

        Assert.Equal(Enter, line.Vk);
        Assert.Equal(1, line.Long("repeat"));
        Assert.Equal(0x1C, line.Long("scan"));
        Assert.Equal(0, line.Long("extended"));
        Assert.Equal(1, line.Long("bit30"));
        Assert.Equal(1, line.Long("bit31"));
        Assert.Equal(77, line.Long("time"));
        Assert.Equal(ProbeLines.ProbeMark, line.Long("extra"));
        Assert.True(line.IsKeyUp);
    }

    private static string Down(double ms, int vk, bool bit30, bool asyncDown) =>
        ProbeLines.Message(ms, ProbeLines.KeyDown, "line", vk, 0x00010001 | (bit30 ? 1L << 30 : 0), 0, 0, State(true), State(asyncDown));

    private static string Up(double ms, int vk, bool asyncDown) =>
        ProbeLines.Message(ms, ProbeLines.KeyUp, "line", vk, 0xC0010001, 0, 0, State(false), State(asyncDown));

    private static short State(bool down) => down ? unchecked((short)0x8000) : (short)0;
}

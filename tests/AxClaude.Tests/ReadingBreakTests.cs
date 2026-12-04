using System.Text;
using AxClaude.Core.Transcript;
using AxKit.Core.Transcript;
using static AxClaude.Tests.TestHelpers;

namespace AxClaude.Tests;

/// <summary>
/// Reading breaks (FR-3.10): once the reader has heard the line Claude is writing up to its end, the text that
/// arrives after that mark is rendered on a line of its own, so that Down Arrow reads only what is new. The breaks
/// are rendering only and go away when the view clears them.
/// </summary>
public class ReadingBreakTests
{
    [Fact]
    public void Text_appended_after_the_mark_goes_on_a_line_of_its_own()
    {
        var mirror = new TranscriptMirror();
        var marker = L("# Output 1");
        var reply = L("claude: The quick brown");
        var text = Apply(new StringBuilder(), mirror.Update([marker, reply]));

        mirror.BreakAtEnd(0);
        Assert.True(mirror.HasBreaks);
        Assert.False(mirror.Update([marker, reply]).Changed);

        reply.Text = "claude: The quick brown fox jumps";
        var update = mirror.Update([marker, reply]);
        Apply(text, update);
        Assert.Equal("# Output 1\r\nclaude: The quick brown \r\nfox jumps", text.ToString());
        Assert.Equal(text.Length, mirror.Length);

        // The caret stays on the heard part, and the reader's line is still one display line.
        var start = mirror.StartAt(1);
        Assert.Equal(start + 8, update.MapPosition(start + 8));
        Assert.Equal("claude: The quick brown fox jumps", mirror.DisplayTextAt(1));
        Assert.Equal(2, mirror.DisplayLineCount);
        Assert.Equal(1, mirror.BreakDisplayLine);

        // More text without a new mark extends the new line.
        reply.Text = "claude: The quick brown fox jumps over";
        Apply(text, mirror.Update([marker, reply]));
        Assert.Equal("# Output 1\r\nclaude: The quick brown \r\nfox jumps over", text.ToString());

        mirror.ClearBreaks();
        Apply(text, mirror.Update([marker, reply]));
        Assert.Equal("# Output 1\r\nclaude: The quick brown fox jumps over", text.ToString());
        Assert.False(mirror.HasBreaks);
        Assert.Equal(-1, mirror.BreakDisplayLine);
    }

    /// <summary>
    /// The closing look at d24044ba, L0: the line chosen on the part after a reading break is the whole line, as
    /// TranscriptView.ChosenLine reads it, and the question of a tool's "put this line into the field" names that
    /// line, not the part the edit control shows: the question and the field are made from the same text.
    /// </summary>
    [Fact]
    public void A_line_split_by_a_break_is_chosen_whole_and_the_question_names_it_whole()
    {
        var mirror = new TranscriptMirror();
        var marker = L("# Output 1");
        var reply = L("claude: The quick brown");
        var text = Apply(new StringBuilder(), mirror.Update([marker, reply]));
        mirror.BreakAtEnd(0);
        reply.Text = "claude: The quick brown fox jumps";
        Apply(text, mirror.Update([marker, reply]));
        var edit = text.ToString();
        Assert.Equal("# Output 1\r\nclaude: The quick brown \r\nfox jumps", edit);

        // The caret on the part after the break: what ChosenLine reads there (number, count, text).
        var index = mirror.LineIndexAt(edit.IndexOf("fox", StringComparison.Ordinal));
        Assert.Equal(2, mirror.DisplayLineOf(index) + 1);
        Assert.Equal(2, mirror.DisplayLineCount);
        var chosen = mirror.DisplayTextAt(index);
        Assert.Equal("claude: The quick brown fox jumps", chosen);

        // The payload is the chosen line's; the edit control's part is another payload, which the Yes refuses.
        var payload = AxKit.Core.Mcp.McpRun.PutInField(chosen);
        Assert.Equal(chosen, payload.Raw);
        Assert.Contains("1 line: claude: The quick brown fox jumps", payload.Words, StringComparison.Ordinal);
        Assert.Equal(AxKit.Core.Mcp.McpRun.PayloadChanged, AxKit.Core.Mcp.McpRun.PayloadRefusal(AxKit.Core.Mcp.McpRun.PutInField("fox jumps"), payload));
    }

    [Fact]
    public void A_mark_inside_a_word_moves_in_front_of_the_word_but_not_in_front_of_the_caret()
    {
        var mirror = new TranscriptMirror();
        var reply = L("claude: The qu");
        var text = Apply(new StringBuilder(), mirror.Update([reply]));
        mirror.BreakAtEnd(0);
        reply.Text = "claude: The quantum leap";
        Apply(text, mirror.Update([reply]));
        Assert.Equal("claude: The \r\nquantum leap", text.ToString());
        Assert.Equal(text.Length, mirror.Length);

        var other = new TranscriptMirror();
        var second = L("claude: The qu");
        var otherText = Apply(new StringBuilder(), other.Update([second]));
        other.BreakAtEnd(13);
        second.Text = "claude: The quantum leap";
        Apply(otherText, other.Update([second]));
        Assert.Equal("claude: The qu\r\nantum leap", otherText.ToString());
    }

    [Fact]
    public void A_row_joined_after_the_mark_starts_a_new_line_until_the_breaks_are_cleared()
    {
        var mirror = new TranscriptMirror();
        var head = L("row one");
        var text = Apply(new StringBuilder(), mirror.Update([head]));
        mirror.BreakAtEnd(0);

        var rest = Joined("row two");
        Apply(text, mirror.Update([head, rest]));
        Assert.Equal("row one\r\nrow two", text.ToString());
        Assert.Equal(text.Length, mirror.Length);
        Assert.Equal(1, mirror.DisplayLineCount);
        Assert.Equal("row one row two", mirror.DisplayTextAt(1));

        mirror.ClearBreaks();
        Apply(text, mirror.Update([head, rest]));
        Assert.Equal("row one row two", text.ToString());
        Assert.Equal(text.Length, mirror.Length);
    }

    [Fact]
    public void Several_marks_make_several_lines_and_columns_map_through_them()
    {
        var mirror = new TranscriptMirror();
        var reply = L("a b");
        var text = Apply(new StringBuilder(), mirror.Update([reply]));
        mirror.BreakAtEnd(0);
        reply.Text = "a b c d";
        Apply(text, mirror.Update([reply]));
        Assert.Equal("a b \r\nc d", text.ToString());

        // The reader moved to the new line (position 6) and heard it: mark again.
        mirror.BreakAtEnd(6);
        reply.Text = "a b c d e f";
        Apply(text, mirror.Update([reply]));
        Assert.Equal("a b \r\nc d \r\ne f", text.ToString());
        Assert.Equal(text.Length, mirror.Length);
        Assert.Equal(6, mirror.RenderedColumn(0, 4));
        Assert.Equal(12, mirror.RenderedColumn(0, 8));
        Assert.Equal("a b c d e f", mirror.DisplayTextAt(0));

        // Marking the same end twice adds nothing.
        mirror.BreakAtEnd(12);
        mirror.BreakAtEnd(12);
        reply.Text = "a b c d e f g";
        Apply(text, mirror.Update([reply]));
        Assert.Equal("a b \r\nc d \r\ne f \r\ng", text.ToString());
    }

    [Fact]
    public void Two_marks_in_one_word_are_one_line_break_and_the_length_counts_it_once()
    {
        // A word that streams in three pieces with the reader on it: both marks move in front of the word. The length
        // counted two line breaks where the text had one until 2026-11-15, and every later edit landed two characters off.
        var mirror = new TranscriptMirror();
        var reply = L("The qu");
        List<Line> lines = [reply];
        var text = Apply(new StringBuilder(), mirror.Update(lines));
        mirror.BreakAtEnd(0);
        reply.Text = "The quan";
        Apply(text, mirror.Update(lines));
        Assert.Equal("The \r\nquan", text.ToString());

        mirror.BreakAtEnd(6);
        reply.Text = "The quantum";
        Apply(text, mirror.Update(lines));
        Assert.Equal("The \r\nquantum", text.ToString());
        Assert.Equal(text.Length, mirror.Length);
        Assert.Equal(text.ToString(), mirror.Rendering());

        lines.Add(L("next"));
        Apply(text, mirror.Update(lines));
        Assert.Equal("The \r\nquantum\r\nnext", text.ToString());
        mirror.ClearBreaks();
        Apply(text, mirror.Update(lines));
        Assert.Equal("The quantum\r\nnext", text.ToString());
    }

    [Fact]
    public void A_line_that_shrinks_below_the_mark_loses_the_break()
    {
        var mirror = new TranscriptMirror();
        var reply = L("claude: Hello there");
        var text = Apply(new StringBuilder(), mirror.Update([reply]));
        mirror.BreakAtEnd(0);
        reply.Text = "claude: Hi";
        Apply(text, mirror.Update([reply]));
        Assert.Equal("claude: Hi", text.ToString());
        Assert.False(mirror.HasBreaks);

        reply.Text = "claude: Hi there again";
        Apply(text, mirror.Update([reply]));
        Assert.Equal("claude: Hi there again", text.ToString());
    }

    [Theory]
    [MemberData(nameof(FixtureTests.Fixtures), MemberType = typeof(FixtureTests))]
    public void Marking_every_frame_keeps_the_rendering_consistent_and_clearing_restores_the_plain_text(string name)
    {
        var (columns, rows) = FixtureSize(name);
        var model = new SessionModel(columns, rows);
        var mirror = new TranscriptMirror();
        var text = new StringBuilder();

        model.Changed += () =>
        {
            // A reader who is always on the newest line: every frame marks its end as heard.
            mirror.BreakAtEnd(0);
            Apply(text, mirror.Update(model.Lines));
            Assert.Equal(mirror.Length, text.Length);
            for (var i = 0; i < mirror.LineCount; i++)
            {
                var rendered = text.ToString(mirror.StartAt(i), mirror.RenderedColumn(i, mirror.TextAt(i).Length));
                Assert.Equal(mirror.TextAt(i), rendered.Replace("\r\n", string.Empty));
            }
        };

        FeedInRandomChunks(model, Fixture(name), name.Length);
        model.EndFrame();
        mirror.ClearBreaks();
        Apply(text, mirror.Update(model.Lines));
        Assert.Equal(TranscriptMirror.Render(model.Lines), text.ToString());
    }

    public static IEnumerable<object[]> StreamCases() => StreamModelTests.Cases();

    /// <summary>The test above, fed by the stream's model with the recordings of Claude Code's stream.</summary>
    [Theory]
    [MemberData(nameof(StreamCases))]
    public void Over_the_stream_marking_every_change_keeps_the_rendering_consistent_and_clearing_restores_the_plain_text(string name)
    {
        var mirror = new TranscriptMirror();
        var text = new StringBuilder();
        StreamReplay.Run(name, out var model, watched => watched.Changed += () =>
        {
            mirror.BreakAtEnd(0);
            Apply(text, mirror.Update(watched.Lines));
            Assert.Equal(mirror.Length, text.Length);
            for (var i = 0; i < mirror.LineCount; i++)
            {
                var rendered = text.ToString(mirror.StartAt(i), mirror.RenderedColumn(i, mirror.TextAt(i).Length));
                Assert.Equal(mirror.TextAt(i), rendered.Replace("\r\n", string.Empty));
            }
        });

        mirror.ClearBreaks();
        Apply(text, mirror.Update(model.Lines));
        Assert.Equal(TranscriptMirror.Render(model.Lines), text.ToString());
    }
}

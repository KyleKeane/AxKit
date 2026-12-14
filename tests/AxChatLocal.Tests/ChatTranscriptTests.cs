using AxChatLocal.Core;
using AxKit.Core.Transcript;

namespace AxChatLocal.Tests;

/// <summary>
/// axChatLocal's conversation as the view shows it (<see cref="ChatTranscript"/>, SPEC.md CH-4.2 to CH-4.6), fed the
/// events of llama.cpp's recordings in their recorded pieces, as the window feeds it batch by batch.
/// </summary>
public sealed class ChatTranscriptTests
{
    private static List<string> Visible(ChatTranscript transcript) => [.. transcript.Lines.Where(line => !line.Hidden).Select(line => line.Text)];

    /// <summary>A recording's events handed to the transcript one read at a time, as batches.</summary>
    private static void Play(ChatTranscript transcript, string recording)
    {
        var lines = new StreamLines();
        foreach (var piece in Recording.Read(recording).Pieces)
        {
            transcript.Take([.. lines.Feed(piece).SelectMany(OpenAiChat.Read)]);
        }

        if (!lines.Done)
        {
            transcript.Take([ChatEvent.Ended(FinishReason.Stopped)]);
        }
    }

    [Fact]
    public void A_message_is_an_exchange_block_and_the_reply_comes_under_ai()
    {
        var transcript = new ChatTranscript();
        transcript.Send("Name three colours.", "the model");
        Assert.True(transcript.Working);
        Play(transcript, "reply-short");

        Assert.Equal(
            ["# Input 1", "you: Name three colours.", "", "# Output 1 Reply from the model", "", "ai: Red, orange, and yellow are the primary colours of the rainbow."],
            Visible(transcript));
        Assert.False(transcript.Working);
        Assert.Equal(30, transcript.TokensIn);
        Assert.Equal(15, transcript.TokensOut);
        Assert.Equal(1, transcript.Lines.Count(line => line.Kind == LineKind.ClaudeReply));
        Assert.Equal(2, transcript.Lines.Count(line => line.HeadingLevel == 1));
    }

    [Fact]
    public void A_reply_of_lines_grows_in_place_its_headings_a_level_deeper_than_their_marks()
    {
        var transcript = new ChatTranscript();
        transcript.Send("Facts, please.", "the model");
        var changes = 0;
        transcript.Changed += () => changes++;
        Play(transcript, "reply-lines");

        var reply = transcript.Lines.SkipWhile(line => line.Kind != LineKind.ClaudeReply).ToList();
        Assert.Equal("ai: Heading in Markdown:", reply[0].Text);
        Assert.Equal(3, reply[0].HeadingLevel);
        Assert.Equal("### List of facts about lighthouses:", reply[1].Text);
        Assert.Equal(4, reply[1].HeadingLevel);
        Assert.StartsWith("- Lighthouses are towers", reply[2].Text, StringComparison.Ordinal);
        Assert.Equal(9, reply.Count);
        // One change for the view per batch, not per line.
        Assert.True(changes <= Recording.Read("reply-lines").Pieces.Count);
    }

    [Fact]
    public void A_stopped_reply_keeps_what_came_and_ends_with_the_line_stopped()
    {
        var transcript = new ChatTranscript();
        transcript.Send("Count.", "the model");
        Play(transcript, "reply-stopped");

        var lines = Visible(transcript);
        Assert.StartsWith("ai: Sure! Here is the count", lines[^2], StringComparison.Ordinal);
        Assert.Equal(ChatTranscript.StoppedLine, lines[^1]);
        Assert.StartsWith("Sure! Here is the count", transcript.ReplySource, StringComparison.Ordinal);
    }

    [Fact]
    public void The_ends_that_are_not_the_models_own_get_a_line()
    {
        var transcript = new ChatTranscript();
        transcript.Send("Describe the sea.", "the model");
        Play(transcript, "reply-length");
        Assert.Equal(ChatTranscript.LengthLine, Visible(transcript)[^1]);

        transcript.Send("Again.", "the model");
        transcript.Take([ChatEvent.Failure("Loading model (the server's answer, code 503)")]);
        Assert.Equal("Failed: Loading model (the server's answer, code 503)", Visible(transcript)[^1]);
        Assert.Equal(LineKind.Error, transcript.Lines[^1].Kind);

        transcript.Send("Once more.", "the model");
        transcript.Take([new ChatEvent(ChatEventKind.ToolCallAsked, "get_weather"), ChatEvent.Ended(FinishReason.ToolCall)]);
        Assert.Equal("The model asked to use get_weather; axChatLocal runs no tools", Visible(transcript)[^1]);
        Assert.Equal(3, transcript.ExchangeCount);
    }

    [Fact]
    public void The_thinking_is_hidden_until_shown_and_comes_before_the_reply()
    {
        var transcript = new ChatTranscript();
        transcript.Send("Why?", "the model");
        transcript.Take([ChatEvent.Thought("First I think.\nThen more."), ChatEvent.Words("Because."), ChatEvent.Ended(FinishReason.Ended)]);

        Assert.Equal("ai: Because.", Visible(transcript)[^1]);
        Assert.DoesNotContain(Visible(transcript), line => line.StartsWith("thinking:", StringComparison.Ordinal));

        transcript.ShowThinking = true;
        Assert.Equal(["thinking: First I think.", "Then more.", "ai: Because."], Visible(transcript)[^3..]);
    }

    [Fact]
    public void C_stops_at_each_reply_and_once_at_each_thinking_block_shown()
    {
        var transcript = new ChatTranscript();
        transcript.Send("Why?", "the model");
        transcript.Take([ChatEvent.Thought("First I think.\nthinking: a line of the model's own.\nThen more."), ChatEvent.Words("Because.\nThat is all."), ChatEvent.Ended(FinishReason.Ended)]);
        transcript.Send("And?", "the model");
        transcript.Take([ChatEvent.Thought("Short."), ChatEvent.Words("So."), ChatEvent.Ended(FinishReason.Ended)]);

        // The view's rule (TranscriptView.Stops) over the lines it shows: the line matches, and the rule about the line before holds.
        List<string> Stops()
        {
            var shown = transcript.Lines.Where(line => !line.Hidden).ToList();
            return [.. shown.Where((line, i) => ChatTranscript.ReplyStop(line) && (i == 0 || ChatTranscript.ReplyStopAfter(line, shown[i - 1]))).Select(line => line.Text)];
        }

        Assert.Equal(["ai: Because.", "ai: So."], Stops());

        transcript.ShowThinking = true;
        Assert.Equal(["thinking: First I think.", "ai: Because.", "thinking: Short.", "ai: So."], Stops());
    }

    [Fact]
    public void A_reply_that_starts_with_a_line_break_starts_on_its_words_and_a_new_conversation_counts_from_one()
    {
        var transcript = new ChatTranscript();
        transcript.Send("Hi", "the model");
        transcript.Take([ChatEvent.Words("\n\nHello"), ChatEvent.Words(" there."), ChatEvent.Ended(FinishReason.Ended)]);
        Assert.Equal("ai: Hello there.", Visible(transcript)[^1]);

        transcript.Clear();
        Assert.Empty(transcript.Lines);
        transcript.Send("Again", "the model");
        Assert.Equal("# Input 1", transcript.Lines[0].Text);
    }

    [Fact]
    public void The_caution_is_written_for_each_new_model_and_again_after_a_new_conversation()
    {
        var transcript = new ChatTranscript();
        Assert.True(transcript.AddCaution("model-a"));
        Assert.False(transcript.AddCaution("model-a"));
        Assert.True(transcript.AddCaution("model-b"));
        Assert.Equal(2, transcript.Lines.Count(line => line.Text.StartsWith("System: Every reply under ai:", StringComparison.Ordinal)));

        transcript.Clear();
        Assert.True(transcript.AddCaution("model-b"));
        Assert.Equal("System: " + AxKit.Core.AiCaution.Replies("model-b"), Assert.Single(transcript.Lines).Text);
    }

    [Fact]
    public void A_message_taken_back_that_could_not_go_into_the_field_is_written_out()
    {
        var transcript = new ChatTranscript();
        transcript.AddTakenBack("First line\r\nsecond line");

        Assert.Equal(["System: " + ChatTranscript.TakenBackLine, "First line", "second line"], transcript.Lines.Select(line => line.Text));
    }
}

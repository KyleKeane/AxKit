using AxChatLocal.Core;
using AxKit.Core.Transcript;

namespace AxChatLocal.Tests;

/// <summary>The reply spoken a sentence at a time as it arrives (<see cref="ReplySpeech"/>, SPEC.md CH-4.4), over the recorded replies.</summary>
public sealed class ReplySpeechTests
{
    /// <summary>What is said, batch by batch, as a recording's reply arrives read by read.</summary>
    private static List<string> SaidOf(string recording)
    {
        var transcript = new ChatTranscript();
        transcript.Send("A question.", "the model");
        var speech = new ReplySpeech();
        var said = new List<string>();
        var lines = new StreamLines();
        foreach (var piece in Recording.Read(recording).Pieces)
        {
            var batch = lines.Feed(piece).SelectMany(OpenAiChat.Read).ToList();
            transcript.Take(batch);
            var ended = batch.Any(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
            if (speech.Next(transcript.ReplyLines, ended) is { } words)
            {
                said.Add(words);
            }
        }

        return said;
    }

    [Fact]
    public void A_one_sentence_reply_is_said_once_whole()
    {
        Assert.Equal(["Red, orange, and yellow are the primary colours of the rainbow."], SaidOf("reply-short"));
    }

    [Fact]
    public void A_reply_of_lines_is_said_sentence_by_sentence_and_nothing_twice()
    {
        var said = SaidOf("reply-lines");

        // The two headings end in a colon, a pause of their own, so they join the first item; then one item a time.
        Assert.Equal(7, said.Count);
        Assert.StartsWith("Heading in Markdown: List of facts about lighthouses: - Lighthouses are towers", said[0], StringComparison.Ordinal);
        Assert.DoesNotContain(said, words => words.Contains('#'));
        // Everything said, once, in order: the pieces joined are the reply's whole text to say.
        Assert.Equal(said.Count, said.Distinct().Count());
        Assert.EndsWith("provide a warning of danger or other hazards.", said[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void A_sentence_is_said_when_its_end_comes_and_the_rest_at_the_reply_end()
    {
        var speech = new ReplySpeech();
        Assert.Null(speech.Next(["Hello there"], ended: false));
        Assert.Equal("Hello there.", speech.Next(["Hello there. How"], ended: false));
        Assert.Null(speech.Next(["Hello there. How are"], ended: false));
        Assert.Equal("How are you", speech.Next(["Hello there. How are you"], ended: true));

        speech.Reset();
        Assert.Equal("A list.", speech.Next(["A list", "- one"], ended: false));
        Assert.Equal("- one. - two", speech.Next(["A list", "- one", "", "- two"], ended: true));
    }

    [Fact]
    public void First_lines_say_the_reply_first_line_whole_once_a_line_follows_it_and_nothing_after()
    {
        // CH-4.4, Options, Speech (axChatCloud's three choices, 2026-12-05): a reply is one message under ai:, so its
        // first lines are its first line with text.
        var speech = new ReplySpeech();
        Assert.Null(speech.Next(["", "Hello there"], ended: false, ReplySpeechMode.FirstLines));
        Assert.Equal("Hello there.", speech.Next(["", "Hello there. How"], ended: false, ReplySpeechMode.FirstLines));
        Assert.Equal("How are you", speech.Next(["", "Hello there. How are you", "The second line."], ended: false, ReplySpeechMode.FirstLines));
        Assert.Null(speech.Next(["", "Hello there. How are you", "The second line.", "A third."], ended: true, ReplySpeechMode.FirstLines));

        // A reply of one line is said whole at its end.
        speech.Reset();
        Assert.Equal("One line", speech.Next(["One line"], ended: true, ReplySpeechMode.FirstLines));
    }

    [Fact]
    public void None_says_nothing_of_the_reply()
    {
        var speech = new ReplySpeech();
        Assert.Null(speech.Next(["Hello there. How"], ended: false, ReplySpeechMode.None));
        Assert.Null(speech.Next(["Hello there. How are you"], ended: true, ReplySpeechMode.None));
    }

    [Fact]
    public void First_lines_of_a_recorded_reply_are_its_heading_alone()
    {
        var transcript = new ChatTranscript();
        transcript.Send("A question.", "the model");
        var speech = new ReplySpeech();
        var said = new List<string>();
        var lines = new StreamLines();
        foreach (var piece in Recording.Read("reply-lines").Pieces)
        {
            var batch = lines.Feed(piece).SelectMany(OpenAiChat.Read).ToList();
            transcript.Take(batch);
            var ended = batch.Any(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
            if (speech.Next(transcript.ReplyLines, ended, ReplySpeechMode.FirstLines) is { } words)
            {
                said.Add(words);
            }
        }

        Assert.Equal(["Heading in Markdown:"], said);
    }

    [Fact]
    public void After_a_key_nothing_more_of_the_reply_is_said_not_even_its_last_words()
    {
        // CH-4.4, the maintainer's word of 2026-12-05: a key in the window ends the reading of this reply; its end is
        // said by the window with no words in front, since Next gives none.
        var speech = new ReplySpeech();
        Assert.Equal("Hello there.", speech.Next(["Hello there. How"], ended: false));

        speech.Silence();

        Assert.True(speech.Silenced);
        Assert.Null(speech.Next(["Hello there. How are you. Fine."], ended: false));
        Assert.Null(speech.Next(["Hello there. How are you. Fine. The rest"], ended: true));
    }

    [Fact]
    public void The_next_reply_is_read_from_its_start_again()
    {
        // The key that sends the next message silences nothing of its reply: the request resets the reading after it.
        var speech = new ReplySpeech();
        speech.Silence();
        speech.Reset();

        Assert.False(speech.Silenced);
        Assert.Equal("A new reply.", speech.Next(["A new reply. More"], ended: false));
        Assert.Equal("More", speech.Next(["A new reply. More"], ended: true));
    }

    [Fact]
    public void A_key_during_a_recorded_reply_leaves_the_rest_unsaid()
    {
        // The long recording read by read, a key after its first words are said: nothing after it, not its last item.
        var transcript = new ChatTranscript();
        transcript.Send("A question.", "the model");
        var speech = new ReplySpeech();
        var said = new List<string>();
        var lines = new StreamLines();
        foreach (var piece in Recording.Read("reply-lines").Pieces)
        {
            var batch = lines.Feed(piece).SelectMany(OpenAiChat.Read).ToList();
            transcript.Take(batch);
            var ended = batch.Any(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
            if (speech.Next(transcript.ReplyLines, ended) is { } words)
            {
                said.Add(words);
                speech.Silence();
            }
        }

        Assert.Single(said);
        Assert.DoesNotContain("maritime system", said[0], StringComparison.Ordinal);
    }

    [Theory]
    // Cut off mid-sentence: a full stop, so that the end's words are heard apart.
    [InlineData("The sea is a vast, deep body", "The sea is a vast, deep body.")]
    [InlineData("The sea is a vast, deep body ", "The sea is a vast, deep body.")]
    // Its own mark stays, and gets no second one.
    [InlineData("Red, orange, and yellow.", "Red, orange, and yellow.")]
    [InlineData("Is that so?", "Is that so?")]
    [InlineData("Three facts:", "Three facts:")]
    [InlineData("", "")]
    public void The_last_words_close_with_a_mark_before_the_ends_words(string words, string closed) =>
        Assert.Equal(closed, ReplySpeech.Closed(words));
}

using AxChatLocal.Core;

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
}

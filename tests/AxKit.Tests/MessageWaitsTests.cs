using System.Text.Json;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// Whether a message of the user's waits, as the state for axKit Tools says it (docs/axKit/mcp.md MC-6.5,
/// <c>messageWaits</c>; the maintainer's decision of 2026-12-21): the three kinds by their fixed words, nothing waiting
/// said in the same place, and never the field's text.
/// </summary>
public class MessageWaitsTests
{
    /// <summary>What a test types into the field: it must be nowhere in what the state is made of.</summary>
    private const string Marker = "marker-typed-not-sent-7f3a";

    [Fact]
    public void Nothing_waiting_is_said_in_words_and_never_left_out()
    {
        Assert.Equal(MessageWaits.NothingWords, MessageWaits.Of(string.Empty, 0, false).Words);
        // Blanks and line ends are no message.
        Assert.Equal(MessageWaits.NothingWords, MessageWaits.Of(" \r\n\t ", 0, false).Words);
        Assert.Equal(new MessageWaits(false, 0, false), MessageWaits.Of("  ", 0, false));
    }

    [Fact]
    public void Text_in_the_message_field_is_one_kind()
    {
        Assert.Equal(MessageWaits.InFieldWords, MessageWaits.Of(Marker, 0, false).Words);
        Assert.Equal(MessageWaits.InFieldWords, MessageWaits.Of(" a ", 0, false).Words);
    }

    [Fact]
    public void Messages_queued_are_one_kind_with_their_count()
    {
        Assert.Equal(MessageWaits.QueuedWords(1), MessageWaits.Of(string.Empty, 1, false).Words);
        Assert.Equal(MessageWaits.QueuedWords(3), MessageWaits.Of(string.Empty, 3, false).Words);
        Assert.Equal("1 message queued", MessageWaits.QueuedWords(1));
        Assert.Equal("3 messages queued", MessageWaits.QueuedWords(3));
        // A count below none is none.
        Assert.Equal(MessageWaits.NothingWords, MessageWaits.Of(string.Empty, -2, false).Words);
    }

    [Fact]
    public void A_message_owed_a_send_is_one_kind_and_its_text_in_the_field_is_not_said_again()
    {
        Assert.Equal(MessageWaits.OwedSendWords, MessageWaits.Of(Marker, 0, true).Words);
        Assert.False(MessageWaits.Of(Marker, 0, true).InField);
    }

    [Fact]
    public void Kinds_together_are_said_in_one_order()
    {
        Assert.Equal(MessageWaits.InFieldWords + MessageWaits.Joiner + MessageWaits.QueuedWords(2), MessageWaits.Of(Marker, 2, false).Words);
        Assert.Equal(MessageWaits.OwedSendWords + MessageWaits.Joiner + MessageWaits.QueuedWords(1), MessageWaits.Of(Marker, 1, true).Words);
    }

    [Fact]
    public void The_fields_text_is_nowhere_in_what_the_state_is_made_of()
    {
        foreach (var (queued, owed) in new[] { (0, false), (0, true), (4, false), (4, true) })
        {
            var waits = MessageWaits.Of("first words " + Marker + "\r\nsecond line", queued, owed);
            Assert.DoesNotContain(Marker, waits.Words, StringComparison.Ordinal);
            Assert.DoesNotContain("first words", waits.Words, StringComparison.Ordinal);
            // The record itself keeps nothing of it either, whatever is made of it later.
            Assert.DoesNotContain(Marker, waits.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, JsonSerializer.Serialize(waits), StringComparison.Ordinal);
            Assert.DoesNotContain(Marker, JsonSerializer.Serialize(new { messageWaits = waits.Words }), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_words_are_a_closed_list()
    {
        // Every answer is one of the fixed words, or several of them joined; a number appears only in the queued count.
        string[] fixedWords = [MessageWaits.NothingWords, MessageWaits.InFieldWords, MessageWaits.OwedSendWords];
        foreach (var field in new[] { string.Empty, Marker })
        {
            foreach (var queued in new[] { 0, 1, 5 })
            {
                foreach (var owed in new[] { false, true })
                {
                    foreach (var part in MessageWaits.Of(field, queued, owed).Words.Split(MessageWaits.Joiner))
                    {
                        Assert.True(fixedWords.Contains(part) || part == MessageWaits.QueuedWords(queued), $"Not a word of the closed list: {part}");
                    }
                }
            }
        }
    }
}

using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>axChatLocal's own queue of the messages sent while a reply runs (<see cref="MessageQueue"/>, SPEC.md CH-4.1a).</summary>
public sealed class MessageQueueTests
{
    private static readonly DateTime Noon = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Local);

    [Fact]
    public void Messages_are_taken_oldest_first_each_once()
    {
        var queue = new MessageQueue();
        queue.Add("first", Noon);
        queue.Add("second", Noon.AddSeconds(5));
        Assert.Equal(2, queue.Waiting);

        Assert.Equal("first", queue.TakeOldest()?.Text);
        Assert.Equal(1, queue.Waiting);
        Assert.Equal("second", queue.TakeOldest()?.Text);
        Assert.Equal(0, queue.Waiting);
        Assert.Null(queue.TakeOldest());
    }

    [Fact]
    public void A_message_keeps_its_id_and_the_time_it_was_written_and_goes_from_waiting_to_sent_to_answered()
    {
        var queue = new MessageQueue();
        var added = queue.Add("a question", Noon);
        Assert.NotEqual(Guid.Empty, added.Id);
        Assert.Equal(Noon, added.Written);
        Assert.Equal(MessageState.Waiting, added.State);

        var taken = queue.TakeOldest()!;
        Assert.Equal(added.Id, taken.Id);
        Assert.Equal(Noon, taken.Written);
        Assert.Equal(MessageState.Sent, taken.State);

        queue.Answered(taken.Id);
        Assert.Equal(MessageState.Answered, Assert.Single(queue.Messages).State);

        // An id the queue does not hold changes nothing.
        queue.Answered(Guid.NewGuid());
        Assert.Equal(MessageState.Answered, Assert.Single(queue.Messages).State);
    }

    [Fact]
    public void Two_messages_get_two_ids()
    {
        var queue = new MessageQueue();
        Assert.NotEqual(queue.Add("one", Noon).Id, queue.Add("one", Noon).Id);
    }

    [Fact]
    public void Remove_waiting_takes_every_waiting_message_in_order_in_one_call_and_leaves_the_sent_ones()
    {
        var queue = new MessageQueue();
        queue.Add("sent already", Noon);
        queue.TakeOldest();
        queue.Add("second", Noon);
        queue.Add("third", Noon);

        var back = queue.RemoveWaiting();

        Assert.Equal(new[] { "second", "third" }, back.Select(message => message.Text).ToArray());
        Assert.Equal(0, queue.Waiting);
        Assert.Equal("sent already", Assert.Single(queue.Messages).Text);
        Assert.Empty(queue.RemoveWaiting());
    }

    [Fact]
    public void Back_in_the_field_each_message_is_a_line_of_its_own_under_what_the_field_holds()
    {
        var queue = new MessageQueue();
        queue.Add("second", Noon);
        queue.Add("third\nwith a line", Noon);
        var back = queue.RemoveWaiting();

        Assert.Equal("second\r\nthird\r\nwith a line", MessageQueue.FieldWith(string.Empty, back));
        Assert.Equal("typed meanwhile\r\nsecond\r\nthird\r\nwith a line", MessageQueue.FieldWith("typed meanwhile\r\n", back));
        // A field of spaces alone holds nothing to keep.
        Assert.Equal("second\r\nthird\r\nwith a line", MessageQueue.FieldWith("  ", back));
    }

    [Fact]
    public void The_status_bar_says_how_many_wait_and_nothing_while_none_does()
    {
        Assert.Null(MessageQueue.StatusWords(0));
        Assert.Equal("1 message waiting", MessageQueue.StatusWords(1));
        Assert.Equal("3 messages waiting", MessageQueue.StatusWords(3));
    }

    [Fact]
    public void The_words_are_axChatClouds()
    {
        // axChatCloud's SPEC.md FR-7.7: "Queued" at the send, "Message taken" when it goes.
        Assert.Equal("Queued", AxKit.Core.ConversationWords.Queued);
        Assert.Equal("Message taken", AxKit.Core.ConversationWords.MessageTaken);
        Assert.Equal("Messages not sent are back in the field", MessageQueue.BackInFieldWords);
    }

    private const string Unsent = "The message field holds a message you have not sent. It is not saved between sessions: if you close now, it is lost.";

    [Fact]
    public void Closing_asks_nothing_while_nothing_would_be_lost()
    {
        // CH-4.9: an empty field, no message waiting and no reply coming; an update that waits alone asks nothing.
        Assert.Null(MessageQueue.ClosingText(0, unsent: false, replying: false, restartPending: false));
        Assert.Null(MessageQueue.ClosingText(0, unsent: false, replying: false, restartPending: true));
    }

    private const string ReplyStops = "A reply is still being written. It is not finished: if you close now, it stops, and neither the message it answers nor what has come of the reply is kept.";

    [Fact]
    public void Closing_while_only_a_reply_is_coming_asks_and_says_what_is_lost()
    {
        // CH-4.9: the reply alone asks too, in the same line it has beside the others.
        Assert.Equal(ReplyStops, MessageQueue.ReplyStops);
        Assert.Equal(ReplyStops, MessageQueue.ClosingText(0, unsent: false, replying: true, restartPending: false));
        Assert.Equal(ReplyStops + "\nThe updated axChatLocal starts again.", MessageQueue.ClosingText(0, unsent: false, replying: true, restartPending: true));
    }

    [Fact]
    public void Closing_with_a_message_not_sent_says_so_in_the_bundles_words()
    {
        Assert.Equal(Unsent, MessageQueue.ClosingText(0, unsent: true, replying: false, restartPending: false));
        Assert.Equal(AxKit.Core.ClosingWords.Unsent + ".", Unsent);
    }

    [Fact]
    public void Closing_with_messages_waiting_says_how_many_then_the_field_then_the_reply_then_the_update()
    {
        Assert.Equal(
            "A message you sent is still waiting for the model. It is not saved between sessions: if you close now, it is lost.\n" +
            ReplyStops,
            MessageQueue.ClosingText(1, unsent: false, replying: true, restartPending: false));
        Assert.Equal(
            "3 messages you sent are still waiting for the model. They are not saved between sessions: if you close now, they are lost.\n" +
            Unsent + "\n" +
            ReplyStops + "\n" +
            "The updated axChatLocal starts again.",
            MessageQueue.ClosingText(3, unsent: true, replying: true, restartPending: true));
    }
}

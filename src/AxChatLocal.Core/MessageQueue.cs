namespace AxChatLocal.Core;

/// <summary>Where a message sent while a reply runs stands (SPEC.md CH-4.1a): waiting its turn, sent, its reply come.</summary>
public enum MessageState
{
    Waiting,
    Sent,
    Answered,
}

/// <summary>
/// A message sent while a reply ran (CH-4.1a): its own id, its text, when it was written (kept here alone, shown
/// nowhere: scaffolding for later), and where it stands.
/// </summary>
public sealed record QueuedMessage(Guid Id, string Text, DateTime Written, MessageState State);

/// <summary>
/// axChatLocal's own queue of the messages sent while a reply runs (SPEC.md CH-4.1a, the maintainer's word of
/// 2026-12-05: "we should just write our own that will hold queued messages with a bit of date stamp"). A message joins
/// it at Enter; when the reply that runs ends, the oldest waiting one is taken and sent; when the conversation it was
/// written in is replaced, every waiting one goes back into the message field (<see cref="RemoveWaiting"/>, the one
/// call that removes them all). The words the window says of it are here, as axChatCloud's (its SPEC.md FR-7.7). Plain
/// data, pure, no time read here: the window gives the time.
/// </summary>
public sealed class MessageQueue
{
    /// <summary>What is said at Enter while a reply runs, with the Sent sound (axChatCloud's word).</summary>
    public const string QueuedWords = "Queued";

    /// <summary>What is said, after the end of the reply before it, when a waiting message is sent (axChatCloud's word).</summary>
    public const string TakenWords = "Message taken";

    /// <summary>What is said when the waiting messages went back into the field: their conversation was replaced, or nothing can send them.</summary>
    public const string BackInFieldWords = "Messages not sent are back in the field";

    private readonly List<QueuedMessage> _messages = [];

    /// <summary>Every message the queue has held, oldest first, in its state now.</summary>
    public IReadOnlyList<QueuedMessage> Messages => _messages;

    /// <summary>How many wait to be sent.</summary>
    public int Waiting => _messages.Count(message => message.State == MessageState.Waiting);

    /// <summary>A message sent while a reply runs: it waits behind the ones before it.</summary>
    public QueuedMessage Add(string text, DateTime written)
    {
        var message = new QueuedMessage(Guid.NewGuid(), text, written, MessageState.Waiting);
        _messages.Add(message);
        return message;
    }

    /// <summary>The oldest waiting message, marked sent; null when none waits.</summary>
    public QueuedMessage? TakeOldest()
    {
        var index = _messages.FindIndex(message => message.State == MessageState.Waiting);
        if (index < 0)
        {
            return null;
        }

        _messages[index] = _messages[index] with { State = MessageState.Sent };
        return _messages[index];
    }

    /// <summary>The reply to the message <paramref name="id"/> came: it is answered. Nothing for an id the queue does not hold.</summary>
    public void Answered(Guid id)
    {
        var index = _messages.FindIndex(message => message.Id == id);
        if (index >= 0)
        {
            _messages[index] = _messages[index] with { State = MessageState.Answered };
        }
    }

    /// <summary>Every waiting message taken out of the queue, oldest first: what goes back into the field (and, later, a "remove all waiting").</summary>
    public IReadOnlyList<QueuedMessage> RemoveWaiting()
    {
        var waiting = _messages.Where(message => message.State == MessageState.Waiting).ToList();
        _messages.RemoveAll(message => message.State == MessageState.Waiting);
        return waiting;
    }

    /// <summary>The status bar's words beside Replying: "1 message waiting", "3 messages waiting"; null while none waits.</summary>
    public static string? StatusWords(int waiting) => waiting switch
    {
        <= 0 => null,
        1 => "1 message waiting",
        _ => $"{waiting} messages waiting",
    };

    /// <summary>
    /// The text of the question before closing (CH-4.9), or null when closing loses nothing: the messages that wait,
    /// the field's text not sent and the reply still being written, each said in a line of its own, the field's in the
    /// bundle's words (<see cref="AxKit.Core.ClosingWords.Unsent"/>); with them, that the updated axChatLocal starts
    /// again after an update that waits for a restart. The reply's line is <see cref="ReplyStops"/>: closing stops it,
    /// and a conversation is kept only at a reply's end, so neither the message it answers nor what came of it is kept,
    /// whether Keep conversations is on or off.
    /// </summary>
    public static string? ClosingText(int waiting, bool unsent, bool replying, bool restartPending)
    {
        if (waiting <= 0 && !unsent && !replying)
        {
            return null;
        }

        var lines = new List<string>();
        if (waiting == 1)
        {
            lines.Add("A message you sent is still waiting for the model. It is not saved between sessions: if you close now, it is lost.");
        }
        else if (waiting > 1)
        {
            lines.Add($"{waiting} messages you sent are still waiting for the model. They are not saved between sessions: if you close now, they are lost.");
        }

        if (unsent)
        {
            lines.Add(AxKit.Core.ClosingWords.Unsent + ".");
        }

        if (replying)
        {
            lines.Add(ReplyStops);
        }

        if (restartPending)
        {
            lines.Add("The updated axChatLocal starts again.");
        }

        return string.Join("\n", lines);
    }

    /// <summary>The question's line for a reply still being written (CH-4.9): it is not finished, and neither the message it answers nor what came of it is kept.</summary>
    public const string ReplyStops = "A reply is still being written. It is not finished: if you close now, it stops, and neither the message it answers nor what has come of the reply is kept.";

    /// <summary>
    /// The message field with <paramref name="back"/> in it, each on a line of its own under what the field holds, so
    /// that nothing typed is lost: the field's text first when it has any, then the messages in the order they were
    /// written, the line ends the field's own.
    /// </summary>
    public static string FieldWith(string field, IReadOnlyList<QueuedMessage> back)
    {
        var lines = new List<string>();
        if (field.Trim().Length > 0)
        {
            lines.Add(field.TrimEnd());
        }

        lines.AddRange(back.Select(message => message.Text.ReplaceLineEndings("\r\n")));
        return string.Join("\r\n", lines);
    }
}

namespace AxChat.Core;

/// <summary>Who said a turn of the conversation: the roles every chat API knows.</summary>
public enum Role
{
    System,
    User,
    Assistant,
}

/// <summary>One turn: who said it and what.</summary>
public sealed record Turn(Role Role, string Text);

/// <summary>
/// The conversation as the server is sent it (SPEC.md CH-5.1): the APIs remember nothing between requests, so every
/// message goes with the whole conversation before it, after the system prompt (empty in this version, CH-5.1's
/// Session, Connections comes later). The turns alternate: a message, then the reply that came, whole or as far as it
/// came before the user stopped it (CH-4.5); a message whose request failed with no reply is taken back, so that two
/// messages never stand in a row (a model's template may refuse that). Kept in memory only: conversations are not
/// kept in this version (CH-5.3, off until turned on). Pure.
/// </summary>
public sealed class Conversation
{
    private readonly List<Turn> _turns = [];

    /// <summary>The system prompt sent first; empty sends none.</summary>
    public string SystemPrompt { get; set; } = string.Empty;

    /// <summary>The user's messages and the replies, in order, without the system prompt.</summary>
    public IReadOnlyList<Turn> Turns => _turns;

    /// <summary>The model the next request names; empty for none (a server of one model).</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>The user's message, the last turn until its reply comes.</summary>
    public void AddMessage(string text) => _turns.Add(new Turn(Role.User, text));

    /// <summary>The reply to the last message, as far as it came; an empty reply takes the message back (<see cref="TakeBackMessage"/>).</summary>
    public void AddReply(string text)
    {
        if (text.Trim().Length == 0)
        {
            TakeBackMessage();
            return;
        }

        _turns.Add(new Turn(Role.Assistant, text));
    }

    /// <summary>The last message taken back when no reply came for it: its text, or null when the last turn is no message.</summary>
    public string? TakeBackMessage()
    {
        if (_turns.Count == 0 || _turns[^1].Role != Role.User)
        {
            return null;
        }

        var text = _turns[^1].Text;
        _turns.RemoveAt(_turns.Count - 1);
        return text;
    }

    /// <summary>Everything the next request sends: the system prompt when there is one, then the turns.</summary>
    public IReadOnlyList<Turn> ForRequest() =>
        SystemPrompt.Trim().Length == 0 ? [.. _turns] : [new Turn(Role.System, SystemPrompt), .. _turns];

    /// <summary>A new conversation on the same connection (CH-4.8): no turns; the model and the system prompt stay.</summary>
    public void Clear() => _turns.Clear();
}

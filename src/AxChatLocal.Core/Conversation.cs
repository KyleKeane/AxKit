namespace AxChatLocal.Core;

/// <summary>Who said a turn of the conversation: the roles every chat API knows.</summary>
public enum Role
{
    System,
    User,
    Assistant,
}

/// <summary>
/// One turn: who said it and what. <see cref="Exchange"/> is the number of its exchange block in the conversation shown
/// (<see cref="ChatTranscript"/>), 0 when it has none; <see cref="LeftOut"/> marks a turn left out of what is sent,
/// with the user's word, so that the conversation fits the model (CH-5.2): it stays in the conversation shown and kept.
/// </summary>
public sealed record Turn(Role Role, string Text, int Exchange = 0, bool LeftOut = false);

/// <summary>
/// The conversation as the server is sent it (SPEC.md CH-5.1): the APIs remember nothing between requests, so every
/// message goes with the whole conversation before it, after the saved connection's system prompt (its page, Session, Change a saved connection).
/// The turns alternate: a message, then the reply that came, whole or as far as it came before the user stopped it
/// (CH-4.5); a message whose request failed with no reply is taken back, so that two messages never stand in a row (a
/// model's template may refuse that). Exchanges left out at the user's word (CH-5.2) stay here and are not sent. Kept
/// on disk only while Options, Conversations, Keep conversations is on (<see cref="KeptConversations"/>, CH-5.3). Pure.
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

    /// <summary>
    /// Which conversation this is: a new number at each <see cref="Clear"/> and <see cref="Load"/>, so that a reply
    /// whose request went in one conversation is never added to the one shown after it.
    /// </summary>
    public int Identity { get; private set; }

    /// <summary>Whether a reply to a request of the conversation <paramref name="identity"/> belongs to this one: no other conversation came since.</summary>
    public bool IsStill(int identity) => identity == Identity;

    /// <summary>The user's message, the last turn until its reply comes; <paramref name="exchange"/> its block's number in the conversation shown.</summary>
    public void AddMessage(string text, int exchange = 0) => _turns.Add(new Turn(Role.User, text, exchange));

    /// <summary>The reply to the last message, as far as it came; an empty reply takes the message back (<see cref="TakeBackMessage"/>).</summary>
    public void AddReply(string text)
    {
        if (text.Trim().Length == 0)
        {
            TakeBackMessage();
            return;
        }

        var exchange = _turns.Count > 0 && _turns[^1].Role == Role.User ? _turns[^1].Exchange : 0;
        _turns.Add(new Turn(Role.Assistant, text, exchange));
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

    /// <summary>The message waiting for its reply sent again in a new exchange block (CH-5.2): its number there.</summary>
    public void MessageSentAgain(int exchange)
    {
        if (_turns.Count > 0 && _turns[^1].Role == Role.User)
        {
            _turns[^1] = _turns[^1] with { Exchange = exchange };
        }
    }

    /// <summary>Everything the next request sends: the system prompt when there is one, then the turns not left out.</summary>
    public IReadOnlyList<Turn> ForRequest()
    {
        var sent = _turns.Where(turn => !turn.LeftOut).ToList();
        return SystemPrompt.Trim().Length == 0 ? sent : [new Turn(Role.System, SystemPrompt), .. sent];
    }

    /// <summary>
    /// The exchanges still sent, oldest first, each the places of its message and its reply in <paramref name="turns"/>:
    /// a message not left out followed by its reply. The message waiting for its reply is none.
    /// </summary>
    public static IReadOnlyList<(int Message, int Reply)> SentExchanges(IReadOnlyList<Turn> turns)
    {
        var exchanges = new List<(int, int)>();
        for (var i = 0; i + 1 < turns.Count; i++)
        {
            if (turns[i] is { Role: Role.User, LeftOut: false } && turns[i + 1].Role == Role.Assistant)
            {
                exchanges.Add((i, i + 1));
                i++;
            }
        }

        return exchanges;
    }

    /// <summary>
    /// The <paramref name="count"/> oldest exchanges still sent left out of what is sent from now on (CH-5.2, at the
    /// user's word): both turns marked, kept in the conversation. Returns the exchange numbers of the conversation
    /// shown that were marked (0 for a turn of none).
    /// </summary>
    public IReadOnlyList<int> LeaveOutOldest(int count)
    {
        var marked = new List<int>();
        foreach (var (message, reply) in SentExchanges(_turns).Take(Math.Max(0, count)))
        {
            _turns[message] = _turns[message] with { LeftOut = true };
            _turns[reply] = _turns[reply] with { LeftOut = true };
            marked.Add(_turns[message].Exchange);
        }

        return marked;
    }

    /// <summary>A kept conversation opened (CH-5.3): its turns in place of these, a message and a reply alternating; the model and the system prompt stay.</summary>
    public void Load(IEnumerable<Turn> turns)
    {
        _turns.Clear();
        Identity++;
        foreach (var turn in turns)
        {
            var expected = _turns.Count % 2 == 0 ? Role.User : Role.Assistant;
            if (turn.Role == expected)
            {
                _turns.Add(turn);
            }
        }

        // A conversation goes on after a reply: a message left without one is not part of it.
        if (_turns.Count % 2 == 1)
        {
            _turns.RemoveAt(_turns.Count - 1);
        }
    }

    /// <summary>The numbers in the conversation shown given to the turns after it was drawn again (<see cref="ChatTranscript.Restore"/>): exchange n for the n-th message and its reply.</summary>
    public void Number()
    {
        for (var i = 0; i < _turns.Count; i++)
        {
            _turns[i] = _turns[i] with { Exchange = i / 2 + 1 };
        }
    }

    /// <summary>A new conversation on the same connection (CH-4.8): no turns, a new <see cref="Identity"/>; the model and the system prompt stay.</summary>
    public void Clear()
    {
        _turns.Clear();
        Identity++;
    }
}

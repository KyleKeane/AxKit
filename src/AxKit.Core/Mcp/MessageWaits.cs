namespace AxKit.Core.Mcp;

/// <summary>
/// Whether a message of the user's waits in a conversation window, as the state for axKit Tools says it
/// (docs/axKit/mcp.md MC-6.5, <c>messageWaits</c>; the maintainer's decision of 2026-12-21, "Your check is enough"): the
/// assistant reads it before it asks for a rebuild or runs Clear the conversation, and a message that waits is done
/// first. Three kinds, each a fact alone: text in the message field (whatever has the focus), messages queued (the
/// count), a message owed a send behind a question (axChatCloud, its SPEC.md D33, Arrival). Never the field's text, its
/// length or its first words: the field is read here once, as a yes or a no (<see cref="Of"/>), and nothing of it is
/// kept. Nothing waiting is said in the same place, so that silence is never read as nothing waits. InField: the
/// message field holds more than blanks and is not owed a send; Queued: messages the user sent that wait their turn
/// (axChatCloud's, queued in Claude Code); OwedSend: the field's message goes by itself once the question in front of it
/// is answered.
/// </summary>
public sealed record MessageWaits(bool InField, int Queued, bool OwedSend)
{
    /// <summary>The words while nothing of the user's waits.</summary>
    public const string NothingWords = "nothing waits";

    /// <summary>The words for text in the message field, not sent.</summary>
    public const string InFieldWords = "text in the message field";

    /// <summary>The words for a message that goes by itself after the answer to a question.</summary>
    public const string OwedSendWords = "a message owed a send behind a question";

    /// <summary>Between two kinds in <see cref="Words"/>.</summary>
    public const string Joiner = "; ";

    /// <summary>
    /// The facts from what the window holds: <paramref name="field"/>, the message field's text, is asked only whether it
    /// holds more than blanks, and a message owed a send is that text, so the field is not said twice.
    /// </summary>
    public static MessageWaits Of(string field, int queued, bool owedSend) =>
        new(!owedSend && field.Trim().Length > 0, Math.Max(0, queued), owedSend);

    /// <summary>The words for <paramref name="count"/> messages queued: "1 message queued", "3 messages queued".</summary>
    public static string QueuedWords(int count) => count == 1 ? "1 message queued" : $"{count} messages queued";

    /// <summary>The state's words: each kind that waits, in a fixed order, or <see cref="NothingWords"/>.</summary>
    public string Words
    {
        get
        {
            var parts = new List<string>();
            if (OwedSend)
            {
                parts.Add(OwedSendWords);
            }

            if (InField)
            {
                parts.Add(InFieldWords);
            }

            if (Queued > 0)
            {
                parts.Add(QueuedWords(Queued));
            }

            return parts.Count == 0 ? NothingWords : string.Join(Joiner, parts);
        }
    }
}

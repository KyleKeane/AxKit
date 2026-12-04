namespace AxChatLocal.Core;

/// <summary>
/// The server said the conversation is longer than the model takes (SPEC.md CH-5.2): the tokens the server counted
/// in the request and the tokens the model takes, each 0 when the server did not say it. Read by the protocol from the
/// server's words (<see cref="OpenAiChat.Overflow"/>); carried by the failure's <see cref="ChatEvent"/>.
/// </summary>
public sealed record ContextOverflow(int PromptTokens, int ContextTokens)
{
    /// <summary>The numbers in words for the notice: "the server counted 6029 tokens, and the model takes 2048", or that it did not say.</summary>
    public string Said => PromptTokens > 0 && ContextTokens > 0
        ? $"the server counted {PromptTokens} tokens, and the model takes {ContextTokens}"
        : ContextTokens > 0 ? $"the model takes {ContextTokens} tokens" : "the server did not say by how much";
}

/// <summary>
/// How many of the oldest exchanges to leave out of what is sent, so that the conversation fits the model (SPEC.md
/// CH-5.2), offered to the user and never done without his word. An exchange is a message and its reply; the message
/// waiting for its reply is never left out, nor is the system prompt. With the server's numbers, the tokens are taken
/// as spread over the text sent by its characters, and as few of the oldest exchanges as leave a quarter of the
/// model's context for the reply are offered; when no number of them leaves that quarter but leaving out every one fits
/// the whole context, every one is offered and the offer says the reply will have little room (<see cref="LittleRoom"/>);
/// when even leaving out every one would not fit the whole context, none is offered, since an offer that cannot help
/// would only be refused again. Without numbers, the oldest one, and the offer comes again if the server still refuses. 0
/// when there is nothing to leave out or leaving out cannot fit: the message (and the system prompt) alone are longer
/// than the whole context (<see cref="NothingFits"/>). Pure.
/// </summary>
public static class ContextShortening
{
    /// <summary>The number of the oldest exchanges still sent to leave out; 0 when no exchange is left to leave out, or when the server's numbers show that leaving out every one would not fit.</summary>
    public static int Count(IReadOnlyList<Turn> turns, string systemPrompt, ContextOverflow overflow)
    {
        var exchanges = Conversation.SentExchanges(turns);
        if (exchanges.Count == 0)
        {
            return 0;
        }

        long total = systemPrompt.Trim().Length == 0 ? 0 : systemPrompt.Length;
        total += turns.Where(turn => !turn.LeftOut).Sum(turn => (long)turn.Text.Length);
        if (overflow.PromptTokens <= 0 || overflow.ContextTokens <= 0 || total == 0)
        {
            return 1;
        }

        // The prompt fits when its tokens, spread by characters, are at most three quarters of the context.
        var target = (long)overflow.ContextTokens * 3;
        var remaining = total;
        for (var count = 1; count <= exchanges.Count; count++)
        {
            var (message, reply) = exchanges[count - 1];
            remaining -= turns[message].Text.Length + turns[reply].Text.Length;
            if (remaining * overflow.PromptTokens * 4 <= target * total)
            {
                return count;
            }
        }

        // Without every exchange it fits the whole context, if not three quarters: every one is offered, and the offer
        // says the reply will have little room (LittleRoom). At or over the whole context even without every
        // exchange, the system prompt and the message cannot fit: nothing is offered. The bound is exclusive:
        // llama.cpp refuses a prompt that reaches the context size.
        return remaining * overflow.PromptTokens < (long)overflow.ContextTokens * total ? exchanges.Count : 0;
    }

    /// <summary>
    /// Whether the request without the <paramref name="leaveOut"/> oldest exchanges still sent leaves less than a quarter
    /// of the context for the reply: the offer then says the model will have little room to reply. False without
    /// the server's numbers.
    /// </summary>
    public static bool LittleRoom(IReadOnlyList<Turn> turns, string systemPrompt, ContextOverflow overflow, int leaveOut)
    {
        long total = systemPrompt.Trim().Length == 0 ? 0 : systemPrompt.Length;
        total += turns.Where(turn => !turn.LeftOut).Sum(turn => (long)turn.Text.Length);
        if (overflow.PromptTokens <= 0 || overflow.ContextTokens <= 0 || total == 0)
        {
            return false;
        }

        var remaining = total;
        foreach (var (message, reply) in Conversation.SentExchanges(turns).Take(Math.Max(0, leaveOut)))
        {
            remaining -= turns[message].Text.Length + turns[reply].Text.Length;
        }

        return remaining * overflow.PromptTokens * 4 > (long)overflow.ContextTokens * 3 * total;
    }

    /// <summary>
    /// The offer's words: how many exchanges would be left out and how many sent with the message, with a system
    /// prompt that it is always sent (so that the user knows what the count does not hold), and with
    /// <paramref name="littleRoom"/> that the model will have little room to reply.
    /// </summary>
    public static string Offer(int leaveOut, int sent, ContextOverflow overflow, bool systemPrompt, bool littleRoom = false)
    {
        var left = Oldest(leaveOut);
        var kept = sent - leaveOut;
        var rest = kept == 0 ? "your message alone would be sent" : kept == 1 ? "1 exchange and your message would be sent" : $"{kept} exchanges and your message would be sent";
        var prompt = systemPrompt ? ", after the connection's system prompt, which is always sent" : string.Empty;
        var room = littleRoom ? " Even so, the model will have little room to reply: its reply may be cut off at the length limit." : string.Empty;
        return $"The conversation is longer than the model takes: {overflow.Said}. axChatLocal can send it again without {left}: {rest}{prompt}.{room} What is left out stays in the conversation, here and where it is kept, marked as not sent, and is not sent again. No puts the message back in the field.";
    }

    /// <summary>
    /// The failure's words when nothing is offered: the message alone, or the system prompt and the message, are
    /// longer than the model takes, with nothing earlier to leave out or even without every earlier exchange.
    /// </summary>
    public static string NothingFits(string systemPrompt, bool exchangesSent)
    {
        var what = systemPrompt.Trim().Length > 0 ? "The system prompt and the message are" : "The message alone is";
        var why = exchangesSent ? "even without every earlier exchange" : "nothing earlier is left to leave out";
        var shorten = systemPrompt.Trim().Length > 0 ? ". The system prompt is always sent: Session, Change a saved connection changes it" : string.Empty;
        return $"{what} longer than the model takes: {why}{shorten}";
    }

    /// <summary>What is left out, in words: "the oldest exchange" or "the 3 oldest exchanges".</summary>
    public static string Oldest(int leaveOut) => leaveOut == 1 ? "the oldest exchange" : $"the {leaveOut} oldest exchanges";

    /// <summary>The button's words: "Send without the oldest exchange" or "... the 3 oldest exchanges".</summary>
    public static string Verb(int leaveOut) => leaveOut == 1 ? "&Send without the oldest exchange" : $"&Send without the {leaveOut} oldest exchanges";

    /// <summary>The line of axChatLocal's own written after the exchanges were left out, with their numbers in the conversation shown.</summary>
    public static string LeftOutLine(IReadOnlyList<int> exchanges) => exchanges.Count switch
    {
        0 => "No exchange is left out",
        1 => $"Exchange {exchanges[0]} is left out of what is sent from now on, so that the conversation fits the model; it stays here, marked not sent",
        _ => $"Exchanges {string.Join(", ", exchanges.Take(exchanges.Count - 1))} and {exchanges[^1]} are left out of what is sent from now on, so that the conversation fits the model; they stay here, marked not sent",
    };
}

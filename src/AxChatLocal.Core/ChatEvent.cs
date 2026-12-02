namespace AxChatLocal.Core;

/// <summary>The kinds of axChatLocal's own events (SPEC.md CH-3.4): what every protocol's stream becomes. The window knows these and nothing of any API.</summary>
public enum ChatEventKind
{
    /// <summary>Words of the reply, as they come.</summary>
    Text,

    /// <summary>Words of the model's thinking, where a server gives them apart (llama.cpp's <c>delta.reasoning_content</c>).</summary>
    Thinking,

    /// <summary>The model asked to use a tool: its name in <see cref="ChatEvent.Text"/>, its input as text in <see cref="ChatEvent.Input"/>. axChatLocal runs no tools (CH-6.3, CH-D6).</summary>
    ToolCallAsked,

    /// <summary>The reply ended, and why (<see cref="ChatEvent.Why"/>).</summary>
    Finished,

    /// <summary>The tokens of the request and of the reply (<see cref="ChatEvent.TokensIn"/>, <see cref="ChatEvent.TokensOut"/>).</summary>
    Usage,

    /// <summary>The request failed: the words in <see cref="ChatEvent.Text"/>, the server's own where it gave some.</summary>
    Failed,
}

/// <summary>Why a reply ended (CH-3.4, CH-4.6).</summary>
public enum FinishReason
{
    /// <summary>The model ended its reply itself.</summary>
    Ended,

    /// <summary>Cut off at the length limit.</summary>
    Length,

    /// <summary>The user stopped it.</summary>
    Stopped,

    /// <summary>The model refused (a content filter's end).</summary>
    Refused,

    /// <summary>The model asked for a tool, and the turn ends there (CH-D6).</summary>
    ToolCall,
}

/// <summary>
/// One of axChatLocal's own events (SPEC.md CH-3.4): a protocol reads its server's stream into these, and the window reads
/// nothing else. One record for every kind, its fields used by the kind: plain data, made by the four functions below.
/// A failure because the conversation is longer than the model takes carries <see cref="Overflow"/> (CH-5.2), so that
/// the window can offer to send it again without its oldest exchanges.
/// </summary>
public sealed record ChatEvent(ChatEventKind Kind, string Text = "", string Input = "", FinishReason Why = FinishReason.Ended, int TokensIn = 0, int TokensOut = 0, ContextOverflow? Overflow = null)
{
    public static ChatEvent Words(string text) => new(ChatEventKind.Text, text);

    public static ChatEvent Thought(string text) => new(ChatEventKind.Thinking, text);

    public static ChatEvent Ended(FinishReason why) => new(ChatEventKind.Finished, Why: why);

    public static ChatEvent Failure(string words) => new(ChatEventKind.Failed, words);

    /// <summary>A failure with the server's words and, when the server said the conversation is too long, its <see cref="ContextOverflow"/>.</summary>
    public static ChatEvent Failure(string words, ContextOverflow? overflow) => new(ChatEventKind.Failed, words, Overflow: overflow);
}

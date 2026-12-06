namespace AxKit.Core;

/// <summary>
/// The words of the question before closing that more than one window says (axChatCloud FR-1.7, axChatLocal CH-4.9),
/// written once so that the same thing is heard in the same words.
/// </summary>
public static class ClosingWords
{
    /// <summary>
    /// What the question says of a message typed and not sent, without its full stop (the maintainer's word of
    /// 2026-12-06: closing with unsent text "should notify the user ... that there is an unsent message that will not
    /// be saved between sessions").
    /// </summary>
    public const string Unsent = "The message field holds a message you have not sent. It is not saved between sessions: if you close now, it is lost";
}

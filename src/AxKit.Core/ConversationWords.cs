namespace AxKit.Core;

/// <summary>
/// The words a message sent while a reply runs is heard in, written once for the two chat apps (axChatCloud FR-7.7,
/// axChatLocal CH-4.1a), so that the same moment is heard in the same words.
/// </summary>
public static class ConversationWords
{
    /// <summary>What is said at Enter while a reply runs.</summary>
    public const string Queued = "Queued";

    /// <summary>What is said when one waiting message is taken up.</summary>
    public const string MessageTaken = "Message taken";

    /// <summary>What the window says when waiting messages are taken up: "Message taken" for one, "2 messages taken" for more.</summary>
    public static string Taken(int count) => count == 1 ? MessageTaken : $"{count} messages taken";
}

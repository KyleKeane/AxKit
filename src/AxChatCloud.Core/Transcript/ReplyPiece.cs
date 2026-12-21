using AxKit.Core.Events;
using AxKit.Core.Transcript;

namespace AxChatCloud.Core.Transcript;

/// <summary>
/// A piece of Claude's reply, the one rule of what the C key stops on and of what rings the bells while a message is
/// being typed (SPEC.md FR-5, FR-7.3c; the maintainer's decision of 2026-12-21, "Each piece of reply"), so that the two
/// cannot drift: the C key's stops are <see cref="IsStop"/>, the first line of each of Claude's texts and of each
/// thinking block; a piece is such a stop that is Claude's text, thinking aside. The stream's model asks
/// <see cref="IsPiece"/> of each labelled line it puts into the conversation live (<c>StreamModel.ReplyArrived</c>),
/// never of the lines of a conversation read back in; the window asks <see cref="Rings"/> whether that arrival raises
/// the kind <see cref="EventKind.ReplyWhileTyping"/>, written out at its raise as every raise is. Pure, so that the
/// rule is tested without a window.
/// </summary>
public static class ReplyPiece
{
    /// <summary>A stop of the C key (and of A, its second key): the first line of each of Claude's texts, "claude: …", and of each thinking block, "thinking: …"; a block's other lines are plain, so each block is one stop.</summary>
    public static bool IsStop(Line line) => line.Kind is LineKind.ClaudeReply or LineKind.Thinking;

    /// <summary>A piece of Claude's reply text: a stop of the C key that is not thinking. A tool call, an error, a command's print, a question, a notice and a line of the user's are no stop and no piece.</summary>
    public static bool IsPiece(Line line) => IsStop(line) && line.Kind != LineKind.Thinking;

    /// <summary>
    /// Whether a piece's arrival raises the kind <see cref="EventKind.ReplyWhileTyping"/>, its two bells: only when a
    /// message is being typed (<paramref name="typing"/>, the meaning of docs/axKit/mcp.md MC-7.3b: the message field
    /// shows, has the focus in the axKit window in front and holds more than blanks) and the chimes are on
    /// (<paramref name="chimes"/>, Options, Sounds, Chimes); nothing is raised otherwise.
    /// </summary>
    public static bool Rings(bool typing, bool chimes) => typing && chimes;
}

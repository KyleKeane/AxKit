using AxChatCloud;
using AxChatCloud.Core.Streaming;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// axChatCloud's c key and its second letter a (SPEC.md FR-5): the first line of each of Claude's replies and the first
/// line of each thinking block, which is spoken as a reply is, so that what is heard can be found; one stop per block.
/// The lines are the stream's model's own, as the window shows them.
/// </summary>
public sealed class ChatCloudQuickKeyTests
{
    [Fact]
    public void C_stops_at_each_reply_and_each_thinking_block_once()
    {
        var model = new StreamModel();
        model.Send("hello");
        model.Take(ClaudeCodeStream.Read("""{"type":"system","subtype":"init","permissionMode":"default","session_id":"s"}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"user","isReplay":true,"message":{"content":"hello"}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"thinking","thinking":"The user greets me.\nI greet back.\nShortly.","signature":"c2ln"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"text","text":"Hello.\nHow can I help?"}]}}"""));
        model.Take(ClaudeCodeStream.Read("""{"type":"assistant","message":{"content":[{"type":"thinking","thinking":"Nothing more to say.\nI wait.","signature":"c2ln"}]}}"""));

        foreach (var letter in new[] { AxChatCloudKeys.ClaudeReply, AxChatCloudKeys.ClaudeReplyAlso })
        {
            var key = AxChatCloudKeys.Transcript.QuickKeys.Single(k => k.Key == letter);
            Assert.Equal(["thinking: The user greets me.", "claude: Hello.", "thinking: Nothing more to say."], StopsOf(key, model.Lines));
        }
    }

    [Fact]
    public void P_still_passes_over_a_thinking_block()
    {
        var key = AxChatCloudKeys.Transcript.QuickKeys.Single(k => k.Key == AxChatCloudKeys.Paragraph);
        Assert.False(key.Matches(new Line(1, LineKind.Thinking, "thinking: The user greets me.")));
    }

    /// <summary>The lines a quick key stops at, by the rule of the view's jump: the line matches, and the rule about the line before it holds.</summary>
    private static List<string> StopsOf(QuickKey key, IReadOnlyList<Line> lines) =>
        [.. lines.Where((line, i) => key.Matches(line) && (key.Previous is null || i == 0 || key.Previous(line, lines[i - 1]))).Select(line => line.Text)];
}

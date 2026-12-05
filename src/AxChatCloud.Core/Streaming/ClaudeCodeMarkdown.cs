using AxKit.Core;

namespace AxChatCloud.Core.Streaming;

/// <summary>
/// A reply's Markdown source made to read as Claude Code's interactive mode shows the same reply
/// (docs/axChatCloud/stream-mode.md SM-4.5). Claude Code's own rendering, one place for it (root CLAUDE.md rule 12). Its
/// rules, read off Claude Code's screen while axChatCloud recorded a long reply (its Markdown source is kept in
/// <c>tests/fixtures/records/long-reply-entries.jsonl</c>), are the bundle's neutral ones in <see cref="MarkdownPlain"/>, shared with axChatLocal (root rule 4): a rule in which Claude Code differs
/// from them is written here, from a recording, and the shared rules stay as they are. None differs yet. Tested
/// against the fixture in <c>ClaudeCodeMarkdownTests</c>.
/// </summary>
public static class ClaudeCodeMarkdown
{
    /// <summary>The source's lines as the screen reads them.</summary>
    public static string[] Plain(IReadOnlyList<string> source) => MarkdownPlain.Plain(source);

    /// <summary>The marks inside a line taken away, as the screen shows them.</summary>
    public static string Inline(string text) => MarkdownPlain.Inline(text);
}

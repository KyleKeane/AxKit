using AxKit.Core;

namespace AxClaude.Core.Streaming;

/// <summary>
/// A reply's Markdown source made to read as Claude Code's screen shows the same reply in screen reader mode
/// (docs/axClaude/stream-mode.md SM-4.5, stage 7), so that a reply over the stream sounds as it does over the screen.
/// Claude Code's own rendering, one place for it (root CLAUDE.md rule 12). Its rules, read off the timeline fixture
/// <c>long-reply</c>, are the bundle's neutral ones since 2026-11-30, when they moved unchanged to
/// <see cref="MarkdownPlain"/> on their second use (axChatLocal; root rule 4): a rule in which Claude Code's screen differs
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

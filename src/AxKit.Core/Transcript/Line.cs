namespace AxKit.Core.Transcript;

public enum LineKind
{
    Plain,
    InputMarker,
    OutputMarker,
    System,
    UserEcho,
    ClaudeReply,
    Thinking,
    Tool,
    ToolError,
    Error,
    TurnSummary,

    /// <summary>A line of the user's message as the app printed it between the markers, or one of the block's blank lines (FR-4.1).</summary>
    UserMessage,

    /// <summary>A bookmark the reader dropped in front of a line with m: <c>Bookmark 3</c>, found again with k (FR-3.9).</summary>
    Bookmark,

    /// <summary>
    /// The app's record of a question Claude waited on, <c>Question: Select model</c>, in the conversation where it
    /// was asked and found again with q (D33).
    /// </summary>
    Question,

    /// <summary>
    /// A row of the record of an answered question (<c>●  User answered Claude's questions:</c>, then
    /// <c>· Which colour? → Green</c> for each question), written by the stream's model after the answer in Claude
    /// Code's words: not Claude's reply, so shown and never spoken as one (axChatCloud FR-7.4b).
    /// </summary>
    AnswerRecord,

    /// <summary>
    /// The first row of what a slash command printed over Claude Code's stream (<c>/goal</c>, <c>/context</c>; axChatCloud
    /// FR-16.7): Claude Code's words, not Claude's reply, shown as printed and spoken as a reply's rows are, the rows
    /// under it plain. Given by the stream's model, never by text.
    /// </summary>
    CommandOutput,
}

/// <summary>
/// One logical line of the transcript. Screen rows keep a reference to their line while they are on screen,
/// so a row that is rewritten updates its line instead of adding a new one. Marker and system lines are
/// created by the app and have no row.
/// </summary>
public sealed class Line
{
    public Line(int id, LineKind kind, string text)
    {
        Id = id;
        Kind = kind;
        Text = text;
    }

    public int Id { get; }
    public string Text { get; set; }
    public LineKind Kind { get; set; }
    public int HeadingLevel { get; set; }

    private string? _bare;
    private string? _bareOf;
    private int _bareLevel;

    /// <summary>
    /// The text without its Markdown heading marker (<c>## Folder</c> as <c>Folder</c>), for a view whose markers are
    /// hidden (axChatCloud FR-4.6a): the text itself for a line that is no heading, and the same object while the text
    /// and the level are unchanged, so that a mirror can tell a changed line by reference.
    /// </summary>
    public string BareText
    {
        get
        {
            if (!ReferenceEquals(_bareOf, Text) || _bareLevel != HeadingLevel)
            {
                _bareOf = Text;
                _bareLevel = HeadingLevel;
                _bare = HeadingLevel > 0 && Text.StartsWith('#') ? Text.TrimStart('#').TrimStart(' ') : Text;
            }

            return _bare!;
        }
    }

    /// <summary>
    /// The row continues a reply row that Claude hard-wrapped at the console width (FR-3.2a): the view shows the two
    /// as one line, joined with a space.
    /// </summary>
    public bool JoinedToPrevious { get; set; }

    public bool Committed { get; set; }
    public bool Hidden => ChromeHidden;
    /// <summary>
    /// A line of the app's own (a marker, a printed message line or blank line, a system line, a bookmark, the record
    /// of a question): not classified again by text, no stop for the tick, no row to join.
    /// </summary>
    public bool IsMarker => Kind is LineKind.InputMarker or LineKind.OutputMarker or LineKind.System or LineKind.UserMessage or LineKind.Bookmark or LineKind.Question;

    /// <summary>Kept out of the view by the model that owns the line: axTerminal's prompt rows, echoed commands and rows a clear hid, axChatLocal's thinking while it is not shown.</summary>
    public bool ChromeHidden { get; set; }

    /// <summary>The line is a row of the screen still, so it may be rewritten; false once its row scrolled off or was let go.</summary>
    public bool OnScreen => Row is not null;

    internal Vt.Row? Row { get; set; }

    public override string ToString() => $"{Id}: [{Kind}] {Text}";
}

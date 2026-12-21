using AxChatCloud.Core.Transcript;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxChatCloud;

/// <summary>
/// axChatCloud's window-specific keys (SPEC.md §6.3; bundle AX-8). A key is changed here and nowhere else: the window's
/// commands with their menu items and the conversation's quick keys read this table, and the F1 text in <c>HelpText</c>
/// names the same keys. The bundle-wide keys (F1, the controls, find, save, text size, the page and paragraph keys) are
/// <c>AxKit.Forms.BundleKeys</c>; the collision test in <c>tests/AxKit.Tests</c> fails when a key here equals one of those
/// or when a key appears twice.
/// </summary>
public static class AxChatCloudKeys
{
    // Anywhere in the window.
    // The window's places are on Alt+1, 2 and 3 (bundle AX-8.14, the maintainer's decision of 2026-11-16).
    public const Keys GoToField = ConsoleKeys.GoToField;
    public const Keys GoToConversation = ConsoleKeys.GoToView;
    /// <summary>Navigate → Latest response: the newest output marker, from anywhere, the third place after the field and the conversation (FR-5, FR-6.5).</summary>
    public const Keys LatestResponse = ConsoleKeys.Latest;
    /// <summary>Interrupt Claude: I for interrupt, the same key as axTerminal's (AX-8.18 rule 2).</summary>
    public const Keys Interrupt = Keys.Control | Keys.I;
    /// <summary>Claude's next permission mode: P for permission (AX-8.18 rule 2; Ctrl+M is the music).</summary>
    public const Keys NextPermissionMode = Keys.Control | Keys.P;
    /// <summary>Ctrl+Alt with a quick key letter, from anywhere: every line of that kind from the caret's line to the end, spoken once (FR-5, D36).</summary>
    public const Keys ReadToEnd = Keys.Control | Keys.Alt;
    /// <summary>Bookmark the line you are on, from anywhere (AX-8.18 rule 2).</summary>
    public const Keys BookmarkLine = Keys.Control | Keys.K;
    /// <summary>A new session (Ctrl+N makes a new one of what the window holds). Show current folder in, File Explorer has no key.</summary>
    public const Keys NewSession = Keys.Control | Keys.N;
    public const Keys RestartClaude = Keys.Control | Keys.Shift | Keys.R;
    /// <summary>
    /// Background music on or off, said each time (FR-7.9); M for music, Ctrl+Space being the bundle's mode key
    /// (AX-8.13). A command of the window, so it is taken before the field, where Ctrl+M would be a line break.
    /// </summary>
    public const Keys ToggleMusic = Keys.Control | Keys.M;

    /// <summary>
    /// Read Claude's question again while the control area shows it, from anywhere, the focus staying (D33):
    /// the bundle's read in full, F7 (AX-8.18 rule 5), so no row of <see cref="All"/>.
    /// </summary>
    public const Keys ReadQuestion = BundleKeys.ReadInFull;

    /// <summary>
    /// The same, on Q for question (the maintainer's decision of 2026-12-19): in the question's list, where a typed
    /// character reads the question with the wooden bonk, and in the field for the user's own words, where a typed
    /// character is typed, Ctrl+Q reads the question on demand, moving nothing and sending nothing; anywhere else it
    /// does what F7 does. A key of the window's command, taken before the list or the field sees it.
    /// </summary>
    public const Keys ReadQuestionHere = Keys.Control | Keys.Q;

    /// <summary>What runs in the background, said on demand: the number, each shell's description, each agent's type and description (FR-7.10); F8, read with details (AX-8.18 rule 5).</summary>
    public const Keys BackgroundWork = Keys.F8;

    // The message field, and the conversation: Enter sends a message in the field and quotes the line in the
    // conversation; Escape is the guard in the field (D20) and clears the selection or returns to the field in the
    // conversation. Ctrl+Up and Ctrl+Down are the bundle's line keys in both, Ctrl+Shift with them its paragraph keys (FR-2.1, bundle AX-8.19).
    public const Keys Enter = ConsoleKeys.Send;
    public const Keys Escape = ConsoleKeys.Guard;

    /// <summary>In the conversation with a selection: copies it and says so (FR-3.11); the control's own copy otherwise.</summary>
    public const Keys CopySelection = Keys.Control | Keys.C;

    // The conversation's quick keys (FR-5): a letter alone, Shift with it for the previous one.
    public const Keys Heading = Keys.H;
    public const Keys Input = Keys.I;
    public const Keys Response = Keys.O;
    public const Keys ResponseAlso = Keys.R;
    public const Keys ClaudeReply = Keys.C;
    public const Keys ClaudeReplyAlso = Keys.A;
    public const Keys ToolLine = Keys.T;
    public const Keys Paragraph = Keys.P;
    public const Keys Error = Keys.E;
    public const Keys SystemLine = Keys.S;
    public const Keys Question = Keys.Q;
    public const Keys Bookmark = Keys.K;
    public const Keys BookmarkToggle = Keys.M;
    public const Keys LineNumber = Keys.L;
    public const Keys JumpBack = Keys.Back;
    public const Keys HeadingLevel1 = Keys.D1;
    public const Keys HeadingLevel2 = Keys.D2;
    public const Keys HeadingLevel3 = Keys.D3;
    public const Keys HeadingLevel4 = Keys.D4;
    public const Keys HeadingLevel5 = Keys.D5;
    public const Keys HeadingLevel6 = Keys.D6;

    /// <summary>Every key above with its name, for the collision test.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All =
    [
        ("Go to the message field", GoToField),
        ("Go to the conversation", GoToConversation),
        ("Interrupt Claude", Interrupt),
        ("Next permission mode", NextPermissionMode),
        ("Latest response", LatestResponse),
        ("Read to the end: Ctrl+Alt with a quick key letter", ReadToEnd),
        ("Bookmark this line", BookmarkLine),
        ("New session", NewSession),
        ("Force Claude to restart", RestartClaude),
        ("Claude's question again (Ctrl+Q)", ReadQuestionHere),
        ("Enter: send, or quote the line", Enter),
        ("Escape: the guard, clear the selection or go to the field", Escape),
        ("Copy the selection", CopySelection),
        ("Heading", Heading),
        ("Input", Input),
        ("Response", Response),
        ("Response (r)", ResponseAlso),
        ("Claude reply", ClaudeReply),
        ("Claude reply (a)", ClaudeReplyAlso),
        ("Tool line", ToolLine),
        ("Paragraph", Paragraph),
        ("Error", Error),
        ("System line", SystemLine),
        ("Question", Question),
        ("Bookmark", Bookmark),
        ("Bookmark this line (m)", BookmarkToggle),
        ("Line number", LineNumber),
        ("Background music on or off", ToggleMusic),
        ("What runs in the background", BackgroundWork),
        ("Back to the line before the jump", JumpBack),
        ("Heading level 1", HeadingLevel1),
        ("Heading level 2", HeadingLevel2),
        ("Heading level 3", HeadingLevel3),
        ("Heading level 4", HeadingLevel4),
        ("Heading level 5", HeadingLevel5),
        ("Heading level 6", HeadingLevel6),
    ];

    /// <summary>k and Shift+K: the bookmarks dropped with m (FR-3.9); the Navigate menu reaches them too.</summary>
    private static readonly QuickKey BookmarkKey = new(Bookmark, "bookmark", l => l.Kind == LineKind.Bookmark);

    /// <summary>o and Shift+O: the output markers; <see cref="LatestResponse"/> (Alt+3) goes to the newest one (FR-5).</summary>
    private static readonly QuickKey ResponseKey = new(Response, "response", l => l.Kind == LineKind.OutputMarker);

    /// <summary>
    /// c and Shift+C, or a and Shift+A: the first line of each of Claude's replies, "claude: …", and the first line of
    /// each thinking block, "thinking: …", which is spoken as a reply is (FR-5). A block's other lines are plain, so
    /// each block is one stop. Core's <c>ReplyPiece</c> is the rule, the same that rings the bells for a piece of the
    /// reply that arrives while a message is typed (FR-7.3c).
    /// </summary>
    private static readonly QuickKey ClaudeReplyKey = new(ClaudeReply, "Claude reply", ReplyPiece.IsStop);

    /// <summary>
    /// The conversation's keys for the bundle's transcript view (FR-5; the view is <c>AxKit.Forms/TranscriptView</c>,
    /// its letters each window's own): the quick keys as data, a letter, the kind's spoken name and which lines it stops
    /// at, and the view's other keys from this table.
    /// </summary>
    public static readonly TranscriptKeys Transcript = new(
        QuickKeys:
        [
            new(Heading, "heading", l => l.HeadingLevel > 0),
            // A replayed you: row has its own marker in front of it (FR-4.8); it is not a second stop.
            new(Input, "input", l => l.Kind is LineKind.InputMarker or LineKind.UserEcho, Previous: (_, p) => p.Kind != LineKind.InputMarker),
            ResponseKey,
            ResponseKey with { Key = ResponseAlso },
            ClaudeReplyKey,
            ClaudeReplyKey with { Key = ClaudeReplyAlso },
            new(ToolLine, "tool line", l => l.Kind is LineKind.Tool or LineKind.ToolError),
            // Claude prints the short messages between its tool calls with no blank line in front of them, so every claude: line is a paragraph too.
            // Tool, tool output and thinking rows are never paragraphs, blank line in front or not: p is for the prose, t finds the tools.
            new(Paragraph, "paragraph", l => l.Text.Length > 0 && l.Kind is not (LineKind.Tool or LineKind.ToolError or LineKind.Thinking), Previous: (l, p) => p.Text.Length == 0 || l.Kind == LineKind.ClaudeReply, ReadsWhole: true),
            new(Error, "error", l => l.Kind is LineKind.Error or LineKind.ToolError),
            new(SystemLine, "system line", l => l.Kind == LineKind.System),
            // The app's record of each question Claude asked (D33).
            new(Question, "question", l => l.Kind == LineKind.Question),
            BookmarkKey,
            new(HeadingLevel1, "heading level 1", l => l.HeadingLevel == 1),
            new(HeadingLevel2, "heading level 2", l => l.HeadingLevel == 2),
            new(HeadingLevel3, "heading level 3", l => l.HeadingLevel == 3),
            new(HeadingLevel4, "heading level 4", l => l.HeadingLevel == 4),
            new(HeadingLevel5, "heading level 5", l => l.HeadingLevel == 5),
            new(HeadingLevel6, "heading level 6", l => l.HeadingLevel == 6),
        ],
        Bookmark: BookmarkKey,
        Response: ResponseKey,
        BookmarkToggle: BookmarkToggle,
        LineNumber: LineNumber,
        JumpBack: JumpBack,
        Enter: Enter,
        Escape: Escape,
        CopySelection: CopySelection,
        BookmarkLine: BookmarkLine,
        ReadToEnd: ReadToEnd);
}

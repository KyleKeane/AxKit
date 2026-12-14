using AxChatLocal.Core;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// axChatLocal's window-specific keys (SPEC.md CH-8.2; bundle AX-8). A key is changed here and nowhere else: the window's
/// commands with their menu items and the F1 text read this table. The bundle-wide keys (F1, the palette, the control
/// keys, find, Ctrl+S, text size) are <c>AxKit.Forms.BundleKeys</c>. The window is the bundle's conversation window,
/// so its keys are axChatCloud's wherever they do the same thing (CH-8.2): Enter sends and Escape is the guard in the
/// field, the places on Alt+1, 2 and 3, Ctrl+I stops the reply as it interrupts Claude, F8 says the details, and the
/// conversation's letters are axChatCloud's.
/// </summary>
public static class AxChatLocalKeys
{
    // Anywhere in the window.
    public const Keys GoToField = ConsoleKeys.GoToField;
    public const Keys GoToConversation = ConsoleKeys.GoToView;

    /// <summary>The newest output marker, from anywhere (axChatCloud's Latest response).</summary>
    public const Keys LatestResponse = ConsoleKeys.Latest;

    /// <summary>Stop the reply (CH-4.5): axChatCloud's interrupt key, I for interrupt (AX-8.18 rule 2).</summary>
    public const Keys Stop = Keys.Control | Keys.I;

    /// <summary>A new conversation on the same connection (CH-4.8), as axChatCloud's new session.</summary>
    public const Keys NewConversation = Keys.Control | Keys.N;

    /// <summary>The model, the tokens and the reply's time, said on demand (CH-4.7): F8, read with details (AX-8.18 rule 5).</summary>
    public const Keys Details = Keys.F8;

    /// <summary>Session, Safety (CH-10.6): where the server listens and whether a firewall rule holds it, the window's own reading on the bundle's read in full, F7 (AX-8.18 rule 5), so no row of <see cref="All"/>.</summary>
    public const Keys Safety = BundleKeys.ReadInFull;

    /// <summary>Remove the kept conversation selected in Session, Open a conversation's list, after a question (CH-5.3): the bundle's Delete of a list.</summary>
    public const Keys RemoveKept = Keys.Delete;

    /// <summary>Ctrl+Alt with a quick key letter, from anywhere: every line of that kind from the caret's line to the end, spoken once.</summary>
    public const Keys ReadToEnd = Keys.Control | Keys.Alt;

    /// <summary>Bookmark the line you are on, from anywhere (AX-8.18 rule 2).</summary>
    public const Keys BookmarkLine = Keys.Control | Keys.K;

    /// <summary>Options, Sounds, Background music on or off, from anywhere (CH-8.1): axChatCloud's music key.</summary>
    public const Keys ToggleMusic = Keys.Control | Keys.M;

    // The message field and the conversation: Enter sends in the field and quotes the line in the conversation;
    // Escape is the guard in the field (it only speaks) and goes back to the field from the conversation.
    public const Keys Enter = ConsoleKeys.Send;
    public const Keys Escape = ConsoleKeys.Guard;

    /// <summary>In the conversation with a selection: copies it and says so; the control's own copy otherwise.</summary>
    public const Keys CopySelection = Keys.Control | Keys.C;

    // The conversation's quick keys: a letter alone, Shift with it for the previous one; axChatCloud's letters.
    public const Keys Heading = Keys.H;
    public const Keys Input = Keys.I;
    public const Keys Response = Keys.O;
    public const Keys ResponseAlso = Keys.R;

    /// <summary>c and Shift+C: the first line of each reply, "ai: …", and of each thinking block shown, "thinking: …" (axChatCloud's c for Claude's replies; <c>ChatTranscript.ReplyStop</c>).</summary>
    public const Keys Reply = Keys.C;

    /// <summary>a and Shift+A: the same lines as c, a for the AI's reply (axChatCloud's a).</summary>
    public const Keys ReplyAlso = Keys.A;
    public const Keys ToolLine = Keys.T;
    public const Keys Paragraph = Keys.P;
    public const Keys Error = Keys.E;

    /// <summary>d and Shift+D: the line that ends a reply when its end was not the model's own ("stopped", "Cut off at the length limit").</summary>
    public const Keys ReplyEnd = Keys.D;
    public const Keys SystemLine = Keys.S;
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

    /// <summary>Every key above with its name, for the collision test and the F1 text.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All =
    [
        ("Go to the message field", GoToField),
        ("Go to the conversation", GoToConversation),
        ("Latest response", LatestResponse),
        ("Stop the reply", Stop),
        ("New conversation", NewConversation),
        ("The model, the tokens and the reply's time", Details),
        ("Remove a kept conversation (in Open a conversation's list)", RemoveKept),
        ("Read to the end: Ctrl+Alt with a quick key letter", ReadToEnd),
        ("Bookmark this line", BookmarkLine),
        ("Background music on or off", ToggleMusic),
        ("Enter: send, or quote the line", Enter),
        ("Escape: the guard, or go to the field", Escape),
        ("Copy the selection", CopySelection),
        ("Heading", Heading),
        ("Input", Input),
        ("Response", Response),
        ("Response (r)", ResponseAlso),
        ("Reply", Reply),
        ("Reply (a)", ReplyAlso),
        ("Tool line", ToolLine),
        ("Paragraph", Paragraph),
        ("Error", Error),
        ("End of a reply", ReplyEnd),
        ("System line", SystemLine),
        ("Bookmark", Bookmark),
        ("Bookmark this line (m)", BookmarkToggle),
        ("Line number", LineNumber),
        ("Back to the line before the jump", JumpBack),
        ("Heading level 1", HeadingLevel1),
        ("Heading level 2", HeadingLevel2),
        ("Heading level 3", HeadingLevel3),
        ("Heading level 4", HeadingLevel4),
        ("Heading level 5", HeadingLevel5),
        ("Heading level 6", HeadingLevel6),
    ];

    private static readonly QuickKey BookmarkKey = new(Bookmark, "bookmark", l => l.Kind == LineKind.Bookmark);

    private static readonly QuickKey ResponseKey = new(Response, "response", l => l.Kind == LineKind.OutputMarker);

    private static readonly QuickKey ReplyKey = new(Reply, "reply", ChatTranscript.ReplyStop, Previous: ChatTranscript.ReplyStopAfter);

    /// <summary>The conversation's keys for the bundle's transcript view: the kinds of axChatLocal's lines, as data.</summary>
    public static readonly TranscriptKeys Transcript = new(
        QuickKeys:
        [
            new(Heading, "heading", l => l.HeadingLevel > 0),
            new(Input, "input", l => l.Kind == LineKind.InputMarker),
            ResponseKey,
            ResponseKey with { Key = ResponseAlso },
            ReplyKey,
            ReplyKey with { Key = ReplyAlso },
            new(ToolLine, "tool line", l => l.Kind == LineKind.Tool),
            new(Paragraph, "paragraph", l => l.Text.Length > 0 && l.Kind is not (LineKind.Tool or LineKind.Thinking), Previous: (l, p) => p.Text.Length == 0 || l.Kind == LineKind.ClaudeReply, ReadsWhole: true),
            new(Error, "error", l => l.Kind == LineKind.Error),
            new(ReplyEnd, "end of a reply", l => l.Kind == LineKind.TurnSummary),
            new(SystemLine, "system line", l => l.Kind == LineKind.System),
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

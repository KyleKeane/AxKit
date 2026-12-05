using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxTerminal;

/// <summary>
/// axTerminal's window-specific keys (SPEC.md AT-6.2; bundle AX-8). A key is changed here and nowhere else: the
/// window's commands with their menu items and the terminal's quick keys (<see cref="Transcript"/>) read this table, and
/// the F1 text in <c>HelpText</c> names the same keys. The bundle-wide keys (F1, the controls, find, save, text size,
/// the page and paragraph keys) are <c>AxKit.Forms.BundleKeys</c>; the collision test in <c>tests/AxKit.Tests</c> fails
/// when a key here equals one of those or when a key appears twice.
/// </summary>
public static class AxTerminalKeys
{
    // Anywhere in the window.
    // The window's places are on Alt+1, 2 and 3 (bundle AX-8.14, the maintainer's decision of 2026-11-16).
    public const Keys GoToField = ConsoleKeys.GoToField;
    public const Keys GoToTerminal = ConsoleKeys.GoToView;
    /// <summary>Navigate → Latest output: the newest output marker, from anywhere, the third place after the field and the terminal (AT-2.2).</summary>
    public const Keys LatestOutput = ConsoleKeys.Latest;
    /// <summary>Escape to the shell (AT-3.5); Ctrl+Escape is Windows' own.</summary>
    public const Keys SendEscape = Keys.Shift | Keys.Escape;
    /// <summary>Ctrl+C to the shell, the interrupt (AT-3.5); plain Ctrl+C copies. I for interrupt, the same key as axChatCloud's (AX-8.18 rule 2; Ctrl+Shift+C until 2026-11-26).</summary>
    public const Keys Interrupt = Keys.Control | Keys.I;
    /// <summary>Ctrl+Alt with a quick key letter, from anywhere: every line of that kind from the caret's line to the end, spoken once (axChatCloud D36).</summary>
    public const Keys ReadToEnd = Keys.Control | Keys.Alt;
    /// <summary>Bookmark the line you are on, from anywhere (AX-8.18 rule 2; Ctrl+Shift+K until 2026-11-26).</summary>
    public const Keys BookmarkLine = Keys.Control | Keys.K;
    /// <summary>A new session (Ctrl+N makes a new one of what the window holds, 2026-11-26). Ctrl+W, File Explorer until that day, is free.</summary>
    public const Keys NewSession = Keys.Control | Keys.N;
    public const Keys RestartShell = Keys.Control | Keys.Shift | Keys.R;

    /// <summary>Clear transcript: Ctrl+Shift+Delete clears a history in every window (2026-11-26, as axCalc's and axClip's); Ctrl+L until then.</summary>
    public const Keys ClearTranscript = Keys.Control | Keys.Shift | Keys.Delete;
    /// <summary>The recent commands in the field's place (AT-3.9): the command field's choices, Alt+Down (AX-8.18 rule 4; Ctrl+R, the shells' history key, until 2026-11-26).</summary>
    public const Keys RecentCommands = Keys.Alt | Keys.Down;
    /// <summary>What the window is doing: the state, the command, how long, the prompt (AT-2.3, AT-D8); the bundle's read in full, F7 (AX-8.18 rule 5; Ctrl+Q until 2026-11-26), so no row of <see cref="All"/>.</summary>
    public const Keys WhatIsRunning = BundleKeys.ReadInFull;
    /// <summary>The current folder, the full path, on demand (AT-D9); F8, read with details (AX-8.18 rule 5; Ctrl+P until 2026-11-26).</summary>
    public const Keys SayFolder = Keys.F8;
    /// <summary>
    /// Background music on or off, said each time (AT-5.5); M for music. Ctrl+Space until 2026-11-15, when that became
    /// the bundle's mode key (AX-8.13). A command of the window, so it is taken before the field, where Ctrl+M would be a
    /// line break.
    /// </summary>
    public const Keys ToggleMusic = Keys.Control | Keys.M;

    // The command field, and the terminal: Enter sends a command in the field and copies the line in the terminal;
    // Escape is the guard in the field and clears the selection or returns to the field in the terminal.
    // Ctrl+Enter is the bundle's main action (BundleKeys.MainAction, AX-8.10): in the field it sends as Enter does.
    // Send without recording (AT-3.4) has no key since 2026-11-14: the Actions menu and the palette run it.
    public const Keys Enter = ConsoleKeys.Send;
    public const Keys Escape = ConsoleKeys.Guard;
    /// <summary>In the command field: the command before, from the recent list (AT-3.9), in place of the bundle's paragraph up.</summary>
    public const Keys OlderCommand = Keys.Control | Keys.Up;
    /// <summary>In the command field: the command after, then the draft (AT-3.9), in place of the bundle's paragraph down.</summary>
    public const Keys NewerCommand = Keys.Control | Keys.Down;

    /// <summary>In the terminal with a selection: copies it and says so; the control's own copy otherwise.</summary>
    public const Keys CopySelection = Keys.Control | Keys.C;

    // The terminal's quick keys (axChatCloud FR-5): a letter alone, Shift with it for the previous one.
    public const Keys Heading = Keys.H;
    public const Keys Input = Keys.I;
    public const Keys Output = Keys.O;
    public const Keys Paragraph = Keys.P;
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

    /// <summary>Every key above with its name, for the collision test.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All =
    [
        ("Go to the command field", GoToField),
        ("Go to the terminal", GoToTerminal),
        ("Latest output", LatestOutput),
        ("Send Escape to the shell", SendEscape),
        ("Interrupt (Ctrl+C to the shell)", Interrupt),
        ("Read to the end: Ctrl+Alt with a quick key letter", ReadToEnd),
        ("Bookmark this line", BookmarkLine),
        ("New session", NewSession),
        ("Restart shell", RestartShell),
        // The same name as axCalc's and axClip's (Ctrl+Shift+Delete clears a history in every window, 2026-11-26).
        ("Clear the history", ClearTranscript),
        ("Recent commands", RecentCommands),
        ("Say current folder", SayFolder),
        ("Background music on or off", ToggleMusic),
        ("Enter: send, or copy the line", Enter),
        ("Previous command (in the field)", OlderCommand),
        ("Next command, then what you typed (in the field)", NewerCommand),
        ("Escape: the guard, clear the selection or go to the field", Escape),
        ("Copy the selection", CopySelection),
        ("Heading", Heading),
        ("Input", Input),
        ("Output", Output),
        ("Paragraph", Paragraph),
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

    /// <summary>k and Shift+K: the bookmarks dropped with m; the Navigate menu reaches them too.</summary>
    private static readonly QuickKey BookmarkKey = new(Bookmark, "bookmark", l => l.Kind == LineKind.Bookmark);

    /// <summary>o and Shift+O: the output markers; Alt+3 goes to the newest one.</summary>
    private static readonly QuickKey OutputKey = new(Output, "output", l => l.Kind == LineKind.OutputMarker);

    /// <summary>
    /// The terminal's keys for the bundle's transcript view (SPEC.md AT-6.2): the kinds the terminal has, as data. A
    /// shell's rows are plain lines, so the kinds are the window's own: the markers, headings (the markers are level
    /// 1), paragraphs, system lines and bookmarks.
    /// </summary>
    public static readonly TranscriptKeys Transcript = new(
        QuickKeys:
        [
            new(Heading, "heading", l => l.HeadingLevel > 0),
            new(Input, "input", l => l.Kind == LineKind.InputMarker),
            OutputKey,
            // A paragraph is a line with text after a blank line, or the first line (axChatCloud FR-5's rule without Claude's kinds).
            new(Paragraph, "paragraph", l => l.Text.Length > 0, Previous: (_, p) => p.Text.Length == 0, ReadsWhole: true),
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
        Response: OutputKey,
        BookmarkToggle: BookmarkToggle,
        LineNumber: LineNumber,
        JumpBack: JumpBack,
        Enter: Enter,
        Escape: Escape,
        CopySelection: CopySelection,
        BookmarkLine: BookmarkLine,
        ReadToEnd: ReadToEnd);
}

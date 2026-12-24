using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// One command of a window (docs/axKit/app-kit.md AK-2): its menu label with its letter, its key from the window's key
/// table (<see cref="Keys.None"/> for a command that has none), what runs, and where the key acts (<see cref="When"/>,
/// null for anywhere in the window). The window makes its menu item and its key from this one record
/// (<see cref="AxKitForm.Add"/>, <see cref="AxKitForm.AddKey"/>), so that the menu, the key and the command palette
/// cannot disagree, and axKit Tools read each command's <see cref="Mark"/> off its menu item (<see cref="CommandPalette.MarkOf"/>).
/// </summary>
public sealed record Command(string Label, Keys Key, Action Run)
{
    /// <summary>Whether the key acts now (the list has the focus, the field has it); the menu item always runs.</summary>
    public Func<bool>? When { get; init; }

    /// <summary>What the command does beyond reading, for MCP; a change by default, but every command made in <c>src</c> states it (<c>CommandMarkTests</c>, docs/axKit/mcp.md MC-D7), since only act is asked of the user before a program runs it through axKit Tools.</summary>
    public CommandMark Mark { get; init; } = CommandMark.Change;

    /// <summary>
    /// Whether the text a run through axKit Tools gives the command is a path the command opens (axFile's Go to folder and Move to
    /// folder; docs/axKit/mcp.md MC-7.0): only such a command's text is judged as a path at
    /// the question and run as the full path the question named. Every other command runs the tool's text exactly as
    /// typed, and what it opens is judged where it opens.
    /// </summary>
    public bool TakesPath { get; init; }

    /// <summary>
    /// The text the command takes (<see cref="TextTaken"/>): what its click opens a field for, which a run through axKit Tools
    /// may fill (docs/axKit/mcp.md MC-7.9). Data alone, for the command inventory (MC-7.0, *The catalogue*); a command that
    /// <see cref="TakesPath"/> takes a path whatever this says. Written by hand where the command is made, and held both
    /// ways to the names of MC-7.9 through the inventory's rows (<c>CommandMarkTests</c>, the second reader's finding of
    /// 2026-12-20): a command whose click opens a notice's field or a field of the control area states it.
    /// </summary>
    public TextTaken Text { get; init; }

    /// <summary>
    /// Whether the command moves the caret or the row it reads from (Find, a heading, Go to line), whatever its
    /// <see cref="Mark"/> says (read stays the gate's word for what it changes). Data alone, for the command inventory's
    /// <c>moves</c> and what the contract says it gives back, the place (docs/axKit/app-kit.md AK-2.7); off by default.
    /// </summary>
    public bool Moves { get; init; }

    /// <summary>The text the command takes as the inventory has it: a path for a command that <see cref="TakesPath"/>, else <see cref="Text"/>.</summary>
    public TextTaken Takes => TakesPath ? TextTaken.Path : Text;

    /// <summary>
    /// What the command carries when it runs, for the question a run through axKit Tools asks (docs/axKit/mcp.md MC-7.3a): the
    /// exact text a field sends (for none, what the window's send does then: the empty line's words, which say what Enter alone does, <c>McpRun.EmptyLine</c>, or that nothing goes, <c>McpRun.SentOrNothing</c>), the key sent, a tool with its arguments, in words and raw
    /// beside them (<see cref="AxKit.Core.Mcp.RunPayload"/>, made by <c>McpRun</c>'s payload words); read at the
    /// moment of asking and again at the Yes. Declared by every act command that sends text or a key to a program
    /// (<c>CommandPayloadTests</c>); null for a command whose question names all it acts on (its target).
    /// </summary>
    public Func<AxKit.Core.Mcp.RunPayload>? Payload { get; init; }
}

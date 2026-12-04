using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// One command of a window (docs/axKit/app-kit.md AK-2): its menu label with its letter, its key from the window's key
/// table (<see cref="Keys.None"/> for a command that has none), what runs, and where the key acts (<see cref="When"/>,
/// null for anywhere in the window). The window makes its menu item and its key from this one record
/// (<see cref="AxKitForm.Add"/>, <see cref="AxKitForm.AddKey"/>), so that the menu, the key and the command palette
/// cannot disagree, and the AI tools read each command's <see cref="Mark"/> off its menu item (<see cref="CommandPalette.MarkOf"/>).
/// </summary>
public sealed record Command(string Label, Keys Key, Action Run)
{
    /// <summary>Whether the key acts now (the list has the focus, the field has it); the menu item always runs.</summary>
    public Func<bool>? When { get; init; }

    /// <summary>What the command does beyond reading, for MCP; a change by default, but every command made in <c>src</c> states it (<c>CommandMarkTests</c>, docs/axKit/mcp.md MC-D7), since only act is asked of the user before an AI tool runs it.</summary>
    public CommandMark Mark { get; init; } = CommandMark.Change;

    /// <summary>
    /// Whether the text an AI tool runs the command with is a path the command opens (axFile's Go to folder and Move to
    /// folder; docs/axKit/mcp.md MC-7.0, the look at 6da8155d, L5): only such a command's text is judged as a path at
    /// the question and run as the full path the question named. Every other command runs the tool's text exactly as
    /// typed, and what it opens is judged where it opens.
    /// </summary>
    public bool TakesPath { get; init; }

    /// <summary>
    /// What the command carries when it runs, for the question an AI tool's run asks (docs/axKit/mcp.md MC-7.3a; the
    /// lock-down, round 2, point 1): the exact text a field sends ("an empty line" for none), the key sent, a tool with
    /// its arguments, in words and raw beside them (<see cref="AxKit.Core.Mcp.RunPayload"/>, made by <c>McpRun</c>'s
    /// payload words); read at the moment of asking and again at the Yes. Declared by every act command that sends text
    /// or a key to a program (<c>CommandPayloadTests</c>); null for a command whose question names all it acts on (its target).
    /// </summary>
    public Func<AxKit.Core.Mcp.RunPayload>? Payload { get; init; }
}

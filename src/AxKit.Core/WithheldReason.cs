namespace AxKit.Core;

/// <summary>
/// Why a command is withheld from axKit Tools, a closed list taken from the reasons the code gave on 2026-12-20 (the
/// maintainer: "we should be very strategic and essential about any operation that is blocked from ai tools"). Every
/// withholding names one (<c>AxKit.Forms/CommandPalette.NeverForAxKitTools</c>; a key with no menu item is
/// <see cref="KeyAlone"/>), the command inventory writes it on the command's row
/// (<see cref="CommandCatalogue.Id(WithheldReason)"/>), and <c>tools\withheld.ps1</c> prints every withheld command by its
/// reason, in these words, for the maintainer to decide what to open. Data alone: nothing is said to a tool from it,
/// and the gate decides nothing by it. A new reason is a member here with its summary, which the page prints.
/// </summary>
public enum WithheldReason
{
    /// <summary>A setting kept for the user, which only the user changes (mcp.md MC-7.0, settings are the user's): the Options menu whole, every toggle, a hotkey, Start with Windows, and a command outside Options that only changes a kept setting (axFile's bookmarks, axMedia's speed, axMCP's Undo of Your servers, axTerminal's shells, axTask's top folder, axChatCloud's trust of a folder and its settings of Claude Code).</summary>
    Setting,

    /// <summary>The bundle's Window and axKit menus whole: what they hold reaches past the window (another app started, every window closed, another window brought to the front); a tool's ways across the apps are axkit_windows and axkit_open, which ask each app's door.</summary>
    AcrossWindows,

    /// <summary>A switch of axKit Tools themselves: an app's switches, a sensitive window's door, Add axKit to Claude Code and the log (app-kit.md AK-2.6, exception 3).</summary>
    ToolsDoor,

    /// <summary>AI help's own switch and what decides its run: Use Claude in axKit, the folders Claude may read, Claude's working folder and Claude Code's program (AK-2.6, exception 3; ai-help.md AH-1.1b).</summary>
    AiHelp,

    /// <summary>The command palette, which runs whatever line its field finds, withheld or act, as the user's own (security rule SR-10); a tool lists the commands through axkit_window_commands.</summary>
    Palette,

    /// <summary>Your reports, which sends to GitHub the reports the user chose to send: only the user (root rule 8).</summary>
    SendsReports,

    /// <summary>The licence with the user's agreements, which name his folders, repositories and files.</summary>
    Agreements,

    /// <summary>Opens a sensitive app, which axKit Tools never open (security rule SR-5).</summary>
    SensitiveApp,

    /// <summary>Puts in what the clipboard holds, which any program may have set and which a question asked inside a tool's call cannot read, so no question could show it (axFile's and the editors' Paste).</summary>
    Clipboard,

    /// <summary>axTemplate's Put in: the template filled with the clipboard's text and the other program's selection, read after the window hides, so no question could show it whole before it is typed (axTemplate TP-D7).</summary>
    PutIn,

    /// <summary>Makes, renames, changes, archives or copies a template, or undoes such a change: a template is the user's own text (axTemplate TP-D7).</summary>
    Template,

    /// <summary>Hands on a protected value: axPass's copy of a password or a user name, which puts it where any program reads it (mcp.md MC-4.1), or an axTask action that has a hidden field.</summary>
    Secret,

    /// <summary>What axChatCloud answers yes by itself to Claude Code's permission questions, never set or answered through axKit Tools (axChatCloud FR-14.6, FR-14.7).</summary>
    Permission,

    /// <summary>The signed approval of an outside report and its passphrase (axTask OR-5.4).</summary>
    Approval,

    /// <summary>A question whose every answer is the user's own decision about his priorities, which a run's default button would answer (axTask's Review due items, TK-4.12).</summary>
    UsersDecision,

    /// <summary>What it does cannot be shown whole in the question: axAutomate's Run plays every step of a workflow, a command line among them; axPass's Open URL sends an address the question does not name.</summary>
    NotShownWhole,

    /// <summary>In a sensitive app, whatever its door: takes away for good, with no undo, what the user keeps (axClip's Clear history and Remove, axChatLocal's Forget the kept key).</summary>
    GoneForGood,

    /// <summary>Ends a program and every process it started (axChatLocal's Stop the server), whatever the door.</summary>
    EndsAProgram,

    /// <summary>A key with no menu item: axKit Tools list and run menu items alone.</summary>
    KeyAlone,
}

/// <summary>The words of the command inventory for <see cref="KeyKind"/>, <see cref="TextTaken"/> and <see cref="WithheldReason"/>: each member's name with its first letter small ("moves", "path", "keyAlone"); none for <see cref="TextTaken.None"/>.</summary>
public static class CommandCatalogue
{
    /// <summary>A key's kind as the inventory writes it: "moves", "reads", "acts".</summary>
    public static string Id(KeyKind kind) => Small(kind.ToString());

    /// <summary>A command's text as the inventory writes it: empty for none, else "path", "name", "free".</summary>
    public static string Id(TextTaken text) => text == TextTaken.None ? string.Empty : Small(text.ToString());

    /// <summary>A reason as the inventory writes it: "setting", "acrossWindows", "keyAlone".</summary>
    public static string Id(WithheldReason reason) => Small(reason.ToString());

    private static string Small(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}

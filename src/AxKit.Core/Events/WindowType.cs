namespace AxKit.Core.Events;

/// <summary>
/// The types of window of axKit (docs/axKit/framework.md; docs/axKit/components.json, "window types", whose ids are
/// these names in small letters, <c>ComponentsTests</c>): every app's window is one of them. It is the value the kind
/// <see cref="EventKind.WindowOpened"/> carries (docs/axKit/events.md EV-3.1), so that the sound of a window opening
/// says which type opened (<see cref="EventPresenter.PartsOf"/>); a window of none of them carries none.
/// </summary>
public enum WindowType
{
    /// <summary>The text editor shell (axDown, axJSON, axRead).</summary>
    Editor,

    /// <summary>The conversation window, and the console window over it for a program (axCalc, axTerminal, axChatCloud, axChatLocal).</summary>
    Conversation,

    /// <summary>The item window, the bundle's navigator (axFile, axMedia, axList, axProcess, axWorkflow, axTemplate's browser, axPass, axMCP).</summary>
    Navigator,

    /// <summary>The hotkey window (axOpen, axClipboard, axHelp, axTemplate's launcher).</summary>
    Hotkey,
}

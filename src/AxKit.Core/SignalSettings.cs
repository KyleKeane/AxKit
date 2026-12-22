namespace AxKit.Core;

/// <summary>
/// The sounds and the attention signals a conversation window remembers beyond <see cref="WindowSettings"/>: the
/// chimes, the working music, the taskbar flash and the louder alert in the background. The two console windows have
/// them through <see cref="ConsoleSettings"/>, and axChatLocal's settings take them directly; the window base that
/// reads them is <c>AxKit.Forms/ConversationForm</c>'s signals. Every property keeps the JSON name the console
/// windows' settings files hold.
/// </summary>
public abstract class SignalSettings : WindowSettings
{
    /// <summary>The chimes: ready, sent, replying, done, question (axChatCloud FR-7.3, axTerminal AT-5.1, axChatLocal CH-8.1). The key keeps its 1.0 name.</summary>
    public bool SoundOnBell { get; set; } = true;

    /// <summary>A soft music loop while the program works (axChatCloud FR-7.9, axTerminal AT-5.5, axChatLocal CH-4.4).</summary>
    public bool WorkingMusic { get; set; }

    /// <summary>The taskbar button flashes when the program is done or asks while the window is in the background.</summary>
    public bool FlashTaskbar { get; set; } = true;

    /// <summary>A longer, louder call in place of the done or question chime while the window is in the background (axChatCloud FR-7.3).</summary>
    public bool BackgroundAlert { get; set; }

    /// <summary>
    /// A question that arrives by itself while the conversation view has the focus takes the focus at once, as every
    /// question did before 2026-12-22 (Options, General, Go to a question as it arrives while I read the conversation).
    /// Off in a new install: the question is shown in its place and the focus stays where the user reads
    /// (<see cref="QuestionOpening.StaysWithReader"/>; the maintainer, 2026-12-22, "it should not do that as a default").
    /// </summary>
    public bool GoToQuestionsWhileReading { get; set; }
}

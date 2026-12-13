namespace AxKit.Core.Audio;

/// <summary>
/// The one decision of the working music of a conversation window (axChatCloud FR-7.9, axTerminal AT-5.5): it plays
/// exactly while the user's option is on and the window's source works (a console window's program running and busy,
/// <c>ConsoleForm.SourceWorking</c>). The window asks <see cref="Follow"/> at every change of either (each change of
/// the conversation, the option's switch, the program's start and end), whichever source feeds it, and starts or stops
/// the music only when the answer is a change. Pure, so that the switch is tested without a window
/// (<c>MusicSwitchTests</c>, and over the stream's model in axChatCloud's tests).
/// </summary>
public sealed class MusicSwitch
{
    /// <summary>Whether the music plays now, by the last answer of <see cref="Follow"/>.</summary>
    public bool On { get; private set; }

    /// <summary>True when the music is to start or stop now (<see cref="On"/> says which); false when it stays as it is.</summary>
    public bool Follow(bool option, bool working)
    {
        var play = option && working;
        if (play == On)
        {
            return false;
        }

        On = play;
        return true;
    }
}

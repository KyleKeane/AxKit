using System.Runtime.InteropServices;
using AxKit.Core.Audio;
using AxKit.Core.Events;

namespace AxKit.Forms;

public abstract partial class ConsoleForm
{
    // ---- the attention signals and the music (axChatCloud FR-7.3, FR-7.9; axTerminal AT-5.1, AT-5.5) ----

    /// <summary>The working music's one decision: whether it plays, and when it starts or stops.</summary>
    private readonly MusicSwitch _music = new();

    /// <summary>
    /// The chime (two equal notes for a question, three falling notes when the program is done) and the taskbar
    /// flash that go with an attention announcement; without <paramref name="chime"/> only the flash (axChatCloud's
    /// control area plays the notice chime for what it shows). While the window is in the background the alert,
    /// when it is on, plays in place of any chime: it is the one sound meant to carry into another window.
    /// </summary>
    protected void Signal(bool question, bool chime = true)
    {
        var away = !ContainsFocus;
        if (ConsoleSettings.BackgroundAlert && away)
        {
            EventDoor.Raise(EventKind.CalledFromBehind);
        }
        else if (ConsoleSettings.SoundOnBell && chime)
        {
            if (question)
            {
                EventDoor.Raise(EventKind.ProgramAsks, EventSound.Question);
            }
            else
            {
                EventDoor.Raise(EventKind.TurnDone);
            }
        }

        if (ConsoleSettings.FlashTaskbar && away && IsHandleCreated)
        {
            User32.FlashUntilForeground(Handle);
        }
    }

    /// <summary>
    /// The working music plays exactly while <see cref="Working"/> says so: it starts with the first busy frame and
    /// stops with the frame in which the program is done, asks, or was stopped, and at once when the option is
    /// turned off. The one place the music starts and stops (<see cref="MusicSwitch"/>), for every source of the
    /// window: a pseudo console or axChatCloud's stream alike, since <see cref="ProcessRunning"/> and
    /// <see cref="Working"/> are the window's own answers for its source.
    /// </summary>
    protected void UpdateMusic()
    {
        if (_music.Follow(ConsoleSettings.WorkingMusic, ProcessRunning, Working))
        {
            EventDoor.Working(_music.On);
        }
    }

    /// <summary>
    /// The window's music key (Ctrl+M in both tables) anywhere in the window: the music option flips through its menu item (<see cref="CreateMusicItem"/>),
    /// which applies and saves it, and the result is said. The option is the one switch of every looping sound: the
    /// working music, and the recurring sounds of work in the background a window has (<see cref="LoopRuns"/>);
    /// when none of them runs at that moment nothing is heard yet, which is said too.
    /// </summary>
    protected void ToggleMusic()
    {
        if (_musicItem is null)
        {
            return;
        }

        _musicItem.Checked = !_musicItem.Checked;
        Announce(!ConsoleSettings.WorkingMusic ? "Background music off" : _music.On || LoopRuns ? "Background music on" : "Background music on, nothing is running", true);
    }

    /// <summary>A looping sound of the window's own besides the working music has something to play (axChatCloud: work in the background).</summary>
    protected virtual bool LoopRuns => false;
}

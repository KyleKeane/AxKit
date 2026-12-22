using AxKit.Core;
using AxKit.Core.Audio;
using AxKit.Core.Events;
using AxKit.Core.Transcript;

namespace AxKit.Forms;

/// <summary>
/// The sounds and the attention signals of a conversation window whose settings have them (<see cref="SignalSettings"/>):
/// the console window's (axChatCloud, axTerminal) and axChatLocal's. A window whose settings have none (axCalc)
/// places none of these items and raises no signal.
/// </summary>
public abstract partial class ConversationForm
{
    // ---- the attention signals and the music (axChatCloud FR-7.3, FR-7.9; axTerminal AT-5.1, AT-5.5; axChatLocal CH-4.4) ----

    /// <summary>The working music's one decision: whether it plays, and when it starts or stops.</summary>
    private readonly MusicSwitch _music = new();

    private ToolStripMenuItem? _musicItem;

    /// <summary>The window's sounds and signals: its settings, which are <see cref="SignalSettings"/> wherever a member of this part is used.</summary>
    private SignalSettings Signals => (SignalSettings)Settings;

    /// <summary>
    /// The chime (two equal notes for a question, three falling notes when the program is done) and the taskbar
    /// flash that go with an attention announcement; without <paramref name="chime"/> only the flash (axChatCloud's
    /// control area plays the notice chime for what it shows). While the window is in the background the alert,
    /// when it is on, plays in place of any chime: it is the one sound meant to carry into another window.
    /// </summary>
    protected void Signal(bool question, bool chime = true)
    {
        var away = !ContainsFocus;
        if (Signals.BackgroundAlert && away)
        {
            EventDoor.Raise(EventKind.CalledFromBehind);
        }
        else if (Signals.SoundOnBell && chime)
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

        if (Signals.FlashTaskbar && away && IsHandleCreated)
        {
            User32.FlashUntilForeground(Handle);
        }
    }

    /// <summary>
    /// Whether the window's source is at work now, for the working music (<see cref="UpdateMusic"/>): the console
    /// window's program running and busy, axChatLocal's request before its first words. Nothing by default.
    /// </summary>
    protected virtual bool SourceWorking => false;

    /// <summary>
    /// The working music plays exactly while <see cref="SourceWorking"/> says so: it starts with the first busy frame
    /// and stops with the frame in which the program is done, asks, or was stopped, and at once when the option is
    /// turned off. The one place the music starts and stops (<see cref="MusicSwitch"/>), for every source of the
    /// window: a pseudo console, axChatCloud's stream and axChatLocal's requests alike, since
    /// <see cref="SourceWorking"/> is the window's own answer for its source.
    /// </summary>
    protected void UpdateMusic()
    {
        if (_music.Follow(Signals.WorkingMusic, SourceWorking))
        {
            EventDoor.Working(_music.On);
        }
    }

    /// <summary>
    /// The window's music key (Ctrl+M in every table that has it) anywhere in the window: the music option flips through its menu item (<see cref="CreateMusicItem"/>),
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
        Announce(!Signals.WorkingMusic ? "Background music off" : _music.On || LoopRuns ? "Background music on" : "Background music on, nothing is running", true);
    }

    /// <summary>A looping sound of the window's own besides the working music has something to play (axChatCloud: work in the background).</summary>
    protected virtual bool LoopRuns => false;

    // ---- the Options items over these settings (docs/axKit/framework.md FW-4.1) ----

    /// <summary>Options → Sounds → the chimes, with the window's words for what they are for ("&amp;Chimes: ready, sent, replying, done, question").</summary>
    protected ToolStripMenuItem CreateChimesItem(string text) =>
        Toggle(text, Signals.SoundOnBell, v => ChangeSettings<SignalSettings>(s => s.SoundOnBell = v));

    /// <summary>Options → Sounds → Background music …, made with the window's words and key, the key a command that flips it from anywhere (<see cref="ToggleMusic"/>).</summary>
    protected ToolStripMenuItem CreateMusicItem(string text, Keys key)
    {
        AddKey(KeyKind.Acts, new Command("Background music on or off", key, ToggleMusic) { Mark = CommandMark.Change });
        _musicItem = Toggle(text, Signals.WorkingMusic, v =>
        {
            ChangeSettings<SignalSettings>(s => s.WorkingMusic = v);
            UpdateMusic();
        });
        _musicItem.ShortcutKeyDisplayString = BundleKeys.Text(key);
        return _musicItem;
    }

    /// <summary>
    /// When … is done, in Options (in axChatCloud, the Claude Code menu): the word "Done", the taskbar button's flash,
    /// and the louder alert while the window is in the background. The app gives the menu's name ("When Claude is
    /// &amp;done") and its own switch for the word, which each app keeps in its own settings under its own name.
    /// </summary>
    protected ToolStripMenuItem CreateDoneMenu(string name, bool announceDone, Action<bool> setAnnounceDone)
    {
        var done = new ToolStripMenuItem(name);
        done.DropDownItems.Add(Toggle("&Announce \"Done\"", announceDone, setAnnounceDone));
        done.DropDownItems.Add(Toggle("&Flash the taskbar button", Signals.FlashTaskbar, v => ChangeSettings<SignalSettings>(s => s.FlashTaskbar = v)));
        done.DropDownItems.Add(Toggle("&Louder alert when the window is in the background", Signals.BackgroundAlert, v => ChangeSettings<SignalSettings>(s => s.BackgroundAlert = v)));
        return done;
    }

    /// <summary>
    /// Options → General → Go to a question as it arrives while I read the conversation (the view's own name in place of
    /// "conversation"): the user's switch of <see cref="QuestionStaysWithReader"/> (<see cref="SignalSettings.GoToQuestionsWhileReading"/>,
    /// off in a new install; the maintainer, 2026-12-22). On, a question that arrives by itself takes the focus from the
    /// view as every question did before; off, it is shown in its place and the focus stays where the user reads.
    /// </summary>
    protected ToolStripMenuItem CreateQuestionFocusItem() =>
        Toggle($"&Go to a question as it arrives while I read the {_transcriptName.ToLowerInvariant()}", Signals.GoToQuestionsWhileReading, v => ChangeSettings<SignalSettings>(s => s.GoToQuestionsWhileReading = v));

    /// <summary>The Speak replies choices of Options → Speech in menu order (axChatCloud FR-7.4, axChatLocal CH-4.4); the text without its mnemonic is what the choice announces.</summary>
    protected static readonly (ReplySpeechMode Mode, string Text)[] ReplySpeechChoices =
    [
        (ReplySpeechMode.None, "Speak replies: &none"),
        (ReplySpeechMode.FirstLines, "Speak replies: &first lines"),
        (ReplySpeechMode.All, "Speak replies: &all lines"),
    ];
}

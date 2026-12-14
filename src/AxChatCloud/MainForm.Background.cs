using AxChatCloud.Core;
using AxChatCloud.Core.Transcript;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- work in the background (FR-7.10): the number, its sounds, its optional words, and the answer on demand ----
    //
    // The rules are AxChatCloud.Core's BackgroundWork; this file wires them to the model, the sounds and the settings.
    // What the model shows is compared with what was last signalled only after it has stood still for a moment
    // (BackgroundSettleMs), so that a start or an end is one sound however many lines tell of it.

    /// <summary>How long the background work must look the same before a change of it is signalled.</summary>
    private const int BackgroundSettleMs = 700;

    private readonly System.Windows.Forms.Timer _backgroundSettle = new() { Interval = BackgroundSettleMs };

    /// <summary>How often the recurring chords' timer asks whether a chord is due: fine enough that a pause of 2 s is 2 s, and that a chord held for a reply comes soon after it.</summary>
    private const int BackgroundChordCheckMs = 250;

    /// <summary>The recurring chords while background work runs: the timer asks <see cref="_backgroundChords"/> whether one is due.</summary>
    private readonly System.Windows.Forms.Timer _backgroundChordTimer = new() { Interval = BackgroundChordCheckMs };

    /// <summary>When the chords play and which (FR-7.10): Core's schedule, with the shared random numbers.</summary>
    private readonly BackgroundChords _backgroundChords = new(AxKit.Core.Audio.AmbientSounds.ChordNames.Count, Random.Shared.Next);

    /// <summary>What the model showed at the last change, by which a change that leaves the background work as it was costs a few comparisons.</summary>
    private string? _backgroundSeenText;
    private IReadOnlyList<BackgroundAgent> _backgroundSeenAgents = [];

    /// <summary>What was last signalled: the sounds and the words are for the change from this.</summary>
    private BackgroundCount _backgroundHeard = BackgroundCount.None;
    private IReadOnlyList<BackgroundAgent> _backgroundAgentsHeard = [];

    private ChoiceItems<int>? _pauseItems;

    /// <summary>Called once from the constructor.</summary>
    private void WireBackground()
    {
        _backgroundSettle.Tick += (_, _) =>
        {
            _backgroundSettle.Stop();
            BackgroundSettled();
        };
        _backgroundChordTimer.Tick += (_, _) => PlayBackgroundChord();
    }

    /// <summary>The number now (FR-7.10): the agents named and what the words count; nothing while Claude is stopped.</summary>
    private BackgroundCount BackgroundNow =>
        ProcessRunning ? BackgroundWork.Count(_model.Background, _model.BackgroundAgents.Count) : BackgroundCount.None;

    /// <summary>At every change of the model: when what it shows of the background work differs from the last, the settle starts again.</summary>
    private void WatchBackground()
    {
        if (ReferenceEquals(_backgroundSeenAgents, _model.BackgroundAgents) && string.Equals(_backgroundSeenText, _model.Background, StringComparison.Ordinal))
        {
            return;
        }

        _backgroundSeenText = _model.Background;
        _backgroundSeenAgents = _model.BackgroundAgents;
        _backgroundSettle.Stop();
        _backgroundSettle.Start();
    }

    /// <summary>The background work has stood still: a change from what was last signalled gets its one sound, and its words when the user asked for them.</summary>
    private void BackgroundSettled()
    {
        var now = BackgroundNow;
        var agents = ProcessRunning ? _model.BackgroundAgents : [];
        var changes = AgentPanel.Changes(_backgroundAgentsHeard, agents);
        var sound = BackgroundWork.Sound(_backgroundHeard, now, changes);
        var before = _backgroundHeard;
        _backgroundHeard = now;
        _backgroundAgentsHeard = agents;
        if (sound != BackgroundSound.None)
        {
            if (_settings.SoundOnBackgroundWork)
            {
                if (sound == BackgroundSound.Start)
                {
                    EventDoor.Raise(EventKind.BackgroundStarted);
                }
                else
                {
                    EventDoor.Raise(EventKind.BackgroundFinished);
                }
            }

            if (_settings.SayBackgroundWork && BackgroundWork.ChangeSaid(BackgroundWork.ChangeLines(before, now, changes)) is { } words)
            {
                // Never interrupting: behind a reply being read, joined to what the window says at the same moment (AX-7.3).
                // "In the background: " once at the head (FR-7.10).
                Announce(words, false);
            }
        }

        FollowBackgroundChords();
    }

    /// <summary>Claude stopped or starts again: nothing runs, and its going is no end to signal.</summary>
    private void ForgetBackground()
    {
        _backgroundSettle.Stop();
        _backgroundChordTimer.Stop();
        _backgroundHeard = BackgroundCount.None;
        _backgroundAgentsHeard = [];
    }

    /// <summary>
    /// The chords' timer runs while something runs and the setting is on; at zero it stops, so no new chord starts,
    /// and a chord that sounds rings out. The first chord comes at the first tick.
    /// </summary>
    private void FollowBackgroundChords()
    {
        if (_settings.BackgroundPulse && _backgroundHeard.Total > 0)
        {
            _backgroundChordTimer.Start();
        }
        else
        {
            _backgroundChordTimer.Stop();
        }
    }

    /// <summary>
    /// A tick of the chords' timer: a chord when one is due (<see cref="BackgroundChords.Next"/>: the last one and its
    /// pause over), with a tone for each thing running now. Chords play under speech too: held back while a reply was
    /// estimated to be read, they were never heard (the user, 2026-11-15), since Claude speaks most of the time work
    /// runs. A window put away is silent through <see cref="EventDoor.Muted"/>.
    /// </summary>
    private void PlayBackgroundChord()
    {
        if (_backgroundHeard.Total == 0 || !ProcessRunning)
        {
            _backgroundChordTimer.Stop();
            return;
        }

        // Background music on or off (Ctrl+M) is the one switch of every looping sound (FR-7.9): with it off, no chord.
        if (!ConsoleSettings.WorkingMusic)
        {
            return;
        }

        var now = Environment.TickCount64;
        if (_backgroundChords.Next(now, _backgroundHeard.Total, _settings.BackgroundChordPauseSeconds, held: false) is { } chord)
        {
            EventDoor.BackgroundRunning(chord.Chord, chord.Things);
        }
    }

    /// <summary>Claude Code, What runs in the background (<see cref="AxChatCloudKeys.BackgroundWork"/>, F8): the number, each shell's description, each agent's type and description, on demand.</summary>
    private void SayBackgroundWork() => Announce(BackgroundWorkWords, true);

    /// <summary>The chords have something to play, for the words of the music key (Ctrl+M): work runs in the background and their own switch is on.</summary>
    protected override bool LoopRuns => _settings.BackgroundPulse && _backgroundHeard.Total > 0 && ProcessRunning;

    /// <summary>What F8 says, also what a typed /tasks keeps in the conversation over the stream.</summary>
    private string BackgroundWorkWords => BackgroundWork.Said(BackgroundNow, ProcessRunning ? _model.BackgroundAgents : [], ProcessRunning ? _model.BackgroundShells : []);

    /// <summary>
    /// Claude Code, Background work (FR-7.10): the two sounds, the words, and the pause between the recurring chords.
    /// W, since What runs in the background beside it has B.
    /// </summary>
    private ToolStripMenuItem CreateBackgroundMenu()
    {
        var menu = new ToolStripMenuItem("Background &work");
        menu.DropDownItems.Add(Toggle("Play a &sound when background work starts and ends", _settings.SoundOnBackgroundWork, v => ChangeSettings<AppSettings>(s => s.SoundOnBackgroundWork = v)));
        menu.DropDownItems.Add(Toggle("Play a sound &while background work runs", _settings.BackgroundPulse, v =>
        {
            ChangeSettings<AppSettings>(s => s.BackgroundPulse = v);
            FollowBackgroundChords();
        }));
        menu.DropDownItems.Add(Toggle("Sa&y background work as it starts and ends", _settings.SayBackgroundWork, v => ChangeSettings<AppSettings>(s => s.SayBackgroundWork = v)));
        menu.DropDownItems.Add(new ToolStripSeparator());
        _pauseItems = new ChoiceItems<int>(menu, BackgroundChords.PauseSeconds.Select(seconds => (seconds, PauseChoice(seconds))), _settings.BackgroundChordPauseSeconds, SetPauseSeconds);
        return menu;
    }

    /// <summary>"A pause of &amp;2 seconds between chords": the choice's text, its number the mnemonic (the first digit; for 20, whose 2 is taken by 2, its 0).</summary>
    private static string PauseChoice(int seconds) =>
        seconds >= 10 && BackgroundChords.PauseSeconds.Contains(seconds / 10)
            ? $"A pause of {seconds / 10}&{seconds % 10} seconds between chords"
            : $"A pause of &{seconds} seconds between chords";

    private void SetPauseSeconds(int seconds)
    {
        ChangeSettings<AppSettings>(s => s.BackgroundChordPauseSeconds = seconds);
        _pauseItems?.Check(seconds);
        // The menu closes on a choice, so the choice is said (AX-6.4).
        Announce(AxKit.Core.MenuText.Plain(PauseChoice(seconds)), true);
    }
}

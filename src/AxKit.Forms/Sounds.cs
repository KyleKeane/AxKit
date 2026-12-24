using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Core.Audio;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The app's sounds (axChatCloud FR-7.3, FR-7.8, FR-7.9), played through winmm wave-out devices that are opened at the
/// first sound and stay open for the life of the process (D31). Every sound is generated once, pinned and prepared
/// for its device; playing it is a single <c>waveOutWrite</c>, which queues the buffer behind whatever is playing. A
/// chime clears the queue first, so it is never delayed and a tick never cuts it short; only the sound of a window
/// opening is never cleared, and a chime waits behind it (AX-7.11a, <see cref="Opening"/>). A tick is dropped while its
/// own buffer is still queued, so ticks never pile up, and a tick that arrives during a chime follows the chime.
/// <c>PlaySound</c>, which opens and closes the device for every call, would make ticks in quick succession stutter
/// and back up. The working music is the one sound that loops: one buffer written once with the loop flags, on a
/// second device of its own, where no chime's reset can cut it off and no tick waits behind it, and stopped with a
/// reset of that device. The recurring chords of background work (FR-7.10), 4.6 s each, have a third device for the
/// same reasons; they are made off the UI thread at their first use. UI thread only.
///
/// Internal (docs/axKit/events.md EV-5.1): no window and no control plays a sound from here. They
/// raise a kind of event at the door, <see cref="EventDoor"/>, which is this class's one caller; an app cannot name
/// this class at all, and inside these shared pieces <c>EventDoorTests</c> holds it. The automation channel listens
/// to <see cref="Played"/>.
/// </summary>
internal static class Sounds
{
    private const uint WAVE_MAPPER = 0xFFFFFFFF;
    private const int WHDR_BEGINLOOP = 0x0004;
    private const int WHDR_ENDLOOP = 0x0008;
    private const int WHDR_INQUEUE = 0x0010;

    /// <summary>A sound: its samples, pinned, and the wave header the device reads and writes, in unmanaged memory.</summary>
    private sealed class Sound
    {
        // Here and not in Sounds itself: a field of Sounds read would make every sound of the bundle first, and the sound
        // of a window opening is made and played before any of them (Opening).
        public static readonly int HeaderSize = Marshal.SizeOf<WAVEHDR>();
        private static readonly int FlagsOffset = (int)Marshal.OffsetOf<WAVEHDR>(nameof(WAVEHDR.dwFlags));
        private static readonly int LoopsOffset = (int)Marshal.OffsetOf<WAVEHDR>(nameof(WAVEHDR.dwLoops));

        public Sound(byte[] wav, bool loops = false)
        {
            var data = GCHandle.Alloc(wav, GCHandleType.Pinned).AddrOfPinnedObject();
            Header = Marshal.AllocHGlobal(HeaderSize);
            var header = new WAVEHDR { lpData = data + WaveTone.HeaderLength, dwBufferLength = (uint)(wav.Length - WaveTone.HeaderLength) };
            Marshal.StructureToPtr(header, Header, false);
            Loops = loops;
        }

        public nint Header { get; }

        /// <summary>Once written, plays again without end until its device is reset.</summary>
        public bool Loops { get; }

        /// <summary>The device has not finished with the buffer: written and not yet played to the end.</summary>
        public bool Queued => (Marshal.ReadInt32(Header, FlagsOffset) & WHDR_INQUEUE) != 0;

        /// <summary>Marks the buffer as a loop of itself without end: set before each write, after the header was prepared (which wants the flags clear).</summary>
        public void MarkLoop()
        {
            Marshal.WriteInt32(Header, FlagsOffset, Marshal.ReadInt32(Header, FlagsOffset) | WHDR_BEGINLOOP | WHDR_ENDLOOP);
            Marshal.WriteInt32(Header, LoopsOffset, -1);
        }
    }

    /// <summary>One wave-out device and the sounds prepared for it: opened at the first sound, closed when a write fails, silent for the run when it cannot open.</summary>
    private sealed class Device
    {
        private readonly string _name;
        private readonly List<Sound> _sounds;
        private nint _handle;
        private bool _failed;

        public Device(string name, params Sound[] sounds)
        {
            _name = name;
            _sounds = [.. sounds];
        }

        /// <summary>
        /// One more sound for this device, made after the device (a chord of background work, made at its first use):
        /// prepared at once when the device is open, with the others when it opens.
        /// </summary>
        public void Add(Sound sound)
        {
            _sounds.Add(sound);
            if (_handle == 0 || _failed)
            {
                return;
            }

            var result = waveOutPrepareHeader(_handle, sound.Header, Sound.HeaderSize);
            if (result != 0)
            {
                // As after a failed write: closed, and the next sound opens the device and prepares every sound again.
                Log.Error($"waveOutPrepareHeader failed with {result}; the {_name} device is reopened at the next sound");
                Close();
            }
        }

        /// <summary>
        /// More sounds for this device, after the ones it was made with (<see cref="Add"/> for each): the chimes' device
        /// is made with the sounds of a window opening, and every other sound joins it when the sounds are made.
        /// </summary>
        public Device Also(params Sound[] sounds)
        {
            foreach (var sound in sounds)
            {
                Add(sound);
            }

            return this;
        }

        /// <summary>
        /// The sounds nothing cuts short (the sound of a window opening, AX-7.11a): while one of them is still queued, a
        /// sound that would clear the queue waits behind it instead, so that what the window says as it comes up (its
        /// entry sound, its first chime) follows the opening and never stops it.
        /// </summary>
        public IReadOnlyList<Sound> Unbroken { get; init; } = [];

        private bool UnbrokenQueued()
        {
            foreach (var sound in Unbroken)
            {
                if (sound.Queued)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Queues the sound; with <paramref name="replace"/> it first stops and drops whatever is queued (unless an <see cref="Unbroken"/> sound is), otherwise it is skipped while it is queued itself.</summary>
        public void Play(Sound sound, bool replace)
        {
            if (_failed)
            {
                return;
            }

            try
            {
                if (_handle == 0 && !Open())
                {
                    return;
                }

                if (replace && !UnbrokenQueued())
                {
                    waveOutReset(_handle);
                }
                else if (sound.Queued)
                {
                    return;
                }

                if (sound.Loops)
                {
                    sound.MarkLoop();
                }

                var result = waveOutWrite(_handle, sound.Header, Sound.HeaderSize);
                if (result != 0)
                {
                    // The device went away (unplugged, switched): the next sound opens the current one.
                    Log.Error($"waveOutWrite failed with {result}; the {_name} device is reopened at the next sound");
                    Close();
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                // No winmm on this Windows: log once and stay quiet; the announcements still work.
                _failed = true;
                Log.Error($"No {_name} on this Windows", ex);
            }
        }

        /// <summary>Stops and drops whatever is queued; nothing while the device is not open.</summary>
        public void Reset()
        {
            if (_handle != 0)
            {
                waveOutReset(_handle);
            }
        }

        /// <summary>Opens the default output device for the sounds' format (16-bit mono PCM) and prepares every sound's buffer for it.</summary>
        private bool Open()
        {
            var format = new WAVEFORMATEX
            {
                wFormatTag = 1, // PCM
                nChannels = 1,
                nSamplesPerSec = WaveTone.SampleRate,
                nAvgBytesPerSec = WaveTone.SampleRate * 2,
                nBlockAlign = 2,
                wBitsPerSample = 16,
            };
            var result = waveOutOpen(out _handle, WAVE_MAPPER, ref format, 0, 0, 0);
            if (result != 0)
            {
                _handle = 0;
                _failed = true;
                Log.Error($"waveOutOpen failed with {result}; no {_name} this run");
                return false;
            }

            foreach (var sound in _sounds)
            {
                result = waveOutPrepareHeader(_handle, sound.Header, Sound.HeaderSize);
                if (result != 0)
                {
                    Log.Error($"waveOutPrepareHeader failed with {result}; no {_name} this run");
                    Close();
                    _failed = true;
                    return false;
                }
            }

            return true;
        }

        private void Close()
        {
            waveOutReset(_handle);
            foreach (var sound in _sounds)
            {
                waveOutUnprepareHeader(_handle, sound.Header, Sound.HeaderSize);
            }

            waveOutClose(_handle);
            _handle = 0;
        }
    }

    /// <summary>
    /// The sound <paramref name="name"/> as the user's own file gives it (AX-7.12, <see cref="CustomSounds"/>), read once
    /// as the sounds are made, or the built-in one; never in a test run, whose sounds are recorded and not played. A file
    /// not used is said in the log. (A method, not a field: the fields below are made in their order, before any field
    /// after them.)
    /// </summary>
    private static byte[] Own(string name, byte[] made) =>
        AutomationEnvironment.Requested ? made : CustomSounds.Or(AppPaths.SoundsFolder, name, made, problem => Log.Info(problem));

    // A typewriter-like strike, a burst of noise over a 1.5 kHz tone that dies away within 10 ms: a line from Claude
    // arrived (a sound the user likes; softer versions, heard in 2.4.0, went unheard under speech). A tiny mouth pop,
    // 30 ms, its pitch falling from 700 towards 300 Hz: a tool call arrived. Chosen by the user by ear on 2026-11-15, the first of three
    // pops ("something more like a tiny mouth pop so it is not elongated"); two lower knocks of noise and tone, 650 and
    // 850 Hz, at 0.5, he heard as jarring.
    private static readonly Sound LineTick = new(Own("click", WaveTone.Strikes(0.4, 10, 0.5, 1500)));
    private static readonly Sound ToolPop = new(Own("tool", WaveTone.Pop(0.3, 700, 300, 0.006, 0.030)));

    // C6 alone, a high ping: Claude is ready. A quick swoop downward: the message went out (chosen by the maintainer
    // by ear on 2026-12-21 from candidates played with their names; it falls because what goes away from the user
    // falls in pitch, his rule of that day; a change is his ear's). C5, E5, G5 up to a long note:
    // Claude starts replying. The same notes down, G5, E5, C5: the turn is done. Two E5s: Claude needs an answer.
    // A quick C6-E6 trill: the answer notice opened in place of the conversation.
    private static readonly Sound ReadyChime = new(Own("ready", WaveTone.Notes(0.35, (1046.5, 120))));
    private static readonly Sound SentChime = new(Own("sent", WaveTone.Swoops(0.4, 1400, 300, 120, 1)));

    // The three sounds of a charged answer (AX-6.4), chosen by the maintainer by ear on 2026-12-20 from candidates
    // played with their names, built number for number as he heard them: "rise and hold", a swoop up and a held note,
    // for the first Enter in the list of a question that arrived by itself; "one fall", the swoop down, for the charge
    // lost; "the sent note then away", the low note the sent sound had until 2026-12-21 and the same swoop away, a little longer, so the two sends are heard as kin, for the second Enter that sends it
    // ("similar to the message sent noise, but distinctive since it is a charged send"). A change of any of the three
    // is the maintainer's ear's.
    private static readonly Sound ChargedChime = new(Own("charged", WaveTone.Joined(WaveTone.Swoops(0.4, 300, 1000, 200, 1), WaveTone.Notes(0.3, (1000, 120)))));
    private static readonly Sound ChargeLostChime = new(Own("charge-lost", WaveTone.Swoops(0.4, 1000, 300, 200, 1)));
    private static readonly Sound ChargedSentChime = new(Own("charged-sent", WaveTone.Joined(WaveTone.Notes(0.35, (440, 80)), WaveTone.Swoops(0.4, 1400, 300, 160, 1))));
    // Three short struck notes falling, G5, D5, G4, 60 ms each, "like a mallet closing a lid": the second Escape that
    // leaves the list of a question that arrived by itself, or Shift+Escape. The maintainer's pick by ear of
    // 2026-12-24 from three candidates ("a different closing noise since it is not a send"); a change is his ear's.
    private static readonly Sound ChargedCloseChime = new(Own("charged-close", WaveTone.Strikes(0.5, 60, 0.1, 784, 587.33, 392)));
    private static readonly Sound RespondingChime = new(Own("responding", WaveTone.Notes(0.35, (523.25, 90), (659.25, 90), (783.99, 220))));
    private static readonly Sound DoneChime = new(Own("done", WaveTone.Notes(0.35, (783.99, 90), (659.25, 90), (523.25, 220))));

    // A short swoop down from 1200 to 600 Hz in 80 ms as the text goes out, then a small bell, G6, as it lands: the work
    // of the user's own command succeeded where no window shows it (EventKind.Succeeded; Replace at once). Chosen by the
    // maintainer by ear on 2026-12-21 from five candidates played with their names, "swoop and bell", recipe
    // "Swoops 0.35 1200 600 80 1 + Pings 0.35 0.15 0:1568:1:0.1", built number for number. A change is his ear's.
    private static readonly Sound SuccessChime = new(Own("success", WaveTone.Joined(WaveTone.Swoops(0.35, 1200, 600, 80, 1), WaveTone.Pings(0.35, 0.15, (0, 1568, 1, 0.1)))));

    // Two small bells, C6 then G6 140 ms later, the second ringing out: a piece of Claude's reply arrived while a
    // message is being typed (axChatCloud FR-7.3c), where every key cuts NVDA's speech and the reply's words are lost.
    // Chosen by the maintainer by ear on 2026-12-21 from six candidates played with their names, "two soft bells
    // rising": "i liked the first one you played"; built number for number as he heard it. A change is his ear's.
    private static readonly Sound ReplyBellsChime = new(Own("reply-bells", WaveTone.Pings(0.35, 0.45, (0, 1046.5, 1, 0.12), (0.14, 1568, 0.9, 0.2))));
    private static readonly Sound QuestionChime = new(Own("question", WaveTone.Notes(0.35, (659.25, 70), (0, 40), (659.25, 110))));
    private static readonly Sound NoticeChime = new(Own("notice", WaveTone.Notes(0.35, (1046.5, 45), (1318.5, 45), (1046.5, 45), (1318.5, 110))));

    // Five short swoops falling from 2400 to 900 Hz, 80 ms each, 400 ms in all: an AI assistant asks to run a command of the
    // window that acts outside it (EventKind.AiAsksToRun). An alarm, not a chime, louder than the chimes. Chosen by the
    // user by ear on 2026-11-13 for another moment, which is gone, and shared by this one; played to him one by one: two low knocks and a note an octave up were too mild; seven
    // fast struck taps, rising swoops, slower falling swoops and three of these were heard and passed over.
    private static readonly Sound OfferChime = new(Own("offer", WaveTone.Swoops(0.5, 2400, 900, 80, 5)));

    // A3 alone, short and low: the edge, nothing there (a list's first or last entry under Up or Down, a typed name no
    // entry starts with; axFile AF-3.6). An earcon where a sentence would be noise, asked 2026-10-22. A4 falling to
    // A3, louder than the chimes: A3 alone at 0.35 was lost under the speech that follows it (2026-10-23), and A4
    // carries on small speakers where A3 hardly does.
    private static readonly Sound EdgeTick = new(Own("edge", WaveTone.Notes(0.6, (440, 45), (220, 90))));

    // The three sounds of a plain key in a text's navigation mode (AX-8.13), all chosen by the maintainer by ear on
    // 2026-11-16 from a script that played candidates. A high glassy tick, a pure 3800 Hz of 6 ms: the key was taken
    // as a command; over before NVDA speaks, and unlike axChatCloud's line tick, which the first click (2200 Hz with
    // noise) resembled. A buzzy 150 Hz tone of 110 ms: the command ran and there was nothing of its kind to go to. A
    // wooden bonk of 70 ms, falling from 420 Hz: the key has no command at all ("more deadpan and bonk like" than the
    // blips heard first). A change of any of the three is the maintainer's ear's, from candidates played to him.
    private static readonly Sound NavKeyClick = new(Own("nav-key", WaveTone.Tick(0.3, 3800, 3800, 0.006, 10, 700, 0.0)));
    private static readonly Sound NothingTone = new(Own("nothing", WaveTone.Flat(0.3, 150, 110, 6, buzzy: true)));
    private static readonly Sound UnassignedKnock = new(Own("unassigned", WaveTone.Knock(0.4, 420, 260, 0.008, 0.022, 2.76, 0.5, 70)));

    // E5 up to A5, short: a command recalled into a field (axTerminal AT-3.9, asked 2026-10-23), rising where the edge falls.
    private static readonly Sound RecallTick = new(Own("recall", WaveTone.Notes(0.45, (659.25, 35), (880, 50))));

    // G4 leaping an octave to G5, 85 ms in all: a move onto a heading (AX-7.9, asked 2026-11-11), before NVDA reads it.
    // An octave where the recall rises a fourth and the edge falls, and over before NVDA starts speaking.
    private static readonly Sound HeadingTick = new(Own("heading", WaveTone.Notes(0.45, (392, 30), (783.99, 55))));

    // The three sounds of the favorites (axFile AF-3.9), chosen by the maintainer by ear on 2026-12-19 from candidates
    // played between spoken rows (tools\sound-try.ps1 -Say), after a first round of five was turned down as not
    // "cheery and bright" enough. One bright bell, C7, 160 ms: the selection came onto a favorite's row, before NVDA
    // reads it. Two bright bells going up, G6 to C7, ending on the row's bell: a favorite was added. The same two
    // going down: one was taken out ("the inverse of adding"; what arrives rises, what leaves falls). A change of any
    // of the three is the maintainer's ear's.
    // The favorites are axFile's bookmarks since 2026-12-20; a user's file of the former name is still taken
    // (CustomSounds.FormerNames).
    private static readonly Sound FavoriteBell = new(Own("bookmark", WaveTone.Pings(0.33, 0.16, (0, 2093, 1, 0.13))));
    private static readonly Sound FavoriteAddedBells = new(Own("bookmark-added", WaveTone.Pings(0.33, 0.18, (0, 1568, 1, 0.08), (0.04, 2093, 0.9, 0.13))));
    private static readonly Sound FavoriteRemovedBells = new(Own("bookmark-removed", WaveTone.Pings(0.33, 0.18, (0, 2093, 1, 0.08), (0.04, 1568, 0.9, 0.13))));

    // The three sounds of the selection (AX-8.16), chosen by the maintainer by ear on 2026-12-19, struck clicks like the
    // line tick's. Two small clicks going up, 900 to 1500 Hz: a row selected (heard and passed over: a pop up, a knock,
    // notes up). The mirror, 1500 to 900 Hz: a row deselected (nothing else was asked for). One small click, 1200 Hz,
    // a little softer: the selection came onto a row that is selected, before NVDA reads it, as the favorite's bell
    // does on a favorite's row (heard and passed over: a small pop, a soft knock, one note). A change of any of the
    // three is the maintainer's ear's. Heard in use on 2026-12-20 they were "swallowed by the voice synthesis": of
    // three played between spoken rows he picked "louder and fuller", twice the loudness and each click 22 ms where
    // it was 12, and the same change went to the other two, as he was told before he picked.
    private static readonly Sound SelectedClicks = new(Own("selected", WaveTone.Strikes(0.8, 22, 0.3, 900, 1500)));
    private static readonly Sound DeselectedClicks = new(Own("deselected", WaveTone.Strikes(0.8, 22, 0.3, 1500, 900)));
    private static readonly Sound OnSelectedClick = new(Own("on-selected", WaveTone.Strikes(0.7, 22, 0.3, 1200)));

    // The four sounds of a way of working starting (AX-7.11, chosen by ear 2026-11-22): bell pings, three beeps up and
    // then the kind going down. The samples are AxKit.Core's, Audio/OpeningSounds.
    private static readonly Sound FormOpenTone = new(Own("form-open", OpeningSounds.Form()));
    private static readonly Sound ListOpenTone = new(Own("list-open", OpeningSounds.List()));
    private static readonly Sound FieldOpenTone = new(Own("field-open", OpeningSounds.Field()));
    private static readonly Sound TextOpenTone = new(Own("text-open", OpeningSounds.Text()));

    // G5, C6 up to a held E6, and once more: longer and louder than the chimes, so that Claude finishing or asking is
    // heard from another window, where the done chime was missed (axChatCloud FR-7.3).
    private static readonly Sound AlertChime = new(Own("alert", WaveTone.Notes(0.6, (783.99, 100), (1046.5, 100), (1318.5, 300), (0, 200), (783.99, 100), (1046.5, 100), (1318.5, 500))));

    // A pad of four slow chords with a soft high ping in each, 14 s that loop without a seam while Claude works
    // (axChatCloud FR-7.9; AmbientSounds.WorkingMusic, the one place it is made; asked 2026-11-15: gentler, like the lift
    // of a building of the future; a music-box ring at half the chimes' peak was too much over NVDA's speech). On a
    // device of its own.
    private static readonly Sound WorkingMusic = new(Own("working-music", AmbientSounds.WorkingMusic()), loops: true);

    // The sounds of work in the background (axChatCloud FR-7.10, asked 2026-11-15): a start and an end are events,
    // punctuation, three quick bell notes with a sparkle; what arrives rises, what leaves falls (his rule). The
    // recurring sound is a slow soft chord with a long tail, one of the working music's four at random, with a tone
    // more for each thing running. All were chosen by the user by ear (2026-11-15); each is one method of AxKit.Core's
    // AmbientSounds, held to what he heard by its tests.
    private static readonly Sound BackgroundStartTone = new(Own("background-start", AmbientSounds.BackgroundStart()));
    private static readonly Sound BackgroundFinishTone = new(Own("background-finish", AmbientSounds.BackgroundFinish()));

    // The recorded voice of the key whose work is not built yet (axStart AS-4.4), asked for by the maintainer on
    // 2026-12-20 ("can you just play a synthesized speech wav file on those keypresses?"): Windows' own voice saying
    // "This will soon run an automation", made once by tools\spoken-sound.ps1 and carried in the program (AxKit.Core's
    // Audio/SpokenSounds); a user's own file of the name replaces it, as any.
    private static readonly Sound AutomationSoonVoice = new(Own(SpokenSounds.AutomationSoonName, SpokenSounds.AutomationSoon()));

    // The chords, by chord and number of things: made at their first use, off the UI thread (some tens of
    // milliseconds each, rule 3), and kept for the life of the process like every other sound; 200 KB each.
    private static readonly Sound?[,] BackgroundChords = new Sound?[AmbientSounds.ChordNames.Count, AmbientSounds.MostThings];
    private static readonly bool[,] BackgroundChordsBeingMade = new bool[AmbientSounds.ChordNames.Count, AmbientSounds.MostThings];

    // The chimes' device is made with the sound of a window opening (Opening), which a start plays before these exist.
    private static readonly Device Chimes = Opening.Chimes.Also([LineTick, ToolPop, ReadyChime, SentChime, ChargedChime, ChargeLostChime, ChargedSentChime, ChargedCloseChime, RespondingChime, DoneChime, SuccessChime, ReplyBellsChime, QuestionChime, NoticeChime, OfferChime, EdgeTick, RecallTick, HeadingTick, FavoriteBell, FavoriteAddedBells, FavoriteRemovedBells, SelectedClicks, DeselectedClicks, OnSelectedClick, AlertChime, BackgroundStartTone, BackgroundFinishTone, NavKeyClick, NothingTone, UnassignedKnock, FormOpenTone, ListOpenTone, FieldOpenTone, TextOpenTone, AutomationSoonVoice]);
    private static readonly Device Music = new("working music", WorkingMusic);

    // The recurring chords of background work, 4.6 s each, on a third device of their own: on the chimes' device
    // every tick would wait behind a chord until it ended, and a chime's reset would cut it off.
    private static readonly Device ChordDevice = new("background work sound");

    /// <summary>
    /// Every sound asked for, by its name ("Notice", "Edge", "Ready", "WindowOpened Navigator axFile"): the automation
    /// channel's record (docs/axKit/automation.md). In a test run the sounds are recorded and not played, so that a run
    /// on the test desktop is silent on the user's speakers. The sound of a window opening at a start comes before any
    /// window, and so before the channel listens: the first listener is told it as it starts to listen.
    /// </summary>
    public static event Action<string>? Played
    {
        add => Opening.Listen(value);
        remove => Opening.Played -= value;
    }

    private static readonly bool Silent = AutomationEnvironment.Requested;

    /// <summary>
    /// The sound of a window opening (docs/axKit/SPEC.md AX-7.11a) and the chimes' device it plays on, in a class of
    /// their own: a start plays it before its window is made, and the fields of <see cref="Sounds"/> are every other
    /// sound of the bundle, the working music's 14 seconds among them, made at the first read of any of them. Nothing
    /// here reads one of them, so the opening is made and played alone; the other sounds join its device when they
    /// are made. Each window's sound is made at its first opening and kept: the parts <see cref="EventPresenter.PartsOf"/>
    /// gives, joined by <see cref="WindowSounds.Joined"/>, the app's own figure (<see cref="WindowSounds.FigureOf"/>) in
    /// place of the type's voice; each part the user's own file of its name or the made one, and an app's whole sound
    /// the user's own file of the app's name before both (AX-7.12). Nothing cuts it short (<see cref="Device.Unbroken"/>).
    /// </summary>
    private static class Opening
    {
        public static readonly bool Silent = AutomationEnvironment.Requested;

        /// <summary>The listeners of <see cref="Sounds.Played"/>.</summary>
        public static Action<string>? Played;

        /// <summary>The name of an opening played while nobody listened yet, for the first listener.</summary>
        private static string? _unheard;

        /// <summary>The sounds made so far, by the name each is recorded with ("WindowOpened Navigator axFile").</summary>
        private static readonly Dictionary<string, Sound> Made = [];

        /// <summary>The same sounds, which nothing cuts short.</summary>
        private static readonly List<Sound> Kept = [];

        public static readonly Device Chimes = new("sounds") { Unbroken = Kept };

        /// <summary>The sound of the opening of a window of <paramref name="figure"/>'s app, or of <paramref name="type"/> when its app has no figure of its own.</summary>
        private static byte[] Make(WindowType? type, WindowSounds.AppFigure? figure, bool markPlayed)
        {
            var parts = EventPresenter.PartsOf(type, figure is not null)
                .Skip(markPlayed ? 1 : 0)
                .Select(part => part == EventSound.AppFigure ? figure!.Make() : Own(WindowSounds.FileName(part), WindowSounds.Make(part)))
                .ToList();
            var joined = WindowSounds.Joined(parts);
            return figure is null || markPlayed ? joined : Own(figure.FileName, joined);
        }

        /// <summary>The mute (<see cref="Sounds.Muted"/>), kept here so that the opening asks it without making every other sound.</summary>
        public static bool Muted;

        // Internal, not public: tools\families.ps1 reads every public method of this file as a sound of the door's.
        internal static void Play(string? app, WindowType? type, bool throughMute, bool markPlayed)
        {
            if (Muted && !throughMute)
            {
                return;
            }

            // The mark was played by the window that started this process: a window of none of the types has no more.
            if (markPlayed && type is null)
            {
                return;
            }

            var figure = WindowSounds.FigureOf(app, type);
            var word = markPlayed ? "WindowFigure" : "WindowOpened";
            var name = type is not { } known ? word : figure is null ? $"{word} {known}" : $"{word} {known} {figure.App}";
            if (Played is { } listeners)
            {
                listeners(name);
            }
            else
            {
                _unheard = name;
            }

            if (Silent)
            {
                return;
            }

            if (!Made.TryGetValue(name, out var sound))
            {
                sound = new Sound(Make(type, figure, markPlayed));
                Made[name] = sound;
                Kept.Add(sound);
                Chimes.Add(sound);
            }

            Chimes.Play(sound, replace: true);
        }

        internal static void Listen(Action<string>? listener)
        {
            Played += listener;
            if (listener is not null && _unheard is { } name)
            {
                _unheard = null;
                listener(name);
            }
        }
    }

    private static bool _musicWanted;

    /// <summary>
    /// No sound at all while set: the process's one window is put away, hidden and running on (axChatCloud's window that
    /// hides on closing, docs/axChatCloud/SPEC.md FR-9.6), and a hidden window makes no sound. A sound asked for meanwhile
    /// is neither played nor recorded; the working music stops, and starts again when the mute ends while it is
    /// still wanted.
    /// </summary>
    public static bool Muted
    {
        get => Opening.Muted;
        set
        {
            if (Opening.Muted == value)
            {
                return;
            }

            Opening.Muted = value;
            if (Silent)
            {
                return;
            }

            if (value)
            {
                Music.Reset();
                ChordDevice.Reset();
            }
            else if (_musicWanted)
            {
                Music.Play(WorkingMusic, replace: false);
            }
        }
    }

    private static void Play(string name, Action play)
    {
        if (Opening.Muted)
        {
            return;
        }

        Opening.Played?.Invoke(name);
        if (!Silent)
        {
            play();
        }
    }

    /// <summary>
    /// A window of <paramref name="app"/> opened (AX-7.11a): the mark, a breath, and the app's own figure, or the voice of
    /// <paramref name="type"/> for an app without one; the mark alone for a window of none of the types. Recorded as
    /// "WindowOpened Navigator axFile", "WindowOpened Navigator" without a figure, "WindowOpened" for none. Before the
    /// window exists, at a start, and so made and played apart from every other sound (<see cref="Opening"/>). Nothing
    /// while muted, unless <paramref name="throughMute"/>: a window put away that a hand-over brings up again is coming up.
    /// </summary>
    public static void WindowOpened(string? app, WindowType? type, bool throughMute, bool markPlayed = false) => Opening.Play(app, type, throughMute, markPlayed);

    /// <summary>A tiny typewriter-like tick: a line from Claude arrived.</summary>
    public static void Click() => Play("Click", () => Chimes.Play(LineTick, replace: false));

    /// <summary>A tiny mouth pop: a tool call arrived.</summary>
    public static void Tool() => Play("Tool", () => Chimes.Play(ToolPop, replace: false));

    /// <summary>A single high ping: Claude is ready.</summary>
    public static void Ready() => Play("Ready", () => Chimes.Play(ReadyChime, replace: true));

    /// <summary>A quick swoop downward: the message went out.</summary>
    public static void Sent() => Play("Sent", () => Chimes.Play(SentChime, replace: true));

    /// <summary>A swoop up and a held note: the first Enter in the list of a question that arrived by itself charged the answer (AX-6.4).</summary>
    public static void Charged() => Play("Charged", () => Chimes.Play(ChargedChime, replace: true));

    /// <summary>One swoop down: the charged answer was lost.</summary>
    public static void ChargeLost() => Play("ChargeLost", () => Chimes.Play(ChargeLostChime, replace: true));

    /// <summary>The low note the sent sound had until 2026-12-21 and the same swoop away, a little longer: the second Enter sent the charged answer.</summary>
    public static void ChargedSent() => Play("ChargedSent", () => Chimes.Play(ChargedSentChime, replace: true));

    /// <summary>Three short struck notes falling: the second Escape, or Shift+Escape, left the list of a question that arrived by itself.</summary>
    public static void ChargedClose() => Play("ChargedClose", () => Chimes.Play(ChargedCloseChime, replace: true));

    /// <summary>Three rising notes ending on a long one: Claude started replying.</summary>
    public static void Responding() => Play("Responding", () => Chimes.Play(RespondingChime, replace: true));

    /// <summary>Three falling notes ending on a long one: the turn is done.</summary>
    public static void Done() => Play("Done", () => Chimes.Play(DoneChime, replace: true));

    /// <summary>A short swoop down and a small bell: the work of your own command succeeded where no window shows it.</summary>
    public static void Success() => Play("Success", () => Chimes.Play(SuccessChime, replace: true));

    /// <summary>
    /// Two small bells rising: a piece of Claude's reply arrived while a message is being typed (axChatCloud FR-7.3c).
    /// Queued behind what plays, never cutting it: the Responding chime of the same moment is heard whole first.
    /// </summary>
    public static void ReplyBells() => Play("ReplyBells", () => Chimes.Play(ReplyBellsChime, replace: false));

    /// <summary>The Done chime through the mute: for a window put away whose one switch says a turn's end is still heard (axChatCloud FR-9.6, <c>DoneChimeWhilePutAway</c>, off).</summary>
    public static void DoneWhileMuted()
    {
        Opening.Played?.Invoke("Done");
        if (!Silent)
        {
            Chimes.Play(DoneChime, replace: true);
        }
    }

    /// <summary>Two equal notes: Claude needs an answer.</summary>
    public static void Question() => Play("Question", () => Chimes.Play(QuestionChime, replace: true));

    /// <summary>A quick high trill: the answer notice opened and waits for an answer.</summary>
    public static void Notice() => Play("Notice", () => Chimes.Play(NoticeChime, replace: true));

    /// <summary>Five short high falling swoops, an alarm: an AI assistant asks to run a command of the window that acts outside it, not a question of Claude's.</summary>
    public static void Offer() => Play("Offer", () => Chimes.Play(OfferChime, replace: true));

    /// <summary>Two short notes, the second an octave lower: the edge, nothing there (a key that moves nothing, a typed name no entry starts with).</summary>
    public static void Edge() => Play("Edge", () => Chimes.Play(EdgeTick, replace: true));

    /// <summary>A high glassy tick: a plain letter or digit was taken as a command in a text's navigation mode (AX-8.13), played before the command runs. It replaces what plays, as the edge does.</summary>
    public static void NavKey() => Play("NavKey", () => Chimes.Play(NavKeyClick, replace: true));

    /// <summary>One low buzz: a navigation key ran its command and there was nothing of that kind to go to (AX-8.13).</summary>
    public static void Nothing() => Play("Nothing", () => Chimes.Play(NothingTone, replace: true));

    /// <summary>A wooden bonk: a plain key in navigation mode that has no command at all (AX-8.13); the edge stays for the ends of lists and texts and for a refused change.</summary>
    public static void Unassigned() => Play("Unassigned", () => Chimes.Play(UnassignedKnock, replace: true));

    /// <summary>Two quick rising notes: another command came into the field from the history (axTerminal AT-3.9).</summary>
    public static void Recall() => Play("Recall", () => Chimes.Play(RecallTick, replace: true));

    /// <summary>A low note leaping an octave: the user's key moved onto a heading (AX-7.9), played before NVDA reads it.</summary>
    public static void Heading() => Play("Heading", () => Chimes.Play(HeadingTick, replace: true));

    /// <summary>
    /// One bright bell: the user's key moved onto a row that is a favorite (axFile AF-3.9), played before NVDA reads it.
    /// On a row that is a favorite and selected, the click of the selection is raised first in the same moment: the
    /// bell then waits behind it instead of cutting it off, so that the click and then the bell are heard (AX-8.16).
    /// </summary>
    public static void Favorite() => Play("Favorite", () => Chimes.Play(FavoriteBell, replace: !SelectionSoundQueued));

    /// <summary>Whether one of the selection's three sounds is still queued on the chimes' device: the favorite's bell follows it then.</summary>
    private static bool SelectionSoundQueued => SelectedClicks.Queued || DeselectedClicks.Queued || OnSelectedClick.Queued;

    /// <summary>Two small clicks going up: a row was selected, or several (AX-8.16), before the words.</summary>
    public static void Selected() => Play("Selected", () => Chimes.Play(SelectedClicks, replace: true));

    /// <summary>The same two clicks going down: a row was deselected, or several (AX-8.16), before the words.</summary>
    public static void Deselected() => Play("Deselected", () => Chimes.Play(DeselectedClicks, replace: true));

    /// <summary>One small click: the user's key moved onto a row that is selected (AX-8.16), played before NVDA reads it.</summary>
    public static void OnSelected() => Play("OnSelected", () => Chimes.Play(OnSelectedClick, replace: true));

    /// <summary>Two bright bells going up: a favorite was added (axFile AF-3.9).</summary>
    public static void FavoriteAdded() => Play("FavoriteAdded", () => Chimes.Play(FavoriteAddedBells, replace: true));

    /// <summary>The same two bells going down: a favorite was taken out (axFile AF-3.9).</summary>
    public static void FavoriteRemoved() => Play("FavoriteRemoved", () => Chimes.Play(FavoriteRemovedBells, replace: true));

    /// <summary>A form opened (AX-7.11): the mark, then beeps and tones going down, the most complex of the four.</summary>
    public static void FormOpen() => Play("FormOpen", () => Chimes.Play(FormOpenTone, replace: true));

    /// <summary>A list to choose from opened (AX-7.11): the mark, then four quick beeps going down.</summary>
    public static void ListOpen() => Play("ListOpen", () => Chimes.Play(ListOpenTone, replace: true));

    /// <summary>A field to type in opened (AX-7.11): the mark, then one extended tone.</summary>
    public static void FieldOpen() => Play("FieldOpen", () => Chimes.Play(FieldOpenTone, replace: true));

    /// <summary>A text to read opened (AX-7.11): the mark, then one low extended tone.</summary>
    public static void TextOpen() => Play("TextOpen", () => Chimes.Play(TextOpenTone, replace: true));

    /// <summary>A longer, louder call, three rising notes to a held one and again: Claude is done or asks while the window is in the background.</summary>
    public static void Alert() => Play("Alert", () => Chimes.Play(AlertChime, replace: true));

    /// <summary>Three quick bell notes up, with a sparkle: work started in the background (axChatCloud FR-7.10). Behind whatever plays, never cutting a chime.</summary>
    public static void BackgroundStart() => Play("BackgroundStart", () => Chimes.Play(BackgroundStartTone, replace: false));

    /// <summary>The same three notes down: work in the background ended.</summary>
    public static void BackgroundFinish() => Play("BackgroundFinish", () => Chimes.Play(BackgroundFinishTone, replace: false));

    /// <summary>A voice saying "This will soon run an automation": Ctrl+Shift+Slash, whose work is not built yet (axStart AS-4.4).</summary>
    public static void AutomationSoon() => Play("AutomationSoon", () => Chimes.Play(AutomationSoonVoice, replace: true));

    /// <summary>
    /// One chord of the recurring sound while work runs in the background: <paramref name="chord"/> of
    /// <see cref="AmbientSounds.ChordNames"/>, with a tone more for each of <paramref name="things"/> running, five at
    /// most; nothing for none. On its own device, so it sounds with the chimes, the ticks and the music and delays
    /// none of them; the caller (axChatCloud's <c>BackgroundChords</c>) starts one only after the last has ended. The
    /// first time a chord is asked for, it is made off the UI thread and played as soon as it is ready, a few tens
    /// of milliseconds later; from then on it is kept. Recorded as "BackgroundChord 2", by the number of things.
    /// </summary>
    public static void BackgroundChord(int chord, int things)
    {
        if (things < 1 || chord < 0 || chord >= AmbientSounds.ChordNames.Count)
        {
            return;
        }

        var count = Math.Min(things, AmbientSounds.MostThings);
        Play("BackgroundChord " + count, () => PlayChord(chord, count));
    }

    /// <summary>Plays the chord when it is made; otherwise makes it on a pool thread and plays it back on this, the UI thread.</summary>
    private static void PlayChord(int chord, int count)
    {
        if (BackgroundChords[chord, count - 1] is { } made)
        {
            ChordDevice.Play(made, replace: false);
            return;
        }

        if (BackgroundChordsBeingMade[chord, count - 1])
        {
            return;
        }

        var ui = SynchronizationContext.Current;
        if (ui is null)
        {
            // Not on a window's thread (no such caller today): made here, at the cost of the wait.
            Keep(chord, count, AmbientSounds.BackgroundChord(chord, count));
            return;
        }

        BackgroundChordsBeingMade[chord, count - 1] = true;
        Task.Run(() => AmbientSounds.BackgroundChord(chord, count)).ContinueWith(task => ui.Post(_ =>
        {
            BackgroundChordsBeingMade[chord, count - 1] = false;
            if (task.IsFaulted)
            {
                Log.Error("The background work sound could not be made", task.Exception);
                return;
            }

            Keep(chord, count, task.Result);
        }, null), TaskScheduler.Default);
    }

    /// <summary>A chord just made: kept, prepared for its device and played, unless the window was put away meanwhile.</summary>
    private static void Keep(int chord, int count, byte[] wav)
    {
        var sound = new Sound(wav);
        BackgroundChords[chord, count - 1] = sound;
        ChordDevice.Add(sound);
        if (!Muted)
        {
            ChordDevice.Play(sound, replace: false);
        }
    }

    /// <summary>Starts the soft pad loop that plays while Claude works (axChatCloud FR-7.9); nothing while it plays already.</summary>
    public static void StartMusic()
    {
        _musicWanted = true;
        Play("StartMusic", () => Music.Play(WorkingMusic, replace: false));
    }

    /// <summary>Stops the music loop at once; nothing when it is not playing.</summary>
    public static void StopMusic()
    {
        _musicWanted = false;
        Play("StopMusic", () => Music.Reset());
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEFORMATEX
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEHDR
    {
        public nint lpData;
        public uint dwBufferLength;
        public uint dwBytesRecorded;
        public nint dwUser;
        public uint dwFlags;
        public uint dwLoops;
        public nint lpNext;
        public nint reserved;
    }

    [DllImport("winmm.dll")]
    private static extern uint waveOutOpen(out nint hwo, uint uDeviceID, ref WAVEFORMATEX pwfx, nint dwCallback, nint dwInstance, uint fdwOpen);

    [DllImport("winmm.dll")]
    private static extern uint waveOutPrepareHeader(nint hwo, nint pwh, int cbwh);

    [DllImport("winmm.dll")]
    private static extern uint waveOutUnprepareHeader(nint hwo, nint pwh, int cbwh);

    [DllImport("winmm.dll")]
    private static extern uint waveOutWrite(nint hwo, nint pwh, int cbwh);

    [DllImport("winmm.dll")]
    private static extern uint waveOutReset(nint hwo);

    [DllImport("winmm.dll")]
    private static extern uint waveOutClose(nint hwo);
}

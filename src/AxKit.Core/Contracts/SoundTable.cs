using System.Globalization;

namespace AxKit.Core.Contracts;

/// <summary>
/// The sounds of release 6, each with what it is like, its numbers and how it was chosen. They are copies of what the
/// program of today and docs/axKit/pieces.md, "The sounds", hold, not confirmed (the maintainer, 2027-01-01);
/// where the two differ the page wins, which is the later choice. Confirmed are the double tick and the eight the maintainer
/// chose by ear on 2027-01-02. No number here changes without the maintainer's ear.
/// </summary>
public static class SoundTable
{
    /// <summary>The families, in the order of <see cref="SoundFamily"/>.</summary>
    public static readonly IReadOnlyList<SoundFamilyRow> Families =
    [
        new(SoundFamily.AfterTheUsersKey, 320, "Short marks right after the user's key, over before the screen reader speaks. Up for what was gained, down for what went away or did not happen, level for where the user is."),
        new(SoundFamily.EnteringAPlace, 700, "Says what kind of place the focus came into, and may ring on under its first word."),
        new(SoundFamily.Arriving, 450, "What comes while the user is busy with something else: ticks too short to stop for, and small bells for what they will want to hear. What comes rises."),
        new(SoundFamily.StepOfATurn, 400, "The steps of a turn with the program underneath, in one to three smooth notes: rising opens, falling closes, one note says where it stands."),
        new(SoundFamily.WhileAProgramWorks, null, "Soft music that lasts as long as the work."),
        new(SoundFamily.AskingTheUser, 400, "High notes at an even pace for what wants an answer; what asks to act beyond the window is the loudest."),
        new(SoundFamily.CallFromBehind, 1400, "Loud, since it is heard over another program."),
        new(SoundFamily.WorkBehind, 750, "Quick bells as work behind starts and ends, soft enough to speak over. What arrives rises, what leaves falls."),
        new(SoundFamily.WhileWorkRunsBehind, 4600, "One slow chord with a long tail, and a pause before the next."),
        new(SoundFamily.WindowOpening, 210, "The mark, and the figure or voice after it, each at most this long."),
    ];

    /// <summary>The four chords of the work behind and of the music; one thing running plays the first two tones, each further one the next.</summary>
    public static readonly IReadOnlyList<ChordRow> Chords =
    [
        new(ChordName.C, [261.63, 392.00, 329.63, 493.88, 587.33, 783.99], 783.99, [196.00, 261.63, 329.63, 493.88]),
        new(ChordName.AMinor, [220.00, 329.63, 261.63, 392.00, 493.88, 659.26], 1318.51, [220.00, 261.63, 392.00, 493.88]),
        new(ChordName.F, [349.23, 523.25, 440.00, 659.26, 783.99, 1046.50], 880.00, [174.61, 261.63, 329.63, 440.00]),
        new(ChordName.G, [392.00, 587.33, 493.88, 659.26, 880.00, 1174.66], 1174.66, [196.00, 293.66, 329.63, 493.88]),
    ];

    /// <summary>The voices of the types of window; the form alone opens with none until the maintainer's ear chooses one.</summary>
    public static readonly IReadOnlyList<WindowVoiceRow> Voices =
    [
        new(WindowType.Conversation, [Pop(0.45, 700, 300, 0.006, 0.030), Silence(60), Pop(0.45, 520, 240, 0.006, 0.030)]),
        new(WindowType.Editor, [Notes(0.5, (659.25, 140))]),
        new(WindowType.Navigator, [Strikes(0.6, 50, 0.1, 880, 698.46, 587.33)]),
        new(WindowType.Hotkey, [Knock(0.5), Knock(0.5)]),
    ];

    /// <summary>Every sound once, in the order of <see cref="Sound"/>. <see cref="Sound.None"/> and <see cref="Sound.NotChosen"/> are no sounds.</summary>
    public static readonly IReadOnlyList<SoundRow> Rows =
    [
        new(Sound.Heading, SoundFamily.AfterTheUsersKey, "One note leaping an octave up.", Goes.Up, Height.Middle,
            [Notes(0.45, (392, 30), (783.99, 55))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),
        new(Sound.Bookmark, SoundFamily.AfterTheUsersKey, "One bright bell.", Goes.Level, Height.High,
            [Bells(0.33, 160, (0, 2093, 1, 0.13))], HowChosen.ByEar, new(2026, 12, 19)),
        new(Sound.OnSelected, SoundFamily.AfterTheUsersKey, "One struck click, a little softer than the two of selecting.", Goes.Level, Height.High,
            [Strikes(0.7, 22, 0.3, 1200)], HowChosen.ByEar, new(2026, 12, 20)),
        new(Sound.NavKey, SoundFamily.AfterTheUsersKey, "A high glassy tick.", Goes.Level, Height.High,
            [Tick(0.3, 3800, 3800, 0.006, 10, 700, 0)], HowChosen.ByEar, new(2026, 11, 16)),
        new(Sound.Edge, SoundFamily.AfterTheUsersKey, "A note falling an octave, loud.", Goes.Down, Height.Low,
            [Notes(0.6, (440, 45), (220, 90))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),
        new(Sound.Unassigned, SoundFamily.AfterTheUsersKey, "A wooden bonk.", Goes.Down, Height.Low,
            [Knock(0.4)], HowChosen.ByEar, new(2026, 11, 16)),
        new(Sound.BookmarkAdded, SoundFamily.AfterTheUsersKey, "Two bright bells going up, the last the bell of a bookmark's row.", Goes.Up, Height.High,
            [Bells(0.33, 180, (0, 1568, 1, 0.08), (0.04, 2093, 0.9, 0.13))], HowChosen.ByEar, new(2026, 12, 19)),
        new(Sound.BookmarkRemoved, SoundFamily.AfterTheUsersKey, "The same two bells going down.", Goes.Down, Height.High,
            [Bells(0.33, 180, (0, 2093, 1, 0.08), (0.04, 1568, 0.9, 0.13))], HowChosen.ByEar, new(2026, 12, 19)),
        new(Sound.Selected, SoundFamily.AfterTheUsersKey, "Two struck clicks going up, loud.", Goes.Up, Height.High,
            [Strikes(0.8, 22, 0.3, 900, 1500)], HowChosen.ByEar, new(2026, 12, 20)),
        new(Sound.Deselected, SoundFamily.AfterTheUsersKey, "The same two clicks going down.", Goes.Down, Height.High,
            [Strikes(0.8, 22, 0.3, 1500, 900)], HowChosen.ByEar, new(2026, 12, 20)),
        new(Sound.Success, SoundFamily.AfterTheUsersKey, "A short swoop down, then a small high bell ringing out.", Goes.Up, Height.High,
            [Swoop(0.35, 1200, 600, 80), Bells(0.35, 150, (0, 1568, 1, 0.1))], HowChosen.ByEar, new(2026, 12, 21)),
        new(Sound.Sent, SoundFamily.AfterTheUsersKey, "One quick swoop down.", Goes.Down, Height.Middle,
            [Swoop(0.4, 1400, 300, 120)], HowChosen.ByEar, new(2026, 12, 21)),
        new(Sound.Charged, SoundFamily.AfterTheUsersKey, "A swoop up, and its last note held.", Goes.Up, Height.Middle,
            [Swoop(0.4, 300, 1000, 200), Notes(0.3, (1000, 120))], HowChosen.ByEar, new(2026, 12, 20)),
        new(Sound.ChargeLost, SoundFamily.AfterTheUsersKey, "One swoop down, the charge let go.", Goes.Down, Height.Middle,
            [Swoop(0.4, 1000, 300, 200)], HowChosen.ByEar, new(2026, 12, 20)),
        new(Sound.ChargedSent, SoundFamily.AfterTheUsersKey, "A low note, then a swoop away.", Goes.Down, Height.Middle,
            [Notes(0.35, (440, 80)), Swoop(0.4, 1400, 300, 160)], HowChosen.ByEar, new(2026, 12, 20)),
        new(Sound.ChargedClose, SoundFamily.AfterTheUsersKey, "Three short struck notes going down, as a lid closed with a mallet.", Goes.Down, Height.Middle,
            [Strikes(0.5, 60, 0.1, 784, 587.33, 392)], HowChosen.ByEar, new(2026, 12, 24)),
        new(Sound.Recall, SoundFamily.AfterTheUsersKey, "Two notes, the second a fourth lower.", Goes.Down, Height.Middle,
            [Notes(0.45, (880, 35), (659.25, 50))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),

        // The places the focus comes into, all chosen together; the sounds of today's forms, lists and fields go.
        new(Sound.Form, SoundFamily.EnteringAPlace, "Four notes up a chord, the last the longest.", Goes.Up, Height.Middle,
            [Notes(0.35, (392, 55), (523.25, 55), (659.25, 55), (783.99, 160))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.List, SoundFamily.EnteringAPlace, "Four quick notes going down by steps.", Goes.Down, Height.Middle,
            [Notes(0.4, (880, 20), (740, 20), (622, 20), (523, 35))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.ListWithSettings, SoundFamily.EnteringAPlace, "The same four, and one high note after them.", Goes.Down, Height.Middle,
            [Notes(0.4, (880, 20), (740, 20), (622, 20), (523, 20), (1047, 40))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.OneLineField, SoundFamily.EnteringAPlace, "One held note.", Goes.Level, Height.Middle,
            [Notes(0.35, (698, 95))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.LongText, SoundFamily.EnteringAPlace, "The note of a field, twice.", Goes.Level, Height.Middle,
            [Notes(0.35, (698, 45), (0, 18), (698, 60))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.ReadOnlyText, SoundFamily.EnteringAPlace, "One low held note.", Goes.Level, Height.Low,
            [Notes(0.4, (294, 95))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.Button, SoundFamily.EnteringAPlace, "One short high note.", Goes.Level, Height.High,
            [Notes(0.4, (988, 35))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.Information, SoundFamily.EnteringAPlace, "Two notes going up.", Goes.Up, Height.Middle,
            [Notes(0.35, (523.25, 80), (659.25, 150))], HowChosen.ByEar, new(2026, 12, 31)),
        new(Sound.Question, SoundFamily.EnteringAPlace, "Three notes going up, the last held.", Goes.Up, Height.Middle,
            [Notes(0.35, (523.25, 70), (659.25, 70), (987.77, 150))], HowChosen.ByEar, new(2026, 12, 31)),

        new(Sound.Notice, SoundFamily.AskingTheUser, "A quick trill of two high notes, twice.", Goes.Up, Height.High,
            [Notes(0.35, (1046.5, 45), (1318.5, 45), (1046.5, 45), (1318.5, 110))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),
        new(Sound.Click, SoundFamily.Arriving, "The strike of a typewriter.", Goes.Level, Height.High,
            [Strikes(0.4, 10, 0.5, 1500)], HowChosen.LikedAsItWas),
        new(Sound.Tool, SoundFamily.Arriving, "A tiny mouth pop.", Goes.Down, Height.Low,
            [Pop(0.3, 700, 300, 0.006, 0.030)], HowChosen.ByEar, new(2026, 11, 15)),
        new(Sound.ReplyBells, SoundFamily.Arriving, "Two small bells going up, the second ringing out.", Goes.Up, Height.High,
            [Bells(0.35, 450, (0, 1046.5, 1, 0.12), (0.14, 1568, 0.9, 0.2))], HowChosen.ByEar, new(2026, 12, 21)),

        // Chosen from four. Its figures stood in no file: they came from the coordinator's message of the day it was chosen.
        new(Sound.DoubleTick, SoundFamily.Arriving, "Two quiet ticks.", Goes.Down, Height.High,
            [Tick(0.35, 2400, 1800, 0.012, 8, 300, 0.2), Notes(0.3, (0, 60)), Tick(0.35, 2400, 1800, 0.012, 8, 300, 0.2)], HowChosen.ByEar, new(2026, 12, 30), Confirmed: true),
        new(Sound.Ready, SoundFamily.StepOfATurn, "One high note.", Goes.Level, Height.High,
            [Notes(0.35, (1046.5, 120))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),
        new(Sound.Responding, SoundFamily.StepOfATurn, "Three notes up a chord, the last held.", Goes.Up, Height.Middle,
            [Notes(0.35, (523.25, 45), (659.25, 45), (783.99, 110))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),
        new(Sound.Music, SoundFamily.WhileAProgramWorks, "Four slow chords, each with one soft high bell, over and over with no seam.", Goes.Nowhere, Height.Low,
            [Chord(0.05, 3500), Chord(0.05, 3500), Chord(0.05, 3500), Chord(0.05, 3500)], HowChosen.ToADescription, new(2026, 11, 15)),
        new(Sound.Done, SoundFamily.StepOfATurn, "The three notes of responding going down, the last held.", Goes.Down, Height.Middle,
            [Notes(0.35, (783.99, 45), (659.25, 45), (523.25, 110))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),
        new(Sound.Offer, SoundFamily.AskingTheUser, "Five swoops down, one after another.", Goes.Down, Height.High,
            [Swoop(0.5, 2400, 900, 80, 5)], HowChosen.ByEar, new(2026, 11, 13)),
        new(Sound.Alert, SoundFamily.CallFromBehind, "Three notes up, the last held, once.", Goes.Up, Height.High,
            [Notes(0.6, (783.99, 100), (1046.5, 100), (1318.5, 400))], HowChosen.ByEar, new(2027, 1, 2), Confirmed: true),
        new(Sound.BackgroundStart, SoundFamily.WorkBehind, "Three quick bells going up, with a sparkle.", Goes.Up, Height.Middle,
            [Bells(0.24, 750, (0, 392, 1, 0.38), (0.075, 588, 1, 0.38), (0.15, 784, 1, 0.38), (0.15, 1568, 0.25, 0.3))], HowChosen.ByEar, new(2026, 11, 15)),
        new(Sound.BackgroundChord, SoundFamily.WhileWorkRunsBehind, "A slow soft chord, one of four at random, with a tone more for each thing that runs.", Goes.Nowhere, Height.Low,
            [Chord(0.22, 4600)], HowChosen.ByEar, new(2026, 11, 15)),
        new(Sound.BackgroundFinish, SoundFamily.WorkBehind, "The same three bells going down, with a sparkle.", Goes.Down, Height.Middle,
            [Bells(0.24, 750, (0, 784, 1, 0.38), (0.075, 588, 1, 0.38), (0.15, 392, 1, 0.38), (0.15, 784, 0.25, 0.3))], HowChosen.ByEar, new(2026, 11, 15)),

        // The mark and the pause after it; what follows is the app's figure, or the voice of the window's type.
        new(Sound.WindowMarkAndFigure, SoundFamily.WindowOpening, "Five quick notes running up, a pause, then the app's own figure.", Goes.Up, Height.Middle,
            [Notes(0.5, (523.25, 25), (659.25, 25), (783.99, 25), (1046.5, 25), (1318.5, 25)), Silence(40)], HowChosen.ByEar, new(2026, 12, 20)),
    ];

    /// <summary>The row of a sound.</summary>
    public static SoundRow Of(Sound id) => Rows.Single(row => row.Id == id);

    public static SoundFamilyRow Of(SoundFamily id) => Families[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The sounds of release 6",
        ["Sound", "Heard as", "With", "Goes", "Height", "Milliseconds", "Numbers", "Chosen", "On", "Heard when", "Silenced by", "Confirmed"],
        Rows.Select(row =>
        {
            var events = EventTable.Rows.Where(raised => raised.Sound == row.Id).ToList();
            var silencers = events.Select(raised => raised.SilencedBy is { } setting ? SettingTable.Of(setting).Name : "none").Distinct();
            return (IReadOnlyList<string>)
            [
                TablePage.Words(row.Id),
                row.Heard,
                TablePage.Words(row.Family),
                TablePage.Words(row.Goes),
                TablePage.Words(row.Height),
                row.Milliseconds.ToString(CultureInfo.InvariantCulture),
                string.Join("; ", row.Parts.Select(Words)),
                TablePage.Words(row.Chosen),
                row.On?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-",
                string.Join(", ", events.Select(raised => TablePage.Words(raised.Id))),
                string.Join(", ", silencers),
                row.Confirmed ? "yes" : "no",
            ];
        }));

    /// <summary>The families as a page of Markdown.</summary>
    public static string FamiliesPage() => TablePage.Of(
        "The families of sounds",
        ["Family", "At most, in milliseconds", "How they are made", "Confirmed"],
        Families.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            row.LongestMilliseconds?.ToString(CultureInfo.InvariantCulture) ?? "as long as the work",
            row.Made,
            row.Confirmed ? "yes" : "no",
        ]));

    private static string Words(SoundPart part) =>
        $"{TablePage.Words(part.Maker)}, {part.Milliseconds} ms"
        + (part.Numbers.Count == 0 ? "" : ": " + string.Join(" ", part.Numbers.Select(number => number.ToString(CultureInfo.InvariantCulture))));

    // ---- The makers' numbers, in the order the members of Maker say. A pitch of 0 is a pause. ----
    private static SoundPart Notes(double peak, params (double Hertz, int Milliseconds)[] notes) => new(
        Maker.Notes, notes.Sum(note => note.Milliseconds), [peak, .. notes.SelectMany(note => new[] { note.Hertz, note.Milliseconds })]);

    private static SoundPart Bells(double peak, int milliseconds, params (double At, double Hertz, double Level, double Ring)[] bells) => new(
        Maker.Bells, milliseconds, [peak, .. bells.SelectMany(bell => new[] { bell.At, bell.Hertz, bell.Level, bell.Ring })]);

    private static SoundPart Swoop(double peak, double from, double to, int millisecondsEach, int count = 1) => new(
        Maker.Swoop, millisecondsEach * count, [peak, from, to, count]);

    private static SoundPart Strikes(double peak, int millisecondsEach, double noise, params double[] hertz) => new(
        Maker.Strikes, millisecondsEach * hertz.Length, [peak, noise, .. hertz]);

    private static SoundPart Pop(double peak, double from, double to, double fall, double seconds) => new(
        Maker.Pop, (int)Math.Round(seconds * 1000), [peak, from, to, fall, seconds]);

    private static SoundPart Tick(double peak, double from, double to, double seconds, int startSamples, double decay, double noise) => new(
        Maker.Tick, (int)Math.Round(seconds * 1000), [peak, from, to, seconds, startSamples, decay, noise]);

    /// <summary>The one knock there is, as loud as asked.</summary>
    private static SoundPart Knock(double peak) => new(Maker.Knock, 70, [peak, 420, 260, 0.008, 0.022, 2.76, 0.5]);

    private static SoundPart Chord(double peak, int milliseconds) => new(Maker.Chord, milliseconds, [peak]);

    private static SoundPart Silence(int milliseconds) => new(Maker.Silence, milliseconds, []);
}

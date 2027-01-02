namespace AxKit.Core.Contracts;

/// <summary>How a part of a sound is made, which is its voice. Each says the order of its numbers (<see cref="SoundPart.Numbers"/>).</summary>
public enum Maker
{
    /// <summary>Smooth notes one after another: the peak, then each note's pitch and milliseconds.</summary>
    Notes,

    /// <summary>Small bells that ring out: the peak, then each bell's start in seconds, pitch, level and ring in seconds.</summary>
    Bells,

    /// <summary>A slide of the pitch: the peak, from, to, how many.</summary>
    Swoop,

    /// <summary>A struck click: the peak, the share of noise, then the pitch of each strike.</summary>
    Strikes,

    /// <summary>A mouth pop: the peak, from, to, the seconds of the fall, the seconds in all.</summary>
    Pop,

    /// <summary>A glassy tick: the peak, from, to, the seconds, the samples of its start, its decay, its share of noise.</summary>
    Tick,

    /// <summary>A wooden knock: the peak, from, to, the seconds of the fall, the ring, the overtone's ratio and its level.</summary>
    Knock,

    /// <summary>A slow chord: the peak; its tones are rows of <see cref="SoundTable.Chords"/>.</summary>
    Chord,
    Silence,
}

/// <summary>One part of a sound, its length and its numbers, in the order its <see cref="Maker"/> says; pitches are in hertz.</summary>
public sealed record SoundPart(Maker Maker, int Milliseconds, IReadOnlyList<double> Numbers);

/// <summary>Which way a sound goes.</summary>
public enum Goes
{
    Up,
    Down,
    Level,
    Nowhere,
}

/// <summary>How high a sound lies.</summary>
public enum Height
{
    Low,
    Middle,
    High,
}

/// <summary>How a sound came to be the one that is heard. Nothing but the maintainer's ear chooses a sound.</summary>
public enum HowChosen
{
    /// <summary>The maintainer heard several played and took this one.</summary>
    ByEar,

    /// <summary>Made to the maintainer's description, and kept.</summary>
    ToADescription,

    /// <summary>Never chosen from candidates: liked as it was.</summary>
    LikedAsItWas,
}

/// <summary>What a sound belongs with, by when it is heard: each has its longest time (<see cref="SoundTable.Families"/>).</summary>
public enum SoundFamily
{
    AfterTheUsersKey,
    EnteringAPlace,
    Arriving,
    StepOfATurn,
    WhileAProgramWorks,
    AskingTheUser,
    CallFromBehind,
    WorkBehind,
    WhileWorkRunsBehind,
    WindowOpening,
}

/// <summary>One family: the longest a sound of it may be, null for one that lasts as long as the work, and how it is made.</summary>
public sealed record SoundFamilyRow(SoundFamily Id, int? LongestMilliseconds, string Made, bool Confirmed = false);

/// <summary>The four slow chords, in the order of <see cref="SoundTable.Chords"/>.</summary>
public enum ChordName
{
    C,
    AMinor,
    F,
    G,
}

/// <summary>One of the four slow chords: its tones from the bottom up, its one high bell, and its tones in the music.</summary>
public sealed record ChordRow(ChordName Id, IReadOnlyList<double> Tones, double Bell, IReadOnlyList<double> InTheMusic, bool Confirmed = false);

/// <summary>What follows the mark of a window whose app has no figure of its own.</summary>
public sealed record WindowVoiceRow(WindowType Type, IReadOnlyList<SoundPart> Parts, bool Confirmed = false);

/// <summary>
/// One sound. <paramref name="Heard"/> is what it is like, in words; <paramref name="Parts"/> are its numbers, and its length
/// is theirs, to the millisecond; <paramref name="On"/> is the day of the choice, null where none was
/// written down. What raises it, and the setting that silences it, stand in <see cref="EventTable"/>.
/// </summary>
public sealed record SoundRow(
    Sound Id,
    SoundFamily Family,
    string Heard,
    Goes Goes,
    Height Height,
    IReadOnlyList<SoundPart> Parts,
    HowChosen Chosen,
    DateOnly? On = null,
    bool Confirmed = false)
{
    public int Milliseconds => Parts.Sum(part => part.Milliseconds);
}

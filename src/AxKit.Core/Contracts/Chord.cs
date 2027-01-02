namespace AxKit.Core.Contracts;

/// <summary>The keys held while another is pressed. The Windows key is not here: no key of axKit's has it.</summary>
[Flags]
public enum HeldKeys
{
    None = 0,
    Control = 1,
    Alt = 2,
    Shift = 4,
}

/// <summary>The keys a chord can end in. A key that is not here cannot be written, the NVDA key among them.</summary>
public enum KeyName
{
    A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9,
    F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
    Up, Down, Left, Right, Home, End, PageUp, PageDown,
    Enter, Escape, Tab, Space, Backspace, Delete, Applications,
    Plus, Minus, NumberPadPlus, NumberPadMinus,
    Comma, Period, Slash, Semicolon, Apostrophe, LeftBracket, RightBracket, Backslash,

    /// <summary>Alt pressed and let go with no other key.</summary>
    AltAlone,

    /// <summary>The letter of the button or the menu itself, which its own row gives.</summary>
    ItsLetter,

    /// <summary>Every letter or digit that no other row of the same place names.</summary>
    AnyLetter,

    /// <summary>Every typed character that no other row of the same place names.</summary>
    AnyCharacter,

    /// <summary>The key is not chosen yet.</summary>
    NotDecided,
}

/// <summary>
/// One press: a key, and what is held with it. It is written one way in code, <c>Chord.ControlShift(KeyName.Enter)</c>,
/// and said one way, "Control+Shift+Enter" (<see cref="Words"/>). A gesture is the same key pressed several times in a row,
/// what is held staying held: <c>Chord.Plain(KeyName.Enter).Pressed(4)</c>, "Enter four times". It is another chord than one
/// press of it.
/// </summary>
public sealed record Chord
{
    /// <summary>In the place of a key that is not chosen yet.</summary>
    public static readonly Chord NotDecided = new(HeldKeys.None, KeyName.NotDecided);

    private Chord(HeldKeys held, KeyName key, int times = 1)
    {
        Held = held;
        Key = key;
        Times = times;
    }

    public HeldKeys Held { get; }

    public KeyName Key { get; }

    /// <summary>How many presses it takes, each a new one: a key held down is one press.</summary>
    public int Times { get; }

    /// <summary>The chord in words: what is held, in the order Control, Alt, Shift, then the key.</summary>
    public string Words =>
        (Held.HasFlag(HeldKeys.Control) ? "Control+" : "")
        + (Held.HasFlag(HeldKeys.Alt) ? "Alt+" : "")
        + (Held.HasFlag(HeldKeys.Shift) ? "Shift+" : "")
        + KeyWords(Key)
        + Times switch
        {
            1 => "",
            2 => " twice",
            3 => " three times",
            _ => " four times",
        };

    /// <summary>The same key pressed this many times in a row, one to four.</summary>
    public Chord Pressed(int times) =>
        times is >= 1 and <= 4 ? new(Held, Key, times) : throw new ArgumentOutOfRangeException(nameof(times), times, "A gesture is one to four presses.");

    public static Chord Plain(KeyName key) => new(HeldKeys.None, key);

    public static Chord Control(KeyName key) => new(HeldKeys.Control, key);

    public static Chord Alt(KeyName key) => new(HeldKeys.Alt, key);

    public static Chord Shift(KeyName key) => new(HeldKeys.Shift, key);

    public static Chord ControlShift(KeyName key) => new(HeldKeys.Control | HeldKeys.Shift, key);

    public static Chord AltShift(KeyName key) => new(HeldKeys.Alt | HeldKeys.Shift, key);

    /// <summary>Never a key of axKit's (<see cref="TakenKeys"/>): written only to be refused.</summary>
    public static Chord ControlAlt(KeyName key) => new(HeldKeys.Control | HeldKeys.Alt, key);

    public override string ToString() => Words;

    private static string KeyWords(KeyName key) => key switch
    {
        >= KeyName.Digit0 and <= KeyName.Digit9 => ((int)(key - KeyName.Digit0)).ToString(),
        KeyName.PageUp => "Page Up",
        KeyName.PageDown => "Page Down",
        KeyName.NumberPadPlus => "Number pad plus",
        KeyName.NumberPadMinus => "Number pad minus",
        KeyName.LeftBracket => "Left bracket",
        KeyName.RightBracket => "Right bracket",
        KeyName.AltAlone => "Alt alone",
        KeyName.ItsLetter => "its letter",
        KeyName.AnyLetter => "any other letter",
        KeyName.AnyCharacter => "any other character",
        KeyName.NotDecided => "not decided",
        _ => key.ToString(),
    };
}

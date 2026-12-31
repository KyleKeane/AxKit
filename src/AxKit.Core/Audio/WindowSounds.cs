using AxKit.Core.Events;

namespace AxKit.Core.Audio;

/// <summary>
/// The sound of a window opening (docs/axKit/SPEC.md AX-7.11a): the mark, the same for every window, a breath, then
/// the app's own figure, so that the user knows at once that a window comes and whose, and waits for it. Each figure
/// is the voice of the window's type with the app's own pitches or order; a window whose app has no line of
/// <see cref="Figures"/> plays its type's voice in its place. Chosen by the maintainer by ear on 2026-12-20, from
/// candidates played with their spoken names by tools\sound-try.ps1 ("Yes, build them as heard"), and built here
/// number for number, one named part or one app a line. Which parts a type has is <see cref="EventPresenter.PartsOf"/>'s;
/// this class gives each part its samples and joins them. Pure, tested.
/// </summary>
public static class WindowSounds
{
    /// <summary>The breath between the mark and what follows it.</summary>
    public const int BreathMilliseconds = 40;

    /// <summary>The parts every window can have whatever its app, in the order of <see cref="EventSound"/>: the app's own figure is <see cref="Figures"/>'.</summary>
    public static readonly IReadOnlyList<EventSound> AllParts =
        [EventSound.WindowMark, EventSound.EditorVoice, EventSound.ConversationVoice, EventSound.NavigatorVoice, EventSound.HotkeyVoice];

    /// <summary>The samples of one part, as the maintainer picked it.</summary>
    public static byte[] Make(EventSound part) => part switch
    {
        // The mark: C5, E5, G5, C6, E6, 25 ms each, running up.
        EventSound.WindowMark => WaveTone.Notes(0.5, (523.25, 25), (659.25, 25), (783.99, 25), (1046.5, 25), (1318.5, 25)),
        // The text editor: one held note, E5.
        EventSound.EditorVoice => WaveTone.Notes(0.5, (659.25, 140)),
        // The conversation window, and the console window over it: two pops, as two voices taking turns.
        EventSound.ConversationVoice => Pops(HighPop, LowPop),
        // The item window: three struck notes going down, as rows of a list.
        EventSound.NavigatorVoice => Strikes(880, 698.46, 587.33),
        // The hotkey window: a double knock, nothing between.
        EventSound.HotkeyVoice => Knocks(MiddleKnock, MiddleKnock),
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no part of a window's opening made alone"),
    };

    /// <summary>The name of a part in the user's own sounds folder (<see cref="CustomSounds"/>): its file is this name with ".wav".</summary>
    public static string FileName(EventSound part) => part switch
    {
        EventSound.WindowMark => "window-mark",
        EventSound.EditorVoice => "editor-voice",
        EventSound.ConversationVoice => "conversation-voice",
        EventSound.NavigatorVoice => "navigator-voice",
        EventSound.HotkeyVoice => "hotkey-voice",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no part of a window's opening made alone"),
    };

    /// <summary>
    /// An app's own figure: what follows the mark when a window of <paramref name="App"/> of type
    /// <paramref name="Type"/> opens, in place of the type's voice. <paramref name="FileName"/> is the name of the app's
    /// whole opening, the mark and the figure, in the user's own sounds folder (<see cref="CustomSounds"/>).
    /// </summary>
    public sealed record AppFigure(string App, WindowType Type, string FileName, Func<byte[]> Make);

    /// <summary>
    /// The apps' own figures, one line per app, its name read from its line of <see cref="Dispatch.Apps"/> by its
    /// verb's constant (axTemplate has two windows, its browser and its launcher, and a line for each), in the order
    /// the maintainer heard them on 2026-12-20. The third column is a file's name in the user's sounds folder, written
    /// out: it stays as it is whatever the app is named. No two apps of one type share a figure (<c>WindowSoundsTests</c>).
    /// </summary>
    public static readonly IReadOnlyList<AppFigure> Figures =
    [
        // The item window: three strikes, A5, F5 and D5 in the app's own order.
        new(Dispatch.Of(Dispatch.AxFile).Name, WindowType.Navigator, "axfile-opening", () => Strikes(880, 698.46, 587.33)),
        new(Dispatch.Of(Dispatch.AxList).Name, WindowType.Navigator, "axlist-opening", () => Strikes(587.33, 698.46, 880)),
        new(Dispatch.Of(Dispatch.AxPass).Name, WindowType.Navigator, "axpass-opening", () => Strikes(880, 587.33, 880)),
        new(Dispatch.Of(Dispatch.AxMCP).Name, WindowType.Navigator, "axmcp-opening", () => Strikes(587.33, 880, 587.33)),
        new(Dispatch.Of(Dispatch.AxWorkflow).Name, WindowType.Navigator, "axworkflow-opening", () => Strikes(880, 880, 587.33)),
        new(Dispatch.Of(Dispatch.AxMedia).Name, WindowType.Navigator, "axmedia-opening", () => Strikes(587.33, 587.33, 880)),
        new(Dispatch.Of(Dispatch.AxProcess).Name, WindowType.Navigator, "axprocess-opening", () => Strikes(698.46, 698.46, 698.46)),
        new(Dispatch.Of(Dispatch.AxTemplate).Name, WindowType.Navigator, "axtemplate-opening", () => Strikes(880, 698.46, 880)),

        // The text editor: E5 held, or two short notes.
        new(Dispatch.Of(Dispatch.AxDown).Name, WindowType.Editor, "axdown-opening", () => WaveTone.Notes(0.5, (659.25, 140))),
        new(Dispatch.Of(Dispatch.AxJSON).Name, WindowType.Editor, "axjson-opening", () => WaveTone.Notes(0.5, (659.25, 70), (783.99, 70))),
        new(Dispatch.Of(Dispatch.AxRead).Name, WindowType.Editor, "axread-opening", () => WaveTone.Notes(0.5, (659.25, 70), (523.25, 70))),

        // The conversation window: two pops, high and low in the app's own order.
        new(Dispatch.Of(Dispatch.AxChatCloud).Name, WindowType.Conversation, "axchatcloud-opening", () => Pops(HighPop, LowPop)),
        new(Dispatch.Of(Dispatch.AxChatLocal).Name, WindowType.Conversation, "axchatlocal-opening", () => Pops(LowPop, HighPop)),
        new(Dispatch.Of(Dispatch.AxTerminal).Name, WindowType.Conversation, "axterminal-opening", () => Pops(HighPop, HighPop)),
        new(Dispatch.Of(Dispatch.AxCalc).Name, WindowType.Conversation, "axcalc-opening", () => Pops(LowPop, LowPop)),

        // The hotkey window: knocks, nothing between.
        new(Dispatch.Of(Dispatch.AxOpen).Name, WindowType.Hotkey, "axopen-opening", () => Knocks(MiddleKnock, MiddleKnock)),
        new(Dispatch.Of(Dispatch.AxClipboard).Name, WindowType.Hotkey, "axclipboard-opening", () => Knocks(HighKnock, LowKnock)),
        new(Dispatch.Of(Dispatch.AxHelp).Name, WindowType.Hotkey, "axhelp-opening", () => Knocks(LowKnock, HighKnock)),
        new(Dispatch.Of(Dispatch.AxTemplate).Name, WindowType.Hotkey, "axtemplate-launcher-opening", () => Knocks(MiddleKnock, MiddleKnock, MiddleKnock)),
    ];

    /// <summary>The figure of a window of <paramref name="app"/> of <paramref name="type"/>; null when the app has no line of its own for that type, or the window's app or type cannot be told.</summary>
    public static AppFigure? FigureOf(string? app, WindowType? type)
    {
        if (app is null || type is null)
        {
            return null;
        }

        foreach (var figure in Figures)
        {
            if (figure.Type == type && string.Equals(figure.App, app, StringComparison.Ordinal))
            {
                return figure;
            }
        }

        return null;
    }

    /// <summary>
    /// The one sound of the parts given, in their order (the samples of each, the user's own file or the made one): the
    /// first, then a breath before each next one. The mark and a type's voice, or the mark and an app's figure, make the
    /// sound of a window's opening.
    /// </summary>
    public static byte[] Joined(IReadOnlyList<byte[]> parts)
    {
        if (parts.Count == 0)
        {
            throw new ArgumentException("a window's opening has at least its mark", nameof(parts));
        }

        var joined = new List<byte[]>(parts.Count * 2 - 1) { parts[0] };
        for (var i = 1; i < parts.Count; i++)
        {
            joined.Add(WaveTone.Silence(BreathMilliseconds));
            joined.Add(parts[i]);
        }

        return joined.Count == 1 ? joined[0] : WaveTone.Joined([.. joined]);
    }

    // ---- the makers the parts and the figures are written with ----

    /// <summary>The item window's three struck notes, 50 ms each, in the order given.</summary>
    private static byte[] Strikes(double first, double second, double third) => WaveTone.Strikes(0.6, 50, 0.1, first, second, third);

    /// <summary>The conversation window's two pops, 60 ms of silence between.</summary>
    private static byte[] Pops(Func<byte[]> first, Func<byte[]> second) => WaveTone.Joined(first(), WaveTone.Silence(60), second());

    private static byte[] HighPop() => WaveTone.Pop(0.45, 700, 300, 0.006, 0.030);

    private static byte[] LowPop() => WaveTone.Pop(0.45, 520, 240, 0.006, 0.030);

    /// <summary>The hotkey window's knocks, nothing between.</summary>
    private static byte[] Knocks(params Func<byte[]>[] knocks) => WaveTone.Joined([.. knocks.Select(knock => knock())]);

    private static byte[] MiddleKnock() => WaveTone.Knock(0.5, 420, 260, 0.008, 0.022, 2.76, 0.5, 70);

    private static byte[] HighKnock() => WaveTone.Knock(0.5, 560, 340, 0.008, 0.022, 2.76, 0.5, 70);

    private static byte[] LowKnock() => WaveTone.Knock(0.5, 320, 200, 0.008, 0.022, 2.76, 0.5, 70);
}

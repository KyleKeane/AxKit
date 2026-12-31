using AxKit.Core.Audio;
using AxKit.Core.Events;

namespace AxKit.Tests;

/// <summary>
/// The sound of a window opening (docs/axKit/SPEC.md AX-7.11a; <see cref="WindowSounds"/>): each part is the maker's
/// call the maintainer picked by ear on 2026-12-20, number for number, and so is each app's own figure; a window's
/// sound is the mark, 40 ms of silence, then its app's figure, or its type's voice for an app named as having none; a
/// window of none of the types has the mark alone; no two apps of one type share a figure; and every part and every
/// app's whole opening has its name in the user's sounds folder.
/// </summary>
public sealed class WindowSoundsTests
{
    private static int Samples(byte[] wav) => (wav.Length - WaveTone.HeaderLength) / 2;

    private static byte[] Body(byte[] wav) => wav[WaveTone.HeaderLength..];

    [Fact]
    public void Each_part_is_the_call_picked_by_ear()
    {
        Assert.Equal(WaveTone.Notes(0.5, (523.25, 25), (659.25, 25), (783.99, 25), (1046.5, 25), (1318.5, 25)), WindowSounds.Make(EventSound.WindowMark));
        Assert.Equal(WaveTone.Notes(0.5, (659.25, 140)), WindowSounds.Make(EventSound.EditorVoice));
        Assert.Equal(
            WaveTone.Joined(WaveTone.Pop(0.45, 700, 300, 0.006, 0.030), WaveTone.Silence(60), WaveTone.Pop(0.45, 520, 240, 0.006, 0.030)),
            WindowSounds.Make(EventSound.ConversationVoice));
        Assert.Equal(WaveTone.Strikes(0.6, 50, 0.1, 880, 698.46, 587.33), WindowSounds.Make(EventSound.NavigatorVoice));
        var knock = WaveTone.Knock(0.5, 420, 260, 0.008, 0.022, 2.76, 0.5, 70);
        Assert.Equal(WaveTone.Joined(knock, knock), WindowSounds.Make(EventSound.HotkeyVoice));
    }

    [Fact]
    public void The_mark_is_five_notes_of_25_ms_and_each_voice_has_its_length()
    {
        // Each note's samples are counted alone (25 ms is 551 samples at 22050 Hz), so the mark is five of them.
        Assert.Equal(5 * (25 * WaveTone.SampleRate / 1000), Samples(WindowSounds.Make(EventSound.WindowMark)));
        Assert.Equal(140 * WaveTone.SampleRate / 1000, Samples(WindowSounds.Make(EventSound.EditorVoice)));
        Assert.Equal(50 * WaveTone.SampleRate / 1000 * 3, Samples(WindowSounds.Make(EventSound.NavigatorVoice)));
        var knock = WaveTone.Knock(0.5, 420, 260, 0.008, 0.022, 2.76, 0.5, 70);
        Assert.Equal(2 * Samples(knock), Samples(WindowSounds.Make(EventSound.HotkeyVoice)));
        Assert.All(WindowSounds.AllParts, part => Assert.True(Samples(WindowSounds.Make(part)) > 0));
    }

    [Fact]
    public void A_windows_sound_is_the_mark_a_breath_and_its_types_voice()
    {
        Assert.Equal(40, WindowSounds.BreathMilliseconds);
        foreach (var type in Enum.GetValues<WindowType>())
        {
            var parts = EventPresenter.PartsOf(type);
            var joined = WindowSounds.Joined([.. parts.Select(WindowSounds.Make)]);
            var expected = Body(WindowSounds.Make(EventSound.WindowMark))
                .Concat(new byte[882 * 2])
                .Concat(Body(WindowSounds.Make(parts[1])))
                .ToArray();
            Assert.Equal(expected, Body(joined));
        }

        // A window of none of the types: the mark alone, nothing after it.
        var alone = WindowSounds.Joined([.. EventPresenter.PartsOf(null).Select(WindowSounds.Make)]);
        Assert.Equal(WindowSounds.Make(EventSound.WindowMark), alone);
        Assert.Throws<ArgumentException>(() => WindowSounds.Joined([]));
    }

    [Fact]
    public void Every_part_has_its_name_in_the_users_sounds_folder()
    {
        Assert.Equal([.. WindowSounds.AllParts, EventSound.AppFigure], EventPresenter.SoundsOf(EventKind.WindowOpened));
        var names = CustomSounds.Names.Select(name => name.Name).ToList();
        Assert.All(WindowSounds.AllParts, part => Assert.Contains(WindowSounds.FileName(part), names));
        Assert.Equal(WindowSounds.AllParts.Count, WindowSounds.AllParts.Select(WindowSounds.FileName).Distinct().Count());
        Assert.Throws<ArgumentOutOfRangeException>(() => WindowSounds.Make(EventSound.Edge));
        Assert.Throws<ArgumentOutOfRangeException>(() => WindowSounds.FileName(EventSound.Edge));
        // The app's figure is made by its line alone, never as a part of its own.
        Assert.Throws<ArgumentOutOfRangeException>(() => WindowSounds.Make(EventSound.AppFigure));
    }

    // ---- each app's own figure, the maintainer's pick by ear of 2026-12-20 ("Yes, build them as heard") ----

    private static byte[] Strikes(double a, double b, double c) => WaveTone.Strikes(0.6, 50, 0.1, a, b, c);

    private static readonly byte[] HighPop = WaveTone.Pop(0.45, 700, 300, 0.006, 0.030);
    private static readonly byte[] LowPop = WaveTone.Pop(0.45, 520, 240, 0.006, 0.030);

    private static byte[] Pops(byte[] first, byte[] second) => WaveTone.Joined(first, WaveTone.Silence(60), second);

    private static readonly byte[] MiddleKnock = WaveTone.Knock(0.5, 420, 260, 0.008, 0.022, 2.76, 0.5, 70);
    private static readonly byte[] HighKnock = WaveTone.Knock(0.5, 560, 340, 0.008, 0.022, 2.76, 0.5, 70);
    private static readonly byte[] LowKnock = WaveTone.Knock(0.5, 320, 200, 0.008, 0.022, 2.76, 0.5, 70);

    /// <summary>The figures as the maintainer heard them, number for number, by app and window type.</summary>
    private static readonly (string App, WindowType Type, byte[] Samples)[] Heard =
    [
        ("axFile", WindowType.Navigator, Strikes(880, 698.46, 587.33)),
        ("axList", WindowType.Navigator, Strikes(587.33, 698.46, 880)),
        ("axPass", WindowType.Navigator, Strikes(880, 587.33, 880)),
        ("axMCP", WindowType.Navigator, Strikes(587.33, 880, 587.33)),
        ("axWorkflow", WindowType.Navigator, Strikes(880, 880, 587.33)),
        ("axMedia", WindowType.Navigator, Strikes(587.33, 587.33, 880)),
        ("axProcess", WindowType.Navigator, Strikes(698.46, 698.46, 698.46)),
        ("axTemplate", WindowType.Navigator, Strikes(880, 698.46, 880)),
        ("axDown", WindowType.Editor, WaveTone.Notes(0.5, (659.25, 140))),
        ("axJSON", WindowType.Editor, WaveTone.Notes(0.5, (659.25, 70), (783.99, 70))),
        ("axRead", WindowType.Editor, WaveTone.Notes(0.5, (659.25, 70), (523.25, 70))),
        ("axChatCloud", WindowType.Conversation, Pops(HighPop, LowPop)),
        ("axChatLocal", WindowType.Conversation, Pops(LowPop, HighPop)),
        ("axTerminal", WindowType.Conversation, Pops(HighPop, HighPop)),
        ("axCalc", WindowType.Conversation, Pops(LowPop, LowPop)),
        ("axOpen", WindowType.Hotkey, WaveTone.Joined(MiddleKnock, MiddleKnock)),
        ("axClipboard", WindowType.Hotkey, WaveTone.Joined(HighKnock, LowKnock)),
        ("axHelp", WindowType.Hotkey, WaveTone.Joined(LowKnock, HighKnock)),
        ("axTemplate", WindowType.Hotkey, WaveTone.Joined(MiddleKnock, MiddleKnock, MiddleKnock)),
    ];

    /// <summary>
    /// The apps of <c>Dispatch.Apps</c> whose window plays its type's voice, having no figure of its own: none today,
    /// every app's window has its line. An app added later without a line is named here, or given its line.
    /// </summary>
    private static readonly string[] PlaysItsTypesVoice = [];

    [Fact]
    public void Each_apps_figure_is_the_call_picked_by_ear()
    {
        Assert.Equal(Heard.Length, WindowSounds.Figures.Count);
        foreach (var (app, type, samples) in Heard)
        {
            var figure = WindowSounds.FigureOf(app, type);
            Assert.True(figure is not null, $"{app} has no figure for its {type} window");
            Assert.True(samples.AsSpan().SequenceEqual(figure!.Make()), $"{app}'s {type} figure is not the one heard");
        }
    }

    [Fact]
    public void Every_apps_window_has_its_figure_or_is_named_as_playing_its_types_voice()
    {
        foreach (var app in AxKit.Core.Dispatch.Apps)
        {
            Assert.NotNull(app.Window);
            var figure = WindowSounds.FigureOf(app.Name, app.Window);
            Assert.True(figure is not null || PlaysItsTypesVoice.Contains(app.Name),
                $"{app.Name}'s window has no figure of its own in WindowSounds.Figures: give it its line, or name it in PlaysItsTypesVoice");
        }

        // axTemplate's second window, the launcher on the hotkey window, has its line too (docs/axKit/components.json).
        Assert.NotNull(WindowSounds.FigureOf("axTemplate", WindowType.Hotkey));

        // Every line names an app of Dispatch.Apps, once per window type.
        var names = AxKit.Core.Dispatch.Apps.Select(app => app.Name).ToHashSet(StringComparer.Ordinal);
        Assert.All(WindowSounds.Figures, figure => Assert.Contains(figure.App, names));
        Assert.Equal(WindowSounds.Figures.Count, WindowSounds.Figures.Select(figure => (figure.App, figure.Type)).Distinct().Count());

        // An app or a type that cannot be told has no figure: the type's voice, or the mark alone.
        Assert.Null(WindowSounds.FigureOf(null, WindowType.Navigator));
        Assert.Null(WindowSounds.FigureOf("axFile", null));
        Assert.Null(WindowSounds.FigureOf("axFile", WindowType.Hotkey));
        Assert.Null(WindowSounds.FigureOf("axfile", WindowType.Navigator));
    }

    [Fact]
    public void No_two_apps_of_one_type_share_a_figure()
    {
        foreach (var group in WindowSounds.Figures.GroupBy(figure => figure.Type))
        {
            var made = group.Select(figure => (figure.App, Samples: figure.Make())).ToList();
            for (var i = 0; i < made.Count; i++)
            {
                for (var j = i + 1; j < made.Count; j++)
                {
                    Assert.False(made[i].Samples.AsSpan().SequenceEqual(made[j].Samples),
                        $"{made[i].App} and {made[j].App} share one figure in the {group.Key} window");
                }
            }
        }
    }

    [Fact]
    public void A_window_with_its_apps_figure_sounds_the_mark_a_breath_and_the_figure()
    {
        foreach (var figure in WindowSounds.Figures)
        {
            Assert.Equal([EventSound.WindowMark, EventSound.AppFigure], EventPresenter.PartsOf(figure.Type, appFigure: true));
            var joined = WindowSounds.Joined([WindowSounds.Make(EventSound.WindowMark), figure.Make()]);
            var expected = Body(WindowSounds.Make(EventSound.WindowMark))
                .Concat(new byte[882 * 2])
                .Concat(Body(figure.Make()))
                .ToArray();
            Assert.Equal(expected, Body(joined));
        }

        // A window of none of the types has the mark alone, whatever its app.
        Assert.Equal([EventSound.WindowMark], EventPresenter.PartsOf(null, appFigure: true));
    }

    [Fact]
    public void Every_apps_whole_opening_has_its_name_in_the_users_sounds_folder()
    {
        var names = CustomSounds.Names.Select(name => name.Name).ToList();
        Assert.All(WindowSounds.Figures, figure => Assert.Contains(figure.FileName, names));
        Assert.Equal(WindowSounds.Figures.Count, WindowSounds.Figures.Select(figure => figure.FileName).Distinct().Count());
        Assert.All(WindowSounds.Figures, figure => Assert.Equal(figure.App.ToLowerInvariant(), figure.FileName.Split('-')[0]));
        Assert.All(WindowSounds.Figures, figure => Assert.EndsWith("-opening", figure.FileName, StringComparison.Ordinal));
    }
}

using System.Text.Json;
using AxKit.Core.Events;

namespace AxKit.Tests;

/// <summary>
/// The kinds of event and their sounds in code (<see cref="EventKind"/>, <see cref="EventSound"/>,
/// <see cref="EventPresenter"/>; docs/axKit/events.md EV-3, EV-5.2, EV-6.4) against docs/axKit/families.json, where
/// they are written for people: the same kinds in the same order, the same sounds for each, both ways. A kind or a
/// sound added in one place alone fails here.
/// </summary>
[Trait("Holds", "events")]
public sealed class EventKindTests
{
    /// <summary>The kinds of the file in its order, each with the sounds the file gives it.</summary>
    private static IReadOnlyList<(string Id, IReadOnlyList<string> Sounds)> KindsOfTheFile()
    {
        using var document = Families();
        var kinds = new List<(string Id, IReadOnlyList<string> Sounds)>();
        foreach (var family in document.RootElement.GetProperty("events").EnumerateArray())
        {
            foreach (var member in family.GetProperty("members").EnumerateArray())
            {
                var sounds = member.TryGetProperty("sounds", out var named)
                    ? named.EnumerateArray().Select(sound => sound.GetString()!).ToList()
                    : [];
                kinds.Add((member.GetProperty("id").GetString()!, sounds));
            }
        }

        return kinds;
    }

    private static JsonDocument Families() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "families.json")));

    [Fact]
    public void The_kinds_in_code_are_the_files_kinds_in_its_order()
    {
        var file = KindsOfTheFile().Select(kind => kind.Id).ToList();
        var code = Enum.GetValues<EventKind>().Select(EventPresenter.Id).ToList();
        Assert.True(file.SequenceEqual(code),
            "The kinds of event in AxKit.Core/Events/EventKind.cs and in docs/axKit/families.json differ. Only in the file: "
            + string.Join(", ", file.Except(code)) + ". Only in the code: " + string.Join(", ", code.Except(file))
            + ". When both lists hold the same kinds, their order differs: the enumeration follows the file's.");
    }

    [Fact]
    public void Each_kind_has_in_the_table_the_sounds_the_file_gives_it()
    {
        foreach (var (id, sounds) in KindsOfTheFile())
        {
            var kind = EventPresenter.Of(id);
            Assert.True(kind is not null, $"The file's kind '{id}' is no value of EventKind.");
            Assert.True(sounds.SequenceEqual(EventPresenter.SoundsOf(kind!.Value).Select(sound => sound.ToString())),
                $"'{id}': docs/axKit/families.json gives it the sounds [{string.Join(", ", sounds)}] and EventPresenter.SoundsOf gives [{string.Join(", ", EventPresenter.SoundsOf(kind.Value))}]. A sound is given to a kind in both places, by the maintainer's ear.");
        }
    }

    [Fact]
    public void The_sounds_in_code_are_the_files_sounds()
    {
        using var document = Families();
        var file = document.RootElement.GetProperty("sounds").EnumerateArray()
            .SelectMany(family => family.GetProperty("members").EnumerateArray())
            .Select(member => member.GetProperty("id").GetString()!)
            .Order(StringComparer.Ordinal).ToList();
        var code = Enum.GetNames<EventSound>().Order(StringComparer.Ordinal).ToList();
        Assert.Equal(file, code);
    }

    [Fact]
    public void Every_sound_is_the_sound_of_a_kind()
    {
        var used = Enum.GetValues<EventKind>().SelectMany(EventPresenter.SoundsOf).ToHashSet();
        Assert.DoesNotContain(Enum.GetValues<EventSound>(), sound => !used.Contains(sound));
    }

    /// <summary>
    /// The sounds page (docs/axKit/sounds.md, tools/sounds-page.ps1) has its source complete: every sound of the file
    /// has its words for a listener and its switches (an empty list for one that always plays), and every kind with
    /// two sounds says when each is heard, so that every kind with a sound has its words on the page. A kind's
    /// "keptByEar" (a sound the maintainer heard again and kept against its class's design) names its own sounds alone.
    /// </summary>
    [Fact]
    public void Every_sound_has_its_words_and_its_switches_for_the_sounds_page()
    {
        using var document = Families();
        foreach (var member in document.RootElement.GetProperty("sounds").EnumerateArray()
            .SelectMany(family => family.GetProperty("members").EnumerateArray()))
        {
            var id = member.GetProperty("id").GetString();
            Assert.True(member.TryGetProperty("plain", out var plain) && !string.IsNullOrWhiteSpace(plain.GetString()),
                $"The sound '{id}' has no 'plain' in docs/axKit/families.json: what is heard, in a listener's words.");
            Assert.True(member.TryGetProperty("switches", out var switches) && switches.ValueKind == JsonValueKind.Array,
                $"The sound '{id}' has no 'switches' in docs/axKit/families.json: an empty list for a sound that always plays.");
        }

        foreach (var family in document.RootElement.GetProperty("events").EnumerateArray())
        {
            foreach (var member in family.GetProperty("members").EnumerateArray())
            {
                var id = member.GetProperty("id").GetString();
                List<string> sounds = member.TryGetProperty("sounds", out var named)
                    ? named.EnumerateArray().Select(sound => sound.GetString()!).ToList()
                    : [];
                var heardWhen = member.TryGetProperty("heardWhen", out var given)
                    ? given.EnumerateObject().Select(entry => entry.Name).ToList()
                    : [];
                Assert.True(heardWhen.All(sounds.Contains), $"'{id}': 'heardWhen' names a sound that is not one of the kind's.");
                var kept = member.TryGetProperty("keptByEar", out var keptGiven)
                    ? keptGiven.EnumerateObject().Select(entry => entry.Name).ToList()
                    : [];
                Assert.True(kept.All(sounds.Contains), $"'{id}': 'keptByEar' names a sound that is not one of the kind's.");
                if (sounds.Count > 1)
                {
                    Assert.True(sounds.All(heardWhen.Contains), $"'{id}' has two sounds: 'heardWhen' must say when each is heard.");
                }
            }
        }
    }

    /// <summary>
    /// The sound design (docs/axKit/sounds.md, EV-5.7): every class of events with a sound has its design, and each
    /// sound of each of its kinds is under exactly one of the design's directions; a direction names kinds of its class,
    /// words of the file's lists and where it comes from; every sound has its shape in the words of the file's lists.
    /// The attention requests (the class that holds a "system") name every kind of their class that has a sound, each
    /// request a kind of the file; each keeps a sound of its own (the maintainer's ear, 2026-12-21: no part shared by
    /// the requests). A kind added with a sound and no place in its class's design fails here.
    /// </summary>
    [Fact]
    public void Every_kind_with_a_sound_has_its_place_in_its_class_design_and_every_sound_its_shape()
    {
        using var document = Families();
        var root = document.RootElement;
        var design = root.GetProperty("soundDesign");
        HashSet<string> Ids(string list) => design.GetProperty(list).EnumerateArray().Select(entry => entry.GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal);
        var voices = Ids("voices");
        var directions = Ids("directions");
        var registers = Ids("registers");
        var rules = Ids("rules");
        var wrong = new List<string>();

        foreach (var member in root.GetProperty("sounds").EnumerateArray().SelectMany(family => family.GetProperty("members").EnumerateArray()))
        {
            var id = member.GetProperty("id").GetString();
            if (!member.TryGetProperty("shape", out var shape))
            {
                wrong.Add($"The sound '{id}' has no \"shape\": its voice, direction, length in ms and register.");
                continue;
            }

            var voice = shape.TryGetProperty("voice", out var v) ? v.GetString() ?? string.Empty : string.Empty;
            if (voice != "varies" && !voice.Split(" and ").All(voices.Contains))
            {
                wrong.Add($"The sound '{id}' has the voice '{voice}', which is not of soundDesign's voices.");
            }

            if (!shape.TryGetProperty("direction", out var d) || !directions.Contains(d.GetString() ?? string.Empty))
            {
                wrong.Add($"The sound '{id}' has no direction of soundDesign's directions.");
            }

            if (!shape.TryGetProperty("register", out var r) || !registers.Contains(r.GetString() ?? string.Empty))
            {
                wrong.Add($"The sound '{id}' has no register of soundDesign's registers.");
            }

            if (!shape.TryGetProperty("ms", out var ms) || ms.ValueKind != JsonValueKind.Number || ms.GetInt32() <= 0)
            {
                wrong.Add($"The sound '{id}' has no length in ms.");
            }
        }

        foreach (var family in root.GetProperty("events").EnumerateArray())
        {
            var classId = family.GetProperty("id").GetString();
            var kinds = family.GetProperty("members").EnumerateArray()
                .ToDictionary(member => member.GetProperty("id").GetString()!, member => member.GetProperty("sounds").EnumerateArray().Select(sound => sound.GetString()!).ToList(), StringComparer.Ordinal);
            if (kinds.Values.All(sounds => sounds.Count == 0))
            {
                continue;
            }

            if (!family.TryGetProperty("design", out var classDesign))
            {
                wrong.Add($"The class '{classId}' has kinds with a sound and no \"design\".");
                continue;
            }

            if (string.IsNullOrWhiteSpace(classDesign.GetProperty("ear").GetString()) || classDesign.GetProperty("longestMs").GetInt32() <= 0
                || !classDesign.GetProperty("voices").EnumerateArray().All(entry => voices.Contains(entry.GetString()!)))
            {
                wrong.Add($"The class '{classId}': its design needs its words for the ear, its longest length and voices of soundDesign's list.");
            }

            var ways = classDesign.GetProperty("directions").EnumerateArray().ToList();
            foreach (var way in ways)
            {
                var named = way.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetString()!).ToList();
                if (named.Count == 0 || !named.All(kinds.ContainsKey)
                    || !way.GetProperty("is").EnumerateArray().All(entry => entry.GetString() == "any" || directions.Contains(entry.GetString()!))
                    || !way.GetProperty("from").EnumerateArray().All(entry => entry.GetString() == "as-built" || rules.Contains(entry.GetString()!))
                    || string.IsNullOrWhiteSpace(way.GetProperty("says").GetString()))
                {
                    wrong.Add($"The class '{classId}': a direction of its design names a kind of another class or none, or words that are not soundDesign's, or says nothing.");
                }
            }

            foreach (var (kind, sounds) in kinds)
            {
                foreach (var sound in sounds)
                {
                    var under = ways.Count(way => way.GetProperty("kinds").EnumerateArray().Any(entry => entry.GetString() == kind)
                        && (!way.TryGetProperty("sounds", out var only) || only.EnumerateArray().Any(entry => entry.GetString() == sound)));
                    if (under != 1)
                    {
                        wrong.Add($"The class '{classId}': the sound {sound} of '{kind}' is under {under} directions of the class's design, where it must be under one.");
                    }
                }
            }

            if (classDesign.TryGetProperty("system", out var system))
            {
                var requested = new HashSet<string>(StringComparer.Ordinal);
                foreach (var request in system.GetProperty("requests").EnumerateArray())
                {
                    var name = request.GetProperty("name").GetString();
                    var kind = request.GetProperty("kind").GetString()!;
                    var built = request.GetProperty("built").GetBoolean();
                    if (built != (kind.Length > 0))
                    {
                        wrong.Add($"The request '{name}': a request that is built names its kind, and one that is not names none.");
                        continue;
                    }

                    if (kind.Length == 0)
                    {
                        continue;
                    }

                    requested.Add(kind);
                    var value = EventPresenter.Of(kind);
                    if (value is null)
                    {
                        wrong.Add($"The request '{name}' names the kind '{kind}', which is no kind of the file.");
                    }
                }

                foreach (var (kind, sounds) in kinds)
                {
                    if (sounds.Count > 0 && !requested.Contains(kind))
                    {
                        wrong.Add($"The class '{classId}' is a system of requests, and its kind '{kind}' has a sound and is none of the system's requests.");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, "docs/axKit/families.json, the sound design:\n" + string.Join("\n", wrong));
    }

    /// <summary>
    /// EV-3.3: the kinds that still sound two ways, exactly these, each with its two sounds in the file's order. One
    /// leaves this list when the maintainer has decided it by ear (one sound, or two kinds), and none joins it. A
    /// window opening is not one of them: its sounds are the parts of its one sound, which the window's type chooses
    /// (<see cref="EventPresenter.IsComposed"/>, held below).
    /// </summary>
    [Fact]
    public void Three_kinds_still_have_two_sounds_and_no_other_kind_has()
    {
        var two = Enum.GetValues<EventKind>().Where(kind => EventPresenter.SoundsOf(kind).Count > 1 && !EventPresenter.IsComposed(kind))
            .Select(kind => $"{kind}: {string.Join(", ", EventPresenter.SoundsOf(kind))}").ToList();
        Assert.Equal(
            [
                "NothingFound: Nothing, Edge",
                "NoCommand: Unassigned, Edge",
                "ProgramAsks: Notice, Question",
            ],
            two);
    }

    [Fact]
    public void A_kind_has_the_sounds_of_the_table_and_no_other()
    {
        Assert.Equal([EventSound.Edge], EventPresenter.SoundsOf(EventKind.Edge));
        Assert.Equal([EventSound.Nothing, EventSound.Edge], EventPresenter.SoundsOf(EventKind.NothingFound));
        Assert.Empty(EventPresenter.SoundsOf(EventKind.Landed));
        Assert.Empty(EventPresenter.SoundsOf(EventKind.Upkeep));
        Assert.True(EventPresenter.Allows(EventKind.Edge, EventSound.Edge));
        Assert.True(EventPresenter.Allows(EventKind.NothingFound, EventSound.Edge));
        Assert.True(EventPresenter.Allows(EventKind.NothingFound, EventSound.Nothing));
        Assert.False(EventPresenter.Allows(EventKind.NothingFound, EventSound.Notice));
        Assert.False(EventPresenter.Allows(EventKind.Landed, EventSound.Edge));

        // A number that is no kind has no sound, and asking is no fault.
        Assert.Empty(EventPresenter.SoundsOf((EventKind)(-1)));
        Assert.Empty(EventPresenter.SoundsOf((EventKind)10_000));
        Assert.False(EventPresenter.Allows((EventKind)10_000, EventSound.Edge));
    }

    /// <summary>
    /// AX-7.11a: a window opening is no longer silent. Its sounds are the mark, the four voices and the app's own
    /// figure; for a window of a type its one sound is the mark then that type's voice, or the mark then the app's figure
    /// when its app has one; for a window of none, the mark alone. It is the one kind so composed.
    /// </summary>
    [Fact]
    public void A_window_opening_sounds_the_mark_and_the_voice_of_its_type()
    {
        Assert.Equal(
            [EventSound.WindowMark, EventSound.EditorVoice, EventSound.ConversationVoice, EventSound.NavigatorVoice, EventSound.HotkeyVoice, EventSound.AppFigure],
            EventPresenter.SoundsOf(EventKind.WindowOpened));
        Assert.Equal([EventSound.WindowMark, EventSound.AppFigure], EventPresenter.PartsOf(WindowType.Editor, appFigure: true));
        Assert.Equal([EventSound.WindowMark, EventSound.AppFigure], EventPresenter.PartsOf(WindowType.Hotkey, appFigure: true));
        Assert.Equal([EventSound.WindowMark], EventPresenter.PartsOf(null, appFigure: true));
        Assert.Equal([EventSound.WindowMark, EventSound.EditorVoice], EventPresenter.PartsOf(WindowType.Editor));
        Assert.Equal([EventSound.WindowMark, EventSound.ConversationVoice], EventPresenter.PartsOf(WindowType.Conversation));
        Assert.Equal([EventSound.WindowMark, EventSound.NavigatorVoice], EventPresenter.PartsOf(WindowType.Navigator));
        Assert.Equal([EventSound.WindowMark, EventSound.HotkeyVoice], EventPresenter.PartsOf(WindowType.Hotkey));
        Assert.Equal([EventSound.WindowMark], EventPresenter.PartsOf(null));
        Assert.Equal([EventSound.WindowMark], EventPresenter.PartsOf((WindowType)99));

        // Every part a type can have is one of the kind's sounds, and the kind is the only one composed.
        foreach (var type in Enum.GetValues<WindowType>())
        {
            Assert.All(EventPresenter.PartsOf(type), part => Assert.True(EventPresenter.Allows(EventKind.WindowOpened, part)));
            Assert.All(EventPresenter.PartsOf(type, appFigure: true), part => Assert.True(EventPresenter.Allows(EventKind.WindowOpened, part)));
        }

        Assert.Equal([EventKind.WindowOpened], Enum.GetValues<EventKind>().Where(EventPresenter.IsComposed));
    }

    /// <summary>The table is made once and asked by the kind's number: the same list every time, and the kinds numbered from 0 in the order they are written.</summary>
    [Fact]
    public void The_table_is_made_once_and_the_kinds_are_numbered_in_their_order()
    {
        var kinds = Enum.GetValues<EventKind>();
        for (var i = 0; i < kinds.Length; i++)
        {
            Assert.Equal(i, (int)kinds[i]);
            Assert.Same(EventPresenter.SoundsOf(kinds[i]), EventPresenter.SoundsOf(kinds[i]));
        }
    }

    [Fact]
    public void An_id_is_the_name_in_small_letters_with_hyphens_and_names_its_kind_again()
    {
        Assert.Equal("edge", EventPresenter.Id(EventKind.Edge));
        Assert.Equal("landed-on-heading", EventPresenter.Id(EventKind.LandedOnHeading));
        Assert.Equal("ai-asks-to-run", EventPresenter.Id(EventKind.AiAsksToRun));
        Assert.Equal("turn-self-started", EventPresenter.Id(EventKind.TurnSelfStarted));
        foreach (var kind in Enum.GetValues<EventKind>())
        {
            Assert.Equal(kind, EventPresenter.Of(EventPresenter.Id(kind)));
        }

        Assert.Null(EventPresenter.Of("no-such-kind"));
        Assert.Null(EventPresenter.Of("Edge"));
        Assert.Null(EventPresenter.Of(string.Empty));
    }
}

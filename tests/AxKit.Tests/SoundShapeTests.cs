using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core.Audio;
using AxKit.Core.Events;

namespace AxKit.Tests;

/// <summary>
/// The shape of every sound in docs/axKit/families.json (its voice, its direction, its length and its register: the
/// sound design, docs/axKit/sounds.md) held to the samples. Where a sound is made of WaveTone's makers with their
/// numbers written in src/AxKit.Forms/Sounds.cs or src/AxKit.Core/Audio/WindowSounds.cs, the whole shape is worked out
/// from those numbers, the maker made again with them; every other sound's length is measured from its samples, and
/// its voice, direction and register are written by hand (the list below names those sounds). A sound changed by the
/// maintainer's ear and not in the file fails here, so that the page cannot drift from what is heard.
/// </summary>
[Trait("Holds", "events")]
public sealed class SoundShapeTests
{
    /// <summary>One stretch of pitch, in the order heard: a note, a glide, a strike, a bell; its weight is how long it sounds, in milliseconds.</summary>
    private sealed record Stretch(double From, double To, double Weight);

    /// <summary>A piece of an expression as the source writes it: Kind is "number", "word", "tuple" or "call"; a call has its Name.</summary>
    private sealed record Piece(string Kind, string Name, double Number, IReadOnlyList<Piece> Items);

    /// <summary>The samples of a sound and, where its makers and their numbers are known, its stretches of pitch and its voices.</summary>
    private sealed record Made(byte[] Wav, IReadOnlyList<Stretch>? Stretches, IReadOnlyList<string>? Voices);

    /// <summary>The whole sounds made in AxKit.Core that Sounds.cs takes by a call with no numbers: their length is measured, the rest is written by hand.</summary>
    private static readonly Dictionary<string, Func<byte[]>> Whole = new(StringComparer.Ordinal)
    {
        ["OpeningSounds.Form"] = OpeningSounds.Form,
        ["OpeningSounds.List"] = OpeningSounds.List,
        ["OpeningSounds.Field"] = OpeningSounds.Field,
        ["OpeningSounds.Text"] = OpeningSounds.Text,
        ["AmbientSounds.BackgroundStart"] = AmbientSounds.BackgroundStart,
        ["AmbientSounds.BackgroundFinish"] = AmbientSounds.BackgroundFinish,
        ["AmbientSounds.WorkingMusic"] = AmbientSounds.WorkingMusic,
        ["SpokenSounds.AutomationSoon"] = SpokenSounds.AutomationSoon,
    };

    [Fact]
    public void Every_sound_has_in_the_file_the_shape_its_samples_give()
    {
        var wrong = new List<string>();
        foreach (var (id, shape, made) in SoundsWithTheirSamples())
        {
            if (made is null)
            {
                wrong.Add($"'{id}': this test does not know where its samples are made; teach SamplesOf where.");
                continue;
            }

            var measured = Milliseconds(made.Wav);
            if (shape.Ms != measured)
            {
                wrong.Add($"'{id}': the file says {shape.Ms} ms, the samples last {measured} ms.");
            }

            if (made.Stretches is { } stretches && made.Voices is { } voices)
            {
                var voice = string.Join(" and ", voices.Distinct(StringComparer.Ordinal));
                var direction = Direction(stretches);
                var register = Register(stretches);
                if (shape.Voice != voice || shape.Direction != direction || shape.Register != register)
                {
                    wrong.Add($"'{id}': the file says {shape.Voice}, {shape.Direction}, {shape.Register}; the samples give {voice}, {direction}, {register}.");
                }
            }
        }

        Assert.True(wrong.Count == 0,
            "docs/axKit/families.json gives sounds a shape their samples do not have (each sound's \"shape\"; the rules are the file's soundDesign):\n"
            + string.Join("\n", wrong));
    }

    /// <summary>
    /// The sounds whose voice, direction and register the file holds by hand, since their samples are made in AxKit.Core
    /// by code this test does not read: exactly these, so that a new sound joins them only on purpose.
    /// </summary>
    [Fact]
    public void The_sounds_whose_voice_direction_and_register_are_written_by_hand_are_these()
    {
        var byHand = SoundsWithTheirSamples().Where(sound => sound.Made is { Stretches: null }).Select(sound => sound.Id).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(
            [
                "AppFigure", "AutomationSoon", "BackgroundChord", "BackgroundFinish", "BackgroundStart", "ConversationVoice", "FieldOpen",
                "FormOpen", "HotkeyVoice", "ListOpen", "Music", "NavigatorVoice", "TextOpen",
            ],
            byHand);
    }

    /// <summary>The rules of the shape, on sounds made here: the direction from the first pitch to the last, the register from the pitches weighted by how long each sounds, the length from the samples.</summary>
    [Fact]
    public void The_shape_is_worked_out_by_the_rules_the_file_states()
    {
        var falling = Make(ParseAll("WaveTone.Notes(0.5, (440, 45), (220, 90))"));
        Assert.Equal("falls", Direction(falling.Stretches!));
        Assert.Equal("low", Register(falling.Stretches!));
        Assert.Equal(135, Milliseconds(falling.Wav));

        var trill = Make(ParseAll("WaveTone.Notes(0.35, (1046.5, 45), (1318.5, 45), (1046.5, 45), (1318.5, 110))"));
        Assert.Equal("rises", Direction(trill.Stretches!));
        Assert.Equal("high", Register(trill.Stretches!));

        var joined = Make(ParseAll("WaveTone.Joined(WaveTone.Swoops(0.4, 300, 1000, 200, 1), WaveTone.Notes(0.3, (1000, 120)))"));
        Assert.Equal(["swoop", "note"], joined.Voices!);
        Assert.Equal("rises", Direction(joined.Stretches!));
        Assert.Equal("middle", Register(joined.Stretches!));
        Assert.Equal(320, Milliseconds(joined.Wav));

        var same = Make(ParseAll("WaveTone.Notes(0.35, (659.25, 70), (0, 40), (659.25, 110))"));
        Assert.Equal("level", Direction(same.Stretches!));
        Assert.Equal(220, Milliseconds(same.Wav));

        var buzz = Make(ParseAll("WaveTone.Flat(0.3, 150, 110, 6, buzzy: true)"));
        Assert.Equal(["buzz"], buzz.Voices!);
        Assert.Equal("none", Direction([]));
        Assert.Equal("none", Register([]));
    }

    /// <summary>Each sound of the file: its id, the shape the file gives it, and its samples as this test finds them, or null.</summary>
    private static List<(string Id, (string Voice, string Direction, int Ms, string Register) Shape, Made? Made)> SoundsWithTheirSamples()
    {
        var root = SourceTexts.RepositoryRoot();
        var sounds = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "Sounds.cs"));
        var windowSounds = File.ReadAllText(Path.Combine(root, "src", "AxKit.Core", "Audio", "WindowSounds.cs"));
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "docs", "axKit", "families.json")));
        var found = new List<(string, (string, string, int, string), Made?)>();
        foreach (var member in document.RootElement.GetProperty("sounds").EnumerateArray().SelectMany(family => family.GetProperty("members").EnumerateArray()))
        {
            var id = member.GetProperty("id").GetString()!;
            List<string> methods = member.TryGetProperty("methods", out var named) && named.GetArrayLength() > 0
                ? named.EnumerateArray().Select(method => method.GetString()!).ToList()
                : [id];
            Assert.True(member.TryGetProperty("shape", out var shape), $"The sound '{id}' has no \"shape\" in docs/axKit/families.json.");
            var written = (shape.GetProperty("voice").GetString()!, shape.GetProperty("direction").GetString()!, shape.GetProperty("ms").GetInt32(), shape.GetProperty("register").GetString()!);
            found.Add((id, written, SamplesOf(id, methods, sounds, windowSounds)));
        }

        return found;
    }

    /// <summary>
    /// The samples of the sound <paramref name="id"/>: the field its method plays in Sounds.cs, made again from its
    /// expression; a part of a window's opening from WindowSounds (read from its line where it is written with a maker);
    /// the chord of background work and the apps' figures from AxKit.Core, the longest figure for the apps'.
    /// </summary>
    private static Made? SamplesOf(string id, IReadOnlyList<string> methods, string sounds, string windowSounds)
    {
        foreach (var method in methods)
        {
            var played = Regex.Match(sounds, $"Play\\(\"{method}\", \\(\\) => \\w+\\.Play\\((\\w+),");
            if (played.Success)
            {
                var field = $"Sound {played.Groups[1].Value} = new(Own(";
                var at = sounds.IndexOf(field, StringComparison.Ordinal);
                Assert.True(at >= 0, $"Sounds.cs plays {played.Groups[1].Value} for {method} and has no field '{field}'.");

                // The first argument of Own, the file's name, has no comma of its own.
                at = sounds.IndexOf(',', at + field.Length) + 1;
                return Make(Parse(sounds, ref at));
            }
        }

        if (Enum.TryParse<EventSound>(id, out var part) && WindowSounds.AllParts.Contains(part))
        {
            var arm = $"EventSound.{id} => WaveTone.";
            var at = windowSounds.IndexOf(arm, StringComparison.Ordinal);
            if (at < 0)
            {
                return new Made(WindowSounds.Make(part), null, null);
            }

            at += arm.Length - "WaveTone.".Length;
            return Make(Parse(windowSounds, ref at));
        }

        return id switch
        {
            "BackgroundChord" => new Made(AmbientSounds.BackgroundChord(0, 1), null, null),
            "AppFigure" => new Made(WindowSounds.Figures.Select(figure => figure.Make()).MaxBy(wav => wav.Length)!, null, null),
            _ => null,
        };
    }

    /// <summary>The samples, stretches and voices of an expression of WaveTone's makers, each maker made again with the numbers written.</summary>
    private static Made Make(Piece piece)
    {
        Assert.True(piece.Kind == "call", $"A sound's expression is a call of a maker, not a {piece.Kind}.");
        var items = piece.Items;
        double N(int i) => items[i].Number;
        switch (piece.Name)
        {
            case "WaveTone.Notes":
            {
                var notes = items.Skip(1).Select(note => (note.Items[0].Number, (int)note.Items[1].Number)).ToArray();
                var stretches = notes.Where(note => note.Item1 > 0).Select(note => new Stretch(note.Item1, note.Item1, note.Item2)).ToList();
                return new Made(WaveTone.Notes(N(0), notes), stretches, ["note"]);
            }

            case "WaveTone.Swoops":
                return new Made(WaveTone.Swoops(N(0), N(1), N(2), (int)N(3), (int)N(4)), Enumerable.Repeat(new Stretch(N(1), N(2), N(3)), (int)N(4)).ToList(), ["swoop"]);
            case "WaveTone.Strikes":
            {
                var hertz = items.Skip(3).Select(item => item.Number).ToArray();
                return new Made(WaveTone.Strikes(N(0), (int)N(1), N(2), hertz), hertz.Select(pitch => new Stretch(pitch, pitch, N(1))).ToList(), ["strike"]);
            }

            case "WaveTone.Pop":
                return new Made(WaveTone.Pop(N(0), N(1), N(2), N(3), N(4)), [new Stretch(N(1), N(2), N(4) * 1000)], ["pop"]);
            case "WaveTone.Knock":
                return new Made(WaveTone.Knock(N(0), N(1), N(2), N(3), N(4), N(5), N(6), (int)N(7)), [new Stretch(N(1), N(2), N(7))], ["knock"]);
            case "WaveTone.Tick":
                return new Made(WaveTone.Tick(N(0), N(1), N(2), N(3), (int)N(4), N(5), N(6)), [new Stretch(N(1), N(2), N(3) * 1000)], ["tick"]);
            case "WaveTone.Flat":
            {
                var buzzy = items.Count > 4 && items[4].Name == "true";
                return new Made(WaveTone.Flat(N(0), N(1), (int)N(2), (int)N(3), buzzy), [new Stretch(N(1), N(1), N(2))], [buzzy ? "buzz" : "note"]);
            }

            case "WaveTone.Pings":
            {
                var pings = items.Skip(2).Select(ping => (ping.Items[0].Number, ping.Items[1].Number, ping.Items[2].Number, ping.Items[3].Number)).ToArray();
                var stretches = pings.OrderBy(ping => ping.Item1).Select(ping => new Stretch(ping.Item2, ping.Item2, ping.Item4 * 1000)).ToList();
                return new Made(WaveTone.Pings(N(0), N(1), pings), stretches, ["bell"]);
            }

            case "WaveTone.Joined":
            {
                var parts = items.Select(Make).ToList();
                var known = parts.All(made => made.Stretches is not null);
                return new Made(
                    WaveTone.Joined([.. parts.Select(made => made.Wav)]),
                    known ? parts.SelectMany(made => made.Stretches!).ToList() : null,
                    known ? parts.SelectMany(made => made.Voices!).ToList() : null);
            }

            default:
                Assert.True(items.Count == 0 && Whole.ContainsKey(piece.Name),
                    $"'{piece.Name}' is no maker this test knows: a WaveTone maker with its numbers, or a whole sound of AxKit.Core named in Whole.");
                return new Made(Whole[piece.Name](), null, null);
        }
    }

    /// <summary>From the first pitch to the last, as the file's soundDesign says: rises, falls, level within a hundredth, none without a pitch.</summary>
    private static string Direction(IReadOnlyList<Stretch> stretches)
    {
        if (stretches.Count == 0)
        {
            return "none";
        }

        var change = Math.Log(stretches[^1].To / stretches[0].From);
        return change > 0.01 ? "rises" : change < -0.01 ? "falls" : "level";
    }

    /// <summary>The main pitch, each stretch's middle pitch weighted by how long it sounds: low below 500 Hz, middle below 1000, high from 1000.</summary>
    private static string Register(IReadOnlyList<Stretch> stretches)
    {
        if (stretches.Count == 0)
        {
            return "none";
        }

        var main = Math.Exp(stretches.Sum(stretch => stretch.Weight * Math.Log(Math.Sqrt(stretch.From * stretch.To))) / stretches.Sum(stretch => stretch.Weight));
        return main < 500 ? "low" : main < 1000 ? "middle" : "high";
    }

    /// <summary>The length of the samples in whole milliseconds.</summary>
    private static int Milliseconds(byte[] wav) => (int)Math.Round((wav.Length - WaveTone.HeaderLength) / 2 * 1000.0 / WaveTone.SampleRate);

    /// <summary>A whole expression written as text.</summary>
    private static Piece ParseAll(string text)
    {
        var at = 0;
        return Parse(text, ref at);
    }

    /// <summary>One piece of the expression at <paramref name="at"/>, which is moved past it: a number, a tuple, a call, a word; a named argument is its value.</summary>
    private static Piece Parse(string text, ref int at)
    {
        SkipSpaces(text, ref at);
        if (text[at] == '(')
        {
            at++;
            return new Piece("tuple", string.Empty, 0, Items(text, ref at));
        }

        if (char.IsDigit(text[at]) || text[at] is '-' or '.')
        {
            var start = at;
            at++;
            while (at < text.Length && (char.IsDigit(text[at]) || text[at] == '.'))
            {
                at++;
            }

            return new Piece("number", string.Empty, double.Parse(text[start..at], CultureInfo.InvariantCulture), []);
        }

        var begin = at;
        while (at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] is '.' or '_'))
        {
            at++;
        }

        Assert.True(at > begin, $"Nothing this test reads at: {text[at..Math.Min(text.Length, at + 40)]}");
        var name = text[begin..at];
        SkipSpaces(text, ref at);
        if (at < text.Length && text[at] == ':')
        {
            at++;
            return Parse(text, ref at);
        }

        if (at < text.Length && text[at] == '(')
        {
            at++;
            return new Piece("call", name, 0, Items(text, ref at));
        }

        return new Piece("word", name, 0, []);
    }

    /// <summary>The items after an opening parenthesis, up to and past its closing one.</summary>
    private static List<Piece> Items(string text, ref int at)
    {
        var items = new List<Piece>();
        SkipSpaces(text, ref at);
        if (text[at] == ')')
        {
            at++;
            return items;
        }

        while (true)
        {
            items.Add(Parse(text, ref at));
            SkipSpaces(text, ref at);
            if (text[at] == ',')
            {
                at++;
                continue;
            }

            Assert.True(text[at] == ')', $"A list of items does not close where this test expects: {text[at..Math.Min(text.Length, at + 40)]}");
            at++;
            return items;
        }
    }

    private static void SkipSpaces(string text, ref int at)
    {
        while (at < text.Length && char.IsWhiteSpace(text[at]))
        {
            at++;
        }
    }
}

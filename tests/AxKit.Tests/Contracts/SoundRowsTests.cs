using System.Globalization;
using System.Text.RegularExpressions;
using AxKit.Core.Contracts;
using AxKit.TestShared;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The sounds of release 6: one row for each, none longer than its family may be, and none said to be chosen by the
/// maintainer's ear that was not. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class SoundRowsTests
{
    /// <summary>The names docs/axKit/pieces.md, "The sounds", has for the nine sounds of the pieces.</summary>
    private static readonly Dictionary<string, Sound> OnThePage = new(StringComparer.Ordinal)
    {
        ["Button"] = Sound.Button,
        ["List"] = Sound.List,
        ["List with settings"] = Sound.ListWithSettings,
        ["Read-only text"] = Sound.ReadOnlyText,
        ["Field of one line"] = Sound.OneLineField,
        ["Text of several lines"] = Sound.LongText,
        ["A dialog of information"] = Sound.Information,
        ["A question"] = Sound.Question,
        ["A form"] = Sound.Form,
    };

    /// <summary>The eight the maintainer chose by ear on 2027-01-02: the peak, then each note's pitch and milliseconds.</summary>
    private static readonly Dictionary<Sound, string> ChosenLast = new()
    {
        [Sound.Heading] = "0.45 392:30 783.99:55",
        [Sound.Edge] = "0.6 440:45 220:90",
        [Sound.Recall] = "0.45 880:35 659.25:50",
        [Sound.Notice] = "0.35 1046.5:45 1318.5:45 1046.5:45 1318.5:110",
        [Sound.Ready] = "0.35 1046.5:120",
        [Sound.Responding] = "0.35 523.25:45 659.25:45 783.99:110",
        [Sound.Done] = "0.35 783.99:45 659.25:45 523.25:110",
        [Sound.Alert] = "0.6 783.99:100 1046.5:100 1318.5:400",
    };

    [Fact]
    public void Every_sound_has_one_row_and_every_row_is_heard()
    {
        Assert.Equal(Enum.GetValues<Sound>().Distinct().Except([Sound.None, Sound.NotChosen]), SoundTable.Rows.Select(row => row.Id));
        Assert.Equal(Enum.GetValues<SoundFamily>(), SoundTable.Families.Select(row => row.Id));
        Assert.All(SoundTable.Rows, row => Assert.Contains(EventTable.Rows, raised => raised.Sound == row.Id));
        Assert.Empty(WithoutNumbers(SoundTable.Rows));
        Assert.NotEmpty(WithoutNumbers([SoundTable.Of(Sound.DoubleTick) with { Parts = [] }]));
    }

    [Fact]
    public void These_nine_are_confirmed_and_no_other()
    {
        Assert.Equal([.. ChosenLast.Keys.Append(Sound.DoubleTick).Order()], SoundTable.Rows.Where(row => row.Confirmed).Select(row => row.Id));
        Assert.DoesNotContain(SoundTable.Families, row => row.Confirmed);
        Assert.DoesNotContain(SoundTable.Chords, row => row.Confirmed);
        Assert.DoesNotContain(SoundTable.Voices, row => row.Confirmed);
    }

    [Fact]
    public void The_eight_chosen_last_have_the_figures_the_maintainer_heard()
    {
        Assert.All(ChosenLast, chosen =>
        {
            var row = SoundTable.Of(chosen.Key);
            Assert.Equal(chosen.Value, AsWritten(row));
            Assert.Equal((HowChosen.ByEar, new DateOnly(2027, 1, 2)), (row.Chosen, row.On));
        });
    }

    [Fact]
    public void Done_is_responding_reversed()
    {
        // D-865: the start of a reply goes up and its end goes down, the same figure. The lengths keep their places.
        var start = Assert.Single(SoundTable.Of(Sound.Responding).Parts).Numbers;
        var end = Assert.Single(SoundTable.Of(Sound.Done).Parts).Numbers;
        Assert.Equal(start[0], end[0]);
        Assert.Equal(start.Skip(1).Chunk(2).Select(note => note[0]).Reverse(), end.Skip(1).Chunk(2).Select(note => note[0]));
        Assert.Equal(start.Skip(1).Chunk(2).Select(note => note[1]), end.Skip(1).Chunk(2).Select(note => note[1]));
        Assert.Equal((Goes.Up, Goes.Down), (SoundTable.Of(Sound.Responding).Goes, SoundTable.Of(Sound.Done).Goes));
    }

    [Fact]
    public void The_sounds_of_the_pieces_are_the_pages_number_for_number()
    {
        var page = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs/axKit/pieces.md"));
        var rows = Regex.Matches(page, @"^\| ([^|]+) \| Notes ([0-9.: ]+) \|\r?$", RegexOptions.Multiline)
            .ToDictionary(row => row.Groups[1].Value, row => row.Groups[2].Value, StringComparer.Ordinal);
        Assert.Equal(OnThePage.Keys.Order(StringComparer.Ordinal), rows.Keys.Order(StringComparer.Ordinal));
        Assert.All(OnThePage, one => Assert.Equal(rows[one.Key], AsWritten(SoundTable.Of(one.Value))));
    }

    [Fact]
    public void The_double_tick_has_the_figures_the_maintainer_chose()
    {
        // By the maintainer's ear, 2026-12-30, from four.
        var row = SoundTable.Of(Sound.DoubleTick);
        double[] tick = [0.35, 2400, 1800, 0.012, 8, 300, 0.2];
        Assert.Equal([Maker.Tick, Maker.Notes, Maker.Tick], row.Parts.Select(part => part.Maker));
        Assert.Equal(tick, row.Parts[0].Numbers);
        Assert.Equal([0.3, 0, 60], row.Parts[1].Numbers);
        Assert.Equal(tick, row.Parts[2].Numbers);
        Assert.Equal(new DateOnly(2026, 12, 30), row.On);
        Assert.Equal(Sound.DoubleTick, EventTable.Of(EventId.ChangedOnDisk).Sound);
    }

    [Fact]
    public void No_sound_is_longer_than_its_family_may_be()
    {
        Assert.Empty(TooLong(SoundTable.Rows));
        var offer = SoundTable.Of(Sound.Offer);
        Assert.NotEmpty(TooLong([offer with { Parts = [.. offer.Parts, new(Maker.Silence, 1, [])] }]));

        var opening = SoundTable.Of(SoundFamily.WindowOpening).LongestMilliseconds;
        Assert.All(SoundTable.Voices, voice => Assert.True(voice.Parts.Sum(part => part.Milliseconds) <= opening, $"{voice.Type}"));
        Assert.Equal(Enum.GetValues<WindowType>().Except([WindowType.Form]), SoundTable.Voices.Select(voice => voice.Type).Order());
    }

    [Fact]
    public void The_lengths_are_those_of_the_sounds_that_were_heard()
    {
        // The lengths today's sounds have, worked out here from their numbers.
        Assert.Equal(320, SoundTable.Of(Sound.Charged).Milliseconds);
        Assert.Equal(180, SoundTable.Of(Sound.ChargedClose).Milliseconds);
        Assert.Equal(230, SoundTable.Of(Sound.Success).Milliseconds);
        Assert.Equal(290, SoundTable.Of(Sound.Question).Milliseconds);
        Assert.Equal(600, SoundTable.Of(Sound.Alert).Milliseconds);
        Assert.Equal(14000, SoundTable.Of(Sound.Music).Milliseconds);
    }

    [Fact]
    public void What_the_ear_never_chose_says_so()
    {
        Assert.Equal([Sound.Click], SoundTable.Rows.Where(row => row.Chosen == HowChosen.LikedAsItWas).Select(row => row.Id));
        Assert.Empty(Undated(SoundTable.Rows));
        Assert.NotEmpty(Undated([SoundTable.Of(Sound.Edge) with { On = null }]));
    }

    [Fact]
    public void The_pages_have_a_line_for_every_row()
    {
        Assert.Equal(SoundTable.Rows.Count + 2, Lines(SoundTable.Page()));
        Assert.Equal(SoundTable.Families.Count + 2, Lines(SoundTable.FamiliesPage()));
    }

    private static List<Sound> WithoutNumbers(IEnumerable<SoundRow> rows) => [.. rows.Where(row => row.Parts.Count == 0).Select(row => row.Id)];

    private static List<Sound> TooLong(IEnumerable<SoundRow> rows) =>
        [.. rows.Where(row => row.Milliseconds > SoundTable.Of(row.Family).LongestMilliseconds).Select(row => row.Id)];

    /// <summary>A choice has its day, and a sound nobody chose has none.</summary>
    private static List<Sound> Undated(IEnumerable<SoundRow> rows) =>
        [.. rows.Where(row => row.Chosen is HowChosen.ByEar or HowChosen.ToADescription != row.On is not null).Select(row => row.Id)];

    /// <summary>A sound of notes as the page writes it; any other kind of part is written as what it is not.</summary>
    private static string AsWritten(SoundRow row)
    {
        var part = Assert.Single(row.Parts);
        Assert.Equal(Maker.Notes, part.Maker);
        static string Text(double number) => number.ToString(CultureInfo.InvariantCulture);
        return string.Join(' ', part.Numbers.Skip(1).Chunk(2).Select(note => $"{Text(note[0])}:{Text(note[1])}").Prepend(Text(part.Numbers[0])));
    }

    private static int Lines(string page) => page.Split('\n').Count(line => line.StartsWith("| ", StringComparison.Ordinal));
}

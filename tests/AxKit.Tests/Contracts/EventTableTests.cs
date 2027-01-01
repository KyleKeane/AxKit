using AxKit.Core.Contracts;

namespace AxKit.Tests;

/// <summary>
/// The table of events of release 6 (<see cref="EventTable"/>) against what the maintainer approved on 2026-12-31: its
/// 56 kinds, that what comes by itself never moves the user, and that a sound has one meaning but where the approved
/// table gives it more. Each rule is seen to fail on a planted row.
/// </summary>
[Trait("Holds", "events")]
public sealed class EventTableTests
{
    /// <summary>The ids of the approved table, in its order.</summary>
    private const string Approved =
        "typed landed landed-on-heading landed-on-favorite landed-on-selected taken edge no-command refused said "
        + "favorite-added favorite-removed row-selected row-deselected done succeeded sent answer-charged charge-lost "
        + "charged-answer-sent recalled form-entered list-entered list-with-settings-entered field-entered "
        + "long-text-entered text-entered button-entered information-opened question-opened busy failed cancelled "
        + "line tool-call reply-spoken reply-while-typing changed-on-disk handed-over ready responding working turn-done "
        + "program-ended program-asks question-closed ai-asks-to-run notice-by-itself called-from-behind "
        + "background-started background-running background-finished ai-ran locked-itself upkeep window-opened";

    /// <summary>The sounds the approved table gives to more than one kind, with those kinds.</summary>
    private static readonly Dictionary<Sound, EventId[]> Shared = new()
    {
        [Sound.Edge] = [EventId.Edge, EventId.Refused],
        [Sound.Notice] = [EventId.Failed, EventId.ProgramAsks, EventId.NoticeByItself, EventId.AiRan],
    };

    private static List<string> Problems(IReadOnlyList<EventRow> rows)
    {
        var problems = new List<string>();
        if (!rows.Select(row => row.Id).SequenceEqual(Enum.GetValues<EventId>()))
        {
            problems.Add("the rows are not every kind once, in the order of EventId");
        }

        foreach (var row in rows)
        {
            if (row.ByItself && row.Moves)
            {
                problems.Add($"{row.Id} comes by itself and moves the user");
            }

            if (row.Moves != IsAMove(row.Id))
            {
                problems.Add($"{row.Id} is named as a move of the user's place and its row is not, or the other way round");
            }

            if (row.Queue is InQueue.Waits && !row.ByItself)
            {
                problems.Add($"{row.Id} waits in the queue and does not come by itself");
            }
        }

        foreach (var sound in rows.Where(row => row.Sound is not (Sound.None or Sound.NotChosen)).GroupBy(row => row.Sound))
        {
            var kinds = sound.Select(row => row.Id).ToArray();
            if (kinds.Length > 1 && !(Shared.TryGetValue(sound.Key, out var allowed) && kinds.SequenceEqual(allowed)))
            {
                problems.Add($"the sound {sound.Key} stands for {string.Join(", ", kinds)}");
            }
        }

        return problems;
    }

    /// <summary>Whether a kind's name says that the focus, the row or the caret got somewhere, or that something opened under the user.</summary>
    private static bool IsAMove(EventId id)
    {
        var name = id.ToString();
        return id is EventId.Taken || name.StartsWith("Landed", StringComparison.Ordinal)
            || name.EndsWith("Entered", StringComparison.Ordinal) || name.EndsWith("Opened", StringComparison.Ordinal);
    }

    /// <summary>The table with one row changed.</summary>
    private static List<EventRow> Planted(EventId id, Func<EventRow, EventRow> change) =>
        [.. EventTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    [Fact]
    public void The_kinds_are_the_56_approved_ones_and_no_other()
    {
        var approved = Approved.Split(' ').Select(id => id.Replace("-", "", StringComparison.Ordinal)).ToList();
        Assert.Equal(56, approved.Count);
        Assert.Equal(approved, EventTable.Rows.Select(row => row.Id.ToString().ToLowerInvariant()));
    }

    [Fact]
    public void Every_row_holds_the_rules_of_the_table()
    {
        Assert.Empty(Problems(EventTable.Rows));
        Assert.All(Enum.GetValues<EventId>(), id => Assert.Equal(id, EventTable.Of(id).Id));
    }

    [Fact]
    public void A_planted_row_breaks_each_rule()
    {
        Assert.Contains("the rows are not every kind once, in the order of EventId", Problems([.. EventTable.Rows, EventTable.Of(EventId.Edge)]));
        Assert.Contains("the rows are not every kind once, in the order of EventId", Problems([.. EventTable.Rows.Skip(1)]));
        Assert.Contains("ListEntered comes by itself and moves the user", Problems(Planted(EventId.ListEntered, row => row with { ByItself = true })));
        Assert.Contains("NoticeByItself comes by itself and moves the user", Problems(Planted(EventId.NoticeByItself, row => row with { Moves = true })));
        Assert.NotEmpty(Problems(Planted(EventId.ButtonEntered, row => row with { Moves = false })));
        Assert.NotEmpty(Problems(Planted(EventId.ProgramAsks, row => row with { ByItself = false })));
        Assert.Contains("the sound Heading stands for LandedOnHeading, Busy", Problems(Planted(EventId.Busy, row => row with { Sound = Sound.Heading })));
        Assert.NotEmpty(Problems(Planted(EventId.Busy, row => row with { Sound = Sound.Edge })));
    }

    [Fact]
    public void One_kind_alone_waits_for_its_sound_and_every_sound_is_used()
    {
        Assert.Equal([EventId.AnswerCharged], EventTable.Rows.Where(row => row.Sound == Sound.NotChosen).Select(row => row.Id));
        Assert.Empty(Enum.GetValues<Sound>().Except(EventTable.Rows.Select(row => row.Sound)));
    }

    [Fact]
    public void A_program_hears_nothing_of_a_protected_app()
    {
        Assert.All(Enum.GetValues<EventId>(), id => Assert.Equal(ProgramHears.Nothing, EventTable.HeardByProgram(id, protectedApp: true)));
        Assert.Equal(
            [EventId.Typed, EventId.LockedItself, EventId.Upkeep],
            Enum.GetValues<EventId>().Where(id => EventTable.HeardByProgram(id, protectedApp: false) == ProgramHears.Nothing));
    }
}

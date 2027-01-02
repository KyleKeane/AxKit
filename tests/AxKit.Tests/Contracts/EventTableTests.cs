using AxKit.Core.Contracts;

namespace AxKit.Tests;

/// <summary>
/// The table of events of release 6 (<see cref="EventTable"/>) against what the maintainer approved on 2026-12-31: its
/// 56 kinds, with the five that were decided beside it; that what comes by itself never moves
/// the user, and that a sound has one meaning but where the approved table gives it more. Each rule is seen to fail on a planted row.
/// </summary>
[Trait("Holds", "events")]
public sealed class EventTableTests
{
    /// <summary>The ids of the approved table, in its order.</summary>
    private const string Approved =
        "typed landed landed-on-heading landed-on-bookmark landed-on-selected taken edge no-command refused said "
        + "bookmark-added bookmark-removed row-selected row-deselected done succeeded sent answer-charged charge-lost "
        + "charged-answer-sent charged-leave question-left recalled form-entered list-entered list-with-settings-entered field-entered "
        + "long-text-entered text-entered button-entered information-opened question-opened busy failed cancelled "
        + "line tool-call reply-spoken reply-while-typing changed-on-disk handed-over ready responding working turn-done "
        + "run-started run-step run-ended program-ended program-asks question-closed ai-asks-to-run notice-by-itself called-from-behind "
        + "background-started background-running background-finished ai-ran locked-itself upkeep window-opened";

    /// <summary>The sounds the approved table gives to more than one kind, with those kinds.</summary>
    private static readonly Dictionary<Sound, EventId[]> Shared = new()
    {
        [Sound.Edge] = [EventId.Edge, EventId.Refused],
        [Sound.ChargedClose] = [EventId.ChargedLeave, EventId.QuestionLeft],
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

            if (row.EndsWith is not null && row.List == InList.No)
            {
                problems.Add($"{row.Id} waits for the user and is not in the list of notifications");
            }

            if (row.List != InList.No && (!row.ByItself || row.Spoken is Spoken.No))
            {
                problems.Add($"{row.Id} is in the list of notifications and never comes by itself, or has no words");
            }

            if (row.List != InList.No && (row.List == InList.KeptIfItArrived) != (row.Group == EventGroup.OwnCommand))
            {
                problems.Add($"{row.Id} is in the list as the answer to the user's own key, or only sometimes though it always arrives");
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
    public void The_kinds_are_the_approved_ones_with_the_five_decided_or_read_since_and_no_other()
    {
        var approved = Approved.Split(' ').Select(id => id.Replace("-", "", StringComparison.Ordinal)).ToList();
        Assert.Equal(61, approved.Count);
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
        Assert.Contains("ProgramAsks waits for the user and is not in the list of notifications", Problems(Planted(EventId.ProgramAsks, row => row with { List = InList.No })));
        Assert.NotEmpty(Problems(Planted(EventId.Cancelled, row => row with { List = InList.KeptIfItArrived })));
        Assert.NotEmpty(Problems(Planted(EventId.Line, row => row with { List = InList.Kept })));
        Assert.NotEmpty(Problems(Planted(EventId.Done, row => row with { List = InList.Kept })));
    }

    /// <summary>The choice of the kinds is the assistant's (2027-01-01); a kind joins or leaves the list here alone.</summary>
    [Fact]
    public void The_list_of_notifications_keeps_these_kinds()
    {
        Assert.Equal(
            [
                EventId.Done, EventId.Failed, EventId.ChangedOnDisk, EventId.HandedOver, EventId.ProgramEnded, EventId.ProgramAsks, EventId.AiAsksToRun,
                EventId.NoticeByItself, EventId.AiRan, EventId.LockedItself,
            ],
            EventTable.Rows.Where(row => row.List != InList.No).Select(row => row.Id));
    }

    [Fact]
    public void What_waits_for_the_user_ends_with_the_key_that_opens_it()
    {
        static IEnumerable<EventId> Ending(IEnumerable<EventRow> rows) => rows.Where(row => row.EndsWith == KeyId.GoWaiting).Select(row => row.Id);

        Assert.Equal([EventId.Failed, EventId.ProgramAsks, EventId.AiAsksToRun, EventId.NoticeByItself], Ending(EventTable.Rows));
        Assert.All(EventTable.Rows, row => Assert.True(row.EndsWith is null or KeyId.GoWaiting));

        Assert.DoesNotContain(EventId.ProgramAsks, Ending(Planted(EventId.ProgramAsks, row => row with { Queue = InQueue.No })));
        Assert.Contains(EventId.AiRan, Ending(Planted(EventId.AiRan, row => row with { Queue = InQueue.Waits })));

        // The question the user's own key opened does not tell them the key.
        Assert.Null(EventTable.Of(EventId.QuestionOpened).EndsWith);
    }

    /// <summary>The maintainer, 2027-01-01: a hidden window is silent, and axInbox tells of its questions, its failures and that it is done.</summary>
    [Fact]
    public void Of_a_hidden_window_axInbox_tells_these_kinds_and_no_other()
    {
        var told = EventTable.Rows.Where(row => EventTable.PassedOnWhenHidden(row.Id)).ToList();
        Assert.Equal([EventId.Done, EventId.Failed, EventId.TurnDone, EventId.RunEnded, EventId.ProgramAsks, EventId.AiAsksToRun], told.Select(row => row.Id));

        // The end of a run is the assistant's, and the page says so.
        Assert.Contains("yes (the assistant's)", EventTable.Page().Split('\n').Single(line => line.StartsWith("| run ended |", StringComparison.OrdinalIgnoreCase)), StringComparison.Ordinal);

        // Each may come with no key of the user's: nobody presses one in a hidden window.
        Assert.All(told, row => Assert.True(row.ByItself));
    }

    /// <summary>The maintainer, 2027-01-01: of a window behind another every question and every message has its sound, every time; nothing in the row of a kind says otherwise.</summary>
    [Fact]
    public void Every_question_and_every_message_of_a_window_behind_has_its_sound()
    {
        Assert.Empty(Silent(EventTable.Rows));
        Assert.Equal([EventId.AiRan], Silent(Planted(EventId.AiRan, row => row with { Sound = Sound.None })));
        Assert.DoesNotContain("once", EventTable.Page(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>What asks the user, and what a program did, with no sound or with one that a setting turns off.</summary>
    private static List<EventId> Silent(IEnumerable<EventRow> rows) =>
        [.. rows.Where(row => row.ByItself && (row.Queue is InQueue.Waits or InQueue.WaitsIfItArrived || row.Id == EventId.AiRan)
            && (row.Sound == Sound.None || row.SilencedBy is not null)).Select(row => row.Id)];

    /// <summary>A setting is named where there is a sound to turn off, and it is one the user turns off.</summary>
    [Fact]
    public void A_setting_turns_off_only_a_sound_there_is()
    {
        Assert.Equal([EventId.NoticeByItself], Silent(Planted(EventId.NoticeByItself, row => row with { SilencedBy = SettingId.Chimes })));
        Assert.Empty(WronglySilenced(EventTable.Rows));
        Assert.Equal([EventId.Busy], WronglySilenced(Planted(EventId.Busy, row => row with { SilencedBy = SettingId.Chimes })));
        Assert.Equal([EventId.Ready], WronglySilenced(Planted(EventId.Ready, row => row with { SilencedBy = SettingId.StatusWords })));

        static List<EventId> WronglySilenced(IEnumerable<EventRow> rows) =>
            [.. rows.Where(row => row.SilencedBy is { } setting && (row.Sound == Sound.None || !(SettingTable.Of(setting).Kind == ValueKind.YesNo || setting == SettingId.WorkflowStepSays))).Select(row => row.Id)];
    }

    /// <summary>What the user's own key brings cuts off what is being said, and what may come by itself never does; not proven on the bench yet.</summary>
    [Fact]
    public void What_comes_by_itself_never_cuts_off_what_is_being_said()
    {
        Assert.Equal(Speech.CutsOff, EventTable.Of(EventId.BookmarkAdded).Speech);
        Assert.Equal(Speech.Waits, EventTable.Of(EventId.ProgramAsks).Speech);
        Assert.Equal(Speech.NoWords, EventTable.Of(EventId.ListEntered).Speech);
        Assert.Equal(Speech.Waits, (EventTable.Of(EventId.BookmarkAdded) with { ByItself = true }).Speech);
    }

    /// <summary>The maintainer, 2027-01-01: an unchecked box is a refusal and sounds as one; the trill, which a program's question once had, is no sound of these.</summary>
    [Fact]
    public void A_refusal_has_the_refused_sound_and_not_that_of_a_question()
    {
        Assert.Equal(EventId.Refused, PieceWords.Of(PieceWordId.DialogBoxNotChecked).SaidWith);
        Assert.Equal(EventId.Refused, PieceWords.Of(PieceWordId.DialogMissing).SaidWith);
        Assert.All(PieceWords.Rows.Where(row => row.SaidWith is not null), row => Assert.Equal(EventId.Refused, row.SaidWith));
        Assert.Equal(Sound.Edge, EventTable.Of(EventId.Refused).Sound);
        Assert.DoesNotContain(EventTable.Of(EventId.Refused).Sound, EventTable.Rows.Where(row => row.Group == EventGroup.Asks).Select(row => row.Sound));
    }

    [Fact]
    public void The_list_of_a_protected_app_never_has_the_words_that_were_announced()
    {
        Assert.All(EventTable.Rows, row =>
        {
            Assert.Equal(row.List == InList.No ? ListedAs.Nothing : ListedAs.FixedWords, EventTable.InListOf(row.Id, protectedOrUnlocked: true));
            Assert.Equal(
                row.List == InList.No ? ListedAs.Nothing : row.Id == EventId.LockedItself ? ListedAs.FixedWords : ListedAs.ItsWords,
                EventTable.InListOf(row.Id, protectedOrUnlocked: false));
        });
    }

    /// <summary>What arrives while something is unlocked is kept without its words, so that the lock after it cannot bring them back.</summary>
    [Fact]
    public void The_words_of_a_notification_are_settled_as_it_arrives_and_stay_so_after_the_lock()
    {
        const string announced = "The entry of the bank is changed";
        Assert.All(EventTable.Rows.Where(row => row.List != InList.No), row =>
        {
            var kept = EventTable.Listed(row.Id, protectedOrUnlocked: true, announced)!;
            Assert.Equal(ListedAs.FixedWords, kept.Shows);
            Assert.Null(kept.Announced);
        });

        // One before the lock and one after it: the first stays as it came, the second has its words.
        List<ListedRow> list = [EventTable.Listed(EventId.Failed, protectedOrUnlocked: true, announced)!];
        list.Add(EventTable.Listed(EventId.Failed, protectedOrUnlocked: false, announced)!);
        Assert.Equal([(ListedAs.FixedWords, null), (ListedAs.ItsWords, announced)], list.Select(row => (row.Shows, row.Announced)));
        Assert.All(typeof(ListedRow).GetProperties(), property => Assert.False(property.CanWrite));

        // The lock itself comes as nothing is unlocked any more.
        Assert.Null(EventTable.Listed(EventId.LockedItself, protectedOrUnlocked: false, announced)!.Announced);
        Assert.Null(EventTable.Listed(EventId.Line, protectedOrUnlocked: false, announced));
    }

    [Fact]
    public void Only_the_kinds_of_a_run_wait_for_their_sound_and_every_sound_is_used()
    {
        EventId[] run = [EventId.RunStarted, EventId.RunStep, EventId.RunEnded];
        Assert.Equal(run, NotChosen(EventTable.Rows));
        Assert.Equal([EventId.Busy, .. run], NotChosen(Planted(EventId.Busy, row => row with { Sound = Sound.NotChosen })));
        Assert.Empty(Enum.GetValues<Sound>().Except(EventTable.Rows.Select(row => row.Sound)));
    }

    /// <summary>The maintainer, 2026-12-24 and 2027-01-01: one Escape leaves any question, with a kind of its own, and nothing is answered.</summary>
    [Fact]
    public void Leaving_a_question_answers_nothing_and_is_heard()
    {
        var left = EventTable.Of(EventId.QuestionLeft);
        Assert.Equal((Sound.ChargedClose, InQueue.No, false), (left.Sound, left.Queue, left.ByItself));
    }

    /// <summary>The maintainer's ear, 2026-12-20 and 2026-12-24: each step of a charge has a sound of its own, and is a step of answering one that waits.</summary>
    [Fact]
    public void Each_step_of_a_charge_has_its_own_sound()
    {
        (EventId Id, Sound Sound)[] chosen =
        [
            (EventId.AnswerCharged, Sound.Charged), (EventId.ChargeLost, Sound.ChargeLost),
            (EventId.ChargedAnswerSent, Sound.ChargedSent), (EventId.ChargedLeave, Sound.ChargedClose),
        ];
        Assert.Equal(chosen, EventTable.Rows.Where(row => row.Queue == InQueue.AnswersOne).Select(row => (row.Id, row.Sound)));
    }

    private static List<EventId> NotChosen(IEnumerable<EventRow> rows) =>
        [.. rows.Where(row => row.Sound == Sound.NotChosen).Select(row => row.Id)];

    [Fact]
    public void A_program_hears_nothing_of_a_protected_app()
    {
        Assert.All(Enum.GetValues<EventId>(), id => Assert.Equal(ProgramHears.Nothing, EventTable.HeardByProgram(id, protectedApp: true)));
        Assert.Equal(
            [EventId.Typed, EventId.LockedItself, EventId.Upkeep],
            Enum.GetValues<EventId>().Where(id => EventTable.HeardByProgram(id, protectedApp: false) == ProgramHears.Nothing));
    }
}

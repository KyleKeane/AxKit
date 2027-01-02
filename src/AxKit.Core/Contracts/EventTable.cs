namespace AxKit.Core.Contracts;

/// <summary>
/// The table of events of release 6, approved whole by the maintainer on 2026-12-31: a bookmarked row keeps its bell,
/// the low buzz became the edge sound, and a program's question has one sound, the trill. One row came after it, the
/// leaving of a grave alert. A row changes only at the maintainer's yes.
/// </summary>
public static class EventTable
{
    /// <summary>Every kind once, in the order of <see cref="EventId"/>.</summary>
    public static IReadOnlyList<EventRow> Rows { get; } =
    [
        new(EventId.Typed, EventGroup.OwnCommand, Sound.None, Spoken.No, InQueue.No, ProgramHears.Nothing),
        new(EventId.Landed, EventGroup.OwnCommand, Sound.None, Spoken.ByEither, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.LandedOnHeading, EventGroup.OwnCommand, Sound.Heading, Spoken.ByEither, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.LandedOnBookmark, EventGroup.OwnCommand, Sound.Bookmark, Spoken.ByEither, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.LandedOnSelected, EventGroup.OwnCommand, Sound.OnSelected, Spoken.ByEither, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.Taken, EventGroup.OwnCommand, Sound.NavKey, Spoken.ByEither, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.Edge, EventGroup.OwnCommand, Sound.Edge, Spoken.WhereNeeded, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.NoCommand, EventGroup.OwnCommand, Sound.Unassigned, Spoken.No, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.Refused, EventGroup.OwnCommand, Sound.Edge, Spoken.BySetting, InQueue.No, ProgramHears.WhatRulesName),
        // It took in a turn the program began by itself and what a window tells at its start, so it may come by itself.
        new(EventId.Said, EventGroup.OwnCommand, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.BookmarkAdded, EventGroup.OwnCommand, Sound.BookmarkAdded, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.BookmarkRemoved, EventGroup.OwnCommand, Sound.BookmarkRemoved, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.RowSelected, EventGroup.OwnCommand, Sound.Selected, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.RowDeselected, EventGroup.OwnCommand, Sound.Deselected, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName),
        // It took in work of axKit's own that ends some time after the key.
        new(EventId.Done, EventGroup.OwnCommand, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.KindAloneIfPrivate, ByItself: true, List: InList.KeptIfItArrived),
        new(EventId.Succeeded, EventGroup.OwnCommand, Sound.Success, Spoken.No, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.Sent, EventGroup.OwnCommand, Sound.Sent, Spoken.BySetting, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.AnswerCharged, EventGroup.OwnCommand, Sound.Charged, Spoken.Yes, InQueue.AnswersOne, ProgramHears.KindAlone),
        new(EventId.ChargeLost, EventGroup.OwnCommand, Sound.ChargeLost, Spoken.No, InQueue.AnswersOne, ProgramHears.WhatRulesName),
        new(EventId.ChargedAnswerSent, EventGroup.OwnCommand, Sound.ChargedSent, Spoken.Yes, InQueue.AnswersOne, ProgramHears.WhatRulesName),
        new(EventId.ChargedLeave, EventGroup.OwnCommand, Sound.ChargedClose, Spoken.Yes, InQueue.AnswersOne, ProgramHears.WhatRulesName),
        new(EventId.Recalled, EventGroup.OwnCommand, Sound.Recall, Spoken.Yes, InQueue.No, ProgramHears.KindAlone),
        new(EventId.FormEntered, EventGroup.OwnCommand, Sound.Form, Spoken.ByEither, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.ListEntered, EventGroup.OwnCommand, Sound.List, Spoken.ByScreenReader, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.ListWithSettingsEntered, EventGroup.OwnCommand, Sound.ListWithSettings, Spoken.ByScreenReader, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.FieldEntered, EventGroup.OwnCommand, Sound.OneLineField, Spoken.ByScreenReader, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.LongTextEntered, EventGroup.OwnCommand, Sound.LongText, Spoken.ByScreenReader, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.TextEntered, EventGroup.OwnCommand, Sound.ReadOnlyText, Spoken.ByScreenReader, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.ButtonEntered, EventGroup.OwnCommand, Sound.Button, Spoken.ByScreenReader, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        new(EventId.InformationOpened, EventGroup.OwnCommand, Sound.Information, Spoken.ByEither, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
        // What waits is the question; it opens, and the user is moved, only by their own key.
        new(EventId.QuestionOpened, EventGroup.OwnCommand, Sound.Question, Spoken.ByEither, InQueue.WaitsIfItArrived, ProgramHears.KindAloneIfPrivate, Moves: true),
        new(EventId.Busy, EventGroup.OwnCommand, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName),
        new(EventId.Failed, EventGroup.OwnCommand, Sound.Notice, Spoken.Yes, InQueue.WaitsIfItArrived, ProgramHears.WhatRulesName, ByItself: true, List: InList.KeptIfItArrived),
        new(EventId.Cancelled, EventGroup.OwnCommand, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName),

        new(EventId.Line, EventGroup.Arrived, Sound.Click, Spoken.No, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.ToolCall, EventGroup.Arrived, Sound.Tool, Spoken.BySetting, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.ReplySpoken, EventGroup.Arrived, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesNameMarked, ByItself: true),
        new(EventId.ReplyWhileTyping, EventGroup.Arrived, Sound.ReplyBells, Spoken.No, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        // SettingId.ReadTellChanges turns off its words and its sound.
        new(EventId.ChangedOnDisk, EventGroup.Arrived, Sound.DoubleTick, Spoken.BySetting, InQueue.No, ProgramHears.WhatRulesName, ByItself: true, List: InList.Kept),
        new(EventId.HandedOver, EventGroup.Arrived, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName, ByItself: true, List: InList.Kept),
        new(EventId.Ready, EventGroup.Arrived, Sound.Ready, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.Responding, EventGroup.Arrived, Sound.Responding, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.Working, EventGroup.Arrived, Sound.Music, Spoken.No, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.TurnDone, EventGroup.Arrived, Sound.Done, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.ProgramEnded, EventGroup.Arrived, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName, ByItself: true, List: InList.Kept),

        new(EventId.ProgramAsks, EventGroup.Asks, Sound.Notice, Spoken.Yes, InQueue.Waits, ProgramHears.KindAloneIfPrivate, ByItself: true, List: InList.Kept),
        new(EventId.QuestionClosed, EventGroup.Asks, Sound.None, Spoken.WhereNeeded, InQueue.TakesOneOut, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.AiAsksToRun, EventGroup.Asks, Sound.Offer, Spoken.Yes, InQueue.Waits, ProgramHears.WhatRulesNameMarked, ByItself: true, List: InList.Kept),
        new(EventId.NoticeByItself, EventGroup.Asks, Sound.Notice, Spoken.Yes, InQueue.Waits, ProgramHears.WhatRulesName, ByItself: true, List: InList.Kept),
        // The words heard are those of the event behind it, which is raised as its own kind.
        new(EventId.CalledFromBehind, EventGroup.Asks, Sound.Alert, Spoken.No, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),

        new(EventId.BackgroundStarted, EventGroup.BehindAndWindow, Sound.BackgroundStart, Spoken.BySetting, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.BackgroundRunning, EventGroup.BehindAndWindow, Sound.BackgroundChord, Spoken.No, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        new(EventId.BackgroundFinished, EventGroup.BehindAndWindow, Sound.BackgroundFinish, Spoken.BySetting, InQueue.No, ProgramHears.WhatRulesName, ByItself: true),
        // The sound plays only while the window is behind, and then at every one (the maintainer, 2027-01-01).
        new(EventId.AiRan, EventGroup.BehindAndWindow, Sound.Notice, Spoken.Yes, InQueue.No, ProgramHears.WhatRulesName, ByItself: true, List: InList.Kept),
        new(EventId.LockedItself, EventGroup.BehindAndWindow, Sound.None, Spoken.Yes, InQueue.No, ProgramHears.Nothing, ByItself: true, List: InList.KeptInFixedWords),
        new(EventId.Upkeep, EventGroup.BehindAndWindow, Sound.None, Spoken.No, InQueue.No, ProgramHears.Nothing, ByItself: true),
        new(EventId.WindowOpened, EventGroup.BehindAndWindow, Sound.WindowMarkAndFigure, Spoken.ByScreenReader, InQueue.No, ProgramHears.WhatRulesName, Moves: true),
    ];

    /// <summary>The row of a kind.</summary>
    public static EventRow Of(EventId id) => Rows[(int)id];

    /// <summary>The most a program may hear of a kind raised in an app: of a protected app nothing at all, not even that it happened.</summary>
    public static ProgramHears HeardByProgram(EventId id, bool protectedApp) =>
        protectedApp ? ProgramHears.Nothing : Of(id).Program;

    /// <summary>
    /// What the list of notifications has of a kind that arrives now. In a protected app, and in a window in which
    /// something encrypted is unlocked, it never has the words that were announced, since they can name an item.
    /// </summary>
    public static ListedAs InListOf(EventId id, bool protectedOrUnlocked) => Of(id).List switch
    {
        InList.No => ListedAs.Nothing,
        InList.KeptInFixedWords => ListedAs.FixedWords,
        _ => protectedOrUnlocked ? ListedAs.FixedWords : ListedAs.ItsWords,
    };

    /// <summary>
    /// Whether axInbox passes a kind on for a hidden window, which makes no sound and says nothing itself: its questions,
    /// its failures and that its work is done (the maintainer, 2027-01-01). Of every other kind nothing is heard. The line
    /// is <see cref="PieceWordId.QueueArrivedHidden"/>.
    /// </summary>
    public static bool PassedOnWhenHidden(EventId id) =>
        id is EventId.ProgramAsks or EventId.AiAsksToRun or EventId.Failed or EventId.Done or EventId.TurnDone;

    /// <summary>The row of a notification, made once, as it arrives; null where its kind has none.</summary>
    public static ListedRow? Listed(EventId id, bool protectedOrUnlocked, string announced)
    {
        var shows = InListOf(id, protectedOrUnlocked);
        return shows == ListedAs.Nothing ? null : new ListedRow(id, shows, announced);
    }

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The events of release 6",
        ["Event", "Group", "Sound", "Spoken", "In the queue", "A program hears", "Moves the user", "May come by itself", "In the list of notifications", "Ends with, as it waits", "Passed on by axInbox for a hidden window"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            TablePage.Words(row.Group),
            TablePage.Words(row.Sound),
            TablePage.Words(row.Spoken),
            TablePage.Words(row.Queue),
            TablePage.Words(row.Program),
            row.Moves ? "yes" : "no",
            row.ByItself ? "yes" : "no",
            TablePage.Words(row.List),
            row.EndsWith is { } key ? KeyTable.Of(key).Chords[0].Words : "-",
            PassedOnWhenHidden(row.Id) ? "yes" : "no",
        ]));
}

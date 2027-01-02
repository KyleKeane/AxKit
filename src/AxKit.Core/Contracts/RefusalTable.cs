namespace AxKit.Core.Contracts;

/// <summary>Why a program's request did not run: one closed list. A request that the user is asked about is no refusal.</summary>
public enum Refusal
{
    /// <summary>Ask is off in the window, or the window is in use, with an encrypted database unlocked in it: the same answer, so that the two are not told apart.</summary>
    Off,

    /// <summary>A protected app, at its pipe: the same silence in every state.</summary>
    ProtectedApp,

    /// <summary>Only the user may do this, and nothing can allow it.</summary>
    UsersHandsAlone,

    /// <summary>The asker's own entry is closed: an AI's, a utility's, a workflow's that is not offered.</summary>
    AskerClosed,

    /// <summary>The user answered no.</summary>
    Denied,

    /// <summary>The user answered no within the last minute.</summary>
    DeniedLately,

    /// <summary>The user answered no for this session (<see cref="RequestAnswer.DenyForTheSession"/>).</summary>
    DeniedForTheSession,

    /// <summary>The switch for AI is off and the asker is an AI.</summary>
    AiOff,

    /// <summary>The switch for the network is off and the act needs it.</summary>
    NetworkOff,

    /// <summary>The connection is shut in axNetwork.</summary>
    ConnectionShut,

    /// <summary>It would write under the user's unsaved change.</summary>
    HeldByEdit,

    /// <summary>The window is in front and the user pressed a key or moved the mouse in the last three seconds.</summary>
    UserBusy,

    /// <summary>A question, a form or a dialog of Windows is open in the window.</summary>
    QuestionOpen,

    /// <summary>As many requests as may wait in this window wait already (<see cref="AlertTable.MostWaiting"/>).</summary>
    Full,

    /// <summary>No such command, or a key that does nothing there.</summary>
    Unknown,

    /// <summary>The command is there and cannot be used now.</summary>
    Unavailable,

    /// <summary>While it waited the user ended every permission of a session, or the session locked, slept or ended.</summary>
    Ended,

    /// <summary>A seat, not built in release 6: a secure request, which waits for the user.</summary>
    SecureRequest,
}

/// <summary>Whether the request is over.</summary>
public enum Outcome
{
    Ends,
    Waits,
}

/// <summary>What the user hears of a refusal. The sentences are rows of the tables of words.</summary>
public enum UserHears
{
    Nothing,

    /// <summary>The answer they gave.</summary>
    OwnAnswer,

    /// <summary>The same reason, where the user started it; else nothing.</summary>
    SameIfTheyStartedIt,

    /// <summary>One line.</summary>
    OneLine,

    /// <summary>What the command that ended it says.</summary>
    EndingCommandsWords,

    NotDecided,
}

/// <summary>Whether the program may ask again.</summary>
public enum TryAgain
{
    No,

    /// <summary>Once the user opened or switched on what is closed.</summary>
    OnceTheUserOpensIt,

    /// <summary>After a minute.</summary>
    AfterAMinute,

    /// <summary>Once what stands in the way has passed: the save, the question, the user's keys, the queue.</summary>
    OnceItPasses,

    /// <summary>At once.</summary>
    Yes,
}

/// <summary>
/// One reason. <paramref name="Told"/> is the whole of what the program is told; empty is silence, a protected app's
/// alone. That it is a short reason and never the title of what is open is decided; the sentences are proposed.
/// </summary>
public sealed record RefusalRow(Refusal Id, Outcome Outcome, string Told, UserHears Heard, TryAgain TryAgain);

/// <summary>The reasons of a refusal in release 6, which take the place of today's CommandRefusal and WithheldReason.</summary>
public static class RefusalTable
{
    /// <summary>Every reason once, in the order of <see cref="Refusal"/>.</summary>
    public static IReadOnlyList<RefusalRow> Rows { get; } =
    [
        new(Refusal.Off, Outcome.Ends, "This window takes no requests.", UserHears.Nothing, TryAgain.OnceTheUserOpensIt),
        new(Refusal.ProtectedApp, Outcome.Ends, "", UserHears.Nothing, TryAgain.No),
        new(Refusal.UsersHandsAlone, Outcome.Ends, "Only the user can do this, in the window.", UserHears.Nothing, TryAgain.No),
        new(Refusal.AskerClosed, Outcome.Ends, "This is not open to you.", UserHears.Nothing, TryAgain.OnceTheUserOpensIt),
        new(Refusal.Denied, Outcome.Ends, "The user said no.", UserHears.OwnAnswer, TryAgain.AfterAMinute),
        new(Refusal.DeniedLately, Outcome.Ends, "The user said no a moment ago; try in a minute.", UserHears.Nothing, TryAgain.AfterAMinute),
        new(Refusal.DeniedForTheSession, Outcome.Ends, "The user said no for this session.", UserHears.Nothing, TryAgain.No),
        new(Refusal.AiOff,Outcome.Ends, "AI is off.", UserHears.Nothing, TryAgain.OnceTheUserOpensIt),
        new(Refusal.NetworkOff, Outcome.Ends, "The network is off.", UserHears.SameIfTheyStartedIt, TryAgain.OnceTheUserOpensIt),
        new(Refusal.ConnectionShut, Outcome.Ends, "That connection is shut.", UserHears.SameIfTheyStartedIt, TryAgain.OnceTheUserOpensIt),
        new(Refusal.HeldByEdit, Outcome.Ends, "Held by the user's edit.", UserHears.NotDecided, TryAgain.OnceItPasses),
        new(Refusal.UserBusy, Outcome.Ends, "The user is working in this window; try when they pause.", UserHears.Nothing, TryAgain.OnceItPasses),
        new(Refusal.QuestionOpen, Outcome.Ends, "The window is showing the user a question.", UserHears.Nothing, TryAgain.OnceItPasses),
        new(Refusal.Full, Outcome.Ends, "Too many requests wait.", UserHears.OneLine, TryAgain.OnceItPasses),
        new(Refusal.Unknown, Outcome.Ends, "No such command here.", UserHears.Nothing, TryAgain.No),
        new(Refusal.Unavailable, Outcome.Ends, "Not offered now.", UserHears.Nothing, TryAgain.OnceItPasses),
        new(Refusal.Ended, Outcome.Ends, "The request ended without an answer.", UserHears.EndingCommandsWords, TryAgain.Yes),
        new(Refusal.SecureRequest, Outcome.Waits, "It waits.", UserHears.Nothing, TryAgain.No),
    ];

    /// <summary>The row of a reason.</summary>
    public static RefusalRow Of(Refusal id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The reasons of a refusal in release 6",
        ["Reason", "The request", "The program is told", "The user hears", "It may ask again"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            TablePage.Words(row.Outcome),
            row.Told.Length == 0 ? "nothing" : row.Told,
            TablePage.Words(row.Heard),
            TablePage.Words(row.TryAgain),
        ]));
}

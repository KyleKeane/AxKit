using AxKit.Core;

namespace AxCalc.Core;

/// <summary>
/// The sentences axCalc's window says in more than one place, each once (SPEC.md AC-2.3, AC-4, AC-5): the words for no
/// answer and for an empty history, the last answer's sentence, and the status bar's two parts, its plural through the
/// bundle's one rule (<see cref="MenuText.Count"/>). The window calls these and never types the words again.
/// </summary>
public static class CalcWords
{
    /// <summary>Said, and shown in the status bar, while there is no answer to say, copy or show in other bases.</summary>
    public const string NoAnswer = "No answer yet";

    /// <summary>Said when a command of the history finds no entry in it (Clear history, Save history, Enter on a line).</summary>
    public const string HistoryEmpty = "History, empty";

    /// <summary>The last answer as said by Say the last answer and shown at the status bar's left (AC-2.3): "Answer 42", or <see cref="NoAnswer"/>.</summary>
    public static string LastAnswer(double? answer) => answer is { } value ? "Answer " + NumberText.Format(value) : NoAnswer;

    /// <summary>The status bar's words for no variable (AC-2.3).</summary>
    public const string NoVariables = "no variables";

    /// <summary>The angle unit as said by Options, Angles and shown in the status bar (AC-2.3, AC-9.1).</summary>
    public static string Angle(bool degrees) => degrees ? "Degrees" : "Radians";

    /// <summary>The status bar (AC-2.3): the last answer on the left; the angle unit and the variables on the right, <see cref="NoVariables"/> for none.</summary>
    public static (string Left, string Right) Status(double? answer, bool degrees, int variables) =>
        (LastAnswer(answer), $"{Angle(degrees)}, {(variables == 0 ? NoVariables : MenuText.Count(variables, "variable"))}");
}

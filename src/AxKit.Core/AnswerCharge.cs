namespace AxKit.Core;

/// <summary>
/// What a plain Enter and a plain Escape do in the list of a question that arrived by itself (docs/axKit/SPEC.md AX-6.4,
/// "Enter charges, the next Enter answers"; the maintainer's decisions of 2026-12-20 and, for Escape, of 2026-12-24):
/// the first Enter answers nothing and charges the answer, and the next Enter answers with the row in focus, however
/// long after the first; the first Escape leaves nothing and charges leaving, and the next Escape leaves as one Escape
/// did before. No time is measured. A charge of either key is lost by any other key pressed in the list, by the list
/// losing the focus and by the question being shown again or replaced (<see cref="Lose"/>). The two charges exclude
/// each other: an Escape while the answer is charged, or an Enter while leaving is charged, loses that charge and does
/// nothing else, so that every press of either key is one step (<see cref="EnterStep.LosesCharge"/>,
/// <see cref="EscapeStep.LosesCharge"/>). The second press must be a new press of the same key: that key let go after
/// the first (<see cref="LetGo"/>, <see cref="LetGoOfEscape"/>, the key-up seen by the list) and not marked a repeat,
/// so that a held key, marked or re-sent without its mark, never counts as the second. Shift+Enter and Ctrl+Enter
/// answer at once, and Shift+Escape leaves at once, each spending whatever charge was held (<see cref="Spend"/>); the
/// control hears them as the second press of their key. Beside <see cref="KeyHold"/>, which it never weakens: the hold
/// and the guard on a repeat stand in front of every key that reaches this, so that a key the hold took never charges.
/// One per control shown, new with the control. Its rules are held by <c>AnswerChargeTests</c>.
/// </summary>
public sealed class AnswerCharge
{
    /// <summary>What is charged now: nothing, the answer (the first Enter) or leaving (the first Escape).</summary>
    private Charge _charge;

    /// <summary>Whether the key that charged was let go since: only then can a press of it be the second.</summary>
    private bool _letGo;

    /// <summary>Whether an answer is charged now: the first Enter was pressed and the answer waits for the second.</summary>
    public bool Charged => _charge == Charge.Answer;

    /// <summary>Whether leaving is charged now: the first Escape was pressed and leaving waits for the second.</summary>
    public bool LeavingCharged => _charge == Charge.Leaving;

    /// <summary>
    /// A plain Enter pressed in the list while it has the focus, after the hold let it through:
    /// <paramref name="repeat"/> when the key message says the key was down already. A repeat does nothing; with leaving
    /// charged the press loses that charge and does nothing else; with no charge the press charges; with a charge whose
    /// Enter was let go it answers and the charge is spent; with a charge whose Enter was never let go it does nothing,
    /// since it is that same key still held.
    /// </summary>
    public EnterStep Enter(bool repeat)
    {
        if (repeat)
        {
            return EnterStep.Nothing;
        }

        if (_charge == Charge.Leaving)
        {
            Spend();
            return EnterStep.LosesCharge;
        }

        if (_charge == Charge.None)
        {
            _charge = Charge.Answer;
            _letGo = false;
            return EnterStep.Charges;
        }

        if (!_letGo)
        {
            return EnterStep.Nothing;
        }

        Spend();
        return EnterStep.Answers;
    }

    /// <summary>
    /// A plain Escape pressed in the list while it has the focus, after the hold let it through, as
    /// <see cref="Enter"/> for Enter: a repeat does nothing; with the answer charged the press loses that charge and does
    /// nothing else; with no charge the press charges leaving; with leaving charged and its Escape let go it leaves and
    /// the charge is spent; with its Escape never let go it does nothing.
    /// </summary>
    public EscapeStep Escape(bool repeat)
    {
        if (repeat)
        {
            return EscapeStep.Nothing;
        }

        if (_charge == Charge.Answer)
        {
            Spend();
            return EscapeStep.LosesCharge;
        }

        if (_charge == Charge.None)
        {
            _charge = Charge.Leaving;
            _letGo = false;
            return EscapeStep.Charges;
        }

        if (!_letGo)
        {
            return EscapeStep.Nothing;
        }

        Spend();
        return EscapeStep.Leaves;
    }

    /// <summary>Enter went up in the list: the Enter that charged the answer is let go, and the next press may answer. Nothing without that charge.</summary>
    public void LetGo()
    {
        if (_charge == Charge.Answer)
        {
            _letGo = true;
        }
    }

    /// <summary>Escape went up in the list: the Escape that charged leaving is let go, and the next press may leave. Nothing without that charge.</summary>
    public void LetGoOfEscape()
    {
        if (_charge == Charge.Leaving)
        {
            _letGo = true;
        }
    }

    /// <summary>
    /// Another key pressed in the list, the focus lost, the question shown again or replaced: the charge of either key
    /// is lost. True when one was held, so that the loss is heard once and never where nothing was charged.
    /// </summary>
    public bool Lose()
    {
        var was = _charge != Charge.None;
        Spend();
        return was;
    }

    /// <summary>The answer was given or the list left another way (Shift+Enter, Ctrl+Enter, Shift+Escape): the charge is spent with no sound of loss; the key itself is heard as the second press of its key.</summary>
    public void Spend()
    {
        _charge = Charge.None;
        _letGo = false;
    }

    /// <summary>What a charge holds.</summary>
    private enum Charge
    {
        None,
        Answer,
        Leaving,
    }

    /// <summary>
    /// The words said after "Escape again leaves: " at the first Escape (<paramref name="leaving"/>, what one Escape did
    /// in that list before it took two): first drafts for the maintainer's ear.
    /// </summary>
    public static string Words(Leaving leaving) => leaving switch
    {
        Leaving.Cancels => "cancels",
        Leaving.Declines => "answers No",
        _ => "goes back",
    };
}

/// <summary>What a plain Enter did in the list of a question that arrived by itself (<see cref="AnswerCharge.Enter"/>).</summary>
public enum EnterStep
{
    /// <summary>Nothing: a repeat, or the Enter that charged still held.</summary>
    Nothing,

    /// <summary>The first Enter: the answer is charged, and nothing is answered.</summary>
    Charges,

    /// <summary>The next Enter: the answer goes, with the row in focus.</summary>
    Answers,

    /// <summary>Leaving was charged: the Enter lost that charge, which is its whole effect.</summary>
    LosesCharge,
}

/// <summary>What a plain Escape did in the list of a question that arrived by itself (<see cref="AnswerCharge.Escape"/>).</summary>
public enum EscapeStep
{
    /// <summary>Nothing: a repeat, or the Escape that charged still held.</summary>
    Nothing,

    /// <summary>The first Escape: leaving is charged, and nothing is left.</summary>
    Charges,

    /// <summary>The next Escape: the list is left as one Escape left it before (declined, cancelled, back).</summary>
    Leaves,

    /// <summary>The answer was charged: the Escape lost that charge, which is its whole effect.</summary>
    LosesCharge,
}

/// <summary>
/// What leaving a list with Escape means there, said at the first Escape of a list that arrived by itself
/// (<see cref="AnswerCharge.Words"/>): the list's own Escape, named where the list is shown.
/// </summary>
public enum Leaving
{
    /// <summary>Escape goes back a step or closes the list: a list the user opened with a command of their own.</summary>
    GoesBack,

    /// <summary>Escape cancels what was asked (a program's question, a choice offered by a program).</summary>
    Cancels,

    /// <summary>Escape answers No (an AI assistant's request to run a command).</summary>
    Declines,
}

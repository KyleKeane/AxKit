namespace AxKit.Core;

/// <summary>
/// What a plain Enter does in the list of a question that arrived by itself (docs/axKit/SPEC.md AX-6.4, "Enter charges,
/// the next Enter answers"; the maintainer's decision of 2026-12-20): the first Enter answers nothing and charges the
/// answer, and the next Enter answers with the row in focus, however long after the first. No time is measured. The
/// charge is lost by any other key pressed in the list, by the list losing the focus and by the question being shown
/// again or replaced (<see cref="Lose"/>). The second Enter must be a new press: the key let go after the first
/// (<see cref="LetGo"/>, the key-up of Enter seen by the list) and not marked a repeat, so that a held Enter, marked or
/// re-sent without its mark, never counts as the second. Shift+Enter and Ctrl+Enter answer at once and spend the charge
/// (<see cref="Spend"/>); the control hears that answer as the second Enter's. Beside <see cref="KeyHold"/>, which it never weakens: the hold and the guard on a
/// repeat stand in front of every Enter that reaches this, so that an Enter the hold took never charges. One per
/// control shown, new with the control. Its rules are held by <c>AnswerChargeTests</c>.
/// </summary>
public sealed class AnswerCharge
{
    /// <summary>Whether the first Enter was pressed and the answer waits for the second.</summary>
    private bool _charged;

    /// <summary>Whether the Enter that charged was let go since: only then can an Enter be the second.</summary>
    private bool _letGo;

    /// <summary>Whether an answer is charged now.</summary>
    public bool Charged => _charged;

    /// <summary>
    /// A plain Enter pressed in the list while it has the focus, after the hold let it through:
    /// <paramref name="repeat"/> when the key message says the key was down already. A repeat does nothing; with no
    /// charge the press charges; with a charge whose Enter was let go it answers and the charge is spent; with a charge
    /// whose Enter was never let go it does nothing, since it is that same key still held.
    /// </summary>
    public EnterStep Enter(bool repeat)
    {
        if (repeat)
        {
            return EnterStep.Nothing;
        }

        if (!_charged)
        {
            _charged = true;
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

    /// <summary>Enter went up in the list: the Enter that charged is let go, and the next press may answer. Nothing without a charge.</summary>
    public void LetGo()
    {
        if (_charged)
        {
            _letGo = true;
        }
    }

    /// <summary>
    /// Another key pressed in the list, the focus lost, the question shown again or replaced: the charge is lost. True
    /// when one was held, so that the loss is heard once and never where nothing was charged.
    /// </summary>
    public bool Lose()
    {
        var was = _charged;
        Spend();
        return was;
    }

    /// <summary>The answer was given another way (Shift+Enter, Ctrl+Enter): the charge is spent with no sound of loss; the answer itself is heard as the charged answer sent.</summary>
    public void Spend()
    {
        _charged = false;
        _letGo = false;
    }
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
}

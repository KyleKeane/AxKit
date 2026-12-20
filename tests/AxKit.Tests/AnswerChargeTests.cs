using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Whether a plain Enter is the one that answers a question that arrived by itself (<see cref="AnswerCharge"/>,
/// docs/axKit/SPEC.md AX-6.4): the first Enter charges and answers nothing, the next Enter answers however long after,
/// the key let go between them; a repeat never charges or answers; another key, the focus lost or the question shown
/// again loses the charge, heard once; an answer given another way spends it in silence. The area's use of it, on the
/// control with the key messages Windows sends, is <see cref="ControlAreaKeyMessageTests"/>.
/// </summary>
public sealed class AnswerChargeTests
{
    [Fact]
    public void The_first_Enter_charges_and_the_next_Enter_answers_once_the_key_was_let_go()
    {
        var charge = new AnswerCharge();
        Assert.False(charge.Charged);
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
        Assert.True(charge.Charged);
        charge.LetGo();
        Assert.Equal(EnterStep.Answers, charge.Enter(repeat: false));
        Assert.False(charge.Charged);

        // The answer spent the charge: the Enter after it charges anew.
        charge.LetGo();
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
    }

    /// <summary>A held Enter never counts as the second: neither its marked repeats nor a press with no key-up between, which is the same key re-sent unmarked.</summary>
    [Fact]
    public void An_Enter_still_held_never_answers()
    {
        var charge = new AnswerCharge();
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
        for (var i = 0; i < 30; i++)
        {
            Assert.Equal(EnterStep.Nothing, charge.Enter(repeat: true));
            Assert.Equal(EnterStep.Nothing, charge.Enter(repeat: false));
        }

        Assert.True(charge.Charged);
        charge.LetGo();
        Assert.Equal(EnterStep.Nothing, charge.Enter(repeat: true));
        Assert.Equal(EnterStep.Answers, charge.Enter(repeat: false));
    }

    /// <summary>A repeat charges nothing either: only a press of Enter in the list starts a charge.</summary>
    [Fact]
    public void A_repeat_never_charges()
    {
        var charge = new AnswerCharge();
        Assert.Equal(EnterStep.Nothing, charge.Enter(repeat: true));
        Assert.False(charge.Charged);
    }

    /// <summary>A key-up of Enter with no charge (the Enter that opened the question, let go in the list) makes no later press a second one.</summary>
    [Fact]
    public void A_key_up_with_no_charge_counts_for_nothing()
    {
        var charge = new AnswerCharge();
        charge.LetGo();
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
        Assert.Equal(EnterStep.Nothing, charge.Enter(repeat: false));
    }

    /// <summary>Another key between, the focus lost, the question shown again: the charge is lost, said once, and the next Enter charges anew.</summary>
    [Fact]
    public void Another_key_between_loses_the_charge_once()
    {
        var charge = new AnswerCharge();
        Assert.False(charge.Lose());
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
        charge.LetGo();
        Assert.True(charge.Lose());
        Assert.False(charge.Lose());
        Assert.False(charge.Charged);
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
    }

    /// <summary>An answer given another way (Shift+Enter, Ctrl+Enter) spends the charge in silence: nothing is lost after it.</summary>
    [Fact]
    public void An_answer_given_another_way_spends_the_charge_in_silence()
    {
        var charge = new AnswerCharge();
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
        charge.Spend();
        Assert.False(charge.Charged);
        Assert.False(charge.Lose());
        charge.LetGo();
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
    }
}

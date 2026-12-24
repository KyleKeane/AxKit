using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Whether a plain Enter is the one that answers a question that arrived by itself (<see cref="AnswerCharge"/>,
/// docs/axKit/SPEC.md AX-6.4): the first Enter charges and answers nothing, the next Enter answers however long after,
/// the key let go between them; a repeat never charges or answers; another key, the focus lost or the question shown
/// again loses the charge, heard once; an answer given another way spends it in silence. Escape alike (2026-12-24): the
/// first charges leaving, the next leaves, and each key loses the other's charge as its whole step. The area's use of it, on the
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

    /// <summary>The first Escape charges leaving and the next Escape leaves once the key was let go (the maintainer's decision of 2026-12-24); a held Escape never counts as the second.</summary>
    [Fact]
    public void The_first_Escape_charges_leaving_and_the_next_Escape_leaves_once_the_key_was_let_go()
    {
        var charge = new AnswerCharge();
        Assert.Equal(EscapeStep.Nothing, charge.Escape(repeat: true));
        Assert.False(charge.LeavingCharged);
        Assert.Equal(EscapeStep.Charges, charge.Escape(repeat: false));
        Assert.True(charge.LeavingCharged);
        Assert.False(charge.Charged);
        Assert.Equal(EscapeStep.Nothing, charge.Escape(repeat: true));
        Assert.Equal(EscapeStep.Nothing, charge.Escape(repeat: false));
        charge.LetGoOfEscape();
        Assert.Equal(EscapeStep.Nothing, charge.Escape(repeat: true));
        Assert.Equal(EscapeStep.Leaves, charge.Escape(repeat: false));
        Assert.False(charge.LeavingCharged);
    }

    /// <summary>The two charges exclude each other: Escape on a charged answer, or Enter on a charged leaving, loses that charge and does nothing else, so that the next press charges its own.</summary>
    [Fact]
    public void Each_key_loses_the_other_keys_charge_as_its_whole_step()
    {
        var charge = new AnswerCharge();
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
        charge.LetGo();
        Assert.Equal(EscapeStep.LosesCharge, charge.Escape(repeat: false));
        Assert.False(charge.Charged);
        Assert.False(charge.LeavingCharged);
        Assert.Equal(EscapeStep.Charges, charge.Escape(repeat: false));
        charge.LetGoOfEscape();
        Assert.Equal(EnterStep.LosesCharge, charge.Enter(repeat: false));
        Assert.False(charge.LeavingCharged);
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));

        // A repeat of the other key is no press: it loses nothing.
        Assert.Equal(EscapeStep.Nothing, charge.Escape(repeat: true));
        Assert.True(charge.Charged);
    }

    /// <summary>Only the key that charged lets go: Enter's key-up makes no Escape the second, nor Escape's an Enter.</summary>
    [Fact]
    public void Only_the_key_that_charged_is_let_go()
    {
        var charge = new AnswerCharge();
        Assert.Equal(EscapeStep.Charges, charge.Escape(repeat: false));
        charge.LetGo();
        Assert.Equal(EscapeStep.Nothing, charge.Escape(repeat: false));
        charge.Spend();
        Assert.Equal(EnterStep.Charges, charge.Enter(repeat: false));
        charge.LetGoOfEscape();
        Assert.Equal(EnterStep.Nothing, charge.Enter(repeat: false));
    }

    /// <summary>Leaving charged is lost as an answer charged is, heard once; Shift+Escape spends either charge in silence.</summary>
    [Fact]
    public void A_charged_leaving_is_lost_once_and_spent_in_silence()
    {
        var charge = new AnswerCharge();
        Assert.Equal(EscapeStep.Charges, charge.Escape(repeat: false));
        Assert.True(charge.Lose());
        Assert.False(charge.Lose());
        Assert.Equal(EscapeStep.Charges, charge.Escape(repeat: false));
        charge.Spend();
        Assert.False(charge.Lose());
    }

    /// <summary>What the first Escape says leaving does, by the list's own Escape: first drafts for the maintainer's ear.</summary>
    [Fact]
    public void The_words_of_leaving_name_the_lists_own_Escape()
    {
        Assert.Equal("cancels", AnswerCharge.Words(Leaving.Cancels));
        Assert.Equal("answers No", AnswerCharge.Words(Leaving.Declines));
        Assert.Equal("goes back", AnswerCharge.Words(Leaving.GoesBack));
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

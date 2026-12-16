using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The words said as a question takes the focus (<see cref="QuestionOpening"/>; the maintainer's wish of 2026-12-15): the user's word, then the kind.</summary>
public sealed class QuestionOpeningTests
{
    [Fact]
    public void The_kind_follows_the_word_in_every_case()
    {
        var word = QuestionOpening.DefaultWord;
        Assert.Equal(word + ". " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, background: false, word, named: false));
        Assert.Equal(word + ". " + QuestionOpening.PermissionKind, QuestionOpening.Words(AskType.Permission, background: false, word, named: false));
        Assert.Equal(word + ". " + QuestionOpening.QuestionKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Question, background: true, word, named: false));
        Assert.Equal(word + ". " + QuestionOpening.PermissionKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Permission, background: true, word, named: false));
        Assert.Equal(word + ". " + QuestionOpening.ApprovalKind, QuestionOpening.Words(AskType.Approval, background: false, word, named: false));
        Assert.Equal(word + ". " + QuestionOpening.ApprovalKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Approval, background: true, word, named: false));
    }

    [Fact]
    public void Every_kind_has_words_of_its_own()
    {
        // A kind added to the list without its word would be said as a question.
        var said = Enum.GetValues<AskType>().Select(type => QuestionOpening.Kind(type, background: false)).ToList();
        Assert.Equal(said.Count, said.Distinct().Count());
        Assert.Equal([QuestionOpening.QuestionKind, QuestionOpening.PermissionKind, QuestionOpening.ApprovalKind], said);
    }

    /// <summary>
    /// The maintainer by ear, 2026-12-15: "when a question starts with the word question it is very weird to hear action
    /// question question". Before a question whose own name starts with its kind the word is said alone, and the kind
    /// is heard once, from the name.
    /// </summary>
    [Fact]
    public void Before_a_question_named_with_its_kind_the_word_is_said_alone()
    {
        foreach (var type in Enum.GetValues<AskType>())
        {
            Assert.Equal("Action", QuestionOpening.Words(type, background: false, QuestionOpening.DefaultWord, named: true));
            Assert.Equal("Action about background work", QuestionOpening.Words(type, background: true, QuestionOpening.DefaultWord, named: true));
            Assert.Equal("Attention!", QuestionOpening.Words(type, background: false, " Attention! ", named: true));

            // With no word the kind is said even so: something must cut off what is being read.
            Assert.Equal(QuestionOpening.Kind(type, background: false), QuestionOpening.Words(type, background: false, string.Empty, named: true));
            Assert.Equal(QuestionOpening.Kind(type, background: true), QuestionOpening.Words(type, background: true, null, named: true));
        }
    }

    /// <summary>
    /// The maintainer by ear, 2026-12-15: "it did not say my word", of a question that opened while nothing was being
    /// read. The words are said at every question, whether or not there is something to cut off; the one case left
    /// out is the kind alone before a name that says it, with nothing to cut off.
    /// </summary>
    [Fact]
    public void The_words_are_said_at_every_question_but_a_kind_said_twice()
    {
        foreach (var cuts in new[] { false, true })
        {
            foreach (var named in new[] { false, true })
            {
                Assert.True(QuestionOpening.Said(QuestionOpening.DefaultWord, named, cuts));
                Assert.True(QuestionOpening.Said(" Attention! ", named, cuts));
            }
        }

        foreach (var empty in new[] { null, string.Empty, "  ", "\r\n" })
        {
            // No word, a name that says its kind, nothing being read: the focus says "Question: ..." and that is all.
            Assert.False(QuestionOpening.Said(empty, named: true, cuts: false));
            // Something is being read: the kind cuts it off, as before.
            Assert.True(QuestionOpening.Said(empty, named: true, cuts: true));
            // A name that does not say its kind: the kind is said before it.
            Assert.True(QuestionOpening.Said(empty, named: false, cuts: false));
            Assert.True(QuestionOpening.Said(empty, named: false, cuts: true));
        }
    }

    [Fact]
    public void The_words_read_as_the_maintainer_asked()
    {
        // The one place the words are written out: every other test compares by the constants.
        Assert.Equal("Action. Question", QuestionOpening.Words(AskType.Question, false, QuestionOpening.DefaultWord, named: false));
        Assert.Equal("Action. Permission request", QuestionOpening.Words(AskType.Permission, false, QuestionOpening.DefaultWord, named: false));
        Assert.Equal("Action. Question about background work", QuestionOpening.Words(AskType.Question, true, QuestionOpening.DefaultWord, named: false));
        Assert.Equal("Action. Permission request about background work", QuestionOpening.Words(AskType.Permission, true, QuestionOpening.DefaultWord, named: false));
        // A plan to approve is a kind of its own (the maintainer, 2026-12-15: "make it an approval").
        Assert.Equal("Action. Approval", QuestionOpening.Words(AskType.Approval, false, QuestionOpening.DefaultWord, named: false));
        Assert.Equal("Action. Approval about background work", QuestionOpening.Words(AskType.Approval, true, QuestionOpening.DefaultWord, named: false));
    }

    [Fact]
    public void An_empty_word_says_the_kind_alone_as_before()
    {
        foreach (var empty in new[] { null, string.Empty, "   ", "\r\n\t" })
        {
            Assert.Equal(QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, empty, named: false));
            Assert.Equal(QuestionOpening.PermissionKind, QuestionOpening.Words(AskType.Permission, false, empty, named: false));
            Assert.Equal(QuestionOpening.ApprovalKind, QuestionOpening.Words(AskType.Approval, false, empty, named: false));
            Assert.Equal(QuestionOpening.QuestionKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Question, true, empty, named: false));
        }
    }

    [Fact]
    public void A_word_with_its_own_punctuation_takes_a_space_alone()
    {
        Assert.Equal("Attention! " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, "Attention!", named: false));
        Assert.Equal("Look out, " + QuestionOpening.PermissionKind, QuestionOpening.Words(AskType.Permission, false, "Look out,", named: false));
        Assert.Equal("Beep beep. " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, "Beep beep", named: false));
    }

    [Fact]
    public void Spaces_at_the_ends_are_trimmed_and_line_breaks_become_spaces()
    {
        Assert.Equal("Action", QuestionOpening.Cleaned("  Action \t"));
        Assert.Equal("Look here", QuestionOpening.Cleaned("Look\r\nhere"));
        Assert.Equal("Look here now", QuestionOpening.Cleaned("Look\nhere\rnow"));
        Assert.Equal("Look here. " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, "\nLook\r\nhere\n", named: false));
        Assert.False(QuestionOpening.Cut("  Action  "));
    }

    [Fact]
    public void A_long_word_is_cut_at_the_cap()
    {
        var exact = new string('a', QuestionOpening.MaxWordLength);
        Assert.Equal(exact, QuestionOpening.Cleaned(exact));
        Assert.False(QuestionOpening.Cut(exact));
        // Spaces at the ends do not count against the cap.
        Assert.False(QuestionOpening.Cut("  " + exact + "  "));

        var longer = exact + "bcd";
        Assert.Equal(exact, QuestionOpening.Cleaned(longer));
        Assert.True(QuestionOpening.Cut(longer));
        Assert.Equal(exact + ". " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, longer, named: false));

        // A cut that ends on a space leaves none at the end.
        var spaced = new string('a', QuestionOpening.MaxWordLength - 1) + " tail";
        Assert.Equal(new string('a', QuestionOpening.MaxWordLength - 1), QuestionOpening.Cleaned(spaced));
    }

    [Fact]
    public void A_cut_never_splits_a_character_written_as_two()
    {
        // An emoji is two UTF-16 units; one that straddles the cap goes whole.
        var word = new string('a', QuestionOpening.MaxWordLength - 1) + "\U0001F600" + "zz";
        var cleaned = QuestionOpening.Cleaned(word);
        Assert.Equal(new string('a', QuestionOpening.MaxWordLength - 1), cleaned);
        Assert.False(char.IsHighSurrogate(cleaned[^1]));
    }
}

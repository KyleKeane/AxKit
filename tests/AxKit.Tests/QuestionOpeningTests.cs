using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The words said as a question takes the focus (<see cref="QuestionOpening"/>; the maintainer's wishes of 2026-12-15 and 2026-12-20): the user's word, then the kind, before a list that arrived by itself.</summary>
public sealed class QuestionOpeningTests
{
    [Fact]
    public void The_kind_follows_the_word_in_every_case()
    {
        var word = QuestionOpening.DefaultWord;
        Assert.Equal(word + ". " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, background: false, word, named: false, arrived: true));
        Assert.Equal(word + ". " + QuestionOpening.PermissionKind, QuestionOpening.Words(AskType.Permission, background: false, word, named: false, arrived: true));
        Assert.Equal(word + ". " + QuestionOpening.QuestionKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Question, background: true, word, named: false, arrived: true));
        Assert.Equal(word + ". " + QuestionOpening.PermissionKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Permission, background: true, word, named: false, arrived: true));
        Assert.Equal(word + ". " + QuestionOpening.ApprovalKind, QuestionOpening.Words(AskType.Approval, background: false, word, named: false, arrived: true));
        Assert.Equal(word + ". " + QuestionOpening.ApprovalKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Approval, background: true, word, named: false, arrived: true));
        Assert.Equal(word + ". " + QuestionOpening.AutomationKind, QuestionOpening.Words(AskType.Automation, background: false, word, named: false, arrived: true));
    }

    [Fact]
    public void Every_kind_has_words_of_its_own()
    {
        // A kind added to the list without its word would be said as a question.
        var said = Enum.GetValues<AskType>().Select(type => QuestionOpening.Kind(type, background: false)).ToList();
        Assert.Equal(said.Count, said.Distinct().Count());
        Assert.Equal([QuestionOpening.QuestionKind, QuestionOpening.PermissionKind, QuestionOpening.ApprovalKind, QuestionOpening.AutomationKind], said);
    }

    /// <summary>
    /// The maintainer, 2026-12-20: "name the dialog automation request for things that offer to run things for me".
    /// An AI assistant's request to run a command is an automation request, never a permission request: its name
    /// starts with the kind's word of the one table, and so do its title and its explanation.
    /// </summary>
    [Fact]
    public void An_AI_assistants_request_is_an_automation_request_and_never_a_permission_request()
    {
        Assert.Equal(QuestionOpening.AutomationKind, AxKit.Core.Mcp.McpRun.Label);
        Assert.NotEqual(QuestionOpening.PermissionKind, AxKit.Core.Mcp.McpRun.Label);
        var name = AxKit.Core.Mcp.McpRun.AskName("Claude Code", "&Open", "File", "report.pdf");
        Assert.StartsWith(QuestionOpening.AutomationKind + ": ", name, StringComparison.Ordinal);
        Assert.DoesNotContain(QuestionOpening.PermissionKind, name, StringComparison.Ordinal);
        Assert.StartsWith(QuestionOpening.AutomationKind + ": ", AxKit.Core.Mcp.McpRun.AskTitle("Claude Code", "&Open"), StringComparison.Ordinal);
        Assert.StartsWith(QuestionOpening.AutomationKind + ": ", AxKit.Core.Mcp.McpRun.ExplainTitle, StringComparison.Ordinal);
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
            Assert.Equal(QuestionOpening.DefaultWord, QuestionOpening.Words(type, background: false, QuestionOpening.DefaultWord, named: true, arrived: true));
            Assert.Equal(QuestionOpening.DefaultWord + QuestionOpening.AboutBackground, QuestionOpening.Words(type, background: true, QuestionOpening.DefaultWord, named: true, arrived: true));
            Assert.Equal("Look out!", QuestionOpening.Words(type, background: false, " Look out! ", named: true, arrived: true));

            // With no word the kind is said even so: something must cut off what is being read.
            Assert.Equal(QuestionOpening.Kind(type, background: false), QuestionOpening.Words(type, background: false, string.Empty, named: true, arrived: true));
            Assert.Equal(QuestionOpening.Kind(type, background: true), QuestionOpening.Words(type, background: true, null, named: true, arrived: true));
        }
    }

    /// <summary>
    /// The maintainer by ear, 2026-12-15: "it did not say my word", of a question that opened while nothing was being
    /// read. The words are said at every question that arrived by itself, whether or not there is something to cut
    /// off; the one case left out is the kind alone before a name that says it, with nothing to cut off.
    /// </summary>
    [Fact]
    public void The_words_are_said_at_every_arriving_question_but_a_kind_said_twice()
    {
        foreach (var cuts in new[] { false, true })
        {
            foreach (var named in new[] { false, true })
            {
                Assert.True(QuestionOpening.Said(QuestionOpening.DefaultWord, named, cuts, arrived: true));
                Assert.True(QuestionOpening.Said(" Look out! ", named, cuts, arrived: true));
            }
        }

        foreach (var empty in new[] { null, string.Empty, "  ", "\r\n" })
        {
            // No word, a name that says its kind, nothing being read: the focus says "Question: ..." and that is all.
            Assert.False(QuestionOpening.Said(empty, named: true, cuts: false, arrived: true));
            // Something is being read: the kind cuts it off, as before.
            Assert.True(QuestionOpening.Said(empty, named: true, cuts: true, arrived: true));
            // A name that does not say its kind: the kind is said before it.
            Assert.True(QuestionOpening.Said(empty, named: false, cuts: false, arrived: true));
            Assert.True(QuestionOpening.Said(empty, named: false, cuts: true, arrived: true));
        }
    }

    /// <summary>
    /// The maintainer's answer of 2026-12-20, "Every arriving list", with the coordinator's word that the word is not
    /// said when he opens a list himself: a list he opened or brought up with his own key hears the words of an empty
    /// word, whatever word he set.
    /// </summary>
    [Fact]
    public void A_list_the_user_brought_up_himself_hears_no_word()
    {
        foreach (var type in Enum.GetValues<AskType>())
        {
            foreach (var word in new[] { QuestionOpening.DefaultWord, " Look out! " })
            {
                Assert.Equal(QuestionOpening.Kind(type, background: false), QuestionOpening.Words(type, background: false, word, named: false, arrived: false));
                Assert.Equal(QuestionOpening.Kind(type, background: false), QuestionOpening.Words(type, background: false, word, named: true, arrived: false));
                Assert.Equal(QuestionOpening.Kind(type, background: true), QuestionOpening.Words(type, background: true, word, named: true, arrived: false));
                Assert.DoesNotContain(QuestionOpening.Cleaned(word), QuestionOpening.Words(type, background: false, word, named: false, arrived: false), StringComparison.Ordinal);

                // Before a name that says its kind, nothing unless something is to be cut off.
                Assert.False(QuestionOpening.Said(word, named: true, cuts: false, arrived: false));
                Assert.True(QuestionOpening.Said(word, named: true, cuts: true, arrived: false));
                Assert.True(QuestionOpening.Said(word, named: false, cuts: false, arrived: false));
            }
        }
    }

    /// <summary>
    /// The attention requests (docs/axKit/sounds.md; the maintainer, 2026-12-21: whatever asks him by itself starts with
    /// Attention): the word follows one fact, that the request arrived by itself (a list's byItself, a notice's
    /// Unprompted), unless his own key or command put it before him. So the word is never said before a list whose
    /// Enter is one step, nor before a notice that does not chime.
    /// </summary>
    [Fact]
    public void The_word_follows_the_one_fact_that_the_request_arrived_by_itself()
    {
        Assert.True(QuestionOpening.Arrived(byItself: true, atUsersCommand: false));
        Assert.False(QuestionOpening.Arrived(byItself: true, atUsersCommand: true));
        Assert.False(QuestionOpening.Arrived(byItself: false, atUsersCommand: false));
        Assert.False(QuestionOpening.Arrived(byItself: false, atUsersCommand: true));
    }

    /// <summary>
    /// Each request is raised at the door by its own kind, its words as well as its sound (rule 13): an automation
    /// request as an AI assistant's ask to run, every question of a program as the program's ask.
    /// </summary>
    [Fact]
    public void Each_request_is_raised_as_its_own_kind_of_event()
    {
        Assert.Equal(AxKit.Core.Events.EventKind.AiAsksToRun, QuestionOpening.EventOf(AskType.Automation));
        Assert.Equal(AxKit.Core.Events.EventKind.ProgramAsks, QuestionOpening.EventOf(AskType.Question));
        Assert.Equal(AxKit.Core.Events.EventKind.ProgramAsks, QuestionOpening.EventOf(AskType.Permission));
        Assert.Equal(AxKit.Core.Events.EventKind.ProgramAsks, QuestionOpening.EventOf(AskType.Approval));
    }

    /// <summary>
    /// The maintainer, 2026-12-21, "Yes, there too (Recommended)": the request to open an app is named from the one
    /// table, and its name says what it asks, so the word is said alone before it.
    /// </summary>
    [Fact]
    public void The_request_to_open_an_app_is_named_from_the_one_table_and_takes_the_word_alone()
    {
        Assert.Equal("Open axTask?", QuestionOpening.OpenAppName("axTask"));
        Assert.True(QuestionOpening.Said(QuestionOpening.DefaultWord, named: true, cuts: false, arrived: true));
        Assert.Equal(QuestionOpening.DefaultWord, QuestionOpening.Words(AskType.Question, background: false, QuestionOpening.DefaultWord, named: true, arrived: true));
    }

    /// <summary>
    /// The maintainer's decision of 2026-12-21: no word before a notice shown at his own moment. An error notice made
    /// as the window base's ShowError makes it (by itself, of the failure kind) has no word when it answers his key,
    /// and has it when it comes at any other moment (after an await, a timer, a run through axKit Tools); a notice
    /// shown again after his own command (Silent) has none at either moment, and one of his own command none.
    /// </summary>
    [Fact]
    public void An_error_notice_at_the_users_own_moment_has_no_word_and_at_any_other_moment_has_it()
    {
        var error = AxKit.Forms.Notice.Plain("Could not save", "The disk is full.").ByItself() with { Kind = AxKit.Core.Events.EventKind.Failed };
        Assert.False(AxKit.Forms.Notice.WordBefore(error, userMoment: true));
        Assert.True(AxKit.Forms.Notice.WordBefore(error, userMoment: false));
        Assert.False(AxKit.Forms.Notice.WordBefore(error with { Silent = true }, userMoment: false));
        var help = AxKit.Forms.Notice.AsShown(AxKit.Forms.Notice.Plain("Help", "x").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true);
        Assert.False(AxKit.Forms.Notice.WordBefore(help, userMoment: true));
    }

    [Fact]
    public void The_words_read_as_the_maintainer_asked()
    {
        // The one place the words are written out: every other test compares by the constants.
        Assert.Equal("Attention", QuestionOpening.DefaultWord);
        Assert.Equal("Attention. Question", QuestionOpening.Words(AskType.Question, false, QuestionOpening.DefaultWord, named: false, arrived: true));
        Assert.Equal("Attention. Permission request", QuestionOpening.Words(AskType.Permission, false, QuestionOpening.DefaultWord, named: false, arrived: true));
        Assert.Equal("Attention. Question about background work", QuestionOpening.Words(AskType.Question, true, QuestionOpening.DefaultWord, named: false, arrived: true));
        Assert.Equal("Attention. Permission request about background work", QuestionOpening.Words(AskType.Permission, true, QuestionOpening.DefaultWord, named: false, arrived: true));
        // A plan to approve is a kind of its own (the maintainer, 2026-12-15: "make it an approval").
        Assert.Equal("Attention. Approval", QuestionOpening.Words(AskType.Approval, false, QuestionOpening.DefaultWord, named: false, arrived: true));
        Assert.Equal("Attention. Approval about background work", QuestionOpening.Words(AskType.Approval, true, QuestionOpening.DefaultWord, named: false, arrived: true));
        // What offers to run something for him (the maintainer, 2026-12-20: "things that you will run should be called automation requests").
        Assert.Equal("Attention. Automation request", QuestionOpening.Words(AskType.Automation, false, QuestionOpening.DefaultWord, named: false, arrived: true));
        Assert.Equal("Automation request", AxKit.Core.Mcp.McpRun.Label);
    }

    [Fact]
    public void An_empty_word_says_the_kind_alone_as_before()
    {
        foreach (var empty in new[] { null, string.Empty, "   ", "\r\n\t" })
        {
            Assert.Equal(QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, empty, named: false, arrived: true));
            Assert.Equal(QuestionOpening.PermissionKind, QuestionOpening.Words(AskType.Permission, false, empty, named: false, arrived: true));
            Assert.Equal(QuestionOpening.ApprovalKind, QuestionOpening.Words(AskType.Approval, false, empty, named: false, arrived: true));
            Assert.Equal(QuestionOpening.AutomationKind, QuestionOpening.Words(AskType.Automation, false, empty, named: false, arrived: true));
            Assert.Equal(QuestionOpening.QuestionKind + QuestionOpening.AboutBackground, QuestionOpening.Words(AskType.Question, true, empty, named: false, arrived: true));
        }
    }

    [Fact]
    public void A_word_with_its_own_punctuation_takes_a_space_alone()
    {
        Assert.Equal("Attention! " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, "Attention!", named: false, arrived: true));
        Assert.Equal("Look out, " + QuestionOpening.PermissionKind, QuestionOpening.Words(AskType.Permission, false, "Look out,", named: false, arrived: true));
        Assert.Equal("Beep beep. " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, "Beep beep", named: false, arrived: true));
    }

    [Fact]
    public void Spaces_at_the_ends_are_trimmed_and_line_breaks_become_spaces()
    {
        Assert.Equal("Attention", QuestionOpening.Cleaned("  Attention \t"));
        Assert.Equal("Look here", QuestionOpening.Cleaned("Look\r\nhere"));
        Assert.Equal("Look here now", QuestionOpening.Cleaned("Look\nhere\rnow"));
        Assert.Equal("Look here. " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, "\nLook\r\nhere\n", named: false, arrived: true));
        Assert.False(QuestionOpening.Cut("  Attention  "));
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
        Assert.Equal(exact + ". " + QuestionOpening.QuestionKind, QuestionOpening.Words(AskType.Question, false, longer, named: false, arrived: true));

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

    /// <summary>
    /// The maintainer, 2026-12-22: "it should always arrive when it does... but it should not necessarily take the
    /// cursor". A list that arrives while the conversation is read leaves the focus there unless his switch says go;
    /// anywhere else the focus goes as before.
    /// </summary>
    [Fact]
    public void A_question_leaves_the_focus_with_the_reader_unless_his_switch_says_go()
    {
        Assert.True(QuestionOpening.StaysWithReader(reading: true, goWhileReading: false));
        Assert.False(QuestionOpening.StaysWithReader(reading: true, goWhileReading: true));
        Assert.False(QuestionOpening.StaysWithReader(reading: false, goWhileReading: false));
        Assert.False(QuestionOpening.StaysWithReader(reading: false, goWhileReading: true));
    }

    /// <summary>
    /// What is heard of a list that arrives while he reads: the word and the kind, since no name is read after them,
    /// and then the key that goes to it; the kind alone with no word, and "about background work" in a turn begun by
    /// itself; nothing of the question's text.
    /// </summary>
    [Fact]
    public void A_question_beside_the_reader_says_its_kind_and_the_key_that_goes_to_it()
    {
        const string key = "Tab";
        var word = QuestionOpening.DefaultWord;
        Assert.Equal(word + ". " + QuestionOpening.PermissionKind + ". " + key + QuestionOpening.GoesToIt,
            QuestionOpening.BesideReader(AskType.Permission, background: false, word, key));
        Assert.Equal(word + ". " + QuestionOpening.AutomationKind + ". " + key + QuestionOpening.GoesToIt,
            QuestionOpening.BesideReader(AskType.Automation, background: false, word, key));
        Assert.Equal(QuestionOpening.QuestionKind + ". " + key + QuestionOpening.GoesToIt,
            QuestionOpening.BesideReader(AskType.Question, background: false, string.Empty, key));
        Assert.Equal(word + ". " + QuestionOpening.ApprovalKind + QuestionOpening.AboutBackground + ". " + key + QuestionOpening.GoesToIt,
            QuestionOpening.BesideReader(AskType.Approval, background: true, word, key));
        // The words are the opening words of a name that is not heard, then the key.
        Assert.StartsWith(QuestionOpening.Words(AskType.Permission, background: false, word, named: false, arrived: true),
            QuestionOpening.BesideReader(AskType.Permission, background: false, word, key), StringComparison.Ordinal);
    }

    /// <summary>A command that would empty the area under a list beside the reader is refused with these words (the second reader's finding of 2026-12-22).</summary>
    [Fact]
    public void A_command_refused_while_a_question_waits_beside_the_reader_names_the_key_that_goes_to_it()
    {
        Assert.Equal(QuestionOpening.AnswerFirstWords + ". Tab" + QuestionOpening.GoesToIt, QuestionOpening.AnswerFirst("Tab"));
    }
}

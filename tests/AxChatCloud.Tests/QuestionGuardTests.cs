namespace AxChatCloud.Tests;

/// <summary>
/// The guards of the window's question flow over Claude Code's stream that no pure code decides and no stand-in can
/// play (the moment is the 400 ms between a question's arrival and its list): held here by reading the window's
/// source, the last resort. Each test says the rule and where it is written; a change that moves the lines changes
/// the test with it. They run nothing of the window, so they show that a line stands where it should and never that
/// the window behaves; the behaviour is tested where it can be, the pure rules in <c>StreamModelTests</c> and the
/// bundle's <c>ControlAreaHoldTests</c>, the window on the stand-in by tests/scripts/axChatCloud/62.
/// </summary>
[Trait("Holds", "ai-caution")]
[Trait("Holds", "answers")]
public sealed class QuestionGuardTests
{
    /// <summary>The window's source files, each with its name and its text.</summary>
    private static IEnumerable<(string Name, string Text)> WindowFiles() =>
        Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud"), "*.cs").Select(file => (Path.GetFileName(file), File.ReadAllText(file)));

    /// <summary>
    /// No question reaches the control area without the answer hold, and every answer is bound to what it was shown for
    /// (docs/axKit/SPEC.md AX-6.4; docs/axChatCloud/stream-mode.md SM-7.4; SPEC.md D33). The window has one method that
    /// puts a list there and one that puts a field (<c>AreaList</c>, <c>AreaField</c>), which pass <c>hold: true</c>
    /// and wrap Enter and Escape in the caller's check; so what is held here is that no other line of the window calls
    /// the area's own methods. The list's count of checks is 2, Enter's and Escape's.
    /// </summary>
    [Theory]
    [InlineData("Area.ShowList(", "private void AreaList(")]
    [InlineData("Area.ShowField(", "private void AreaField(")]
    public void A_control_reaches_the_area_through_the_one_method_that_holds_and_binds_it(string call, string method)
    {
        var calls = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => line.Line.Contains(call, StringComparison.Ordinal) && !line.Line.StartsWith("//", StringComparison.Ordinal))
            .Select(line => $"{line.Name}:{line.Number}")
            .ToList();
        Assert.True(calls.Count == 1, $"{call} is called in {calls.Count} places of the window ({string.Join(", ", calls)}): only {method} may call it, so that every control is held and bound.");

        var body = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", method);
        Assert.Contains(call, body, StringComparison.Ordinal);
        Assert.Contains("hold: true", body, StringComparison.Ordinal);
        // Enter and Escape: each behind the caller's check.
        Assert.Equal(2, body.Split("if (still())").Length - 1);
    }

    /// <summary>
    /// The message field's Enter asks first whether what Claude Code waits on has been put to the user: nothing typed
    /// goes while Claude Code waits on a question not yet shown (docs/axChatCloud/stream-mode.md SM-7.4; SPEC.md D33,
    /// "No key goes to a question but through its list").
    /// </summary>
    [Fact]
    public void The_message_fields_Enter_asks_whether_a_question_waits()
    {
        Assert.Contains("FieldWaitsForQuestion(", SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void SendInput()"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Actions, Send message reaches the hidden message field while the control area shows what Claude waits on, and is
    /// refused then (SPEC.md FR-2.10, D33): nothing answers a question but its list, under the hold every answering key
    /// there has. So the send refuses before anything else is read of the field, and holds no way to an answer; and
    /// while anything waits on the user, whatever the area shows, it refuses before anything is written to Claude Code.
    /// The state is the window's own (its control area and its wait), so the code is read here.
    /// </summary>
    [Fact]
    public void Send_message_answers_nothing_while_the_area_shows_a_question()
    {
        var send = SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void SendInput()");
        var refused = send.IndexOf("if (_model.PromptPending && Area.Current is not null)", StringComparison.Ordinal);
        Assert.True(refused >= 0 && refused < send.IndexOf("Input.Text", StringComparison.Ordinal), "SendInput refuses while the area shows what Claude waits on, before it reads the field.");
        var pending = send.IndexOf("if (_model.PromptPending)", StringComparison.Ordinal);
        Assert.True(pending > send.IndexOf("FieldWaitsForQuestion(", StringComparison.Ordinal) && pending < send.IndexOf("StreamHolds(", StringComparison.Ordinal) && pending < send.IndexOf("WriteMessage(", StringComparison.Ordinal), "SendInput refuses while anything waits on the user, before a command is held or a message written.");
        // The message is written by the one way every message and slash command goes (SPEC.md FR-2.13), and by no other line of SendInput.
        Assert.DoesNotContain("StreamMessage(", send, StringComparison.Ordinal);
        Assert.Contains("StreamMessage(", SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void WriteMessage(string text, bool said)"), StringComparison.Ordinal);
        Assert.DoesNotContain("SendAnswer(", send, StringComparison.Ordinal);
        Assert.DoesNotContain("WriteAnswer(", send, StringComparison.Ordinal);
    }

    /// <summary>
    /// A question that waits behind the message being typed (SPEC.md D33, Arrival; the maintainer's decision of
    /// 2026-12-19) is shown by the field's Enter, and nothing is sent then: no message, no command, no answer. The Enter's
    /// way for it stands before the field is read, its branch shows the question and returns, and nothing of the field
    /// reaches Claude Code on it, so FR-2.10 holds whole.
    /// </summary>
    [Fact]
    public void The_fields_Enter_shows_a_question_that_waits_and_sends_nothing()
    {
        var send = SourceTexts.Member("src/AxChatCloud/MainForm.Input.cs", "private void SendInput()").ReplaceLineEndings("\n");
        const string branch = "if (ShowWaitingQuestion(QuestionShowing.AtEnter))\n        {\n            return;\n        }";
        var at = send.IndexOf(branch, StringComparison.Ordinal);
        Assert.True(at >= 0, "SendInput shows a question that waits, and returns at once.");
        Assert.True(at < send.IndexOf("Input.Text", StringComparison.Ordinal), "The waiting question is shown before the field is read.");
        Assert.True(at < send.IndexOf("StreamHolds(", StringComparison.Ordinal) && at < send.IndexOf("WriteMessage(", StringComparison.Ordinal), "Nothing is held, run or written before the waiting question is shown.");
        // The showing itself writes nothing to Claude Code.
        var show = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private bool ShowWaitingQuestion(QuestionShowing why)");
        foreach (var writes in new[] { "StreamMessage(", "WriteMessage(", "WriteAnswer(", "SendAnswer(", "StreamAnswered(", "RunScreenCommand(", "_model.Send(", "SendInput(" })
        {
            Assert.DoesNotContain(writes, show, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// A question that waited behind the message is shown at the user's own Enter or key, never in a run through axKit
    /// Tools (SPEC.md D33, Arrival; ToolDoor.QuestionCheck, SR-22): what Claude Code asks is the user's alone. And it is
    /// shown through the one method that shows every question of Claude's, under the hold and bound to what it was shown
    /// for (<c>ShowClaudeQuestion</c>, AX-6.4).
    /// </summary>
    [Fact]
    public void A_question_that_waited_is_shown_by_the_user_alone_under_the_hold()
    {
        var show = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private bool ShowWaitingQuestion(QuestionShowing why)");
        Assert.True(show.IndexOf("ToolDoor.QuestionCheck()", StringComparison.Ordinal) is var check && check >= 0 && check < show.IndexOf("ShowClaudeQuestion(", StringComparison.Ordinal), "The door's check comes before the question is shown.");
        Assert.Contains("UserActedNow();", show, StringComparison.Ordinal);
        Assert.DoesNotContain("SendAnswer(", show, StringComparison.Ordinal);
        // Only the Enter owes a send; the key shows it and owes nothing (Core's ShowAtEnter and Show).
        // The switch as it is at that Enter: turned off while the question waited, nothing is owed.
        Assert.Contains("_questionWait.ShowAtEnter(_model.TypedTextOf(Input.Text), Input.Text, _settings.QuestionsWaitWhileTyping)", show, StringComparison.Ordinal);
        Assert.Contains("Input.ReadOnly = _questionWait.Owes;", show, StringComparison.Ordinal);
    }

    /// <summary>
    /// Claude's question again is judged a view for axKit Tools (docs/axKit/unasked-commands.json), so with control on it
    /// runs for a program without a question: it must only say. What waits behind the message being typed is shown by
    /// two methods alone, each of which shows nothing in a run through axKit Tools (<c>ShowWaitingQuestion</c>, the test
    /// above; the conversation window's <c>ShowWaitingRequest</c>, held in <c>tests/AxKit.Tests/McpTests</c>); past
    /// them the command says the question or refuses, and shows, focuses and answers nothing. The judgement's reason
    /// says so.
    /// </summary>
    [Fact]
    public void Claudes_question_again_shows_what_waits_at_the_users_own_key_alone_and_else_only_says()
    {
        var again = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private void ReadQuestionAgain()", bodyOnly: true);
        var question = again.IndexOf("if (ShowWaitingQuestion(QuestionShowing.AtKey))\n        {\n            return;", StringComparison.Ordinal);
        var request = again.IndexOf("if (ShowWaitingRequest(AxKit.Core.Mcp.RequestShowing.AtKey))\n        {\n            return;", StringComparison.Ordinal);
        Assert.True(question >= 0 && request > question, "A question of Claude's that waits comes first, then an AI assistant's request, each by its own guarded way.");
        foreach (var acts in new[] { "ShowClaudeQuestion(", "ShowInArea(", "ShowRequestAtKey(", "AskOffer(", "SendAnswer(", "SendEscape(", "StreamAnswer", "WriteAnswer(", ".Focus()", ".Select()" })
        {
            Assert.DoesNotContain(acts, again, StringComparison.Ordinal);
        }

        var judged = File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "unasked-commands.json")).Single(line => line.Contains("\"name\": \"Claude's question again\"", StringComparison.Ordinal));
        Assert.Contains("\"kind\": \"view\"", judged, StringComparison.Ordinal);
        Assert.Contains("A tool's run is refused while Claude Code asks or an AI assistant's request waits or shows", judged, StringComparison.Ordinal);
        Assert.Contains("otherwise it only says that Claude is not asking anything, and shows nothing", judged, StringComparison.Ordinal);
        Assert.Contains("Refuse(\"Claude is not asking anything\");", again, StringComparison.Ordinal);
    }

    /// <summary>
    /// docs/axKit/mcp.md MC-7.3, security rule SR-13: inside the minute after the user's No to a program's question,
    /// the requests that wait in the window's own line are dropped, never shown, before a settle starts and again as it
    /// ends, each said in the conversation with the minute's words (<c>McpTools.DroppedInMinute</c>) and in the log; the
    /// minute is the window base's (<c>McpDeniedLately</c>), the one the gate asks.
    /// </summary>
    [Fact]
    public void A_programs_requests_in_line_are_dropped_unshown_while_the_minute_after_the_users_No_runs()
    {
        const string McpFile = "src/AxChatCloud/MainForm.Mcp.cs";
        var show = SourceTexts.Member(McpFile, "private void ShowOfferWhenIdle()", bodyOnly: true);
        var first = show.IndexOf("if (_offers.Count == 0 || DropOffersInMinute() || !OfferMayShow())", StringComparison.Ordinal);
        var settle = show.IndexOf("After(OfferSettleMs", StringComparison.Ordinal);
        var again = show.IndexOf("if (settle == _offerSettle && _offers.Count > 0 && !DropOffersInMinute() && OfferMayShow())", StringComparison.Ordinal);
        var asked = show.IndexOf("AskOffer(", StringComparison.Ordinal);
        Assert.True(first >= 0 && first < settle, "the line is dropped inside the minute before a settle starts");
        Assert.True(again > settle && again < asked, "and again as the settle ends, before a request is shown");

        var drop = SourceTexts.Member(McpFile, "private bool DropOffersInMinute()", bodyOnly: true);
        Assert.Contains("if (!McpDeniedLately || _offers.Count == 0)", drop, StringComparison.Ordinal);
        Assert.Contains("_offers.Clear();", drop, StringComparison.Ordinal);
        Assert.Contains("Log.Info(", drop, StringComparison.Ordinal);
        Assert.Contains("_model.AddSystemLine(McpTools.DroppedInMinute(dropped));", drop, StringComparison.Ordinal);
        Assert.Contains("return true;", drop, StringComparison.Ordinal);

        var form = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        Assert.Contains("protected bool McpDeniedLately => Environment.TickCount64 < _mcpRunDeniedUntil;", form, StringComparison.Ordinal);
    }

    /// <summary>
    /// The message an Enter owes a send (SPEC.md D33, Arrival; the maintainer's word of 2026-12-19) goes after the
    /// user's own answer is written, through the field's one way of sending (<c>SendInput</c>: its checks, words, sound
    /// and line), at the settle where nothing waits any more; never in place of the answer. The rule is Core's
    /// (<c>QuestionWaitTests</c>); held here is the wiring: the answer marked only where the user's answer is written,
    /// the send only from the settle's branch of nothing waiting, and every other end keeping it.
    /// </summary>
    [Fact]
    public void A_message_owed_a_send_goes_after_the_users_answer_by_the_fields_own_way_and_every_other_end_keeps_it()
    {
        // The answer is marked only when its line was written (StreamAnswered returns true after WriteAnswer alone).
        var answer = SourceTexts.Member("src/AxChatCloud/MainForm.Stream.cs", "private void StreamAnswer(string given)");
        var written = answer.IndexOf("_questionWait.AnswerWritten();", StringComparison.Ordinal);
        Assert.True(written > answer.IndexOf("if (StreamAnswered(asking, answer))", StringComparison.Ordinal) && answer.Contains("if (StreamAnswered(asking, answer))", StringComparison.Ordinal), "The answer is marked only when StreamAnswered wrote it.");
        var answered = SourceTexts.Member("src/AxChatCloud/MainForm.Stream.cs", "private bool StreamAnswered(StreamAsking asking, string? answer)");
        Assert.Equal(2, answered.Split("return true;").Length);
        Assert.True(answered.IndexOf("return true;", StringComparison.Ordinal) > answered.IndexOf("WriteAnswer(requestId, answer);", StringComparison.Ordinal), "True only after the answer's line is written.");
        var settle = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private string? SettleOwedSend(bool nothingOver)");
        Assert.Contains("SendInput();", settle, StringComparison.Ordinal);
        Assert.Contains("_questionWait.Settled(Input.Text, nothingOver)", settle, StringComparison.Ordinal);
        Assert.DoesNotContain("StreamMessage(", settle, StringComparison.Ordinal);
        Assert.DoesNotContain("WriteMessage(", settle, StringComparison.Ordinal);
        var settled = SourceTexts.Member("src/AxChatCloud/MainForm.Model.cs", "private void OnFrameSettled()").ReplaceLineEndings("\n");
        Assert.True(settled.IndexOf("SettleOwedSend(", StringComparison.Ordinal) > settled.IndexOf("CloseArea();", StringComparison.Ordinal), "The owed send is settled where nothing waits, after the area closes.");
        // Never a send under an AI assistant's request, a list or a notice.
        Assert.Contains("SettleOwedSend(_offerShown is null && Area.Current is null && !NoticeOpen && !RequestWaits)", settled, StringComparison.Ordinal);
        Assert.Contains("_questionWait.Arrives(_model.PendingQuestion, TypingAMessage, _settings.QuestionsWaitWhileTyping)", settled, StringComparison.Ordinal);
        // The interrupt's no is written by StreamAnswered and never marks the answer.
        Assert.DoesNotContain("AnswerWritten", answered, StringComparison.Ordinal);
    }

    /// <summary>
    /// Every end of the user's drops what is owed whether or not a question is still asked at that instant (the second
    /// reader's findings of 2026-12-19: the interrupt in the moment after the answer and before the settle sent the
    /// message right after he stopped Claude): the drop stands at the top of the method, in no condition, before what
    /// ends; a stop or a restart forgets it, so that no later run meets it. A take-back drops it only for the question
    /// shown, the one it was owed behind.
    /// </summary>
    [Theory]
    [InlineData("src/AxChatCloud/MainForm.Input.cs", "private void Interrupt()", "OwedKept();", "StreamInterrupt();")]
    [InlineData("src/AxChatCloud/MainForm.Stream.cs", "private void StreamEscape()", "OwedKept();", "StreamChoiceOver();")]
    [InlineData("src/AxChatCloud/MainForm.Stream.cs", "private void StreamChoose(ClaudeCodeSetting setting)", "OwedKept();", "model.Ask(choice.Question);")]
    [InlineData("src/AxChatCloud/MainForm.Process.cs", "protected override void StopProcess(bool terminateAtOnce = false)", "OwedForgotten();", "base.StopProcess(terminateAtOnce);")]
    [InlineData("src/AxChatCloud/MainForm.Process.cs", "private void ClaudeStarted()", "OwedForgotten();", "UpdateStatus();")]
    public void Every_end_of_the_users_drops_what_is_owed_in_no_condition(string file, string member, string drop, string before)
    {
        var text = SourceTexts.Member(file, member);
        // At the method's own indent (eight spaces): in no if, whatever is asked at that instant.
        var at = text.IndexOf("\n        " + drop + "\n", StringComparison.Ordinal);
        Assert.True(at >= 0, $"{member}: {drop} stands in no condition.");
        Assert.True(at < text.IndexOf(before, StringComparison.Ordinal), $"{member}: {drop} comes before {before}");
        Assert.Contains("OwedKept();", SourceTexts.Member("src/AxChatCloud/MainForm.Stream.cs", "private void StreamAskWithdrawn(string requestId)"), StringComparison.Ordinal);
    }

    /// <summary>
    /// The list of a question Claude asks holds its answers alone, so that an answer's number is its place (SPEC.md D33;
    /// the maintainer's decision of 2026-12-20): every list of the window reaches the area held, which makes its first
    /// Enter answer nothing (<c>ControlArea</c>, <c>ControlAreaKeyMessageTests</c>), and an answer the second Enter sent
    /// has the charged answer's sound in place of the sent sound, never both.
    /// </summary>
    [Fact]
    public void A_question_lists_its_answers_alone_held_and_a_charged_answer_plays_its_own_sound()
    {
        var list = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private void ShowQuestionList(").ReplaceLineEndings("\n");
        Assert.Contains("choose(several ? ticks.Select(i => options[i]).ToList() : [options[focused]]);", list, StringComparison.Ordinal);
        var area = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private void AreaList(");
        Assert.Contains("Area.ShowList(name, items, start, ticked, focus, hold: true,", area, StringComparison.Ordinal);
        Assert.Contains("if (sound && _settings.SoundOnBell && !Area.ChargedSending)", SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private void SendAnswer(string key, bool sound = true)"), StringComparison.Ordinal);
    }

    /// <summary>
    /// An AI assistant's request never outlives the run it was made in (SPEC.md FR-2.12; docs/axKit/mcp.md MC-7.3): every end
    /// of a run drops the request shown and those that wait, the one that waits behind the message being typed too
    /// (MC-7.3b).
    /// </summary>
    [Fact]
    public void Every_end_of_a_run_drops_the_offers_of_that_run()
    {
        Assert.Contains("ForgetOffers();", SourceTexts.Member("src/AxChatCloud/MainForm.Process.cs", "protected override void StopProcess(bool terminateAtOnce = false)"), StringComparison.Ordinal);
        var forget = SourceTexts.Member("src/AxChatCloud/MainForm.Mcp.cs", "private void ForgetOffers()");
        Assert.Contains("_offers.Clear();", forget, StringComparison.Ordinal);
        Assert.Contains("_offerShown = null;", forget, StringComparison.Ordinal);
        Assert.Contains("EndRequestWait(RequestWaitEnd.Stopped);", forget, StringComparison.Ordinal);
    }

    /// <summary>
    /// A message owed a send never goes while an AI assistant's request waits behind it unseen (docs/axKit/mcp.md
    /// MC-7.3b; the second reader's finding of 2026-12-20): sent, it would leave the request behind an empty field,
    /// where nothing shows it and every run through axKit Tools is refused. And the question asked before axHelp's
    /// conversation ends counts such a request as one not answered.
    /// </summary>
    [Fact]
    public void An_owed_message_is_kept_while_a_request_waits_behind_it()
    {
        var model = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud", "MainForm.Model.cs"));
        Assert.Contains("SettleOwedSend(_offerShown is null && Area.Current is null && !NoticeOpen && !RequestWaits);", model, StringComparison.Ordinal);
        Assert.Contains("var offer = _offerShown is not null || _offers.Count > 0 || RequestWaits;", SourceTexts.Member("src/AxChatCloud/MainForm.PutAway.cs", "private void EndRequested()"), StringComparison.Ordinal);
    }

    /// <summary>
    /// A new run of Claude Code starts with nothing owed and nothing the user's doing from the run before it (the
    /// comment in <c>ClaudeStarted</c>): otherwise a bell of the old run would say Done in the new one, and what the
    /// new Claude first asked would count as caused by an answer given to the old one.
    /// </summary>
    [Theory]
    [InlineData("_wait = null;")]
    [InlineData("_questionWait.End();")]
    [InlineData("OwedForgotten();")]
    [InlineData("_bellPending = false;")]
    [InlineData("_doneAwaitedSince = 0;")]
    [InlineData("_userActedAt = 0;")]
    [InlineData("_readyAnnounced = false;")]
    public void A_new_run_forgets_what_the_run_before_left(string reset)
    {
        Assert.Contains(reset, SourceTexts.Member("src/AxChatCloud/MainForm.Process.cs", "private void ClaudeStarted()"), StringComparison.Ordinal);
    }

    /// <summary>
    /// The name of a question Claude asks always holds its first line, the AI caution (root CLAUDE.md rule 11; AiCaution's
    /// Asked and PlanAsked are that line, StreamAskingTests): the limit that keeps a long plan from being read out whole
    /// stops before a later line, never before the caution. The name is made by the window (<c>QuestionName</c>), so its
    /// code is read here: the limit's break is passed over for the first line of a question with ClaudeAsks.
    /// </summary>
    [Fact]
    public void The_limit_of_a_questions_name_never_leaves_the_caution_out()
    {
        var name = SourceTexts.Member("src/AxChatCloud/MainForm.Area.cs", "private static string QuestionName(Question question, int limit = 1000)");
        var caution = name.IndexOf("var caution = question.ClaudeAsks;", StringComparison.Ordinal);
        var limit = name.IndexOf("if (name.Length + line.Length > limit && !caution)", StringComparison.Ordinal);
        var cleared = limit < 0 ? -1 : name.IndexOf("caution = false;", limit, StringComparison.Ordinal);
        Assert.True(caution >= 0 && limit > caution && cleared > limit && cleared < name.IndexOf(".Append(line)", StringComparison.Ordinal), "QuestionName passes the limit over for the caution, the first line of a question Claude asks, and for that line alone.");
    }
}

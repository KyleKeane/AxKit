namespace AxClaude.Tests;

/// <summary>
/// What the review of 2026-11-27 repaired in the window's own files where no pure code decides and no stand-in can
/// play it: held here by reading the source, the last resort. Each test says what the lines are for; a change that
/// moves them changes the test with it. What a script plays is not here (tests/scripts/axClaude/61 to 64).
///
/// What these tests are and are not (the second review of the same day asked that it be said): they look for text
/// in the window's source files, a line that must be there or a call that must be nowhere else. They run nothing of
/// the window, so they show that a line stands where it should and never that the window behaves. The behaviour
/// each of them guards is tested where it can be: the pure rules in <c>AnsweredWaitTests</c>, <c>StreamModelTests</c>
/// and the bundle's <c>KeyHoldTests</c> and <c>ControlAreaHoldTests</c>, the window on the stand-in by the scripts.
/// </summary>
public sealed partial class WindowLastResortTests
{
    /// <summary>The body of a method of one of the window's files, from its first line to the line that closes it.</summary>
    private static string Body(string file, string firstLine)
    {
        var lines = File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxClaude", file));
        var start = Array.FindIndex(lines, line => line.Contains(firstLine, StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no line with: {firstLine}");
        var indent = lines[start].Length - lines[start].TrimStart().Length;
        var end = Array.FindIndex(lines, start + 1, line => line.Length == indent + 1 && line.TrimStart() == "}");
        Assert.True(end > start, $"{file}: the end of {firstLine} was not found");
        return string.Join("\n", lines[start..(end + 1)]);
    }

    /// <summary>
    /// The questions' pipe asks nothing of who connected (stream-mode.md SM-7.3; the maintainer's decision of
    /// 2026-12-02, bundle AX-11.13): the pipe's access list keeps other Windows accounts out, and no program-file
    /// check or secret stands between axKit's own processes. A question is the user's to answer.
    /// </summary>
    [Fact]
    public void The_questions_pipe_asks_no_proof_of_the_program_that_connects()
    {
        var take = Body("MainForm.Stream.cs", "private void Take(NamedPipeServerStream pipe)");
        Assert.Contains("HookFrame.Read(", take, StringComparison.Ordinal);
        Assert.DoesNotContain("ThisProgram", take, StringComparison.Ordinal);
        Assert.DoesNotContain("ClientOf", take, StringComparison.Ordinal);
        var stream = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxClaude", "MainForm.Stream.cs"));
        Assert.Contains("PipeOptions.Asynchronous, BufferBytes, BufferBytes, UserPipe.Security());", stream, StringComparison.Ordinal);
    }

    /// <summary>A new run of Claude Code starts with nothing owed and nothing the user's doing from the run before it.</summary>
    [Theory]
    [InlineData("_wait = null;")]
    [InlineData("_bellPending = false;")]
    [InlineData("_bellNoMarks = false;")]
    [InlineData("_doneAwaitedSince = 0;")]
    [InlineData("_userActedAt = 0;")]
    [InlineData("_readyAnnounced = false;")]
    public void A_new_run_forgets_what_the_run_before_left(string reset)
    {
        Assert.Contains(reset, Body("MainForm.Process.cs", "private void ClaudeStarted()"), StringComparison.Ordinal);
    }

    /// <summary>Every end of a run drops what an AI tool offered in it (FR-2.12): the offer shown and those that wait.</summary>
    [Fact]
    public void Every_end_of_a_run_drops_the_offers_of_that_run()
    {
        Assert.Contains("ForgetOffers();", Body("MainForm.Process.cs", "protected override void StopProcess(bool terminateAtOnce = false)"), StringComparison.Ordinal);
        var forget = Body("MainForm.Mcp.cs", "private void ForgetOffers()");
        Assert.Contains("_offers.Clear();", forget, StringComparison.Ordinal);
        Assert.Contains("_offerShown = null;", forget, StringComparison.Ordinal);
    }

    /// <summary>The way back to the screen starts the window again as the window it is (stream-mode.md SM-9.3): by the arguments a restart is made of, for the other source.</summary>
    [Fact]
    public void The_way_back_to_the_screen_starts_the_same_window_again()
    {
        var reopen = Body("MainForm.Stream.cs", "private void ReopenWithScreen()");
        Assert.Contains("RestartArguments(folder, messageSent: false)", reopen, StringComparison.Ordinal);
        Assert.Contains("Source = AppSettings.SourceScreen", reopen, StringComparison.Ordinal);
    }

    /// <summary>The window's source files, each with its name and its text.</summary>
    private static IEnumerable<(string Name, string Text)> WindowFiles() =>
        Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxClaude"), "*.cs").Select(file => (Path.GetFileName(file), File.ReadAllText(file)));

    /// <summary>
    /// Every list and field of the control area is held and bound to what it was shown for (stream-mode.md SM-7.4,
    /// SPEC.md D33; the pure parts are <c>StreamModel.StillAsks</c> and <c>AnsweredWait.Unheard</c>, each with its
    /// tests). The window has one method that puts a list there and one that puts a field (<c>AreaList</c>,
    /// <c>AreaField</c>), which hold it and wrap Enter, Escape and a key of the list's own in the caller's check; so
    /// what is held here is that no other line of the window calls the area's own methods. Until the second review of
    /// 2026-11-27 this test counted the checks in two methods, and the screens' lists had none.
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

        var body = Body("MainForm.Area.cs", method);
        Assert.Contains(call, body, StringComparison.Ordinal);
        Assert.Contains("hold: true", body, StringComparison.Ordinal);
        // Enter and Escape, and for a list a key of its own: each behind the caller's check.
        Assert.Equal(call.Contains("List", StringComparison.Ordinal) ? 3 : 2, body.Split("if (still())").Length - 1);
    }

    /// <summary>
    /// The keys that reach Claude Code's screen from outside the area ask first whether what waits there has been put
    /// to the user (SPEC.md D33, <c>AnsweredWait.Unheard</c>): the message field's Enter, and Claude Code's own mode
    /// key, which approves a plan.
    /// </summary>
    [Theory]
    [InlineData("MainForm.Input.cs", "private void SendInput()", "FieldWaitsForQuestion(")]
    [InlineData("MainForm.Input.cs", "private bool FieldWaitsForQuestion(bool typed)", "WaitsUnheard")]
    [InlineData("MainForm.Input.cs", "private void NextPermissionMode()", "WaitsUnheard")]
    [InlineData("MainForm.Input.cs", "private void NextPermissionMode()", "if (_model.PromptPending)")]
    [InlineData("MainForm.Input.cs", "private bool KeyMayGoToClaude()", "WaitsUnheard")]
    [InlineData("MainForm.Area.cs", "private bool StillAsked(int asked, string signature)", "AnsweredWait.StillWaits(signature, WaitSignature, _wait?.Signature, _wait?.Stale ?? false)")]
    [InlineData("MainForm.Area.cs", "private bool ScreenStillShown(string signature)", "AnsweredWait.StillWaits(signature, WaitSignature, _wait?.Signature, _wait?.Stale ?? false)")]
    public void A_key_for_Claude_Codes_screen_asks_whether_what_waits_was_put_to_the_user(string file, string method, string check)
    {
        Assert.Contains(check, Body(file, method), StringComparison.Ordinal);
    }

    /// <summary>
    /// Every line an AI tool offered that the window queues carries how it is written out when it is given back: as the
    /// question showed it, under the AI caution's words (SPEC.md D33; the seventh review of 2026-11-27, K5; root rule
    /// 11). Until then it was written raw, in axKit's voice. Every <c>QueueWrites</c> of the offers' file names its
    /// <c>shown</c>, and the words come from <c>AiCaution</c> and <c>McpOffer.Shown</c>.
    /// </summary>
    [Theory]
    [InlineData("private void SendOffered(Offer offer)", "AiCaution.LineNotSent(")]
    [InlineData("private void AskConcern(Offer offer)", "AiCaution.LineNotSent(")]
    public void An_offered_line_given_back_is_written_under_the_AI_caution(string method, string words)
    {
        var body = Body("MainForm.Mcp.cs", method);
        var queued = body.IndexOf("QueueWrites(", StringComparison.Ordinal);
        Assert.True(queued >= 0, $"{method} queues its line");
        var shown = body.IndexOf("shown: $\"{" + words, queued, StringComparison.Ordinal);
        Assert.True(shown > queued && body.IndexOf("McpOffer.Shown(line)", shown, StringComparison.Ordinal) > shown, $"{method}: the line given back is written as {words} and McpOffer.Shown make it");
        var mcp = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxClaude", "MainForm.Mcp.cs"));
        Assert.Equal(2, mcp.Split("QueueWrites(").Length - 1);
    }

    /// <summary>
    /// An interrupt ends the user's act at once (SPEC.md D33): the keys of an answer still being typed out were
    /// dropped, and the settle must not wait for them. And every message typed to Claude Code's prompt empties a
    /// message the interrupt put back there first, in the one place every message passes (FR-2.3a).
    /// </summary>
    [Fact]
    public void An_interrupt_ends_the_users_act_and_every_message_empties_a_restored_one_first()
    {
        var interrupt = Body("MainForm.Input.cs", "private void Interrupt()");
        var dropped = interrupt.IndexOf("InterruptWrites();", StringComparison.Ordinal);
        Assert.Contains("ClearWrites();", Body("MainForm.Input.cs", "private void InterruptWrites(GivenBack why = GivenBack.Interrupted)"), StringComparison.Ordinal);
        var stamped = interrupt.IndexOf("UserActedNow();", StringComparison.Ordinal);
        Assert.True(dropped >= 0 && stamped > dropped, "Interrupt stamps the user's act as ending now, after the queued keys were dropped");
        Assert.Contains("Area.Hold(UserActionMs);", interrupt, StringComparison.Ordinal);

        var queue = Body("MainForm.Input.cs", "private void QueueWrites(string text, bool fromField = false, Action? sent = null, string? shown = null)");
        var cleared = queue.IndexOf("ClearRestoredMessage(flight.Goes);", StringComparison.Ordinal);
        var typed = queue.IndexOf("Enqueue(", StringComparison.Ordinal);
        Assert.True(cleared >= 0 && typed > cleared, "QueueWrites empties a restored message before it types the next one");
        var elsewhere = WindowFiles().Where(file => file.Text.Split("ClearRestoredMessage(flight.Goes);").Length - 1 > (file.Name == "MainForm.Input.cs" ? 1 : 0)).Select(file => file.Name);
        Assert.Empty(elsewhere);
    }

    /// <summary>
    /// The eighth review of 2026-11-28 (M-A, L1): a message whose Enter went is never given back, whatever drops the
    /// queue (a check over, the interrupt, a stop, a check that failed). The one place that gives back takes only the
    /// messages whose Enter had not gone, and nothing else in the window takes a message back from the conversation.
    /// </summary>
    [Fact]
    public void Only_a_message_whose_Enter_had_not_gone_is_given_back()
    {
        var dropped = Body("MainForm.Input.cs", "protected override void WritesDropped(bool failed)");
        var chosen = dropped.IndexOf("var (entered, dropped) = MessageFlight.ByEnter(_unsent);", StringComparison.Ordinal);
        var given = dropped.IndexOf("GiveBack(dropped, why)", StringComparison.Ordinal);
        Assert.True(chosen >= 0 && given > chosen, "WritesDropped gives back the messages whose Enter had not gone, and no other");
        Assert.Contains("_model.TakeBackAll([.. dropped.Select(one => one.Text)]);", Body("MainForm.Input.cs", "private string? GiveBack(List<MessageFlight> dropped, GivenBack why)"), StringComparison.Ordinal);
        Assert.Single(WindowFiles().SelectMany(file => file.Text.Split('\n')), line => line.Contains("GiveBack(dropped, why)", StringComparison.Ordinal));
        var elsewhere = WindowFiles().Where(file => file.Text.Split("_model.TakeBack").Length - 1 > (file.Name == "MainForm.Input.cs" ? 1 : 0)).Select(file => file.Name);
        Assert.Empty(elsewhere);
    }

    /// <summary>
    /// The ninth review of 2026-11-29 (H1, the class check): every place that ends a flight goes through the one
    /// decision. A flight leaves <c>_unsent</c> in two methods alone, the checks' (at its end) and the drop's (cut
    /// short), and each hands the message whose Enter went to <c>FlightEnded</c>, which reads its end off the last
    /// frame (<c>MessageFlight.CutShort</c>). Until then the drop removed a flight whose Enter went and said nothing
    /// of a draft it left. The message an interrupt's restored row is emptied of is set only where a flight was seen
    /// taken, and a draft said as left takes it away; the words of a draft left and of a stop carry the AI's line as
    /// it was shown (H2).
    /// </summary>
    [Fact]
    public void Every_end_of_a_flight_goes_through_the_one_decision()
    {
        var removals = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => !line.Line.StartsWith("//", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(line.Line, @"_unsent\.(Remove|RemoveAt|RemoveAll|Clear)\("))
            .Select(line => $"{line.Name}:{line.Number}")
            .ToList();
        Assert.True(removals.Count == 2, $"a flight leaves _unsent in {removals.Count} places ({string.Join(", ", removals)}): only in MessageChecks and WritesDropped");

        var checks = Body("MainForm.Input.cs", "private Func<WriteCheck> MessageChecks(MessageFlight flight, Func<WriteCheck> check, Action sent)");
        var removed = checks.IndexOf("_unsent.Remove(flight);", StringComparison.Ordinal);
        Assert.True(removed >= 0 && checks.IndexOf("FlightEnded(flight, ", removed, StringComparison.Ordinal) > removed, "MessageChecks hands a flight that is over to FlightEnded");
        Assert.Contains("var step = flight.Ask(check);", checks, StringComparison.Ordinal);
        Assert.Contains("if (step.Ended)", checks, StringComparison.Ordinal);

        var dropped = Body("MainForm.Input.cs", "protected override void WritesDropped(bool failed)");
        var entered = dropped.IndexOf("var (entered, dropped) = MessageFlight.ByEnter(_unsent);", StringComparison.Ordinal);
        var cleared = dropped.IndexOf("_unsent.Clear();", StringComparison.Ordinal);
        var decided = dropped.IndexOf("FlightEnded(flight, why)", StringComparison.Ordinal);
        Assert.True(entered >= 0 && cleared > entered && decided > cleared, "WritesDropped cuts every flight whose Enter went through FlightEnded");
        Assert.Contains("_emptyEntersWaiting", dropped, StringComparison.Ordinal);
        Assert.Contains("_emptyEntersWaiting++;", Body("MainForm.Input.cs", "private void EmptyFieldEnter()"), StringComparison.Ordinal);

        // The one decision: CutShort's end and Decide's both go to Settled, the window's one switch over FlightEnd.
        Assert.Contains("Settled(flight, flight.CutShort(why))", Body("MainForm.Input.cs", "private string? FlightEnded(MessageFlight flight, GivenBack why)"), StringComparison.Ordinal);
        Assert.Contains("Settled(marked, end)", Body("MainForm.Input.cs", "private void WatchDraftAfterEnter()"), StringComparison.Ordinal);
        var switches = WindowFiles().Sum(file => file.Text.Split("case FlightEnd.").Length - 1);
        var settled = Body("MainForm.Input.cs", "private string? Settled(MessageFlight flight, FlightEnd end)");
        Assert.Equal(switches, settled.Split("case FlightEnd.").Length - 1);
        // Every word about a flight is Core's (the tenth review of 2026-11-29): the window writes none of its own.
        Assert.Contains("flight.DraftLeftWords(fieldEmpty: Input.TextLength == 0)", Body("MainForm.Input.cs", "private string SayDraftLeft(MessageFlight flight)"), StringComparison.Ordinal);
        Assert.Contains("flight.StoppedLine()", Body("MainForm.Input.cs", "private void WriteOutOnStop(MessageFlight flight)"), StringComparison.Ordinal);
        Assert.Contains("flight.FailedWords()", dropped, StringComparison.Ordinal);
        // The eleventh review of 2026-11-30 (L4): every flight word, not only "had not taken"; the closing question's
        // sentence of a message on its way is Core's too.
        // The twelfth (L4): the words of a message given back too, and no word naming what Claude Code did with a
        // message stands in a string of the window's (a log line's fixed words aside, which nobody hears).
        string[] flightWords =
        [
            "after your Enter", "had not taken", "has not taken", "on its way to Claude", "prompt row shows", "prompt row still shows",
            "after the interrupt", "saw it take", "seen Claude Code take", "it may be lost", "Ctrl+C clears", "what became of the message",
            "last showed", "when axClaude looked", "Not sent: you interrupted", "Not sent: Claude stopped", "Not sent: your", "Not sent yet: Claude's prompt row",
            "Not sent: Claude's prompt row", "came before the Enter", "before the Enter of", "message was given back", "not typed either",
        ];
        string[] acts = [" taken", " took", " kept", "put back"];
        var worded = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => !line.Line.StartsWith("//", StringComparison.Ordinal) && !line.Line.StartsWith("///", StringComparison.Ordinal)
                && (flightWords.Any(words => line.Line.Contains(words, StringComparison.Ordinal))
                    || !line.Line.StartsWith("Log.", StringComparison.Ordinal) && SourceTexts.StringLiterals(line.Line).Any(text => acts.Any(act => text.Contains(act, StringComparison.Ordinal)))))
            .Select(line => $"{line.Name}:{line.Number}")
            .ToList();
        Assert.True(worded.Count == 0, $"words about a flight in the window's code: {string.Join(", ", worded)}");
        Assert.Contains("MessageFlight.OnItsWay(_unsent[0])", Body("MainForm.cs", "protected override ConsoleQuestion? ClosingQuestion()"), StringComparison.Ordinal);

        // FR-2.3a's message is only one seen taken (Core's Restorable), and none while an end waits on a later frame (L1).
        var setters = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => line.Line.StartsWith("_lastMessage = ", StringComparison.Ordinal))
            .Select(line => line.Line)
            .ToList();
        Assert.Equal(["_lastMessage = flight.Restorable;", "_lastMessage = null;", "_lastMessage = null;"], setters);
        Assert.Contains("case FlightEnd.Asked or FlightEnd.Interrupted or FlightEnd.Unseen:", settled, StringComparison.Ordinal);
    }

    /// <summary>
    /// L4 of the twelfth review of 2026-11-30 (the class check): every decision over a flight is Core's. The window
    /// reads none of a flight's state (whether its first write or its Enter went, whether it is over, how it ended,
    /// whether its end waits, whether it was seen taken, whether it went into a question, whether it hides a
    /// character) and asks no condition over it: it calls <c>MessageFlight</c> and acts on what that returns (its
    /// step, its turn, its end in the one switch). Until that review the window asked who was ahead of an empty
    /// field's Enter, which key cuts a flight, what the row's emptying waits for, and what each check changed, itself.
    /// </summary>
    [Fact]
    public void The_window_holds_no_condition_over_a_flights_state()
    {
        var state = new System.Text.RegularExpressions.Regex(@"(?<!FlowCharge|AppMessage|EmptyEnterTurn)\.(Typed|Entered|EnteredAgain|Undecided|SeenTaken|IntoQuestion|Hides|End|Done)\b(?!\()|\{\s*(Typed|Entered|EnteredAgain|Undecided|SeenTaken|IntoQuestion|Hides|End|Done)\s*:");
        var found = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => !line.Line.StartsWith("//", StringComparison.Ordinal) && state.IsMatch(line.Line))
            .Select(line => $"{line.Name}:{line.Number}: {line.Line}")
            .ToList();
        Assert.True(found.Count == 0, $"the window reads a flight's state: {string.Join(" | ", found)}");
        Assert.Matches(state, "if (!done && flight.Done)");
        Assert.Matches(state, "_mark is { Undecided: true }");
        Assert.Matches(state, "_unsent.Any(one => one.Entered)");
        Assert.DoesNotMatch(state, "FlowDecides(FlowCharge.Done)");
        Assert.DoesNotMatch(state, "host.End(StreamEndGraceMs);");
        Assert.DoesNotMatch(state, "case EmptyEnterTurn.Undecided:");
    }

    /// <summary>
    /// FR-2.3a after the eleventh review of 2026-11-30 (the class check): the silent Ctrl+U is written to Claude Code's
    /// row in one method alone, which empties the row only of a message given back before its Enter, of the last one
    /// seen taken, or of the interrupted one once it is seen taken; and the two writes that go by what the row shows of
    /// an earlier message wait while that message's end is undecided (L1).
    /// </summary>
    [Fact]
    public void Only_the_restored_message_is_ever_emptied_from_the_row()
    {
        var ctrlU = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => !line.Line.StartsWith("//", StringComparison.Ordinal) && line.Line.Contains("ClaudeCodeKeys.CtrlU", StringComparison.Ordinal))
            .Select(line => $"{line.Name}:{line.Number}")
            .ToList();
        var clear = Body("MainForm.Input.cs", "private void ClearRestoredMessage(Func<bool> messageGoes)");
        Assert.True(ctrlU.Count == 1 && clear.Contains("Enqueue(ClaudeCodeKeys.CtrlU, 30, Clear);", StringComparison.Ordinal), $"Ctrl+U is written in {ctrlU.Count} places ({string.Join(", ", ctrlU)}): only in ClearRestoredMessage");
        Assert.Contains("var known = given ?? (interrupted ? _lastMessage : null);", clear, StringComparison.Ordinal);
        // What it waits for and what it empties are Core's (the twelfth review of 2026-11-30, L4).
        Assert.Contains("var waiting = MessageFlight.ClearWaitsOn(given, interrupted, _mark);", clear, StringComparison.Ordinal);
        Assert.Contains("MessageFlight.ClearCheck(known, waiting, _mark, now - firstAsked, messageGoes(), _model)", clear, StringComparison.Ordinal);
        Assert.Contains("MessageFlight.EmptyEnterAt(askedThen, waitedFor, _model, WaitIdentity(), _mark, ahead, now - firstAsked)", Body("MainForm.Input.cs", "private void EmptyFieldEnter()"), StringComparison.Ordinal);
        var given = WindowFiles().SelectMany(file => file.Text.Split('\n')).Count(line => line.Trim().StartsWith("_rowHoldsUnsent = MessageFlight.RowMayHold(dropped)", StringComparison.Ordinal));
        Assert.Equal(1, given);
    }

    /// <summary>
    /// L7 of the tenth review (2026-11-29): the drop gives back and writes out the messages whose Enter had not gone
    /// first, and only then decides a flight whose Enter went, inside a catch that writes the message out whole when
    /// the decision throws, so that a throw loses nothing. Until then the flight was decided first, outside any catch,
    /// and a throw there left the messages behind it neither given back nor written out.
    /// </summary>
    [Fact]
    public void The_drop_gives_back_first_and_a_throw_in_a_decision_writes_the_message_out()
    {
        var dropped = Body("MainForm.Input.cs", "protected override void WritesDropped(bool failed)");
        var given = dropped.IndexOf("GiveBack(dropped, why)", StringComparison.Ordinal);
        var tried = dropped.IndexOf("try", given < 0 ? 0 : given, StringComparison.Ordinal);
        var decided = dropped.IndexOf("FlightEnded(flight, why)", StringComparison.Ordinal);
        var caught = dropped.IndexOf("catch (Exception e) when (e is not OutOfMemoryException)", StringComparison.Ordinal);
        var written = dropped.IndexOf("WriteOut(flight.UndecidedLine());", StringComparison.Ordinal);
        Assert.True(given >= 0 && tried > given && decided > tried && caught > decided && written > caught, "WritesDropped gives back first, then decides inside a catch that writes the message out");
    }

    /// <summary>
    /// M3 of the tenth review (2026-11-29): a line written out on a stop survives every later stop until something is
    /// sent in the new run. The list is emptied in one place, where a message is queued, and never where Claude stops,
    /// and a restart that empties the conversation writes every line of it again. Until then the next stop emptied it,
    /// and a stop, then New session, lost the line the stop had written.
    /// </summary>
    [Fact]
    public void A_line_written_out_on_a_stop_survives_every_later_stop()
    {
        var clears = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => !line.Line.StartsWith("//", StringComparison.Ordinal) && line.Line.Contains("_givenBackOnStop.Clear()", StringComparison.Ordinal))
            .Select(line => $"{line.Name}:{line.Number}")
            .ToList();
        Assert.True(clears.Count == 1, $"the lines written out on a stop are emptied in {clears.Count} places ({string.Join(", ", clears)}): only in QueueWrites");
        Assert.Contains("_givenBackOnStop.Clear();", Body("MainForm.Input.cs", "private void QueueWrites(string text, bool fromField = false, Action? sent = null, string? shown = null)"), StringComparison.Ordinal);
        var relaunch = Body("MainForm.Process.cs", "private void Relaunch(string systemLine, bool clearConversation = false)");
        var emptied = relaunch.IndexOf("_model.Clear();", StringComparison.Ordinal);
        var again = relaunch.IndexOf("foreach (var kept in _givenBackOnStop)", StringComparison.Ordinal);
        Assert.True(emptied >= 0 && again > emptied, "a restart that empties the conversation writes the kept lines again");
    }

    /// <summary>
    /// M4 of the tenth review (2026-11-29): Ctrl+C or Escape from the Send key menu during a flight whose Enter went
    /// cuts the flight as the interrupt does, before the key is written, so that a draft is said first. The eleventh
    /// review of 2026-11-30 (M4): no frame is ended there (it cut one in the middle of Claude Code's drawing), Ctrl+C
    /// cuts as the key that clears the row, and nothing in the window ends a frame of Claude Code's but the quiet rule
    /// and the progress rows' option.
    /// </summary>
    [Fact]
    public void A_key_that_clears_the_row_interrupts_a_flight_first()
    {
        var send = Body("MainForm.Input.cs", "private void SendKey(string key)");
        var cut = send.IndexOf("InterruptWrites(why);", StringComparison.Ordinal);
        var written = send.IndexOf("Write(key, still: null);", StringComparison.Ordinal);
        Assert.True(cut >= 0 && written > cut, "SendKey cuts a flight whose Enter went before the key is written");
        Assert.DoesNotContain("EndFrame()", send, StringComparison.Ordinal);
        // Which key cuts, and which sets the flag of an interrupt, are Core's (the twelfth review of 2026-11-30, L2, L4).
        Assert.Contains("var cut = MessageFlight.CutByKey(key, _unsent);", send, StringComparison.Ordinal);
        Assert.Contains("_interruptedSinceSend |= MessageFlight.KeyInterrupts(key);", send, StringComparison.Ordinal);
        var ends = WindowFiles().SelectMany(file => file.Text.Split('\n').Select((line, index) => (file.Name, Line: line.Trim(), Number: index + 1)))
            .Where(line => !line.Line.StartsWith("//", StringComparison.Ordinal) && line.Line.Contains("_model.EndFrame()", StringComparison.Ordinal))
            .Select(line => line.Name)
            .ToList();
        Assert.Equal(["MainForm.Background.cs"], ends);
    }

    /// <summary>
    /// Every place of the window that writes to Claude Code's console, by its method, with how many writes it makes
    /// and what stands between a key of the user's and a question that has not been heard, or is held (SPEC.md D33,
    /// "No key goes to a question but through its list"; the third review of 2026-11-27, which found the mode key
    /// answering a question inside its hold). A write is a call of <c>Write</c>, <c>Enqueue</c>,
    /// <c>QueueWrites</c> or <c>TypeAnswer</c>. The last column is a text the method's body must hold: the check it
    /// asks first, or the bound it gives its writes. A write in a method that is not listed here fails the test
    /// below: it is then added with its check, or with the reason it needs none.
    /// </summary>
    public static TheoryData<string, string, int, string> ConsoleWrites() => new()
    {
        // The message field's Enter: not while what waits was not put to the user; with the list on, the field is hidden while Claude asks.
        { "MainForm.Input.cs", "private void SendInput()", 1, "if (FieldWaitsForQuestion(text.Length > 0))" },
        // The empty field's Enter (the fifth review of 2026-11-27): bound to the question it was pressed for, or only
        // while the frame shows a draft on Claude Code's prompt row and nothing is asked, asked again as it goes.
        // Its turn is Core's (MessageFlight.EmptyEnterAt; the twelfth review of 2026-11-30, L4), and it goes only on EmptyEnterTurn.Goes.
        { "MainForm.Input.cs", "private void EmptyFieldEnter()", 1, "MessageFlight.EmptyEnterAt(askedThen, waitedFor, _model, WaitIdentity(), _mark, ahead, now - firstAsked)" },
        // A message's writes, each bound: over when Claude Code has begun to ask since it was queued; its first only onto a bare row, its Enter only on a
        // positive check, the message on Claude Code's prompt row (QueuedWrite.MessageEnter), not yet while it waits; the Enter again and the wait until it is taken (the sixth review of 2026-11-27, F1). The row emptied only while it holds exactly the message given back.
        { "MainForm.Input.cs", "private void QueueWrites(string text, bool fromField = false, Action? sent = null, string? shown = null)", 1, "Enqueue(write, delay, MessageChecks(flight, check, () =>" },
        { "MainForm.Input.cs", "private void ClearRestoredMessage(Func<bool> messageGoes)", 2, "Enqueue(ClaudeCodeKeys.CtrlU, 30, Clear);" },
        { "MainForm.Input.cs", "private void SendNow()", 2, "if (!KeyMayGoToClaude())" },
        // The stop key: the one command that sends a key whatever Claude Code asks; its Escape is a no, never a yes.
        { "MainForm.Input.cs", "private void Interrupt()", 1, "Write(ClaudeCodeKeys.Escape, still: null);" },
        { "MainForm.Input.cs", "private void NextPermissionMode()", 1, "if (_model.PromptPending)" },
        { "MainForm.Input.cs", "private void SendKey(string key)", 1, "if (!KeyMayGoToClaude())" },
        // The area's own: every list and field is held and bound (AreaList, AreaField; the test above), and what it sends is typed bound to what waits.
        { "MainForm.Area.cs", "private bool ShowClaudeQuestion(Question question)", 1, "TypeAnswer(dismiss, enter: false);" },
        { "MainForm.Area.cs", "private void ShowEditedRow(ClaudeScreen screen, string text)", 1, "() => ScreenStillShown(shownFor)" },
        { "MainForm.Area.cs", "private void ShowSearchField(ClaudeScreen screen, string text)", 1, "() => ScreenStillShown(shownFor)" },
        { "MainForm.Area.cs", "private void SendScreenKey(string key)", 1, "ScreenKeySent();" },
        { "MainForm.Area.cs", "private void SendEscape()", 1, "MarkWaitAnswered();" },
        { "MainForm.Area.cs", "private void SendAnswer(string key, bool sound = true, bool? keyOnly = null)", 1, "typing = TypeAnswer(" },
        { "MainForm.Area.cs", "private int TypeAnswer(string key, bool enter = true)", 2, "var still = AnswerStill();" },
        // The app's own /feedback for a draft, and its answers to the list of drafts: only while Claude is idle, or to the list it reads.
        { "MainForm.Area.cs", "private void OpenFeedbackDrafts()", 1, "if (!ClaudeIdle" },
        { "MainForm.Area.cs", "private bool AnswerDraftsList(Question question)", 2, "question.Title != FeedbackDraftWatch.ListTitle" },
        { "MainForm.ClaudeCodeSettings.cs", "private void SendClaudeCodeCommand(ClaudeCodeSetting setting)", 1, "if (!ClaudeIdle)" },
        // An offered command's line and a concern's line: their callers send only while Claude is idle (AnswerOffer, AskConcern).
        { "MainForm.Mcp.cs", "private void AskConcern(Offer offer)", 1, "if (!ClaudeIdle)" },
        { "MainForm.Mcp.cs", "private void SendOffered(Offer offer)", 1, "QueueWrites(line, sent: () =>" },
        // Over the stream a chosen value goes as its slash command; nothing is typed there (QueueWrites writes one line).
        { "MainForm.Stream.cs", "private void StreamAnswer(string given)", 1, "StreamChoiceOver();" },
        // The detailed view's guard: the key goes only to close the view when it is open, which shows no question's rows.
        { "MainForm.cs", "protected override bool ProcessConsoleKey(Keys keyData)", 1, "if (_model.TranscriptViewOpen)" },
    };

    /// <summary>
    /// A call of one of the four, bare or through <c>this.</c> or <c>base.</c> (the fourth review of 2026-11-27, L3:
    /// those two passed the pattern, and so did a call on a line that began with "private" or "public", an
    /// expression-bodied member). Since then the compiler holds the rest: <c>ConsoleForm.Write</c> and
    /// <c>Enqueue</c> take the check as a required argument, so a write with none says <c>still: null</c> where it
    /// stands; this table says why that is right for each method, and that nothing writes outside it.
    /// </summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"(?:(?<![\w.])|(?<=\b(?:this|base)\.))(?:Write|Enqueue|QueueWrites|TypeAnswer)\(")]
    private static partial System.Text.RegularExpressions.Regex ConsoleWrite();

    /// <summary>A definition of one of the four, which is no write.</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"\b(?:void|int)\s+(?:Write|Enqueue|QueueWrites|TypeAnswer)\(")]
    private static partial System.Text.RegularExpressions.Regex WriteDefinition();

    /// <summary>The lines of a text that write to the console: a call of one of the four, outside a comment and outside the four's own definitions.</summary>
    private static int WritesIn(string text) => text.Split('\n').Select(line => line.Trim())
        .Count(line => !line.StartsWith("//", StringComparison.Ordinal) && !WriteDefinition().IsMatch(line) && ConsoleWrite().IsMatch(line));

    /// <summary>The pattern finds the ways around it that it missed until the fourth review of 2026-11-27.</summary>
    [Theory]
    [InlineData("Write(key, still: null);", 1)]
    [InlineData("this.Write(key, still: null);", 1)]
    [InlineData("base.Enqueue(key, 30, still: null);", 1)]
    [InlineData("private void Go() => Write(key, still: null);", 1)]
    [InlineData("public void X() => QueueWrites(line);", 1)]
    [InlineData("private void QueueWrites(string text, bool fromField = false)", 0)]
    [InlineData("private int TypeAnswer(string key, bool enter = true)", 0)]
    [InlineData("writer.Write(bytes);", 0)]
    [InlineData("// Write(key);", 0)]
    public void The_pattern_of_a_console_write_finds_every_call(string line, int writes)
    {
        Assert.Equal(writes, WritesIn(line));
    }

    [Theory]
    [MemberData(nameof(ConsoleWrites))]
    public void A_method_that_writes_to_the_console_asks_or_binds_first(string file, string method, int writes, string check)
    {
        var body = Body(file, method);
        Assert.Contains(check, body, StringComparison.Ordinal);
        Assert.Equal(writes, WritesIn(body));
    }

    /// <summary>No write to the console stands outside the methods of the table: each file's count is the sum of its methods'.</summary>
    [Fact]
    public void Every_write_to_the_console_is_in_a_method_of_the_table()
    {
        var listed = ConsoleWrites().GroupBy(row => (string)row[0]).ToDictionary(group => group.Key, group => group.Sum(row => (int)row[2]));
        foreach (var (name, text) in WindowFiles())
        {
            var writes = WritesIn(text);
            Assert.True(writes == listed.GetValueOrDefault(name), $"{name} writes to the console in {writes} places, and the table of ConsoleWrites lists {listed.GetValueOrDefault(name)}: a new write is listed with the check it asks first.");
        }
    }
}

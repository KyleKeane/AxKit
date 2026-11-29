using System.Text;
using AxClaude.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxClaude;

internal sealed partial class MainForm
{
    // ---- what the session model reports (FR-7): the console window has synced the view, the status bar and the music first ----

    protected override void OnTranscriptChanged()
    {
        // One pass over the transcript for the tick (FR-7.8) and the spoken reply and tool calls (FR-7.4). Nothing is
        // spoken before Claude is ready in this run: what it prints until then is the replayed conversation, there for
        // reading. The chimes hang on the send, the first reply line and the bell (FR-7.3), never on the working status.
        // Whether the last line is final is still asked of the screen here, and of the core everywhere else
        // (ClaudeWorks): the core learns of this frame only below, from this very pass, so in a run without marks its
        // word is the frame before's, and a reply's row drawn with the first working frame was spoken while Claude
        // worked (script 27). Reply speech is the window's own until it goes through the core's gate (WP-A18).
        var arrival = _arrivals.Update(_model.Lines, _model.Working, _readyAnnounced ? _settings.ReplySpeech : ReplySpeechMode.None, _readyAnnounced && _settings.SpeakToolCalls);
        // Claude draws a question's rows before its prompt row, so reply speech waits a moment (_speechHold) and goes
        // only when Claude has not turned out to be waiting; once it has, everything that waits is dropped below: a
        // question stops all other speech and reads itself (D33, the user's rule of 2026-10-23). For a few hours that
        // day the lines before the question were spoken, and in a set of questions they were Claude's record of the
        // question just answered and its answer, read before the next question.
        // The frame's lines are held before the core hears of the frame (FR-7.2a): the core can decide Done on this
        // very frame, when the turn's end was confirmed before its last rows were drawn (the stop event comes before
        // the end mark), and Done speaks what is held right after its word. Held after the core, they missed that Done
        // and went alone a moment later (found 2026-11-26 replaying Haiku's reply of a second, drawn in the frame
        // after the bell, with the stop event first; the fixture silent-words-claude2.1.332, DoneWithReplyTests).
        if (arrival.Speech is not null)
        {
            _heldLines.AddRange(arrival.SpokenLines);
            _speechHold.Stop();
            _speechHold.Start();
        }

        // The same pass is the core's input (MainForm.Flow.cs). Of what follows here the core decides whether Claude
        // works (ClaudeWorks) and when Done is said (OnFrameSettled says where the settle still says it); the speech
        // it computes beside this code, which still acts.
        FlowFrame(arrival);
        if (_settings.ClickOnNewLine)
        {
            // A frame that brings a tool call gets the tool tick in place of the line's (FR-7.8).
            if (arrival.ToolCall)
            {
                EventDoor.Raise(EventKind.ToolCall);
            }
            else if (arrival.NewLine)
            {
                EventDoor.Raise(EventKind.Line);
            }
        }

        // A question shown drops what is held (D33, above).
        if (QuestionShown && _heldLines.Count > 0)
        {
            _speechHold.Stop();
            _heldLines.Clear();
        }

        // What Claude waits on is acted on once the screen has settled for the attention timer (OnFrameSettled):
        // shown in the control area, and the message field put back when it went away, since Claude redraws a
        // question in passing.
        var waiting = WaitSignature;
        // A key that Claude Code did not take as an answer no longer counts as one once the question has stood as
        // it stood for three seconds after it (LapseAnswer): a blank frame later is then a redraw in passing.
        LapseAnswer();
        if (_wait is { Answered: true, Stale: false } answered && AnsweredWaitOver(answered, waiting))
        {
            // The question the user answered has left the screen, or another stands under its title: whatever waits
            // from here on is shown and said afresh, also when it reads as the one answered (MarkWaitAnswered).
            _wait = answered with { Stale = true };
        }
        else if (_wait is { Shown: true, Answered: false, Stale: false } shown && _askedQuestion is { } asked && asked.Signature == shown.Signature
            && AnsweredWait.Replaced(shown.Signature, _model.PendingQuestion?.Signature, asked.Content, _model.PendingQuestion?.Content))
        {
            // A question the user has not answered, and under its title, with its answers, Claude Code now asks
            // about another file or command (AnsweredWait.Replaced, by every row between the title and the
            // answers): the list shown is the one before's. It is over, and the settle shows and says the new one
            // afresh.
            _wait = shown with { Stale = true };
        }

        if (waiting is null)
        {
            if (_wait is { Shown: false })
            {
                // Announced and gone: the same question asked again later is new. The control area's own wait is
                // left to the settle, since a frame can end with the cursor off the prompt row (a repaint from the
                // top, the quiet timer cutting a redraw); forgetting it here rebuilt the list, replayed the chime and
                // announced the same question again (the refiring of 2026-10-02).
                _wait = null;
            }
            else if (_wait is not null && !_attention.Enabled)
            {
                _attention.Start();
            }
        }
        else
        {
            if (_model.HideReplay)
            {
                // A question before Claude is ready must be seen, replay or not.
                _model.ShowHiddenLines();
            }

            // A new question or screen, or the next step of one, waits for the screen to settle like the first.
            if (_wait is null)
            {
                _attention.Stop();
                _attention.Start();
            }
            else if ((waiting != _wait.Signature || _wait.Stale || ScreenNoticeOutdated) && !_attention.Enabled)
            {
                // Also an information screen's new lines (FR-2.11), which the settle puts into its notice, and what
                // waits after a wait that is over, which the settle shows afresh though it reads the same.
                _attention.Start();
            }
        }

        if (!_readyAnnounced && ProcessRunning && _model.Up && !ClaudeWorks && !_model.PromptPending)
        {
            _readyAnnounced = true;
            _model.HideReplay = false;
            // Speech starts here: the replayed conversation gets its markers and is not read out.
            _arrivals.Skip(_model.Lines);
            _model.MarkReplayedExchanges();
            if (_settings.AnnounceReady)
            {
                Announce("Ready", false);
            }

            if (_settings.SoundOnBell)
            {
                EventDoor.Raise(EventKind.Ready);
            }
        }

        // A message whose Enter went that Claude Code may not have taken (MainForm.Input.cs, the ninth review of 2026-11-29, M2).
        WatchDraftAfterEnter();
        OpenDraftsWhenIdle();
        ShowOfferWhenIdle();
        // FR-7.10: the work in the background, signalled once it has stood still (MainForm.Background.cs).
        WatchBackground();
    }

    /// <summary>
    /// The held reply lines go out as one notification (D32), and the hold ends. With <paramref name="first"/>, the
    /// word of a turn's end ("Done", FR-7.2a), that word stands before them in the same notification, and is said
    /// alone when nothing is held: two notifications raised back to back are not both spoken by NVDA (the gotcha
    /// of the per-line burst in this folder's notes), so the word and the lines are never two.
    /// </summary>
    private void SpeakHeld(string? first = null)
    {
        _speechHold.Stop();
        var text = new StringBuilder();
        if (_heldLines.Count > 0)
        {
            // For the shadow's count (MainForm.Flow.cs): the lines this code speaks, before the user's silent words.
            FlowSpoke(_heldLines);
            // FR-7.4a: a line holding one of the user's silent words stays in the conversation, unspoken, whole: its
            // row and the rows its wrapping joined to it.
            foreach (var line in SpeechFilter.Spoken(_heldLines, _settings.SilentWords))
            {
                Utterance.Append(text, Arrivals.SpokenText(line), line.JoinedToPrevious);
            }
        }

        var lines = text.Length > 0;
        if (first is not null)
        {
            // The word, a full stop for NVDA's pause, then the lines.
            text.Insert(0, lines ? first + ". " : first);
        }

        if (text.Length > 0)
        {
            Announce(text.ToString(), false);
            if (lines)
            {
                // Until about when NVDA reads it: a question that opens meanwhile cuts it off (FR-7.4b, ShowInArea).
                _replySpeechEnds = LeftoverSpeech.EndsAt(Environment.TickCount64, _replySpeechEnds, text.Length);
            }
        }

        _heldLines.Clear();
    }

    /// <summary>
    /// The screen has settled (the attention timer, 400 ms after the bell or the last change of what waits): what
    /// the model says Claude waits on is compared with the one record of what the window did about it, and exactly
    /// one thing happens. Something new waits: it is shown in the control area, replacing what is there, or, when the
    /// area cannot show it, "Claude asks" is announced. Nothing waits any more: the area closes and the message field
    /// comes back, "Question closed" when Claude closed it by itself, and a bell that rang is "Done" where the settle
    /// says it (<see cref="DoneBySettle"/>).
    /// </summary>
    private void OnFrameSettled()
    {
        var waiting = WaitSignature;
        LapseAnswer();
        // Not while the user's answer or text is still being typed out to Claude Code, nor, for an answered question
        // that is over and yet stands as it stood, before Claude Code has had a settle's time to take the last key
        // (AnsweredWait.SettleWaits, with the reasons): the settle comes again. The stamp of the user's act is the
        // moment its last key will have gone (UserActedNow).
        if (AnsweredWait.SettleWaits(Environment.TickCount64, _userActedAt, SettleMs, _wait is { Answered: true, Stale: true } answered && answered.Signature == waiting))
        {
            _attention.Start();
            return;
        }

        if (waiting is not null)
        {
            if (_wait is null || _wait.Stale || _wait.Signature != waiting || ScreenNoticeOutdated)
            {
                // A command an AI tool offered (MainForm.Mcp.cs) waits again while Claude's own question is answered.
                OfferGivesWay();
                // A feedback survey comes after the turn, not in its place: the turn's end is said first, as without
                // the survey (docs/axKit/repairs.json R-18; a question of Claude's about its work replaces "Done", a
                // survey about Claude does not). Whether the survey is then shown or dismissed unheard is the user's setting.
                if (DoneBySettle && _model.PendingQuestion is { KeyOnly: true })
                {
                    SayDoneBySettle();
                }

                if (_wait?.Signature != waiting && !ScreenNoticeShows(_model.PendingScreen))
                {
                    // Something else waits now: an information screen's notice (FR-2.11) gives way to it.
                    CloseScreenNotice();
                }

                if (!(AnswersInArea && ShowWaiting()))
                {
                    // Claude moved on from what the control area shows to something it cannot show (D33).
                    if (_wait is { Shown: true })
                    {
                        CloseArea();
                    }

                    Handled(waiting);
                    Announce("Claude asks", false);
                    Signal(question: true);
                }
            }
        }
        else
        {
            if (_wait is { Shown: true } && _offerShown is null)
            {
                // Nothing waits any more: the message field comes back. Said only when Claude closed it by itself, not
                // right after the user's answer or key.
                var byUser = UserActed();
                CloseArea();
                if (!byUser && _settings.AnnounceQuestionClosed)
                {
                    Announce("Question closed", false);
                }
            }

            // The question is over: the same one asked again later is new. An offered command's question is the
            // window's own and stays until the user answers it (MainForm.Mcp.cs).
            if (_offerShown is null)
            {
                _wait = null;
            }
            if (DoneBySettle)
            {
                SayDoneBySettle();
            }
        }

        // A bell is this settle's alone, and so is a Done that was owed: a question that waits now takes their place.
        _bellPending = false;
        _doneOwed = false;
    }

    /// <summary>
    /// Whether this settle says Done by itself (FR-7.2, EG-6.5). While the core decides Done, only for a Done the
    /// core decided while the window was put away, which is owed to this settle (<see cref="FlowDone"/>), and for a
    /// bell of a run without marks, where the bell and the settle are all there is of a turn's end. While the core
    /// does not decide it (the setting eventCore set to shadow, a core that failed), for every bell, as before the core.
    /// </summary>
    private bool DoneBySettle => _doneOwed || (_bellPending && (_bellNoMarks || !FlowDecides(FlowCharge.Done)));

    /// <summary>The settle's own Done: the word by its switch, the chime and the taskbar signal; the bell and a Done that was owed are used up.</summary>
    private void SayDoneBySettle()
    {
        // FR-7.2a: the word first, and the reply lines that waited for it right after, as one notification; with
        // the word switched off the lines go alone.
        _doneAwaitedSince = 0;
        SpeakHeld(_settings.AnnounceBell ? "Done" : null);
        Signal(question: false);
        if (!_doneOwed)
        {
            // For the shadow's count (MainForm.Flow.cs): Done by this code's rule, the bell and the settle. A Done
            // that was owed is the core's, counted when the core decided it.
            FlowSaidDone();
        }

        _bellPending = false;
        _doneOwed = false;
    }

    /// <summary>
    /// Shows what Claude waits on in the control area (D33): a list of answers unless the slash command sent last
    /// leaves its lists to the message field, a screen waiting on its hint row, or the row for the user's own words
    /// after Other. True when it was shown, or answered by the app itself (a review it submits, its own list of drafts),
    /// which signals nothing; false when the area cannot show it.
    /// </summary>
    private bool ShowWaiting()
    {
        if (_model.PendingQuestion is { } question)
        {
            // A slash command that opens a screen of Claude Code's leaves its lists to the message field. Not over the
            // stream, which has no such screens: every question there is the relay's and goes to the area.
            if (!Streams && QuestionRouter.DialogFor(_lastCommand) != QuestionDialog.AnswerNotice)
            {
                return false;
            }

            if (AnswerDraftsList(question))
            {
                return true;
            }

            Handled(question.Signature);
            if (!ShowClaudeQuestion(question))
            {
                // The app answered it itself (the review after the last answer of a set): what the area still shows,
                // the set's last question, goes, or it stayed for good and took the next message as its answer (found
                // by tools/AxAutomate, 2026-10-23; the record already names the review, so nothing else closed it).
                if (Area.Current is not null)
                {
                    CloseArea();
                }

                return true;
            }
        }
        else if (_model.PendingScreen is { } screen)
        {
            Handled(screen.Signature);
            ShowClaudeScreen(screen);
        }
        else if (_model.TextPrompt is { } prompt)
        {
            Handled(prompt);
            ShowOwnAnswer(prompt);
        }
        else
        {
            return false;
        }

        // The taskbar flash; ShowInArea plays the chime for what the area shows.
        Signal(question: true, chime: false);
        return true;
    }

    /// <summary>
    /// What Claude waits on is handled: announced, shown or answered once, and recorded for q (nothing for the text
    /// row after Other, which belongs to the question before); without <paramref name="mark"/> it is handled by the
    /// app on the user's behalf and not recorded. <see cref="ShowInArea"/> then says that the area shows it.
    /// </summary>
    private void Handled(string signature, bool mark = true)
    {
        _wait = new Wait(signature, Shown: false, Text: null);
        if (mark)
        {
            _model.MarkQuestion();
        }
    }

    /// <summary>The status bar (FR-10.2): Claude's state with what waits and runs, the mode and the session name on the left; the folder on the right.</summary>
    protected override void UpdateStatus()
    {
        // A start that waits a moment for Claude Code's version (events-and-grounding.md EG-2.4) is a start, not a stop.
        // So is a start over the stream that waits on the choice of a conversation (stream-mode.md SM-8.5).
        var state = !ProcessRunning ? (_hookVersionWait || (Streams && StreamChoosesConversation) ? "starting" : "stopped")
            : _model.TranscriptViewOpen ? "detailed view on, Ctrl+O turns it off"
            : _model.PendingScreen is { } screen && ScreenActions.IsInformation(screen) ? "showing " + ScreenActions.StatusName(screen)
            : _model.PromptPending ? "waiting for your answer"
            : ClaudeWorks ? ("working " + (_model.Spinner ?? string.Empty)).Trim()
            : _model.Up ? "ready"
            : "starting";
        var parts = new List<string> { "Claude: " + state };
        if (_model.QueuedMessages > 0)
        {
            parts.Add(_model.QueuedMessages == 1 ? "1 message waiting" : $"{_model.QueuedMessages} messages waiting");
        }

        // FR-7.10: the one number in plain words, "1 shell in the background", "3 in the background: 1 shell, 2 agents".
        if (BackgroundWork.Status(BackgroundNow) is { } background)
        {
            parts.Add(background);
        }

        if (_model.Mode is { } mode)
        {
            parts.Add(mode);
        }

        if (_model.SessionName is { } name)
        {
            parts.Add(name);
        }

        SetStatus(string.Join(" | ", parts), _folder ?? "No project folder");
    }

    private void UpdateFolderUi()
    {
        // FR-8.4: the folder's name, the app's name, the folder's full path (bundle AX-9.6, the maintainer's word of
        // 2026-11-26), so that two folders of one name are still told apart in Alt+Tab and in the Window menu;
        // announcements use the name.
        // --title (FR-9.2): axHelp's conversation is titled "axHelp" alone, whatever its folder; the status bar keeps the folder.
        if (_options.Title is { Length: > 0 } title)
        {
            Text = title;
        }
        else
        {
            SetTitle(_folder is null ? null : Opened.At(_folder));
        }

        SetStatus(StateLabel.Text ?? string.Empty, _folder ?? "No project folder");
    }
}

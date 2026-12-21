using System.Text;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- what the model reports (FR-7): the console window has synced the view, the status bar and the music first ----

    /// <summary>Claude works: a turn is open. Everything in the window that asks whether Claude is busy or idle asks here.</summary>
    private bool ClaudeWorks => _model.Working;

    protected override void OnTranscriptChanged()
    {
        // One pass over the transcript for the tick (FR-7.8) and the spoken reply and tool calls (FR-7.4). Nothing is
        // spoken before Claude is ready in this run: what comes until then is the conversation taken up, there for
        // reading. The chimes hang on the send, the first reply line and the bell (FR-7.3), never on the working status.
        var arrival = _arrivals.Update(_model.Lines, _model.Working, _readyAnnounced ? _settings.ReplySpeech : ReplySpeechMode.None, _readyAnnounced && _settings.SpeakToolCalls);
        // Reply speech waits a moment (_speechHold) and goes only when Claude has not turned out to be waiting; once it
        // has, everything that waits is dropped below: a question stops all other speech and reads itself (D33, the
        // user's rule of 2026-10-23). The lines are held for the Done that may follow the bell (FR-7.2a): Done speaks
        // what is held right after its word.
        if (arrival.Speech is not null)
        {
            _heldLines.AddRange(arrival.SpokenLines);
            _speechHold.Stop();
            _speechHold.Start();
        }

        if (_settings.ClickOnNewLine)
        {
            // A pass that brings a tool call gets the tool tick in place of the line's (FR-7.8).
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

        // What Claude waits on is acted on once it has settled for the attention timer (OnFrameSettled): shown in the
        // control area, and the message field put back when it went away.
        var waiting = WaitSignature;
        if (waiting is null)
        {
            if (_wait is { Shown: false })
            {
                // Recorded, never shown, and gone: the same question asked again later is new. The control area's own wait is
                // left to the settle. A question that waited behind the message unseen is over too (D33, Arrival).
                _wait = null;
                EndWait(QuestionWaitEnd.NothingWaits);
            }
            else if (_wait is not null && !_attention.Enabled)
            {
                _attention.Start();
            }
        }
        else if (_wait is null)
        {
            // A new question, or the next step of one, waits for the settle like the first.
            _attention.Stop();
            _attention.Start();
        }
        else if ((waiting != _wait.Signature || _wait.Stale) && !_attention.Enabled)
        {
            // What waits after a wait that is over, which the settle shows afresh though it reads the same.
            _attention.Start();
        }

        if (!_readyAnnounced && ProcessRunning && _model.Up && !ClaudeWorks && !_model.PromptPending)
        {
            _readyAnnounced = true;
            // Speech starts here: the conversation taken up is not read out.
            _arrivals.Skip(_model.Lines);
            if (_settings.AnnounceReady)
            {
                Announce("Ready", false);
            }

            if (_settings.SoundOnBell)
            {
                EventDoor.Raise(EventKind.Ready);
            }
        }

        ShowOfferWhenIdle();
        // FR-2.13: a clear that waits goes when the turn has ended with no Done owed (an interrupted end rings none).
        ClearWhenDue();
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
        if (_heldLines.Count > 0 && !_settings.SpeakRepliesWhileReading && Transcript.Focused)
        {
            // FR-7.4d: the user reads the conversation himself; the lines stay in it, unspoken, and the tick has sounded.
            _heldLines.Clear();
        }

        if (_heldLines.Count > 0)
        {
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
    /// What waits has settled (the attention timer, 400 ms after the bell or the last change of what waits): what the
    /// model says Claude waits on is compared with the one record of what the window did about it, and exactly one
    /// thing happens. Something new waits: it is shown in the control area, replacing what is there. Nothing waits
    /// any more: the area closes and the message field comes back, "Question closed" when Claude closed it by itself,
    /// and a bell that rang is "Done".
    /// </summary>
    private void OnFrameSettled()
    {
        var waiting = WaitSignature;
        if (waiting is not null)
        {
            if (_wait is null || _wait.Stale || _wait.Signature != waiting)
            {
                // D33, Arrival: what Claude asks by itself while a message is typed waits behind it, unseen, and is
                // announced once, while Questions wait while I type is on (QuestionWait, read now from the field and
                // the switch alone, no time); with a message owed a send, the next question is shown at once.
                var arrival = _questionWait.Arrives(_model.PendingQuestion, TypingAMessage, _settings.QuestionsWaitWhileTyping);
                if (arrival == QuestionArrival.Show)
                {
                    // An AI assistant's request (MainForm.Mcp.cs) waits again while Claude's own question is answered.
                    OfferGivesWay();
                    ShowWaiting();
                }
                else
                {
                    WaitBehindMessage(arrival);
                }
            }
        }
        else
        {
            // A question that waited unseen and went by a way not recorded where it went (the take-back, the interrupt
            // and a stop record their own) ends here.
            EndWait(QuestionWaitEnd.NothingWaits);
            string? closed = null;
            if (_wait is { Shown: true } && _offerShown is null)
            {
                // Nothing waits any more: the message field comes back. Said only when Claude closed it by itself, not
                // right after the user's answer or key.
                var byUser = UserActed();
                CloseArea();
                if (!byUser && _settings.AnnounceQuestionClosed)
                {
                    closed = "Question closed";
                }
            }

            // A message the Enter that showed a waiting question owes a send goes now, after the user's answer, by the
            // field's own way, only while nothing shows over the field (an AI assistant's request, a notice) and no
            // such request waits behind it unseen (MC-7.3b: sent, the message would leave that request behind an empty
            // field, where nothing shows it; the second reader's finding of 2026-12-20); or it is kept, said with
            // "Question closed" in one notification (D33, Arrival).
            var kept = SettleOwedSend(_offerShown is null && Area.Current is null && !NoticeOpen && !RequestWaits);
            if ((closed, kept) is not (null, null))
            {
                Announce(closed is null ? kept! : kept is null ? closed : closed + ". " + kept, false);
            }

            // The question is over: the same one asked again later is new. An AI assistant's request is the window's own
            // and stays until the user answers it (MainForm.Mcp.cs).
            if (_offerShown is null)
            {
                _wait = null;
            }

            if (_bellPending)
            {
                SayDoneBySettle();
            }
        }

        // A bell is this settle's alone: a question that waits now takes its place.
        _bellPending = false;
        // FR-2.13: a clear that waited for the turn's end goes after its Done, so that the turn's last text is heard first.
        ClearWhenDue();
    }

    /// <summary>The settle's Done: the word by its switch, the chime and the taskbar signal; the bell is used up.</summary>
    private void SayDoneBySettle()
    {
        // FR-7.2a: the word first, and the reply lines that waited for it right after, as one notification; with
        // the word switched off the lines go alone.
        _doneAwaitedSince = 0;
        // "Done with background work" at the end of a turn Claude Code began by itself (FR-7.3b, _doneWords).
        SpeakHeld(_settings.AnnounceBell ? _doneWords : null);
        Signal(question: false);
        _bellPending = false;
    }

    /// <summary>
    /// What is still owed of what came before is said now, before the window's words for what follows it (FR-7.2b):
    /// the reply lines that wait for their moment (<see cref="_speechHold"/>), with "Done" and its chime first when
    /// the bell rang and its settle has not come. Called before the window says that a message was taken or
    /// cancelled, that Claude goes on by itself, that Claude responds, or a note of Claude Code's. Otherwise those
    /// words would go out at once and the reply and the Done of the turn before them a moment later: "Claude goes on
    /// by itself" would be heard before the Done of the turn that had ended (Claude Code begins the next turn within
    /// the settle, the recording worker), and "Message taken" before the reply that came before the taking (the
    /// recording while-writing). A question that waits or shows takes everything over, and a window put away says
    /// nothing until it is brought up.
    /// </summary>
    private void SayWhatIsOwed()
    {
        if (_putAway || QuestionShown || WaitSignature is not null)
        {
            return;
        }

        if (_bellPending)
        {
            SayDoneBySettle();
        }
        else if (_heldLines.Count > 0)
        {
            SpeakHeld();
        }
    }

    /// <summary>
    /// Shows what Claude waits on in the control area (D33): a list of answers, or the field for the user's own words
    /// after Other. Called only while <see cref="WaitSignature"/> names one of the two, so one is always shown.
    /// </summary>
    private void ShowWaiting()
    {
        if (_model.PendingQuestion is { } question)
        {
            Handled(question.Signature);
            ShowClaudeQuestion(question);
        }
        else if (_model.TextPrompt is { } prompt)
        {
            Handled(prompt);
            ShowOwnAnswer(prompt);
        }
        else
        {
            // Not reached while WaitSignature is made of these two. Should the model ever wait on a third thing, the
            // user would hear nothing of it: the log line fails every window script, so it shows itself.
            Log.Error("Claude Code waits on something the window does not show");
            return;
        }

        // The taskbar flash; ShowInArea plays the chime for what the area shows.
        Signal(question: true, chime: false);
    }

    /// <summary>What Claude waits on is handled: announced or shown once, and recorded. <see cref="ShowInArea"/> then says that the area shows it.</summary>
    private void Handled(string signature)
    {
        _wait = new Wait(signature, Shown: false, Text: null);
        _model.MarkQuestion();
    }

    /// <summary>The status bar (FR-10.2): Claude's state with what waits and runs, the mode and full permission on the left; the folder on the right.</summary>
    protected override void UpdateStatus()
    {
        // A start that waits on the choice of a conversation is a start, not a stop (stream-mode.md SM-8.5).
        var state = !ProcessRunning ? (StreamChoosesConversation ? "starting" : "stopped")
            : _model.PromptPending ? "waiting for your answer"
            : ClaudeWorks ? _model.WorkStateWords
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

        // FR-14.7: while the window answers every permission question yes by itself, F9 says so.
        if (FullPermissionOn)
        {
            parts.Add("full permission on");
        }

        SetStatus(string.Join(" | ", parts), _folder ?? "No project folder");
    }

    private void UpdateFolderUi()
    {
        // FR-8.4: the folder's name, the app's name, the folder's full path (bundle AX-9.6, the maintainer's word of
        // 2026-11-26), so that two folders of one name are still told apart in Alt+Tab and in the Window menu;
        // announcements use the name.
        // --title (FR-9.2): axHelp's conversation is titled "axHelp" alone, whatever its folder; the status bar keeps the
        // folder, and the window holds it for axKit Tools as any title's path (docs/axKit/mcp.md MC-7.0a).
        var holding = _folder is null ? null : Opened.At(_folder);
        if (_options.Title is { Length: > 0 } title)
        {
            SetFixedTitle(title, holding);
        }
        else
        {
            SetTitle(holding);
        }

        SetStatus(StateLabel.Text ?? string.Empty, _folder ?? "No project folder");
    }
}

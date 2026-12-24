using System.Text;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- the control area: what Claude waits on, in the message field's place (D33) ----
    //
    // The state is one record, _wait: what the window did about what Claude waits on. OnFrameSettled
    // (MainForm.Model.cs), 400 ms after what waits last changed, compares it with what the model says Claude waits
    // on and does one thing: shows the wait in the area, replaces what the area shows, or closes the area. One stamp, _userActedAt, says whether what Claude shows is the user's doing. The timings of the
    // flow are the constants here.

    /// <summary>What waits must settle for before it is acted on (FR-7.2): a question can be followed by another at once.</summary>
    private const int SettleMs = 400;

    /// <summary>How long reply speech waits after its lines arrived, so that a question that follows them drops them (D33).</summary>
    private const int SpeechHoldMs = 250;

    /// <summary>
    /// How long after the bell reply lines still held wait for "Done" (FR-7.2a): Done is said first, then the lines.
    /// Longer than the settle's 400; when no Done comes in that time (the bell was a question's, the turn was cut),
    /// the lines go as they would have.
    /// </summary>
    private const int DoneFirstMs = 800;

    /// <summary>
    /// Says the words heard just before the focus moves to a question (D33, FR-7.4b): the user's own word and the
    /// kind, "Attention. Question", "Attention. Permission request", "Attention. Approval" or "Attention. Automation
    /// request", or "Attention. Question about background work" in a turn Claude Code began by itself (FR-7.3b); the
    /// focus then says the question, so that it is heard once. Before a question whose own name starts with its kind
    /// (<paramref name="named"/>: every question Claude asks, "Question: ...", "Permission request: ...", and an AI
    /// assistant's request, "Automation request: ...") the word is said alone, "Attention", so that the kind too is
    /// heard once, from the name (the maintainer by ear, 2026-12-15). The word is said before what arrived by itself
    /// (<paramref name="arrived"/>, <see cref="ShowInArea"/>'s: a question Claude asks, the next of a set included, and
    /// an AI assistant's request), never before a question the user brought up with his own key, a list of the
    /// window's own he opened by its command, or the field for his own words after his answer (the maintainer,
    /// 2026-12-20, "Every arriving list"): those get the kind alone, or nothing before a name that says it. They are said at
    /// every such question that takes the focus (the maintainer, 2026-12-15: "it did not say my word", of a question
    /// that opened while nothing was read): interrupting when there is something to cut off (<paramref name="cuts"/>),
    /// after what NVDA is reading otherwise; with no word before such a name, only when they cut
    /// (<see cref="QuestionOpening.Said"/>). Raised through the bundle's one place of the attention requests
    /// (<see cref="AxKitForm.RequestWord"/>) as the request's own kind (<see cref="QuestionOpening.EventOf"/>), built by
    /// <see cref="QuestionOpening.Words"/>, the user's word read from the bundle's file at each question, so that a
    /// change in another window holds at the next one.
    /// </summary>
    private bool SayOpeningWords(AskType kind, bool named, bool cuts, bool arrived) =>
        RequestWord(QuestionOpening.EventOf(kind), kind, named, cuts, arrived, QuestionShown && _model.SelfStartedTurn);

    /// <summary>
    /// What arrives beside the reader is heard by its sound alone, and again by its sound at each return to the window
    /// while it waits unvisited; the focus reads it once (D33, Arrival; the maintainer's decision of 2026-12-23). Only
    /// while the chimes are on: with them off there would be nothing at all, and the words are said as before.
    /// </summary>
    protected override bool BesideReaderSoundAlone => _settings.SoundOnBell;

    /// <summary>The moment before a question takes the focus from the conversation without the interrupting kind (D33).</summary>
    private const int QuestionFocusMs = 1000;

    /// <summary>
    /// How long after the user's answer or key what Claude shows next counts as the user's doing: no chime, no
    /// "Question closed", and the control area holds its keys that long so that a second Escape does not reach Claude.
    /// </summary>
    private const int UserActionMs = 3000;

    /// <summary>
    /// What the window did about what Claude waits on (D33): the signature of the question or the field for the
    /// user's own words; whether the control area shows it (false until <see cref="ShowInArea"/> has); the text the
    /// read again key speaks while it is shown; and <see cref="Stale"/> once an answer went back, so that what is
    /// asked next is shown and said afresh even when it reads the same. <see cref="Asked"/> is the model's number of
    /// what waited when it was shown (<see cref="StreamModel.Asked"/>).
    /// </summary>
    private sealed record Wait(string Signature, bool Shown, string? Text)
    {
        public bool Stale { get; init; }

        public int Asked { get; init; }
    }

    private Wait? _wait;

    /// <summary>When the user last answered or dismissed a question, or the app did so for them: what Claude shows within <see cref="UserActionMs"/> is the user's doing.</summary>
    private long _userActedAt;

    private bool UserActed() => Environment.TickCount64 - _userActedAt < UserActionMs;

    /// <summary>The user's act is stamped now: what Claude shows after it is the user's doing until <see cref="UserActionMs"/> after that.</summary>
    private void UserActedNow() => _userActedAt = Environment.TickCount64;

    /// <summary>About when NVDA has read the reply text spoken last (<see cref="LeftoverSpeech"/>, FR-7.4b); 0 while none is counted as running.</summary>
    private long _replySpeechEnds;

    /// <summary>Claude waits on something the control area reads: reply lines still held are dropped, and the question reads itself.</summary>
    private bool QuestionShown => _model.PromptPending;

    /// <summary>What Claude waits on now, as a signature: the question, or the field for the user's own words; null when it waits on nothing.</summary>
    private string? WaitSignature => _model.PendingQuestion?.Signature ?? _model.TextPrompt;

    /// <summary>Whether the control area still shows the wait with this signature.</summary>
    private bool AreaShows(string signature) => _wait is { Shown: true } wait && wait.Signature == signature;

    /// <summary>
    /// What the control area shows is over, whatever waits next: the next thing waited on is shown and said afresh
    /// even when it reads the same. For an answer that went back (docs/axChatCloud/stream-mode.md SM-7.4): a question
    /// ends with the answer.
    /// </summary>
    private void MarkWaitOver()
    {
        if (_wait is { } wait)
        {
            _wait = wait with { Stale = true };
        }
    }

    /// <summary>How every sentence starts that says that something typed or chosen was not sent while Claude asks, or no longer asks, the one build of them.</summary>
    private const string NotSent = "Not sent: ";

    /// <summary>Said when an answer is held back because the question it was given to is not the one that waits now.</summary>
    private const string QuestionOpensWords = NotSent + "Claude asks something, and its question opens in a moment";

    /// <summary>Why a key of the area's was not sent, the one choice of words for it: nothing is asked any more, or Claude Code asks something else, whose question opens.</summary>
    private string NotSentWords() => !_model.PromptPending ? NoLongerAskedWords : QuestionOpensWords;

    /// <summary>
    /// Whether what a control of the area was shown for still waits (<see cref="StreamModel.StillAsks"/>); when not,
    /// nothing is sent and the window says so. Every list and field of the area asks this before it hands its answer
    /// on, with the number it was shown for, so that an answer never reaches another question than the one the user
    /// read (bundle rule 11): the next request is the model's at once while the area shows the list before it until
    /// the settle, and Enter on the third model of Choose the model would otherwise be "Yes, once" for the tool call
    /// that had just come.
    /// </summary>
    private bool StillAsked(int asked)
    {
        if (_model.StillAsks(asked))
        {
            return true;
        }

        Refuse(NotSentWords());
        return false;
    }

    /// <summary>Said when a key is held back because what its control was shown for no longer waits, and nothing else does.</summary>
    private const string NoLongerAskedWords = NotSent + "this is no longer asked";

    /// <summary>
    /// Shows what Claude waits on in the control area, in place of the message field (D33). <paramref name="show"/>
    /// puts the control there, given whether it takes the focus; the control always holds its answering keys for a
    /// moment (<see cref="AxKit.Core.KeyHold"/>, the one rule; were it held only when the user did not cause it,
    /// the second of two questions would take a doubled Enter unheard). A control the user did not cause
    /// (<paramref name="unprompted"/>) also plays the notice chime, unless
    /// the window is in the background with the louder alert on, which the signal then plays in its place (FR-7.3);
    /// or it plays <paramref name="chime"/>, an AI assistant's request's, wherever the window is.
    /// With Go to them at once, interrupting speech it takes the focus wherever it was, and the opening words
    /// (<see cref="SayOpeningWords"/>) are raised as an interrupting notification just before the focus moves, of the kind
    /// <paramref name="kind"/> says (a permission request: Claude's tool call; an automation request: an AI
    /// assistant's request to run a command; an approval: a plan; a question otherwise), the word alone when the name
    /// the control is shown under starts with that kind (<paramref name="named"/>), and the user's word only before
    /// what arrived by itself, by the one fact of the attention requests (<see cref="QuestionOpening.Arrived"/>):
    /// <paramref name="byItself"/>, as the control is shown (every list of this window, <see cref="AreaList"/>; never
    /// the field of the user's own words), and neither a list of the window's own he opened by its command
    /// (<paramref name="atUsersCommand"/>) nor what his own key brought up (<paramref name="atKey"/>): they cut off
    /// what NVDA was reading, a reply included, and NVDA's reading of the focus then says the question, once (the
    /// question itself raised 300 ms after the focus would be heard twice). Without the option, the
    /// focus moves at once from the bottom of the window and after a moment from the conversation, and nothing
    /// interrupts but leftover reply speech (FR-7.4b): the opening words are said after what NVDA was reading, just
    /// before the focus, and NVDA reads the question when the focus reaches it (a focus change alone does not cut
    /// NVDA off). What arrived by itself while the conversation is the window's active control, with the user's switch
    /// Go to a question as it arrives while I read the conversation off (the base's <see cref="ConversationForm.QuestionStaysWithReader"/>;
    /// the maintainer, 2026-12-22), is shown at once and takes no focus, whatever Go to them at once says: its sound alone
    /// with the chimes on (<see cref="BesideReaderSoundAlone"/>; the list unnamed until the focus arrives,
    /// <see cref="ControlArea.NamedWithFocus"/>; the maintainer, 2026-12-23), else the opening words with its kind and
    /// the focus key, once (<see cref="ConversationForm.SayBesideReader"/>, "Attention. Permission request. Tab goes to
    /// it"), and he goes to it with Tab or the bundle's focus keys, where its hold counts again (<see cref="ControlArea"/>).
    /// </summary>
    private void ShowInArea(string signature, string text, bool unprompted, AskType kind, bool named, bool byItself, bool atUsersCommand, Action<bool> show, Action? chime = null, bool atKey = false)
    {
        // The user's word is said before what arrived by itself (QuestionOpening, "Every arriving list"; the maintainer,
        // 2026-12-20): a question Claude asks and an AI assistant's request, never what the user brought up with his
        // own key (atKey) nor a list or field he opened.
        var arrived = QuestionOpening.Arrived(byItself, atUsersCommand || atKey);
        // The next question of a set, after the user's answer, interrupts too: the focus is in the area, or in the
        // message field when the area closed between two questions, and what NVDA was still reading (the answer just
        // sent) is cut off by the question now under the user's fingers (the user's rule of 2026-10-23).
        // Whatever Go to them at once says, since the focus is at the bottom of the window already and goes to the
        // question without a jump.
        var interrupt = !NoticeOpen && (unprompted ? _settings.InterruptForQuestions : Area.ContainsFocus || Input.ContainsFocus);
        // What arrives by itself while the user reads the conversation is shown at once and leaves the focus with him,
        // unless his switch, Go to a question as it arrives while I read the conversation, is on (D33, Arrival; the
        // maintainer, 2026-12-22: "it should always arrive when it does... but it should not necessarily take the
        // cursor"), whatever Go to them at once says: its kind and the focus key are said, and he goes to it with that key.
        var stays = arrived && !NoticeOpen && QuestionStaysWithReader;
        // A question that waited behind the message and is shown at the user's own key (atKey, Enter or Claude's
        // question again) takes the focus at once from wherever it is (D33, Arrival, 2026-12-19).
        var focus = !NoticeOpen && !stays && (interrupt || atKey || Input.ContainsFocus || Area.ContainsFocus);
        // FR-7.4b: a question of Claude's that opens while NVDA may still be reading reply text the window spoke cuts
        // that speech off (the word below, just before the focus), whatever Go to them at once says: the reply is in the conversation,
        // and read to its end it would run into the question. The option still decides alone whether the focus
        // moves at once (interrupt and focus above are untouched). Reply text still held, not yet spoken, is dropped
        // rather than spoken after the question. Not an AI assistant's request: QuestionShown is false for it.
        var cut = false;
        if (QuestionShown)
        {
            cut = !NoticeOpen && LeftoverSpeech.Running(Environment.TickCount64, _replySpeechEnds);
            _replySpeechEnds = 0;
            _speechHold.Stop();
            _heldLines.Clear();
        }

        // In the background with the louder alert on, the signal plays the alert in the notice chime's place (FR-7.3).
        // An AI assistant's request has a chime of its own, so that it is told from a question of Claude's, and no signal:
        // its chime plays wherever the window is, since what asks to act must be known at once anywhere (under the
        // notice's rule, an offer in the background with the alert on would make no sound at all).
        // Beside the reader its sound is all that is heard of its arrival (BesideReaderSoundAlone), so it plays even
        // within three seconds of the user's own act (AreaChime's besideReader).
        var sounds = AreaChime.Plays(unprompted, besideReader: stays, _settings.SoundOnBell, _settings.BackgroundAlert, ContainsFocus, offer: chime is not null);
        if (sounds)
        {
            if (chime is not null)
            {
                chime();
            }
            else
            {
                // What Claude waits on, shown here as a list or a field: an attention request, its sound raised by its
                // kind through the window base's one place (the notice sound; the two notes are the signal's, for what
                // cannot be shown so).
                RequestSound(EventKind.ProgramAsks);
            }
        }

        // The question is said once, by the focus that moves to it (FR-7.4b, the maintainer's rule of 2026-11-26).
        // The opening words are raised just before the focus moves, so that NVDA's reading of the focus comes after
        // them and says the question; the question itself, raised 300 ms after the focus, would be heard twice, by
        // the announcement and by the list. They interrupt when what NVDA is reading is to be cut off, and are said
        // after it otherwise: the user's word is heard at every question (the maintainer, 2026-12-15).
        var openingSaid = false;
        if (!NoticeOpen && focus)
        {
            openingSaid = SayOpeningWords(kind, named, interrupt || cut, arrived);
        }
        else if (stays)
        {
            // No focus reads the question: with the chimes on its sound alone, raised above (BesideReaderSoundAlone, the
            // maintainer's decision of 2026-12-23), and the question read once, when the focus reaches it; with them
            // off, the opening words with its kind, then the key that goes to it, once, as the request's own kind;
            // interrupting as the opening words would.
            SayBesideReader(QuestionOpening.EventOf(kind), kind, QuestionShown && _model.SelfStartedTurn, interrupt || cut);
        }

        // The measurement of 2026-12-24 (a question spoken over and over while he reads): each showing, what set it
        // off and what it does about the focus, what played and what was said; by kind alone, never the question.
        // What played: the chime above, or the louder alert the signal plays in its place in the background (FR-7.3;
        // ShowWaiting's Signal), or nothing. What was said: the opening words as RequestWord says it said them; the
        // words beside the reader only where the window does not hear it by its sound alone; the opening words of the
        // delayed move are logged by that move.
        var replaces = Area.Current is not null;
        Log.Info(QuestionWait.LogStart + "shown in the area, "
            + (atKey ? "at the user's key" : !arrived ? "after the user's answer or command" : "arrived by itself")
            + (replaces ? ", in place of the one shown" : string.Empty)
            + (focus ? ", with the focus" : stays ? ", beside the reader" : ", without the focus")
            + (sounds ? ", its chime" : chime is null && !atKey && _settings.BackgroundAlert && !ContainsFocus ? ", the louder alert by the signal" : ", no sound")
            + (openingSaid ? ", the opening words said" : stays && !BesideReaderSoundAlone ? ", the words beside the reader said" : ", no words"));

        // Whatever is shown here holds its answering keys for a moment, the user's doing or not (KeyHold, the one
        // rule): unprompted decides the chime and the focus above, never the hold.
        show(focus);
        Input.Visible = false;
        Area.Visible = !NoticeOpen;
        // What the read again key speaks, as the area shows it: nothing in it unseen or unheard (DisplayText; the
        // area's control does the same for its name and its answers).
        _wait = new Wait(signature, Shown: true, AxKit.Core.DisplayText.VisibleLine(text)) { Asked = _model.Asked };
        var actedBefore = _userActedAt;
        if (!focus && !stays && !NoticeOpen && (Transcript.ContainsFocus || !ContainsFocus))
        {
            // From the conversation, or with the window not the active one, without the interrupting kind, or within
            // three seconds of the user's own answer: the focus goes to the question after a moment, so that it is
            // not found by Tab, and NVDA reads it there after what it is reading. Not from an open menu, which the move
            // would close.
            After(QuestionFocusMs, () =>
            {
                if (AreaShows(signature) && _userActedAt == actedBefore && !NoticeOpen && Area.Current is { } current && !current.ContainsFocus)
                {
                    // The opening words go just before the focus, and the focus says the question, once: interrupting
                    // when there is reply speech to cut off (FR-7.4b), after what NVDA is reading otherwise.
                    SayOpeningWords(kind, named, cut, arrived);
                    Log.Info(QuestionWait.LogStart + "the focus moved to the question a moment after it was shown");
                    current.Focus();
                }
            });
        }
    }

    /// <summary>The message field comes back in the control area's place (the console window's); what was shown stays handled, so that it is not shown again while Claude waits on it.</summary>
    protected override void CloseArea()
    {
        base.CloseArea();
        if (_wait is { Shown: true } wait)
        {
            _wait = wait with { Shown = false, Text = null };
        }
    }

    /// <summary>
    /// The read again key (<see cref="AxChatCloudKeys.ReadQuestion"/>, D33): the question the control area shows, spoken again on demand from anywhere, the title
    /// and all its lines and then the answer the focus is on, as when it opened; the focus stays. NVDA+Tab repeats a
    /// question too, since its list is named with it. The same command on <see cref="AxChatCloudKeys.ReadQuestionHere"/>
    /// (Ctrl+Q, the maintainer's decision of 2026-12-19), for the list and for the field of the user's own words, where
    /// a typed character goes into the field: there it speaks the whole question and then the field's name. Also every
    /// character typed in the list of Claude's question (<see cref="QuestionKeyAnswersNothing"/>). The words go through
    /// the door as their own kind, <see cref="EventKind.QuestionReadAgain"/>; its sound is raised by those keys alone,
    /// never by this key, which the user presses to hear the question. A question Claude asks ends with its instruction
    /// (<see cref="QuestionInstruction.For"/>, a part of the text this speaks), and then comes the answer the focus is
    /// on. A question that waits behind the message being typed is shown by it instead, the message kept in the field,
    /// unsent and owed nothing (<see cref="ShowWaitingQuestion"/>; D33, Arrival); after it, an AI assistant's request
    /// that waits behind the message, while Claude asks nothing (the base's <see cref="ConversationForm.ShowWaitingRequest"/>,
    /// bundle mcp.md MC-7.3b).
    /// </summary>
    private void ReadQuestionAgain() => ReadQuestionAgain(typed: false);

    /// <summary>
    /// <see cref="ReadQuestionAgain()"/>, by what set it off: <paramref name="typed"/>, a character typed in the list;
    /// else the read-again command (its key, its menu item, or a run through axKit Tools). The log says which (the
    /// measurement of 2026-12-24), by kind alone.
    /// </summary>
    private void ReadQuestionAgain(bool typed)
    {
        Log.Info(QuestionWait.LogStart + "read again, " + (typed ? "a character typed in the list" : "the read-again command"));
        if (ShowWaitingQuestion(QuestionShowing.AtKey))
        {
            return;
        }

        if (ShowWaitingRequest(AxKit.Core.Mcp.RequestShowing.AtKey))
        {
            return;
        }

        if (_wait is not { Shown: true, Text: { } text })
        {
            // A key that can do nothing now: a refusal, with its sound, as "Nothing to interrupt" is.
            Refuse("Claude is not asking anything");
            return;
        }

        Announce(EventKind.QuestionReadAgain, (text + Stop(text) + Area.CurrentItem).TrimEnd(' ', '.'), true);
    }

    /// <summary>
    /// A key in the list of Claude's question that answers nothing: a character typed in it but Space (the maintainer's
    /// decisions of 2026-12-19). The sound of the kind <see cref="EventKind.QuestionReadAgain"/> at once, the wooden bonk of a key with no command by
    /// his choice ("bonk noises to interrupt me from thinking i am typing"), and the question read again
    /// (<see cref="ReadQuestionAgain()"/>).
    /// </summary>
    private void QuestionKeyAnswersNothing()
    {
        EventDoor.Raise(EventKind.QuestionReadAgain);
        ReadQuestionAgain(typed: true);
    }

    /// <summary>
    /// A question as a list: its answers as items ("2. Green"), each with a permission question's core after it ("1.
    /// No, Write permission-test.txt", <see cref="Question.Core"/>: only the label, the key sent is the answer's own),
    /// the current one marked and the start, or check boxes when it takes several, ticked where Claude marks them.
    /// Enter hands <paramref name="choose"/> the chosen answer, or the ticked ones; <paramref name="startKey"/> starts
    /// on another answer. <paramref name="typed"/>, when given, is what every typed character but Space does in place
    /// of the list's jump (<see cref="ControlArea.ShowList"/>). Every row is an answer, so that an answer's number is its
    /// place in the list (the maintainer's decision of 2026-12-20, D33): what keeps an Enter meant for the message from
    /// answering is the area's own, the first Enter of a question that arrived by itself answering nothing.
    /// </summary>
    private void ShowQuestionList(string signature, string name, string text, Question question, string? startKey, bool unprompted,
        Action<IReadOnlyList<QuestionOption>> choose, Action escape, Action? typed = null, bool atKey = false)
    {
        var options = question.Options;
        var several = question.AllowsSeveral;
        var core = question.Core is { Length: > 0 } words ? ", " + words : string.Empty;
        var items = options.Select(option => $"{option.Key}. {option.Text}{core}" + (option.Current && !several ? " (current)" : string.Empty)).ToList();
        var start = Math.Max(0, options.ToList().FindIndex(option => startKey is null ? option.Current : option.Key == startKey));
        if (startKey is null && AnswerTheUserIsOn(options, question.Core) is { } kept)
        {
            start = kept;
        }

        IReadOnlyList<int>? ticked = several ? Enumerable.Range(0, options.Count).Where(i => options[i].Current).ToList() : null;
        // The list answers what waits now and nothing that waits later (StillAsked).
        var asked = _model.Asked;
        // A question Claude asks is named starting with its kind (Question.Heading): the opening words leave the kind to it.
        // Every list here is shown as arriving by itself (AreaList, byItself: true); a list of the window's own was put
        // before the user by his command (Choose the model, a conversation to resume), and has no word.
        ShowInArea(signature, text, unprompted, question.Kind, question.Heading.Length > 0, byItself: true, atUsersCommand: !question.ClaudeAsks, focus =>
        {
            AreaList(name, items, start, ticked, focus, () => StillAsked(asked), (focused, ticks) =>
            {
                if (several && ticks.Count == 0)
                {
                    // Nothing ticked, nothing sent: a refusal, with its sound.
                    Refuse("Tick one with Space");
                    return;
                }

                choose(several ? ticks.Select(i => options[i]).ToList() : [options[focused]]);
            }, escape, Leaving.Cancels, typed: typed);
            _questionList = (Area.Current!, options, question.Core);
            if (question.ClaudeAsks)
            {
                // What Claude Code asks is a request; a list of the window's own is not (ConversationForm.OwnListRefused).
                MarkRequestShown();
            }
        }, atKey: atKey);
    }

    /// <summary>
    /// The one way a list reaches the control area in this window, and <see cref="AreaField"/> a field. Two things are
    /// so for every one of them, and cannot be left out by a caller. It is held: its answering keys do nothing for a
    /// moment after it is shown, whatever came before (<see cref="AxKit.Core.KeyHold"/>). And it is bound: Enter and
    /// Escape act only while <paramref name="still"/> says that what it was shown for is what waits now, and that the
    /// window has put it to the user; the caller must say how that is known (<see cref="StillAsked"/> for a question,
    /// by its number; the request still shown for an AI assistant's request), and when it is not so, <paramref name="still"/>
    /// says why nothing was sent. Held, it is also a list whose Enter is two steps (<see cref="ControlArea"/>'s summary).
    /// </summary>
    private void AreaList(string name, IReadOnlyList<string> items, int start, IReadOnlyList<int>? ticked, bool focus, Func<bool> still,
        Action<int, IReadOnlyList<int>> choose, Action escape, Leaving leaving, Action? typed = null)
    {
        // Every list of this window comes of what Claude Code or an AI assistant asks, or of what Claude Code answered
        // (Choose the model, the conversations to resume): it arrived by itself, and its Enter and its Escape are two
        // steps; the first Escape says what leaving does (leaving: a question is cancelled, a request answered No).
        Area.ShowList(name, items, start, ticked, focus, hold: true, byItself: true,
            (index, ticks) =>
            {
                if (still())
                {
                    choose(index, ticks);
                }
            },
            () =>
            {
                if (still())
                {
                    escape();
                }
            },
            null,
            leaving: leaving,
            typed: typed);
    }

    /// <summary>A field in the control area, held and bound as a list is (<see cref="AreaList"/>).</summary>
    private void AreaField(string name, bool focus, Func<bool> still, Action<string> enter, Action escape)
    {
        Area.ShowField(name, focus, hold: true,
            typed =>
            {
                if (still())
                {
                    enter(typed);
                }
            },
            () =>
            {
                if (still())
                {
                    escape();
                }
            });
    }

    /// <summary>The list of a question the area shows, with the answers it lists and the question's core; the list is no longer shown once the area holds another control.</summary>
    private (Control List, IReadOnlyList<QuestionOption> Options, string? Core)? _questionList;

    /// <summary>
    /// When a question's list is put in place of the one the area shows while the user has not answered, the place in
    /// the new list of the answer the user is on in the old one, the same key and the same text; null otherwise, and
    /// the new list starts where a new question starts. The maintainer's report of 2026-11-26: he chose Other, third of
    /// four answers, and the first answer was named and sent. After an answer of the user's nothing is kept: the next
    /// question starts afresh; nor after a question Claude Code took back (StreamAskWithdrawn forgets the list). Nor for
    /// a question with another core (<see cref="Question.Core"/>): the same answers about another file or command are
    /// another question's, and its list starts where a new question starts.
    /// </summary>
    private int? AnswerTheUserIsOn(IReadOnlyList<QuestionOption> options, string? core)
    {
        if (UserActed() || _questionList is not { } shown || !ReferenceEquals(Area.Current, shown.List) || shown.List is not ListBox list || shown.Core != core)
        {
            return null;
        }

        var at = list.SelectedIndex;
        if (at < 0 || at >= shown.Options.Count)
        {
            return null;
        }

        var on = shown.Options[at];
        for (var i = 0; i < options.Count; i++)
        {
            if (options[i].Key == on.Key && options[i].Text == on.Text)
            {
                return i;
            }
        }

        return null;
    }

    /// <summary>
    /// What the list of a question is called, read each time the focus comes to it: the title, after "Question: ",
    /// "Question 1 of 2: ", for a tool call's question "Permission request: " or for a plan "Approval: " when Claude asks it
    /// (<see cref="Question.Heading"/>), and the question's lines while they stay
    /// short, so that a long plan is not read out whole. The first line of a question Claude asks is the AI caution
    /// (AiCaution; root CLAUDE.md rule 11), heard with the question every time, so the limit never leaves it out. With no
    /// <paramref name="limit"/>, the whole question, which the read again key speaks (<see cref="ReadQuestionAgain()"/>).
    /// </summary>
    private static string QuestionName(Question question, int limit = 1000)
    {
        var name = new StringBuilder(question.Heading + Unquoted(question.Title));
        var caution = question.ClaudeAsks;
        foreach (var line in question.Text.Select(Unquoted))
        {
            if (name.Length + line.Length > limit && !caution)
            {
                break;
            }

            caution = false;

            name.Append(Stop(name.ToString())).Append(line);
        }

        return name.ToString();
    }

    /// <summary>A line without the quote marker Claude Code draws in front of a question's text ("> Which colour …"), which NVDA read as "greater" (heard in the speech capture of 2026-10-23).</summary>
    private static string Unquoted(string line) => line.StartsWith(ClaudeCodeTexts.QuoteMark, StringComparison.Ordinal) ? line[ClaudeCodeTexts.QuoteMark.Length..] : line;

    /// <summary>What goes between two sentences: a space after a text that ends in its own punctuation, else a full stop and a space; nothing after an empty text.</summary>
    private static string Stop(string before) => before.Length == 0 ? string.Empty : before[^1] is '.' or '?' or '!' or ':' ? " " : ". ";

    /// <summary>
    /// One of Claude's questions (D33): the answers as a list in the control area. Enter answers, Escape is no to the
    /// question. Other, like any answer, is sent as its key; Claude then asks for the words, and
    /// <see cref="ShowOwnAnswer"/> follows. Its list holds the answers alone (D33; the maintainer's decision of
    /// 2026-12-20), and the first Enter there answers nothing (<see cref="ControlArea"/>), so that an Enter meant for a
    /// message being typed is never an answer. A question that waited is shown at his Enter or key
    /// (<paramref name="atKey"/>, which also takes the focus at once, <see cref="ShowWaitingQuestion"/>); the message
    /// stays in the hidden field, its caret with it, for after the answer. Its name, the whole question, and the text
    /// the read again key speaks end with the short instruction (<see cref="QuestionInstruction.For"/>), so that it
    /// comes after the question each time the question is read, and once.
    /// </summary>
    private void ShowClaudeQuestion(Question question, bool atKey = false)
    {
        _askedQuestion = question;
        var instruction = QuestionInstruction.For(question);
        var name = WithInstruction(QuestionName(question), instruction);
        var text = WithInstruction(QuestionName(question, int.MaxValue), instruction);
        // Every character typed in the list but Space reads the whole question again, as the read-again key does, and
        // nothing jumps to an answer by typing, its number, y or n included (the maintainer's word of 2026-11-26: "every
        // key reads the question and it should also emit a distinct earcon"); in the list of a question Claude asks,
        // with the wooden bonk first (his choice by ear of 2026-12-19).
        ShowQuestionList(question.Signature, name, text, question, null, !UserActed(), AnswerQuestion, () =>
        {
            SendEscape();
            Announce("Cancelled", false);
        }, question.ClaudeAsks ? QuestionKeyAnswersNothing : () => ReadQuestionAgain(typed: true), atKey);
    }

    /// <summary>A question's name or text with the instruction after it as its last sentence; the name alone when there is none (a list of the window's own).</summary>
    private static string WithInstruction(string name, string? instruction) => instruction is null ? name : name + Stop(name) + instruction;

    /// <summary>
    /// The message field is the window's active control and holds more than blanks: read at the moment a question
    /// arrives (D33, Arrival; the maintainer's decision of 2026-12-19), the fact by which it waits behind the message
    /// (Questions wait while I type on, <see cref="QuestionWait.Arrives"/>). The active control is the one that has the focus, or gets it when the window comes to the
    /// front: a half-typed message in a window in the background counts, since he comes back to it and types on. Under
    /// a notice it is the control the focus goes back to as the notice closes (<see cref="_inputBeforeNotice"/>): the
    /// notice closes onto the question's list, and his next keys were meant for the field. No time is part of it.
    /// </summary>
    private bool TypingAMessage => Input.Visible && Input.Text.Trim().Length > 0 && (NoticeOpen ? _inputBeforeNotice : ReferenceEquals(InnermostActiveControl(), Input));

    /// <summary>The innermost active control of the window, through every container's own; null when none.</summary>
    private Control? InnermostActiveControl()
    {
        var control = ActiveControl;
        while (control is ContainerControl { ActiveControl: { } inner })
        {
            control = inner;
        }

        return control;
    }

    /// <summary>Whether the message field had the focus when the notice open now (the first of its chain) opened, so that the focus goes back to it as the notice closes (<see cref="TypingAMessage"/>).</summary>
    private bool _inputBeforeNotice;

    /// <summary>The first notice of a chain opens: whether it opened over the message field is noted for <see cref="TypingAMessage"/>.</summary>
    protected override void OnNoticeOpened(Control? focusBefore)
    {
        base.OnNoticeOpened(focusBefore);
        _inputBeforeNotice = ReferenceEquals(focusBefore, Input);
    }

    // ---- a question that waits behind the message being typed (D33, Arrival; the maintainer's decisions of 2026-12-19) ----
    //
    // With Questions wait while I type on (a new install's default), what Claude asks by itself while the message field
    // is the active control with text is not shown: the field keeps its text, its caret and the focus, the question's
    // sound and one sentence of its kind are heard, and the question is shown when the user presses Enter in the field
    // or Claude's question again; nothing is sent then. The Enter owes a plain message a send: after the user has
    // answered the question and every question that came behind it, and the answer is written to Claude Code, the
    // message goes by the field's own way (SendInput); any other end keeps it in the field, said in one sentence. The
    // rule is Core's QuestionWait; the window tells it the facts and does what it answers. Nothing answers a question
    // that waits: there is no list while it is not shown.

    /// <summary>Where a question of Claude's stands, and the message owed a send (Core's rule).</summary>
    private readonly QuestionWait _questionWait = new();

    /// <summary>
    /// What of the user's waits, for the state axKit Tools read (docs/axKit/mcp.md MC-6.5, D33, Arrival): text in the
    /// message field whatever has the focus, the messages Claude Code holds queued, and the message owed a send behind a
    /// question; by kind and count alone, never the text.
    /// </summary>
    protected override AxKit.Core.Mcp.MessageWaits? WaitingMessages => AxKit.Core.Mcp.MessageWaits.Of(Input.Text, _model.QueuedMessages, _questionWait.Owes);

    /// <summary>
    /// What Claude asks by itself settled while a message is typed (<see cref="QuestionWait.Arrives"/> said it waits):
    /// it is recorded and its <c>Question:</c> line written as at any arrival (<see cref="Handled"/>), and nothing is
    /// shown; for a question that starts to wait, the kind <see cref="EventKind.ProgramAsks"/> is raised at the door
    /// with the sound a question shown has, always (never left out for the user's act a moment before), the taskbar's
    /// signal as for any question, and one sentence that does not interrupt names its kind ("Permission request
    /// waiting"), nothing of its text. One in place of a question that waits, of the same kind and core, is heard no
    /// more.
    /// </summary>
    private void WaitBehindMessage(QuestionArrival arrival)
    {
        if (_model.PendingQuestion is not { } question)
        {
            return;
        }

        Handled(question.Signature);
        _askedQuestion = question;
        if (arrival != QuestionArrival.Waits)
        {
            return;
        }

        // Always as a question the user did not cause: the three seconds after the user's own act are for a question that
        // shows under his fingers, and one that only waits has nothing but its sound and its sentence (the coordinator's
        // decision of 2026-12-19).
        if (AreaChime.Plays(unprompted: true, besideReader: false, _settings.SoundOnBell, _settings.BackgroundAlert, ContainsFocus, offer: false))
        {
            // The sound of a question shown, raised by its kind through the one place (ShowInArea).
            RequestSound(EventKind.ProgramAsks);
        }

        Signal(question: true, chime: false);
        Announce(EventKind.ProgramAsks, _questionWait.WaitingWords, false);
        RecordWait(RecentActionKind.Said, _questionWait.WaitingWords);
    }

    /// <summary>
    /// A question that waits behind the message is shown now, at the user's Enter or key (<paramref name="why"/>),
    /// nothing sent, as a question that follows the user's own act: no chime, the list starting on the question's first
    /// row, its hold counting again from when the focus arrives (D33, rule 1), heard whole with its caution (bundle rule
    /// 11). At Enter a plain message in the field is owed a send after the answer (<see cref="QuestionWait.ShowAtEnter"/>),
    /// and the field cannot be edited until it goes or is kept; a command, a <c>!</c> line, blanks and the key owe
    /// nothing. False when no question waits, and the caller goes on. Never in a run through axKit Tools: what Claude
    /// Code asks is the user's alone (<see cref="ToolDoor.QuestionCheck"/>).
    /// </summary>
    private bool ShowWaitingQuestion(QuestionShowing why)
    {
        if (!_questionWait.Waiting)
        {
            return false;
        }

        if (ToolDoor.QuestionCheck() is not null)
        {
            return true;
        }

        if (_model.PendingQuestion is not { } question)
        {
            EndWait(QuestionWaitEnd.NothingWaits);
            return false;
        }

        if (why == QuestionShowing.AtEnter)
        {
            // The switch as it is at this Enter: turned off while the question waited, nothing is owed.
            _questionWait.ShowAtEnter(_model.TypedTextOf(Input.Text), Input.Text, _settings.QuestionsWaitWhileTyping);
        }
        else
        {
            _questionWait.Show();
        }

        // The message owed a send stays exactly as it is until it goes or is kept (OwedSendOver).
        Input.ReadOnly = _questionWait.Owes;
        RecordWait(RecentActionKind.Notice, _questionWait.ShownRecord(why, _questionWait.Owes));
        UserActedNow();
        ShowClaudeQuestion(question, atKey: true);
        return true;
    }

    /// <summary>A question that waited unseen no longer waits (<paramref name="why"/>): its end is recorded; nothing when none waited.</summary>
    private void EndWait(QuestionWaitEnd why)
    {
        if (_questionWait.End())
        {
            RecordWait(RecentActionKind.Said, _questionWait.EndedRecord(why));
        }
    }

    /// <summary>
    /// The question behind which a message is owed a send ended by another way than the user's answer, or the user
    /// ended the owing after his answer and before the settle (taken back, every interrupt, Escape, a list of the
    /// window's own opened): the message is kept in the field, unsent, owed nothing by a question after it, and the
    /// field is the user's to edit again; the settle that closes the area says so (<see cref="SettleOwedSend"/>), after
    /// the end's own words. Called at every such end whether or not a question is still asked at that instant. Nothing
    /// when none was owed.
    /// </summary>
    private void OwedKept()
    {
        if (_questionWait.DropOwed())
        {
            Input.ReadOnly = false;
        }
    }

    /// <summary>
    /// Claude stopped or was started again (every stop passes <see cref="StopProcess"/>; <see cref="ClaudeStarted"/>):
    /// nothing is owed and nothing left to say, since no settle follows a stop (Core's <see cref="QuestionWait.Forget"/>);
    /// the text stays in the field, editable.
    /// </summary>
    private void OwedForgotten()
    {
        if (_questionWait.Forget())
        {
            Input.ReadOnly = false;
        }
    }

    /// <summary>
    /// Nothing waits on the user any more (the settle, <see cref="OnFrameSettled"/>): a message owed a send goes now
    /// when the user answered, the field still holds it exactly and <paramref name="nothingOver"/> (the control area
    /// shows nothing, an AI assistant's request included, and no notice is open: never a send under a list), through
    /// the field's own Enter (<see cref="SendInput"/>: the same checks, words, sound and line of the conversation),
    /// after the answer and never in its place, and null is returned; kept, the one sentence is returned for the settle
    /// to say with its own words, one notification. Null when nothing was owed.
    /// </summary>
    private string? SettleOwedSend(bool nothingOver)
    {
        var outcome = _questionWait.Settled(Input.Text, nothingOver);
        if (outcome == OwedOutcome.None)
        {
            return null;
        }

        Input.ReadOnly = false;
        var sent = outcome == OwedOutcome.Send;
        RecordWait(RecentActionKind.Said, sent ? _questionWait.OwedSentRecord : _questionWait.OwedKeptRecord);
        if (!sent)
        {
            return QuestionWait.OwedKeptWords;
        }

        SendInput();
        return null;
    }

    /// <summary>One moment of a question that waits, in the log and in the recent actions kept for a report: fixed words and the kind alone, never a question's text, a path, a command or an id.</summary>
    private void RecordWait(RecentActionKind kind, string words)
    {
        Log.Info(QuestionWait.LogStart + words);
        Recent.Add(kind, words, DateTime.UtcNow);
    }

    /// <summary>Sends the chosen answer's key, or the ticked keys joined with commas, and says what comes next.</summary>
    private void AnswerQuestion(IReadOnlyList<QuestionOption> chosen)
    {
        // The answer of a tool call's question that only explains opens its text; the question stays and nothing is
        // sent (docs/axChatCloud/stream-mode.md SM-7.4).
        if (chosen.Count == 1 && StreamExplained(chosen[0].Key))
        {
            return;
        }

        // Other is no answer yet: Claude asks for the words next (ShowOwnAnswer), and the sound of sending comes once,
        // with them. Played here too, it would make one answer in the user's own words sound like two
        // (the maintainer: "submitting my answers ... caused multiple submission noises to play").
        // So does every answer that asks for words (QuestionOption.AsksForWords): "No, and tell
        // Claude why" (stream-mode.md SM-7.4).
        var wordsFollow = chosen.Any(option => option.AsksForWords);
        var said = AnswerSentWords(chosen);
        SendAnswer(string.Join(",", chosen.Select(option => option.Key)), sound: !wordsFollow);
        // The words are as they were ("Sent: 4, Other. Your words next"); only the sound waits for the words.
        SayAnswerSent(said);
    }

    /// <summary>
    /// What is said of chosen answers sent from the list: "Sent: 3, Yes, once", ending ". Your words next" when Claude
    /// asks for the user's own words next, else <see cref="NextStep"/>.
    /// </summary>
    private string AnswerSentWords(IReadOnlyList<QuestionOption> chosen) =>
        "Sent: " + Question.Named(chosen) + (chosen.Any(option => option.AsksForWords) ? ". Your words next" : NextStep());

    /// <summary>What is said of the user's own words sent as an answer from the area's field: "Sent: tulip".</summary>
    private string OwnWordsSentWords(string words) => "Sent: " + words + NextStep();

    /// <summary>The words of an answer sent, never interrupting, held by the one switch of "Sent" and "Queued" (FR-7.3a, Announce Sent).</summary>
    private void SayAnswerSent(string said)
    {
        if (_settings.AnnounceSent)
        {
            Announce(said, false);
        }
    }

    /// <summary>After an answer to one of several questions, what comes next, so that the gap before it does not sound like the end.</summary>
    private string NextStep() => _askedQuestion is { Step: (int number, int count) } && number < count ? ". Next question" : string.Empty;

    /// <summary>
    /// The follow-up of a question when Claude asks for the user's own words (after Other, or "No, and tell Claude
    /// why"): a field named with what the user is in and nothing of the question (Core's <see cref="OwnWordsField"/>;
    /// the maintainer's decision of 2026-12-19): "Other chosen. Type your answer. Enter submits, Escape goes back to the
    /// answers", so that the question is not read again as the field opens. The read again keys (F7, and
    /// <see cref="AxChatCloudKeys.ReadQuestionHere"/>) speak the whole question and then the field's name. Enter sends
    /// the words, and Escape goes back to the question's list.
    /// </summary>
    private void ShowOwnAnswer(string prompt)
    {
        var name = OwnWordsField.Name(ClaudeCodeTexts.TextPromptAnswer(prompt));
        var asked = _askedQuestion is { } question ? QuestionName(question, int.MaxValue) : null;
        var text = (asked is null ? string.Empty : asked + Stop(asked)) + name;
        // The field answers what waits now and nothing that waits later (StillAsked).
        var shownFor = _model.Asked;
        // The words for the answer's own words are of the question's kind: after "No, and tell Claude why", a permission
        // request; after a plan's "No, keep planning", an approval. The field follows the question heard a moment ago:
        // before a question Claude asked, the kind not said again (named). It follows the user's own answer and did not
        // arrive by itself (a field, whose Enter is one step): no word of his before it (QuestionOpening.Arrived), the
        // kind alone only where it cuts something off.
        ShowInArea(prompt, text, !UserActed(), _askedQuestion?.Kind ?? AskType.Question, _askedQuestion is { Heading.Length: > 0 }, byItself: false, atUsersCommand: true, focus =>
        {
            AreaField(name, focus, () => StillAsked(shownFor), typed =>
            {
                var words = typed.Trim();
                if (words.Length == 0)
                {
                    // Nothing typed, nothing sent: a refusal, with its sound.
                    Refuse("Type an answer");
                    return;
                }

                var said = OwnWordsSentWords(words);
                SendAnswer(words);
                SayAnswerSent(said);
            }, SendEscape);
            // Still what Claude Code asks: a request (ConversationForm.OwnListRefused).
            MarkRequestShown();
        });
    }

    /// <summary>
    /// Escape from the control area: no to what Claude Code asks, or the way back from the user's own words to the
    /// question's list (docs/axChatCloud/stream-mode.md SM-5.3, SM-7.5). What Claude shows next is the user's doing, and
    /// the area holds its keys until then.
    /// </summary>
    private void SendEscape()
    {
        // What Claude Code asks is answered by the user alone (ToolDoor.QuestionCheck): in a run through axKit Tools
        // nothing here reaches a question Claude Code waits on.
        if (_model.PromptPending && ToolDoor.QuestionCheck() is not null)
        {
            return;
        }

        UserActedNow();
        Area.Hold(UserActionMs);
        StreamEscape();
    }

    /// <summary>
    /// An answer goes back on Claude Code's stream as one line (docs/axChatCloud/stream-mode.md SM-5.2, SM-7.3): nothing is typed. The control area
    /// holds its keys meanwhile, so that a second Enter does not send it again. <paramref name="sound"/> false for a
    /// choice that is not the answer yet (Other, whose words follow): the sound of sending plays once for one answer. An
    /// answer the second Enter sent has had the charged answer's sound in its place (<see cref="ControlArea.ChargedSending"/>).
    /// </summary>
    private void SendAnswer(string key, bool sound = true)
    {
        // What Claude Code asks is answered by the user alone (ToolDoor.QuestionCheck).
        if (_model.PromptPending && ToolDoor.QuestionCheck() is not null)
        {
            Area.NothingSent();
            return;
        }

        // The window's own list of conversations is answered before Claude Code runs (stream-mode.md SM-8.5).
        if (!ProcessRunning && !StreamChoosesConversation)
        {
            // Nothing was sent: no charged answer's sound for it either.
            Area.NothingSent();
            return;
        }

        StreamAnswer(key);
        UserActedNow();
        Area.Hold(UserActionMs);
        if (sound && _settings.SoundOnBell && !Area.ChargedSending)
        {
            EventDoor.Raise(EventKind.Sent);
        }
    }

    /// <summary>Claude runs and waits on nothing.</summary>
    private bool ClaudeIdle => ProcessRunning && !ClaudeWorks && !_model.PromptPending;
}

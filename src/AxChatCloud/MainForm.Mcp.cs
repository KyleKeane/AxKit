using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Mcp;
using AxKit.Forms;

namespace AxChatCloud;

/// <summary>
/// axChatCloud's part of axKit Tools (docs/axKit/mcp.md MC-7.3): an AI assistant's request to run a command of this window
/// waits until the window shows nothing else; then it is a question in the control area, as Claude's own questions
/// are, so that the conversation stays there to read.
/// </summary>
internal sealed partial class MainForm
{
    /// <summary>
    /// An AI assistant's request to run a command of this window (MC-7.3): asked in the control area, one after another,
    /// and never over a question of Claude's. False, and a notice asks instead, when three already wait.
    /// </summary>
    protected override bool ShowOfferedRequest(OfferedRequest request)
    {
        // Security rule SR-109: axChatCloud keeps at most three requests of AI assistants to run a command waiting for the user.
        if (_offers.Count + (_offerShown is null ? 0 : 1) + (RequestWaits ? 1 : 0) >= McpRun.MaxWaiting)
        {
            return false;
        }

        _offers.Add(request);
        ShowOfferWhenIdle();
        return true;
    }

    /// <summary>
    /// Claude Code waits on a question of its own (docs/axKit/mcp.md MC-7.3a). To the gate this is the window asking,
    /// so no run through axKit Tools goes on, and nothing is sent, an empty line included, until the user answers.
    /// </summary>
    protected override bool ProgramAsks => _model.PromptPending;

    /// <summary>The requests that wait for the user, the oldest first; <see cref="McpRun.MaxWaiting"/> at most.</summary>
    private readonly List<OfferedRequest> _offers = [];

    /// <summary>The request the control area shows, or null.</summary>
    private OfferedRequest? _offerShown;

    /// <summary>Counts the settles started, so that only the newest one shows the question.</summary>
    private int _offerSettle;

    /// <summary>How long the window must have shown nothing else before a request is shown.</summary>
    private const int OfferSettleMs = 1500;

    /// <summary>The signature of a request's question in the control area's record (<see cref="_wait"/>), which no question of Claude's has.</summary>
    private const string RequestSignature = "axkit: an AI assistant's request to run a command";

    /// <summary>
    /// Starts the settle for the oldest request when the window shows nothing else; called when a request arrives,
    /// when the transcript changes and when a notice of the window's closes. The question itself shows only if all of
    /// that still holds after <see cref="OfferSettleMs"/>; then, as in every conversation window, it waits behind the
    /// message being typed (the base's <see cref="ConversationForm.RequestTakenToWait"/>, docs/axKit/mcp.md MC-7.3b)
    /// until the user's Enter in the field or Claude's question again shows it (<see cref="ShowRequestAtKey"/>).
    /// Inside the minute after the user's No, the requests in line are dropped instead (<see cref="DropOffersInMinute"/>).
    /// </summary>
    private void ShowOfferWhenIdle()
    {
        if (_offers.Count == 0 || DropOffersInMinute() || !OfferMayShow())
        {
            return;
        }

        var settle = ++_offerSettle;
        After(OfferSettleMs, () =>
        {
            if (settle == _offerSettle && _offers.Count > 0 && !DropOffersInMinute() && OfferMayShow())
            {
                var request = _offers[0];
                _offers.RemoveAt(0);
                if (!RequestTakenToWait(request))
                {
                    AskOffer(request, request.Explain, unprompted: true);
                }
            }
        });
    }

    /// <summary>
    /// A request that waited behind the message, asked now at the user's Enter or key (MC-7.3b): in the line of offers
    /// as any request, with the focus, no chime and not the user's word. Not while Claude asks something of its own
    /// (<see cref="ProgramAsks"/>): a request is never asked over a question of Claude's, so the Enter goes on to the
    /// field's own way, which shows Claude's question that waits (<c>ShowWaitingQuestion</c>), and the request waits on.
    /// </summary>
    protected override bool ShowRequestAtKey(OfferedRequest request)
    {
        if (ProgramAsks)
        {
            return false;
        }

        AskOffer(request, request.Explain, unprompted: false, atKey: true);
        return true;
    }

    /// <summary>A request that waited behind a notice gets its turn when the notice closes; a sign-in whose notice is gone stops (MainForm.Stream.cs).</summary>
    protected override void OnNoticeClosed()
    {
        base.OnNoticeClosed();
        StopSignInUnseen();
        ShowOfferWhenIdle();
    }

    /// <summary>Claude asks nothing, no notice shows and nothing is in the control area; and the window is on view: put away (FR-9.6), a request waits as a question of Claude's does, and is asked, with its caution heard, when the window is brought up.</summary>
    private bool OfferMayShow() =>
        !_putAway && _readyAnnounced && WaitSignature is null && !NoticeOpen && Area.Current is null && _offerShown is null && !RequestWaits;

    /// <summary>
    /// The question in the control area (MC-7.3): the list named with the command, starting on
    /// <paramref name="start"/>. Enter on Explain opens the text and comes back to the same list; Escape is No.
    /// <paramref name="atKey"/>: one that waited behind the message, shown at the user's own Enter or key (MC-7.3b),
    /// which takes the focus at once and is said without the user's word.
    /// </summary>
    private void AskOffer(OfferedRequest request, int start, bool unprompted, bool atKey = false)
    {
        _offerShown = request;
        // The request's sound, raised by its kind through the window base's one place of the attention requests.
        Action chime = () => RequestSound(EventKind.AiAsksToRun);
        // Held for a moment, as every control the area shows is, and bound to this request (AreaList): an answer goes
        // to the request the list was shown for, while it is shown. Every character typed in it but Space reads the
        // request's name again, as every window's list of the question does (AxKitForm.ShowOfferedRequestIn), and moves
        // nothing: a typed digit never jumps to "2. Yes, run it", and what it would send is not read out at each key (the
        // read again key reads the whole request). Said on the area, never through the window's Announce, so that the
        // name never reaches the recent actions (AxKitForm.ShowOfferedRequestIn says the same).
        // An AI assistant offers to run a command for the user: an automation request (QuestionOpening), whose own name
        // starts with that kind ("Automation request: ...", McpRun.Label), so that the opening words are the user's word
        // alone, "Attention"; it arrived by itself (byItself, as its list is shown), unless his key brought it up (atKey).
        ShowInArea(RequestSignature, request.Text, unprompted, AskType.Automation, named: true, byItself: true, atUsersCommand: false, focus =>
        {
            AreaList(request.Name, request.Answers, start, null, focus, () => OfferStillShown(request), (chosen, _) => AnswerOffer(request, chosen),
                () => AnswerOffer(request, request.No), Leaving.Declines, typed: () => EventDoor.SayOn(EventKind.QuestionReadAgain, Area, request.Name, true));
            // An AI assistant's request: no list of the window's own replaces it (ConversationForm.OwnListRefused).
            MarkRequestShown();
        }, chime, atKey);
        // The gate takes the list for a notice, as it takes every window's list of an AI's request (docs/axKit/mcp.md
        // MC-7.3): no run through axKit Tools goes on in the window under it. Were this window's own list not reported, runs
        // would go on.
        OfferedRequestShownIn(Area, request);
        if (unprompted)
        {
            // A request has no signal of Claude's: the taskbar button flashes for it when the window is behind.
            FlashIfBehind();
        }
    }

    /// <summary>Whether <paramref name="request"/> is still the one the control area asks about; when not (the run ended, Claude's own question took its place), nothing of it is answered and the window says so.</summary>
    private bool OfferStillShown(OfferedRequest request)
    {
        if (ReferenceEquals(_offerShown, request))
        {
            return true;
        }

        Refuse(NoLongerAskedWords);
        return false;
    }

    private void AnswerOffer(OfferedRequest request, int answer)
    {
        if (answer == request.Explain)
        {
            ShowNotice(request.ExplainNotice());
            return;
        }

        // The base runs it or says why not; the list has gone and the message field is back first.
        CloseOffer();
        request.Answer(answer);
        ShowOfferWhenIdle();
    }

    /// <summary>The request's question leaves the control area and the message field comes back.</summary>
    private void CloseOffer()
    {
        _offerShown = null;
        UserActedNow();
        CloseArea();
        if (_wait is { } wait && wait.Signature.StartsWith(RequestSignature, StringComparison.Ordinal))
        {
            _wait = null;
        }
    }

    /// <summary>
    /// The run of Claude Code has ended (a stop, a restart, New session, another folder: every end passes
    /// <see cref="StopProcess"/>): the request shown and those that wait go with it, the one that waits behind the
    /// message being typed too (MC-7.3b, without a sound), and one line says so when there were any. Otherwise they
    /// would stay, and one that waited would be asked in the next run. Nothing waits on them: the tool was answered
    /// when it asked.
    /// </summary>
    private void ForgetOffers()
    {
        var dropped = _offers.Count + (_offerShown is null ? 0 : 1) + (RequestWaits ? 1 : 0);
        EndRequestWait(RequestWaitEnd.Stopped);
        _offers.Clear();
        _offerShown = null;
        _offerSettle++;
        if (dropped > 0)
        {
            Log.Info($"{dropped} requests of an AI assistant to run a command were dropped unanswered: the run of Claude Code ended");
            _model.AddSystemLine(dropped == 1
                ? "A command an AI assistant asked to run was not answered when Claude stopped, and is dropped. Nothing of it ran."
                : $"{dropped} commands an AI assistant asked to run were not answered when Claude stopped, and are dropped. Nothing of them ran.");
        }
    }

    /// <summary>
    /// MC-7.3, security rule SR-13: inside the minute after the user's No to a program's question (the window base's
    /// <see cref="AxKitForm.McpDeniedLately"/>), the requests in line are not shown: they are dropped unasked, with one
    /// line in the conversation that gives the minute's words, the words the gate gives a program then, and one in the
    /// log, as <see cref="ForgetOffers"/> does. True when it dropped them. Nothing waits on them: the tool was answered
    /// when it asked.
    /// </summary>
    private bool DropOffersInMinute()
    {
        // Security rule SR-13: After the user says no to a program's command.
        if (!McpDeniedLately || _offers.Count == 0)
        {
            return false;
        }

        var dropped = _offers.Count;
        _offers.Clear();
        _offerSettle++;
        Log.Info($"{dropped} requests of an AI assistant to run a command were dropped unasked: the minute after the user's No runs");
        _model.AddSystemLine(McpTools.DroppedInMinute(dropped));
        return true;
    }

    /// <summary>
    /// Claude asks something of its own while a request shows: Claude's question takes the control area, and the
    /// request waits again, first in line, until the window shows nothing else.
    /// </summary>
    private void OfferGivesWay()
    {
        if (_offerShown is { } request)
        {
            _offerShown = null;
            _offers.Insert(0, request);
        }
    }
}

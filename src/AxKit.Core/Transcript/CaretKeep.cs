namespace AxKit.Core.Transcript;

/// <summary>
/// Whether a conversation view keeps its caret on its line while it has not the focus, in place of following the
/// newest line as a terminal does (axChatCloud SPEC.md FR-3.3): the one rule, told the moves of the focus by the window
/// (<c>AxKit.Forms/ConversationForm</c>) and asked as the view's <c>KeepCaret</c>. It keeps the line in two cases. A
/// notice opened while the view had the focus hides the view until it closes (as before). And a list that arrived by
/// itself in the message field's place (a question of a program, an AI assistant's request) took the focus from the view,
/// by the window's move (the user's switch Go to a question as it arrives while I read the conversation on) or by the
/// user's own focus key: the view keeps the line while the question has the keyboard, so that the user comes back to
/// the line he read (the maintainer, 2026-12-22). The keep ends as the question is gone from the place (the area
/// emptied), or the focus goes to the message field or the view: from then the view follows the newest line, as before;
/// never on a key that leaves the question there (Explain, Other, the next question of a set). A move from the message
/// field into such a list keeps nothing: the view followed the newest line before it.
/// Pure; no time is part of it.
/// </summary>
public sealed class CaretKeep
{
    /// <summary>The focus was last in the view, of the view and the message field: a list it moves into now takes it from the view.</summary>
    private bool _fromView;

    /// <summary>The list that has the focus took it from the view and was not marked a request when it did (<see cref="RequestMarked"/>).</summary>
    private bool _listFromView;

    /// <summary>A list that arrived by itself took the focus from the view, and the focus has been in neither the view nor the message field since.</summary>
    private bool _question;

    /// <summary>A notice opened from the view shows now.</summary>
    private bool _notice;

    /// <summary>Whether the view keeps its caret on its line now while it has not the focus.</summary>
    public bool Keeps => _notice || _question;

    /// <summary>The focus came into the view: it reads there, and a list's keep is over.</summary>
    public void ViewEntered()
    {
        _fromView = true;
        _question = false;
        _listFromView = false;
    }

    /// <summary>The focus came into the message field: the question was answered or closed, a list's keep is over, and a list entered from here takes nothing from the view.</summary>
    public void FieldEntered()
    {
        _fromView = false;
        _question = false;
        _listFromView = false;
    }

    /// <summary>The message field's place emptied, the question gone from it: a list's keep is over, and the view follows the newest line again from here.</summary>
    public void QuestionGone()
    {
        _question = false;
        _listFromView = false;
    }

    /// <summary>The focus came into the list or field in the message field's place; <paramref name="arrived"/>: it is a request that arrived by itself (the window's <c>RequestShows</c>).</summary>
    public void ListEntered(bool arrived)
    {
        if (_fromView && arrived)
        {
            _question = true;
        }

        // A list that took the focus before it was marked a request (the focus fires its Enter inside the area's own
        // show): remembered, for RequestMarked.
        _listFromView = _fromView && !arrived;
        _fromView = false;
    }

    /// <summary>
    /// The window marked the list that has the focus a request, after the focus came into it (<see cref="ListEntered"/> was told
    /// it was none): if it took the focus from the view, the keep starts now, as it would have at the entry. The one road
    /// for a request that takes the focus as it is shown (the user's switch on, with Go to them at once, or an AI assistant's request).
    /// </summary>
    public void RequestMarked()
    {
        if (_listFromView)
        {
            _question = true;
        }

        _listFromView = false;
    }

    /// <summary>A notice opened (the first of a chain); <paramref name="fromView"/>: the view had the focus.</summary>
    public void NoticeOpened(bool fromView) => _notice = fromView;

    /// <summary>The notice closed, after its action.</summary>
    public void NoticeClosed() => _notice = false;
}

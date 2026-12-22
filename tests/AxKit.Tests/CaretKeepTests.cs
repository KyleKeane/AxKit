using AxKit.Core.Transcript;

namespace AxKit.Tests;

/// <summary>
/// When the conversation view keeps its caret's line while it has not the focus, in place of following the newest line
/// (<see cref="CaretKeep"/>; axChatCloud SPEC.md FR-3.3; the maintainer, 2026-12-22): under a notice opened from the view,
/// and while a list that arrived by itself and took the focus from the view has the keyboard.
/// </summary>
public sealed class CaretKeepTests
{
    [Fact]
    public void The_view_follows_the_newest_line_when_nothing_took_the_focus_from_it()
    {
        var keep = new CaretKeep();
        Assert.False(keep.Keeps);
        keep.ViewEntered();
        keep.FieldEntered();
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void A_question_that_took_the_focus_from_the_view_keeps_the_line_while_it_has_the_keyboard_and_no_longer()
    {
        var keep = new CaretKeep();
        keep.ViewEntered();
        keep.ListEntered(arrived: true);
        Assert.True(keep.Keeps);

        // A key that leaves the question in its place (Explain and its notice, Other's field) keeps the line.
        keep.NoticeOpened(fromView: false);
        keep.NoticeClosed();
        keep.ListEntered(arrived: true);
        Assert.True(keep.Keeps);

        // The question gone from its place: the view follows the newest line again at once.
        keep.QuestionGone();
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void The_message_field_entered_ends_a_questions_keep()
    {
        var keep = new CaretKeep();
        keep.ViewEntered();
        keep.ListEntered(arrived: true);
        keep.FieldEntered();
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void A_question_left_for_the_view_ends_its_keep_there()
    {
        var keep = new CaretKeep();
        keep.ViewEntered();
        keep.ListEntered(arrived: true);
        keep.ViewEntered();
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void A_question_entered_from_the_message_field_keeps_nothing()
    {
        var keep = new CaretKeep();
        keep.FieldEntered();
        keep.ListEntered(arrived: true);
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void A_list_the_user_opened_himself_keeps_nothing()
    {
        var keep = new CaretKeep();
        keep.ViewEntered();
        keep.ListEntered(arrived: false);
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void A_notice_opened_from_the_view_keeps_the_line_until_it_closes()
    {
        var keep = new CaretKeep();
        keep.NoticeOpened(fromView: true);
        Assert.True(keep.Keeps);
        keep.NoticeClosed();
        Assert.False(keep.Keeps);

        keep.NoticeOpened(fromView: false);
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void A_notice_over_the_question_leaves_the_questions_keep_in_place()
    {
        var keep = new CaretKeep();
        keep.ViewEntered();
        keep.ListEntered(arrived: true);
        // Explain, opened from the list: the notice did not open from the view.
        keep.NoticeOpened(fromView: false);
        Assert.True(keep.Keeps);
        keep.NoticeClosed();
        // The focus comes back to the list.
        keep.ListEntered(arrived: true);
        Assert.True(keep.Keeps);
    }

    [Fact]
    public void A_request_marked_after_it_took_the_focus_keeps_the_line_as_if_marked_before()
    {
        // The focus fires the list's Enter inside the area's own show, before the window marks the list a request.
        var keep = new CaretKeep();
        keep.ViewEntered();
        keep.ListEntered(arrived: false);
        Assert.False(keep.Keeps);
        keep.RequestMarked();
        Assert.True(keep.Keeps);

        keep.QuestionGone();
        Assert.False(keep.Keeps);
    }

    [Fact]
    public void A_mark_after_a_list_that_did_not_come_from_the_view_keeps_nothing()
    {
        var keep = new CaretKeep();
        keep.FieldEntered();
        keep.ListEntered(arrived: false);
        keep.RequestMarked();
        Assert.False(keep.Keeps);

        // A list of the window's own entered from the view, then gone: a later mark has nothing to tell.
        keep.ViewEntered();
        keep.ListEntered(arrived: false);
        keep.QuestionGone();
        keep.RequestMarked();
        Assert.False(keep.Keeps);
    }
}

using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// An AI assistant's request that would be shown while a message is being typed waits behind it (docs/axKit/mcp.md
/// MC-7.3b): every event in each state of <see cref="RequestWait"/>, and the words it gives, its kind alone.
/// </summary>
public class RequestWaitTests
{
    /// <summary>A wait with a request waiting.</summary>
    private static RequestWait Waiting()
    {
        var wait = new RequestWait();
        Assert.Equal(RequestArrival.Waits, wait.Arrives(RequestWait.Typing(inFront: true, fieldActive: true, "git status")));
        Assert.True(wait.Waiting);
        return wait;
    }

    [Fact]
    public void A_message_is_being_typed_in_the_window_in_front_with_the_field_active_and_holding_more_than_blanks()
    {
        Assert.True(RequestWait.Typing(inFront: true, fieldActive: true, "git status"));
        Assert.True(RequestWait.Typing(inFront: true, fieldActive: true, " a "));
    }

    [Fact]
    public void Nothing_waits_at_first()
    {
        var wait = new RequestWait();
        Assert.False(wait.Waiting);
        Assert.False(wait.Show());
        Assert.False(wait.End());
    }

    [Fact]
    public void A_request_waits_behind_a_message_typed_in_the_window_in_front()
    {
        Waiting();
    }

    [Theory]
    [InlineData(false, true, "git status")]
    [InlineData(true, false, "git status")]
    [InlineData(true, true, "")]
    [InlineData(true, true, " \r\n\t")]
    public void A_request_is_shown_at_once_behind_a_window_with_another_control_active_or_with_an_empty_field(bool inFront, bool fieldActive, string field)
    {
        var wait = new RequestWait();
        Assert.False(RequestWait.Typing(inFront, fieldActive, field));
        Assert.Equal(RequestArrival.Show, wait.Arrives(RequestWait.Typing(inFront, fieldActive, field)));
        Assert.False(wait.Waiting);
    }

    [Fact]
    public void A_second_request_is_never_shown_or_taken_in_front_of_the_one_that_waits()
    {
        var wait = Waiting();
        Assert.Equal(RequestArrival.Behind, wait.Arrives(typing: false));
        Assert.Equal(RequestArrival.Behind, wait.Arrives(typing: true));
        Assert.True(wait.Waiting);
    }

    [Fact]
    public void Enter_or_the_key_shows_the_request_that_waits_once()
    {
        var wait = Waiting();
        Assert.True(wait.Show());
        Assert.False(wait.Waiting);
        Assert.False(wait.Show());
        Assert.False(wait.End());
    }

    [Fact]
    public void After_it_was_shown_the_next_request_is_decided_afresh()
    {
        var wait = Waiting();
        wait.Show();
        Assert.Equal(RequestArrival.Show, wait.Arrives(RequestWait.Typing(inFront: true, fieldActive: true, string.Empty)));
        Assert.Equal(RequestArrival.Waits, wait.Arrives(RequestWait.Typing(inFront: true, fieldActive: true, "dir")));
    }

    [Theory]
    [InlineData(RequestWaitEnd.Stopped)]
    [InlineData(RequestWaitEnd.DoorClosed)]
    [InlineData(RequestWaitEnd.WindowClosed)]
    public void Each_end_drops_the_request_that_waits_and_says_so_for_the_record(RequestWaitEnd why)
    {
        var wait = Waiting();
        Assert.True(wait.End());
        Assert.False(wait.Waiting);
        Assert.False(wait.Show());
        Assert.StartsWith(QuestionOpening.AutomationKind + " waiting ended", RequestWait.EndedRecord(why), StringComparison.Ordinal);
    }

    [Fact]
    public void The_sentence_says_the_kind_alone_from_the_one_table()
    {
        Assert.Equal(QuestionOpening.Kind(AskType.Automation, background: false) + " waiting", RequestWait.WaitingWords);
        Assert.DoesNotContain("Attention", RequestWait.WaitingWords, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(RequestShowing.AtEnter)]
    [InlineData(RequestShowing.AtKey)]
    public void The_records_of_a_showing_name_the_kind_and_that_nothing_was_sent(RequestShowing why)
    {
        var record = RequestWait.ShownRecord(why);
        Assert.StartsWith(QuestionOpening.AutomationKind + " shown at ", record, StringComparison.Ordinal);
        Assert.EndsWith("the field kept", record, StringComparison.Ordinal);
        Assert.NotEqual(RequestWait.ShownRecord(RequestShowing.AtEnter), RequestWait.ShownRecord(RequestShowing.AtKey));
    }
}

using AxKit.Core.Pty;

namespace AxKit.Tests;

/// <summary>
/// The paced queue of a console window's writes (<see cref="WriteQueue"/>, docs/axTerminal/SPEC.md AT-3.1): the order,
/// the pauses, the empty write and the clear, run here so that CI holds them (the sixth review of 2026-11-27, L7).
/// </summary>
public sealed class WriteQueueTests
{
    [Fact]
    public void Writes_go_in_order_with_their_pauses_and_an_empty_queue_is_idle()
    {
        var queue = new WriteQueue();
        Assert.Equal(WriteStepKind.Idle, queue.Next().Kind);
        queue.Add("hi", 60);
        queue.Add("\r", 120);
        Assert.Equal(new WriteStep(WriteStepKind.Write, "hi", 60), queue.Next());
        Assert.Equal(new WriteStep(WriteStepKind.Write, "\r", 120), queue.Next());
        Assert.Equal(0, queue.Count);
        Assert.Equal(WriteStepKind.Idle, queue.Next().Kind);
    }

    /// <summary>A write with an empty text (axTerminal's empty line of a command of several lines) is never written: the next one goes.</summary>
    [Fact]
    public void An_empty_write_is_never_written()
    {
        var queue = new WriteQueue();
        queue.Add(string.Empty, 60);
        queue.Add("next", 30);
        Assert.Equal(new WriteStep(WriteStepKind.Write, "next", 30), queue.Next());
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void Clear_drops_every_write_and_says_whether_there_were_any()
    {
        var queue = new WriteQueue();
        queue.Add("one", 30);
        queue.Add("two", 30);
        Assert.True(queue.Clear());
        Assert.Equal(WriteStepKind.Idle, queue.Next().Kind);
        Assert.False(queue.Clear());
    }
}

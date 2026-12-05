using AxKit.Core.Pty;

namespace AxKit.Tests;

/// <summary>
/// The paced queue of a console window's writes (<see cref="WriteQueue"/>, docs/axClaude/SPEC.md D33): what each
/// answer of a write's check does, run here so that CI holds it (the sixth review of 2026-11-27, L7: until then the
/// decision sat in the window's pump, which only window scripts ran).
/// </summary>
public sealed class WriteQueueTests
{
    [Fact]
    public void A_write_without_a_check_goes_with_its_pause_and_an_empty_queue_is_idle()
    {
        var queue = new WriteQueue();
        Assert.Equal(WriteStepKind.Idle, queue.Next().Kind);
        queue.Add("hi", 100, check: null);
        Assert.Equal(new WriteStep(WriteStepKind.Write, "hi", 100), queue.Next());
        Assert.Equal(0, queue.Count);
        Assert.Equal(WriteStepKind.Idle, queue.Next().Kind);
    }

    [Fact]
    public void Skip_drops_that_write_alone_and_the_next_is_asked_at_once()
    {
        var queue = new WriteQueue();
        queue.Add("\r", 50, () => WriteCheck.Skip);
        queue.Add("next", 30, check: null);
        Assert.Equal(new WriteStep(WriteStepKind.Write, "next", 30), queue.Next());
    }

    /// <summary>A write with an empty text is never written, whatever its check says: the next one goes.</summary>
    [Fact]
    public void An_empty_write_is_never_written()
    {
        var queue = new WriteQueue();
        queue.Add(string.Empty, 0, () => WriteCheck.Goes);
        queue.Add("next", 30, check: null);
        Assert.Equal(new WriteStep(WriteStepKind.Write, "next", 30), queue.Next());
        Assert.Equal(0, queue.Count);
    }

    /// <summary>
    /// A check that throws never stops the pump (the seventh review of 2026-11-27, L2): the queue is dropped, the step
    /// says it failed and names the exception's type alone, and what is queued afterwards is written. Until then the
    /// exception left the window's pump marked as writing, and nothing queued after it ever went.
    /// </summary>
    [Fact]
    public void A_check_that_throws_drops_the_queue_and_the_pump_goes_on()
    {
        var queue = new WriteQueue();
        queue.Add("secret text", 30, () => throw new InvalidOperationException("boom"));
        queue.Add("behind it", 30, check: null);
        var step = queue.Next();
        Assert.Equal(WriteStepKind.Failed, step.Kind);
        Assert.Equal(nameof(InvalidOperationException), step.Text);
        Assert.Equal(0, queue.Count);
        queue.Add("next", 30, check: null);
        Assert.Equal(new WriteStep(WriteStepKind.Write, "next", 30), queue.Next());
    }

    /// <summary>A check that empties the queue itself (it stopped the program) writes nothing, whatever it answers.</summary>
    [Fact]
    public void A_check_that_empties_the_queue_writes_nothing()
    {
        var queue = new WriteQueue();
        queue.Add("text", 30, () =>
        {
            queue.Clear();
            return WriteCheck.Goes;
        });
        Assert.Equal(WriteStepKind.Idle, queue.Next().Kind);
        Assert.False(queue.Clear());
    }
}

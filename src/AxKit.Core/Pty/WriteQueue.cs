namespace AxKit.Core.Pty;

/// <summary>
/// The paced queue of a console window's writes to its program (AxKit.Forms ConsoleForm; docs/axTerminal/SPEC.md
/// AT-3.1), pure, so that unit tests hold it (the sixth review of 2026-11-27, L7: until then the decision sat inside the
/// window's pump, and only window scripts ran it). Each write has its text and the pause after it. The window asks
/// <see cref="Next"/> whenever its pump's timer comes round and does what the step says: write and wait, or stop.
/// </summary>
public sealed class WriteQueue
{
    private readonly Queue<(string Text, int DelayAfter)> _writes = new();

    /// <summary>How many writes wait.</summary>
    public int Count => _writes.Count;

    /// <summary>A write for the end of the queue, with the pause after it.</summary>
    public void Add(string text, int delayAfter) => _writes.Enqueue((text, delayAfter));

    /// <summary>Every write dropped; true when there were any.</summary>
    public bool Clear()
    {
        var had = _writes.Count > 0;
        _writes.Clear();
        return had;
    }

    /// <summary>
    /// What the pump does now: the first write taken out and written, and the pump waits its pause
    /// (<see cref="WriteStepKind.Write"/>); an empty queue is <see cref="WriteStepKind.Idle"/>. A write with an empty
    /// text is never written, nor its pause waited (axTerminal queues one for an empty line of a command of several
    /// lines, whose Enter follows it).
    /// </summary>
    public WriteStep Next()
    {
        while (_writes.TryDequeue(out var write))
        {
            if (write.Text.Length > 0)
            {
                return new WriteStep(WriteStepKind.Write, write.Text, write.DelayAfter);
            }
        }

        return new WriteStep(WriteStepKind.Idle, string.Empty, 0);
    }
}

/// <summary>What the pump does after <see cref="WriteQueue.Next"/>: the kind, the text to write, and how long to wait before it asks again.</summary>
public readonly record struct WriteStep(WriteStepKind Kind, string Text, int WaitMs);

/// <summary>The two things a paced queue's pump can be told to do.</summary>
public enum WriteStepKind
{
    /// <summary>Nothing waits: the pump stops.</summary>
    Idle,

    /// <summary>The text goes to the program, and the pump asks again after the write's pause.</summary>
    Write,
}

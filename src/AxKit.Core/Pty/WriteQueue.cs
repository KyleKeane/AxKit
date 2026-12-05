namespace AxKit.Core.Pty;

/// <summary>
/// The paced queue of a console window's writes to its program (AxKit.Forms ConsoleForm, docs/axClaude/SPEC.md D33),
/// pure, so that what the queue does with each answer of a write's check is held by unit tests (the sixth review of
/// 2026-11-27, L7: until then the decision sat inside the window's pump, and only window scripts ran it). Each write
/// has its text, the pause after it, and the check it asks right before it goes (<see cref="WriteCheck"/>; null for a
/// write that needs none, as every write of axTerminal's). The window asks <see cref="Next"/> whenever its pump's timer
/// comes round and does what the step says: write and wait, stop, or log that a check failed. The answers "not yet" and
/// "over" were axClaude's over Claude Code's screen and went with it on 2026-12-04.
/// </summary>
public sealed class WriteQueue
{
    private readonly Queue<(string Text, int DelayAfter, Func<WriteCheck>? Check)> _writes = new();

    /// <summary>How many writes wait.</summary>
    public int Count => _writes.Count;

    /// <summary>A write for the end of the queue, with the pause after it and the check it asks right before it goes.</summary>
    public void Add(string text, int delayAfter, Func<WriteCheck>? check) => _writes.Enqueue((text, delayAfter, check));

    /// <summary>Every write dropped; true when there were any.</summary>
    public bool Clear()
    {
        var had = _writes.Count > 0;
        _writes.Clear();
        return had;
    }

    /// <summary>
    /// What the pump does now. The first write's check is asked. Goes: it is taken out and written, and the pump
    /// waits its pause (<see cref="WriteStepKind.Write"/>). Skip: this write alone is taken out, and the next one is
    /// asked at once. An empty queue, or one a check emptied itself (it stopped the program), is
    /// <see cref="WriteStepKind.Idle"/>. A write with an empty text is never written.
    /// </summary>
    public WriteStep Next()
    {
        while (_writes.Count > 0)
        {
            var (text, delay, check) = _writes.Peek();
            WriteCheck answer;
            try
            {
                answer = check?.Invoke() ?? WriteCheck.Goes;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // A check that throws never stops the pump (the seventh review of 2026-11-27, L2): nothing more is
                // written, the queue is dropped, and the pump is told it failed. Until then the exception left the
                // pump marked as writing, and nothing queued afterwards was ever written.
                _writes.Clear();
                return new WriteStep(WriteStepKind.Failed, ex.GetType().Name, 0);
            }

            if (answer == WriteCheck.Skip)
            {
                _writes.TryDequeue(out _);
                continue;
            }

            if (!_writes.TryDequeue(out _))
            {
                // The check emptied the queue itself: nothing is written.
                break;
            }

            if (text.Length == 0)
            {
                continue;
            }

            return new WriteStep(WriteStepKind.Write, text, delay);
        }

        return new WriteStep(WriteStepKind.Idle, string.Empty, 0);
    }
}

/// <summary>What the pump does after <see cref="WriteQueue.Next"/>: the kind, the text to write, and how long to wait before it asks again.</summary>
public readonly record struct WriteStep(WriteStepKind Kind, string Text, int WaitMs);

/// <summary>The three things a paced queue's pump can be told to do.</summary>
public enum WriteStepKind
{
    /// <summary>Nothing waits: the pump stops.</summary>
    Idle,

    /// <summary>The text goes to the program, and the pump asks again after the write's pause.</summary>
    Write,

    /// <summary>A check threw: every write that stood in the queue was dropped, and the pump logs that it failed; the step's text is the exception's type, never a text that was queued.</summary>
    Failed,
}

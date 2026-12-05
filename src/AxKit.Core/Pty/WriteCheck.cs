namespace AxKit.Core.Pty;

/// <summary>
/// What a write still in a console window's paced queue is told right before its turn (AxKit.Forms ConsoleForm's
/// <c>Enqueue</c>; docs/axClaude/SPEC.md D33). Distinct answers in one type, so that a check cannot say one and mean
/// another (the fifth review of 2026-11-27, M1: a check that answered false for "not yet" was read as "over"). The
/// answers "not yet" and "over" were axClaude's over Claude Code's screen and went with it on 2026-12-04.
/// </summary>
public enum WriteCheck
{
    /// <summary>The write goes now, and the queue goes on after its pause.</summary>
    Goes,

    /// <summary>This write alone is no longer needed: it is dropped, and the queue goes on with the next.</summary>
    Skip,
}

namespace AxFile.Core;

/// <summary>How many names came and went between the list shown before a read and the list shown after it.</summary>
public sealed record FolderDifference(int New, int Removed)
{
    public bool Any => New > 0 || Removed > 0;
}

/// <summary>
/// The watch of the folder shown (SPEC.md AF-3.4), its words, pure: the names the list showed before the watch's read
/// are compared with the names it shows after it (<see cref="Compare"/>, the entries as the filter shows them, a name
/// told apart from another as Windows tells it, without regard to case), and one line is said when they differ
/// (<see cref="Said"/>): "Folder changed, 2 new, 1 removed". A rename by another program is one new and one removed;
/// no entry's name is in the line.
/// </summary>
public static class FolderChanges
{
    /// <summary>What came and went between <paramref name="before"/> and <paramref name="after"/>, counted by name.</summary>
    public static FolderDifference Compare(IEnumerable<string> before, IEnumerable<string> after)
    {
        var was = new HashSet<string>(before, StringComparer.OrdinalIgnoreCase);
        var now = new HashSet<string>(after, StringComparer.OrdinalIgnoreCase);
        return new FolderDifference(now.Count(name => !was.Contains(name)), was.Count(name => !now.Contains(name)));
    }

    /// <summary>
    /// "Folder changed, 2 new", "Folder changed, 1 removed", and together in that order, "Folder changed, 2 new, 1
    /// removed"; a part whose count is zero is left out. Null when nothing differs, so that nothing is said.
    /// </summary>
    public static string? Said(FolderDifference difference)
    {
        if (!difference.Any)
        {
            return null;
        }

        var parts = new List<string>();
        if (difference.New > 0)
        {
            parts.Add($"{difference.New} new");
        }

        if (difference.Removed > 0)
        {
            parts.Add($"{difference.Removed} removed");
        }

        return "Folder changed, " + string.Join(", ", parts);
    }
}

/// <summary>What the window does when its watch's quiet time has run out (<see cref="ChangeBatch.QuietEnded"/>).</summary>
public enum BatchStep
{
    /// <summary>Nothing now: no change is waiting, or one waits until what holds the window has ended.</summary>
    Nothing,

    /// <summary>An event came during the quiet time: the timer is started again, for <see cref="ChangeBatch.WaitMs"/>.</summary>
    Wait,

    /// <summary>The folder is read again now.</summary>
    Read,
}

/// <summary>
/// The batching and the waiting of the folder's watch (SPEC.md AF-3.4; root rule 3), pure: the window tells it each
/// change that came (<see cref="Changed"/>), the end of its one-shot timer (<see cref="QuietEnded"/>) and the end of
/// whatever held the window (<see cref="Freed"/>: a notice, the rename box, a read of the folder, an operation of its
/// own), each with whether something holds it now, and it answers when the folder is read again: once no change has
/// come for <see cref="QuietMs"/>, and never while something holds the window, the change remembered and read once
/// when that has ended. Another folder shown, or the window left, forgets what waits (<see cref="Forget"/>). Times are
/// the window's clock in milliseconds.
/// </summary>
public sealed class ChangeBatch
{
    /// <summary>The quiet time of a burst (AF-3.4): the folder is read again once no change has come for this long.</summary>
    public const int QuietMs = 500;

    private bool _waiting;
    private bool _timerRuns;
    private long _lastChange;

    /// <summary>Whether a change has come that no read has taken yet.</summary>
    public bool Waiting => _waiting;

    /// <summary>How long the window's timer is to run when the answer is <see cref="BatchStep.Wait"/>.</summary>
    public int WaitMs { get; private set; }

    /// <summary>
    /// A change came at <paramref name="now"/> (an entry made, removed or renamed, or the watcher's buffer overflowed):
    /// true when the window is to start its one-shot timer for <see cref="QuietMs"/>, which it does only when none runs.
    /// </summary>
    public bool Changed(long now)
    {
        _waiting = true;
        _lastChange = now;
        if (_timerRuns)
        {
            return false;
        }

        _timerRuns = true;
        return true;
    }

    /// <summary>
    /// The timer ran out at <paramref name="now"/>: <see cref="BatchStep.Wait"/> when a change came less than
    /// <see cref="QuietMs"/> ago (the timer started again for the rest of the quiet time), <see cref="BatchStep.Read"/>
    /// when the quiet time is over and nothing holds the window, <see cref="BatchStep.Nothing"/> otherwise (nothing waits,
    /// or the change waits for <see cref="Freed"/>).
    /// </summary>
    public BatchStep QuietEnded(long now, bool held)
    {
        _timerRuns = false;
        if (!_waiting)
        {
            return BatchStep.Nothing;
        }

        var quietFor = now - _lastChange;
        if (quietFor < QuietMs)
        {
            _timerRuns = true;
            WaitMs = (int)(QuietMs - quietFor);
            return BatchStep.Wait;
        }

        if (held)
        {
            return BatchStep.Nothing;
        }

        _waiting = false;
        return BatchStep.Read;
    }

    /// <summary>
    /// What held the window has ended: true, once, when a change waits whose quiet time is over and nothing holds the
    /// window now; false while the timer still runs (its end decides) or something else still holds it.
    /// </summary>
    public bool Freed(bool held)
    {
        if (!_waiting || _timerRuns || held)
        {
            return false;
        }

        _waiting = false;
        return true;
    }

    /// <summary>What waits is dropped: another folder is shown, a read of the whole folder began, or the window is not the active one (coming back reads it silently).</summary>
    public void Forget() => _waiting = false;

    /// <summary>The read <see cref="QuietEnded"/> or <see cref="Freed"/> asked for came back after something began to hold the window, and was not shown: the change waits again, read at the next <see cref="Freed"/>.</summary>
    public void Dropped() => _waiting = true;
}

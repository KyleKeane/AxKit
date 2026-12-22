namespace AxChatCloud.Core.Streaming;

/// <summary>
/// What a start of Claude Code or one of its questions waits on in the window's chain of consent work (SPEC.md FR-7.9,
/// the maintainer's answer of 2026-12-22): the write of a yes to the consent file, and the reads that come after the
/// writes asked before them, each of which can wait up to two seconds on the file's lock. The working music plays
/// while one of them is out, from the moment it is asked until its answer has been handled, so that such a wait is
/// never silence: no timer decides, and a wait too short to notice is too short to hear. Pure: the window asks
/// <see cref="Begin"/> as it hands a link to the chain, <see cref="End"/> once the link's answer has been handled,
/// <see cref="Forget"/> when Claude Code is let go of (a stop, a restart, the window's close), and asks
/// <see cref="Waiting"/> for the music.
/// </summary>
public sealed class ConsentWait
{
    /// <summary>The waits still out, by their tickets.</summary>
    private readonly HashSet<int> _out = [];

    /// <summary>The last ticket given.</summary>
    private int _last;

    /// <summary>Whether a start or a question waits on the consent file now.</summary>
    public bool Waiting => _out.Count > 0;

    /// <summary>A wait begins: its ticket, for <see cref="End"/>.</summary>
    public int Begin()
    {
        _last++;
        _out.Add(_last);
        return _last;
    }

    /// <summary>The wait of <paramref name="ticket"/> is over; true when it was still out (not ended or forgotten before).</summary>
    public bool End(int ticket) => _out.Remove(ticket);

    /// <summary>Every wait is over, as Claude Code is let go of; a ticket ended later changes nothing.</summary>
    public void Forget() => _out.Clear();
}

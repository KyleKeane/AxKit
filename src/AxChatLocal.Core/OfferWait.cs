namespace AxChatLocal.Core;

/// <summary>
/// The models of a connection that arrived by itself (the start on the last connection, a server's start; SPEC.md CH-2.2)
/// while a request of a program or an AI assistant waits unanswered in the message field's place: no word is said for
/// it, since no key of the user's asked, and the offer waits and is made once the request is gone, only if what it came
/// of is still the current one (the Go or the server it answered; any newer Go or server start is another origin). One
/// offer waits at a time; a newer one replaces it, and a connection taken drops it. Pure.
/// </summary>
public sealed class OfferWait
{
    private object? _origin;

    /// <summary>Whether an offer waits for the request to go.</summary>
    public bool Waiting => _origin is not null;

    /// <summary>An offer that came of <paramref name="origin"/> (a Go's or a server's own object) arrived while a request shows: it waits, in place of any older one.</summary>
    public void Hold(object origin) => _origin = origin;

    /// <summary>A connection was taken, a Go or a server start began, or the offer's origin is gone: no offer waits any more.</summary>
    public void Drop() => _origin = null;

    /// <summary>The area emptied: true once, with the request gone and <paramref name="current"/> still what the offer came of, when the waiting offer is to be made now.</summary>
    public bool Release(bool requestShows, object? current)
    {
        if (_origin is null || requestShows)
        {
            return false;
        }

        var same = ReferenceEquals(_origin, current);
        _origin = null;
        return same;
    }
}

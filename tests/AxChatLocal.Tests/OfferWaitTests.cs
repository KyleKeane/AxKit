using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>An offer of models that arrives while a request shows waits for it to go and is never refused aloud (<see cref="OfferWait"/>).</summary>
public sealed class OfferWaitTests
{
    [Fact]
    public void An_offer_waits_while_the_request_shows_and_is_made_once_after_it()
    {
        var wait = new OfferWait();
        var go = new object();
        wait.Hold(go);
        Assert.False(wait.Release(requestShows: true, go));
        Assert.True(wait.Waiting);
        Assert.True(wait.Release(requestShows: false, go));
        Assert.False(wait.Release(requestShows: false, go));
    }

    [Fact]
    public void A_connection_taken_drops_the_waiting_offer()
    {
        var wait = new OfferWait();
        var go = new object();
        wait.Hold(go);
        wait.Drop();
        Assert.False(wait.Release(requestShows: false, go));
    }

    [Fact]
    public void An_offer_of_an_old_go_or_server_is_never_made_once_another_is_current()
    {
        var wait = new OfferWait();
        var old = new object();
        wait.Hold(old);
        Assert.False(wait.Release(requestShows: false, new object()));
        Assert.False(wait.Waiting);

        wait.Hold(old);
        Assert.False(wait.Release(requestShows: false, null));
    }

    [Fact]
    public void A_newer_offer_replaces_the_older_one()
    {
        var wait = new OfferWait();
        var first = new object();
        var second = new object();
        wait.Hold(first);
        wait.Hold(second);
        Assert.True(wait.Release(requestShows: false, second));
    }

    [Fact]
    public void Nothing_waiting_releases_nothing()
    {
        Assert.False(new OfferWait().Release(requestShows: false, new object()));
    }
}

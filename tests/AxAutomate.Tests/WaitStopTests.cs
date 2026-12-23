using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>A wait step sleeps in short pieces and ends at once when the run was asked to stop (SPEC AU-6b.4).</summary>
public sealed class WaitStopTests
{
    [Fact]
    public void A_wait_without_a_stop_sleeps_its_whole_time_in_pieces()
    {
        var pieces = new List<int>();
        var slept = Run.Wait(250, null, pieces.Add);
        Assert.Equal(250, slept);
        Assert.Equal([100, 100, 50], pieces);
    }

    [Fact]
    public void A_wait_ends_at_once_when_the_stop_is_asked()
    {
        var pieces = new List<int>();
        var asked = 0;
        var slept = Run.Wait(10_000, () => ++asked > 2, pieces.Add);
        Assert.Equal(200, slept);
        Assert.Equal(2, pieces.Count);
    }

    [Fact]
    public void A_wait_after_a_stop_sleeps_nothing()
    {
        var slept = Run.Wait(5000, () => true, _ => Assert.Fail("slept"));
        Assert.Equal(0, slept);
    }
}

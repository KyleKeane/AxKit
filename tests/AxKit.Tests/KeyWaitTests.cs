using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// A key that waited for its window (docs/axKit/SPEC.md AX-7.14, <see cref="KeyWait"/>): the list then says its resting
/// row itself, so the judgement of "waited" is pinned here, the clock's wrap included.
/// </summary>
public class KeyWaitTests
{
    [Theory]
    [InlineData(1000, 1000)]
    [InlineData(1000, 1016)]
    [InlineData(1000, 1050)]
    public void A_key_taken_at_once_or_within_a_repeat_and_a_tick_did_not_wait(int pressed, int handled) =>
        Assert.False(KeyWait.HeldUp(pressed, handled));

    [Theory]
    [InlineData(1000, 1051)]
    [InlineData(1000, 1300)]
    public void A_key_taken_later_waited(int pressed, int handled) =>
        Assert.True(KeyWait.HeldUp(pressed, handled));

    [Fact]
    public void The_clocks_wrap_between_the_two_is_read_as_the_time_between() =>
        Assert.Multiple(
            () => Assert.False(KeyWait.HeldUp(int.MaxValue - 5, int.MinValue + 5)),
            () => Assert.True(KeyWait.HeldUp(int.MaxValue - 5, int.MinValue + 100)));

    [Fact]
    public void A_message_time_ahead_of_the_clock_is_no_wait() =>
        Assert.False(KeyWait.HeldUp(1016, 1000));
}

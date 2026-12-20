using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// A quick run of keys (docs/axKit/SPEC.md AX-7.14): two keys no more than <see cref="KeyRun.GapMs"/> apart by
/// their own times make one, a single key and keys a person listened between make none, and a run that was
/// answered starts afresh.
/// </summary>
public sealed class KeyRunTests
{
    [Fact]
    public void A_single_key_is_no_run()
    {
        var run = new KeyRun();
        run.Key(1000);
        Assert.False(run.Ran);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(120)]
    [InlineData(KeyRun.GapMs)]
    public void Two_keys_within_the_gap_are_a_run(int apart)
    {
        var run = new KeyRun();
        run.Key(1000);
        run.Key(1000 + apart);
        Assert.True(run.Ran);
    }

    [Fact]
    public void Keys_a_person_listened_between_are_no_run()
    {
        var run = new KeyRun();
        run.Key(1000);
        run.Key(1000 + KeyRun.GapMs + 1);
        run.Key(2000);
        Assert.False(run.Ran);
    }

    [Fact]
    public void A_run_stays_one_until_it_is_over_and_the_next_key_starts_afresh()
    {
        var run = new KeyRun();
        run.Key(1000);
        run.Key(1030);
        run.Key(1200);
        Assert.True(run.Ran);

        run.Over();
        Assert.False(run.Ran);
        // The key after an answered run is no run with the run's last key, however soon it comes.
        run.Key(5010);
        Assert.False(run.Ran);
        run.Key(5040);
        Assert.True(run.Ran);
    }

    [Fact]
    public void A_key_long_after_a_run_nothing_answered_starts_afresh()
    {
        // The run's last key moved no row, so no pause was counted and nothing called Over: the next single key,
        // pressed long after, is no part of it.
        var run = new KeyRun();
        run.Key(1000);
        run.Key(1030);
        Assert.True(run.Ran);
        run.Key(5000);
        Assert.False(run.Ran);
        run.Key(5100);
        Assert.True(run.Ran);
    }

    [Theory]
    [InlineData(0x10, true)]   // Shift
    [InlineData(0x11, true)]   // Ctrl
    [InlineData(0x12, true)]   // Alt
    [InlineData(0x5B, true)]   // the left Windows key
    [InlineData(0x5C, true)]   // the right Windows key
    [InlineData(0xA0, true)]   // the left Shift
    [InlineData(0xA5, true)]   // the right Alt
    [InlineData(0x28, false)]  // Down
    [InlineData(0x20, false)]  // Space
    [InlineData(0x41, false)]  // A
    [InlineData(0x5D, false)]  // the menu key
    [InlineData(0xA6, false)]  // the browser's Back
    public void A_modifier_is_no_key_of_a_run(int key, bool modifier)
    {
        Assert.Equal(modifier, KeyRun.IsModifier(key));
    }

    /// <summary>
    /// The pause that ends a run, counted by the window: on time it is the gap and a tick or two of Windows' clock;
    /// later than the gap and the longest wait that is no hold, the window was held up while it ran, as in the pass
    /// with NVDA of 2026-12-19 (a pause started 30 ms into a run and found over 309 ms later, the window's thread
    /// having stood still for 300 ms, with the run's third key 7 ms behind it).
    /// </summary>
    [Theory]
    [InlineData(1000, 1200, false)]
    [InlineData(1000, 1216, false)]
    [InlineData(1000, 1250, false)]
    [InlineData(1000, 1251, true)]
    [InlineData(1030, 1339, true)]
    [InlineData(int.MaxValue - 100, int.MinValue + 99, false)]
    [InlineData(int.MaxValue - 100, int.MinValue + 400, true)]
    public void A_pause_found_over_late_was_held_up(int started, int now, bool held)
    {
        Assert.Equal(held, KeyRun.PauseHeld(started, now));
        Assert.Equal(250, KeyRun.GapMs + KeyWait.FreeMs);
    }

    [Fact]
    public void The_clock_wrapping_between_two_keys_is_still_a_run_and_a_key_out_of_order_is_none()
    {
        var run = new KeyRun();
        run.Key(int.MaxValue - 10);
        run.Key(int.MinValue + 10);
        Assert.True(run.Ran);

        var other = new KeyRun();
        other.Key(1000);
        other.Key(900);
        Assert.False(other.Ran);
    }
}

using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The log's line of a start's times (docs/axKit/SPEC.md AX-1.7b): numbers alone, every stage in order.</summary>
public sealed class StartTimesTests
{
    [Fact]
    public void The_line_names_every_stage_in_order_with_whole_milliseconds()
    {
        var line = StartTimes.Line([812.4, 845.6, 901, 905, 960, 1210, 1250, 1302, 1340.49]);

        Assert.Equal(StartTimes.Opening + " main 812, prepared 846, host 901, logged 905, opening 960, made 1210, loaded 1250, shown 1302, idle 1340", line);
    }

    [Fact]
    public void A_stage_the_start_did_not_pass_is_a_dash()
    {
        // A hidden window passes neither Load nor Shown.
        var line = StartTimes.Line([100, 110, 150, 152, 153, 300, null, null, 320]);

        Assert.EndsWith("made 300, loaded -, shown -, idle 320", line);
    }

    [Fact]
    public void The_line_holds_the_stages_names_and_numbers_alone()
    {
        var line = StartTimes.Line([1, 2, 3, 4, 5, 6, 7, 8, 9]);
        var rest = line[StartTimes.Opening.Length..];

        Assert.Matches(@"^( [a-z]+ (\d+|-),?)+$", rest);
        Assert.Equal(Enum.GetValues<StartStage>().Length, rest.Split(',').Length);
    }

    [Fact]
    public void The_compilers_time_and_the_assemblies_follow_the_stages_when_given()
    {
        var line = StartTimes.Line([1, 2, 3, 4, 5, 6, 7, 8, 9], jitMs: 410.6, jitMethods: 5230, assemblies: 61);

        Assert.EndsWith("idle 9; jit 411 ms, 5230 methods; assemblies 61", line);
    }

    [Fact]
    public void The_offsets_count_from_the_process_start_through_the_mark_of_main()
    {
        // Main came 700 ms after the process started; the stopwatch ticks 1000 a second.
        var offsets = StartTimes.Offsets([5000, 5100, 0, 6000], mainStamp: 5000, mainMs: 700, frequency: 1000);

        Assert.Equal([700, 800, null, 1700], offsets);
    }
}

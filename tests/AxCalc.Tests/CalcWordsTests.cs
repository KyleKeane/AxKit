using AxCalc.Core;
using AxKit.Core;

namespace AxCalc.Tests;

/// <summary>
/// The sentences axCalc's window says in more than one place stand once, in <see cref="CalcWords"/> (SPEC.md AC-2.3,
/// AC-4, AC-5): the status bar and the last answer's sentence from one function each, the plural through the bundle's
/// one rule.
/// </summary>
public sealed class CalcWordsTests
{
    [Fact]
    public void With_no_answer_the_last_answer_and_the_status_bar_say_no_answer_yet()
    {
        Assert.Equal(CalcWords.NoAnswer, CalcWords.LastAnswer(null));
        Assert.Equal(CalcWords.NoAnswer, CalcWords.Status(null, true, 0).Left);
    }

    [Fact]
    public void The_last_answer_is_said_as_the_answer_is_written()
    {
        Assert.EndsWith(" " + NumberText.Format(42), CalcWords.LastAnswer(42), StringComparison.Ordinal);
        Assert.EndsWith(" " + NumberText.Format(0.1 + 0.2), CalcWords.LastAnswer(0.1 + 0.2), StringComparison.Ordinal);
        Assert.Equal(CalcWords.LastAnswer(42), CalcWords.Status(42, true, 0).Left);
        Assert.NotEqual(CalcWords.NoAnswer, CalcWords.LastAnswer(0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(12)]
    public void The_variables_are_counted_by_the_bundles_one_plural_rule(int count) =>
        Assert.EndsWith(", " + MenuText.Count(count, "variable"), CalcWords.Status(null, true, count).Right, StringComparison.Ordinal);

    [Fact]
    public void The_angle_unit_comes_first_on_the_right_and_none_is_no_variables()
    {
        Assert.StartsWith(CalcWords.Angle(true) + ", ", CalcWords.Status(null, true, 0).Right, StringComparison.Ordinal);
        Assert.StartsWith(CalcWords.Angle(false) + ", ", CalcWords.Status(null, false, 0).Right, StringComparison.Ordinal);
        Assert.NotEqual(CalcWords.Angle(true), CalcWords.Angle(false));
        Assert.EndsWith(", " + CalcWords.NoVariables, CalcWords.Status(null, true, 0).Right, StringComparison.Ordinal);
    }
}

using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The utilities and their marks, by the maintainer's walk of axUtilities, 2027-01-01: one utility, each mark managed in
/// one app, and no utility offered to an AI until the user turns that on. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class UtilitiesStartClosedToAnAiTests
{
    [Fact]
    public void Calculate_is_the_one_utility_and_does_these_six()
    {
        Assert.Equal(Enum.GetValues<UtilityId>(), UtilityTable.Rows.Select(row => row.Id));
        Assert.Equal(["plus", "minus", "times", "divided", "brackets", "percent"], UtilityTable.Of(UtilityId.Calculate).Does);
    }

    [Fact]
    public void Each_mark_is_managed_in_one_app()
    {
        Assert.Equal(Enum.GetValues<UtilityMark>(), UtilityTable.Marks.Select(row => row.Id));
        Assert.Equal([AppId.Settings, AppId.Workflow, AppId.Ai, AppId.Settings], UtilityTable.Marks.Select(row => row.ManagedIn));

        // A workflow's step alone has its mark at first: nobody outside axKit reaches a new utility.
        Assert.Equal([UtilityMark.WorkflowStep], OnAtFirst(UtilityTable.Marks));
        Assert.Equal([UtilityMark.ProgramApi], OnAtFirst([UtilityTable.Of(UtilityMark.ProgramApi) with { OnAtFirst = true }]));

        static List<UtilityMark> OnAtFirst(IEnumerable<UtilityMarkRow> rows) => [.. rows.Where(row => row.OnAtFirst).Select(row => row.Id)];
    }

    [Fact]
    public void No_utility_is_offered_to_an_AI_until_the_user_turns_it_on()
    {
        Assert.Empty(OpenToAi(UtilityTable.Marks));
        Assert.Equal(AtFirst.Closed, PermissionTable.Of(PermissionId.AiUtility).AtFirst);

        Assert.Single(OpenToAi([UtilityTable.Of(UtilityMark.OfferedToAi) with { OnAtFirst = true }]));
    }

    private static List<UtilityMark> OpenToAi(IEnumerable<UtilityMarkRow> rows) =>
        [.. rows.Where(row => row.ManagedIn == AppId.Ai && row.OnAtFirst).Select(row => row.Id)];
}

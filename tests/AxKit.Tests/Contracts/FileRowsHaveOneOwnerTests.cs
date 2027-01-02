using AxKit.Core;
using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the files: every approved place once, each with one owner, one form, one ending and one data class; none
/// is named after an app that is gone; what holds a secret is sealed and no program's. Each reading is tried on planted
/// rows as well.
/// </summary>
[Trait("Holds", "data-classes")]
public sealed class FileRowsHaveOneOwnerTests
{
    private const string Approved =
        "bundle.settings bundle.remembered bundle.keys bundle.theme bundle.sounds bundle.logs bundle.reports bundle.user-files "
        + "bundle.temporary bundle.upkeep bundle.flows ai.store ai.cloud-conversations ai.model-preset file.places "
        + "help.question-log list.index list.places list.approval-key network.connections network.downloads "
        + "settings.permissions vault.databases vault.places vault.titles workflow.store workflow.titles workflow.shared utilities.shared";

    private static readonly string[] EndingWords = [FileTable.TheirOwn, FileTable.NoFile, FileTable.NotDecided];

    /// <summary>The forms a secret may be in. Claude Code's conversations are not axKit's to seal, and axAI says so.</summary>
    private static readonly KeptAs[] MayHoldASecret = [KeptAs.SealedZip, KeptAs.ZipPlainOrSealed, KeptAs.SealedKey, KeptAs.ItsMakers];

    /// <summary>The names of today's apps that release 6 does not have.</summary>
    private static readonly string[] FormerApps = ["axCalc", "axChatCloud", "axChatLocal", "axDown", "axJSON", "axMCP", "axMedia", "axPass", "axProcess", "axTemplate"];

    [Fact]
    public void Every_approved_file_has_one_row()
    {
        Assert.Equal(Enum.GetValues<FileId>(), FileTable.Rows.Select(row => row.Id));
        Assert.Equal(Approved.Split(' '), FileTable.Rows.Select(row => row.Name));
        Assert.Equal(29, FileTable.Rows.Select(row => row.Name).Distinct().Count());
        Assert.Empty(FileTable.LaterNames.Intersect(FileTable.Rows.Select(row => row.Name)));
    }

    [Fact]
    public void Every_file_has_one_owner_one_form_one_ending_and_one_class()
    {
        Assert.Empty(Problems(FileTable.Rows));

        Assert.Single(Problems([Row(FileId.FilePlaces) with { Owner = AppId.Edit }]));
        Assert.Single(Problems([Row(FileId.FilePlaces) with { Owner = null }]));
        Assert.Single(Problems([Row(FileId.Theme) with { KeptAs = (KeptAs)99 }]));
        Assert.Single(Problems([Row(FileId.Theme) with { Class = (DataClass)99 }]));
        Assert.Single(Problems([Row(FileId.Theme) with { Ending = "" }]));
        Assert.Single(Problems([Row(FileId.Theme) with { Ending = ".json, .txt" }]));
        Assert.Single(Problems([Row(FileId.Theme) with { Ending = ".axlist" }]));
    }

    /// <summary>The maintainer's walk of axEdit, 2027-01-01: a file always opens on its first line.</summary>
    [Fact]
    public void No_line_in_a_file_is_remembered()
    {
        Assert.DoesNotContain("line", Row(FileId.Remembered).Holds, StringComparison.Ordinal);
    }

    /// <summary>The maintainer, 2027-01-01: release 6 starts fresh and touches no old file, but for the clipboard history an earlier axClipboard kept.</summary>
    [Fact]
    public void One_thing_of_an_earlier_axKit_is_deleted_and_no_other()
    {
        var one = Assert.Single(FileTable.OldDeleted);
        Assert.Equal((AppId.Clipboard, "3.7.0", "5.10.0"), (one.By, one.FromVersion, one.ToVersion));
        Assert.Contains(one.Holds, FileTable.Page(), StringComparison.Ordinal);

        // What is kept of it in release 6 is in memory: axClipboard has no file.
        Assert.DoesNotContain(FileTable.Rows, row => row.Owner == AppId.Clipboard);
    }

    [Fact]
    public void No_file_is_a_former_apps()
    {
        Assert.Empty(FormerApps.Intersect(AppTable.Rows.Select(row => row.Name)));
        Assert.Empty(OfAFormerApp(FileTable.Rows));

        Assert.Single(OfAFormerApp([Row(FileId.AiModelPreset) with { Path = "axChatLocal-models" }]));
        Assert.Single(OfAFormerApp([Row(FileId.Theme) with { Name = "pass.theme" }]));
    }

    [Fact]
    public void What_holds_a_secret_is_sealed_and_no_programs()
    {
        Assert.Empty(SecretProblems(FileTable.Rows));

        Assert.Single(SecretProblems([Row(FileId.VaultDatabases) with { Program = ProgramWay.WindowOrFile }]));
        Assert.Single(SecretProblems([Row(FileId.AiStore) with { KeptAs = KeptAs.PlainJson }]));
        Assert.Single(SecretProblems([Row(FileId.Permissions) with { Program = ProgramWay.BySetting }]));
        Assert.Single(SecretProblems([Row(FileId.Permissions) with { KeptAs = KeptAs.PlainJson }]));
        Assert.Single(SecretProblems([Row(FileId.NetworkConnections) with { KeptAs = KeptAs.PlainJson }]));
        Assert.Single(SecretProblems([Row(FileId.NetworkConnections) with { KeptAs = KeptAs.NotDecided }]));
        Assert.Single(SecretProblems([Row(FileId.NetworkConnections) with { Program = ProgramWay.AsAnyFile }]));
    }

    /// <summary>The maintainer, 2027-01-01: one older version beside each encrypted file, and none of the permissions, which would bring back what was taken away.</summary>
    [Fact]
    public void Every_encrypted_file_has_one_older_version_but_the_permissions()
    {
        Assert.Equal(
            [FileId.AiStore, FileId.Lists, FileId.NetworkConnections, FileId.VaultDatabases, FileId.Workflows],
            FileTable.Rows.Where(row => row.OlderCopy).Select(row => row.Id));
        Assert.False((Row(FileId.Permissions) with { KeptAs = KeptAs.ZipPlainOrSealed }).OlderCopy);
        Assert.False((Row(FileId.AiStore) with { KeptAs = KeptAs.PlainJson }).OlderCopy);

        // An older copy of the connections never opens one that the user shut (the assistant's).
        Assert.EndsWith("in a copy that is brought back every connection starts shut", Row(FileId.NetworkConnections).Holds, StringComparison.Ordinal);

        var page = FileTable.Page().Split('\n');
        Assert.Contains("| one, encrypted where the file is |", page.Single(line => line.StartsWith("| vault.databases |", StringComparison.Ordinal)), StringComparison.Ordinal);
        Assert.Contains("| one, encrypted |", page.Single(line => line.StartsWith("| network.connections |", StringComparison.Ordinal)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_workflow_and_a_utility_someone_shares_each_have_the_ending_of_their_app()
    {
        Assert.Equal(".axworkflow", Row(FileId.SharedWorkflow).Ending);
        Assert.Equal(".axutility", Row(FileId.SharedUtility).Ending);
    }

    [Fact]
    public void A_program_reaches_five_places_and_no_other()
    {
        Assert.Equal(
            [FileId.Settings, FileId.UserFiles, FileId.Lists, FileId.SharedWorkflow, FileId.SharedUtility],
            FileTable.Rows.Where(row => row.Program != ProgramWay.None).Select(row => row.Id));
    }

    /// <summary>What is not decided is exactly this; a cell leaves the list with the maintainer's yes, and none joins it unseen.</summary>
    [Fact]
    public void One_place_and_two_endings_are_not_decided()
    {
        Assert.Equal([FileId.AiStore], FileTable.Rows.Where(row => row.Place == FilePlace.NotDecided).Select(row => row.Id));
        Assert.DoesNotContain(FileTable.Rows, row => row.KeptAs == KeptAs.NotDecided);
        Assert.Equal([FileId.Reports, FileId.NetworkConnections], FileTable.Rows.Where(row => row.Ending == FileTable.NotDecided).Select(row => row.Id));
    }

    [Fact]
    public void The_page_has_a_line_for_every_file()
    {
        var page = FileTable.Page();
        Assert.All(FileTable.Rows, row => Assert.Contains($"\n| {row.Name} |", page, StringComparison.Ordinal));
    }

    private static FileRow Row(FileId id) => FileTable.Of(id);

    private static List<string> Problems(IEnumerable<FileRow> rows)
    {
        var problems = new List<string>();
        foreach (var row in rows)
        {
            var word = row.Name.Split('.')[0];
            if (word != "bundle" && (row.Owner is not { } owner || AppTable.Of(owner).Word != word))
            {
                problems.Add($"{row.Name} is not owned by the app its name says");
            }

            if (!Enum.IsDefined(row.KeptAs) || !Enum.IsDefined(row.Class))
            {
                problems.Add($"{row.Name} has no form or no class");
            }

            var ending = row.Ending.StartsWith('.') ? row.Ending[1..] : "";
            if (!EndingWords.Contains(row.Ending) && (ending.Length == 0 || !ending.All(char.IsAsciiLetterOrDigit)))
            {
                problems.Add($"{row.Name} has not one ending");
            }
            else if (AppTable.Rows.Any(app => app.Ending == row.Ending && app.Id != row.Owner))
            {
                problems.Add($"{row.Name} has the ending of another app");
            }
        }

        return problems;
    }

    private static List<string> OfAFormerApp(IEnumerable<FileRow> rows) =>
        [.. rows.Where(row => FormerApps.Any(name => (row.Path ?? "").Contains(name, StringComparison.OrdinalIgnoreCase)
            || row.Name.StartsWith(name[2..] + ".", StringComparison.OrdinalIgnoreCase))).Select(row => row.Name)];

    /// <summary>The records of what the user granted: sealed as a secret is.</summary>
    private static readonly FileId[] Grants = [FileId.Permissions, FileId.NetworkConnections];

    private static List<string> SecretProblems(IEnumerable<FileRow> rows) =>
        [.. rows.Where(row => (row.Class == DataClass.Secret || Grants.Contains(row.Id))
            && (row.Program != ProgramWay.None || !MayHoldASecret.Contains(row.KeptAs))).Select(row => row.Name)];

    /// <summary>The maintainer's answer of 2027-01-01: what was granted counts on the computer where it was granted, and no copy carries it to another.</summary>
    [Fact]
    public void What_was_granted_is_kept_on_this_computer_alone()
    {
        Assert.Empty(GrantsElsewhere(FileTable.Rows));
        Assert.Equal([FileId.Permissions], GrantsElsewhere([Row(FileId.Permissions) with { Place = FilePlace.Settings }]));
        Assert.Equal([FileId.NetworkConnections], GrantsElsewhere([Row(FileId.NetworkConnections) with { Place = FilePlace.Documents }]));

        // The switches of a database of workflows grant too: in that record, and no part of the database, which can be copied.
        Assert.Contains(WorkflowSwitchTable.KeptIn, Grants);
        Assert.Equal([FileId.Permissions], HoldsSwitches(FileTable.Rows));
        Assert.Equal([FileId.Workflows], HoldsSwitches([Row(FileId.Workflows) with { Holds = "one database of workflows: its workflows, its drafts, its switches" }]));
    }

    private static List<FileId> HoldsSwitches(IEnumerable<FileRow> rows) =>
        [.. rows.Where(row => row.Holds.Contains("switches", StringComparison.Ordinal)).Select(row => row.Id)];

    private static List<FileId> GrantsElsewhere(IEnumerable<FileRow> rows) =>
        [.. rows.Where(row => Grants.Contains(row.Id) && row.Place != FilePlace.ThisComputer).Select(row => row.Id)];

    /// <summary>The maintainer's walk of axVault, 2027-01-01: databases, and beside them only where they are and the titles of the discoverable ones.</summary>
    [Fact]
    public void AxVault_keeps_its_databases_where_they_are_and_the_titles_that_may_show()
    {
        Assert.Equal([FileId.VaultDatabases, FileId.VaultPlaces, FileId.VaultTitles], FileTable.Rows.Where(row => row.Owner == AppId.Vault).Select(row => row.Id));
    }

    /// <summary>A report is sealed for the maintainer as it is written, so that its writer cannot read it again (2027-01-01).</summary>
    [Fact]
    public void A_report_is_sealed_for_another_and_no_other_file_is()
    {
        Assert.Equal([FileId.Reports], SealedForAnother(FileTable.Rows));
        Assert.Empty(SealedForAnother([Row(FileId.Reports) with { KeptAs = KeptAs.SealedZip }]));
    }

    private static List<FileId> SealedForAnother(IEnumerable<FileRow> rows) =>
        [.. rows.Where(row => row.KeptAs == KeptAs.SealedForAnother).Select(row => row.Id)];
}

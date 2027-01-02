using AxKit.Core.Contracts;
using AxKit.TestShared;
using DataClass = AxKit.Core.DataClass;
using Dispatch = AxKit.Core.Dispatch;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the apps holds the fifteen apps of release 6, each once, as the maintainer approved them: its letter,
/// whether it reaches the network, whether programs may reach it. Each check is a reading of rows, tried here on planted
/// rows as well, so that it cannot pass by looking at nothing. The ten apps after release 6 are planned rows beside them,
/// and no app of the program.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class AppRowsAreTheApprovedAppsTests
{
    private static readonly string[] Apps =
    [
        "axAI", "axClipboard", "axEdit", "axFile", "axHelp", "axInbox", "axList", "axNetwork", "axOpen", "axRead",
        "axSettings", "axTerminal", "axUtilities", "axVault", "axWorkflow",
    ];

    private static readonly string[] PlannedApps = ["axBrowse", "axData", "axGraph", "axJournal", "axKeep", "axMail", "axPlan", "axQuiz", "axXray", "axZip"];

    private static readonly string[] Connected = ["axAI", "axNetwork", "axTerminal"];

    private static readonly string[] Protected = ["axAI", "axClipboard", "axHelp", "axInbox", "axNetwork", "axSettings", "axVault", "axWorkflow"];

    [Fact]
    public void Every_app_has_one_row()
    {
        Assert.Empty(AppProblems(AppTable.Rows));

        Assert.NotEmpty(AppProblems([.. AppTable.Rows, AppTable.Of(AppId.File)]));
        Assert.NotEmpty(AppProblems([.. AppTable.Rows.Skip(1)]));
        Assert.NotEmpty(AppProblems([.. AppTable.Rows, AppTable.Of(AppId.File) with { Id = (AppId)99, Name = "axZip" }]));
    }

    [Fact]
    public void No_two_apps_have_one_letter()
    {
        var names = AppTable.Rows.Select(row => row.Name).Concat(AppTable.Planned.Select(row => row.Name)).ToList();
        Assert.Equal(25, names.Count);
        Assert.All(names, name => Assert.StartsWith("ax", name, StringComparison.Ordinal));
        Assert.Empty(LettersTwice(names));
        Assert.Equal('V', AppTable.Of(AppId.Vault).Letter);

        Assert.Equal(["F"], LettersTwice([.. names, "axForms"]));
    }

    /// <summary>What is known of the planned apps.</summary>
    [Fact]
    public void The_planned_apps_are_the_ten_of_the_list()
    {
        Assert.Equal(PlannedApps, AppTable.Planned.Select(row => row.Name));
        Assert.Equal(Enum.GetValues<PlannedAppId>(), AppTable.Planned.Select(row => row.Id));
        Assert.All(AppTable.Planned, row => Assert.Equal(row.Id.ToString().ToLowerInvariant(), row.Word));
        Assert.Equal(["axBrowse", "axMail"], AppTable.Planned.Where(row => row.Network == AppNetwork.Connected).Select(row => row.Name));
        Assert.Equal([PlannedAppId.Browse, PlannedAppId.Mail], ConnectionTable.Planned.Select(row => row.App));
        Assert.All(ConnectionTable.Planned, row => Assert.Equal(AtStart.Shut, row.AtStart));
    }

    /// <summary>
    /// The user never meets an app that is not built: its name and its word start nothing, the list the menus, the Start menu
    /// and the Store are made from does not have it, and no project is there for it.
    /// </summary>
    [Fact]
    public void A_planned_app_is_no_app_of_the_program()
    {
        var root = SourceTexts.RepositoryRoot();
        var projects = new[] { "src", "tests" }.SelectMany(folder => Directory.GetFiles(Path.Combine(root, folder), "*.csproj", SearchOption.AllDirectories))
            .Select(file => Path.GetFileNameWithoutExtension(file)).ToList();
        var program = AppTable.Rows.Select(row => row.Name).Concat(Dispatch.Apps.Select(app => app.Name)).ToList();
        Assert.Contains("AxFile", projects);

        Assert.Empty(Met(AppTable.Planned, program, projects));
        Assert.All(AppTable.Planned, row => Assert.Null(Dispatch.OfVerb(row.Word)));
        Assert.All(AppTable.Planned, row => Assert.Null(Dispatch.ByName(row.Name)));

        Assert.Equal(["axZip"], Met(AppTable.Planned, [.. program, "axZip"], projects));
        Assert.Equal(["axZip"], Met(AppTable.Planned, program, [.. projects, "AxZip_backend"]));
        Assert.Equal(["axZip"], Met(AppTable.Planned, program, [.. projects, "AxZip.Tests"]));

        static List<string> Met(IEnumerable<PlannedAppRow> planned, List<string> program, List<string> projects) =>
        [
            .. planned.Select(row => row.Name).Where(name => program.Contains(name, StringComparer.OrdinalIgnoreCase)
                || projects.Any(project => project.Split('.', '_')[0].Equals(name, StringComparison.OrdinalIgnoreCase))),
        ];
    }

    [Fact]
    public void The_connected_and_the_protected_apps_are_those_the_maintainer_named()
    {
        Assert.Equal(Connected, ConnectedOf(AppTable.Rows));
        Assert.Equal(Protected, ProtectedOf(AppTable.Rows));

        var planted = AppTable.Rows
            .Select(row => row.Id == AppId.File ? row with { Network = AppNetwork.Connected, Access = AppAccess.Protected } : row)
            .ToList();
        Assert.NotEqual(Connected, ConnectedOf(planted));
        Assert.NotEqual(Protected, ProtectedOf(planted));
    }

    [Fact]
    public void Every_kind_of_file_and_every_ending_has_one_app()
    {
        Assert.Empty(FileProblems(AppTable.Rows));

        Assert.Single(FileProblems([.. AppTable.Rows, AppTable.Of(AppId.Terminal) with { OpensFirst = [FileKind.Zip] }]));
        Assert.Single(FileProblems([.. AppTable.Rows, AppTable.Of(AppId.Terminal) with { Ending = ".axlist" }]));
    }

    /// <summary>The maintainer's answers of 2027-01-01: every other app goes to the window that is there.</summary>
    [Fact]
    public void A_second_start_opens_another_window_in_these_apps()
    {
        Assert.Equal([AppId.Ai, AppId.Edit, AppId.File, AppId.List, AppId.Terminal], Of(SecondStart.NewWindow));
        Assert.Equal(
            [
                AppId.Clipboard, AppId.Help, AppId.Inbox, AppId.Network, AppId.Open, AppId.Read, AppId.Settings, AppId.Utilities,
                AppId.Vault, AppId.Workflow,
            ],
            Of(SecondStart.TheWindowThere));
        Assert.Empty(Of(SecondStart.NotDecided));

        static IEnumerable<AppId> Of(SecondStart start) => AppTable.Rows.Where(row => row.SecondStart == start).Select(row => row.Id);
    }

    /// <summary>An app that opens a kind of file is offered on it, and a folder is offered where an app starts on one.</summary>
    [Fact]
    public void An_app_is_offered_on_what_it_can_be_started_on()
    {
        Assert.Empty(WrongOffers(AppTable.Rows));
        Assert.Equal(["axFile"], WrongOffers([AppTable.Of(AppId.File) with { OfferedOn = [FileKind.Folder] }]));
        Assert.Equal(["axOpen"], WrongOffers([AppTable.Of(AppId.Open) with { OfferedOn = [FileKind.Folder] }]));

        static List<string> WrongOffers(IEnumerable<AppRow> rows) =>
        [
            .. rows.Where(row => row.OpensFirst.Except(row.OfferedOn).Any()
                || row.OfferedOn.Contains(FileKind.Folder) != (row.StartsOn is StartsOn.Folder or StartsOn.FileOrFolder)).Select(row => row.Name),
        ];
    }

    /// <summary>Two windows of one type are told apart by their app's notes.</summary>
    [Fact]
    public void No_two_apps_of_one_type_of_window_have_one_figure()
    {
        Assert.Empty(SharedFigures(AppTable.Rows));
        Assert.Equal([AppId.Help, AppId.Inbox, AppId.Network, AppId.Settings, AppId.Utilities], AppTable.Rows.Where(row => row.Figure is null).Select(row => row.Id));
        Assert.Equal(["axFile, axList"], SharedFigures([AppTable.Of(AppId.File), AppTable.Of(AppId.List) with { Figure = AppTable.Of(AppId.File).Figure }]));

        static List<string> SharedFigures(IEnumerable<AppRow> rows) =>
        [
            .. rows.Where(row => row.Figure is not null).GroupBy(row => (WindowTable.Rows.First(window => window.App == row.Id).Type, row.Figure))
                .Where(group => group.Count() > 1).Select(group => string.Join(", ", group.Select(row => row.Name))),
        ];
    }

    /// <summary>
    /// An app that keeps a file with a secret in it is closed to every program (the assistant's reading of the decision of the
    /// protected apps). The one exception is axList's, the maintainer's own key for outside reports, sealed by a passphrase.
    /// </summary>
    [Fact]
    public void An_app_that_keeps_a_secret_is_protected()
    {
        Assert.Empty(OpenWithASecret(AppTable.Rows));
        Assert.Equal([AppId.Vault], OpenWithASecret([AppTable.Of(AppId.Vault) with { Access = AppAccess.Ordinary }]));

        static List<AppId> OpenWithASecret(IEnumerable<AppRow> rows) =>
            [.. rows.Where(row => row.Access == AppAccess.Ordinary && FileTable.Rows.Any(file => file.Class == DataClass.Secret && file.Owner == row.Id && file.Id != FileId.ListApprovalKey)).Select(row => row.Id)];
    }

    [Fact]
    public void The_page_has_a_line_for_every_app()
    {
        var page = AppTable.Page();
        Assert.All(AppTable.Rows, row => Assert.Contains($"\n| {row.Name} | {row.Letter} |", page, StringComparison.Ordinal));
        Assert.Contains("not decided", page, StringComparison.Ordinal);
    }

    private static List<string> AppProblems(IReadOnlyList<AppRow> rows)
    {
        var names = rows.Select(row => row.Name).ToList();
        return
        [
            .. Apps.Where(name => names.Count(one => one == name) != 1),
            .. names.Except(Apps),
            .. rows.Where(row => row.Id.ToString().ToLowerInvariant() != row.Word).Select(row => row.Name),
        ];
    }

    private static List<string> FileProblems(IReadOnlyList<AppRow> rows) =>
    [
        .. Enum.GetValues<FileKind>().Where(kind => rows.Count(row => row.OpensFirst.Contains(kind)) != 1).Select(kind => kind.ToString()),
        .. rows.Where(row => row.Ending is not null).GroupBy(row => row.Ending).Where(group => group.Count() > 1).Select(group => group.Key!),
    ];

    private static List<string> LettersTwice(IEnumerable<string> names) =>
        [.. names.GroupBy(AppTable.Letter).Where(group => group.Count() > 1).Select(group => group.Key.ToString())];

    private static List<string> ConnectedOf(IEnumerable<AppRow> rows) =>
        [.. rows.Where(row => row.Network == AppNetwork.Connected).Select(row => row.Name)];

    private static List<string> ProtectedOf(IEnumerable<AppRow> rows) =>
        [.. rows.Where(row => row.Access == AppAccess.Protected).Select(row => row.Name)];
}

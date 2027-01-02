using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// What carries a password, a picture or a selection, by the maintainer's walks of 2027-01-01: one connection sets a
/// password, and never by the clipboard; a picture is axHelp's alone, or a file axRead reads, and reaches no AI, no
/// program and no workflow; a selection goes to a window by the user's own key. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class PicturesPasswordsAndSelectionsTests
{
    /// <summary>The connections that carry each, by id; one that joins them joins this list.</summary>
    private static readonly Dictionary<Carried, ConnectionId[]> Approved = new()
    {
        [Carried.Password] = [ConnectionId.PasswordSet],
        [Carried.Picture] = [ConnectionId.TextReader, ConnectionId.OwnPicture, ConnectionId.PictureToReader, ConnectionId.Screenshot],
        [Carried.Selection] =
        [
            ConnectionId.FlowToAddress, ConnectionId.HelpToAi, ConnectionId.KeyToAi, ConnectionId.FlowToTerminal, ConnectionId.SearchRound, ConnectionId.SearchToFlow,
            ConnectionId.PickToList, ConnectionId.PickToHelp, ConnectionId.Paste, ConnectionId.Selection,
        ],
    };

    [Fact]
    public void These_connections_alone_carry_a_password_a_picture_or_a_selection()
    {
        foreach (var (carried, ids) in Approved)
        {
            Assert.Equal(ids, ConnectionTable.Rows.Where(row => row.Carries == carried).Select(row => row.Id));
        }

        // What a row says in words of a picture, a password or a selection, its column says too, and none can lose its mark.
        Assert.Empty(SaidAndNotCarried(ConnectionTable.Rows));
        Assert.All(Approved.Values.SelectMany(ids => ids), id =>
            Assert.Equal([id], SaidAndNotCarried([ConnectionTable.Of(id) with { Carries = Carried.NoneOfThese }])));
        Assert.Single(SaidAndNotCarried([ConnectionTable.Of(ConnectionId.HelpToAi) with { Sent = "the request, a picture" }]));
        Assert.Single(SaidAndNotCarried([ConnectionTable.Of(ConnectionId.ClipboardSecret) with { Sent = "a password" }]));
        Assert.Single(SaidAndNotCarried([ConnectionTable.Of(ConnectionId.Tools) with { ComesBack = "the selected text" }]));
    }

    [Fact]
    public void A_password_goes_into_a_field_by_the_users_key_and_never_by_the_clipboard()
    {
        Assert.Empty(PasswordProblems(ConnectionTable.Rows));

        var row = ConnectionTable.Of(ConnectionId.PasswordSet);
        Assert.Single(PasswordProblems([row with { Kind = ConnectionKind.Clipboard }]));
        Assert.Single(PasswordProblems([row with { From = ConnectionEnd.AskingProgram }]));
        Assert.Single(PasswordProblems([row with { To = ConnectionEnd.In(WindowId.AiChat) }]));
        Assert.Single(PasswordProblems([row with { StartedBy = StartedBy.WorkflowRun }]));
    }

    [Fact]
    public void A_picture_reaches_no_AI_no_program_that_asks_and_no_workflow()
    {
        Assert.Empty(PictureProblems(ConnectionTable.Rows));

        Assert.Single(PictureProblems([ConnectionTable.Of(ConnectionId.HelpToAi) with { Carries = Carried.Picture }]));
        Assert.Single(PictureProblems([ConnectionTable.Of(ConnectionId.Tools) with { Carries = Carried.Picture }]));
        Assert.Single(PictureProblems([ConnectionTable.Of(ConnectionId.FlowToWindow) with { Carries = Carried.Picture }]));
        Assert.Single(PictureProblems([ConnectionTable.Of(ConnectionId.Screenshot) with { From = ConnectionEnd.In(WindowId.FileFolder) }]));
        Assert.Contains(Act.TakeAPicture, PermissionTable.NoProgramDoes);
        Assert.Equal([PermissionId.NoProgram], PermissionTable.Rows.Where(row => row.Asks.Contains(Act.TakeAPicture)).Select(row => row.Id));
    }

    [Fact]
    public void A_selection_is_taken_by_the_apps_whose_key_takes_one()
    {
        var takes = AppTable.Rows.Where(row => row.TakenAtItsKey is TakenAtItsKey.Selection or TakenAtItsKey.SelectionOrPicture).Select(row => row.Id);
        Assert.Equal(takes.Order(), ConnectionTable.Of(ConnectionId.Selection).From.Apps.Distinct().Order());
        Assert.Equal([AppId.Help], AppTable.Rows.Where(row => row.TakenAtItsKey == TakenAtItsKey.SelectionOrPicture).Select(row => row.Id));
        Assert.DoesNotContain(AppId.Clipboard, takes);

        // By the user's own key, and into a command line or a web address only by a run that asks first and shows it whole.
        Assert.Equal([ConnectionId.FlowToAddress, ConnectionId.FlowToTerminal], NotByTheUser(ConnectionTable.Rows));
        Assert.Single(NotByTheUser([ConnectionTable.Of(ConnectionId.SearchRound) with { StartedBy = StartedBy.Itself }]));
        Assert.All(new[] { ConnectionTable.Of(ConnectionId.FlowToAddress), ConnectionTable.Of(ConnectionId.FlowToTerminal) }, row =>
        {
            Assert.Equal((StartedBy.WorkflowRun, ConnectionAsks.ByPermission), (row.StartedBy, row.Asks));
            Assert.Contains("shown whole in the question", row.Sent, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// The maintainer, 2027-01-01: one rule for every key that takes the selection. In a window of a protected app the app
    /// that receives asks first and reads after the yes alone, and a password field gives nothing.
    /// </summary>
    [Fact]
    public void A_selection_of_a_protected_app_is_read_only_after_a_yes()
    {
        Assert.Empty(ReadUnasked(ConnectionTable.Rows));
        Assert.Equal([ConnectionId.Selection], ReadUnasked([ConnectionTable.Of(ConnectionId.Selection) with { Asks = ConnectionAsks.No }]));
        Assert.Contains("of a hidden field nothing", ConnectionTable.Of(ConnectionId.Selection).ComesBack, StringComparison.Ordinal);

        // It is asked for and never fetched by the keys of a copy, and where there is none that is said (the maintainer, 2027-01-01).
        Assert.Equal("a question to its window, and never a key", ConnectionTable.Of(ConnectionId.Selection).Sent);
        Assert.Contains("or that none was found", ConnectionTable.Of(ConnectionId.Selection).ComesBack, StringComparison.Ordinal);
        Assert.Equal([ConnectionId.Selection], ConnectionTable.Rows.Where(row => row.Asks == ConnectionAsks.FirstInAProtectedApp).Select(row => row.Id));
    }

    /// <summary>
    /// A command line can be read by every program of the user, so no start of a program carries the selected text, but the
    /// address a workflow opens, which the user saw whole and agreed to (the maintainer, 2027-01-01).
    /// </summary>
    [Fact]
    public void A_selection_never_goes_on_the_command_line_of_a_start_but_in_an_address_the_user_saw()
    {
        Assert.Equal([ConnectionId.FlowToAddress], OnACommandLine(ConnectionTable.Rows));
        Assert.Equal([ConnectionId.AxKit], OnACommandLine([ConnectionTable.Of(ConnectionId.AxKit) with { Carries = Carried.Selection }]));
    }

    private static List<ConnectionId> ReadUnasked(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Kind == ConnectionKind.Windows && Says(row with { Sent = "" }, "selected text") && row.Asks != ConnectionAsks.FirstInAProtectedApp).Select(row => row.Id)];

    private static List<ConnectionId> OnACommandLine(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Kind == ConnectionKind.Program && row.Carries == Carried.Selection).Select(row => row.Id)];

    /// <summary>A picture of the whole screen shows no more of axKit than the windows' own pictures do, and stays in memory on its way to the reader.</summary>
    [Fact]
    public void A_picture_covers_what_is_private_and_is_never_a_path()
    {
        var screen = ConnectionTable.Of(ConnectionId.Screenshot).ComesBack;
        Assert.Contains("private covered, as in its own picture", screen, StringComparison.Ordinal);
        Assert.Contains("a protected one is left out", screen, StringComparison.Ordinal);

        var reader = ConnectionTable.Of(ConnectionId.PictureToReader);
        Assert.Equal([AppId.Help], reader.From.Apps);
        Assert.Equal(EndKind.BackgroundProcess, reader.To.Kind);
        Assert.Contains("in memory and never as a path", reader.Sent, StringComparison.Ordinal);
        Assert.True(ConnectionTable.Of(ConnectionId.TextReader).From.BackgroundToo);
    }

    private static List<ConnectionId> NotByTheUser(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Carries == Carried.Selection && row.StartedBy != StartedBy.User).Select(row => row.Id)];

    private static List<ConnectionId> SaidAndNotCarried(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => (Says(row, "picture") && row.Carries != Carried.Picture && row.Id != ConnectionId.HiddenInPictures)
            || (Says(row, "password") && row.Carries != Carried.Password)
            || (Says(row, "selected text") && row.Carries != Carried.Selection)).Select(row => row.Id)];

    private static bool Says(ConnectionRow row, string word) =>
        row.Sent.Contains(word, StringComparison.Ordinal) || row.ComesBack.Contains(word, StringComparison.Ordinal);

    private static List<ConnectionId> PasswordProblems(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Carries == Carried.Password
            && (row.Kind != ConnectionKind.Windows || row.StartedBy != StartedBy.User || !row.From.Apps.SequenceEqual([AppId.Vault]) || row.To.Apps.Count > 0))
            .Select(row => row.Id)];

    private static List<ConnectionId> PictureProblems(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Carries == Carried.Picture
            && (row.From.Kind != EndKind.Named
                || row.From.Apps.Any(app => app is not (AppId.Help or AppId.Read))
                || row.To.Apps.Contains(AppId.Ai)
                || row.StartedBy is StartedBy.AskingProgram or StartedBy.WorkflowRun)).Select(row => row.Id)];
}

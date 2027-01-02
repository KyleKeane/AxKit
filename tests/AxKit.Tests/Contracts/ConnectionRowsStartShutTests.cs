using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the connections: every approved one once; only a connected app reaches off this computer, each such
/// connection starts shut, and the two switches stop what the maintainer said they stop. Each reading is tried on
/// planted rows as well.
/// </summary>
[Trait("Holds", "local-first")]
public sealed class ConnectionRowsStartShutTests
{
    /// <summary>The ids of the approved table, with the rows added to it, in its order.</summary>
    private const string Approved =
        "net.update-check net.update-get net.blocklist net.report net.model-get net.chat "
        + "prog.claude prog.claude-auth prog.claude-add prog.mcp-server prog.llama prog.firewall prog.installer prog.update-run "
        + "prog.shell prog.windows prog.address prog.flow-address prog.user-program prog.ocr prog.service prog.axkit prog.axkit-admin "
        + "conn.tools conn.api conn.auto conn.broker-flow conn.axhelp-window conn.own-picture conn.axhelp-ai conn.key-ai conn.flow-window "
        + "conn.flow-terminal conn.axhelp-flow conn.axhelp-row conn.ai-flow conn.ai-util conn.ai-draft conn.inbox conn.approved-line "
        + "conn.net-state conn.report-hand conn.background conn.flow-shared conn.tools-flow conn.search-round conn.search-flow conn.pick-list conn.pick-axhelp conn.axhelp-reader "
        + "msg.hand-over msg.said msg.door clip.history clip.copy clip.secret clip.program "
        + "win.paste win.password win.selection win.screenshot win.open-windows win.hotkeys win.signin nvda.say nvda.read nvda.end win.hidden win.crash";

    /// <summary>What reaches off this computer with the switch for the network off: the user's own shell, and axKit says so.</summary>
    private static readonly ConnectionId[] GoesOnWithNetworkOff = [ConnectionId.Shell];

    /// <summary>
    /// What stands at axAI and no AI takes part in: the rule that shuts a server off from the network, the question
    /// whether a connection is open, the words that go from one search window to the next, and the selection, which every
    /// search window takes.
    /// </summary>
    private static readonly ConnectionId[] GoesOnWithAiOff =
        [ConnectionId.Firewall, ConnectionId.NetworkState, ConnectionId.SearchRound, ConnectionId.Selection];

    private static readonly StoppedBy[] ByAi = [StoppedBy.Ai, StoppedBy.Either, StoppedBy.AiAndNetworkBeyondThisComputer];

    private static readonly StoppedBy[] ByNetwork =
        [StoppedBy.Network, StoppedBy.Either, StoppedBy.AiAndNetworkBeyondThisComputer, StoppedBy.NetworkAndAiWhereAnAiStartedIt];

    [Fact]
    public void Every_approved_connection_has_one_row()
    {
        Assert.Equal(Enum.GetValues<ConnectionId>(), ConnectionTable.Rows.Select(row => row.Id));
        Assert.Equal(Approved.Split(' '), ConnectionTable.Rows.Select(row => row.Name));
        Assert.Equal(69,ConnectionTable.Rows.Select(row => row.Name).Distinct().Count());
        Assert.Empty(ConnectionTable.LaterNames.Intersect(ConnectionTable.Rows.Select(row => row.Name)));
    }

    [Fact]
    public void Only_a_connected_app_reaches_off_this_computer()
    {
        Assert.Empty(OwnerProblems(ConnectionTable.Rows));

        var row = ConnectionTable.Of(ConnectionId.UpdateCheck);
        Assert.Single(OwnerProblems([row with { From = ConnectionEnd.In(WindowId.FileFolder) }]));
        Assert.Single(OwnerProblems([row with { From = ConnectionEnd.In(WindowId.NetworkMain, WindowId.HelpAsk) }]));
        Assert.Single(OwnerProblems([row with { From = ConnectionEnd.InAndBackground(WindowId.NetworkMain) }]));
        Assert.Single(OwnerProblems([row with { From = ConnectionEnd.EveryWindow }]));
        Assert.Single(OwnerProblems([row with { Reaches = Reaches.ThisComputer }]));
    }

    [Fact]
    public void Every_connection_off_this_computer_starts_shut()
    {
        Assert.Empty(OpenAtStart(ConnectionTable.Rows));

        Assert.Equal([ConnectionId.Chat], OpenAtStart([ConnectionTable.Of(ConnectionId.Chat) with { AtStart = AtStart.NoEntry }]));
        Assert.Equal([ConnectionId.Claude], OpenAtStart([ConnectionTable.Of(ConnectionId.Claude) with { AtStart = AtStart.NoEntry }]));
    }

    [Fact]
    public void Nothing_reaches_off_this_computer_by_itself()
    {
        Assert.Empty(ByItself(ConnectionTable.Rows));

        var row = ConnectionTable.Of(ConnectionId.UpdateCheck);
        Assert.Single(ByItself([row with { StartedBy = StartedBy.Itself }]));
        Assert.Single(ByItself([row with { StartedBy = StartedBy.UserOrSignIn }]));
    }

    [Fact]
    public void Network_off_stops_everything_off_this_computer_but_the_users_shell()
    {
        Assert.Equal(GoesOnWithNetworkOff, PastNetworkOff(ConnectionTable.Rows));
        Assert.Equal(StoppedBy.NetworkAndAiWhereAnAiStartedIt, ConnectionTable.Of(ConnectionId.FlowToTerminal).StoppedBy);

        // A model on this computer still answers.
        Assert.Equal(StoppedBy.AiAndNetworkBeyondThisComputer, ConnectionTable.Of(ConnectionId.Chat).StoppedBy);
        Assert.Equal(StoppedBy.Ai, ConnectionTable.Of(ConnectionId.Llama).StoppedBy);

        Assert.Single(PastNetworkOff([ConnectionTable.Of(ConnectionId.McpServer) with { StoppedBy = StoppedBy.Ai }]));
    }

    /// <summary>Everything a run of a workflow does outside its own windows stops with the switch for AI where an AI started the run.</summary>
    [Fact]
    public void A_run_an_AI_started_is_stopped_by_AI_off()
    {
        StoppedBy[] whereAnAiStartedIt = [StoppedBy.AiWhereAnAiStartedIt, StoppedBy.NetworkAndAiWhereAnAiStartedIt];
        Assert.Equal(
            [ConnectionId.FlowToAddress, ConnectionId.FlowToWindow, ConnectionId.FlowToTerminal, ConnectionId.SharedRunner],
            ConnectionTable.Rows.Where(row => whereAnAiStartedIt.Contains(row.StoppedBy)).Select(row => row.Id));
    }

    [Fact]
    public void Each_request_of_axKits_own_goes_over_https_beyond_this_computer()
    {
        Assert.Empty(NotOverHttps(ConnectionTable.Rows));
        Assert.Equal([ConnectionId.Chat], ConnectionTable.Rows.Where(row => row.Over == Over.HttpsBeyondThisComputer).Select(row => row.Id));

        Assert.Single(NotOverHttps([ConnectionTable.Of(ConnectionId.Report) with { Over = Over.NoRequest }]));
        Assert.Single(NotOverHttps([ConnectionTable.Of(ConnectionId.Report) with { Over = Over.HttpsBeyondThisComputer }]));
        Assert.Single(NotOverHttps([ConnectionTable.Of(ConnectionId.Chat) with { Over = Over.NoRequest }]));
        Assert.Single(NotOverHttps([ConnectionTable.Of(ConnectionId.Shell) with { Over = Over.Https }]));
    }

    [Fact]
    public void AI_off_stops_axAI_and_every_program_that_asks_and_nothing_of_the_users_own()
    {
        Assert.Equal(GoesOnWithAiOff, PastAiOff(ConnectionTable.Rows));
        Assert.Empty(StoppedWithoutAi(ConnectionTable.Rows));

        Assert.Single(PastAiOff([ConnectionTable.Of(ConnectionId.Tools) with { StoppedBy = StoppedBy.Neither }]));
        Assert.Single(PastAiOff([ConnectionTable.Of(ConnectionId.HelpToAi) with { StoppedBy = StoppedBy.Neither }]));
        Assert.Single(StoppedWithoutAi([ConnectionTable.Of(ConnectionId.HelpToWindow) with { StoppedBy = StoppedBy.Ai }]));
        Assert.Single(StoppedWithoutAi([ConnectionTable.Of(ConnectionId.Automation) with { StoppedBy = StoppedBy.Ai }]));
    }

    [Fact]
    public void What_a_program_asks_for_goes_by_the_permissions()
    {
        Assert.Empty(Unasked(ConnectionTable.Rows));

        Assert.Single(Unasked([ConnectionTable.Of(ConnectionId.ClipboardProgram) with { Asks = ConnectionAsks.No }]));
    }

    [Fact]
    public void The_page_has_a_line_for_every_connection()
    {
        var page = ConnectionTable.Page();
        Assert.All(ConnectionTable.Rows, row => Assert.Contains($"\n| {row.Name} |", page, StringComparison.Ordinal));
    }

    /// <summary>A row that leaves this computer comes from the windows of connected apps alone, and never from the process without a window as well.</summary>
    private static List<ConnectionId> OwnerProblems(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Reaches == Reaches.ThisComputer
            ? row.Kind == ConnectionKind.Network
            : row.From.Kind != EndKind.Named || row.From.BackgroundToo || row.From.Apps.Any(app => AppTable.Of(app).Network != AppNetwork.Connected)).Select(row => row.Id)];

    private static List<ConnectionId> OpenAtStart(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => (row.Reaches == Reaches.ThisComputer) != (row.AtStart == AtStart.NoEntry)).Select(row => row.Id)];

    private static List<ConnectionId> ByItself(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Reaches != Reaches.ThisComputer && row.StartedBy is not (StartedBy.User or StartedBy.PartOfAnother)).Select(row => row.Id)];

    private static List<ConnectionId> PastNetworkOff(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Reaches != Reaches.ThisComputer && !ByNetwork.Contains(row.StoppedBy)).Select(row => row.Id)];

    /// <summary>A request to the internet is over https; one that may stay on this computer is so beyond it; no other row makes a request.</summary>
    private static List<ConnectionId> NotOverHttps(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.Over != (row.Kind != ConnectionKind.Network ? Over.NoRequest
            : row.Reaches == Reaches.Internet ? Over.Https : Over.HttpsBeyondThisComputer)).Select(row => row.Id)];

    private static List<ConnectionId> PastAiOff(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => (row.From.Kind == EndKind.AskingProgram || row.From.Apps.Concat(row.To.Apps).Contains(AppId.Ai))
            && !ByAi.Contains(row.StoppedBy)).Select(row => row.Id)];

    /// <summary>The rows of axHelp's and of a workflow's that AI off would stop though no AI is at either end.</summary>
    private static List<ConnectionId> StoppedWithoutAi(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => (row.From.Kind == EndKind.WorkflowRun || row.From.Apps.Any(app => app is AppId.Help or AppId.Workflow))
            && !row.To.Apps.Contains(AppId.Ai) && ByAi.Contains(row.StoppedBy)).Select(row => row.Id)];

    private static List<ConnectionId> Unasked(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.From.Kind == EndKind.AskingProgram && row.Asks != ConnectionAsks.ByPermission).Select(row => row.Id)];
}

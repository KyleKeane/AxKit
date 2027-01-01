using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// Every row that starts an outside program which goes to the network starts shut and is stopped by the switch for the
/// network. Which rows those are is written here by id and never read from the row's own Reaches, and a start of a
/// program on neither list fails. Tried on planted rows as well.
/// </summary>
[Trait("Holds", "local-first")]
public sealed class ProgramsThatReachTheNetworkStartShutTests
{
    private static readonly ConnectionId[] GoToTheNetwork =
    [
        ConnectionId.Claude, ConnectionId.ClaudeAuth, ConnectionId.ClaudeAdd, ConnectionId.McpServer, ConnectionId.Installer, ConnectionId.Shell,
    ];

    /// <summary>The one the switch does not stop, as the maintainer decided: axKit says so as the switch is turned off.</summary>
    private const ConnectionId PastTheSwitch = ConnectionId.Shell;

    /// <summary>The other starts, each with why it has no entry in axNetwork.</summary>
    private static readonly Dictionary<ConnectionId, string> HaveNoEntry = new()
    {
        [ConnectionId.Llama] = "the model's server on this computer, which answers with the network off, as the maintainer decided; the rule of prog.firewall keeps it from the network only where the user added that rule, and without it nothing of axKit's does",
        [ConnectionId.Firewall] = "Windows PowerShell with axKit's own line, which adds one rule",
        [ConnectionId.UpdateRun] = "the release that net.update-get brought and checked",
        [ConnectionId.Keepass] = "KeePassXC's command line tool, which works on a file",
        [ConnectionId.WindowsOpens] = "Windows opens what the user's own key named; a browser's request is the browser's",
        [ConnectionId.UsersProgram] = "a program the user picked and started, which is theirs",
        [ConnectionId.TextReader] = "Windows' text reader on one picture",
        [ConnectionId.Service] = "a service of Windows the user started",
        [ConnectionId.AxKit] = "axKit itself, whose requests are rows of their own",
    };

    [Fact]
    public void Every_start_of_a_program_is_on_one_of_the_two_lists()
    {
        var starts = ConnectionTable.Rows.Where(row => row.Kind == ConnectionKind.Program).Select(row => row.Id);
        Assert.Equal(starts.Order(), GoToTheNetwork.Concat(HaveNoEntry.Keys).Order());
    }

    [Fact]
    public void Every_program_that_goes_to_the_network_starts_shut_and_is_stopped_by_its_switch()
    {
        Assert.Empty(Problems(GoToTheNetwork.Select(ConnectionTable.Of)));
        Assert.Equal(StoppedBy.Neither, ConnectionTable.Of(PastTheSwitch).StoppedBy);

        foreach (var id in GoToTheNetwork)
        {
            // What the row says of its own reach changes nothing.
            var row = ConnectionTable.Of(id) with { Reaches = Reaches.ThisComputer };
            Assert.Empty(Problems([row]));
            Assert.Equal([id], Problems([row with { AtStart = AtStart.NoEntry }]));
            if (id != PastTheSwitch)
            {
                Assert.Equal([id], Problems([row with { StoppedBy = StoppedBy.Ai }]));
            }
        }
    }

    private static List<ConnectionId> Problems(IEnumerable<ConnectionRow> rows) =>
        [.. rows.Where(row => row.AtStart == AtStart.NoEntry
            || (row.Id != PastTheSwitch && row.StoppedBy is not (StoppedBy.Network or StoppedBy.Either))).Select(row => row.Id)];
}

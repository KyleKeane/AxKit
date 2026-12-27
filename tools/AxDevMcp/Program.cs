using System.Text;

namespace AxDevMcp;

/// <summary>
/// The development MCP's program (docs/axKit/dev-mcp.md): <c>AxDevMcp.exe dev</c> or <c>AxDevMcp.exe coordinator</c>,
/// started by an MCP client in the folder it serves, speaking MCP on standard input and output until the input ends.
/// </summary>
public static class Program
{
    /// <summary>What the program says on its error output when it is not given its one argument.</summary>
    public const string Usage = "Give the server: AxDevMcp.exe dev, or AxDevMcp.exe coordinator (docs/axKit/dev-mcp.md DM-1.2).";

    public static int Main(string[] args)
    {
        if (args.Length != 1 || args[0] is not (DevServer.Dev or DevServer.Coordinator))
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }

        var folder = Environment.CurrentDirectory;
        var usageLog = Environment.GetEnvironmentVariable(UsageLog.Variable) is { Length: > 0 } named ? named : UsageLog.DefaultPath;
        var server = new DevServer(args[0], folder, Environment.GetEnvironmentVariable(DevServer.AgentVariable), Environment.GetEnvironmentVariable(DevServer.RoleVariable), usageLog);
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        server.Serve(input, output);
        return 0;
    }
}

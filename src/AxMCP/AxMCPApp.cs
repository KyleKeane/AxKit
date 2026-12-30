using AxMCP.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxMCP;

/// <summary>
/// axMCP's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe mcpclient [&lt;folder&gt;]</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the one path of the command line, the
/// settings and <see cref="MCPForm"/>.
/// </summary>
public static class AxMCPApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxMCP).Name;

    public const string Usage = """
        Usage: AxKit mcpclient [<folder>]
               axmcp [<folder>]  the same, as the installed console command

          <folder>  what axMCP opens; without one, nothing
          --help, --version  this text, or the version
        """;

    public static void Run(string[] args)
    {
        // Security rule SR-124: Every other app that holds a secret in memory asks Windows to leave the heap out of its crash report.
        // First, before AppHost.Run makes anything: a server's environment values and command line, which can be tokens (AX-11.14a).
        CrashReport.LeaveHeapOut();
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (!AppHost.OnePath(Name, "folder", Usage, arguments, out var path))
            {
                return null;
            }

            var settings = MCPSettings.Load(MCPSettings.DefaultPath, out var settingsError);
            return new MCPForm(path, settings, settingsError);
        });
    }
}

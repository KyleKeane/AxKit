using AxWorkflow.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxWorkflow;

/// <summary>
/// axWorkflow's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe workflow [&lt;folder&gt;]</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the one path of the command line, the
/// settings and <see cref="AutomateForm"/>.
/// </summary>
public static class AxWorkflowApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxWorkflow).Name;

    public const string Usage = """
        Usage: AxKit workflow [<folder>]
               axWorkflow [<folder>]  the same, as the installed console command

          <folder>  what axWorkflow opens; without one, nothing
          --help, --version  this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (!AppHost.OnePath(Name, "folder", Usage, arguments, out var path))
            {
                return null;
            }

            var settings = AutomateSettings.Load(AutomateSettings.DefaultPath, out var settingsError);
            return new AutomateForm(path, settings, settingsError);
        });
}

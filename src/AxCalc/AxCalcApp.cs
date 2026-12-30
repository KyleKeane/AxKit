using AxCalc.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxCalc;

/// <summary>
/// axCalc's entry point inside axKit (docs/axKit/SPEC.md AX-1.7; SPEC.md AC-1.2): <c>AxKit.exe calc</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the settings and <see cref="CalcForm"/>.
/// A calculator takes no path; any argument is reported with the usage text.
/// </summary>
public static class AxCalcApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxCalc).Name;

    public const string Usage = """
        Usage: axKit calc
               axcalc            the same, as the installed console command

          --help, --version  this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (arguments.Length > 0)
            {
                AppHost.BadCommandLine(Name, $"axCalc takes no arguments: {string.Join(" ", arguments)}", Usage);
                return null;
            }

            var settings = CalcSettings.Load(CalcSettings.DefaultPath, out var settingsError);
            return new CalcForm(settings, settingsError);
        });
}

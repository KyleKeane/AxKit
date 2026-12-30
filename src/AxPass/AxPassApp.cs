using AxKit.Core;
using AxKit.Forms;
using AxPass.Core;

namespace AxPass;

/// <summary>
/// axPass's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe pass [&lt;database&gt;]</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the one path of the command line, the
/// settings and <see cref="PassForm"/>.
/// </summary>
public static class AxPassApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxPass).Name;

    public const string Usage = """
        Usage: axKit pass [<database>]
               axpass [<database>]  the same, as the installed console command

          <database>        a KeePass database (.kdbx); without one, the database of the last run
          --help, --version this text, or the version
        """;

    public static void Run(string[] args)
    {
        // Security rule SR-85: axPass asks Windows to leave the heap out of its crash report.
        // A crash report of this process never carries its memory, which can hold a password (AxKit.Core/CrashReport).
        CrashReport.LeaveHeapOut();
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (!AppHost.OnePath(Name, "database", Usage, arguments, out var path))
            {
                return null;
            }

            var settings = PassSettings.Load(PassSettings.DefaultPath, out var settingsError);
            return new PassForm(path, settings, settingsError);
        });
    }
}

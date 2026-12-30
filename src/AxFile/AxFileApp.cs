using AxFile.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxFile;

/// <summary>
/// axFile's entry point inside axKit (docs/axKit/SPEC.md AX-1.7; SPEC.md AF-1.2): <c>AxKit.exe file [&lt;folder or file&gt;]</c>
/// calls <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the one path of the command line,
/// the settings and <see cref="FileForm"/>.
/// </summary>
public static class AxFileApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxFile).Name;

    public const string Usage = """
        Usage: axKit file [<folder or file>]
               axfile [<folder or file>]  the same, as the installed console command

          <folder or file>  the folder to list; a file opens its folder with the file selected. Without one, the last folder opened
          --help, --version this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (!AppHost.OnePath(Name, "folder or file", Usage, arguments, out var path))
            {
                return null;
            }

            // A file manager holds no folder open (AF-1.2): a folder that is a process's current directory cannot
            // be renamed or moved while the process runs, and the apps started from here inherit this one's.
            // The path of the command line is already full (OnePath), so nothing relative is lost.
            try
            {
                Environment.CurrentDirectory = AppContext.BaseDirectory;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // The exception's type alone, never a path (AF-8.2).
                Log.Error($"The working directory could not be moved off the user's folders ({ex.GetType().Name})");
            }

            var settings = FileSettings.Load(FileSettings.DefaultPath, out var settingsError);
            return new FileForm(path, settings, settingsError);
        });
}

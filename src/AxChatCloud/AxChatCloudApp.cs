using AxChatCloud.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxChatCloud;

/// <summary>
/// axChatCloud's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe chatcloud [arguments]</c> (or the verb before, <c>claude</c>, AX-1.1a) calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with axChatCloud's own command line
/// (<see cref="StartupOptions"/>), the settings and <see cref="MainForm"/>.
/// </summary>
public static class AxChatCloudApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxChatCloud).Name;

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, StartupOptions.Usage, args, arguments =>
        {
            StartupOptions options;
            try
            {
                options = StartupOptions.Parse(arguments);
            }
            catch (ArgumentException ex)
            {
                AppHost.BadCommandLine(Name, ex.Message, usage: null);
                return null;
            }

            // Bundle AX-5.2a: axClaude.json is taken over once, before the first read of axChatCloud.json.
            var settings = AppSettings.LoadTakingOver(AppSettings.FormerPath, AppSettings.DefaultPath, out var settingsError);
            return new MainForm(options, settings, settingsError);
        });
}

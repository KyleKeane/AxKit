using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// axChatLocal's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe chatlocal [connection title]</c>
/// calls <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the settings and <see cref="ChatForm"/>.
/// It takes one argument at most, a saved connection's title (SPEC.md CH-1.3), which the window opens with no page;
/// with none, the connection used last. An option or a second argument is reported with the usage text. Each start is
/// a window of its own (CH-1.1).
/// </summary>
public static class AxChatLocalApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxChatLocal).Name;

    public const string Usage = """
        Usage: AxKit chatlocal [connection title]
               axChatLocal [connection title]   the same, as the installed console command

          connection title   a saved connection (Session, Saved connections), opened at once; in quotes
                             when it has spaces ("llama.cpp on this computer"); without one, the
                             connection used last, or a new connection's kinds when none is saved
          --help, --version  this text, or the version
        """;

    public static void Run(string[] args)
    {
        // Security rule SR-124: Every other app that holds a secret in memory asks Windows to leave the heap out of its crash report.
        // First, before AppHost.Run makes anything: the conversation and a server's key (AX-11.14a).
        CrashReport.LeaveHeapOut();
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (arguments.Length > 1 || (arguments.Length == 1 && arguments[0].StartsWith('-')))
            {
                AppHost.BadCommandLine(Name, $"axChatLocal takes one connection's title: {string.Join(" ", arguments)}", Usage);
                return null;
            }

            var settings = ChatSettings.Load(ChatSettings.DefaultPath, out var settingsError);
            return new ChatForm(settings, settingsError, arguments.Length == 1 ? arguments[0] : null);
        });
    }
}

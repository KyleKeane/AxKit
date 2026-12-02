using AxChatLocal.Core;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// axChatLocal's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe chatlocal [connection name]</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the settings and <see cref="ChatForm"/>.
/// It takes one argument at most, a kept connection's name (SPEC.md CH-1.3), which the window opens with no form; with
/// none, the connection used last. An option or a second argument is reported with the usage text. Each start is a
/// window of its own (CH-1.1).
/// </summary>
public static class AxChatLocalApp
{
    public const string Name = "axChatLocal";

    public const string Usage = """
        Usage: AxKit chatlocal [connection name]
               axChatLocal [connection name]   the same, as the installed console command

          connection name    a connection kept in Session, Connections, opened at once; in quotes when it
                             has spaces ("llama.cpp server, started by axChatLocal"); without one, the
                             connection used last, or the connection form when none is kept
          --help, --version  this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, "axChatLocal", Usage, args, arguments =>
        {
            if (arguments.Length > 1 || (arguments.Length == 1 && arguments[0].StartsWith('-')))
            {
                AppHost.BadCommandLine(Name, $"axChatLocal takes one connection's name: {string.Join(" ", arguments)}", Usage);
                return null;
            }

            var settings = ChatSettings.Load(ChatSettings.DefaultPath, out var settingsError);
            return new ChatForm(settings, settingsError, arguments.Length == 1 ? arguments[0] : null);
        });
}

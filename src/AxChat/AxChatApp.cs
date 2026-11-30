using AxChat.Core;
using AxKit.Forms;

namespace AxChat;

/// <summary>
/// axChat's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe chat</c> calls <see cref="Run"/>, one
/// call into the bundle's <see cref="AppHost"/> with the settings and <see cref="ChatForm"/>. It takes no argument in
/// this version (a saved connection's name, CH-1.3, comes with the kept connections); any is reported with the usage
/// text. Each start is a window of its own (CH-1.1).
/// </summary>
public static class AxChatApp
{
    public const string Name = "axChat";

    public const string Usage = """
        Usage: AxKit chat
               axChat            the same, as the installed console command

          --help, --version  this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, "axChat", Usage, args, arguments =>
        {
            if (arguments.Length > 0)
            {
                AppHost.BadCommandLine(Name, $"axChat takes no arguments: {string.Join(" ", arguments)}", Usage);
                return null;
            }

            var settings = ChatSettings.Load(ChatSettings.DefaultPath, out var settingsError);
            return new ChatForm(settings, settingsError);
        });
}

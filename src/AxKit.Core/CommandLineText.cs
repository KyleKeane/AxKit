namespace AxKit.Core;

/// <summary>
/// A command line as the log may hold it (security audit S-54): the arguments joined by spaces, with the value of
/// <c>--message</c>, a text that may be a stranger's words, replaced by its length. The log's last lines go into every
/// F4 report and Copy diagnostics.
/// </summary>
public static class CommandLineText
{
    public static string ForLog(IReadOnlyList<string> args)
    {
        var parts = new List<string>(args.Count);
        for (var i = 0; i < args.Count; i++)
        {
            parts.Add(args[i]);
            if (args[i] == "--message" && i + 1 < args.Count)
            {
                parts.Add($"<message, {args[++i].Length} characters>");
            }
            else if (args[i] == "--command")
            {
                // A command handed to axTerminal (AT-1.5a) holds an item's values: everything after the option is it.
                parts.Add($"<command, {args.Count - i - 1} parts>");
                break;
            }
        }

        return string.Join(" ", parts);
    }

    /// <summary>
    /// The arguments of an app's start line in its log (AppHost): <see cref="ForLog"/> for a standard app; for a
    /// sensitive one (<see cref="App.Sensitive"/>, MC-4.6) their count alone, "arguments: 1, not written", since they
    /// can name what it opens (axPass's database).
    /// </summary>
    public static string ForStartLine(bool sensitive, IReadOnlyList<string> args) =>
        sensitive ? $"{args.Count}, not written" : ForLog(args);

    /// <summary>
    /// What the log keeps of the message about a command line an app cannot start on (AppHost.BadCommandLine): the
    /// message for a standard app; for a sensitive one fixed words, since the message can repeat the arguments
    /// (axChatLocal's connection title, axClip's unknown argument). The message itself is shown either way.
    /// </summary>
    public static string ForBadLine(bool sensitive, string message) =>
        sensitive ? "the message is shown and not written" : message;
}
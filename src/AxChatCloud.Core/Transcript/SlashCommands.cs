namespace AxChatCloud.Core.Transcript;

/// <summary>
/// The command of axChatCloud's window that a command of Claude Code's screen alone runs when it is typed bare over the
/// stream (docs/axChatCloud/SPEC.md FR-16.7); every other such command is not yet supported in axKit.
/// </summary>
public enum StreamWay
{
    /// <summary>None of the window's: not yet supported in axKit.</summary>
    None,

    /// <summary>New session's Choose a conversation to resume (<c>/resume</c>).</summary>
    ChooseConversation,

    /// <summary>What runs in the background, said and kept in the conversation (<c>/tasks</c>).</summary>
    BackgroundWork,

    /// <summary>Export conversation (<c>/export</c>).</summary>
    Export,

    /// <summary>Exit, or End Claude and close this window (<c>/exit</c>).</summary>
    Exit,

    /// <summary>Keyboard shortcuts (<c>/help</c>).</summary>
    Shortcuts,

    /// <summary>Say the status (<c>/status</c>).</summary>
    Status,

    /// <summary>Plan mode set in one request (<c>/plan</c>).</summary>
    PlanMode,
}

/// <summary>
/// A built-in slash command of Claude Code's: its name without the slash, its aliases, and how the entry is known
/// (<c>docs</c>, <c>mentioned</c>, or the Claude Code version it was seen with): provenance for whoever changes the
/// table, read by no code. <see cref="Way"/> is the window's command a typed command the stream does not take runs in
/// its place.
/// </summary>
public sealed record SlashCommand(string Name, string Source, IReadOnlyList<string>? Aliases = null, StreamWay Way = StreamWay.None)
{
    public IReadOnlyList<string> Aliases { get; init; } = Aliases ?? [];
}

/// <summary>
/// The built-in slash commands of Claude Code's that the app knows by name (SPEC.md FR-16.7): over the stream, one the
/// run does not list is a command of Claude Code's screen alone (<see cref="Streaming.StreamModel.TypedTextOf"/>).
/// Skills and plugins also appear as slash commands; they are not listed and count as unknown.
/// </summary>
public static class SlashCommands
{
    // Seen: opened bare in a scratch folder with Claude Code 2.1.281 (2.1.282, 2.1.302 where named).
    // Docs: from code.claude.com/docs/en/commands only.
    // Mentioned: named in a hint Claude Code showed, in neither the docs' list nor the recordings.
    private const string Recorded = "2.1.281";
    private const string Docs = "docs";
    private const string Mentioned = "mentioned";

    public static readonly IReadOnlyList<SlashCommand> All =
    [
        new("model", Recorded),
        new("effort", Recorded),
        new("advisor", Recorded),
        new("theme", Recorded),
        new("export", Recorded, Way: StreamWay.Export),
        new("memory", Recorded),
        new("resume", Recorded, Way: StreamWay.ChooseConversation),
        new("chrome", Recorded),
        new("mcp", Recorded),
        new("hooks", Recorded),
        new("config", "2.1.282", Aliases: ["settings"]),
        new("status", Recorded, Way: StreamWay.Status),
        new("usage", Recorded),
        new("cost", Recorded),
        new("help", Recorded, Way: StreamWay.Shortcuts),
        new("diff", Recorded),
        new("tasks", Recorded, Way: StreamWay.BackgroundWork),
        new("goal", Recorded),
        new("mobile", Recorded),
        new("rewind", Recorded),
        new("ide", Recorded),
        new("permissions", Recorded),
        new("autocompact", Recorded),
        new("feedback", "2.1.302"),
        new("artifacts", Recorded),
        new("auto-mode-setup", Docs),
        new("bug", Docs),
        new("agents", Recorded),
        new("output-style", Recorded),
        new("import", Recorded),
        new("copy", Recorded),
        new("btw", Recorded),
        new("context", Recorded),
        new("list-agents", Recorded),
        new("tui", Recorded),
        new("color", Docs),
        new("heapdump", Docs),
        new("add-dir", Docs),
        new("cd", Docs),
        new("clear", Docs),
        new("compact", Docs),
        new("exit", Docs, Way: StreamWay.Exit),
        new("logout", Docs),
        new("plan", Docs, Way: StreamWay.PlanMode),
        new("branch", Docs),
        new("fork", Docs),
        new("background", Docs),
        new("subtask", Docs),
        new("teleport", Docs),
        new("login", Docs),
        new("keybindings", Docs),
        new("desktop", Docs),
        new("insights", Docs),
        new("install-github-app", Docs),
        new("install-slack-app", Docs),
        new("init", Docs),
        new("fast", Docs),
        new("voice", Docs),
        new("upgrade", Docs),
        new("passes", Docs),
        new("remote-control", Docs, Aliases: ["rc"]),
        new("autofix-pr", Docs),
        new("rename", Mentioned),
        new("claim-credit", Mentioned),
        new("usage-credits", Mentioned),
        new("powerup", Mentioned),
    ];

    /// <summary>The command a sent message starts with (<c>/model</c>, <c>/model sonnet</c>), or null for a message or an unknown command.</summary>
    public static SlashCommand? Find(string sent)
    {
        var text = sent.TrimStart();
        if (text.Length < 2 || text[0] != ClaudeCodeTexts.CommandStart)
        {
            return null;
        }

        var end = text.IndexOfAny([' ', '\t', '\n']);
        var name = (end < 0 ? text[1..] : text[1..end]).ToLowerInvariant();
        return All.FirstOrDefault(command => command.Name == name || command.Aliases.Contains(name));
    }
}

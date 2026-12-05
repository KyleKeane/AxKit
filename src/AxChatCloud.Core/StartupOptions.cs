namespace AxChatCloud.Core;

/// <summary>
/// Command line: <c>axKit chatcloud [&lt;folder&gt;] [--project &lt;folder&gt;] [--claude &lt;path&gt;]
/// [--record &lt;file.jsonl&gt;] [--message, --title, --model, --hide-on-close, --hidden, --ai-tools] [-- claude arguments]</c> (the console command <c>axChatCloud</c>, and <c>axclaude</c> before it, stands for <c>axKit chatcloud</c>;
/// the verb before, <c>claude</c>, and a folder alone also reach here, docs/axKit/SPEC.md AX-1, AX-1.1a). Values not given fall back to the settings file.
/// <see cref="ClaudeArgs"/> is null when no <c>--</c> was given (the window then uses <c>--continue</c>, FR-9.1) and
/// empty after a bare <c>--</c>. The options of Claude Code's screen, <c>--source</c>, <c>--cols</c> and
/// <c>--rows</c> with their word and <c>--no-ax</c>, are accepted and change nothing since 2026-12-04, so that an
/// older shortcut or restart line still starts the window (FR-9); the usage does not list them.
/// </summary>
public sealed record StartupOptions(
    string? Folder,
    string? ClaudePath,
    string? RecordPath,
    IReadOnlyList<string>? ClaudeArgs,
    string? Message = null,
    string? Title = null,
    string? Model = null,
    bool HideOnClose = false,
    bool Hidden = false)
{
    /// <summary>The window starts hidden (FR-9.6): only together with <see cref="HideOnClose"/> and a folder, since a hidden window that asks for a folder, or that nothing can bring back, serves nobody.</summary>
    public bool StartsHidden => Hidden && HideOnClose && Folder is not null;

    /// <summary>
    /// The command line that starts this window again after Update and restart (FR-9.1): the verb alone without a
    /// folder; on <paramref name="folder"/> otherwise, with everything of this start that makes the window what
    /// it is, so that a window another program keeps (axHelp's conversation, FR-9.2, FR-9.6) comes back as that
    /// window: its title, its model and hiding on close (the AI tools need nothing since 2026-11-26: every window gives
    /// them while they are on, FR-9.7); and on the folder's conversation when a message was sent in this window. Never
    /// <c>--hidden</c> or <c>--message</c>: the window comes back on view, with nothing put into its field. The verb
    /// is the present one (<see cref="AxKit.Core.Dispatch.AxChatCloud"/>); an older window's restart line says
    /// <c>claude</c>, which still starts this app (AX-1.1a).
    /// </summary>
    public IReadOnlyList<string> RestartArguments(string? folder, bool messageSent)
    {
        var arguments = new List<string> { AxKit.Core.Dispatch.AxChatCloud };
        if (folder is null)
        {
            return arguments;
        }

        arguments.Add(folder);
        if (Title is { Length: > 0 })
        {
            arguments.Add("--title");
            arguments.Add(Title);
        }

        if (Model is { Length: > 0 })
        {
            arguments.Add("--model");
            arguments.Add(Model);
        }

        if (HideOnClose)
        {
            arguments.Add("--hide-on-close");
        }

        if (messageSent)
        {
            arguments.Add("--");
            arguments.Add("--continue");
        }

        return arguments;
    }

    public const string Usage = """
        Usage: axKit chatcloud [<folder>] [--project <folder>] [--claude <path>] [--record <file.jsonl>] [--message <text>] [--title <text>] [--model <name>] [--hide-on-close [--hidden]] [--ai-tools] [-- claude arguments]
               axKit claude ...  the same: the verb before, which still works
               axChatCloud ...  the same, as the installed console command (axclaude, the command before, still works)

          <folder>            the project folder (default: the current folder, or the last one used)
          --claude <path>     claude.exe or claude.cmd to run (default: found on PATH or in the usual install folders)
          --record <file.jsonl>  record Claude Code's stream for a bug report: its lines as it wrote them, in that file
          --message <text>    put the text into the message field, not sent (axHelp's screenshot)
          --title <text>      the window's title in place of the folder's (axHelp's conversation, titled axHelp)
          --model <name>      Claude Code's model on every start of Claude in this window (axHelp's own model)
          --hide-on-close     Alt+F4 hides the window and Claude runs on; a start that hands it "show" or a message
                              brings it back as it was; Session, End Claude and close this window ends it (axHelp's conversation)
          --hidden            with --hide-on-close and a folder: start hidden, Claude loaded, until it is brought up
          --ai-tools          accepted and changes nothing: every window gives Claude axKit's AI tools while
                              the user has them on (until 2026-11-26, only a window started with it)
          -- ...              everything after -- goes to claude, for example -- --resume <id> or -- --permission-mode plan
                              (default: --continue, the last conversation in the folder; a bare -- starts a new one)
          --help, --version   this text, or the version
        """;

    public static StartupOptions Parse(string[] args)
    {
        string? folder = null;
        string? claude = null;
        string? record = null;
        string? message = null;
        string? title = null;
        string? model = null;
        var hideOnClose = false;
        var hidden = false;
        List<string>? claudeArgs = null;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--":
                    claudeArgs = args.Skip(i + 1).ToList();
                    i = args.Length;
                    break;
                case "--claude":
                    claude = Next(args, ref i);
                    break;
                case "--project":
                    folder = Next(args, ref i);
                    break;
                case "--record":
                    record = Path.GetFullPath(Next(args, ref i));
                    break;
                case "--message":
                    message = Next(args, ref i);
                    break;
                case "--title":
                    title = Next(args, ref i);
                    break;
                case "--model":
                    model = Next(args, ref i);
                    break;
                case "--hide-on-close":
                    hideOnClose = true;
                    break;
                case "--hidden":
                    hidden = true;
                    break;
                case "--ai-tools":
                    // Accepted and changes nothing since 2026-11-26 (FR-9.7): every window gives the AI tools.
                    break;
                case "--source":
                case "--cols":
                case "--rows":
                    // Accepted with its value and changes nothing: Claude Code's stream is the one source, with no
                    // console, and an older restart line or shortcut that names one of these still starts the window.
                    Next(args, ref i);
                    break;
                case "--no-ax":
                    // Accepted and changes nothing, for the same reason: no Claude Code runs in screen reader mode.
                    break;
                default:
                    if (arg.StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new ArgumentException($"Unknown option {arg}.\n{Usage}");
                    }

                    if (folder is not null)
                    {
                        throw new ArgumentException($"Only one folder can be given.\n{Usage}");
                    }

                    folder = arg;
                    break;
            }
        }

        if (folder is null)
        {
            // Started from a console inside a project: use that folder. Started from Explorer or a shortcut
            // the current directory is the app's own folder, started from a Start menu entry of the Store's package
            // it is Windows' System32 folder (measured 2026-11-09); neither is ever a project.
            var current = Path.GetFullPath(Environment.CurrentDirectory);
            if (!IsNeverAProject(current))
            {
                folder = current;
            }
        }
        else
        {
            folder = Path.GetFullPath(folder);
            if (!Directory.Exists(folder))
            {
                throw new ArgumentException($"The folder does not exist: {folder}");
            }
        }

        return new StartupOptions(folder, claude, record, claudeArgs, message, title, model, hideOnClose, hidden);
    }

    private static string Next(string[] args, ref int i)
    {
        if (i + 1 >= args.Length)
        {
            throw new ArgumentException($"{args[i]} needs a value.\n{Usage}");
        }

        return args[++i];
    }

    private static string TrimSeparator(string path) => path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    /// <summary>
    /// A folder that is never a project, whatever started the app there (docs/axChatCloud/SPEC.md FR-8.1): the app's own
    /// folder (Explorer and the zip's shortcuts start it there) and Windows' own, the Windows folder and System32 (a
    /// Start menu entry of the Store's package starts it there). Neither is taken from the current directory nor
    /// kept as the last project folder.
    /// </summary>
    public static bool IsNeverAProject(string folder)
    {
        var path = TrimSeparator(Path.GetFullPath(folder));
        foreach (var never in new[] { AppContext.BaseDirectory, Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.SystemDirectory })
        {
            if (!string.IsNullOrEmpty(never) && string.Equals(path, TrimSeparator(Path.GetFullPath(never)), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

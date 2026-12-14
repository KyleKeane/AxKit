using System.Net.NetworkInformation;
using System.Security.Cryptography;

namespace AxChatLocal.Core;

/// <summary>What one start of llama-server is given (docs/axChatLocal/local-system.md section 4): the program, the free port, the user's model folder, axKit's preset file, and how many models may be loaded at once. The key goes in the environment (<see cref="LlamaServer.Environment"/>).</summary>
public sealed record LaunchPlan(string Program, int Port, string ModelsFolder, string PresetFile, int ModelsMax);

/// <summary>
/// The launcher of llama.cpp's server, the one place of axKit that knows how <c>llama-server.exe</c> is started (root
/// rule 12; docs/axChatLocal/local-system.md section 4; SPEC.md CH-10). Pure: the arguments of a start, exactly the options of
/// section 4 and no other (<see cref="Arguments"/>); the options a build has, read from its <c>--help</c>
/// (<see cref="HelpOptions"/>), and those of a start it lacks (<see cref="Missing"/>), so that a start is refused, with
/// the reason, before it is made with an option the build does not know; the environment (<see cref="Environment"/>:
/// the names of <see cref="AllowedNames"/> alone, and the key of the start in <see cref="KeyVariable"/>, which the
/// router hands to its model processes, so that they too refuse a request without it); the program the user chose
/// checked (<see cref="ProgramProblem"/>); a free port and a new key for each start. Tested against the help of build b12810 (tests/fixtures/chat/llama-router/help.txt). The process
/// itself is <see cref="ServerProcess"/>; the requests to the router are <see cref="RouterRun"/>.
/// </summary>
public static class LlamaServer
{
    /// <summary>
    /// The build of the recordings under tests/fixtures/chat, named in the words of a refused start. The installed
    /// build's version is watched apart from it by tools/upstream.ps1 (docs/axKit/upstream.json, the entry llama).
    /// </summary>
    public const string TestedBuild = "b12810";

    /// <summary>The address it listens on, and the only one: this computer.</summary>
    public const string Host = "127.0.0.1";

    /// <summary>The ports a start chooses from: Windows' dynamic range, where no service waits for a fixed number.</summary>
    public const int FirstPort = 49152;

    public const int LastPort = 65535;

    /// <summary>How many models may be loaded at once at first: one, on a computer of 7 GB (Session, Models; the router unloads the one used least long ago to load another).</summary>
    public const int DefaultModelsMax = 1;

    /// <summary>The most models a start allows at once; never 0, which the router reads as no limit.</summary>
    public const int MostModelsMax = 16;

    /// <summary>The variable of the environment that hands the server its key (<c>--api-key</c>'s, in b12810's help); the router passes its environment to its model processes, which then refuse a request without the key too (tried with b12810).</summary>
    public const string KeyVariable = "LLAMA_API_KEY";

    /// <summary>
    /// The names of the environment the server is given, and no other: what Windows and a program need to run. Every
    /// other name stays out: Hugging Face's and llama.cpp's own (<c>HF_*</c>, <c>LLAMA_ARG_*</c>), ggml's
    /// (<c>GGML_BACKEND_PATH</c> loads a library from anywhere), the proxies', the certificates', OpenMP's, and the
    /// profile's folders of settings (<c>APPDATA</c>, <c>LOCALAPPDATA</c>). <c>USERPROFILE</c> stays: b12810's router
    /// does not start without it ("Failed to determine HF cache directory", tried by hand on 2026-11-30), though with
    /// <c>--offline</c> it downloads nothing. The parent's <c>PATH</c> stays out: the server gets
    /// <see cref="WindowsPath"/>, Windows' own folders alone, so a GPU build's libraries belong in its own folder.
    /// <c>PROCESSOR_*</c> is allowed by its prefix (<see cref="ProcessorPrefix"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> AllowedNames = ["NUMBER_OF_PROCESSORS", "SystemDrive", "SystemRoot", "TEMP", "TMP", "USERPROFILE", "windir"];

    /// <summary>The server's <c>PATH</c> from the parent's <c>SystemRoot</c>: <c>%SystemRoot%\System32;%SystemRoot%</c>; null without one.</summary>
    public static string? WindowsPath(string? systemRoot) =>
        systemRoot is { Length: > 0 } root ? $"{Path.Combine(root, "System32")};{root}" : null;

    /// <summary>The prefix of the processor's names Windows sets (<c>PROCESSOR_ARCHITECTURE</c> and its kin), allowed in the environment.</summary>
    public const string ProcessorPrefix = "PROCESSOR_";

    /// <summary>
    /// The arguments of a start, in order, exactly: <c>--host 127.0.0.1 --port &lt;port&gt; --cors-origins localhost
    /// --no-ui --offline --models-dir &lt;folder&gt; --models-preset &lt;file&gt; --models-max &lt;n&gt;</c>, with
    /// <c>n</c> from 1 to <see cref="MostModelsMax"/>. No model is named, so the server starts as the router of the
    /// folder; the key is in the environment, never on the command line or in a file. These eight are the list: a
    /// start passes no other option (no download, tunnel, tool, agent or MCP option), and <c>LauncherTests</c> holds
    /// the list exactly.
    /// </summary>
    public static IReadOnlyList<string> Arguments(LaunchPlan plan) =>
    [
        "--host", Host,
        "--port", plan.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
        "--cors-origins", "localhost",
        "--no-ui",
        "--offline",
        "--models-dir", plan.ModelsFolder,
        "--models-preset", plan.PresetFile,
        "--models-max", Math.Clamp(plan.ModelsMax, 1, MostModelsMax).ToString(System.Globalization.CultureInfo.InvariantCulture),
    ];

    /// <summary>Whether a build's help says that it takes its key from <see cref="KeyVariable"/>; a build that does not would run without one, so its start is refused.</summary>
    public static bool TakesKeyFromEnvironment(string help) =>
        help.Contains("(env: " + KeyVariable + ")", StringComparison.Ordinal);

    /// <summary>The words of a start refused because the build does not take its key from the environment.</summary>
    public static string NoKeyVariableWords =>
        $"This llama-server does not say that it takes its key from {KeyVariable}, which axChatLocal starts it with so that nothing on this computer reaches it without the key. axChatLocal was tested with build {TestedBuild}; a build of that age or newer is needed";

    /// <summary>
    /// The options a build's <c>--help</c> lists: every word that starts with a dash at the head of a line that starts
    /// with one, its aliases separated by commas, up to the first word that does not (the value's name or the text).
    /// The continuation lines, which start with spaces, mention options and list none.
    /// </summary>
    public static IReadOnlySet<string> HelpOptions(string help)
    {
        var options = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in help.Split('\n'))
        {
            var line = raw.TrimStart('﻿').TrimEnd('\r');
            if (!line.StartsWith('-'))
            {
                continue;
            }

            foreach (var word in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!word.StartsWith('-'))
                {
                    break;
                }

                options.Add(word.TrimEnd(','));
                if (!word.EndsWith(','))
                {
                    break;
                }
            }
        }

        return options;
    }

    /// <summary>The options of <paramref name="arguments"/> (the words that start with <c>--</c>) that <paramref name="help"/> does not list, in their order.</summary>
    public static IReadOnlyList<string> Missing(string help, IReadOnlyList<string> arguments)
    {
        var known = HelpOptions(help);
        return [.. arguments.Where(word => word.StartsWith("--", StringComparison.Ordinal) && !known.Contains(word)).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>The words of a start refused because the build lacks options (SPEC.md CH-10.2).</summary>
    public static string MissingWords(IReadOnlyList<string> missing) =>
        $"This llama-server does not know {(missing.Count == 1 ? "the option" : "the options")} {string.Join(", ", missing)}, which axChatLocal starts it with to keep it on this computer. axChatLocal was tested with build {TestedBuild}; a build of that age or newer is needed";

    /// <summary>
    /// The environment of the server: of the parent's, the names <see cref="IsAllowed"/> alone (in any case), and the
    /// start's key in <see cref="KeyVariable"/>; so that no token, download address, library path or option of
    /// llama.cpp's comes in by the environment. The router hands the same environment to the model processes it starts.
    /// </summary>
    public static Dictionary<string, string> Environment(IEnumerable<KeyValuePair<string, string?>> parent, string key)
    {
        var clean = CleanEnvironment(parent);
        clean[KeyVariable] = key;
        return clean;
    }

    /// <summary>Of the parent's environment, the names <see cref="IsAllowed"/> alone, and no key: the environment of the build's <c>--help</c>, which needs none.</summary>
    public static Dictionary<string, string> CleanEnvironment(IEnumerable<KeyValuePair<string, string?>> parent)
    {
        var clean = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in parent)
        {
            if (value is not null && IsAllowed(name))
            {
                clean[name] = value;
            }
        }

        if (WindowsPath(clean.GetValueOrDefault("SystemRoot")) is { } path)
        {
            // Windows' own folders alone, never the parent's PATH.
            clean["PATH"] = path;
        }

        return clean;
    }

    /// <summary>Whether the server is given the parent's variable of that name.</summary>
    public static bool IsAllowed(string name) =>
        AllowedNames.Contains(name, StringComparer.OrdinalIgnoreCase) || name.StartsWith(ProcessorPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Why the program of a llama.cpp connection cannot be started, or null: it must be there and be a program
    /// (<c>.exe</c>), never a script, whose arguments a command interpreter would read again. Said on the connection's
    /// page, which the start brings back with it.
    /// </summary>
    public static string? ProgramProblem(string program)
    {
        if (program.Trim().Length == 0)
        {
            return "No server program is given. " + InstallItWords;
        }

        if (!IsProgramFile(program))
        {
            return NotAProgram;
        }

        // A settings file written by hand is held to the page's rule before the disk is asked: no host is reached.
        if (!OnADrive(program))
        {
            return NotOnADrive;
        }

        return File.Exists(program) ? null : "No program is at the server program's path. " + InstallItWords;
    }

    /// <summary>The sentence after a missing program's reason, on the page that comes back with it ("Not started"), which has the button (CH-10.1).</summary>
    public const string InstallItWords = "Install llama.cpp now, on this page, installs it";

    /// <summary>The refusal of a program that is no <c>.exe</c>.</summary>
    public const string NotAProgram = "The server program must be llama.cpp's llama-server.exe";

    /// <summary>Whether a path names a program file (<c>.exe</c>), without reading the disk.</summary>
    public static bool IsProgramFile(string program) =>
        string.Equals(Path.GetExtension(program), ".exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Why the model folder of a llama.cpp connection cannot be used, or null; said on the connection's page.</summary>
    public static string? FolderProblem(string folder) =>
        folder.Trim().Length == 0 ? "No model folder is given"
        : !OnADrive(folder) ? NotOnADrive
        : Directory.Exists(folder) ? null
        : "No folder is at the model folder's path";

    /// <summary>A path as typed on the page of llama.cpp (CH-2.1): the spaces round it and the quotes of Explorer's Copy as path taken off.</summary>
    public static string TypedPath(string text) => text.Trim().Trim('"').Trim();

    /// <summary>
    /// A path as the page saves it (CH-2.1): <see cref="TypedPath"/> made whole by <see cref="Path.GetFullPath(string)"/>,
    /// which reads no disk, so that forward slashes and ".." become the one spelling the start and Session, Safety
    /// look for; a path that is not whole, or that Windows cannot read as a path, is kept as typed for its field's check.
    /// </summary>
    public static string SavedPath(string text)
    {
        var typed = TypedPath(text);
        if (typed.Length == 0 || !Path.IsPathFullyQualified(typed))
        {
            return typed;
        }

        try
        {
            return Path.GetFullPath(typed);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return typed;
        }
    }

    /// <summary>
    /// Whether a path is on a drive of this computer by its spelling, "C:\...", and so never a shared folder of the
    /// network (<c>\\host\share</c>) or a device path (<c>\\?\</c>, <c>\\.\</c>): the start and its checks read the
    /// program and the folder, and axChatLocal's own code reaches no host but the server the user names (root rule 8).
    /// </summary>
    public static bool OnADrive(string path) =>
        path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '\\';

    /// <summary>The refusal of a path that is not on a drive of this computer.</summary>
    public const string NotOnADrive = "Type a path on a drive of this computer, such as C:\\llama: a shared folder of the network is not taken";

    /// <summary>
    /// Why the program typed on the page of llama.cpp cannot be taken, judged without reading the disk (root rule 3),
    /// or null: something is typed, a whole path on a drive of this computer, a program (<c>.exe</c>). Whether it is
    /// there is the start's check (<see cref="ProgramProblem"/>), off the window's thread.
    /// </summary>
    public static string? ProgramTypedProblem(string text)
    {
        var program = TypedPath(text);
        return program.Length == 0 ? "Type the path of llama-server.exe, or press Choose the server program"
            : !IsProgramFile(program) ? NotAProgram
            : !Path.IsPathFullyQualified(program) ? "Type the whole path of llama-server.exe, with its drive, such as C:\\llama\\llama-server.exe"
            : !OnADrive(SavedPath(program)) ? NotOnADrive
            : null;
    }

    /// <summary>Why the model folder typed on the page of llama.cpp cannot be taken, judged without reading the disk, or null: something is typed, a whole path on a drive of this computer.</summary>
    public static string? FolderTypedProblem(string text)
    {
        var folder = TypedPath(text);
        return folder.Length == 0 ? "Type the path of your model folder, or press Choose the model folder"
            : !Path.IsPathFullyQualified(folder) ? "Type the whole path of your model folder, with its drive, such as C:\\models"
            : !OnADrive(SavedPath(folder)) ? NotOnADrive
            : null;
    }

    /// <summary>A port of <see cref="FirstPort"/> to <see cref="LastPort"/> that <paramref name="used"/> does not hold, from <paramref name="random"/>; 0 when every one is taken.</summary>
    public static int FreePort(IReadOnlySet<int> used, Random random)
    {
        var span = LastPort - FirstPort + 1;
        var start = random.Next(span);
        for (var i = 0; i < span; i++)
        {
            var port = FirstPort + ((start + i) % span);
            if (!used.Contains(port))
            {
                return port;
            }
        }

        return 0;
    }

    /// <summary>The ports this computer listens on or holds a connection with now, read from Windows' tables (no request is made).</summary>
    public static IReadOnlySet<int> UsedPorts()
    {
        var properties = IPGlobalProperties.GetIPGlobalProperties();
        var used = new HashSet<int>();
        used.UnionWith(properties.GetActiveTcpListeners().Select(point => point.Port));
        used.UnionWith(properties.GetActiveTcpConnections().Select(connection => connection.LocalEndPoint.Port));
        return used;
    }

    /// <summary>The address of the server on a port, as axChatLocal's connection takes it: plain http, since the path is this computer's loopback and has no wire.</summary>
    public static Uri Address(int port) => new($"http://{Host}:{port}");

    /// <summary>A new key for the server: 32 random bytes, as 64 small hexadecimal letters.</summary>
    public static string NewKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}

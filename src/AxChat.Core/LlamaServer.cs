using System.Net.NetworkInformation;
using System.Security.Cryptography;

namespace AxChat.Core;

/// <summary>What one start of llama-server is given (docs/axChat/local-system.md section 4): the program, the free port, the file that holds the key for this start, the user's model folder, axKit's preset file and how many models may be loaded at once.</summary>
public sealed record LaunchPlan(string Program, int Port, string KeyFile, string ModelsFolder, string PresetFile, int ModelsMax);

/// <summary>
/// The launcher of llama.cpp's server, the one place of axKit that knows how <c>llama-server.exe</c> is started (root
/// rule 12; docs/axChat/local-system.md section 4; SPEC.md CH-10). Pure: the arguments of a start, exactly the options of
/// section 4 and no other (<see cref="Arguments"/>); the options a build has, read from its <c>--help</c>
/// (<see cref="HelpOptions"/>), and those of a start it lacks (<see cref="Missing"/>), so that a start is refused, with
/// the reason, before it is made with an option the build does not know; the clean environment (<see cref="Environment"/>:
/// no <c>HF_*</c>, no <c>LLAMA_*</c>); the program the user chose checked (<see cref="ProgramProblem"/>); a free port
/// and a new key. Tested against the help of build b12810 (tests/fixtures/chat/llama-router/help.txt). The process
/// itself is <see cref="ServerProcess"/>; the requests to the router are <see cref="RouterRun"/>.
/// </summary>
public static class LlamaServer
{
    /// <summary>The build axKit was tested with (tools/upstream.ps1 pins it with the stage after this one).</summary>
    public const string TestedBuild = "b12810";

    /// <summary>The address it listens on, and the only one: this computer.</summary>
    public const string Host = "127.0.0.1";

    /// <summary>The ports a start chooses from: Windows' dynamic range, where no service waits for a fixed number.</summary>
    public const int FirstPort = 49152;

    public const int LastPort = 65535;

    /// <summary>How many models may be loaded at once at first: one, on a computer of 7 GB (Session, Models; the router unloads the one used least long ago to load another).</summary>
    public const int DefaultModelsMax = 1;

    /// <summary>
    /// The options axKit never passes (local-system.md section 4 and its sources file, 1.2 and 1.5): the downloads
    /// (<c>-hf</c>, <c>-mu</c>, <c>-dr</c> and their kin), the tunnel (<c>--connect</c>), the tools, the agent and the
    /// MCP options; every option ending in <c>-default</c> is refused as well (<see cref="IsForbidden"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> Forbidden =
    [
        "-hf", "-hfr", "--hf-repo", "-hff", "--hf-file", "-hft", "--hf-token", "-hfd", "-hfrd", "--hf-repo-draft", "--spec-draft-hf",
        "-mu", "--model-url", "-mmu", "--mmproj-url", "-dr", "--docker-repo",
        "--connect", "--connect-code",
        "--tools", "--tools-runtime", "-ag", "--agent", "--ui-agent",
        "--ui-mcp-proxy", "--webui-mcp-proxy", "--ui-mcp-proxy-allow-private-urls", "--mcp-servers-config", "--mcp-servers-json",
        "--ui", "--webui",
    ];

    /// <summary>The prefixes of the environment's names the server never inherits: Hugging Face's (its token among them) and llama.cpp's own (<c>LLAMA_ARG_*</c>, <c>LLAMA_API_KEY</c>, <c>LLAMA_CACHE</c>).</summary>
    public static readonly IReadOnlyList<string> CleanedPrefixes = ["HF_", "HUGGING_FACE_", "LLAMA_"];

    /// <summary>
    /// The arguments of a start, in order, exactly: <c>--host 127.0.0.1 --port &lt;port&gt; --api-key-file &lt;file&gt;
    /// --cors-origins localhost --no-ui --offline --models-dir &lt;folder&gt; --models-preset &lt;file&gt; --models-max
    /// &lt;n&gt;</c>. No model is named, so the server starts as the router of the folder.
    /// </summary>
    public static IReadOnlyList<string> Arguments(LaunchPlan plan) =>
    [
        "--host", Host,
        "--port", plan.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
        "--api-key-file", plan.KeyFile,
        "--cors-origins", "localhost",
        "--no-ui",
        "--offline",
        "--models-dir", plan.ModelsFolder,
        "--models-preset", plan.PresetFile,
        "--models-max", Math.Max(0, plan.ModelsMax).ToString(System.Globalization.CultureInfo.InvariantCulture),
    ];

    /// <summary>Whether an option is one axKit never passes (<see cref="Forbidden"/>, or a <c>--*-default</c> preset that can download a model).</summary>
    public static bool IsForbidden(string option) =>
        Forbidden.Contains(option, StringComparer.Ordinal) || (option.StartsWith("--", StringComparison.Ordinal) && option.EndsWith("-default", StringComparison.Ordinal));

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
        $"This llama-server does not know {(missing.Count == 1 ? "the option" : "the options")} {string.Join(", ", missing)}, which axChat starts it with to keep it on this computer. axChat was tested with build {TestedBuild}; a build of that age or newer is needed";

    /// <summary>
    /// The environment of the server: the parent's, without any name that starts with one of
    /// <see cref="CleanedPrefixes"/> (in any case), so that no token, download address or option of llama.cpp's comes in
    /// by the environment; the router hands the same environment to the model processes it starts.
    /// </summary>
    public static Dictionary<string, string> Environment(IEnumerable<KeyValuePair<string, string?>> parent)
    {
        var clean = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in parent)
        {
            if (value is not null && !IsCleaned(name))
            {
                clean[name] = value;
            }
        }

        return clean;
    }

    /// <summary>Whether the server never inherits the variable of that name.</summary>
    public static bool IsCleaned(string name) =>
        CleanedPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    /// <summary>Why the program the user chose cannot be started, or null: it must be there and be a program (<c>.exe</c>), never a script, whose arguments a command interpreter would read again.</summary>
    public static string? ProgramProblem(string program)
    {
        if (program.Trim().Length == 0)
        {
            return "No llama-server program is chosen: Session, Choose the server program";
        }

        if (!IsProgramFile(program))
        {
            return NotAProgram;
        }

        return File.Exists(program) ? null : "The server program is not there any more: Session, Choose the server program";
    }

    /// <summary>The refusal of a program that is no <c>.exe</c>.</summary>
    public const string NotAProgram = "The server program must be llama.cpp's llama-server.exe";

    /// <summary>Whether a path names a program file (<c>.exe</c>), without reading the disk.</summary>
    public static bool IsProgramFile(string program) =>
        string.Equals(Path.GetExtension(program), ".exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Why the model folder cannot be used, or null.</summary>
    public static string? FolderProblem(string folder) =>
        folder.Trim().Length == 0 ? "No model folder is chosen: Session, Choose the model folder"
        : Directory.Exists(folder) ? null
        : "The model folder is not there any more: Session, Choose the model folder";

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

    /// <summary>The address of the server on a port, as axChat's connection takes it.</summary>
    public static Uri Address(int port) => new($"http://{Host}:{port}");

    /// <summary>A new key for the server: 32 random bytes, as 64 small hexadecimal letters.</summary>
    public static string NewKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}

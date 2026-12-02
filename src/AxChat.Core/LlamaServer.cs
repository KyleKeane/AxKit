using System.Net.NetworkInformation;
using System.Security.Cryptography;

namespace AxChat.Core;

/// <summary>What one start of llama-server is given (docs/axChat/local-system.md section 4): the program, the free port, the user's model folder, axKit's preset file, how many models may be loaded at once, and the start's key files of axChat's certificate (<see cref="ServerKeyFiles"/>, C5). The key goes in the environment (<see cref="LlamaServer.Environment"/>).</summary>
public sealed record LaunchPlan(string Program, int Port, string ModelsFolder, string PresetFile, int ModelsMax, string KeyFile, string CertificateFile);

/// <summary>
/// The launcher of llama.cpp's server, the one place of axKit that knows how <c>llama-server.exe</c> is started (root
/// rule 12; docs/axChat/local-system.md section 4; SPEC.md CH-10). Pure: the arguments of a start, exactly the options of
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
    /// <summary>The build axKit was tested with (tools/upstream.ps1 pins it with the stage after this one).</summary>
    public const string TestedBuild = "b12810";

    /// <summary>The address it listens on, and the only one: this computer.</summary>
    public const string Host = "127.0.0.1";

    /// <summary>The ports a start chooses from: Windows' dynamic range, where no service waits for a fixed number.</summary>
    public const int FirstPort = 49152;

    public const int LastPort = 65535;

    /// <summary>How many models may be loaded at once at first: one, on a computer of 7 GB (Session, Models; the router unloads the one used least long ago to load another).</summary>
    public const int DefaultModelsMax = 1;

    /// <summary>The most models a start allows at once; never 0, which the router reads as no limit (the second look at C2, L2).</summary>
    public const int MostModelsMax = 16;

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
        // The key never on the command line or in a file: it goes in the environment (KeyVariable), the second look at C2,
        // H2 and H3. The gain is that the key is never on disk; a program of the same Windows account can read a
        // process's environment as it can its command line, so the key keeps out programs of other accounts and
        // callers that cannot read the server's process, not a program of this account (the second look at C3, L4).
        "--api-key", "--api-key-file",
    ];

    /// <summary>The variable of the environment that hands the server its key (<c>--api-key</c>'s, in b12810's help); the router passes its environment to its model processes, which then refuse a request without the key too (the second look at C2, H2, tried with b12810).</summary>
    public const string KeyVariable = "LLAMA_API_KEY";

    /// <summary>
    /// The names of the environment the server is given, and no other (the second look at C2, M1): what Windows and a
    /// program need to run. Every other name stays out: Hugging Face's and llama.cpp's own (<c>HF_*</c>,
    /// <c>LLAMA_ARG_*</c>), ggml's (<c>GGML_BACKEND_PATH</c> loads a library from anywhere), the proxies', the
    /// certificates', OpenMP's, and the profile's folders of settings (<c>APPDATA</c>, <c>LOCALAPPDATA</c>, the second
    /// look at C3, L8). <c>USERPROFILE</c> stays: b12810's router does not start without it ("Failed to determine HF
    /// cache directory", tried by hand on 2026-11-30), though with <c>--offline</c> it downloads nothing. The parent's
    /// <c>PATH</c> stays out (the last look at C3c, M1: a folder of it handed the loader a library outside the approved
    /// set): the server gets <see cref="WindowsPath"/>, Windows' own folders alone, so a GPU build's libraries belong in
    /// its own folder, where they join the approval. <c>PROCESSOR_*</c> is allowed by its prefix (<see cref="ProcessorPrefix"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> AllowedNames = ["NUMBER_OF_PROCESSORS", "SystemDrive", "SystemRoot", "TEMP", "TMP", "USERPROFILE", "windir"];

    /// <summary>The server's <c>PATH</c> from the parent's <c>SystemRoot</c>: <c>%SystemRoot%\System32;%SystemRoot%</c>; null without one (M1).</summary>
    public static string? WindowsPath(string? systemRoot) =>
        systemRoot is { Length: > 0 } root ? $"{Path.Combine(root, "System32")};{root}" : null;

    /// <summary>The prefix of the processor's names Windows sets (<c>PROCESSOR_ARCHITECTURE</c> and its kin), allowed in the environment.</summary>
    public const string ProcessorPrefix = "PROCESSOR_";

    /// <summary>
    /// The arguments of a start, in order, exactly: <c>--host 127.0.0.1 --port &lt;port&gt; --cors-origins localhost
    /// --no-ui --offline --models-dir &lt;folder&gt; --models-preset &lt;file&gt; --models-max &lt;n&gt;</c>, with
    /// <c>n</c> from 1 to <see cref="MostModelsMax"/>, then <c>--ssl-key-file &lt;key&gt; --ssl-cert-file &lt;certificate&gt;</c>
    /// (batch C5: https on this computer too, with axChat's own certificate). No model is named, so the server starts
    /// as the router of the folder; the key is in the environment.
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
        "--ssl-key-file", plan.KeyFile,
        "--ssl-cert-file", plan.CertificateFile,
    ];

    /// <summary>Whether a build's help says that it takes its key from <see cref="KeyVariable"/>; a build that does not would run without one, so its start is refused.</summary>
    public static bool TakesKeyFromEnvironment(string help) =>
        help.Contains("(env: " + KeyVariable + ")", StringComparison.Ordinal);

    /// <summary>The words of a start refused because the build does not take its key from the environment.</summary>
    public static string NoKeyVariableWords =>
        $"This llama-server does not say that it takes its key from {KeyVariable}, which axChat starts it with so that nothing on this computer reaches it without the key. axChat was tested with build {TestedBuild}; a build of that age or newer is needed";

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

    /// <summary>Of the parent's environment, the names <see cref="IsAllowed"/> alone, and no key: the environment of the build's <c>--help</c>, which needs none (the second look at C3, L1).</summary>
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
            // M1: Windows' own folders alone, never the parent's PATH.
            clean["PATH"] = path;
        }

        return clean;
    }

    /// <summary>Whether the server is given the parent's variable of that name.</summary>
    public static bool IsAllowed(string name) =>
        AllowedNames.Contains(name, StringComparer.OrdinalIgnoreCase) || name.StartsWith(ProcessorPrefix, StringComparison.OrdinalIgnoreCase);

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

    /// <summary>The address of the server on a port, as axChat's connection takes it: https, with axChat's own certificate (C5).</summary>
    public static Uri Address(int port) => new($"https://{Host}:{port}");

    /// <summary>A new key for the server: 32 random bytes, as 64 small hexadecimal letters.</summary>
    public static string NewKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}

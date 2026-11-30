// The stand-in of llama.cpp's llama-server.exe for axChat's window scripts (docs/axChat/SPEC.md CH-9.2, CH-10;
// docs/axKit/automation.md section 2, "The stand-ins"), so that no script starts the real server. A script that has the
// header line "# Llama stand-in" gets, from tools/AxAutomate, this program's path in AXKIT_LLAMA_STANDIN, which the
// script writes into axChat's settings as the server program; axChat then starts it as it starts llama-server.
//
//   LlamaStandIn --help
//       prints the help of llama-server b12810 (tests/fixtures/chat/llama-router/help.txt), as axChat reads it before
//       every start to check the options it passes.
//   LlamaStandIn <the arguments of a start>
//       writes <the --models-dir folder>\llama-stand-in.txt once the start's key file is gone or ten seconds after the
//       first health asked: the arguments one a line, the port, the key file, the model folder and the preset written
//       <port>, <key file>, <models folder> and <preset>; whether the environment holds a name of HF_ or LLAMA_; whether
//       the key file held one key and was removed after the server answered; and the preset's lines, the model folder
//       written <models folder> in them. Then it listens on 127.0.0.1:<--port> and answers as the router does, with the
//       recordings (RouterState), each byte for byte in its recorded timing; a request without the key of the key file
//       gets the recording of a refused key, as the real server's does (/health excepted). A file named stand-in-end
//       in the model folder ends it with exit code 3: a server that ended by itself.
//
// The recordings are found in the repository the runner names (AXKIT_STANDIN_REPOSITORY), which the clean environment
// of axChat's launcher keeps. It writes nothing else and reaches nothing but the loopback address.

using System.Net;
using System.Net.Sockets;
using System.Text;

namespace LlamaStandIn;

internal static class Program
{
    /// <summary>The variable that names the repository, set by tools/AxAutomate (StreamStandIn.RepositoryVariable).</summary>
    private const string RepositoryVariable = "AXKIT_STANDIN_REPOSITORY";

    /// <summary>The file the stand-in writes into the model folder.</summary>
    public const string ReportName = "llama-stand-in.txt";

    /// <summary>The file in the model folder that ends the stand-in by itself.</summary>
    public const string EndName = "stand-in-end";

    private static int Main(string[] args)
    {
        var folder = Recordings();
        if (folder is null)
        {
            Console.Error.WriteLine("stand-in: no repository with the recordings (AXKIT_STANDIN_REPOSITORY)");
            return 2;
        }

        if (args is ["--help"])
        {
            Console.Out.Write(File.ReadAllText(Path.Combine(folder, "help.txt")));
            return 0;
        }

        var port = Value(args, "--port");
        var keyFile = Value(args, "--api-key-file");
        var models = Value(args, "--models-dir");
        var preset = Value(args, "--models-preset");
        if (port is null || !int.TryParse(port, out var number) || keyFile is null || models is null || preset is null)
        {
            Console.Error.WriteLine("stand-in: a start needs --port, --api-key-file, --models-dir and --models-preset");
            return 2;
        }

        var keys = File.Exists(keyFile) ? File.ReadAllLines(keyFile).Where(line => line.Trim().Length > 0 && !line.StartsWith('#')).ToList() : [];
        var key = keys.Count > 0 ? keys[0].Trim() : null;
        var report = Report(args, port, keyFile, models, preset, keys.Count);
        var answered = new TaskCompletionSource();
        _ = Task.Run(async () =>
        {
            // The key's file is removed once the server has answered (CH-10.1): watched for ten seconds after the
            // first health asked, then the report written once.
            await answered.Task;
            var until = Environment.TickCount64 + 10_000;
            while (File.Exists(keyFile) && Environment.TickCount64 < until)
            {
                await Task.Delay(50);
            }

            report.Add(File.Exists(keyFile) ? "key file: still there ten seconds after the server answered" : "key file: removed after the server answered");
            File.WriteAllLines(Path.Combine(models, ReportName), report, new UTF8Encoding(false));
        });

        var router = new RouterState();
        // Outside call, network, 127.0.0.1: the stand-in of llama-server, on the loopback address alone, for one window script.
        var listener = new TcpListener(IPAddress.Loopback, number);
        listener.Start();
        _ = Task.Run(async () =>
        {
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                _ = Task.Run(() => Answer(client, folder, router, key, answered));
            }
        });

        var end = Path.Combine(models, EndName);
        while (!File.Exists(end))
        {
            Thread.Sleep(100);
        }

        listener.Stop();
        return 3;
    }

    /// <summary>The report's lines before the key file's end: the arguments, the environment, the key file, the preset.</summary>
    private static List<string> Report(string[] args, string port, string keyFile, string models, string preset, int keys)
    {
        var lines = new List<string> { "arguments:" };
        foreach (var argument in args)
        {
            lines.Add(argument == port ? "<port>" : argument == keyFile ? "<key file>" : argument == models ? "<models folder>" : argument == preset ? "<preset>" : argument);
        }

        var names = Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .Where(name => name.StartsWith("HF_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("LLAMA_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("HUGGING_FACE_", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal).ToList();
        lines.Add(names.Count == 0 ? "environment: no HF_ or LLAMA_ name" : "environment: " + string.Join(", ", names));
        lines.Add(keys == 1 ? "key file: one key" : $"key file: {keys} keys");
        lines.Add("preset:");
        lines.AddRange(File.Exists(preset) ? File.ReadAllLines(preset).Select(line => line.Replace(models, "<models folder>", StringComparison.OrdinalIgnoreCase)) : ["(no preset file)"]);
        return lines;
    }

    private static string? Value(string[] args, string option)
    {
        var at = Array.IndexOf(args, option);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    }

    private static string? Recordings()
    {
        var repository = Environment.GetEnvironmentVariable(RepositoryVariable);
        var folder = string.IsNullOrEmpty(repository) ? null : Path.Combine(repository, "tests", "fixtures", "chat", "llama-router");
        return folder is not null && Directory.Exists(folder) ? folder : null;
    }

    private static async Task Answer(TcpClient client, string folder, RouterState router, string? key, TaskCompletionSource answered)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                var request = await Request.Read(stream);
                var name = request.Path == "/health" || (key is not null && request.Authorization == "Bearer " + key)
                    ? router.Recording(request.Method, request.Path, request.Body)
                    : "models-no-key";
                if (request.Path == "/health")
                {
                    answered.TrySetResult();
                }

                await Play(stream, folder, name);
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
            {
                // The window closed the connection: nothing more to send.
            }
        }
    }

    /// <summary>A recording played byte for byte in its recorded timing; a 404 of the stand-in's own for none.</summary>
    public static async Task Play(Stream stream, string folder, string? name)
    {
        var file = name is null ? null : Path.Combine(folder, name + ".http");
        if (file is null || !File.Exists(file))
        {
            const string missing = "{\"error\":{\"message\":\"File Not Found\",\"type\":\"not_found_error\",\"code\":404}}";
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 404 Not Found\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: {missing.Length}\r\n\r\n{missing}"));
            return;
        }

        var bytes = await File.ReadAllBytesAsync(file);
        var started = Environment.TickCount64;
        foreach (var line in await File.ReadAllLinesAsync(file + ".chunks.txt"))
        {
            if (line.Length == 0 || !char.IsDigit(line[0]))
            {
                continue;
            }

            var parts = line.Split(' ');
            var (offset, length, ms) = (int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
            var wait = started + ms - Environment.TickCount64;
            if (wait > 0)
            {
                await Task.Delay((int)wait);
            }

            await stream.WriteAsync(bytes.AsMemory(offset, length));
            await stream.FlushAsync();
        }
    }
}

/// <summary>A request as the stand-ins read it: the method, the path, the Authorization header, the body.</summary>
public sealed record Request(string Method, string Path, string? Authorization, string Body)
{
    /// <summary>The request's head up to its blank line, then its body by its Content-Length.</summary>
    public static async Task<Request> Read(Stream stream)
    {
        var head = new List<byte>();
        var one = new byte[1];
        while (head.Count < 65536 && await stream.ReadAsync(one) == 1)
        {
            head.Add(one[0]);
            if (head.Count >= 4 && head[^4] == '\r' && head[^3] == '\n' && head[^2] == '\r' && head[^1] == '\n')
            {
                break;
            }
        }

        var lines = Encoding.ASCII.GetString([.. head]).Split("\r\n");
        var first = lines[0].Split(' ');
        string? Header(string name) => lines.Skip(1).Select(line => line.Split(':', 2)).Where(parts => parts.Length == 2 && parts[0].Trim().Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(parts => parts[1].Trim()).FirstOrDefault();
        var length = int.TryParse(Header("Content-Length"), out var n) ? Math.Min(n, 16 * 1024 * 1024) : 0;
        var body = new byte[length];
        var read = 0;
        while (read < body.Length)
        {
            var got = await stream.ReadAsync(body.AsMemory(read));
            if (got == 0)
            {
                break;
            }

            read += got;
        }

        return new Request(first[0], first.Length > 1 ? first[1] : "/", Header("Authorization"), Encoding.UTF8.GetString(body, 0, read));
    }
}

// The stand-in of llama.cpp's llama-server.exe for axChat's window scripts (docs/axChat/SPEC.md CH-9.2, CH-10;
// docs/axKit/automation.md section 2, "The stand-ins"), so that no script starts the real server. A script that has the
// header line "# Llama stand-in" gets, from tools/AxAutomate, this program's path in AXKIT_LLAMA_STANDIN, which the
// script writes into axChat's settings as the server program; axChat then starts it as it starts llama-server.
//
//   LlamaStandIn --help
//       prints the help of llama-server b12810 (tests/fixtures/chat/llama-router/help.txt), as axChat reads it before
//       every start to check the options it passes.
//   LlamaStandIn <the arguments of a start>
//       reads the certificate of --ssl-key-file and --ssl-cert-file at once and answers over https with it, as
//       llama-server does when axChat starts it (batch C5); writes <the --models-dir folder>\llama-stand-in.txt at the
//       first request with the key, which comes after the health answered: the arguments one a line, the
//       port, the model folder, the preset and the key files written <port>, <models folder>, <preset>, <key file> and
//       <certificate file>; whether the key files were read at the start, and whether they were gone by that request
//       (axChat removes them as soon as the health answered); whether the environment
//       holds a name of HF_, LLAMA_ or GGML_ or a proxy's besides the key; whether the key is in LLAMA_API_KEY; whether
//       the working folder is the program's own; and the preset's lines, the model folder written <models folder> in
//       them. Then it listens on 127.0.0.1:<--port> and answers as the router does, with the recordings (RouterState),
//       each byte for byte in its recorded timing; a request without the key of LLAMA_API_KEY gets the recording of a
//       refused key, as the real server's does (/health excepted). A file named stand-in-end in the model folder ends
//       it with exit code 3: a server that ended by itself; one named stand-in-exit ends it at its start, code 4,
//       before its health answers. A file named stand-in-connect there makes it try, again and
//       again, a connection to a closed port (9) of this computer's own network address, or of 192.0.2.1 (an address
//       kept for documentation) when the computer has none: the violation the watchdog must find (SPEC.md CH-10.6).
//       Nothing leaves the computer by the first; the second fails at the first router.
//
// The recordings are found in the repository the runner names: in AXKIT_STANDIN_REPOSITORY when the environment has it,
// else in the file llama-stand-in-repository.txt the runner writes beside this program (axChat's launcher hands the
// server no name outside its list). It writes nothing else and reaches nothing but the loopback address, the closed
// port of the file stand-in-connect aside.

using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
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

    /// <summary>The file in the model folder that ends the stand-in at its start, with exit code 4, before its health answers (batch C5).</summary>
    public const string ExitName = "stand-in-exit";

    /// <summary>The file in the model folder that makes the stand-in connect outside the loopback (SPEC.md CH-10.6).</summary>
    public const string ConnectName = "stand-in-connect";

    /// <summary>The file beside this program in which the runner names the repository.</summary>
    public const string RepositoryFile = "llama-stand-in-repository.txt";

    /// <summary>The variable of the environment that holds the server's key, as axChat hands it over.</summary>
    private const string KeyVariable = "LLAMA_API_KEY";

    private static int Main(string[] args)
    {
        var folder = Recordings();
        if (folder is null)
        {
            Console.Error.WriteLine("stand-in: no repository with the recordings (AXKIT_STANDIN_REPOSITORY or " + RepositoryFile + ")");
            return 2;
        }

        if (args is ["--help"])
        {
            Console.Out.Write(File.ReadAllText(Path.Combine(folder, "help.txt")));
            return 0;
        }

        var port = Value(args, "--port");
        var models = Value(args, "--models-dir");
        var preset = Value(args, "--models-preset");
        if (port is null || !int.TryParse(port, out var number) || models is null || preset is null)
        {
            Console.Error.WriteLine("stand-in: a start needs --port, --models-dir and --models-preset");
            return 2;
        }

        var key = Environment.GetEnvironmentVariable(KeyVariable) is { Length: > 0 } given ? given : null;
        // C5: the certificate of the start, read from its key files at once, as llama-server reads them at its start.
        var keyFile = Value(args, "--ssl-key-file");
        var certificateFile = Value(args, "--ssl-cert-file");
        var certificate = Certificate(keyFile, certificateFile);
        if (File.Exists(Path.Combine(models, ExitName)))
        {
            // A server that ends before its health answered: axChat must remove the start's key files all the same (C5).
            return 4;
        }

        var report =Report(args, port, models, preset, key, keyFile, certificateFile, certificate is not null);
        var answered = new TaskCompletionSource();
        _ = Task.Run(async () =>
        {
            // Written at the first request with the key, which comes after the health answered: by then the start's key
            // files must be gone (C5).
            await answered.Task;
            report.Add(keyFile is not null && File.Exists(keyFile) || certificateFile is not null && File.Exists(certificateFile)
                ? "key files: still there after the health answered"
                : "key files: gone after the health answered");
            File.WriteAllLines(Path.Combine(models, ReportName), report, new UTF8Encoding(false));
        });
        _ = Task.Run(() => ConnectWhenAsked(models));

        var router = new RouterState();
        // Outside call, network, 127.0.0.1: the stand-in of llama-server, on the loopback address alone, for one window script.
        var listener = new TcpListener(IPAddress.Loopback, number);
        listener.Start();
        _ = Task.Run(async () =>
        {
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                _ = Task.Run(() => Answer(client, folder, router, key, answered, certificate));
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

    /// <summary>
    /// The certificate of a start from its two PEM files, as the server's TLS takes it (Windows' TLS needs a key it can
    /// keep, so the pair is read into a PKCS#12 of its own first); null without both files or when they do not read.
    /// </summary>
    private static X509Certificate2? Certificate(string? keyFile, string? certificateFile)
    {
        if (keyFile is null || certificateFile is null)
        {
            return null;
        }

        try
        {
            using var read = X509Certificate2.CreateFromPemFile(certificateFile, keyFile);
            return X509CertificateLoader.LoadPkcs12(read.Export(X509ContentType.Pfx), null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            return null;
        }
    }

    /// <summary>The report's lines: the arguments (the start's key files by their kind), the key files read, the environment, the key, the working folder, the preset.</summary>
    private static List<string> Report(string[] args, string port, string models, string preset, string? key, string? keyFile, string? certificateFile, bool certificateRead)
    {
        var lines = new List<string> { "arguments:" };
        foreach (var argument in args)
        {
            lines.Add(argument == port ? "<port>" : argument == models ? "<models folder>" : argument == preset ? "<preset>"
                : argument == keyFile ? "<key file>" : argument == certificateFile ? "<certificate file>" : argument);
        }

        lines.Add(certificateRead ? "key files: read at the start" : "key files: none read");

        string[] prefixes = ["HF_", "HUGGING_FACE_", "LLAMA_", "GGML_"];
        var names = Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .Where(name => !name.Equals(KeyVariable, StringComparison.OrdinalIgnoreCase)
                && (prefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) || name.Contains("PROXY", StringComparison.OrdinalIgnoreCase)))
            .Order(StringComparer.Ordinal).ToList();
        lines.Add(names.Count == 0 ? "environment: no HF_, LLAMA_ or GGML_ name and no proxy but the key" : "environment: " + string.Join(", ", names));
        lines.Add(key is { Length: 64 } ? "key: in LLAMA_API_KEY, 64 letters" : "key: none in LLAMA_API_KEY");
        var own = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        lines.Add(string.Equals(Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory), own, StringComparison.OrdinalIgnoreCase)
            ? "working folder: the program's own" : "working folder: another");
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
        var named = Path.Combine(AppContext.BaseDirectory, RepositoryFile);
        var repository = Environment.GetEnvironmentVariable(RepositoryVariable) is { Length: > 0 } given ? given
            : File.Exists(named) ? File.ReadAllText(named).Trim()
            : null;
        var folder = string.IsNullOrEmpty(repository) ? null : Path.Combine(repository, "tests", "fixtures", "chat", "llama-router");
        return folder is not null && Directory.Exists(folder) ? folder : null;
    }

    /// <summary>
    /// Once the file stand-in-connect is in the model folder: a connection tried again and again to the closed port 9
    /// of this computer's own network address (refused by this computer's own network stack, nothing leaves it), or of
    /// 192.0.2.1 when it has none, so that the watchdog finds one of the server's processes connecting outside the
    /// loopback (SPEC.md CH-10.6).
    /// </summary>
    private static async Task ConnectWhenAsked(string models)
    {
        var asked = Path.Combine(models, ConnectName);
        while (!File.Exists(asked))
        {
            await Task.Delay(100);
        }

        var own = NetworkInterface.GetAllNetworkInterfaces()
            .Where(card => card.OperationalStatus == OperationalStatus.Up && card.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(card => card.GetIPProperties().UnicastAddresses).Select(unicast => unicast.Address)
            .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address));
        var target = new IPEndPoint(own ?? IPAddress.Parse("192.0.2.1"), 9);
        while (true)
        {
            // Outside call, network, this computer: a closed port of this computer's own address, for the watchdog's script alone.
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            using var give = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try
            {
                await socket.ConnectAsync(target, give.Token);
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException)
            {
                // Refused or given up: tried again, so that a connection being made is always there to be seen.
            }

            await Task.Delay(20);
        }
    }

    private static async Task Answer(TcpClient client, string folder, RouterState router, string? key, TaskCompletionSource answered, X509Certificate2? certificate)
    {
        using (client)
        {
            try
            {
                // C5: https, as axChat starts llama-server, with the certificate of its key files.
                Stream stream = client.GetStream();
                if (certificate is not null)
                {
                    var tls = new SslStream(stream, leaveInnerStreamOpen: false);
                    await tls.AuthenticateAsServerAsync(certificate, clientCertificateRequired: false, checkCertificateRevocation: false);
                    stream = tls;
                }

                var request = await Request.Read(stream);
                var keyed = key is not null && request.Authorization == "Bearer " + key;
                var name = request.Path == "/health" || keyed
                    ? router.Recording(request.Method, request.Path, request.Body)
                    : "models-no-key";
                if (keyed && request.Path != "/health")
                {
                    answered.TrySetResult();
                }

                await Play(stream, folder, name);
                await stream.DisposeAsync();
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or AuthenticationException)
            {
                // The window closed the connection, or refused the certificate: nothing more to send.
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

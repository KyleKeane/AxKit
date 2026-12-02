// ChatRecord: records what a chat server on this computer answers to one request, byte for byte, with the time of
// every read, as axChatLocal's fixtures (docs/axChatLocal/SPEC.md CH-9.1; tests/fixtures/chat/README.md; root CLAUDE.md rule 12:
// the protocol is tested from recordings). It connects to 127.0.0.1 alone, so nothing it does leaves the computer; it
// writes the request itself, over a plain socket, so that the recording holds exactly what the server sent: the status
// line, the headers, the chunked framing and the stream's lines.
//
// Usage:
//   ChatRecord --out <file.http> --port <port> --method GET|POST --path </v1/...> [--body <file.json>]
//              [--key-file <file>] [--stop-after <ms>]
//   --body       the request's body, sent as application/json (a POST)
//   --key-file   a file holding a key, sent as "Authorization: Bearer <key>"; the key is never written into the
//                recording: the request file says "Bearer <key>"
//   --stop-after closes the connection that many milliseconds after the first byte of the answer: a reply stopped
//                midway, as axChatLocal's stop key closes it
// Writes:
//   <file.http>             the answer's bytes as they came, until the server closed the connection or --stop-after
//   <file.http>.chunks.txt  one line per read, "offset length elapsedMs", elapsed from the request's end (the format
//                           of PtyCapture's chunk files, tests/Shared/Fixtures.Chunks)
//   <file.http>.request.txt the request as sent, the key written as <key>
// Read the three files before committing them: a prompt holds nothing personal, and the answer is the model's.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ChatRecord;

internal static class Program
{
    private static int Main(string[] args)
    {
        string? outPath = null, method = null, path = null, bodyPath = null, keyPath = null;
        var port = 0;
        var stopAfter = -1;
        for (var i = 0; i + 1 < args.Length; i += 2)
        {
            switch (args[i])
            {
                case "--out": outPath = args[i + 1]; break;
                case "--port": port = int.Parse(args[i + 1]); break;
                case "--method": method = args[i + 1]; break;
                case "--path": path = args[i + 1]; break;
                case "--body": bodyPath = args[i + 1]; break;
                case "--key-file": keyPath = args[i + 1]; break;
                case "--stop-after": stopAfter = int.Parse(args[i + 1]); break;
                default:
                    Console.Error.WriteLine("Unknown option " + args[i]);
                    return 2;
            }
        }

        if (outPath is null || port <= 0 || method is not ("GET" or "POST") || path is null || !path.StartsWith('/'))
        {
            Console.Error.WriteLine("Usage: ChatRecord --out <file.http> --port <port> --method GET|POST --path </v1/...> [--body <file.json>] [--key-file <file>] [--stop-after <ms>]");
            return 2;
        }

        var body = bodyPath is null ? [] : File.ReadAllBytes(bodyPath);
        var key = keyPath is null ? null : File.ReadAllText(keyPath).Trim();
        var head = new StringBuilder();
        head.Append($"{method} {path} HTTP/1.1\r\n");
        head.Append($"Host: 127.0.0.1:{port}\r\n");
        head.Append("Accept: */*\r\n");
        if (body.Length > 0)
        {
            head.Append("Content-Type: application/json\r\n");
            head.Append($"Content-Length: {body.Length}\r\n");
        }

        head.Append("Connection: close\r\n");
        var shown = head.ToString() + (key is null ? "" : "Authorization: Bearer <key>\r\n") + "\r\n";
        if (key is not null)
        {
            head.Append($"Authorization: Bearer {key}\r\n");
        }

        head.Append("\r\n");

        // Outside call, network, 127.0.0.1: the chat server on this computer whose answer is recorded; no other address.
        using var client = new TcpClient();
        client.Connect(IPAddress.Loopback, port);
        using var stream = client.GetStream();
        stream.Write(Encoding.ASCII.GetBytes(head.ToString()));
        stream.Write(body);
        stream.Flush();
        var clock = Stopwatch.StartNew();

        using var output = new MemoryStream();
        var chunks = new StringBuilder("# offset length elapsedMs\n");
        var buffer = new byte[65536];
        long firstByte = -1;
        while (true)
        {
            if (stopAfter >= 0 && firstByte >= 0)
            {
                var left = (int)(firstByte + stopAfter - clock.ElapsedMilliseconds);
                if (left <= 0)
                {
                    break;
                }

                client.ReceiveTimeout = left;
            }

            int read;
            try
            {
                read = stream.Read(buffer, 0, buffer.Length);
            }
            catch (IOException) when (stopAfter >= 0)
            {
                // The time to stop came while a read waited.
                break;
            }

            if (read == 0)
            {
                break;
            }

            if (firstByte < 0)
            {
                firstByte = clock.ElapsedMilliseconds;
            }

            chunks.Append($"{output.Length} {read} {clock.ElapsedMilliseconds}\n");
            output.Write(buffer, 0, read);
        }

        client.Close();
        File.WriteAllBytes(outPath, output.ToArray());
        File.WriteAllText(outPath + ".chunks.txt", chunks.ToString(), new UTF8Encoding(false));
        File.WriteAllText(outPath + ".request.txt", shown + Encoding.UTF8.GetString(body), new UTF8Encoding(false));
        Console.WriteLine($"{Path.GetFileName(outPath)}: {output.Length} bytes in {chunks.ToString().Split('\n').Length - 2} reads, {clock.ElapsedMilliseconds} ms");
        return 0;
    }
}

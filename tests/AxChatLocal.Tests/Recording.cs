using System.Net;
using System.Text;

namespace AxChatLocal.Tests;

/// <summary>
/// A recording of tests/fixtures/chat (its README) read back: the status, the headers, and the body as the reads of
/// the recording gave it, the chunked framing taken off, so that a test feeds the body in the pieces and the order the
/// server sent them, a line split across two reads where the recording has one. A chunk cut off at the end (the
/// stopped reply) gives what came of it.
/// </summary>
internal sealed class Recording
{
    private Recording(int status, Dictionary<string, string> headers, List<byte[]> pieces)
    {
        Status = status;
        Headers = headers;
        Pieces = pieces;
    }

    public int Status { get; }

    /// <summary>The headers by their names in small letters.</summary>
    public Dictionary<string, string> Headers { get; }

    /// <summary>The body's bytes, one piece per read of the recording that held some.</summary>
    public List<byte[]> Pieces { get; }

    public byte[] Body => [.. Pieces.SelectMany(piece => piece)];

    public string BodyText => Encoding.UTF8.GetString(Body);

    /// <summary>A recording of <paramref name="folder"/>: <c>openai-chat</c> (the server of one model) or <c>llama-router</c> (the router, CH-10).</summary>
    public static Recording Read(string name, string folder = "openai-chat")
    {
        var fixture = Path.Combine("chat", folder, name + ".http");
        var raw = Fixtures.Bytes(fixture);
        var reads = Fixtures.Chunks(fixture);
        var headEnd = IndexOf(raw, "\r\n\r\n"u8.ToArray(), 0);
        var head = Encoding.ASCII.GetString(raw, 0, headEnd).Split("\r\n");
        var status = int.Parse(head[0].Split(' ')[1]);
        // A header may come twice: the router's reply (llama-router/reply.http) says "Connection: close" twice; the first counts.
        var headers = head.Skip(1).Select(line => line.Split(':', 2)).GroupBy(parts => parts[0].Trim().ToLowerInvariant())
            .ToDictionary(group => group.Key, group => group.First() is { Length: > 1 } parts ? parts[1].Trim() : "");
        var at = headEnd + 4;

        // The body's segments in the raw bytes: the data of each chunk, or the rest after the head.
        var segments = new List<(int Start, int End)>();
        if (headers.TryGetValue("transfer-encoding", out var encoding) && encoding == "chunked")
        {
            while (at < raw.Length)
            {
                var lineEnd = IndexOf(raw, "\r\n"u8.ToArray(), at);
                if (lineEnd < 0)
                {
                    break;
                }

                var size = Convert.ToInt32(Encoding.ASCII.GetString(raw, at, lineEnd - at).Split(';')[0], 16);
                if (size == 0)
                {
                    break;
                }

                var start = lineEnd + 2;
                var end = Math.Min(raw.Length, start + size);
                segments.Add((start, end));
                at = end + 2;
            }
        }
        else
        {
            segments.Add((at, raw.Length));
        }

        // Each segment split where a read of the recording ended.
        var pieces = new List<byte[]>();
        foreach (var read in reads)
        {
            var piece = new List<byte>();
            foreach (var (start, end) in segments)
            {
                var from = Math.Max(start, read.Offset);
                var to = Math.Min(end, read.Offset + read.Length);
                if (from < to)
                {
                    piece.AddRange(raw.AsSpan(from, to - from).ToArray());
                }
            }

            if (piece.Count > 0)
            {
                pieces.Add([.. piece]);
            }
        }

        return new Recording(status, headers, pieces);
    }

    /// <summary>The recording as an answer of the HTTP client, its body a stream that gives one piece a read.</summary>
    public HttpResponseMessage Answer()
    {
        var response = new HttpResponseMessage((HttpStatusCode)Status) { Content = new StreamContent(new PieceStream(Pieces)) };
        if (Headers.TryGetValue("content-type", out var type))
        {
            response.Content.Headers.TryAddWithoutValidation("Content-Type", type);
        }

        return response;
    }

    private static int IndexOf(byte[] bytes, byte[] what, int from)
    {
        for (var i = from; i <= bytes.Length - what.Length; i++)
        {
            if (bytes.AsSpan(i, what.Length).SequenceEqual(what))
            {
                return i;
            }
        }

        return -1;
    }
}

/// <summary>A stream that gives its pieces one a read, as a socket gives what has come; then, if asked, waits until cancelled.</summary>
internal sealed class PieceStream(IReadOnlyList<byte[]> pieces, bool waitAtEnd = false) : Stream
{
    private int _piece;
    private int _at;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (_piece >= pieces.Count)
        {
            if (waitAtEnd)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return 0;
        }

        var piece = pieces[_piece];
        var count = Math.Min(buffer.Length, piece.Length - _at);
        piece.AsSpan(_at, count).CopyTo(buffer.Span);
        _at += count;
        if (_at == piece.Length)
        {
            _piece++;
            _at = 0;
        }

        return count;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

/// <summary>An HTTP client's handler that answers every request with what the test says, and keeps the requests it was given.</summary>
internal sealed class PlayingHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
{
    public List<(HttpMethod Method, Uri Uri, string? Authorization, string Body, string? Range, bool Cookie)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.Method, request.RequestUri!, request.Headers.Authorization?.ToString(), body, request.Headers.Range?.ToString(), request.Headers.Contains("Cookie")));
        return await answer(request, cancellationToken);
    }

    /// <summary>A client over a handler that answers with a recording.</summary>
    public static (HttpClient Client, PlayingHandler Handler) Playing(string recording, string folder = "openai-chat")
    {
        var handler = new PlayingHandler((_, _) => Task.FromResult(Recording.Read(recording, folder).Answer()));
        return (new HttpClient(handler), handler);
    }

    /// <summary>A client over a handler that answers each request with the next recording of the router's (<c>llama-router</c>), the last one again once they are used up.</summary>
    public static (HttpClient Client, PlayingHandler Handler) Router(params string[] recordings)
    {
        var next = 0;
        var handler = new PlayingHandler((_, _) => Task.FromResult(Recording.Read(recordings[Math.Min(next++, recordings.Length - 1)], "llama-router").Answer()));
        return (new HttpClient(handler), handler);
    }
}

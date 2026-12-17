using System.Diagnostics;
using System.Text;

namespace AxKit.Core.Pty;

/// <summary>
/// Writes the raw console output to a <c>.vt</c> file plus a <c>.chunks.txt</c> index (offset, length, elapsed ms per
/// chunk), the same format <c>tools/PtyCapture</c> produces, so a recording made from the app can become a test fixture.
/// </summary>
public sealed class StreamRecorder : IDisposable
{
    private readonly object _gate = new();
    private readonly FileStream _file;
    private readonly StreamWriter _index;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _length;
    private bool _disposed;

    /// <summary>What the index's name adds to the recording's.</summary>
    public const string IndexEnd = ".chunks.txt";

    public StreamRecorder(string path)
    {
        Path = path;
        ToolDoor.WriteFile(path);
        _file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read); // Data written, recordings: a recording of the console and its index.
        _index = new StreamWriter(path + IndexEnd, false, new UTF8Encoding(false)) { AutoFlush = true }; // Data written, recordings: a recording of the console and its index.
        _index.WriteLine("# offset length elapsedMs");
    }

    public string Path { get; }

    /// <summary>
    /// The name a console window offers a recording under (Options → Developer → Record raw stream): the app's name
    /// in lower case, the date and the minute, and the window's extension, as in <c>axchatcloud-20261204-1300.jsonl</c>;
    /// axChatCloud's git exclude patterns match it (docs/axChatCloud/SPEC.md D34).
    /// </summary>
    public static string OfferedName(string appName, string extension, DateTime time) =>
        $"{appName.ToLowerInvariant()}-{time:yyyyMMdd-HHmm}.{extension}";

    public long Length
    {
        get
        {
            lock (_gate)
            {
                return _length;
            }
        }
    }

    public void Write(ReadOnlySpan<byte> data)
    {
        lock (_gate)
        {
            if (_disposed || data.Length == 0)
            {
                return;
            }

            _index.WriteLine($"{_length} {data.Length} {_clock.ElapsedMilliseconds}");
            _file.Write(data);
            _file.Flush();
            _length += data.Length;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _index.Dispose();
            _file.Dispose();
        }
    }
}

using System.Diagnostics;
using System.Text;

namespace KeyProbe;

/// <summary>
/// The probe's file, %TEMP%\axkit-work\key-probe-&lt;yyyyMMdd-HHmmss&gt;.txt: a line for each message, raw input, async
/// change and key sent, written as it comes from the window's thread and the sampler's, under one lock; at the end the
/// summary worked out from the same lines (<see cref="ProbeSummary"/>), and the file's name in key-probe-last.txt beside
/// it, so that the coordinator finds it. No path and no text typed is ever written into it.
/// </summary>
internal sealed class ProbeFile : IDisposable
{
    private static readonly long Start = Stopwatch.GetTimestamp();

    private readonly object _lock = new();
    private readonly List<string> _lines = [];
    private readonly StreamWriter _writer;
    private readonly string _folder;
    private readonly string _name;
    private bool _ended;

    public ProbeFile(bool sending)
    {
        _folder = Path.Combine(Path.GetTempPath(), "axkit-work");
        Directory.CreateDirectory(_folder);
        var now = DateTime.Now;
        _name = $"key-probe-{now:yyyyMMdd-HHmmss}.txt";
        _writer = new StreamWriter(Path.Combine(_folder, _name), append: false, new UTF8Encoding(false));
        Note($"# Key probe (tools\\KeyProbe), started {now:yyyy-MM-dd HH:mm:ss}, {(sending ? "sending its own keys (--send)" : "keys by hand")}.");
        Note("# Each line: milliseconds since the probe started, then its kind.");
        Note("# keydown, keyup, syskeydown, syskeyup: a message the focused text got (text=line or multi); lParam whole and split; time=GetMessageTime; extra=GetMessageExtraInfo; keystate=GetKeyState and async=GetAsyncKeyState of the key at the message.");
        Note("# char: a WM_CHAR the text got, its code for Backspace, Tab, Enter and Escape, other for any other character.");
        Note("# async: GetAsyncKeyState of Backspace, Enter or Escape changed, sampled every 5 ms on a thread of its own (the first reading of each is written too).");
        Note("# raw: a WM_INPUT of a keyboard: make or break, scan code, flags, device (0 for a key a program sent), extra information, wparam (0 in front, 1 behind).");
        Note("# sent: a key the probe sent itself (--send), with its mark 0x4B50 as extra information.");
        Note("# A key other than Backspace, Tab, Enter, Escape, the modifiers, F4, Insert and Caps Lock is written as other, with no code.");
    }

    /// <summary>Milliseconds since the probe started, at a high resolution.</summary>
    public static double Now => Stopwatch.GetElapsedTime(Start).TotalMilliseconds;

    /// <summary>One line of a known kind, kept for the summary and written at once.</summary>
    public void Add(string line)
    {
        lock (_lock)
        {
            if (_ended)
            {
                return;
            }

            _lines.Add(line);
            _writer.WriteLine(line);
        }
    }

    /// <summary>A comment line, written and not read by the summary.</summary>
    public void Note(string line) => Add(line.StartsWith('#') ? line : "# " + line);

    /// <summary>The summary at the file's end, the file closed, and its name in key-probe-last.txt.</summary>
    public void End()
    {
        lock (_lock)
        {
            if (_ended)
            {
                return;
            }

            _writer.WriteLine();
            _writer.WriteLine("# Summary");
            foreach (var sentence in ProbeSummary.Sentences(_lines))
            {
                _writer.WriteLine(sentence);
            }

            _writer.Dispose();
            _ended = true;
        }

        File.WriteAllText(Path.Combine(_folder, "key-probe-last.txt"), _name + Environment.NewLine, new UTF8Encoding(false));
    }

    public void Dispose() => End();
}

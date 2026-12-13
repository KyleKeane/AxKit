using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AxChatCloud.Core.Hooks;

/// <summary>Why <see cref="HookFrame.Read"/> gave no body: the body was over the limit, or the stream broke, ended early or began with no length.</summary>
public enum HookFrameFault
{
    None,
    TooLong,
    Broken,
}

/// <summary>
/// The process that serves a pipe, named exactly: its id and its creation time (Windows' FILETIME, in 100-nanosecond
/// steps since 1601, as Windows gives it), since an id alone is given to another process once its own has ended.
/// </summary>
public sealed record PipeServer(uint ProcessId, long Created);

/// <summary>
/// One message on a pipe of axKit's own between a window and a relay it started (the questions of a Claude Code run
/// over its stream, <c>AskRelay</c>; docs/axChatCloud/stream-mode.md SM-7.3): the body's length and the body, in one
/// connection that carries nothing else. Neutral: it knows nothing of the program whose messages it carries, so that a
/// second agent program would use it unchanged. Other Windows accounts are kept out by the pipe's access list and its
/// owner (<c>AxKit.Core.UserPipe</c>); the pipe's name carries the process that serves it (<see cref="PipeServer"/>),
/// which the relay holds the pipe to (<c>AskRelay.Connect</c>); a program of this account is otherwise not defended
/// against (bundle AX-11.13).
/// Named for Claude Code's hooks, its first use; the name stayed.
/// </summary>
public static class HookFrame
{
    /// <summary>The largest body a frame carries; a longer one is never sent and never read.</summary>
    public const int MaxBody = 1_048_576;

    // The longest length line: the digits of MaxBody. A line of more digits is a length over the limit.
    private static readonly int LengthDigits = MaxBody.ToString(CultureInfo.InvariantCulture).Length;

    /// <summary>How a line of the header ended.</summary>
    private enum LineEnd
    {
        Found,
        StreamEnded,
        TooLong,
    }

    /// <summary>The most digits of a process id in a pipe's name: those of the largest id Windows gives (4294967295).</summary>
    private const int MostIdDigits = 10;

    /// <summary>The most digits of a creation time in a pipe's name: those of the largest it can be (9223372036854775807).</summary>
    private const int MostTimeDigits = 19;

    /// <summary>
    /// A new pipe name for one start of the program, which is also the value of the variable that hands it to the relay:
    /// the kind's prefix, the process that serves the pipe (its id, then its creation time), the user's SID and 16
    /// random hex digits, joined by hyphens. The process is what the relay holds the pipe's server to
    /// (<see cref="TryParseVariable"/>).
    /// </summary>
    public static string NewPipeName(string prefix, PipeServer server, string userSid)
    {
        ArgumentOutOfRangeException.ThrowIfZero(server.ProcessId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(server.Created);
        return prefix + server.ProcessId.ToString(CultureInfo.InvariantCulture) + "-" + server.Created.ToString(CultureInfo.InvariantCulture)
            + "-" + userSid + "-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));
    }

    /// <summary>
    /// The pipe's name and the process that serves it, from the variable's value, read back as
    /// <see cref="NewPipeName"/> made it. False, with the name empty and the server null, for a value that is missing or
    /// is not the name of a pipe whose names start with <paramref name="prefix"/> (the prefix, then letters, digits and
    /// hyphens), so that a variable can never point a relay at a pipe that is not its own; and for one whose first two
    /// parts after the prefix are not a process id and a creation time (each digits up to a hyphen, without a leading
    /// zero, not 0, at most <see cref="MostIdDigits"/> and <see cref="MostTimeDigits"/> of them and within the range of
    /// each, with more of the name after them), so that a name without the server's process never reaches a pipe.
    /// </summary>
    public static bool TryParseVariable(string? value, string prefix, out string pipeName, out PipeServer? server)
    {
        pipeName = string.Empty;
        server = null;
        if (value is null || value.Length <= prefix.Length || !value.StartsWith(prefix, StringComparison.Ordinal) || !value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
        {
            return false;
        }

        var rest = value.AsSpan(prefix.Length);
        if (!TakeNumber(ref rest, MostIdDigits, out var id) || id > uint.MaxValue
            || !TakeNumber(ref rest, MostTimeDigits, out var created) || created > long.MaxValue)
        {
            return false;
        }

        pipeName = value;
        server = new PipeServer((uint)id, (long)created);
        return true;
    }

    /// <summary>
    /// The number at the start of <paramref name="rest"/>, up to its hyphen, and the rest after the hyphen: false
    /// unless it is 1 to <paramref name="mostDigits"/> digits without a leading zero, not 0, and something follows
    /// the hyphen.
    /// </summary>
    private static bool TakeNumber(ref ReadOnlySpan<char> rest, int mostDigits, out ulong number)
    {
        number = 0;
        var end = rest.IndexOf('-');
        if (end < 1 || end > mostDigits || end == rest.Length - 1 || rest[0] == '0'
            || !ulong.TryParse(rest[..end], NumberStyles.None, CultureInfo.InvariantCulture, out number) || number == 0)
        {
            return false;
        }

        rest = rest[(end + 1)..];
        return true;
    }

    /// <summary>
    /// Writes one frame: the body's length in decimal, a line end, the body; in one write, so that the other end never
    /// sees half a header.
    /// </summary>
    public static void Write(Stream pipe, ReadOnlySpan<byte> body)
    {
        var header = Encoding.ASCII.GetBytes(body.Length.ToString(CultureInfo.InvariantCulture) + "\n");
        var frame = new byte[header.Length + body.Length];
        header.CopyTo(frame, 0);
        body.CopyTo(frame.AsSpan(header.Length));
        pipe.Write(frame, 0, frame.Length);
        pipe.Flush();
    }

    /// <summary>
    /// Reads one frame and returns its body, or null with the fault. A length over <see cref="MaxBody"/> is refused
    /// before the body is read. A stream that ends early, a length that is no number, or a pipe that breaks is
    /// <see cref="HookFrameFault.Broken"/>, never an exception.
    /// </summary>
    public static byte[]? Read(Stream pipe, out HookFrameFault fault)
    {
        try
        {
            var digits = ReadLine(pipe, LengthDigits, out var end);
            if (digits.Length == 0 || !digits.All(b => char.IsAsciiDigit((char)b)) || end == LineEnd.StreamEnded)
            {
                fault = HookFrameFault.Broken;
                return null;
            }

            var length = end == LineEnd.TooLong ? int.MaxValue : int.Parse(Encoding.ASCII.GetString(digits), CultureInfo.InvariantCulture);
            if (length > MaxBody)
            {
                fault = HookFrameFault.TooLong;
                return null;
            }

            var body = new byte[length];
            if (pipe.ReadAtLeast(body, length, throwOnEndOfStream: false) < length)
            {
                fault = HookFrameFault.Broken;
                return null;
            }

            fault = HookFrameFault.None;
            return body;
        }
        catch (IOException)
        {
            fault = HookFrameFault.Broken;
            return null;
        }
    }

    /// <summary>
    /// A line of at most <paramref name="max"/> bytes without its line end, read a byte at a time so that nothing after
    /// it is taken from the stream; what was read when the stream ended or the line ran past the limit.
    /// </summary>
    private static byte[] ReadLine(Stream pipe, int max, out LineEnd end)
    {
        var line = new byte[max];
        var count = 0;
        while (true)
        {
            var next = pipe.ReadByte();
            if (next < 0)
            {
                end = LineEnd.StreamEnded;
                return line[..count];
            }

            if (next == '\n')
            {
                end = LineEnd.Found;
                return line[..count];
            }

            if (count == max)
            {
                end = LineEnd.TooLong;
                return line[..count];
            }

            line[count++] = (byte)next;
        }
    }
}

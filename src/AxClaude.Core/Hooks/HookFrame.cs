using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AxClaude.Core.Hooks;

/// <summary>Why <see cref="HookFrame.Read"/> gave no body: the body was over the limit, or the stream broke, ended early or began with no length.</summary>
public enum HookFrameFault
{
    None,
    TooLong,
    Broken,
}

/// <summary>
/// One event on the window's pipe (docs/axClaude/events-and-grounding.md EG-2.7, EG-2.8, section 6.2): the body's
/// length and the body, in one connection that carries nothing else. Neutral: it knows nothing of the program whose
/// events it carries, so that a second agent program would use it unchanged. The variable names the pipe for the
/// hook's process, which inherits it from the program axClaude started. Until 2026-12-02 a frame began with a secret
/// the variable carried beside the name: it showed that the other end was a child of that program and nothing else
/// rested on it (the pipe's name says which window asked), so it went with the maintainer's decision of that day:
/// other Windows accounts are kept out by the pipe's access list and its owner (<c>AxKit.Core.UserPipe</c>), and a
/// program of this account is not defended against (bundle AX-11.13).
/// </summary>
public static class HookFrame
{
    /// <summary>The environment variable that carries the pipe's name.</summary>
    public const string Variable = "AXKIT_HOOK_PIPE";

    /// <summary>The largest body a frame carries (EG-2.6, EG-2.7); a longer one is never sent and never read.</summary>
    public const int MaxBody = 1_048_576;

    /// <summary>Every pipe of the hooks starts so, which <see cref="TryParseVariable(string?, out string)"/> asks of a name.</summary>
    public const string PipePrefix = "AxKit-hook-";

    // The longest length line: the digits of MaxBody. A line of more digits is a length over the limit.
    private static readonly int LengthDigits = MaxBody.ToString(CultureInfo.InvariantCulture).Length;

    /// <summary>How a line of the header ended.</summary>
    private enum LineEnd
    {
        Found,
        StreamEnded,
        TooLong,
    }

    /// <summary>A new pipe name for one start of the program, which is also the variable's value: the prefix, the user's SID and 16 random hex digits (EG-2.7).</summary>
    public static string NewPipeName(string userSid) => NewPipeName(PipePrefix, userSid);

    /// <summary>The same for a second kind of pipe that carries frames, under a prefix of its own (the questions of a Claude Code run over its stream, <c>AskRelay</c>).</summary>
    public static string NewPipeName(string prefix, string userSid) =>
        prefix + userSid + "-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));

    /// <summary>
    /// The pipe's name from the variable's value. False, with the name empty, for a value that is missing or is not
    /// the name of one of the hooks' pipes (the prefix, then letters, digits and hyphens: never a path to another pipe).
    /// </summary>
    public static bool TryParseVariable(string? value, out string pipeName) =>
        TryParseVariable(value, PipePrefix, out pipeName);

    /// <summary>The same for a pipe of another kind, whose names start with <paramref name="prefix"/>: a name of any other pipe is refused, so that a variable can never point a relay at a pipe that is not its own.</summary>
    public static bool TryParseVariable(string? value, string prefix, out string pipeName)
    {
        pipeName = string.Empty;
        if (value is null || value.Length <= prefix.Length || !value.StartsWith(prefix, StringComparison.Ordinal) || !value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
        {
            return false;
        }

        pipeName = value;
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

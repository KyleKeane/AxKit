using System.Text;
using AxKit.Core;

namespace Probe;

/// <summary>
/// What the stream's fixtures are made safe with (<see cref="StreamFixtureMaker"/>): the names to mask and the check
/// that refuses a file still holding an e-mail address, an account path or one of those names (<see cref="Redaction"/>).
/// Until 2026-12-04 this file also made a recorded run of Claude Code's screen, its hooks and its session file into a
/// timeline fixture (<c>probe fixture</c>); that went with the screen.
/// </summary>
internal static class FixtureMaker
{
    /// <summary>The names to mask: the account's, the computer's and the domain's (Redaction.DefaultNames), the distinctive ones, longest first.</summary>
    internal static List<string> Names() =>
        Redaction.DefaultNames()
            .Where(name => name.Length >= 3 && !name.Equals("user", StringComparison.OrdinalIgnoreCase) && !name.Equals("admin", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(name => name.Length)
            .ToList();

    /// <summary>What must never be committed, counted: e-mail addresses and account paths (Redaction.Find), and any occurrence of a masked name.</summary>
    internal static (int Emails, int Paths, int Names) Check(string text, IReadOnlyList<string> names)
    {
        var hits = Redaction.Find(text).ToList();
        var emails = hits.Count(hit => hit.Contains('@'));
        var found = 0;
        foreach (var name in names)
        {
            for (var at = text.IndexOf(name, StringComparison.OrdinalIgnoreCase); at >= 0; at = text.IndexOf(name, at + name.Length, StringComparison.OrdinalIgnoreCase))
            {
                found++;
            }
        }

        return (emails, hits.Count - emails, found);
    }
}

/// <summary>
/// Whole-word occurrences of names replaced, byte for byte, by <c>x</c>, so that no position in a text moves. An escape
/// sequence counts as a word's edge (text drawn in bold follows one directly), the text of a title or another string
/// sequence as text. Case is not minded for ASCII letters. A <c>Users</c> with one separator in front of a masked name
/// (<c>\</c>, <c>\\</c>, <c>/</c>, <c>-</c>) is masked too, so that what is left of an account path is no account path.
/// </summary>
internal sealed class Masker(IReadOnlyList<string> names)
{
    private enum State { Ground, Escape, Csi, OscCode, String }

    public IReadOnlyList<string> Names { get; } = names;

    /// <summary>How many names were masked, in all the calls.</summary>
    public int Masked { get; private set; }

    public string Text(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var masked = Bytes(bytes);
        return masked.AsSpan().SequenceEqual(bytes) ? text : Encoding.UTF8.GetString(masked);
    }

    public byte[] Bytes(byte[] data)
    {
        var result = (byte[])data.Clone();
        var escape = EscapeBytes(data);
        foreach (var name in Names)
        {
            var pattern = Encoding.UTF8.GetBytes(name);
            for (var i = 0; i + pattern.Length <= result.Length; i++)
            {
                if (!SameAt(result, i, pattern) || !Edge(result, escape, i - 1) || !Edge(result, escape, i + pattern.Length))
                {
                    continue;
                }

                result.AsSpan(i, pattern.Length).Fill((byte)'x');
                Masked++;
                var separator = i >= 2 && result[i - 1] == '\\' && result[i - 2] == '\\' ? 2
                    : i >= 1 && result[i - 1] is (byte)'\\' or (byte)'/' or (byte)'-' ? 1
                    : 0;
                var users = i - separator - 5;
                if (separator > 0 && users >= 0 && SameAt(result, users, "Users"u8) && Edge(result, escape, users - 1))
                {
                    result.AsSpan(users, 5).Fill((byte)'x');
                }

                i += pattern.Length - 1;
            }
        }

        return result;
    }

    /// <summary>Which bytes belong to an escape sequence: CSI sequences, two-byte escapes, and the introducer of an OSC or another string (its text is text).</summary>
    private static bool[] EscapeBytes(byte[] data)
    {
        var escape = new bool[data.Length];
        var state = State.Ground;
        for (var i = 0; i < data.Length; i++)
        {
            var b = data[i];
            switch (state)
            {
                case State.Ground or State.String:
                    if (b == 0x1b)
                    {
                        escape[i] = true;
                        state = State.Escape;
                    }
                    else if (b == 0x07 && state == State.String)
                    {
                        escape[i] = true;
                        state = State.Ground;
                    }

                    break;
                case State.Escape:
                    escape[i] = true;
                    state = b switch
                    {
                        (byte)'[' => State.Csi,
                        (byte)']' => State.OscCode,
                        (byte)'P' or (byte)'X' or (byte)'^' or (byte)'_' => State.String,
                        _ => State.Ground,
                    };
                    break;
                case State.Csi:
                    escape[i] = true;
                    if (b is >= 0x40 and <= 0x7e)
                    {
                        state = State.Ground;
                    }

                    break;
                case State.OscCode:
                    if (b == 0x07)
                    {
                        escape[i] = true;
                        state = State.Ground;
                    }
                    else if (b == 0x1b)
                    {
                        escape[i] = true;
                        state = State.Escape;
                    }
                    else
                    {
                        escape[i] = true;
                        if (b == (byte)';')
                        {
                            state = State.String;
                        }
                    }

                    break;
            }
        }

        return escape;
    }

    /// <summary>The bytes at <paramref name="at"/> equal the pattern, ASCII letters in either case.</summary>
    private static bool SameAt(byte[] data, int at, ReadOnlySpan<byte> pattern)
    {
        for (var k = 0; k < pattern.Length; k++)
        {
            if (Lower(data[at + k]) != Lower(pattern[k]))
            {
                return false;
            }
        }

        return true;
    }

    private static byte Lower(byte b) => b is >= (byte)'A' and <= (byte)'Z' ? (byte)(b + 32) : b;

    /// <summary>A word's edge: the start or the end, a byte of an escape sequence, or a byte that is no ASCII letter, digit or underscore.</summary>
    private static bool Edge(byte[] data, bool[] escape, int at) =>
        at < 0 || at >= data.Length || escape[at] || !(char.IsAsciiLetterOrDigit((char)data[at]) || data[at] == '_');
}

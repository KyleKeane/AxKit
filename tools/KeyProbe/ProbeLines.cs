using System.Globalization;

namespace KeyProbe;

/// <summary>
/// One line of the probe's file, read back: the time in milliseconds since the probe started, its kind (keydown, keyup,
/// syskeydown, syskeyup, char, async, raw, sent) and its fields, "name=value" or a bare word (down, up, make, break).
/// Lines starting with "#" and lines of no known kind are not lines of this kind (<see cref="ProbeLines.Read"/>).
/// </summary>
public sealed record ProbeLine(double Ms, string Kind, IReadOnlyDictionary<string, string> Fields, IReadOnlySet<string> Words)
{
    /// <summary>The virtual key of the line, or -1 for a key written as "other" or none.</summary>
    public int Vk => Fields.TryGetValue("vk", out var text) ? ProbeLines.Number(text) : -1;

    /// <summary>A key-down message (WM_KEYDOWN or WM_SYSKEYDOWN).</summary>
    public bool IsKeyDown => Kind is ProbeLines.KeyDown or ProbeLines.SysKeyDown;

    /// <summary>A key-up message (WM_KEYUP or WM_SYSKEYUP).</summary>
    public bool IsKeyUp => Kind is ProbeLines.KeyUp or ProbeLines.SysKeyUp;

    /// <summary>A number field, or -1 when it is missing or not a number.</summary>
    public long Long(string name) => Fields.TryGetValue(name, out var text) ? ProbeLines.LongNumber(text) : -1;
}

/// <summary>
/// The lines of tools\KeyProbe: written by the window (<see cref="Message"/>, <see cref="Char"/>, <see cref="Async"/>,
/// <see cref="Raw"/>, <see cref="Sent"/>) and read back for the summary (<see cref="Read"/>). Pure code, compiled into
/// tests/AxKit.Tests as well. A key outside <see cref="NamedKeys"/> is written as "other", with no code and no lParam,
/// so that the file holds nothing typed: only the keys the probe measures and the keys that move or end it.
/// </summary>
public static class ProbeLines
{
    public const string KeyDown = "keydown";
    public const string KeyUp = "keyup";
    public const string SysKeyDown = "syskeydown";
    public const string SysKeyUp = "syskeyup";
    public const string CharKind = "char";
    public const string AsyncKind = "async";
    public const string RawKind = "raw";
    public const string SentKind = "sent";

    public const int VkBackspace = 0x08;
    public const int VkTab = 0x09;
    public const int VkEnter = 0x0D;
    public const int VkEscape = 0x1B;

    /// <summary>The probe's own mark in the extra information of the keys it sends (--send): "KP".</summary>
    public const long ProbeMark = 0x4B50;

    /// <summary>
    /// The keys written by their code: Backspace, Tab, Enter, Escape, the modifiers (both sides), F4 (Alt+F4 ends the
    /// probe), Insert and Caps Lock (NVDA's keys). Every other key is "other".
    /// </summary>
    public static readonly IReadOnlySet<int> NamedKeys = new HashSet<int>
    {
        VkBackspace, VkTab, VkEnter, VkEscape, 0x10, 0x11, 0x12, 0x14, 0x2D, 0x73, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5,
    };

    private static readonly HashSet<string> Kinds = [KeyDown, KeyUp, SysKeyDown, SysKeyUp, CharKind, AsyncKind, RawKind, SentKind];

    /// <summary>The characters written by their code in a WM_CHAR line: Backspace, Tab, Enter (carriage return) and Escape.</summary>
    private static readonly HashSet<int> NamedChars = [0x08, 0x09, 0x0D, 0x1B];

    /// <summary>
    /// A key message the text got: the kind, the text ("line" or "multi"), the virtual key, lParam whole and split
    /// (repeat count bits 0-15, scan code 16-23, extended bit 24, bit 30 the key was down before, bit 31 the key is
    /// being released), GetMessageTime, GetMessageExtraInfo, GetKeyState and GetAsyncKeyState of the key at the message.
    /// </summary>
    public static string Message(double ms, string kind, string text, int vk, long lParam, int messageTime, long extraInfo, short keyState, short asyncState)
    {
        if (!NamedKeys.Contains(vk))
        {
            return $"{Time(ms)} {kind} text={text} vk=other";
        }

        var repeat = lParam & 0xFFFF;
        var scan = (lParam >> 16) & 0xFF;
        var extended = (lParam >> 24) & 1;
        var bit30 = (lParam >> 30) & 1;
        var bit31 = (lParam >> 31) & 1;
        return string.Create(CultureInfo.InvariantCulture,
            $"{Time(ms)} {kind} text={text} vk={Hex(vk)} lparam={Hex(lParam & 0xFFFFFFFF)} repeat={repeat} scan={Hex(scan)} extended={extended} bit30={bit30} bit31={bit31} time={messageTime} extra={Hex(extraInfo)} keystate={Hex((ushort)keyState)} async={Hex((ushort)asyncState)}");
    }

    /// <summary>A WM_CHAR the text got: the code for Backspace, Tab, Enter and Escape, "other" for any other character.</summary>
    public static string Char(double ms, string text, int code) =>
        $"{Time(ms)} {CharKind} text={text} code={(NamedChars.Contains(code) ? Hex(code) : "other")}";

    /// <summary>A change of GetAsyncKeyState of a key, read by the sampler (the first reading of each key is written too).</summary>
    public static string Async(double ms, int vk, bool down) => $"{Time(ms)} {AsyncKind} vk={Hex(vk)} {(down ? "down" : "up")}";

    /// <summary>
    /// A WM_INPUT of a keyboard: the virtual key, make or break, the scan code, the flags, the device handle (0 for a key
    /// sent by a program), the extra information and wParam (0 the window was in front, 1 it was not). A key outside
    /// <see cref="NamedKeys"/> is written with make or break alone.
    /// </summary>
    public static string Raw(double ms, int vk, bool isBreak, int scan, int flags, long device, long extraInfo, long wParam)
    {
        var edge = isBreak ? "break" : "make";
        if (!NamedKeys.Contains(vk))
        {
            return $"{Time(ms)} {RawKind} vk=other {edge}";
        }

        return string.Create(CultureInfo.InvariantCulture,
            $"{Time(ms)} {RawKind} vk={Hex(vk)} {edge} scan={Hex(scan)} flags={Hex(flags)} device={Hex(device)} extra={Hex(extraInfo)} wparam={wParam}");
    }

    /// <summary>A key the probe sent itself (--send), down or up.</summary>
    public static string Sent(double ms, int vk, bool up) => $"{Time(ms)} {SentKind} vk={Hex(vk)} {(up ? "up" : "down")}";

    /// <summary>The lines of the known kinds, in the order of their times (a stable order for equal times).</summary>
    public static IReadOnlyList<ProbeLine> Read(IEnumerable<string> lines)
    {
        var read = new List<ProbeLine>();
        foreach (var text in lines)
        {
            if (Parse(text) is { } line)
            {
                read.Add(line);
            }
        }

        return [.. read.OrderBy(line => line.Ms)];
    }

    /// <summary>One line, or null for a comment, a blank or a line of no known kind.</summary>
    public static ProbeLine? Parse(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || text.StartsWith('#') || !Kinds.Contains(parts[1])
            || !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var ms))
        {
            return null;
        }

        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var words = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in parts.Skip(2))
        {
            var equals = part.IndexOf('=');
            if (equals > 0)
            {
                fields[part[..equals]] = part[(equals + 1)..];
            }
            else
            {
                words.Add(part);
            }
        }

        return new ProbeLine(ms, parts[1], fields, words);
    }

    /// <summary>A number written by the probe, "0x" and hexadecimal or decimal; -1 for anything else ("other").</summary>
    public static int Number(string text) => (int)LongNumber(text);

    /// <summary>As <see cref="Number"/>, for the numbers that need 64 bits (a device handle, extra information).</summary>
    public static long LongNumber(string text)
    {
        if (text.StartsWith("0x", StringComparison.Ordinal))
        {
            return long.TryParse(text[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex) ? hex : -1;
        }

        return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : -1;
    }

    /// <summary>A time in milliseconds, three decimals, the same on every computer.</summary>
    public static string Time(double ms) => ms.ToString("0.000", CultureInfo.InvariantCulture);

    private static string Hex(long value) => "0x" + value.ToString("X", CultureInfo.InvariantCulture);
}

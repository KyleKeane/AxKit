using System.Runtime.InteropServices;
using System.Text;

namespace AxKit.Core;

/// <summary>
/// A text file as axDown holds it (docs/axDown/SPEC.md AD-3): the text with <c>\r\n</c> line endings for the edit control, and
/// what is needed to write it back as it was found: the encoding, whether it had a byte order mark, and its line
/// ending. <see cref="FromBytes"/> and <see cref="ToBytes"/> are the pure core; <see cref="Read"/> and
/// <see cref="Write"/> only add the file.
/// </summary>
public sealed record TextDocument(string Text, Encoding Encoding, bool ByteOrderMark, string LineEnding)
{
    /// <summary>AD-3.7: the EDIT control stops being usable long before this.</summary>
    public const long MaxBytes = 32L * 1024 * 1024;

    /// <summary>A size in whole megabytes, as the limits are told: "32 MB".</summary>
    public static string Megabytes(long bytes) => $"{bytes / (1024 * 1024)} MB";

    /// <summary>The sentence for a file over <see cref="MaxBytes"/>, exact and without an app's name: "name is 33,554,433 bytes, over the 32 MB a window can open."</summary>
    public static string TooLarge(string name, long length) => $"{name} is {length:N0} bytes, over the {Megabytes(MaxBytes)} a window can open.";

    // Constructed to know their marks (GetPreamble); GetBytes never writes a mark, ToBytes adds it when the file had one.
    private static readonly Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
    private static readonly Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Encoding Utf16LittleEndian = new UnicodeEncoding(bigEndian: false, byteOrderMark: true);
    private static readonly Encoding Utf16BigEndian = new UnicodeEncoding(bigEndian: true, byteOrderMark: true);

    static TextDocument()
    {
        // The Windows code pages (1252 and the others) are not built into .NET's defaults; this provider is part of .NET.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>A new document: UTF-8 without a mark, Windows line endings (AD-3.3, AD-3.4).</summary>
    public static TextDocument Empty() => new(string.Empty, Utf8, ByteOrderMark: false, "\r\n");

    /// <summary>
    /// Reads the file. Throws <see cref="InvalidOperationException"/> for a file over <see cref="MaxBytes"/> or one that is
    /// not text (AD-3.7), and the usual I/O exceptions.
    /// </summary>
    public static TextDocument Read(string path)
    {
        var length = new FileInfo(path).Length;
        if (length > MaxBytes)
        {
            // Exact and without an app's name: the reader is every editor's, and a size in whole megabytes would say
            // a file one byte over is 32 MB.
            throw new InvalidOperationException(TooLarge(Path.GetFileName(path), length));
        }

        var document = FromBytes(File.ReadAllBytes(path));
        if (document.Text.Contains('\0'))
        {
            // The edit control holds text up to the first NUL character: the rest would be lost on the next save.
            throw new InvalidOperationException($"{Path.GetFileName(path)} is not a text file (it holds a NUL character).");
        }

        return document;
    }

    /// <summary>Writes <paramref name="text"/> (with <c>\r\n</c> line endings, as the edit control gives it) back in this document's encoding and line ending.</summary>
    public void Write(string path, string text) => SafeFile.WriteAllBytes(path, ToBytes(text)); // Data written, text-documents: the editors' save of a document.

    /// <summary>The text written as <see cref="Write"/> writes it, past the file door (<see cref="ToolDoor.Exceptions"/>): for an item's edit through <see cref="Changes"/> alone, which Ctrl+Z undoes.</summary>
    public void WritePastDoor(string path, string text) => SafeFile.WritePastDoor(path, ToBytes(text));

    /// <summary>
    /// AD-3.1: a byte order mark decides UTF-8, UTF-16 little or big endian; without one, valid UTF-8 is UTF-8 and
    /// anything else the system's ANSI code page. AD-3.4: the first line ending in the file is the file's.
    /// </summary>
    public static TextDocument FromBytes(byte[] bytes)
    {
        Encoding encoding;
        var mark = true;
        int start;
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            encoding = Utf8;
            start = 3;
        }
        else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            encoding = Utf16LittleEndian;
            start = 2;
        }
        else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            encoding = Utf16BigEndian;
            start = 2;
        }
        else
        {
            encoding = IsValidUtf8(bytes) ? Utf8 : SystemCodePage();
            mark = false;
            start = 0;
        }

        var raw = encoding.GetString(bytes, start, bytes.Length - start);
        return new TextDocument(NormalizeLineEndings(raw), encoding, mark, DetectLineEnding(raw));
    }

    /// <summary>The bytes of <paramref name="text"/> in this document's encoding, with its mark and its line ending (AD-3.3, AD-3.4).</summary>
    public byte[] ToBytes(string text)
    {
        // Every line ending becomes the document's, a lone LF or CR pasted into the edit control included (a Unix
        // clipboard; were only \r\n replaced, a CRLF file would gain bare LFs).
        var normalized = NormalizeLineEndings(text);
        var body = Encoding.GetBytes(LineEnding == "\r\n" ? normalized : normalized.Replace("\r\n", LineEnding));
        if (!ByteOrderMark)
        {
            return body;
        }

        var preamble = Encoding.GetPreamble();
        var all = new byte[preamble.Length + body.Length];
        preamble.CopyTo(all, 0);
        body.CopyTo(all, preamble.Length);
        return all;
    }

    /// <summary>
    /// Whether this document's encoding can hold every character of <paramref name="text"/> (AD-3.3a): always for
    /// UTF-8 and UTF-16; for a Windows code page, when the text comes back the same from its bytes. A character the
    /// page lacks is otherwise written as a question mark, or as a letter that looks like it, without a word.
    /// </summary>
    public bool Holds(string text) =>
        Encoding.CodePage is 65001 or 1200 or 1201 || Encoding.GetString(Encoding.GetBytes(text)) == text;

    /// <summary>
    /// The first character of <paramref name="text"/> this document's encoding cannot hold, with the line it is in
    /// (from 1), for the question before a save (AD-3.3a); null when it holds them all.
    /// </summary>
    public (string Character, int Line)? FirstNotHeld(string text)
    {
        if (Holds(text))
        {
            return null;
        }

        var line = 1;
        foreach (var rune in text.EnumerateRunes())
        {
            var one = rune.ToString();
            if (one == "\n")
            {
                line++;
            }
            else if (Encoding.GetString(Encoding.GetBytes(one)) != one)
            {
                return (one, line);
            }
        }

        return null;
    }

    /// <summary>The same document as UTF-8 without a mark, its line ending kept: what a text is saved as when the file's own encoding cannot hold it (AD-3.3a).</summary>
    public TextDocument AsUtf8() => this with { Encoding = Utf8, ByteOrderMark = false };

    /// <summary>For the status bar (AD-3.2): "UTF-8", "UTF-8 with BOM", "UTF-16 LE", "UTF-16 BE", "Windows-1252".</summary>
    public string EncodingName => Encoding.CodePage switch
    {
        65001 => ByteOrderMark ? "UTF-8 with BOM" : "UTF-8",
        1200 => "UTF-16 LE",
        1201 => "UTF-16 BE",
        _ => char.ToUpperInvariant(Encoding.WebName[0]) + Encoding.WebName[1..],
    };

    /// <summary>For the status bar (AD-3.4): "CRLF", "LF" or "CR".</summary>
    public string LineEndingName => LineEnding switch
    {
        "\r\n" => "CRLF",
        "\n" => "LF",
        _ => "CR",
    };

    private static bool IsValidUtf8(byte[] bytes)
    {
        try
        {
            StrictUtf8.GetCharCount(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static string DetectLineEnding(string text)
    {
        var at = text.IndexOfAny(['\r', '\n']);
        if (at < 0)
        {
            return "\r\n";
        }

        if (text[at] == '\n')
        {
            return "\n";
        }

        return at + 1 < text.Length && text[at + 1] == '\n' ? "\r\n" : "\r";
    }

    /// <summary>Every line ending becomes <c>\r\n</c>, which is what a multi-line edit control holds.</summary>
    private static string NormalizeLineEndings(string text)
    {
        if (!text.Contains('\r') && !text.Contains('\n'))
        {
            return text;
        }

        return text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
    }

    /// <summary>The ANSI code page of this Windows; 1252 when it cannot be asked (another OS, an unknown page) or is UTF-8 itself.</summary>
    private static Encoding SystemCodePage()
    {
        try
        {
            // 65001 when Windows runs with "Use Unicode UTF-8 for worldwide language support". The bytes were just found
            // not to be UTF-8: decoding them as UTF-8 would replace every non-ASCII byte, and a save would write that back.
            if (OperatingSystem.IsWindows() && GetACP() is var page && page != 65001)
            {
                return Encoding.GetEncoding((int)page);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            // An unknown ANSI code page: falls through to 1252 below.
        }

        return Encoding.GetEncoding(1252);
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetACP();
}

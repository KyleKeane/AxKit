namespace AxChatCloud.Core.Record;

/// <summary>
/// A program's reader of one line of its record, without its line end (for Claude Code,
/// <c>ClaudeCodeTranscript.Parse</c>, passed as a method group): the entry, or null for a line of a kind not read and
/// for one that is no JSON object, and in <paramref name="what"/> which of those the line was, for the counters and
/// the stop rules of <see cref="RecordTail"/> (docs/axChatCloud/stream-mode.md SM-14.6). <paramref name="offset"/>
/// is the line's place in the file, from which an entry without an id of its own gets one.
/// </summary>
public delegate RecordEntry? RecordLineParser(ReadOnlySpan<byte> line, long offset, out RecordLine what);

/// <summary>What one read of a record found: its entries in file order, and its lines counted by what each was.</summary>
/// <param name="Read">Lines read as an entry in a shape known.</param>
/// <param name="Skipped">Lines of a kind not read, passed over at their type (SM-14.4).</param>
/// <param name="NotJson">Lines that were no JSON object.</param>
/// <param name="TooLong">Lines over <see cref="RecordTail.MaxLineBytes"/>, passed over unread.</param>
/// <param name="Unknown">Entries of a kind read that lacked what their kind needs; returned all the same (SM-14.5, SM-14.6).</param>
/// <param name="Repeated">Entries dropped because an entry of the same id was returned before.</param>
public sealed record RecordRead(IReadOnlyList<RecordEntry> Entries, int Read, int Skipped, int NotJson, int TooLong, int Unknown, int Repeated)
{
    /// <summary>Every line looked at, whatever it was; 0 for a file that could not be opened.</summary>
    public int Lines => Read + Skipped + NotJson + TooLong + Unknown;
}

/// <summary>
/// The reader of one session file, whole, in one look (docs/axChatCloud/stream-mode.md SM-14.3 and SM-14.6), off the
/// window's thread. Neutral: the program's own line reader is handed in, and this class knows only bytes, lines and
/// <see cref="RecordEntry"/>. The file is opened shared for reading, writing and deleting, so that the program's own
/// handle is never in the way, read in bytes from its start, split at LF, and each line handed to the reader; the
/// bytes after the last LF are not a line. An entry whose id was already returned is dropped. The entries come back
/// in file order, never sorted by their times. (Until 2026-12-04 it also followed a file as the program appended to
/// it, for the screen of Claude Code, which is gone; the name stayed.)
/// </summary>
public sealed class RecordTail
{
    /// <summary>The longest line read (SM-14.3); a longer one is passed over to its line end and counted. Claude Code's lines were measured up to 533 KB.</summary>
    public const int MaxLineBytes = 4 * 1024 * 1024;

    /// <summary>This many lines in a row that are no JSON object stop the reader (SM-14.6).</summary>
    public const int NotJsonInARow = 3;

    /// <summary>The last this many entries of the kinds read are watched for entries that lacked their fields (SM-14.6).</summary>
    public const int FieldsWindow = 50;

    /// <summary>More than this many entries without their fields among the last <see cref="FieldsWindow"/> stop the reader (SM-14.6).</summary>
    public const int FieldsFaults = 10;

    private const byte LineEnd = (byte)'\n';
    private const byte CarriageReturn = (byte)'\r';

    /// <summary>The bytes read from the file at once.</summary>
    private const int ChunkBytes = 64 * 1024;

    private readonly RecordLineParser _parse;
    private readonly List<RecordEntry> _entries = [];

    /// <summary>The ids of the entries returned, so that none is returned twice.</summary>
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

    /// <summary>The last <see cref="FieldsWindow"/> entries, true for one that lacked its fields, as a ring.</summary>
    private readonly bool[] _fields = new bool[FieldsWindow];

    private int _fieldsCount;
    private int _fieldsNext;
    private int _fieldsFaults;
    private int _notJsonRun;
    private bool _stopped;

    /// <summary>The rest of a line is passed over to its line end: a line too long.</summary>
    private bool _skipLine;

    /// <summary>The bytes of a line that runs past the end of one read of the file, and where in the file it starts.</summary>
    private byte[] _pending = [];

    private int _pendingLength;
    private long _pendingStart;

    private int _read;
    private int _skipped;
    private int _notJson;
    private int _tooLong;
    private int _unknown;
    private int _repeated;

    private RecordTail(RecordLineParser parse) => _parse = parse;

    /// <summary>
    /// The entries of the whole file at <paramref name="path"/>, in file order, up to <paramref name="end"/> bytes (the
    /// list of conversations reads a file's start alone). A line that has no line end before the end is not read; a
    /// file that is missing or cannot be opened gives no entries and no lines; the stop rules end the reading where
    /// they apply, and what was read up to there is returned; so it is when the reading fails on the way. Any other
    /// failure of the reading goes up to the caller, which takes the file as not read.
    /// </summary>
    public static RecordRead ReadAll(string path, RecordLineParser parse, long end = long.MaxValue)
    {
        var reader = new RecordTail(parse);
        FileStream file;
        try
        {
            file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // Not there, held by another program without sharing, a delete under way, no right to it: nothing read.
            return reader.Result();
        }

        using (file)
        {
            try
            {
                reader.ReadFrom(file, end);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // What was read before the failure stands.
            }
        }

        return reader.Result();
    }

    private RecordRead Result() => new(_entries, _read, _skipped, _notJson, _tooLong, _unknown, _repeated);

    private void ReadFrom(FileStream file, long end)
    {
        var limit = Math.Min(file.Length, end);
        var chunk = new byte[ChunkBytes];
        long done = 0;
        while (done < limit && !_stopped)
        {
            var count = file.Read(chunk, 0, (int)Math.Min(chunk.Length, limit - done));
            if (count == 0)
            {
                break;
            }

            Take(chunk.AsSpan(0, count), done);
            done += count;
        }
    }

    /// <summary>The bytes of one read, which start at <paramref name="chunkStart"/> in the file, split into lines.</summary>
    private void Take(ReadOnlySpan<byte> chunk, long chunkStart)
    {
        var at = 0;
        while (at < chunk.Length && !_stopped)
        {
            var rest = chunk[at..];
            var end = rest.IndexOf(LineEnd);
            if (end < 0)
            {
                Hold(rest, chunkStart + at);
                return;
            }

            var piece = rest[..end];
            if (_skipLine)
            {
                _skipLine = false;
            }
            else if (_pendingLength == 0)
            {
                Line(piece, chunkStart + at);
            }
            else if ((long)_pendingLength + piece.Length > MaxLineBytes)
            {
                _pendingLength = 0;
                PassedOver();
            }
            else
            {
                Append(piece);
                Line(_pending.AsSpan(0, _pendingLength), _pendingStart);
                _pendingLength = 0;
            }

            at += end + 1;
        }
    }

    /// <summary>The bytes after the last LF of a read: kept until their LF comes, or passed over when the line is too long.</summary>
    private void Hold(ReadOnlySpan<byte> rest, long offset)
    {
        if (_skipLine)
        {
            return;
        }

        if (_pendingLength == 0)
        {
            _pendingStart = offset;
        }

        if ((long)_pendingLength + rest.Length > MaxLineBytes)
        {
            _pendingLength = 0;
            _pending = [];
            _skipLine = true;
            PassedOver();
            return;
        }

        Append(rest);
    }

    private void Append(ReadOnlySpan<byte> bytes)
    {
        var needed = _pendingLength + bytes.Length;
        if (_pending.Length < needed)
        {
            var grown = new byte[Math.Max(needed, Math.Max(_pending.Length * 2, 4096))];
            _pending.AsSpan(0, _pendingLength).CopyTo(grown);
            _pending = grown;
        }

        bytes.CopyTo(_pending.AsSpan(_pendingLength));
        _pendingLength = needed;
    }

    /// <summary>A line too long to read: counted once, and it ends a run of lines that are no JSON.</summary>
    private void PassedOver()
    {
        _tooLong++;
        _notJsonRun = 0;
    }

    /// <summary>One whole line without its LF, which starts at <paramref name="offset"/> in the file.</summary>
    private void Line(ReadOnlySpan<byte> line, long offset)
    {
        if (line.Length > MaxLineBytes)
        {
            PassedOver();
            return;
        }

        if (line.IsEmpty || (line.Length == 1 && line[0] == CarriageReturn))
        {
            // An empty line says nothing and counts for nothing.
            return;
        }

        var entry = _parse(line, offset, out var what);
        switch (what)
        {
            case RecordLine.Read:
                _read++;
                break;
            case RecordLine.Skipped:
                _skipped++;
                break;
            case RecordLine.NotJson:
                _notJson++;
                break;
            default:
                _unknown++;
                break;
        }

        _notJsonRun = what == RecordLine.NotJson ? _notJsonRun + 1 : 0;
        if (_notJsonRun >= NotJsonInARow)
        {
            _stopped = true;
            return;
        }

        if (entry is null)
        {
            return;
        }

        CountFields(what == RecordLine.Unknown);
        if (_seen.Add(entry.Id))
        {
            _entries.Add(entry);
        }
        else
        {
            _repeated++;
        }

        if (_fieldsFaults > FieldsFaults)
        {
            _stopped = true;
        }
    }

    /// <summary>One more entry of a kind read into the ring of the last <see cref="FieldsWindow"/>.</summary>
    private void CountFields(bool lacked)
    {
        if (_fieldsCount == FieldsWindow)
        {
            if (_fields[_fieldsNext])
            {
                _fieldsFaults--;
            }
        }
        else
        {
            _fieldsCount++;
        }

        _fields[_fieldsNext] = lacked;
        if (lacked)
        {
            _fieldsFaults++;
        }

        _fieldsNext = (_fieldsNext + 1) % FieldsWindow;
    }
}

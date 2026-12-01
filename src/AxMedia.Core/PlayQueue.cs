namespace AxMedia.Core;

/// <summary>
/// The queue (SPEC.md AM-3): the files to play in order and the one playing. The window plays from
/// <see cref="Playing"/> and fills its list from <see cref="Lines"/>. The queue holds paths, not entries: it is
/// what was handed over and nothing changes it while the user browses elsewhere (AM-D2). From AxFile.Core
/// (2026-10-22), without the operations' status lines, which stayed axFile's.
/// </summary>
public sealed class PlayQueue
{
    public const string EmptyText = "Queue is empty";
    public const string PlayingMark = " (playing)";

    private readonly List<string> _paths = [];

    /// <summary>Each file's number in the order of adding, beside <see cref="_paths"/>: what "the order added" puts the queue back in (AM-3.6).</summary>
    private readonly List<int> _added = [];

    private int _nextAdded;

    /// <summary>
    /// Whether the queue is kept in the order of the files' names rather than in the order they were added
    /// (AM-3.6; the maintainer, 2026-11-22: a sort "that reorders the queue", so that the files play in the order
    /// shown). While it is, files added later take their place by name.
    /// </summary>
    public bool ByName { get; private set; }

    public IReadOnlyList<string> Paths => _paths;

    public int Count => _paths.Count;

    /// <summary>The index of the file playing, or the last one played; -1 with none.</summary>
    public int Playing { get; private set; } = -1;

    public string? PlayingPath => Playing >= 0 && Playing < _paths.Count ? _paths[Playing] : null;

    public string? PlayingName => PlayingPath is { } path ? Path.GetFileName(path) : null;

    /// <summary>The queue replaced by <paramref name="paths"/> (a play from axFile, a start with paths), playing from <paramref name="start"/>.</summary>
    public void Set(IReadOnlyList<string> paths, int start)
    {
        _paths.Clear();
        _added.Clear();
        Append(paths);
        Playing = start >= 0 && start < _paths.Count ? start : -1;
        Order();
    }

    /// <summary>Add: the paths appended, or put in their places by name while the queue is kept by name; how many were.</summary>
    public int Add(IEnumerable<string> paths)
    {
        var before = _paths.Count;
        Append(paths);
        Order();
        return _paths.Count - before;
    }

    /// <summary>Clear queue: the files gone.</summary>
    public void Clear()
    {
        _paths.Clear();
        _added.Clear();
        Playing = -1;
    }

    /// <summary>
    /// Options → Sort by (AM-3.6): the queue itself put in the order of the files' names (Windows' natural order,
    /// 2 before 10), or back in the order the files were added. The file playing stays the one playing, at its
    /// new place, and what plays after it is what follows it in the new order.
    /// </summary>
    public void OrderBy(bool name)
    {
        ByName = name;
        Order();
    }

    /// <summary>
    /// The files put in the user's own order (AM-3.7, bundle AX-8.18, K3: Alt+Up and Alt+Down in the queue):
    /// <paramref name="order"/> gives each new place's old index, every index once. The order added becomes this
    /// order, so that Sort by, The order added keeps it; the file playing stays the one playing. False, and nothing
    /// changes, for an order that is not every index once, or while the queue is kept by name.
    /// </summary>
    public bool Reorder(IReadOnlyList<int> order)
    {
        if (ByName || order.Count != _paths.Count || order.Distinct().Count() != order.Count || order.Any(i => i < 0 || i >= _paths.Count))
        {
            return false;
        }

        var paths = order.Select(i => _paths[i]).ToList();
        var numbers = _added.Order().ToList();
        var playing = Playing >= 0 ? order.ToList().IndexOf(Playing) : -1;
        _paths.Clear();
        _paths.AddRange(paths);
        _added.Clear();
        _added.AddRange(numbers);
        Playing = playing;
        return true;
    }

    private void Append(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            _paths.Add(path);
            _added.Add(_nextAdded++);
        }
    }

    /// <summary>The files put in the order the queue is kept in, the playing index following its file.</summary>
    private void Order()
    {
        var positions = Enumerable.Range(0, _paths.Count);
        var order = ByName
            ? positions.OrderBy(i => Path.GetFileName(_paths[i]), AxKit.Core.NaturalOrder.Instance).ThenBy(i => _added[i]).ToList()
            : positions.OrderBy(i => _added[i]).ToList();
        var paths = order.Select(i => _paths[i]).ToList();
        var added = order.Select(i => _added[i]).ToList();
        var playing = Playing >= 0 ? order.IndexOf(Playing) : -1;
        _paths.Clear();
        _paths.AddRange(paths);
        _added.Clear();
        _added.AddRange(added);
        Playing = playing;
    }

    /// <summary>Whether <paramref name="index"/> names a queued file rather than the empty text.</summary>
    public bool IsFile(int index) => index >= 0 && index < _paths.Count;

    /// <summary>The playing index moved to a queued file; false when the index is not one.</summary>
    public bool Select(int index)
    {
        if (!IsFile(index))
        {
            return false;
        }

        Playing = index;
        return true;
    }

    /// <summary>The next file to play when one ends; false at the end, the index staying on the last one.</summary>
    public bool MoveOn()
    {
        if (Playing + 1 >= _paths.Count)
        {
            return false;
        }

        Playing++;
        return true;
    }

    /// <summary>
    /// The file at <paramref name="index"/> taken out (Delete in the list): its name, or null when the index is no
    /// file. The playing index follows its file; when the file playing is the one removed, the index stays and now
    /// names the file after it, or -1 past the end, for the window to play.
    /// </summary>
    public string? Remove(int index)
    {
        if (!IsFile(index))
        {
            return null;
        }

        var name = Path.GetFileName(_paths[index]);
        _paths.RemoveAt(index);
        _added.RemoveAt(index);
        if (index < Playing || Playing >= _paths.Count)
        {
            Playing = index < Playing ? Playing - 1 : -1;
        }

        return name;
    }

    /// <summary>The list's lines: the files by name, the playing one marked while <paramref name="active"/>; the one empty line when there is nothing.</summary>
    public IReadOnlyList<string> Lines(bool active)
    {
        if (_paths.Count == 0)
        {
            return [EmptyText];
        }

        var lines = new List<string>(_paths.Count);
        for (var i = 0; i < _paths.Count; i++)
        {
            lines.Add(Path.GetFileName(_paths[i]) + (active && i == Playing ? PlayingMark : string.Empty));
        }

        return lines;
    }

    /// <summary>"Queue, 12 items", "Queue, 1 item", "Queue": the list's accessible name (AM-2.1).</summary>
    public string ListName => _paths.Count switch
    {
        0 => "Queue",
        1 => "Queue, 1 item",
        _ => $"Queue, {_paths.Count} items",
    };

    /// <summary>Ctrl+I on a queued file: its name and place, "03 Chapter 3.mp3, 3 of 12".</summary>
    public string Information(int index) => $"{Path.GetFileName(_paths[index])}, {index + 1} of {_paths.Count}";

    /// <summary>The status bar's right text (AM-2.2): "3 of 12, speed 1.25"; empty with nothing playing.</summary>
    public string PlaceText(double speed) =>
        Playing < 0 ? string.Empty : $"{Playing + 1} of {_paths.Count}, {AxKit.Core.MediaFiles.SpeedText(speed).ToLowerInvariant()}";
}

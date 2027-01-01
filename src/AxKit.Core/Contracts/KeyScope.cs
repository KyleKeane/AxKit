namespace AxKit.Core.Contracts;

/// <summary>How far a key is heard.</summary>
public enum KeyReach
{
    AnyProgram,
    EveryWindow,
    Piece,
    WindowType,
    Window,
}

/// <summary>
/// Where a key is heard: in any program, in every window, in a piece wherever it stands, in the windows of one type, or
/// in windows by name. The last two may be narrowed to the piece that has the focus; with no piece named the key is
/// heard in the whole window.
/// </summary>
public sealed record KeyScope
{
    /// <summary>Every window of axKit, in whatever has the focus.</summary>
    public static readonly KeyScope EveryWindow = new(KeyReach.EveryWindow, [], null, []);

    private KeyScope(KeyReach reach, IReadOnlyList<PieceId> pieces, WindowType? type, IReadOnlyList<WindowId> windows)
    {
        Reach = reach;
        Pieces = pieces;
        Type = type;
        Windows = windows;
    }

    public KeyReach Reach { get; }

    public IReadOnlyList<PieceId> Pieces { get; }

    public WindowType? Type { get; }

    /// <summary>The windows by name; for a key of any program, the window it opens.</summary>
    public IReadOnlyList<WindowId> Windows { get; }

    /// <summary>The piece in whose own copy of the piece named the key is not heard, null where there is none.</summary>
    public PieceId? NotIn { get; private init; }

    /// <summary>The scope in words, for a page.</summary>
    public string Words
    {
        get
        {
            var windows = string.Join(", ", Windows.Select(id => WindowTable.Of(id).Name));
            var pieces = string.Join(", ", Pieces.Select(id => TablePage.Words(id)));
            var where = Reach switch
            {
                KeyReach.AnyProgram => "any program, for " + windows,
                KeyReach.EveryWindow => "every window",
                KeyReach.Piece => "piece: " + pieces + (NotIn is { } but ? ", not in the one of " + TablePage.Words(but) : ""),
                KeyReach.WindowType => "window type: " + TablePage.Words(Type!.Value),
                _ => "window: " + windows,
            };
            return Reach is KeyReach.WindowType or KeyReach.Window && Pieces.Count > 0 ? $"{where}, in {pieces}" : where;
        }
    }

    /// <summary>A key Windows gives axKit from every program; it opens this window.</summary>
    public static KeyScope AnyProgram(WindowId opens) => new(KeyReach.AnyProgram, [], null, [opens]);

    /// <summary>A key of a piece, or of several that share it.</summary>
    public static KeyScope Of(params PieceId[] pieces) => new(KeyReach.Piece, pieces, null, []);

    /// <summary>A key of a piece, but not of the one another piece brings up: of a dialog, but not of the queue's.</summary>
    public static KeyScope OfBut(PieceId piece, PieceId notIn) => new(KeyReach.Piece, [piece], null, []) { NotIn = notIn };

    /// <summary>A key of every window of a type, where the piece named has the focus.</summary>
    public static KeyScope Of(WindowType type, params PieceId[] pieces) => new(KeyReach.WindowType, pieces, type, []);

    /// <summary>A key of one window, where the piece named has the focus.</summary>
    public static KeyScope Of(WindowId window, params PieceId[] pieces) => new(KeyReach.Window, pieces, null, [window]);

    /// <summary>A key of a few windows that share it.</summary>
    public static KeyScope OfWindows(params WindowId[] windows) => new(KeyReach.Window, [], null, windows);

    /// <summary>A key of a few windows that share it, where the piece named has the focus.</summary>
    public static KeyScope OfWindows(IReadOnlyList<WindowId> windows, params PieceId[] pieces) => new(KeyReach.Window, pieces, null, windows);

    /// <summary>
    /// Whether the key is heard where the focus is. <paramref name="over"/> is the small box, the dialog or the queue that
    /// stands in place of the window's parts, null where none does: a key a window narrows to a piece is of its own part,
    /// so the same piece in what stands over the window has the keys of that and not the window's.
    /// </summary>
    public bool IsHeardAt(WindowRow window, PieceId focus, PieceId? over = null) => Reach switch
    {
        KeyReach.AnyProgram => true,
        KeyReach.Piece => (NotIn is null || over != NotIn) && (Pieces.Contains(focus) || (over is { } piece && Pieces.Contains(piece))),
        _ => IsHeardIn(window) && (Pieces.Count == 0 || (over is null && Pieces.Contains(focus))),
    };

    /// <summary>Whether the key is heard in a window: every window's, its type's or its own.</summary>
    public bool IsHeardIn(WindowRow window) => Reach switch
    {
        KeyReach.EveryWindow => true,
        KeyReach.WindowType => Type == window.Type,
        KeyReach.Window => Windows.Contains(window.Id),
        _ => false,
    };
}

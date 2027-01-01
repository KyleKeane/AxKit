namespace AxKit.Core.Contracts;

/// <summary>
/// The pieces a key can belong to, from the closed list of docs/axKit/pieces.md. The row of a list is not here: it
/// takes no key.
/// </summary>
public enum PieceId
{
    Button,
    List,

    /// <summary>It has the keys of the list that only move, and its own in place of selecting.</summary>
    ListWithSettings,

    ReadOnlyText,
    OneLineField,
    SeveralLines,
    Menu,

    /// <summary>It takes no key of its own: F9 says it from anywhere.</summary>
    StatusBar,

    TerminalScreen,

    /// <summary>A component: information, a question or a form.</summary>
    Dialog,

    /// <summary>A component: one field of one line over the text or on the row.</summary>
    SmallBox,

    /// <summary>A component: the dialogs that arrived and wait.</summary>
    Queue,

    /// <summary>A component: the cursor stays in the field, and the list follows it.</summary>
    FieldWithList,
}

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
                KeyReach.Piece => "piece: " + pieces,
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

    /// <summary>A key of every window of a type, where the piece named has the focus.</summary>
    public static KeyScope Of(WindowType type, params PieceId[] pieces) => new(KeyReach.WindowType, pieces, type, []);

    /// <summary>A key of one window, where the piece named has the focus.</summary>
    public static KeyScope Of(WindowId window, params PieceId[] pieces) => new(KeyReach.Window, pieces, null, [window]);

    /// <summary>A key of a few windows that share it.</summary>
    public static KeyScope OfWindows(params WindowId[] windows) => new(KeyReach.Window, [], null, windows);

    /// <summary>Whether the key is heard in a window: every window's, its type's or its own.</summary>
    public bool IsHeardIn(WindowRow window) => Reach switch
    {
        KeyReach.EveryWindow => true,
        KeyReach.WindowType => Type == window.Type,
        KeyReach.Window => Windows.Contains(window.Id),
        _ => false,
    };
}

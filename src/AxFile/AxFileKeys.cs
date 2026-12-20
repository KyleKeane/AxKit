using AxKit.Forms;

namespace AxFile;

/// <summary>
/// axFile's window-specific keys (SPEC.md AF-6.2; bundle AX-8). A key is changed here and nowhere else: the menu
/// items, the window's command list (<c>FileForm</c>, app-kit AK-2) and the F1 text read this table. The bundle-wide keys
/// (F1, the control keys, find, Ctrl+S, text size) are <c>AxKit.Forms.BundleKeys</c>. Enter, Backspace, Space, F2,
/// Delete, Ctrl+X, Ctrl+C, Ctrl+V, Ctrl+A, Ctrl+Shift+A, Shift+F10 and the Applications key act in the folder list
/// only; in the address field Enter, Escape and the arrows with Alt and alone are the field's commands; in Ctrl+B's
/// list Delete, Ctrl+Space and F8 act on the bookmark in hand; in a notice's field or the rename box the rest are the
/// field's own.
/// </summary>
public static class AxFileKeys
{
    /// <summary>In the folder list: Enter opens the entry (a folder in the list, a file in the program Windows has for it); in the address field: the folder typed.</summary>
    public const Keys Open = Keys.Return;

    /// <summary>In the folder list: the file read in axPreview (AF-3.2); a folder in a new axFile window, File Explorer's Shift+Enter.</summary>
    public const Keys Preview = Keys.Shift | Keys.Return;

    /// <summary>In the list: the parent folder, the folder just left selected.</summary>
    public const Keys Up = Keys.Back;

    /// <summary>A new axFile window on the folder shown, File Explorer's key for it (AF-3.3).</summary>
    public const Keys NewWindow = Keys.Control | Keys.N;

    public const Keys Refresh = Keys.F5;

    /// <summary>
    /// In the folder list: the entry in focus, or the selected entries, added to Bookmarks or removed from them; in
    /// Ctrl+B's list, the bookmark in hand taken out (AF-3.9). The bundle's mode key, which a list may give a toggle of
    /// the row's own (bundle AX-8.4a, <see cref="BundleKeys.OwnInLists"/>; the maintainer's decision of 2026-12-19:
    /// "since space selects and ctrl+space would favorite"); in the address field, the path fields and the forms it
    /// stays the mode key.
    /// </summary>
    public const Keys Bookmark = BundleKeys.ToggleMode;

    /// <summary>
    /// The bookmarks, from anywhere in the window (AF-9.1; the maintainer's word of 2026-12-20: "yes ctrl+b is good"):
    /// a notice with a field and every bookmark by name under it. B for bookmarks (AX-8.18 rule 2).
    /// </summary>
    public const Keys Bookmarks = Keys.Control | Keys.B;

    /// <summary>In the folder list: the selection cleared while entries are selected (the filter is Ctrl+Delete, <see cref="ItemKeys.ClearFilter"/>). In the address field: the folder's own path put back and the focus in the list.</summary>
    public const Keys Clear = SelectionKeys.Clear;
    public const Keys OpenFolder = Keys.Control | Keys.O;
    /// <summary>Go to folder: F12, the function key that goes to the go-to field (AX-8.18 rule 5), the address field with its whole path selected.</summary>
    public const Keys GoToFolder = Keys.F12;

    /// <summary>
    /// Go to folder, as F12: Alt+D, the key every file manager and browser of Windows has for its address field (AF-3.3;
    /// the maintainer's decision of 2026-12-19, "the standard alt+d to jump into the address bar and speak the full
    /// path"), from anywhere in the window. No menu of the bar has D for its letter.
    /// </summary>
    public const Keys GoToFolderAlso = Keys.Alt | Keys.D;

    // Ctrl+W and Ctrl+Shift+W are free: Show current folder in and the Context menu keep the folder and the entry in
    // File Explorer without a key.

    /// <summary>The entry's size and date; in Ctrl+B's list, the bookmark's full path: F8, read with details (AX-8.18 rule 5).</summary>
    public const Keys Information = Keys.F8;
    public const Keys NewFolder = Keys.Control | Keys.Shift | Keys.N;

    /// <summary>An empty text file made and the rename box opened on it (AF-4.1): T for text (AX-8.18 rule 2).</summary>
    public const Keys NewFile = Keys.Control | Keys.T;

    /// <summary>In the list: the rename in place, a box over the entry (AF-4.2).</summary>
    public const Keys Rename = Keys.F2;

    /// <summary>In the folder list: the Delete question; in Ctrl+B's list: the bookmark in hand taken out of the bookmarks.</summary>
    public const Keys Delete = Keys.Delete;

    public const Keys CopyPath = Keys.Control | Keys.Shift | Keys.C;

    /// <summary>In the list: the entry on the clipboard as a file, to move (AF-4.8).</summary>
    public const Keys Cut = Keys.Control | Keys.X;

    /// <summary>In the list: the entry on the clipboard as a file, to copy.</summary>
    public const Keys Copy = Keys.Control | Keys.C;

    /// <summary>In the list: the clipboard's files copied or moved into the folder shown.</summary>
    public const Keys Paste = Keys.Control | Keys.V;

    // The keys that select entries (AF-3.7: Space, Shift+Space, Shift with Up, Down, Home and End, Ctrl+A,
    // Ctrl+Shift+A) are the bundle's, AxKit.Forms/SelectionKeys (AX-8.16), the same in every window with a selection;
    // the table below includes them.

    /// <summary>In the folder list: the bar's Context menu on the entry, opened as Alt and C open it (AF-4.6, AF-D13, AX-9.11). The navigator's key (<see cref="ItemKeys"/>).</summary>
    public const Keys ContextMenu = ItemKeys.ItemMenu;

    /// <summary>In the folder list: the same, from the Applications key.</summary>
    public const Keys ContextMenuAlso = ItemKeys.ItemMenuAlso;

    /// <summary>The Windows Properties sheet of the entry, File Explorer's key for it (AF-4.7).</summary>
    public const Keys Properties = Keys.Alt | Keys.Return;

    /// <summary>The newest operation of this window taken back (AF-4.14), in the folder list; in the address field, the field's own undo of the typing.</summary>
    public const Keys Undo = Keys.Control | Keys.Z;

    /// <summary>In the folder list, at the first entry: the edge earcon (AF-3.6; the bundle's `AxKitList`); the list's own key everywhere else. In the address field and a path field: the previous completion (AF-3.3).</summary>
    public const Keys FirstItem = Keys.Up;

    /// <summary>A path field's previous completion (AF-3.3): the same key as <see cref="FirstItem"/>, in the field.</summary>
    public const Keys CompletePrevious = FirstItem;

    public const Keys FirstItemAlso = Keys.Home;

    /// <summary>In the folder list, at the last entry: the edge earcon; the list's own key everywhere else. In the address field and a path field: the next completion (AF-3.3).</summary>
    public const Keys LastItem = Keys.Down;

    /// <summary>A path field's next completion (AF-3.3): the same key as <see cref="LastItem"/>, in the field.</summary>
    public const Keys CompleteNext = LastItem;

    /// <summary>In the folder list: into the folder or drive, as Enter, the edge earcon on a file (AF-3.1, AF-D12). In a path field it is the field's own and never changes the text (<see cref="PathInto"/> goes into a completed folder there).</summary>
    public const Keys IntoFolder = ItemKeys.Into;

    // The address field and Move to folder's field move by level on Alt with the four arrows (AF-3.3, the
    // maintainer's decision of 2026-12-18; AX-8.18 rule 4: Alt with an arrow acts on what you are on or its choices),
    // so that plain Left and Right only read the text letter by letter. In the address field they are the window's
    // commands while it has the focus; Move to folder's field takes them before the window's commands, which wait
    // while a notice shows. In the folder list Alt+Up and Alt+Down are the moves of every list, which say that the
    // list keeps the order it is sorted by: the bookmarks have no order of the user's to arrange any more (2026-12-20).

    /// <summary>In a path field: the next completion, as <see cref="CompleteNext"/> (AF-3.3).</summary>
    public const Keys PathNext = Keys.Alt | Keys.Down;

    /// <summary>In a path field: the previous completion, as <see cref="CompletePrevious"/> (AF-3.3).</summary>
    public const Keys PathPrevious = Keys.Alt | Keys.Up;

    /// <summary>In a path field: into the completed folder, its first entry taken; the first completion when nothing is completed yet; the edge earcon on a completed file (AF-3.3).</summary>
    public const Keys PathInto = Keys.Alt | Keys.Right;

    /// <summary>In a path field: the text one level back, cut in the text alone, said as the folder it now ends in; the edge earcon in an empty field (AF-3.3).</summary>
    public const Keys PathBack = Keys.Alt | Keys.Left;

    /// <summary>In the folder list: up one level, as Backspace, the edge earcon at This PC (AF-3.1, AF-D12). The navigator's key, as <see cref="IntoFolder"/> is.</summary>
    public const Keys OutOfFolder = ItemKeys.Up;

    public const Keys LastItemAlso = Keys.End;

    // Ctrl+Enter is the bundle's main action (BundleKeys.MainAction, AX-8.10): in the folder list, Preview, as
    // Shift+Enter (the maintainer, 2026-11-26; Play folder in axMedia has no key, AF-5).

    /// <summary>In the folder list: the entry, or the marked entries, to the end of axMedia's queue (AF-5): Q for queue (AX-8.18 rule 2).</summary>
    public const Keys AddToQueue = Keys.Control | Keys.Q;

    /// <summary>Every key of the window with its name, for the collision test and the F1 text.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All =
    [
        ("Open (in the folder list); go to the folder typed (in the address field)", Open),
        ("Preview in axPreview, or a folder in a new window (in the folder list)", Preview),
        ("Up one level (in the folder list)", Up),
        ("New window", NewWindow),
        ("Refresh", Refresh),
        ("Add to or remove from Bookmarks (in the folder list); remove the bookmark (in the bookmarks)", Bookmark),
        ("Bookmarks", Bookmarks),
        ("Clear the selection (in the folder list); back to the list, the path put back (in the address field)", Clear),
        ("Clear the filter (in the folder list)", ItemKeys.ClearFilter),
        ("Open folder", OpenFolder),
        ("Go to folder: the address field", GoToFolder),
        ("Go to folder, as F12", GoToFolderAlso),
        ("Information about the entry, or the bookmark's full path (in the bookmarks)", Information),
        ("New folder", NewFolder),
        ("New text file", NewFile),
        ("Rename (in the folder list)", Rename),
        ("Delete (in the folder list); remove the bookmark (in the bookmarks)", Delete),
        ("Copy path", CopyPath),
        ("Cut (in the folder list)", Cut),
        ("Copy (in the folder list)", Copy),
        ("Paste (in the folder list)", Paste),
        // The bundle's selection keys (AX-8.16), in the folder list; Escape is the entry above, with its second meaning here.
        .. SelectionKeys.All.Where(key => key.Key != SelectionKeys.Clear),
        ("Context menu: the entry's", ContextMenu),
        ("Context menu, from the Applications key", ContextMenuAlso),
        ("Properties", Properties),
        ("Undo the newest operation", Undo),
        ("The edge earcon at the first entry (in the list); the previous completion (in the address field)", FirstItem),
        ("The edge earcon at the first entry (in the list)", FirstItemAlso),
        ("The edge earcon at the last entry (in the list); the next completion (in the address field)", LastItem),
        ("Into the folder (in the folder list)", IntoFolder),
        ("Up one level (in the folder list)", OutOfFolder),
        ("The edge earcon at the last entry (in the list)", LastItemAlso),
        ("Add to axMedia's queue (in the folder list)", AddToQueue),
        // The moves of every list (bundle AX-8.18): the folder list keeps the order it is sorted by, and says so.
        // Alt+Up and Alt+Down are the address field's completions, one row each with both meanings.
        .. ItemKeys.Moves.Where(move => move.Key is not (PathNext or PathPrevious)),
        ("Move the item up (in the list, which says it keeps its order); the previous completion (in the address field)", PathPrevious),
        ("Move the item down (in the list, which says it keeps its order); the next completion (in the address field)", PathNext),
        ("Into the completed folder (in the address field)", PathInto),
        ("Back a level (in the address field)", PathBack),
    ];
}

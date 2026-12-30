using System.Reflection;
using AxKit.Core;
using AxKit.Forms;

namespace AxFile;

/// <summary>The texts axFile shows as notices: the keyboard shortcuts (F1) and the user guide; About is the bundle's (<c>AxKit.Core.BundleAbout</c>).</summary>
public static class HelpText
{
    /// <summary>A key of the tables as the text names it (no key typed by hand here).</summary>
    private static string K(Keys key) => BundleKeys.Text(key).TrimEnd('.');

    /// <summary>The F1 text (SPEC.md AF-6.3): a first line naming the text's own keys, then one Markdown heading per group (bundle AX-7.2): the bundle-wide keys, then axFile's own by what they do. The first line and the bundle's section come from <c>BundleHelp</c>; every key with its command follows from the window's own list (AX-7.2a), so this part says only what a key does in context, each key it names from <see cref="AxFileKeys"/>, <see cref="BundleKeys"/> and <see cref="SelectionKeys"/>.</summary>
    public static readonly string Shortcuts = BundleHelp.Section(AxFileApp.Name, []) + $"""
        ## Moving around
          Arrow keys, Home, End, Page Up and Page Down move through the entries. At the first or the last entry, a key that cannot move plays one short low note.
          Type the start of a name, the letters within a second of each other, to go to the first name starting with it, as in File Explorer; the same letter again goes to the next such name, and Shift with a letter backwards. The low note plays when no name starts with it.
          {K(AxFileKeys.Open)} or Right Arrow on a folder goes into it; Right on a file plays the low note and never opens it. {K(AxFileKeys.Up)} or Left Arrow goes to the folder above, with the one you left selected; from a drive's top, to This PC with the drives. Each says the folder, its count and the entry you land on: "docs, 5 items, plan.md".
          Navigation, Drives has the drives by number, This PC, Eject this drive and Drive properties. Session, Open recent folder lists the folders by number.

        ## The address field
          The window has two stops for Tab: the address field above the list, and the list. {K(ItemKeys.OtherPane)}, {K(ItemKeys.OtherPaneBack)}, {K(BundleKeys.NextControl)} and {K(BundleKeys.NextControlAlso)} go between them; the window opens in the list, or in the address field when Options, Start in says so.
          The address field holds the full path of the folder you are in, and follows every move. {K(AxFileKeys.GoToFolderAlso)} or {K(AxFileKeys.GoToFolder)}, Go to folder, goes to it from anywhere, the whole path selected.
          Type a path, %USERPROFILE%\Downloads for instance, or a name or ..\Music in the folder shown, and press {K(AxFileKeys.Open)}: the folder shows in the list, with the focus there; a file's path selects the file in its folder. {K(AxFileKeys.Clear)} puts the folder's own path back, selects it and says it, and the focus stays in the field; Tab goes to the list and puts the path back too.
          In it, {K(AxFileKeys.PathNext)} and {K(AxFileKeys.PathPrevious)} complete the folder from what you typed, "Documents, folder, 2 of 5"; Down and Up alone are the field's own and complete nothing; {K(AxFileKeys.PathInto)} goes into a completed folder, saying it by its name, and {K(AxFileKeys.PathBack)} goes back a level, saying the folder the path now ends in. Left and Right only read the path; they never change it. Move to folder's field has the same keys, for folders alone.

        ## Opening
          {K(AxFileKeys.Open)} on a file opens it in the program Windows has for it, the one you made its default (axDown, axMedia, axPreview or any other), or in the Windows dialog that picks one when there is none.
          Preview reads a file in axPreview; on a folder, it opens a new axFile window. {K(BundleKeys.MainAction)} previews too.
          Play folder in axMedia, in the Context menu, plays the folder's sound and video files from the first.
          Add to axMedia's queue adds the entry, or the selected entries, and the focus stays here.
          The Context menu of an entry is one list in File Explorer's order, with Open with (Windows default, Choose a program, your own programs), Open with axKit apps (A), Open with axKit access layers (S) and Windows menu, the full Windows menu for the entry.

        ## Selecting
          {K(SelectionKeys.Select)} selects the entry, or deselects it; it reads "selected" after its name while it is.
          Selecting plays two small clicks going up, deselecting the same going down, once for each key however many entries it selects. Landing on a selected entry plays one small click before its name.
          {K(SelectionKeys.SelectDown)}, {K(SelectionKeys.SelectUp)}, {K(SelectionKeys.SelectToStart)} and {K(SelectionKeys.SelectToEnd)} select from where you started to there, as in File Explorer, keeping what was selected before.
          {K(SelectionKeys.SelectTo)} selects from the nearest selected entry to the one you are on, above or below; with no other selected, it does as {K(SelectionKeys.Select)}.
          {K(AxFileKeys.Clear)} deselects all too, and {K(AxFileKeys.Information)} says how many are selected. The status bar says it as well.
          Cut, Copy, Delete, Copy path, Move to folder, Compress to zip, Add to axMedia's queue and Add to or remove from Bookmarks act on the selected entries, or on the entry you are on when none is selected.
          Context acts on what these keys act on. With entries selected its first line says how many, "3 selected entries", and the commands for one entry alone, such as Open, Rename and Properties, are unavailable. Its last two items select this entry and select to here; Select all and Deselect all are in Actions.
          {K(SelectionKeys.Select)} on a selected entry, or {K(AxFileKeys.Clear)} for all, takes a selection back; Undo never does.

        ## File operations
          New folder asks for its name. New text file makes an empty file and opens the rename box on its whole name: type the name with its extension, then Enter.
          Rename works in place, in a box over the entry with the name before the extension selected; Enter renames, Escape keeps the name. Delete sends to the Recycle Bin, or deletes for good where the Recycle Bin cannot take it; the question says which, and the line after the delete says what happened.
          Cut, Copy and Paste work as files, to and from File Explorer too; a pasted name already in the folder gets a number. Copy path copies the entry's full path, or every selected entry's, one per line.
          The entry's menu has Move to folder, Compress to zip and Extract here.
          Undo takes back the newest operation that can be undone, one per press, the last twenty: a rename renamed back, a new folder or file removed while still empty, a move moved back, a paste's copies or a zip deleted as Delete does, to the Recycle Bin where it takes them, a delete restored from it. Actions, Undo names what it would undo.
          Every operation runs on its own: a second paste, delete or zip can start while the first runs. The status bar shows the newest operation's line, "Compressing, 40 of 120 files", while it runs.
          Actions, Recent operations lists the operations of this window, newest first, "Copied 3 items, 21:04", or "…, undone" once taken back. Enter on one goes to where it left things, and Escape closes the list. Selecting writes none.

        ## Information
          Information says the entry's size and date, and for a drive the free space.
          Session, Show current folder in has axChatCloud and axTerminal too.
          NVDA+End (NVDA+Shift+End in NVDA's laptop layout) reads the status bar: the newest operation and how many entries are selected on the left, the folder's full path on the right.
          {K(BundleKeys.Save)} has nothing to save here, and axFile says so.

        ## Bookmarks
          {K(AxFileKeys.Bookmark)} in the folder list, beside {K(SelectionKeys.Select)} that selects, makes the entry you are on, a folder, a file or a drive, a bookmark, or takes it out again; not the folder you are in. In the address field it does so to the place the field names, the folder you are in while nothing is typed there, and the focus and the text stay. With entries selected it adds those that are not bookmarks yet, "Added 3 to Bookmarks", or, when all are, takes them out, "Removed 3 from Bookmarks". A bookmark reads "bookmark" after its type: "Music, folder, bookmark", and a small bright bell plays as you land on it, in a folder you go into and in the address field's matches. Adding plays two bells going up, taking out two going down.
          {K(AxFileKeys.Bookmarks)} opens the bookmarks from anywhere: a field, and under it every bookmark by its name alone, "Music", in order by name. Type to keep the bookmarks whose names hold every word typed; Down and Up move among them, saying each name. {K(AxFileKeys.Open)} shows a folder in the folder list, or a file in its folder, selected, with the focus there; nothing is opened. {K(AxFileKeys.Delete)} or {K(AxFileKeys.Bookmark)} takes the bookmark out, and the folder or file itself stays; {K(AxFileKeys.Information)} says its full path. Escape closes it, and from the address field gives the focus back to it with what you typed. With no bookmark yet it says so, and nothing opens.
          Navigation, Bookmarks has the same places by number, in order by name, after Bookmarks... first.
        """ + BundleHelp.FilterAndSortSection("Name, Date or Size, folders first") + BundleHelp.NoticesSection(AxFileApp.Name, "the list");

    /// <summary>docs/axFile/user-guide.md, embedded by AxFile.csproj.</summary>
    public static string UserGuide() => EmbeddedText.Read(Assembly.GetExecutingAssembly(), "UserGuide.md", "docs/axFile/user-guide.md");
}

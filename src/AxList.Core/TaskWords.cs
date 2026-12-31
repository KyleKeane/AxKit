using AxKit.Core;

namespace AxList.Core;

/// <summary>
/// The sentences axList says or shows in more than one place, each once, as <c>CalcWords</c> is for axCalc: a refusal
/// two commands share, a field's name that is also what its empty field is refused with, the headings of the two
/// questions before an action runs. The window and the pure code call these and never type the words again. A
/// sentence written in one place stays where it is said; a menu's label and a key's name are in the menus and in
/// <c>AxListKeys</c>.
/// </summary>
public static class TaskWords
{
    // ---- the detail pane and the level's name ----

    /// <summary>The detail pane's name for a row that is no item: "Details of Home".</summary>
    public static string DetailsOf(string name) => "Details of " + name;

    /// <summary>The end of a level's name while files in it are not shown: ", 1 file not shown" (TK-D4).</summary>
    public static string FilesNotShown(int files) => $", {MenuText.Count(files, "file")} not shown";

    // ---- refusals two commands share ----

    /// <summary>What a move of an item is refused with outside a list of the user's in its own order (TK-4.9).</summary>
    public const string MovedInAListOfYours = "Items are moved in a list of yours: open one first";

    /// <summary>What a command on items is refused with while there is none to act on.</summary>
    public const string MoveToAnItemFirst = "Move to an item first";

    /// <summary>What F2 and Delete are refused with on an item the search found (TK-7b.4).</summary>
    public const string OpenWhereItLivesFirst = "Open it where it lives first: Enter";

    /// <summary>What a change is refused with, and what is said back from axJSON, while a list's configuration does not read and its reader gave no reason (AF-11.7).</summary>
    public const string ConfigurationDoesNotRead = "The list's configuration does not read";

    /// <summary>What Set fields and Clear fields are refused with in a list whose items have a title alone (TK-4.7a).</summary>
    public const string NoFieldsButTheTitle = "This list has no fields but the title";

    /// <summary>What an approval and a change of the passphrase say when the key's file cannot be read: the words, then the reason.</summary>
    public static string ApprovalKeyNotRead(string why) => "The approval key could not be read: " + why;

    // ---- a field's name, which is also what its empty field is refused with ----

    /// <summary>A new item's title and a renamed one's.</summary>
    public const string TypeItemTitle = "Type the item's title";

    /// <summary>A new list's name; what <see cref="ItemFolder.NoListName"/> refuses an empty one with.</summary>
    public const string TypeListName = "Type the list's name";

    /// <summary>Find in every list (TK-7b.4).</summary>
    public const string TypeWordToFind = "Type a word to find";

    /// <summary>The passphrase field of Approve this report and Decline this report: "Type your approval passphrase to approve".</summary>
    public static string TypePassphraseTo(string verb) => $"Type your approval passphrase to {verb}";

    /// <summary>The first field of a change of the approval passphrase.</summary>
    public const string TypeCurrentPassphrase = "Type your current approval passphrase";

    /// <summary>The field of a new approval passphrase.</summary>
    public const string TypeNewPassphrase = "Type a new approval passphrase";

    // ---- the actions of a list ----

    /// <summary>What an action is refused with when its values do not fill for the item and no reason was given: "Answer cannot be filled for this item".</summary>
    public static string CannotBeFilled(string action) => $"{action} cannot be filled for this item";

    /// <summary>What a second run is refused with while an action's program runs (AF-7.6).</summary>
    public static string StillRunning(string action) => $"{action} is still running: Actions, Stop the running action ends it";

    /// <summary>The first heading of the question before an action runs or goes to axTerminal, over the AI caution (bundle rule 11).</summary>
    public const string ReadThisFirst = "# Read this first";

    /// <summary>The second heading of that question, over what the action is.</summary>
    public const string TheAction = "# The action";

    /// <summary>The question's line that says where the action is written: "It is in the file C:\lists\Home\list.json."</summary>
    public static string InTheFile(string file) => $"It is in the file {file}.";

    /// <summary>The part of an action's one sentence that names its folder: "; in the folder ..\code" (AF-7.1).</summary>
    public static string InTheFolder(string folder) => $"; in the folder {folder}";

    /// <summary>Why an action is not understood when a member that takes texts holds something else: "its arguments are not a list of texts".</summary>
    public static string NotAListOfTexts(string member) => $"its {member} are not a list of texts";
}

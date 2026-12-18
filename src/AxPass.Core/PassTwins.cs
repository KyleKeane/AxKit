namespace AxPass.Core;

/// <summary>
/// The words of a row that stands for two or more entries of one name in one group (docs/axPass/SPEC.md PW-6.8):
/// <c>ls</c> lists them as as many lines of one path (<see cref="PassTree.Count"/>), and KeePassXC's tool reaches an
/// entry by its path alone, so of them it reaches only the first (kdbx-notes 8). axPass shows and changes neither:
/// the row says how many share the name, the detail pane says why nothing of them is shown, and every command that
/// would read or change the entry is refused with <see cref="Refused"/>. Pure, tested; no field's value is in any of
/// the words, only the name the listing printed and the count.
/// </summary>
public static class PassTwins
{
    /// <summary>Whether a count of the listing's lines for one entry's path is a row of two or more entries.</summary>
    public static bool Are(int count) => count > 1;

    /// <summary>The row's words: "Bank one, 2 entries of this name".</summary>
    public static string RowText(string name, int count) => $"{name}, {count} entries of this name";

    /// <summary>
    /// The one line of the detail pane: "Two entries are named Bank one in this group. KeePassXC's tool reaches only
    /// the first, so axPass shows and changes neither. Rename one of them in KeePassXC, then press F5."
    /// <paramref name="refresh"/> is the refresh key's name.
    /// </summary>
    public static string Detail(string name, int count, string refresh) =>
        $"{Capital(Number(count))} entries are named {name} in this group. KeePassXC's tool reaches only the first, so axPass shows and changes {(count == 2 ? "neither" : "none of them")}. Rename one of them in KeePassXC, then press {refresh}.";

    /// <summary>What a command refused on such a row says, after the refused sound: "Not done: two entries are named Bank one here. Rename one in KeePassXC, then press F5."</summary>
    public static string Refused(string name, int count, string refresh) =>
        $"Not done: {Number(count)} entries are named {name} here. Rename one in KeePassXC, then press {refresh}.";

    /// <summary>
    /// What Ctrl+Z says of a change it passes over because the entry it would reach has come to share its name
    /// with another in its group since: the tool would take the first of them, which need not be the one changed.
    /// </summary>
    public static string NotUndone(string said, string name, int count) =>
        $"Not undone: {said}. {Capital(Number(count))} entries are named {name} there now, and KeePassXC's tool reaches only the first of them";

    /// <summary>
    /// What Ctrl+Z says of a move it passes over because the group the entry would go back to holds an entry of its
    /// name now: the move back would make two of one name there, of which the tool reaches only the first. The words
    /// after the step's are Move to a group's own ("There is an entry called Bank one there already"), with the
    /// group named in place of "there": "Not undone: Moved Bank one to Other. There is an entry called Bank one in
    /// Email already". <paramref name="group"/> is the listing's path, empty for the top.
    /// </summary>
    public static string NotMovedBack(string said, string name, string group) =>
        $"Not undone: {said}. There is an entry called {name} {(group.Length == 0 ? "at the top of the database" : "in " + group.Replace("/", ", ", StringComparison.Ordinal))} already";

    /// <summary>A count in words up to nine ("two", "three"), then in figures.</summary>
    public static string Number(int count) => count switch
    {
        2 => "two",
        3 => "three",
        4 => "four",
        5 => "five",
        6 => "six",
        7 => "seven",
        8 => "eight",
        9 => "nine",
        _ => count.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    private static string Capital(string word) => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..];
}

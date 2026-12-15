using System.Text.RegularExpressions;
using AxKit.Core.Mcp;
using AxKit.Core.Vt;

namespace AxTerminal.Core;

/// <summary>One row of the screen's text replaced: where it starts in the text, how long it was, and its new text.</summary>
public sealed record RowEdit(int Start, int OldLength, string Text);

/// <summary>
/// The screen view's text and words (SPEC.md AT-9.2, AT-9.3, AT-9.5): the page's rows as one text, one line per row
/// with Windows' line breaks; where a row and column of the page stand in it; the rows that changed as edits, so that
/// a frame replaces only those; the name of the program that holds the screen; and the words of the two ways to be in
/// the view. Pure: the window puts the text into its control and says the words.
/// </summary>
public static class ScreenView
{
    /// <summary>Said, and in the status bar, while the keys stay in the text and the arrows read the page.</summary>
    public const string ReadingWords = "Reading the screen";

    /// <summary>Said, and in the status bar, while every key goes to the program: "Keys to edit".</summary>
    public static string KeysWords(string program) => "Keys to " + program;

    /// <summary>What NVDA calls the view: "Screen of edit".</summary>
    public static string Name(string program) => "Screen of " + program;

    /// <summary>
    /// Said on Alt+1, Alt+2 and Alt+3 (and their menu items) while the view shows (AT-9.10): the command field, the
    /// terminal and the latest output are hidden behind the screen, so the focus stays on it and the words say where
    /// it is and when the places come back. "Screen of edit. The terminal and the command field come back when edit
    /// leaves the whole screen".
    /// </summary>
    public static string PlacesWords(string program) =>
        $"{Name(program)}. The terminal and the command field come back when {program} leaves the whole screen";

    /// <summary>Said when Find is chosen from the menu while the keys go to the program (AT-9.10): Find searches the page in reading the screen, which the mode key turns to.</summary>
    public static string FindWaitsWords(string modeKey) => $"Find works in reading the screen: {modeKey} turns to it";

    /// <summary>
    /// Said once when an AI assistant asks to run a command of the window while the view shows (AT-9.11): the
    /// question's name as axKit Tools may read it (<paramref name="question"/>, without what the command would send),
    /// which names who asks and that it is an AI in the caution's words (AxKit.Core's AiCaution.Asked), then when it is
    /// asked: "... read the explanation before you allow it. The question shows when edit leaves the whole screen".
    /// </summary>
    public static string RequestWaitsWords(string question, string program) =>
        $"{question}. The question shows when {Shown(program)} leaves the whole screen";

    /// <summary>
    /// When a held request was asked (AT-9.11), put after the question's name and its caution, and at the end of its
    /// text and its explanation, once the question shows after the program has left the screen: "Asked while edit held
    /// the screen". What ran then may not be what runs now (an Interrupt, a restart of the shell).
    /// </summary>
    public static string AskedWhileWords(string program) => $"Asked while {Shown(program)} held the screen";

    /// <summary>The held question's name with <see cref="AskedWhileWords"/> after it, so after its caution: "... read the explanation before you allow it. Asked while edit held the screen".</summary>
    public static string AskedWhileName(string name, string program) => $"{name}. {AskedWhileWords(program)}";

    /// <summary>The held question's text, read in full or as a notice, with <see cref="AskedWhileWords"/> as its last paragraph.</summary>
    public static string AskedWhileText(string text, string program) => $"{text}\n\n{AskedWhileWords(program)}.";

    /// <summary>The held question's explanation with a last section, "When it was asked", after everything it says, the caution first among them.</summary>
    public static string AskedWhileExplanation(string explanation, string program) =>
        $"{explanation}\n\n# When it was asked\n\n{AskedWhileWords(program)}.";

    /// <summary>
    /// The program's name in an AI's question and in what is said of it: on one line, its hidden characters made
    /// visible and at most 200 characters, then ", and more" (<see cref="McpRun.ShownText"/>, the cut of every text from
    /// outside that the question names), since it is the first word of a command line and can be as long as the line.
    /// </summary>
    private static string Shown(string program) => McpRun.ShownText(program);

    /// <summary>The page as the text of the view: its rows, one line each.</summary>
    public static string Whole(IReadOnlyList<string> rows) => string.Join("\r\n", rows);

    /// <summary>Where the page's row and column stand in the text; a column past the row's end stands at its end, since the row's trailing spaces are not in the text.</summary>
    public static int Index(IReadOnlyList<string> rows, int row, int column)
    {
        row = Math.Clamp(row, 0, Math.Max(0, rows.Count - 1));
        var index = 0;
        for (var r = 0; r < row && r < rows.Count; r++)
        {
            index += rows[r].Length + 2;
        }

        return index + (rows.Count == 0 ? 0 : Math.Clamp(column, 0, rows[row].Length));
    }

    /// <summary>The row and column of a place in the text (<see cref="Index"/> backwards); a place on a line break is the end of its row.</summary>
    public static (int Row, int Column) Position(IReadOnlyList<string> rows, int index)
    {
        var start = 0;
        for (var r = 0; r < rows.Count; r++)
        {
            if (index <= start + rows[r].Length || r == rows.Count - 1)
            {
                return (r, Math.Clamp(index - start, 0, rows[r].Length));
            }

            start += rows[r].Length + 2;
        }

        return (0, 0);
    }

    /// <summary>
    /// The selection of reading the screen carried over a change of the rows (AT-9.5): each of its two ends, where
    /// it began and where the caret is, stays on its row and column of the page, a column past its row's new end
    /// at that end. Both the same place is the caret alone, nothing selected.
    /// </summary>
    public static (int Anchor, int Caret) Kept(IReadOnlyList<string> shown, IReadOnlyList<string> next, int anchor, int caret)
    {
        var from = Position(shown, anchor);
        var to = Position(shown, caret);
        return (Index(next, from.Row, from.Column), Index(next, to.Row, to.Column));
    }

    /// <summary>
    /// The rows of <paramref name="next"/> that differ from those <paramref name="shown"/>, as edits of the text shown,
    /// the last row first, so that each edit's start is still right when the ones before it are made. A page of
    /// another height is one edit of the whole text.
    /// </summary>
    public static IReadOnlyList<RowEdit> Edits(IReadOnlyList<string> shown, IReadOnlyList<string> next)
    {
        if (shown.Count != next.Count)
        {
            return [new RowEdit(0, Whole(shown).Length, Whole(next))];
        }

        var edits = new List<RowEdit>();
        var start = 0;
        for (var r = 0; r < shown.Count; r++)
        {
            if (shown[r] != next[r])
            {
                edits.Add(new RowEdit(start, shown[r].Length, next[r]));
            }

            start += shown[r].Length + 2;
        }

        edits.Reverse();
        return edits;
    }

    /// <summary>
    /// The program the command started, for the view's name and words: the command's first word without its folder
    /// and its extension, "edit" of "edit notes.txt" and of "C:\Windows\System32\edit.exe"; "the program" when there
    /// is no command (one sent without recording, or a program the shell started by itself).
    /// </summary>
    public static string ProgramName(string? command)
    {
        var text = command?.Trim() ?? string.Empty;
        if (text.Length == 0 || text == TerminalModel.UnrecordedCommand)
        {
            return "the program";
        }

        var first = text[0] is '"' or '\'' && text.IndexOf(text[0], 1) is > 0 and var close ? text[1..close] : text.Split(' ', 2)[0];
        var name = first.Replace('/', '\\').Split('\\')[^1];
        var dot = name.LastIndexOf('.');
        if (dot > 0)
        {
            name = name[..dot];
        }

        return name.Length == 0 ? "the program" : name;
    }

    /// <summary>A marked run as it is said: the gaps of two spaces or more between its parts as a pause, "New File, Ctrl+N" of "New File    Ctrl+N".</summary>
    public static string Spoken(string run) => Regex.Replace(run.Trim(), " {2,}", ", ");
}

/// <summary>
/// What the screen view says by itself (SPEC.md AT-9.4): a marked run (an open menu's selected entry, a dialog's
/// button in focus) once, when it is at a row and a first cell where no run was marked on the page before; never
/// again while it stays, whatever the program redraws. A page with no run forgets the places, so that a menu closed
/// and opened again says its entry again. Pure: given each page at a frame's end, it gives the words or null.
/// </summary>
public sealed class ScreenMarks
{
    private HashSet<(int Row, int Start)> _places = [];

    /// <summary>The words for the runs of this page that moved, joined by a full stop; null when none moved.</summary>
    public string? Said(ScreenPage page)
    {
        var places = new HashSet<(int Row, int Start)>();
        var said = new List<string>();
        foreach (var run in page.Marked)
        {
            places.Add((run.Row, run.Start));
            if (!_places.Contains((run.Row, run.Start)) && ScreenView.Spoken(run.Text) is { Length: > 0 } words)
            {
                said.Add(words);
            }
        }

        _places = places;
        return said.Count == 0 ? null : string.Join(". ", said);
    }

    /// <summary>A new screen view: nothing marked before it.</summary>
    public void Reset() => _places = [];
}

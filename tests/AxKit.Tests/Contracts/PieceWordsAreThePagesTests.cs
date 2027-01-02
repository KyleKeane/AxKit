using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The fixed words of the pieces are those docs/axKit/pieces.md quotes, letter for letter and both ways, each once, with
/// every hole named; the ones the page does not quote say so in their row. Each reading is tried on planted rows.
/// </summary>
[Trait("Holds", "contracts")]
public sealed partial class PieceWordsAreThePagesTests
{
    /// <summary>What the page fills the holes with in its own examples.</summary>
    private static (string Hole, string Value)[] PageExamples(PieceWordId id) =>
    [
        ("program", "edit"), ("word", SettingTable.Of(SettingId.QuestionWord).First.Value!), ("kind", "Permission request"), ("who", "Claude"),
        ("key", KeyTable.Of(id == PieceWordId.QueueArrived ? KeyId.GoWaiting : KeyId.NotificationsList).Chords[0].Words),
    ];

    /// <summary>What the page quotes under the primitives and the components and axKit does not say: names never given, an app's name for a field, a heading, the maintainer's words.</summary>
    private static readonly string[] QuotedAndNotSaid =
    [
        "OK", "Yes", "not selected", "The sounds", "The two Enters", "Type the master password to unlock mine", "i stumble out of menus sometimes by accident",
    ];

    private static string Specification { get; } =
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "pieces.md")).ReplaceLineEndings("\n");

    [Fact]
    public void Every_one_has_one_row_in_the_order_of_the_list()
    {
        Assert.Equal(Enum.GetValues<PieceWordId>(), PieceWords.Rows.Select(row => row.Id));
        Assert.All(Enum.GetValues<PieceWordId>(), id => Assert.Equal(id, PieceWords.Of(id).Id));
        Assert.Empty(WithNoPiece(PieceWords.Rows));
        Assert.Equal([PieceWordId.LinesNewLine], WithNoPiece(Planted(PieceWordId.LinesNewLine, row => row with { Piece = null })));

        // The words of every window are of no piece, and the page of the pieces does not quote them.
        static List<PieceWordId> WithNoPiece(IEnumerable<PieceWordRow> rows) =>
            [.. rows.Where(row => row.Piece is null ? !row.NotOnThePage : PieceTable.Rows.All(piece => piece.Id != row.Piece)).Select(row => row.Id)];
    }

    [Fact]
    public void The_words_are_those_the_page_quotes_and_no_others()
    {
        Assert.Empty(PageProblems(PieceWords.Rows, Specification));

        Assert.Single(PageProblems(Planted(PieceWordId.LinesNewLine, row => row with { Text = null }), Specification));
        Assert.Single(PageProblems(Planted(PieceWordId.StatusNone, row => row with { NotOnThePage = false }), Specification));
        Assert.Single(PageProblems(Planted(PieceWordId.LinesNewLine, row => row with { NotOnThePage = true }), Specification));
        Assert.Single(PageProblems([.. PieceWords.Rows, new(PieceWordId.ListEmpty, PieceId.List, "Nothing here", [])], Specification));
        Assert.Single(PageProblems(PieceWords.Rows, Specification.Replace("### Menu\n", "### Menu\n\nIt says \"Menu closed\".\n", StringComparison.Ordinal)));
    }

    [Fact]
    public void Each_text_is_given_once_and_its_holes_are_named()
    {
        Assert.Empty(TextProblems(PieceWords.Rows));

        Assert.Single(TextProblems(Planted(PieceWordId.LinesNewLine, row => row with { Text = "Copied" })));
        Assert.Single(TextProblems(Planted(PieceWordId.ScreenName, row => row with { Holes = [] })));
        Assert.Single(TextProblems(Planted(PieceWordId.ScreenName, row => row with { Holes = ["program", ""] })));
        Assert.Single(TextProblems(Planted(PieceWordId.ScreenName, row => row with { Holes = ["program", "program"] })));
        Assert.Single(TextProblems(Planted(PieceWordId.LinesNewLine, row => row with { Text = "" })));
    }

    /// <summary>A key is said as it stands in the table of keys, where the user may have changed it, and never typed into a text.</summary>
    [Fact]
    public void A_key_in_the_words_is_a_hole()
    {
        Assert.Empty(KeyProblems(PieceWords.Rows));

        Assert.Single(KeyProblems(Planted(PieceWordId.QueueNothingWaits, row => row with { Text = "Nothing waits. Shift+F12 opens the past notifications" })));
        Assert.Single(KeyProblems(Planted(PieceWordId.QueueArrived, row => row with { Holes = ["what"] })));
        Assert.Single(KeyProblems(Planted(PieceWordId.LinesNewLine, row => row with { Text = "new line, F9" })));
    }

    /// <summary>What the page has axKit say and gives no words for, each by name.</summary>
    [Fact]
    public void What_is_not_decided_is_this_and_no_more()
    {
        Assert.Equal(
            [
                PieceWordId.ButtonWhyNot, PieceWordId.ListEmpty, PieceWordId.TextNoOther, PieceWordId.TextEmpty, PieceWordId.FieldWrong, PieceWordId.MenuWhyNot,
                PieceWordId.MenuEmptySubmenu, PieceWordId.ScreenOtherPlaces, PieceWordId.DialogMissing, PieceWordId.DialogBoxNotChecked, PieceWordId.DialogCancelled, PieceWordId.DialogKeysHint,
                PieceWordId.QueueArrivedHidden, PieceWordId.QueueHeldUp, PieceWordId.QueueLeft, PieceWordId.QueueTakenBack, PieceWordId.QueueHoldsWindow,
                PieceWordId.FinderFound, PieceWordId.SettingInherited,
            ],
            PieceWords.Rows.Where(row => row.Text is null).Select(row => row.Id));
    }

    /// <summary>
    /// The maintainer, 2027-01-01: what arrives is told by the user's word, the kind, who asks and the key, in this order;
    /// axInbox tells of a hidden window the app and the kind, and nothing of what the window holds.
    /// </summary>
    [Fact]
    public void What_arrives_is_told_in_one_order_and_a_hidden_window_by_its_app_and_the_kind_alone()
    {
        Assert.Equal(["word", "kind", "who", "key"], Hole().Matches(PieceWords.Of(PieceWordId.QueueArrived).Text!).Select(hole => hole.Groups["name"].Value));
        Assert.Equal(["app", "kind"], PieceWords.Of(PieceWordId.QueueArrivedHidden).Holes);
        Assert.Equal(["word", "what", "key"], Hole().Matches(PieceWords.Of(PieceWordId.QueueArrivedUnasked).Text!).Select(hole => hole.Groups["name"].Value));
    }

    /// <summary>
    /// In a protected app Copied is said alone. Three other words name what is the user's, and no more: the name of what was
    /// pasted, the path that was not opened at a start, and the database that was unlocked, of which the program that reads
    /// what a window said gets nothing.
    /// </summary>
    [Fact]
    public void Copied_says_the_word_alone_in_a_protected_app()
    {
        PieceWordId[] named = [PieceWordId.FieldPastedAsOne, PieceWordId.WindowNotOpenedFromTheNetwork, PieceWordId.DatabaseUnlocked];
        Assert.Equal(named, SaysTheUsersText(PieceWords.Rows));
        Assert.Equal([PieceWordId.TextCopied, .. named], SaysTheUsersText(Planted(PieceWordId.TextCopied, row => row with { BareWhereProtected = false })));
        Assert.Equal([PieceWordId.TextCopied], PieceWords.Rows.Where(row => row.BareWhereProtected).Select(row => row.Id));
    }

    private static List<PieceWordId> SaysTheUsersText(IEnumerable<PieceWordRow> rows) =>
        [.. rows.Where(row => row.Holes.Any(hole => hole is "beginning" or "name" or "path") && !row.BareWhereProtected).Select(row => row.Id)];

    private static List<PieceWordRow> Planted(PieceWordId id, Func<PieceWordRow, PieceWordRow> change) =>
        [.. PieceWords.Rows.Select(row => row.Id == id ? change(row) : row)];

    private static List<string> PageProblems(IEnumerable<PieceWordRow> rows, string page)
    {
        var from = page.IndexOf("\n## Primitives\n", StringComparison.Ordinal);
        var to = page.IndexOf("\n## Windows\n", StringComparison.Ordinal);
        Assert.True(from >= 0 && to > from, "pieces.md has no Primitives, or no Windows after them");

        // A quotation may run over the end of a line.
        var quoted = Quotation().Matches(page[from..to]).Select(found => Spaces().Replace(found.Groups["words"].Value, " ")).Distinct().ToList();
        var said = rows.Where(row => row.Text is not null)
            .Select(row => (Text: row.NotOnThePage ? row.Text! : TextHoles.Fill(row.Text!, [.. PageExamples(row.Id).Where(example => row.Holes.Contains(example.Hole))]), row.NotOnThePage)).ToList();
        return
        [
            .. said.Where(one => !one.NotOnThePage).Select(one => one.Text).Except(quoted).Select(text => $"not on the page: {text}"),
            .. said.Where(one => one.NotOnThePage).Select(one => one.Text).Intersect(quoted).Select(text => $"marked as not on the page, and it is: {text}"),
            .. quoted.Except(said.Select(one => one.Text)).Except(QuotedAndNotSaid).Select(text => $"on the page alone: {text}"),
        ];
    }

    private static List<string> TextProblems(IReadOnlyList<PieceWordRow> rows)
    {
        var problems = rows.Where(row => row.Text is not null).GroupBy(row => row.Text).Where(group => group.Count() > 1).Select(group => $"twice: {group.Key}").ToList();
        foreach (var row in rows)
        {
            var inText = Hole().Matches(row.Text ?? "").Select(hole => hole.Groups["name"].Value);
            if (row.Text is "" || inText.Except(row.Holes).Any() || row.Holes.Any(string.IsNullOrWhiteSpace) || row.Holes.Distinct().Count() != row.Holes.Count)
            {
                problems.Add($"{row.Id}: no text, or a hole with no name");
            }
        }

        return problems;
    }

    /// <summary>The words that say a key, and the rows that say one without the hole for it or with the key typed.</summary>
    private static List<PieceWordId> KeyProblems(IEnumerable<PieceWordRow> rows) =>
        [.. rows.Where(row => TypedKey().IsMatch(row.Text ?? "")
            || (row.Id is PieceWordId.QueueArrived or PieceWordId.QueueArrivedUnasked or PieceWordId.LinesNavigationRefuses or PieceWordId.KeyTestStarted or PieceWordId.QueueNothingWaits or PieceWordId.QueueHeldUp
                or PieceWordId.QueueHoldsWindow or PieceWordId.DialogKeysHint &&!row.Holes.Contains("key"))).Select(row => row.Id)];

    [GeneratedRegex(@"\bF\d+\b|\b(Control|Ctrl|Alt|Shift)\+")]
    private static partial Regex TypedKey();

    [GeneratedRegex("\"(?<words>[^\"]+)\"")]
    private static partial Regex Quotation();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\{(?<name>[^}]*)\}")]
    private static partial Regex Hole();
}

using System.Text.RegularExpressions;

namespace Core.Read;

/// <summary>
/// An app as its row of AppTable says: the id, the name, whether it is planned alone, what it is (a planned one's sentence),
/// whether it reaches the network, and of a planned one the tables that are not decided, with the decision that leaves them open;
/// and whether programs may reach it, where a planned one counts as protected.
/// </summary>
public sealed record App(string Id, string Name, bool IsPlanned, string Is, string Network, IReadOnlyList<string> NotDecided, string OpenBy, string Access);

/// <summary>
/// What one contract table says of one app. <paramref name="Says"/>: "rows" (<paramref name="Rows"/>), "none" and "not
/// decided" (each with its decision), "both" where two of these stand side by side, or "nothing".
/// </summary>
public sealed record Answer(App Of, string Table, string Says, IReadOnlyList<string> Rows, string Decision);

/// <summary>
/// The apps and the answer of every table that speaks of one, read from the contract tables as text. A table speaks of the
/// apps where a row of it names one or a window of one, or where AppAnswerTable or a planned app names the table; then it
/// answers for every app there is, so that a table made later is asked as well.
/// </summary>
public static partial class Apps
{
    public const string Folder = "src/AxKit.Core/Contracts";
    public const string Table = Folder + "/AppTable.cs";
    public const string AnswerTable = Folder + "/AppAnswerTable.cs";

    public static List<App> Of(Texts texts) => !texts.Has(Table) ? [] :
    [
        .. ContractRows.Rows(texts.Of(Table)).Select(row =>
        {
            var planned = row.Words.StartsWith("new(PlannedAppId.", StringComparison.Ordinal);
            var quoted = Quoted().Matches(row.Words).Select(found => found.Groups[1].Value).ToList();
            return new App(
                row.Id, quoted[0], planned, planned ? quoted[1] : "", Network().Match(row.Words).Groups[1].Value.ToLowerInvariant(),
                [.. TableId().Matches(row.Words).Select(found => found.Groups[1].Value)], planned ? quoted[^1] : "",
                planned ? "Protected" : Access().Match(row.Words).Groups[1].Value);
        }).OrderBy(app => app.Name, StringComparer.OrdinalIgnoreCase),
    ];

    public static List<Answer> Answers(Texts texts)
    {
        var apps = Of(texts);
        var tables = texts.Named([Folder + "/*Table.cs"]).Where(path => path is not (Table or AnswerTable))
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path)[..^"Table".Length], path => ContractRows.Rows(texts.Of(path)), StringComparer.Ordinal);
        var ofWindow = tables.GetValueOrDefault("Window", []).ToLookup(row => row.Id, row => AppName().Match(row.Words).Groups[1].Value);
        var said = texts.Has(AnswerTable) ? ContractRows.Rows(texts.Of(AnswerTable)) : [];

        // The apps a row names, by themselves or by a window of theirs.
        HashSet<string> Named(string words) =>
            [.. AppName().Matches(words).Select(found => found.Groups[1].Value), .. WindowName().Matches(words).SelectMany(found => ofWindow[found.Groups[1].Value])];

        var rows = tables.ToDictionary(table => table.Key, table => table.Value.Select(row => (row.Id, Apps: Named(row.Words))).ToList());
        var speaking = rows.Where(table => table.Value.Any(row => row.Apps.Count > 0)).Select(table => table.Key)
            .Concat(said.Select(row => row.Id)).Concat(apps.SelectMany(app => app.NotDecided)).Distinct().Order(StringComparer.Ordinal).ToList();
        var answers = new List<Answer>();
        foreach (var (app, table) in apps.SelectMany(app => speaking.Select(table => (app, table))))
        {
            var ofTable = said.Where(row => row.Id == table).ToList();
            var own = rows.GetValueOrDefault(table, []).Where(row => row.Apps.Contains(app.Id)).Select(row => row.Id).Distinct().ToList();
            var none = ofTable.Where(row => Named(row.Words).Contains(app.Id)).Select(row => DecisionId().Match(row.Words).Value).ToList();
            answers.Add((own.Count > 0, none.Count > 0, app.NotDecided.Contains(table)) switch
            {
                (true, false, false) => new Answer(app, table, "rows", own, ""),
                (false, true, false) => new Answer(app, table, "none", [], none[0]),
                (false, false, true) => new Answer(app, table, "not decided", [], app.OpenBy),
                (false, false, false) => new Answer(app, table, "nothing", [], ""),
                _ => new Answer(app, table, "both", [], ""),
            });
        }

        return answers;
    }

    /// <summary>
    /// The apps as nodes, each with the places the map must have for it. Of a planned app the facts say the place of its one
    /// page, which may be there, and every other file in its folders, which may not.
    /// </summary>
    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        var listed = texts.Of(Tree.List).Split('\n');
        return Of(texts).Select(app =>
        {
            var places = Suite.PlacesOf(app);
            var page = Suite.PageOf(app);
            var others = app.IsPlanned ? listed.Where(file => file != page.Proof && places.Any(place => file.StartsWith(place.Path + "/", StringComparison.Ordinal))) : [];
            return new Node(
                kind.Kind, app.Name, Table, !kind.WhenNamed, [], new Dictionary<string, string>(),
                new Dictionary<string, string>
                {
                    ["state"] = app.IsPlanned ? "planned" : "there",
                    ["access"] = app.Access,
                    ["page"] = page.Path,
                    ["others"] = string.Join('\n', others),
                },
                [.. Graph.SaidBy(kind, "row", [$"AppTable:{app.Id}"]), .. Graph.SaidBy(kind, "place", places.Select(place => place.Path))]);
        });
    }

    /// <summary>The answers as nodes. One that says nothing, or two things at once, leads to no row and no decision.</summary>
    public static IEnumerable<Node> ReadAnswers(Texts texts, KindRow kind) => Answers(texts).Select(answer => new Node(
        kind.Kind, $"{answer.Of.Name} in {answer.Table}Table", $"{Folder}/{answer.Table}Table.cs", !kind.WhenNamed, [], new Dictionary<string, string>(),
        new Dictionary<string, string> { ["says"] = answer.Says },
        [
            .. Graph.SaidBy(kind, "app", [answer.Of.Name]),
            .. Graph.SaidBy(kind, "in", [$"{answer.Table}Table"]),
            .. Graph.SaidBy(kind, "row", answer.Rows.Select(row => $"{answer.Table}Table:{row}")),
            .. Graph.SaidBy(kind, "decision", answer.Decision.Length > 0 ? [answer.Decision] : []),
        ]));

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"\bAppNetwork\.(\w+)")]
    private static partial Regex Network();

    [GeneratedRegex(@"\bAppAccess\.(\w+)")]
    private static partial Regex Access();

    [GeneratedRegex(@"\bTableOfApps\.(\w+)")]
    private static partial Regex TableId();

    [GeneratedRegex(@"\b(?:Planned)?AppId\.(\w+)")]
    private static partial Regex AppName();

    [GeneratedRegex(@"\bWindowId\.(\w+)")]
    private static partial Regex WindowName();

    [GeneratedRegex(@"\bD-\d+\b")]
    private static partial Regex DecisionId();
}

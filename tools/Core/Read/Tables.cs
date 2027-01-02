using System.Text.Json.Nodes;

namespace Core.Read;

/// <summary>
/// One link a kind has: the member that says it, the kinds it may lead to, where the text is cut when the whole of it
/// names nothing, the forms a row of several members is read in, which of those kinds must name it back, and the rows it
/// is not read from ("kind=care").
/// </summary>
public sealed record LinkRow(string Member, IReadOnlyList<string> To, string Cut, IReadOnlyList<string> As, IReadOnlyList<string> Back, string Unless);

/// <summary>A row of kinds.json. Without a number the fewest is one, and none for a kind that counts only where it is named.</summary>
public sealed record KindRow(
    string Kind, string Says, IReadOnlyList<string> From, string Except, string Reader, string At, string Each, string Id, IReadOnlyList<string> Called,
    bool WhenNamed, string Always, int Fewest, IReadOnlyList<string> Parts, IReadOnlyDictionary<string, string> Moves, IReadOnlyList<string> Facts, IReadOnlyList<LinkRow> Links)
{
    /// <summary>Whether it is read from outside this repository, where this round of the tool never reads.</summary>
    public bool IsOutside => From.All(from => from.StartsWith("{management}", StringComparison.Ordinal));
}

/// <summary>
/// A row of laws.json: the method, the kinds it looks at and which of their nodes, the links it walks ("&lt;" before a link
/// walks it backward) and the kinds it must come to; what the method alone asks (<paramref name="Form"/>), whether what
/// does not hold may wait by name, the decision it stands on and the break-ins that prove it.
/// </summary>
public sealed record LawRow(
    string Id, string Says, string Method, IReadOnlyList<string> Of, IReadOnlyDictionary<string, IReadOnlyList<string>> Where, IReadOnlyList<string> Via,
    IReadOnlyList<string> To, IReadOnlyDictionary<string, IReadOnlyList<string>> ToWhere, string Form, bool MayWait, string Decision, IReadOnlyList<string> BreakIns);

/// <summary>One change of a break-in, in the form of docs/axKit/planted-faults.json; LineHas names the line a find is looked for in; Written is the map as the rows of the apps give it.</summary>
public sealed record Damage(string File, string? Find, string? Put, string? Append, string? Write, bool Remove, IReadOnlyList<string> LineHas, bool Written);

/// <summary>A row of break-ins.json.</summary>
public sealed record BreakIn(string Id, string Says, string Law, string By, IReadOnlyList<Damage> Damages);

/// <summary>One step of a walk: what is done, in a sentence, and the changes it makes.</summary>
public sealed record Step(string Id, string Says, IReadOnlyList<Damage> Changes);

/// <summary>A change that is made in steps, all of which hold together; a row of break-ins.json leaves each one out in turn.</summary>
public sealed record Walk(string Id, string Says, IReadOnlyList<Step> Steps);

/// <summary>The four tables of this folder, read from the texts like every other table.</summary>
public sealed record Tables(
    IReadOnlyList<KindRow> Kinds, IReadOnlyList<LawRow> Laws, IReadOnlyList<BreakIn> BreakIns, IReadOnlyDictionary<(string Law, string Id), string> Waiting,
    IReadOnlyList<Walk> Walks, IReadOnlySet<(string Walk, string Step)> LeftOut)
{
    public const string Folder = "tools/Core";

    /// <summary>The map of the repository, written {map} in the tables.</summary>
    public const string Map = "map.json";

    public static Tables Of(Texts texts) => new(ReadKinds(texts), ReadLaws(texts), ReadBreakIns(texts), ReadWaiting(texts), ReadWalks(texts),
        Rows(texts, "break-ins").Select(row => (Word(row, "walk"), Word(row, "without"))).ToHashSet());

    public static List<KindRow> ReadKinds(Texts texts) => [.. Rows(texts, "kinds").Select(row => new KindRow(
        Word(row, "kind"), Word(row, "says"), [.. Words(row, "from").Select(Placed)], Word(row, "except"), Word(row, "reader"), Word(row, "at"), Word(row, "each"), Word(row, "id"), Words(row, "called"),
        Yes(row, "whenNamed"), Word(row, "always"), row["fewest"]?.GetValue<int>() ?? (Yes(row, "whenNamed") ? 0 : 1), Words(row, "text"),
        (row["moves"] as JsonObject ?? []).ToDictionary(pair => pair.Key, pair => pair.Value!.ToString()), Words(row, "facts"),
        [.. List(row, "links").Select(link => new LinkRow(
            Word(link, "member"), Words(link, "to"), Word(link, "cut"), Words(link, "as"), Words(link, "back"), Word(link, "unless")))]))];

    private static List<LawRow> ReadLaws(Texts texts) => [.. Rows(texts, "laws").Select(row => new LawRow(
        Word(row, "id"), Word(row, "says"), Word(row, "method"), Words(row, "of"), Filter(row, "where"), Words(row, "via"), Words(row, "to"),
        Filter(row, "toWhere"), Word(row, "form"), Yes(row, "mayWait"), Word(row, "decision"), Words(row, "breakIns")))];

    /// <summary>A row that names a walk and a step has the changes of every other step of it, and then its own.</summary>
    private static List<BreakIn> ReadBreakIns(Texts texts)
    {
        var walks = ReadWalks(texts);
        return [.. Rows(texts, "break-ins").Select(row => new BreakIn(
            Word(row, "id"), Word(row, "says"), Word(row, "law"), Word(row, "by"),
            [.. walks.Where(walk => walk.Id == Word(row, "walk")).SelectMany(walk => walk.Steps).Where(step => step.Id != Word(row, "without")).SelectMany(step => step.Changes), .. Damages(row)]))];
    }

    private static List<Walk> ReadWalks(Texts texts) => [.. List(Parsed(texts.Of($"{Folder}/break-ins.json")), "walks").Select(walk => new Walk(
        Inside(Word(walk, "id")), Word(walk, "says"), [.. List(walk, "steps").Select(step => new Step(Word(step, "id"), Word(step, "says"), [.. Damages(step)]))]))];

    private static IEnumerable<Damage> Damages(JsonObject row) => List(row, "fault").Select(one => new Damage(
        Inside(Placed(Word(one, "file"))), Maybe(one, "find"), Maybe(one, "put"), Maybe(one, "append"), Maybe(one, "write"), one["remove"] is not null, Words(one, "lineHas"), Yes(one, "written")));

    private static Dictionary<(string, string), string> ReadWaiting(Texts texts)
    {
        var of = new Dictionary<(string, string), string>();
        foreach (var group in Rows(texts, "waiting"))
        {
            foreach (var id in Words(group, "ids"))
            {
                if (!of.TryAdd((Word(group, "law"), id), Word(group, "reason")))
                {
                    throw new FormatException($"waiting.json names {id} twice under {Word(group, "law")}");
                }
            }
        }

        return of;
    }

    /// <summary>A path of the repository. --walked writes what a walk changes, and nothing it names may lead out of the folder given.</summary>
    private static string Inside(string path) => path.Length > 0 && !Path.IsPathRooted(path) && !path.Contains(':') && !path.Split('/', '\\').Contains("..") ? path
        : throw new FormatException($"break-ins.json names '{path}', which is no path inside the repository");

    private static string Placed(string path) => path == "{map}" ? Map : path;

    private static IEnumerable<JsonObject> Rows(Texts texts, string table) => List(Parsed(texts.Of($"{Folder}/{table}.json")), "rows");

    public static JsonObject Parsed(string text) => JsonNode.Parse(text) as JsonObject ?? throw new FormatException("a table is no JSON object");

    public static IEnumerable<JsonObject> List(JsonObject from, string member) => (from[member] as JsonArray ?? []).OfType<JsonObject>();

    public static string Word(JsonObject from, string member) => Maybe(from, member) ?? "";

    private static string? Maybe(JsonObject from, string member) => from[member] is JsonValue value ? value.ToString() : null;

    private static bool Yes(JsonObject from, string member) => from[member] is JsonValue value && value.GetValue<bool>();

    /// <summary>A member that is a text or a list of texts, as a list.</summary>
    public static List<string> Words(JsonObject from, string member) => from[member] switch
    {
        JsonArray list => [.. list.OfType<JsonValue>().Select(one => one.ToString())],
        JsonValue one => [one.ToString()],
        _ => [],
    };

    private static Dictionary<string, IReadOnlyList<string>> Filter(JsonObject from, string member)
    {
        var filter = from[member] as JsonObject ?? [];
        return filter.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)Words(filter, pair.Key));
    }
}

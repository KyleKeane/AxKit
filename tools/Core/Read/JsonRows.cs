using System.Text.Json;
using System.Text.Json.Nodes;

namespace Core.Read;

/// <summary>
/// The rows of a JSON table: a list by its member, a list inside each row of a list ("moments/steps"), every list at the top
/// ("*"), or an object whose numbers are the rows ("gaps", each with id and value). Each row makes one node, or one for each
/// text of its member "each".
/// </summary>
public static class JsonRows
{
    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        foreach (var path in texts.Of(kind))
        {
            foreach (var (row, parent) in Rows(Tables.Parsed(texts.Of(path)), kind.At))
            {
                foreach (var each in kind.Each.Length == 0 ? [""] : Tables.Words(row, kind.Each))
                {
                    string Member(string name) => name switch { "each" => each, "parent" => parent, _ => Tables.Word(row, name) };
                    var id = Graph.Fill(kind.Id, Member);
                    if (id.Length == 0)
                    {
                        continue;
                    }

                    yield return new Node(
                        kind.Kind, id, path, !kind.WhenNamed, Graph.Called(kind, path, Member),
                        kind.Parts.ToDictionary(part => part, part => row[part]?.ToJsonString() ?? ""),
                        kind.Facts.Concat(kind.Moves.Values).Distinct().ToDictionary(fact => fact, fact => row[fact] is JsonArray list ? (list.Count > 0 ? "some" : "") : Member(fact)),
                        [.. kind.Links.SelectMany(link => Links(row, link, path, Member))]);
                }
            }
        }
    }

    private static IEnumerable<(JsonObject Row, string Parent)> Rows(JsonObject top, string at)
    {
        if (at == "*")
        {
            return top.Where(pair => pair.Value is JsonArray).SelectMany(pair => Tables.List(top, pair.Key)).Where(row => row["id"] is not null).Select(row => (row, ""));
        }

        IEnumerable<(JsonObject Row, string Parent)> rows = [(top, "")];
        var steps = at.Split('/');
        for (var number = 0; number < steps.Length; number++)
        {
            var (step, last) = (steps[number], number == steps.Length - 1);
            rows = rows.SelectMany(one =>
            {
                var parent = Tables.Word(one.Row, "id") is { Length: > 0 } id ? id : one.Parent;
                return one.Row[step] is not JsonObject inner ? Tables.List(one.Row, step).Select(row => (row, parent))
                    : last ? Numbers(inner).Select(row => (row, parent)) : [(inner, parent)];
            });
        }

        return rows;
    }

    private static IEnumerable<JsonObject> Numbers(JsonObject members) => members
        .Where(pair => pair.Value is JsonValue value && value.GetValueKind() == JsonValueKind.Number)
        .Select(pair => new JsonObject { ["id"] = pair.Key, ["value"] = pair.Value!.DeepClone() });

    private static IEnumerable<Said> Links(JsonObject row, LinkRow link, string path, Func<string, string> member)
    {
        if (link.Member is "in" or "parent")
        {
            return [Graph.SaidOf(link, link.Member == "in" ? path : member("parent"))];
        }

        // "others/name": the member name of each row under others. With "as", the last step is a row too, read by the forms,
        // and "self" is the row itself.
        IEnumerable<JsonObject> holders = [row];
        var steps = link.Member.Split('/');
        foreach (var step in link.As.Count == 0 ? steps[..^1] : link.Member == "self" ? [] : steps)
        {
            holders = holders.SelectMany(holder => holder[step] is JsonObject inner ? [inner] : Tables.List(holder, step));
        }

        if (link.Unless.Split('=') is [var name, var value])
        {
            holders = holders.Where(holder => Tables.Word(holder, name) != value);
        }

        return link.As.Count > 0
            ? holders.Select(holder => new Said(link, [.. link.As.Select(form => Graph.Fill(form, word => word == "management" ? "{management}" : Tables.Word(holder, word)))]))
            : holders.SelectMany(holder => Tables.Words(holder, steps[^1])).Where(words => !Graph.SaysNone(words)).Select(words => Graph.SaidOf(link, words));
    }
}

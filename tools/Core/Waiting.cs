using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Core.Read;

namespace Core;

/// <summary>Takes lines out of waiting.json, each of which is one id on a line of its own. It adds none: a line to wait is written by hand, with its reason.</summary>
public static class Waiting
{
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// The lines taken out, or why none was. A reader that sees nothing any more makes what waits look as if it held, so
    /// more than a third of what waits under one law never goes at once; a single line may, since a law often has no more.
    /// </summary>
    public static string? TakeOut(string root, IReadOnlyList<(string Law, string Id)> stale, IReadOnlyList<(string Law, string Id)> idle)
    {
        var path = Path.Combine(root, "tools", "Core", "waiting.json");
        var text = File.ReadAllText(path, Encoding.UTF8);
        var table = Tables.Parsed(text);
        var groups = Tables.List(table, "rows")
            .Select(group => (Law: Tables.Word(group, "law"), Reason: Tables.Word(group, "reason"), Item: Tables.Word(group, "item"), Ids: Tables.Words(group, "ids"))).ToList();
        foreach (var law in stale.GroupBy(line => line.Law).Where(law => law.Count() > 1 && law.Count() * 3 > groups.Where(group => group.Law == law.Key).Sum(group => group.Ids.Count)))
        {
            return $"{law.Count()} lines of {law.Key} would go at once, more than a third of them: a reader that sees nothing looks the same. Nothing was taken out; see what changed, and take them out by hand if they hold.";
        }

        // What stays must stay as it is, sign for sign: a file of another form is not written again.
        var about = Tables.Word(table, "about");
        if (Written(about, groups) != text.Replace("\r\n", "\n"))
        {
            return "waiting.json is not in the form this tool writes (one id a line, as its other rows are): nothing was taken out.";
        }

        var gone = stale.Concat(idle).ToHashSet();
        var left = Written(about, groups.Select(group => group with { Ids = [.. group.Ids.Where(id => !gone.Contains((group.Law, id)))] }).Where(group => group.Ids.Count > 0));
        File.WriteAllText(path, text.Contains("\r\n", StringComparison.Ordinal) ? left.Replace("\n", "\r\n") : left);
        return null;
    }

    private static string Written(string about, IEnumerable<(string Law, string Reason, string Item, List<string> Ids)> groups)
    {
        static string Quoted(string words) => JsonSerializer.Serialize(words, Plain);
        var rows = groups.Select(group =>
            $"    {{ \"law\": {Quoted(group.Law)}, \"item\": {Quoted(group.Item)},\n      \"reason\": {Quoted(group.Reason)},\n      \"ids\": [\n"
            + string.Join(",\n", group.Ids.Select(id => "        " + Quoted(id))) + "\n      ] }");
        return $"{{\n  \"about\": {Quoted(about)},\n  \"rows\": [\n{string.Join(",\n", rows)}\n  ]\n}}\n";
    }
}

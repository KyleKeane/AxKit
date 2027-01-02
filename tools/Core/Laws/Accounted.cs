using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Core.Read;

namespace Core.Laws;

/// <summary>
/// The method "accounted": what the trusted commit has and is gone is named by an approved decision that is new since then
/// ("gone"), by its kind and its id together, since many an id is a plain word; and each kind has as many rows as it must at
/// the least, and each table as many as its lines say ("fewest"), so that an empty reading is no good one. An app that was
/// planned then and is open to programs now is named so by an approved decision, as in "axZip is ordinary" ("opened").
/// </summary>
public static class Accounted
{
    public static void Judge(Court court, LawRow law)
    {
        if (law.Form == "fewest")
        {
            court.Look(law, court.Now.Kinds.Count);
            foreach (var kind in court.Now.Kinds.Where(kind => !kind.IsOutside && court.Now.Count(kind.Kind) < kind.Fewest))
            {
                court.Refuse(law, $"kind {kind.Kind}", $"has {court.Now.Count(kind.Kind)} rows, and {kind.Fewest} is the fewest there must be");
            }

            foreach (var table in court.Now.Nodes.Where(node => node.Facts.ContainsKey("rows")))
            {
                // One that is no table and has no rows is here only because something names it.
                if ((table.Always && table.Facts["rows"] == "0") || table.Facts["rows"] != table.Facts["lines"])
                {
                    court.Refuse(law, table.Name, $"gives {table.Facts["rows"]} rows, and {table.Facts["lines"]} lines of it begin one");
                }
            }

            return;
        }

        if (law.Form == "opened")
        {
            var planned = court.Was.Nodes.Where(node => law.Of.Contains(node.Kind) && node.Facts["state"] == "planned").ToList();
            court.Look(law, planned.Count);
            foreach (var app in planned.Where(app => court.Now.Numbers.ContainsKey(app.Name)).Select(app => court.Now.Nodes[court.Now.Numbers[app.Name]]))
            {
                var named = $"{app.Id} is {app.Facts["access"].ToLowerInvariant()}";
                if (app.Facts["access"] != "Protected" && !court.Now.Nodes.Any(node => node.Kind == "decision" && node.Facts["state"] == "approved" && node.Parts.Values.Any(part => Names(Plain(part), named))))
                {
                    court.Refuse(law, app.Name, $"was planned, which counts as protected, and no approved decision says \"{named}\"");
                }
            }

            return;
        }

        var before = court.Was.Nodes.Where(node => law.Of.Contains(node.Kind) && node.Always && node.Is(law.Where)).ToList();
        court.Look(law, before.Count);
        var said = Same.NewDecisions(court).Select(decision => string.Join(" \n ", decision.Parts.Values.Select(Plain))).ToList();
        foreach (var gone in before.Where(node => !court.Now.Numbers.ContainsKey(node.Name)))
        {
            court.Prove(law, !court.Now.Nodes.Any(node => node.Kind == gone.Kind && node.Id == gone.Id));
            if (!said.Any(words => Names(words, gone.Name)))
            {
                court.Refuse(law, gone.Name, $"was there at the trusted commit, in {gone.File}, and is gone; no new approved decision says \"{gone.Name}\"");
            }
        }
    }

    /// <summary>The words as they are read, without the signs JSON writes them with.</summary>
    private static string Plain(string part) => part.StartsWith('"') ? JsonNode.Parse(part)!.ToString() : part;

    /// <summary>Whether the words hold a name as a whole: "decision D-12" is not in "decision D-123", nor "place src" in "place src/AxKit".</summary>
    private static bool Names(string words, string name) => Regex.IsMatch(words, @"(?<![\w-])" + Regex.Escape(name) + @"(?![\w-]|[./:#]\w)");
}

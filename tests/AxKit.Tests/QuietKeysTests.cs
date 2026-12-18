using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The quiet keys (docs/axKit/quiet-keys.json): the rule that a key at a place either acts or says why not, held over
/// the map of the windows (docs/axKit/workflow-graph.json). An edge that stays at its place with no kind of event and
/// no words is either given its sound or its line, or listed in the file with the reason it is right. No entry outlives
/// its key: an entry whose edge the map no longer shows as quiet (the reason "mended, the map is older" goes away when
/// the inventory is written again) fails here and is taken out.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class QuietKeysTests
{
    private static readonly string[] Reasons =
    [
        "screen reader says it",
        "acts elsewhere",
        "left alone",
        "no command here",
        "mended, the map is older",
    ];

    private static JsonObject Read(string name) =>
        JsonText.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", name)))!.AsObject();

    /// <summary>The edges of the graph that stay at their place with no kind and no words, as "node, action".</summary>
    private static List<string> QuietEdges()
    {
        var found = new List<string>();
        foreach (var node in Read("workflow-graph.json")["nodes"]!.AsArray())
        {
            var id = node!["id"]!.GetValue<string>();
            foreach (var edge in node["edges"]!.AsArray())
            {
                if (edge!["to"]!.GetValue<string>() == id
                    && edge["kind"]!.GetValue<string>().Length == 0
                    && edge["said"]!.GetValue<string>().Length == 0)
                {
                    found.Add($"{id}, {edge["action"]!.GetValue<string>()}");
                }
            }
        }

        return found;
    }

    private static List<(string Node, string Action, string Why, string Note)> Listed() =>
        [.. Read("quiet-keys.json")["keys"]!.AsArray().Select(k => (
            k!["node"]!.GetValue<string>(),
            k["action"]!.GetValue<string>(),
            k["why"]!.GetValue<string>(),
            k["note"]!.GetValue<string>()))];

    [Fact]
    public void Every_quiet_edge_of_the_map_is_listed_with_its_reason()
    {
        var listed = Listed().Select(k => $"{k.Node}, {k.Action}").ToHashSet(StringComparer.Ordinal);
        var missing = QuietEdges().Where(e => !listed.Contains(e)).ToList();
        Assert.True(missing.Count == 0,
            "A key stays at its place and says nothing, and is not in docs/axKit/quiet-keys.json: "
            + string.Join("; ", missing)
            + ". Two ways out: give the key its sound or its line (EventDoor.Raise, Announce), or list it in the file with its reason.");
    }

    [Fact]
    public void Every_entry_is_a_quiet_edge_of_the_map()
    {
        var quiet = QuietEdges().ToHashSet(StringComparer.Ordinal);
        var gone = Listed().Select(k => $"{k.Node}, {k.Action}").Where(e => !quiet.Contains(e)).ToList();
        Assert.True(gone.Count == 0,
            "An entry of docs/axKit/quiet-keys.json is no quiet edge of workflow-graph.json (the key was given a sound, "
            + "the place went, or the map was written again after a mended key): take it out of the file: "
            + string.Join("; ", gone));
    }

    [Fact]
    public void No_edge_is_listed_twice()
    {
        var twice = Listed().GroupBy(k => $"{k.Node}, {k.Action}", StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.True(twice.Count == 0, "Listed twice in quiet-keys.json: " + string.Join("; ", twice));
    }

    [Fact]
    public void Every_reason_is_of_the_closed_list_and_every_note_is_a_sentence()
    {
        var bad = new List<string>();
        foreach (var (node, action, why, note) in Listed())
        {
            if (!Reasons.Contains(why))
            {
                bad.Add($"{node}, {action}: the reason \"{why}\" is not of the list");
            }

            if (note.Length < 20 || !char.IsLetter(note[0]) || !note.EndsWith('.') || !note.Contains(' ', StringComparison.Ordinal))
            {
                bad.Add($"{node}, {action}: the note is not a sentence");
            }
        }

        Assert.True(bad.Count == 0, string.Join("; ", bad));
    }
}

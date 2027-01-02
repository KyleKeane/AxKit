using Core.Read;

namespace Core.Laws;

/// <summary>
/// The names of the folders of the map, three forms of the method "link", since a name is to lead to one place: no two have
/// one name, whatever the case ("once"); a folder ends as toWhere has it for its top folder ("ending"); and
/// none has a dot ("dot"). A folder whose path begins with a dot is left out: another program looks for it by that name.
/// </summary>
public static class Names
{
    public static void Judge(Court court, LawRow law)
    {
        var folders = court.LookedAt(law).Where(number => IsFolder(court.Now, number)).Select(number => court.Now.Nodes[number]).ToList();
        court.Look(law, folders.Count);
        foreach (var folder in folders)
        {
            if (Fault(law, folder.Id, folders) is { } why)
            {
                court.Refuse(law, folder.Name, why);
            }
        }
    }

    private static string? Fault(LawRow law, string path, List<Node> folders)
    {
        var name = Last(path);
        if (law.Form == "once")
        {
            var others = folders.Select(other => other.Id).Where(other => other != path && Last(other).Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
            return others.Count > 0 ? $"has the name of {string.Join(" and ", others)}" : null;
        }

        if (law.Form == "dot")
        {
            return name.Contains('.') ? "has a dot in its name, which reads as the start of a file's ending" : null;
        }

        static string Said(string ending) => ending.Length == 0 ? "no ending" : ending;
        var top = path.Split('/')[0];
        var line = name.LastIndexOf('_');
        var ending = line < 0 ? "" : name[line..];
        return path != top && law.ToWhere.TryGetValue(top, out var may) && !may.Contains(ending, StringComparer.Ordinal)
            ? $"ends in {Said(ending)}, and a folder of {top} ends in {string.Join(" or ", may.Select(Said))}" : null;
    }

    /// <summary>A place of this repository that is no file: git lists a file of the root, and a page or a table has its ending.</summary>
    private static bool IsFolder(Graph graph, int number)
    {
        var path = graph.Nodes[number].Id;
        return path[0] is not ('.' or '{') && Path.GetExtension(path) is not (".md" or ".json")
            && !graph.Edges.Any(edge => edge.From == number && edge.Label == "place.path" && graph.Nodes[edge.To].Facts.GetValueOrDefault("is") == "file");
    }

    private static string Last(string path) => path[(path.LastIndexOf('/') + 1)..];
}

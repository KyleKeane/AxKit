using System.Text.RegularExpressions;

namespace Core.Read;

/// <summary>
/// The tree of the repository as git has it, new files among them: each file of the root, each folder of the top two
/// levels, and each folder further down that the map names. The list comes from git and not from the disk, so that what a
/// build writes is no part of it.
/// </summary>
public static partial class Tree
{
    /// <summary>The one text that holds the list, a path a line.</summary>
    public const string List = "{git}";

    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        var listed = texts.Of(List).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var files = listed.ToHashSet(StringComparer.Ordinal);
        var map = texts.Has(Tables.Map) ? texts.Of(Tables.Map) : "";
        var further = MapPath().Matches(map).Select(match => match.Groups[1].Value).Where(path => path.Count(one => one == '/') > 1).ToHashSet(StringComparer.Ordinal);
        return listed.SelectMany(path => Places(path, further)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(path => new Node(
            kind.Kind, path, path, !kind.WhenNamed, Graph.Called(kind, path, _ => ""), new Dictionary<string, string>(),
            new Dictionary<string, string> { ["is"] = files.Contains(path) ? "file" : "folder" }, []));
    }

    private static IEnumerable<string> Places(string path, HashSet<string> further)
    {
        var steps = path.Split('/');
        if (steps.Length == 1)
        {
            return [path];
        }

        return Enumerable.Range(1, steps.Length - 1).Select(count => string.Join('/', steps[..count])).Where(folder => folder.Count(one => one == '/') < 2 || further.Contains(folder));
    }

    [GeneratedRegex("\"path\": \"([^\"]+)\"")]
    private static partial Regex MapPath();
}

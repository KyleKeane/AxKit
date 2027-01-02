namespace Core.Read;

/// <summary>
/// The tree of the repository as git has it, new files among them: each file of the root, and each folder of the top two
/// levels. The list comes from git and not from the disk, so that what a build writes is no part of it.
/// </summary>
public static class Tree
{
    /// <summary>The one text that holds the list, a path a line.</summary>
    public const string List = "{git}";

    public static IEnumerable<Node> Read(Texts texts, KindRow kind) => texts.Of(List).Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .SelectMany(Places).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
        .Select(path => new Node(
            kind.Kind, path, path, !kind.WhenNamed, Graph.Called(kind, path, _ => ""), new Dictionary<string, string>(), new Dictionary<string, string>(), []));

    private static IEnumerable<string> Places(string path)
    {
        var steps = path.Split('/');
        if (steps.Length == 1)
        {
            return [path];
        }

        return steps.Length == 2 ? [steps[0]] : [steps[0], $"{steps[0]}/{steps[1]}"];
    }
}

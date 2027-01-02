namespace Core.Read;

/// <summary>The headings of the pages, each by its page and its words. What stands in a fenced block is no heading.</summary>
public static class Headings
{
    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        foreach (var path in texts.Of(kind))
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var fenced = false;
            foreach (var line in texts.Of(path).Split('\n').Select(line => line.Trim()))
            {
                fenced ^= line.StartsWith("```", StringComparison.Ordinal);
                var words = line.TrimStart('#');
                if (fenced || words.Length == line.Length || !words.StartsWith(' ') || !seen.Add(words.Trim()))
                {
                    continue;
                }

                var heading = words.Trim();
                yield return new Node(
                    kind.Kind, $"{path}#{heading}", path, !kind.WhenNamed, Graph.Called(kind, path, _ => heading), new Dictionary<string, string>(), new Dictionary<string, string>(),
                    [.. Graph.SaidBy(kind, "in", [path])]);
            }
        }
    }
}

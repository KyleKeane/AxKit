using System.Xml.Linq;

namespace Core.Read;

/// <summary>The projects, each with its folder and the projects it references; a reference with a star is every project it names but those it leaves out.</summary>
public static class Projects
{
    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        foreach (var path in texts.Of(kind))
        {
            var folder = path[..path.LastIndexOf('/')];
            var references = new List<string>();
            foreach (var reference in XDocument.Parse(texts.Of(path)).Descendants("ProjectReference"))
            {
                var without = Paths(folder, reference.Attribute("Exclude")?.Value).Select(Texts.Form).ToList();
                references.AddRange(Paths(folder, reference.Attribute("Include")?.Value)
                    .SelectMany(named => named.Contains('*') ? texts.Named([named]) : [named])
                    .Where(one => !without.Any(form => form.IsMatch(one))));
            }

            yield return new Node(
                kind.Kind, path, path, !kind.WhenNamed, [folder], new Dictionary<string, string>(), new Dictionary<string, string>(),
                [.. Graph.SaidBy(kind, "in", [string.Join('/', folder.Split('/').Take(2))]), .. Graph.SaidBy(kind, "references", references)]);
        }
    }

    /// <summary>The paths of a list with semicolons, from the repository's top.</summary>
    private static IEnumerable<string> Paths(string folder, string? given)
    {
        foreach (var one in (given ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var steps = new List<string>(folder.Split('/'));
            foreach (var step in one.Replace('\\', '/').Split('/'))
            {
                if (step == "..")
                {
                    steps.RemoveAt(steps.Count - 1);
                }
                else
                {
                    steps.Add(step);
                }
            }

            yield return string.Join('/', steps);
        }
    }
}

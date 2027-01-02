using System.Text.RegularExpressions;

namespace Core.Read;

/// <summary>
/// The test classes, a file each, by project and name, called by each class in it as well: the rules one says it holds, its project, and whether it is a check
/// of the core ("ofCore"): one that reads the repository or says what it holds. The others test what an app does.
/// </summary>
public static partial class TestClasses
{
    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        foreach (var path in texts.Of(kind))
        {
            var text = texts.Of(path);
            if (!text.Contains("[Fact", StringComparison.Ordinal) && !text.Contains("[Theory", StringComparison.Ordinal))
            {
                continue;
            }

            var project = path.Split('/')[1];
            var held = Holds().Matches(text).Select(found => found.Groups[1].Value).ToList();
            var ofCore = held.Count > 0 || text.Contains("SourceTexts.", StringComparison.Ordinal) || text.Contains("AxKit.sln", StringComparison.Ordinal);
            yield return new Node(
                kind.Kind, $"{project}/{Path.GetFileNameWithoutExtension(path)}", path, !kind.WhenNamed, 
                [.. Graph.Called(kind, path, _ => ""), .. Classes().Matches(text).Select(found => found.Groups[1].Value)],
                new Dictionary<string, string>(), new Dictionary<string, string> { ["ofCore"] = ofCore ? "yes" : "no" },
                [.. Graph.SaidBy(kind, "in", [$"tests/{project}"]), .. Graph.SaidBy(kind, "holds", held)]);
        }
    }

    [GeneratedRegex(@"\bclass\s+(\w+Tests)\b")]
    private static partial Regex Classes();

    [GeneratedRegex("\\[Trait\\(\"Holds\",\\s*\"([^\"]+)\"\\)\\]")]
    private static partial Regex Holds();
}

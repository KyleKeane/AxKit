using System.Text.RegularExpressions;

namespace Core.Read;

/// <summary>
/// Whole files: each a node, or where the kind says "whenNamed" one only where something names it or its text has the form of
/// "always". Only a kind with such a form has the fact "checks"; a page has none, and every page is looked at,
/// and leads to the folder of the top two levels it stands in.
/// </summary>
public static class Files
{
    public static IEnumerable<Node> Read(Texts texts, KindRow kind)
    {
        foreach (var path in texts.Of(kind))
        {
            var checks = kind.Always.Length > 0 && Regex.IsMatch(texts.Of(path), kind.Always);
            yield return new Node(
                kind.Kind, path, path, checks || !kind.WhenNamed, Graph.Called(kind, path, _ => ""), new Dictionary<string, string>(),
                kind.Always.Length > 0 ? new Dictionary<string, string> { ["checks"] = checks ? "yes" : "no" } : [],
                [.. Graph.SaidBy(kind, "in", [string.Join('/', path.Split('/')[..^1].Take(2))])]);
        }
    }
}

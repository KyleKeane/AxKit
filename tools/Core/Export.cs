using System.Globalization;
using System.Xml.Linq;
using Core.Read;

namespace Core;

/// <summary>The graph as GraphML, for a second opinion by any other program: each node its name and kind, each edge its label, no words of a row.</summary>
public static class Export
{
    private static readonly XNamespace Form = "http://graphml.graphdrawing.org/xmlns";

    public static string Of(Graph graph) => new XDocument(new XElement(
        Form + "graphml",
        Key("name", "node"),
        Key("kind", "node"),
        Key("label", "edge"),
        new XElement(
            Form + "graph",
            new XAttribute("id", "core"),
            new XAttribute("edgedefault", "directed"),
            graph.Nodes.Select((node, number) => new XElement(Form + "node", new XAttribute("id", Id(number)), Data("name", node.Name), Data("kind", node.Kind))),
            graph.Edges.Select(edge => new XElement(Form + "edge", new XAttribute("source", Id(edge.From)), new XAttribute("target", Id(edge.To)), Data("label", edge.Label)))))).ToString();

    private static string Id(int number) => "n" + number.ToString(CultureInfo.InvariantCulture);

    private static XElement Key(string name, string of) =>
        new(Form + "key", new XAttribute("id", name), new XAttribute("for", of), new XAttribute("attr.name", name), new XAttribute("attr.type", "string"));

    private static XElement Data(string key, string words) => new(Form + "data", new XAttribute("key", key), words);
}

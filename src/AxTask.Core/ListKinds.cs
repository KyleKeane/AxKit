namespace AxTask.Core;

/// <summary>A kind of list that ships with axKit (SPEC.md TK-4.1b): its name, the file's, and its configuration as the file holds it.</summary>
public sealed record ListKind(string Name, string Text);

/// <summary>
/// The kinds of list that ship with axKit (SPEC.md TK-4.1b; the maintainer, 2026-12-03: "i will want this time
/// management system included as an axkit template as well"). Each is a list's configuration, a file of
/// <c>src/AxTask.Core/ListKinds</c> embedded in the program, named after the file: data, not code, so that a new kind is
/// a new file. They are the first templates of New list from a template (<see cref="ListTemplates"/>).
/// </summary>
public static class ListKinds
{
    private const string Prefix = "ListKinds.";
    private const string Extension = ".json";

    /// <summary>Every kind that ships, in the order of their names.</summary>
    public static IReadOnlyList<ListKind> All { get; } = Read();

    private static IReadOnlyList<ListKind> Read()
    {
        var assembly = typeof(ListKinds).Assembly;
        var kinds = new List<ListKind>();
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(Extension, StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            kinds.Add(new ListKind(name[Prefix.Length..^Extension.Length], reader.ReadToEnd()));
        }

        kinds.Sort((a, b) => AxKit.Core.NaturalOrder.Instance.Compare(a.Name, b.Name));
        return kinds;
    }
}

using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxTask.Core;

/// <summary>A kind of list that ships with axKit (SPEC.md TK-4.1b): its name, the file's, and its configuration as the file holds it.</summary>
public sealed record ListKind(string Name, string Text);

/// <summary>
/// The kinds of list New list offers after the usual one (SPEC.md TK-4.1b; the maintainer, 2026-12-03: "i will want this
/// time management system included as an axkit template as well"). Each is a list's configuration, a file of
/// <c>src/AxTask.Core/ListKinds</c> embedded in the program, named after the file: data, not code, so that a new kind is
/// a new file. A list made of a kind gets the file's configuration whole, with its section among its details; nothing
/// of it is written anywhere else, and the list is the person's own from then on.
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

        kinds.Sort((a, b) => NaturalOrder.Instance.Compare(a.Name, b.Name));
        return kinds;
    }

    /// <summary>
    /// The first answer of Kind of list, the list New list made before the kinds: "The fields of Home: Done, Due" for the
    /// list selected or shown, "The usual fields: Done, Start, Due, Estimate" without one (TK-4.1).
    /// </summary>
    public static string FieldsChoice(string? from, IReadOnlyList<ItemField> fields) =>
        $"{(from is null ? "The usual fields" : "The fields of " + from)}: {(fields.Count == 0 ? "none" : string.Join(", ", fields.Select(field => field.Title)))}";

    /// <summary>The configuration of a new list of a kind, in a section (TK-3a.3): the kind's, with the section among its details.</summary>
    public static ListConfig Made(ListKind kind, string section) =>
        ListConfig.Parse(kind.Text).WithDetail(ItemFolder.SectionField, JsonValue.Create(section));

    /// <summary>The words of the step that makes a list of a kind, which Ctrl+Z says back: "Made Work: Responsibilities with dates".</summary>
    public static string MadeSaid(string name, ListKind kind) => $"Made {name}: {kind.Name}";

    /// <summary>
    /// What a new list with a timeline says once, after its making (TK-4.13): its two settings as they stand, "Days
    /// worked: Monday, Tuesday, Wednesday, Thursday, Friday. Set the hours of work a day in the list's details to see the
    /// expected day"; the sentence of a setting that does not read; null for a list whose items have no Estimate.
    /// </summary>
    public static string? TimelineSaid(ListConfig config)
    {
        if (!Timeline.HasEstimate(config.ItemFields))
        {
            return null;
        }

        var settings = Timeline.SettingsOf(config);
        if (settings.Problem is { } problem)
        {
            return problem;
        }

        var days = settings.DaysWorked.Count == Timeline.Week.Count ? "every day" : Timeline.DaysText(settings.DaysWorked);
        return $"{Timeline.DaysWorkedTitle}: {days}. "
            + (settings.HoursADay is { } hours ? $"{Timeline.HoursADayTitle}: {Timeline.HoursSaid(hours)}" : Timeline.SetTheHours);
    }
}

using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxTask.Core;

/// <summary>A template a list's configuration takes its fields, actions and settings from (SPEC.md TK-4.1b): its name, as the Template line says it, and its configuration.</summary>
public sealed record ListTemplate(string Name, ListConfig Config);

/// <summary>
/// The templates of a list (SPEC.md TK-4.1b; the maintainer, 2026-12-03: "the short term work is to just have all new
/// lists be simple lists and then the user can tab onto its config pane to change it"). <see cref="Choices"/> is the
/// one place they come from: the simple list, then the kinds that ship with axKit (<see cref="ListKinds"/>); a kind of
/// template added later (a person's own saved list, an item template of the then-action that makes a new item) joins
/// there, and the Template line of a list's details and New list from a template's form take it unchanged. A template
/// is applied to a list's configuration (<see cref="Applied"/>): its fields, actions and timeline settings in place of
/// the list's, its name kept in the list's details; nothing of an item's file is touched (AF-11.3).
/// </summary>
public static class ListTemplates
{
    /// <summary>The detail of a list's configuration that keeps the name of the template it was last given.</summary>
    public const string TemplateDetail = "template";

    /// <summary>The line of a list's details that shows and changes its template: "Template, choice, Simple list".</summary>
    public const string TemplateTitle = "Template";

    /// <summary>New list from a template's first field, whose control is "Type the list's name".</summary>
    public const string NameField = "the list's name";

    /// <summary>New list from a template's second field, whose control is "Choose the template".</summary>
    public const string TemplateField = "the template";

    /// <summary>The simple list (TK-4.1): the usual fields, Done, Start, Due and Estimate, no actions, no settings; what New list makes.</summary>
    public static ListTemplate Simple { get; } = new("Simple list", ListConfig.New(TaskRules.DefaultTemplate));

    /// <summary>The templates there are, in their order: the simple list, then the kinds that ship with axKit by name.</summary>
    public static IReadOnlyList<ListTemplate> Choices() =>
        [Simple, .. ListKinds.All.Select(kind => new ListTemplate(kind.Name, ListConfig.Parse(kind.Text)))];

    /// <summary>The template of this name, case aside; null for a name that is none of <see cref="Choices"/>.</summary>
    public static ListTemplate? Named(string name) =>
        Choices().FirstOrDefault(template => template.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>The template a list's configuration names in its details, as the Template line shows it; empty for one that names none.</summary>
    public static string NameOf(ListConfig config) => config.Detail(TemplateDetail).Trim();

    /// <summary>
    /// The list's configuration with the template applied: the template's item fields and actions in place of the
    /// list's; each setting of the timeline (TK-4.13) the template's, or empty where the list had one and the template
    /// has none; the template's name in the details. Everything else of the list stays (its Notes, Section, order,
    /// history switch). A value an item holds for a field the template does not have is kept in its file and named in
    /// its last line (AF-11.3).
    /// </summary>
    public static ListConfig Applied(ListConfig list, ListTemplate template)
    {
        var applied = list.WithItemFields(template.Config.ItemFields).WithExtra(ListConfig.ActionsKey, template.Config.Actions ?? new JsonArray());
        foreach (var setting in new[] { Timeline.HoursADayDetail, Timeline.DaysWorkedDetail })
        {
            if (DetailOf(template.Config, setting) is { } own)
            {
                applied = applied.WithDetail(setting, own.Value?.DeepClone());
            }
            else if (DetailOf(list, setting) is not null)
            {
                applied = applied.WithDetail(setting, JsonValue.Create(string.Empty));
            }
        }

        return applied.WithDetail(TemplateDetail, JsonValue.Create(template.Name));
    }

    /// <summary>A new list's configuration (TK-4.1, TK-3a.3): the template applied to an empty one, the section first among its details.</summary>
    public static ListConfig NewList(string section, ListTemplate template) =>
        Applied(ListConfig.New([]).WithDetail(ItemFolder.SectionField, JsonValue.Create(section)), template);

    /// <summary>What applying a template says, in one line: "Template Responsibilities with dates: 6 fields, 3 actions".</summary>
    public static string AppliedSaid(ListTemplate template, ListConfig applied)
    {
        var fields = applied.ItemFields.Count;
        var actions = applied.Actions?.Count ?? 0;
        return $"{TemplateTitle} {template.Name}: {(fields == 1 ? "1 field" : $"{fields} fields")}, {(actions == 0 ? "no actions" : actions == 1 ? "1 action" : $"{actions} actions")}";
    }

    /// <summary>The words of the step that makes a list of a template, which Ctrl+Z says back: "Made Work: Responsibilities with dates".</summary>
    public static string MadeSaid(string name, ListTemplate template) => $"Made {name}: {template.Name}";

    /// <summary>
    /// What is said once after a template is applied or a list made of one, after the step's words: for a template
    /// other than the simple list, whose items have an Estimate and no hours of work a day, the days worked and how to
    /// see the expected day (TK-4.13), "Days worked: Monday, Tuesday, Wednesday, Thursday, Friday. Set the hours of work
    /// a day in the list's details to see the expected day"; null otherwise.
    /// </summary>
    public static string? SaidAfter(ListTemplate template, ListConfig config)
    {
        if (template.Name == Simple.Name || !Timeline.HasEstimate(config.ItemFields))
        {
            return null;
        }

        var settings = Timeline.SettingsOf(config);
        if (settings.Problem is { } problem)
        {
            return problem;
        }

        if (settings.HoursADay is not null)
        {
            return null;
        }

        var days = settings.DaysWorked.Count == Timeline.Week.Count ? "every day" : Timeline.DaysText(settings.DaysWorked);
        return $"{Timeline.DaysWorkedTitle}: {days}. {Timeline.SetTheHours}";
    }

    /// <summary>New list from a template's form (AF-14.1): the list's name, empty, then the choice of the template, starting on the first kind that ships with axKit.</summary>
    public static ItemDocument FormDocument()
    {
        var names = Choices().Select(template => template.Name).ToList();
        var first = names.Count > 1 ? names[1] : names[0];
        return ItemDocument.Of(
        [
            new ItemField(NameField, FieldTypes.Text, JsonValue.Create(string.Empty), []),
            new ItemField(TemplateField, FieldTypes.Choice, JsonValue.Create(first), names),
        ]);
    }

    /// <summary>The list's name the form holds, trimmed, and the template chosen there (null for a name that is none).</summary>
    public static (string Name, ListTemplate? Template) FromForm(ItemDocument form) =>
        (FieldTypes.PlainText(form.Fields[form.IndexOf(NameField)].Value).Trim(), Named(FieldTypes.PlainText(form.Fields[form.IndexOf(TemplateField)].Value)));

    /// <summary>A detail by its name, case aside; null when the configuration has none.</summary>
    private static KeyValuePair<string, JsonNode?>? DetailOf(ListConfig config, string name) =>
        config.Details.Where(pair => pair.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Select(pair => (KeyValuePair<string, JsonNode?>?)pair).FirstOrDefault();
}

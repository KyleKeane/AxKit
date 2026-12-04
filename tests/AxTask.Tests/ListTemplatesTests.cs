using System.Text.Json.Nodes;
using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

/// <summary>
/// The templates of a list (SPEC.md TK-4.1b): the choices, a template applied to a list's configuration and to a new
/// list, the words said; and the kinds that ship with axKit, each a template that reads whole and works.
/// </summary>
public sealed class ListTemplatesTests : IDisposable
{
    /// <summary>A Thursday.</summary>
    private static readonly DateOnly Today = new(2026, 12, 3);

    private const string SetTheHours = "Days worked: Monday, Tuesday, Wednesday, Thursday, Friday. Set the hours of work a day in the list's details to see the expected day";

    private readonly TempFolder _top = new("axtask-tests");

    public void Dispose() => _top.Dispose();

    private static ListTemplate Responsibilities => ListTemplates.Named("Responsibilities with dates")!;

    [Fact]
    public void Every_shipped_kind_reads_whole_and_its_actions_name_only_its_fields()
    {
        Assert.NotEmpty(ListKinds.All);
        foreach (var kind in ListKinds.All)
        {
            var config = ListConfig.Parse(kind.Text);
            Assert.True(config.Problems.Count == 0, $"{kind.Name}: {string.Join("; ", config.Problems)}");
            Assert.True(Timeline.SettingsOf(config).Problem is null, $"{kind.Name}: {Timeline.SettingsOf(config).Problem}");
            foreach (var action in ListActions.Read(config))
            {
                Assert.True(action.NotUnderstood is null, $"{kind.Name}, {action.Name}: {action.NotUnderstood}");
                Assert.True(action.KeyProblem is null, $"{kind.Name}, {action.Name}: {action.KeyProblem}");
                foreach (var field in action.Set.Keys.Concat(action.Then.Keys))
                {
                    Assert.True(config.IndexOf(field) >= 0, $"{kind.Name}, {action.Name} sets {field}, which its items do not have");
                }
            }

            // A new list of it, in a section: the kind's fields, actions and settings whole, the section and its name in the details.
            var made = ListTemplates.NewList("Jobs", ListTemplates.Named(kind.Name)!);
            Assert.Equal("Jobs", made.Detail(ItemFolder.SectionField));
            Assert.Equal(kind.Name, ListTemplates.NameOf(made));
            Assert.Equal(config.ItemFields.Select(field => field.Title), made.ItemFields.Select(field => field.Title));
            Assert.Equal(config.Actions?.ToJsonString(), made.Actions?.ToJsonString());
            Assert.Equal(Timeline.SettingsOf(config).HoursADay, Timeline.SettingsOf(made).HoursADay);
            Assert.Equal(Timeline.SettingsOf(config).DaysWorked, Timeline.SettingsOf(made).DaysWorked);
            Assert.Empty(ListConfig.Parse(made.ToText()).Problems);
        }
    }

    [Fact]
    public void Every_set_action_of_every_kind_works_on_a_new_item_of_it()
    {
        foreach (var kind in ListKinds.All)
        {
            var folder = Path.Combine(_top.Path, kind.Name);
            var config = ListTemplates.NewList(string.Empty, ListTemplates.Named(kind.Name)!);
            _top.File(Path.Combine(kind.Name, ListConfig.FileName), config.ToText());
            var file = _top.File(Path.Combine(kind.Name, "First.json"), """{"schema":"list.json","Title":"First"}""");
            var item = ItemFolder.ReadItem(file)!;
            Assert.Null(item.ConfigProblem);
            if (Timeline.HasEstimate(config.ItemFields))
            {
                // The timeline runs on the list as made: its one item, open and not estimated, takes its place.
                Assert.Single(Timeline.Of([item.Document], Timeline.SettingsOf(config), Today));
            }

            foreach (var action in ListActions.Read(config).Where(action => action.Does == "set"))
            {
                // The form as it opens on the item, each field its starting value, then the set filled from it.
                var context = new ActionContext(item.Flat, item.Config, item.Path, folder, new Dictionary<string, string>(), Today);
                var form = new Dictionary<string, string>();
                foreach (var field in action.Fields)
                {
                    var (text, fillRefused) = ActionValues.Fill(field.Value, context, action.Name, argument: false);
                    Assert.True(fillRefused is null, $"{kind.Name}, {action.Name}, {field.Title}: {fillRefused}");
                    form[field.Title] = text!;
                }

                var (set, refused) = ActionValues.Set(action.Set, context with { Form = form }, action.Name);
                Assert.True(refused is null, $"{kind.Name}, {action.Name}: {refused}");
                var changed = ActionKeys.ApplySet(item.Document, set!);
                Assert.True(changed.Refused is null, $"{kind.Name}, {action.Name}: {changed.Refused}");
            }
        }
    }

    [Fact]
    public void Responsibilities_with_dates_has_its_fields_actions_sorts_and_settings()
    {
        var config = Responsibilities.Config;
        Assert.Equal(["Done", "Priority", "Due", "Estimate", "Waiting on", "Notes"], config.ItemFields.Select(field => field.Title));
        Assert.Equal(["High", "Normal", "Low"], config.ItemFields[config.IndexOf("Priority")].Options);
        Assert.Equal([FieldTypes.Check, FieldTypes.Choice, FieldTypes.Date, FieldTypes.Number, FieldTypes.Text, FieldTypes.LongText], config.ItemFields.Select(field => field.Type));
        Assert.Equal(["Priority high", "Priority normal", "Move its date"], ListActions.Read(config).Select(action => action.Name));
        // Sort by, Due date and Order of work come with the fields they sort by.
        Assert.True(TaskRules.HasDue(config.ItemFields));
        Assert.True(Timeline.HasEstimate(config.ItemFields));
        // Nothing of the maintainer's own priorities list.
        Assert.Equal(-1, config.IndexOf("Release"));
        Assert.Equal(-1, config.IndexOf("App"));
        // The hours a day empty, the days worked Monday to Friday, said once after it is applied.
        var settings = Timeline.SettingsOf(config);
        Assert.Null(settings.HoursADay);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday], settings.DaysWorked);
        Assert.Equal(SetTheHours, ListTemplates.SaidAfter(Responsibilities, ListTemplates.NewList(string.Empty, Responsibilities)));
    }

    [Fact]
    public void The_choices_are_the_simple_list_then_the_kinds_and_the_form_offers_them()
    {
        var choices = ListTemplates.Choices();
        Assert.Equal(["Simple list", .. ListKinds.All.Select(kind => kind.Name)], choices.Select(choice => choice.Name));
        Assert.Same(ListTemplates.Simple, choices[0]);
        Assert.Equal(TaskRules.DefaultTemplate.Select(field => field.Title), ListTemplates.Simple.Config.ItemFields.Select(field => field.Title));
        Assert.Equal("Responsibilities with dates", ListTemplates.Named(" responsibilities WITH dates ")!.Name);
        Assert.Null(ListTemplates.Named("Gardening"));

        // New list from a template's form: the name, then the choice of the template on the first kind that ships.
        var form = ListTemplates.FormDocument();
        Assert.Equal([ListTemplates.NameField, ListTemplates.TemplateField], form.Fields.Select(field => field.Title));
        Assert.Equal(["Type the list's name", "Choose the template"], ItemFormRules.Controls(form, _ => string.Empty).Select(control => control.Name));
        Assert.Equal(choices.Select(choice => choice.Name), form.Fields[1].Options);
        Assert.Equal("Responsibilities with dates", FieldTypes.TextOf(form.Fields[1].Value));
        var typed = form.WithValue(0, JsonValue.Create(" Work ")).WithValue(1, JsonValue.Create("Simple list"));
        var (name, template) = ListTemplates.FromForm(typed);
        Assert.Equal("Work", name);
        Assert.Same(ListTemplates.Simple, template);
    }

    [Fact]
    public void A_template_applied_replaces_fields_actions_and_settings_and_keeps_the_rest_and_the_items()
    {
        // A list of the user's own: its fields, an action, its hours, its notes, section, order and history switch.
        var own = ListConfig.Parse("""
            {"format":"axkit-list 2","details":{"Notes":"Mine","Section":"Jobs","hours a day":4},
             "item fields":[{"title":"Done","type":"check","value":false},{"title":"Room","type":"text","value":""}],
             "actions":[{"name":"Paint","does":"set","set":{"Room":"Kitchen"}}],"order":["Tap"],"keep history":true}
            """);
        _top.File(Path.Combine("Home", ListConfig.FileName), own.ToText());
        var tap = _top.File(Path.Combine("Home", "Tap.json"), """{"schema":"list.json","Title":"Tap","Done":false,"Room":"Bath"}""");

        var applied = ListTemplates.Applied(own, Responsibilities);
        Assert.Equal(Responsibilities.Config.ItemFields.Select(field => field.Title), applied.ItemFields.Select(field => field.Title));
        Assert.Equal(["Priority high", "Priority normal", "Move its date"], ListActions.Read(applied).Select(action => action.Name));
        Assert.Null(Timeline.SettingsOf(applied).HoursADay);
        Assert.Equal(5, Timeline.SettingsOf(applied).DaysWorked.Count);
        Assert.Equal("Mine", applied.Detail("Notes"));
        Assert.Equal("Jobs", applied.Detail(ItemFolder.SectionField));
        Assert.Equal("Responsibilities with dates", ListTemplates.NameOf(applied));
        Assert.Equal(own.Extra("order")!.ToJsonString(), applied.Extra("order")!.ToJsonString());
        Assert.True(applied.Extra("keep history")!.GetValue<bool>());
        Assert.Equal("Template Responsibilities with dates: 6 fields, 3 actions", ListTemplates.AppliedSaid(Responsibilities, applied));
        Assert.Equal(SetTheHours, ListTemplates.SaidAfter(Responsibilities, applied));

        // The item's file is not touched: Room, a field the template does not have, is kept and named.
        _top.File(Path.Combine("Home", ListConfig.FileName), applied.ToText());
        var item = ItemFolder.ReadItem(tap)!;
        Assert.Contains("\"Room\":\"Bath\"", File.ReadAllText(tap).Replace(" ", string.Empty), StringComparison.Ordinal);
        Assert.Contains("Room", item.KeptLine);

        // The simple list after it: the usual fields, no actions, the hours and days emptied; nothing said after.
        var simple = ListTemplates.Applied(applied, ListTemplates.Simple);
        Assert.Equal(TaskRules.DefaultTemplate.Select(field => field.Title), simple.ItemFields.Select(field => field.Title));
        Assert.Empty(ListActions.Read(simple));
        Assert.Equal(string.Empty, simple.Detail(Timeline.HoursADayDetail));
        Assert.Equal(string.Empty, simple.Detail(Timeline.DaysWorkedDetail));
        Assert.Equal("Template Simple list: 4 fields, no actions", ListTemplates.AppliedSaid(ListTemplates.Simple, simple));
        Assert.Null(ListTemplates.SaidAfter(ListTemplates.Simple, simple));

        // A list without the settings does not get them from the simple list.
        Assert.DoesNotContain(ListTemplates.Applied(ListConfig.New([]), ListTemplates.Simple).Details, pair => Timeline.IsSetting(pair.Key));

        // Changed by hand after, the list keeps the name of the template it started from.
        Assert.Equal("Responsibilities with dates", ListTemplates.NameOf(applied.WithItemFields([.. applied.ItemFields.Take(2)])));
    }

    [Fact]
    public void A_new_list_is_the_simple_list_with_its_section_and_its_template_named()
    {
        var made = ListTemplates.NewList("Jobs", ListTemplates.Simple);
        Assert.Equal(ListConfig.New(TaskRules.DefaultTemplate).WithDetail(ItemFolder.SectionField, JsonValue.Create("Jobs")).ItemFields.Select(field => field.Title), made.ItemFields.Select(field => field.Title));
        Assert.Equal(["Notes", ItemFolder.SectionField, ListTemplates.TemplateDetail], made.Details.Select(pair => pair.Key));
        Assert.Equal("Simple list", ListTemplates.NameOf(made));
        Assert.Empty(ListActions.Read(made));
        Assert.Equal("Made Work: Responsibilities with dates", ListTemplates.MadeSaid("Work", Responsibilities));
        // With the hours set, nothing is said of them.
        Assert.Null(ListTemplates.SaidAfter(Responsibilities, ListTemplates.NewList(string.Empty, Responsibilities).WithDetail(Timeline.HoursADayDetail, JsonValue.Create(6))));
        // A list whose items have no Estimate has no timeline to say anything of.
        Assert.Null(ListTemplates.SaidAfter(Responsibilities, ListConfig.New([new ItemField("Done", FieldTypes.Check, JsonValue.Create(false), [])])));
    }

    [Fact]
    public void The_timeline_runs_on_a_list_made_of_the_kind()
    {
        var folder = Path.Combine(_top.Path, "Work");
        var config = ListTemplates.NewList(string.Empty, Responsibilities).WithDetail(Timeline.HoursADayDetail, JsonValue.Create(6));
        _top.File(Path.Combine("Work", ListConfig.FileName), config.ToText());
        _top.File(Path.Combine("Work", "Budget.json"), """{"schema":"list.json","Title":"Budget","Done":false,"Priority":"Normal","Due":"2026-12-04","Estimate":8}""");
        _top.File(Path.Combine("Work", "Report.json"), """{"schema":"list.json","Title":"Report","Done":false,"Priority":"High","Due":"2026-12-04","Estimate":4}""");

        var level = ItemFolder.Read(folder);
        Assert.All(level.Items, item => Assert.Null(item.ConfigProblem));
        var entries = Timeline.Of([.. level.Items.Select(item => item.Document)], Timeline.SettingsOf(level.List!.Config), Today);
        // Report, High, first: 4 hours, done today, Thursday. Budget's 8 more make 12: Thursday 6 and Friday 6, its date,
        // so it is just in time.
        Assert.Equal(["Report", "Budget"], entries.Select(entry => ItemFolder.NameOf(level.Items[entry.Item])));
        Assert.Equal([Today, Today.AddDays(1)], entries.Select(entry => entry.Place.Expected));
        Assert.All(entries, entry => Assert.False(entry.Place.Late));

        // Two more hours of High before it make 14: the weekend is not worked, so Budget is expected on Monday, 3 days
        // late on the timeline.
        _top.File(Path.Combine("Work", "Call.json"), """{"schema":"list.json","Title":"Call","Done":false,"Priority":"High","Due":"","Estimate":2}""");
        level = ItemFolder.Read(folder);
        entries = Timeline.Of([.. level.Items.Select(item => item.Document)], Timeline.SettingsOf(level.List!.Config), Today);
        var budget = entries.Single(entry => ItemFolder.NameOf(level.Items[entry.Item]) == "Budget").Place;
        Assert.Equal(Today.AddDays(4), budget.Expected);
        Assert.Equal(-3, budget.DaysToSpare);
    }

    [Fact]
    public void Move_its_date_sets_the_date_typed_in_its_form()
    {
        var config = ListTemplates.NewList(string.Empty, Responsibilities);
        var path = _top.File(Path.Combine("Work", ListConfig.FileName), config.ToText());
        var file = _top.File(Path.Combine("Work", "Report.json"), """{"schema":"list.json","Title":"Report","Done":false,"Priority":"High","Due":"2026-12-04","Estimate":4}""");
        var item = ItemFolder.ReadItem(file)!;
        var move = ListActions.Read(config).Single(action => action.Name == "Move its date");

        // The form starts on the item's date.
        var context = new ActionContext(item.Flat, item.Config, item.Path, Path.GetDirectoryName(path)!, new Dictionary<string, string>(), Today);
        Assert.Equal("2026-12-04", ActionValues.Fill(move.Fields.Single().Value, context, move.Name, argument: false).Text);

        var typed = context with { Form = new Dictionary<string, string> { ["Type the new date"] = "2027-01-31" } };
        var (set, refused) = ActionValues.Set(move.Set, typed, move.Name);
        Assert.Null(refused);
        var changed = ActionKeys.ApplySet(item.Document, set!);
        Assert.Null(changed.Refused);
        Assert.Equal("2027-01-31", FieldTypes.TextOf(changed.Item!.Fields[changed.Item.IndexOf("Due")].Value));

        var normal = ListActions.Read(config).Single(action => action.Name == "Priority normal");
        Assert.Equal("Normal", FieldTypes.TextOf(ActionKeys.ApplySet(item.Document, normal.Set).Item!.Fields[item.Document.IndexOf("Priority")].Value));
    }
}

using System.Text.Json.Nodes;
using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

/// <summary>The kinds of list that ship with axKit (SPEC.md TK-4.1b): each reads whole, names only fields it has, and a list made of one works.</summary>
public sealed class ListKindsTests : IDisposable
{
    /// <summary>A Thursday.</summary>
    private static readonly DateOnly Today = new(2026, 12, 3);

    private readonly TempFolder _top = new("axtask-tests");

    public void Dispose() => _top.Dispose();

    private static ListKind Responsibilities => ListKinds.All.Single(kind => kind.Name == "Responsibilities with dates");

    [Fact]
    public void Every_shipped_kind_reads_whole_and_its_actions_name_only_its_fields()
    {
        Assert.NotEmpty(ListKinds.All);
        foreach (var kind in ListKinds.All)
        {
            var config = ListConfig.Parse(kind.Text);
            Assert.True(config.Problems.Count == 0, $"{kind.Name}: {string.Join("; ", config.Problems)}");
            foreach (var action in ListActions.Read(config))
            {
                Assert.True(action.NotUnderstood is null, $"{kind.Name}, {action.Name}: {action.NotUnderstood}");
                Assert.True(action.KeyProblem is null, $"{kind.Name}, {action.Name}: {action.KeyProblem}");
                foreach (var field in action.Set.Keys.Concat(action.Then.Keys))
                {
                    Assert.True(config.IndexOf(field) >= 0, $"{kind.Name}, {action.Name} sets {field}, which its items do not have");
                }
            }

            // The timeline's two settings, where it has them, read without a refusal.
            Assert.True(Timeline.SettingsOf(config).Problem is null, $"{kind.Name}: {Timeline.SettingsOf(config).Problem}");

            // Made in a section, the kind's configuration is kept whole with the section among its details.
            var made = ListKinds.Made(kind, "Work");
            Assert.Equal("Work", made.Detail(ItemFolder.SectionField));
            Assert.Equal(config.ItemFields.Select(field => field.Title), made.ItemFields.Select(field => field.Title));
            Assert.Equal(config.Actions?.ToJsonString(), made.Actions?.ToJsonString());
        }
    }

    [Fact]
    public void Every_set_action_of_every_kind_works_on_a_new_item_of_it()
    {
        foreach (var kind in ListKinds.All)
        {
            var folder = Path.Combine(_top.Path, kind.Name);
            var config = ListKinds.Made(kind, string.Empty);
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
        var config = ListConfig.Parse(Responsibilities.Text);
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
        // The hours a day empty, the days worked Monday to Friday, and both said once as the list is made.
        var settings = Timeline.SettingsOf(config);
        Assert.Null(settings.HoursADay);
        Assert.Null(settings.Problem);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday], settings.DaysWorked);
        Assert.Equal("Days worked: Monday, Tuesday, Wednesday, Thursday, Friday. Set the hours of work a day in the list's details to see the expected day", ListKinds.TimelineSaid(config));
    }

    [Fact]
    public void The_timeline_runs_on_a_list_made_of_the_kind()
    {
        var folder = Path.Combine(_top.Path, "Work");
        var config = ListKinds.Made(Responsibilities, string.Empty).WithDetail(Timeline.HoursADayDetail, JsonValue.Create(6));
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
        var config = ListKinds.Made(Responsibilities, string.Empty);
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

    [Fact]
    public void The_words_of_New_list_name_the_fields_and_the_kind()
    {
        Assert.Equal("The usual fields: Done, Start, Due, Estimate", ListKinds.FieldsChoice(null, TaskRules.DefaultTemplate));
        Assert.Equal("The fields of Home: none", ListKinds.FieldsChoice("Home", []));
        Assert.Equal("Made Work: Responsibilities with dates", ListKinds.MadeSaid("Work", Responsibilities));
        // A list whose items have no Estimate has no timeline to say anything of.
        Assert.Null(ListKinds.TimelineSaid(ListConfig.New([new ItemField("Done", FieldTypes.Check, JsonValue.Create(false), [])])));
        // Settings that are set are said as they stand; one that does not read, by its sentence.
        var config = ListConfig.New(TaskRules.DefaultTemplate);
        Assert.Equal("Days worked: every day. Hours of work a day, for the timeline: 6 hours", ListKinds.TimelineSaid(config.WithDetail(Timeline.HoursADayDetail, JsonValue.Create(6))));
        Assert.StartsWith("Days worked: Someday is not a day of the week", ListKinds.TimelineSaid(config.WithDetail(Timeline.DaysWorkedDetail, JsonValue.Create("Someday"))));
    }
}

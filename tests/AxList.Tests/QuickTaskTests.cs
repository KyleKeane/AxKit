using System.Text.Json.Nodes;
using AxKit.Core;
using AxList.Core;

namespace AxList.Tests;

/// <summary>
/// Add a task from anywhere (docs/axList/SPEC.md TK-10, <see cref="QuickTask"/>): the first form's document is the same
/// whatever the lists are, starts on the list the last task went to, and the item it makes is the one Ctrl+N makes in
/// axList from the same title and date; a title left empty, a date for a field the list lacks and a list remembered by
/// a name that is no folder's are refused.
/// </summary>
[Trait("Holds", "accessibility")]
public sealed class QuickTaskTests
{
    private static readonly DateTime Now = new(2026, 12, 20, 9, 30, 0);

    private static readonly IReadOnlyList<string> Lists = ["Home", "Shopping", "Work"];

    /// <summary>The form with its Title and its Due typed, as the form's rules leave a date (FieldTypes.Parse).</summary>
    private static ItemDocument Typed(string title, string? due = null, string? list = null)
    {
        var form = QuickTask.Document(Lists, list);
        form = form.WithValue(form.IndexOf(ItemDocument.TitleField), JsonValue.Create(title));
        return due is null ? form : form.WithValue(form.IndexOf(TaskRules.DueField), JsonValue.Create(due));
    }

    [Fact]
    public void The_form_holds_the_title_the_list_and_the_dates_in_that_order()
    {
        var form = QuickTask.Document(Lists, null);
        Assert.Equal([ItemDocument.TitleField, QuickTask.ListField, TaskRules.StartField, TaskRules.DueField], form.Fields.Select(field => field.Title));
        Assert.Equal([FieldTypes.Text, FieldTypes.Choice, FieldTypes.Date, FieldTypes.Date], form.Fields.Select(field => field.Type));
        Assert.Equal(string.Empty, form.Title);
        Assert.Equal(Lists, form.Fields[1].Options);
    }

    /// <summary>TK-10.1: a selection is the form's Title, one line, trimmed and cut at the longest a Title gives a file name; none gives an empty one.</summary>
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("  \r\n  ", "")]
    [InlineData("  Buy milk  ", "Buy milk")]
    [InlineData("Buy milk\r\nand eggs\r\n", "Buy milk")]
    [InlineData("\n\n  Call Ann\nlater", "Call Ann")]
    [InlineData("Call\tAnn", "Call Ann")]
    [InlineData("Call‮Ann\u0007 now​", "CallAnn now")]
    [InlineData("‮\t\nReal title", "Real title")]
    [InlineData("a\vb c", "a b c")]
    [InlineData("نمی‌خواهم", "نمی‌خواهم")]
    public void A_selection_gives_its_first_line_as_the_title(string? selection, string expected)
    {
        Assert.Equal(expected, QuickTask.TitleFrom(selection));
        Assert.Equal(expected, QuickTask.Document(Lists, null, QuickTask.TitleFrom(selection)).Title);
    }

    /// <summary>
    /// TK-10.2: a taken Title is selected whole, so that typing replaces it. A window script cannot hold a selection
    /// (nothing is taken in a test run), so the call that does it is held here: the form starts in the Title with its
    /// contents selected exactly when a title was taken (FormControls.FocusFirst selects only after StartIn with it).
    /// </summary>
    [Fact]
    public void A_title_taken_from_the_selection_starts_the_form_selected_in_the_title()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxList", "TaskForm.QuickAdd.cs"));
        Assert.Contains("ItemDocument.TitleField, selectContents: quick.Title.Length > 0);", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// TK-10.2: Enter at once adds a title taken from the selection as it stands. The item form saves nothing when
    /// nothing in it changed, and the taken title is the form's own starting value, so the first form says it saves
    /// unchanged (found by tests/scripts/axList/36-add-a-task-with-the-selection.txt, 2026-12-21: Enter closed the form
    /// and added nothing), and the item form honours it; an empty title is refused before any save: the form's check,
    /// which runs before either button saves, asks the source's Refuse, whose first test is the empty title.
    /// </summary>
    [Fact]
    public void Enter_at_once_adds_the_title_taken_as_it_stands()
    {
        // The first form's own source says it, and no other form of the file.
        var load = SourceTexts.Member("src/AxList/TaskForm.QuickAdd.cs", "protected override void OnLoad(EventArgs e)");
        var first = load[load.IndexOf("OpenItemForm(new ItemFormSource(\"the new task\"", StringComparison.Ordinal)..load.IndexOf("}, ItemDocument.TitleField, selectContents:", StringComparison.Ordinal)];
        Assert.Contains("SavesUnchanged = true,", first, StringComparison.Ordinal);
        var quickAdd = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxList", "TaskForm.QuickAdd.cs"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(quickAdd, @"SavesUnchanged = true,"));

        var save = SourceTexts.Member("src/AxKit.Forms/ItemForm.Form.cs", "private void SaveItemForm(ItemFormSource source, ItemDocument? changed)");
        Assert.Contains("if (ReferenceEquals(changed, source.Document) && !source.SavesUnchanged)", save, StringComparison.Ordinal);
        Assert.True(save.IndexOf("source.Save(changed, said);", StringComparison.Ordinal) > save.IndexOf("!source.SavesUnchanged", StringComparison.Ordinal));

        // The refusal before the save: the form is shown with its check, the check asks the source's Refuse, and Add a
        // task's Refuse refuses an empty title first.
        var form = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "ItemForm.Form.cs"));
        Assert.Contains("() => SaveItemForm(source, Typed().Changed), Refused, byUser: true", form, StringComparison.Ordinal);
        Assert.Contains("if (typed.Changed is { } changed && source.Refuse(changed) is { } why)", form, StringComparison.Ordinal);
        Assert.Contains("Refuse = form => QuickTaskRefused(quick, form),", first, StringComparison.Ordinal);
        var refused = SourceTexts.Member("src/AxList/TaskForm.QuickAdd.cs", "private (string Field, string Said)? QuickTaskRefused(QuickTaskRead quick, ItemDocument form)", bodyOnly: true);
        Assert.StartsWith("    {\n        if (form.Title.Trim().Length == 0)\n        {\n            return (ItemDocument.TitleField, QuickTask.NoTitle);", refused, StringComparison.Ordinal);
    }

    /// <summary>
    /// The test-run door to a taken selection (<c>--quick-add --selection &lt;words&gt;</c>) opens only in a test run of the
    /// Test build (<c>AutomationEnvironment.TestSwitchesTaken</c>, docs/axKit/test-build.json) and only in its one exact
    /// shape; every other start takes the selection by the launch sequence. No other place names it.
    /// </summary>
    [Fact]
    public void The_selection_door_opens_only_in_a_test_run_and_in_its_one_shape()
    {
        var app = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxList", "AxListApp.cs")).ReplaceLineEndings("\n");
        Assert.Contains("if (arguments is [Dispatch.TaskQuickAdd] || (AutomationEnvironment.TestSwitchesTaken && arguments is [Dispatch.TaskQuickAdd, SelectionRequest, _]))", app, StringComparison.Ordinal);
        Assert.DoesNotContain("AutomationEnvironment.Requested", app, StringComparison.Ordinal);
        Assert.Contains("var selection = arguments is [_, _, var words] ? words : LaunchSelection.Take(back);", app, StringComparison.Ordinal);
        var code = string.Join("\n", app.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(code, @"\bSelectionRequest\b").Count);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(code, @"var words\b"));
    }

    [Fact]
    public void A_long_selection_is_cut_at_the_length_a_title_gives_a_file_name_and_never_inside_a_pair()
    {
        Assert.Equal(ItemFiles.MaxStem, QuickTask.TitleFrom(new string('a', 500)).Length);
        var paired = new string('a', ItemFiles.MaxStem - 1) + "\U0001F600" + "tail";
        Assert.Equal(new string('a', ItemFiles.MaxStem - 1), QuickTask.TitleFrom(paired));
    }

    /// <summary>
    /// TK-10.2: the Title is the launch sequence's line (LaunchText, the same for every app that starts with the
    /// selection) at the Title's own length: a character still unseen after the cleaning is written out, and the line
    /// the take gives, already made once, comes out the same.
    /// </summary>
    [Fact]
    public void The_title_is_the_launch_sequences_line_at_the_titles_length()
    {
        Assert.Equal("a\U00002039U+200D\U0000203Ab", QuickTask.TitleFrom("a\U0000200Db"));
        foreach (var selection in new[] { "  Buy milk\nand eggs", "x\U0000E000y", new string('a', 300) })
        {
            Assert.Equal(LaunchText.From(selection, ItemFiles.MaxStem), QuickTask.TitleFrom(selection));
            Assert.Equal(QuickTask.TitleFrom(selection), QuickTask.TitleFrom(LaunchText.From(selection)));
        }
    }

    /// <summary>TK-10.5: what differs by list is the second form alone; the first has the same controls for any lists.</summary>
    [Fact]
    public void The_form_is_the_same_whatever_the_lists()
    {
        var one = QuickTask.Document(["Errands"], null);
        var other = QuickTask.Document(Lists, "Work");
        Assert.Equal(one.Fields.Select(field => (field.Title, field.Type)), other.Fields.Select(field => (field.Title, field.Type)));
    }

    /// <summary>TK-10.2: the list the last task went to, by name whatever its case; the first list at the first use and when that list is gone.</summary>
    [Fact]
    public void The_list_starts_on_the_one_the_last_task_went_to()
    {
        Assert.Equal("Home", QuickTask.ListOf(QuickTask.Document(Lists, null)));
        Assert.Equal("Work", QuickTask.ListOf(QuickTask.Document(Lists, "work")));
        Assert.Equal("Home", QuickTask.ListOf(QuickTask.Document(Lists, "Gone")));
        Assert.Equal(2, QuickTask.StartList(Lists, "Work"));
        Assert.Equal(0, QuickTask.StartList(Lists, null));
    }

    /// <summary>TK-10.3: the item is the one Ctrl+N makes from the same title with the date at its end (TK-4.3c), Created and all.</summary>
    [Fact]
    public void The_item_made_is_the_one_axList_makes()
    {
        var config = ListConfig.New([.. TaskRules.DefaultTemplate, new ItemField(TaskRules.CreatedField, FieldTypes.Date, JsonValue.Create(string.Empty), [])]);
        var (item, _, refused) = QuickTask.Item(Typed("Call Sam", "2026-12-24"), "Home", config, Now);
        Assert.Null(refused);

        // What TaskForm.AddItem makes of "Call Sam 2026-12-24" typed in place.
        var words = TitleWords.Read("Call Sam 2026-12-24", config.ItemFields, DateOnly.FromDateTime(Now));
        var made = ItemChange.SetFile(TaskRules.NewItem(words.Title, config, Now), config, ItemChange.Titled(words.Values)).File;
        Assert.NotNull(made);
        Assert.Equal(made.ToText(), item!.ToText());
        Assert.Equal("2026-12-24", item.Text(TaskRules.DueField));
        Assert.Equal("2026-12-20", item.Text(TaskRules.CreatedField));
    }

    [Fact]
    public void A_task_without_dates_is_the_title_alone()
    {
        var config = ListConfig.New(TaskRules.DefaultTemplate);
        var (item, _, refused) = QuickTask.Item(Typed("  Buy milk  "), "Shopping", config, Now);
        Assert.Null(refused);
        Assert.Equal(TaskRules.NewItem("Buy milk", config, Now).ToText(), item!.ToText());
    }

    /// <summary>TK-10.2: a title is required; the form goes back to its box with the words.</summary>
    [Fact]
    public void A_task_without_a_title_is_refused()
    {
        var (item, field, refused) = QuickTask.Item(Typed("   "), "Home", ListConfig.New(TaskRules.DefaultTemplate), Now);
        Assert.Null(item);
        Assert.Equal(ItemDocument.TitleField, field);
        Assert.Equal(QuickTask.NoTitle, refused);
    }

    /// <summary>A date for a field the list does not have would be kept and shown to no one, as axKit Tools' add refuses it (TK-8.3).</summary>
    [Fact]
    public void A_date_for_a_field_the_list_lacks_is_refused()
    {
        var plain = ListConfig.New([new ItemField(TaskRules.DoneField, FieldTypes.Check, JsonValue.Create(false), [])]);
        var (item, field, refused) = QuickTask.Item(Typed("Call Sam", "2026-12-24"), "Home", plain, Now);
        Assert.Null(item);
        Assert.Equal(TaskRules.DueField, field);
        Assert.Equal(QuickTask.NoField("Home", TaskRules.DueField), refused);

        // With the date left empty, the same list takes the task.
        Assert.NotNull(QuickTask.Item(Typed("Call Sam"), "Home", plain, Now).Item);
    }

    /// <summary>A Due of a date and a time takes the day typed at its midnight, as the title's words give it (TK-4.3c).</summary>
    [Fact]
    public void A_date_into_a_field_of_a_date_and_time_is_its_midnight()
    {
        var config = ListConfig.New([new ItemField(TaskRules.DueField, FieldTypes.DateTime, JsonValue.Create(string.Empty), [])]);
        var (item, _, refused) = QuickTask.Item(Typed("Call Sam", "2026-12-24"), "Home", config, Now);
        Assert.Null(refused);
        Assert.Equal(FieldTypes.DateTimeText(new DateTime(2026, 12, 24)), item!.Text(TaskRules.DueField));
    }

    /// <summary>TK-10.2: the list remembered is kept between runs, and one that is no plain folder name is dropped as the file is read.</summary>
    [Fact]
    public void The_list_remembered_is_a_folders_name_alone()
    {
        using var temp = new TempFolder("axlist-quick");
        var path = Path.Combine(temp.Path, "axList.json");
        var settings = TaskSettings.Load(path, out _);
        Assert.Null(settings.QuickAddList);
        Assert.True(settings.Change(path, changed => ((TaskSettings)changed).QuickAddList = "Work"));
        Assert.Equal("Work", TaskSettings.Load(path, out _).QuickAddList);

        foreach (var bad in new[] { "..", "Work\\\\Old", "C:\\\\Else", " " })
        {
            File.WriteAllText(path, "{ \"quickAddList\": \"" + bad + "\" }");
            Assert.Null(TaskSettings.Load(path, out _).QuickAddList);
        }
    }
}

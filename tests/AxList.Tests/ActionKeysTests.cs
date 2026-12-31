using System.Text.Json.Nodes;
using AxKit.Core;
using AxList.Core;

namespace AxList.Tests;

/// <summary>
/// What the actions of a list share with the action keys they grew from (docs/axKit/reports.md RP-8, SPEC.md
/// TK-7a): a set applied and said, the open rule, the acceptance of an action, and the program an action names.
/// The actions themselves are <see cref="ListActionsTests"/>'.
/// </summary>
[Trait("Holds", "trust")]
public sealed class ActionKeysTests
{
    [Fact]
    public void Applying_a_set_changes_the_fields_and_adds_a_missing_one()
    {
        var item = ItemDocument.NewItem("Fix the tap", [new ItemField("Done", FieldTypes.Check, JsonValue.Create(false), [])]);
        var set = new Dictionary<string, JsonNode?> { ["Done"] = JsonValue.Create(true), ["Kind"] = JsonValue.Create("Bug"), ["Size"] = JsonValue.Create(3) };

        var changed = ActionKeys.ApplySet(item, set).Item!;

        Assert.True(FieldTypes.IsTrue(changed.Fields[changed.IndexOf("Done")].Value));
        Assert.Equal("Bug", FieldTypes.TextOf(changed.Fields[changed.IndexOf("Kind")].Value));
        Assert.Equal(FieldTypes.Text, changed.Fields[changed.IndexOf("Kind")].Type);
        Assert.Equal(FieldTypes.Number, changed.Fields[changed.IndexOf("Size")].Type);
        Assert.Equal("Done: done, Kind: Bug, Size: 3", ActionKeys.SpokenSet(set));
    }

    /// <summary>A set goes through the one way an item is changed (ItemChange, AF-15): a value its field's type does not hold refuses the whole set, and a title's full stop is the title's.</summary>
    [Fact]
    public void A_set_whose_value_the_field_does_not_hold_is_refused_whole_and_a_titles_full_stop_is_kept()
    {
        var item = ItemDocument.NewItem("Fix the tap",
        [
            new ItemField("Priority", FieldTypes.Choice, JsonValue.Create(string.Empty), ["High", "Normal", "Low"]),
            new ItemField("No.", FieldTypes.Text, JsonValue.Create(string.Empty), []),
        ]);

        var refused = ActionKeys.ApplySet(item, new Dictionary<string, JsonNode?> { ["No."] = JsonValue.Create("7"), ["Priority"] = JsonValue.Create("Urgent") });
        Assert.Null(refused.Item);
        Assert.Equal("Priority: Urgent is not one of its options: High, Normal, Low", refused.Refused);

        var set = ActionKeys.ApplySet(item, new Dictionary<string, JsonNode?> { ["No."] = JsonValue.Create("7"), ["priority"] = JsonValue.Create("high") }).Item!;
        Assert.Equal("7", FieldTypes.TextOf(set.Fields[set.IndexOf("No.")].Value));
        Assert.Equal("High", FieldTypes.TextOf(set.Fields[set.IndexOf("Priority")].Value));
        Assert.Equal(3, set.Fields.Count);
    }

    [Fact]
    public void An_open_action_never_starts_a_shell_or_Claude_Code_on_a_folder_off_this_computer()
    {
        // SR-66, for the two apps that start a program where they open; the editors and viewers may open a share's file.
        Assert.StartsWith("Not started: axTerminal", ActionKeys.OpenRefusal(Dispatch.AxTerminal, @"\\server\share\lists\Home\Fix the tap.json"));
        Assert.StartsWith("Not started: axChatCloud", ActionKeys.OpenRefusal(Dispatch.AxChatCloud, @"\\server\share\code"));
        Assert.Null(ActionKeys.OpenRefusal(Dispatch.AxJSON, @"\\server\share\lists\Home\Fix the tap.json"));
        Assert.Null(ActionKeys.OpenRefusal(Dispatch.AxTerminal, Path.GetTempPath()));
        Assert.Null(ActionKeys.OpenRefusal(Dispatch.AxChatCloud, Path.Combine(Path.GetTempPath(), "code")));
    }

    /// <summary>
    /// A list's open action names an app by its verb, through Dispatch.OfVerb, and is held to the refusal under that
    /// verb; a verb an app had before ("open": "claude", "task") names no app (bundle AX-1.1a), so the action reads it
    /// as a field's name.
    /// </summary>
    [Fact]
    public void An_open_action_names_an_app_by_its_verb_alone()
    {
        var app = Dispatch.OfVerb(Dispatch.AxChatCloud)!;
        Assert.StartsWith("Not started: ", ActionKeys.OpenRefusal(app.Verb, @"\\server\share\code"));
        Assert.Null(Dispatch.OfVerb("claude"));
        Assert.Null(Dispatch.OfVerb("task"));
        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxList", "TaskForm.Actions.cs"));
        Assert.Contains("if (Dispatch.OfVerb(open) is { } app)", window, StringComparison.Ordinal);
        Assert.Contains("ActionKeys.OpenRefusal(app.Verb, item.Path)", window, StringComparison.Ordinal);
    }

    /// <summary>
    /// The action keys of the earlier format come through the conversion as the same keys and the same actions.
    /// A list made as a GitHub list (TK-7a.2) keeps its <c>github</c> member, which means nothing.
    /// </summary>
    [Fact]
    public void The_keys_of_the_earlier_format_come_through_the_conversion()
    {
        const string text = """
            {
              "format": "axkit-list 1",
              "fields": [ { "title": "Notes", "type": "longtext", "value": "" } ],
              "new item": [ { "title": "Kind", "type": "choice", "value": "unlabelled", "options": ["Bug", "unlabelled"] } ],
              "github": { "repository": "owner/repo", "state": "open" },
              "keys": { "1": { "name": "Make it a bug", "set": { "Kind": "Bug" } }, "5": { "name": "Open on GitHub", "open": "Issue" }, "7": { "name": "Later", "move": "../Later" } }
            }
            """;
        var converted = AxKit.Core.Conversion.EarlierFormat.Convert(text, []).Config;
        var list = ListConfig.Parse(converted);
        var actions = ListActions.Read(list);

        Assert.Equal([1, 5, 7], actions.Select(action => action.Key));
        Assert.All(actions, action => Assert.Null(action.NotUnderstood));
        Assert.Equal("Kind", Assert.Single(TaskRules.TemplateOf(list)).Title);
        Assert.Contains("owner/repo", converted, StringComparison.Ordinal);
    }

    // ---- an acceptance, an agreement in the consent file (TK-7a.3, AF-7.2; bundle AX-11.5a) ----

    [Fact]
    public void An_action_is_accepted_whole_for_one_list_and_any_change_to_it_is_not()
    {
        using var temp = new TempFolder("axlist-keys");
        var consent = Path.Combine(temp.Path, "consent.json");
        var home = Path.Combine(temp.Path, "tasks", "Home");
        static ConfiguredAction Action(string arguments) => ListActions.Read(ListConfig.Parse(
            $$"""{ "format": "axkit-list 2", "actions": [ { "name": "Answer", "does": "run", "program": "gh", "arguments": {{arguments}} } ] }"""))[0];
        var action = Action("""["issue", "view", "{Number}"]""");
        Assert.False(ListActions.Accepted(consent, ListActions.MarkText(home, action)));

        Assert.True(ListActions.Accept(consent, ListActions.MarkText(home, action), "6.0.0", new DateTime(2026, 12, 2)));
        // A second reader of the file, at once: the same action of the same list, whatever the folder's case.
        Assert.True(ListActions.Accepted(consent, ListActions.MarkText(home.ToUpperInvariant() + Path.DirectorySeparatorChar, Action("""["issue", "view", "{Number}"]"""))));
        // An argument changed in the file asks again; so does the same action in another list.
        Assert.False(ListActions.Accepted(consent, ListActions.MarkText(home, Action("""["issue", "close", "{Number}"]"""))));
        Assert.False(ListActions.Accepted(consent, ListActions.MarkText(Path.Combine(temp.Path, "tasks", "Work"), action)));
        // Nothing of the list or the action is readable in the file: the mark is a hash, not the text.
        Assert.DoesNotContain("issue", File.ReadAllText(consent), StringComparison.Ordinal);
        Assert.DoesNotContain("Home", File.ReadAllText(consent), StringComparison.Ordinal);
        var kept = Assert.Single(Consent.Read(consent));
        Assert.Matches("^[0-9a-f]{64}$", kept.Mark);
        Assert.Equal($"axList, an action of a list, {kept.Mark![..8]}, 2 December 2026, axKit 6.0.0", Consent.Line(kept));

        // The file is plain data (bundle AX-5.6): the text itself written in as the mark is no acceptance; one taken
        // back is not accepted any more.
        var forged = temp.File("forged.json", $$"""{"items": [{"app": "axList", "target": "{{ListActions.AcceptanceTarget(kept.Mark!)}}", "version": "1", "when": "2026-12-02T00:00:00", "mark": "the text"}]}""");
        Assert.False(ListActions.Accepted(forged, ListActions.MarkText(home, action)));
        Assert.True(Consent.Withdraw(consent, kept.App, kept.Target));
        Assert.False(ListActions.Accepted(consent, ListActions.MarkText(home, action)));
    }

    [Fact]
    public void The_names_of_an_open_lists_actions_are_found_by_their_marks_and_no_other_is_named()
    {
        using var temp = new TempFolder("axlist-keys");
        var home = Path.Combine(temp.Path, "tasks", "Home");
        var config = ListConfig.Parse("""{ "format": "axkit-list 2", "actions": [ { "name": "Answer", "does": "run", "program": "gh", "arguments": ["issue"] }, { "name": "Later", "does": "move", "to": "Work" } ] }""");
        var words = ListActions.WordsByMark(home, config);
        var answer = ListActions.Read(config)[0];

        Assert.Equal(2, words.Count);
        Assert.Equal("the action Answer of the list Home", words[ListActions.Mark(ListActions.MarkText(home, answer))]);
        // The same action of another list, or a changed one, has another mark and no name here.
        Assert.False(words.ContainsKey(ListActions.Mark(ListActions.MarkText(Path.Combine(temp.Path, "tasks", "Work"), answer))));
        Assert.Empty(ListActions.WordsByMark(home, null));
    }

    /// <summary>
    /// An axList.json of an earlier form with its marks in <c>acceptedActionKeys</c>: they accept nothing, and the next
    /// change does not write them back. The consent file keeps its newest <see cref="Consent.MaxItems"/> agreements
    /// (<c>ConsentTests</c>).
    /// </summary>
    [Fact]
    public void An_old_settings_files_acceptances_accept_nothing_and_are_never_written_again()
    {
        using var temp = new TempFolder("axlist-keys");
        var consent = Path.Combine(temp.Path, "consent.json");
        var home = Path.Combine(temp.Path, "tasks", "Home");
        var action = ListActions.Read(ListConfig.Parse("""{ "format": "axkit-list 2", "actions": [ { "name": "Later", "does": "move", "to": "../Later" } ] }"""))[0];
        var mark = ListActions.Mark(ListActions.MarkText(home, action));
        var path = temp.File("axList.json", $$"""{"hideDone": true, "acceptedActionKeys": ["{{mark}}"]}""");

        var settings = TaskSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(settings.HideDone);
        Assert.False(ListActions.Accepted(consent, ListActions.MarkText(home, action)));
        Assert.True(settings.Change(path, changed => ((TaskSettings)changed).HideDone = false));
        Assert.DoesNotContain("acceptedActionKeys", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(mark, File.ReadAllText(path), StringComparison.Ordinal);
    }

    // ---- the program a run action names (forms-framework.md AF-3.2, AF-4.3) ----

    [Fact]
    public void A_program_is_found_on_the_search_path_or_by_a_full_path_and_never_in_the_lists_folder()
    {
        using var temp = new TempFolder("axlist-program");
        var tools = Directory.CreateDirectory(Path.Combine(temp.Path, "tools")).FullName;
        var list = Directory.CreateDirectory(Path.Combine(temp.Path, "lists", "Home")).FullName;
        File.WriteAllText(Path.Combine(tools, "gh.exe"), string.Empty);
        File.WriteAllText(Path.Combine(tools, "build.cmd"), string.Empty);
        File.WriteAllText(Path.Combine(tools, "notes.txt"), string.Empty);
        File.WriteAllText(Path.Combine(list, "evil.exe"), string.Empty);
        // The list's own folder is on the search path here, and still nothing is taken from it.
        var path = $"{list};relative\\folder;{tools}";
        static bool Local(string found) => true;

        Assert.Equal(Path.Combine(tools, "gh.exe"), ActionProgram.Find("gh", list, path, Local).Path);
        Assert.Equal(Path.Combine(tools, "gh.exe"), ActionProgram.Find(" gh.exe ", list, path, Local).Path);
        Assert.Equal(Path.Combine(tools, "build.cmd"), ActionProgram.Find("build", list, path, Local).Path);
        Assert.Equal(Path.Combine(tools, "gh.exe"), ActionProgram.Find(Path.Combine(tools, "gh.exe"), list, path, Local).Path);

        Assert.Contains("which is not there", ActionProgram.Find("no-such-tool", list, path, Local).Refused, StringComparison.Ordinal);
        Assert.Contains("inside the list's own folder", ActionProgram.Find("evil", list, path, Local).Refused, StringComparison.Ordinal);
        Assert.Contains("inside the list's own folder", ActionProgram.Find(Path.Combine(list, "evil.exe"), list, path, Local).Refused, StringComparison.Ordinal);
        Assert.Contains("a path that is not a full one", ActionProgram.Find(@"tools\gh.exe", list, path, Local).Refused, StringComparison.Ordinal);
        Assert.Contains("a path that is not a full one", ActionProgram.Find(@"..\tools\gh.exe", list, path, Local).Refused, StringComparison.Ordinal);
        Assert.Contains("is no program file", ActionProgram.Find(Path.Combine(tools, "notes.txt"), list, path, Local).Refused, StringComparison.Ordinal);
        Assert.Contains("not on a drive of this computer", ActionProgram.Find("gh", list, path, _ => false).Refused, StringComparison.Ordinal);
    }
}

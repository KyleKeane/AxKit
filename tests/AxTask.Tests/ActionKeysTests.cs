using System.Text.Json.Nodes;
using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

/// <summary>
/// What the actions of a list share with the action keys they grew from (docs/axKit/reports.md RP-8, SPEC.md
/// TK-7a): a set applied and said, the open rule, the acceptance of an action, and the program an action names.
/// The actions themselves are <see cref="ListActionsTests"/>'.
/// </summary>
public sealed class ActionKeysTests
{
    [Fact]
    public void Applying_a_set_changes_the_fields_and_adds_a_missing_one()
    {
        var item = ItemDocument.NewItem("Fix the tap", [new ItemField("Done", FieldTypes.Check, JsonValue.Create(false), [])]);
        var set = new Dictionary<string, JsonNode?> { ["Done"] = JsonValue.Create(true), ["Kind"] = JsonValue.Create("Bug"), ["Size"] = JsonValue.Create(3) };

        var changed = ActionKeys.ApplySet(item, set);

        Assert.True(FieldTypes.IsTrue(changed.Fields[changed.IndexOf("Done")].Value));
        Assert.Equal("Bug", FieldTypes.TextOf(changed.Fields[changed.IndexOf("Kind")].Value));
        Assert.Equal(FieldTypes.Text, changed.Fields[changed.IndexOf("Kind")].Type);
        Assert.Equal(FieldTypes.Number, changed.Fields[changed.IndexOf("Size")].Type);
        Assert.Equal("Done: done, Kind: Bug, Size: 3", ActionKeys.SpokenSet(set));
    }

    [Fact]
    public void An_open_action_never_starts_a_shell_or_Claude_Code_on_a_folder_off_this_computer()
    {
        // S-5's rule for the two apps that start a program where they open; the editors and viewers may open a share's file.
        Assert.StartsWith("Not started: axTerminal", ActionKeys.OpenRefusal(Dispatch.AxTerminal, @"\\server\share\lists\Home\Fix the tap.json"));
        Assert.StartsWith("Not started: axClaude", ActionKeys.OpenRefusal(Dispatch.AxClaude, @"\\server\share\code"));
        Assert.Null(ActionKeys.OpenRefusal(Dispatch.AxJSON, @"\\server\share\lists\Home\Fix the tap.json"));
        Assert.Null(ActionKeys.OpenRefusal(Dispatch.AxTerminal, Path.GetTempPath()));
        Assert.Null(ActionKeys.OpenRefusal(Dispatch.AxClaude, Path.Combine(Path.GetTempPath(), "code")));
    }

    /// <summary>
    /// The action keys of the earlier format come through the conversion as the same keys and the same actions.
    /// A list made as a GitHub list before 2026-11-14 (TK-7a.2) keeps its <c>github</c> member, which means nothing.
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

    // ---- an acceptance is kept as a mark (TK-7a.3, AF-7.2) ----

    [Fact]
    public void An_action_is_accepted_whole_for_one_list_and_any_change_to_it_is_not()
    {
        using var temp = new TempFolder("axtask-keys");
        var path = Path.Combine(temp.Path, "axTask.json");
        var home = Path.Combine(temp.Path, "tasks", "Home");
        static ConfiguredAction Action(string arguments) => ListActions.Read(ListConfig.Parse(
            $$"""{ "format": "axkit-list 2", "actions": [ { "name": "Answer", "does": "run", "program": "gh", "arguments": {{arguments}} } ] }"""))[0];
        var action = Action("""["issue", "view", "{Number}"]""");
        var settings = TaskSettings.Load(path, out _);
        Assert.False(settings.AcceptsAction(ListActions.MarkText(home, action)));

        Assert.True(settings.AcceptAction(ListActions.MarkText(home, action)));
        Assert.False(settings.AcceptAction(ListActions.MarkText(home, action)));
        Assert.True(settings.Change(path, changed => ((TaskSettings)changed).AcceptAction(ListActions.MarkText(home, action))));
        var back = TaskSettings.Load(path, out _);
        Assert.True(back.AcceptsAction(ListActions.MarkText(home.ToUpperInvariant() + Path.DirectorySeparatorChar, Action("""["issue", "view", "{Number}"]"""))));
        // An argument changed in the file asks again; so does the same action in another list.
        Assert.False(back.AcceptsAction(ListActions.MarkText(home, Action("""["issue", "close", "{Number}"]"""))));
        Assert.False(back.AcceptsAction(ListActions.MarkText(Path.Combine(temp.Path, "tasks", "Work"), action)));
        // Nothing of the list or the action is readable in the settings: the mark is a hash, not the text.
        Assert.DoesNotContain("issue", File.ReadAllText(path), StringComparison.Ordinal);
        Assert.DoesNotContain("Home", File.ReadAllText(path), StringComparison.Ordinal);
        Assert.Matches("^[0-9a-f]{64}$", Assert.Single(back.AcceptedActionKeys));

        // The file is plain data (bundle AX-5.6): the same file read elsewhere holds the same acceptance, and the
        // text itself written into the list by hand is no mark.
        var otherPath = Path.Combine(temp.Path, "other.json");
        File.Copy(path, otherPath);
        Assert.True(TaskSettings.Load(otherPath, out _).AcceptsAction(ListActions.MarkText(home, action)));
        var fresh = new TaskSettings();
        fresh.AcceptedActionKeys.Add(ListActions.MarkText(home, action));
        Assert.False(fresh.AcceptsAction(ListActions.MarkText(home, action)));
    }

    [Fact]
    public void The_acceptances_are_kept_to_a_limit_the_oldest_going_first()
    {
        var settings = new TaskSettings();
        Assert.True(settings.AcceptAction("the first action"));
        settings.AcceptedActionKeys.AddRange(Enumerable.Range(0, TaskSettings.MaxAcceptedActionKeys - 1).Select(i => "mark " + i));
        Assert.True(settings.AcceptsAction("the first action"));
        Assert.True(settings.AcceptAction("the newest action"));
        Assert.Equal(TaskSettings.MaxAcceptedActionKeys, settings.AcceptedActionKeys.Count);
        Assert.False(settings.AcceptsAction("the first action"));
        Assert.True(settings.AcceptsAction("the newest action"));
    }

    // ---- the program a run action names (forms-framework.md AF-3.2, AF-4.3) ----

    [Fact]
    public void A_program_is_found_on_the_search_path_or_by_a_full_path_and_never_in_the_lists_folder()
    {
        using var temp = new TempFolder("axtask-program");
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

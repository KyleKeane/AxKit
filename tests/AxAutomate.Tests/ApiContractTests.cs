using AxAutomate.Core;
using AxKit.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The API as a contract (ApiContract, docs/axKit/app-kit.md AK-2.7): the rules on small inventories, the file's format,
/// and the repository's inventory held to <c>docs/axKit/api.json</c>: every row has exactly one contract line, every field
/// of it is from its closed list, every row withheld from a door names a reason of that door's list, and every exception
/// names a row and differs from its default.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class ApiContractTests
{
    private static ListedCommand Row(string label, string menu, string mark, bool ai = true, bool keyOnly = false, string key = "",
        string text = "", string withheld = "", string keyKind = "", bool choice = false, bool moves = false) =>
        new(label, menu, key, [], string.Empty, mark, null, keyOnly, ai, string.Empty, text, withheld, keyKind, choice, moves);

    private static ApiFile Api(params ApiException[] exceptions)
    {
        var file = ApiContract.Read(File.ReadAllText(Path.Combine(Root(), "docs", "axKit", "api.json")));
        return file with { Exceptions = exceptions };
    }

    private static ContractLine One(ListedCommand row, ApiFile api, string app = "axDown") =>
        Assert.Single(ApiContract.Lines([new InventoryApp(app, [row])], api));

    [Fact]
    public void A_row_takes_its_text_a_choice_or_none()
    {
        Assert.Equal("none", ApiContract.TakesOf(Row("Bold", "Actions", "change")));
        Assert.Equal("path", ApiContract.TakesOf(Row("Go to folder", "Navigation", "open", text: "path")));
        Assert.Equal("free", ApiContract.TakesOf(Row("Find", "Navigation", "read", text: "free")));
        Assert.Equal("choice", ApiContract.TakesOf(Row("Word wrap", "Options", "change", ai: false, withheld: "setting", choice: true)));
    }

    [Fact]
    public void A_row_gives_by_the_code_first_then_by_its_mark_then_by_its_exception()
    {
        var api = Api();
        Assert.Equal("setting", One(Row("Word wrap", "Options", "change", ai: false, withheld: "setting", choice: true), api).Gives);
        Assert.Equal("setting", One(Row("Start with Windows", "Options", "act", ai: false, withheld: "setting", choice: true), api).Gives);
        Assert.Equal("place", One(Row("Next pane", string.Empty, "read", ai: false, keyOnly: true, key: "f6", withheld: "keyAlone", keyKind: "moves"), api).Gives);
        Assert.Equal("words", One(Row("Say the row", string.Empty, "read", ai: false, keyOnly: true, key: "f9", withheld: "keyAlone", keyKind: "reads"), api).Gives);
        Assert.Equal("state", One(Row("Remove", string.Empty, "change", ai: false, keyOnly: true, key: "delete", withheld: "keyAlone", keyKind: "acts"), api).Gives);
        Assert.Equal("words", One(Row("Say the status", "Help", "read"), api).Gives);
        Assert.Equal("place", One(Row("Open", "Session", "open"), api).Gives);
        Assert.Equal("state", One(Row("Bold", "Actions", "change"), api).Gives);
        Assert.Equal("words", One(Row("Delete", "Context", "act"), api).Gives);

        // A menu row that moves the caret gives the place, as the same move by a key alone does, whatever its mark says.
        Assert.Equal("place", One(Row("Go to line", "Navigation", "read", text: "free", moves: true), api).Gives);
        Assert.Equal("place", One(Row("Heading", "Navigation, Next", "read", key: "ctrl+h", moves: true), api).Gives);
        Assert.Equal("words", One(Row("Heading", "Navigation, Next", "read", key: "ctrl+h"), api).Gives);

        var excepted = Api(new ApiException("Play, pause or resume, Actions", ["axMedia"], "state", "changes the playback"));
        Assert.Equal("state", One(Row("&Play, pause or resume", "Actions", "open"), excepted, "axMedia").Gives);
        Assert.Equal("place", One(Row("Play, pause or resume", "Actions", "open"), excepted, "axCalc").Gives);
    }

    [Fact]
    public void A_row_is_reached_through_each_door_or_names_that_door_s_reason()
    {
        var api = Api();
        var plain = One(Row("Bold", "Actions", "change", key: "ctrl+b"), api);
        Assert.Equal(["menu", "key", "palette", "tools"], plain.Doors);
        Assert.Equal([new DoorWithheld("commandLine", "notBuilt")], plain.NotThrough);

        var setting = One(Row("Font", "Options, Text", "change", ai: false, withheld: "setting"), api);
        Assert.Equal(["menu", "palette"], setting.Doors);
        Assert.Equal([new DoorWithheld("key", "noKey"), new DoorWithheld("tools", "setting"), new DoorWithheld("commandLine", "setting")], setting.NotThrough);

        var alone = One(Row("Next pane", string.Empty, "read", ai: false, keyOnly: true, key: "f6", withheld: "keyAlone", keyKind: "moves"), api);
        Assert.Equal(["key"], alone.Doors);
        Assert.Equal(
            [new DoorWithheld("menu", "keyAlone"), new DoorWithheld("palette", "keyAlone"), new DoorWithheld("tools", "keyAlone"), new DoorWithheld("commandLine", "keyAlone")],
            alone.NotThrough);

        // A key the menu shows only as text is a key all the same (Alt+F4, the editor's Cut).
        var shown = One(new ListedCommand("Exit", "Session", string.Empty, [], "Alt+F4", "act", null, false, true, string.Empty), api);
        Assert.Contains("key", shown.Doors);
    }

    [Fact]
    public void An_exception_that_names_no_row_or_equals_its_default_is_a_problem()
    {
        IReadOnlyList<InventoryApp> apps = [new("axDown", [Row("Go to line", "Navigation", "read", text: "free"), Row("Bold", "Actions", "change")])];
        var api = Api(
            new ApiException("Go to line, Navigation", ["axDown", "axJSON"], "place", "moves the caret"),
            new ApiException("Bold, Actions", ["axDown"], "state", "the same as its mark's"),
            new ApiException("Gone, Actions", ["axDown"], "words", " "));
        var problems = ApiContract.Problems(apps, api);
        Assert.Contains(problems, line => line.StartsWith("docs/axKit/api.json: the exception Go to line, Navigation names no command of axJSON", StringComparison.Ordinal));
        Assert.Contains(problems, line => line.StartsWith("docs/axKit/api.json: the exception Bold, Actions gives state in axDown, which is its default there", StringComparison.Ordinal));
        Assert.Contains(problems, line => line.StartsWith("docs/axKit/api.json: the exception Gone, Actions names no command of axDown", StringComparison.Ordinal));
        Assert.Contains("docs/axKit/api.json: the exception Gone, Actions has no reason", problems);
        Assert.Equal(4, problems.Count);
    }

    [Fact]
    public void A_row_outside_the_closed_lists_or_withheld_without_a_reason_is_a_problem()
    {
        IReadOnlyList<InventoryApp> apps =
        [
            new("axDown",
            [
                Row("Odd", "Actions", "maybe"),
                Row("Paste", "Actions", "change", ai: false),
                Row("Shown", "Actions", "read", ai: false, withheld: "because"),
                Row("Both", "Options", "change", ai: false, withheld: "setting", text: "free", choice: true),
                Row("Jump", string.Empty, "read", ai: false, keyOnly: true, key: "f2", withheld: "keyAlone", keyKind: "jumps"),
                Row("Down", string.Empty, "read", ai: false, keyOnly: true, key: "down", withheld: "keyAlone", keyKind: "moves", moves: true),
                Row("Wrap", "Options", "change", ai: false, withheld: "setting", choice: true, moves: true),
            ]),
        ];
        var problems = ApiContract.Problems(apps, Api());
        Assert.Contains("axDown: Odd, Actions is marked \"maybe\", which is none of read, open, change, act", problems);
        Assert.Contains(problems, line => line.StartsWith("axDown: Paste, Actions is not reached through tools and gives no reason", StringComparison.Ordinal));
        Assert.Contains(problems, line => line.StartsWith("axDown: Paste, Actions is not reached through commandLine and gives no reason", StringComparison.Ordinal));
        Assert.Contains("axDown: Shown, Actions is withheld for \"because\", which is no WithheldReason", problems);
        Assert.Contains("axDown: Shown, Actions is not reached through tools for \"because\", which is none of that door's reasons", problems);
        Assert.Contains("axDown: Both, Options is a choice and takes a text: one input kind a command", problems);
        Assert.Contains("axDown: Jump has the key's kind \"jumps\", which is none of moves, reads, acts", problems);
        Assert.Contains("axDown: Down moves and is a key alone, whose kind says what it does: moves is a menu row's", problems);
        Assert.Contains("axDown: Wrap, Options moves and is a choice, which gives a setting: moves is a menu row's", problems);
    }

    [Fact]
    public void A_file_without_the_closed_lists_it_owes_is_a_problem()
    {
        var api = Api();
        var tools = api.Doors.Single(door => door.Id == "tools");
        var broken = api with
        {
            Takes = [.. api.Takes.Where(kind => kind.Id != "choice")],
            Doors = [.. api.Doors.Select(door => door.Id == "tools" ? door with { Reasons = [.. tools.Reasons.Where(reason => reason != "secret")] } : door)],
            GivesByMark = [.. api.GivesByMark.Where(rule => rule.Mark != "act")],
        };
        var problems = ApiContract.Problems([], broken);
        Assert.Contains(problems, line => line.StartsWith("docs/axKit/api.json: the takes are none, path, name, free;", StringComparison.Ordinal));
        Assert.Contains("docs/axKit/api.json: the door tools is an outside caller's, under the window's lock, and lacks the reasons of WithheldReason secret", problems);
        Assert.Contains("docs/axKit/api.json: the mark act has not one result of the gives with its meaning in givesByMark", problems);
        Assert.Equal(3, problems.Count);
    }

    [Fact]
    public void The_file_is_read_and_its_format_held()
    {
        Assert.Throws<FormatException>(() => ApiContract.Read("""{"format": "other"}"""));
        Assert.Throws<FormatException>(() => ApiContract.Read("""{"format": "axkit-api 1", "format": "axkit-api 1"}"""));
        Assert.Throws<FormatException>(() => ApiContract.Read("""{"format": "axkit-api 1", "takes": []}"""));
        var api = Api();
        Assert.Equal(ApiContract.DoorIds, api.Doors.Select(door => door.Id));
        Assert.False(api.Doors.Single(door => door.Id == "commandLine").Built);
        Assert.True(api.Doors.Single(door => door.Id == "tools").Outside);
    }

    [Fact]
    public void Every_command_of_the_inventory_has_exactly_one_contract_line_of_the_closed_lists()
    {
        var root = Root();
        var apps = CommandInventory.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "window-commands.json")));
        var api = ApiContract.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "api.json")));
        var problems = ApiContract.Problems(apps, api);
        Assert.True(problems.Count == 0, "docs/axKit/api.json and the command inventory disagree:\n" + string.Join("\n", problems));

        var lines = ApiContract.Lines(apps, api);
        Assert.True(apps.Count >= Dispatch.Apps.Count, "the inventory holds every app");
        Assert.Equal(apps.Sum(app => app.Commands.Count), lines.Count);
        var takes = api.Takes.Select(kind => kind.Id).ToList();
        var gives = api.Gives.Select(kind => kind.Id).ToList();
        foreach (var line in lines)
        {
            var named = $"{line.App}: {line.Command}";
            Assert.True(takes.Contains(line.Takes), $"{named} takes {line.Takes}");
            Assert.True(gives.Contains(line.Gives), $"{named} gives {line.Gives}");
            Assert.True(ApiContract.Marks.Contains(line.Mark), $"{named} is marked {line.Mark}");
            Assert.Equal(ApiContract.DoorIds, ApiContract.DoorIds.Where(door => line.Doors.Contains(door) || line.NotThrough.Any(not => not.Door == door)));
            Assert.Equal(ApiContract.DoorIds.Count, line.Doors.Count + line.NotThrough.Count);
            foreach (var not in line.NotThrough)
            {
                Assert.True(api.Doors.Single(door => door.Id == not.Door).Reasons.Contains(not.Reason), $"{named} is not through {not.Door} for {not.Reason}");
            }
        }

        // The command line is not built: nothing is reached through it.
        Assert.DoesNotContain(lines, line => line.Doors.Contains("commandLine"));
        // Every outside caller is under the one lock of the window: what is withheld from axKit Tools is withheld from the
        // command line for the same reason; the Options menu whole among it, as a setting where no item says more
        // (docs/axKit/app-kit.md AK-2.6; axTask's Approval passphrase is withheld as an approval).
        foreach (var line in lines)
        {
            var tools = line.NotThrough.SingleOrDefault(not => not.Door == "tools");
            if (tools is not null)
            {
                Assert.Contains(new DoorWithheld("commandLine", tools.Reason), line.NotThrough);
            }
        }

        var options = lines.Where(line => line.Menu == "Options" || line.Menu.StartsWith("Options, ", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(options);
        foreach (var line in options)
        {
            var reason = OwnReasonUnderOptions.TryGetValue($"{line.App}: {line.Command}", out var own) ? own : "setting";
            Assert.True(line.NotThrough.Contains(new DoorWithheld("tools", reason)), $"{line.App}: {line.Command} is withheld from axKit Tools as {reason}");
        }
    }

    /// <summary>The items under Options withheld for a reason of their own, which the item states over its menu's (CommandPalette.WithheldWhy).</summary>
    private static readonly Dictionary<string, string> OwnReasonUnderOptions = new(StringComparer.Ordinal)
    {
        ["axTask: Approval passphrase, Options"] = "approval",
    };

    private static string Root()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AxKit.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("No repository above the tests.");
        }

        return root;
    }
}

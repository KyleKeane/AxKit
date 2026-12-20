using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/families.ps1</c> add and set (it hands them to <c>tools/families-write.ps1</c>), on a small
/// <c>families.json</c> of the test's own: one kind's entry is written as text with every other byte kept, what the file's
/// checks refuse is refused first, and the lines of the code the change needs are named and never edited.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class FamiliesScriptTests
{
    private const string Edge =
        "        {\r\n          \"id\": \"edge\",\r\n          \"when\": \"Nothing further.\",\r\n          \"starts\": [\"key\", \"menu\"],\r\n"
        + "          \"sounds\": [\"Edge\"],\r\n          \"words\": \"None.\",\r\n          \"apps\": \"Every list.\"\r\n        }";

    private const string Nothing =
        "        {\r\n          \"id\": \"nothing-found\",\r\n          \"when\": \"Nothing there.\",\r\n          \"starts\": [\"key\"],\r\n"
        + "          \"sounds\": [\"Nothing\", \"Edge\"],\r\n          \"words\": \"Sometimes none.\",\r\n          \"apps\": \"Every window.\",\r\n"
        + "          \"heardWhen\": {\r\n            \"Nothing\": \"A letter.\",\r\n            \"Edge\": \"A name.\"\r\n          }\r\n        }";

    private const string Done =
        "        {\r\n          \"id\": \"done\",\r\n          \"when\": \"It is done.\",\r\n          \"starts\": [\"menu\"],\r\n"
        + "          \"sounds\": [],\r\n          \"words\": \"Said.\",\r\n          \"apps\": \"All.\"\r\n        }";

    private static string Document(params string[] members) =>
        "{\r\n  \"actions\": [\r\n    {\r\n      \"id\": \"hands\",\r\n      \"members\": [\r\n        { \"id\": \"key\" },\r\n        { \"id\": \"menu\" }\r\n      ]\r\n    }\r\n  ],\r\n"
        + "  \"sounds\": [\r\n    {\r\n      \"id\": \"ticks\",\r\n      \"members\": [\r\n        { \"id\": \"Edge\" },\r\n        { \"id\": \"Nothing\" }\r\n      ]\r\n    }\r\n  ],\r\n"
        + "  \"events\": [\r\n    {\r\n      \"id\": \"result\",\r\n      \"members\": [\r\n" + members[0] + ",\r\n" + members[1] + "\r\n      ]\r\n    },\r\n"
        + "    {\r\n      \"id\": \"other\",\r\n      \"members\": [\r\n" + members[2] + "\r\n      ]\r\n    }\r\n  ]\r\n}\r\n";

    private static TempFolder Repository()
    {
        var repository = TrackingScriptRun.Repository("families-script", "families.ps1", "families-write.ps1");
        repository.File("docs/axKit/families.json", Document(Edge, Nothing, Done));
        return repository;
    }

    private const string Late =
        "        {\r\n          \"id\": \"edge-late\",\r\n          \"when\": \"Late.\",\r\n          \"starts\": [\"key\", \"menu\"],\r\n"
        + "          \"sounds\": [\"Edge\"],\r\n          \"words\": \"Said \\\"late\\\".\",\r\n          \"apps\": \"All.\"\r\n        }";

    [Fact]
    public void Add_puts_the_entry_after_the_kind_named_and_names_the_code_lines_the_kind_needs()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "families.ps1", "add", "-Kind", "edge-late", "-After", "edge", "-When", "Late.",
            "-Starts", "key,menu", "-Sounds", "Edge", "-Words", "Said \"late\".", "-Apps", "All.");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
            [
                "families: added 'edge-late' to the family result, after 'edge' (4 kinds).",
                "families: still to do: AxKit.Core/Events/EventKind.cs, add the value 'EdgeLate,' with its summary right after 'Edge,' (the enumeration follows the file's order).",
                "families: still to do: AxKit.Core/Events/EventPresenter.cs, in Given(), add the row 'EventKind.EdgeLate => [EventSound.Edge],'.",
                "families: then run tools\\families.ps1 -Check, and tools\\families.ps1 and tools\\sounds-page.ps1 to write the pages; EventKindTests holds the file and the code to each other.",
            ],
            result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));
        Assert.Equal(Document(Edge + ",\r\n" + Late, Nothing, Done), TrackingScriptRun.Text(repository, "docs/axKit/families.json"));
    }

    [Fact]
    public void Add_at_the_end_of_a_family_closes_the_entry_before_it_with_a_comma_and_a_silent_kind_needs_no_row()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "families.ps1", "add", "-Kind", "done-late", "-Family", "other", "-When", "Late.",
            "-Starts", "menu", "-Words", "Said.", "-Apps", "All.");

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("EventPresenter.cs", result.Printed, StringComparison.Ordinal);
        Assert.Contains("add the value 'DoneLate,' with its summary right after 'Done,'", result.Printed, StringComparison.Ordinal);
        var added = "        {\r\n          \"id\": \"done-late\",\r\n          \"when\": \"Late.\",\r\n          \"starts\": [\"menu\"],\r\n          \"sounds\": [],\r\n          \"words\": \"Said.\",\r\n          \"apps\": \"All.\"\r\n        }";
        var expected = Document(Edge, Nothing, Done + ",\r\n" + added);
        Assert.Equal(expected, TrackingScriptRun.Text(repository, "docs/axKit/families.json"));
    }

    [Fact]
    public void Add_refuses_an_id_that_is_none_a_kind_twice_an_action_or_sound_the_file_lacks_and_two_sounds_without_their_times()
    {
        using var repository = Repository();
        var before = TrackingScriptRun.Text(repository, "docs/axKit/families.json");
        string[] fields = ["-When", "W.", "-Words", "Said.", "-Apps", "All."];

        string Add(string kind, string starts, string sounds) =>
            TrackingScriptRun.Run(repository, "families.ps1", ["add", "-Kind", kind, "-After", "edge", "-Starts", starts, "-Sounds", sounds, .. fields]).Printed;

        Assert.Contains("the kind 'Bad Id' is no id", Add("Bad Id", "key", "Edge"), StringComparison.Ordinal);
        Assert.Contains("'edge' is already a kind of the file (family result).", Add("edge", "key", "Edge"), StringComparison.Ordinal);
        Assert.Contains("'fresh' is started by 'nothing', which is no action of the file.", Add("fresh", "nothing", "Edge"), StringComparison.Ordinal);
        Assert.Contains("'fresh' has the sound 'Boom', which is no sound of the file.", Add("fresh", "key", "Boom"), StringComparison.Ordinal);
        Assert.Contains("'fresh' has two sounds: 'heardWhen' must say when each is heard (Nothing is missing).", Add("fresh", "key", "Nothing,Edge"), StringComparison.Ordinal);
        Assert.Equal(before, TrackingScriptRun.Text(repository, "docs/axKit/families.json"));
    }

    [Fact]
    public void Set_replaces_the_fields_given_puts_a_new_one_in_its_place_takes_one_out_and_refuses_a_heard_when_that_does_not_fit()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "families.ps1", "set", "-Kind", "edge", "-Words", "Said again.", "-Note", "A new note.");
        Assert.Equal(0, result.ExitCode);
        Assert.StartsWith("families: set ", result.Printed, StringComparison.Ordinal);
        var changed = Edge.Replace("\"None.\"", "\"Said again.\"", StringComparison.Ordinal).Replace("\"Every list.\"\r\n", "\"Every list.\",\r\n          \"note\": \"A new note.\"\r\n", StringComparison.Ordinal);
        Assert.Equal(Document(changed, Nothing, Done), TrackingScriptRun.Text(repository, "docs/axKit/families.json"));

        var taken = TrackingScriptRun.Run(repository, "families.ps1", "set", "-Kind", "edge", "-Note", "");
        Assert.Equal(0, taken.ExitCode);
        Assert.Equal(Document(Edge.Replace("\"None.\"", "\"Said again.\"", StringComparison.Ordinal), Nothing, Done), TrackingScriptRun.Text(repository, "docs/axKit/families.json"));

        var refused = TrackingScriptRun.Run(repository, "families.ps1", "set", "-Kind", "nothing-found", "-Sounds", "Edge");
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("families: 'nothing-found': 'heardWhen' names a sound that is not one of the kind's (Nothing).", refused.Printed, StringComparison.Ordinal);

        var sounds = TrackingScriptRun.Run(repository, "families.ps1", "set", "-Kind", "done", "-Sounds", "Edge");
        Assert.Equal(0, sounds.ExitCode);
        Assert.Contains("families: still to do: AxKit.Core/Events/EventPresenter.cs, in Given(), the row of EventKind.Done must be '[EventSound.Edge]'.", sounds.Printed, StringComparison.Ordinal);

        var none = TrackingScriptRun.Run(repository, "families.ps1", "set", "-Kind", "nowhere", "-Words", "x");
        Assert.Contains("families: 'nowhere' is no kind of events in the file.", none.Printed, StringComparison.Ordinal);
    }
}

using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// docs/axKit/mcp.md MC-7.0a: a window that holds a file or folder in axKit's own folders (Help, Your reports, an axTask
/// window on the saved reports; a settings file the user opened in an editor) serves no tool, whatever its app's
/// switches say: the pipe judges the places on its own thread and refuses every verb, the broker's hello too, with one
/// sentence; the title says "axKit Tools: none"; and the typed tools over axTask's lists never find a list there. The
/// words, the place a title holds and the decision are pure; the window's side is read off the sources where no
/// behaviour test reaches it (the window script tests/scripts/mcp/17-axkit-place.txt holds it in a running window).
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class AxKitPlaceWindowTests
{
    private static string Source(params string[] parts) =>
        File.ReadAllText(Path.Combine([SourceTexts.RepositoryRoot(), .. parts])).ReplaceLineEndings("\n");

    [Fact]
    public void The_refusal_names_the_app_and_the_rule_never_the_place()
    {
        Assert.Equal(
            "axKit Tools never reach this axTask window: it holds a file or folder in axKit's own folders, where its settings, its consent and its logs are.",
            McpRun.OnAxKitPlace(Dispatch.AxTask));
        Assert.Equal("axKit Tools never reach this axJSON window: it holds a file or folder in axKit's own folders, where its settings, its consent and its logs are.", McpRun.OnAxKitPlace(Dispatch.AxJSON));
        // The log of axKit Tools writes it by the gate's kind, as a closed door.
        Assert.Equal(nameof(CommandRefusal.AppNeverRun), McpRun.RefusalKind(McpRun.OnAxKitPlace(Dispatch.AxTask)));
    }

    [Fact]
    public void The_saved_reports_and_the_settings_files_are_axKits_own_places()
    {
        // As written, nothing on the disk asked: the reports folder is inside the settings folder.
        Assert.Equal(0, ToolPaths.RuleIn(AppPaths.ReportsFolder, [AppPaths.SettingsFolder, AppPaths.LocalFolder, AppPaths.ClaudeCodeFilesFolder]));
        Assert.Equal(0, ToolPaths.RuleIn(Path.Combine(AppPaths.SettingsFolder, "axDown.json"), [AppPaths.SettingsFolder]));
        // The judgement the pipe asks, over the test process's own folders (TestToolPaths), and the one of the path as
        // written that the window's thread and the title ask: the two agree on a path no link leads out of.
        foreach (var judge in new Func<string, bool>[] { ToolDoor.IsAxKitPlace, ToolDoor.IsAxKitPlaceAsWritten })
        {
            Assert.True(judge(Path.Combine(ToolPaths.Folders.SettingsFolder, "reports")));
            Assert.True(judge(Path.Combine(ToolPaths.Folders.SettingsFolder, "axJSON.json")));
            Assert.False(judge(Path.Combine(Path.GetTempPath(), "axkit-place-test", "Personal")));
            // A path no rule judges as a drive's is no place of axKit's (refused elsewhere by its own rule).
            Assert.False(judge(string.Empty));
        }
    }

    [Fact]
    public void The_decision_refuses_a_window_that_holds_any_place_of_axKits()
    {
        var reports = Path.Combine(ToolPaths.Folders.SettingsFolder, "reports");
        var own = Path.Combine(Path.GetTempPath(), "axkit-place-test", "Personal");
        Assert.Null(McpRun.PlaceRefusal(Dispatch.AxTask, [], ToolDoor.IsAxKitPlace));
        Assert.Null(McpRun.PlaceRefusal(Dispatch.AxTask, [own], ToolDoor.IsAxKitPlace));
        Assert.Equal(McpRun.OnAxKitPlace(Dispatch.AxTask), McpRun.PlaceRefusal(Dispatch.AxTask, [reports], ToolDoor.IsAxKitPlace));
        // One place of axKit's among the user's own is enough: axTask's top folder on the reports, its own lists beside.
        Assert.Equal(McpRun.OnAxKitPlace(Dispatch.AxTask), McpRun.PlaceRefusal(Dispatch.AxTask, [own, reports], ToolDoor.IsAxKitPlaceAsWritten));
        Assert.Equal(McpRun.OnAxKitPlace(Dispatch.AxDown), McpRun.PlaceRefusal(Dispatch.AxDown, [Path.Combine(ToolPaths.Folders.SettingsFolder, "axDown.json")], ToolDoor.IsAxKitPlace));
    }

    [Fact]
    public void A_title_holds_the_path_it_names_as_its_place()
    {
        Assert.Null(AxKitWindows.PlaceOf(null));
        Assert.Equal(@"C:\work\notes.md", AxKitWindows.PlaceOf(Opened.At(@"C:\work\notes.md")));
        // The mark of unsaved changes is no part of the place.
        Assert.Equal(@"C:\work\notes.md", AxKitWindows.PlaceOf(new Opened("notes.md", @"*C:\work\notes.md")));
        // A title that names nothing but a name holds no place.
        Assert.Null(AxKitWindows.PlaceOf(new Opened("Untitled")));
        Assert.Null(AxKitWindows.PlaceOf(new Opened("Untitled", string.Empty)));
    }

    [Fact]
    public void A_window_on_an_axKit_place_answers_no_verb()
    {
        var form = Source("src", "AxKit.Forms", "AxKitForm.Mcp.cs");
        // The one refusal every verb asks on the window's thread (SensitiveDoorTests holds that each asks it first).
        Assert.Contains(": PlaceRefusal();", form, StringComparison.Ordinal);
        // The gate's condition 6 gives its own words for such a window, never the standard app's closed switch.
        Assert.Contains("why == CommandRefusal.AppNeverRun && ClosedRefusal() is { } closed ? closed", form, StringComparison.Ordinal);

        // The pipe judges the places in full on its own thread, hands the verdict in, and refuses before anything else.
        var channel = Source("src", "AxKit.Forms", "McpChannel.cs");
        var answer = channel[channel.IndexOf("private string AnswerTo(", StringComparison.Ordinal)..];
        var judged = answer.IndexOf("McpRun.PlaceRefusal(_form.AppVerb, places, ToolDoor.IsAxKitPlace);", StringComparison.Ordinal);
        Assert.True(judged > 0 && judged < answer.IndexOf("_recording = true;", StringComparison.Ordinal), "The pipe judges the places before it records anything");
        Assert.True(judged < answer.IndexOf("OnWindow(", StringComparison.Ordinal), "The pipe judges the places before it asks the window's thread anything");
        Assert.Contains("_form.PlaceJudged(places, onPlace);", answer, StringComparison.Ordinal);

        // On the window's thread no path is judged against the disk: the verdict handed in, else the path as written.
        var window = Source("src", "AxKit.Forms", "AxKitForm.cs");
        var refusal = window[window.IndexOf("private string? PlaceRefusal()", StringComparison.Ordinal)..];
        refusal = refusal[..refusal.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.DoesNotContain("ToolDoor.IsAxKitPlace)", refusal, StringComparison.Ordinal);
        Assert.Contains("ToolDoor.IsAxKitPlaceAsWritten", refusal, StringComparison.Ordinal);
        // The title's none by the path as written, and an editor's and axTask's places, are held by the window scripts
        // (tests/scripts/mcp/17-axkit-place.txt, tests/scripts/axTask/08-reopen.txt); axTerminal's and axChatCloud's
        // fixed title, which no script reaches, by their calls.
        Assert.Contains("SetTitle(Opened.At(CurrentDirectory), ShellName);", Source("src", "AxTerminal", "TerminalForm.Ui.cs"), StringComparison.Ordinal);
        Assert.Contains("SetFixedTitle(title, holding);", Source("src", "AxChatCloud", "MainForm.Model.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void An_axTask_window_holds_its_folders_and_its_typed_tools_find_no_list_in_axKits_folders()
    {
        var task = Source("src", "AxTask", "TaskForm.Mcp.cs");
        // The top folder shown, the user's own, the top a search was started from and every project folder found.
        var held = task[task.IndexOf("protected override IEnumerable<string> PlacesHeld =>", StringComparison.Ordinal)..];
        held = held[..held.IndexOf(";\n", StringComparison.Ordinal)];
        foreach (var part in new[] { "base.PlacesHeld", "TopFolder", "_settings.TopFolder", "_search?.Back.Project", "_projects" })
        {
            Assert.Contains(part, held, StringComparison.Ordinal);
        }
        // Every reach of the lists goes through OutsideAxKit, judged in full in the reads' task.
        var reaches = System.Text.RegularExpressions.Regex.Matches(task, @"TaskTools\.Lists\(").Count;
        Assert.Equal(reaches, System.Text.RegularExpressions.Regex.Matches(task, @"OutsideAxKit\(TaskTools\.Lists\(").Count);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(task, @"Task\.Run\(object \(\) =>\s*\{\s*var [^;]*OutsideAxKit\(TaskTools\.Lists\((top|projects|, )+\), ToolDoor\.IsAxKitPlace\)").Count);
        // The projects change the places the window holds where they are found.
        var projects = Source("src", "AxTask", "TaskForm.Projects.cs");
        Assert.True(System.Text.RegularExpressions.Regex.Matches(projects, @"PlacesChanged\(\);").Count >= 3, "Every change of the projects reads the places again");
        // Help, Your reports opens an ordinary axTask window on that folder: the one the refusal is for.
        Assert.Contains("WindowMenu.Start(Dispatch.AxTask, AppPaths.ReportsFolder);", Source("src", "AxKit.Forms", "ReportFlow.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void An_items_edit_judges_its_paths_before_it_writes_or_undoes()
    {
        var changes = Source("src", "AxKit.Core", "Changes.cs");
        var apply = changes[changes.IndexOf("public static void Apply(", StringComparison.Ordinal)..];
        var judged = apply.IndexOf("ToolDoor.ItemEdit(PathsOf(parts));", StringComparison.Ordinal);
        Assert.True(judged > 0 && judged < apply.IndexOf("var applied = 0;", StringComparison.Ordinal), "Apply judges every path before the first part");
        var undo = changes[changes.IndexOf("public static void Undo(Step step)", StringComparison.Ordinal)..];
        Assert.Contains("ToolDoor.ItemEdit(PathsOf(step.Parts));\n        UndoParts(step.Parts, step.Parts.Count);", undo, StringComparison.Ordinal);
    }
}

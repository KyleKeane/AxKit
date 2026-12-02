using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The places that take a settings file as a window's view (R-62): <c>SettingsFile.Load</c> and <c>SettingsFile.TakeView</c>
/// are called only where a settings object is first made, and an app's settings are loaded only at its window's start
/// (the item "no settings read in mid-life resets another window's changes", 2026-12-01). A load in a window's mid-life
/// made its next save write the window's old values over another window's changes (axClaude's kept sessions and the
/// event log's switch until 1efae85d; the consent list, the recently closed list, the AI tools' setting, the report
/// list and the accepted files until this check). A read that only looks goes through <c>SettingsFile.Read</c>
/// (<see cref="SettingsReadTests"/>). A new place joins the list below with its reason, or uses Read.
/// </summary>
public sealed class SettingsLoadPlacesTests
{
    private const string WindowStart = "the app's settings, made once at its window's start; its callers are held below";
    private const string ChangedAtOnce = "a file read at each use, loaded right before a change that is saved at once; no window keeps the object";

    /// <summary>Each file that may take a view, the number of its calls, and why.</summary>
    private static readonly Dictionary<string, (int Calls, string Reason)> Places = new(StringComparer.Ordinal)
    {
        ["src/AxAutomate.Core/AutomateSettings.cs"] = (1, WindowStart),
        ["src/AxCalc.Core/CalcSettings.cs"] = (1, WindowStart),
        ["src/AxChatLocal.Core/ChatSettings.cs"] = (1, WindowStart),
        ["src/AxClaude.Core/AppSettings.cs"] = (1, WindowStart + " (TakeView after the values are put in order; Saved reads without it)"),
        ["src/AxClip.Core/ClipSettings.cs"] = (1, WindowStart),
        ["src/AxFile.Core/FileSettings.cs"] = (1, WindowStart),
        ["src/AxGit.Core/GitSettings.cs"] = (1, WindowStart),
        ["src/AxHelp.Core/HelpSettings.cs"] = (1, WindowStart),
        ["src/AxKit.Core/EditorSettings.cs"] = (1, WindowStart + " (axDown, axJSON, axPreview)"),
        ["src/AxMCP.Core/MCPSettings.cs"] = (1, WindowStart),
        ["src/AxMedia.Core/MediaSettings.cs"] = (1, WindowStart),
        ["src/AxPass.Core/PassSettings.cs"] = (1, WindowStart),
        ["src/AxProcess.Core/ProcessSettings.cs"] = (1, WindowStart),
        ["src/AxStart.Core/StartSettings.cs"] = (1, WindowStart),
        ["src/AxTask.Core/TaskSettings.cs"] = (1, WindowStart),
        ["src/AxTemplate.Core/TemplateSettings.cs"] = (1, WindowStart),
        ["src/AxTerminal.Core/TerminalSettings.cs"] = (1, WindowStart),
        ["src/AxKit.Core/BundleSettings.cs"] = (1, ChangedAtOnce + " (bundle.json; its own summary says read again at every use)"),
        ["src/AxKit.Core/Ai/AiSettings.cs"] = (1, ChangedAtOnce + " (ai-help.json; every flow of AI help loads it afresh)"),
        ["src/AxKit.Core/Ai/AiFolderCheck.cs"] = (1, ChangedAtOnce + " (Accept; NewOrChanged reads)"),
        ["src/AxKit.Core/Consent.cs"] = (1, ChangedAtOnce + " (Write; Read and Problem read)"),
        ["src/AxKit.Core/Mcp/McpAccess.cs"] = (1, ChangedAtOnce + " (ToChange; Load and Problem read)"),
        ["src/AxKit.Core/RecentlyClosed.cs"] = (1, ChangedAtOnce + " (Write; Read reads)"),
        ["src/AxKit.Core/Reports/ReportSender.cs"] = (2, ChangedAtOnce + " (the reporter id, and the send's last time and block list)"),
        ["src/AxKit.Core/Reports/ReportWritten.cs"] = (1, ChangedAtOnce + " (Add; Names reads)"),
    };

    /// <summary>Each app's settings class whose load is its window's start, and the files that may call it.</summary>
    private static readonly Dictionary<string, string[]> StartLoads = new(StringComparer.Ordinal)
    {
        ["AutomateSettings"] = ["src/AxAutomate/AxAutomateApp.cs"],
        ["CalcSettings"] = ["src/AxCalc/AxCalcApp.cs"],
        ["ChatSettings"] = ["src/AxChatLocal/AxChatLocalApp.cs"],
        ["AppSettings"] = ["src/AxClaude/AxClaudeApp.cs"],
        ["ClipSettings"] = ["src/AxClip/AxClipApp.cs"],
        ["FileSettings"] = ["src/AxFile/AxFileApp.cs"],
        ["GitSettings"] = ["src/AxGit/AxGitApp.cs"],
        ["HelpSettings"] = ["src/AxHelp/AxHelpApp.cs"],
        ["EditorSettings"] = ["src/AxKit.Forms/EditorHost.cs", "src/AxPreview/AxPreviewApp.cs"],
        ["MCPSettings"] = ["src/AxMCP/AxMCPApp.cs"],
        ["MediaSettings"] = ["src/AxMedia/AxMediaApp.cs"],
        ["PassSettings"] = ["src/AxPass/AxPassApp.cs"],
        ["ProcessSettings"] = ["src/AxProcess/AxProcessApp.cs"],
        ["StartSettings"] = ["src/AxStart/AxStartApp.cs"],
        ["TaskSettings"] = ["src/AxTask/AxTaskApp.cs"],
        // Twice in the one file: the launcher's start or the browser's, one of the two in a process.
        ["TemplateSettings"] = ["src/AxTemplate/AxTemplateApp.cs"],
        ["TerminalSettings"] = ["src/AxTerminal/AxTerminalApp.cs"],
    };

    /// <summary>
    /// The settings classes read again at every use whose <c>Load</c> takes the view, and the files that may call it, how
    /// often: each right before a change it saves (the second look at 3f36a19a, L4). A look that changes nothing reads
    /// with the class's <c>Read</c> (the menus' check marks, the update check at start, Claude's working folder).
    /// </summary>
    private static readonly Dictionary<string, Dictionary<string, int>> ChangeLoads = new(StringComparer.Ordinal)
    {
        // ToggleEventLog and the update check's switch.
        ["BundleSettings"] = new(StringComparer.Ordinal) { ["src/AxKit.Forms/AxKitForm.cs"] = 2 },
        // The switch, turning on, the readiness (which seals a file changed outside axKit), the working folder, the
        // program, the folders' notice (which seals too), adding and removing a folder.
        ["AiSettings"] = new(StringComparer.Ordinal) { ["src/AxKit.Forms/AiHelpFlow.cs"] = 8 },
    };

    private static readonly Regex TakesView = new(@"\bSettingsFile\.(Load<|TakeView\()", RegexOptions.CultureInvariant);

    /// <summary>A class's Load called or named as a method group (<c>AppSettings.Load</c> without its parenthesis; L4).</summary>
    private static readonly Regex StartLoad = new(@"\b(\w+)\.Load\b", RegexOptions.CultureInvariant);

    /// <summary>A Load called or named without its class, inside the settings class's own file (L4): its declaration is not one.</summary>
    private static readonly Regex OwnLoad = new(@"(?<![\.\w])Load\b(?!\s*\(string path)", RegexOptions.CultureInvariant);

    private static readonly Regex ClassDeclaration = new(@"\bclass (\w+)\b", RegexOptions.CultureInvariant);

    /// <summary>Each line of code (comments left out) of every C# file under src, with its file from the repository's root.</summary>
    private static IEnumerable<(string File, int Line, string Text)> CodeLines()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace(separator, '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
            {
                continue;
            }

            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                var code = line.TrimStart();
                if (!code.StartsWith("//", StringComparison.Ordinal))
                {
                    yield return (relative, number, line);
                }
            }
        }
    }

    [Fact]
    public void A_settings_file_is_taken_as_a_windows_view_only_where_its_object_is_first_made()
    {
        var found = CodeLines()
            .Where(line => TakesView.IsMatch(line.Text) && line.File != "src/AxKit.Core/SettingsFile.cs")
            .GroupBy(line => line.File)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

        var problems = new List<string>();
        foreach (var (file, lines) in found)
        {
            if (!Places.TryGetValue(file, out var place))
            {
                problems.Add($"{file}:{lines[0].Line}: a settings file loaded with the window's view where no settings object is first made: read it with SettingsFile.Read, or add the place with its reason");
            }
            else if (place.Calls != lines.Count)
            {
                problems.Add($"{file}: {lines.Count} loads with the view where {place.Calls} are listed ({place.Reason}): a new one that only looks reads with SettingsFile.Read");
            }
        }

        problems.AddRange(Places.Keys.Where(file => !found.ContainsKey(file)).Select(file => $"{file}: listed and loads no more: take it off the list"));
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void An_apps_settings_are_loaded_only_at_its_windows_start()
    {
        var problems = CodeLines()
            .SelectMany(line => StartLoad.Matches(line.Text).Select(match => (line.File, line.Line, Class: match.Groups[1].Value)))
            .Where(call => StartLoads.TryGetValue(call.Class, out var callers) && !callers.Contains(call.File))
            .Select(call => $"{call.File}:{call.Line}: {call.Class}.Load in a window's mid-life takes the file as the window's view and its next save undoes another window's changes: read with SettingsFile.Read")
            .ToList();
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>L4 of the second look at 3f36a19a: a Load in a settings class's own file, called or named without its class, is a load in mid-life the check above would not see.</summary>
    [Fact]
    public void A_settings_class_never_loads_itself_without_its_name()
    {
        var lines = CodeLines().ToList();
        var files = lines
            .SelectMany(line => ClassDeclaration.Matches(line.Text).Select(match => (line.File, Class: match.Groups[1].Value)))
            .Where(declared => StartLoads.ContainsKey(declared.Class))
            .Select(declared => declared.File)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Equal(StartLoads.Count, files.Count);
        var problems = lines
            .Where(line => files.Contains(line.File) && OwnLoad.IsMatch(line.Text))
            .Select(line => $"{line.File}:{line.Line}: Load without its class inside a settings class takes the file as the window's view: read with SettingsFile.Read")
            .ToList();
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>L4 of the second look at 3f36a19a: a settings class read again at every use loads with the view only right before a change; a look reads.</summary>
    [Fact]
    public void A_look_at_a_file_read_at_every_use_never_loads_it()
    {
        var found = CodeLines()
            .SelectMany(line => StartLoad.Matches(line.Text).Select(match => (line.File, Class: match.Groups[1].Value)))
            .Where(call => ChangeLoads.ContainsKey(call.Class))
            .GroupBy(call => (call.Class, call.File))
            .ToDictionary(group => group.Key, group => group.Count());
        var problems = new List<string>();
        foreach (var ((type, file), count) in found)
        {
            if (!ChangeLoads[type].TryGetValue(file, out var listed) || listed != count)
            {
                problems.Add($"{file}: {count} calls of {type}.Load where {(ChangeLoads[type].TryGetValue(file, out var held) ? held : 0)} are listed: a look that changes nothing reads with {type}.Read; a load before a change is listed with its reason");
            }
        }

        problems.AddRange(ChangeLoads.SelectMany(type => type.Value.Keys.Where(file => !found.ContainsKey((type.Key, file))).Select(file => $"{file}: listed for {type.Key}.Load and calls it no more")));
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void Every_settings_class_loaded_at_a_windows_start_is_listed()
    {
        // A settings class of an app's own that loads with the view and is not on the list of start loads is a new one: list it.
        var startFiles = Places.Where(place => place.Value.Reason.StartsWith(WindowStart, StringComparison.Ordinal)).Select(place => Path.GetFileNameWithoutExtension(place.Key));
        Assert.Equal(startFiles.Order(StringComparer.Ordinal), StartLoads.Keys.Order(StringComparer.Ordinal));
    }
}

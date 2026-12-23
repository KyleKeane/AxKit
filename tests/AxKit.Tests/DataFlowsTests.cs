using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The flows of every app (docs/axKit/road-to-6.1.md stage 2 point 3a): what each app writes and what it reaches
/// outside its own process, declared in one place each, and the code held to them. The writes are the places of
/// docs/axKit/data-map.json with their apps (read and found by <c>DataMapTests</c>, which this class reuses); the outside
/// calls are the targets of tools/outside-calls.ps1, whose apps and when docs/axKit/data-flows.json gives. An app's own
/// folders are src/&lt;Project&gt; and src/&lt;Project&gt;.Core of <see cref="Dispatch.Apps"/>; the shared folders are
/// src/AxKit, src/AxKit.Core and src/AxKit.Forms, whose code every app may run, which is what "every app" means.
/// <para>
/// The rules: a write in an app's own folders names a place that lists that app or every app, and an outside call
/// there a target that lists that app by its name, also beside every app, so that the app's page shows what its own
/// code reaches; an app listed by name writes or reaches it in its own folders or a shared folder does; every app is
/// listed only where a shared folder writes or reaches it. And the file holds the script: the same keys, apps of
/// Dispatch.Apps, a when for each, and the rules of docs/axKit/security.json that guard each flow, at least one, by
/// ids the record has. tools/data-flows.ps1 writes the pages from the same files.
/// </para>
/// </summary>
[Trait("Holds", "user-privacy")]
[Trait("Holds", "local-first")]
public sealed class DataFlowsTests
{
    private const string EveryApp = "every app";

    /// <summary>The folders under src whose code every app runs.</summary>
    private static readonly string[] SharedFolders = ["AxKit", "AxKit.Core", "AxKit.Forms"];

    /// <summary>The comment of an outside call (tools/outside-calls.ps1): its kind and its targets, several separated by ", ".</summary>
    private static readonly Regex OutsideMarker = new(@"//\s*Outside call, (\w+), ([^:]+):", RegexOptions.CultureInvariant);

    /// <summary>A target of the script's table $targets, by its key and kind, as the script writes each on a line of its own.</summary>
    private static readonly Regex ScriptTarget = new(@"@\{ Key = '([^']+)'; Kind = '(\w+)'", RegexOptions.CultureInvariant);

    /// <summary>A target of docs/axKit/data-flows.json: its key of the script's table, the apps that reach it, when, and the ids of the security rules that guard it.</summary>
    private sealed record Target(string Key, IReadOnlyList<string> Apps, string When, IReadOnlyList<string> Guards);

    private static List<Target> ReadTargets() => ParseTargets(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "data-flows.json")));

    /// <summary>The ids of the rules of docs/axKit/security.json, which a target's guards name.</summary>
    private static HashSet<string> RuleIds()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "security.json")));
        return document.RootElement.GetProperty("rules").EnumerateArray()
            .Select(rule => rule.TryGetProperty("id", out var id) ? id.GetString() ?? string.Empty : string.Empty)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static List<Target> ParseTargets(string text)
    {
        using var document = JsonDocument.Parse(text);
        var targets = new List<Target>();
        foreach (var target in document.RootElement.GetProperty("targets").EnumerateArray())
        {
            var key = target.TryGetProperty("key", out var keyValue) ? keyValue.GetString() ?? string.Empty : string.Empty;
            var apps = target.TryGetProperty("apps", out var appsValue) && appsValue.ValueKind == JsonValueKind.Array
                ? appsValue.EnumerateArray().Select(app => app.GetString() ?? string.Empty).ToList()
                : [];
            var when = target.TryGetProperty("when", out var whenValue) && whenValue.ValueKind == JsonValueKind.String ? whenValue.GetString() ?? string.Empty : string.Empty;
            var guards = target.TryGetProperty("guards", out var guardsValue) && guardsValue.ValueKind == JsonValueKind.Array
                ? guardsValue.EnumerateArray().Select(guard => guard.GetString() ?? string.Empty).ToList()
                : [];
            targets.Add(new Target(key, apps, when, guards));
        }

        return targets;
    }

    /// <summary>The keys of the script's table $targets, in its order.</summary>
    private static List<string> ScriptKeys(string scriptText) =>
        ScriptTarget.Matches(scriptText).Select(match => match.Groups[1].Value).ToList();

    private static HashSet<string> AppNames() => Dispatch.Apps.Select(app => app.Name).ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void Every_write_stands_in_the_folders_of_an_app_its_place_lists()
    {
        var map = DataMapTests.ReadMap();
        var ids = map.Places.Select(place => place.Id).ToHashSet(StringComparer.Ordinal);
        var writes = DataMapTests.Writes(WriteSites.Sources(SourceTexts.RepositoryRoot()), map)
            .Where(write => write.Id is not null && ids.Contains(write.Id))
            .Select(write => (write.File, write.Line, Name: write.Id!))
            .ToList();

        var problems = Agreement(writes, map.Places.Select(place => (place.Id, place.Apps)).ToList(), "docs/axKit/data-map.json", byName: false);

        Assert.True(problems.Count == 0, "A write and its place's apps in docs/axKit/data-map.json do not agree:\n" + string.Join("\n", problems));
        Assert.Contains(writes, write => write.Name == "app-settings");
    }

    [Fact]
    public void Every_outside_call_stands_in_the_folders_of_an_app_its_target_lists()
    {
        var calls = Calls(WriteSites.Sources(SourceTexts.RepositoryRoot())).ToList();

        var problems = Agreement(calls, ReadTargets().Select(target => (target.Key, target.Apps)).ToList(), "docs/axKit/data-flows.json", byName: true);

        Assert.True(problems.Count == 0, "An outside call and its target's apps in docs/axKit/data-flows.json do not agree:\n" + string.Join("\n", problems));
        Assert.Contains(calls, call => call.Name == "GitHub");
    }

    [Fact]
    public void The_file_holds_the_scripts_targets_each_with_its_apps_when_and_guards()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "outside-calls.ps1"));

        var problems = FileProblems(ReadTargets(), ScriptKeys(script), AppNames(), RuleIds());

        Assert.True(problems.Count == 0, "docs/axKit/data-flows.json does not hold:\n" + string.Join("\n", problems));
        Assert.Contains("GitHub", ScriptKeys(script));
    }

    [Fact]
    public void A_file_with_a_missing_target_another_key_an_unknown_app_no_when_or_no_known_guard_is_found()
    {
        const string text = """
            {
              "targets": [
                { "key": "GitHub", "apps": ["every app"], "when": "w", "guards": ["SR-1"] },
                { "key": "GitHub", "apps": ["axDown"], "when": "w", "guards": ["SR-1"] },
                { "key": "Somewhere else", "apps": ["axNothing"], "when": "", "guards": ["SR-1", "SR-999"] },
                { "key": "Git", "apps": [], "when": "w", "guards": [] }
              ]
            }
            """;

        var problems = FileProblems(ParseTargets(text), ["GitHub", "Git", "Shells"], AppNames(), new HashSet<string>(["SR-1"], StringComparer.Ordinal));

        Assert.Equal(
            [
                "GitHub: a second target of this key",
                "Somewhere else: no target of the table $targets in tools/outside-calls.ps1",
                "Somewhere else: 'axNothing' is no app of Dispatch.Apps and not 'every app'",
                "Somewhere else: no when",
                "Somewhere else: guards 'SR-999', which is no rule of docs/axKit/security.json",
                "Git: no apps",
                "Git: no guards: name the rules of docs/axKit/security.json that guard it",
                "Shells: a target of tools/outside-calls.ps1 that docs/axKit/data-flows.json does not have",
            ],
            problems);
    }

    [Fact]
    public void The_scripts_keys_are_read_off_its_table()
    {
        const string script = """
            $targets = @(
                @{ Key = 'GitHub'; Kind = 'network'; Lines = @(
                    @('What', 'GitHub.')) }
                @{ Key = 'Chat servers'; Kind = 'network'; Lines = @() }
            )
            $functions = @(
                @{ Name = 'HttpClient.SendAsync'; Kind = 'network'; Pattern = '\.SendAsync\(' }
            )
            """;

        Assert.Equal(["GitHub", "Chat servers"], ScriptKeys(script));
    }

    [Fact]
    public void A_planted_call_in_the_wrong_apps_folders_or_a_target_listing_an_app_that_never_reaches_it_is_found()
    {
        (string, string[]) gitInAxDown = ("src/AxDown/Planted.cs",
        [
            "// Outside call, program, Git: an editor that runs git, which the file does not let it.",
            "ProcessRun.Run(info, input, limit);",
            "using var process = Process.Start(start); // Outside call, program, Shells, Git: at the line's end, two targets.",
            "var said = \"// Outside call, program, Git: in a string\";",
            "/// <summary>// Outside call, program, Git: in a doc comment.</summary>",
            "// Outside call, network, Somewhere else: a target the file does not declare.",
        ]);
        (string, string[]) shared = ("src/AxKit.Core/Planted.cs",
        [
            "// Outside call, program, Shells: the shared start of a shell.",
            "// Outside call, program, Windows: the shared start of a program of Windows.",
        ]);
        (string, string[]) chatLocal = ("src/AxChatLocal.Core/Planted.cs",
        [
            "// Outside call, network, GitHub: axChatLocal's own request to GitHub, which lists every app alone, and no shared folder reaches it.",
        ]);
        (string, string[]) axFile = ("src/AxFile/Planted.cs",
        [
            "// Outside call, program, Windows: axFile's own, named beside every app.",
        ]);
        (string, string[]) axPreview = ("src/AxPreview.Core/Planted.cs",
        [
            "// Outside call, program, Windows: axPreview's own, where every app alone is not enough for a target.",
        ]);
        (string, string[]) stranger = ("src/AxStranger/Planted.cs",
        [
            "// Outside call, program, Git: a folder of no app.",
        ]);
        IReadOnlyList<(string, IReadOnlyList<string>)> targets =
        [
            ("Git", ["axMedia"]),
            ("Shells", ["axTerminal"]),
            ("GitHub", [EveryApp]),
            ("Windows", [EveryApp, "axFile"]),
            ("KeePassXC", ["axPass"]),
        ];

        var calls = Calls([gitInAxDown, shared, chatLocal, axFile, axPreview, stranger]).ToList();
        var problems = Agreement(calls, targets, "docs/axKit/data-flows.json", byName: true);

        Assert.Equal(10, calls.Count);
        Assert.Equal(
            [
                "src/AxDown/Planted.cs:1: names 'Git' in axDown's folders, and its apps in docs/axKit/data-flows.json do not name axDown",
                "src/AxDown/Planted.cs:3: names 'Shells' in axDown's folders, and its apps in docs/axKit/data-flows.json do not name axDown",
                "src/AxDown/Planted.cs:3: names 'Git' in axDown's folders, and its apps in docs/axKit/data-flows.json do not name axDown",
                "src/AxDown/Planted.cs:6: names 'Somewhere else', which docs/axKit/data-flows.json does not declare",
                "src/AxChatLocal.Core/Planted.cs:1: names 'GitHub' in axChatLocal's folders, and its apps in docs/axKit/data-flows.json do not name axChatLocal",
                "src/AxPreview.Core/Planted.cs:1: names 'Windows' in axPreview's folders, and its apps in docs/axKit/data-flows.json do not name axPreview",
                "src/AxStranger/Planted.cs:1: src/AxStranger is no folder of an app of Dispatch.Apps and no shared folder",
                "Git: lists axMedia, and no line of axMedia's folders or of a shared folder names it",
                "GitHub: lists every app, and no line of a shared folder names it: only the folders of axChatLocal do",
                "KeePassXC: no line of src names it",
            ],
            problems);
    }

    [Fact]
    public void A_planted_write_in_the_wrong_apps_folders_or_a_place_listing_an_app_that_never_writes_it_is_found()
    {
        (string, string[]) axDown = ("src/AxDown/Planted.cs",
        [
            "// Data written, user-files: axFile's place, written by an editor.",
            "SafeFile.WriteAllText(path, text);",
            "// Data written, app-settings: every app's place, in an app's folder.",
            "SettingsFile.Change<EditorSettings>(path, change);",
            "// Data written, text-documents: axDown's own.",
            "File.WriteAllText(path, text);",
        ]);
        (string, string[]) axCalc = ("src/AxCalc.Core/Planted.cs",
        [
            "// Data written, reports: written only in an app's folders, listed for every app.",
            "File.Delete(path);",
        ]);
        (string, string[]) shared = ("src/AxKit.Forms/Planted.cs",
        [
            "// Data written, app-settings: the shared write.",
            "SafeFile.WriteAllText(path, text);",
            "// Data written, sign-in-start: a shared write lets every app it lists pass.",
            "File.WriteAllText(path, text);",
        ]);
        var map = DataMapTests.ReadMap();
        IReadOnlyList<(string, IReadOnlyList<string>)> places =
        [
            ("user-files", ["axFile"]),
            ("app-settings", [EveryApp]),
            ("text-documents", ["axDown", "axJSON"]),
            ("reports", [EveryApp]),
            ("sign-in-start", ["axStart", "axClip"]),
        ];
        var writes = DataMapTests.Writes([axDown, axCalc, shared], map).Select(write => (write.File, write.Line, Name: write.Id!)).ToList();

        var problems = Agreement(writes, places, "docs/axKit/data-map.json", byName: false);

        Assert.Equal(
            [
                "src/AxDown/Planted.cs:2: names 'user-files' in axDown's folders, and its apps in docs/axKit/data-map.json name neither axDown nor every app",
                "user-files: lists axFile, and no line of axFile's folders or of a shared folder names it",
                "text-documents: lists axJSON, and no line of axJSON's folders or of a shared folder names it",
                "reports: lists every app, and no line of a shared folder names it: only the folders of axCalc do",
            ],
            problems);
    }

    /// <summary>
    /// Every outside call's comment in the sources, one for each target it names: its file, its line (from 1) and the
    /// target's key. A comment is read off the line's comment (<see cref="WriteSites.CommentOf"/>), so a marker in a
    /// string is none; a doc comment is none either.
    /// </summary>
    private static IEnumerable<(string File, int Line, string Name)> Calls(IEnumerable<(string File, string[] Lines)> sources)
    {
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var comment = WriteSites.CommentOf(lines[i]);
                if (comment.StartsWith("///", StringComparison.Ordinal) || OutsideMarker.Match(comment) is not { Success: true } marker)
                {
                    continue;
                }

                foreach (var target in marker.Groups[2].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    yield return (file, i + 1, target);
                }
            }
        }
    }

    /// <summary>
    /// The app of a file of src by its folder: an app's name of <see cref="Dispatch.Apps"/> for src/&lt;Project&gt; and
    /// src/&lt;Project&gt;.Core, <see cref="EveryApp"/> for a shared folder, null for a folder of neither.
    /// </summary>
    private static string? AppOfFile(string file)
    {
        var folder = file.Split('/')[1];
        if (SharedFolders.Contains(folder))
        {
            return EveryApp;
        }

        var project = folder.EndsWith(".Core", StringComparison.Ordinal) ? folder[..^".Core".Length] : folder;
        return Dispatch.Apps.FirstOrDefault(app => app.Project == project)?.Name;
    }

    /// <summary>
    /// The disagreements of the sites in src (each a file, a line and the name of a place or a target) with what the
    /// file declares (each name with its apps). A site in an app's folders names a declared name that lists the app or
    /// every app, or, with <paramref name="byName"/> (the targets), that lists the app by its name, also beside every
    /// app; a name listing an app has a site in that app's folders or in a shared one; a name listing every app has a
    /// site in a shared folder; a declared name has a site.
    /// </summary>
    private static List<string> Agreement(IReadOnlyList<(string File, int Line, string Name)> sites, IReadOnlyList<(string Name, IReadOnlyList<string> Apps)> declared, string document, bool byName)
    {
        var problems = new List<string>();
        var appsOf = declared.GroupBy(entry => entry.Name, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().Apps, StringComparer.Ordinal);
        var foundIn = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var (file, line, name) in sites)
        {
            if (AppOfFile(file) is not { } app)
            {
                problems.Add($"{file}:{line}: src/{file.Split('/')[1]} is no folder of an app of Dispatch.Apps and no shared folder");
                continue;
            }

            if (!appsOf.TryGetValue(name, out var apps))
            {
                problems.Add($"{file}:{line}: names '{name}', which {document} does not declare");
                continue;
            }

            if (!foundIn.TryGetValue(name, out var folders))
            {
                folders = new HashSet<string>(StringComparer.Ordinal);
                foundIn[name] = folders;
            }

            folders.Add(app);
            if (app != EveryApp && byName && !apps.Contains(app))
            {
                problems.Add($"{file}:{line}: names '{name}' in {app}'s folders, and its apps in {document} do not name {app}");
            }
            else if (app != EveryApp && !apps.Contains(app) && !apps.Contains(EveryApp))
            {
                problems.Add($"{file}:{line}: names '{name}' in {app}'s folders, and its apps in {document} name neither {app} nor every app");
            }
        }

        foreach (var (name, apps) in appsOf)
        {
            if (!foundIn.TryGetValue(name, out var folders))
            {
                problems.Add($"{name}: no line of src names it");
                continue;
            }

            var shared = folders.Contains(EveryApp);
            foreach (var app in apps.Where(app => app != EveryApp && !shared && !folders.Contains(app)))
            {
                problems.Add($"{name}: lists {app}, and no line of {app}'s folders or of a shared folder names it");
            }

            if (apps.Contains(EveryApp) && !shared)
            {
                problems.Add($"{name}: lists every app, and no line of a shared folder names it: only the folders of {string.Join(", ", folders.Order(StringComparer.Ordinal))} do");
            }
        }

        return problems;
    }

    /// <summary>The problems of the file against the script's keys: one target a key, every key of the script there and no other, apps of Dispatch.Apps, a when, and at least one guard, each a rule of docs/axKit/security.json.</summary>
    private static List<string> FileProblems(IReadOnlyList<Target> targets, IReadOnlyList<string> scriptKeys, IReadOnlySet<string> appNames, IReadOnlySet<string> ruleIds)
    {
        var problems = new List<string>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var target in targets)
        {
            if (!keys.Add(target.Key))
            {
                problems.Add($"{target.Key}: a second target of this key");
                continue;
            }

            if (!scriptKeys.Contains(target.Key))
            {
                problems.Add($"{target.Key}: no target of the table $targets in tools/outside-calls.ps1");
            }

            if (target.Apps.Count == 0)
            {
                problems.Add($"{target.Key}: no apps");
            }

            problems.AddRange(target.Apps.Where(app => app != EveryApp && !appNames.Contains(app)).Select(app => $"{target.Key}: '{app}' is no app of Dispatch.Apps and not 'every app'"));
            if (target.When.Trim().Length == 0)
            {
                problems.Add($"{target.Key}: no when");
            }

            problems.AddRange(target.Guards.Where(guard => !ruleIds.Contains(guard)).Select(guard => $"{target.Key}: guards '{guard}', which is no rule of docs/axKit/security.json"));
            if (target.Guards.Count == 0)
            {
                problems.Add($"{target.Key}: no guards: name the rules of docs/axKit/security.json that guard it");
            }
        }

        problems.AddRange(scriptKeys.Where(key => !keys.Contains(key)).Select(key => $"{key}: a target of tools/outside-calls.ps1 that docs/axKit/data-flows.json does not have"));
        return problems;
    }
}

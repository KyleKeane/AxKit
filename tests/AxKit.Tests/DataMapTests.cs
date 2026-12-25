using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The map of every place axKit writes (docs/axKit/data-map.json; road-to-6.1.md stage 2 point 2): every write in src
/// carries its <c>Data written, &lt;place&gt;:</c> comment, at the end of its line or in the comment lines right above
/// it, naming a place the map declares; every place the map declares is written somewhere; and the map is whole: each
/// place with every field, a kind of the closed list, a class of the closed list of five (the members of
/// <see cref="DataClass"/>, the maintainer's answer of 2026-12-25 to the data audit, question 1), the apps by their
/// names, one place an id.
/// <para>
/// A write is what <see cref="WriteSites"/> finds, the notion <c>ToolDoorTests</c> uses, and a call of a shared writer
/// whose place is its caller's (<see cref="SharedWriterCall"/>). The rule of where the comment stands: where the place
/// is known. A member that always writes one place (the log, the reports, the theme) carries it at its own lines; a
/// shared writer (SafeFile, SettingsFile.Change, Changes, ListConversion.Apply, KeptFiles.KeepNewest) is told its path by its caller, so the
/// comment stands at each call, and the writer's own lines are in <see cref="NotAPlace"/> with that reason. In
/// src/AxChatLocal and src/AxChatLocal.Core a comment names its place by axChatLocal's own key of
/// docs/axChatLocal/data-flow.json (<c>DataFlowTests</c>), which the place's member <c>axChatLocal</c> gives.
/// </para>
/// </summary>
[Trait("Holds", "user-privacy")]
[Trait("Holds", "data-classes")]
public sealed class DataMapTests
{
    /// <summary>A call of a shared writer whose place is its caller's: SafeFile's writes, the settings' writer, an item's edit and its undo, a converted list, the pruning of the pictures kept by the time.</summary>
    private static readonly Regex SharedWriterCall = new(
        @"\bSafeFile\.Write\w*\(|\bSettingsFile\.Change\b|\bChanges\.(Apply|Undo)\(|\bListConversion\.Apply\(|\bKeptFiles\.KeepNewest\w*\(",
        RegexOptions.CultureInvariant);

    /// <summary>The comment that names a write's place.</summary>
    private static readonly Regex Marker = new(@"//\s*Data written, ([^:]+):", RegexOptions.CultureInvariant);

    /// <summary>A place's id: lower-case words joined by hyphens.</summary>
    private static readonly Regex Id = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The members whose writes name no place of their own, file and member, each with why: the shared writers' own
    /// lines, whose place each caller names, and the writes that go to a pipe or the standard output, no file.
    /// </summary>
    private static readonly (string File, string Member, string Why)[] NotAPlace =
    [
        ("src/AxKit.Core/SafeFile.cs", "Write", "SafeFile's own: the place is named at each call of SafeFile"),
        ("src/AxKit.Core/SafeFile.cs", "MoveOnceMore", "SafeFile's own: its temporary file put in the place a caller named"),
        ("src/AxKit.Core/SafeFile.cs", "PutInPlace", "SafeFile's own: its temporary file put in the place a caller named"),
        ("src/AxKit.Core/SafeFile.cs", "TryDelete", "SafeFile's own: its temporary file"),
        ("src/AxKit.Core/SettingsFile.cs", "Change", "the settings' writer: the place is named at each call of SettingsFile.Change"),
        ("src/AxKit.Core/Changes.cs", "UndoParts", "an item's edit: the place is named at each call of Changes.Apply and Changes.Undo"),
        ("src/AxKit.Core/Changes.cs", "WriteOrRemove", "an item's edit: the place is named at each call of Changes.Apply and Changes.Undo"),
        ("src/AxKit.Core/Changes.cs", "MovePath", "an item's edit: the place is named at each call of Changes.Apply and Changes.Undo"),
        ("src/AxKit.Core/TextDocument.cs", "WritePastDoor", "Changes' write of an item's text: the place is named at each call of Changes.Apply and Changes.Undo"),
        ("src/AxKit.Core/Conversion/ListConversion.cs", "Apply", "a converted list: the place is named at each call of ListConversion.Apply"),
        ("src/AxKit.Core/KeptFiles.cs", "KeepNewest", "the pruning of the pictures kept by the time, the place of the files it deletes: the place is named at each call of KeptFiles.KeepNewest"),
        ("src/AxKit.Core/FileCase.cs", "Match", "the case of the name of a settings file or the log, whose places are named where they are written; nothing in it changes"),
        ("src/AxKit/Program.cs", "Start", "the standard output, no file"),
        ("src/AxKit.Core/Pty/PtyHost.cs", "Start", "the pseudo console's input pipe, no file"),
        ("src/AxKit.Forms/AutomationChannel.cs", "Converse", "a pipe, no file"),
        ("src/AxKit.Forms/McpBroker.cs", "Run", "the standard output, no file"),
        ("src/AxKit.Forms/McpBroker.cs", "Exchange", "a pipe, no file"),
        ("src/AxKit.Forms/McpChannel.cs", "Answer", "a pipe, no file"),
        ("src/AxAutomate.Core/Window.cs", "Window", "a pipe, no file"),
        ("src/AxChatCloud.Core/Streaming/StreamHost.cs", "WriteInput", "a program's standard input, no file"),
    ];

    /// <summary>One place of the map: its id and fields as the file holds them, every field as text, the apps as a list.</summary>
    internal sealed record Place(string Id, IReadOnlyDictionary<string, string> Fields, IReadOnlyList<string> Apps);

    /// <summary>The map: its kinds, its classes, its places, and axChatLocal's keys of the places that have one, each to its place's id.</summary>
    internal sealed record Map(IReadOnlyList<string> Kinds, IReadOnlyList<string> Classes, IReadOnlyList<Place> Places, IReadOnlyDictionary<string, string> ChatLocalKeys);

    /// <summary>The fields every place has.</summary>
    private static readonly string[] Fields = ["what", "path", "kind", "class", "personal", "protection", "kept"];

    /// <summary>The map as docs/axKit/data-map.json holds it; <c>DataFlowsTests</c> reads it here too.</summary>
    internal static Map ReadMap() => ParseMap(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "data-map.json")));

    private static Map ParseMap(string text)
    {
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        var kinds = root.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetProperty("id").GetString() ?? string.Empty).ToList();
        var classes = root.TryGetProperty("classes", out var classesValue) && classesValue.ValueKind == JsonValueKind.Array
            ? classesValue.EnumerateArray().Select(dataClass => dataClass.GetProperty("id").GetString() ?? string.Empty).ToList()
            : [];
        var places = new List<Place>();
        var chatLocal = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var place in root.GetProperty("places").EnumerateArray())
        {
            var id = place.TryGetProperty("id", out var idValue) ? idValue.GetString() ?? string.Empty : string.Empty;
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var field in Fields)
            {
                fields[field] = place.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
            }

            var apps = place.TryGetProperty("apps", out var appsValue) && appsValue.ValueKind == JsonValueKind.Array
                ? appsValue.EnumerateArray().Select(app => app.GetString() ?? string.Empty).ToList()
                : [];
            if (place.TryGetProperty("axChatLocal", out var key) && key.GetString() is { Length: > 0 } chatLocalKey)
            {
                chatLocal[chatLocalKey] = id;
            }

            places.Add(new Place(id, fields, apps));
        }

        return new Map(kinds, classes, places, chatLocal);
    }

    [Fact]
    public void Every_write_in_src_names_a_place_the_map_declares()
    {
        var (problems, written) = Check(WriteSites.Sources(SourceTexts.RepositoryRoot()), ReadMap());

        Assert.True(problems.Count == 0, "A write without its 'Data written, <place>:' comment, or naming a place docs/axKit/data-map.json does not declare:\n" + string.Join("\n", problems));
        Assert.Contains("app-settings", written);
    }

    [Fact]
    public void Every_place_of_the_map_is_written_somewhere()
    {
        var map = ReadMap();
        var (_, written) = Check(WriteSites.Sources(SourceTexts.RepositoryRoot()), map);

        var unwritten = map.Places.Select(place => place.Id).Where(id => !written.Contains(id)).ToList();

        Assert.True(unwritten.Count == 0, "A place of docs/axKit/data-map.json that no write in src names:\n" + string.Join("\n", unwritten));
    }

    [Fact]
    public void Every_member_that_names_no_place_still_writes()
    {
        var seen = new HashSet<(string, string)>();
        foreach (var (file, lines) in WriteSites.Sources(SourceTexts.RepositoryRoot()))
        {
            var namesInfoType = WriteSites.NamesInfoType(lines);
            for (var i = 0; i < lines.Length; i++)
            {
                if (IsWrite(lines[i], namesInfoType))
                {
                    seen.Add((file, WriteSites.MemberAt(lines, i).Member));
                }
            }
        }

        Assert.Empty(NotAPlace.Where(entry => !seen.Contains((entry.File, entry.Member))).Select(entry => $"{entry.File} {entry.Member} (listed, no write there now)"));
    }

    [Fact]
    public void The_map_is_whole()
    {
        var map = ReadMap();
        var apps = Dispatch.Apps.Select(app => app.Name).ToHashSet(StringComparer.Ordinal);
        using var flow = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axChatLocal", "data-flow.json")));
        var chatLocalPlaces = flow.RootElement.GetProperty("places").EnumerateArray().Select(place => place.GetProperty("key").GetString() ?? string.Empty).ToList();

        var problems = Problems(map, apps, chatLocalPlaces);

        Assert.True(problems.Count == 0, "docs/axKit/data-map.json does not hold:\n" + string.Join("\n", problems));
        Assert.Contains("settings", map.Kinds);
        Assert.Contains("secret", map.Classes);
    }

    [Fact]
    public void A_place_with_a_missing_field_another_kind_an_unknown_app_or_a_second_id_is_found()
    {
        const string text = """
            {
              "kinds": [ { "id": "settings" }, { "id": "log" } ],
              "classes": [ { "id": "settings" }, { "id": "personal" } ],
              "places": [
                { "id": "one-place", "what": "w", "path": "p", "kind": "settings", "class": "settings", "apps": ["every app"], "personal": "no", "protection": "x", "kept": "k" },
                { "id": "one-place", "what": "w", "path": "p", "kind": "settings", "class": "settings", "apps": ["axDown"], "personal": "no", "protection": "x", "kept": "k" },
                { "id": "No_Kebab", "what": "", "path": "p", "kind": "cache", "class": "personal", "apps": ["axNothing"], "personal": "maybe", "protection": "x", "kept": "k" },
                { "id": "no-apps", "what": "w", "path": "p", "kind": "log", "class": "personal", "apps": [], "personal": "yes: a path", "protection": "x", "kept": "k", "axChatLocal": "a place axChatLocal does not have" }
              ]
            }
            """;

        var problems = Problems(ParseMap(text), Dispatch.Apps.Select(app => app.Name).ToHashSet(StringComparer.Ordinal), ["the log"]);

        Assert.Equal(
            [
                "one-place: a second place of this id",
                "No_Kebab: the id is no lower-case words joined by hyphens",
                "No_Kebab: no what",
                "No_Kebab: the kind 'cache' is none of the file's kinds",
                "No_Kebab: 'axNothing' is no app of Dispatch.Apps and not 'every app'",
                "No_Kebab: personal starts with none of no, possible, yes",
                "no-apps: no apps",
                "no-apps: 'a place axChatLocal does not have' is no place of docs/axChatLocal/data-flow.json",
                "docs/axChatLocal/data-flow.json's place 'the log' is the axChatLocal of no place",
            ],
            problems);
    }

    [Fact]
    public void The_classes_are_the_five_of_DataClass_in_its_order()
    {
        // One list of classes for an app's window and for a place on the disk (the data audit, question 1): the file's
        // classes are DataClass's members, each written in lower-case words joined by hyphens.
        var members = Enum.GetNames<DataClass>().Select(ClassId).ToList();

        Assert.Equal(members, ReadMap().Classes);
        Assert.Equal(5, members.Count);
        Assert.Equal("user-content", ClassId(nameof(DataClass.UserContent)));
    }

    [Fact]
    public void A_place_without_a_class_or_with_one_outside_the_list_is_found()
    {
        const string text = """
            {
              "kinds": [ { "id": "settings" } ],
              "classes": [ { "id": "settings" }, { "id": "secret" } ],
              "places": [
                { "id": "has-one", "what": "w", "path": "p", "kind": "settings", "class": "secret", "apps": ["every app"], "personal": "yes: a key", "protection": "x", "kept": "k" },
                { "id": "no-class", "what": "w", "path": "p", "kind": "settings", "apps": ["every app"], "personal": "no", "protection": "x", "kept": "k" },
                { "id": "empty-class", "what": "w", "path": "p", "kind": "settings", "class": " ", "apps": ["every app"], "personal": "no", "protection": "x", "kept": "k" },
                { "id": "other-class", "what": "w", "path": "p", "kind": "settings", "class": "private", "apps": ["every app"], "personal": "no", "protection": "x", "kept": "k" },
                { "id": "case-class", "what": "w", "path": "p", "kind": "settings", "class": "Secret", "apps": ["every app"], "personal": "no", "protection": "x", "kept": "k" }
              ]
            }
            """;

        var problems = Problems(ParseMap(text), Dispatch.Apps.Select(app => app.Name).ToHashSet(StringComparer.Ordinal), []);

        Assert.Equal(
            [
                "no-class: no class",
                "empty-class: no class",
                "empty-class: the class ' ' is none of the file's classes",
                "other-class: the class 'private' is none of the file's classes",
                "case-class: the class 'Secret' is none of the file's classes",
            ],
            problems);
    }

    [Fact]
    public void A_planted_write_without_its_comment_or_with_a_place_not_declared_is_found()
    {
        (string, string[]) planted = ("src/AxDown/Planted.cs",
        [
            "File.WriteAllText(path, text);",
            "// Data written, a-cache-of-answers: a place the map does not declare.",
            "Directory.CreateDirectory(folder);",
            "SafeFile.WriteAllText(path, text);",
            "// Data written, app-settings: a place the map declares.",
            "SettingsFile.Change<EditorSettings>(path, change);",
            "Changes.Apply(parts); // Data written, item-lists: at the end of the line.",
            "var s = \"// Data written, app-settings: in a string\"; File.Delete(path);",
            "// Data written, the settings: axChatLocal's key, outside axChatLocal's folders.",
            "File.Move(from, to);",
        ]);

        var (problems, written) = Check([planted], ReadMap());

        Assert.Equal(
            [
                "src/AxDown/Planted.cs:1: a write without its 'Data written, <place>:' comment",
                "src/AxDown/Planted.cs:3: names 'a-cache-of-answers', which docs/axKit/data-map.json does not declare",
                "src/AxDown/Planted.cs:4: a write without its 'Data written, <place>:' comment",
                "src/AxDown/Planted.cs:8: a write without its 'Data written, <place>:' comment",
                "src/AxDown/Planted.cs:10: names 'the settings', which docs/axKit/data-map.json does not declare",
            ],
            problems);
        Assert.Equal(["a-cache-of-answers", "app-settings", "item-lists", "the settings"], written.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_read_a_declaration_and_a_write_in_a_string_are_no_write()
    {
        (string, string[]) planted = ("src/AxDown/Planted.cs",
        [
            "var text = File.ReadAllText(path);",
            "using var read = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);",
            "private static extern bool MoveFileExW(string from, string to, int flags);",
            "var words = \"a // File.WriteAllText(path)\";",
            "var said = \"SettingsFile.Change, the window's place\";",
            "// File.Delete(path) in a comment line",
            "/// <summary>SafeFile.WriteAllText(path, text) in a doc comment.</summary>",
        ]);

        Assert.Empty(Check([planted], ReadMap()).Problems);
    }

    [Fact]
    public void A_delete_on_an_object_counts_in_a_file_that_names_an_Info_type_and_nowhere_else()
    {
        // The finder's rule of WriteSites.InfoWrite: a call that changes the disk on any object, in a file that names
        // FileInfo, DirectoryInfo or FileSystemInfo; the same call in a file that names none (a list's, a registry key's)
        // is no write, and a member of the Info types that writes nothing, or an array's and a string's of the same
        // name, is none either.
        (string, string[]) pictures = ("src/AxDown/PlantedPictures.cs",
        [
            "var files = new DirectoryInfo(folder).GetFiles(pattern);",
            "foreach (var old in files)",
            "{",
            "    old.Delete();",
            "}",
            "made = source.CopyTo(target);",
            "item.MoveTo(destination);",
            "info.LastWriteTime = DateTime.Now;",
            "info.Refresh();",
            "preamble.CopyTo(all, 0);",
            "var plain = text.Replace(\"a\", \"b\");",
            "var name = info.Name;",
        ]);
        (string, string[]) list = ("src/AxDown/PlantedList.cs",
        [
            "var rows = new List<string>();",
            "rows.Delete(row);",
            "key.Delete();",
            "item.MoveTo(destination);",
        ]);

        var (problems, _) = Check([pictures, list], ReadMap());

        Assert.Equal(
            [
                "src/AxDown/PlantedPictures.cs:4: a write without its 'Data written, <place>:' comment",
                "src/AxDown/PlantedPictures.cs:6: a write without its 'Data written, <place>:' comment",
                "src/AxDown/PlantedPictures.cs:7: a write without its 'Data written, <place>:' comment",
                "src/AxDown/PlantedPictures.cs:8: a write without its 'Data written, <place>:' comment",
            ],
            problems);
        Assert.True(WriteSites.NamesInfoType(pictures.Item2));
        Assert.False(WriteSites.NamesInfoType(list.Item2));
        Assert.Equal("old.Delete(", WriteSites.WriteIn("    old.Delete();", namesInfoType: true)?.Value);
        Assert.Null(WriteSites.WriteIn("    old.Delete();", namesInfoType: false));
        // A name in a comment or a string is no naming of the type.
        Assert.False(WriteSites.NamesInfoType(["// a FileInfo in a comment", "var said = \"DirectoryInfo\";"]));
    }

    [Fact]
    public void A_shared_writers_own_line_names_no_place_and_axChatLocals_key_counts_in_its_folders()
    {
        (string, string[]) writer = ("src/AxKit.Core/SafeFile.cs",
        [
            "    private static void Write(string path, byte[] bytes)",
            "    {",
            "        File.Move(temporary, target);",
            "    }",
        ]);
        (string, string[]) chatLocal = ("src/AxChatLocal.Core/Planted.cs",
        [
            "// Data written, the connections' keys: axChatLocal's own key of the place.",
            "File.Delete(file);",
        ]);

        var (problems, written) = Check([writer, chatLocal], ReadMap());

        Assert.Empty(problems);
        Assert.Equal(["chat-keys"], written);
    }

    /// <summary>A member of <see cref="DataClass"/> as the map writes it: lower-case words joined by hyphens (<c>UserContent</c>, <c>user-content</c>).</summary>
    private static string ClassId(string member) => Regex.Replace(member, "(?<!^)([A-Z])", "-$1", RegexOptions.CultureInvariant).ToLowerInvariant();

    /// <summary>The problems of the map: every field there, a known kind, a known class and known apps, one place an id, and axChatLocal's keys each the axChatLocal of one place.</summary>
    private static List<string> Problems(Map map, IReadOnlySet<string> apps, IReadOnlyList<string> chatLocalPlaces)
    {
        var problems = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var place in map.Places)
        {
            if (!ids.Add(place.Id))
            {
                problems.Add($"{place.Id}: a second place of this id");
                continue;
            }

            if (!Id.IsMatch(place.Id))
            {
                problems.Add($"{place.Id}: the id is no lower-case words joined by hyphens");
            }

            problems.AddRange(Fields.Where(field => place.Fields[field].Trim().Length == 0).Select(field => $"{place.Id}: no {field}"));
            if (place.Fields["kind"].Length > 0 && !map.Kinds.Contains(place.Fields["kind"]))
            {
                problems.Add($"{place.Id}: the kind '{place.Fields["kind"]}' is none of the file's kinds");
            }

            if (place.Fields["class"].Length > 0 && !map.Classes.Contains(place.Fields["class"]))
            {
                problems.Add($"{place.Id}: the class '{place.Fields["class"]}' is none of the file's classes");
            }

            if (place.Apps.Count == 0)
            {
                problems.Add($"{place.Id}: no apps");
            }

            problems.AddRange(place.Apps.Where(app => app != "every app" && !apps.Contains(app)).Select(app => $"{place.Id}: '{app}' is no app of Dispatch.Apps and not 'every app'"));
            var personal = place.Fields["personal"];
            if (personal.Length > 0 && !(personal == "no" || personal.StartsWith("no:", StringComparison.Ordinal) || personal.StartsWith("possible:", StringComparison.Ordinal) || personal.StartsWith("yes:", StringComparison.Ordinal)))
            {
                problems.Add($"{place.Id}: personal starts with none of no, possible, yes");
            }
        }

        foreach (var (key, id) in map.ChatLocalKeys)
        {
            if (!chatLocalPlaces.Contains(key))
            {
                problems.Add($"{id}: '{key}' is no place of docs/axChatLocal/data-flow.json");
            }
        }

        problems.AddRange(chatLocalPlaces.Where(key => !map.ChatLocalKeys.ContainsKey(key)).Select(key => $"docs/axChatLocal/data-flow.json's place '{key}' is the axChatLocal of no place"));
        return problems;
    }

    /// <summary>Whether a line writes: a write <see cref="WriteSites"/> finds (<paramref name="namesInfoType"/> of the line's file, <see cref="WriteSites.NamesInfoType"/>), or a call of a shared writer in the line's code.</summary>
    private static bool IsWrite(string line, bool namesInfoType) =>
        WriteSites.WriteIn(line, namesInfoType) is not null || SharedWriterCall.IsMatch(WriteSites.CodeOf(line));

    /// <summary>
    /// The problems of the sources against the map, and the places their writes name. A write of a member of
    /// <see cref="NotAPlace"/> needs no comment; a comment anywhere names a place the map declares, by its id, or in
    /// axChatLocal's folders by axChatLocal's key.
    /// </summary>
    private static (List<string> Problems, HashSet<string> Written) Check(IEnumerable<(string File, string[] Lines)> sources, Map map)
    {
        var ids = map.Places.Select(place => place.Id).ToHashSet(StringComparer.Ordinal);
        var problems = new List<string>();
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (file, line, named, id) in Writes(sources, map))
        {
            if (named is null || id is null)
            {
                problems.Add($"{file}:{line}: a write without its 'Data written, <place>:' comment");
                continue;
            }

            written.Add(id);
            if (!ids.Contains(id))
            {
                problems.Add($"{file}:{line}: names '{named}', which docs/axKit/data-map.json does not declare");
            }
        }

        return (problems, written);
    }

    /// <summary>
    /// Every write of the sources that names its place, a member of <see cref="NotAPlace"/> left out: its file, its line
    /// (from 1), the name its comment gives (null for a write without one) and the id of the place that name stands for,
    /// in axChatLocal's folders by axChatLocal's key. The one reading of the writes, which <c>DataFlowsTests</c> uses too.
    /// </summary>
    internal static IEnumerable<(string File, int Line, string? Named, string? Id)> Writes(IEnumerable<(string File, string[] Lines)> sources, Map map)
    {
        foreach (var (file, lines) in sources)
        {
            var inChatLocal = file.StartsWith("src/AxChatLocal/", StringComparison.Ordinal) || file.StartsWith("src/AxChatLocal.Core/", StringComparison.Ordinal);
            var namesInfoType = WriteSites.NamesInfoType(lines);
            for (var i = 0; i < lines.Length; i++)
            {
                if (!IsWrite(lines[i], namesInfoType))
                {
                    continue;
                }

                var member = WriteSites.MemberAt(lines, i).Member;
                if (NotAPlace.Any(entry => entry.File == file && entry.Member == member))
                {
                    continue;
                }

                var named = MarkerOf(lines, i);
                var id = named is null ? null : inChatLocal && map.ChatLocalKeys.TryGetValue(named, out var place) ? place : named;
                yield return (file, i + 1, named, id);
            }
        }
    }

    /// <summary>The place a write's comment names: in the comment at the line's end, or in the comment lines right above it (a doc comment is none).</summary>
    private static string? MarkerOf(string[] lines, int at)
    {
        if (Marker.Match(WriteSites.CommentOf(lines[at])) is { Success: true } same)
        {
            return same.Groups[1].Value.Trim();
        }

        for (var i = at - 1; i >= 0 && lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal) && !lines[i].TrimStart().StartsWith("///", StringComparison.Ordinal); i--)
        {
            if (Marker.Match(lines[i]) is { Success: true } above)
            {
                return above.Groups[1].Value.Trim();
            }
        }

        return null;
    }
}

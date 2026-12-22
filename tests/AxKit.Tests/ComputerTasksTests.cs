using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The tasks a person does on a computer (docs/axKit/computer-tasks.json, written into docs/why/tasks.md by
/// tools/computer-tasks.ps1): every task has an id of its own, the twenty told in depth are T01 to T20 with their
/// estimate, every kind of help is one of the file's closed list, every reach one of the three with the apps of
/// <see cref="Dispatch.Apps"/>, and the file holds none of the words that must never leave its private source.
/// </summary>
[Trait("Holds", "documents")]
public sealed class ComputerTasksTests
{
    private static JsonDocument Read() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "computer-tasks.json")));

    private static string Text(JsonElement task, string name) =>
        task.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;

    private static HashSet<string> Ids(JsonElement root, string list) =>
        [.. root.GetProperty(list).EnumerateArray().Select(entry => entry.GetProperty("id").GetString()!)];

    [Fact]
    public void Every_task_has_an_id_of_its_own_and_the_twenty_told_in_depth_carry_their_estimate()
    {
        using var document = Read();
        var root = document.RootElement;
        var categories = Ids(root, "categories");
        var problems = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var deep = new List<string>();
        foreach (var task in root.GetProperty("tasks").EnumerateArray())
        {
            var id = Text(task, "id");
            if (!seen.Add(id))
            {
                problems.Add($"{id}: the id of two tasks");
            }

            var category = Text(task, "category");
            if (!categories.Contains(category))
            {
                problems.Add($"{id}: the category '{category}' is none of the file's");
            }

            foreach (var field in new[] { "title", "bySight", "byScreenReader" })
            {
                if (Text(task, field).Trim().Length == 0)
                {
                    problems.Add($"{id}: no {field}");
                }
            }

            var depth = Text(task, "depth");
            var hasTimes = task.TryGetProperty("timesSlower", out var times);
            if (depth == "in depth")
            {
                deep.Add(id);
                var numbers = hasTimes && times.TryGetProperty("low", out _) && times.TryGetProperty("high", out _);
                var impossible = hasTimes && times.TryGetProperty("impossible", out var flag) && flag.GetBoolean();
                if (!numbers && !impossible)
                {
                    problems.Add($"{id}: told in depth, with neither low and high nor impossible");
                }
            }
            else if (depth == "short")
            {
                if (hasTimes)
                {
                    problems.Add($"{id}: short, with an estimate only the tasks told in depth carry");
                }

                if (Text(task, "group").Trim().Length == 0)
                {
                    problems.Add($"{id}: short, with no group");
                }

                // The report's own number, whose letter is its category: A.1.1 is in A.
                if (!Regex.IsMatch(id, @"^[A-Z]\.\d+\.\d+$") || !id.StartsWith(category + ".", StringComparison.Ordinal))
                {
                    problems.Add($"{id}: not the report's number in its category {category}");
                }
            }
            else
            {
                problems.Add($"{id}: the depth '{depth}' is neither 'in depth' nor 'short'");
            }

            if (!task.TryGetProperty("private", out var isPrivate) || isPrivate.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                problems.Add($"{id}: no private, true or false");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal(Enumerable.Range(1, 20).Select(number => $"T{number:00}"), deep.Order(StringComparer.Ordinal));
        // Whether the maintainer has confirmed the places in axKit: false until he has (the page says which).
        Assert.True(root.GetProperty("placementsConfirmed").ValueKind is JsonValueKind.True or JsonValueKind.False);
    }

    [Fact]
    public void Every_kind_of_help_and_every_reach_is_one_of_the_files_lists_and_every_app_one_of_the_bundle()
    {
        using var document = Read();
        var root = document.RootElement;
        var kinds = Ids(root, "whatCloses");
        Assert.Equal(
            new[] { "acting for the user", "description of an image", "natural language to code or query", "reflowing a document", "search by meaning", "speech to text", "summary", "watching the screen" },
            kinds.Order(StringComparer.Ordinal));
        Assert.Equal(new[] { "in part", "not yet", "reaches" }, Ids(root, "reach").Order(StringComparer.Ordinal));
        var apps = Dispatch.Apps.Select(app => app.Name).ToHashSet(StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var task in root.GetProperty("tasks").EnumerateArray())
        {
            var id = Text(task, "id");
            var named = task.GetProperty("whatCloses").EnumerateArray().Select(kind => kind.GetString()!).ToList();
            if (named.Count == 0)
            {
                problems.Add($"{id}: names no kind of help");
            }

            problems.AddRange(named.Where(kind => !kinds.Contains(kind)).Select(kind => $"{id}: the kind of help '{kind}' is none of the file's"));
            var axKit = task.GetProperty("axKit");
            var reach = Text(axKit, "reach");
            var how = Text(axKit, "how").Trim();
            var its = axKit.GetProperty("apps").EnumerateArray().Select(app => app.GetString()!).ToList();
            problems.AddRange(its.Where(app => !apps.Contains(app)).Select(app => $"{id}: '{app}' is no app of Dispatch.Apps"));
            if (reach == "not yet")
            {
                if (its.Count > 0 || how.Length > 0)
                {
                    problems.Add($"{id}: not reached yet, and names apps or a sentence");
                }
            }
            else if (reach is "reaches" or "in part")
            {
                if (its.Count == 0 || how.Length == 0)
                {
                    problems.Add($"{id}: {reach}, without its apps or its sentence");
                }
            }
            else
            {
                problems.Add($"{id}: the reach '{reach}' is none of the three");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>The file and the pages written from it.</summary>
    private static readonly string[][] Written =
        [["docs", "axKit", "computer-tasks.json"], ["docs", "why", "tasks.md"], ["docs", "why", "benchmark.md"], ["docs", "why", "benchmark.json"]];

    /// <summary>
    /// The source is a private document. Here an at sign alone is tested; the private details of the source are held
    /// in a file outside the repository (<c>private-terms.txt</c> of the management repository beside it, one regular
    /// expression a line, a line starting with # a comment), checked when that file is there and passed over where it
    /// is not (GitHub's build, another computer).
    /// </summary>
    [Fact]
    public void The_file_and_its_pages_hold_none_of_the_words_that_never_leave_its_source()
    {
        var root = SourceTexts.RepositoryRoot();
        var patterns = new List<Regex> { new("@") };
        foreach (var line in PrivateTerms(root))
        {
            patterns.Add(new Regex(@"\b(" + line + @")\b", RegexOptions.IgnoreCase));
        }

        var problems = new List<string>();
        foreach (var path in Written)
        {
            var file = Path.Combine([root, .. path]);
            if (!File.Exists(file))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            // The count alone is said, never the word, so that a failing build prints nothing private.
            var count = patterns.Sum(pattern => pattern.Matches(text).Count);
            if (count > 0)
            {
                problems.Add($"{string.Join('/', path)}: {count} word(s) that must never leave the source");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// The private terms, read from <c>axkit-management/private-terms.txt</c> beside the repository or beside a folder
    /// above it (a worktree lies inside the checkout); none when no such file is there.
    /// </summary>
    private static IEnumerable<string> PrivateTerms(string root)
    {
        for (var folder = new DirectoryInfo(root); folder?.Parent is { } parent; folder = parent)
        {
            var file = Path.Combine(parent.FullName, "axkit-management", "private-terms.txt");
            if (File.Exists(file))
            {
                return File.ReadAllLines(file).Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')).ToList();
            }
        }

        return [];
    }
}

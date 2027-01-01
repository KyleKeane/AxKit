using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The rules of docs/axKit/rules.json as a tree (the maintainer's command of 2026-12-25: every core contract under the
/// values it serves, each held in five layers). The file's closed list of values each has an id, a statement, a
/// principle and the documents of its principle, which exist, and at least one rule under it; every rule names one
/// value of the list and writes its layers: the principle ("stated"), its tables and its code (each a list of paths
/// from the repository's top that exist, or one text "none: &lt;why&gt;"). Its checks (the test classes that say they hold
/// it, and a test class named under "others") and its tooling (the scripts, hooks, rows of the guard, files of the
/// build and workflows of GitHub under "others") come from the holders, and the file says "none: &lt;why&gt;" for either
/// exactly when it has nothing. tools/rules.ps1 prints the tree from the same file and its -Check holds the same; the
/// planted case below shows each refusal.
/// <para>
/// Every rule also says what holds it in release 6, in its "release6" (the maintainer, 2026-12-31): the contract tables
/// that will hold it, or why none can; the check that takes the place of today's with its step of docs/axKit/plan.md,
/// or that today's stays; what enforces it; and, where nothing holds the rule or a part of it, that it is unheld, with
/// the open item that builds its holder. Care is never a holder. The second planted case shows each refusal.
/// </para>
/// </summary>
[Trait("Holds", "procedure")]
public sealed class RulesTreeTests
{
    private static string Root => SourceTexts.RepositoryRoot();

    /// <summary>A test class's line that says which rule it holds.</summary>
    private static readonly Regex HoldsLine = new(@"\[Trait\(""Holds"",\s*""([^""]+)""\)\]", RegexOptions.CultureInvariant);

    /// <summary>The kinds of holder under "others" that make the fourth layer, the tooling; care is in no layer.</summary>
    private static readonly string[] ToolingKinds = ["hook", "script", "guard", "file", "github"];

    /// <summary>When a rule or a part of it is unheld, by the steps of docs/axKit/plan.md: "now", "now to step 5", "from step 3 to step 4".</summary>
    private static readonly Regex UnheldWhen = new("^(now( to step [1-7])?|from step [1-7] to step [1-7])$", RegexOptions.CultureInvariant);

    [Fact]
    public void Every_rule_names_one_value_and_writes_its_five_layers()
    {
        var problems = TreeProblems(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "rules.json")), HeldByTestClasses(), InRepository);
        Assert.True(problems.Count == 0, "docs/axKit/rules.json is not a whole tree:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void A_rule_without_its_value_a_layer_or_a_path_that_exists_is_refused()
    {
        const string planted = """
            {
              "values": [
                { "id": "v", "statement": "A value.", "principle": "CLAUDE.md", "documents": [ "CLAUDE.md" ] },
                { "id": "lonely", "statement": "A value no rule serves.", "principle": "CLAUDE.md", "documents": [ "CLAUDE.md" ] },
                { "id": "lost", "statement": "A value whose document went.", "principle": "gone.md", "documents": [ "gone.md" ] }
              ],
              "rules": [
                { "id": "whole", "value": "v", "stated": "here", "layers": { "tables": [ "docs/table.json" ], "code": "none: governs no code" }, "others": [ { "kind": "script", "name": "tools/a.ps1" } ] },
                { "id": "stray", "value": "w", "stated": "here", "layers": { "tables": [ "docs/table.json" ], "code": [ "src" ] }, "others": [ { "kind": "hook", "name": "tools/hooks/h" } ] },
                { "id": "no-tables", "value": "v", "stated": "here", "layers": { "code": [ "src" ] }, "others": [ { "kind": "guard", "name": "G1" } ] },
                { "id": "gone-path", "value": "v", "stated": "here", "layers": { "tables": [ "docs/gone.json" ], "code": [ "src" ] }, "others": [ { "kind": "file", "name": "f" } ] },
                { "id": "bare-none", "value": "v", "stated": "here", "layers": { "tables": [ "docs/table.json" ], "code": "none:" }, "others": [ { "kind": "github", "name": "g" } ] },
                { "id": "no-tooling", "value": "v", "stated": "here", "layers": { "tables": [ "docs/table.json" ], "code": [ "src" ] }, "others": [ { "kind": "care", "name": "CLAUDE.md" } ] },
                { "id": "stale-checks", "value": "lost", "stated": "here", "layers": { "tables": [ "docs/table.json" ], "code": [ "src" ], "checks": "none: no test" }, "others": [ { "kind": "script", "name": "tools/a.ps1" } ] },
                { "id": "untested", "value": "v", "stated": "here", "layers": { "tables": [ "docs/table.json" ], "code": [ "src" ] }, "others": [ { "kind": "script", "name": "tools/a.ps1" } ] }
              ]
            }
            """;
        var held = new HashSet<string>(["whole", "stray", "no-tables", "gone-path", "bare-none", "no-tooling", "stale-checks"], StringComparer.Ordinal);
        var there = new HashSet<string>(["CLAUDE.md", "docs/table.json", "src"], StringComparer.Ordinal);

        var problems = TreeProblems(planted, held, there.Contains);

        Assert.DoesNotContain(problems, problem => problem.StartsWith("whole:", StringComparison.Ordinal));
        string[] expected =
            [
                "value 'lonely': no rule under it",
                "value 'lost': the document 'gone.md' is not in the repository",
                "stray: the value 'w' is not one of the file's values",
                "no-tables: no layer 'tables': its paths, or \"none: <why>\"",
                "gone-path: the layer 'tables' names 'docs/gone.json', which is not in the repository",
                "bare-none: the layer 'code' is neither paths nor \"none: <why>\"",
                "no-tooling: nothing in the layer 'tooling', and no \"none: <why>\" for it",
                "stale-checks: the layer 'checks' is written as none, and something holds it",
                "untested: nothing in the layer 'checks', and no \"none: <why>\" for it",
            ];
        Assert.Equal(expected.Order(StringComparer.Ordinal), problems.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Every_rule_names_its_table_its_next_check_and_what_enforces_it_in_release_6()
    {
        var problems = Release6Problems(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "rules.json")), HeldByTestClasses(), OpenItemTitles());
        Assert.True(problems.Count == 0, "docs/axKit/rules.json does not say what holds each rule in release 6:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void A_rule_without_its_table_its_next_check_its_enforcement_or_its_item_is_refused()
    {
        const string planted = """
            {
              "contracts": [ { "id": "keys" }, { "id": "pieces" } ],
              "enforcers": [ { "id": "test" }, { "id": "care" } ],
              "rules": [
                { "id": "whole", "release6": { "contract": { "keys": "every row" }, "next": [ { "step": 4, "check": "a test" } ], "enforced": [ "test" ], "unheld": [ { "when": "from step 3 to step 4", "what": "a part", "item": "the open item" } ] } },
                { "id": "whole-in-words", "release6": { "contract": "none: it governs the work", "next": "stays: it reads every file", "enforced": [ "test", "care" ] } },
                { "id": "unheld-now", "release6": { "contract": { "pieces": "every row" }, "next": "none: no check can see it", "enforced": [ "care" ], "unheld": [ { "when": "now to step 5", "what": "the whole rule", "item": "the open item" } ] } },
                { "id": "nothing-said" },
                { "id": "no-table", "release6": { "next": "stays: it reads every file", "enforced": [ "test" ] } },
                { "id": "bare-table", "release6": { "contract": "none:", "next": "stays: it reads every file", "enforced": [ "test" ] } },
                { "id": "strange-table", "release6": { "contract": { "colours": "every row" }, "next": "stays: it reads every file", "enforced": [ "test" ] } },
                { "id": "silent-table", "release6": { "contract": { "keys": "" }, "next": "stays: it reads every file", "enforced": [ "test" ] } },
                { "id": "no-next", "release6": { "contract": { "keys": "every row" }, "enforced": [ "test" ] } },
                { "id": "empty-next", "release6": { "contract": { "keys": "every row" }, "next": [], "enforced": [ "test" ] } },
                { "id": "no-step", "release6": { "contract": { "keys": "every row" }, "next": [ { "check": "a test" } ], "enforced": [ "test" ] } },
                { "id": "step-eight", "release6": { "contract": { "keys": "every row" }, "next": [ { "step": 8, "check": "a test" } ], "enforced": [ "test" ] } },
                { "id": "not-enforced", "release6": { "contract": { "keys": "every row" }, "next": "stays: it reads every file", "enforced": [] } },
                { "id": "strange-enforcer", "release6": { "contract": { "keys": "every row" }, "next": "stays: it reads every file", "enforced": [ "hope" ] } },
                { "id": "care-alone", "release6": { "contract": { "keys": "every row" }, "next": "stays: it reads every file", "enforced": [ "care" ] } },
                { "id": "held-by-none", "release6": { "contract": { "keys": "every row" }, "next": "stays: it reads every file", "enforced": [ "test" ], "unheld": [ { "when": "from step 3 to step 4", "what": "a part", "item": "the open item" } ] }, "others": [ { "kind": "care", "name": "CLAUDE.md" } ] },
                { "id": "some-day", "release6": { "contract": { "keys": "every row" }, "next": "stays: it reads every file", "enforced": [ "test" ], "unheld": [ { "when": "some day", "what": "a part", "item": "the open item" } ] } },
                { "id": "no-item", "release6": { "contract": { "keys": "every row" }, "next": "stays: it reads every file", "enforced": [ "test" ], "unheld": [ { "when": "now", "what": "a part" } ] } },
                { "id": "closed-item", "release6": { "contract": { "keys": "every row" }, "next": "stays: it reads every file", "enforced": [ "test" ], "unheld": [ { "when": "now", "what": "a part", "item": "an item that is done" } ] } }
              ]
            }
            """;
        using var document = JsonDocument.Parse(planted);
        var held = document.RootElement.GetProperty("rules").EnumerateArray().Select(rule => Text(rule, "id")).Where(id => id is not ("held-by-none" or "unheld-now")).ToHashSet(StringComparer.Ordinal);

        var problems = Release6Problems(planted, held, ["axKit: the open item, in its own words"]);

        string[] expected =
            [
                "nothing-said: no release6",
                "no-table: no contract table and no \"none: <why>\"",
                "bare-table: no contract table and no \"none: <why>\"",
                "strange-table: the contract table 'colours' is not one of the file's contracts",
                "silent-table: nothing said of what stands in the contract table 'keys'",
                "no-next: no next check, no \"stays: <why>\" and no \"none: <why>\"",
                "empty-next: no next check, no \"stays: <why>\" and no \"none: <why>\"",
                "no-step: a next check without its words or its step of 1 to 7",
                "step-eight: a next check without its words or its step of 1 to 7",
                "not-enforced: nothing said of what enforces it",
                "strange-enforcer: 'hope' is not one of the file's enforcers",
                "care-alone: held or enforced by nothing but care, and not said to be unheld now",
                "held-by-none: held or enforced by nothing but care, and not said to be unheld now",
                "some-day: an unheld part without its when, its what or its item",
                "no-item: an unheld part without its when, its what or its item",
                "closed-item: unheld, and 'an item that is done' names no open item of the priorities list",
            ];
        Assert.Equal(expected.Order(StringComparer.Ordinal), problems.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The titles of the open items of the priorities list beside the repository or beside a folder above it (a worktree
    /// lies inside the checkout), read as <see cref="RolesTests"/> reads them; null where no list is there (GitHub's
    /// build, another computer), and the items an "unheld" names are then not looked up. No title is ever printed.
    /// </summary>
    private static List<string>? OpenItemTitles()
    {
        for (var folder = new DirectoryInfo(Root); folder.Parent is { } parent; folder = parent)
        {
            var list = Path.Combine(parent.FullName, "axkit-management", "priorities");
            if (!Directory.Exists(list))
            {
                continue;
            }

            var titles = new List<string>();
            foreach (var file in Directory.GetFiles(list, "*.json").Where(file => Path.GetFileName(file) != "list.json"))
            {
                try
                {
                    using var item = JsonDocument.Parse(File.ReadAllText(file));
                    if (item.RootElement.ValueKind == JsonValueKind.Object && !(item.RootElement.TryGetProperty("Done", out var done) && done.ValueKind == JsonValueKind.True))
                    {
                        var title = Text(item.RootElement, "Title");
                        titles.Add(title.Length > 0 ? title : Path.GetFileNameWithoutExtension(file));
                    }
                }
                catch (JsonException)
                {
                    // An item that does not read is reported by the list's own scripts; here it is no open item.
                }
            }

            return titles;
        }

        return null;
    }

    /// <summary>
    /// Every way a rule falls short in what it says of release 6: no contract table of the file's closed list and no
    /// reason, no next check with its step and no word that today's stays, nothing of the closed list that enforces it,
    /// an unheld part without its when, its what or an open item, or a rule that care alone holds or enforces and that
    /// does not say it is unheld now. <paramref name="openItems"/> null looks no item up.
    /// </summary>
    private static List<string> Release6Problems(string json, IReadOnlySet<string> heldByTests, IReadOnlyList<string>? openItems)
    {
        using var document = JsonDocument.Parse(json);
        var contracts = document.RootElement.GetProperty("contracts").EnumerateArray().Select(one => Text(one, "id")).ToHashSet(StringComparer.Ordinal);
        var enforcers = document.RootElement.GetProperty("enforcers").EnumerateArray().Select(one => Text(one, "id")).ToHashSet(StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var rule in document.RootElement.GetProperty("rules").EnumerateArray())
        {
            var id = Text(rule, "id");
            if (!rule.TryGetProperty("release6", out var next) || next.ValueKind != JsonValueKind.Object)
            {
                problems.Add($"{id}: no release6");
                continue;
            }

            var tables = next.TryGetProperty("contract", out var contract) && contract.ValueKind == JsonValueKind.Object ? contract.EnumerateObject().ToList() : [];
            if (tables.Count == 0 && !IsNone(Text(next, "contract")))
            {
                problems.Add($"{id}: no contract table and no \"none: <why>\"");
            }

            problems.AddRange(tables.Where(table => !contracts.Contains(table.Name)).Select(table => $"{id}: the contract table '{table.Name}' is not one of the file's contracts"));
            problems.AddRange(tables.Where(table => table.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(table.Value.GetString())).Select(table => $"{id}: nothing said of what stands in the contract table '{table.Name}'"));

            var checks = Entries(next, "next");
            var said = Text(next, "next");
            if (checks.Count == 0 && !IsNone(said) && !(said.StartsWith("stays: ", StringComparison.Ordinal) && said[7..].Trim().Length > 0))
            {
                problems.Add($"{id}: no next check, no \"stays: <why>\" and no \"none: <why>\"");
            }

            problems.AddRange(checks.Where(check => Text(check, "check").Length == 0 || !(check.TryGetProperty("step", out var step) && step.ValueKind == JsonValueKind.Number && step.TryGetInt32(out var number) && number is >= 1 and <= 7)).Select(_ => $"{id}: a next check without its words or its step of 1 to 7"));

            var enforced = Entries(next, "enforced").Select(one => one.GetString() ?? string.Empty).ToList();
            if (enforced.Count == 0)
            {
                problems.Add($"{id}: nothing said of what enforces it");
            }

            problems.AddRange(enforced.Where(one => !enforcers.Contains(one)).Select(one => $"{id}: '{one}' is not one of the file's enforcers"));

            var unheld = Entries(next, "unheld");
            foreach (var part in unheld)
            {
                var item = Text(part, "item").Trim();
                if (!UnheldWhen.IsMatch(Text(part, "when")) || Text(part, "what").Trim().Length == 0 || item.Length == 0)
                {
                    problems.Add($"{id}: an unheld part without its when, its what or its item");
                }
                else if (openItems is not null && !openItems.Any(title => title.Contains(item, StringComparison.OrdinalIgnoreCase)))
                {
                    problems.Add($"{id}: unheld, and '{item}' names no open item of the priorities list");
                }
            }

            var held = heldByTests.Contains(id) || Entries(rule, "others").Any(other => Text(other, "kind") is var kind && (kind == "test" || ToolingKinds.Contains(kind)));
            var careAlone = enforced.Count > 0 && enforced.All(one => one == "care");
            if ((!held || careAlone) && !unheld.Any(part => Text(part, "when").StartsWith("now", StringComparison.Ordinal)))
            {
                problems.Add($"{id}: held or enforced by nothing but care, and not said to be unheld now");
            }
        }

        return problems;
    }

    /// <summary>The entries of a member that is a list; none where it is not there or is no list.</summary>
    private static List<JsonElement> Entries(JsonElement element, string name) =>
        element.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().ToList() : [];

    /// <summary>Whether a path from the repository's top is a file or a folder there.</summary>
    private static bool InRepository(string path)
    {
        var full = Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(full) || Directory.Exists(full);
    }

    /// <summary>The ids every test class of the test projects says it holds, as tools/rules.ps1 reads them.</summary>
    private static HashSet<string> HeldByTestClasses()
    {
        var held = new HashSet<string>(StringComparer.Ordinal);
        foreach (var project in Directory.GetDirectories(Path.Combine(Root, "tests"), "*.Tests"))
        {
            foreach (var file in Directory.GetFiles(project, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(project, file).Replace('\\', '/');
                if (relative.StartsWith("bin/", StringComparison.Ordinal) || relative.StartsWith("obj/", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Match match in HoldsLine.Matches(File.ReadAllText(file)))
                {
                    held.Add(match.Groups[1].Value);
                }
            }
        }

        return held;
    }

    /// <summary>
    /// Every way the tree of the file falls short: a value without its words, its documents or a rule under it, or
    /// written twice; a rule whose value is not of the list, without its principle, or whose layers are missing, empty,
    /// neither paths nor "none: &lt;why&gt;", name a path that is not there, or say none for its checks or its tooling
    /// when something holds it (or say nothing when nothing does). <paramref name="heldByTests"/> is the set of rule ids
    /// the test classes say they hold.
    /// </summary>
    private static List<string> TreeProblems(string json, IReadOnlySet<string> heldByTests, Func<string, bool> exists)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var problems = new List<string>();
        var values = new HashSet<string>(StringComparer.Ordinal);
        var served = new HashSet<string>(StringComparer.Ordinal);
        if (!root.TryGetProperty("values", out var valueList) || valueList.ValueKind != JsonValueKind.Array || valueList.GetArrayLength() == 0)
        {
            problems.Add("the file has no values");
        }
        else
        {
            foreach (var value in valueList.EnumerateArray())
            {
                var id = Text(value, "id");
                if (id.Length == 0 || Text(value, "statement").Length == 0 || Text(value, "principle").Length == 0)
                {
                    problems.Add($"value '{id}': an id, a statement and a principle each");
                }

                if (!values.Add(id))
                {
                    problems.Add($"value '{id}': written twice");
                }

                var documents = value.TryGetProperty("documents", out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().Select(each => each.GetString() ?? string.Empty).ToList() : [];
                if (documents.Count == 0)
                {
                    problems.Add($"value '{id}': no document of its principle");
                }

                problems.AddRange(documents.Where(path => !exists(path)).Select(path => $"value '{id}': the document '{path}' is not in the repository"));
            }
        }

        foreach (var rule in root.GetProperty("rules").EnumerateArray())
        {
            var id = Text(rule, "id");
            var value = Text(rule, "value");
            served.Add(value);
            if (!values.Contains(value))
            {
                problems.Add($"{id}: the value '{value}' is not one of the file's values");
            }

            if (Text(rule, "stated").Length == 0)
            {
                problems.Add($"{id}: no principle, where the rule is stated");
            }

            if (!rule.TryGetProperty("layers", out var layers) || layers.ValueKind != JsonValueKind.Object)
            {
                problems.Add($"{id}: no layers");
                continue;
            }

            foreach (var name in new[] { "tables", "code" })
            {
                if (LayerProblem(id, name, layers, exists) is { } problem)
                {
                    problems.Add(problem);
                }
            }

            var others = rule.TryGetProperty("others", out var otherList) && otherList.ValueKind == JsonValueKind.Array ? otherList.EnumerateArray().Select(other => Text(other, "kind")).ToList() : [];
            HeldLayer(id, "checks", heldByTests.Contains(id) || others.Contains("test"), layers, problems);
            HeldLayer(id, "tooling", others.Any(kind => ToolingKinds.Contains(kind)), layers, problems);
        }

        problems.AddRange(values.Where(value => !served.Contains(value)).Select(value => $"value '{value}': no rule under it"));
        return problems;
    }

    /// <summary>A layer written in the file: a list of paths that are all there, or one text "none: &lt;why&gt;".</summary>
    private static string? LayerProblem(string id, string name, JsonElement layers, Func<string, bool> exists)
    {
        if (!layers.TryGetProperty(name, out var layer))
        {
            return $"{id}: no layer '{name}': its paths, or \"none: <why>\"";
        }

        if (layer.ValueKind == JsonValueKind.String)
        {
            return IsNone(layer.GetString()) ? null : $"{id}: the layer '{name}' is neither paths nor \"none: <why>\"";
        }

        if (layer.ValueKind != JsonValueKind.Array || layer.GetArrayLength() == 0)
        {
            return $"{id}: the layer '{name}' is neither paths nor \"none: <why>\"";
        }

        var missing = layer.EnumerateArray().Select(path => path.GetString() ?? string.Empty).FirstOrDefault(path => path.Trim().Length == 0 || !exists(path));
        return missing is null ? null : $"{id}: the layer '{name}' names '{missing}', which is not in the repository";
    }

    /// <summary>A layer that comes from the holders: written in the file as "none: &lt;why&gt;" exactly when nothing is in it.</summary>
    private static void HeldLayer(string id, string name, bool held, JsonElement layers, List<string> problems)
    {
        var written = layers.TryGetProperty(name, out var layer);
        if (!held && !(written && layer.ValueKind == JsonValueKind.String && IsNone(layer.GetString())))
        {
            problems.Add($"{id}: nothing in the layer '{name}', and no \"none: <why>\" for it");
        }

        if (held && written)
        {
            problems.Add($"{id}: the layer '{name}' is written as none, and something holds it");
        }
    }

    private static bool IsNone(string? text) => text is not null && text.StartsWith("none: ", StringComparison.Ordinal) && text[6..].Trim().Length > 0;

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
}

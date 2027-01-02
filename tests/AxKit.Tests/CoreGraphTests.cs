using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using AxKit.Core;
using AxKit.Core.Contracts;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/Core</c>, the checker of the core (docs/axKit/core-graph.md), built into a folder of its own: the repository's
/// core holds but for what waits by name, every known damage is refused by the law that must refuse it, and the program
/// stands alone. Its walks, its circles and its cut are each run beside the second checker that weighs their evidence, on
/// small graphs whose answer is known by hand and on every graph of up to four nodes, against a plain count by force.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class CoreGraphTests(CoreGraphTests.Built built) : IClassFixture<CoreGraphTests.Built>
{
    private static readonly string Root = SourceTexts.RepositoryRoot();

    /// <summary>The checker built once for the class, its code loaded from the bytes so that the folder can be deleted.</summary>
    public sealed class Built : IDisposable
    {
        private readonly TempFolder _folder = new("core-graph");
        private readonly string _program;

        public Built()
        {
            var start = new ProcessStartInfo("dotnet");
            foreach (var argument in new[] { "build", Path.Combine(Root, "tools", "Core", "Core.csproj"), "-c", "Release", "--artifacts-path", _folder.Path, "--nologo", "-v", "q", "--disable-build-servers" })
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            var folder = Path.Combine(_folder.Path, "bin", "Core", "release");
            _program = Path.Combine(folder, "Core.exe");
            var code = Assembly.Load(File.ReadAllBytes(Path.Combine(folder, "Core.dll")));
            Web = code.GetType("Core.Laws.Web", throwOnError: true)!;
            Search = Method(code, "Core.Laws.Reach", "Search");
            Find = Method(code, "Core.Laws.Circle", "Find");
            AllCircles = Method(code, "Core.Laws.Circle", "All");
            Rows = Method(code, "Core.Read.ContractRows", "Rows");
            ByTakingOut = Method(code, "Core.Laws.OneCheck", "ByTakingOut");
            ByFlow = Method(code, "Core.Laws.OneCheck", "ByFlow");
            IsPath = Method(code, "Core.Proof", "IsPath");
            IsClosed = Method(code, "Core.Proof", "IsClosed");
            IsOrder = Method(code, "Core.Proof", "IsOrder");
            IsCircle = Method(code, "Core.Proof", "IsCircle");
        }

        public Type Web { get; }

        public MethodInfo Search { get; }

        public MethodInfo Find { get; }

        public MethodInfo AllCircles { get; }

        public MethodInfo Rows { get; }

        public MethodInfo ByTakingOut { get; }

        public MethodInfo ByFlow { get; }

        public MethodInfo IsPath { get; }

        public MethodInfo IsClosed { get; }

        public MethodInfo IsOrder { get; }

        public MethodInfo IsCircle { get; }

        public ProcessResult Run(params string[] arguments) => RunIn(Root, arguments);

        public ProcessResult RunIn(string folder, params string[] arguments)
        {
            var start = new ProcessStartInfo(_program) { WorkingDirectory = folder };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.False(result.TimedOut, "the checker of the core did not end");
            return result;
        }

        public void Dispose() => _folder.Dispose();

        private static MethodInfo Method(Assembly code, string type, string name) =>
            code.GetType(type, throwOnError: true)!.GetMethod(name) ?? throw new InvalidOperationException($"{type} has no {name}.");
    }

    /// <summary>A small graph, asked of the checker and counted by force beside it.</summary>
    private sealed class Small(Built built, int count, IReadOnlyList<(int From, int To)> edges)
    {
        private readonly object _web = Activator.CreateInstance(built.Web, count, edges.Select(edge => edge.From).ToArray(), edges.Select(edge => edge.To).ToArray())!;

        public (bool Found, int[] Evidence) Search(int start, bool[] goal, int without = -1) => ((bool, int[]))built.Search.Invoke(null, [_web, start, goal, without])!;

        public (bool Has, int[] Evidence) Circle() => ((bool, int[]))built.Find.Invoke(null, [_web])!;

        public List<int[]> Circles() => [.. ((IEnumerable)built.AllCircles.Invoke(null, [_web])!).Cast<ITuple>().Select(one => (int[])one[0]!)];

        public int ByTakingOut(int start, bool[] isCheck) => (int)built.ByTakingOut.Invoke(null, [_web, start, isCheck])!;

        public int ByFlow(int start, bool[] isCheck) => (int)built.ByFlow.Invoke(null, [_web, start, isCheck])!;

        public bool IsPath(int start, bool[] goal, params int[] path) => (bool)built.IsPath.Invoke(null, [_web, start, goal, path])!;

        public bool IsClosed(int start, bool[] goal, int[] set, int without = -1) => (bool)built.IsClosed.Invoke(null, [_web, start, goal, set, without])!;

        public bool IsOrder(params int[] order) => (bool)built.IsOrder.Invoke(null, [_web, order])!;

        public bool IsCircle(params int[] circle) => (bool)built.IsCircle.Invoke(null, [_web, circle])!;

        /// <summary>By force: which node comes to which in one step or more, with one node taken out; steps are added until none is new.</summary>
        public bool[,] Comes(int without = -1)
        {
            var comes = new bool[count, count];
            for (var round = 0; round <= count; round++)
            {
                foreach (var (from, to) in edges.Where(edge => edge.From != without && edge.To != without))
                {
                    comes[from, to] = true;
                    for (var first = 0; first < count; first++)
                    {
                        comes[first, to] |= comes[first, from];
                    }
                }
            }

            return comes;
        }
    }

    /// <summary>Every graph of so many nodes, a node that leads to itself among them where it is asked for.</summary>
    private static IEnumerable<List<(int From, int To)>> All(int count, bool withSelf)
    {
        var pairs = (from a in Enumerable.Range(0, count) from b in Enumerable.Range(0, count) where withSelf || a != b select (a, b)).ToList();
        for (var chosen = 0; chosen < 1 << pairs.Count; chosen++)
        {
            yield return [.. pairs.Where((_, at) => (chosen & (1 << at)) != 0)];
        }
    }

    /// <summary>
    /// A core of a few rows in a repository of its own, held by the rows of the real kinds and laws that are named here.
    /// Four rules wait for a check, a decision of weight high comes to none, and one test class is a check of the core while the
    /// other tests an app.
    /// </summary>
    private sealed class Little : IDisposable
    {
        private static readonly string[] Kinds = ["decision", "rule", "test", "page", "law", "waiting-line"];
        private static readonly string[] Laws = ["rule-checked", "one-check", "gone-row", "gone-words", "decision-same", "waiting-true"];
        private readonly TempFolder _folder = new("core-graph-little");
        private readonly Built _built;

        public Little(Built built)
        {
            _built = built;
            File("tools/Core/kinds.json", Only("kinds", "kind", Kinds));
            File("tools/Core/laws.json", Only("laws", "id", Laws));
            File("tools/Core/break-ins.json", "{ \"rows\": [] }\n");
            File("tools/Core/waiting.json", Waiting("a", "b", "c", "d"));
            File("docs/axKit/rules.json", "{ \"rules\": [" + string.Join(", ", new[] { "a", "b", "c", "d" }.Select(id => $"{{ \"id\": \"{id}\", \"rule\": \"The rule {id}.\" }}")) + "] }\n");
            File("spec/decisions.json", Decisions());
            File("tests/AxA.Tests/CheckTests.cs", "public class CheckTests { [Fact] public void A() => SourceTexts.RepositoryRoot(); }\n");
            File("tests/AxA.Tests/AppTests.cs", "public class AppTests { [Fact] public void A() { } }\n");
            File("spec/rooms.md", "A page without a heading.\n");
            Git("init", "-q");
            Git("config", "user.email", "test");
            Git("config", "user.name", "test");
            Git("config", "core.autocrlf", "false");
            Commit();
            Run(0, "inventory", "--page");
            Commit();
        }

        public string Folder => _folder.Path;

        public static string Decisions(string more = "") =>
            "{ \"decisions\": [\n  { \"id\": \"D-1\", \"question\": \"What?\", \"answer\": \"This.\", \"state\": \"approved\", \"weight\": \"high\" }" + more + "\n] }\n";

        public static string Waiting(params string[] rules) =>
            "{\n  \"about\": \"What waits, \u2014 by \\\"name\\\".\",\n  \"rows\": [\n    { \"law\": \"rule-checked\", \"item\": \"an item\",\n      \"reason\": \"Nothing holds it yet.\",\n      \"ids\": [\n"
            + string.Join(",\n", rules.Select(rule => $"        \"rule {rule}\"")) + "\n      ] }\n  ]\n}\n";

        public string File(string name, string text) => _folder.File(name, text);

        public void Delete(string name) => System.IO.File.Delete(Path.Combine(Folder, name));

        public string Read(string name) => System.IO.File.ReadAllText(Path.Combine(Folder, name));

        /// <summary>Two test classes that say they hold these rules, so that none hangs on one alone.</summary>
        public void Held(params string[] rules)
        {
            foreach (var name in new[] { "HeldTests", "HeldTooTests" })
            {
                File($"tests/AxA.Tests/{name}.cs", string.Concat(rules.Select(rule => $"[Trait(\"Holds\", \"{rule}\")]\n")) + $"public class {name} {{ [Fact] public void A() {{ }} }}\n");
            }
        }

        /// <summary>All of it committed, and pushed as far as the checker sees.</summary>
        public void Commit()
        {
            Git("add", "-A");
            Git("commit", "-q", "-m", "a state");
            Git("update-ref", "refs/remotes/origin/main", "HEAD");
        }

        public void Git(params string[] arguments)
        {
            var start = new ProcessStartInfo("git") { WorkingDirectory = Folder };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        }

        /// <summary>What the checker says of it, which must end with this exit code and without a trace.</summary>
        public string Run(int exit, params string[] arguments)
        {
            var result = _built.RunIn(Folder, arguments);
            Assert.True(result.ExitCode == exit, $"{result.ExitCode}: {result.Printed}{result.Error}");
            Assert.Equal("", result.Error.Trim());
            return result.Printed;
        }

        public void Dispose() => _folder.Dispose();

        private static string Only(string table, string member, string[] names)
        {
            var of = JsonNode.Parse(System.IO.File.ReadAllText(Path.Combine(Root, "tools", "Core", table + ".json")))!;
            var rows = of["rows"]!.AsArray().Where(row => names.Contains(row![member]!.ToString())).Select(row => row!.DeepClone()).ToArray();
            Assert.Equal(names.Length, rows.Length);
            return new JsonObject { ["rows"] = new JsonArray(rows) }.ToJsonString() + "\n";
        }
    }

    private static bool[] Among(int count, int chosen) => [.. Enumerable.Range(0, count).Select(node => (chosen & (1 << node)) != 0)];

    [Fact]
    public void The_core_holds_but_for_what_waits_by_name()
    {
        var result = built.Run("check");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.EndsWith("core: holds, but for what waits by name: ok", result.Printed.TrimEnd(), StringComparison.Ordinal);
        Assert.Contains("not judged here: plan-serves", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void An_earlier_judge_holds_the_core_to_its_own_laws_and_not_to_the_ones_that_came_with_the_change()
    {
        using var little = new Little(built);
        using var earlier = new TempFolder("core-graph-earlier");
        foreach (var table in new[] { "kinds", "laws", "break-ins", "waiting" })
        {
            earlier.File($"tools/Core/{table}.json", little.Read($"tools/Core/{table}.json"));
        }

        string[] judge = ["check", "--since", "HEAD", "--tables", earlier.Path];
        little.Run(0, judge);

        // The judge of before lets nothing wait where a rule must come to a check; the laws of now let it wait by name.
        var laws = JsonNode.Parse(little.Read("tools/Core/laws.json"))!;
        var checkedRule = laws["rows"]!.AsArray().Single(row => row!["id"]!.ToString() == "rule-checked")!;
        checkedRule.AsObject().Remove("mayWait");
        earlier.File("tools/Core/laws.json", laws.ToJsonString());
        Assert.Contains("rule-checked: rule a:", little.Run(1, judge), StringComparison.Ordinal);

        // A law that came with the change, and its waiting lines, which the judge of before has no law for.
        laws["rows"]!.AsArray().Remove(checkedRule);
        earlier.File("tools/Core/laws.json", laws.ToJsonString());
        little.Run(0, judge);
    }

    [Fact]
    public void Every_known_damage_is_refused_by_its_law()
    {
        var result = built.Run("break-in");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains(", 0 got through;", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void The_checker_references_nothing_nothing_references_it_and_it_starts_git_alone()
    {
        var own = Path.Combine(Root, "tools", "Core");
        var project = File.ReadAllText(Path.Combine(own, "Core.csproj"));
        Assert.DoesNotContain("Reference", project.Replace("references", "", StringComparison.Ordinal), StringComparison.Ordinal);

        var others = new[] { "src", "tests", "tools" }.SelectMany(folder => Directory.GetFiles(Path.Combine(Root, folder), "*.csproj", SearchOption.AllDirectories)).ToList();
        Assert.True(others.Count > 5, "the projects were not found");
        Assert.DoesNotContain(others, file => File.ReadAllText(file).Contains("Core.csproj", StringComparison.Ordinal)
            && File.ReadAllText(file).Replace('\\', '/').Contains("/Core/Core.csproj", StringComparison.Ordinal));

        var code = new[] { "", "Read", "Laws" }.SelectMany(folder => Directory.GetFiles(Path.Combine(own, folder), "*.cs")).ToDictionary(file => Path.GetFileName(file), File.ReadAllText);
        var starts = code.SelectMany(file => file.Value.Split('\n').Where(line => line.Contains("new ProcessStartInfo(", StringComparison.Ordinal))).ToList();
        Assert.NotEmpty(starts);
        Assert.All(starts, line => Assert.Contains("new ProcessStartInfo(GitProgram.Value)", line, StringComparison.Ordinal));
        foreach (var word in new[] { "AxKit.", "System.Net", "HttpClient", "Socket", "DllImport", "LibraryImport", "Process.Start(\"" })
        {
            Assert.DoesNotContain(code, file => file.Value.Split('\n').Any(line => !line.TrimStart().StartsWith('/') && line.Contains(word, StringComparison.Ordinal) && !line.Contains("\"AxKit.sln\"", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void The_laws_between_two_commits_say_so_where_there_is_one_commit_and_judge_where_there_are_two()
    {
        using var little = new Little(built);
        string[] between = ["gone-row", "gone-words", "decision-same"];
        void NotJudged(string said)
        {
            Assert.All(between, law => Assert.Contains($"not judged here: {law}, since there is no earlier commit", said, StringComparison.Ordinal));
            Assert.Contains("not judged here: waiting-true in part", said, StringComparison.Ordinal);
            Assert.Contains("3 laws of 6 judged, against no earlier commit", said, StringComparison.Ordinal);
        }

        // As on GitHub: what is pushed is all there is.
        NotJudged(little.Run(0, "check"));

        // A decision with other words is refused; once it is pushed, only the commit before shows it.
        little.File("spec/decisions.json", Little.Decisions().Replace("This.", "That.", StringComparison.Ordinal));
        var open = little.Run(1, "check");
        Assert.Contains("decision-same: decision D-1", open, StringComparison.Ordinal);
        Assert.Contains("which is HEAD: only what is not committed was compared", open, StringComparison.Ordinal);
        little.Commit();
        NotJudged(little.Run(0, "check"));
        var since = little.Run(1, "check", "--since", "HEAD~1");
        Assert.Contains("decision-same: decision D-1", since, StringComparison.Ordinal);
        Assert.DoesNotContain("not judged here", since, StringComparison.Ordinal);
        Assert.DoesNotContain("which is HEAD", since, StringComparison.Ordinal);
    }

    [Fact]
    public void A_check_that_goes_is_named_by_a_new_approved_decision_and_an_apps_own_test_goes_freely()
    {
        using var little = new Little(built);
        little.Delete("tests/AxA.Tests/AppTests.cs");
        little.Run(0, "check");

        little.Delete("tests/AxA.Tests/CheckTests.cs");
        const string Gone = "gone-words: test AxA.Tests/CheckTests";
        Assert.Contains(Gone, little.Run(1, "check"), StringComparison.Ordinal);

        static string With(string words, string state) => Little.Decisions($",\n  {{ \"id\": \"D-2\", \"question\": \"Does it go?\", \"answer\": \"{words}\", \"state\": \"{state}\", \"weight\": \"low\" }}");
        little.File("spec/decisions.json", With("AxA.Tests/CheckTests goes.", "approved"));
        Assert.Contains(Gone, little.Run(1, "check"), StringComparison.Ordinal);
        little.File("spec/decisions.json", With("The test AxA.Tests/CheckTests goes.", "candidate"));
        Assert.Contains(Gone, little.Run(1, "check"), StringComparison.Ordinal);
        little.File("spec/decisions.json", With("The test AxA.Tests/CheckTests goes.", "approved"));
        little.Run(0, "check");

        // A page goes the same way, and a candidate that is approved now is as new as one that was not there.
        little.File("spec/decisions.json", With("The page spec/rooms.md goes.", "candidate"));
        little.Commit();
        little.Delete("spec/rooms.md");
        Assert.Contains("gone-words: page spec/rooms.md", little.Run(1, "check"), StringComparison.Ordinal);
        little.File("spec/decisions.json", With("The page spec/rooms.md goes.", "approved"));
        little.Run(0, "check");
    }

    [Fact]
    public void Mend_takes_out_the_lines_that_hold_now_and_nothing_else_and_never_many_at_once()
    {
        const string Table = "tools/Core/waiting.json";
        using var little = new Little(built);
        static string Waiting(params string[] rules) => Little.Waiting(rules);
        little.Held("b", "c");
        Assert.Contains("more than a third", little.Run(1, "check", "--mend"), StringComparison.Ordinal);
        Assert.Equal(Waiting("a", "b", "c", "d"), little.Read(Table));

        little.Held("b");
        Assert.Contains("waiting-true: waiting-line rule-checked: rule b", little.Run(1, "check"), StringComparison.Ordinal);
        little.Run(0, "check", "--mend");
        Assert.Equal(Waiting("a", "c", "d"), little.Read(Table));
        little.Run(0, "check");

        // Its line ends stay as git wrote them.
        static string OfWindows(string text) => text.Replace("\n", "\r\n", StringComparison.Ordinal);
        little.File(Table, OfWindows(Waiting("a", "b", "c", "d")));
        little.Run(0, "check", "--mend");
        Assert.Equal(OfWindows(Waiting("a", "c", "d")), little.Read(Table));

        // Written by hand in another form, it is not written again.
        var other = Waiting("a", "b", "c", "d") + "\n";
        little.File(Table, other);
        Assert.Contains("is not in the form", little.Run(1, "check", "--mend"), StringComparison.Ordinal);
        Assert.Equal(other, little.Read(Table));
    }

    [Fact]
    public void The_page_the_graph_the_inventory_and_a_fault_of_the_tool_each_say_what_they_are()
    {
        using var little = new Little(built);
        const string Page = "docs/axKit/core-graph.md";
        var page = little.Read(Page);
        little.File(Page, page + "More.\n");
        var stale = little.Run(1, "check");
        Assert.Contains("is not what the tables say", stale, StringComparison.Ordinal);
        Assert.EndsWith("core: 1 thing(s) to correct: the page core-graph.md", stale.TrimEnd(), StringComparison.Ordinal);
        little.Run(0, "inventory", "--page");
        Assert.Equal(page, little.Read(Page));

        var graph = Path.Combine(little.Folder, "graph.xml");
        little.Run(0, "inventory", "--graph", graph);
        Assert.Single(XDocument.Load(graph).Descendants(), one => one.Name.LocalName == "data" && one.Value == "decision D-1");
        little.Delete("graph.xml");

        Assert.Contains("come to no check: 1: decision D-1.", little.Run(0, "inventory"), StringComparison.Ordinal);

        // A file of the repository named git.exe is not started.
        little.File("git.exe", "no program");
        little.Run(0, "check");

        void Fault(params string[] arguments) => Assert.StartsWith("The core was not judged: ", Assert.Single(little.Run(3, arguments).Split('\n', StringSplitOptions.RemoveEmptyEntries)), StringComparison.Ordinal);
        Fault("check", "--since", "no-such-commit");
        Fault("inventory", "--graph", Path.Combine(little.Folder, "no-such-folder", "graph.xml"));
        little.File("spec/decisions.json", "{ no table");
        Fault("check");
        little.Delete("tools/Core/laws.json");
        Fault("check");
    }

    [Fact]
    public void The_reader_finds_every_row_a_contract_table_has_when_it_runs()
    {
        var files = Directory.GetFiles(Path.Combine(Root, "src", "AxKit.Core", "Contracts"), "*Table.cs");
        Assert.NotEmpty(files);
        var wrong = new List<string>();
        foreach (var file in files)
        {
            var table = typeof(SettingTable).Assembly.GetTypes().Single(type => type.Name == Path.GetFileNameWithoutExtension(file) && type.Namespace == typeof(SettingTable).Namespace);
            // A list of rows is one of records; one of ids, of names or of chords holds no row.
            var lists = table.GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (field.Name, Type: field.FieldType, Value: (Func<object?>)(() => field.GetValue(null))))
                .Concat(table.GetProperties(BindingFlags.Public | BindingFlags.Static).Select(property => (property.Name, Type: property.PropertyType, Value: (Func<object?>)(() => property.GetValue(null)))));
            var rows = lists.Where(list => list.Type.IsGenericType && list.Type.GenericTypeArguments[0] is { IsEnum: false } of && of.Namespace == table.Namespace && of != typeof(Chord)).Sum(list => ((ICollection)list.Value()!).Count);
            var read = ((ICollection)built.Rows.Invoke(null, [File.ReadAllText(file)])!).Count;
            if (rows != read)
            {
                wrong.Add($"{table.Name} has {rows} rows, and the reader finds {read}");
            }
        }

        Assert.Empty(wrong);
    }

    [Fact]
    public void A_graph_known_by_hand_gives_its_answers_and_false_evidence_is_refused()
    {
        // A rule (0) with two checks (1 and 2), one (3) that comes to the check 2 by way of 4, and one (5) that comes to none.
        var checks = Among(6, 0b000110);
        var graph = new Small(built, 6, [(0, 1), (0, 2), (3, 4), (4, 2)]);

        Assert.Equal(-1, graph.ByTakingOut(0, checks));
        Assert.Equal(2, graph.ByFlow(0, checks));
        Assert.Equal(2, graph.ByTakingOut(3, checks));
        Assert.Equal(1, graph.ByFlow(3, checks));
        Assert.Equal(0, graph.ByFlow(5, checks));
        Assert.Equal((true, 3), (graph.Search(3, checks).Found, graph.Search(3, checks).Evidence.Length));
        Assert.False(graph.Search(5, checks).Found);
        Assert.False(graph.Circle().Has);
        Assert.True(new Small(built, 3, [(0, 1), (1, 2), (2, 0)]).Circle().Has);
        var two = new Small(built, 6, [(0, 1), (1, 0), (1, 2), (3, 4), (4, 5), (5, 3)]);
        Assert.Equal(["0 1", "3 4 5"], two.Circles().Select(circle => string.Join(' ', circle.Order())).Order());
        Assert.All(two.Circles(), circle => Assert.True(two.IsCircle(circle)));

        Assert.True(graph.IsPath(3, checks, 3, 4, 2));
        Assert.False(graph.IsPath(3, checks, 3, 2));
        Assert.False(graph.IsPath(3, checks, 3, 4));
        Assert.False(graph.IsPath(0, checks, 3, 4, 2));
        Assert.True(graph.IsClosed(5, checks, [5]));
        Assert.False(graph.IsClosed(3, checks, [3]));
        Assert.False(graph.IsClosed(3, checks, [3, 4, 2]));
        Assert.False(graph.IsClosed(3, checks, [5]));
        Assert.True(graph.IsClosed(3, checks, [3, 4], without: 2));
        Assert.True(graph.IsOrder(0, 1, 3, 4, 2, 5));
        Assert.False(graph.IsOrder(1, 0, 3, 4, 2, 5));
        Assert.False(graph.IsOrder(0, 1, 3, 4, 2));
        Assert.False(graph.IsOrder(0, 1, 3, 4, 2, 2));
        Assert.False(graph.IsCircle(0, 1));
        Assert.False(graph.IsCircle());
    }

    [Fact]
    public void On_every_graph_of_up_to_four_nodes_the_walk_and_the_circle_are_the_count_by_force()
    {
        var graphs = 0;
        for (var count = 1; count <= 4; count++)
        {
            foreach (var edges in All(count, withSelf: true))
            {
                graphs++;
                var graph = new Small(built, count, edges);
                var comes = graph.Comes();

                // The graphs are all there are, so a start and a goal stand for every other pair.
                var goal = Among(count, 1 << (count - 1));
                var (found, evidence) = graph.Search(0, goal);
                var truly = count > 1 && comes[0, count - 1];
                Assert.Equal(truly, found);
                Assert.True(found ? graph.IsPath(0, goal, evidence) : graph.IsClosed(0, goal, evidence), Said(edges));
                Assert.False(!truly && count > 1 && graph.IsPath(0, goal, 0, count - 1), Said(edges));
                Assert.False(truly && graph.IsClosed(0, goal, [0]), Said(edges));

                var (has, shown) = graph.Circle();
                Assert.Equal(Enumerable.Range(0, count).Any(node => comes[node, node]), has);
                Assert.True(has ? graph.IsCircle(shown) : graph.IsOrder(shown), Said(edges));
                Assert.False(has ? graph.IsOrder([.. Enumerable.Range(0, count)]) : graph.IsCircle([.. Enumerable.Range(0, count)]), Said(edges));
            }
        }

        Assert.Equal(2 + 16 + 512 + 65536, graphs);
    }

    [Fact]
    public void On_every_graph_of_up_to_four_nodes_the_one_check_is_the_count_by_force_and_the_flow_agrees()
    {
        for (var count = 2; count <= 4; count++)
        {
            foreach (var edges in All(count, withSelf: false))
            {
                var graph = new Small(built, count, edges);
                var whole = graph.Comes();
                var left = Enumerable.Range(0, count).Select(graph.Comes).ToList();
                for (var chosen = 2; chosen < 1 << count; chosen += 2)
                {
                    var checks = Among(count, chosen);
                    bool ComesToOne(bool[,] comes) => Enumerable.Range(1, count - 1).Any(node => checks[node] && comes[0, node]);
                    var any = ComesToOne(whole);
                    var alone = any ? Enumerable.Range(1, count - 1).Where(node => checks[node] && !ComesToOne(left[node])).ToList() : [];

                    // Of several that stand one behind the other, the one that takes all the others with it is the answer.
                    var said = graph.ByTakingOut(0, checks);
                    Assert.True(alone.Count == 0 ? said == -1 : alone.Contains(said), $"{Said(edges)}, checks {chosen}: {said}");
                    Assert.True(graph.ByFlow(0, checks) switch { 0 => !any, 1 => alone.Count > 0, _ => any && alone.Count == 0 }, $"{Said(edges)}, checks {chosen}");
                }
            }
        }
    }

    private static string Said(IEnumerable<(int From, int To)> edges) => string.Join(", ", edges.Select(edge => $"{edge.From} to {edge.To}"));
}

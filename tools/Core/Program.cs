using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Core.Laws;
using Core.Read;

namespace Core;

/// <summary>
/// The checker of the core (docs/axKit/core-graph.md). Three words: check, break-in, inventory. Exit code 0 when all holds,
/// 1 when something does not, 2 when the call is wrong, 3 when the tool itself cannot be believed.
/// </summary>
public static class Program
{
    private const string Usage = """
        dotnet run --project tools\Core -c Release -- <word>
          check        every law over the whole core; a line for each thing that does not hold
            --mend             the waiting lines that name what holds now are taken out of waiting.json
            --list             each refusal as its law, a tab and its name, and nothing else
          break-in     every known damage, one at a time in a copy, and which law refused it
            --walked <folder>  the files of each walk as it leaves them, and nothing else
          inventory    what was read, each law, what hangs on one check alone, and which of the checker's files changed
            --graph <file>     the whole graph written as GraphML, for any other program
            --page             docs/axKit/core-graph.md and suite.md written, and the rows of the apps in map.json
          with each:
            --since <commit>   the trusted commit (without it the one shared with origin/main)
            --root <folder>    another checkout to read
            --tables <folder>  the kinds and the laws of another checkout: an earlier judge over newer files
        """;

    public static int Main(string[] arguments)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var given = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var at = 1; at < arguments.Length; at++)
        {
            var takes = arguments[at] is "--since" or "--root" or "--tables" or "--graph" or "--walked";
            if ((!takes && arguments[at] is not ("--mend" or "--list" or "--page")) || (takes && at + 1 == arguments.Length))
            {
                Console.WriteLine(Usage);
                return 2;
            }

            given[arguments[at]] = takes ? arguments[++at] : "";
        }

        if (arguments.Length == 0 || arguments[0] is not ("check" or "break-in" or "inventory"))
        {
            Console.WriteLine(Usage);
            return 2;
        }

        try
        {
            return Run(arguments[0], given);
        }
        catch (Exception fault)
        {
            // Whatever it is, the tool is no judge then: one sentence, and a code of its own, never a trace.
            var first = fault is AggregateException several ? several.Flatten().InnerExceptions[0] : fault;
            Console.WriteLine($"The core was not judged: {first.Message.ReplaceLineEndings(" ")}");
            return 3;
        }
    }

    private static int Run(string word, Dictionary<string, string> given)
    {
        var watch = Stopwatch.StartNew();
        var root = given.TryGetValue("--root", out var folder) ? Path.GetFullPath(folder) : Texts.GitLine(Environment.CurrentDirectory, "rev-parse", "--show-toplevel")
            ?? throw new InvalidOperationException("this folder is in no repository; give --root");
        string[] own = [$"{Tables.Folder}/**/*", $"docs/axKit/{Page.Name}", Suite.Path, Tables.Map];
        var tables = Tables.Of(Texts.FromDisk(root, own));
        if (given.TryGetValue("--tables", out var earlier))
        {
            var judge = Tables.Of(Texts.FromDisk(Path.GetFullPath(earlier), own));
            tables = tables with { Kinds = judge.Kinds, Laws = judge.Laws };
        }

        var patterns = tables.Kinds.SelectMany(kind => kind.From).Concat(own).ToList();
        var texts = Texts.FromDisk(root, patterns);
        var now = Graph.Of(texts, tables.Kinds);
        if (word == "break-in")
        {
            return given.TryGetValue("--walked", out var into) ? Walked(texts, tables, into) : BreakIn(texts, now, tables, watch);
        }

        // The trusted commit is read by its own kinds, so that a kind made narrower hides nothing that is gone.
        var shared = Texts.GitLine(root, "merge-base", "HEAD", "origin/main");
        var trusted = given.GetValueOrDefault("--since") ?? shared ?? "HEAD";
        var commit = Texts.GitLine(root, "rev-parse", "--verify", "--quiet", trusted + "^{commit}") ?? throw new InvalidOperationException($"{trusted} is no commit here, and nothing can be compared with it");
        var before = Texts.FromCommit(root, commit, patterns);
        var kindsThen = tables.Kinds;
        if (before.Has($"{Tables.Folder}/kinds.json"))
        {
            kindsThen = Tables.ReadKinds(before);
            before = Texts.FromCommit(root, commit, kindsThen.SelectMany(kind => kind.From).Concat(own));
        }

        // What is read and what is trusted can be one and the same, as on GitHub, which has the pushed commit alone: then
        // nothing is compared, and the laws between two commits say so. So do they where only HEAD is left to trust.
        var isHead = commit == Texts.GitLine(root, "rev-parse", "HEAD");
        var apart = (given.ContainsKey("--since") || shared is not null) && (!isHead || !texts.Same(before));
        var was = Graph.Of(before, kindsThen);
        var court = Court.Hold(now, apart ? was : null, tables, given.ContainsKey("--tables"));
        if (given.ContainsKey("--mend"))
        {
            if (Waiting.TakeOut(root, court.Stale, court.Idle) is { } why)
            {
                Console.WriteLine(why);
                return 1;
            }

            Console.WriteLine($"{court.Stale.Count + court.Idle.Count} waiting lines taken out of {Tables.Folder}/waiting.json. Run the check again.");
            return 0;
        }

        if (given.ContainsKey("--page"))
        {
            foreach (var (path, words) in Written(texts, now, tables))
            {
                File.WriteAllText(Path.Combine(root, path), words);
                Console.WriteLine($"{path} is written.");
            }

            return 0;
        }

        if (given.TryGetValue("--graph", out var file))
        {
            File.WriteAllText(file, Export.Of(now));
            Console.WriteLine($"{now.Nodes.Count} nodes and {now.Edges.Count} edges are written as GraphML.");
            return 0;
        }

        var refused = court.Faults.Where(fault => !fault.Waits).ToList();
        if (given.ContainsKey("--list"))
        {
            refused.ForEach(fault => Console.WriteLine($"{fault.Law}\t{fault.Id}"));
            return refused.Count == 0 ? 0 : 1;
        }

        refused.ForEach(fault => Console.WriteLine($"{fault.Law}: {fault.Id}: {fault.Why}"));
        // An earlier judge knows its own laws, and the page is written from the ones of now.
        var stale = given.ContainsKey("--tables") ? [] : Written(texts, now, tables).Where(one => !texts.Has(one.Path) || texts.Of(one.Path) != one.Words).Select(one => one.Path).ToList();
        stale.ForEach(path => Console.WriteLine($"{path} is not what the tables say: run inventory --page."));

        if (word == "inventory")
        {
            Inventory(now, court, tables, texts, before);
        }

        // Which laws were not judged is said in both forms: silence would be read as a pass.
        foreach (var law in tables.Laws.Where(law => !court.Looked.ContainsKey(law.Id)))
        {
            Console.WriteLine($"not judged here: {law.Id}, since {(Court.IsBetween(law) ? "there is no earlier commit to compare with; give --since" : "what it looks at is outside this repository")}");
        }

        foreach (var law in tables.Laws.Where(law => law.Form == "waiting" && !court.Compares))
        {
            Console.WriteLine($"not judged here: {law.Id} in part, whether a new line has a reason of its own, since there is no earlier commit to compare with; give --since");
        }

        foreach (var (law, id) in court.Idle)
        {
            Console.WriteLine($"no longer needed in waiting.json: {law}: {id} (check --mend takes it out)");
        }

        var relied = Relied(texts, before);
        var changed = relied.Count(one => one.Change.Length > 0);
        Console.WriteLine($"{now.Nodes.Count} nodes of {now.Nodes.Select(node => node.Kind).Distinct().Count()} kinds, {now.Edges.Count} edges, {court.Looked.Count} laws of {tables.Laws.Count} judged{(court.Compares ? $" against {commit[..8]}{(isHead ? ", which is HEAD: only what is not committed was compared" : "")}" : ", against no earlier commit")}, "
            + $"{court.Proofs} proofs checked; {court.Faults.Count - refused.Count} waiting by name; {changed} of the checker's {relied.Count} files changed since then; {watch.Elapsed.TotalSeconds:0.0} s.");
        // The last line is the whole answer in one: a session's start says it alone.
        var names = refused.Select(fault => $"{fault.Law}: {fault.Id}").Concat(stale.Select(path => $"the page {Path.GetFileName(path)}")).ToList();
        Console.WriteLine(names.Count == 0 ? "core: holds, but for what waits by name: ok" : $"core: {names.Count} thing(s) to correct: {string.Join("; ", names.Take(3))}{(names.Count > 3 ? $"; and {names.Count - 3} more" : "")}");
        return refused.Count == 0 && stale.Count == 0 ? 0 : 1;
    }

    private static int BreakIn(Texts texts, Graph now, Tables tables, Stopwatch watch)
    {
        var outcomes = BreakIns.Run(texts, now, tables);
        foreach (var one in outcomes)
        {
            Console.WriteLine($"{one.Of.Id}: {one.Says}");
        }

        var walks = BreakIns.Walks(texts, now, tables);
        foreach (var (walk, faults) in walks)
        {
            Console.WriteLine($"{walk.Id}, walked whole in {walk.Steps.Count} steps: {(faults.Count == 0 ? "every law holds" : string.Join("; ", faults))}");
        }

        var through = outcomes.Count(one => !one.Refused);
        Console.WriteLine($"{outcomes.Count} break-ins, {outcomes.Count - through} refused, {through} got through; {watch.Elapsed.TotalSeconds:0.0} s.");
        return through == 0 && outcomes.Count > 0 && walks.All(walk => walk.Faults.Count == 0) ? 0 : 1;
    }

    /// <summary>The files a walk changes, as it leaves them, in a folder of their own; what it takes away is not there.</summary>
    private static int Walked(Texts texts, Tables tables, string folder)
    {
        foreach (var walk in tables.Walks)
        {
            var walked = BreakIns.Walked(texts, walk);
            foreach (var path in walk.Steps.SelectMany(step => step.Changes).Select(change => change.File).Distinct().Where(path => path != Tree.List && walked.Has(path)))
            {
                var file = Path.Combine(folder, walk.Id, path);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, walked.Of(path));
                Console.WriteLine($"{walk.Id}: {path}");
            }
        }

        return 0;
    }

    /// <summary>What this tool writes, by its path. Where no app is read there is no page of them, and the map is written by hand alone.</summary>
    private static List<(string Path, string Words)> Written(Texts texts, Graph now, Tables tables) =>
    [
        ($"docs/axKit/{Page.Name}", Page.Of(tables)),
        .. now.Count("app") == 0 ? [] : new[] { (Tables.Map, Suite.MapOf(texts)), (Suite.Path, Suite.PageOf(texts, tables)) },
    ];

    private static void Inventory(Graph now, Court court, Tables tables, Texts texts, Texts before)
    {
        Console.WriteLine("What was read:");
        foreach (var kind in tables.Kinds)
        {
            Console.WriteLine($"  {kind.Kind}: {now.Count(kind.Kind)}{(kind.IsOutside ? ", outside this repository and not read" : "")}");
        }

        Console.WriteLine("The laws:");
        foreach (var law in tables.Laws.Where(law => court.Looked.ContainsKey(law.Id)))
        {
            var faults = court.Faults.Where(fault => fault.Law == law.Id).ToList();
            Console.WriteLine($"  {law.Id}: {court.Looked[law.Id]} looked at, {faults.Count(fault => fault.Waits)} waiting, {faults.Count(fault => !fault.Waits)} refused. {law.Says}");
        }

        Console.WriteLine("What falls if one check is taken out:");
        foreach (var (check, falls) in court.Falls.OrderByDescending(one => one.Value.Count).ThenBy(one => one.Key, StringComparer.Ordinal))
        {
            Console.WriteLine($"  {check}: {string.Join(", ", falls)}");
        }

        var bare = court.Unchecked.Where(name => name.StartsWith("decision ", StringComparison.Ordinal)).ToList();
        Console.WriteLine($"Decisions of weight high that come to no check: {bare.Count}{(bare.Count == 0 ? "" : ": " + string.Join(", ", bare))}.");

        Console.WriteLine("What the checker is made of, by the first 16 signs of each digest:");
        foreach (var (path, digest, change) in Relied(texts, before))
        {
            Console.WriteLine($"  {digest} {path}{change}");
        }
    }

    /// <summary>The checker's own files: the digest of each (SHA-256, its line ends made alike), and whether the trusted commit has another.</summary>
    private static List<(string Path, string Digest, string Change)> Relied(Texts texts, Texts before)
    {
        static string Digest(Texts of, string path) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(of.Of(path))))[..16];
        var own = new[] { $"{Tables.Folder}/**/*" };
        return
        [
            .. texts.Named(own).Select(path => (path, Digest(texts, path), !before.Has(path) ? ", new since the trusted commit" : Digest(before, path) != Digest(texts, path) ? ", changed since the trusted commit" : "")),
            .. before.Named(own).Where(path => !texts.Has(path)).Select(path => (path, "gone            ", ", gone since the trusted commit")),
        ];
    }
}

using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The shipped Release has no test door (docs/axKit/SPEC.md AX-11.17; the maintainer's decisions of 2026-12-25 and
/// 2026-12-26): the tests and the window scripts build the Test configuration, Release's settings plus one compile
/// symbol under which every reading of a window scripts' switch is compiled, and docs/axKit/test-build.json is the
/// closed list of where that symbol stands. Read off the projects, the solution, the sources and the scripts: the
/// symbol is set by the projects the list names alone, under the Test configuration alone, and named by no script,
/// response file or solution; every condition on the configuration is one the list names; the solution maps every
/// project to Test; in the code the symbol stands only in the members the list names, no switch, gate or door is
/// named outside it, and no code reads the configuration's own implicit symbol; publish.ps1 and release.ps1 name no
/// configuration but the shipped one, and publish.ps1 scans for the marker before every pack; tools/build-kind.ps1
/// gives the list's two configurations and finds the marker; the runner and every script that builds for the tests or
/// the window scripts build the configuration the list plays, none typed in. The symbol's name is read from the list,
/// so that this file never holds it.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed partial class NoTestDoorTests
{
    /// <summary>The scripts that build for the tests or the window scripts, each asking tools/build-kind.ps1 (the list's play) and typing no configuration.</summary>
    private static readonly string[] BuildingScripts =
    [
        "test.ps1", "tools/run-scripts.ps1", "tools/window-run.ps1", "tools/window-passes.ps1", "tools/planted-faults.ps1",
        "tools/first-start.ps1", "tools/start-time.ps1", "tools/upstream.ps1", "tools/check-new-app.ps1", "tools/coverage.ps1",
    ];

    /// <summary>A configuration given to dotnet as a word: -c or --configuration with it, an argument list's '-c', 'word', or a Configuration= property.</summary>
    [GeneratedRegex(@"(?:(?<![\w-])(?:-c|--configuration)\s+['""]?|['""](?:-c|--configuration)['""],\s*['""]|Configuration=)(?<name>[A-Za-z]+)")]
    private static partial Regex NamedConfiguration();

    /// <summary>A conditional directive that reads the configuration's own implicit symbol, which differs between Test and Release outside the list.</summary>
    [GeneratedRegex(@"^\s*#\s*(?:if|elif)\b.*\b(?:TEST|RELEASE)\b")]
    private static partial Regex ImplicitConfigurationSymbol();

    /// <summary>A start of dotnet's build, test, run or publish as a command: at a line's start, after an operator or a brace, or given to Invoke-OnOwnDesktop or Invoke-Program; never a word inside a sentence a script prints.</summary>
    [GeneratedRegex(@"(?:^|[&{(|;]\s*|Invoke-OnOwnDesktop\s+|Invoke-Program\s+)['""]?dotnet['""]?\s*(?:@\(\s*)?['""]?(?<verb>build|test|run|publish)(?![\w-])")]
    private static partial Regex DotnetStart();

    /// <summary>A script's line that names src\AxKit, the program, as a folder or its project (not src\AxKit.Core or another project).</summary>
    [GeneratedRegex(@"src\\AxKit(?![\w.])|src\\AxKit\\AxKit\.csproj")]
    private static partial Regex ProgramFolder();

    /// <summary>A member's declaration on one line: its modifiers, its type (a tuple's too) and the name the line declares.</summary>
    [GeneratedRegex(@"^(?:(?:public|internal|private|protected|static|const|readonly|override|async|virtual|sealed|new|extern|required)\s+)+(?:\([^)]*\)\??|[\w<>\[\],.?]+)\s+(?<name>\w+)\s*(?:=>|=|;|\{|\(|$)")]
    private static partial Regex Declaration();

    /// <summary>A constructor's declaration: an access and the type's name, with no type before it.</summary>
    [GeneratedRegex(@"^(?:public|internal|private|protected)\s+(?<name>\w+)\s*\(")]
    private static partial Regex Constructor();

    /// <summary>The indentation of a type's members in the sources (four spaces, file-scoped namespaces).</summary>
    private const int MemberIndent = 4;

    private static string Root => SourceTexts.RepositoryRoot();

    private static int Indent(string line) => line.Length - line.TrimStart(' ').Length;

    /// <summary>The name a line declares, a member's or a constructor's; null for a line that declares none.</summary>
    private static string? DeclaredName(string line) =>
        Declaration().Match(line) is { Success: true } member ? member.Groups["name"].Value
        : Constructor().Match(line) is { Success: true } constructor ? constructor.Groups["name"].Value
        : null;

    /// <summary>For each line of a source, whether it stands in the part under the symbol of a block (#if symbol up to its #else or #endif); a directive line itself is under none.</summary>
    private static bool[] UnderSymbol(string[] lines, string symbol)
    {
        var under = new bool[lines.Length];
        var open = new Stack<bool>();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.StartsWith("#if", StringComparison.Ordinal))
            {
                open.Push(line == "#if " + symbol);
            }
            else if (line.StartsWith("#el", StringComparison.Ordinal) && open.Count > 0)
            {
                open.Pop();
                open.Push(false);
            }
            else if (line.StartsWith("#endif", StringComparison.Ordinal) && open.Count > 0)
            {
                open.Pop();
            }
            else
            {
                under[i] = open.Contains(true);
            }
        }

        return under;
    }

    /// <summary>
    /// A script's lines as PowerShell runs them: the comment-based help and the comment lines left out, and a line that
    /// ends in a backtick joined with the next, so that a command continued over several lines is read whole.
    /// </summary>
    private static List<string> CodeLines(string text)
    {
        var lines = new List<string>();
        var help = false;
        var joined = "";
        foreach (var raw in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            var trimmed = line.TrimStart();
            if (help)
            {
                help = !line.Contains("#>", StringComparison.Ordinal);
                continue;
            }

            if (joined.Length == 0 && trimmed.StartsWith("<#", StringComparison.Ordinal))
            {
                help = !line.Contains("#>", StringComparison.Ordinal);
                continue;
            }

            if (joined.Length == 0 && trimmed.StartsWith('#'))
            {
                continue;
            }

            if (line.EndsWith('`'))
            {
                joined += trimmed[..^1] + " ";
                continue;
            }

            lines.Add(joined + trimmed);
            joined = "";
        }

        if (joined.Length > 0)
        {
            lines.Add(joined);
        }

        return lines;
    }

    /// <summary>The configurations a script's code gives to dotnet as words, read on the lines that name dotnet alone (git's own -c is another switch), a continued command read whole.</summary>
    private static List<Match> ConfigurationsNamed(string text) =>
        CodeLines(text)
            .Where(line => line.Contains("dotnet", StringComparison.OrdinalIgnoreCase))
            .SelectMany(line => NamedConfiguration().Matches(line))
            .ToList();

    private static JsonNode List() =>
        JsonText.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "test-build.json")))
        ?? throw new InvalidOperationException("docs/axKit/test-build.json is empty.");

    private static string Text(JsonNode node, string name) =>
        node[name]?.GetValue<string>() is { Length: > 0 } value ? value : throw new InvalidOperationException($"docs/axKit/test-build.json has no {name}.");

    private static string Symbol => Text(List(), "symbol");

    private static string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    /// <summary>Every file of the repository's top and of src, tests, tools and .github with one of the extensions, bin and obj left out (never .claude, whose worktrees are other checkouts).</summary>
    private static List<string> Files(params string[] extensions)
    {
        var found = Directory.EnumerateFiles(Root).ToList();
        foreach (var folder in new[] { "src", "tests", "tools", ".github" })
        {
            var path = Path.Combine(Root, folder);
            if (Directory.Exists(path))
            {
                found.AddRange(Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                    .Where(file => !Regex.IsMatch(Relative(file), @"(^|/)(bin|obj)/")));
            }
        }

        return found.Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)).ToList();
    }

    [Fact]
    public void The_symbol_is_set_by_the_Test_configuration_alone_in_the_projects_the_list_names()
    {
        var list = List();
        var symbol = Symbol;
        var play = Text(list, "play");
        var condition = $"'$(Configuration)' == '{play}'";
        var defined = list["defined"]!.AsArray().Select(entry => Text(entry!, "file")).ToList();
        var problems = new List<string>();
        var definitions = 0;

        foreach (var file in Files(".csproj", ".props", ".targets"))
        {
            var text = File.ReadAllText(file);
            if (!text.Contains(symbol, StringComparison.Ordinal))
            {
                continue;
            }

            var name = Relative(file);
            if (!defined.Contains(name))
            {
                problems.Add($"{name}: sets the symbol, and the list's \"defined\" does not name it");
                continue;
            }

            foreach (var element in XDocument.Parse(text).Descendants())
            {
                foreach (var attribute in element.Attributes().Where(attribute => attribute.Value.Contains(symbol, StringComparison.Ordinal)))
                {
                    problems.Add($"{name}: the attribute {attribute.Name} of {element.Name.LocalName} names the symbol");
                }

                if (element.HasElements || !element.Value.Contains(symbol, StringComparison.Ordinal))
                {
                    continue;
                }

                var conditions = new[] { element.Attribute("Condition")?.Value, element.Parent?.Attribute("Condition")?.Value }.Where(value => value is not null).ToList();
                if (element.Name.LocalName != "DefineConstants" || element.Value != "$(DefineConstants);" + symbol)
                {
                    problems.Add($"{name}: {element.Name.LocalName} holds the symbol; only DefineConstants as $(DefineConstants);<symbol> may");
                }
                else if (conditions.Count != 1 || conditions[0] != condition)
                {
                    problems.Add($"{name}: the symbol is set under {(conditions.Count == 0 ? "no condition" : string.Join(" and ", conditions))}; only under {condition}");
                }
                else
                {
                    definitions++;
                }
            }
        }

        foreach (var file in Files(".sln", ".slnx", ".slnf", ".rsp", ".ps1", ".psm1", ".yml", ".yaml", ".cmd", ".bat"))
        {
            if (File.ReadAllText(file).Contains(symbol, StringComparison.Ordinal))
            {
                problems.Add($"{Relative(file)}: names the symbol, which a script, a solution or a response file could set for any configuration");
            }
        }

        Assert.True(problems.Count == 0, "The Test build's symbol is set outside the Test configuration of the projects docs/axKit/test-build.json names: " + string.Join("; ", problems));
        Assert.True(definitions >= defined.Count && defined.Count > 0, $"The list names {defined.Count} project(s) that set the symbol and {definitions} definition(s) were found: the reading looks at nothing.");
    }

    [Fact]
    public void The_symbol_stands_in_the_code_only_in_the_members_the_list_names()
    {
        var symbol = Symbol;
        var opening = "#if " + symbol;
        var uses = List()["uses"]!.AsArray()
            .Select(entry => (File: Text(entry!, "file"), Member: Text(entry!, "member"), Reason: Text(entry!, "reason")))
            .ToList();
        var seen = new HashSet<(string, string)>();
        var problems = new List<string>();

        foreach (var file in Files(".cs"))
        {
            var name = Relative(file);
            var lines = File.ReadAllLines(file);
            var members = uses.Where(use => use.File == name).Select(use => use.Member).ToList();
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (name.StartsWith("src/", StringComparison.Ordinal) && ImplicitConfigurationSymbol().IsMatch(line))
                {
                    problems.Add($"{name}:{i + 1}: reads the configuration's own symbol (TEST or RELEASE), a difference between the Test build and Release outside the list");
                }

                if (!line.Contains(symbol, StringComparison.Ordinal) || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line != opening)
                {
                    problems.Add($"{name}:{i + 1}: names the symbol other than as {opening}: {line}");
                    continue;
                }

                if (members.Count == 0)
                {
                    problems.Add($"{name}:{i + 1}: {opening} in a file the list's \"uses\" does not name");
                    continue;
                }

                // The block's part under the symbol: from the opening to its #else or #endif.
                var end = i + 1;
                while (end < lines.Length && lines[end].Trim() is not ("#else" or "#endif"))
                {
                    end++;
                }

                if (end == lines.Length)
                {
                    problems.Add($"{name}:{i + 1}: {opening} with no #else or #endif after it");
                    continue;
                }

                var code = new List<int>();
                for (var j = i + 1; j < end; j++)
                {
                    var inside = lines[j].Trim();
                    if (inside.StartsWith('#'))
                    {
                        problems.Add($"{name}:{j + 1}: a directive inside {opening}, which the list cannot follow: {inside}");
                    }
                    else if (inside.Length > 0 && !inside.StartsWith("//", StringComparison.Ordinal) && !inside.StartsWith('['))
                    {
                        code.Add(j);
                    }
                }

                if (code.Count == 0)
                {
                    continue;
                }

                if (Indent(lines[code[0]]) == MemberIndent)
                {
                    // A block of members: each member it declares is one the list names, read by the name it declares, so
                    // that a new member that only reads a listed one (bool StepIsHands => TestSwitchesTaken;) is a member
                    // of its own, not on the list.
                    foreach (var j in code.Where(j => Indent(lines[j]) == MemberIndent && lines[j].Trim() is not ("{" or "}")))
                    {
                        var declared = DeclaredName(lines[j].Trim());
                        if (declared is null || !members.Contains(declared))
                        {
                            problems.Add($"{name}:{j + 1}: under the symbol, and no one-line declaration of a member the list names: {lines[j].Trim()}");
                        }
                        else
                        {
                            seen.Add((name, declared));
                        }
                    }
                }
                else
                {
                    // A block inside a member: the member it stands in is one the list names.
                    var at = Array.FindLastIndex(lines, i, before => Indent(before) == MemberIndent && DeclaredName(before.Trim()) is not null);
                    var member = at < 0 ? null : DeclaredName(lines[at].Trim());
                    if (member is null || !members.Contains(member))
                    {
                        problems.Add($"{name}:{i + 1}: {opening} inside {member ?? "no member found"}, which the list's \"uses\" does not name");
                    }
                    else
                    {
                        seen.Add((name, member));
                    }
                }
            }
        }

        foreach (var use in uses.Where(use => !seen.Contains((use.File, use.Member))))
        {
            problems.Add($"{use.File}: the list names {use.Member} under the symbol, and it is not there");
        }

        Assert.True(problems.Count == 0, "The Test build's symbol stands outside docs/axKit/test-build.json's list, or the list names what is not there: " + string.Join("; ", problems));
        Assert.Contains(uses, use => use.Member == Text(List(), "marker"));
    }

    [Fact]
    public void Publish_and_release_name_no_configuration_but_the_shipped_one()
    {
        var ship = Text(List(), "ship");
        var problems = new List<string>();
        var named = 0;
        foreach (var script in new[] { "publish.ps1", "release.ps1" })
        {
            var text = File.ReadAllText(Path.Combine(Root, script));
            foreach (var match in ConfigurationsNamed(text))
            {
                named += script == "publish.ps1" ? 1 : 0;
                if (match.Groups["name"].Value != ship)
                {
                    problems.Add($"{script}: names the configuration {match.Groups["name"].Value}: {match.Value}");
                }
            }

            foreach (var forbidden in new[] { "DefineConstants", "Get-BuildKind 'play'", "Get-BuildKind play" })
            {
                if (text.Contains(forbidden, StringComparison.OrdinalIgnoreCase))
                {
                    problems.Add($"{script}: holds {forbidden}");
                }
            }
        }

        Assert.True(problems.Count == 0, $"What ships is built in {ship} alone: " + string.Join("; ", problems));
        Assert.True(named >= 2, $"publish.ps1 names {named} configuration(s): its two publishes are no longer read here.");
    }

    [Fact]
    public void Publish_scans_for_the_marker_before_every_pack()
    {
        var publish = File.ReadAllText(Path.Combine(Root, "publish.ps1")).ReplaceLineEndings("\n");
        var function = publish.IndexOf("function Assert-NoTestBuild", StringComparison.Ordinal);
        Assert.True(function > 0, "publish.ps1 has no Assert-NoTestBuild");
        var scan = SourceTexts.MemberOfText(publish, "function Assert-NoTestBuild");
        Assert.Contains("Find-TestBuildMarker", scan, StringComparison.Ordinal);
        // A scan that did not search the assembly of each project of "defined" proves nothing, -ZipOnly's above all.
        Assert.Contains("Get-TestBuildAssemblies", scan, StringComparison.Ordinal);
        Assert.Contains(". (Join-Path $root 'tools\\build-kind.ps1')", publish, StringComparison.Ordinal);

        var package = publish.IndexOf("Assert-NoTestBuild $package", StringComparison.Ordinal);
        var makeappx = publish.IndexOf("& $makeappx pack", StringComparison.Ordinal);
        Assert.True(package > function && package < makeappx, "The Store package is packed without the scan before it.");

        var scans = Regex.Matches(publish, @"Assert-NoTestBuild \$out\b").Select(match => match.Index).ToList();
        var zip = publish.IndexOf("Compress-Archive", StringComparison.Ordinal);
        Assert.True(scans.Count == 2 && scans.All(at => at > makeappx && at < zip), "The zip is packed without the scan before it, after the publish and in -ZipOnly.");
        Assert.True(publish.IndexOf("Assert-NoTestBuild $out", StringComparison.Ordinal) > publish.IndexOf("Write-Host \"Nothing to zip", StringComparison.Ordinal), "-ZipOnly zips without the scan.");
    }

    /// <summary>
    /// tools/build-kind.ps1 gives the list's two configurations and the assemblies of the projects that define the
    /// symbol, and finds the marker in a file that holds it. The AxKit.Core.dll this very test run loaded is searched
    /// too: built in Test (test.ps1) the scan is seen to find a real build with the door, not only a made-up file;
    /// built in Release (GitHub's build runs the tests so) it is seen to find nothing, a real Release without it.
    /// </summary>
    [Fact]
    public void Build_kind_gives_the_lists_configurations_and_finds_the_marker()
    {
        var list = List();
        using var folder = new TempFolder("test-build");
        var marked = folder.File("marked.dll", [0x4D, 0x5A, 0x00, .. System.Text.Encoding.ASCII.GetBytes(Text(list, "marker")), 0x00]);
        var clean = folder.File("clean.dll", [0x4D, 0x5A, 0x00, 0x01]);
        var core = typeof(AutomationEnvironment).Assembly.Location;
        var tool = Path.Combine(Root, "tools", "build-kind.ps1");
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command",
            $". '{tool}'; 'play=' + (Get-BuildKind 'play'); 'ship=' + (Get-BuildKind 'ship'); Get-TestBuildAssemblies | ForEach-Object {{ 'assembly=' + $_ }}; Find-TestBuildMarker @('{marked}', '{clean}', '{Path.Combine(folder.Path, "absent.dll")}', '{core}') | ForEach-Object {{ 'found=' + (Split-Path -Leaf $_) }}" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the script did not end");
        Assert.Equal(0, result.ExitCode);
        var lines = result.Output!.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var assemblies = list["defined"]!.AsArray().Select(entry => "assembly=" + Path.GetFileNameWithoutExtension(Text(entry!, "file")) + ".dll");
        var built = typeof(AutomationEnvironment).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
            .Cast<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration;
        Assert.True(built == Text(list, "play") || built == Text(list, "ship"), $"AxKit.Core was built in {built}, neither of the list's two.");
        string[] coreFound = built == Text(list, "play") ? ["found=" + Path.GetFileName(core)] : [];
        Assert.Equal(["play=" + Text(list, "play"), "ship=" + Text(list, "ship"), .. assemblies, "found=marked.dll", .. coreFound], lines);
    }

    [Fact]
    public void The_runner_and_every_script_that_builds_for_the_tests_build_the_configuration_the_list_plays()
    {
        var list = List();
        var play = Text(list, "play");
        var ship = Text(list, "ship");
        Assert.NotEqual(play, ship);
        var problems = new List<string>();

        var program = File.ReadAllText(Path.Combine(Root, "tools", "AxAutomate", "Program.cs"));
        if (!program.Contains($"PlayConfiguration = \"{play}\"", StringComparison.Ordinal) || !program.Contains("\"-c\", PlayConfiguration", StringComparison.Ordinal))
        {
            problems.Add($"tools/AxAutomate/Program.cs: --build does not build PlayConfiguration, \"{play}\"");
        }

        foreach (var script in BuildingScripts)
        {
            var text = File.ReadAllText(Path.Combine(Root, script));
            if (!text.Contains("tools\\build-kind.ps1", StringComparison.Ordinal) && !text.Contains("'build-kind.ps1'", StringComparison.Ordinal))
            {
                problems.Add($"{script}: does not dot-source tools/build-kind.ps1");
            }

            foreach (var match in ConfigurationsNamed(text))
            {
                problems.Add($"{script}: types the configuration {match.Groups["name"].Value} in place of Get-BuildKind: {match.Value}");
            }
        }

        var pass = File.ReadAllText(Path.Combine(Root, "nvda-pass.ps1"));
        if (!pass.Contains("publish.ps1", StringComparison.Ordinal) || ConfigurationsNamed(pass).Count > 0)
        {
            problems.Add("nvda-pass.ps1: does not play the program publish.ps1 makes, or builds one of its own");
        }

        // Every script that builds src\AxKit, runs the runner's --build or starts dotnet test asks Get-BuildKind 'play'
        // on each of its starts of dotnet build, test or run, a continued command read whole; a start with no
        // configuration (Debug) or with one from a variable set elsewhere fails. The list's otherBuilds alone differ.
        var others = list["otherBuilds"]!.AsArray().Select(entry => Text(entry!, "script")).ToList();
        var building = 0;
        foreach (var file in Files(".ps1").Where(file => !Relative(file).StartsWith("src/", StringComparison.Ordinal) && !Relative(file).StartsWith("tests/", StringComparison.Ordinal)))
        {
            var name = Relative(file);
            var starts = CodeLines(File.ReadAllText(file)).Where(line => DotnetStart().IsMatch(line)).ToList();
            var builds = starts.Any(line => DotnetStart().Match(line).Groups["verb"].Value == "test" || ProgramFolder().IsMatch(line) || line.Contains("--build", StringComparison.Ordinal));
            if (!builds)
            {
                continue;
            }

            if (others.Contains(name))
            {
                others.Remove(name);
                continue;
            }

            building++;
            foreach (var line in starts.Where(line => !line.Contains("Get-BuildKind 'play'", StringComparison.Ordinal)))
            {
                problems.Add($"{name}: starts dotnet without Get-BuildKind 'play': {line}");
            }
        }

        foreach (var other in others)
        {
            problems.Add($"{other}: the list's otherBuilds names it, and it builds src\\AxKit or tests nothing");
        }

        Assert.True(problems.Count == 0, $"What the tests and the window scripts play is built in {play} through tools/build-kind.ps1, and the pass with NVDA plays the published {ship}: " + string.Join("; ", problems));
        Assert.True(building >= 5, $"{building} script(s) were found building src\\AxKit or starting dotnet test: the reading looks at nothing.");
    }

    /// <summary>
    /// The window scripts' switches are compiled into the Test build alone and taken through its one gate (findings 1
    /// and 2 of the reading of 2026-12-26; the maintainer's answer of that day: the code removed from Release): each
    /// switch of the list's "switches" is read through its gate, an app's Requests that is TestSwitchesTaken or
    /// TestSwitchesTaken itself, on every line that compares a start's argument with it; no line of src outside a block
    /// under the symbol names a switch's constant, an app's gate, TestSwitchesTaken or a member of "doors", so that
    /// Release compiles none of them; and each door asks TestSwitchesTaken and never AutomationEnvironment.Requested,
    /// which is true in a test run of any build.
    /// </summary>
    [Fact]
    public void The_switches_are_taken_through_the_Test_builds_gate_alone()
    {
        var list = List();
        var symbol = Symbol;
        var gate = "AutomationEnvironment." + list["uses"]!.AsArray()
            .Where(entry => Text(entry!, "file") == "src/AxKit.Core/AutomationEnvironment.cs" && Text(entry!, "member") != Text(list, "marker"))
            .Select(entry => Text(entry!, "member")).Single();
        var raw = Files(".cs").Where(file => Relative(file).StartsWith("src/", StringComparison.Ordinal)).ToDictionary(Relative, File.ReadAllLines);
        var sources = raw.ToDictionary(pair => pair.Key, pair => pair.Value.Select(line => line.Trim()).Where(line => !line.StartsWith("//", StringComparison.Ordinal)).ToList());
        // Each source's code lines outside the symbol's blocks: what Release compiles.
        var released = raw.ToDictionary(pair => pair.Key, pair =>
        {
            var under = UnderSymbol(pair.Value, symbol);
            return pair.Value.Select((line, at) => (Line: line.Trim(), Under: under[at]))
                .Where(line => !line.Under && !line.Line.StartsWith("//", StringComparison.Ordinal) && !line.Line.StartsWith('#'))
                .Select(line => line.Line).ToList();
        });
        var problems = new List<string>();

        // Read outside the symbol's blocks anywhere in src: what Release would compile of the door.
        void NotReleased(string pattern, string what)
        {
            foreach (var (source, lines) in released)
            {
                problems.AddRange(lines.Where(line => Regex.IsMatch(line, pattern)).Select(line => $"{source}: names {what} outside a block under the symbol, so Release compiles it: {line}"));
            }
        }

        NotReleased($@"\b{gate.Split('.')[^1]}\b", gate);

        foreach (var entry in list["switches"]!.AsArray())
        {
            var file = Text(entry!, "file");
            var word = Text(entry!, "switch").Split(' ')[^1];
            var lines = sources[file];
            var constants = lines.Select(line => Regex.Match(line, $@"\bconst string (?<name>\w+) = ""{Regex.Escape(word)}"";")).Where(match => match.Success).Select(match => match.Groups["name"].Value).ToList();
            if (constants.Count != 1)
            {
                problems.Add($"{file}: {constants.Count} constant(s) hold {word}");
                continue;
            }

            var constant = constants[0];
            var through = Text(entry!, "gate");
            if (through != gate)
            {
                if (!through.EndsWith(".Requests", StringComparison.Ordinal) || !lines.Contains($"public static bool Requests => {gate};"))
                {
                    problems.Add($"{file}: the gate {through} is not the line public static bool Requests => {gate};");
                }
            }

            var gateName = through.Split('.')[^1];
            var reads = lines.Where(line => Regex.IsMatch(line, $@"\barguments?\s*(?:==|is\b)[^;]*\b{constant}\b")).ToList();
            if (reads.Count == 0)
            {
                problems.Add($"{file}: no line compares a start's argument with {constant}: the reading looks at nothing");
            }

            problems.AddRange(reads.Where(line => !Regex.IsMatch(line, $@"\b{gateName}\b")).Select(line => $"{file}: takes {word} without its gate {through}: {line}"));

            NotReleased($@"\b{constant}\b", $"the constant {constant} of {word}");
            if (through != gate)
            {
                // The app's gate: by its class's name anywhere, by its own name in its own file.
                NotReleased($@"\b{Regex.Escape(through)}\b", through);
                problems.AddRange(released[file].Where(line => Regex.IsMatch(line, $@"\b{gateName}\b")).Select(line => $"{file}: names {gateName} outside a block under the symbol, so Release compiles it: {line}"));
            }
        }

        foreach (var entry in list["doors"]!.AsArray())
        {
            var file = Text(entry!, "file");
            var member = Text(entry!, "member");
            NotReleased($@"\b{member}\b", $"the door {member}");
            var lines = raw[file];
            var at = Array.FindIndex(lines, line => Regex.IsMatch(line, $@"^\s+(?:public|internal|private)\s.*\b{member}\s*\("));
            if (at < 0)
            {
                problems.Add($"{file}: no member {member}");
                continue;
            }

            var end = Array.FindIndex(lines, at + 1, line => line == "    }");
            var body = string.Join("\n", lines[at..(end < 0 ? lines.Length : end + 1)].Where(line => !line.Trim().StartsWith("//", StringComparison.Ordinal)));
            if (!body.Contains(gate, StringComparison.Ordinal) || body.Contains("AutomationEnvironment.Requested", StringComparison.Ordinal))
            {
                problems.Add($"{file}: {member} does not ask {gate} alone");
            }
        }

        Assert.True(problems.Count == 0, "A window scripts' switch or door is taken outside the Test build's gate: " + string.Join("; ", problems));
    }

    /// <summary>
    /// No line of src that reads a start's arguments or a hand-over's paths (<c>argument</c>, <c>arguments</c>,
    /// <c>message.Paths</c>) asks AutomationEnvironment.Requested, nor its alias AutomationChannel.Requested (finding E of
    /// the reading of 2026-12-26): Requested is true in a test run of any build, the shipped Release among them, so a
    /// switch gated by it would come back into Release by a new name the list does not hold. Such a line asks
    /// TestSwitchesTaken, which Release does not have.
    /// </summary>
    [Fact]
    public void No_reading_of_a_starts_arguments_asks_whether_it_is_a_test_run_of_any_build()
    {
        var problems = new List<string>();
        foreach (var file in Files(".cs").Where(file => Relative(file).StartsWith("src/", StringComparison.Ordinal)))
        {
            foreach (var line in File.ReadAllLines(file).Select(line => line.Trim()).Where(line => !line.StartsWith("//", StringComparison.Ordinal)))
            {
                if (Regex.IsMatch(line, @"\b(?:arguments?|message\.Paths)\b") && Regex.IsMatch(line, @"\bAutomation(?:Environment|Channel)\.Requested\b"))
                {
                    problems.Add($"{Relative(file)}: {line}");
                }
            }
        }

        Assert.True(problems.Count == 0, "A start's arguments are read under the test run of any build, which Release has too; ask AutomationEnvironment.TestSwitchesTaken: " + string.Join("; ", problems));
    }

    /// <summary>
    /// Every condition on the configuration in a project, props or targets file is one of the list's "conditions", and
    /// each of those is there (finding 4): a difference between Test and Release beside the symbol is written in the list
    /// with its reason, or there is none.
    /// </summary>
    [Fact]
    public void Every_condition_on_the_configuration_is_one_the_list_names()
    {
        var listed = List()["conditions"]!.AsArray()
            .Select(entry => (File: Text(entry!, "file"), Element: Text(entry!, "element"), Condition: Text(entry!, "condition")))
            .ToList();
        var seen = new HashSet<(string, string, string)>();
        var problems = new List<string>();

        foreach (var file in Files(".csproj", ".props", ".targets"))
        {
            var name = Relative(file);
            foreach (var element in XDocument.Parse(File.ReadAllText(file)).Descendants())
            {
                var condition = element.Attribute("Condition")?.Value;
                if (condition is null || !condition.Contains("$(Configuration", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var found = (name, element.Name.LocalName, condition);
                if (listed.Contains(found))
                {
                    seen.Add(found);
                }
                else
                {
                    problems.Add($"{name}: {element.Name.LocalName} under {condition}, which the list's \"conditions\" does not name");
                }
            }
        }

        problems.AddRange(listed.Where(entry => !seen.Contains(entry)).Select(entry => $"{entry.File}: the list names {entry.Element} under {entry.Condition}, and it is not there"));
        Assert.True(problems.Count == 0, "A condition on the configuration differs from docs/axKit/test-build.json's \"conditions\": " + string.Join("; ", problems));
    }

    /// <summary>
    /// The solution builds every project in the Test build under its Test configurations (finding 8): for each Release row
    /// of a project there is the Test row of the same platform, mapped to Test, and every Test row maps to Test; a project
    /// added by dotnet sln add, which may map Test to Debug, fails here.
    /// </summary>
    [Fact]
    public void The_solution_maps_every_project_to_the_Test_build()
    {
        var play = Text(List(), "play");
        var ship = Text(List(), "ship");
        var lines = File.ReadAllLines(Path.Combine(Root, "AxKit.sln")).Select(line => line.Trim()).ToList();
        var rows = lines.Select(line => Regex.Match(line, @"^(?<project>\{[0-9A-Fa-f-]+\})\.(?<configuration>\w+)\|(?<platform>[^.]+)\.(?<kind>ActiveCfg|Build\.0) = (?<to>\w+)\|(?<toPlatform>.+)$"))
            .Where(match => match.Success).ToList();
        var problems = new List<string>();

        foreach (var platform in rows.Select(row => row.Groups["platform"].Value).Distinct())
        {
            if (!lines.Contains($"{play}|{platform} = {play}|{platform}"))
            {
                problems.Add($"the solution has no configuration {play}|{platform}");
            }
        }

        var tests = rows.Where(row => row.Groups["configuration"].Value == play).ToDictionary(row => (row.Groups["project"].Value, row.Groups["platform"].Value, row.Groups["kind"].Value));
        foreach (var release in rows.Where(row => row.Groups["configuration"].Value == ship))
        {
            var key = (release.Groups["project"].Value, release.Groups["platform"].Value, release.Groups["kind"].Value);
            if (!tests.TryGetValue(key, out var test))
            {
                problems.Add($"{key.Item1} has no {play}|{key.Item2}.{key.Item3}");
            }
            else if (test.Groups["toPlatform"].Value != release.Groups["toPlatform"].Value)
            {
                problems.Add($"{key.Item1}.{play}|{key.Item2}.{key.Item3} is on the platform {test.Groups["toPlatform"].Value}, Release on {release.Groups["toPlatform"].Value}");
            }
        }

        problems.AddRange(tests.Values.Where(row => row.Groups["to"].Value != play).Select(row => $"{row.Value}: a {play} row of the solution maps to {row.Groups["to"].Value}"));
        Assert.True(problems.Count == 0, $"The solution does not build every project in {play} under its {play} configurations: " + string.Join("; ", problems));
        Assert.True(tests.Count > 100, $"{tests.Count} {play} row(s) were read from AxKit.sln: the reading looks at nothing.");
    }
}

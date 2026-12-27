using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The roles of axKit's work, the interfaces between them and the rules of engagement are one table,
/// docs/axKit/roles.json (docs/axKit/working-process.md section 14; the maintainer's direction of 2026-12-26: our
/// protocols locked in like the key table). These facts hold the table to what it speaks of, both ways: the guard's
/// rows (tools/hooks/claude-guard.json), the agent types (.claude/agents), the skills (.claude/skills), the toolbox's
/// .ROLE headers, the steps of docs/axKit/process.json, and the holders and sources it names. Each fact fails on any
/// disagreement and names it; a change is made in the table and nowhere else.
/// </summary>
[Trait("Holds", "roles")]
public sealed class RolesTests
{
    private static string Root => SourceTexts.RepositoryRoot();

    /// <summary>A row of the guard's table: its id and the words of who and exceptWho.</summary>
    private sealed record GuardRow(string Id, string[] Who, string[] ExceptWho);

    /// <summary>A line of an actor's never: what it never does and what holds that.</summary>
    private sealed record NeverLine(string What, string[] HeldBy);

    /// <summary>An actor of the table.</summary>
    private sealed record Actor(string Id, string AgentType, string[] MayRun, string[] MayWrite, NeverLine[] Never)
    {
        public bool IsAgent => AgentType.Length > 0;
    }

    /// <summary>The .ROLE of a script of the toolbox: its Group and the users of its For line.</summary>
    private sealed record Role(string Group, string[] For);

    private static readonly Regex GuardRowId = new(@"^G\d+$", RegexOptions.CultureInvariant);
    private static readonly Regex TestClassName = new(@"^[A-Z]\w*Tests$", RegexOptions.CultureInvariant);
    private static readonly Regex Unheld = new(@"^unheld: (.*)$", RegexOptions.CultureInvariant);

    [Fact]
    public void The_guards_rows_name_actors_and_each_row_holds_a_never_line_of_an_actor_it_covers()
    {
        var actors = Actors();
        var rows = GuardRows();
        var problems = new List<string>();
        foreach (var row in rows)
        {
            foreach (var word in row.Who.Concat(row.ExceptWho))
            {
                if (word != "everyone" && word != "subagent" && actors.All(actor => actor.Id != word))
                {
                    problems.Add($"{row.Id}: '{word}' is not an actor of docs/axKit/roles.json");
                }
            }

            if (!actors.Any(actor => actor.Never.Any(line => line.HeldBy.Contains(row.Id))))
            {
                problems.Add($"{row.Id}: no actor's never line names it");
            }
        }

        foreach (var actor in actors)
        {
            foreach (var line in actor.Never)
            {
                foreach (var holder in line.HeldBy.Where(each => GuardRowId.IsMatch(each)))
                {
                    var row = rows.FirstOrDefault(each => each.Id == holder);
                    if (row is null)
                    {
                        problems.Add($"{actor.Id}: the never line '{line.What}' names {holder}, which is no row of the guard");
                    }
                    else if (!Covers(row, actor))
                    {
                        problems.Add($"{actor.Id}: the never line '{line.What}' names {holder}, a row that is not for {actor.Id}");
                    }
                }
            }
        }

        Assert.True(problems.Count == 0, "docs/axKit/roles.json and the guard's rows disagree:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_agent_type_is_an_actor_whose_mayRun_is_its_tools_and_holds_its_skills()
    {
        var actors = Actors();
        var problems = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, ".claude", "agents"), "*.md").Order(StringComparer.Ordinal))
        {
            var relative = ".claude/agents/" + Path.GetFileName(file);
            var actor = actors.FirstOrDefault(each => each.AgentType == relative);
            if (actor is null)
            {
                problems.Add($"{relative}: no actor has it as its agentType");
                continue;
            }

            var (fields, skills) = FrontMatter(file);
            if (fields.GetValueOrDefault("name") != actor.Id)
            {
                problems.Add($"{relative}: its name is not '{actor.Id}', the id of its actor, which the guard's rows name");
            }

            var tools = fields.GetValueOrDefault("tools", string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var named = actor.MayRun.Where(IsToolName).ToArray();
            problems.AddRange(tools.Except(named).Select(tool => $"{actor.Id}: the agent type has the tool {tool}, and its mayRun does not name it"));
            problems.AddRange(named.Except(tools).Select(tool => $"{actor.Id}: its mayRun names the tool {tool}, which its agent type does not have"));
            problems.AddRange(skills.Where(skill => !actor.MayRun.Contains("skill:" + skill)).Select(skill => $"{actor.Id}: the agent type has the skill {skill}, and its mayRun does not name it"));
        }

        foreach (var actor in actors.Where(each => each.IsAgent))
        {
            if (actor.AgentType.StartsWith(".claude/agents/", StringComparison.Ordinal))
            {
                if (!File.Exists(Path.Combine(Root, actor.AgentType)))
                {
                    problems.Add($"{actor.Id}: its agentType {actor.AgentType} is not in the repository");
                }
            }
            else if (!actor.AgentType.StartsWith("built-in ", StringComparison.Ordinal))
            {
                problems.Add($"{actor.Id}: its agentType is neither a file under .claude/agents nor 'built-in <type>'");
            }
        }

        Assert.True(problems.Count == 0, "docs/axKit/roles.json and the agent types disagree:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_skill_is_in_an_actors_mayRun_and_every_skill_named_there_exists()
    {
        var actors = Actors();
        var skills = Directory.GetDirectories(Path.Combine(Root, ".claude", "skills"))
            .Where(folder => File.Exists(Path.Combine(folder, "SKILL.md")))
            .Select(folder => Path.GetFileName(folder))
            .ToHashSet(StringComparer.Ordinal);
        var named = actors.SelectMany(actor => actor.MayRun.Where(entry => entry.StartsWith("skill:", StringComparison.Ordinal)).Select(entry => (actor.Id, Skill: entry[6..]))).ToList();
        var problems = new List<string>();
        problems.AddRange(skills.Order(StringComparer.Ordinal).Where(skill => named.All(each => each.Skill != skill)).Select(skill => $".claude/skills/{skill}: no actor's mayRun names it"));
        problems.AddRange(named.Where(each => !skills.Contains(each.Skill)).Select(each => $"{each.Id}: its mayRun names the skill {each.Skill}, which is not under .claude/skills"));
        Assert.True(problems.Count == 0, "docs/axKit/roles.json and the skills disagree:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_For_line_of_the_toolbox_names_an_actor_whose_mayRun_holds_the_script_and_back()
    {
        var actors = Actors();
        var scripts = Scripts();
        var problems = new List<string>();
        foreach (var (path, role) in scripts.OrderBy(each => each.Key, StringComparer.Ordinal))
        {
            foreach (var user in role.For.Where(user => user != "scripts"))
            {
                var actor = actors.FirstOrDefault(each => each.Id == user);
                if (actor is null)
                {
                    problems.Add($"{path}: For names '{user}', which is no actor of docs/axKit/roles.json and not 'scripts'");
                }
                else if (!Grants(actor, path, role))
                {
                    problems.Add($"{path}: For names {user}, and {user}'s mayRun holds neither group:{role.Group} nor the script");
                }
            }
        }

        foreach (var actor in actors)
        {
            var namedByFor = scripts.Values.Any(role => role.For.Contains(actor.Id));
            foreach (var entry in actor.MayRun)
            {
                if (entry.StartsWith("group:", StringComparison.Ordinal))
                {
                    var group = entry[6..];
                    if (scripts.Values.All(role => role.Group != group))
                    {
                        problems.Add($"{actor.Id}: its mayRun names {entry}, and no script of the toolbox is of that group");
                    }
                    else if (namedByFor && !scripts.Values.Any(role => role.Group == group && role.For.Contains(actor.Id)))
                    {
                        problems.Add($"{actor.Id}: its mayRun names {entry}, and no script of that group is For {actor.Id}");
                    }
                }
                else if (IsPath(entry))
                {
                    if (!InRepository(entry))
                    {
                        problems.Add($"{actor.Id}: its mayRun names {entry}, which is not in the repository");
                    }
                    else if (namedByFor && scripts.TryGetValue(entry, out var role) && !role.For.Contains(actor.Id))
                    {
                        problems.Add($"{actor.Id}: its mayRun names {entry}, whose For line does not name {actor.Id}");
                    }
                }
            }
        }

        Assert.True(problems.Count == 0, "docs/axKit/roles.json and the toolbox's For lines disagree:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_step_of_the_procedure_is_run_by_an_actor_and_every_interface_script_is_a_step()
    {
        var actors = Actors();
        var scripts = Scripts();
        var table = Table();
        using var process = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "process.json")));
        var steps = new List<(string Id, string Script)>();
        foreach (var moment in process.RootElement.GetProperty("moments").EnumerateArray())
        {
            foreach (var step in moment.GetProperty("steps").EnumerateArray())
            {
                var script = Text(step, "script");
                if (script.Length > 0)
                {
                    steps.Add(($"{Text(moment, "id")}/{Text(step, "id")}", script));
                }
            }
        }

        var problems = new List<string>();
        var skill = new Regex(@"^\.claude/skills/([^/]+)/SKILL\.md$", RegexOptions.CultureInvariant);
        foreach (var (id, script) in steps)
        {
            if (script.EndsWith(".ps1", StringComparison.Ordinal))
            {
                if (!scripts.TryGetValue(script, out var role))
                {
                    problems.Add($"process.json {id}: {script} is no script of the toolbox with a .ROLE");
                }
                else if (!role.For.Contains("scripts") && !actors.Any(actor => role.For.Contains(actor.Id) && Grants(actor, script, role)))
                {
                    problems.Add($"process.json {id}: no actor's mayRun holds {script}");
                }
            }
            else if (skill.Match(script) is { Success: true } found)
            {
                if (!actors.Any(actor => actor.MayRun.Contains("skill:" + found.Groups[1].Value)))
                {
                    problems.Add($"process.json {id}: no actor's mayRun names the skill {found.Groups[1].Value}");
                }
            }
            else if (!InRepository(script))
            {
                problems.Add($"process.json {id}: {script} is not in the repository");
            }
        }

        foreach (var entry in table.GetProperty("interfaces").EnumerateArray())
        {
            var tool = Text(entry, "tool");
            if (tool.EndsWith(".ps1", StringComparison.Ordinal) && steps.All(step => step.Script != tool))
            {
                problems.Add($"interface {Text(entry, "id")}: its tool {tool} is the script of no step of docs/axKit/process.json");
            }
        }

        Assert.True(problems.Count == 0, "docs/axKit/roles.json and the steps of docs/axKit/process.json disagree:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_interface_joins_two_actors_by_a_tool_that_exists()
    {
        var actors = Actors();
        var problems = new List<string>();
        foreach (var entry in Table().GetProperty("interfaces").EnumerateArray())
        {
            var id = Text(entry, "id");
            var from = actors.FirstOrDefault(actor => actor.Id == Text(entry, "from"));
            var to = actors.FirstOrDefault(actor => actor.Id == Text(entry, "to"));
            if (from is null)
            {
                problems.Add($"interface {id}: from '{Text(entry, "from")}' is no actor");
                continue;
            }

            if (to is null && !from.MayWrite.Any(place => place.StartsWith(Text(entry, "to") + "/", StringComparison.Ordinal)))
            {
                problems.Add($"interface {id}: to '{Text(entry, "to")}' is neither an actor nor a place {from.Id} may write");
            }

            var tool = Text(entry, "tool");
            if (IsPath(tool) || tool.EndsWith(".md", StringComparison.Ordinal))
            {
                if (!InRepository(tool))
                {
                    problems.Add($"interface {id}: its tool {tool} is not in the repository");
                }
            }
            else if (!Runs(from, tool) && !(to is not null && Runs(to, tool)))
            {
                problems.Add($"interface {id}: its tool {tool} is neither a path of the repository nor in the mayRun of {from.Id} or of its receiver");
            }
        }

        Assert.True(problems.Count == 0, "The interfaces of docs/axKit/roles.json do not hold:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_holder_is_a_guard_row_a_test_class_or_a_path_and_unheld_names_an_open_item()
    {
        var table = Table();
        var holders = new List<(string Where, string[] HeldBy)>();
        foreach (var actor in Actors())
        {
            holders.AddRange(actor.Never.Select(line => ($"{actor.Id}: '{line.What}'", line.HeldBy)));
        }

        foreach (var entry in table.GetProperty("engagement").EnumerateArray())
        {
            holders.Add(($"engagement {Text(entry, "id")}", Strings(entry, "heldBy")));
        }

        var rows = GuardRows().Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
        var classes = TestClasses();
        var open = OpenItemTitles();
        var problems = new List<string>();
        foreach (var (where, heldBy) in holders)
        {
            if (heldBy.Length == 0)
            {
                problems.Add($"{where}: nothing holds it; where nothing does yet, 'unheld: <words of its open item>' (care is never a holder)");
            }

            foreach (var holder in heldBy)
            {
                if (GuardRowId.IsMatch(holder))
                {
                    if (!rows.Contains(holder))
                    {
                        problems.Add($"{where}: {holder} is no row of the guard");
                    }
                }
                else if (Unheld.Match(holder) is { Success: true } unheld)
                {
                    var words = unheld.Groups[1].Value.Trim();
                    if (words.Length == 0 || heldBy.Length > 1)
                    {
                        problems.Add($"{where}: 'unheld' stands alone in its heldBy, with the words of the open item that builds its holder");
                    }
                    else if (open is not null && !open.Any(title => title.Contains(words, StringComparison.OrdinalIgnoreCase)))
                    {
                        problems.Add($"{where}: 'unheld: {words}' names no open item of the priorities list");
                    }
                }
                else if (TestClassName.IsMatch(holder))
                {
                    if (!classes.Contains(holder))
                    {
                        problems.Add($"{where}: {holder} is no test class of the test projects");
                    }
                }
                else if (IsPath(holder))
                {
                    if (!InRepository(holder))
                    {
                        problems.Add($"{where}: {holder} is not in the repository");
                    }
                }
                else
                {
                    problems.Add($"{where}: '{holder}' is neither a row of the guard, a test class, a path of the repository nor 'unheld: <words>' (care is never a holder)");
                }
            }
        }

        Assert.True(problems.Count == 0, "A holder of docs/axKit/roles.json does not hold:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_rule_of_engagement_has_a_source_that_exists()
    {
        var rules = new HashSet<string>(StringComparer.Ordinal);
        var inRules = false;
        foreach (var line in File.ReadLines(Path.Combine(Root, "CLAUDE.md")))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                inRules = line == "## Rules of the bundle";
            }
            else if (inRules && Regex.Match(line, @"^(\d+)\. ") is { Success: true } number)
            {
                rules.Add(number.Groups[1].Value);
            }
        }

        var sections = File.ReadLines(Path.Combine(Root, "docs", "axKit", "working-process.md"))
            .Select(line => Regex.Match(line, @"^#{2,3} (\d+(?:\.\d+)?)[.\s]"))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var entry in Table().GetProperty("engagement").EnumerateArray())
        {
            var id = Text(entry, "id");
            var source = Text(entry, "source");
            if (Regex.Match(source, @"^CLAUDE\.md rule (\d+)$") is { Success: true } rule)
            {
                if (!rules.Contains(rule.Groups[1].Value))
                {
                    problems.Add($"engagement {id}: the root CLAUDE.md has no rule {rule.Groups[1].Value}");
                }
            }
            else if (Regex.Match(source, @"^docs/axKit/working-process\.md section (\d+(?:\.\d+)?)$") is { Success: true } section)
            {
                if (!sections.Contains(section.Groups[1].Value))
                {
                    problems.Add($"engagement {id}: docs/axKit/working-process.md has no section {section.Groups[1].Value}");
                }
            }
            else if (Regex.Match(source, @"^the maintainer's decision of (\d{4}-\d{2}-\d{2})$") is { Success: true } decision)
            {
                if (!DateOnly.TryParseExact(decision.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                {
                    problems.Add($"engagement {id}: {decision.Groups[1].Value} is no date");
                }
            }
            else
            {
                problems.Add($"engagement {id}: its source '{source}' is neither 'CLAUDE.md rule <n>', 'docs/axKit/working-process.md section <n>' nor 'the maintainer's decision of <date>'");
            }
        }

        Assert.True(problems.Count == 0, "A source of docs/axKit/roles.json is not there:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_entry_has_its_id_once_and_its_fields()
    {
        var table = Table();
        var problems = new List<string>();
        var lists = new (string List, string[] Texts, string[] Lists)[]
        {
            ("actors", ["id", "what"], ["does", "decides", "mayRun", "mayWrite", "never"]),
            ("interfaces", ["id", "from", "to", "carries", "form", "tool"], []),
            ("engagement", ["id", "rule", "source"], ["heldBy"]),
        };
        foreach (var (list, texts, arrays) in lists)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in table.GetProperty(list).EnumerateArray())
            {
                var id = Text(entry, "id");
                if (id.Length > 0 && !seen.Add(id))
                {
                    problems.Add($"{list}: the id '{id}' is written twice");
                }

                problems.AddRange(texts.Where(name => Text(entry, name).Trim().Length == 0).Select(name => $"{list} '{id}': no {name}"));
                problems.AddRange(arrays.Where(name => !entry.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array).Select(name => $"{list} '{id}': no list {name}"));
            }
        }

        foreach (var actor in Actors())
        {
            problems.AddRange(actor.Never.Where(line => line.What.Trim().Length == 0).Select(_ => $"actors '{actor.Id}': a never line without its words"));
        }

        Assert.True(problems.Count == 0, "docs/axKit/roles.json is not whole:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_skill_names_in_its_description_an_actor_whose_mayRun_holds_it()
    {
        var actors = Actors();
        var problems = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, ".claude", "skills"), "SKILL.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var skill = Path.GetFileName(Path.GetDirectoryName(file)!);
            var description = FrontMatter(file).Fields.GetValueOrDefault("description", string.Empty);
            if (!actors.Any(actor => Regex.IsMatch(description, $@"\b{Regex.Escape(actor.Id)}\b", RegexOptions.IgnoreCase) && actor.MayRun.Contains("skill:" + skill)))
            {
                problems.Add($".claude/skills/{skill}: its description names no actor whose mayRun holds it");
            }
        }

        Assert.True(problems.Count == 0, "The skills' descriptions and docs/axKit/roles.json disagree:\n" + string.Join("\n", problems));
    }

    // ---- Reading the table and what it speaks of ----

    private static JsonElement Table()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "roles.json")));
        return document.RootElement.Clone();
    }

    private static List<Actor> Actors() =>
        Table().GetProperty("actors").EnumerateArray().Select(actor => new Actor(
            Text(actor, "id"),
            Text(actor, "agentType"),
            Strings(actor, "mayRun"),
            Strings(actor, "mayWrite"),
            actor.TryGetProperty("never", out var never) && never.ValueKind == JsonValueKind.Array
                ? never.EnumerateArray().Select(line => new NeverLine(Text(line, "what"), Strings(line, "heldBy"))).ToArray()
                : [])).ToList();

    private static List<GuardRow> GuardRows()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "tools", "hooks", "claude-guard.json")));
        return document.RootElement.GetProperty("rows").EnumerateArray().Select(row => new GuardRow(
            Text(row, "id"),
            Text(row, "who").Split(' ', StringSplitOptions.RemoveEmptyEntries),
            Text(row, "exceptWho").Split(' ', StringSplitOptions.RemoveEmptyEntries))).ToList();
    }

    /// <summary>Whether a row of the guard is for an actor: the guard judges the sessions of Claude Code, never the owner.</summary>
    private static bool Covers(GuardRow row, Actor actor)
    {
        if (actor.Id == "owner" || row.ExceptWho.Contains(actor.Id))
        {
            return false;
        }

        return row.Who.Contains("everyone") || (row.Who.Contains("subagent") && actor.IsAgent) || row.Who.Contains(actor.Id);
    }

    /// <summary>The fields of an agent type's front matter, and the names of its skills.</summary>
    private static (Dictionary<string, string> Fields, List<string> Skills) FrontMatter(string file)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var skills = new List<string>();
        var lines = File.ReadAllText(file).ReplaceLineEndings("\n").Split('\n');
        var inSkills = false;
        for (var index = 1; index < lines.Length && lines[0] == "---" && lines[index] != "---"; index++)
        {
            var line = lines[index];
            if (inSkills && line.StartsWith("  - ", StringComparison.Ordinal))
            {
                skills.Add(line[4..].Trim());
                continue;
            }

            inSkills = false;
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0 && !line.StartsWith(' '))
            {
                var name = line[..colon];
                fields[name] = line[(colon + 1)..].Trim();
                inSkills = name == "skills";
            }
        }

        return (fields, skills);
    }

    /// <summary>The scripts of the toolbox (the top folder's and tools'), by their path, each with its .ROLE.</summary>
    private static Dictionary<string, Role> Scripts()
    {
        var scripts = new Dictionary<string, Role>(StringComparer.Ordinal);
        var files = Directory.GetFiles(Root, "*.ps1").Select(file => (Path: Path.GetFileName(file), File: file))
            .Concat(Directory.GetFiles(Path.Combine(Root, "tools"), "*.ps1").Select(file => (Path: "tools/" + Path.GetFileName(file), File: file)));
        foreach (var (path, file) in files)
        {
            string? group = null;
            string[]? users = null;
            var inRole = false;
            foreach (var line in File.ReadLines(file))
            {
                var trimmed = line.Trim();
                if (trimmed == ".ROLE")
                {
                    inRole = true;
                    continue;
                }

                if (!inRole)
                {
                    continue;
                }

                if (trimmed == "#>" || trimmed.StartsWith('.'))
                {
                    break;
                }

                if (trimmed.StartsWith("Group:", StringComparison.Ordinal))
                {
                    group = trimmed[6..].Trim();
                }
                else if (trimmed.StartsWith("For:", StringComparison.Ordinal))
                {
                    users = trimmed[4..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                }
            }

            if (group is not null && users is not null)
            {
                scripts[path] = new Role(group, users);
            }
        }

        return scripts;
    }

    /// <summary>The names of the classes of the test projects.</summary>
    private static HashSet<string> TestClasses()
    {
        var classes = new HashSet<string>(StringComparer.Ordinal);
        var declaration = new Regex(@"\bclass\s+(\w+)", RegexOptions.CultureInvariant);
        foreach (var project in Directory.GetDirectories(Path.Combine(Root, "tests"), "*.Tests"))
        {
            foreach (var file in Directory.GetFiles(project, "*.cs", SearchOption.AllDirectories))
            {
                foreach (Match match in declaration.Matches(File.ReadAllText(file)))
                {
                    classes.Add(match.Groups[1].Value);
                }
            }
        }

        return classes;
    }

    /// <summary>
    /// The titles of the open items of the priorities list beside the repository (or beside a folder above it: a
    /// worktree lies inside the checkout), as tools/items.ps1 reads them; null where no list is there (GitHub's build,
    /// another computer), and the words of an "unheld" are then not looked up. No title is ever printed.
    /// </summary>
    private static List<string>? OpenItemTitles()
    {
        for (var folder = new DirectoryInfo(Root); folder?.Parent is { } parent; folder = parent)
        {
            var list = Path.Combine(parent.FullName, "axkit-management", "priorities");
            if (!Directory.Exists(list))
            {
                continue;
            }

            var titles = new List<string>();
            foreach (var file in Directory.GetFiles(list, "*.json"))
            {
                if (Path.GetFileName(file) == "list.json")
                {
                    continue;
                }

                try
                {
                    using var item = JsonDocument.Parse(File.ReadAllText(file));
                    var root = item.RootElement;
                    if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schema", out _))
                    {
                        continue;
                    }

                    var done = root.TryGetProperty("Done", out var value) && value.ValueKind == JsonValueKind.True;
                    if (!done)
                    {
                        var title = Text(root, "Title");
                        titles.Add(title.Length > 0 ? title : Path.GetFileNameWithoutExtension(file));
                    }
                }
                catch (JsonException)
                {
                }
            }

            return titles;
        }

        return null;
    }

    // ---- Small readers ----

    private static bool Grants(Actor actor, string path, Role role) =>
        actor.MayRun.Contains("*") || actor.MayRun.Contains("group:" + role.Group) || actor.MayRun.Contains(path);

    private static bool Runs(Actor actor, string tool) => actor.MayRun.Contains("*") || actor.MayRun.Contains(tool);

    /// <summary>A script or file named by its path from the repository's top.</summary>
    private static bool IsPath(string entry) => entry.Contains('/') || entry.EndsWith(".ps1", StringComparison.Ordinal);

    /// <summary>A tool of Claude Code named in a mayRun: neither a group, a skill, a path nor everything.</summary>
    private static bool IsToolName(string entry) =>
        entry != "*" && !entry.StartsWith("group:", StringComparison.Ordinal) && !entry.StartsWith("skill:", StringComparison.Ordinal) && !IsPath(entry);

    private static bool InRepository(string path)
    {
        var full = Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(full) || Directory.Exists(full);
    }

    private static string[] Strings(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Select(each => each.GetString() ?? string.Empty).ToArray()
            : [];

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
}

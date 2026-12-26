using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The files that shape Claude Code's work in this repository are held to the limits Claude Code itself has, so that a
/// file is not cut or ignored without anyone seeing it. A skill (<c>.claude/skills/&lt;name&gt;/SKILL.md</c>) has a front
/// matter with a name and a description under the listing's cut, no <c>allowed-tools</c>, <c>hooks</c> or <c>model</c>
/// line (a skill advises and grants nothing), and names only scripts of <c>tools</c> that exist. An agent
/// (<c>.claude/agents/&lt;name&gt;.md</c>, when the folder exists) has a model and a closed list of tools without
/// Agent, a web tool or a tool of an MCP server. A file under <c>.claude/rules</c> (when it exists) stays under a size
/// cap. The fixtures under <c>tests/fixtures/claude-files</c> show each fault failing, one fixture a fault, and a good
/// file of each kind passing.
/// </summary>
[Trait("Holds", "documents")]
public sealed class ClaudeFilesTests
{
    /// <summary>The listing's cut of a skill's description, in characters.</summary>
    private const int DescriptionLimit = 1536;

    /// <summary>The cap of one file under <c>.claude/rules</c>, in bytes.</summary>
    private const int RuleLimit = 8192;

    /// <summary>The fault each fixture shows (its id as the message begins with it); a good file has none.</summary>
    private static readonly (string File, string Fault)[] Fixtures =
    [
        ("skill-good.md", ""),
        ("skill-fault-no-front-matter.md", "no-front-matter"),
        ("skill-fault-no-name.md", "no-name"),
        ("skill-fault-no-description.md", "no-description"),
        ("skill-fault-long-description.md", "long-description"),
        ("skill-fault-allowed-tools.md", "forbidden-line"),
        ("skill-fault-hooks.md", "forbidden-line"),
        ("skill-fault-model.md", "forbidden-line"),
        ("skill-fault-missing-script.md", "missing-script"),
        ("agent-good.md", ""),
        ("agent-fault-no-model.md", "no-model"),
        ("agent-fault-no-tools.md", "no-tools"),
        ("agent-fault-open-tools.md", "open-tools"),
        ("agent-fault-agent-tool.md", "forbidden-tool"),
        ("agent-fault-web-tool.md", "forbidden-tool"),
        ("agent-fault-mcp-tool.md", "forbidden-tool"),
        ("rule-good.md", ""),
        ("rule-fault-too-big.md", "rule-too-big"),
    ];

    [Fact]
    public void The_Claude_files_of_the_repository_keep_their_limits()
    {
        var root = SourceTexts.RepositoryRoot();
        var faults = new List<string>();
        var skills = Path.Combine(root, ".claude", "skills");
        if (Directory.Exists(skills))
        {
            foreach (var file in Directory.GetFiles(skills, "SKILL.md", SearchOption.AllDirectories))
            {
                faults.AddRange(CheckSkill(root, Relative(root, file), File.ReadAllText(file)));
            }
        }
        var agents = Path.Combine(root, ".claude", "agents");
        if (Directory.Exists(agents))
        {
            foreach (var file in Directory.GetFiles(agents, "*.md", SearchOption.TopDirectoryOnly))
            {
                faults.AddRange(CheckAgent(Relative(root, file), File.ReadAllText(file)));
            }
        }
        var rules = Path.Combine(root, ".claude", "rules");
        if (Directory.Exists(rules))
        {
            foreach (var file in Directory.GetFiles(rules, "*", SearchOption.AllDirectories))
            {
                faults.AddRange(CheckRule(Relative(root, file), new FileInfo(file).Length));
            }
        }
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    }

    [Fact]
    public void Each_fixture_shows_its_one_fault_and_the_good_files_pass()
    {
        var root = SourceTexts.RepositoryRoot();
        var folder = Path.Combine(root, "tests", "fixtures", "claude-files");
        var problems = new List<string>();
        foreach (var (name, fault) in Fixtures)
        {
            var path = Path.Combine(folder, name);
            var found = Check(root, name, path);
            if (fault.Length == 0)
            {
                if (found.Count != 0)
                {
                    problems.Add($"{name} should pass, and says: {string.Join(" | ", found)}");
                }
            }
            else if (found.Count != 1 || !found[0].StartsWith("[" + fault + "]", StringComparison.Ordinal))
            {
                problems.Add($"{name} should show [{fault}] alone, and shows: {(found.Count == 0 ? "nothing" : string.Join(" | ", found))}");
            }
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Every_fixture_file_is_tried_by_a_row_of_the_list()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "fixtures", "claude-files");
        var named = Fixtures.Select(f => f.File).ToHashSet(StringComparer.Ordinal);
        var onDisk = Directory.GetFiles(folder).Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(named.OrderBy(n => n, StringComparer.Ordinal), onDisk.OrderBy(n => n, StringComparer.Ordinal)!);
    }

    /// <summary>A fixture is read as the kind its name begins with: skill, agent or rule.</summary>
    private static List<string> Check(string root, string label, string path)
    {
        if (label.StartsWith("skill-", StringComparison.Ordinal))
        {
            return CheckSkill(root, label, File.ReadAllText(path));
        }
        if (label.StartsWith("agent-", StringComparison.Ordinal))
        {
            return CheckAgent(label, File.ReadAllText(path));
        }
        return CheckRule(label, new FileInfo(path).Length);
    }

    private static List<string> CheckSkill(string root, string label, string text)
    {
        var faults = new List<string>();
        var front = FrontMatter(text);
        if (front is null)
        {
            faults.Add($"[no-front-matter] {label}: the file does not begin with a front matter between two --- lines. Mend: add one with a name and a description.");
            return faults;
        }
        if (!front.ContainsKey("name") || front["name"].Length == 0)
        {
            faults.Add($"[no-name] {label}: the front matter has no name. Mend: add a name line.");
        }
        if (!front.ContainsKey("description") || front["description"].Length == 0)
        {
            faults.Add($"[no-description] {label}: the front matter has no description. Mend: add a description line saying what the skill does and when to use it.");
        }
        else if (front["description"].Length >= DescriptionLimit)
        {
            faults.Add($"[long-description] {label}: the description is {front["description"].Length} characters; the listing cuts at {DescriptionLimit}. Mend: shorten it and keep the detail in the body.");
        }
        foreach (var key in new[] { "allowed-tools", "hooks", "model" })
        {
            if (front.ContainsKey(key))
            {
                faults.Add($"[forbidden-line] {label}: the front matter has a {key} line; a skill advises and grants nothing. Mend: remove it.");
            }
        }
        foreach (Match m in Regex.Matches(text, @"tools[\\/]([A-Za-z0-9_.-]+\.ps1)"))
        {
            if (!File.Exists(Path.Combine(root, "tools", m.Groups[1].Value)))
            {
                faults.Add($"[missing-script] {label}: names tools\\{m.Groups[1].Value}, which is not in the repository. Mend: correct the name or remove the line.");
            }
        }
        return faults;
    }

    private static List<string> CheckAgent(string label, string text)
    {
        var faults = new List<string>();
        var front = FrontMatter(text);
        if (front is null)
        {
            faults.Add($"[no-front-matter] {label}: the file does not begin with a front matter between two --- lines. Mend: add one.");
            return faults;
        }
        if (!front.ContainsKey("model") || front["model"].Length == 0)
        {
            faults.Add($"[no-model] {label}: the front matter has no model line. Mend: name the model.");
        }
        if (!front.ContainsKey("tools") || front["tools"].Length == 0)
        {
            faults.Add($"[no-tools] {label}: the front matter has no tools line, so the agent would hold every tool. Mend: list the tools it needs.");
            return faults;
        }
        var tools = front["tools"].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (tools.Contains("*"))
        {
            faults.Add($"[open-tools] {label}: the tools line is open (*). Mend: list the tools by name.");
            return faults;
        }
        foreach (var tool in tools)
        {
            if (tool == "Agent" || tool.StartsWith("Web", StringComparison.Ordinal) || tool.StartsWith("mcp__", StringComparison.Ordinal))
            {
                faults.Add($"[forbidden-tool] {label}: the tools line has {tool}; an agent never starts agents, reaches the web or uses an MCP tool. Mend: remove it.");
            }
        }
        return faults;
    }

    private static List<string> CheckRule(string label, long bytes)
    {
        var faults = new List<string>();
        if (bytes >= RuleLimit)
        {
            faults.Add($"[rule-too-big] {label}: {bytes} bytes; a rule file stays under {RuleLimit}. Mend: split it or move the detail to a document it points to.");
        }
        return faults;
    }

    /// <summary>The top-level <c>key: value</c> lines between the first two --- lines, or null when there is no front matter.</summary>
    private static Dictionary<string, string>? FrontMatter(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        if (lines.Length == 0 || lines[0].TrimEnd() != "---")
        {
            return null;
        }
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 1; i < lines.Length; i++)
        {
            if (lines[i].TrimEnd() == "---")
            {
                return values;
            }
            var m = Regex.Match(lines[i], @"^([A-Za-z][A-Za-z0-9_-]*):\s*(.*)$");
            if (m.Success)
            {
                values[m.Groups[1].Value] = m.Groups[2].Value.Trim();
            }
        }
        return null;
    }

    private static string Relative(string root, string file) => Path.GetRelativePath(root, file);
}

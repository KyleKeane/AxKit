using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The page of the standing tools (<c>tools/toolbox.ps1</c>), run by Windows PowerShell: the page a builder is started
/// with sets the repository's tools out in the order of a builder's work, each with its sentence and one example
/// line, ends with the tools that are not a builder's and why, and stays under 120 lines; and -Check fails, in a folder
/// of the test's own, on a script without its .ROLE, a coordinator's tool without its Why, an example that names
/// another script and an example of the group find that fails when run. That the repository's own scripts pass -Check
/// is tools\pages.ps1's quick check, at every push and first in GitHub's build, and not repeated here.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class ToolboxScriptTests
{
    private static ProcessResult Run(string root, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(root, "tools", "toolbox.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "toolbox.ps1 did not end");
        return result;
    }

    [Fact]
    public void The_builders_page_follows_the_order_of_the_work_and_ends_with_what_is_not_the_builders()
    {
        var result = Run(SourceTexts.RepositoryRoot(), "-For", "builder");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.True(lines.Length < 120, $"the builder's page is {lines.Length} lines");
        Assert.DoesNotContain(lines, line => line.StartsWith("# Left out:", StringComparison.Ordinal));
        var headings = lines.Where(line => line.StartsWith("## ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(
            [
                "## Find where a thing is, before you change it",
                "## Run the tests of what you changed",
                "## Play the window scripts you wrote or changed",
                "## Check before the report",
                "## Write what you owe, through its tool",
                "## Not yours: the coordinator's. What you need of one goes into your report.",
            ],
            headings);

        // Each tool of the builder's groups: its line, then its one example, which names the tool itself.
        var notYours = Array.IndexOf(lines, headings[^1]);
        for (var at = 0; at < notYours; at++)
        {
            if (!lines[at].StartsWith("- ", StringComparison.Ordinal))
            {
                continue;
            }

            var path = lines[at][2..lines[at].IndexOf(':', StringComparison.Ordinal)];
            Assert.StartsWith("    ", lines[at + 1], StringComparison.Ordinal);
            Assert.Contains(".\\" + path, lines[at + 1], StringComparison.Ordinal);
        }

        foreach (var tool in new[] { "tools\\touches.ps1", "tools\\rules.ps1", "tools\\components.ps1", "test.ps1", "tools\\run-scripts.ps1", "tools\\pages.ps1", "tools\\script-lint.ps1", "tools\\owed.ps1", "tools\\replace.ps1" })
        {
            Assert.Contains(lines[..notYours], line => line.StartsWith("- " + tool + ":", StringComparison.Ordinal));
        }

        // What a builder never runs is named after it, each with why, and not before.
        foreach (var tool in new[] { "tools\\commit.ps1", "tools\\push-and-watch.ps1", "tools\\bring.ps1", "tools\\item.ps1", "release.ps1", "nvda-pass.ps1" })
        {
            Assert.Contains(lines[notYours..], line => line.StartsWith("- " + tool + ": ", StringComparison.Ordinal));
            Assert.DoesNotContain(lines[..notYours], line => line.StartsWith("- " + tool + ":", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// The writer's page (the friction review of 2026-12-26: the writer had no page, and its brief listed its tools by
    /// hand): the builder's groups, holding exactly the scripts of the writer's mayRun in docs/axKit/roles.json, a
    /// builder's own tools such as tools/run-scripts.ps1 left out, and the coordinator's tools named after them.
    /// </summary>
    [Fact]
    public void The_writers_page_holds_the_scripts_of_its_mayRun_and_no_other()
    {
        var root = SourceTexts.RepositoryRoot();
        using var roles = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "docs", "axKit", "roles.json")));
        var writer = roles.RootElement.GetProperty("actors").EnumerateArray().Single(actor => actor.GetProperty("id").GetString() == "writer");
        var scripts = writer.GetProperty("mayRun").EnumerateArray().Select(entry => entry.GetString()!)
            .Where(entry => entry.EndsWith(".ps1", StringComparison.Ordinal))
            .Select(entry => entry.Replace('/', '\\'))
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.NotEmpty(scripts);

        var result = Run(root, "-For", "writer");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.StartsWith("# The writer's tools", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain(lines, line => line.StartsWith("# Left out:", StringComparison.Ordinal));
        var notYours = Array.IndexOf(lines, "## Not yours: the coordinator's. What you need of one goes into your report.");
        Assert.True(notYours > 0, result.Printed);
        var onPage = lines[..notYours].Where(line => line.StartsWith("- ", StringComparison.Ordinal))
            .Select(line => line[2..line.IndexOf(':', StringComparison.Ordinal)])
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(scripts, onPage);
        Assert.DoesNotContain("tools\\run-scripts.ps1", onPage);
        Assert.Contains(lines[notYours..], line => line.StartsWith("- tools\\bring.ps1: ", StringComparison.Ordinal));
    }

    /// <summary>A writer's tool stays in the builder's groups, as a builder's does: one in another group is a fault of -Check, and left out of the writer's page.</summary>
    [Fact]
    public void The_check_fails_on_a_writers_tool_outside_the_builders_groups()
    {
        using var root = new TempFolder("toolbox-script");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        root.File("tools/toolbox.ps1", File.ReadAllText(Path.Combine(tools, "toolbox.ps1")));
        root.File("tools/ordinal.ps1", File.ReadAllText(Path.Combine(tools, "ordinal.ps1")));
        root.File("tools/kept.ps1", "<#\n.SYNOPSIS\nA writer's tool in the group of the pages.\n\n.ROLE\n  Group: pages\n  For: writer\n  Example: .\\tools\\kept.ps1\n#>\nexit 0\n");
        root.File("tools/fit.ps1", "<#\n.SYNOPSIS\nA writer's tool to write with.\n\n.ROLE\n  Group: write\n  For: writer\n  Example: .\\tools\\fit.ps1\n#>\nexit 0\n");

        var check = Run(root.Path, "-Check");
        var page = Run(root.Path, "-For", "writer");

        Assert.Equal(1, check.ExitCode);
        Assert.Contains("tools\\kept.ps1: a writer's tool is in one of the builder's groups (find, test, window, check, write), not 'pages'.", check.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("tools\\fit.ps1:", check.Printed, StringComparison.Ordinal);
        Assert.Equal(0, page.ExitCode);
        Assert.Contains("# Left out: tools\\kept.ps1: a writer's tool", page.Printed, StringComparison.Ordinal);
        Assert.Contains("- tools\\fit.ps1: A writer's tool to write with.", page.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void The_check_fails_on_a_script_without_its_role_a_coordinators_tool_without_why_and_an_example_of_another_script()
    {
        using var root = new TempFolder("toolbox-script");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        root.File("tools/toolbox.ps1", File.ReadAllText(Path.Combine(tools, "toolbox.ps1")));
        root.File("tools/ordinal.ps1", File.ReadAllText(Path.Combine(tools, "ordinal.ps1")));
        root.File("tools/plain.ps1", "<#\n.SYNOPSIS\nA tool without its role.\n#>\nexit 0\n");
        root.File("tools/mine.ps1", "<#\n.SYNOPSIS\nA coordinator's tool.\n\n.ROLE\n  Group: coordinator\n  For: coordinator\n  Example: .\\tools\\mine.ps1\n#>\nexit 0\n");
        root.File("tools/other.ps1", "<#\n.SYNOPSIS\nA tool whose example is another's.\n\n.ROLE\n  Group: find\n  For: builder, nobody\n  Example: .\\tools\\plain.ps1 -Check\n#>\nexit 0\n");
        root.File("tools/wrong.ps1", "<#\n.SYNOPSIS\nA builder's tool in the coordinator's group.\n\n.ROLE\n  Group: release\n  For: builder\n  Why: no reason\n  Example: .\\tools\\wrong.ps1 (\n#>\nexit 0\n");
        root.File("tools/broken.ps1", "<#\n.SYNOPSIS\nA tool to find with whose example fails.\n\n.ROLE\n  Group: find\n  For: builder\n  Example: .\\tools\\broken.ps1 -Members nothing\n#>\nparam([string]$Members)\nWrite-Host \"No window type '$Members'.\"\nexit 1\n");
        root.File("tools/fine.ps1", "<#\n.SYNOPSIS\nA tool to find with whose example runs.\n\n.ROLE\n  Group: find\n  For: builder\n  Example: .\\tools\\fine.ps1 'a word'\n#>\nparam([string]$Word)\nWrite-Host $Word\nexit 0\n");

        var result = Run(root.Path, "-Check");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("tools\\broken.ps1: its Example ends with 1 when run as written: No window type 'nothing'.", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("tools\\fine.ps1:", result.Printed, StringComparison.Ordinal);
        Assert.Contains("tools\\plain.ps1: no .ROLE in its header", result.Printed, StringComparison.Ordinal);
        Assert.Contains("tools\\mine.ps1: a tool of the coordinator's group says Why", result.Printed, StringComparison.Ordinal);
        Assert.Contains("tools\\other.ps1: its .ROLE names the user 'nobody'", result.Printed, StringComparison.Ordinal);
        Assert.Contains("tools\\other.ps1: its Example names the script as .\\tools\\other.ps1", result.Printed, StringComparison.Ordinal);
        Assert.Contains("tools\\wrong.ps1: a builder's tool is in one of the builder's groups", result.Printed, StringComparison.Ordinal);
        Assert.Contains("tools\\wrong.ps1: its Example does not parse as PowerShell", result.Printed, StringComparison.Ordinal);

        // The page of a builder leaves out what does not hold, and says so.
        var page = Run(root.Path, "-For", "builder");
        Assert.Equal(0, page.ExitCode);
        Assert.Contains("# Left out: tools\\plain.ps1: no .ROLE", page.Printed, StringComparison.Ordinal);
        Assert.Equal(2, Run(root.Path, "-For", "reader").ExitCode);
    }
}

using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The two classes of the scripts heard with NVDA (docs/axKit/automation.md section 3, "Two classes"; the maintainer,
/// 2026-12-15): every script of <c>tests/nvda-scripts</c> says its class on one <c># Class:</c> line among the comment
/// lines at its head, <c>workflow</c> or <c>refinement</c>; a script of <c>tests/scripts</c> is a workflow by its
/// folder and says none; <c>nvda-pass.ps1 -Class</c> takes the same two words.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class NvdaClassTests
{
    /// <summary>The two classes, as automation.md names them.</summary>
    public static readonly string[] Classes = ["workflow", "refinement"];

    private const string Prefix = "# Class:";

    /// <summary>The comment lines at a script's head: the first step ends them.</summary>
    private static IEnumerable<string> Head(string path) =>
        File.ReadLines(path).TakeWhile(line => line.TrimStart().StartsWith('#'));

    [Fact]
    public void Every_script_heard_with_nvda_alone_says_one_of_the_two_classes_once_at_its_head()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "nvda-scripts");
        var scripts = Directory.GetFiles(folder, "*.txt");
        Assert.NotEmpty(scripts);
        var wrong = new List<string>();
        foreach (var path in scripts)
        {
            var lines = Head(path).Where(line => line.StartsWith(Prefix, StringComparison.Ordinal)).ToList();
            var name = Path.GetFileName(path);
            if (lines.Count != 1)
            {
                wrong.Add($"{name}: {lines.Count} lines \"{Prefix} ...\" at its head; one is wanted, after the label: \"{Prefix} workflow\" or \"{Prefix} refinement\"");
                continue;
            }

            var named = lines[0][Prefix.Length..].Trim();
            if (!Classes.Contains(named, StringComparer.Ordinal))
            {
                wrong.Add($"{name}: \"{named}\" is no class; the two are workflow and refinement (docs/axKit/automation.md section 3)");
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    [Fact]
    public void A_window_script_is_a_workflow_by_its_folder_and_says_no_class()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "scripts");
        var saying = Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories)
            .Where(path => File.ReadLines(path).Any(line => line.StartsWith(Prefix, StringComparison.Ordinal)))
            .Select(path => Path.GetRelativePath(folder, path))
            .ToList();
        Assert.True(saying.Count == 0, "A window script says a class, which its folder says: " + string.Join(", ", saying));
    }

    [Fact]
    public void The_pass_takes_the_same_two_classes()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "nvda-pass.ps1"));
        Assert.Contains("$classNames = @(" + string.Join(", ", Classes.Select(name => "'" + name + "'")) + ")", script, StringComparison.Ordinal);
    }

    [Fact]
    public void The_two_classes_are_defined_in_the_automation_page()
    {
        var page = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "automation.md"));
        Assert.Contains("### Two classes", page, StringComparison.Ordinal);
        foreach (var name in Classes)
        {
            Assert.Contains("- **`" + name + "`**: ", page, StringComparison.Ordinal);
        }
    }
}

using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The guides as a window shows them (Help → User guide): the scripts' marker lines are left out; and every app's guide
/// holds its Menus section in the form tools/guide-menus.ps1 writes, between its two markers.
/// </summary>
[Trait("Holds", "documents")]
public sealed class EmbeddedTextTests
{
    [Fact]
    public void A_line_that_is_only_an_HTML_comment_is_left_out()
    {
        var text = "## Menus\r\n\r\n<!-- menus: written by a script -->\r\n- **Session**: Exit.\r\n  <!-- end of the menus -->\r\nA <!-- comment --> inside a line stays.\r\n";
        Assert.Equal("## Menus\r\n\r\n- **Session**: Exit.\r\nA <!-- comment --> inside a line stays.\r\n", EmbeddedText.Shown(text));
    }

    /// <summary>
    /// Every guide that holds the Menus markers has its section written (tools/guide-menus.ps1): a guide with the two
    /// markers next to each other would show an empty Menus section.
    /// </summary>
    [Fact]
    public void A_guide_with_the_menus_markers_has_its_menus_written()
    {
        foreach (var guide in Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "docs"), "user-guide.md", SearchOption.AllDirectories))
        {
            var lines = File.ReadAllLines(guide);
            var start = Array.FindIndex(lines, line => line.StartsWith("<!-- menus: written by tools/guide-menus.ps1", StringComparison.Ordinal));
            if (start >= 0)
            {
                Assert.True(lines[start + 1].StartsWith("- **", StringComparison.Ordinal), $"{guide}: run tools/guide-menus.ps1");
            }
        }
    }

    /// <summary>
    /// The guides whose Menus section is still written by hand: none; the list stays empty.
    /// </summary>
    private static readonly string[] MenusByHand = [];

    /// <summary>The two marker lines of tools/guide-menus.ps1, each a line of its own, as the script finds them.</summary>
    private const string MenusStart = "<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->";

    private const string MenusEnd = "<!-- end of the menus -->";

    /// <summary>The line tools/guide-menus.ps1 writes last in every Menus section, the bundle's menus.</summary>
    private const string BundleMenusLine = "- **Window**, **axKit** and **Help**: the menus of the bundle";

    /// <summary>
    /// Every app's guide has its Menus section written from the command inventory (docs/axKit/documents.md; the
    /// maintainer, 2026-11-23: no documentation of keys kept by hand): the two marker lines of tools/guide-menus.ps1,
    /// so that a guide of a new app, or one rewritten, cannot list its menus by hand again unseen. The section has the
    /// script's form: the start marker once, whole, under the heading "## Menus"; the end marker after it; between them
    /// only the script's list, a menu's line first and the bundle's menus last, so that a line added by hand after the
    /// script's lines, or a section whose end marker went, fails here. Whether the lines are what the inventory gives
    /// now is tools/guide-menus.ps1 -Check, in the quick checks.
    /// </summary>
    [Fact]
    public void Every_apps_guide_has_its_menus_written_from_the_inventory()
    {
        var docs = Path.Combine(SourceTexts.RepositoryRoot(), "docs");
        var byHand = new List<string>();
        var notInForm = new List<string>();
        foreach (var app in Dispatch.Apps)
        {
            var guide = Path.Combine(docs, app.Name, "user-guide.md");
            if (!File.Exists(guide))
            {
                continue;
            }

            var lines = File.ReadAllLines(guide);
            var starts = Enumerable.Range(0, lines.Length).Where(index => lines[index].TrimStart().StartsWith("<!-- menus:", StringComparison.Ordinal)).ToList();
            if (starts.Count == 0)
            {
                byHand.Add(app.Name);
                continue;
            }

            var start = starts[0];
            var end = Array.IndexOf(lines, MenusEnd, start + 1);
            var heading = Array.FindLastIndex(lines, start, line => line.StartsWith("## ", StringComparison.Ordinal));
            var section = end > start ? lines[(start + 1)..end] : Array.Empty<string>();
            var problem =
                starts.Count > 1 ? "the start marker of the menus is there more than once"
                : lines[start] != MenusStart ? "the start marker of the menus is not the script's line, whole"
                : heading < 0 || lines[heading] != "## Menus" ? "the menus' markers are not under the heading ## Menus"
                : end < 0 ? "the end marker of the menus is missing"
                : section.Length < 2 || !section[0].StartsWith("- **", StringComparison.Ordinal) ? "the Menus section holds no menu's line"
                : section.Any(line => !line.StartsWith("- ", StringComparison.Ordinal)) ? "the Menus section holds a line that is not of the script's list"
                : !section[^1].StartsWith(BundleMenusLine, StringComparison.Ordinal) ? "the Menus section does not end with the line of the bundle's menus: a line was added after the script's"
                : null;
            if (problem is not null)
            {
                notInForm.Add($"docs/{app.Name}/user-guide.md: {problem}");
            }
        }

        Assert.Equal(MenusByHand, byHand.Order(StringComparer.Ordinal).ToArray());
        Assert.True(notInForm.Count == 0, "Run tools\\guide-menus.ps1, and put the marker lines as docs/axCalc/user-guide.md has them: " + string.Join("; ", notInForm));
    }
}

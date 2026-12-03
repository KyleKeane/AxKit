using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The paths axKit Tools never reach (docs/axKit/mcp.md MC-7.0, the lock-down of 2026-12-03, point 5;
/// <see cref="ToolPaths"/>): the closed list of rules over a table, a link followed to where it leads, a command's text
/// that is a path, and <c>axkit_open</c> refusing such a path with no question. No real settings folder is read: the
/// folders are the table's.
/// </summary>
public sealed class ToolPathsTests
{
    private static readonly string[] AxKitFolders = [@"D:\Profile\AppData\Roaming\AxKit", @"D:\Profile\AppData\Local\AxKit"];
    private const string ClaudeFolder = @"D:\Profile\Documents\axKit\claude";

    [Theory]
    [InlineData(@"D:\Profile\AppData\Roaming\AxKit\mcp.json", 0)]
    [InlineData(@"D:\Profile\AppData\Roaming\AxKit\consent.json", 0)]
    [InlineData(@"D:\Profile\AppData\Roaming\AxKit", 0)]
    [InlineData(@"D:\Profile\AppData\Roaming\axkit\axDown.json", 0)]
    [InlineData(@"D:\Profile\AppData\Local\AxKit\logs\axDown.log", 0)]
    [InlineData(@"D:\Profile\AppData\Roaming\AxKitOther\notes.md", -1)]
    [InlineData(@"C:\work\.claude\settings.json", 1)]
    [InlineData(@"C:\work\.CLAUDE", 1)]
    [InlineData("C:/work/.claude/memory/notes.md", 1)]
    [InlineData(@"C:\work\a\b\.git\config", 2)]
    [InlineData(@"C:\work\.git", 2)]
    [InlineData(@"C:\work\notes\..\.git\HEAD", 2)]
    [InlineData(@"C:\work\.gitignore", -1)]
    [InlineData(@"C:\work\.github\workflows\build.yml", -1)]
    [InlineData(@"C:\work\.mcp.json", 3)]
    [InlineData(@"C:\work\x.mcp.json", -1)]
    [InlineData(@"D:\Profile\Documents\axKit\claude\CLAUDE.md", 4)]
    [InlineData(@"D:\Profile\Documents\axKit\claude\sub\claude.local.md", 4)]
    [InlineData(@"C:\work\CLAUDE.md", -1)]
    [InlineData(@"C:\work\notes.md", -1)]
    public void Each_rule_refuses_its_paths_and_no_other(string path, int rule)
    {
        var refusal = ToolPaths.RefusalIn(path, AxKitFolders, ClaudeFolder);
        if (rule < 0)
        {
            Assert.Null(refusal);
            return;
        }

        Assert.Equal(ToolPaths.Words(path, rule), refusal);
        Assert.StartsWith("Not done: axKit Tools never reach ", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void The_rules_are_a_closed_list_said_in_full()
    {
        Assert.Equal(5, ToolPaths.Rules.Count);
        Assert.Equal(@"Not done: axKit Tools never reach C:\work\.git: it is inside a .git folder, where Git keeps a repository's history and settings.", ToolPaths.Words(@"C:\work\.git", 2));
        // Without a working folder of Claude's, a CLAUDE.md is a file like any other.
        Assert.Null(ToolPaths.RefusalIn(@"D:\Profile\Documents\axKit\claude\CLAUDE.md", AxKitFolders, null));
    }

    [Theory]
    [InlineData(@"C:\work\notes.md", true)]
    [InlineData("  \"C:\\work\\notes.md\"  ", true)]
    [InlineData("~\\notes.md", true)]
    [InlineData("%SystemRoot%\\notes.md", true)]
    [InlineData("40", false)]
    [InlineData("notes.md", false)]
    [InlineData("", false)]
    [InlineData("a word to find", false)]
    public void A_commands_text_is_a_path_only_when_it_is_a_full_one(string text, bool isPath) =>
        Assert.Equal(isPath, ToolPaths.PathOfText(text) is not null);

    [Fact]
    public void A_link_is_followed_to_where_it_leads()
    {
        // A junction to a .git folder refuses as the folder does, and says where it leads.
        using var temp = new TempFolder("toolpaths");
        var git = Path.Combine(temp.Path, "repository", ".git");
        Directory.CreateDirectory(git);
        File.WriteAllText(Path.Combine(git, "config"), "x");
        var link = Path.Combine(temp.Path, "plain");
        if (McpTests.MakeJunction(link, git) is false)
        {
            // This computer makes no junction: the pure rules above still hold.
            return;
        }

        try
        {
            var through = Path.Combine(link, "config");
            Assert.Null(ToolPaths.RefusalIn(through, AxKitFolders, null));
            var refusal = ToolPaths.RefusalFollowing(through, AxKitFolders, null);
            Assert.NotNull(refusal);
            Assert.Contains(through + ", which leads to ", refusal, StringComparison.Ordinal);
            Assert.EndsWith(ToolPaths.Rules[2] + ".", refusal, StringComparison.Ordinal);
            // A path with no link and no rule is no refusal.
            Assert.Null(ToolPaths.RefusalFollowing(Path.Combine(temp.Path, "repository"), AxKitFolders, null));
        }
        finally
        {
            // The junction itself, never what it leads to.
            Directory.Delete(link);
        }
    }

    [Fact]
    public void Open_refuses_a_path_no_tool_reaches_before_anything_else_is_asked()
    {
        var asked = new List<string>();
        string? Never(string path) => ToolPaths.RefusalIn(path, AxKitFolders, ClaudeFolder);
        bool Exists(string path)
        {
            asked.Add(path);
            return true;
        }

        var (arguments, refusal) = McpTools.OpenArguments("down", @"C:\work\.git\config", _ => false, Exists, _ => false, Never);
        Assert.Null(arguments);
        Assert.Equal(ToolPaths.Words(@"C:\work\.git\config", 2), refusal);
        Assert.Empty(asked);

        // The place the app opens is judged too: axMCP on a file opens its folder.
        var (inFolder, folderRefusal) = McpTools.OpenArguments("mcpclient", @"C:\work\.claude\notes.md", _ => false, _ => true, _ => false,
            path => path.EndsWith(@"\.claude", StringComparison.Ordinal) ? "the folder" : null);
        Assert.Null(inFolder);
        Assert.Equal("the folder", folderRefusal);

        // A path no rule refuses is opened as before, after the user's yes (McpTools.AsksFirst).
        Assert.Equal(["down", @"C:\work\notes.md"], McpTools.OpenArguments("down", @"C:\work\notes.md", _ => false, _ => true, _ => false, Never).Arguments!);
        Assert.True(McpTools.AsksFirst("down", @"C:\work\notes.md"));
    }

    [Fact]
    public void The_question_for_a_path_names_who_asks_the_path_and_the_app() =>
        Assert.Equal(@"Claude, an AI model, asks to open C:\work\notes.md in axDown.", AiCaution.OpenPathAsked("Claude", @"C:\work\notes.md", "axDown"));
}

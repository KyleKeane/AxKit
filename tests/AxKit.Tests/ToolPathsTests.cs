using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The paths axKit Tools never reach (docs/axKit/mcp.md MC-7.0, the lock-down of 2026-12-03, point 5;
/// <see cref="ToolPaths"/>): the closed list of rules over a table, every spelling Windows reads as the same place (a
/// stream, the two prefixes, a share of this computer; the second look at c48220bd, M1), a link followed to where it
/// leads, a command's text made the path the command opens, and <c>axkit_open</c> refusing such a path with no
/// question. No real settings folder is read: the folders are the table's, and the process's own are a test folder
/// (<c>TestToolPaths</c>), which a test here holds.
/// </summary>
public sealed class ToolPathsTests
{
    private static readonly string[] AxKitFolders = [@"D:\Profile\AppData\Roaming\AxKit", @"D:\Profile\AppData\Local\AxKit"];
    private static readonly string[] ClaudeFolders = [@"D:\Profile\Documents\axKit\claude"];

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
    // A rule file of a folder above one Claude Code works in, which it reads too (M1 point 4).
    [InlineData(@"D:\Profile\Documents\CLAUDE.md", 4)]
    [InlineData(@"D:\CLAUDE.md", 4)]
    [InlineData(@"D:\Other\CLAUDE.md", -1)]
    [InlineData(@"C:\work\CLAUDE.md", -1)]
    [InlineData(@"C:\work\notes.md", -1)]
    // Claude Code's and Git's own files by their names (M1 point 4).
    [InlineData(@"D:\Profile\.claude.json", 5)]
    [InlineData(@"C:\work\.claude.json", 5)]
    [InlineData(@"D:\Profile\.gitconfig", 6)]
    [InlineData(@"C:\work\.gitmodules", 7)]
    [InlineData(@"C:\work\x.gitconfig", -1)]
    // Streams: Windows opens the file or the folder itself (M1 point 1).
    [InlineData(@"C:\work\notes.md::$DATA", 8)]
    [InlineData(@"C:\work\.git::$INDEX_ALLOCATION\config", 8)]
    [InlineData(@"C:\work\notes.md:hidden", 8)]
    [InlineData(@"D:\Profile\AppData\Roaming\AxKit\mcp.json::$DATA", 8)]
    // The two prefixes, judged by what follows them; a device that is no drive refused.
    [InlineData(@"\\?\C:\work\.git\config", 2)]
    [InlineData(@"\\.\C:\work\.git\config", 2)]
    [InlineData("//?/C:/work/.git/config", 2)]
    [InlineData(@"\\?\D:\Profile\AppData\Roaming\AxKit\mcp.json", 0)]
    [InlineData(@"\\?\C:\work\notes.md", -1)]
    [InlineData(@"\\.\PhysicalDrive0", 9)]
    [InlineData(@"\\.\pipe\axkit", 9)]
    [InlineData(@"\\?\Volume{0b1c2d3e-0000-0000-0000-100000000000}\work\.git\config", 9)]
    [InlineData(@"\\?\GLOBALROOT\Device\HarddiskVolume1\work", 9)]
    // A share of this computer as the drive it stands for; another share of it, and any computer's C$, refused.
    [InlineData(@"\\localhost\C$\work\.git\config", 2)]
    [InlineData(@"\\127.0.0.1\D$\Profile\AppData\Roaming\AxKit\mcp.json", 0)]
    [InlineData(@"\\[::1]\C$\work\.claude\settings.json", 1)]
    [InlineData(@"\\?\UNC\localhost\C$\work\.git\config", 2)]
    [InlineData(@"\\.\UNC\127.0.0.1\c$\work\.mcp.json", 3)]
    [InlineData(@"\\localhost\C$\work\notes.md", -1)]
    [InlineData(@"\\localhost\Users\notes.md", 10)]
    [InlineData(@"\\server\C$\work\notes.md", 10)]
    [InlineData(@"\\server\share\notes.md", -1)]
    [InlineData(@"\\server\share\.git\config", 2)]
    // Drive-relative and relative: judged where they lead.
    [InlineData(@"\work\.git\config", 2)]
    [InlineData(@"work\.claude\settings.json", 1)]
    [InlineData(@"..\.git", 2)]
    public void Each_rule_refuses_its_paths_and_no_other(string path, int rule)
    {
        var refusal = ToolPaths.RefusalIn(path, AxKitFolders, ClaudeFolders);
        Assert.Equal(rule, ToolPaths.RuleIn(path, AxKitFolders, ClaudeFolders));
        if (rule < 0)
        {
            Assert.Null(refusal);
            return;
        }

        Assert.Equal(ToolPaths.Words(path, rule), refusal);
        Assert.StartsWith("Not done: axKit Tools never reach ", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void This_computers_own_name_is_this_computer()
    {
        var name = Environment.MachineName;
        Assert.Equal(2, ToolPaths.RuleIn($@"\\{name}\C$\work\.git\config", AxKitFolders, ClaudeFolders));
        Assert.Equal(2, ToolPaths.RuleIn($@"\\{name.ToLowerInvariant()}.example.local\C$\work\.git", AxKitFolders, ClaudeFolders));
        Assert.Equal(-1, ToolPaths.RuleIn($@"\\{name}\C$\work\notes.md", AxKitFolders, ClaudeFolders));
        Assert.Equal(10, ToolPaths.RuleIn($@"\\{name}\Users\notes.md", AxKitFolders, ClaudeFolders));
    }

    [Fact]
    public void The_rules_are_a_closed_list_said_in_full()
    {
        Assert.Equal(11, ToolPaths.Rules.Count);
        Assert.Equal(@"Not done: axKit Tools never reach C:\work\.git: it is inside a .git folder, where Git keeps a repository's history and settings.", ToolPaths.Words(@"C:\work\.git", 2));
        Assert.Equal(@"Not done: axKit Tools never reach C:\work\notes.md::$DATA: it is a file's alternate data stream, a second content hidden behind the file's name.", ToolPaths.Words(@"C:\work\notes.md::$DATA", 8));
        // Without a working folder of Claude's, a CLAUDE.md is a file like any other.
        Assert.Null(ToolPaths.RefusalIn(@"D:\Profile\Documents\axKit\claude\CLAUDE.md", AxKitFolders, []));
    }

    [Theory]
    [InlineData(@"C:\work\notes.md", true)]
    [InlineData("  \"C:\\work\\notes.md\"  ", true)]
    [InlineData("~\\notes.md", true)]
    [InlineData("~", true)]
    [InlineData("%SystemRoot%\\notes.md", true)]
    [InlineData("%SystemRoot%", true)]
    [InlineData(@"\Users\notes.md", true)]
    [InlineData("C:notes.md", true)]
    [InlineData(@"sub\notes.md", true)]
    [InlineData(".", true)]
    [InlineData("..", true)]
    [InlineData(@"\\localhost\C$", true)]
    // A plain word is no path at the gate: the command that makes a path of it judges it where it opens (the next test).
    [InlineData("notes.md", false)]
    [InlineData(".git", false)]
    [InlineData("notes.md:hidden", false)]
    [InlineData("Note: x", false)]
    [InlineData("40", false)]
    [InlineData("", false)]
    [InlineData("a word to find", false)]
    public void A_commands_text_reads_as_a_path_by_its_form(string text, bool isPath) =>
        Assert.Equal(isPath, ToolPaths.LooksLikePath(text));

    [Fact]
    public void A_text_resolves_where_the_command_opens_it()
    {
        // Against the window's folder, as Go to folder and Move to folder resolve it: notes.md is the folder's notes.md.
        Assert.Equal(@"C:\work\notes.md", ToolPaths.Resolve("notes.md", @"C:\work"));
        Assert.Equal(@"C:\work\sub\notes.md", ToolPaths.Resolve(@"sub\notes.md", @"C:\work"));
        Assert.Equal(@"C:\", ToolPaths.Resolve("..", @"C:\work"));
        Assert.Equal(@"C:\Users", ToolPaths.Resolve(@"\Users", @"C:\work"));
        Assert.Equal(@"D:\", ToolPaths.Resolve("D:", @"C:\work"));
        Assert.Equal(@"D:\x", ToolPaths.Resolve(@"D:\x", @"C:\work"));
        Assert.Equal(@"C:\a b", ToolPaths.Resolve("  \"C:\\a b\" ", @"C:\work"));
        Assert.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "notes.md"), ToolPaths.Resolve(@"~\notes.md", @"C:\work"));
        Assert.Equal(Path.Combine(Environment.GetEnvironmentVariable("SystemRoot")!, "notes.md"), ToolPaths.Resolve(@"%SystemRoot%\notes.md", @"C:\work"));
        Assert.Null(ToolPaths.Resolve("  ", @"C:\work"));
        // Without a folder of the window's, the process's current folder.
        Assert.Equal(Path.GetFullPath("notes.md"), ToolPaths.Resolve("notes.md", null));

        // A plain name is judged where it resolves: .git in C:\work is C:\work\.git, refused there.
        Assert.Equal(2, ToolPaths.RuleIn(ToolPaths.Resolve(".git", @"C:\work")!, AxKitFolders, ClaudeFolders));
        Assert.Equal(8, ToolPaths.RuleIn(ToolPaths.Resolve("notes.md:hidden", @"C:\work")!, AxKitFolders, ClaudeFolders));
        // A text that reads as a path is judged at the gate, as it resolves.
        Assert.Equal(ToolPaths.Words(@"C:\work\.git\config", 2), ToolPaths.RefusalOfText(@".\.git\config", @"C:\work"));
        var root = Environment.GetEnvironmentVariable("SystemRoot")!;
        Assert.Equal(ToolPaths.Words(Path.Combine(root, ".git"), 2), ToolPaths.RefusalOfText(@"%SystemRoot%\.git", @"C:\work"));
        Assert.Null(ToolPaths.RefusalOfText(".git", @"C:\work"));
        Assert.Null(ToolPaths.RefusalOfText(@"sub\notes.md", @"C:\work"));
    }

    [Fact]
    public void The_folders_asked_about_are_the_test_process_own_never_the_users()
    {
        // TestToolPaths set them as the assembly loaded: under the temporary folder, never AppPaths' (M1 point 5).
        var temp = Path.GetTempPath();
        Assert.StartsWith(temp, ToolPaths.Folders.SettingsFolder, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith(temp, ToolPaths.Folders.LocalFolder, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith(temp, ToolPaths.Folders.DefaultClaudeFolder(), StringComparison.OrdinalIgnoreCase);
        Assert.NotEqual(AppPaths.SettingsFolder, ToolPaths.Folders.SettingsFolder, StringComparer.OrdinalIgnoreCase);
        Assert.Equal([ToolPaths.Folders.SettingsFolder, ToolPaths.Folders.LocalFolder], ToolPaths.AxKitFolders);

        // The folders of Claude Code are read from there: AI help's default, and axClaude's folders from its file.
        var settings = ToolPaths.Folders.SettingsFolder;
        Directory.CreateDirectory(settings);
        var file = Path.Combine(settings, "axClaude.json");
        File.WriteAllText(file, """{ "lastProjectFolder": "D:\\Seam\\project", "recentFolders": [ "D:\\Seam\\older", "relative\\folder" ] }""");
        try
        {
            var folders = ToolPaths.ClaudeFolders();
            Assert.Contains(ToolPaths.Folders.DefaultClaudeFolder(), folders);
            Assert.Contains(@"D:\Seam\project", folders);
            Assert.Contains(@"D:\Seam\older", folders);
            Assert.DoesNotContain("relative\\folder", folders);
            Assert.Equal(ToolPaths.Words(@"D:\Seam\project\CLAUDE.md", 4), ToolPaths.Refusal(@"D:\Seam\project\CLAUDE.md"));
            Assert.Equal(ToolPaths.Words(@"D:\Seam\CLAUDE.md", 4), ToolPaths.Refusal(@"D:\Seam\CLAUDE.md"));
            Assert.Equal(ToolPaths.Words(Path.Combine(settings, "x.json"), 0), ToolPaths.Refusal(Path.Combine(settings, "x.json")));
        }
        finally
        {
            File.Delete(file);
        }

        Assert.Empty(ToolPaths.AxClaudeFolders(Path.Combine(settings, "none.json")));
    }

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
            Assert.Null(ToolPaths.RefusalIn(through, AxKitFolders, []));
            var refusal = ToolPaths.RefusalFollowing(through, AxKitFolders, []);
            Assert.NotNull(refusal);
            Assert.Contains(through + ", which leads to ", refusal, StringComparison.Ordinal);
            Assert.EndsWith(ToolPaths.Rules[2] + ".", refusal, StringComparison.Ordinal);
            // Through the \\?\ prefix too: the link is followed on the path as Windows opens it.
            Assert.NotNull(ToolPaths.RefusalFollowing(@"\\?\" + through, AxKitFolders, []));
            // A path with no link and no rule is no refusal.
            Assert.Null(ToolPaths.RefusalFollowing(Path.Combine(temp.Path, "repository"), AxKitFolders, []));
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
        string? Never(string path) => ToolPaths.RefusalIn(path, AxKitFolders, ClaudeFolders);
        bool Exists(string path)
        {
            asked.Add(path);
            return true;
        }

        var (arguments, refusal) = McpTools.OpenArguments("down", @"C:\work\.git\config", _ => false, Exists, _ => false, Never);
        Assert.Null(arguments);
        Assert.Equal(ToolPaths.Words(@"C:\work\.git\config", 2), refusal);
        Assert.Empty(asked);

        // A stream of a file is refused as such, before the disk is asked.
        var (streamed, streamRefusal) = McpTools.OpenArguments("down", @"C:\work\notes.md::$DATA", _ => false, Exists, _ => false, Never);
        Assert.Null(streamed);
        Assert.Equal(ToolPaths.Words(@"C:\work\notes.md::$DATA", 8), streamRefusal);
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

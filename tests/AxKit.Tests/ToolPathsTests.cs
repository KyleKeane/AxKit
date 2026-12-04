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
    // The NT prefix and every shape that is neither a drive's path nor a share's, fail closed (the look at 6da8155d,
    // H1): a device path, without being named.
    [InlineData(@"\??\C:\work\notes.md", 9)]
    [InlineData(@"\??\D:\Profile\AppData\Roaming\AxKit\mcp.json", 9)]
    [InlineData(@"\??\GLOBALROOT\Device\HarddiskVolume3\Profile\AppData\Roaming\AxKit\mcp.json", 9)]
    [InlineData(@"\??\Volume{0b1c2d3e-0000-0000-0000-100000000000}\Profile\AppData\Roaming\AxKit\mcp.json", 9)]
    [InlineData(@"\??\UNC\localhost\C$\Profile\AppData\Roaming\AxKit\mcp.json", 9)]
    [InlineData(@"\??\Anything\that\comes\next", 9)]
    [InlineData("C:\\work\\a\0b", 9)]
    // Every share is the network in a run through the tools, this computer's too (the look at 6da8155d, L2).
    [InlineData(@"\\localhost\C$\work\.git\config", 10)]
    [InlineData(@"\\127.0.0.1\D$\Profile\AppData\Roaming\AxKit\mcp.json", 10)]
    [InlineData(@"\\[::1]\C$\work\.claude\settings.json", 10)]
    [InlineData(@"\\?\UNC\localhost\C$\work\.git\config", 10)]
    [InlineData(@"\\.\UNC\127.0.0.1\c$\work\.mcp.json", 10)]
    [InlineData(@"\\localhost\C$\work\notes.md", 10)]
    [InlineData(@"\\localhost\Users\notes.md", 10)]
    [InlineData(@"\\192.168.1.20\Users\Profile\AppData\Roaming\AxKit", 10)]
    [InlineData(@"\\server\C$\work\notes.md", 10)]
    [InlineData(@"\\server\share\notes.md", 10)]
    [InlineData("//server/share/notes.md", 10)]
    // Git's second user configuration (the look at 6da8155d, L3).
    [InlineData(@"D:\Profile\.config\git\config", 11)]
    [InlineData(@"D:\Profile\.config\git", 11)]
    [InlineData(@"D:\Profile\.CONFIG\Git\ignore", 11)]
    [InlineData(@"D:\Profile\.config\gitx\config", -1)]
    [InlineData(@"D:\Profile\.config\other\config", -1)]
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
    public void A_share_of_this_computer_is_the_network_too()
    {
        // No guess at which host is this computer (the look at 6da8155d, L2): every share is refused alike.
        var name = Environment.MachineName;
        Assert.Equal(10, ToolPaths.RuleIn($@"\\{name}\C$\work\.git\config", AxKitFolders, ClaudeFolders));
        Assert.Equal(10, ToolPaths.RuleIn($@"\\{name}\C$\work\notes.md", AxKitFolders, ClaudeFolders));
        Assert.Equal(10, ToolPaths.RuleIn($@"\\{name}\Users\notes.md", AxKitFolders, ClaudeFolders));
        Assert.Equal(@"Not done: axKit Tools never reach \\server\share\notes.md: it is a network path, which axKit Tools never open; open it yourself.",
            ToolPaths.JudgeIn(@"\\server\share\notes.md", AxKitFolders, ClaudeFolders));
    }

    [Fact]
    public void The_rules_are_a_closed_list_said_in_full()
    {
        Assert.Equal(12, ToolPaths.Rules.Count);
        Assert.Equal(@"Not done: axKit Tools never reach D:\Profile\.config\git\config: it is inside a .config\git folder, Git's second place of user settings, which can name programs Git runs.", ToolPaths.Words(@"D:\Profile\.config\git\config", 11));
        Assert.Equal(@"Not done: axKit Tools never reach C:\work\.git: it is inside a .git folder, where Git keeps a repository's history and settings.", ToolPaths.Words(@"C:\work\.git", 2));
        Assert.Equal(@"Not done: axKit Tools never reach C:\work\notes.md::$DATA: it is a file's alternate data stream, a second content hidden behind the file's name.", ToolPaths.Words(@"C:\work\notes.md::$DATA", 8));
        // Without a working folder of Claude's, a CLAUDE.md is a file like any other.
        Assert.Null(ToolPaths.RefusalIn(@"D:\Profile\Documents\axKit\claude\CLAUDE.md", AxKitFolders, []));
    }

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
        // The text of a command that takes a path is judged at the gate as it resolves, a plain name in the folder shown
        // too (Command.TakesPath; the look at 6da8155d, L5).
        Assert.Equal(ToolPaths.Words(@"C:\work\.git\config", 2), ToolPaths.RefusalOfText(@".\.git\config", @"C:\work"));
        var root = Environment.GetEnvironmentVariable("SystemRoot")!;
        Assert.Equal(ToolPaths.Words(Path.Combine(root, ".git"), 2), ToolPaths.RefusalOfText(@"%SystemRoot%\.git", @"C:\work"));
        Assert.Equal(ToolPaths.Words(@"C:\work\.git", 2), ToolPaths.RefusalOfText(".git", @"C:\work"));
        Assert.Equal(ToolPaths.Words(@"\\server\share", 10), ToolPaths.RefusalOfText(@"\\server\share", @"C:\work"));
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
            Assert.Equal(ToolPaths.Words(@"D:\Seam\project\CLAUDE.md", 4), ToolPaths.Judge(@"D:\Seam\project\CLAUDE.md"));
            Assert.Equal(ToolPaths.Words(@"D:\Seam\CLAUDE.md", 4), ToolPaths.Judge(@"D:\Seam\CLAUDE.md"));
            Assert.Equal(ToolPaths.Words(Path.Combine(settings, "x.json"), 0), ToolPaths.Judge(Path.Combine(settings, "x.json")));

            // Kept until the file's write time changes (the look at 6da8155d): the same list while it stands, a new
            // one with what the file says after a write.
            Assert.Same(folders, ToolPaths.ClaudeFolders());
            File.WriteAllText(file, """{ "lastProjectFolder": "D:\\Seam\\other" }""");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(1));
            Assert.Contains(@"D:\Seam\other", ToolPaths.ClaudeFolders());
            Assert.DoesNotContain(@"D:\Seam\project", ToolPaths.ClaudeFolders());
        }
        finally
        {
            File.Delete(file);
        }

        Assert.DoesNotContain(@"D:\Seam\other", ToolPaths.ClaudeFolders());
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
            var refusal = ToolPaths.JudgeIn(through, AxKitFolders, []);
            Assert.NotNull(refusal);
            Assert.Contains(through + ", which leads to ", refusal, StringComparison.Ordinal);
            Assert.EndsWith(ToolPaths.Rules[2] + ".", refusal, StringComparison.Ordinal);
            // Through the \\?\ prefix too: the link is followed on the path as Windows opens it.
            Assert.NotNull(ToolPaths.JudgeIn(@"\\?\" + through, AxKitFolders, []));
            // A file that does not exist yet behind the link: its nearest existing parent's place (the look at 6da8155d, M4).
            Assert.NotNull(ToolPaths.JudgeIn(Path.Combine(link, "new", "file.txt"), AxKitFolders, []));
            // A path with no link and no rule is no refusal.
            Assert.Null(ToolPaths.JudgeIn(Path.Combine(temp.Path, "repository"), AxKitFolders, []));
            Assert.Null(ToolPaths.JudgeIn(Path.Combine(temp.Path, "repository", "new.txt"), AxKitFolders, []));
        }
        finally
        {
            // The junction itself, never what it leads to.
            Directory.Delete(link);
        }
    }

    [Fact]
    public void A_junction_through_a_junction_is_judged_as_the_place_it_reaches()
    {
        // The look at 6da8155d, M4: a folder of axKit's own (the table's, here a test folder) reached through two links,
        // for a file that exists and one a write would make.
        using var temp = new TempFolder("toolpaths-two-links");
        var settings = Path.Combine(temp.Path, "Roaming", "AxKit");
        Directory.CreateDirectory(settings);
        File.WriteAllText(Path.Combine(settings, "mcp.json"), "{}");
        var outer = Path.Combine(temp.Path, "outer");
        var inner = Path.Combine(temp.Path, "inner");
        if (!McpTests.MakeJunction(inner, Path.Combine(temp.Path, "Roaming")))
        {
            return;
        }

        try
        {
            if (!McpTests.MakeJunction(outer, inner))
            {
                return;
            }

            try
            {
                string[] folders = [settings];
                foreach (var path in new[] { Path.Combine(outer, "AxKit", "mcp.json"), Path.Combine(outer, "AxKit", "written.json"), Path.Combine(outer, "AxKit") })
                {
                    Assert.Equal(0, ToolPaths.JudgementIn(path, folders, [])?.Rule);
                }

                Assert.Null(ToolPaths.JudgementIn(Path.Combine(outer, "other.json"), folders, []));
            }
            finally
            {
                Directory.Delete(outer);
            }
        }
        finally
        {
            Directory.Delete(inner);
        }
    }

    [Fact]
    public void The_place_Windows_names_is_judged_for_a_name_that_hides_it()
    {
        // An 8.3 name of a folder of axKit's own, when this volume makes them (the look at 6da8155d, H1): the place
        // Windows opens is judged, not the spelling.
        using var temp = new TempFolder("toolpaths-short");
        var settings = Path.Combine(temp.Path, "A long folder name");
        Directory.CreateDirectory(settings);
        if (ShortName(settings) is not { } shortName || string.Equals(shortName, settings, StringComparison.OrdinalIgnoreCase))
        {
            // No 8.3 names on this volume: the junction tests hold the same judgement.
            return;
        }

        // .NET's GetFullPath already gives the long name of a place that exists; the handle's final path is the second
        // hold, for a file not made yet inside it as well.
        Assert.Equal(0, ToolPaths.JudgementIn(Path.Combine(shortName, "mcp.json"), [settings], [])?.Rule);
        Assert.Equal(0, ToolPaths.JudgementIn(Path.Combine(shortName, "not yet", "mcp.json"), [settings], [])?.Rule);
    }

    /// <summary>The 8.3 spelling Windows gives a path, or null.</summary>
    private static string? ShortName(string path)
    {
        var buffer = new System.Text.StringBuilder(1024);
        var length = GetShortPathNameW(path, buffer, buffer.Capacity);
        return length > 0 && length < buffer.Capacity ? buffer.ToString() : null;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern int GetShortPathNameW(string path, System.Text.StringBuilder shortPath, int length);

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

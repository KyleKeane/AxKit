using System.IO.Enumeration;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Security rule SR-117 (docs/axKit/security.json; docs/axKit/SPEC.md AX-2.8): at its start the program deletes the old
/// program files an update left behind only in the installation folder and only by the names the installer gives them,
/// <c>AxKit.old*.exe</c> and an Open with link's name with .old. in it (install.ps1 renames the running AxKit.exe to
/// AxKit.old.exe, or AxKit.old.&lt;time&gt;.exe, and a link to &lt;app&gt;.old.&lt;time&gt;.exe): an AxKit.exe run from a folder of
/// downloads would otherwise delete another program's setup.old.exe. The deletion runs in <c>Program.Main</c> of the
/// executable, which no test starts, so the check reads its one member, <c>DeleteOldProgramFiles</c>: the
/// installation folder is compared and the member returns before any folder is listed or any file deleted; the folder
/// listed is the program's own; and the names it lists are matched here as Windows matches them, the installer's
/// names in, every other program's out. What it cannot see: a deletion of old files written in another member.
/// </summary>
[Trait("Holds", "trust")]
public sealed class OldProgramFilesGoOnlyFromTheInstallFolderTests
{
    private const string ProgramFile = "src/AxKit/Program.cs";

    private static string Body() => SourceTexts.Member(ProgramFile, "private static void DeleteOldProgramFiles()", bodyOnly: true);

    /// <summary>The member's code, its comments and what its strings hold left out, as one text.</summary>
    private static string Code() => string.Join("\n", Body().Split('\n').Select(WriteSites.CodeOf));

    [Fact]
    public void Nothing_is_listed_or_deleted_outside_the_installation_folder()
    {
        var code = Code();
        var guard = code.IndexOf("if (!string.Equals(Path.GetFullPath(AppContext.BaseDirectory)", StringComparison.Ordinal);
        Assert.True(guard >= 0, "DeleteOldProgramFiles compares the program's own folder with the installation folder first");
        var guardLine = code[guard..code.IndexOf('\n', guard)];
        Assert.Contains("Path.GetFullPath(AppPaths.InstallFolder)", guardLine, StringComparison.Ordinal);
        var leave = code.IndexOf("return;", guard, StringComparison.Ordinal);
        var list = code.IndexOf("Directory.GetFiles(", StringComparison.Ordinal);
        var delete = code.IndexOf("File.Delete(", StringComparison.Ordinal);
        Assert.True(leave > guard && list > leave && delete > list, "the member returns outside the installation folder before it lists a folder or deletes a file");
        Assert.Equal(guard, code.IndexOf("if (", StringComparison.Ordinal));

        // The folder listed is the program's own, in every listing of the member.
        var listings = code.Split("Directory.GetFiles(")[1..];
        Assert.NotEmpty(listings);
        Assert.All(listings, listing => Assert.StartsWith("AppContext.BaseDirectory,", listing, StringComparison.Ordinal));
    }

    [Fact]
    public void Only_the_names_the_installer_gives_old_program_files_are_deleted()
    {
        var body = Body();
        Assert.Contains("app.Name + \".old.*.exe\"", body, StringComparison.Ordinal);
        Assert.Contains("Dispatch.Apps.Where(app => app.OpenWith.Count > 0)", body, StringComparison.Ordinal);

        // The patterns of the member as they are listed: its own literal, and each Open with link's name before the other.
        var literals = body.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)).SelectMany(SourceTexts.StringLiterals).ToList();
        Assert.Equal(["AxKit.old*.exe", ".old.*.exe"], literals);
        var links = Dispatch.Apps.Where(app => app.OpenWith.Count > 0).Select(app => app.Name).ToList();
        Assert.NotEmpty(links);
        var patterns = new[] { literals[0] }.Concat(links.Select(name => name + literals[1])).ToList();

        bool Deleted(string name) => patterns.Any(pattern => FileSystemName.MatchesWin32Expression(FileSystemName.TranslateWin32Expression(pattern), name, ignoreCase: true));

        // What install.ps1 renames a running file to.
        Assert.True(Deleted("AxKit.old.exe"));
        Assert.True(Deleted("AxKit.old.093015.exe"));
        Assert.All(links, name => Assert.True(Deleted(name + ".old.093015.exe"), name));

        // Every other program's file, and axKit's own program file and links.
        Assert.False(Deleted("setup.old.exe"));
        Assert.False(Deleted("installer.old.exe"));
        Assert.False(Deleted("AxKit.exe"));
        Assert.False(Deleted("AxKit.old.dll"));
        Assert.All(links, name => Assert.False(Deleted(name + ".exe"), name));
    }
}

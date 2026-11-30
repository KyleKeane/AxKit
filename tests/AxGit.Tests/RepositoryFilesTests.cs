using System.Text.RegularExpressions;

namespace AxGit.Tests;

/// <summary>
/// The check that closes P2's class (the review's fifth pass of 2026-11-28; since the prune of 2026-11-30 the few
/// reads left): every read of a path of a repository's goes through <c>AxGit.Core/RepositoryFiles</c>, which opens no
/// share, device path, stream or network drive. Read from the sources: the session, Repository hooks, an untracked
/// file, the reach and the remote, and the window's, reach the disk through no other way, and GitTrust's own file work
/// is that of axKit's own empty hooks folder alone. A new read written beside it fails here. A line that touches a
/// path that is not the repository's (the folder the user chose, git's own program, the user's Documents folder) says
/// so at its end, <see cref="NotTheRepositorys"/> and why.
/// </summary>
public sealed partial class RepositoryFilesTests
{
    /// <summary>The ways .NET reaches a file or a folder's content or attributes, handles and memory maps among them.</summary>
    [GeneratedRegex(@"\b(File|Directory|FileInfo|DirectoryInfo|FileStream|StreamReader|FileSystemEnumerable|DriveInfo|RandomAccess|MemoryMappedFile|FileSystemWatcher)\s*[.(<]|new\s+(StreamReader|FileStream|FileInfo|DirectoryInfo|DriveInfo|FileSystemWatcher)\b|\bPath\s*\.\s*Exists\b|\bFileSystemInfo\b|\bSafeFileHandle\b|\bCreateFile[AW]?\s*\(")]
    private static partial Regex DiskWay();

    /// <summary>What a window's line that touches a path not of the repository's ends with, before its reason.</summary>
    private const string NotTheRepositorys = "// Not a path of the repository's:";

    private static string Source(string project, string file) =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", project, file));

    private static IEnumerable<string> Code(string text) =>
        text.Split('\n').Select(line => line.Trim()).Where(line => !line.StartsWith("//", StringComparison.Ordinal) && !line.StartsWith("///", StringComparison.Ordinal));

    [Theory]
    [InlineData("AxGit.Core", "GitSession.cs")]
    [InlineData("AxGit.Core", "RepositoryHooks.cs")]
    [InlineData("AxGit.Core", "UntrackedFile.cs")]
    [InlineData("AxGit.Core", "GitReach.cs")]
    [InlineData("AxGit.Core", "GitRemote.cs")]
    [InlineData("AxGit.Core", "FolderIdentity.cs")]
    public void The_reads_of_a_repositorys_paths_go_through_the_one_function(string project, string file)
    {
        var ways = Code(Source(project, file)).Where(line => DiskWay().IsMatch(line) && !Says(line)).ToList();
        Assert.True(ways.Count == 0, $"{file} reaches the disk past RepositoryFiles: " + string.Join(" | ", ways));
    }

    /// <summary>Whether a line that reaches the disk says at its end that the path is not the repository's, and why.</summary>
    private static bool Says(string line) =>
        line.IndexOf(NotTheRepositorys, StringComparison.Ordinal) is var at and >= 0 && line[(at + NotTheRepositorys.Length)..].Trim().Length >= 10;

    /// <summary>The window's files: a line that reaches the disk names a path that is not the repository's, and says why at its end.</summary>
    [Fact]
    public void The_window_reads_no_path_of_the_repositorys_past_the_one_function()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxGit");
        var files = Directory.GetFiles(folder, "GitForm*.cs");
        Assert.NotEmpty(files);
        var ways = new List<string>();
        foreach (var file in files)
        {
            foreach (var line in Code(File.ReadAllText(file)).Where(line => DiskWay().IsMatch(line)))
            {
                if (!Says(line))
                {
                    ways.Add($"{Path.GetFileName(file)}: {line}");
                }
            }
        }

        Assert.True(ways.Count == 0, "The window reaches the disk past RepositoryFiles: " + string.Join(" | ", ways));
    }

    [Fact]
    public void GitTrust_works_on_the_disk_only_in_axkits_own_hooks_folder()
    {
        var text = Source("AxGit.Core", "GitTrust.cs");
        var start = text.IndexOf("// ---- The empty hooks folder ----", StringComparison.Ordinal);
        var end = text.IndexOf("// ----", start + 10, StringComparison.Ordinal);
        Assert.True(start > 0 && end > start);
        var outside = Code(text[..start] + text[end..]).Where(line => DiskWay().IsMatch(line)).ToList();
        Assert.True(outside.Count == 0, "GitTrust reaches the disk outside its hooks folder: " + string.Join(" | ", outside));
    }

    /// <summary>
    /// One place starts git (SPEC.md AG-1.6): the bundle's process runner and ProcessStartInfo in GitRunner alone,
    /// GitRunner.RunAsync in the session's GitAsync alone (a call split across lines among them), and every call of
    /// GitAsync gives the run what GitTrust says it runs with: no hook, and, from git's own answer, none of the
    /// repository's programs. Nothing else in axGIT, the window among it, starts git.
    /// </summary>
    [Fact]
    public void Every_git_process_starts_in_the_sessions_one_place_with_the_hooks_and_programs_set_aside()
    {
        var root = SourceTexts.RepositoryRoot();
        var calls = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src", "AxGit.Core"), "*.cs").Concat(Directory.GetFiles(Path.Combine(root, "src", "AxGit"), "*.cs")))
        {
            calls.AddRange(ProcessStarts(File.ReadAllText(file)).Select(call => $"{Path.GetFileName(file)}: {call}"));
        }

        Assert.Equal(["GitRunner.cs: ProcessRun", "GitRunner.cs: ProcessStartInfo", "GitSession.cs: GitRunner.RunAsync"], calls.Order(StringComparer.Ordinal));
        var flat = Flat(Source("AxGit.Core", "GitSession.cs"));
        Assert.Single(Regex.Matches(flat, @"GitRunner\.RunAsync\("));
        Assert.Contains("return await GitRunner.RunAsync(Root, arguments, timeout, cancellation, all,", flat, StringComparison.Ordinal);
        var runs = Regex.Matches(flat, @"await GitAsync\(").Count;
        Assert.True(runs >= 5, flat);
        Assert.Equal(runs, Regex.Matches(flat, @"await GitAsync\([^;]*\(\) => (\[\.\. )?GitTrust\.(Overrides|NoHooks|EveryEventOff)").Count);
    }

    /// <summary>A source text with its comment lines taken out and its whitespace made single spaces, so that a call split across lines reads as one.</summary>
    private static string Flat(string source)
    {
        var lines = source.Split('\n').Select(line => line.TrimStart()).Where(line => !line.StartsWith("//", StringComparison.Ordinal));
        return Regex.Replace(Regex.Replace(string.Join("\n", lines), @"\s+", " "), @"\( ", "(");
    }

    /// <summary>What starts a process in a source text: the bundle's runners, ProcessStartInfo, Process.Start or a new Process, and GitRunner.RunAsync, each once per file, whatever lines it is split across.</summary>
    private static IReadOnlyList<string> ProcessStarts(string source) =>
        [.. Regex.Matches(Flat(source), @"\b(ProcessRun|PtyHost|BackgroundStart|ProcessStartInfo|Process ?\. ?Start|new Process\b|GitRunner ?\. ?RunAsync)\b")
            .Select(match => match.Value.Replace(" ", string.Empty, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal)];

    /// <summary>The matcher sees a call split across lines.</summary>
    [Fact]
    public void A_process_start_is_found_split_across_lines()
    {
        Assert.Equal(["GitRunner.RunAsync"], ProcessStarts("var r = await GitRunner\n    .RunAsync(Root,\n arguments);"));
        Assert.Equal(["Process.Start"], ProcessStarts("Process\n.Start(info);"));
    }

    /// <summary>The pattern itself: each way it is to catch, caught.</summary>
    [Theory]
    [InlineData("var ok = Path.Exists(path);")]
    [InlineData("using var handle = File.OpenHandle(path);")]
    [InlineData("RandomAccess.Read(handle, buffer, 0);")]
    [InlineData("using var map = MemoryMappedFile.CreateFromFile(path);")]
    [InlineData("var watcher = new FileSystemWatcher(folder);")]
    [InlineData("SafeFileHandle handle = null;")]
    [InlineData("foreach (FileSystemInfo entry in list)")]
    [InlineData("var handle = CreateFileW(path, 0x80, 7, IntPtr.Zero, 3, flags, IntPtr.Zero);")]
    public void Every_way_to_the_disk_is_caught(string line) => Assert.Matches(DiskWay(), line);
}

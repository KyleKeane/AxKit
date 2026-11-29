using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// The review's eighth pass of 2026-11-28 (batch B4h; docs/axGIT/SPEC.md AG-1.6): what the mark cannot cover is
/// never trusted silently; it is set aside, or the repository is not opened. N1: a hook axGIT cannot hash (a link, a
/// file it cannot read) is set aside on every changing command. N2: a repository inside that cannot be read fails the
/// scan closed, and config.worktree is read only where git reads it. N3: every git folder the scan read is in the
/// mark by its identity, and a share never lasts. N4: a file the cloud may fetch is never opened before trust. Against
/// git, in repositories the test makes; a program of a repository's is a script that leaves a line in a file of the
/// test's, and each harm is shown once the way git itself runs it. A share is this computer's own, //localhost/C$.
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitTrustCoveredTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-covered");
    private readonly Dictionary<string, string> _env;

    public GitTrustCoveredTests() => _env = GitTests.Environment(_dir);

    public void Dispose() => _dir.Dispose();

    private ProcessResult Plain(string folder, params string[] arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = folder };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        GitTests.Put(start, _env);
        return ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
    }

    private string Git(string folder, params string[] arguments)
    {
        var result = Plain(folder, arguments);
        Assert.True(!result.Stopped && result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Output} {result.Error}");
        return result.Output;
    }

    private string Marks => Path.Combine(_dir.Path, "marks.log");

    private string[] Ran()
    {
        if (!File.Exists(Marks))
        {
            return [];
        }

        var lines = File.ReadAllLines(Marks).Distinct().ToArray();
        File.Delete(Marks);
        return lines;
    }

    /// <summary>A hook's script at <paramref name="path"/> that leaves <paramref name="line"/> in the test's file.</summary>
    private void MarkerFile(string path, string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"#!/bin/sh\necho {line} >> \"{Marks.Replace('\\', '/')}\"\nexit 0\n");
    }

    private string Repository(string path)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir.Path, path)).FullName;
        Git(folder, "init", "-q");
        File.WriteAllText(Path.Combine(folder, "a.txt"), "one\n");
        Git(folder, "add", "a.txt");
        Git(folder, "commit", "-q", "-m", "one");
        return folder;
    }

    private Task<TrustScan> ScanAsync(string root) => GitTrustScan.ReadAsync(root, default, _env);

    /// <summary>A session on <paramref name="root"/> trusted for what its first check showed.</summary>
    private async Task<GitSession> TrustedAsync(string root)
    {
        var session = new GitSession(root, _ => false, _env);
        var scan = await session.CheckAsync();
        Assert.True(scan.Known, scan.Problem);
        Assert.True(await session.TrustAsync(scan), "the trust did not hold");
        return session;
    }

    /// <summary>A change committed through the session, as axGIT's Stage all and Commit do.</summary>
    private async Task CommitAsync(GitSession session, string root)
    {
        File.AppendAllText(Path.Combine(root, "a.txt"), "more\n");
        Assert.True((await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short)).Ok);
        Assert.True((await session.ChangeAsync(GitTexts.CommitArguments("a change"), GitRunner.Short)).Ok);
    }

    /// <summary>A folder copied whole to <paramref name="to"/>, files and their attributes, as robocopy copies one: the same content, another folder.</summary>
    private static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }

        foreach (var folder in Directory.GetDirectories(from))
        {
            CopyFolder(folder, Path.Combine(to, Path.GetFileName(folder)));
        }
    }

    /// <summary>The folder at <paramref name="path"/> replaced by a copy of itself (N3): the original set aside, not deleted, since git's objects are read-only.</summary>
    private void Swap(string path)
    {
        var copy = Path.Combine(_dir.Path, "copy-" + Guid.NewGuid().ToString("N")[..8]);
        CopyFolder(path, copy);
        Directory.Move(path, Path.Combine(_dir.Path, "aside-" + Guid.NewGuid().ToString("N")[..8]));
        Directory.Move(copy, path);
    }

    // ---- N1: a hook axGIT cannot hash is set aside ----

    /// <summary>
    /// N1 (H1, the reviewer's F): a hook in .git/hooks that is a link to a script the repository tracks. The mark held
    /// the link's target as written and the word "link" for the hook's content, so a pull that changed the script
    /// kept the trust, and the next commit ran the new script. Now such a hook is set aside on every changing command:
    /// the script runs neither before the change nor after it. The half that shows the harm: git in a console runs it.
    /// </summary>
    [GitFact]
    public async Task F_a_linked_hook_to_a_tracked_script_never_runs_through_axgit()
    {
        var root = Repository("f-linked");
        var script = Path.Combine(root, "tools", "hook.sh");
        MarkerFile(script, "tracked-one");
        Git(root, "add", "tools/hook.sh");
        Git(root, "commit", "-q", "-m", "a script");
        File.CreateSymbolicLink(Path.Combine(root, ".git", "hooks", "pre-commit"), Path.Combine("..", "..", "tools", "hook.sh"));
        var session = await TrustedAsync(root);

        // A pull brings another script; here written as the pull writes it.
        MarkerFile(script, "tracked-two");
        await CommitAsync(session, root);
        Assert.Empty(Ran());
        Assert.Contains("hook pre-commit: a link, set aside", session.Scan.Risks);

        // The way it ran: git itself.
        Git(root, "commit", "-q", "--allow-empty", "-m", "by hand");
        Assert.Contains("tracked-two", Ran());
    }

    /// <summary>
    /// N1 (the reviewer's B): a hooks folder outside the repository, named by core.hooksPath, whose hook is a link to
    /// a script elsewhere. Its content was marked as the word "link"; now it is set aside.
    /// </summary>
    [GitFact]
    public async Task B_a_linked_hook_in_a_hooks_folder_outside_the_repository_never_runs_through_axgit()
    {
        var root = Repository("b-outside");
        var hooks = Directory.CreateDirectory(Path.Combine(_dir.Path, "b-hooks")).FullName;
        var script = Path.Combine(_dir.Path, "b-scripts", "hook.sh");
        MarkerFile(script, "outside-one");
        File.CreateSymbolicLink(Path.Combine(hooks, "pre-commit"), script);
        Git(root, "config", "core.hooksPath", hooks.Replace('\\', '/'));
        var session = await TrustedAsync(root);

        MarkerFile(script, "outside-two");
        await CommitAsync(session, root);
        Assert.Empty(Ran());

        Git(root, "commit", "-q", "--allow-empty", "-m", "by hand");
        Assert.Contains("outside-two", Ran());
    }

    /// <summary>N1 (the reviewer's B2): a hooks folder outside the repository whose hook links to a script in the work tree, which a pull changes.</summary>
    [GitFact]
    public async Task B2_a_linked_hook_outside_whose_target_is_in_the_work_tree_never_runs_through_axgit()
    {
        var root = Repository("b2-tree");
        var script = Path.Combine(root, "tools", "hook.sh");
        MarkerFile(script, "tree-one");
        Git(root, "add", "tools/hook.sh");
        Git(root, "commit", "-q", "-m", "a script");
        var hooks = Directory.CreateDirectory(Path.Combine(_dir.Path, "b2-hooks")).FullName;
        File.CreateSymbolicLink(Path.Combine(hooks, "pre-commit"), script);
        Git(root, "config", "core.hooksPath", hooks.Replace('\\', '/'));
        var session = await TrustedAsync(root);

        MarkerFile(script, "tree-two");
        await CommitAsync(session, root);
        Assert.Empty(Ran());

        Git(root, "commit", "-q", "--allow-empty", "-m", "by hand");
        Assert.Contains("tree-two", Ran());
    }

    // ---- N2: a repository inside that cannot be read fails the scan closed ----

    /// <summary>A repository with the submodule "zip", a repository of its own, added and committed; gives the submodule's git folder under .git/modules.</summary>
    private string WithSubmodule(string root)
    {
        var library = Repository("library-" + Guid.NewGuid().ToString("N")[..8]);
        Git(root, "-c", "protocol.file.allow=always", "submodule", "--quiet", "add", library, "zip");
        Git(root, "commit", "-q", "-m", "a submodule");
        return Path.Combine(root, ".git", "modules", "zip");
    }

    /// <summary>
    /// N2 (H2, the reviewer's D, first half): a submodule whose settings git's parser cannot read was a risk of no
    /// mark, "settings that could not be read": once trusted, its settings could become anything without the trust
    /// being asked again. Now it is the scan's problem, and the repository is not opened.
    /// </summary>
    [GitFact]
    public async Task D_a_submodule_whose_settings_cannot_be_read_is_not_opened()
    {
        var root = Repository("d-unread");
        var module = WithSubmodule(root);
        File.WriteAllText(Path.Combine(module, "config"), "[[[ not settings\n");
        var scan = await ScanAsync(root);
        Assert.False(scan.Known, "opened: " + string.Join(" | ", scan.Risks));
        Assert.Contains("submodule zip", scan.Problem, StringComparison.Ordinal);
    }

    /// <summary>
    /// N2 (H2, L3, the reviewer's D, second half): a config.worktree git does not read (no extensions.worktreeConfig),
    /// written so that git's parser fails. In a submodule it made the whole submodule "settings that could not be
    /// read", and the filter of its config, which git does run, went unnamed; in the repository opened it refused the
    /// opening. Now it is read only where git reads it: the filter is named, and nothing fails.
    /// </summary>
    [GitFact]
    public async Task D_a_config_worktree_git_ignores_neither_fails_nor_hides_what_was_read()
    {
        var root = Repository("d-ignored");
        var module = WithSubmodule(root);
        Git(module, "config", "filter.x.clean", "cat");
        File.WriteAllText(Path.Combine(module, "config.worktree"), "[[[ not settings\n");
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Contains("submodule zip: filter.x.clean", scan.Risks);
        Assert.DoesNotContain(scan.Risks, risk => risk.EndsWith(GitTrust.NotRead, StringComparison.Ordinal));

        // The repository opened, the same.
        File.WriteAllText(Path.Combine(root, ".git", "config.worktree"), "[[[ not settings\n");
        Assert.True((await ScanAsync(root)).Known);

        // Where git reads it, it is read: the extension on, the file that git cannot read refuses the opening.
        Git(root, "config", "extensions.worktreeConfig", "true");
        Assert.False((await ScanAsync(root)).Known);
        File.WriteAllText(Path.Combine(root, ".git", "config.worktree"), "[core]\n\tfsmonitor = echo one\n");
        Assert.Contains("core.fsmonitor", (await ScanAsync(root)).Risks);
    }

    // ---- N3: every git folder the scan read is in the mark by its identity ----

    /// <summary>
    /// N3 (H3, the reviewer's C): a linked work tree whose own git folder lies outside the common folder, the common
    /// folder replaced by a copy of itself. The trust named the work tree's git folder alone, which stayed; the common
    /// folder, with the hooks and settings git uses, was another one, and stayed trusted. Now it is asked about again,
    /// in the session and from the settings.
    /// </summary>
    [GitFact]
    public async Task C_a_common_folder_replaced_by_a_copy_is_asked_about_again()
    {
        var main = Repository("c-main");
        var tree = Path.Combine(_dir.Path, "c-tree");
        Git(main, "worktree", "add", "-q", tree);
        var own = Path.Combine(_dir.Path, "c-tree-git");
        Directory.Move(Path.Combine(main, ".git", "worktrees", "c-tree"), own);
        // git for Windows hides a .git file, which a write cannot replace.
        File.SetAttributes(Path.Combine(tree, ".git"), FileAttributes.Normal);
        File.WriteAllText(Path.Combine(tree, ".git"), $"gitdir: {own.Replace('\\', '/')}\n");
        File.WriteAllText(Path.Combine(own, "commondir"), Path.Combine(main, ".git").Replace('\\', '/') + "\n");
        var settings = new GitSettings();
        var session = await TrustedAsync(tree);
        Assert.True(settings.Trust(tree, session.Scan.Mark, session.Scan.Identity));

        Swap(Path.Combine(main, ".git"));
        await session.CheckAsync();
        Assert.False(session.Trusted);
        var again = new GitSession(tree, scan => settings.Trusts(tree, scan.Mark, scan.Identity), _env);
        await again.CheckAsync();
        Assert.True(again.Scan.Known, again.Scan.Problem);
        Assert.False(again.Trusted);
    }

    /// <summary>N3 (H3, the reviewer's E): a submodule's git folder under .git/modules replaced by a copy of itself: asked about again.</summary>
    [GitFact]
    public async Task E_a_submodule_git_folder_replaced_by_a_copy_is_asked_about_again()
    {
        var root = Repository("e-modules");
        var module = WithSubmodule(root);
        var settings = new GitSettings();
        var session = await TrustedAsync(root);
        Assert.True(settings.Trust(root, session.Scan.Mark, session.Scan.Identity));

        Swap(module);
        await session.CheckAsync();
        Assert.False(session.Trusted);
        var again = new GitSession(root, scan => settings.Trusts(root, scan.Mark, scan.Identity), _env);
        await again.CheckAsync();
        Assert.True(again.Scan.Known, again.Scan.Problem);
        Assert.False(again.Trusted);
    }

    /// <summary>
    /// N3, L1: the git folder replaced by a copy while the scan reads it (here by a git in git's place that swaps it
    /// when it is asked to parse the settings file, then parses it): the identity read before the scan and the one at
    /// its end differ, and that is the scan's problem.
    /// </summary>
    [GitFact]
    public async Task L1_a_git_folder_swapped_during_the_scan_is_the_scans_problem()
    {
        var root = Repository("l1-swap-" + Guid.NewGuid().ToString("N")[..8]);
        var dot = Path.Combine(root, ".git");
        var copy = Path.Combine(_dir.Path, "l1-copy");
        var aside = Path.Combine(_dir.Path, "l1-aside");
        var flag = Path.Combine(_dir.Path, "l1-swapped");
        var real = GitRunner.Program;
        GitRunner.Program = _dir.File("git.cmd",
            "@echo off\r\n" +
            $"if not exist \"{flag}\" (echo.>\"{flag}\"& robocopy \"{dot}\" \"{copy}\" /E /NFL /NDL /NJH /NJS /NP >nul& attrib -h \"{dot}\"& attrib -h \"{copy}\"& move \"{dot}\" \"{aside}\" >>\"{flag}\" 2>&1& move \"{copy}\" \"{dot}\" >>\"{flag}\" 2>&1)\r\n" +
            $"\"{real}\" %*\r\n");
        try
        {
            var scan = await ScanAsync(root);
            Assert.True(File.Exists(flag), "the swap did not run");
            Assert.True(Directory.Exists(aside) && Directory.Exists(dot), "the swap did not run: " + File.ReadAllText(flag));
            Assert.False(scan.Known, "the swap was not seen");
            Assert.Contains("changed while axGIT read it", scan.Problem, StringComparison.Ordinal);
        }
        finally
        {
            GitRunner.Program = real;
        }
    }

    /// <summary>
    /// N3: a repository on a share never keeps a trust between openings, whatever file system the share reports (a
    /// share of NTFS reported NTFS, and its trust was kept); the session alone holds it.
    /// </summary>
    [GitFact]
    public async Task A_repository_on_a_share_keeps_no_trust_between_openings()
    {
        var local = Repository("on-share");
        var shared = @"\\localhost\" + local[0] + "$" + local[2..];
        var scan = await ScanAsync(shared);
        Assert.True(scan.Known, scan.Problem);
        Assert.NotNull(scan.Identity);
        Assert.False(scan.Identity!.Lasting, scan.Identity.Text);
        Assert.False(new GitSettings().Trust(shared, scan.Mark, scan.Identity));
    }

    /// <summary>N2, L3: git's rule for whether it reads config.worktree, by the value of extensions.worktreeConfig in the config file; one git would refuse is read.</summary>
    [Theory]
    [InlineData(null, true)]
    [InlineData("true", true)]
    [InlineData("YES", true)]
    [InlineData("on", true)]
    [InlineData("1", true)]
    [InlineData("-3", true)]
    [InlineData("maybe", true)]
    [InlineData("false", false)]
    [InlineData("No", false)]
    [InlineData("off", false)]
    [InlineData("0", false)]
    [InlineData("", false)]
    public void Config_worktree_is_read_where_git_reads_it(string? value, bool read)
    {
        Assert.Equal(read, GitTrustScan.WorktreeConfig([new FileSetting("core.bare", "false"), new FileSetting("extensions.worktreeconfig", value)]));
        // The last one counts; none means no.
        Assert.False(GitTrustScan.WorktreeConfig([new FileSetting("extensions.worktreeconfig", value), new FileSetting("extensions.worktreeConfig", "false")]));
        Assert.False(GitTrustScan.WorktreeConfig([new FileSetting("core.bare", "false")]));
    }

    // ---- N4: a file the cloud may fetch is never opened before trust ----

    /// <summary>N4: the decision, from the attributes alone: each of the three marks of a file not wholly on the disk, and none of the others.</summary>
    [Fact]
    public void The_marks_of_a_file_the_cloud_fetches_are_told_from_its_attributes()
    {
        Assert.True(RepositoryFiles.InCloud(FileAttributes.Offline));
        Assert.True(RepositoryFiles.InCloud((FileAttributes)0x40000 | FileAttributes.Directory));
        Assert.True(RepositoryFiles.InCloud((FileAttributes)0x400000 | FileAttributes.ReparsePoint | FileAttributes.Archive));
        Assert.False(RepositoryFiles.InCloud(FileAttributes.Normal));
        Assert.False(RepositoryFiles.InCloud(FileAttributes.ReparsePoint | FileAttributes.Archive | FileAttributes.Hidden | FileAttributes.ReadOnly | FileAttributes.Directory | FileAttributes.NotContentIndexed));
    }

    /// <summary>
    /// N4 with N1: a hook in a hooks folder outside the repository that is only in the cloud is never opened: it is set
    /// aside. A hooks folder only in the cloud: every hook of it set aside. A file a setting names, elsewhere: a place
    /// not read. Each of them under the repository's own folder: the scan's problem.
    /// </summary>
    [GitFact]
    public async Task A_hook_or_a_named_file_only_in_the_cloud_is_set_aside_or_named()
    {
        var root = Repository("cloud-hooks");
        var hooks = Directory.CreateDirectory(Path.Combine(_dir.Path, "cloud-hooks-folder")).FullName;
        var hook = Path.Combine(hooks, "pre-commit");
        MarkerFile(hook, "cloud-hook");
        File.SetAttributes(hook, File.GetAttributes(hook) | FileAttributes.Offline);
        Git(root, "config", "core.hooksPath", hooks.Replace('\\', '/'));
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Contains(GitTrust.HookAside("pre-commit", GitTrust.OnlyInTheCloud), scan.SetAside ?? []);
        File.SetAttributes(hook, File.GetAttributes(hook) & ~FileAttributes.Offline);

        File.SetAttributes(hooks, File.GetAttributes(hooks) | FileAttributes.Offline);
        var folder = await ScanAsync(root);
        Assert.True(folder.Known, folder.Problem);
        Assert.Contains(GitTrust.HooksAside(hooks, GitTrust.OnlyInTheCloud), folder.SetAside ?? []);
        File.SetAttributes(hooks, File.GetAttributes(hooks) & ~FileAttributes.Offline);

        var ignore = _dir.File("cloud-ignore", "*.tmp\n");
        File.SetAttributes(ignore, File.GetAttributes(ignore) | FileAttributes.Offline);
        Git(root, "config", "core.excludesFile", ignore.Replace('\\', '/'));
        Assert.Contains(GitTrust.NotReadPlace("core.excludesfile"), (await ScanAsync(root)).Risks);

        // In the repository's own folder: not opened.
        var own = Path.Combine(root, "tools", "ignore");
        Directory.CreateDirectory(Path.GetDirectoryName(own)!);
        File.WriteAllText(own, "*.tmp\n");
        File.SetAttributes(own, File.GetAttributes(own) | FileAttributes.Offline);
        Git(root, "config", "core.excludesFile", "tools/ignore");
        Assert.False((await ScanAsync(root)).Known);
    }

    /// <summary>
    /// N4 (H4): a file Windows marks as not on the disk (offline; the cloud's own two marks, recall on open and recall on
    /// data access, are set by a cloud's driver alone and are tried through <c>RepositoryFiles.InCloud</c>): never
    /// opened before trust. Of the repository's own files it is the scan's problem; elsewhere a place axGIT does not
    /// read, and a hook there set aside.
    /// </summary>
    [GitFact]
    public async Task A_file_only_in_the_cloud_is_not_opened_before_trust()
    {
        var root = Repository("cloud-own");
        var config = Path.Combine(root, ".git", "config");
        File.SetAttributes(config, File.GetAttributes(config) | FileAttributes.Offline);
        var own = await ScanAsync(root);
        Assert.False(own.Known, "opened with its settings in the cloud");
        Assert.Contains("only in the cloud", own.Problem, StringComparison.Ordinal);
        File.SetAttributes(config, File.GetAttributes(config) & ~FileAttributes.Offline);

        // An included file elsewhere: named as a place not read.
        var included = _dir.File("cloud-include.cfg", "[user]\n\tname = one\n");
        File.SetAttributes(included, File.GetAttributes(included) | FileAttributes.Offline);
        Git(root, "config", "include.path", included.Replace('\\', '/'));
        var elsewhere = await ScanAsync(root);
        Assert.True(elsewhere.Known, elsewhere.Problem);
        Assert.Contains(GitTrust.NotReadPlace("include.path"), elsewhere.Risks);
    }
}

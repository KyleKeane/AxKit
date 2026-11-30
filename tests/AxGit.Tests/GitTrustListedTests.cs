using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// The review's ninth pass of 2026-11-29 (batch B4i; docs/axGIT/SPEC.md AG-1.6): a read never runs a hook, and a
/// folder axGIT cannot list is never taken as empty. H1: every read of a session runs with no hooks at all, and status
/// writes no index. M1: a hooks folder axGIT cannot list sets its hooks aside. L5: every hook git would open is read by
/// its exact path, a file reached by a short name among them. L1: a folder of a git folder axGIT cannot list is the
/// scan's problem. L2: an emptied core.hooksPath is git's value. Against git, in repositories the test makes; a hook is
/// a script that leaves a line in a file of the test's, and each harm is shown once the way git itself runs it. A
/// folder axGIT cannot list is one this user is denied listing (icacls, taken out again before the folder goes).
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitTrustListedTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-listed");
    private readonly Dictionary<string, string> _env;

    public GitTrustListedTests() => _env = GitTests.Environment(_dir);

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

    private static DateTime _touched = DateTime.UtcNow.AddHours(-1);

    /// <summary>A file's time moved on, its content the same, so that git refreshes its entry in the index.</summary>
    private static void Touch(string file) => File.SetLastWriteTimeUtc(file, _touched = _touched.AddSeconds(3));

    /// <summary>A deny of listing (icacls RD) for this user on a folder, taken out again when disposed.</summary>
    private sealed class Unlisted : IDisposable
    {
        private readonly string _folder;

        public Unlisted(string folder)
        {
            _folder = folder;
            Icacls(folder, "/deny", $"{User}:(RD)");
            Assert.ThrowsAny<UnauthorizedAccessException>(() => Directory.EnumerateFileSystemEntries(folder).ToList());
        }

        private static string User => $"{Environment.UserDomainName}\\{Environment.UserName}";

        public void Dispose() => Icacls(_folder, "/remove:d", User);

        private static void Icacls(string folder, string what, string whom)
        {
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "icacls.exe"));
            foreach (var argument in new[] { folder, what, whom })
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(30));
            Assert.True(result.ExitCode == 0, $"icacls {what}: {result.Output} {result.Error}");
        }
    }

    // ---- H1: no read runs a hook ----

    /// <summary>
    /// H1 (the reviewer's r3): a post-index-change hook that is a link to a script outside the repository. A link is
    /// set aside on the changing commands, but a status read refreshed the index and git ran the hook, the script
    /// whatever it had become. Now no read runs a hook: before the script changes and after.
    /// </summary>
    [GitFact]
    public async Task H1_a_linked_post_index_change_hook_never_runs_on_a_read()
    {
        var root = Repository("h1-linked");
        var script = Path.Combine(_dir.Path, "h1-scripts", "target.sh");
        MarkerFile(script, "linked-one");
        File.CreateSymbolicLink(Path.Combine(root, ".git", "hooks", "post-index-change"), script);
        var session = await TrustedAsync(root);

        Touch(Path.Combine(root, "a.txt"));
        Assert.True((await session.RunAsync(GitStatus.Arguments, GitRunner.Short)).Ok);
        Assert.Empty(Ran());

        MarkerFile(script, "linked-two");
        Touch(Path.Combine(root, "a.txt"));
        Assert.True((await session.RunAsync(GitStatus.Arguments, GitRunner.Short)).Ok);
        Assert.Empty(Ran());

        // The way it ran: git's own status, which refreshes the index.
        Touch(Path.Combine(root, "a.txt"));
        Git(root, "status", "--porcelain");
        Assert.Contains("linked-two", Ran());
    }

    /// <summary>H1: the same with a plain hook axGIT read and the user trusted: a read runs no hook at all now.</summary>
    [GitFact]
    public async Task H1_a_trusted_plain_hook_never_runs_on_a_read()
    {
        var root = Repository("h1-plain");
        MarkerFile(Path.Combine(root, ".git", "hooks", "post-index-change"), "plain");
        var session = await TrustedAsync(root);
        Assert.Contains("hook post-index-change", session.Scan.Risks);
        Assert.Empty(session.Scan.SetAside ?? []);

        Touch(Path.Combine(root, "a.txt"));
        Assert.True((await session.RunAsync(GitStatus.Arguments, GitRunner.Short)).Ok);
        Assert.Empty(Ran());

        Touch(Path.Combine(root, "a.txt"));
        Git(root, "status", "--porcelain");
        Assert.Contains("plain", Ran());
    }

    /// <summary>H1: axGIT's status writes no index (git's optional locks off), whatever is touched.</summary>
    [GitFact]
    public async Task H1_status_writes_no_index()
    {
        var root = Repository("h1-index");
        var session = await TrustedAsync(root);
        var index = Path.Combine(root, ".git", "index");
        var before = File.GetLastWriteTimeUtc(index);
        var bytes = File.ReadAllBytes(index);
        Touch(Path.Combine(root, "a.txt"));
        Assert.True((await session.RunAsync(GitStatus.Arguments, GitRunner.Short)).Ok);
        Assert.Equal(before, File.GetLastWriteTimeUtc(index));
        Assert.Equal(bytes, File.ReadAllBytes(index));
    }

    /// <summary>
    /// The test that closes H1's class: every hook git knows (<c>GitTrust.HookNames</c>, git's githooks list) written
    /// as a plain hook that leaves its name, in a clone of a repository with a remote; every command axGIT has, through
    /// a trusted session as the window calls it. No read leaves a mark (the changing commands run the hooks: they are
    /// trusted and axGIT read them). The half that shows it can fail: the same reads through git with no session run
    /// the hooks.
    /// </summary>
    [GitFact]
    public async Task H1_no_read_of_any_command_runs_any_hook()
    {
        var origin = Repository("h1-origin");
        File.WriteAllText(Path.Combine(origin, "b.txt"), "two\n");
        Git(origin, "add", "b.txt");
        Git(origin, "commit", "-q", "-m", "two");
        var root = Path.Combine(_dir.Path, "h1-every");
        Git(_dir.Path, "clone", "-q", origin, root);
        foreach (var hook in GitTrust.HookNames)
        {
            MarkerFile(Path.Combine(root, ".git", "hooks", hook), hook);
        }

        var session = await TrustedAsync(root);
        var reads = new List<string>();
        var marked = new List<string>();
        await GitTests.EveryCommandAsync(root, "origin", async (arguments, change) =>
        {
            Ran();
            var result = change ? await session.ChangeAsync(arguments, GitRunner.Short) : await session.RunAsync(arguments, GitRunner.Short);
            if (!change)
            {
                reads.Add(string.Join(' ', arguments));
                if (Ran() is { Length: > 0 } left)
                {
                    marked.Add($"git {string.Join(' ', arguments)}: {string.Join(", ", left)}");
                }
            }

            return result;
        });

        Assert.True(reads.Count >= 7, "too few reads: " + string.Join(" | ", reads));
        Assert.True(marked.Count == 0, "a read ran a hook: " + string.Join(" | ", marked));

        // The way it ran: the reads with no session, as git runs them.
        Touch(Path.Combine(root, "a.txt"));
        File.AppendAllText(Path.Combine(root, "a.txt"), "plain\n");
        Ran();
        Git(root, "status", "--porcelain");
        Assert.Contains("post-index-change", Ran());
    }

    /// <summary>
    /// H1, the class from the sources: every git process of a session starts in its one place (GitSession's GitAsync,
    /// which every read gives <c>GitTrust.NoHooks</c>), the scan's parser runs with no repository, and nothing else in
    /// axGIT, the window among it, starts git: no read can go around the one override.
    /// </summary>
    [Fact]
    public void H1_every_git_run_starts_in_one_place_and_every_read_runs_with_no_hooks()
    {
        var root = SourceTexts.RepositoryRoot();
        var calls = new List<string>();
        foreach (var file in AxGitSources(root))
        {
            calls.AddRange(ProcessStarts(File.ReadAllText(file)).Select(call => $"{Path.GetFileName(file)}: {call}"));
        }

        // L-b (the review's tenth pass): the bundle's process runner, ProcessStartInfo and Process.Start in GitRunner
        // alone, and GitRunner.RunAsync in the session's GitAsync and the scan's parser alone, a call split across lines
        // among them.
        Assert.Equal(["GitRunner.cs: ProcessRun", "GitRunner.cs: ProcessStartInfo", "GitSession.cs: GitRunner.RunAsync", "GitTrustScan.cs: GitRunner.RunAsync"], calls.Order(StringComparer.Ordinal));
        var flat = Flat(File.ReadAllText(Path.Combine(root, "src", "AxGit.Core", "GitSession.cs")));
        Assert.Contains("return await GitRunner.RunAsync(Root, arguments,", flat, StringComparison.Ordinal);
        Assert.Contains("var result = await GitRunner.RunAsync(null, arguments,", Flat(File.ReadAllText(Path.Combine(root, "src", "AxGit.Core", "GitTrustScan.cs"))), StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(flat, @"GitRunner\.RunAsync\("));

        // Every read of the session goes through GitAsync with NoHooks; the changing commands with their overrides,
        // NoHooks too while a hook is set aside (H-B).
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(flat, @"GitAsync\([^;]*GitTrust\.NoHooks\(Scan\.SettingsHooks \?\? \[\]\)").Count);
        Assert.Contains("scan.SetAside is { Count: > 0 } ? () => GitTrust.NoHooks(scan.SettingsHooks ?? [], scan.InTree) : () => GitTrust.Overrides(scan.InTree ?? [], []);", flat, StringComparison.Ordinal);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(flat, @"await GitAsync\(").Count);
    }

    /// <summary>The source files of axGIT, its window's and its pure code's.</summary>
    private static IEnumerable<string> AxGitSources(string root) =>
        Directory.GetFiles(Path.Combine(root, "src", "AxGit.Core"), "*.cs").Concat(Directory.GetFiles(Path.Combine(root, "src", "AxGit"), "*.cs"));

    /// <summary>A source text with its comment lines taken out and its whitespace made single spaces, so that a call split across lines reads as one.</summary>
    private static string Flat(string source)
    {
        var lines = source.Split('\n').Select(line => line.TrimStart()).Where(line => !line.StartsWith("//", StringComparison.Ordinal));
        return System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(string.Join("\n", lines), @"\s+", " "), @"\( ", "(");
    }

    /// <summary>What starts a process in a source text (L-b): the bundle's runners, ProcessStartInfo, Process.Start or a new Process, and GitRunner.RunAsync, each once per file, whatever lines it is split across.</summary>
    private static IReadOnlyList<string> ProcessStarts(string source) =>
        [.. System.Text.RegularExpressions.Regex.Matches(Flat(source), @"\b(ProcessRun|PtyHost|BackgroundStart|ProcessStartInfo|Process ?\. ?Start|new Process\b|GitRunner ?\. ?RunAsync)\b")
            .Select(match => match.Value.Replace(" ", string.Empty, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal)];

    /// <summary>L-b: the matcher sees a call split across lines, and every way a process is started; the line-by-line look of before saw neither.</summary>
    [Fact]
    public void Lb_a_process_start_is_found_split_across_lines()
    {
        Assert.Equal(["GitRunner.RunAsync"], ProcessStarts("var r = await GitRunner\n    .RunAsync(Root,\n arguments);"));
        Assert.Equal(["Process.Start"], ProcessStarts("using var p = System.Diagnostics.Process\n    .Start(info);"));
        Assert.Equal(["ProcessStartInfo"], ProcessStarts("var info = new System.Diagnostics.ProcessStartInfo(\"git\");"));
        Assert.Equal(["ProcessRun"], ProcessStarts("await ProcessRun.RunAsync(info, [], t);"));
        Assert.Equal(["newProcess"], ProcessStarts("var p = new Process();"));
        Assert.Empty(ProcessStarts("// GitRunner.RunAsync(in a comment)\nvar x = 1;"));
        var split = "await GitRunner\n.RunAsync(null, a);";
        Assert.DoesNotContain(split.Split('\n'), line => line.Contains("GitRunner.RunAsync(", StringComparison.Ordinal));
    }

    /// <summary>H1 and H-B: what a read runs with: the empty hooks folder, every event's hooks of the settings off (git 2.54 and later; git 2.53 knows none), each hook the scan found off by its two switches as well, a submodule's too; nothing else set aside.</summary>
    [Fact]
    public void H1_a_read_runs_with_no_hooks_and_nothing_else_set_aside()
    {
        GitTests.UseOwnHooksFolder();
        var settings = GitTrust.NoHooks(["lint", "inner"]);
        var hooks = Assert.Single(settings, setting => setting.Name == "core.hooksPath");
        GitTrust.ReleaseHooksFolder(hooks.Value);
        Assert.Contains(new GitSetting("hook.lint.enabled", "false"), settings);
        Assert.Contains(new GitSetting("hook.lint.event", string.Empty), settings);
        Assert.Contains(new GitSetting("hook.inner.enabled", "false"), settings);
        Assert.DoesNotContain(settings, setting => setting.Name.StartsWith("core.fsmonitor", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(5 + GitTrust.HookNames.Count, settings.Count);
        var none = GitTrust.NoHooks([]);
        GitTrust.ReleaseHooksFolder(none.Single(setting => setting.Name == "core.hooksPath").Value);
        Assert.Equal(1 + GitTrust.HookNames.Count, none.Count);
        Assert.Equal("--no-optional-locks", GitStatus.Arguments[0]);
    }

    // ---- M1: a hooks folder axGIT cannot list is not empty ----

    /// <summary>M1: a folder's listing: none for an empty folder, one that is not there and a file; null for one Windows will not list, a junction and a place not read.</summary>
    [Fact]
    public void M1_a_folder_that_cannot_be_listed_is_never_empty()
    {
        var empty = Directory.CreateDirectory(Path.Combine(_dir.Path, "m1-empty")).FullName;
        Assert.Empty(RepositoryFiles.Entries(empty, _dir.Path)!);
        Assert.Empty(RepositoryFiles.Entries(Path.Combine(_dir.Path, "m1-none"), _dir.Path)!);
        Assert.Empty(RepositoryFiles.Entries(_dir.File("m1-file", "x"), _dir.Path)!);
        Assert.Equal((null, true), RepositoryFiles.Look(Path.Combine(_dir.Path, "m1-none", "x"), _dir.Path));
        var full = Directory.CreateDirectory(Path.Combine(_dir.Path, "m1-full")).FullName;
        File.WriteAllText(Path.Combine(full, "pre-commit"), "x");
        Assert.Single(RepositoryFiles.Entries(full, _dir.Path)!);
        using (new Unlisted(full))
        {
            Assert.Null(RepositoryFiles.Entries(full, _dir.Path));
            // Until the eleventh pass the file itself was still opened by its exact path, as git opens a hook; since H1
            // a name is read only where its folder's listing shows it, so a file in a folder that cannot be listed is a
            // place axGIT does not read (its hooks are set aside as the folder's, below).
            Assert.Equal("not read", RepositoryFiles.Hash(Path.Combine(full, "pre-commit"), _dir.Path));
        }

        Assert.Null(RepositoryFiles.Entries(@"\\localhost\C$\Windows", _dir.Path));
    }

    /// <summary>
    /// M1 (the reviewer's r5): the hooks folder this user may not list. Its listing came back empty, so the scan found
    /// no hook, the user trusted a repository with "nothing of concern", and a commit ran the hook, which git opens by
    /// its name. Now the hooks are set aside: the commit runs none.
    /// </summary>
    [GitFact]
    public async Task M1_a_hooks_folder_axgit_cannot_list_sets_its_hooks_aside()
    {
        var root = Repository("m1-unlisted");
        var hooks = Path.Combine(root, ".git", "hooks");
        MarkerFile(Path.Combine(hooks, "pre-commit"), "unlisted");
        using (new Unlisted(hooks))
        {
            var session = await TrustedAsync(root);
            Assert.Contains(session.Scan.SetAside ?? [], one => one.Contains("cannot be listed, set aside", StringComparison.Ordinal));
            File.AppendAllText(Path.Combine(root, "a.txt"), "more\n");
            Assert.True((await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short)).Ok);
            Assert.True((await session.ChangeAsync(GitTexts.CommitArguments("a change"), GitRunner.Short)).Ok);
            Assert.Empty(Ran());

            // The way it ran: git itself opens the hook by its name.
            Git(root, "commit", "-q", "--allow-empty", "-m", "by hand");
            Assert.Contains("unlisted", Ran());
        }
    }

    // ---- L1: a folder of a git folder axGIT cannot list is the scan's problem ----

    /// <summary>
    /// L1 (the reviewer's r8): a folder of the git folder this user may not list (refs), the folder git keeps the
    /// submodules' git folders in (modules), and a legacy remotes folder: each was taken as holding nothing. Now the
    /// repository is not opened.
    /// </summary>
    [GitFact]
    public async Task L1_a_folder_of_the_git_folder_axgit_cannot_list_is_not_opened()
    {
        var root = Repository("l1-refs");
        using (new Unlisted(Path.Combine(root, ".git", "refs")))
        {
            var scan = await ScanAsync(root);
            Assert.False(scan.Known, "opened: " + string.Join(" | ", scan.Risks));
            Assert.Contains("cannot list", scan.Problem, StringComparison.Ordinal);
        }

        Assert.True((await ScanAsync(root)).Known);

        var library = Repository("l1-library");
        var outer = Repository("l1-modules");
        Git(outer, "-c", "protocol.file.allow=always", "submodule", "--quiet", "add", library, "zip");
        Git(outer, "commit", "-q", "-m", "a submodule");
        using (new Unlisted(Path.Combine(outer, ".git", "modules")))
        {
            var scan = await ScanAsync(outer);
            Assert.False(scan.Known, "opened: " + string.Join(" | ", scan.Risks));
            Assert.Contains("cannot list", scan.Problem, StringComparison.Ordinal);
        }

        var legacy = Repository("l1-remotes");
        Directory.CreateDirectory(Path.Combine(legacy, ".git", "remotes"));
        File.WriteAllText(Path.Combine(legacy, ".git", "remotes", "far"), "URL: https://invalid/x\n");
        using (new Unlisted(Path.Combine(legacy, ".git", "remotes")))
        {
            var scan = await ScanAsync(legacy);
            Assert.False(scan.Known, "opened: " + string.Join(" | ", scan.Risks));
        }

        Assert.Contains(GitTrust.Legacy("remotes", "far"), (await ScanAsync(legacy)).Risks);
    }

    // ---- L2: an emptied core.hooksPath is git's value ----

    /// <summary>
    /// L2: core.hooksPath set to a folder, then emptied by a later line (or by an included file). git takes the last
    /// value, the empty one; the scan skipped it and read the first folder, a folder git does not use. git 2.53 runs no
    /// hook at all with an empty value (tried: neither the default folder's nor one at the drive's root), which other
    /// versions need not do, so the hand run is not part of the test. Now an empty value is a hooks folder axGIT does
    /// not read, and its hooks are set aside.
    /// </summary>
    [GitFact]
    public async Task L2_an_emptied_hooks_path_sets_the_hooks_aside()
    {
        var root = Repository("l2-empty");
        var elsewhere = Directory.CreateDirectory(Path.Combine(_dir.Path, "l2-hooks")).FullName;
        MarkerFile(Path.Combine(root, ".git", "hooks", "pre-commit"), "default-folder");
        File.AppendAllText(Path.Combine(root, ".git", "config"), $"[core]\n\thooksPath = {elsewhere.Replace('\\', '/')}\n\thooksPath =\n");
        var session = await TrustedAsync(root);
        Assert.NotEmpty(session.Scan.SetAside ?? []);
        File.AppendAllText(Path.Combine(root, "a.txt"), "more\n");
        Assert.True((await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short)).Ok);
        Assert.True((await session.ChangeAsync(GitTexts.CommitArguments("a change"), GitRunner.Short)).Ok);
        Assert.Empty(Ran());
        Assert.Contains(GitTrust.HooksAside("\"\"", RepositoryFiles.NotRead), session.Scan.SetAside ?? []);

        // Emptied by an included file: the same.
        var included = Repository("l2-included");
        var include = _dir.File("l2-include.cfg", "[core]\n\thooksPath =\n");
        File.AppendAllText(Path.Combine(included, ".git", "config"), $"[include]\n\tpath = {include.Replace('\\', '/')}\n");
        Assert.NotEmpty((await ScanAsync(included)).SetAside ?? []);
    }

    // ---- L5: every hook git would open is read by its exact path ----

    /// <summary>The fixture of git's githooks list, with the version of git it was read from on its first line.</summary>
    private const string HooksFixture = "git/githooks.txt";

    /// <summary>The command that makes the fixture again, from the repository's folder.</summary>
    private const string RenewHooksFixture = @"& { git version; $l = Get-Content (Join-Path (git --html-path) 'githooks.adoc'); for ($i = 1; $i -lt $l.Count; $i++) { if ($l[$i] -match '^~+$' -and $l[$i - 1] -match '^[a-z][a-z0-9-]*$') { $l[$i - 1] } } } | Out-File -Encoding utf8 tests\fixtures\git\githooks.txt";

    /// <summary>The hook names of git's githooks page: each heading, a line of a name, underlined with tildes.</summary>
    private static List<string> HeadingNames(IReadOnlyList<string> lines) =>
        [.. Enumerable.Range(1, Math.Max(0, lines.Count - 1)).Where(at => System.Text.RegularExpressions.Regex.IsMatch(lines[at], "^~+$") && System.Text.RegularExpressions.Regex.IsMatch(lines[at - 1], "^[a-z][a-z0-9-]*$")).Select(at => lines[at - 1])];

    /// <summary>
    /// L5: the table of hook names (<c>GitTrust.HookNames</c>) is git's own list, the fixture; with the git installed
    /// of the fixture's version, the fixture is its githooks page's list. With another version, said loudly (GitHub's
    /// build runs a newer git), and the names the installed git knows that the table lacks are named.
    /// </summary>
    [GitFact]
    public void L5_the_hook_names_are_gits_own_list()
    {
        var fixture = File.ReadAllLines(Path.Combine(Fixtures.Folder(), HooksFixture.Replace('/', Path.DirectorySeparatorChar)));
        Assert.StartsWith("git version ", fixture[0], StringComparison.Ordinal);
        Assert.Equal(fixture.Skip(1).Select(line => line.Trim()).Where(line => line.Length > 0).Order(StringComparer.Ordinal), GitTrust.HookNames.Order(StringComparer.Ordinal));
        var version = Git(_dir.Path, "version").Trim();
        var page = Path.Combine(Git(_dir.Path, "--html-path").Trim(), "githooks.adoc");
        if (!File.Exists(page))
        {
            Console.WriteLine($"::warning title=axGIT's hooks fixture::{version} has no githooks.adoc beside its pages: the table was held to the fixture alone.");
            return;
        }

        var installed = HeadingNames(File.ReadAllLines(page));
        Assert.True(installed.Count > 20, "githooks.adoc read no names: " + page);
        if (version == fixture[0].Trim())
        {
            Assert.Equal(installed.Order(StringComparer.Ordinal), GitTrust.HookNames.Order(StringComparer.Ordinal));
            return;
        }

        var missing = installed.Except(GitTrust.HookNames, StringComparer.Ordinal).ToList();
        Console.WriteLine($"::warning title=axGIT's hooks fixture::The fixture {HooksFixture} is of {fixture[0].Trim()} and the git installed is {version}; names it knows that the table lacks: {string.Join(", ", missing)}. Renew on the development computer: {RenewHooksFixture}");
    }

    /// <summary>
    /// L5 (the review's L4): a sample git ships, pre-push.sample, given the short name PRE-PUSH. Its listing says
    /// pre-push.sample, which is no hook, but git opens hooks\pre-push and Windows takes the short name: the sample
    /// ran, its content unread. Now every hook name git knows is read by its exact path, so it is found; and since the
    /// eleventh pass (H1) a path is read only under the names it really has, so the hook is set aside, its content in no
    /// mark. Where Windows will not give a short name (fsutil refused), said loudly and not run.
    /// </summary>
    [GitFact]
    public async Task L5_a_hook_reached_by_a_short_name_is_read_by_its_exact_path()
    {
        var root = Repository("l5-short");
        var hooks = Path.Combine(root, ".git", "hooks");
        foreach (var sample in Directory.GetFiles(hooks))
        {
            File.Delete(sample);
        }

        var sampleFile = Path.Combine(hooks, "pre-push.sample");
        MarkerFile(sampleFile, "short-one");
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "fsutil.exe"));
        foreach (var argument in new[] { "file", "setshortname", sampleFile, "PRE-PUSH" })
        {
            start.ArgumentList.Add(argument);
        }

        var shortName = ProcessRun.Run(start, [], TimeSpan.FromSeconds(30));
        if (shortName.ExitCode != 0 || !File.Exists(Path.Combine(hooks, "pre-push")))
        {
            Console.WriteLine("::warning title=axGIT's short-name test::Windows gave no short name here (fsutil: " + shortName.Output?.Trim() + "): L5's short name was not tried.");
            return;
        }

        // Since the eleventh pass (H1) a name Windows takes for another entry's short name is a place axGIT does not
        // read: the hook is set aside, whatever the sample holds.
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Contains(GitTrust.HookAside("pre-push", RepositoryFiles.NotRead), scan.SetAside ?? []);
        MarkerFile(sampleFile, "short-two");

        // The way it ran: git runs the sample by the short name.
        Git(root, "hook", "run", "pre-push");
        Assert.Contains("short-two", Ran());
    }

    /// <summary>L5: Git for Windows' extension: a hook written as pre-commit.exe is a hook git starts, read like any other.</summary>
    [GitFact]
    public async Task L5_a_hook_with_git_for_windows_extension_is_read()
    {
        var root = Repository("l5-exe");
        File.WriteAllText(Path.Combine(root, ".git", "hooks", "pre-commit.exe"), "not a program\n");
        Assert.Contains(GitTrust.Hook("pre-commit.exe"), (await ScanAsync(root)).Risks);
    }

    // ---- L4: the cloud check before any handle; a trust lasts only where every identity does ----

    /// <summary>
    /// L4, the decisions from the attributes: an entry marked as only in the cloud is taken for a link without being
    /// opened (a plain file given the cloud's mark: had it been opened, it would be no link), its link target and its
    /// identity are never read. Tried through the offline mark; a cloud's own placeholders (CfAPI) need a sync root,
    /// which this computer has none of.
    /// </summary>
    [Fact]
    public void L4_an_entry_only_in_the_cloud_is_never_opened_to_tell_what_it_is()
    {
        var plain = _dir.File("l4-plain.txt", "x");
        Assert.False(RepositoryFiles.IsLink(plain, FileAttributes.ReparsePoint | FileAttributes.Archive));
        Assert.True(RepositoryFiles.IsLink(plain, FileAttributes.ReparsePoint | (FileAttributes)0x400000));
        Assert.True(RepositoryFiles.IsLink(plain, FileAttributes.Offline));
        Assert.False(RepositoryFiles.IsLink(plain, FileAttributes.Archive));

        var folder = Directory.CreateDirectory(Path.Combine(_dir.Path, "l4-folder")).FullName;
        Assert.NotNull(RepositoryFiles.Identity(folder, _dir.Path));
        File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.Offline);
        File.SetAttributes(plain, File.GetAttributes(plain) | FileAttributes.Offline);
        try
        {
            Assert.Null(RepositoryFiles.Identity(folder, _dir.Path));
            Assert.Equal("cloud", RepositoryFiles.LinkTarget(plain, _dir.Path));
            Assert.Null(RepositoryFiles.Place(Path.Combine(folder, "below"), _dir.Path));
            Assert.True(RepositoryFiles.InCloudOnTheWay(Path.Combine(folder, "below"), _dir.Path));
        }
        finally
        {
            File.SetAttributes(folder, File.GetAttributes(folder) & ~FileAttributes.Offline);
            File.SetAttributes(plain, File.GetAttributes(plain) & ~FileAttributes.Offline);
        }
    }

    /// <summary>L4: a scan's identities, every git folder it read among them, each one lasting on this computer's NTFS.</summary>
    [GitFact]
    public async Task L4_a_scan_carries_the_identity_of_every_git_folder_it_read()
    {
        var root = Repository("l4-outer");
        var library = Repository("l4-library");
        Git(root, "-c", "protocol.file.allow=always", "submodule", "--quiet", "add", library, "zip");
        Git(root, "commit", "-q", "-m", "a submodule");
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Equal(2, scan.Identities!.Count);
        Assert.Contains(scan.Identity!, scan.Identities);
        Assert.True(scan.Lasting);
    }

    // ---- L3: a place not read is named, and the trust does not cover it ----

    /// <summary>L3: a program setting that names a link is a place not read, named in the notice, and the repository opens; the notice's sentence says the trust does not cover what is there.</summary>
    [GitFact]
    public async Task L3_a_setting_naming_a_link_is_a_place_not_read()
    {
        var root = Repository("l3-link");
        var target = _dir.File("l3-target.txt", "*.tmp\n");
        var link = Path.Combine(_dir.Path, "l3-link.txt");
        File.CreateSymbolicLink(link, target);
        Git(root, "config", "core.excludesFile", link.Replace('\\', '/'));
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Contains(GitTrust.NotReadPlace("core.excludesfile"), GitTrust.Places(scan.Found));
        Assert.Contains("does not cover", GitTrust.PlacesNotCovered, StringComparison.Ordinal);
    }
}

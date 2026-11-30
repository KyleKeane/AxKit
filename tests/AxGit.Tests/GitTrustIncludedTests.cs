using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// The review's tenth pass of 2026-11-29 (batch B4j; docs/axGIT/SPEC.md AG-1.6): a hook is off unless axGIT read where
/// it comes from, whatever names it: a hooks folder, a hook of the settings, an include. H-A: an include the scan does
/// not parse sets every hook aside. H-B: a run with no hooks turns every hook of the settings off by git's broad
/// switch, and by name each one the scan found, in an included file too. A hook of the settings whose program is not
/// hashed is set aside. L-a: a .gitmodules that is a link or a folder is named. Against git, in repositories the test
/// makes; a hook is a script that leaves a line in a file of the test's, and each harm is shown once the way git
/// itself runs it.
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitTrustIncludedTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-included");
    private readonly Dictionary<string, string> _env;

    public GitTrustIncludedTests() => _env = GitTests.Environment(_dir);

    public void Dispose() => _dir.Dispose();

    private string Git(string folder, params string[] arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = folder };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        GitTests.Put(start, _env);
        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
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

    /// <summary>A settings file outside the repository that sets <c>core.hooksPath</c> to a folder with a pre-commit hook leaving <paramref name="line"/>; gives the file.</summary>
    private string HooksInclude(string name, string line)
    {
        var hooks = Path.Combine(_dir.Path, name + "-hooks");
        MarkerFile(Path.Combine(hooks, "pre-commit"), line);
        return _dir.File(Path.Combine(name + "-out", "inc.cfg"), $"[core]\n\thooksPath = {hooks.Replace('\\', '/')}\n");
    }

    /// <summary>Stage all and commit through the session, both run; what the hooks left.</summary>
    private async Task<string[]> CommitAsync(GitSession session, string root)
    {
        Ran();
        File.AppendAllText(Path.Combine(root, "a.txt"), "more\n");
        Assert.True((await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short)).Ok);
        var commit = await session.ChangeAsync(GitTexts.CommitArguments("a change"), GitRunner.Short);
        Assert.True(commit.Ok, commit.AllText);
        return Ran();
    }

    // ---- H-A: an include the scan does not parse sets every hook aside ----

    /// <summary>
    /// H-A (the reviewer's s1): an include named through a junction, a place axGIT does not read, whose file sets
    /// core.hooksPath to a folder with a pre-commit hook. The scan named the include and read nothing, the user trusted,
    /// and a commit through axGIT ran the hook. Now every hook is set aside: the commit runs none, and the include is
    /// named with its path among the hooks set aside.
    /// </summary>
    [GitFact]
    public async Task HA_an_include_through_a_junction_sets_every_hook_aside()
    {
        var root = Repository("s1");
        var file = HooksInclude("s1", "s1-from-the-junction");
        var junction = Path.Combine(_dir.Path, "s1-junction");
        Assert.True(GitBoundsTests.Junction(junction, Path.GetDirectoryName(file)!), "a junction could not be made");
        var value = Path.Combine(junction, "inc.cfg").Replace('\\', '/');
        Git(root, "config", "include.path", value);
        var session = await TrustedAsync(root);
        Assert.Contains(GitTrust.IncludeAside(value), session.Scan.SetAside ?? []);
        Assert.Contains(session.Scan.Found, risk => risk.Kind == GitTrust.RiskKind.IncludeSetAside);
        Assert.Contains(GitTrust.IncludeAside(value), GitTrust.Programs(session.Scan.Found));
        Assert.Empty(await CommitAsync(session, root));

        // The way it ran: git itself follows the include and runs the hook.
        Git(root, "commit", "-q", "--allow-empty", "-m", "by hand");
        Assert.Contains("s1-from-the-junction", Ran());
    }

    /// <summary>H-A (the reviewer's s1b): the same with an include that is a symbolic link to a file.</summary>
    [GitFact]
    public async Task HA_an_include_that_is_a_file_link_sets_every_hook_aside()
    {
        var root = Repository("s1b");
        var file = HooksInclude("s1b", "s1b-from-the-link");
        var link = Path.Combine(_dir.Path, "s1b-link.cfg");
        File.CreateSymbolicLink(link, file);
        Git(root, "config", "include.path", link.Replace('\\', '/'));
        var session = await TrustedAsync(root);
        Assert.Contains(GitTrust.IncludeAside(link.Replace('\\', '/')), session.Scan.SetAside ?? []);
        Assert.Empty(await CommitAsync(session, root));

        Git(root, "commit", "-q", "--allow-empty", "-m", "by hand");
        Assert.Contains("s1b-from-the-link", Ran());
    }

    /// <summary>
    /// H-A, the class: every reason the scan does not parse an included file sets the hooks aside, in the repository's
    /// own settings and in an included file's alike, and the repository still opens. A file that is not there and a file
    /// that is read set nothing aside.
    /// </summary>
    [GitFact]
    public async Task HA_every_include_the_scan_does_not_parse_sets_the_hooks_aside()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir.Path, "ha-a-folder")).FullName;
        var broken = _dir.File("ha-broken.cfg", "[core\n\thooksPath = x\n");
        var chain = Path.Combine(_dir.Path, "ha-chain");
        Directory.CreateDirectory(chain);
        for (var at = 0; at <= GitTrust.Deep; at++)
        {
            File.WriteAllText(Path.Combine(chain, $"{at}.cfg"), $"[include]\n\tpath = {at + 1}.cfg\n");
        }

        File.WriteAllText(Path.Combine(chain, $"{GitTrust.Deep + 1}.cfg"), "[user]\n\tname = deep\n");
        var cloud = _dir.File("ha-cloud.cfg", "[user]\n\tname = cloud\n");
        File.SetAttributes(cloud, File.GetAttributes(cloud) | FileAttributes.Offline);
        var rows = new Dictionary<string, string>
        {
            ["on another computer"] = "//server.invalid/share/x.cfg",
            ["another user's ~"] = "~someone/x.cfg",
            ["a folder"] = folder.Replace('\\', '/'),
            ["a file git's parser cannot read"] = broken.Replace('\\', '/'),
            ["deeper than the scan goes"] = Path.Combine(chain, "0.cfg").Replace('\\', '/'),
            ["only in the cloud"] = cloud.Replace('\\', '/'),
            ["an empty path"] = string.Empty,
        };

        try
        {
            foreach (var (why, value) in rows)
            {
                var root = Repository("ha-" + Guid.NewGuid().ToString("N")[..8]);
                File.AppendAllText(Path.Combine(root, ".git", "config"), $"[include]\n\tpath = {value}\n");
                var scan = await ScanAsync(root);
                Assert.True(scan.Known, $"{why}: {scan.Problem}");
                Assert.True(scan.Found.Any(risk => risk.Kind == GitTrust.RiskKind.IncludeSetAside), $"{why}: not set aside: {string.Join(" | ", scan.Risks)}");
                Assert.NotEmpty(scan.SetAside ?? []);

                // The same include named by an included file that is read.
                var outer = Repository("ha-in-" + Guid.NewGuid().ToString("N")[..8]);
                var middle = _dir.File($"ha-middle-{Guid.NewGuid():N}.cfg", $"[include]\n\tpath = {value}\n");
                Git(outer, "config", "include.path", middle.Replace('\\', '/'));
                var inner = await ScanAsync(outer);
                Assert.True(inner.Known, $"{why}, included: {inner.Problem}");
                Assert.True(inner.Found.Any(risk => risk.Kind == GitTrust.RiskKind.IncludeSetAside), $"{why}, included: not set aside: {string.Join(" | ", inner.Risks)}");
            }
        }
        finally
        {
            File.SetAttributes(cloud, File.GetAttributes(cloud) & ~FileAttributes.Offline);
        }

        // Not there, and read: nothing set aside.
        foreach (var value in new[] { Path.Combine(_dir.Path, "ha-missing.cfg"), _dir.File("ha-read.cfg", "[user]\n\tname = read\n") })
        {
            var root = Repository("ha-" + Guid.NewGuid().ToString("N")[..8]);
            Git(root, "config", "include.path", value.Replace('\\', '/'));
            var scan = await ScanAsync(root);
            Assert.True(scan.Known, scan.Problem);
            Assert.Empty(scan.SetAside ?? []);
        }
    }

    /// <summary>H-A: the include's path is in the risk's words, so another path is another mark.</summary>
    [GitFact]
    public async Task HA_another_unread_include_is_another_mark()
    {
        var root = Repository("ha-mark");
        Git(root, "config", "include.path", "//one.invalid/share/x.cfg");
        var one = await ScanAsync(root);
        Git(root, "config", "include.path", "//two.invalid/share/x.cfg");
        var two = await ScanAsync(root);
        Assert.NotEqual(one.Mark, two.Mark);
        Assert.Contains(GitTrust.IncludeAside("//two.invalid/share/x.cfg"), two.SetAside ?? []);
    }

    /// <summary>H-A: the notice's sentence for such an include says the other programs it may name are not known and may run on any command, those that reach a server among them.</summary>
    [Fact]
    public void HA_the_notice_says_the_programs_of_an_unread_file_are_not_known()
    {
        Assert.Contains("are not known", GitTrust.IncludeNotKnown, StringComparison.Ordinal);
        Assert.Contains("fetch, pull and push", GitTrust.IncludeNotKnown, StringComparison.Ordinal);
        Assert.Equal("the hooks a settings file axGIT does not read may name, set aside: //s/x.cfg", GitTrust.IncludeAside("//s/x.cfg"));
        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxGit", "GitForm.cs"));
        Assert.Contains("GitTrust.RiskKind.IncludeSetAside) ? GitTrust.IncludeNotKnown", window, StringComparison.Ordinal);
    }

    // ---- L-c: what trust means says it ----

    /// <summary>
    /// L-c: what trust means says that reads run no hook, and what a settings file axGIT does not read brings; the
    /// specification and the user guide quote it whole, in these words (the first sentence's copies elsewhere are held by
    /// <c>GitTrustShownTests</c>).
    /// </summary>
    [Theory]
    [InlineData("docs/axGIT/SPEC.md")]
    [InlineData("docs/axGIT/user-guide.md")]
    public void Lc_what_trust_means_says_reads_run_no_hook_and_is_quoted_whole(string file)
    {
        Assert.Contains("axGIT's reads run no hook at all.", GitTrust.TrustLimit, StringComparison.Ordinal);
        Assert.Contains("a settings file axGIT does not read", GitTrust.TrustLimit, StringComparison.Ordinal);
        Assert.Contains("are not known, and git may run them", GitTrust.TrustLimit, StringComparison.Ordinal);
        var text = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), file)), @"\s+", " ");
        Assert.Contains(GitTrust.TrustLimit, text, StringComparison.Ordinal);
    }

    /// <summary>L-c: SECURITY.md and PRIVACY.md say it in their own sentences, and no longer that axGIT sets aside "only" the programs in the work tree and the hooks it cannot read.</summary>
    [Theory]
    [InlineData("SECURITY.md")]
    [InlineData("PRIVACY.md")]
    public void Lc_the_statements_say_reads_run_no_hook(string file)
    {
        var text = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), file)), @"\s+", " ");
        Assert.Contains("axGIT's reads run no hook at all", text, StringComparison.Ordinal);
        Assert.Contains("a settings file axGIT does not read", text, StringComparison.Ordinal);
        Assert.DoesNotContain("axGIT sets aside only those whose path is in the work tree", text, StringComparison.Ordinal);
    }

    // ---- H-B: every hook of the settings is off in a run with no hooks ----

    /// <summary>
    /// H-B, the class: a run with no hooks (every read, and a changing command while a hook is set aside) turns off
    /// every event of git's list by git's broad switch, whatever the scan found, beside the empty hooks folder.
    /// </summary>
    [Fact]
    public void HB_every_event_is_switched_off_in_every_run_with_no_hooks()
    {
        GitTests.UseOwnHooksFolder();
        foreach (var settings in new[] { GitTrust.NoHooks([]), GitTrust.NoHooks(["lint"], ["core.sshcommand"]) })
        {
            foreach (var hook in GitTrust.HookNames)
            {
                Assert.Contains(new GitSetting($"hook.{hook}.enabled", "false"), settings);
            }

            Assert.Single(settings, setting => setting.Name == "core.hooksPath");
            GitTrust.ReleaseHooksFolder(settings.Single(setting => setting.Name == "core.hooksPath").Value);
        }

        var both = GitTrust.NoHooks(["lint"], ["core.sshcommand"]);
        Assert.Contains(new GitSetting("core.sshcommand", string.Empty), both);
        Assert.Contains(new GitSetting("hook.lint.enabled", "false"), both);
        Assert.Contains(new GitSetting("hook.lint.event", string.Empty), both);
        Assert.Equal(both.Count, both.Distinct().Count());

        // A changing command with nothing set aside runs the hooks the user trusted: no broad switch there.
        Assert.DoesNotContain(GitTrust.Overrides(["core.sshcommand"], []), setting => setting.Name.StartsWith("hook.", StringComparison.Ordinal));
    }

    /// <summary>
    /// H-B (the reviewer's s2 and s2b): a hook of the settings in an included file, and one in the repository's own.
    /// The read's settings turned off the own one only. Now every name the scan read is turned off by its own switches
    /// as well as by the event's, and the notice writes the included one out with its command. git 2.53 has no hooks of
    /// the settings, so the arguments are held, not a run.
    /// </summary>
    [GitFact]
    public async Task HB_a_hook_of_an_included_file_is_off_in_a_read()
    {
        var root = Repository("s2");
        var include = _dir.File("s2-inc.cfg", "[hook \"lint\"]\n\tcommand = echo lint\n\tevent = post-index-change\n");
        Git(root, "config", "include.path", include.Replace('\\', '/'));
        Git(root, "config", "hook.own.command", "echo own");
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Contains("lint", scan.SettingsHooks ?? []);
        Assert.Contains("own", scan.SettingsHooks ?? []);
        Assert.Contains("hook.lint.command: echo lint", scan.Programs ?? []);
        var settings = GitTrust.NoHooks(scan.SettingsHooks ?? []);
        GitTrust.ReleaseHooksFolder(settings.Single(setting => setting.Name == "core.hooksPath").Value);
        Assert.Contains(new GitSetting("hook.lint.enabled", "false"), settings);
        Assert.Contains(new GitSetting("hook.lint.event", string.Empty), settings);
        Assert.Contains(new GitSetting("hook.own.enabled", "false"), settings);
        Assert.Contains(new GitSetting("hook.post-index-change.enabled", "false"), settings);
    }

    /// <summary>H-B (the reviewer's s3): a repository that sets only a hook's event, its command in the user's own settings: the hook is off by its name and by its event.</summary>
    [GitFact]
    public async Task HB_a_hook_whose_event_alone_the_repository_sets_is_off_in_a_read()
    {
        var root = Repository("s3");
        Git(root, "config", "hook.userlint.event", "post-index-change");
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Equal(["userlint"], scan.SettingsHooks);
        var settings = GitTrust.NoHooks(scan.SettingsHooks ?? []);
        GitTrust.ReleaseHooksFolder(settings.Single(setting => setting.Name == "core.hooksPath").Value);
        Assert.Contains(new GitSetting("hook.userlint.enabled", "false"), settings);
        Assert.Contains(new GitSetting("hook.post-index-change.enabled", "false"), settings);
    }

    /// <summary>H-B: a session's runs with no hooks get the names the scan found: a read, and a changing command while a hook is set aside.</summary>
    [GitFact]
    public async Task HB_a_changing_command_with_a_hook_set_aside_runs_with_no_hooks_at_all()
    {
        var root = Repository("hb-aside");
        var file = _dir.File(Path.Combine("hb-out", "inc.cfg"), "[user]\n\tname = through\n");
        var junction = Path.Combine(_dir.Path, "hb-junction");
        Assert.True(GitBoundsTests.Junction(junction, Path.GetDirectoryName(file)!), "a junction could not be made");
        Git(root, "config", "include.path", Path.Combine(junction, "inc.cfg").Replace('\\', '/'));
        MarkerFile(Path.Combine(root, ".git", "hooks", "pre-commit"), "hb-trusted-hook");
        var session = await TrustedAsync(root);
        Assert.NotEmpty(session.Scan.SetAside ?? []);
        Assert.Empty(await CommitAsync(session, root));

        Git(root, "commit", "-q", "--allow-empty", "-m", "by hand");
        Assert.Contains("hb-trusted-hook", Ran());
    }

    // ---- A hook of the settings whose program is not hashed is set aside ----

    /// <summary>
    /// The review's latent note: a hook of the settings whose command is a bare name (found on the PATH by git's shell)
    /// or a path through ~ was not hashed, its content in no mark, and it was not set aside. Now it is, like a hook
    /// axGIT cannot hash (N1); one whose program is a file the scan hashes is not, and a change of that file is another
    /// mark. In an included file too, and in a submodule.
    /// </summary>
    [GitFact]
    public async Task A_hook_of_the_settings_whose_program_is_not_hashed_is_set_aside()
    {
        var rows = new Dictionary<string, string>
        {
            ["echo lint"] = GitTrust.FoundOnPath,
            ["npx lint-staged"] = GitTrust.FoundOnPath,
            ["~/lint.sh"] = GitTrust.ThroughHome,
            ["sh ~/lint.sh"] = GitTrust.FoundOnPath,
            // Since the eleventh pass (H3) a path rooted without a drive, a share's among them, and git's own prefix are no plain path.
            ["//server.invalid/share/lint.sh"] = GitTrust.NotAPlainPath,
            ["%(prefix)/lint.sh"] = GitTrust.NotAPlainPath,
        };
        foreach (var (command, why) in rows)
        {
            var root = Repository("sh-" + Guid.NewGuid().ToString("N")[..8]);
            Git(root, "config", "hook.lint.command", command);
            var scan = await ScanAsync(root);
            Assert.True(scan.Known, $"{command}: {scan.Problem}");
            Assert.Contains(GitTrust.SettingsHookAside("hook.lint.command", why), scan.SetAside ?? []);
        }

        var hashed = Repository("sh-hashed");
        var program = _dir.File("sh-lint.sh", "#!/bin/sh\necho one\n");
        Git(hashed, "config", "hook.lint.command", program.Replace('\\', '/'));
        var before = await ScanAsync(hashed);
        Assert.True(before.Known, before.Problem);
        Assert.Empty(before.SetAside ?? []);
        File.WriteAllText(program, "#!/bin/sh\necho two\n");
        Assert.NotEqual(before.Mark, (await ScanAsync(hashed)).Mark);

        // In an included file: set aside with its name.
        var included = Repository("sh-included");
        var include = _dir.File("sh-inc.cfg", "[hook \"lint\"]\n\tcommand = echo lint\n");
        Git(included, "config", "include.path", include.Replace('\\', '/'));
        Assert.Contains(GitTrust.SettingsHookAside("hook.lint.command", GitTrust.FoundOnPath), (await ScanAsync(included)).SetAside ?? []);
    }

    // ---- L-a: a .gitmodules that is a link or a folder is named ----

    /// <summary>
    /// L-a (the reviewer's s6): a .gitmodules that is a symbolic link was skipped silently, the scan saying nothing of
    /// concern. Now it is a link named, its target in the mark; a folder is a place not read. A submodule git enters by
    /// its gitlink is read all the same, whatever .gitmodules is.
    /// </summary>
    [GitFact]
    public async Task La_a_gitmodules_that_is_a_link_or_a_folder_is_named()
    {
        var root = Repository("s6");
        var real = _dir.File("s6-gitmodules", "[submodule \"inner\"]\n\tpath = inner\n\turl = ./x\n");
        File.CreateSymbolicLink(Path.Combine(root, ".gitmodules"), real);
        var scan = await ScanAsync(root);
        Assert.True(scan.Known, scan.Problem);
        Assert.Contains(GitTrust.Link(".gitmodules"), GitTrust.Places(scan.Found));

        var other = _dir.File("s6-other", "[submodule \"inner\"]\n\tpath = elsewhere\n");
        File.Delete(Path.Combine(root, ".gitmodules"));
        File.CreateSymbolicLink(Path.Combine(root, ".gitmodules"), other);
        Assert.NotEqual(scan.Mark, (await ScanAsync(root)).Mark);

        var folder = Repository("s6-folder");
        Directory.CreateDirectory(Path.Combine(folder, ".gitmodules"));
        Assert.Contains(GitTrust.NotReadPlace(".gitmodules"), GitTrust.Places((await ScanAsync(folder)).Found));

        // A submodule's gitlink is read whatever .gitmodules is.
        var library = Repository("s6-library");
        var outer = Repository("s6-outer");
        Git(outer, "-c", "protocol.file.allow=always", "submodule", "--quiet", "add", library, "zip");
        Git(outer, "commit", "-q", "-m", "a submodule");
        Git(Path.Combine(outer, ".git", "modules", "zip"), "config", "core.sshCommand", "never-run");
        var modules = Path.Combine(outer, ".gitmodules");
        var moved = _dir.File("s6-moved", File.ReadAllText(modules));
        File.Delete(modules);
        File.CreateSymbolicLink(modules, moved);
        var withLink = await ScanAsync(outer);
        Assert.True(withLink.Known, withLink.Problem);
        Assert.Contains("submodule zip: core.sshcommand", withLink.Risks);
        Assert.Contains(GitTrust.Link(".gitmodules"), withLink.Risks);
    }
}

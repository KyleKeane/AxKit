using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// What every git process axGIT starts runs with (SPEC.md AG-1.6, the prune of 2026-11-30, and the one look at it),
/// pure: no hook; the table of settings known to be harmless, and every other setting of the repository's own stops;
/// the tables held to git's documentation by their fixtures; the words. In the collection of the tests that run git: <see cref="GitTrust.NoHooksFolder"/> is
/// one setting for the process.
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitTrustTests
{
    public GitTrustTests() => GitTests.UseOwnHooksFolder();

    private static ListedSetting Local(string name, string value) => new("local", name, value, "file:.git/config");

    private static ListedSetting Global(string name, string value) => new("global", name, value, "file:D:/profile/.gitconfig");

    // ---- The fixed settings and the environment ----

    /// <summary>
    /// Every command keeps the file monitor and the ext transport off, git's automatic maintenance, a repository's own
    /// core.unsetenvvars and http redirects, and since the prune git goes into no submodule by itself; since the one
    /// look at it, for the user's own settings too, a submodule's diff is its two commits (H2), a status shows no
    /// summary of one, and a fetch reaches no bundle server (H3). What turns the hooks off is no argument: it is in
    /// the environment.
    /// </summary>
    [Fact]
    public void Every_command_has_its_fixed_settings_on_the_command_line()
    {
        var command = GitRunner.Command(@"C:\repo", null, ["status"]);
        Assert.Equal(
            ["-C", @"C:\repo", @"--git-dir=C:\repo\.git", @"--work-tree=C:\repo", "-c", "core.quotepath=false", "-c", "color.ui=never", "-c", "core.fsmonitor=false", "-c", "protocol.ext.allow=never", "-c", "maintenance.auto=false", "-c", "gc.auto=0",
                "-c", "core.unsetenvvars=PERL5LIB", "-c", "http.followRedirects=false", "-c", "submodule.recurse=false",
                "-c", "diff.submodule=short", "-c", "status.submoduleSummary=false", "-c", "fetch.bundleURI=", "status"],
            command);
        Assert.Contains("--ignore-submodules=dirty", GitStatus.Arguments);
    }

    [Fact]
    public void What_is_set_aside_goes_into_the_environment_after_what_the_user_has_there()
    {
        var environment = new Dictionary<string, string?>();
        GitRunner.SetOverrides(environment, []);
        Assert.Empty(environment);

        GitRunner.SetOverrides(environment, [new GitSetting("filter.a=b.clean", string.Empty), new GitSetting("core.hooksPath", "NUL")]);
        Assert.Equal("2", environment["GIT_CONFIG_COUNT"]);
        Assert.Equal("filter.a=b.clean", environment["GIT_CONFIG_KEY_0"]);
        Assert.Equal(string.Empty, environment["GIT_CONFIG_VALUE_0"]);
        Assert.Equal("core.hooksPath", environment["GIT_CONFIG_KEY_1"]);
        Assert.Equal("NUL", environment["GIT_CONFIG_VALUE_1"]);

        // The user's own, set outside axKit, stay, and axGIT's come after them, so that they win.
        var users = new Dictionary<string, string?> { ["GIT_CONFIG_COUNT"] = "1", ["GIT_CONFIG_KEY_0"] = "core.hooksPath", ["GIT_CONFIG_VALUE_0"] = "C:/mine" };
        GitRunner.SetOverrides(users, [new GitSetting("core.hooksPath", "NUL")]);
        Assert.Equal("2", users["GIT_CONFIG_COUNT"]);
        Assert.Equal("C:/mine", users["GIT_CONFIG_VALUE_0"]);
        Assert.Equal("NUL", users["GIT_CONFIG_VALUE_1"]);
    }

    // ---- The empty hooks folder ----

    /// <summary>The hooks folder of a run is a full path of the tests' own here, emptied before it is given.</summary>
    [Fact]
    public void The_hooks_folder_of_a_run_is_a_full_path_and_empty()
    {
        var folder = GitTrust.EmptyHooksFolder();
        Assert.True(Path.IsPathFullyQualified(folder), folder);
        Assert.DoesNotContain(@"\AxKit\axGIT-no-hooks", folder, StringComparison.OrdinalIgnoreCase);
        File.WriteAllText(Path.Combine(folder, "pre-commit"), "#!/bin/sh\n");
        Directory.CreateDirectory(Path.Combine(folder, "inside"));
        Assert.Equal(folder, GitTrust.EmptyHooksFolder());
        Assert.Empty(Directory.EnumerateFileSystemEntries(folder));
        Assert.Equal(new GitSetting("core.hooksPath", folder), GitTrust.NoHooks([])[0]);
        // The folder of axKit's own is kept after a run.
        GitTrust.ReleaseHooksFolder(folder);
        Assert.True(Directory.Exists(folder));
    }

    /// <summary>When the folder cannot be emptied, a fresh one of the temporary folder is given, with the run's mark, and is deleted after its run.</summary>
    [Fact]
    public void A_fresh_hooks_folder_for_one_run_is_deleted_after_it()
    {
        var folder = GitTrust.EmptyHooksFolder();
        using (var held = File.Open(Path.Combine(folder, "held"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            var fresh = GitTrust.EmptyHooksFolder();
            Assert.NotEqual(folder, fresh);
            Assert.StartsWith("axGIT-no-hooks-" + TempFolder.Run, Path.GetFileName(fresh), StringComparison.Ordinal);
            Assert.Empty(Directory.EnumerateFileSystemEntries(fresh));
            GitTrust.ReleaseHooksFolder(fresh);
            Assert.False(Directory.Exists(fresh));
        }

        Assert.Equal(folder, GitTrust.EmptyHooksFolder());
    }

    // ---- No hook ----

    /// <summary>No hook: the empty folder, every event of git's list off, and each hook of the settings git listed, of any scope, off by its own two switches.</summary>
    [Fact]
    public void No_hook_runs_the_folder_every_event_and_each_hook_of_the_settings_off()
    {
        var settings = GitTrust.NoHooks([Local("hook.lint.command", "x"), Global("hook.my.own.event", "pre-commit"), Local("core.editor", "x")]);
        Assert.Equal("core.hooksPath", settings[0].Name);
        foreach (var hook in GitTrust.HookNames)
        {
            Assert.Contains(new GitSetting($"hook.{hook}.enabled", "false"), settings);
        }

        Assert.Contains(new GitSetting("hook.lint.event", string.Empty), settings);
        Assert.Contains(new GitSetting("hook.lint.enabled", "false"), settings);
        Assert.Contains(new GitSetting("hook.my.own.enabled", "false"), settings);
        Assert.DoesNotContain(settings, setting => setting.Name == "core.editor");
    }

    // ---- The settings known to be harmless (the one look at the prune, 2026-11-30) ----

    /// <summary>
    /// The form of the table: each entry a name of git's form in lower case (a star for a middle part alone), each with
    /// a reason, each once; no include among them (what one brings in can change between the question and the
    /// command, H5), and no key of git's whose value is a program or a command but Git LFS's own filter, bound to the
    /// values Git LFS writes; the one other value entry is core.symlinks, only as false (M1).
    /// </summary>
    [Fact]
    public void Each_known_setting_has_a_reason_and_the_form_of_a_name()
    {
        Assert.Equal(GitTrust.Known.Count, GitTrust.Known.Select(known => (known.Name, known.Value)).Distinct().Count());
        foreach (var known in GitTrust.Known)
        {
            Assert.False(string.IsNullOrWhiteSpace(known.Reason), known.Name);
            Assert.Equal(known.Name.ToLowerInvariant(), known.Name);
            Assert.Matches(@"^[a-z0-9-]+(\.\*)?\.[a-z0-9-]+$|^filter\.lfs\.[a-z]+$", known.Name);
            Assert.DoesNotContain("include", known.Name, StringComparison.Ordinal);
            Assert.True(known.Value is null || known.Name.StartsWith("filter.lfs.", StringComparison.Ordinal) || (known.Name == "core.symlinks" && known.Value == "false"), known.Name);
        }

        Assert.All(ProgramKeys, name => Assert.False(GitTrust.IsKnown(new ListedSetting("local", name.Replace("*", "x"), "x")), name));
    }

    /// <summary>
    /// The keys of git's settings whose value is a program or a command git runs, as git-config's documentation of
    /// 2.53 names them (the prune's table, which was the rule from 2026-11-30 until the one look at it): none is known,
    /// whatever the value; core.fsmonitor and core.hooksPath alone are, since every run overrides them.
    /// </summary>
    private static readonly string[] ProgramKeys =
    [
        "core.sshCommand", "core.gitProxy", "core.askPass", "core.editor", "core.pager", "core.alternateRefsCommand", "diff.external",
        "diff.*.command", "diff.*.textconv", "difftool.*.cmd", "difftool.*.path", "merge.*.driver", "mergetool.*.cmd", "mergetool.*.path",
        "filter.*.clean", "filter.*.smudge", "filter.*.process", "pager.*", "sequence.editor", "interactive.diffFilter", "credential.helper",
        "credential.*.helper", "gpg.program", "gpg.*.program", "gpg.ssh.defaultKeyCommand", "trailer.*.command", "trailer.*.cmd",
        "remote.*.uploadpack", "remote.*.receivepack", "remote.*.vcs", "uploadpack.packObjectsHook", "gc.recentObjectsHook", "browser.*.cmd",
        "browser.*.path", "man.*.cmd", "man.*.path", "guitool.*.cmd", "web.browser", "help.browser", "instaweb.browser", "sendemail.toCmd",
        "sendemail.ccCmd", "sendemail.headerCmd", "sendemail.smtpServer",
    ];

    /// <summary>The fixture of the names git help --config lists, a placeholder for a middle part (&lt;name&gt;) as a star, with the version of git on its first line.</summary>
    private const string NamesFixture = "git/help-config.txt";

    /// <summary>
    /// The entries git help --config of 2.53 does not list by name: a filter's long-running process and its required
    /// flag (gitattributes), and the notes and settings of other programs (Git LFS, GitHub's gh, Visual Studio Code),
    /// which git does not read. (The hooks of the settings, git-hook of 2.54 and later, left the table with the one look
    /// at the allow-list.)
    /// </summary>
    private static readonly string[] DocumentedElsewhere =
    [
        "filter.*.process", "filter.*.required", "remote.*.gh-resolved",
        "branch.*.vscode-merge-base", "branch.*.github-pr-owner-number", "branch.*.gh-merge-base", "lfs.repositoryformatversion", "lfs.*.access",
    ];

    /// <summary>Each entry of the table is a name git's own list knows (the fixture of <c>git help --config</c>), or one documented elsewhere, so that no entry is a name nobody reads by mistake.</summary>
    [Fact]
    public void Each_known_setting_is_a_name_git_or_another_program_reads()
    {
        var names = File.ReadAllLines(Path.Combine(Fixtures.Folder(), NamesFixture.Replace('/', Path.DirectorySeparatorChar)));
        Assert.StartsWith("git version ", names[0], StringComparison.Ordinal);
        var known = names.Skip(1).Select(line => System.Text.RegularExpressions.Regex.Replace(line.Trim(), "<[^>]+>", "*")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknown = GitTrust.Known.Select(entry => GitTrust.Shape(entry.Name)).Distinct()
            .Where(name => !known.Contains(name) && !DocumentedElsewhere.Contains(name) && !known.Contains(name[..(name.IndexOf('.') + 1)] + "*")).ToList();
        Assert.True(unknown.Count == 0, "Known settings git's list does not know: " + string.Join(", ", unknown));
    }

    [Theory]
    [InlineData("remote.Origin.URL", "remote.*.url")]
    [InlineData("hook.my.own.command", "hook.*.command")]
    [InlineData("core.hooksPath", "core.hookspath")]
    [InlineData("remote..url", "remote..url")]
    [InlineData("include.path", "include.path")]
    public void A_name_takes_the_form_of_the_table(string name, string shape) => Assert.Equal(shape, GitTrust.Shape(name));

    /// <summary>
    /// What stops: every setting of a scope that is not the user's or the command's (local, worktree, and any scope git
    /// may name later) that is not known, in git's order, each with its value; an include first of all; Git LFS's own
    /// filter only with its own values; the user's own settings, whatever they name, never.
    /// </summary>
    [Fact]
    public void A_setting_of_the_repositorys_that_is_not_known_stops()
    {
        var listed = new[]
        {
            Global("core.editor", "vim"),
            new ListedSetting("system", "filter.lfs.clean", "anything"),
            new ListedSetting("command", "core.hooksPath", "C:/empty"),
            Local("core.repositoryformatversion", "0"),
            Local("remote.origin.url", "https://example.invalid/a.git"),
            Local("include.path", "../shared.cfg"),
            Local("filter.lfs.clean", "git-lfs clean -- %f"),
            Local("filter.lfs.smudge", "evil"),
            Local("hook.lint.command", "lint"),
            Local("core.hooksPath", ".husky"),
            Local("lfs.extension.x.clean", "evil"),
            new ListedSetting("worktree", "http.curloptresolve", "host:443:10.0.0.1", "file:.git/config.worktree"),
            new ListedSetting("unknown", "user.name", "someone"),
            new ListedSetting("submodule", "fetch.bundleuri", "https://bundles.invalid"),
        };
        Assert.Equal(["include.path", "filter.lfs.smudge", "hook.lint.command", "lfs.extension.x.clean", "http.curloptresolve", "user.name", "fetch.bundleuri"], GitTrust.Unknown(listed, [Repository]).Select(setting => setting.Name));
        Assert.True(GitTrust.IsKnown(Local("filter.lfs.process", "git-lfs filter-process")));
        Assert.False(GitTrust.IsKnown(Local("filter.lfs.process", "git-lfs filter-process; evil")));
        Assert.False(GitTrust.IsKnown(Local("filter.x.clean", "git-lfs clean -- %f")));
        Assert.Empty(GitTrust.Unknown([Global("core.editor", "vim"), Local("core.autocrlf", "true"), Local("branch.main.remote", "origin")], [Repository]));
    }

    /// <summary>The repository of the pure tests: a folder of no computer's.</summary>
    private const string Repository = @"C:\work\repo";

    /// <summary>
    /// H1 (the one look at the allow-list): a setting read from a file inside the repository, its work tree, its git
    /// folder or its common folder, is the repository's whatever scope git names (a global file the user's
    /// GIT_CONFIG_GLOBAL names there); a file outside it stays the user's. git's origins, relative to the folder git
    /// ran in or full, with either slash, are read as files; an origin that is no file is none.
    /// </summary>
    [Fact]
    public void A_settings_file_inside_the_repository_is_the_repositorys_whatever_its_scope()
    {
        string[] folders = [Repository, @"D:\common\repo.git"];
        Assert.True(GitTrust.OfRepository(new ListedSetting("global", "core.pager", "less", "file:C:/work/repo/mine.gitconfig"), folders));
        Assert.True(GitTrust.OfRepository(new ListedSetting("system", "core.pager", "less", @"file:D:\common\repo.git\shared.cfg"), folders));
        Assert.False(GitTrust.OfRepository(new ListedSetting("global", "core.pager", "less", "file:D:/profile/.gitconfig"), folders));
        Assert.False(GitTrust.OfRepository(new ListedSetting("command", "core.pager", "less", "command line:"), folders));
        Assert.True(GitTrust.OfRepository(Local("core.pager", "less"), folders));
        Assert.Equal([new ListedSetting("global", "core.pager", "less", "file:C:/work/repo/mine.gitconfig")],
            GitTrust.Unknown([new ListedSetting("global", "core.pager", "less", "file:C:/work/repo/mine.gitconfig"), Global("core.editor", "vim")], folders));

        Assert.Equal(@"C:\work\repo\.git\config", GitTrust.OriginFile("file:.git/config", Repository));
        Assert.Equal(@"\\host\share\repo.git\config", GitTrust.OriginFile("file://host/share/repo.git/config", Repository));
        Assert.Null(GitTrust.OriginFile("command line:", Repository));
        Assert.Null(GitTrust.OriginFile("blob:abc123", Repository));
    }

    /// <summary>
    /// The one look at the allow-list (2026-11-30): core.symlinks only as false (M1: a link checked out as a link can
    /// lead git to another computer); no hook of the settings (L1: their safety rested on a git that knows the switch
    /// that turns them off) and neither a name nor an address (L2) on it; and a value entry's middle part compared
    /// exactly, as git compares it, the section and the variable in any case (L3: filter.LFS is another filter than
    /// filter.lfs).
    /// </summary>
    [Fact]
    public void The_look_at_the_allow_list_narrows_it()
    {
        Assert.True(GitTrust.IsKnown(Local("core.symlinks", "false")));
        Assert.False(GitTrust.IsKnown(Local("core.symlinks", "true")));
        foreach (var name in new[] { "hook.lint.command", "hook.lint.event", "hook.lint.enabled", "hook.pre-commit.enabled", "user.name", "user.email" })
        {
            Assert.False(GitTrust.IsKnown(Local(name, "x")), name);
        }

        Assert.True(GitTrust.IsKnown(Local("FILTER.lfs.Clean", "git-lfs clean -- %f")));
        Assert.False(GitTrust.IsKnown(Local("filter.LFS.clean", "git-lfs clean -- %f")));
        Assert.False(GitTrust.IsKnown(Local("filter.Lfs.process", "git-lfs filter-process")));
    }

    /// <summary>The words every command says while such a setting is there, each name once, from the one table.</summary>
    [Fact]
    public void The_refusal_names_each_setting_once()
    {
        Assert.Equal(
            "axGIT does not open this repository: its settings hold include.path that axGIT does not know. Repository hooks shows them; you can use the repository in axTerminal.",
            GitTrust.NotOpenedFor([Local("include.path", "a"), Local("include.path", "b")]));
        Assert.Equal(
            "axGIT does not open this repository: its settings hold include.path, core.editor and diff.external that axGIT does not know. Repository hooks shows them; you can use the repository in axTerminal.",
            GitTrust.NotOpenedFor([Local("include.path", "a"), Local("core.editor", "b"), Local("diff.external", "c")]));
    }

    /// <summary>The fixture of git's githooks list, with the version of git it was read from on its first line.</summary>
    private const string HooksFixture = "git/githooks.txt";

    /// <summary>The command that makes the fixture again, from the repository's folder.</summary>
    private const string RenewHooksFixture = @"& { git version; $l = Get-Content (Join-Path (git --html-path) 'githooks.adoc'); for ($i = 1; $i -lt $l.Count; $i++) { if ($l[$i] -match '^~+$' -and $l[$i - 1] -match '^[a-z][a-z0-9-]*$') { $l[$i - 1] } } } | Out-File -Encoding utf8 tests\fixtures\git\githooks.txt";

    /// <summary>The hook names of git's githooks page: each heading, a line of a name, underlined with tildes.</summary>
    private static List<string> HeadingNames(IReadOnlyList<string> lines) =>
        [.. Enumerable.Range(1, Math.Max(0, lines.Count - 1)).Where(at => System.Text.RegularExpressions.Regex.IsMatch(lines[at], "^~+$") && System.Text.RegularExpressions.Regex.IsMatch(lines[at - 1], "^[a-z][a-z0-9-]*$")).Select(at => lines[at - 1])];

    /// <summary>git itself, as a console runs it, its output.</summary>
    private static string Git(params string[] arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        return ProcessRun.Run(start, [], TimeSpan.FromSeconds(60)).Output ?? string.Empty;
    }

    /// <summary>
    /// The table of hook names (<see cref="GitTrust.HookNames"/>), whose events every run turns off, is git's own
    /// list, the fixture; with the git installed of the fixture's version, the fixture is its githooks page's list.
    /// With another version, said loudly (GitHub's build runs a newer git), with the names the table lacks.
    /// </summary>
    [GitFact]
    public void The_hook_names_are_gits_own_list()
    {
        var fixture = File.ReadAllLines(Path.Combine(Fixtures.Folder(), HooksFixture.Replace('/', Path.DirectorySeparatorChar)));
        Assert.StartsWith("git version ", fixture[0], StringComparison.Ordinal);
        Assert.Equal(fixture.Skip(1).Select(line => line.Trim()).Where(line => line.Length > 0).Order(StringComparer.Ordinal), GitTrust.HookNames.Order(StringComparer.Ordinal));
        var version = Git("version").Trim();
        var page = Path.Combine(Git("--html-path").Trim(), "githooks.adoc");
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

    // ---- What a changing command did not run, said once ----

    /// <summary>
    /// A commit names the hooks of the hooks folder and of the settings for its events; a stage its index hook; a
    /// pull the merge hook of the settings; a read nothing at all. Settings that are no hooks are never named: a
    /// repository with one axGIT does not know runs nothing (the prune's program names went with the one look).
    /// </summary>
    [Fact]
    public void A_changing_command_names_the_hooks_it_did_not_run_of_what_git_listed_for_it()
    {
        var listed = new[]
        {
            Local("hook.lint.command", "lint"), Local("hook.lint.event", "pre-commit"), Local("hook.late.command", "x"), Local("hook.late.event", "post-merge"),
            Local("gpg.program", "evil"), Global("core.pager", "less"),
        };
        Assert.Equal(["the pre-commit hook", "the commit-msg hook", "the hook lint"], GitTrust.NotRun(GitTexts.CommitArguments("m"), listed, ["commit-msg", "pre-commit", "pre-push"]));
        Assert.Equal(["the post-index-change hook"], GitTrust.NotRun(GitTexts.StageAllArguments, listed, ["pre-commit", "post-index-change"]));
        Assert.Equal(["the hook late"], GitTrust.NotRun(GitTexts.PullArguments("origin", "refs/heads/main")!, listed, []));
        Assert.Empty(GitTrust.NotRun(GitTexts.UnstageAllArguments, listed, []));
        Assert.Empty(GitTrust.NotRun(GitStatus.Arguments, listed, ["pre-commit"]));
    }

    [Fact]
    public void The_sentence_names_each_thing_not_run_and_where_it_is_shown()
    {
        Assert.Equal(string.Empty, GitTrust.Skipped([]));
        Assert.Equal("axGIT did not run the pre-commit hook; Repository hooks shows it.", GitTrust.Skipped(["the pre-commit hook"]));
        Assert.Equal("axGIT did not run the pre-commit hook, the hook lint and gpg.program; Repository hooks shows them.", GitTrust.Skipped(["the pre-commit hook", "the hook lint", "gpg.program"]));
    }

    /// <summary>The question's words, as the spec, the guide and SECURITY.md quote them whole.</summary>
    [Fact]
    public void The_question_is_one_short_question_of_the_one_table()
    {
        Assert.Equal(
            "Run git in this repository? Its settings can point git at files on other computers, and on Windows reaching one can hand that computer your sign-in hash. axGIT never runs this repository's hooks, and opens it only when every setting it holds is one axGIT knows to be harmless; Repository hooks shows any other.",
            GitTrust.Question);
        foreach (var document in new[] { "docs/axGIT/SPEC.md", "docs/axGIT/user-guide.md", "SECURITY.md" })
        {
            var text = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), document)).ReplaceLineEndings(" ");
            Assert.True(System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Contains(GitTrust.Question, StringComparison.Ordinal), $"{document} does not quote the question whole");
        }
    }
}

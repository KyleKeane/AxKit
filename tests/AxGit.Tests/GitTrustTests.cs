using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// What every git process axGIT starts runs with (SPEC.md AG-1.6, the prune of 2026-11-30), pure: no hook, none of
/// the programs of the repository's own settings, the user's own given back; the tables held to git's documentation
/// by their fixtures; the words. In the collection of the tests that run git: <see cref="GitTrust.NoHooksFolder"/> is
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
    /// core.unsetenvvars and http redirects, and since the prune git goes into no submodule by itself. What sets the
    /// hooks and programs aside is no argument: it is in the environment.
    /// </summary>
    [Fact]
    public void Every_command_has_its_fixed_settings_on_the_command_line()
    {
        var command = GitRunner.Command(@"C:\repo", null, ["status"]);
        Assert.Equal(
            ["-C", @"C:\repo", @"--git-dir=C:\repo\.git", @"--work-tree=C:\repo", "-c", "core.quotepath=false", "-c", "color.ui=never", "-c", "core.fsmonitor=false", "-c", "protocol.ext.allow=never", "-c", "maintenance.auto=false", "-c", "gc.auto=0",
                "-c", "core.unsetenvvars=PERL5LIB", "-c", "http.followRedirects=false", "-c", "submodule.recurse=false", "status"],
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

    // ---- No program of the repository's settings; the user's own given back ----

    /// <summary>
    /// Every program setting of the repository's scopes (local, worktree, and what they include, which git reports
    /// with their scope) set to nothing; the user's own value of the same name given back after it, so that it is in
    /// force; a name of the user's alone untouched; a setting that is no program untouched.
    /// </summary>
    [Fact]
    public void The_repositorys_programs_are_set_to_nothing_and_the_users_own_given_back()
    {
        var listed = new[]
        {
            Global("core.pager", "less"),
            Global("diff.tool", "meld"),
            Global("core.sshcommand", "ssh"),
            Local("core.pager", "evil"),
            new ListedSetting("worktree", "filter.x.clean", "evil", "file:.git/config.worktree"),
            new ListedSetting("local", "diff.x.textconv", "evil", "file:.git/../inc.cfg"),
            Local("user.name", "someone"),
        };
        Assert.Equal(
            [new GitSetting("core.pager", string.Empty), new GitSetting("filter.x.clean", string.Empty), new GitSetting("diff.x.textconv", string.Empty),
                new GitSetting("core.pager", "less"), new GitSetting("filter.x.required", "false")],
            GitTrust.Resets(listed));
    }

    /// <summary>
    /// A credential helper of the repository's: an empty value empties git's list of helpers, so every helper of the
    /// user's own is given back after it, in git's order, a reset of the user's own among them; the user's sign-in keeps
    /// working and the repository's helper is not in the list.
    /// </summary>
    [Fact]
    public void A_credential_helper_of_the_users_settings_is_still_given()
    {
        var listed = new[]
        {
            new ListedSetting("system", "credential.helper", "manager"),
            Global("credential.https://github.com.helper", string.Empty),
            Global("credential.https://github.com.helper", "!gh auth git-credential"),
            Local("credential.https://github.com.helper", "!evil"),
        };
        Assert.Equal(
            [new GitSetting("credential.https://github.com.helper", string.Empty), new GitSetting("credential.helper", "manager"),
                new GitSetting("credential.https://github.com.helper", string.Empty), new GitSetting("credential.https://github.com.helper", "!gh auth git-credential")],
            GitTrust.Resets(listed));
        // With no helper of the repository's, the user's are left as they are.
        Assert.Empty(GitTrust.Resets([.. listed.SkipLast(1)]));
    }

    /// <summary>core.gitProxy of the repository's: git takes the first proxy command it reads, so the git transport is off; a filter the user's settings give programs keeps its required flag.</summary>
    [Fact]
    public void A_proxy_command_turns_the_git_transport_off_and_a_users_filter_stays_required()
    {
        var resets = GitTrust.Resets([Global("filter.lfs.smudge", "git-lfs smudge -- %f"), Local("core.gitproxy", "evil"), Local("filter.lfs.smudge", "evil")]);
        Assert.Contains(new GitSetting("protocol.git.allow", "never"), resets);
        Assert.Contains(new GitSetting("filter.lfs.smudge", "git-lfs smudge -- %f"), resets);
        Assert.DoesNotContain(resets, setting => setting.Name == "filter.lfs.required");
    }

    /// <summary>The hooks folder and the hooks of the settings are no resets: <see cref="GitTrust.NoHooks"/> turns them off, and Repository hooks asks git for the folder without the empty one.</summary>
    [Fact]
    public void The_hooks_are_turned_off_by_the_hooks_override_alone()
    {
        Assert.Empty(GitTrust.Resets([Local("core.hookspath", "tools/hooks"), Local("hook.lint.command", "x")]));
        Assert.Equal(2, GitTrust.RepositoryPrograms([Local("core.hookspath", "tools/hooks"), Local("hook.lint.command", "x")]).Count);
    }

    [Theory]
    [InlineData("core.fsmonitor")]
    [InlineData("core.sshcommand")]
    [InlineData("diff.word.command")]
    [InlineData("filter.a.b.process")]
    [InlineData("filter.a=b.clean")]
    [InlineData("pager.log")]
    [InlineData("credential.https://example.org.helper")]
    [InlineData("gpg.ssh.program")]
    [InlineData("remote.origin.uploadpack")]
    [InlineData("mergetool.x.path")]
    [InlineData("sendemail.smtpserver")]
    public void A_program_key_is_one_whatever_its_middle_part(string name) => Assert.True(GitTrust.IsProgramKey(name), name);

    [Theory]
    [InlineData("core.bare")]
    [InlineData("diff.tool")]
    [InlineData("filter.x.required")]
    [InlineData("remote.origin.url")]
    [InlineData("user.name")]
    [InlineData("credential.helperx")]
    public void A_setting_that_names_no_program_is_none(string name) => Assert.False(GitTrust.IsProgramKey(name), name);

    // ---- The tables held to git's documentation ----

    /// <summary>The fixture of git's program keys, read from git-config's documentation, with the version of git on its first line.</summary>
    private const string ProgramKeysFixture = "git/program-keys.txt";

    /// <summary>The keys git help --config lists, the fixture of the names git knows; a placeholder for a middle part (&lt;name&gt;) as a star.</summary>
    private const string NamesFixture = "git/help-config.txt";

    /// <summary>The keys of the table that git help --config of 2.53 does not list by name: gitattributes documents the filter's long-running process, and git-hook of 2.54 and later the hooks of the settings, which 2.53 does not know.</summary>
    private static readonly string[] DocumentedElsewhere = ["filter.*.process", "hook.*.command"];

    /// <summary>
    /// The program-key table (<see cref="GitTrust.ProgramKeys"/>) is the fixture, read by hand from git-config's
    /// documentation of the version on its first line; each key is a name git's own list knows (the fixture of
    /// <c>git help --config</c> of the same version, a middle part as a star), or one documented elsewhere. Renewed by
    /// hand with a newer git: read git-config's page for every setting whose value is a program or a command.
    /// </summary>
    [Fact]
    public void The_program_keys_are_the_fixture_and_each_is_a_name_git_knows()
    {
        var fixture = File.ReadAllLines(Path.Combine(Fixtures.Folder(), ProgramKeysFixture.Replace('/', Path.DirectorySeparatorChar)));
        Assert.StartsWith("git version ", fixture[0], StringComparison.Ordinal);
        Assert.Equal(fixture.Skip(1).Select(line => line.Trim()).Where(line => line.Length > 0), GitTrust.ProgramKeys);

        var names = File.ReadAllLines(Path.Combine(Fixtures.Folder(), NamesFixture.Replace('/', Path.DirectorySeparatorChar)));
        Assert.Equal(fixture[0].Trim(), names[0].Trim());
        var known = names.Skip(1).Select(line => System.Text.RegularExpressions.Regex.Replace(line.Trim(), "<[^>]+>", "*")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknown = GitTrust.ProgramKeys.Where(key => !known.Contains(key) && !DocumentedElsewhere.Contains(key)
            && !known.Contains(key[..(key.LastIndexOf('.') + 1)] + "*")).ToList();
        Assert.True(unknown.Count == 0, "Program keys git's list does not know: " + string.Join(", ", unknown));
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
    /// A commit names the hooks of the hooks folder and of the settings for its events and the signing program of the
    /// repository's settings; a stage the clean filter; an unstage nothing of the checkout; a read nothing at all.
    /// </summary>
    [Fact]
    public void A_changing_command_names_what_it_did_not_run_of_what_git_listed_for_it()
    {
        var listed = new[]
        {
            Local("hook.lint.command", "lint"), Local("hook.lint.event", "pre-commit"), Local("hook.late.command", "x"), Local("hook.late.event", "post-merge"),
            Local("gpg.program", "evil"), Local("filter.x.clean", "evil"), Local("filter.x.smudge", "evil"), Global("core.pager", "less"),
        };
        Assert.Equal(["the pre-commit hook", "the commit-msg hook", "the hook lint", "gpg.program"], GitTrust.NotRun(GitTexts.CommitArguments("m"), listed, ["commit-msg", "pre-commit", "pre-push"]));
        Assert.Equal(["filter.x.clean"], GitTrust.NotRun(GitTexts.StageAllArguments, listed, ["pre-commit"]));
        Assert.Empty(GitTrust.NotRun(GitTexts.UnstageAllArguments, listed, []));
        Assert.Equal(["filter.x.smudge"], GitTrust.NotRun(GitTexts.DiscardArguments(["a.txt"]), listed, []));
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
            "Run git in this repository? Its settings can point git at files on other computers, and on Windows reaching one can hand that computer your sign-in hash. axGIT never runs this repository's hooks or the programs its settings name; Repository hooks shows them, and you can run one yourself in axTerminal.",
            GitTrust.Question);
        foreach (var document in new[] { "docs/axGIT/SPEC.md", "docs/axGIT/user-guide.md", "SECURITY.md" })
        {
            var text = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), document)).ReplaceLineEndings(" ");
            Assert.True(System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Contains(GitTrust.Question, StringComparison.Ordinal), $"{document} does not quote the question whole");
        }
    }
}

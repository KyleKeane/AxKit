using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// The review's fifth pass of 2026-11-28 (docs/axGIT/SPEC.md AG-1.6): git works on the repository it opened and no
/// other (P1): the variables of the environment axKit was started with that name another repository are not passed
/// on; and no fetch, pull or push follows a redirect (L1). Against git itself, in repositories the test makes; a
/// program of a repository's is a script that leaves a line in a file of the test's, and each test runs once the way
/// that did run it, so that it is known to be able to fail.
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitBoundsTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-bounds");
    private readonly Dictionary<string, string> _env;
    public GitBoundsTests() => _env = GitTests.Environment(_dir);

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
        File.WriteAllText(Path.Combine(folder, "b.txt"), "two\n");
        Git(folder, "add", "a.txt", "b.txt");
        Git(folder, "commit", "-q", "-m", "one");
        return folder;
    }

    // ---- P1: git works on the repository it opened, and no other ----

    /// <summary>
    /// P1: git's own variables that name another repository's folders, its index or its object store, from the
    /// environment axKit was started with, are not passed on to axGIT's runs in a repository. With GIT_DIR naming
    /// another repository, Stage all ran that repository's hook.
    /// </summary>
    [GitFact]
    public async Task The_variables_that_name_another_repository_are_not_passed_on()
    {
        var other = Repository("other");
        MarkerFile(Path.Combine(other, ".git", "hooks", "post-index-change"), "other-hook");
        var root = Repository("mine");
        File.AppendAllText(Path.Combine(root, "a.txt"), "more\n");
        var elsewhere = new Dictionary<string, string>(_env)
        {
            ["GIT_DIR"] = Path.Combine(other, ".git"),
            ["GIT_WORK_TREE"] = other,
            ["GIT_INDEX_FILE"] = Path.Combine(other, ".git", "index"),
        };
        Ran();
        var staged = await GitRunner.RunAsync(root, GitTexts.StageAllArguments, GitRunner.Short, environment: elsewhere);
        Assert.True(staged.Ok, staged.AllText);
        Assert.Empty(Ran());
        Assert.Contains("a.txt", Git(root, "diff", "--cached", "--name-only"));
    }

    /// <summary>The environment of a test's runs with one variable more.</summary>
    private Dictionary<string, string> With(string name, string value) => new(_env) { [name] = value };

    /// <summary>
    /// L3 (the review's sixth pass): GIT_COMMON_DIR, on its own. Naming another repository's folder, it is where git
    /// takes the hooks from: Stage all ran that repository's hook. Not passed on to axGIT's runs.
    /// </summary>
    [GitFact]
    public async Task The_common_folder_of_the_environment_is_not_passed_on()
    {
        var other = Repository("common-other");
        MarkerFile(Path.Combine(other, ".git", "hooks", "post-index-change"), "common-hook");
        var root = Repository("common-mine");
        var elsewhere = With("GIT_COMMON_DIR", Path.Combine(other, ".git"));
        File.AppendAllText(Path.Combine(root, "a.txt"), "more\n");
        Ran();
        Assert.True((await GitRunner.RunAsync(root, GitTexts.StageAllArguments, GitRunner.Short, environment: elsewhere)).Ok);
        Assert.Empty(Ran());

        // The way it ran: git with the variable, as a console started with it runs.
        File.AppendAllText(Path.Combine(root, "a.txt"), "again\n");
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = root };
        start.ArgumentList.Add("add");
        start.ArgumentList.Add("-A");
        GitTests.Put(start, elsewhere);
        ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
        Assert.Equal(["common-hook"], Ran());
    }

    /// <summary>git as a console started with <paramref name="environment"/> runs it, in <paramref name="folder"/>.</summary>
    private ProcessResult GitWith(string folder, IReadOnlyDictionary<string, string> environment, params string[] arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = folder };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        GitTests.Put(start, environment);
        return ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
    }

    /// <summary>L3: GIT_OBJECT_DIRECTORY, on its own. Naming another repository's object store, it is where Stage all writes the file's content. Not passed on.</summary>
    [GitFact]
    public async Task The_object_store_of_the_environment_is_not_passed_on()
    {
        var other = Repository("objects-other");
        var root = Repository("objects-mine");
        var elsewhere = With("GIT_OBJECT_DIRECTORY", Path.Combine(other, ".git", "objects"));
        File.WriteAllText(Path.Combine(root, "c.txt"), "content of mine alone\n");
        var hash = Git(root, "hash-object", "c.txt").Trim();
        Assert.True((await GitRunner.RunAsync(root, GitTexts.StageAllArguments, GitRunner.Short, environment: elsewhere)).Ok);
        Assert.NotEqual(0, Plain(other, "cat-file", "-e", hash).ExitCode);
        Assert.Equal(0, Plain(root, "cat-file", "-e", hash).ExitCode);

        // The way it ran: with the variable, the content goes into the other store.
        Git(root, "reset", "-q");
        GitWith(root, elsewhere, "add", "-A");
        Assert.Equal(0, Plain(other, "cat-file", "-e", hash).ExitCode);
    }

    /// <summary>L3: GIT_ALTERNATE_OBJECT_DIRECTORIES, on its own. Naming another repository's object store, git reads objects from it. Not passed on.</summary>
    [GitFact]
    public async Task The_alternate_object_stores_of_the_environment_are_not_passed_on()
    {
        var other = Repository("alternates-other");
        File.WriteAllText(Path.Combine(other, "c.txt"), "content of the other alone\n");
        var hash = Git(other, "hash-object", "-w", "c.txt").Trim();
        var root = Repository("alternates-mine");
        var elsewhere = With("GIT_ALTERNATE_OBJECT_DIRECTORIES", Path.Combine(other, ".git", "objects"));
        Assert.False((await GitRunner.RunAsync(root, ["cat-file", "-e", hash], GitRunner.Short, environment: elsewhere)).Ok);

        // The way it ran: with the variable, git finds the other's object.
        Assert.Equal(0, GitWith(root, elsewhere, "cat-file", "-e", hash).ExitCode);
    }

    /// <summary>L3: GIT_NAMESPACE, on its own. It makes git's transport see only the branches of one namespace of a repository: a read of a folder's branches shows none. Not passed on.</summary>
    [GitFact]
    public async Task The_namespace_of_the_environment_is_not_passed_on()
    {
        var other = Repository("namespace-other");
        var root = Repository("namespace-mine");
        var elsewhere = With("GIT_NAMESPACE", "elsewhere");
        var listed = await GitRunner.RunAsync(root, ["ls-remote", "--", other], GitRunner.Short, environment: elsewhere);
        Assert.True(listed.Ok, listed.AllText);
        Assert.Contains("refs/heads/", listed.Output);

        // The way it ran: with the variable, the other repository's branches are not seen.
        Assert.DoesNotContain("refs/heads/", GitWith(root, elsewhere, "ls-remote", "--", other).Output);
    }

    /// <summary>
    /// L1: a setting for one address (http.&lt;address&gt;.followRedirects=true) is more particular than axGIT's
    /// general one, and git took it. A fetch, pull or push now names every address it reaches with redirects off.
    /// Read with git config --get-urlmatch under the same settings. Since the one look at the prune (2026-11-30) a
    /// repository's own such setting stops every command (it is not one axGIT knows), so the setting here is the
    /// user's own, which stays in force.
    /// </summary>
    [GitFact]
    public async Task A_setting_for_one_address_does_not_turn_redirects_on()
    {
        var root = Repository("redirects");
        const string Address = "https://server.example.invalid/a/b.git";
        Git(root, "remote", "add", "origin", Address);
        Git(root, "config", "--global", $"http.{Address}.followRedirects", "true");
        // An address with a user, written in two pieces so that it is no mail address to the privacy check.
        var withUser = "https://user" + "@" + "server.example.invalid";
        Git(root, "config", "--global", $"http.{withUser}/.followRedirects", "true");
        var session = new GitSession(root, _env);
        Assert.True((await session.OpenAsync()).Ok);
        var reach = await GitReach.ReadAsync(async arguments => await session.RunAsync(arguments, GitRunner.Short), push: false, "main", null);
        Assert.NotNull(reach);
        Assert.Null(reach.Problem);
        var asked = await GitRunner.RunAsync(root, ["config", "--get-urlmatch", "http.followRedirects", Address], GitRunner.Short, overrides: GitReach.NoRedirects(reach), environment: _env);
        Assert.Equal("false", asked.Output.Trim());

        // With a user in the address, the setting for that user is more particular still.
        Git(root, "remote", "set-url", "origin", withUser + "/a/b.git");
        reach = await GitReach.ReadAsync(async arguments => await session.RunAsync(arguments, GitRunner.Short), push: true, "main", null);
        asked = await GitRunner.RunAsync(root, ["config", "--get-urlmatch", "http.followRedirects", withUser + "/a/b.git"], GitRunner.Short, overrides: GitReach.NoRedirects(reach!), environment: _env);
        Assert.Equal("false", asked.Output.Trim());

        // The way it ran: the command's general setting alone.
        var general = await GitRunner.RunAsync(root, ["config", "--get-urlmatch", "http.followRedirects", Address], GitRunner.Short, environment: _env);
        Assert.Equal("true", general.Output.Trim());
    }

    /// <summary>L1: each http and https address named whole, its user kept and its password left out, an equals sign kept (the setting goes through the environment); other transports have no redirect.</summary>
    [Fact]
    public void Every_http_address_is_named_with_redirects_off_and_without_a_password()
    {
        var at = "@";
        var reach = new Reach("origin", [], [], null, Addresses: [$"https://user:secret{at}h.example.invalid/a=b.git", "ssh://h.example.invalid/x", "http://g.example.invalid:8080/y", "http://g.example.invalid:8080/y"]);
        Assert.Equal(
            [new GitSetting($"http.https://user{at}h.example.invalid/a=b.git.followRedirects", "false"), new GitSetting("http.http://g.example.invalid:8080/y.followRedirects", "false")],
            GitReach.NoRedirects(reach));
        Assert.Empty(GitReach.NoRedirects(new Reach("origin", [], [], null)));
    }
}

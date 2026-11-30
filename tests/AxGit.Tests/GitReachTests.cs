using System.Diagnostics;
using System.Text.RegularExpressions;
using AxGit.Core;
using AxKit.Core;
using Xunit.Abstractions;

namespace AxGit.Tests;

/// <summary>
/// Which servers a fetch, pull or push reaches, and what every run has (docs/axGIT/SPEC.md AG-5.4a; the reviews of
/// 2026-11-27 and 2026-11-28; kept from the scan's tests when the scan went, 2026-11-30), against git itself, in
/// repositories the test makes. A program the repository names is a script that writes a line into a file of the
/// test's, and the test looks whether the line is there; each also runs once the way that did run the script, so
/// that the test is known to be able to fail. The addresses are of the reserved name "invalid", and every run goes
/// through a proxy on a closed port of this computer (<see cref="GitTests.Environment"/>), so that nothing leaves
/// it even where a resolver answers for "invalid". Where git is not installed the tests are said as skipped
/// (<see cref="GitFactAttribute"/>). In one collection with the tests that put a fake in git's place, so that the
/// two never run at once.
/// </summary>
[Collection(GitProgram.Collection)]
public sealed partial class GitReachTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-reach");
    private readonly string _marks;

    /// <summary>The variables of every git run of this class's (<see cref="GitTests.Environment"/>), given per run: nothing is set for the process.</summary>
    private readonly Dictionary<string, string> _env;

    public GitReachTests()
    {
        _marks = Path.Combine(_dir.Path, "marks.log");
        _env = GitTests.Environment(_dir);
    }

    public void Dispose() => _dir.Dispose();

    /// <summary>git itself in a folder, as a console runs it, with nothing of axGIT's; fails the test when git does.</summary>
    private string Git(string folder, params string[] arguments)
    {
        var result = Plain(folder, arguments);
        Assert.True(!result.Stopped && result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Output} {result.Error}");
        return result.Output;
    }

    /// <summary>git itself in a folder, as a console runs it, whatever it answers.</summary>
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

    /// <summary>A repository with one commit, in a folder of the test's.</summary>
    private string Repository(string name)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir.Path, name)).FullName;
        Git(folder, "init", "-q");
        File.WriteAllText(Path.Combine(folder, "a.txt"), "one\n");
        File.WriteAllText(Path.Combine(folder, "b.txt"), "two\n");
        Git(folder, "add", "a.txt", "b.txt");
        Git(folder, "commit", "-q", "-m", "one");
        return folder;
    }

    // ---- The programs a repository names: scripts that leave a line ----

    /// <summary>The folder of the test with forward slashes, as a shell reads a path.</summary>
    private string Slashes => _dir.Path.Replace('\\', '/');

    /// <summary>
    /// A command for a setting that runs through the shell (a filter, a hook of the settings): it writes
    /// <paramref name="line"/> into the test's file and passes its input on, as a filter must.
    /// </summary>
    private string Marker(string line)
    {
        _dir.File("marker.sh", $"#!/bin/sh\necho \"$1\" >> \"{Slashes}/marks.log\"\ncat\n");
        return Slashes.Contains(' ') ? $"sh \"{Slashes}/marker.sh\" {line}" : $"sh {Slashes}/marker.sh {line}";
    }

    /// <summary>A program file that writes <paramref name="line"/> into the test's file: a hook, or a program git starts by its path alone.</summary>
    private string MarkerFile(string path, string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"#!/bin/sh\necho {line} >> \"{Slashes}/marks.log\"\n");
        return path.Replace('\\', '/');
    }

    /// <summary>The lines the scripts left since the last look, each once.</summary>
    private string[] Ran()
    {
        if (!File.Exists(_marks))
        {
            return [];
        }

        var lines = File.ReadAllLines(_marks).Distinct().ToArray();
        File.Delete(_marks);
        return lines;
    }

    /// <summary>A command of the window's, as a session of a trusted repository runs it.</summary>
    private Task<GitResult> AxGit(string root, IReadOnlyList<string> arguments, IReadOnlyList<GitSetting>? overrides = null) =>
        GitRunner.RunAsync(root, arguments, GitRunner.Short, overrides: overrides, environment: _env);

    /// <summary>git as a console runs it, with more variables for this run.</summary>
    private ProcessResult PlainWith(string folder, IReadOnlyDictionary<string, string> more, IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = folder };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        GitTests.Put(start, _env);
        GitTests.Put(start, more);
        return ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
    }

    // ---- What every run has, trusted or not ----

    /// <summary>
    /// The second pass, finding 2: gc.recentObjectsHook is run by git's automatic maintenance after a commit, and an
    /// empty value does not set it aside, since it is a setting with several values. Every run of axGIT's has the
    /// automatic maintenance off, in a trusted repository too. The repository is made ripe for it: loose objects over
    /// its limit, to be pruned at once.
    /// </summary>
    [GitFact]
    public async Task The_recent_objects_hook_of_automatic_maintenance_runs_nothing()
    {
        var root = Repository("maintenance");
        var blobs = Directory.CreateDirectory(Path.Combine(_dir.Path, "blobs")).FullName;
        var paths = Enumerable.Range(0, 1500).Select(number => Path.Combine(blobs, number + ".txt")).ToList();
        paths.ForEach(path => File.WriteAllText(path, "blob " + Path.GetFileName(path) + "\n"));
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = root };
        start.ArgumentList.Add("hash-object");
        start.ArgumentList.Add("-w");
        start.ArgumentList.Add("--stdin-paths");
        GitTests.Put(start, _env);
        Assert.Equal(0, ProcessRun.Run(start, paths, TimeSpan.FromSeconds(120)).ExitCode);
        Git(root, "config", "gc.recentObjectsHook", Marker("recent-objects"));
        Git(root, "config", "gc.auto", "1");
        Git(root, "config", "gc.autoPackLimit", "1");
        Git(root, "config", "gc.pruneExpire", "now");

        File.AppendAllText(Path.Combine(root, "a.txt"), "two\n");
        Assert.True((await AxGit(root, GitTexts.StageAllArguments)).Ok);
        Assert.True((await AxGit(root, GitTexts.CommitArguments("two"))).Ok);
        Assert.Empty(Ran());

        // The way it ran: git's own automatic gc in a console, in the foreground.
        Git(root, "-c", "gc.autoDetach=false", "gc", "--auto");
        Assert.Equal(["recent-objects"], Ran());
    }

    /// <summary>
    /// The second pass's finding 3: core.gitProxy. git takes the first proxy command it reads, the repository's, so
    /// an empty one given after it set nothing aside (the prune's reset turned the git transport off for it). Since
    /// the one look at the prune the repository is not opened at all: the setting is not one axGIT knows, and the
    /// fetch, through the session, is refused and starts nothing.
    /// </summary>
    [GitFact]
    public async Task A_proxy_command_of_the_repositorys_stops_every_command()
    {
        var root = Repository("proxy-command");
        Git(root, "config", "core.gitProxy", MarkerFile(Path.Combine(_dir.Path, "proxy-program"), "git-proxy"));
        Git(root, "remote", "add", "origin", "git://host.example.invalid/x.git");

        var session = new GitSession(root, _env);
        var opened = await session.OpenAsync();
        Assert.True(opened.NotRun && session.Opened, opened.AllText);
        Assert.Contains("core.gitproxy", opened.Error);
        var fetched = await session.ChangeAsync(GitTexts.FetchArguments("origin"), GitRunner.Short);
        Assert.True(fetched.NotRun);
        Assert.Empty(Ran());

        // The way it ran: the empty proxy command alone.
        await AxGit(root, GitTexts.FetchArguments("origin"), [new GitSetting("core.gitproxy", string.Empty)]);
        Assert.Equal(["git-proxy"], Ran());
    }

    // ---- M1: a legacy remotes file; T3: the fetch names its line ----

    /// <summary>
    /// M1 (tried with git 2.53): a legacy .git/remotes file with "Pull: +refs/heads/*:refs/heads/*" made the fetch
    /// with --prune delete every local branch the remote did not have. The fetch names its own line with an empty
    /// refmap, so that the file applies to nothing.
    /// </summary>
    [GitFact]
    public async Task A_fetch_obeys_no_legacy_remotes_file()
    {
        Git(_dir.Path, "init", "-q", "--bare", "m1.git");
        var root = Repository("m1");
        Git(root, "push", "-q", Path.Combine(_dir.Path, "m1.git"), "main");
        Git(root, "branch", "keep");
        File.WriteAllText(_dir.File(Path.Combine("m1", ".git", "remotes", "leg"), string.Empty), $"URL: {Slashes}/m1.git\nPull: +refs/heads/*:refs/heads/*\n");

        Git(root, "checkout", "-q", "--detach");
        Assert.True((await AxGit(root, GitTexts.FetchArguments("leg"))).Ok);
        Assert.Contains("keep", Git(root, "branch", "--list"));
        Assert.Contains("leg/main", Git(root, "branch", "-r"));

        // The way it ran: the fetch of the third pass, without its line.
        await AxGit(root, ["fetch", "--prune", "--no-recurse-submodules", "--no-all", "--upload-pack=git-upload-pack", "--", "leg"]);
        Assert.DoesNotContain("keep", Git(root, "branch", "--list"));
    }

    // ---- The server asked about is the one reached (AG-5.4a; the second pass, findings 5 and 10) ----

    /// <summary>A name under the reserved "invalid" in anything git said: where it tried to go.</summary>
    [GeneratedRegex(@"[a-z0-9-]+\.example\.invalid")]
    private static partial Regex ReservedHost();

    /// <summary>A repository on main, which follows origin's main, with three remotes on servers of their own.</summary>
    private string WithRemotes(string name)
    {
        var root = Repository(name);
        foreach (var remote in new[] { "origin", "evil", "third" })
        {
            Git(root, "remote", "add", remote, $"https://{remote}.example.invalid/a/b.git");
        }

        Git(root, "config", "branch.main.remote", "origin");
        Git(root, "config", "branch.main.merge", "refs/heads/main");
        return root;
    }

    /// <summary>
    /// A fetch, pull or push as the window makes it in a trusted repository: the status, the questions of
    /// <see cref="GitReach"/>, and, unless they gave a problem, the command with the remote they gave on its
    /// command line (a pull with the branch it follows; one that follows none is not made). Returns what was asked
    /// about and the hosts git then tried to reach, read from what it said.
    /// </summary>
    private async Task<(Reach Asked, IReadOnlyList<string> Reached, string Said)> ToServerAsync(string root, string what)
    {
        var status = GitStatus.Parse((await AxGit(root, GitStatus.Arguments)).Output);
        var asked = await GitReach.ReadAsync(async arguments => await AxGit(root, arguments), push: what == "push", status.Branch, status.Upstream);
        Assert.NotNull(asked);
        if (asked.Problem is not null)
        {
            Assert.Empty(asked.Remote);
            Assert.Empty(asked.Hosts);
            return (asked, [], string.Empty);
        }

        var arguments = what switch
        {
            "fetch" => GitTexts.FetchArguments(asked.Remote),
            "pull" => GitTexts.PullArguments(asked.Remote, asked.Merge),
            _ => GitTexts.PushArguments(asked.Remote, status.Upstream, status.Branch!),
        };
        if (arguments is null)
        {
            return (asked, [], string.Empty);
        }

        // Where git went is read from its own trace (the remote helper's command line names the address), and the
        // run ends at the proxy on a closed port of this computer: nothing leaves it.
        var result = await GitRunner.RunAsync(root, arguments, GitRunner.Short, environment: new Dictionary<string, string>(_env) { ["GIT_TRACE"] = "1" });
        Assert.False(result.Ok);
        return (asked, [.. ReservedHost().Matches(result.AllText).Select(match => match.Value).Distinct()], result.AllText);
    }

    /// <summary>What was asked about is what was reached, and it is the server expected.</summary>
    private async Task ReachesAsync(string root, string what, string host)
    {
        var (asked, reached, _) = await ToServerAsync(root, what);
        Assert.Null(asked.Problem);
        Assert.Equal([host], asked.Hosts);
        Assert.Equal([host], reached);
    }

    /// <summary>Nothing is asked about and nothing runs: git could not name the server.</summary>
    private async Task RunsNothingAsync(string root, string what)
    {
        var (asked, reached, _) = await ToServerAsync(root, what);
        Assert.NotNull(asked.Problem);
        Assert.Empty(reached);
    }

    [GitFact]
    public async Task With_nothing_odd_set_each_command_reaches_origin_alone()
    {
        var root = WithRemotes("plain-remotes");
        await ReachesAsync(root, "fetch", "origin.example.invalid");
        await ReachesAsync(root, "pull", "origin.example.invalid");
        await ReachesAsync(root, "push", "origin.example.invalid");
    }

    /// <summary>Row 1: branch.main.remote without branch.main.merge. The fetch reaches the branch's remote, which is asked about; a pull names the branch it follows (T3), and this one follows none, so nothing is pulled.</summary>
    [GitFact]
    public async Task A_branch_with_a_remote_and_no_branch_to_follow_reaches_the_server_asked_about()
    {
        var root = WithRemotes("no-merge");
        Git(root, "config", "branch.main.remote", "evil");
        Git(root, "config", "--unset", "branch.main.merge");
        await ReachesAsync(root, "fetch", "evil.example.invalid");
        var (pull, reached, _) = await ToServerAsync(root, "pull");
        Assert.Null(pull.Merge);
        Assert.Empty(reached);
        // Without an upstream a push goes to origin by name, and ties the branch to it.
        await ReachesAsync(root, "push", "origin.example.invalid");
    }

    /// <summary>Row 2: an address in place of a remote's name. git does not know such a remote, nobody was asked, and the command ran; and git's complaint held the address with its sign-in.</summary>
    [GitFact]
    public async Task An_address_in_place_of_a_remotes_name_runs_nothing_and_its_sign_in_is_not_said()
    {
        var root = WithRemotes("address");
        Git(root, "config", "branch.main.remote", "https://user:secret" + "@" + "addr.example.invalid/a.git");
        await RunsNothingAsync(root, "fetch");
        await RunsNothingAsync(root, "pull");
        var (asked, _, _) = await ToServerAsync(root, "fetch");
        Assert.Contains("addr.example.invalid", asked.Problem);
        Assert.DoesNotContain("secret", asked.Problem);

        Git(root, "config", "branch.main.remote", "origin");
        Git(root, "config", "branch.main.pushRemote", "https://addr.example.invalid/a.git");
        await RunsNothingAsync(root, "push");
    }

    /// <summary>Row 3: fetch.all. A fetch without a remote reached every remote, and one was asked about.</summary>
    [GitFact]
    public async Task With_fetch_all_set_a_fetch_reaches_the_one_remote_asked_about()
    {
        var root = WithRemotes("fetch-all");
        Git(root, "config", "fetch.all", "true");
        await ReachesAsync(root, "fetch", "origin.example.invalid");
        await ReachesAsync(root, "pull", "origin.example.invalid");
        // The way it ran: a fetch with no remote on its command line.
        Assert.Equal(3, ReservedHost().Matches((await AxGit(root, ["fetch"])).AllText).Select(match => match.Value).Distinct().Count());
    }

    /// <summary>Row 4: a remote named like an option. The question stopped at a complaint about a switch, nobody was asked, and the push ran.</summary>
    [GitFact]
    public async Task A_remote_named_like_an_option_is_asked_about_and_is_the_one_reached()
    {
        var root = WithRemotes("dash");
        Git(root, "config", "remote.-x.url", "https://dash.example.invalid/a/b.git");
        Git(root, "config", "branch.main.pushRemote", "-x");
        await ReachesAsync(root, "push", "dash.example.invalid");
        await ReachesAsync(root, "fetch", "origin.example.invalid");
    }

    /// <summary>Row 6: a detached HEAD with remote.pushDefault and push.default=matching. Origin was asked about, and git pushed every branch to the default remote.</summary>
    [GitFact]
    public async Task A_push_without_a_branch_runs_nothing()
    {
        var root = WithRemotes("detached");
        Git(root, "config", "remote.pushDefault", "evil");
        Git(root, "config", "push.default", "matching");
        await ReachesAsync(root, "push", "evil.example.invalid");
        Git(root, "checkout", "-q", "--detach");
        await RunsNothingAsync(root, "push");
        await ReachesAsync(root, "fetch", "origin.example.invalid");
    }

    /// <summary>Found while the rows were tried: a group of remotes with a remote's name. git fetches the group's remotes in place of the one named.</summary>
    [GitFact]
    public async Task A_remotes_name_that_is_a_group_of_remotes_runs_nothing()
    {
        var root = WithRemotes("group");
        Git(root, "config", "remotes.origin", "evil third");
        await RunsNothingAsync(root, "fetch");
        await RunsNothingAsync(root, "pull");
        // The way it ran: the fetch of the third pass, the remote on its command line and no line of its own.
        var hosts = ReservedHost().Matches((await AxGit(root, ["fetch", "--prune", "--no-recurse-submodules", "--no-all", "--upload-pack=git-upload-pack", "--", "origin"])).AllText).Select(match => match.Value).Distinct().Order();
        Assert.Equal(["evil.example.invalid", "third.example.invalid"], hosts);
    }

    /// <summary>A remote git does not know, and an address no server can be read from: nothing runs.</summary>
    [GitFact]
    public async Task A_remote_git_does_not_know_and_an_address_that_starts_a_program_run_nothing()
    {
        var none = Repository("no-remote");
        await RunsNothingAsync(none, "fetch");
        await RunsNothingAsync(none, "push");

        var root = WithRemotes("ext");
        Git(root, "remote", "set-url", "origin", "ext::" + MarkerFile(Path.Combine(_dir.Path, "ext-program"), "ext-transport"));
        await RunsNothingAsync(root, "fetch");
        await RunsNothingAsync(root, "push");
        Assert.Empty(Ran());
    }

    /// <summary>A branch that follows another branch of the same repository reaches no server, and its pull runs, naming that branch.</summary>
    [GitFact]
    public async Task A_branch_that_follows_a_branch_of_this_repository_asks_about_no_server()
    {
        var root = WithRemotes("here");
        Git(root, "switch", "-q", "-c", "topic", "--track", "main");
        var status = GitStatus.Parse((await AxGit(root, GitStatus.Arguments)).Output);
        var asked = await GitReach.ReadAsync(async arguments => await AxGit(root, arguments), push: false, status.Branch, status.Upstream);
        Assert.NotNull(asked);
        Assert.Null(asked.Problem);
        Assert.Equal(".", asked.Remote);
        Assert.Equal("refs/heads/main", asked.Merge);
        Assert.Empty(asked.Hosts);
        Assert.True((await AxGit(root, GitTexts.PullArguments(asked.Remote, asked.Merge)!)).Ok);
        Assert.True((await AxGit(root, GitTexts.FetchArguments(asked.Remote))).Ok);
    }

    /// <summary>
    /// Finding 10: a proxy the repository's own settings name is where the bytes go first: it is asked about and said.
    /// </summary>
    [GitFact]
    public async Task A_proxy_of_the_repositorys_own_settings_is_named()
    {
        var root = WithRemotes("proxy");
        // The repository's proxy is this computer at another address of its own, 127.0.0.2, apart from the test's own proxy at 127.0.0.1.
        Git(root, "config", "http.https://origin.example.invalid/.proxy", "http://user:secret" + "@" + "127.0.0.2:7");

        var (trusted, reached, said) = await ToServerAsync(root, "fetch");
        Assert.Equal(["origin.example.invalid"], trusted.Hosts);
        Assert.Equal(["127.0.0.2"], trusted.Proxies);
        Assert.Equal(["origin.example.invalid"], reached);
        // curl names the proxy it failed at in words that change between versions ("via 127.0.0.2", "to 127.0.0.2").
        Assert.Contains("127.0.0.2", said);

        // The user's own proxy is the user's: not named.
        Git(root, "config", "--unset", "http.https://origin.example.invalid/.proxy");
        File.AppendAllText(_env["GIT_CONFIG_GLOBAL"], "[http]\n\tproxy = http://127.0.0.1:9\n");
        var (own, _, _) = await ToServerAsync(root, "fetch");
        Assert.Empty(own.Proxies);
    }

    /// <summary>
    /// The consent before a push is for where the push goes (bundle AX-11.5): the branch's pushRemote, every pushurl
    /// of that remote, and an address as git rewrites it.
    /// </summary>
    [GitFact]
    public async Task The_servers_of_a_push_are_the_push_remotes_addresses_as_git_rewrites_them()
    {
        var root = Repository("remotes");
        Git(root, "remote", "add", "origin", "https://fetch.example.invalid/a/b.git");
        Git(root, "remote", "add", "backup", "https://old.example.invalid/a/b.git");
        Git(root, "config", "branch.main.remote", "origin");
        Git(root, "config", "branch.main.merge", "refs/heads/main");

        async Task<IReadOnlyList<string>> Hosts(bool push)
        {
            var asked = await GitReach.ReadAsync(async arguments => await AxGit(root, arguments), push, "main", "origin/main");
            Assert.Null(asked!.Problem);
            return asked.Hosts;
        }

        Assert.Equal(["fetch.example.invalid"], await Hosts(push: false));
        Assert.Equal(["fetch.example.invalid"], await Hosts(push: true));

        Git(root, "remote", "set-url", "--push", "origin", "https://push.example.invalid/a/b.git");
        Assert.Equal(["fetch.example.invalid"], await Hosts(push: false));
        Assert.Equal(["push.example.invalid"], await Hosts(push: true));

        Git(root, "config", "branch.main.pushRemote", "backup");
        Git(root, "remote", "set-url", "--add", "--push", "backup", "https://old.example.invalid/a/b.git");
        Git(root, "remote", "set-url", "--add", "--push", "backup", "https://second.example.invalid/a/b.git");
        Git(root, "config", "url.https://rewritten.example.invalid/.insteadOf", "https://old.example.invalid/");
        Assert.Equal(["rewritten.example.invalid", "second.example.invalid"], await Hosts(push: true));
        Assert.Equal(["fetch.example.invalid"], await Hosts(push: false));

        Git(root, "config", "--unset", "branch.main.pushRemote");
        Git(root, "config", "remote.pushDefault", "backup");
        Assert.Equal(["rewritten.example.invalid", "second.example.invalid"], await Hosts(push: true));
    }
}

/// <summary>The tests that run git through <see cref="GitRunner"/>, whose program is one setting for the whole process: one at a time.</summary>
public static class GitProgram
{
    public const string Collection = "the git program";
}

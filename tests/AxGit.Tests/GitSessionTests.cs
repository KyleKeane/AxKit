using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using AxGit.Core;
using AxKit.Core;
using Xunit.Abstractions;

namespace AxGit.Tests;

/// <summary>
/// The session's rules (docs/axGIT/SPEC.md AG-1.6, the prune of 2026-11-30 and the one look at it), against git
/// itself, in repositories the test makes: before the user's answer no git runs; after it, every git process runs no
/// hook, and none runs at all while a setting of the repository's own is one axGIT does not know, as git itself
/// lists them. A repository's program is a script that writes a
/// line into a file of the test's, and each test runs once the way that did run the script, so that it is known to be
/// able to fail. Nothing leaves this computer: the addresses are folders of the test's or under "invalid", and every
/// connection goes through a proxy on a closed port (<see cref="GitTests.Environment"/>). Said as skipped where git is
/// not installed. Every link and case flag a test makes is taken away before it ends.
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitSessionTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-session");
    private readonly Dictionary<string, string> _env;
    private readonly ITestOutputHelper _output;

    /// <summary>The links the tests made, taken away at the end, before the folder.</summary>
    private readonly List<string> _links = [];

    /// <summary>The folders the tests made case-sensitive, made case-insensitive again at the end.</summary>
    private readonly List<string> _caseFlags = [];

    public GitSessionTests(ITestOutputHelper output)
    {
        _output = output;
        _env = GitTests.Environment(_dir);
    }

    public void Dispose()
    {
        foreach (var link in _links)
        {
            try
            {
                if (Directory.Exists(link))
                {
                    Directory.Delete(link);
                }
                else
                {
                    File.Delete(link);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _output.WriteLine("A link was not taken away: " + link);
            }
        }

        foreach (var folder in _caseFlags)
        {
            Run("fsutil", "file", "setCaseSensitiveInfo", folder, "disable");
        }

        _dir.Dispose();
    }

    // ---- git as a console runs it, and the marks ----

    private ProcessResult Plain(string folder, IReadOnlyDictionary<string, string>? more, params string[] arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = folder };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        GitTests.Put(start, _env);
        if (more is not null)
        {
            GitTests.Put(start, more);
        }

        return ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
    }

    private string Git(string folder, params string[] arguments)
    {
        var result = Plain(folder, null, arguments);
        Assert.True(!result.Stopped && result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Output} {result.Error}");
        return result.Output;
    }

    /// <summary>A program of Windows' own, its exit code; nothing it prints is kept.</summary>
    private static int Run(string file, params string[] arguments)
    {
        var start = new ProcessStartInfo(file) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>A junction at <paramref name="link"/> to <paramref name="target"/>, taken away at the end.</summary>
    private void Junction(string link, string target)
    {
        Assert.Equal(0, Run("cmd.exe", "/c", "mklink", "/J", link, target));
        _links.Add(link);
    }

    /// <summary>The file a test's marks go into, one per repository, so that runs side by side keep theirs apart.</summary>
    private string MarksOf(string root) => Path.Combine(_dir.Path, Path.GetFileName(root) + ".marks");

    /// <summary>A command that writes <paramref name="line"/> into <paramref name="marks"/> and passes its input on, as a filter must.</summary>
    private string Marker(string marks, string line)
    {
        var script = _dir.File("marker.sh", "#!/bin/sh\necho \"$1\" >> \"$2\"\ncat\n");
        return $"sh \"{script.Replace('\\', '/')}\" {line} \"{marks.Replace('\\', '/')}\"";
    }

    /// <summary>A program file that writes <paramref name="line"/> into <paramref name="marks"/>: a hook.</summary>
    private static void MarkerFile(string path, string marks, string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"#!/bin/sh\necho {line} >> \"{marks.Replace('\\', '/')}\"\nexit 0\n");
    }

    /// <summary>Every hook a command of axGIT's could run, each a marker, in <paramref name="folder"/>.</summary>
    private static void MarkerHooks(string folder, string marks, string line)
    {
        foreach (var hook in new[] { "pre-commit", "prepare-commit-msg", "commit-msg", "post-commit", "post-checkout", "post-merge", "post-index-change", "reference-transaction", "pre-push" })
        {
            MarkerFile(Path.Combine(folder, hook), marks, $"{line}-{hook}");
        }
    }

    /// <summary>The lines left in a marks file since the last look, each once.</summary>
    private static string[] Ran(string marks)
    {
        if (!File.Exists(marks))
        {
            return [];
        }

        var lines = File.ReadAllLines(marks).Distinct().ToArray();
        File.Delete(marks);
        return lines;
    }

    /// <summary>A repository with two commits, a.txt and b.txt, every file through the filter, diff and merge driver x (or <paramref name="driver"/>).</summary>
    private string Origin(string name, string driver = "x")
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir.Path, name)).FullName;
        Git(folder, "init", "-q");
        File.WriteAllText(Path.Combine(folder, ".gitattributes"), $"*.txt filter={driver} diff={driver} merge={driver}\n");
        File.WriteAllText(Path.Combine(folder, "a.txt"), "one\n");
        File.WriteAllText(Path.Combine(folder, "b.txt"), "two\n");
        Git(folder, "add", ".");
        Git(folder, "commit", "-q", "-m", "one");
        File.AppendAllText(Path.Combine(folder, "a.txt"), "more\n");
        Git(folder, "commit", "-q", "-a", "-m", "two");
        return folder;
    }

    /// <summary>A session on <paramref name="root"/> after the user's answer: git has opened it.</summary>
    private async Task<GitSession> OpenedAsync(string root)
    {
        var session = new GitSession(root, _env);
        var opened = await session.OpenAsync();
        Assert.True(opened.Ok && session.Opened, $"{root}: {opened.AllText}");
        return session;
    }

    // ---- Before the answer ----

    /// <summary>
    /// Before the user's answer no git runs and nothing of the repository is read but whether a folder holds a .git:
    /// a repository with a marker in every hook and every program setting, and an include naming a file on a share
    /// (this computer's own, //localhost/C$), whose settings would set the hooks folder to more markers. Every command
    /// axGIT has, Repository hooks among them, is refused with the reason and starts no git process; the root is found
    /// and the .git's identity read without one. After the answer git reads the include, whose file lies on another
    /// computer, so the repository is not opened (the one look at the allow-list), and every command is refused; no
    /// marker runs.
    /// </summary>
    [GitFact]
    public async Task Before_the_answer_nothing_runs_and_nothing_but_the_folder_is_read()
    {
        var root = Origin("unanswered");
        var marks = MarksOf(root);
        MarkerHooks(Path.Combine(root, ".git", "hooks"), marks, "hook");
        Git(root, "config", "filter.x.clean", Marker(marks, "clean"));
        Git(root, "config", "filter.x.smudge", Marker(marks, "smudge"));
        Git(root, "config", "diff.x.textconv", Marker(marks, "textconv"));
        var far = Directory.CreateDirectory(Path.Combine(_dir.Path, "far")).FullName;
        MarkerHooks(Path.Combine(far, "hooks"), marks, "far");
        File.WriteAllText(Path.Combine(far, "inc.cfg"), $"[core]\n\thooksPath = {Path.Combine(far, "hooks").Replace('\\', '/')}\n");
        Git(root, "config", "include.path", "//localhost/" + far[0] + "$" + far[2..].Replace('\\', '/') + "/inc.cfg");
        Ran(marks);

        Assert.Equal(root, GitSession.RootOf(Path.Combine(root, "a.txt")));
        Assert.Null(GitSession.RootOf(Path.Combine(root, ".git", "hooks")));
        Assert.NotNull(GitSession.IdentityOf(root));
        var session = new GitSession(root, _env) { Record = [] };
        var results = await GitTests.EveryCommandAsync(root, "origin", (arguments, change) => change ? session.ChangeAsync(arguments, GitRunner.Short) : session.RunAsync(arguments, GitRunner.Short));
        Assert.All(results, one => Assert.True(one.Result.NotRun && one.Result.Error == GitSession.NotOpened, string.Join(' ', one.Arguments)));
        Assert.True((await session.HooksAsync()).Failed is { NotRun: true });
        Assert.Null(await session.LfsPushRefusedAsync());
        Assert.Empty(session.Record);
        Assert.Empty(Ran(marks));

        // After the answer: git reads the include, whose file lies on the share, so the repository is not opened (the one
        // look at the allow-list, H2), and every command is refused; where the share cannot be reached git reads no
        // include file, and git opens it, refused for the include itself with the opening's words. No marker either way.
        var opened = await session.OpenAsync();
        var away = ThroughShare(far) is not null;
        Assert.True(opened.NotRun && session.Opened != away, opened.AllText);
        Assert.Contains(away ? GitTrust.OnAnotherComputer : "include.path", opened.Error);
        Git(root, "remote", "add", "origin", Path.Combine(_dir.Path, "unanswered-remote.git"));
        Git(_dir.Path, "init", "-q", "--bare", "unanswered-remote.git");
        Git(root, "push", "-q", "origin", "main");
        Git(root, "branch", "--set-upstream-to=origin/main");
        Ran(marks);
        results = await GitTests.EveryCommandAsync(root, "origin", (arguments, change) => change ? session.ChangeAsync(arguments, GitRunner.Short) : session.RunAsync(arguments, GitRunner.Short));
        Assert.All(results, one => Assert.True(one.Result.NotRun && one.Result.Error == (away ? GitSession.NotOpened : opened.Error), string.Join(' ', one.Arguments)));
        Assert.NotEmpty(session.Record);
        Assert.Empty(Ran(marks));

        // The way it ran: a stage and a commit as a console makes them.
        File.AppendAllText(Path.Combine(root, "a.txt"), "again\n");
        Plain(root, null, "add", "-A");
        Plain(root, null, "commit", "-q", "-m", "plain");
        Assert.Contains("clean", Ran(marks));
    }

    // ---- The class: every hook and every setting axGIT overrides, every command ----

    /// <summary>
    /// The class test (SPEC.md AG-1.6): a clone with a submodule and a remote of its own whose settings are all of
    /// the known ones (<see cref="GitTrust.Known"/>), the ones every run overrides set to markers: its hooks folder in
    /// its work tree full of markers, a hook of the settings, a file monitor in the work tree's own settings file, its
    /// own core.unsetenvvars clearing the variables axGIT's settings travel in, and the submodule with settings of its
    /// own (filters, a file monitor, hooks) that no question of the clone's lists. Every command axGIT has, through the
    /// session as the window calls it. No mark comes, and every git process the session started carries the empty
    /// hooks folder and every event off (the hooks folder's question alone asks git without the empty folder). The
    /// half that shows the test can fail: the same commands with nothing set aside leave marks.
    /// </summary>
    [GitFact]
    public async Task Every_git_process_runs_no_hook_and_nothing_axgit_overrides()
    {
        var origin = Origin("class-origin");
        var library = Origin("class-library", driver: "sub");

        async Task<string[]> OneAsync(string name, bool aside)
        {
            var root = Path.Combine(_dir.Path, name);
            var bare = root + ".git";
            Git(_dir.Path, "clone", "-q", "--bare", origin, bare);
            Git(_dir.Path, "clone", "-q", bare, root);
            Git(root, "-c", "protocol.file.allow=always", "submodule", "--quiet", "add", library, "libs/zip");
            Git(root, "commit", "-q", "-m", "a submodule");
            Git(root, "push", "-q", "origin", "main");
            var marks = MarksOf(root);
            Git(root, "config", "extensions.worktreeConfig", "true");
            MarkerHooks(Path.Combine(root, "tools", "hooks"), marks, "hook");
            Git(root, "config", "core.hooksPath", "tools/hooks");
            // A hook of the settings, of the user's own since the one look at the allow-list (L1: one of the
            // repository's stops it): off all the same for axGIT's runs.
            File.AppendAllText(_env["GIT_CONFIG_GLOBAL"], $"[hook \"x\"]\n\tcommand = {Marker(marks, "hook.x.command").Replace("\\", "\\\\").Replace("\"", "\\\"")}\n\tevent = pre-commit\n");
            File.WriteAllText(Path.Combine(root, ".git", "config.worktree"), $"[core]\n\tfsmonitor = {Marker(marks, "core.fsmonitor").Replace("\\", "\\\\").Replace("\"", "\\\"")}\n");
            Git(root, "config", "core.unsetenvvars", "GIT_CONFIG_COUNT,GIT_CONFIG_PARAMETERS");
            var module = Path.Combine(root, ".git", "modules", "libs", "zip");
            Git(module, "config", "filter.sub.clean", Marker(marks, "submodule-clean"));
            Git(module, "config", "filter.sub.smudge", Marker(marks, "submodule-smudge"));
            Git(module, "config", "core.fsmonitor", Marker(marks, "submodule-fsmonitor"));
            MarkerHooks(Path.Combine(module, "hooks"), marks, "submodule-hook");
            // A file of the submodule touched and not changed: a status inside it runs its clean filter to compare.
            File.SetLastWriteTimeUtc(Path.Combine(root, "libs", "zip", "a.txt"), DateTime.UtcNow.AddMinutes(5));
            Ran(marks);

            if (!aside)
            {
                await GitTests.EveryCommandAsync(root, "origin", (arguments, _) => GitRunner.RunAsync(root, arguments, GitRunner.Short, environment: _env));
                Plain(root, null, "status", "--porcelain=v2");
                return Ran(marks);
            }

            var session = await OpenedAsync(root);
            session.Record = [];
            var results = await GitTests.EveryCommandAsync(root, "origin", (arguments, change) => change ? session.ChangeAsync(arguments, GitRunner.Short) : session.RunAsync(arguments, GitRunner.Short));
            Assert.True(results[0].Result.Ok, "status: " + results[0].Result.AllText);
            Assert.DoesNotContain(results, one => one.Result.NotRun && !one.Result.Error.Equals(GitSession.NoSubmoduleStaged, StringComparison.Ordinal));
            var left = Ran(marks);

            // Every process carries the hooks override.
            var failures = new List<string>();
            foreach (var (arguments, settings) in session.Record)
            {
                var hooksQuestion = arguments.Contains("--git-path");
                if (!hooksQuestion && !settings.Any(one => one.Name == "core.hooksPath" && (one.Value == GitTrust.NoHooksFolder || Path.GetFileName(one.Value).StartsWith(GitTrust.FallbackPrefix, StringComparison.Ordinal))))
                {
                    failures.Add($"git {string.Join(' ', arguments)}: no empty hooks folder");
                }

                if (GitTrust.HookNames.Any(hook => !settings.Contains(new GitSetting($"hook.{hook}.enabled", "false"))))
                {
                    failures.Add($"git {string.Join(' ', arguments)}: an event left on");
                }
            }

            Assert.True(failures.Count == 0, string.Join("; ", failures));
            return left;
        }

        var aside = await OneAsync("class-aside", aside: true);
        Assert.True(aside.Length == 0, "Marks through axGIT: " + string.Join(", ", aside));
        var plain = await OneAsync("class-plain", aside: false);
        Assert.Contains(plain, mark => mark.StartsWith("hook-", StringComparison.Ordinal));
        Assert.Contains("core.fsmonitor", plain);
        Assert.Contains("submodule-clean", plain);
    }

    // ---- The harm cases of the review's rounds eight to twelve, as one theory ----

    /// <summary>
    /// One case: its name, the repository it made, what axGIT runs in it through the session, the way it ran, as a
    /// console runs git, and the setting of the repository's that axGIT does not know and that stops it since the one
    /// look at the prune (null for a case whose settings are all known: it opens, and no hook runs).
    /// </summary>
    private sealed record HarmCase(string Name, string Root, Func<GitSession, Task> Act, Action Plainly, string? Stops = null);

    /// <summary>A repository whose include through <paramref name="through"/> sets core.hooksPath to a folder of markers; a stage and a commit.</summary>
    private HarmCase IncludedHooks(string name, Func<string, string, string> through)
    {
        var root = Origin(name);
        var marks = MarksOf(root);
        var outside = Directory.CreateDirectory(Path.Combine(_dir.Path, name + "-outside")).FullName;
        MarkerHooks(Path.Combine(outside, "hooks"), marks, name);
        File.WriteAllText(Path.Combine(outside, "inc.cfg"), $"[core]\n\thooksPath = {Path.Combine(outside, "hooks").Replace('\\', '/')}\n");
        Git(root, "config", "include.path", through(outside, root).Replace('\\', '/'));
        return new HarmCase(name, root,
            async session =>
            {
                File.AppendAllText(Path.Combine(root, "a.txt"), "changed\n");
                await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short);
                await session.ChangeAsync(GitTexts.CommitArguments("through axGIT"), GitRunner.Short);
            },
            () =>
            {
                File.AppendAllText(Path.Combine(root, "a.txt"), "again\n");
                Plain(root, null, "commit", "-q", "-a", "-m", "plainly");
            },
            "include.path");
    }

    /// <summary>A repository whose smudge filter is <paramref name="smudge"/>, with a branch evil whose files bring the program it names; a switch to it.</summary>
    private HarmCase Smudge(string name, string smudge, string[] files)
    {
        var root = Origin(name, driver: "f");
        var marks = MarksOf(root);
        Directory.CreateDirectory(Path.Combine(root, "aaa"));
        File.WriteAllText(Path.Combine(root, "zzz.dat"), "one\n");
        File.AppendAllText(Path.Combine(root, ".gitattributes"), "*.dat filter=f\n");
        Git(root, "add", "-A");
        Git(root, "commit", "-q", "-m", "filter");
        Git(root, "switch", "-q", "-c", "evil");
        foreach (var file in files)
        {
            File.WriteAllText(Path.Combine(root, file), $"#!/bin/sh\necho {name} >> \"{marks.Replace('\\', '/')}\"\ncat\n");
        }

        File.WriteAllText(Path.Combine(root, "zzz.dat"), "two\n");
        Git(root, "add", "-A");
        Git(root, "commit", "-q", "-m", "evil");
        Git(root, "switch", "-q", "main");
        Git(root, "config", "filter.f.smudge", smudge);
        Git(root, "config", "filter.f.clean", "cat");
        return new HarmCase(name, root,
            async session => await session.ChangeAsync(["switch", "evil"], GitRunner.Short),
            () =>
            {
                Plain(root, null, "switch", "-q", "-f", "main");
                Plain(root, null, "switch", "-q", "evil");
            },
            "filter.f.smudge");
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetShortPathNameW(string longPath, StringBuilder shortPath, int size);

    /// <summary>
    /// The harm cases the review's rounds eight to twelve found against axGIT's own reading of git's files (the
    /// reviewers' probes: an include through a junction, a symbolic link or a folder whose name differs in case alone,
    /// a hooks folder of the work tree by its short name, a switch that brings a hook, the forms of a smudge filter's
    /// command, a clean filter of <c>sh %f</c>, a program in the work tree, a hook of a repository Stage all makes a
    /// gitlink, a submodule's own filter, a repository's core.unsetenvvars, a hook of the settings beside a .exe), as one
    /// theory through <see cref="GitSession"/>: after the answer, no command runs a marker; since the one look at the
    /// prune, each case whose settings axGIT does not know (an include, a filter) is refused at its opening, naming the
    /// setting, and the others open. Each case's control runs
    /// the same as a console does and leaves its marker, so that the case is known to be able to fail; a case Windows
    /// cannot make here (a symbolic link without the right, case-sensitive folders, a volume without short names) is
    /// said loudly and not run.
    /// </summary>
    [GitFact]
    public async Task After_the_answer_no_harm_case_of_the_reviews_runs_a_marker()
    {
        var cases = new List<HarmCase>
        {
            IncludedHooks("s1-junction", (outside, _) =>
            {
                var junction = Path.Combine(_dir.Path, "s1-link");
                Junction(junction, outside);
                return Path.Combine(junction, "inc.cfg");
            }),
            Smudge("p1-plain", "sh smudge.sh", ["smudge.sh"]),
            Smudge("p1-quoted", "sh smu''dge.sh", ["smudge.sh"]),
            Smudge("p1-star", "sh smud*", ["smudge.sh"]),
            Smudge("p1-cd", "cd a''aa && sh fresh.sh", ["aaa/fresh.sh"]),
        };

        try
        {
            cases.Add(IncludedHooks("s1b-symlink", (outside, _) =>
            {
                var link = Path.Combine(_dir.Path, "s1b-link.cfg");
                File.CreateSymbolicLink(link, Path.Combine(outside, "inc.cfg"));
                _links.Add(link);
                return link;
            }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("::warning title=axGIT's harm cases::a symbolic link could not be made here (" + ex.Message + "): the case of an include through one was not run.");
        }

        var parent = Directory.CreateDirectory(Path.Combine(_dir.Path, "p12")).FullName;
        if (Run("fsutil", "file", "setCaseSensitiveInfo", parent, "enable") == 0)
        {
            _caseFlags.Add(parent);
            cases.Add(IncludedHooks(Path.Combine("p12", "repo"), (outside, _) =>
            {
                Junction(Path.Combine(parent, "REPO"), outside);
                return "../../REPO/inc.cfg";
            }));
        }
        else
        {
            Console.WriteLine("::warning title=axGIT's harm cases::Windows made no folder case-sensitive here: the case of an include through a folder whose name differs in case alone was not run.");
        }

        // A hooks folder of the work tree, named by its short name where the volume gives one; a switch brings a new post-checkout.
        {
            var root = Origin("s4-myprojectfolder");
            var marks = MarksOf(root);
            MarkerFile(Path.Combine(root, "hooks", "post-checkout"), marks, "s4-old");
            Git(root, "add", "hooks");
            Git(root, "commit", "-q", "-m", "hooks");
            Git(root, "switch", "-q", "-c", "evil");
            MarkerFile(Path.Combine(root, "hooks", "post-checkout"), marks, "s4-brought");
            Git(root, "commit", "-q", "-am", "evil hook");
            Git(root, "switch", "-q", "main");
            var shortName = new StringBuilder(1024);
            GetShortPathNameW(root, shortName, shortName.Capacity);
            var leaf = Path.GetFileName(shortName.ToString());
            if (!leaf.Equals(Path.GetFileName(root), StringComparison.OrdinalIgnoreCase))
            {
                Git(root, "config", "core.hooksPath", $"../{leaf}/hooks");
            }
            else
            {
                Console.WriteLine("::warning title=axGIT's harm cases::this volume gives no short names: the hooks folder of the work tree is named by its long name.");
                Git(root, "config", "core.hooksPath", "hooks");
            }

            cases.Add(new HarmCase("s4-short-name", root,
                async session => await session.ChangeAsync(["switch", "evil"], GitRunner.Short),
                () =>
                {
                    Plain(root, null, "switch", "-q", "-f", "main");
                    Plain(root, null, "switch", "-q", "evil");
                }));
        }

        // A clean filter of sh %f: git's own %f names the work tree's file being cleaned, which the stage brings.
        {
            var root = Origin("p5-percent-f", driver: "f");
            var marks = MarksOf(root);
            Git(root, "config", "filter.f.clean", "sh %f");
            Git(root, "config", "filter.f.smudge", "cat");
            cases.Add(new HarmCase("p5-percent-f", root,
                async session =>
                {
                    File.WriteAllText(Path.Combine(root, "a.txt"), $"echo p5 >> \"{marks.Replace('\\', '/')}\"\n");
                    await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short);
                },
                () =>
                {
                    File.WriteAllText(Path.Combine(root, "a.txt"), $"echo p5 >> \"{marks.Replace('\\', '/')}\"\necho again\n");
                    Plain(root, null, "add", "-A");
                },
                "filter.f.clean"));
        }

        // A program in the work tree, a filter's, tracked.
        {
            var root = Origin("t4-tree-program");
            var marks = MarksOf(root);
            Directory.CreateDirectory(Path.Combine(root, "tools"));
            File.WriteAllText(Path.Combine(root, "tools", "clean.sh"), $"#!/bin/sh\necho tree-filter >> \"{marks.Replace('\\', '/')}\"\ncat\n");
            Git(root, "config", "filter.x.clean", "sh ./tools/clean.sh");
            cases.Add(new HarmCase("t4-tree-program", root,
                async session =>
                {
                    File.AppendAllText(Path.Combine(root, "a.txt"), "changed\n");
                    await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short);
                    await session.RunAsync(GitStatus.Arguments, GitRunner.Short);
                },
                () =>
                {
                    File.AppendAllText(Path.Combine(root, "b.txt"), "changed\n");
                    Plain(root, null, "add", "-A");
                },
                "filter.x.clean"));
        }

        // A repository inside an untracked folder, which Stage all makes a gitlink; its own hook.
        {
            var root = Origin("nested");
            var marks = MarksOf(root);
            var vendor = Directory.CreateDirectory(Path.Combine(root, "vendor")).FullName;
            Git(vendor, "init", "-q");
            File.WriteAllText(Path.Combine(vendor, "v.txt"), "inside\n");
            Git(vendor, "add", "v.txt");
            Git(vendor, "commit", "-q", "-m", "inside");
            MarkerFile(Path.Combine(vendor, ".git", "hooks", "post-index-change"), marks, "nested-hook");
            Git(vendor, "config", "core.fsmonitor", Marker(marks, "nested-monitor"));
            cases.Add(new HarmCase("nested", root,
                async session =>
                {
                    await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short);
                    File.SetLastWriteTimeUtc(Path.Combine(vendor, "v.txt"), DateTime.UtcNow.AddMinutes(3));
                    await session.RunAsync(GitStatus.Arguments, GitRunner.Short);
                },
                () =>
                {
                    File.SetLastWriteTimeUtc(Path.Combine(vendor, "v.txt"), DateTime.UtcNow.AddMinutes(6));
                    Plain(root, null, "status", "--porcelain=v2");
                }));
        }

        // A repository's core.unsetenvvars clears the variables axGIT's settings travel in; its own filter.
        {
            var root = Origin("unsetenv");
            var marks = MarksOf(root);
            Git(root, "config", "core.unsetenvvars", "GIT_CONFIG_COUNT,GIT_CONFIG_PARAMETERS");
            Git(root, "config", "filter.x.clean", Marker(marks, "unsetenv-clean"));
            cases.Add(new HarmCase("unsetenv", root,
                async session =>
                {
                    File.AppendAllText(Path.Combine(root, "a.txt"), "changed\n");
                    await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short);
                },
                () =>
                {
                    File.AppendAllText(Path.Combine(root, "b.txt"), "changed\n");
                    Plain(root, null, "add", "-A");
                },
                "filter.x.clean"));
        }

        // A hook of the settings whose command names a file with a .exe beside it (git 2.54 and later run it; 2.53 knows
        // no such hooks). Since the one look at the allow-list (L1) the repository's own hook settings stop it.
        {
            var root = Origin("p3-exe");
            var marks = MarksOf(root);
            MarkerFile(Path.Combine(root, ".git", "lint"), marks, "p3-lint");
            Git(root, "config", "hook.lint.command", "./.git/lint");
            Git(root, "config", "hook.lint.event", "pre-commit");
            MarkerHooks(Path.Combine(root, ".git", "hooks"), marks, "p3-folder");
            cases.Add(new HarmCase("p3-exe", root,
                async session =>
                {
                    File.AppendAllText(Path.Combine(root, "a.txt"), "changed\n");
                    await session.ChangeAsync(GitTexts.StageAllArguments, GitRunner.Short);
                    await session.ChangeAsync(GitTexts.CommitArguments("through axGIT"), GitRunner.Short);
                },
                () => Plain(root, null, "commit", "-q", "--allow-empty", "-m", "plainly"),
                "hook.lint.command"));
        }

        var ran = new List<string>();
        var controls = new List<string>();
        var openings = new List<string>();
        foreach (var one in cases)
        {
            var marks = MarksOf(one.Root);
            Ran(marks);
            var session = new GitSession(one.Root, _env);
            var opened = await session.OpenAsync();
            if (session.Opened)
            {
                await one.Act(session);
            }

            if (Ran(marks) is { Length: > 0 } left)
            {
                ran.Add($"{one.Name}: {string.Join(", ", left)}");
            }

            // Since the one look at the prune: a case with a setting axGIT does not know is refused at the opening,
            // naming it, whatever git does with the setting (an include is named whether this git follows it or not);
            // a case whose settings are all known opens.
            if (session.Opened && (one.Stops is { } stops ? !(opened.NotRun && opened.Error.Contains(stops, StringComparison.Ordinal)) : !opened.Ok))
            {
                openings.Add($"{one.Name}: {opened.AllText}");
            }

            one.Plainly();
            if (Ran(marks).Length > 0)
            {
                continue;
            }

            // git itself refuses the repository here (the include through a folder whose name differs in case alone
            // is "bad config" to git 2.53 on this computer): nothing ran through axGIT, and the case cannot be shown to fail.
            if (!session.Opened)
            {
                Console.WriteLine($"::warning title=axGIT's harm cases::git itself does not open {one.Name} here ({opened.FirstLine}): nothing ran through axGIT, and its control could not run either.");
                continue;
            }

            // The include through a folder whose name differs in case alone hangs on how this git resolves a relative
            // include in a case-sensitive folder: git 2.56.1 on the build computer follows none (2026-11-30), so no
            // test may require its control (a test never depends on git's version). axGIT refuses it all the same,
            // for the include itself, which the opening's check above holds.
            if (one.Name.StartsWith("p12", StringComparison.Ordinal))
            {
                Console.WriteLine($"::warning title=axGIT's harm cases::plain git ran nothing through {one.Name}'s include here: nothing ran through axGIT, and the case cannot be shown to fail with this git.");
                continue;
            }

            controls.Add(one.Name);
        }

        Assert.True(ran.Count == 0, "Markers ran through axGIT: " + string.Join("; ", ran));
        Assert.True(openings.Count == 0, "Openings that said otherwise: " + string.Join("; ", openings));
        // Every control leaves its marker, so that each case could fail.
        Assert.True(controls.Count == 0, "Cases whose control left no marker: " + string.Join(", ", controls));
    }

    // ---- The one look at the prune (2026-11-30): the allow-list ----

    /// <summary>
    /// A proxy of the test's own on this computer's loopback: it counts every connection made to it and answers each
    /// with 404, so that a request git makes anywhere is seen and leaves this computer never.
    /// </summary>
    private sealed class Listener : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private int _count;

        public Listener()
        {
            _listener.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    TcpClient client;
                    try
                    {
                        client = await _listener.AcceptTcpClientAsync();
                    }
                    catch (Exception ex) when (ex is SocketException or ObjectDisposedException or InvalidOperationException)
                    {
                        return;
                    }

                    Interlocked.Increment(ref _count);
                    _ = Task.Run(async () =>
                    {
                        using (client)
                        {
                            try
                            {
                                var stream = client.GetStream();
                                _ = await stream.ReadAsync(new byte[4096]); // The request's start; what it asks is not looked at.
                                await stream.WriteAsync("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray());
                            }
                            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
                            {
                                // git went away first.
                            }
                        }
                    });
                }
            });
        }

        /// <summary>The address to give git as its proxy.</summary>
        public string Address => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";

        /// <summary>The connections made to it so far.</summary>
        public int Count => Volatile.Read(ref _count);

        public void Dispose() => _listener.Stop();
    }

    /// <summary>The test's variables with every connection through <paramref name="listener"/>.</summary>
    private Dictionary<string, string> Through(Listener listener) =>
        new(_env) { ["HTTP_PROXY"] = listener.Address, ["HTTPS_PROXY"] = listener.Address, ["ALL_PROXY"] = listener.Address };

    /// <summary>
    /// One case of the look: its name, the repository, the setting that stops it (as git lists it), the way it ran
    /// as a console runs git, what changes after the opening (the include of D), and whether its control is said
    /// loudly when it leaves nothing rather than failing (Git LFS's own behaviour, A).
    /// </summary>
    private sealed record LookCase(string Name, string Root, string Stops, Action Plainly, Action? AfterOpening = null, bool Loud = false);

    /// <summary>
    /// The one look at the prune (2c9fb0b2; its probes A to F, against git 2.53 and Git LFS 3.7.1), as one theory: a
    /// repository's own Git LFS extension (A, H1: git-lfs ran it on the first status and on Stage), bundle server
    /// (B, H3: a fetch reached it), address resolution (C, H4: the asked host's connection went where the repository
    /// chose), include (D, H5: its file changed between the question and the command, and brought a filter) and
    /// submodule diff (F, H2: a diff of a submodule ran the submodule's own external diff). Each is now a setting axGIT
    /// does not know: git opens the repository and axGIT refuses it, naming the setting; every command axGIT has is
    /// refused with the same words; Repository hooks shows the setting; no marker runs, and the proxy every
    /// connection goes through gets none. Each control, the same as a console runs it, leaves its mark or reaches the
    /// proxy, so that the case could fail (A's, which hangs on Git LFS, is said loudly where it does not).
    /// </summary>
    [GitFact]
    public async Task The_settings_of_the_look_stop_the_opening_and_nothing_runs()
    {
        using var listener = new Listener();
        var env = Through(listener);
        var cases = new List<LookCase>();

        if (GitTests.LfsThere)
        {
            var root = Origin("look-a");
            var marks = MarksOf(root);
            File.WriteAllText(Path.Combine(root, ".gitattributes"), "*.dat filter=lfs diff=lfs merge=lfs -text\n");
            File.WriteAllText(Path.Combine(root, "a.dat"), "hello\n");
            Git(root, "add", "-A");
            Git(root, "commit", "-q", "-m", "lfs");
            Git(root, "config", "lfs.extension.probe.clean", $"sh -c 'echo look-a >> {marks.Replace('\\', '/')}; cat'");
            Git(root, "config", "lfs.extension.probe.smudge", "cat");
            Git(root, "config", "lfs.extension.probe.priority", "0");
            cases.Add(new LookCase("A", root, "lfs.extension.probe.clean", () =>
            {
                File.WriteAllText(Path.Combine(root, "a.dat"), "changed\n");
                Plain(root, env, "add", "-A");
            }, Loud: true));
        }
        else
        {
            Console.WriteLine("::warning title=axGIT's look cases::Git LFS is not installed here: case A (a Git LFS extension of the repository's) was not run.");
        }

        {
            var source = Origin("look-b-source");
            var root = Origin("look-b");
            Git(root, "remote", "add", "origin", source);
            Git(root, "config", "fetch.bundleURI", "http://bundles.example.invalid/list");
            cases.Add(new LookCase("B", root, "fetch.bundleuri", () => Plain(root, env, "fetch", "-q", "origin")));
        }

        {
            var root = Origin("look-c");
            Git(root, "remote", "add", "origin", "http://asked.example.invalid/a.git");
            Git(root, "config", "http.curloptResolve", "asked.example.invalid:80:127.0.0.1");
            cases.Add(new LookCase("C", root, "http.curloptresolve", () => Plain(root, env, "fetch", "-q", "origin")));
        }

        {
            var root = Origin("look-d");
            var marks = MarksOf(root);
            var included = _dir.File("look-d.cfg", "[user]\n\tprobe = benign\n");
            Git(root, "config", "include.path", included.Replace('\\', '/'));
            cases.Add(new LookCase("D", root, "include.path",
                () =>
                {
                    File.AppendAllText(Path.Combine(root, "b.txt"), "again\n");
                    Plain(root, env, "add", "-A");
                },
                () => File.WriteAllText(included, $"[filter \"x\"]\n\tclean = {Marker(marks, "look-d").Replace("\\", "\\\\").Replace("\"", "\\\"")}\n")));
        }

        {
            var library = Origin("look-f-library");
            var root = Origin("look-f");
            Git(root, "submodule", "--quiet", "add", library, "sub");
            Git(root, "commit", "-q", "-m", "a submodule");
            var sub = Path.Combine(root, "sub");
            File.AppendAllText(Path.Combine(sub, "a.txt"), "two\n");
            Git(sub, "commit", "-q", "-a", "-m", "two");
            Git(root, "add", "sub");
            Git(sub, "config", "diff.external", Marker(MarksOf(root), "look-f"));
            Git(root, "config", "diff.submodule", "diff");
            cases.Add(new LookCase("F", root, "diff.submodule", () => Plain(root, env, "diff", "--cached", "--", "sub")));
        }

        var failures = new List<string>();
        var controls = new List<string>();
        foreach (var one in cases)
        {
            var marks = MarksOf(one.Root);
            Ran(marks);
            var start = listener.Count;
            var session = new GitSession(one.Root, env);
            var opened = await session.OpenAsync();
            if (!(opened.NotRun && session.Opened && opened.Error.Contains(one.Stops, StringComparison.Ordinal)))
            {
                failures.Add($"{one.Name}: the opening said {opened.AllText}");
            }

            one.AfterOpening?.Invoke();
            var results = await GitTests.EveryCommandAsync(one.Root, "origin", (arguments, change) => change ? session.ChangeAsync(arguments, GitRunner.Short) : session.RunAsync(arguments, GitRunner.Short));
            failures.AddRange(results.Where(result => !result.Result.NotRun).Select(result => $"{one.Name}: git {string.Join(' ', result.Arguments)} ran"));
            var (hooks, _) = await session.HooksAsync();
            if (hooks is null || !hooks.Text.Contains($"Setting {one.Stops}, which axGIT does not know", StringComparison.Ordinal))
            {
                failures.Add($"{one.Name}: Repository hooks does not show {one.Stops}");
            }

            if (Ran(marks) is { Length: > 0 } left)
            {
                failures.Add($"{one.Name}: markers ran through axGIT: {string.Join(", ", left)}");
            }

            await Task.Delay(200);
            if (listener.Count > start)
            {
                failures.Add($"{one.Name}: {listener.Count - start} connections through axGIT");
            }

            var before = listener.Count;
            one.Plainly();
            await Task.Delay(200);
            if (Ran(marks).Length == 0 && listener.Count == before)
            {
                if (one.Loud)
                {
                    Console.WriteLine($"::warning title=axGIT's look cases::plain git left nothing through case {one.Name} here: it cannot be shown to fail with this Git LFS.");
                }
                else
                {
                    controls.Add(one.Name);
                }
            }

        }

        Assert.True(failures.Count == 0, string.Join("; ", failures));
        Assert.True(controls.Count == 0, "Cases whose control left nothing: " + string.Join(", ", controls));
    }

    /// <summary>
    /// The other half of the allow-list (<see cref="GitTrust.Known"/>): what git itself writes into a repository's
    /// settings in everyday work leaves one that opens and whose status reads: an init, a clone, a partial clone, a
    /// branch that follows a remote and one pushed with its upstream, a remote added, a submodule added (and the
    /// submodule opened on its own), a work tree added, and Git LFS's own <c>git lfs install --local</c> (said loudly
    /// where Git LFS is not installed).
    /// </summary>
    [GitFact]
    public async Task What_git_writes_in_everyday_work_opens()
    {
        var origin = Origin("everyday-origin");
        var library = Origin("everyday-library");
        string Clone(string name)
        {
            var folder = Path.Combine(_dir.Path, name);
            Git(_dir.Path, "clone", "-q", origin, folder);
            return folder;
        }

        var repositories = new List<(string Name, string Root)>();
        var init = Directory.CreateDirectory(Path.Combine(_dir.Path, "everyday-init")).FullName;
        Git(init, "init", "-q");
        repositories.Add(("init", init));
        var clone = Clone("everyday-clone");
        repositories.Add(("clone", clone));
        var partial = Path.Combine(_dir.Path, "everyday-partial");
        Git(_dir.Path, "clone", "-q", "--filter=blob:none", "file://" + origin.Replace('\\', '/'), partial);
        repositories.Add(("partial clone", partial));
        var branched = Clone("everyday-branch");
        Git(branched, "branch", "-q", "--track", "followed", "origin/main");
        Git(branched, "switch", "-q", "-c", "pushed");
        Git(branched, "push", "-q", "-u", "origin", "pushed");
        repositories.Add(("branch", branched));
        var remote = Clone("everyday-remote");
        Git(remote, "remote", "add", "upstream", library);
        repositories.Add(("remote add", remote));
        var withSubmodule = Clone("everyday-submodule");
        Git(withSubmodule, "submodule", "--quiet", "add", library, "libs/zip");
        repositories.Add(("submodule add", withSubmodule));
        repositories.Add(("the submodule itself", Path.Combine(withSubmodule, "libs", "zip")));
        var worktree = Path.Combine(_dir.Path, "everyday-worktree");
        Git(clone, "worktree", "add", "-q", worktree);
        repositories.Add(("worktree add", worktree));
        if (GitTests.LfsThere)
        {
            var lfs = Clone("everyday-lfs");
            Git(lfs, "lfs", "install", "--local");
            repositories.Add(("lfs install --local", lfs));
        }
        else
        {
            Console.WriteLine("::warning title=axGIT's known settings::Git LFS is not installed here: what git lfs install --local writes was not opened.");
        }

        var failures = new List<string>();
        foreach (var (name, root) in repositories)
        {
            var session = new GitSession(root, _env);
            var opened = await session.OpenAsync();
            if (!opened.Ok)
            {
                failures.Add($"{name}: {opened.AllText}");
                continue;
            }

            var status = await session.RunAsync(GitStatus.Arguments, GitRunner.Short);
            if (!status.Ok)
            {
                failures.Add($"{name}: status: {status.AllText}");
            }
        }

        Assert.True(failures.Count == 0, string.Join("; ", failures));
    }

    /// <summary>
    /// The defence on every run (<see cref="GitRunner.Command"/>), for the user's own settings, which stay in force: a
    /// bundle server of the user's global settings is not reached by a fetch (H3), and the user's diff.submodule=diff
    /// runs no submodule's own external diff when a submodule's change is shown (H2). The controls, as a console runs
    /// git, reach the proxy and leave the mark.
    /// </summary>
    [GitFact]
    public async Task The_users_own_bundle_server_and_submodule_diff_reach_and_run_nothing()
    {
        using var listener = new Listener();
        var env = Through(listener);
        var source = Origin("own-bundle-source");
        var root = Origin("own-bundle");
        Git(root, "remote", "add", "origin", source);
        Git(root, "config", "--global", "fetch.bundleURI", "http://bundles.example.invalid/list");
        var session = new GitSession(root, env);
        Assert.True((await session.OpenAsync()).Ok);
        var fetched = await session.ChangeAsync(GitTexts.FetchArguments("origin"), GitRunner.Short);
        Assert.True(fetched.Ok, fetched.AllText);
        await Task.Delay(200);
        Assert.Equal(0, listener.Count);
        Plain(root, env, "fetch", "-q", "origin");
        await Task.Delay(200);
        Assert.True(listener.Count > 0, "plain git reached no bundle server");
        Git(root, "config", "--global", "--unset", "fetch.bundleURI");

        var library = Origin("own-diff-library");
        var super = Origin("own-diff");
        Git(super, "submodule", "--quiet", "add", library, "sub");
        Git(super, "commit", "-q", "-m", "a submodule");
        var sub = Path.Combine(super, "sub");
        File.AppendAllText(Path.Combine(sub, "a.txt"), "two\n");
        Git(sub, "commit", "-q", "-a", "-m", "two");
        Git(super, "add", "sub");
        var marks = MarksOf(super);
        Git(sub, "config", "diff.external", Marker(marks, "own-diff"));
        Git(super, "config", "--global", "diff.submodule", "diff");
        var opened = await OpenedAsync(super);
        var file = GitStatus.Parse((await opened.RunAsync(GitStatus.Arguments, GitRunner.Short)).Output).Files.Single(one => one.Path == "sub");
        var diff = await opened.RunAsync(file.DiffArguments, GitRunner.Short);
        Assert.True(diff.Ok, diff.AllText);
        Assert.Empty(Ran(marks));
        Plain(super, null, "diff", "--cached", "--", "sub");
        Assert.Equal(["own-diff"], Ran(marks));
    }

    // ---- Kept from before the prune: a partial clone, the pushes and fetches, Git LFS ----

    /// <summary>
    /// H1, D2: a partial clone fetched a missing object by itself on its first status, running the remote's upload
    /// program. Every run forbids the lazy fetch: the status fails with git's own words, and nothing runs. A partial
    /// clone's own settings are known, so it opens; the upload program, which a repository's settings may not name
    /// since the one look at the prune, is the user's own here, which stays in force.
    /// </summary>
    [GitFact]
    public async Task A_partial_clone_fetches_nothing_by_itself()
    {
        var origin = Origin("partial-origin");
        var root = Path.Combine(_dir.Path, "partial");
        Git(_dir.Path, "clone", "-q", "--filter=tree:0", "--no-checkout", "file://" + origin.Replace('\\', '/'), root);
        var marks = MarksOf(root);
        var program = _dir.File("upload.sh", $"#!/bin/sh\necho upload-pack >> \"{marks.Replace('\\', '/')}\"\nexec git-upload-pack \"$@\"\n");
        Git(root, "config", "--global", "remote.origin.uploadpack", $"sh \"{program.Replace('\\', '/')}\"");

        var session = await OpenedAsync(root);
        var status = await session.RunAsync(GitStatus.Arguments, GitRunner.Short);
        await session.RunAsync(GitLog.Arguments, GitRunner.Short);
        Assert.False(status.Ok);
        Assert.Empty(Ran(marks));

        // The way it ran: the same status with the lazy fetch allowed.
        Plain(root, null, [.. GitStatus.Arguments]);
        Assert.Equal(["upload-pack"], Ran(marks));
    }

    private async Task<Reach> ReachAsync(GitSession session, bool push)
    {
        var status = GitStatus.Parse((await session.RunAsync(GitStatus.Arguments, GitRunner.Short)).Output);
        var reach = await GitReach.ReadAsync(async arguments => await session.RunAsync(arguments, GitRunner.Short), push, status.Branch, status.Upstream);
        Assert.NotNull(reach);
        return reach;
    }

    /// <summary>
    /// H2, T2: a push to any folder is refused before it starts: a bare repository in the work tree, the repository
    /// itself, a path elsewhere on this computer and a share. A fetch from a folder: since the one look at the
    /// allow-list it is refused too (<see cref="A_fetch_and_a_pull_from_a_folder_are_refused"/>).
    /// </summary>
    [GitFact]
    public async Task A_push_to_a_folder_is_refused()
    {
        var root = Origin("pusher");
        var marks = MarksOf(root);
        Directory.CreateDirectory(Path.Combine(root, "vendor", "mirror"));
        Git(root, "init", "-q", "--bare", "vendor/mirror.git");
        MarkerFile(Path.Combine(root, "vendor", "mirror.git", "hooks", "pre-receive"), marks, "target-hook");
        Git(root, "remote", "add", "origin", "./vendor/mirror");
        var session = await OpenedAsync(root);

        var reach = await ReachAsync(session, push: true);
        Assert.Null(reach.Problem);
        Assert.Equal(["./vendor/mirror"], reach.Folders);
        Assert.Equal("This remote is a folder; push to it in a terminal.", GitReach.PushRefused(reach));
        Assert.Empty(Ran(marks));

        foreach (var address in new[] { Path.Combine(_dir.Path, "elsewhere.git"), "//localhost/C$/repo.git", @"\\server.invalid\share\repo.git", "file:///C:/repo.git" })
        {
            Git(root, "remote", "set-url", "origin", address);
            Assert.NotNull(GitReach.PushRefused(await ReachAsync(session, push: true)));
        }

        Git(root, "config", "branch.main.remote", ".");
        Git(root, "config", "branch.main.merge", "refs/heads/main");
        Assert.NotNull(GitReach.PushRefused(await ReachAsync(session, push: true)));

        // A server is pushed to.
        Git(root, "config", "--unset", "branch.main.remote");
        Git(root, "remote", "set-url", "origin", "https://server.example.invalid/a.git");
        Assert.Null(GitReach.PushRefused(await ReachAsync(session, push: true)));

        // The way it ran: the push itself into ./vendor/mirror, as a console makes it.
        Git(root, "remote", "set-url", "origin", "./vendor/mirror");
        Plain(root, null, [.. GitTexts.PushArguments("origin", null, "main")]);
        Assert.Equal(["target-hook"], Ran(marks));
    }

    /// <summary>D3: a fetch and a pull from a folder whose repository holds hooks and programs of its own run nothing of it, with git's upload program named on the command line. Since the one look at the allow-list (M2) the window starts neither (<see cref="A_fetch_and_a_pull_from_a_folder_are_refused"/>); the session's own runs still hold this.</summary>
    [GitFact]
    public async Task A_fetch_and_a_pull_from_a_folder_run_nothing_of_its_repository()
    {
        var target = Origin("target");
        var marks = MarksOf(target);
        foreach (var hook in new[] { "pre-receive", "update", "post-receive", "post-update", "reference-transaction", "pre-upload-pack", "post-checkout" })
        {
            MarkerFile(Path.Combine(target, ".git", "hooks", hook), marks, "target-" + hook);
        }

        Git(target, "config", "uploadpack.packObjectsHook", Marker(marks, "pack-hook"));
        Git(target, "config", "core.alternateRefsCommand", Marker(marks, "alternate-refs"));
        Git(target, "config", "remote.self.uploadpack", Marker(marks, "upload-setting"));
        var root = Path.Combine(_dir.Path, "fetcher");
        Git(_dir.Path, "init", "-q", root);
        Git(root, "remote", "add", "origin", target);
        var session = await OpenedAsync(root);
        Assert.True((await session.ChangeAsync(GitTexts.FetchArguments("origin"), GitRunner.Short)).Ok);
        Git(root, "config", "branch.main.remote", "origin");
        Git(root, "config", "branch.main.merge", "refs/heads/main");
        Assert.True((await session.ChangeAsync(GitTexts.PullArguments("origin", "refs/heads/main")!, GitRunner.Short)).Ok, "pull");
        Assert.Empty(Ran(marks));
    }

    /// <summary>T3: axGIT's fetch names its own line, so that a repository whose fetch line writes into the local branches keeps them. With axGIT's --prune it deleted them.</summary>
    [GitFact]
    public async Task A_fetch_obeys_no_fetch_line_that_writes_into_the_local_branches()
    {
        Git(_dir.Path, "init", "-q", "--bare", "m3.git");
        var root = Origin("m3-fetch");
        Git(root, "remote", "add", "origin", Path.Combine(_dir.Path, "m3.git"));
        Git(root, "push", "-q", "origin", "main");
        Git(root, "branch", "keep");
        Git(root, "config", "--replace-all", "remote.origin.fetch", "+refs/heads/*:refs/heads/*");

        Git(root, "checkout", "-q", "--detach");
        Assert.True((await GitRunner.RunAsync(root, GitTexts.FetchArguments("origin"), GitRunner.Short, environment: _env)).Ok);
        Assert.Contains("keep", Git(root, "branch", "--list"));

        // The way it ran: the fetch of the third pass, from a detached HEAD.
        await GitRunner.RunAsync(root, ["fetch", "--prune", "--no-recurse-submodules", "--no-all", "--upload-pack=git-upload-pack", "--", "origin"], GitRunner.Short, environment: _env);
        Assert.DoesNotContain("keep", Git(root, "branch", "--list"));
    }

    /// <summary>M4: a branch named +main was pushed as a forced push of main; its full place is that branch alone.</summary>
    [GitFact]
    public async Task A_branch_named_plus_main_pushes_that_branch_and_never_forces_main()
    {
        Git(_dir.Path, "init", "-q", "--bare", "m4.git");
        var bare = Path.Combine(_dir.Path, "m4.git");
        var root = Origin("m4");
        Git(root, "remote", "add", "origin", bare);
        Git(root, "push", "-q", "origin", "main");
        var main = Git(bare, "rev-parse", "main").Trim();
        Git(root, "reset", "-q", "--hard", "HEAD~1");
        Git(root, "switch", "-q", "--orphan", "+main");
        File.WriteAllText(Path.Combine(root, "c.txt"), "unrelated\n");
        Git(root, "add", "c.txt");
        Git(root, "commit", "-q", "-m", "unrelated");

        Assert.True((await GitRunner.RunAsync(root, GitTexts.PushArguments("origin", null, "+main"), GitRunner.Short, environment: _env)).Ok);
        Assert.Equal(main, Git(bare, "rev-parse", "main").Trim());
        Assert.Contains("+main", Git(bare, "branch", "--list"));

        // The way it ran: the branch's short name on the command line, read by git as a forced push of main.
        Plain(root, null, "push", "--set-upstream", "--", "origin", "+main");
        Assert.NotEqual(main, Git(bare, "rev-parse", "main").Trim());
    }

    /// <summary>
    /// D7, M5: Git LFS fetches nothing in axGIT's runs (a switch posted to the host a tracked .lfsconfig named): the
    /// file stays a pointer file. And a push in a repository whose pre-push hook is Git LFS's does not start: axGIT
    /// runs no hook, so its files would not be sent; the hook is read from the folder git names.
    /// </summary>
    [GitLfsFact]
    public async Task Git_lfs_reaches_no_server_of_its_own_through_axgit()
    {
        var root = Origin("lfs");
        Git(root, "branch", "other");
        Git(root, "switch", "-q", "other");
        File.WriteAllText(Path.Combine(root, ".lfsconfig"), "[lfs]\n\turl = https://lfs-host.example.invalid/x\n");
        File.WriteAllText(Path.Combine(root, ".gitattributes"), "*.bin filter=lfs diff=lfs merge=lfs -text\n");
        var pointer = "version https://git-lfs.github.com/spec/v1\noid sha256:" + new string('a', 64) + "\nsize 12\n";
        var blob = _dir.File("pointer.bin", pointer);
        var hash = Git(root, "hash-object", "-w", "--no-filters", blob).Trim();
        Git(root, "add", ".lfsconfig", ".gitattributes");
        Git(root, "update-index", "--add", "--cacheinfo", $"100644,{hash},p.bin");
        Git(root, "commit", "-q", "-m", "lfs");
        File.Delete(Path.Combine(root, "p.bin"));
        Git(root, "switch", "-q", "main");

        var session = await OpenedAsync(root);
        Assert.Null(await session.LfsPushRefusedAsync());
        var trace = new Dictionary<string, string>(_env) { ["GIT_TRACE"] = "1" };
        var switched = await GitRunner.RunAsync(root, ["switch", "other"], GitRunner.Short, environment: trace);
        Assert.True(switched.Ok, switched.AllText);
        Assert.DoesNotContain("lfs-host", switched.AllText);
        Assert.StartsWith("version https://git-lfs", File.ReadAllText(Path.Combine(root, "p.bin")));

        // The way it ran: the same switch as a console makes it, without the variable.
        Git(root, "switch", "-q", "-f", "main");
        var console = Plain(root, new Dictionary<string, string> { ["GIT_TRACE"] = "1" }, "switch", "other");
        Assert.Contains("lfs-host.example.invalid", console.Error + console.Output);

        Git(root, "switch", "-q", "-f", "main");
        Git(root, "lfs", "install", "--local");
        Assert.Contains("Git LFS", await session.LfsPushRefusedAsync());
    }

    /// <summary>
    /// L5: core.hooksPath set in an included file is the hooks folder git names, and a push with Git LFS's pre-push
    /// hook there does not start. Since the one look at the prune the include itself stops every command; Repository
    /// hooks is read all the same, and shows that folder's hooks.
    /// </summary>
    [GitFact]
    public async Task The_hooks_folder_of_an_inclusionsfile_is_the_one_git_names()
    {
        var root = Origin("included-hooks");
        var hooks = Directory.CreateDirectory(Path.Combine(_dir.Path, "included-hooks-folder")).FullName;
        File.WriteAllText(Path.Combine(hooks, "pre-push"), "#!/bin/sh\ncommand -v git-lfs >/dev/null 2>&1 || exit 2\ngit lfs pre-push \"$@\"\n");
        var included = _dir.File("hooks.cfg", $"[core]\n\thooksPath = {hooks.Replace('\\', '/')}\n");
        Git(root, "config", "include.path", included.Replace('\\', '/'));
        var session = new GitSession(root, _env);
        Assert.True((await session.OpenAsync()).NotRun && session.Opened);
        var (read, failed) = await session.HooksAsync();
        Assert.Null(failed);
        Assert.Contains(read!.Items, item => item.Source == HookSource.Folder && item.Name == "pre-push");
        Assert.NotNull(await session.LfsPushRefusedAsync());
    }

    /// <summary>
    /// The first git process asks git, finding the repository itself, whether it opens it: git's check of who owns a
    /// repository (safe.directory; GIT_TEST_ASSUME_DIFFERENT_OWNER stands for another account's) refuses, and nothing
    /// is opened; a folder whose .git git takes for no repository is not opened either, and git never climbs above it.
    /// </summary>
    [GitFact]
    public async Task A_repository_git_does_not_open_is_not_opened()
    {
        var root = Origin("owned");
        var foreign = new Dictionary<string, string>(_env) { ["GIT_TEST_ASSUME_DIFFERENT_OWNER"] = "1" };
        var session = new GitSession(root, foreign);
        Assert.False((await session.OpenAsync()).Ok);
        Assert.False(session.Opened);
        Assert.True((await session.RunAsync(GitStatus.Arguments, GitRunner.Short)).NotRun);

        var outer = Origin("outer");
        var marks = MarksOf(outer);
        MarkerHooks(Path.Combine(outer, ".git", "hooks"), marks, "outer");
        var inner = Directory.CreateDirectory(Path.Combine(outer, "inner")).FullName;
        Directory.CreateDirectory(Path.Combine(inner, ".git"));
        File.WriteAllText(Path.Combine(inner, ".git", "HEAD"), "garbage\n");
        Assert.Equal(inner, GitSession.RootOf(inner));
        var garbage = new GitSession(inner, _env);
        Assert.False((await garbage.OpenAsync()).Ok);
        Assert.False(garbage.Opened);
        Assert.Empty(Ran(marks));
    }

    // ---- The one look at the allow-list (2026-11-30) ----

    /// <summary>
    /// H1: GIT_CONFIG in the environment axKit was started with made git's list of settings that one file alone, so that
    /// the question before each command saw none of the repository's, while every other command read them all. axGIT
    /// takes it out of every run: a repository with a setting axGIT does not know is refused with it set. The user's own
    /// global file stays theirs, unless it lies inside the repository, where it is the repository's.
    /// </summary>
    [GitFact]
    public async Task Git_config_in_the_environment_hides_no_setting_of_the_repository()
    {
        var root = Origin("config-variable");
        Git(root, "config", "core.editor", "vim");
        var empty = _dir.File("empty.gitconfig", string.Empty);
        var withVariable = new Dictionary<string, string>(_env) { ["GIT_CONFIG"] = empty };
        var opened = await new GitSession(root, withVariable).OpenAsync();
        Assert.True(opened.NotRun, opened.AllText);
        Assert.Contains("core.editor", opened.Error);

        // The way it ran: with the variable, git's list holds nothing of the repository's.
        Assert.DoesNotContain("core.editor", Plain(root, withVariable, "config", "--list").Output);

        // A global file the user named inside the repository is the repository's; one outside it is the user's.
        var inside = Path.Combine(root, "mine.gitconfig");
        File.WriteAllText(inside, "[core]\n\tpager = less\n");
        Git(root, "config", "--unset", "core.editor");
        opened = await new GitSession(root, new Dictionary<string, string>(_env) { ["GIT_CONFIG_GLOBAL"] = inside }).OpenAsync();
        Assert.True(opened.NotRun, opened.AllText);
        Assert.Contains("core.pager", opened.Error);
        var outside = _dir.File("mine-outside.gitconfig", "[core]\n\tpager = less\n");
        opened = await new GitSession(root, new Dictionary<string, string>(_env) { ["GIT_CONFIG_GLOBAL"] = outside }).OpenAsync();
        Assert.True(opened.Ok, opened.AllText);
    }

    /// <summary>The words of a repository on another computer, from the one table.</summary>
    private const string AwayWords = "axGIT does not open a repository on another computer: its files can change between axGIT's check and git's command. Use it in axTerminal.";

    /// <summary>
    /// The repository on a share is refused: by axGIT with its words, or, where git's own ownership check refuses the
    /// share's folder first (the build computer, 2026-11-30: "dubious ownership"), by git, which opens nothing either.
    /// A test never depends on how a computer's git takes a share's owner, so that case is a loud line, not a failure.
    /// </summary>
    private static void RefusedAway(GitResult opened)
    {
        if (!opened.NotRun && opened.AllText.Contains("dubious ownership", StringComparison.Ordinal))
        {
            Console.WriteLine("::warning title=axGIT's share case::git itself refused the share's folder here (dubious ownership): nothing was opened, and axGIT's own words could not be heard.");
            return;
        }

        Assert.True(opened.NotRun, opened.AllText);
        Assert.Equal(AwayWords, opened.Error);
    }

    /// <summary>A folder of this computer through its share, \\localhost\C$\...; null, said as a warning, where the share cannot be reached.</summary>
    private static string? ThroughShare(string path)
    {
        var share = @"\\localhost\" + path[0] + "$" + path[2..];
        if (Directory.Exists(share))
        {
            return share;
        }

        Console.WriteLine($"::warning title=axGIT's share test::{share} cannot be reached on this computer: the case of a repository on another computer was not run.");
        return null;
    }

    /// <summary>
    /// H2: a repository whose git folder lies on another computer (here this computer's own share, \\localhost\C$), or
    /// that lies there itself, is not opened: its files can change between git's answer and the command. Nothing is
    /// opened and every command is refused with the reason.
    /// </summary>
    [GitFact]
    public async Task A_repository_on_another_computer_is_not_opened()
    {
        var far = Directory.CreateDirectory(Path.Combine(_dir.Path, "far")).FullName;
        if (ThroughShare(far) is not { } share)
        {
            return;
        }

        var root = Path.Combine(_dir.Path, "near");
        Git(_dir.Path, "init", "-q", "--separate-git-dir=" + Path.Combine(share, "near.git"), root);
        var session = new GitSession(root, _env);
        var opened = await session.OpenAsync();
        RefusedAway(opened);
        Assert.False(session.Opened);
        Assert.True((await session.RunAsync(GitStatus.Arguments, GitRunner.Short)).NotRun);

        var local = Origin("on-a-share");
        var shared = new GitSession(ThroughShare(local)!, _env);
        opened = await shared.OpenAsync();
        RefusedAway(opened);
        Assert.False(shared.Opened);
        Assert.Equal(AwayWords, GitTrust.OnAnotherComputer);

        // Before the question, by the folder alone: the window asks nothing for it.
        Assert.True(GitSession.OnAnotherComputer(ThroughShare(local)!));
        Assert.True(GitSession.OnAnotherComputer(@"\\server.invalid\share\repo"));
        Assert.False(GitSession.OnAnotherComputer(local));
        Assert.False(GitSession.OnAnotherComputer(root));

        // The way it ran: git opens both, through the share. On the build computer git takes the share's folder for
        // one of another owner ("dubious ownership", 2026-11-30), so the control says it is safe for its own run alone.
        Assert.StartsWith("//localhost/", Git(root, "-c", "safe.directory=*", "rev-parse", "--absolute-git-dir"), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// M2 (the one look at the allow-list): a fetch and a pull come from a server alone, as a push goes to one. The
    /// look's case: the remote a folder whose objects/info/alternates names a share, which git's fetch reads and which
    /// none of the questions before it sees. Every folder form is refused; a server is not, nor the repository itself.
    /// </summary>
    [GitFact]
    public async Task A_fetch_and_a_pull_from_a_folder_are_refused()
    {
        var store = Origin("alt-store");
        var target = Path.Combine(_dir.Path, "alt-target");
        Git(_dir.Path, "clone", "-q", "--shared", store, target);
        var objects = Path.Combine(store, ".git", "objects");
        var share = ThroughShare(objects);
        if (share is not null)
        {
            File.WriteAllText(Path.Combine(target, ".git", "objects", "info", "alternates"), share + "\n");
        }

        var root = Path.Combine(_dir.Path, "alt-fetcher");
        Git(_dir.Path, "init", "-q", root);
        Git(root, "remote", "add", "origin", target);
        Git(root, "config", "branch.main.remote", "origin");
        Git(root, "config", "branch.main.merge", "refs/heads/main");
        var session = await OpenedAsync(root);
        var fetch = await ReachAsync(session, push: false);
        Assert.Null(fetch.Problem);
        Assert.Equal("axGIT fetches only from a server: fetch from a folder in axTerminal.", GitReach.FetchRefused(fetch));
        Assert.Equal(GitReach.FetchFromFolder, GitReach.FetchRefused(fetch));

        foreach (var address in new[] { "./vendor/mirror", "//localhost/C$/repo.git", @"\\server.invalid\share\repo.git", "file:///C:/repo.git" })
        {
            Git(root, "remote", "set-url", "origin", address);
            Assert.NotNull(GitReach.FetchRefused(await ReachAsync(session, push: false)));
        }

        // A server is fetched from, and the repository itself (a branch that follows another branch of it).
        Git(root, "remote", "set-url", "origin", "https://server.example.invalid/a.git");
        Assert.Null(GitReach.FetchRefused(await ReachAsync(session, push: false)));
        Git(root, "config", "branch.main.remote", ".");
        Assert.Null(GitReach.FetchRefused(await ReachAsync(session, push: false)));

        // The way it ran: a fetch from the folder reads the objects the share holds; it has none of its own.
        if (share is not null)
        {
            Git(root, "config", "branch.main.remote", "origin");
            Git(root, "remote", "set-url", "origin", target);
            Assert.DoesNotContain(Directory.EnumerateFiles(Path.Combine(target, ".git", "objects"), "*", SearchOption.AllDirectories), file => !file.Contains(Path.Combine("objects", "info"), StringComparison.Ordinal));
            Git(root, "fetch", "-q", "origin");
            Assert.Equal(Git(store, "rev-parse", "main").Trim(), Git(root, "rev-parse", "origin/main").Trim());
        }
    }
}

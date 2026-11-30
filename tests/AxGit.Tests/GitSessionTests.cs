using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AxGit.Core;
using AxKit.Core;
using Xunit.Abstractions;

namespace AxGit.Tests;

/// <summary>
/// The session's rules (docs/axGIT/SPEC.md AG-1.6, the prune of 2026-11-30), against git itself, in repositories the
/// test makes: before the user's answer no git runs; after it, every git process runs no hook and none of the
/// programs of the repository's settings, as git itself lists them. A repository's program is a script that writes a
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
    /// and the .git's identity read without one. After the answer the same commands run, git reads the include, and
    /// no marker runs.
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

        // After the answer: every command runs, and no marker.
        Assert.True((await session.OpenAsync()).Ok);
        Git(root, "remote", "add", "origin", Path.Combine(_dir.Path, "unanswered-remote.git"));
        Git(_dir.Path, "init", "-q", "--bare", "unanswered-remote.git");
        Git(root, "push", "-q", "origin", "main");
        Git(root, "branch", "--set-upstream-to=origin/main");
        Ran(marks);
        await GitTests.EveryCommandAsync(root, "origin", (arguments, change) => change ? session.ChangeAsync(arguments, GitRunner.Short) : session.RunAsync(arguments, GitRunner.Short));
        Assert.NotEmpty(session.Record);
        Assert.Empty(Ran(marks));

        // The way it ran: a stage and a commit as a console makes them.
        File.AppendAllText(Path.Combine(root, "a.txt"), "again\n");
        Plain(root, null, "add", "-A");
        Plain(root, null, "commit", "-q", "-m", "plain");
        Assert.Contains("clean", Ran(marks));
    }

    // ---- The class: every program key and every hook, every command ----

    /// <summary>
    /// The class test (SPEC.md AG-1.6): a clone with a submodule and a remote of its own, in whose settings every key of
    /// <see cref="GitTrust.ProgramKeys"/> is set (a star as x) to a program that leaves a mark, some in an included
    /// file and some in the work tree's own settings file, its hooks folder in its work tree full of markers, its own
    /// core.unsetenvvars clearing the variables axGIT's settings travel in, and the submodule with settings of its own
    /// that no question of the clone's lists. Every command axGIT has, through the session as the window calls it. No
    /// mark comes, and every git process the session started carries the empty hooks folder and every event off
    /// (the hooks folder's question alone asks git without the empty folder), and every one after a settings question
    /// sets every program setting git listed from the repository's scopes to nothing. The half that shows the test can
    /// fail: the same commands with nothing set aside leave marks.
    /// </summary>
    [GitFact]
    public async Task Every_git_process_runs_no_hook_and_no_program_of_the_repositorys_settings()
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
            var included = Path.Combine(_dir.Path, name + "-included.cfg");
            var inclusions = new StringBuilder();
            var worktree = new StringBuilder();
            Git(root, "config", "extensions.worktreeConfig", "true");
            foreach (var key in GitTrust.ProgramKeys)
            {
                var setting = key.Replace("*", "x");
                var value = Marker(marks, setting);
                var first = setting.IndexOf('.');
                var last = setting.LastIndexOf('.');
                var section = last > first ? $"[{setting[..first]} \"{setting[(first + 1)..last]}\"]" : $"[{setting[..first]}]";
                var line = $"{section}\n\t{setting[(last + 1)..]} = {value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\n";
                if (setting == "core.hooksPath")
                {
                    MarkerHooks(Path.Combine(root, "tools", "hooks"), marks, "hook");
                    Git(root, "config", setting, "tools/hooks");
                }
                else if (setting == "hook.x.command")
                {
                    Git(root, "config", setting, value);
                    Git(root, "config", "hook.x.event", "pre-commit");
                }
                else if (setting is "filter.x.smudge" or "diff.x.textconv" or "core.sshCommand")
                {
                    inclusions.Append(line);
                }
                else if (setting is "core.pager" or "merge.x.driver")
                {
                    worktree.Append(line);
                }
                else
                {
                    Git(root, "config", setting, value);
                }
            }

            File.WriteAllText(included, inclusions.ToString());
            Git(root, "config", "include.path", included.Replace('\\', '/'));
            File.WriteAllText(Path.Combine(root, ".git", "config.worktree"), worktree.ToString());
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
            var left = Ran(marks);

            // Every process carries the hooks override; every one after a settings question sets every program of the repository's scopes git listed to nothing.
            var listed = GitRemote.Settings((await GitRunner.RunAsync(root, GitRemote.SettingsArguments, GitRunner.Short, environment: _env, gitDir: session.GitDir)).Output);
            var programs = GitTrust.RepositoryPrograms(listed).Select(setting => setting.Name).Where(program => !program.Equals("core.hookspath", StringComparison.OrdinalIgnoreCase) && !program.StartsWith("hook.", StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
            Assert.True(programs.Count >= GitTrust.ProgramKeys.Count - 2, $"git listed {programs.Count} programs of {GitTrust.ProgramKeys.Count}");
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

                if (arguments.SequenceEqual(GitRemote.SettingsArguments))
                {
                    continue;
                }

                var missed = programs.Where(program => !settings.Contains(new GitSetting(program, string.Empty))).ToList();
                if (missed.Count > 0)
                {
                    failures.Add($"git {string.Join(' ', arguments)}: not set to nothing: {string.Join(", ", missed)}");
                }
            }

            Assert.True(failures.Count == 0, string.Join("; ", failures));
            return left;
        }

        var aside = await OneAsync("class-aside", aside: true);
        Assert.True(aside.Length == 0, "Marks through axGIT: " + string.Join(", ", aside));
        var plain = await OneAsync("class-plain", aside: false);
        Assert.Contains(plain, mark => mark.StartsWith("hook-", StringComparison.Ordinal));
        // git prefers a filter's long-running process to its clean and smudge commands when both are set.
        Assert.Contains("filter.x.process", plain);
        Assert.Contains("submodule-clean", plain);
    }

    // ---- The harm cases of the review's rounds eight to twelve, as one theory ----

    /// <summary>One case: its name, the repository it made, what axGIT runs in it through the session, and the way it ran, as a console runs git.</summary>
    private sealed record HarmCase(string Name, string Root, Func<GitSession, Task> Act, Action Plainly);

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
            });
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
            });
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetShortPathNameW(string longPath, StringBuilder shortPath, int size);

    /// <summary>
    /// The harm cases the review's rounds eight to twelve found against axGIT's own reading of git's files (the
    /// reviewers' probes: an include through a junction, a symbolic link or a folder whose name differs in case alone,
    /// a hooks folder of the work tree by its short name, a switch that brings a hook, the forms of a smudge filter's
    /// command, a clean filter of <c>sh %f</c>, a program in the work tree, a hook of a repository Stage all makes a
    /// gitlink, a submodule's own filter, a repository's core.unsetenvvars, a hook of the settings beside a .exe), as one
    /// theory through <see cref="GitSession"/>: after the answer, no command runs a marker. Each case's control runs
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
                }));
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
                }));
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
                }));
        }

        // A hook of the settings whose command names a file with a .exe beside it (git 2.54 and later run it; 2.53 knows no such hooks).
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
                () => Plain(root, null, "commit", "-q", "--allow-empty", "-m", "plainly")));
        }

        var ran = new List<string>();
        var controls = new List<string>();
        foreach (var one in cases)
        {
            var marks = MarksOf(one.Root);
            Ran(marks);
            var session = new GitSession(one.Root, _env);
            var opened = await session.OpenAsync();
            if (opened.Ok)
            {
                await one.Act(session);
            }

            if (Ran(marks) is { Length: > 0 } left)
            {
                ran.Add($"{one.Name}: {string.Join(", ", left)}");
            }

            one.Plainly();
            if (Ran(marks).Length > 0)
            {
                continue;
            }

            // git itself refuses the repository here (the include through a folder whose name differs in case alone
            // is "bad config" to git 2.53 on this computer): nothing ran through axGIT, and the case cannot be shown to fail.
            if (!opened.Ok)
            {
                Console.WriteLine($"::warning title=axGIT's harm cases::git itself does not open {one.Name} here ({opened.FirstLine}): nothing ran through axGIT, and its control could not run either.");
                continue;
            }

            // The include through a folder whose name differs in case alone hangs on how this git resolves a relative
            // include in a case-sensitive folder: git 2.56.1 on the build computer follows none (2026-11-30), so no
            // test may require its control (a test never depends on git's version).
            if (one.Name.StartsWith("p12", StringComparison.Ordinal))
            {
                Console.WriteLine($"::warning title=axGIT's harm cases::plain git ran nothing through {one.Name}'s include here: nothing ran through axGIT, and the case cannot be shown to fail with this git.");
                continue;
            }

            controls.Add(one.Name);
        }

        Assert.True(ran.Count == 0, "Markers ran through axGIT: " + string.Join("; ", ran));
        // Every control leaves its marker, so that each case could fail.
        Assert.True(controls.Count == 0, "Cases whose control left no marker: " + string.Join(", ", controls));
    }

    // ---- Kept from before the prune: a partial clone, the pushes and fetches, Git LFS ----

    /// <summary>
    /// H1, D2: a partial clone fetched a missing object by itself on its first status, running the remote's upload
    /// program. Every run forbids the lazy fetch: the status fails with git's own words, and nothing runs.
    /// </summary>
    [GitFact]
    public async Task A_partial_clone_fetches_nothing_by_itself()
    {
        var origin = Origin("partial-origin");
        var root = Path.Combine(_dir.Path, "partial");
        Git(_dir.Path, "clone", "-q", "--filter=tree:0", "--no-checkout", "file://" + origin.Replace('\\', '/'), root);
        var marks = MarksOf(root);
        var program = _dir.File("upload.sh", $"#!/bin/sh\necho upload-pack >> \"{marks.Replace('\\', '/')}\"\nexec git-upload-pack \"$@\"\n");
        Git(root, "config", "remote.origin.uploadpack", $"sh \"{program.Replace('\\', '/')}\"");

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
    /// itself, a path elsewhere on this computer and a share. A fetch from a folder stays.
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

    /// <summary>D3: a fetch and a pull from a folder whose repository holds hooks and programs of its own run nothing of it, with git's upload program named on the command line.</summary>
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

    /// <summary>L5: core.hooksPath set in an included file is the hooks folder git names, and a push with Git LFS's pre-push hook there does not start.</summary>
    [GitFact]
    public async Task The_hooks_folder_of_an_inclusionsfile_is_the_one_git_names()
    {
        var root = Origin("included-hooks");
        var hooks = Directory.CreateDirectory(Path.Combine(_dir.Path, "included-hooks-folder")).FullName;
        File.WriteAllText(Path.Combine(hooks, "pre-push"), "#!/bin/sh\ncommand -v git-lfs >/dev/null 2>&1 || exit 2\ngit lfs pre-push \"$@\"\n");
        var included = _dir.File("hooks.cfg", $"[core]\n\thooksPath = {hooks.Replace('\\', '/')}\n");
        Git(root, "config", "include.path", included.Replace('\\', '/'));
        var session = await OpenedAsync(root);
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
}

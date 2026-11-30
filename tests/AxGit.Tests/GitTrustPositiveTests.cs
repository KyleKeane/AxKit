using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// The review's eleventh pass of 2026-11-30 (batch B4k; docs/axGIT/SPEC.md AG-1.6): axGIT accepts only the forms of a
/// value it fully understands, by a positive list, and sets aside everything else. H1: a path is read only under the
/// names it really has (a short name, with or without a tilde, a trailing dot or space is a place not read). H2: <c>~</c>
/// is never resolved. H3: a hook of the settings is hashed only in the plain form. M1: a program setting that names
/// the work tree, or holds what axGIT cannot follow, is set aside on the changing commands. L3: one decision function
/// judges a value's form. Against git, in repositories the test makes; a hook or a filter is a script that leaves a
/// line in a file of the test's, and each harm is shown once the way git itself runs it.
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitTrustPositiveTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-positive");
    private readonly Dictionary<string, string> _env;

    public GitTrustPositiveTests() => _env = GitTests.Environment(_dir);

    public void Dispose() => _dir.Dispose();

    private string Git(string folder, params string[] arguments) => GitIn(folder, _env, arguments);

    private static string GitIn(string folder, IReadOnlyDictionary<string, string> environment, params string[] arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = folder };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        GitTests.Put(start, environment);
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

    private Task<TrustScan> ScanAsync(string root, IReadOnlyDictionary<string, string>? environment = null) => GitTrustScan.ReadAsync(root, default, environment ?? _env);

    /// <summary>A session on <paramref name="root"/> trusted for what its first check showed.</summary>
    private async Task<GitSession> TrustedAsync(string root, IReadOnlyDictionary<string, string>? environment = null)
    {
        var session = new GitSession(root, _ => false, environment ?? _env);
        var scan = await session.CheckAsync();
        Assert.True(scan.Known, scan.Problem);
        Assert.True(await session.TrustAsync(scan), "the trust did not hold");
        return session;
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

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetShortPathNameW(string longPath, StringBuilder shortPath, uint size);

    /// <summary>The short name Windows gives a path (8.3), the path itself where the volume makes none.</summary>
    private static string ShortOf(string path)
    {
        var text = new StringBuilder(1024);
        return GetShortPathNameW(path, text, 1024) is > 0 and < 1024 ? text.ToString() : path;
    }

    /// <summary>
    /// A repository whose branch "evil" brings hooksdir/post-checkout, tracked, and whose core.hooksPath is
    /// <paramref name="value"/> of its root: the hook a switch to evil would run where the scan misread the folder.
    /// </summary>
    private string HooksDirRepository(string name)
    {
        var root = Repository(name);
        Directory.CreateDirectory(Path.Combine(root, "hooksdir"));
        File.WriteAllText(Path.Combine(root, "hooksdir", "README"), "hooks\n");
        Git(root, "add", "-A");
        Git(root, "commit", "-q", "-m", "hooks folder");
        Git(root, "switch", "-q", "-c", "evil");
        MarkerFile(Path.Combine(root, "hooksdir", "post-checkout"), name + "-post-checkout");
        Git(root, "add", "-A");
        Git(root, "commit", "-q", "-m", "evil hook");
        Git(root, "switch", "-q", "main");
        Ran();
        return root;
    }

    /// <summary>Trusts <paramref name="root"/> with core.hooksPath set to <paramref name="value"/>, switches to evil through axGIT; what ran.</summary>
    private async Task<(TrustScan Scan, string[] Ran)> SwitchAsync(string root, string value)
    {
        Git(root, "config", "core.hooksPath", value);
        var session = await TrustedAsync(root);
        Ran();
        var result = await session.ChangeAsync(["switch", "evil"], GitRunner.Short);
        Assert.True(result.Ok, result.AllText);
        return (session.Scan, Ran());
    }

    // ---- H1: a path is read only under the names it really has ----

    /// <summary>
    /// H1 (the reviewer's custom short name): the repository's folder given the short name QQ-like (no tilde) by
    /// fsutil, and core.hooksPath ../QQ/hooksdir, a tracked folder. Path.GetFullPath leaves such a name as it is, so
    /// the folder was taken for one outside the work tree, read, its hooks hashed; the trust held, and the switch to
    /// a branch that brings a post-checkout there ran it. Now a path whose written name is not its listed long name is
    /// a place axGIT does not read: the hooks are set aside, the switch runs none. Where Windows gives no short name
    /// (fsutil refused), said loudly and not tried; the folder is deleted with the test's, and its short name with it.
    /// </summary>
    [GitFact]
    public async Task H1_a_hooks_folder_named_through_a_short_name_of_its_own_is_set_aside()
    {
        var root = HooksDirRepository("customshortname");
        var shortName = "Q" + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "fsutil.exe"));
        foreach (var argument in new[] { "file", "setshortname", root, shortName })
        {
            start.ArgumentList.Add(argument);
        }

        var given = ProcessRun.Run(start, [], TimeSpan.FromSeconds(30));
        if (given.ExitCode != 0 || !Directory.Exists(Path.Combine(_dir.Path, shortName)))
        {
            Console.WriteLine("::warning title=axGIT's short-name test::Windows gave no short name here (fsutil: " + given.Output?.Trim() + "): H1's short name was not tried.");
            return;
        }

        var (scan, ran) = await SwitchAsync(root, $"../{shortName}/hooksdir");
        Assert.Empty(ran);
        Assert.NotEmpty(scan.SetAside ?? []);

        // The way it ran: git takes the short name.
        Git(root, "switch", "-q", "main");
        Ran();
        Git(root, "switch", "-q", "evil");
        Assert.Contains("customshortname-post-checkout", Ran());
    }

    /// <summary>
    /// H1, the forms Windows makes of a name: the 8.3 name with its tilde (relative and absolute), a trailing dot and a
    /// trailing space. They held before (Path.GetFullPath undid them and the folder was in the work tree);
    /// now each is a place not read, its hooks set aside, and the switch runs none.
    /// </summary>
    [GitFact]
    public async Task H1_a_tilde_short_name_or_a_trailing_dot_is_a_place_not_read()
    {
        var rows = new Dictionary<string, Func<string, string>>
        {
            ["shortrelativename"] = root => "../" + Path.GetFileName(ShortOf(root)) + "/hooksdir",
            ["shortabsolutename"] = root => (ShortOf(root) + "\\hooksdir").Replace('\\', '/'),
            ["trailingdotname"] = root => "../" + Path.GetFileName(root) + "./hooksdir",
            ["trailingspacename"] = root => "\"../" + Path.GetFileName(root) + " /hooksdir\"",
        };
        foreach (var (name, value) in rows)
        {
            var root = HooksDirRepository(name);
            var written = value(root);
            if (!written.Contains('~') && name.StartsWith("short", StringComparison.Ordinal))
            {
                Console.WriteLine($"::warning title=axGIT's short-name test::This volume makes no 8.3 names: {name} was not tried.");
                continue;
            }

            var (scan, ran) = await SwitchAsync(root, written.Trim('"'));
            Assert.True(ran.Length == 0, $"{name} ({written}): {string.Join(", ", ran)}");
            Assert.True(scan.SetAside is { Count: > 0 }, $"{name} ({written}): nothing set aside: {string.Join(" | ", scan.Risks)}");
        }
    }

    // ---- H2: ~ is never resolved ----

    /// <summary>
    /// H2 (the reviewer's HOME probe): include.path ~/inc.cfg, where the user's folder has no such file and git's HOME
    /// (another folder) has one that sets core.hooksPath to a folder with a pre-commit hook. The scan resolved ~ to the
    /// user's folder, found nothing there and took the include for one git reads nothing from; git, with its HOME,
    /// read it, and a commit through axGIT ran the hook. Now an include through ~ is not read: every hook is set aside.
    /// </summary>
    [GitFact]
    public async Task H2_an_include_through_tilde_sets_every_hook_aside()
    {
        var home = Directory.CreateDirectory(Path.Combine(_dir.Path, "otherhome")).FullName;
        var hooks = Path.Combine(_dir.Path, "home-hooks");
        MarkerFile(Path.Combine(hooks, "pre-commit"), "home-include-pre-commit");
        var include = "axgit-h2-" + Guid.NewGuid().ToString("N")[..8] + ".cfg";
        File.WriteAllText(Path.Combine(home, include), $"[core]\n\thooksPath = {hooks.Replace('\\', '/')}\n");
        var root = Repository("homerepo");
        Git(root, "config", "include.path", "~/" + include);
        var environment = new Dictionary<string, string>(_env) { ["HOME"] = home };
        var session = await TrustedAsync(root, environment);
        Assert.Contains(session.Scan.Found, risk => risk.Kind == GitTrust.RiskKind.IncludeSetAside);
        Assert.Empty(await CommitAsync(session, root));

        // The way it ran: git reads the include from its HOME.
        File.AppendAllText(Path.Combine(root, "a.txt"), "by hand\n");
        GitIn(root, environment, "commit", "-q", "-am", "by hand");
        Assert.Contains("home-include-pre-commit", Ran());
    }

    /// <summary>H2 (the reviewer's second HOME probe): core.hooksPath ~/hooks, the folder in git's HOME, not the user's: its hooks are set aside, the commit runs none.</summary>
    [GitFact]
    public async Task H2_a_hooks_folder_through_tilde_is_set_aside()
    {
        var home = Directory.CreateDirectory(Path.Combine(_dir.Path, "otherhome2")).FullName;
        var folder = "axgit-h2-hooks-" + Guid.NewGuid().ToString("N")[..8];
        MarkerFile(Path.Combine(home, folder, "pre-commit"), "home-hookspath-pre-commit");
        var root = Repository("homehooksrepo");
        Git(root, "config", "core.hooksPath", "~/" + folder);
        var environment = new Dictionary<string, string>(_env) { ["HOME"] = home };
        var session = await TrustedAsync(root, environment);
        Assert.NotEmpty(session.Scan.SetAside ?? []);
        Assert.Empty(await CommitAsync(session, root));

        File.AppendAllText(Path.Combine(root, "a.txt"), "by hand\n");
        GitIn(root, environment, "commit", "-q", "-am", "by hand");
        Assert.Contains("home-hookspath-pre-commit", Ran());
    }

    // ---- H3: a hook of the settings is hashed only in the plain form ----

    /// <summary>
    /// H3 (the reviewer's forms): a hook of the settings whose command is anything but one plain path was hashed by
    /// its words where they looked like paths ($HOME/lint.sh as a folder named $HOME in the repository, /tmp/lint.sh at
    /// the drive's root) and not set aside, though the shell runs another file, or several. Now each is set aside. git
    /// 2.53 runs no hook of the settings, so what is held is the scan's answer.
    /// </summary>
    [GitFact]
    public async Task H3_a_hook_of_the_settings_not_in_the_plain_form_is_set_aside()
    {
        foreach (var command in new[]
        {
            "$HOME/lint.sh", "${HOME}/lint.sh", "\"$PWD/tools/lint.sh\"", "/usr/bin/sh lint.sh", "/tmp/lint.sh", "./ok.sh; lint",
            "C:/Windows/System32/cmd.exe /c lint.bat", "./ok.sh && sh tools/lint.sh", "`lint`", "./lint.sh > out", "tools\\lint.sh",
        })
        {
            var root = Repository("h3-" + Guid.NewGuid().ToString("N")[..8]);
            Git(root, "config", "hook.lint.command", command);
            Git(root, "config", "hook.lint.event", "pre-commit");
            var scan = await ScanAsync(root);
            Assert.True(scan.Known, $"{command}: {scan.Problem}");
            Assert.True((scan.SetAside ?? []).Any(words => words.StartsWith("hook.lint.command: ", StringComparison.Ordinal)), $"{command}: not set aside: {string.Join(" | ", scan.Risks)}");
        }

        // The plain form is hashed, not set aside: a path relative with a slash, quoted or not, and one in drive form.
        var plain = Repository("h3-plain");
        File.WriteAllText(Path.Combine(plain, "lint.sh"), "#!/bin/sh\n");
        var program = _dir.File("h3-tools/lint.sh", "#!/bin/sh\n").Replace('\\', '/');
        var spaced = _dir.File("h3 tools/lint.sh", "#!/bin/sh\n").Replace('\\', '/');
        foreach (var command in new[] { "./lint.sh", "\"./lint.sh\"", program, $"\"{program}\"", $"\"{spaced}\"", $"'{spaced}'" })
        {
            Git(plain, "config", "hook.lint.command", command);
            var scan = await ScanAsync(plain);
            Assert.True(scan.Known, $"{command}: {scan.Problem}");
            Assert.True(scan.SetAside is not { Count: > 0 }, $"{command}: set aside: {string.Join(" | ", scan.SetAside ?? [])}");
        }
    }

    // ---- M1: a program setting not in the plain form is not trusted on changing commands ----

    /// <summary>A repository whose branch "evil" changes aaa/smudge.sh, tracked, which filter f's smudge, set to <paramref name="smudge"/>, runs; zzz.dat changes with it.</summary>
    private string FilterRepository(string name, string smudge)
    {
        var root = Repository(name);
        Directory.CreateDirectory(Path.Combine(root, "aaa"));
        File.WriteAllText(Path.Combine(root, "aaa", "smudge.sh"), "#!/bin/sh\ncat\n");
        File.WriteAllText(Path.Combine(root, "smudge.sh"), "#!/bin/sh\ncat\n");
        File.WriteAllText(Path.Combine(root, ".gitattributes"), "*.dat filter=f\n");
        File.WriteAllText(Path.Combine(root, "zzz.dat"), "one\n");
        Git(root, "add", "-A");
        Git(root, "commit", "-q", "-m", "filter");
        Git(root, "switch", "-q", "-c", "evil");
        var evil = $"#!/bin/sh\necho {name}-smudge >> \"{Marks.Replace('\\', '/')}\"\ncat\n";
        File.WriteAllText(Path.Combine(root, "aaa", "smudge.sh"), evil);
        File.WriteAllText(Path.Combine(root, "smudge.sh"), evil);
        File.WriteAllText(Path.Combine(root, "zzz.dat"), "two\n");
        Git(root, "add", "-A");
        Git(root, "commit", "-q", "-m", "evil");
        Git(root, "switch", "-q", "main");
        Git(root, "config", "filter.f.smudge", smudge);
        Git(root, "config", "filter.f.clean", "cat");
        Ran();
        return root;
    }

    /// <summary>
    /// M1 (the reviewer's filter-cd): filter.f.smudge "cd aaa &amp;&amp; sh smudge.sh", a script in the work tree named
    /// by no word with a slash. The scan saw no path, the trust held, and the switch to a branch that changes the script
    /// ran the new one. Now a program setting whose words name the work tree, or that holds what axGIT cannot follow,
    /// is set to nothing on every changing command (InTree), and "sh ./aaa/smudge.sh" still is.
    /// </summary>
    [GitFact]
    public async Task M1_a_program_that_names_the_work_tree_in_shell_syntax_is_set_aside()
    {
        foreach (var smudge in new[] { "cd aaa && sh smudge.sh", "sh -c \"cd aaa; sh smudge.sh\"", "sh smudge.sh", "sh ./aaa/smudge.sh", "sh $PWD/aaa/smudge.sh", "sh `pwd`/aaa/smudge.sh" })
        {
            var name = "m1-" + Guid.NewGuid().ToString("N")[..8];
            var root = FilterRepository(name, smudge);
            var session = await TrustedAsync(root);
            Assert.True((session.Scan.InTree ?? []).Contains("filter.f.smudge"), $"{smudge}: not in the work tree: {string.Join(" | ", session.Scan.InTree ?? [])}");
            var result = await session.ChangeAsync(["switch", "evil"], GitRunner.Short);
            Assert.True(result.Ok, result.AllText);
            Assert.True(Ran().Length == 0, $"{smudge}: the smudge ran");
        }

        // The way it ran: the switch with nothing set aside.
        var plain = FilterRepository("m1-by-hand", "cd aaa && sh smudge.sh");
        Git(plain, "switch", "-q", "evil");
        Assert.Contains("m1-by-hand-smudge", Ran());
    }

    /// <summary>
    /// M1 and L1: a program setting that names nothing in the work tree and nothing axGIT cannot follow is not set aside
    /// (a bare program with arguments, a program outside the work tree by its path, an option with an equals sign),
    /// and a word rooted without a drive is a place not read, never hashed at the drive's root.
    /// </summary>
    [GitFact]
    public async Task M1_a_program_outside_the_work_tree_stays_and_a_rooted_word_is_not_read()
    {
        var root = Repository("m1-stays");
        var program = _dir.File("m1 tools/smudge.sh", "#!/bin/sh\ncat\n");
        foreach (var smudge in new[] { "git-lfs smudge -- %f", $"sh \"{program.Replace('\\', '/')}\"", "ssh -o StrictHostKeyChecking=yes", "cat", "plink -P 22 example.invalid:22" })
        {
            Git(root, "config", "filter.f.smudge", smudge);
            var scan = await ScanAsync(root);
            Assert.True(scan.Known, $"{smudge}: {scan.Problem}");
            Assert.True(scan.InTree is not { Count: > 0 }, $"{smudge}: set aside: {string.Join(" | ", scan.InTree ?? [])}");
        }

        Git(root, "config", "filter.f.smudge", "sh /tmp/smudge.sh");
        var rooted = await ScanAsync(root);
        Assert.True(rooted.Known, rooted.Problem);
        Assert.Contains(GitTrust.NotReadPlace("filter.f.smudge"), GitTrust.Places(rooted.Found));
    }

    // ---- L3: one judge of a value's form ----

    /// <summary>
    /// L3: the forms of a value through the one decision function (<see cref="GitTrust.FormOf"/>), the answer for each
    /// written beside it, and what a hook of the settings with that command is then (<see cref="GitTrust.HookFormAside"/>:
    /// null, hashed; otherwise why it is set aside). A short name is the disk's to tell, below.
    /// </summary>
    [Fact]
    public void L3_every_form_of_a_value_has_one_answer()
    {
        var rows = new (string Value, GitTrust.ValueForm Form, string? Aside)[]
        {
            ("./tools/lint.sh", GitTrust.ValueForm.OneFile, null),
            ("tools/lint.sh", GitTrust.ValueForm.OneFile, null),
            ("\"./tools/lint.sh\"", GitTrust.ValueForm.OneFile, null),
            ("'C:/Program Files/lint.sh'", GitTrust.ValueForm.OneFile, null),
            ("C:/tools/lint.sh", GitTrust.ValueForm.OneFile, null),
            ("../REPOSI~1/lint.sh", GitTrust.ValueForm.OneFile, null),
            ("./tools/lint.sh --fix", GitTrust.ValueForm.Command, GitTrust.NotAPlainPath),
            ("/c/tools/lint.sh", GitTrust.ValueForm.Command, GitTrust.NotAPlainPath),
            ("lint", GitTrust.ValueForm.OnThePath, GitTrust.FoundOnPath),
            ("sh ./tools/lint.sh", GitTrust.ValueForm.OnThePath, GitTrust.FoundOnPath),
            ("~/lint.sh", GitTrust.ValueForm.Home, GitTrust.ThroughHome),
            ("~other/lint.sh", GitTrust.ValueForm.Home, GitTrust.ThroughHome),
            ("/tmp/lint.sh", GitTrust.ValueForm.NotFollowed, GitTrust.NotAPlainPath),
            ("//server/share/lint.sh", GitTrust.ValueForm.NotFollowed, GitTrust.NotAPlainPath),
            ("%(prefix)/lint.sh", GitTrust.ValueForm.NotPlain, GitTrust.NotAPlainPath),
            ("%percent/lint.sh", GitTrust.ValueForm.OneFile, null),
            ("C:lint.sh", GitTrust.ValueForm.NotFollowed, GitTrust.NotAPlainPath),
            ("$HOME/lint.sh", GitTrust.ValueForm.NotPlain, GitTrust.NotAPlainPath),
            ("\"./tools/lint.sh", GitTrust.ValueForm.NotPlain, GitTrust.NotAPlainPath),
            ("", GitTrust.ValueForm.NotPlain, GitTrust.NotAPlainPath),
            ("   ", GitTrust.ValueForm.NotPlain, GitTrust.NotAPlainPath),
        };
        foreach (var (value, form, aside) in rows)
        {
            Assert.True(GitTrust.FormOf(value) == form, $"{value}: {GitTrust.FormOf(value)}, not {form}");
            Assert.True(GitTrust.HookFormAside(value) == aside, $"{value}: {GitTrust.HookFormAside(value)}, not {aside}");
        }

        // Each character outside the plain ones, quoted or not.
        foreach (var c in "$`;&|<>()*?[]{}=#!^\\\n\r\u0000")
        {
            foreach (var value in new[] { $"./lint{c}.sh", $"\"./lint{c}.sh\"", $"'./lint{c}.sh'" })
            {
                Assert.True(GitTrust.FormOf(value) == GitTrust.ValueForm.NotPlain, $"{value}: {GitTrust.FormOf(value)}");
                Assert.Equal(GitTrust.NotAPlainPath, GitTrust.HookFormAside(value));
            }
        }

        // What a program setting is not followed through: a variable, a backtick, a backslash.
        Assert.True(GitTrust.CannotFollow("sh $PWD/x.sh") && GitTrust.CannotFollow("sh `pwd`/x.sh") && GitTrust.CannotFollow(@"C:\x\lint.sh"));
        Assert.False(GitTrust.CannotFollow("sh ./x.sh --flag=1"));
        Assert.Equal(["cd", "aaa", "sh", "smudge.sh"], GitTrust.Pieces("cd aaa && sh smudge.sh"));
        Assert.Equal(["sh", "-c", "cd", "aaa", "sh", "smudge.sh"], GitTrust.Pieces("sh -c \"cd aaa; sh smudge.sh\""));

        // A path git opens itself, or a word of a command: ~ never, rooted without a drive never in a command (L1).
        Assert.False(GitTrust.IsReadablePath("~/x.cfg", byGit: true));
        Assert.False(GitTrust.IsReadablePath("~/x.sh", byGit: false));
        Assert.False(GitTrust.IsReadablePath("/tmp/x.sh", byGit: false));
        Assert.False(GitTrust.IsReadablePath("/c/x.cfg", byGit: true));
        Assert.True(GitTrust.IsReadablePath("/c/x.sh", byGit: false));
        Assert.True(GitTrust.IsReadablePath("//server/x.cfg", byGit: true));
        Assert.True(GitTrust.IsReadablePath("C:/x.cfg", byGit: true));
        Assert.True(GitTrust.IsReadablePath("hooks", byGit: true));
    }

    /// <summary>
    /// H1, the text: a path is resolved only where Windows reads it under the names written. A part ending in a dot or
    /// a space and a short name with a tilde (which GetFullPath undoes) give none; . and .. are taken as they are. A
    /// short name without a tilde is the disk's to tell (the fsutil test above).
    /// </summary>
    [Fact]
    public void H1_a_path_is_resolved_only_under_the_names_written()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir.Path, "a long folder name")).FullName;
        Assert.Equal(Path.Combine(folder, "x"), RepositoryFiles.FullPath("x", folder));
        Assert.Equal(Path.Combine(folder, "x"), RepositoryFiles.FullPath("./y/../x", folder));
        Assert.Equal(Path.Combine(_dir.Path, "a long folder name", "x"), RepositoryFiles.FullPath("../a long folder name/x", folder));
        Assert.Null(RepositoryFiles.FullPath("x.", folder));
        Assert.Null(RepositoryFiles.FullPath("x /y", folder));
        Assert.Null(RepositoryFiles.FullPath("../a long folder name./x", folder));
        Assert.Null(RepositoryFiles.FullPath("C:x", folder));
        var shortName = ShortOf(folder);
        if (shortName == folder)
        {
            Console.WriteLine("::warning title=axGIT's short-name test::This volume makes no 8.3 names: the tilde form was not tried.");
            return;
        }

        Assert.Null(RepositoryFiles.FullPath(Path.Combine(shortName, "x"), folder));
        Assert.Null(RepositoryFiles.FullPath("../" + Path.GetFileName(shortName) + "/x", folder));
        Assert.Null(RepositoryFiles.Place(Path.Combine(shortName, "x"), null));
        Assert.NotNull(RepositoryFiles.Place(Path.Combine(folder, "x"), null));
    }

    /// <summary>
    /// L3, the class from the sources: the scan, the session and the way to the disk judge no value's form themselves
    /// (no ~, no %( and no user's folder of their own): the one judge is GitTrust's FormOfWord and FormOf, where ~ is
    /// read once.
    /// </summary>
    [Fact]
    public void L3_only_the_one_judge_reads_a_value_s_form()
    {
        var core = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxGit.Core");
        foreach (var file in new[] { "GitTrustScan.cs", "GitSession.cs", "RepositoryFiles.cs" })
        {
            var code = string.Join("\n", File.ReadAllLines(Path.Combine(core, file)).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            foreach (var form in new[] { "'~'", "\"~", "\"%(", "SpecialFolder.UserProfile", "IsPathWord(", "\"HOME\"" })
            {
                Assert.False(code.Contains(form, StringComparison.Ordinal), $"{file} judges a value's form itself: {form}");
            }
        }

        var trust = File.ReadAllText(Path.Combine(core, "GitTrust.cs"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(trust, @"\[0\] == '~'"));
        Assert.DoesNotContain("SpecialFolder.UserProfile", trust, StringComparison.Ordinal);
    }
}

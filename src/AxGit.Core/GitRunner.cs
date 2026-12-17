using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AxKit.Core;

namespace AxGit.Core;

/// <summary>
/// What one git command gave back: the exit code, what it printed and what it complained. <see cref="TimedOut"/>:
/// git was stopped at the time limit, so the exit code is -1, the output is what it had printed until then, a part,
/// and the run is never <see cref="Ok"/>. <see cref="OutputHeldOpen"/>: git itself finished, with its own exit code
/// and all of its output, and only a program it started (a signing agent, a hook's daemon) kept the output open
/// until the limit; the complaint says so after git's own.
///
/// What goes to the log or to the user is the complaint, <see cref="FirstLine"/> and <see cref="AllText"/>, and
/// none of the three ever holds the sign-in of an address (<see cref="GitRemote.WithoutSignIn"/>: git names a remote
/// it does not know with its whole address, the user and the password in it, and the first line of a failed command
/// is written to the log). <see cref="Output"/> is as git printed it, for the parsers and for a file's own text.
/// </summary>
public sealed record GitResult(int ExitCode, string Output, string Error, bool TimedOut = false, bool OutputHeldOpen = false)
{
    /// <summary>What git complained, without the sign-in of any address in it.</summary>
    public string Error { get; init; } = GitRemote.WithoutSignIn(Error);

    /// <summary>Nothing ran: the session refused the command (<see cref="GitSession.NotOpened"/>, <see cref="GitTrust.NotOpenedFor"/>), and <see cref="Error"/> says why.</summary>
    public bool NotRun { get; init; }

    /// <summary>The hooks a changing command did not run of what git listed for it, in words (<see cref="GitTrust.NotRun"/>): "the pre-commit hook", "the hook lint". Empty for a read.</summary>
    public IReadOnlyList<string> Skipped { get; init; } = [];

    /// <summary>git ran to its own end and gave exit code 0; never true for a run stopped at the time limit.</summary>
    public bool Ok => ExitCode == 0 && !TimedOut;

    /// <summary>The first line of the complaint, or of the output when git complained in none; "git failed" when there is nothing.</summary>
    public string FirstLine
    {
        get
        {
            foreach (var text in new[] { Error, Output })
            {
                foreach (var line in text.Split('\n'))
                {
                    var trimmed = line.Trim();
                    if (trimmed.Length > 0)
                    {
                        return GitRemote.WithoutSignIn(trimmed);
                    }
                }
            }

            return "git failed";
        }
    }

    /// <summary>Everything git said, the complaint first, for a notice.</summary>
    public string AllText => string.Join("\n", new[] { Error.Trim(), GitRemote.WithoutSignIn(Output.Trim()) }.Where(text => text.Length > 0));
}

/// <summary>One setting git is run with: its name as git lists it, and the value (an empty one for none, <c>fetch.bundleURI=</c>).</summary>
public sealed record GitSetting(string Name, string Value);

/// <summary>git is not on the PATH (SPEC.md AG-1.5).</summary>
public sealed class GitNotFoundException(string message, Exception inner) : Exception(message, inner);

/// <summary>
/// git is on this computer and did not start (SPEC.md AG-1.5c): Windows refused the start (access denied, a program a
/// policy blocks, a file that is no program), or axKit's own door did, in a run through axKit Tools the user was not
/// asked about (<see cref="ToolDoor.StartProgram"/>; <see cref="ByAxKitTools"/>, whose refusal that run says itself).
/// The message is the reason. Never <see cref="GitNotFoundException"/>: for that the window says git is missing,
/// offers its install and turns every git command off.
/// </summary>
public sealed class GitNotStartedException(string message, bool byAxKitTools, Exception inner) : Exception(message, inner)
{
    /// <summary>Whether axKit's own door refused the start, and no refusal of Windows'.</summary>
    public bool ByAxKitTools { get; } = byAxKitTools;
}

/// <summary>
/// Runs the git program (SPEC.md AG-1.5, AG-D2): one process per command, in the repository, with colour and path
/// quoting off and no terminal prompts, both streams read in UTF-8 on background tasks, a timeout that kills the
/// process. The window calls it with the argument lists the parsers give.
/// </summary>
public static class GitRunner
{
    public static readonly TimeSpan Short = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan Long = TimeSpan.FromMinutes(10);

    /// <summary>Windows' two errors of a start for a program that is not there (ERROR_FILE_NOT_FOUND, ERROR_PATH_NOT_FOUND): git is missing (<see cref="GitNotFoundException"/>). Every other error of a start is of a git that is there (<see cref="GitNotStartedException"/>).</summary>
    private const int FileNotFound = 2;
    private const int PathNotFound = 3;

    /// <summary>The program run: git, in Git for Windows' install folder or else on the PATH (AG-1.5); the tests point it at a fake git.cmd of their own.</summary>
    public static string Program
    {
        // The agreement is for Git by its name, so Git for Windows' own folder under Program Files, which only
        // an administrator can write, comes before the PATH, and PATH folders off this computer are passed over.
        // Security rule SR-45: Every program axKit starts is named by its full path.
        // Never a bare name that Windows would look for in the current folder first; with no git anywhere, Git
        // for Windows' usual place, whose absence gives "git is not installed".
        get => _program ?? SystemPrograms.Installed("git.exe", InstallFolders) ?? Path.Combine(InstallFolders[0], "git.exe");
        set => _program = value;
    }

    /// <summary>Where Git for Windows puts git.exe when it is installed for the whole computer: <c>Git\cmd</c> under Program Files and Program Files (x86).</summary>
    public static IReadOnlyList<string> InstallFolders { get; } = SystemPrograms.ProgramFilesFolders("Git", "cmd");

    private static string? _program;

    /// <summary>
    /// The whole argument list of a command: the repository, the fixed configuration, then
    /// <paramref name="arguments"/>. The repository is named three times: <c>-C</c> the root, <c>--git-dir</c> the
    /// git folder that was read (<paramref name="gitDir"/>, <c>.git</c> under the root when none is given) and
    /// <c>--work-tree</c> the root, so that git looks for no repository of its own: run in a folder whose <c>.git</c>
    /// it did not take for one, git would go up to the repository above and run its hooks.
    /// The fixed configuration, for every run in every repository: a repository's
    /// file monitor never runs (it would on every <c>git status</c>), nor the <c>ext::</c> transport, which runs a
    /// command named in a remote's address, nor git's automatic maintenance after a commit or
    /// a fetch (it runs the program of <c>gc.recentObjectsHook</c>, a setting with several values, which an empty
    /// one does not set aside; a repository is tidied by git in a console, or by <c>git maintenance</c>). The
    /// variables Git for Windows clears for the programs it starts are its own default alone,
    /// <c>core.unsetenvvars=PERL5LIB</c>, so that a repository's own core.unsetenvvars cannot clear what axGIT gives
    /// through the environment (it would clear <c>GIT_CONFIG_COUNT</c>); and no fetch, pull or push follows an http
    /// redirect to another server than the one the reminder named. Git goes into no submodule by itself
    /// (<c>submodule.recurse=false</c>; the status and a diff are told <c>--ignore-submodules=dirty</c>, fetch, pull and
    /// push <c>--no-recurse-submodules</c>): a submodule's settings are its own, which the question before each command
    /// does not list, so git never runs in one for axGIT. For the user's own settings too, which stay in force: a
    /// diff of a submodule is its two commits alone (<c>diff.submodule=short</c>; otherwise <c>diff</c> would start
    /// git inside the submodule, with its own <c>diff.external</c>), a status lists no summary of one
    /// (<c>status.submoduleSummary=false</c>), and a fetch reaches no bundle server besides the remote
    /// (<c>fetch.bundleURI=</c>, empty: none). What turns the hooks off is no argument: it goes through the
    /// environment (<see cref="SetOverrides"/>). Pure, tested.
    /// </summary>
    public static IReadOnlyList<string> Command(string? repository, string? gitDir, IReadOnlyList<string> arguments, bool findRepository = false)
    {
        var list = new List<string>();
        if (repository is not null)
        {
            list.Add("-C");
            list.Add(repository);
            if (!findRepository)
            {
                list.Add("--git-dir=" + (gitDir ?? Path.Combine(repository, ".git")));
                list.Add("--work-tree=" + repository);
            }
        }

        // Security rule SR-57: Every git axGIT starts runs with fixed settings on its command line.
        list.AddRange(["-c", "core.quotepath=false", "-c", "color.ui=never", "-c", "core.fsmonitor=false", "-c", "protocol.ext.allow=never", "-c", "maintenance.auto=false", "-c", "gc.auto=0",
            "-c", "core.unsetenvvars=PERL5LIB", "-c", "http.followRedirects=false", "-c", "submodule.recurse=false",
            "-c", "diff.submodule=short", "-c", "status.submoduleSummary=false", "-c", "fetch.bundleURI="]);
        list.AddRange(arguments);
        return list;
    }

    /// <summary>How many settings the environment gives git: git reads <c>GIT_CONFIG_KEY_0</c> and <c>GIT_CONFIG_VALUE_0</c> up to this number.</summary>
    private const string OverrideCount = "GIT_CONFIG_COUNT";

    /// <summary>
    /// Puts <paramref name="overrides"/> into a run's environment as git reads settings from it
    /// (<c>GIT_CONFIG_COUNT</c>, <c>GIT_CONFIG_KEY_n</c>, <c>GIT_CONFIG_VALUE_n</c>), after any the user's own
    /// environment holds. A name is given whole there, whatever it holds: as an argument, <c>-c name=value</c>, a
    /// name with an equals sign in its middle part (<c>filter.a=b.clean</c>) is cut at the wrong sign and sets
    /// nothing aside (tried with git 2.53). git counts these as the command's own settings, after every file's,
    /// and its runs inside a submodule get them too. Pure, tested.
    /// </summary>
    public static void SetOverrides(IDictionary<string, string?> environment, IReadOnlyList<GitSetting> overrides)
    {
        if (overrides.Count == 0)
        {
            return;
        }

        var at = environment.TryGetValue(OverrideCount, out var held) && int.TryParse(held, out var count) && count > 0 ? count : 0;
        foreach (var setting in overrides)
        {
            environment[$"GIT_CONFIG_KEY_{at}"] = setting.Name;
            environment[$"GIT_CONFIG_VALUE_{at}"] = setting.Value;
            at++;
        }

        environment[OverrideCount] = at.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// What every run of git gets in its environment, whatever the repository and whether it is trusted. No
    /// prompts a terminal would show, English messages, no pager. And nothing reached that the user was not asked
    /// about (rule 8): <c>GIT_NO_LAZY_FETCH</c>, so that git never fetches a missing object of a partial clone by
    /// itself (on a status, a diff or a show it would run the remote's upload program and reach the remote, with
    /// nobody asked: a missing object is git's error, said as it is; git before 2.44 does not know
    /// the variable); <c>GIT_LFS_SKIP_SMUDGE</c>, so that Git LFS fetches no file on a switch or pull (it would post
    /// to the host a tracked <c>.lfsconfig</c> names), the files staying pointer
    /// files; and <c>GIT_LFS_SKIP_PUSH</c>, so that its hook sends nothing on a push (it would send to that host too;
    /// axGIT refuses such a push before it starts, AG-5.4).
    /// </summary>
    public static readonly IReadOnlyList<(string Name, string Value)> FixedEnvironment =
    [
        ("GIT_TERMINAL_PROMPT", "0"),
        ("LC_ALL", "C.UTF-8"),
        ("GIT_PAGER", "cat"),
        ("GIT_NO_LAZY_FETCH", "1"),
        ("GIT_LFS_SKIP_SMUDGE", "1"),
        ("GIT_LFS_SKIP_PUSH", "1"),
    ];

    /// <summary>
    /// git's own variables that name a repository's folders, its index, its object stores or a namespace in it:
    /// taken out of every run in a repository, whatever the environment axKit was started with or the caller holds,
    /// so that git works on the folders axGIT read and no other. With GIT_DIR naming another repository, Stage all
    /// would run that repository's hook. And <c>GIT_CONFIG</c>: with it, <c>git config --list</c> lists that one file
    /// alone, so that the question before each command would see none of the repository's settings while every
    /// other command reads them. <c>GIT_CONFIG_GLOBAL</c> and <c>GIT_CONFIG_SYSTEM</c> stay: they name the user's
    /// own files, which every command reads and the question lists as the user's; a file of theirs that lies inside
    /// the repository counts as the repository's (<see cref="GitTrust.OfRepository"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> RepositoryVariables =
        ["GIT_DIR", "GIT_WORK_TREE", "GIT_COMMON_DIR", "GIT_INDEX_FILE", "GIT_OBJECT_DIRECTORY", "GIT_ALTERNATE_OBJECT_DIRECTORIES", "GIT_NAMESPACE", "GIT_CONFIG"];

    /// <summary>What asks git for its version: <c>git --version</c>, which reads no repository and runs nothing.</summary>
    public static readonly IReadOnlyList<string> VersionArguments = ["--version"];

    /// <summary>
    /// The oldest git axGIT runs: 2.44, the first that knows <c>GIT_NO_LAZY_FETCH</c> (<see cref="FixedEnvironment"/>);
    /// an older one fetches what a partial clone left out by itself, reaching the remote on a status or a diff.
    /// </summary>
    public static readonly Version Oldest = new(2, 44);

    /// <summary>
    /// git's version from what <c>git --version</c> printed: the first two numbers after "git version", in every form
    /// git prints ("git version 2.53.0.windows.2", "git version 2.39.5 (Apple Git-154)", "git version 2.45.0.rc1");
    /// null when there is none. Pure, tested.
    /// </summary>
    public static Version? VersionOf(string printed)
    {
        var match = System.Text.RegularExpressions.Regex.Match(printed, @"^\s*git version (\d{1,9})\.(\d{1,9})(\D|$)");
        return match.Success ? new Version(int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)) : null;
    }

    /// <summary>Whether what <c>git --version</c> printed names a git axGIT runs (<see cref="Oldest"/> or later); false when it names no version.</summary>
    public static bool RunsWith(string printed) => VersionOf(printed) is { } version && version >= Oldest;

    /// <summary>
    /// A run's environment (pure, tested): the process's own, then <paramref name="caller"/>'s, then
    /// <see cref="FixedEnvironment"/>. In a repository (<paramref name="repository"/>), without
    /// <see cref="RepositoryVariables"/>, and with <c>GIT_CEILING_DIRECTORIES</c> the folder above it, so that git,
    /// and any git a program it starts runs, looks for no repository above the one axGIT read.
    /// </summary>
    public static void SetEnvironment(IDictionary<string, string?> environment, string? repository, IReadOnlyDictionary<string, string>? caller)
    {
        foreach (var (name, value) in caller ?? new Dictionary<string, string>())
        {
            environment[name] = value;
        }

        foreach (var (name, value) in FixedEnvironment)
        {
            environment[name] = value;
        }

        if (repository is null)
        {
            return;
        }

        foreach (var name in RepositoryVariables)
        {
            environment.Remove(name);
        }

        if (Path.GetDirectoryName(Path.GetFullPath(repository)) is { } above)
        {
            environment["GIT_CEILING_DIRECTORIES"] = above;
        }
        else
        {
            environment.Remove("GIT_CEILING_DIRECTORIES");
        }
    }

    /// <summary>
    /// One git command. <paramref name="gitDir"/>: the git folder that was read. <paramref name="overrides"/>:
    /// what is set aside. <paramref name="environment"/>: variables of the caller's for this run alone, put in after
    /// the process's own (the tests' settings files, the parser's <c>GIT_DIR</c>; never process-wide).
    /// <paramref name="findRepository"/>: git finds the repository itself from the root, with no folder above it
    /// (<see cref="GitSession"/>'s one question of git's ownership check, which a named git folder passes over).
    /// </summary>
    public static async Task<GitResult> RunAsync(string? repository, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellation = default, IReadOnlyList<GitSetting>? overrides = null, IReadOnlyDictionary<string, string>? environment = null, string? gitDir = null, bool findRepository = false)
    {
        var info = new ProcessStartInfo(Program)
        {
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        foreach (var argument in Command(repository, gitDir, arguments, findRepository))
        {
            info.ArgumentList.Add(argument);
        }

        SetEnvironment(info.Environment, repository, environment);
        SetOverrides(info.Environment, overrides ?? []);

        // The run is the bundle's (AxKit.Core/ProcessRun): the reads under the timeout as well as the wait, since a
        // program git started that outlives it (an agent, a hook's daemon) keeps the pipes open after git has exited,
        // and a read with no end would hang the window; whether git itself had finished is taken before the kill
        // (read after it, every timeout would read as the open-pipe case).
        ProcessResult result;
        try
        {
            // Outside call, program, Git: runs the user's installed git for one command and reads what it prints, one
            // process per command, its terminal prompts off; in a repository only once the user has said git may run
            // there, every repository asked once (AG-1.6): before that axGIT runs no git in it and reaches no server,
            // and reads only whether the folder holds a .git; after it, before each command git lists its settings,
            // and the command runs no hook, and runs at all only while every setting of the repository's own is one
            // axGIT knows to be harmless (GitTrust.Known), as git lists them; git reads the files and places those
            // settings and its index name, which can be on another computer; no command runs in a repository whose
            // folders or settings files lie on another computer, nor with a git older than 2.44 (GitSession); fetch,
            // pull and push alone reach the repository's remotes and no bundle server (fetch.bundleURI empty,
            // Command), each only a server and never a folder or a share, and every other command reaches no remote:
            // git fetches no missing object by itself and Git LFS neither fetches nor sends a file (FixedEnvironment;
            // AX-11.11).
            result = await ProcessRun.RunAsync(info, [], timeout, cancellation);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is FileNotFound or PathNotFound)
        {
            throw new GitNotFoundException("git was not found on this computer.", ex);
        }
        catch (Win32Exception ex)
        {
            // Any other refusal of a start is of a git that is there (AG-1.5c): the reason, never "not found". The
            // door's reason is its own sentence; Windows' is the error's own text ("Access is denied."), without the
            // program's path and the folder that the start's message puts around it.
            var byAxKitTools = ex.Message == ToolDoor.Refusal(Door.StartProgram);
            throw new GitNotStartedException(byAxKitTools ? ex.Message : new Win32Exception(ex.NativeErrorCode).Message, byAxKitTools, ex);
        }

        return Result(result, timeout);
    }

    /// <summary>
    /// A run as git's result (pure, tested). Stopped at the time limit: no success whatever it printed, exit code -1,
    /// the reason after git's own complaint. Finished with its output held open by a program it started: git's own
    /// exit code and output, which are whole, and the reason after its complaint. The reason never replaces git's
    /// complaint, nor is the output left empty: a status read that way would be an empty status with exit code 0.
    /// </summary>
    public static GitResult Result(ProcessResult result, TimeSpan timeout)
    {
        if (!result.TimedOut)
        {
            return new GitResult(result.ExitCode, result.Printed, result.Error);
        }

        var reason = result.Stopped
            ? $"git did not finish within {timeout.TotalSeconds:0} seconds and was stopped."
            : "git finished, but a program it started kept its output open until the time limit.";
        var error = result.Error.Trim().Length == 0 ? reason : result.Error.TrimEnd() + "\n" + reason;
        return new GitResult(result.Stopped ? -1 : result.ExitCode, result.Printed, error, TimedOut: result.Stopped, OutputHeldOpen: !result.Stopped);
    }
}

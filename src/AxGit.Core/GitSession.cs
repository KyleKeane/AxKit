namespace AxGit.Core;

/// <summary>
/// One repository open in axGIT and what git is run with in it (SPEC.md AG-1.6; the maintainer's decision of
/// 2026-11-30). The rules, which hold whatever the window does:
/// <list type="bullet">
/// <item>Before the user's answer no git runs in the repository: <see cref="RunAsync"/>, <see cref="ChangeAsync"/>
/// and <see cref="HooksAsync"/> refuse until <see cref="OpenAsync"/>, which the window calls once the user said to run
/// git in it (or the answer was kept, <see cref="GitTrust.Trusts"/>). Before it axGIT reads nothing of the
/// repository but whether a folder holds a <c>.git</c> (<see cref="RootOf"/>) and that entry's identity
/// (<see cref="IdentityOf"/>).</item>
/// <item>Ask git, never imitate it: before each command git is asked what it reads
/// (<see cref="GitRemote.SettingsArguments"/>). The command runs only when every setting of the repository's own
/// scopes is one axGIT knows to be harmless (<see cref="GitTrust.Unknown"/>; otherwise it is refused with
/// <see cref="GitTrust.NotOpenedFor"/>, and the opening says the same), and then with no hook
/// (<see cref="GitTrust.NoHooks"/>). A command whose question fails does not run: its result is the question's,
/// git's own words. Repository hooks (<see cref="HooksAsync"/>) is read whatever the settings hold.</item>
/// <item>One place starts git: <see cref="GitAsync"/> (<c>RepositoryFilesTests</c> holds that there is no other).</item>
/// <item>The first git process asks git which git folder it opens itself (<c>rev-parse --absolute-git-dir</c>, the
/// repository found by git from the root alone, so that git's own check of who owns a repository,
/// <c>safe.directory</c>, holds); every later run names that folder and the root as the work tree.</item>
/// <item>No command with a git older than 2.44, whose version is asked once (<see cref="TooOldAsync"/>); and none in
/// a repository that lies on another computer, its folder, its git folder, its common folder or a settings file of
/// its own (<see cref="GitTrust.OnAnotherComputer"/>): its files can change between git's answer and the
/// command.</item>
/// </list>
/// Plain and tested against git itself (<c>GitSessionTests</c>); the window holds one and asks it.
/// </summary>
public sealed class GitSession
{
    private readonly IReadOnlyDictionary<string, string>? _environment;

    /// <summary>A session on <paramref name="root"/>, before the user's answer. <paramref name="environment"/>: variables for every run (the tests' settings files).</summary>
    public GitSession(string root, IReadOnlyDictionary<string, string>? environment = null)
    {
        Root = root;
        _environment = environment;
    }

    public string Root { get; }

    /// <summary>Whether git may run: the user said so and git opened the repository (<see cref="OpenAsync"/>).</summary>
    public bool Opened => GitDir is not null;

    /// <summary>The git folder git opened (<see cref="OpenAsync"/>), which every later run names; null before.</summary>
    public string? GitDir { get; private set; }

    /// <summary>The common folder git named with it, where a work tree of <c>git worktree add</c> keeps what it shares (the same as <see cref="GitDir"/> otherwise); null before.</summary>
    public string? CommonDir { get; private set; }

    /// <summary>The repository's folders, for what is the repository's own (<see cref="GitTrust.OfRepository"/>): the root first, then the git folder and the common folder once opened.</summary>
    private IReadOnlyList<string> Folders => [Root, .. GitDir is { } git ? [git] : Array.Empty<string>(), .. CommonDir is { } common ? [common] : Array.Empty<string>()];

    /// <summary>What a command refused before the answer says.</summary>
    public const string NotOpened = "axGIT runs no git in this repository until you say it may.";

    /// <summary>What a stage of submodules alone says: git would look into them with their own settings.</summary>
    public const string NoSubmoduleStaged = "axGIT stages no submodule: git would run it with its own settings. Stage it in axTerminal.";

    /// <summary>
    /// Every git process this session started, each with the settings it was given, while set (the class test of
    /// <c>GitSessionTests</c>): its arguments as given to <see cref="GitRunner"/>.
    /// </summary>
    public List<(IReadOnlyList<string> Arguments, IReadOnlyList<GitSetting> Settings)>? Record { get; set; }

    private readonly object _recordGate = new();

    // ---- Before the question: the folder alone ----

    /// <summary>
    /// The folder of the repository that holds <paramref name="path"/> (a folder, or a file whose folder is taken),
    /// found going up in C#: the first folder with a <c>.git</c> entry, a folder, a file or a link, whose own
    /// attributes alone are read. Null when there is none, and for a path inside a <c>.git</c> folder (a repository's
    /// own folder has no work tree, AG-1.2). No git runs and no file is opened for it (AG-1.6): whether that
    /// <c>.git</c> is a repository git takes for one is git's to say, after the question.
    /// </summary>
    public static string? RootOf(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            if (full.Split(Path.DirectorySeparatorChar).Any(part => part.Equals(".git", StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            var start = RepositoryFiles.Attributes(full) is { } kind && kind.HasFlag(FileAttributes.Directory) ? full : Path.GetDirectoryName(full);
            for (var at = start; at is not null; at = Path.GetDirectoryName(at))
            {
                if (RepositoryFiles.Attributes(Path.Combine(at, ".git")) is not null)
                {
                    return at;
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            // A path git could not use either.
        }

        return null;
    }

    /// <summary>The identity of the root's <c>.git</c> entry, which the answer is kept with (<see cref="FolderIdentity"/>); read off the caller's thread by the caller, since it may lie on a share.</summary>
    public static FolderIdentity? IdentityOf(string root) => RepositoryFiles.Identity(Path.Combine(root, ".git"), root);

    /// <summary>
    /// Whether the repository at <paramref name="root"/> lies on another computer, it or its <c>.git</c> entry
    /// (<see cref="RepositoryFiles.OnAnotherComputer"/>): such a repository is not opened
    /// (<see cref="GitTrust.OnAnotherComputer"/>), and the window asks no question for it. Read off the window's
    /// thread, before the question; the git folder and the common folder git names are looked at again at the opening.
    /// </summary>
    public static bool OnAnotherComputer(string root) =>
        RepositoryFiles.OnAnotherComputer(root) || RepositoryFiles.OnAnotherComputer(Path.Combine(root, ".git"));

    // ---- After the answer ----

    /// <summary>
    /// The user said to run git here: git is asked, from the root alone, what it reads and which git folder it opens.
    /// The result is git's; when it is not <see cref="GitResult.Ok"/> nothing is opened (not a repository git takes
    /// for one, an owner it refuses, a settings file it cannot read). When git opened it but the repository's own
    /// settings hold one axGIT does not know, the session is <see cref="Opened"/>, so that Repository hooks shows
    /// them, and the result is refused (<see cref="GitResult.NotRun"/>) with <see cref="GitTrust.NotOpenedFor"/>, as
    /// every command after it is while they are there. When the git folder, the common folder or a settings file of
    /// the repository's own lies on another computer, nothing is opened and the result is refused with
    /// <see cref="GitTrust.OnAnotherComputer"/>.
    /// </summary>
    public async Task<GitResult> OpenAsync(CancellationToken cancellation = default)
    {
        var (listed, failed) = await SettingsAsync(findRepository: true, cancellation);
        if (failed is not null)
        {
            return failed;
        }

        var asked = await GitAsync(FoldersArguments, GitRunner.Short, cancellation, () => GitTrust.NoHooks(listed), findRepository: true);
        var folders = asked.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!asked.Ok || folders.Length != 2)
        {
            return asked.Ok ? new GitResult(-1, string.Empty, "git named no git folder.") : asked;
        }

        string[] named = [Root, Path.GetFullPath(folders[0]), Path.GetFullPath(folders[1])];
        // Security rule SR-58: Before git runs in a repository axGIT has not been told to use.
        if (await Task.Run(() => Away(named, listed), cancellation))
        {
            return NotRun(GitTrust.OnAnotherComputer);
        }

        (GitDir, CommonDir) = (named[1], named[2]);
        return await RefusedAsync(listed, cancellation) ?? asked;
    }

    /// <summary>What asks git which folders it opens: the git folder, then the common folder, each a full path on a line of its own.</summary>
    private static readonly IReadOnlyList<string> FoldersArguments = ["rev-parse", "--absolute-git-dir", "--path-format=absolute", "--git-common-dir"];

    /// <summary>Whether any of the repository's <paramref name="folders"/>, or a file a setting of its own was read from, lies on another computer. Reads the disk: off the caller's thread.</summary>
    private static bool Away(IReadOnlyList<string> folders, IReadOnlyList<ListedSetting> listed) =>
        folders.Concat(listed.Where(setting => GitTrust.OfRepository(setting, folders)).Select(setting => GitTrust.OriginFile(setting.Origin, folders[0])).OfType<string>())
            .Distinct(StringComparer.OrdinalIgnoreCase).Any(RepositoryFiles.OnAnotherComputer);

    /// <summary>
    /// The refusal of every command while the repository or a settings file of its own lies on another computer,
    /// or while its own settings hold one axGIT does not know (<see cref="GitTrust.Unknown"/>); null otherwise.
    /// </summary>
    private async Task<GitResult?> RefusedAsync(IReadOnlyList<ListedSetting> listed, CancellationToken cancellation)
    {
        var folders = Folders;
        if (await Task.Run(() => Away(folders, listed), cancellation))
        {
            return NotRun(GitTrust.OnAnotherComputer);
        }

        // Security rule SR-56: After the user's yes axGIT asks git for its settings and its folders.
        return GitTrust.Unknown(listed, folders) is { Count: > 0 } unknown ? NotRun(GitTrust.NotOpenedFor(unknown)) : null;
    }

    /// <summary>A result for a command that did not run, with the reason.</summary>
    private static GitResult NotRun(string reason) => new(-1, string.Empty, reason) { NotRun = true };

    /// <summary>
    /// git's settings as it reads them now (<see cref="GitRemote.SettingsArguments"/>), asked with no hook: the
    /// question runs no program, and it is asked before every command. The failed result when git could not list them.
    /// </summary>
    private async Task<(IReadOnlyList<ListedSetting> Listed, GitResult? Failed)> SettingsAsync(bool findRepository, CancellationToken cancellation)
    {
        var result = await GitAsync(GitRemote.SettingsArguments, GitRunner.Short, cancellation, () => GitTrust.NoHooks([]), findRepository: findRepository);
        return result.Ok ? (GitRemote.Settings(result.Output), null) : ([], result);
    }

    /// <summary>One git command that reads the repository: refused before <see cref="OpenAsync"/> and while the repository's settings hold one axGIT does not know; run with no hook.</summary>
    public async Task<GitResult> RunAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellation = default)
    {
        if (!Opened)
        {
            return NotRun(NotOpened);
        }

        var (listed, failed) = await SettingsAsync(findRepository: false, cancellation);
        return failed ?? await RefusedAsync(listed, cancellation) ?? await GitAsync(arguments, timeout, cancellation, () => GitTrust.NoHooks(listed));
    }

    /// <summary>
    /// A command that changes the repository, as <see cref="RunAsync"/> runs one, with <paramref name="settings"/>, the
    /// command's own (a fetch's addresses with no redirect); its result names the hooks it did not run of what git
    /// listed for it (<see cref="GitResult.Skipped"/>, <see cref="GitTrust.NotRun"/>): a hook of the hooks folder or of
    /// the settings for one of its events.
    /// </summary>
    public async Task<GitResult> ChangeAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellation = default, IReadOnlyList<GitSetting>? settings = null)
    {
        if (!Opened)
        {
            return NotRun(NotOpened);
        }

        var (listed, failed) = await SettingsAsync(findRepository: false, cancellation);
        if ((failed ?? await RefusedAsync(listed, cancellation)) is { } refused)
        {
            return refused;
        }

        // A stage leaves every submodule out (GitTexts.WithoutSubmodules): git add looks into each with its own settings.
        if (arguments.FirstOrDefault() == "add")
        {
            var index = await GitAsync(GitTexts.IndexArguments, GitRunner.Short, cancellation, () => GitTrust.NoHooks(listed));
            if (!index.Ok)
            {
                return index;
            }

            if (GitTexts.WithoutSubmodules(arguments, GitTexts.Submodules(index.Output)) is not { } staged)
            {
                return NotRun(NoSubmoduleStaged);
            }

            arguments = staged;
        }

        var folder = await HooksFolderAsync(cancellation);
        var hooks = await Task.Run(() => RepositoryHooks.FolderHooks(folder, Root).Select(hook => hook.Event).ToList(), cancellation);
        var result = await GitAsync(arguments, timeout, cancellation, () => GitTrust.NoHooks(listed), settings);
        return result with { Skipped = GitTrust.NotRun(arguments, listed, hooks) };
    }

    /// <summary>
    /// The hooks folder git names for the repository, asked as it is (<c>rev-parse --git-path hooks</c>, which runs
    /// nothing), with every event off but without the run's own empty hooks folder, which would be the answer; null
    /// when git names none.
    /// </summary>
    private async Task<string?> HooksFolderAsync(CancellationToken cancellation)
    {
        var asked = await GitAsync(["rev-parse", "--path-format=absolute", "--git-path", "hooks"], GitRunner.Short, cancellation, () => GitTrust.EveryEventOff);
        var folder = asked.Output.TrimEnd('\r', '\n');
        return asked.Ok && folder.Length > 0 && !folder.Contains('\n') ? folder : null;
    }

    /// <summary>
    /// Repository hooks (SPEC.md AG-1.6d): the hooks the repository has, which axGIT never runs, and the settings of
    /// its own that axGIT does not know, from git's own answers and the files of the hooks folder git names, read off
    /// the caller's thread, whatever the settings hold; the failed result of git's question instead when git could not
    /// list its settings.
    /// </summary>
    public async Task<(RepositoryHooks? Hooks, GitResult? Failed)> HooksAsync(CancellationToken cancellation = default)
    {
        if (!Opened)
        {
            return (null, NotRun(NotOpened));
        }

        var (listed, failed) = await SettingsAsync(findRepository: false, cancellation);
        if (failed is not null)
        {
            return (null, failed);
        }

        var folder = await HooksFolderAsync(cancellation);
        var folders = Folders;
        return (await Task.Run(() => RepositoryHooks.Make(Root, folder, listed, folders), cancellation), null);
    }

    /// <summary>
    /// Why a push does not start in a repository whose pre-push hook is Git LFS's. axGIT runs no hook, so Git LFS
    /// would send none of the LFS files the push names, and the remote would hold commits whose files it lacks:
    /// such a push is made in axTerminal, where Git LFS sends them. Read from the hook's own text in the hooks folder
    /// git names; null otherwise.
    /// </summary>
    public async Task<string?> LfsPushRefusedAsync(CancellationToken cancellation = default)
    {
        if (await HooksAsync(cancellation) is not { Hooks: { } hooks })
        {
            return null;
        }

        var text = hooks.Items.FirstOrDefault(item => item.Source == HookSource.Folder && item.Name == "pre-push") is { } prePush ? hooks.PartOf(prePush) : string.Empty;
        return text.Contains("git lfs", StringComparison.OrdinalIgnoreCase) || text.Contains("git-lfs", StringComparison.OrdinalIgnoreCase)
            ? "This repository's pre-push hook is Git LFS's, and axGIT runs no hook, so its LFS files would not be sent. Push in axTerminal, where Git LFS sends them."
            : null;
    }

    /// <summary>What <c>git --version</c> printed, by the program that printed it, read once for the process (the window and every repository in it), kept only for a git that runs.</summary>
    private static readonly Dictionary<string, string> Versions = new(StringComparer.OrdinalIgnoreCase);

    private static readonly object VersionsGate = new();

    /// <summary>
    /// Why no command runs with this git: <see cref="GitTrust.TooOld"/> when its version is older than
    /// <see cref="GitRunner.Oldest"/> or names none; null when it runs. The version is asked once, with no hook, the
    /// first time a command would run (<see cref="GitRunner.VersionArguments"/>), and kept by program once it names a
    /// git that runs; an older one is asked again at the next command, so that an update takes at once.
    /// </summary>
    private async Task<string?> TooOldAsync(CancellationToken cancellation)
    {
        var program = GitRunner.Program;
        string? printed;
        lock (VersionsGate)
        {
            Versions.TryGetValue(program, out printed);
        }

        if (printed is null)
        {
            var asked = await GitAsync(GitRunner.VersionArguments, GitRunner.Short, cancellation, () => GitTrust.NoHooks([]), findRepository: true);
            if (!asked.Ok)
            {
                return GitTrust.TooOld(asked.FirstLine);
            }

            printed = asked.Output;
            if (!GitRunner.RunsWith(printed))
            {
                // Not kept: once Git is updated, the next command asks again and runs.
                return GitTrust.TooOld(printed);
            }

            lock (VersionsGate)
            {
                Versions[program] = printed;
            }
        }

        return null;
    }

    /// <summary>
    /// The one place a git process of the session starts: <paramref name="arguments"/> with <paramref name="settings"/>,
    /// the command's own, and what <paramref name="overrides"/> gives, made on a task (the empty hooks folder is a
    /// folder on disk, rule 3) and its fresh hooks folder given back after the run. <paramref name="findRepository"/>:
    /// git finds the repository itself from the root (<see cref="OpenAsync"/>); otherwise every run names
    /// <see cref="GitDir"/>.
    /// </summary>
    private async Task<GitResult> GitAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellation, Func<IReadOnlyList<GitSetting>> overrides, IReadOnlyList<GitSetting>? settings = null, bool findRepository = false)
    {
        // No command with a git older than 2.44, the opening's first question among them; its version is asked once.
        if (!ReferenceEquals(arguments, GitRunner.VersionArguments) && await TooOldAsync(cancellation) is { } old)
        {
            return NotRun(old);
        }

        var given = await Task.Run(overrides, cancellation);
        IReadOnlyList<GitSetting> all = [.. settings ?? [], .. given];
        lock (_recordGate)
        {
            Record?.Add((arguments, all));
        }

        try
        {
            return await GitRunner.RunAsync(Root, arguments, timeout, cancellation, all, _environment, findRepository ? null : GitDir, findRepository);
        }
        finally
        {
            await Task.Run(() =>
            {
                foreach (var hooks in given.Where(setting => setting.Name == "core.hooksPath"))
                {
                    GitTrust.ReleaseHooksFolder(hooks.Value);
                }
            });
        }
    }
}

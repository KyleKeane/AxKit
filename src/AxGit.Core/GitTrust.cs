using System.Text.RegularExpressions;

namespace AxGit.Core;

/// <summary>One setting of a settings file as git's parser read it (<see cref="GitTrust.ParseSettings"/>): its name as git lists it, and its value; null for a name written without one, which git reads as true.</summary>
public sealed record FileSetting(string Name, string? Value);

/// <summary>
/// One risk the scan named (<see cref="GitTrustScan"/>): its kind, given by the code that adds it and never read back
/// from its words (the review's eighth pass, N5), and its words as the notice says them, "hook pre-commit". Every risk
/// has a kind, so that none is added without saying what marks it (<see cref="GitTrust.Marked"/>).
/// </summary>
public sealed record Risk(GitTrust.RiskKind Kind, string Words);

/// <summary>
/// A repository's own programs (SPEC.md AG-1.6; the security audit of 2026-10-24 S-2). A repository that comes in
/// an archive, on a USB stick or a share brings its own <c>.git/config</c> and <c>.git/hooks</c>, which git obeys: a
/// file monitor run by <c>git status</c>, diff and filter programs, hooks on commit and switch, an ssh command on
/// fetch, a settings file or an object store on another computer. This class holds the rules: what is a risk, how
/// a risk is named and said, what is set aside; the reads of a repository's files, in their order, are
/// <see cref="GitTrustScan"/>.
///
/// The line since the review's fourth pass (2026-11-28, AG-1.6): before the user trusts a repository, axGIT runs no
/// git command in it at all; since the sixth pass (G1) that holds for every repository, also one where nothing was
/// found, which is asked about once like any other. Three rounds had each found a way in which git, run in such a
/// repository with its programs set aside by name, still ran one or reached another computer (core.unsetenvvars
/// cleared every setting given to a submodule's run; a push into a folder ran that other repository's hooks; a
/// legacy remotes file; an include on a share). What the check needs is read by axKit's own code from the files on
/// disk, and the settings files with git as a parser of one file given by its path
/// (<see cref="ParserArguments"/>), which runs nothing of the repository. Whatever cannot be read that way is a
/// risk named in the notice.
///
/// What counts (the review's second pass, AG-1.6c): every setting whose name is not in the table of the harmless
/// ones (<see cref="Inert"/>), since a list of the names that run a program can never be complete; every hook; and
/// the places (<see cref="Places"/>): a link, an object store or a settings file elsewhere, a legacy remotes file,
/// a value that names another computer.
/// </summary>
public static partial class GitTrust
{
    // ---- git as a parser of one file (AG-1.6, the review's fourth pass, T1) ----

    /// <summary>
    /// git as a parser of the settings file at <paramref name="file"/>, a full path: every setting in it, its
    /// includes not followed, each ended by a zero character (name, a line break, the value). Run with no
    /// repository at all (<see cref="GitTrustScan"/> gives <c>GIT_DIR</c> a folder that does not exist), it reads
    /// that one file and runs nothing (tried with git 2.53 on a file that set every name of
    /// <c>git help --config</c> to a program, core.unsetenvvars and core.fsmonitor among them; the class test in
    /// <c>GitTrustScanTests</c> holds it).
    /// </summary>
    public static IReadOnlyList<string> ParserArguments(string file) => ["config", "--file", file, "--no-includes", "--list", "-z"];

    /// <summary>The settings of git's answer to <see cref="ParserArguments"/>, in the order of the file.</summary>
    public static IReadOnlyList<FileSetting> ParseSettings(string output)
    {
        var settings = new List<FileSetting>();
        foreach (var entry in output.Split('\0'))
        {
            if (entry.Trim().Length == 0)
            {
                continue;
            }

            var line = entry.IndexOf('\n');
            settings.Add(line < 0 ? new FileSetting(entry.Trim(), null) : new FileSetting(entry[..line].Trim(), entry[(line + 1)..]));
        }

        return settings;
    }

    // ---- The hooks folder of a run that must run none ----

    /// <summary>
    /// The hooks folder a run is given when it must run no hook (<see cref="Careful"/>): a folder of axKit's own
    /// under the local application data, <c>%LOCALAPPDATA%\AxKit\axGIT-no-hooks</c>, a full path, made when missing
    /// and emptied before each use (<see cref="EmptyHooksFolder"/>). The tests point it at a folder of their own.
    /// </summary>
    public static string NoHooksFolder { get; set; } = Path.Combine(Path.GetDirectoryName(AxKit.Core.AppPaths.LogsFolder)!, "axGIT-no-hooks");

    /// <summary>What the name of the fresh hooks folder starts with that is given when <see cref="NoHooksFolder"/> cannot be emptied, in the temporary folder; the tests add their run's mark (test.ps1 counts them).</summary>
    public static string FallbackPrefix { get; set; } = "axGIT-no-hooks-";

    /// <summary>
    /// <see cref="NoHooksFolder"/>, made when missing and with anything found in it removed, as a full path. When
    /// what is in it cannot be removed, a fresh empty folder under the temporary folder is given instead, which
    /// <see cref="ReleaseHooksFolder"/> deletes after the run: a folder that holds a file is never a hooks folder of
    /// axGIT's.
    /// </summary>
    public static string EmptyHooksFolder()
    {
        try
        {
            var folder = Directory.CreateDirectory(NoHooksFolder);
            foreach (var entry in folder.EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo inside)
                {
                    inside.Delete(recursive: true);
                }
                else
                {
                    entry.Attributes = FileAttributes.Normal;
                    entry.Delete();
                }
            }

            if (!folder.EnumerateFileSystemInfos().Any())
            {
                return folder.FullName;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A file another program holds: a fresh folder below.
        }

        return Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), FallbackPrefix + Guid.NewGuid().ToString("N"))).FullName;
    }

    /// <summary>A hooks folder of <see cref="EmptyHooksFolder"/> after its run: the fresh one of the temporary folder deleted, <see cref="NoHooksFolder"/> left.</summary>
    public static void ReleaseHooksFolder(string folder)
    {
        if (!Path.GetFileName(folder).StartsWith(FallbackPrefix, StringComparison.Ordinal)
            || !string.Equals(Path.GetDirectoryName(Path.GetFullPath(folder)), Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left for the next start's own fallback; it holds nothing of the repository's.
        }
    }

    // ---- How deep the scan goes ----

    /// <summary>How many levels of folders under <c>.git/modules</c>, and of repositories inside each other, the scan follows; what lies deeper is named as not read.</summary>
    public const int Deep = 12;

    /// <summary>How many levels of folders of a <c>.git</c> folder the scan walks for links; a folder deeper than this that holds folders is a risk (<see cref="TooDeep"/>).</summary>
    public const int TreeDeep = 64;

    // ---- How a risk is named ----

    /// <summary>What a risk inside a submodule starts with: "submodule libs/zip: core.sshcommand".</summary>
    private const string SubmoduleMark = "submodule ";

    /// <summary>
    /// A repository inside whose settings git's parser could not read: nothing of it is known. Until the eighth pass
    /// (N2) a risk of no mark, which a trust then covered whatever its settings became; now the scan's problem, in
    /// these words, and the repository is not opened.
    /// </summary>
    public const string NotRead = "settings that could not be read";

    /// <summary>
    /// A hook axGIT cannot hash (the review's eighth pass, N1): "hook pre-commit: a link, set aside". It is set aside on
    /// every command that changes the repository (<see cref="TrustScan.SetAside"/>), wherever it lies and whatever it
    /// points at, since its content is in no mark. <paramref name="why"/>: <see cref="ALink"/>, <see cref="Unreadable"/>,
    /// <see cref="OnlyInTheCloud"/>.
    /// </summary>
    public static string HookAside(string fileName, string why) => $"{HookMark}{fileName}: {why}, set aside";

    /// <summary>
    /// A hooks folder axGIT does not read (N1): a link, on another computer, a place axGIT does not read, only in the
    /// cloud. Every hook git would take from it is set aside: "the hooks in //server/hooks: on another computer, set aside".
    /// </summary>
    public static string HooksAside(string folder, string why) => $"the hooks in {folder}: {why}, set aside";

    /// <summary>
    /// A settings file an include names that the scan does not parse, for any reason (the review's tenth pass, H-A):
    /// on another computer, through a link or a junction, a <c>~</c> path, a place not read, only in the cloud, too
    /// deep, a folder, a file git's parser could not read. What it sets is not known, so every hook git could take from
    /// it, a hooks folder or a hook of the settings, is set aside on every changing command:
    /// "the hooks a settings file axGIT does not read may name, set aside: //server/x.cfg". The repository still opens
    /// (a refusal there could not be got out of from axGIT); the notice says <see cref="IncludeNotKnown"/> with it.
    /// </summary>
    public static string IncludeAside(string path) => $"the hooks a settings file axGIT does not read may name, set aside: {path}";

    /// <summary>
    /// What the notice says of a settings file axGIT does not read (H-A): its hooks are set aside, the other programs it
    /// may name are not, and git may run them. Any command, not only those that reach a server: a file monitor runs on a
    /// status, a diff driver on a diff.
    /// </summary>
    public const string IncludeNotKnown = "The programs a settings file axGIT does not read may name are not known, and git may run them on any command axGIT runs in the repository, fetch, pull and push among them.";

    /// <summary>
    /// A hook of the settings (<c>hook.&lt;name&gt;.command</c>, git 2.54 and later) whose program axGIT does not hash
    /// (the review's tenth pass): a bare name git's shell finds on the PATH, a path through <c>~</c> (the shell's
    /// HOME, which need not be the folder axGIT reads), a place not read, and since the eleventh pass (H3) any command
    /// that is not one plain path (<see cref="NotAPlainPath"/>). Its content is in no mark, so it is set aside
    /// like a hook axGIT cannot hash (N1): "hook.lint.command: a program found on the PATH, set aside".
    /// </summary>
    public static string SettingsHookAside(string setting, string why) => $"{setting}: {why}, set aside";

    /// <summary>Why a hook of the settings is set aside: its program is a bare name, which git's shell finds on the PATH.</summary>
    public const string FoundOnPath = "a program found on the PATH";

    /// <summary>Why a hook of the settings is set aside: its command names a path through <c>~</c>, which the shell reads from its HOME.</summary>
    public const string ThroughHome = "a path through ~";

    /// <summary>
    /// Why a hook of the settings is set aside (H3 of the review's eleventh pass): its command is not one plain path,
    /// the only form axGIT hashes (<see cref="ValueForm.OneFile"/>): it has arguments, shell syntax, a variable, or a
    /// path rooted without a drive.
    /// </summary>
    public const string NotAPlainPath = "not a plain path axGIT reads";

    /// <summary>Why a hook or hooks folder is set aside: it is a link (or another reparse point), which axGIT never reads through.</summary>
    public const string ALink = "a link";

    /// <summary>Why a hook is set aside: Windows would not let axGIT read it.</summary>
    public const string Unreadable = "a file axGIT cannot read";

    /// <summary>Why a hook or hooks folder is set aside, or a place not read (N4): Windows marks it as only in the cloud, fetched when opened.</summary>
    public const string OnlyInTheCloud = "only in the cloud";

    /// <summary>Why a hooks folder is set aside: it lies on another computer.</summary>
    public const string Elsewhere = "on another computer";

    /// <summary>Why a hooks folder is set aside (M1 of the review's ninth pass): Windows would not let axGIT list it, and git opens its hooks by name.</summary>
    public const string CannotBeListed = "cannot be listed";

    /// <summary>What a folder of a git folder axGIT cannot list is (L1 of the ninth pass), in the scan's problem: "axGIT cannot list .git/refs, so it does not open the repository."</summary>
    public static string NotListed(string place) => $"axGIT cannot list {place}, so it does not open the repository.";

    /// <summary>A file or folder outside the repository's own folder that Windows marks as only in the cloud (N4), never opened: "C:/x/ignore is only in the cloud, a place axGIT does not read".</summary>
    public static string InTheCloud(string place) => $"{place} is {OnlyInTheCloud}, {RepositoryFiles.NotRead}";

    /// <summary>An index whose form axGIT does not read (<see cref="GitIndex"/>; the fifth pass, P4; read strictly since the sixth, G3): which repositories inside git would enter, or which places it looks at, is not known.</summary>
    public const string IndexNotRead = "an index axGIT does not read";

    /// <summary>A repository inside whose .git file is not written as git reads one (the sixth pass, H6, G3): where git would go from it is not known.</summary>
    public const string GitFileNotRead = "a .git file axGIT does not read";

    /// <summary>
    /// A repository inside whose core.worktree names another folder than the one of the gitlink it was reached from
    /// (the sixth pass, H3): git, entering it, works on that folder. Named as git lists the setting.
    /// </summary>
    public const string WorkTreeElsewhere = "core.worktree";

    /// <summary>A path of the repository's that is not in a positive local form, which is never read (<see cref="RepositoryFiles"/>; the fifth pass, P2): "include.path names a place axGIT does not read".</summary>
    public static string NotReadPlace(string what) => $"{what} names {RepositoryFiles.NotRead}";

    /// <summary>Folders or repositories deeper than the scan goes (<see cref="TreeDeep"/>, <see cref="Deep"/>): what is in them is not known.</summary>
    public const string TooDeep = "folders deeper than axGIT looks";

    /// <summary>An object store of another repository that git reads (<c>objects/info/alternates</c>).</summary>
    public const string Alternates = "object stores of other repositories (alternates)";

    /// <summary>A <c>.git</c> file, or a <c>commondir</c> file, that names a folder outside the work tree: git reads the repository there.</summary>
    public const string OutsideTheWorkTree = "a .git file or commondir file that names a folder outside the work tree";

    /// <summary>A link (a symbolic link or a junction) in the <c>.git</c> folder or the work tree, which the scan does not follow: "a link at .git/hooks".</summary>
    public static string Link(string place) => LinkMark + place;

    /// <summary>What a risk that is a link starts with: "a link at ".</summary>
    private const string LinkMark = "a link at ";

    /// <summary>A file of git's older way of naming remotes (<c>.git/remotes</c>, <c>.git/branches</c>), which git still obeys: "a legacy remotes file origin".</summary>
    public static string Legacy(string kind, string name) => $"a legacy {kind} file {name}";

    /// <summary>A place that is not on this computer, in a setting's value or a <c>.git</c> file: "core.excludesfile names another computer, server".</summary>
    public static string OnAnotherComputer(string what, string host) =>
        host == "." ? $"{what} names a device path" : $"{what} names another computer, {host}";

    /// <summary>The risks of a repository inside the one opened, each named with it: "submodule libs/zip: hook post-checkout".</summary>
    public static IReadOnlyList<string> Inside(string submodule, IEnumerable<string> risks) =>
        [.. risks.Select(risk => $"{SubmoduleMark}{submodule}: {risk}")];

    /// <summary>The risk without the submodule it is in. A path on Windows holds no colon after a drive, so the first ": " ends the submodule's name.</summary>
    private static string Own(string risk) =>
        risk.StartsWith(SubmoduleMark, StringComparison.Ordinal) && risk.IndexOf(": ", StringComparison.Ordinal) is > 0 and var colon ? risk[(colon + 2)..] : risk;

    // ---- The settings known to be harmless (AG-1.6c) ----

    /// <summary>
    /// A setting known to run nothing and to redirect nothing: its name as git lists it, in lower case, with a star
    /// for a middle part of any text (<c>remote.*.url</c>), and why it is harmless, in one line.
    /// <paramref name="InsideOnly"/>: harmless in a repository inside the one opened and not in that one itself.
    /// </summary>
    public sealed record InertSetting(string Name, string Reason, bool InsideOnly = false);

    /// <summary>
    /// The settings a repository may carry without being asked about (the review's second pass of 2026-11-27).
    /// Until then the rule was a list of the names that run a program, and such a list is never complete: git and
    /// the programs it starts (Git LFS, maintenance, credential helpers) gain names without notice. So the rule is
    /// turned around: a setting is harmless only when its name is here, each with its reason, and every other name
    /// is a risk (<see cref="SettingRisks"/>). What an everyday repository carries is here, as made by <c>git init</c>,
    /// <c>git clone</c>, <c>git submodule</c>, Git for Windows, GitHub's gh, Visual Studio Code and Git LFS, so that
    /// the notice of an ordinary repository says it found nothing of concern (since the sixth pass, G1, every
    /// repository is asked about once; until then such a one opened without the notice). <c>include.path</c> and <c>includeIf</c> are never here:
    /// what they bring in changes with the branch and with any file they name. A new entry needs a reason that
    /// shows it runs no program, reaches no server and moves no file's place; <c>GitTrustTests</c> holds the form.
    /// A value of a harmless name that names another computer is a risk all the same (<see cref="ValueRisks"/>).
    /// </summary>
    public static readonly IReadOnlyList<InertSetting> Inert =
    [
        new("core.repositoryformatversion", "The format of the repository's own files, a number git checks."),
        new("core.filemode", "Whether a file's executable bit counts as a change."),
        new("core.bare", "Whether the repository has a work tree."),
        new("core.logallrefupdates", "Whether the moves of branches are written into the reflog."),
        new("core.symlinks", "Whether a link is checked out as a link or as a small file."),
        new("core.ignorecase", "Whether file names that differ in case alone are one file."),
        new("core.autocrlf", "Line ends converted by git itself on the way in and out."),
        new("core.eol", "Which line ends git itself writes into the work tree."),
        new("core.safecrlf", "Whether git refuses a conversion of line ends that cannot be undone."),
        new("core.precomposeunicode", "How accented file names are compared, on a Mac."),
        new("core.longpaths", "Whether Git for Windows uses paths over 260 characters."),
        new("core.fscache", "A cache of folder reads inside Git for Windows."),
        new("core.untrackedcache", "A cache of the untracked files, kept in the index."),
        new("core.preloadindex", "The index compared with the disk on several threads."),
        new("core.sparsecheckout", "Whether only some tracked files are written to the work tree: a list of paths."),
        new("core.sparsecheckoutcone", "The form of that list of paths."),
        new("core.worktree", "Where a submodule's work tree lies, written by git for each one; harmless only where it names the folder of the gitlink the submodule was reached from, which the scan checks (any other is a risk, the sixth pass, H3).", InsideOnly: true),
        new("remote.*.url", "A remote's address: read through git and named in the reminder before axGIT reaches it (AG-5.4a)."),
        new("remote.*.pushurl", "A remote's address for a push: read through git and named in the reminder (AG-5.4a)."),
        new("remote.*.fetch", "Which branches of the remote a fetch brings, and under which names; axGIT's fetch names its own (AG-5.4)."),
        new("remote.*.tagopt", "Whether a fetch brings the remote's tags."),
        new("remote.*.gh-resolved", "A note of GitHub's gh tool; git does not read it."),
        new("remote.pushdefault", "Which remote a push goes to: axGIT reads it, names that remote's servers and puts it on the command line."),
        new("branch.*.remote", "Which remote a branch follows: axGIT reads it, names that remote's servers and puts it on the command line."),
        new("branch.*.merge", "Which branch of the remote a branch follows."),
        new("branch.*.rebase", "How a pull joins two histories; axGIT pulls only where the branch can be moved forward, which joins none."),
        new("branch.*.pushremote", "Which remote a branch is pushed to: axGIT reads it, names that remote's servers and puts it on the command line."),
        new("branch.*.description", "A text about the branch."),
        new("branch.*.vscode-merge-base", "A note of Visual Studio Code; git does not read it."),
        new("branch.*.github-pr-owner-number", "A note of Visual Studio Code's GitHub extension; git does not read it."),
        new("branch.*.gh-merge-base", "A note of GitHub's gh tool; git does not read it."),
        new("push.default", "Which branches a push sends to the remote the reminder named."),
        new("pull.rebase", "How a pull joins two histories; axGIT pulls only where the branch can be moved forward, which joins none."),
        new("pull.ff", "Whether a pull may make a merge commit; axGIT pulls only where the branch can be moved forward."),
        new("user.name", "The name written into a commit."),
        new("user.email", "The address written into a commit."),
        new("init.defaultbranch", "The first branch's name in a new repository."),
        new("submodule.*.url", "A submodule's address, used by git submodule alone, which axGIT never runs; its fetch, pull and push stay out of submodules."),
        new("submodule.*.active", "Whether git submodule works on a submodule; axGIT never runs it."),
        new("extensions.worktreeconfig", "That the work tree has a settings file of its own, which is read here like the repository's."),
        new("extensions.objectformat", "The hash the repository's objects are named by."),
        new("extensions.refstorage", "The format the branches' places are stored in."),
        new("lfs.repositoryformatversion", "The format of Git LFS's own folder, a number it checks."),
        new("lfs.*.access", "How Git LFS signs in to the server the name itself holds, written by Git LFS after a transfer."),
    ];

    private static readonly Dictionary<string, InertSetting> InertByName = Inert.ToDictionary(setting => setting.Name, StringComparer.Ordinal);

    /// <summary>
    /// A setting's name in the form of the table: the section and the variable in lower case, and a star for a
    /// middle part ("remote.*.url" from remote.Origin.URL). The middle part is what lies between the first dot
    /// and the last, as git reads a name, and may hold dots itself.
    /// </summary>
    public static string Shape(string name)
    {
        name = name.Trim();
        var first = name.IndexOf('.');
        var last = name.LastIndexOf('.');
        if (first < 0)
        {
            return name.ToLowerInvariant();
        }

        // An empty middle part ("remote..url") is no name of the table's: given back as it is.
        if (last == first + 1)
        {
            return name.ToLowerInvariant();
        }

        var section = name[..first].ToLowerInvariant();
        var variable = name[(last + 1)..].ToLowerInvariant();
        return first == last ? $"{section}.{variable}" : $"{section}.*.{variable}";
    }

    /// <summary>Whether a setting is known to be harmless (<see cref="Inert"/>); <paramref name="inside"/>: in a repository inside the one opened.</summary>
    public static bool IsInert(string name, bool inside = false) =>
        InertByName.TryGetValue(Shape(name), out var setting) && (inside || !setting.InsideOnly);

    // ---- What runs a program, and how the notice says the risks ----

    /// <summary>
    /// What trust means, said plainly and once, in these words wherever it is said (the review's sixth pass,
    /// 2026-11-28, G2; the notice says it every time, AG-1.6 and the statements of the bundle's rule 8 in the same
    /// terms). Before trust axGIT runs no git in the repository and reaches no server, and it says exactly what it
    /// reads then (the seventh pass, T4: "reaches nothing" was not so for a repository on a share, whose files are
    /// read there, nor for the files on this computer its settings name, which the scan hashes); after it git works there as git
    /// does: it runs what the repository's settings and hooks name, and it reads the files and places its settings
    /// and its index name, which may lie on another computer. axGIT's scan reads the repository's files itself and
    /// names what it finds, and a reading of git's formats in C# is never complete, so the trust is the line, not the
    /// scan (until the fifth pass a repository with nothing found was trusted without asking). Since the tenth pass
    /// (L-c) it says that reads run no hook, and what a settings file axGIT does not read brings: every hook set aside,
    /// its other programs not known. Since the eleventh pass (M1) it names the programs axGIT cannot follow with those
    /// in the work tree: a program setting not in the plain form that names the work tree, or that holds a variable,
    /// a backtick or a backslash (<see cref="CannotFollow"/>).
    /// </summary>
    public const string TrustLimit = "Until you trust a repository, axGIT runs no git in it and reaches no server: it reads only the repository's own files, where they lie (a repository on a share is read on the share), and the files on this computer its settings name. Once you trust it, git works in it as git does: it runs the programs and hooks the repository's settings name, whatever they run in turn. axGIT's reads run no hook at all. On the commands that change the repository, axGIT sets aside the programs whose path is in the work tree or that it cannot follow, and runs no hook at all while the repository has a hook whose program axGIT cannot read or a settings file axGIT does not read; the other programs such a file names are not known, and git may run them. And git reads the files and places those settings and its index name, which can be on another computer.";

    /// <summary>
    /// What the notice says after the places axGIT does not read (L3 of the review's ninth pass): the value that names
    /// such a place is in the mark, what lies there is not, so it can change after the trust without the user being
    /// asked again.
    /// </summary>
    public const string PlacesNotCovered = "Your trust does not cover what is in those places: it can change after you trust the repository, and axGIT does not ask you again.";

    /// <summary>What the notice says of a repository whose scan found nothing (G1): asked about all the same.</summary>
    public const string NothingFound = "axGIT found nothing of concern in it. It reads the repository's files itself and cannot promise that it found everything.";

    /// <summary>Whether a configuration name makes git run a program: said so in the notice, and set to nothing by its name where it lies in the work tree (<see cref="Overrides"/>).</summary>
    public static bool RunsAProgram(string name) => ProgramNames.IsMatch(name.Trim());

    /// <summary>Whether a configuration name sends git's connection through a proxy (AG-5.4b).</summary>
    public static bool NamesAProxy(string name) => ProxyNames().IsMatch(name.Trim());

    /// <summary>What a risk that is a hook starts with: "hook pre-commit".</summary>
    private const string HookMark = "hook ";

    /// <summary>
    /// The risks that are a program git would run, for the notice, by their words: a hook (one set aside too), or a
    /// setting whose name runs one (<see cref="RunsAProgram"/>). Sorted by their kind (the eighth pass, N5), never by
    /// their words.
    /// </summary>
    public static IReadOnlyList<string> Programs(IReadOnlyList<Risk> risks) => [.. risks.Where(risk => Sort(risk) == Sorted.Program).Select(risk => risk.Words)];

    /// <summary>
    /// The risks that are a place git would go to that the scan does not read, by their words: a link, an object
    /// store or a settings file elsewhere, a legacy remotes file, a value on another computer, a place not read, an
    /// index not read, folders too deep.
    /// </summary>
    public static IReadOnlyList<string> Places(IReadOnlyList<Risk> risks) => [.. risks.Where(risk => Sort(risk) == Sorted.Place).Select(risk => risk.Words)];

    /// <summary>The risks that are neither, by their words: settings that are not in <see cref="Inert"/>, a fetch line outside refs/remotes, a submodule's work tree elsewhere.</summary>
    public static IReadOnlyList<string> NotKnown(IReadOnlyList<Risk> risks) => [.. risks.Where(risk => Sort(risk) == Sorted.NotKnown).Select(risk => risk.Words)];

    /// <summary>The three parts of the notice a risk is said in.</summary>
    private enum Sorted
    {
        Program,
        Place,
        NotKnown,
    }

    /// <summary>The part of the notice a risk is said in, by its kind; a setting by whether its name runs a program. Every kind is here; <c>GitTrustTests</c> sorts each one, so that a new kind fails until it is.</summary>
    private static Sorted Sort(Risk risk) => risk.Kind switch
    {
        RiskKind.Hook or RiskKind.HookSetAside or RiskKind.IncludeSetAside => Sorted.Program,
        RiskKind.Setting => RunsAProgram(Own(risk.Words)) ? Sorted.Program : Sorted.NotKnown,
        RiskKind.FetchOutside or RiskKind.WorkTreeElsewhere => Sorted.NotKnown,
        RiskKind.OnAnotherComputer or RiskKind.NotReadPlace or RiskKind.Link or RiskKind.Alternates or RiskKind.OutsideTheWorkTree
            or RiskKind.Legacy or RiskKind.GitFileNotRead or RiskKind.IndexNotRead or RiskKind.TooDeep => Sorted.Place,
        _ => throw new ArgumentOutOfRangeException(nameof(risk), risk.Kind, "a kind of risk the notice does not sort"),
    };

    /// <summary>
    /// The names of the settings of one repository (<paramref name="settings"/>, from its own files) that are not
    /// known to be harmless (<see cref="IsInert"/>), each once by its exact text: a name's middle part ("pdf" in
    /// diff.pdf.textconv) is another name in other case. <paramref name="inside"/>: a repository inside the one opened.
    /// </summary>
    public static IReadOnlyList<string> SettingRisks(IReadOnlyList<FileSetting> settings, bool inside = false) =>
        [.. settings.Select(setting => setting.Name).Where(name => !IsInert(name, inside)).Distinct(StringComparer.Ordinal)];

    /// <summary>Whether a hooks folder's entry is a hook: every file but git's own samples.</summary>
    public static bool IsHook(string fileName) => !fileName.EndsWith(".sample", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Every hook git knows by its name (the review's ninth pass, L5): the headings of git's own list, githooks
    /// (Documentation/githooks.adoc of git 2.53.0.windows.2, the version on the first line of the fixture
    /// <c>tests/fixtures/git/githooks.txt</c>, which <c>GitTrustListedTests</c> holds this table to). The scan reads
    /// each of them in a hooks folder by its exact path, and with <see cref="HookExtension"/> after it, whatever the
    /// folder's listing says: a file reached by a short name, or in a folder that lists nothing, is still read.
    /// </summary>
    public static readonly IReadOnlyList<string> HookNames =
    [
        "applypatch-msg", "pre-applypatch", "post-applypatch", "pre-commit", "pre-merge-commit", "prepare-commit-msg",
        "commit-msg", "post-commit", "pre-rebase", "post-checkout", "post-merge", "pre-push", "pre-receive", "update",
        "proc-receive", "post-receive", "post-update", "reference-transaction", "push-to-checkout", "pre-auto-gc",
        "post-rewrite", "sendemail-validate", "fsmonitor-watchman", "p4-changelist", "p4-prepare-changelist",
        "p4-post-changelist", "p4-pre-submit", "post-index-change",
    ];

    /// <summary>What Git for Windows also tries after a hook's name when there is no file of that name (its STRIP_EXTENSION; tried with git 2.53: it started hooks/pre-commit.exe).</summary>
    public const string HookExtension = ".exe";

    /// <summary>A hook as a risk: "hook pre-commit".</summary>
    public static string Hook(string fileName) => HookMark + fileName;

    // ---- Where the value decides the harm (D5; the review's fourth pass, M2) ----

    /// <summary>
    /// The risks in the values of a repository's settings:
    /// <list type="bullet">
    /// <item>a fetch line that writes outside <c>refs/remotes/</c>: "remote.origin.fetch writes outside
    /// refs/remotes". axGIT's own fetch names its line since the fourth pass (T3), so such a line no longer moves
    /// a branch; it is still asked about, since a fetch in a console obeys it.</item>
    /// <item>any value that names a place on another computer (<see cref="ElsewhereOf"/>): a share, a path through
    /// <c>\\?\</c> other than a drive's, a drive that is a network drive, a <c>file://</c> address with a host.
    /// git reads such a place at its first command (tried with git 2.53 through <c>//localhost/C$</c>:
    /// core.excludesFile, an include, the work tree, the attributes, the mail map, the commit template).</item>
    /// </list>
    /// <paramref name="own"/>: the computer the repository itself lies on (<see cref="ComputerOf"/>), whose places
    /// are its own; <paramref name="isNetworkDrive"/> says whether a drive letter is a network drive.
    /// </summary>
    public static IReadOnlyList<Risk> ValueRisks(IReadOnlyList<FileSetting> settings, string? own, Func<char, bool> isNetworkDrive)
    {
        var risks = new List<Risk>();
        foreach (var setting in settings)
        {
            var name = setting.Name.Trim();
            var value = setting.Value ?? string.Empty;
            Risk? risk = null;
            if (Shape(name) == "remote.*.fetch" && !FetchesUnderRemotes(value))
            {
                risk = new Risk(RiskKind.FetchOutside, $"{name} writes outside refs/remotes");
            }
            else if (ElsewhereOf(value, own, isNetworkDrive) is { } host)
            {
                risk = new Risk(RiskKind.OnAnotherComputer, OnAnotherComputer(name, host));
            }

            if (risk is not null && !risks.Contains(risk))
            {
                risks.Add(risk);
            }
        }

        return risks;
    }

    /// <summary>Whether a fetch line writes under refs/remotes/ alone: no destination, a line that leaves branches out (a caret), or a destination there with no step up.</summary>
    private static bool FetchesUnderRemotes(string refspec)
    {
        var line = refspec.Trim().TrimStart('+');
        if (line.StartsWith('^'))
        {
            return true;
        }

        var colon = line.IndexOf(':');
        if (colon < 0)
        {
            return true;
        }

        var destination = line[(colon + 1)..].Trim();
        return destination.StartsWith("refs/remotes/", StringComparison.Ordinal) && !destination.Split('/').Contains("..");
    }

    // ---- Places on another computer (D9; the fourth pass, M2) ----

    /// <summary>
    /// The computer a path names when it is a share (<c>\\host\share</c>, <c>//host/share</c>, <c>\\?\UNC\host</c>),
    /// in lower case; "." for a device path (<c>\\?\</c> other than a drive's, <c>\\.\</c>); null for a path on
    /// this computer. Read from the text alone: the path is never touched.
    /// </summary>
    public static string? OtherComputer(string path)
    {
        var text = path.Trim().Trim('"');
        if (text.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
        {
            text = @"\\" + text[8..];
        }
        else if (text.StartsWith(@"\\?\", StringComparison.Ordinal) || text.StartsWith(@"\\.\", StringComparison.Ordinal))
        {
            return text.Length > 6 && text[5] == ':' ? null : ".";
        }

        if (text.Length < 3 || text[0] is not ('/' or '\\') || text[1] is not ('/' or '\\'))
        {
            return null;
        }

        var end = text.IndexOfAny(['/', '\\'], 2);
        var host = (end < 0 ? text[2..] : text[2..end]).ToLowerInvariant();
        return host.Length == 0 ? "." : host;
    }

    /// <summary>
    /// The computer a value names when it is not <paramref name="own"/>'s: <see cref="OtherComputer"/> of the
    /// value, of the path in a <c>file://</c> address (a host there is another computer, also localhost, which is
    /// reached through a share), or "drive Z:" for a path on a drive <paramref name="isNetworkDrive"/> calls a
    /// network drive; null for a value that names nothing elsewhere. Read from the text alone.
    /// </summary>
    public static string? ElsewhereOf(string value, string? own, Func<char, bool> isNetworkDrive)
    {
        var text = value.Trim().Trim('"', '\'');
        if (text.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            var rest = text[7..];
            if (!rest.StartsWith('/') && rest.IndexOf('/') is var slash && (slash < 0 ? rest : rest[..slash]) is { Length: > 0 } host)
            {
                return host.ToLowerInvariant() == own ? null : host.ToLowerInvariant();
            }

            text = rest.Length > 2 && rest[0] == '/' && rest[2] == ':' ? rest[1..] : rest;
        }

        var computer = OtherComputer(text);
        if (computer is null && text.Length >= 2 && text[1] == ':' && char.IsAsciiLetter(text[0]) && isNetworkDrive(char.ToUpperInvariant(text[0])))
        {
            computer = $"drive {char.ToUpperInvariant(text[0])}:";
        }

        return computer is not null && computer != own ? computer : null;
    }

    /// <summary>The computer a repository's own folder lies on, as <see cref="ElsewhereOf"/> names one; null for this computer.</summary>
    public static string? ComputerOf(string root, Func<char, bool> isNetworkDrive) => ElsewhereOf(root, null, isNetworkDrive);

    /// <summary>
    /// The words of a setting's value that may name a file: those with a slash or a backslash in them, the quotes
    /// taken off (<c>sh "./tools/clean.sh" --x</c> gives <c>./tools/clean.sh</c>), and since the sixth pass (M1) those
    /// that start with <c>~</c> or <c>%(</c>, or with a drive and a colon (<c>C:tool</c>), which name a file in a way
    /// the scan reads only in part. A bare program name is looked for by git in the PATH, whose folders are the user's.
    /// </summary>
    public static IReadOnlyList<string> PathWords(string value) => [.. Words(value).Where(IsPathWord)];

    /// <summary>Whether a word of a value may name a file (<see cref="PathWords"/>): a slash or a backslash in it, or a start of <c>~</c>, <c>%(</c> or a drive and a colon; any form but <see cref="WordForm.Bare"/>.</summary>
    public static bool IsPathWord(string word) => word.Length > 0 && FormOfWord(word) != WordForm.Bare;

    /// <summary>The words of a value as a shell splits them: at whitespace outside quotes, the quotes taken off.</summary>
    public static IReadOnlyList<string> Words(string value)
    {
        var words = new List<string>();
        var word = new System.Text.StringBuilder();
        char? quote = null;
        void End()
        {
            if (word.Length > 0)
            {
                words.Add(word.ToString());
            }

            word.Clear();
        }

        foreach (var c in value)
        {
            if (quote is null && (c == '"' || c == '\''))
            {
                quote = c;
            }
            else if (c == quote)
            {
                quote = null;
            }
            else if (quote is null && char.IsWhiteSpace(c))
            {
                End();
            }
            else
            {
                word.Append(c);
            }
        }

        End();
        return words;
    }

    // ---- The form of a value: the one judge (the review's eleventh pass, 2026-11-30, L3) ----

    /// <summary>
    /// What one word of a setting's value names, by its text alone (the review's eleventh pass, L3: with
    /// <see cref="FormOf"/>, the only place a value's form is judged). The scan reads a word as a path only in the
    /// forms it fully understands; every other form is a place it does not read.
    /// </summary>
    public enum WordForm
    {
        /// <summary>No slash, no backslash, no drive: a program git's shell finds on the PATH, or an argument.</summary>
        Bare,

        /// <summary>A path from where the program runs, with a slash or a backslash in it: <c>./tools/lint.sh</c>, <c>tools/lint.sh</c>.</summary>
        Relative,

        /// <summary>A drive's path: <c>C:/tools/lint.sh</c>.</summary>
        Drive,

        /// <summary>The shell's form of a drive's path, <c>/c/tools/lint.sh</c>: read as <c>C:/tools/lint.sh</c> in a command, never where git opens the path itself.</summary>
        ShellDrive,

        /// <summary>Rooted without a drive: <c>/tmp/lint.sh</c> (the shell's own root, or the current drive's; L1, never read), or a share, <c>//server/x</c>.</summary>
        Rooted,

        /// <summary>Through <c>~</c>: the HOME of whoever runs it, which need not be the folder axGIT would take; never resolved (H2).</summary>
        Home,

        /// <summary>git's own <c>%(prefix)/</c>, the folder git is installed in.</summary>
        GitPrefix,

        /// <summary>A drive with no separator after it, <c>C:lint.sh</c>: relative to that drive's own current folder.</summary>
        DriveRelative,
    }

    /// <summary>The form of one word (<see cref="WordForm"/>), its quotes taken off already (<see cref="Words"/>).</summary>
    public static WordForm FormOfWord(string word)
    {
        if (word.Length == 0)
        {
            return WordForm.Bare;
        }

        if (word[0] == '~')
        {
            return WordForm.Home;
        }

        if (word.StartsWith("%(", StringComparison.Ordinal))
        {
            return WordForm.GitPrefix;
        }

        if (word.Length >= 2 && char.IsAsciiLetter(word[0]) && word[1] == ':')
        {
            return word.Length > 2 && word[2] is '/' or '\\' ? WordForm.Drive : WordForm.DriveRelative;
        }

        if (word.Length >= 3 && word[0] == '/' && char.IsAsciiLetter(word[1]) && word[2] == '/')
        {
            return WordForm.ShellDrive;
        }

        if (word[0] is '/' or '\\')
        {
            return WordForm.Rooted;
        }

        return word.Contains('/') || word.Contains('\\') ? WordForm.Relative : WordForm.Bare;
    }

    /// <summary>
    /// The form of a whole value that names a program (the eleventh pass, H3 and M1; L3: the one judge, with
    /// <see cref="FormOfWord"/>). Plain (<see cref="IsPlain"/>) or not, and then what its first word is.
    /// </summary>
    public enum ValueForm
    {
        /// <summary>Not in the plain form: a character outside the plain ones (<see cref="IsPlain"/>), a quote left open, nothing at all.</summary>
        NotPlain,

        /// <summary>Plain, one word, a file in drive form or relative with a slash: the one form of a hook of the settings that axGIT hashes.</summary>
        OneFile,

        /// <summary>Plain, a program named by its path (a drive's, a relative one or the shell's form of a drive) and its arguments.</summary>
        Command,

        /// <summary>Plain, its first word a bare name, which git's shell finds on the PATH.</summary>
        OnThePath,

        /// <summary>Plain, its first word through <c>~</c>.</summary>
        Home,

        /// <summary>Plain, its first word in a form axGIT does not follow: rooted without a drive, git's <c>%(prefix)</c>, a drive with no separator.</summary>
        NotFollowed,
    }

    /// <summary>The form of a value that names a program (<see cref="ValueForm"/>).</summary>
    public static ValueForm FormOf(string value)
    {
        if (!IsPlain(value) || Words(value) is not { Count: > 0 } words)
        {
            return ValueForm.NotPlain;
        }

        return FormOfWord(words[0]) switch
        {
            WordForm.Bare => ValueForm.OnThePath,
            WordForm.Home => ValueForm.Home,
            WordForm.Relative or WordForm.Drive => words.Count == 1 ? ValueForm.OneFile : ValueForm.Command,
            WordForm.ShellDrive => ValueForm.Command,
            _ => ValueForm.NotFollowed,
        };
    }

    /// <summary>
    /// Whether a value is in the plain form (the eleventh pass: a positive list, not a list of what the shell treats
    /// specially): every character a letter, a digit, or one of <c>- _ . / : + , @ % ~</c>, a space, a tab or a quote,
    /// and every quote closed. So no <c>$</c>, backtick, backslash, <c>;</c>, <c>&amp;</c>, <c>|</c>, <c>&lt;</c>,
    /// <c>&gt;</c>, parenthesis, <c>*</c>, <c>?</c>, <c>[</c>, brace, <c>=</c>, <c>#</c>, <c>!</c> or line break, in
    /// quotes or not: what the shell would make of those is not read.
    /// </summary>
    public static bool IsPlain(string value)
    {
        if (value.Length == 0)
        {
            return false;
        }

        char? quote = null;
        foreach (var c in value)
        {
            if (!IsPlainCharacter(c))
            {
                return false;
            }

            if (quote is null && c is '"' or '\'')
            {
                quote = c;
            }
            else if (c == quote)
            {
                quote = null;
            }
        }

        return quote is null;
    }

    private static bool IsPlainCharacter(char c) =>
        char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or '/' or ':' or '+' or ',' or '@' or '%' or '~' or ' ' or '\t' or '"' or '\'';

    /// <summary>
    /// Whether a value holds what axGIT does not follow in any form (M1 of the eleventh pass): a <c>$</c> (a variable,
    /// <c>$PWD</c> the work tree among them), a backtick (a command's output) or a backslash (the shell's escape, so that
    /// <c>C:\x\lint.sh</c> runs <c>C:xlint.sh</c>, from the drive's current folder). A program setting with one is set to
    /// nothing on the changing commands, as one in the work tree is.
    /// </summary>
    public static bool CannotFollow(string value) => value.Any(c => c is '$' or '`' or '\\');

    /// <summary>
    /// The pieces of a value between whitespace, quotes and every character outside the plain form (M1): <c>cd aaa
    /// &amp;&amp; sh smudge.sh</c> gives cd, aaa, sh and smudge.sh. The scan asks of each whether it names an entry of
    /// the work tree, from the folder git runs programs in; a word with no slash names one too (<c>sh smudge.sh</c>).
    /// </summary>
    public static IReadOnlyList<string> Pieces(string value)
    {
        var pieces = new List<string>();
        var piece = new System.Text.StringBuilder();
        foreach (var c in value.Append(' '))
        {
            if (IsPlainCharacter(c) && c is not (' ' or '\t' or '"' or '\''))
            {
                piece.Append(c);
            }
            else if (piece.Length > 0)
            {
                pieces.Add(piece.ToString());
                piece.Clear();
            }
        }

        return pieces;
    }

    /// <summary>Why a hook of the settings is set aside by its value's form (H3 of the eleventh pass); null for the plain form, <see cref="ValueForm.OneFile"/>, whose file the scan then hashes.</summary>
    public static string? HookFormAside(string value) => FormOf(value) switch
    {
        ValueForm.OneFile => null,
        ValueForm.OnThePath => FoundOnPath,
        ValueForm.Home => ThroughHome,
        _ => NotAPlainPath,
    };

    /// <summary>
    /// Whether a path of a setting (an include, a hooks folder, a word of a command, a submodule's work tree) is one
    /// the scan reads as git does (the sixth pass, M1; until the eleventh pass <c>Readable</c> in the scan); otherwise
    /// the place is named, and nothing read. Not so: whitespace at its start or end, a control character, and the forms
    /// of <see cref="FormOfWord"/> it does not follow: <c>~</c> (H2 of the eleventh pass: never resolved, also
    /// <c>~/</c>), git's own <c>%(prefix)/</c>, a drive without a separator (<c>C:x</c>); where git opens the path itself
    /// (<paramref name="byGit"/>) a path rooted without a drive (the current drive's) or in the shell's form of a drive;
    /// in a command any path rooted without a drive but the shell's form of a drive (L1 of the eleventh pass: never read
    /// at the drive's root). A share is the caller's to name, as on another computer.
    /// </summary>
    public static bool IsReadablePath(string value, bool byGit)
    {
        if (value.Length == 0 || char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1]) || value.Any(char.IsControl))
        {
            return false;
        }

        return FormOfWord(value) switch
        {
            WordForm.Home or WordForm.GitPrefix or WordForm.DriveRelative => false,
            WordForm.Rooted => byGit && value.Length > 1 && value[1] is '/' or '\\',
            WordForm.ShellDrive => !byGit,
            _ => true,
        };
    }

    // ---- What git is run with where a program lies in the work tree (T4) ----

    /// <summary>
    /// No hooks for a run (an empty folder of axKit's own, <see cref="EmptyHooksFolder"/>, emptied again for each
    /// run, the caller giving it back with <see cref="ReleaseHooksFolder"/>). Until the fourth pass this held an
    /// empty credential helper too, for the runs of a repository that was not trusted; there are none now (T1).
    /// </summary>
    public static IReadOnlyList<GitSetting> Careful => [new("core.hooksPath", EmptyHooksFolder())];

    /// <summary>
    /// A run with no hook at all (H1 of the review's ninth pass, 2026-11-29; H-B of the tenth): what every read of a
    /// trusted repository runs with, and a changing command while a hook is set aside (<see cref="TrustScan.SetAside"/>,
    /// with <paramref name="inTree"/>, its programs in the work tree set to nothing as <see cref="Overrides"/> does):
    /// <list type="bullet">
    /// <item>the empty hooks folder (<see cref="Careful"/>);</item>
    /// <item>git's own broad switch for every hook of the settings, <c>hook.&lt;event&gt;.enabled=false</c> for each event
    /// of <see cref="HookNames"/> (<see cref="EveryEventOff"/>), which needs nothing from the scan: it turns off a hook an
    /// included file, the global or the system settings name, or one whose event alone the repository sets;</item>
    /// <item>and each hook of the settings the scan found, <paramref name="settingsHooks"/> by their names
    /// (<see cref="TrustScan.SettingsHooks"/>, from every file read, included ones too), off by its own two switches
    /// as well (<see cref="Overrides"/>).</item>
    /// </list>
    /// A read that refreshes the index (a status) ran post-index-change, a hook axGIT could not hash among them; now a
    /// read runs none, also one the user trusted.
    /// </summary>
    public static IReadOnlyList<GitSetting> NoHooks(IReadOnlyList<string> settingsHooks, IReadOnlyList<string>? inTree = null) =>
        [.. Overrides([.. inTree ?? [], "core.hookspath", .. settingsHooks.Select(name => $"hook.{name}.command")], []).Concat(EveryEventOff).Distinct()];

    /// <summary>
    /// git's switch that turns off every hook of an event (H-B of the review's tenth pass): <c>hook.&lt;event&gt;.enabled=false</c>,
    /// "no hooks fire for that event", for each event of <see cref="HookNames"/>. From git-hook's page of git 2.55.0 on
    /// git-scm.com, unchanged to 2.56.1, as the sixth pass read it (L2); the newest git readable on the development
    /// computer without the network, 2.53.0.windows.2, has no hooks of the settings at all (its git-hook page documents
    /// <c>git hook run</c> alone, its git-config page no <c>hook.</c> section), so on it these settings are names git
    /// does not read, and the tests hold the arguments, not a run. It also turns off the hooks folder's hook of each
    /// event, which is why it is given only where no hook runs anyway.
    /// </summary>
    public static IReadOnlyList<GitSetting> EveryEventOff => [.. HookNames.Select(hook => new GitSetting($"hook.{hook}.enabled", "false"))];

    /// <summary>The name of a hook of the settings that a setting belongs to (<c>lint</c> of <c>hook.lint.command</c> or <c>hook.lint.event</c>, which may hold dots), as written; null for a setting of no such hook.</summary>
    public static string? SettingsHookName(string setting) => SettingsHookPart().Match(setting.Trim()) is { Success: true } match ? match.Groups[1].Value : null;

    /// <summary>Whether a setting is the command of a hook of the settings, <c>hook.&lt;name&gt;.command</c>.</summary>
    public static bool IsSettingsHookCommand(string setting) => SettingsHook().IsMatch(setting.Trim());

    /// <summary>
    /// The settings a run is given to set <paramref name="risks"/> aside, through the environment
    /// (<see cref="GitRunner.SetOverrides"/>), where a name may hold an equals sign; empty when
    /// <paramref name="risks"/> is. The second line behind T1: since the fourth pass no run is made in a repository
    /// the user has not trusted, and this is what a trusted repository's changing commands run with when a program
    /// or its hooks folder lies in its work tree (<see cref="TrustScan.InTree"/>, T4), where a switch or a pull can
    /// change them while git runs (a switch brought a post-checkout hook and ran it, M3).
    /// <list type="bullet">
    /// <item>Every name that runs a program or names a proxy, set to nothing, once, whichever repository it was
    /// found in (the settings reach git's runs inside a submodule; with core.unsetenvvars given on the command line
    /// by every run, <see cref="GitRunner.Command"/>, a repository's own can no longer clear them, H1).</item>
    /// <item><c>protocol.git.allow=never</c> when <c>core.gitProxy</c> is named: git takes the first proxy command
    /// it reads, the repository's, so an empty one after it sets nothing aside.</item>
    /// <item>When a risk is no hook and no such name: every filter of <paramref name="filters"/> set to nothing and
    /// not required (a filter may obey the repository's settings, as Git LFS does).</item>
    /// <item><see cref="Careful"/>: no hooks.</item>
    /// </list>
    /// </summary>
    public static IReadOnlyList<GitSetting> Overrides(IReadOnlyList<string> risks, IReadOnlyList<string> filters)
    {
        if (risks.Count == 0)
        {
            return [];
        }

        var list = new List<GitSetting>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        var gitProxy = false;
        var notKnown = false;
        foreach (var risk in risks.Select(Own))
        {
            if (risk.StartsWith(HookMark, StringComparison.Ordinal))
            {
                continue;
            }

            if (!RunsAProgram(risk) && !NamesAProxy(risk))
            {
                notKnown = true;
                continue;
            }

            gitProxy |= risk.Equals("core.gitproxy", StringComparison.OrdinalIgnoreCase);
            if (SettingsHook().Match(risk) is { Success: true } hook)
            {
                // L7 (the fifth pass): a hook of the settings (git 2.54 and later) with an empty command is one git
                // cannot start, and the command stopped; git documents two switches for it instead (2.54.0, 2.56.1):
                // an empty event empties its list of events, and enabled=false turns it off. Older git knows neither.
                // The sixth pass (L2) read git-hook's page again (git-scm.com, 2.55.0, unchanged to 2.56.1): it also
                // documents hook.<event>.enabled=false, "no hooks fire for that event", the broader switch, which turns
                // off every hook of an event, the repository's own hooks folder's too, and needs each event named;
                // the two per-hook switches are the plainer ones, and stay. Not runnable on git 2.53, which knows none.
                if (names.Add(risk))
                {
                    list.Add(new GitSetting($"hook.{hook.Groups[1].Value}.event", string.Empty));
                    list.Add(new GitSetting($"hook.{hook.Groups[1].Value}.enabled", "false"));
                }

                continue;
            }

            // The hooks folder is set below.
            if (!risk.Equals("core.hookspath", StringComparison.OrdinalIgnoreCase) && names.Add(risk))
            {
                list.Add(new GitSetting(risk, string.Empty));
            }
        }

        if (gitProxy)
        {
            list.Add(new GitSetting("protocol.git.allow", "never"));
        }

        if (notKnown)
        {
            foreach (var filter in filters.Distinct(StringComparer.Ordinal))
            {
                list.AddRange(FilterPrograms.Select(program => new GitSetting($"filter.{filter}.{program}", string.Empty)));
                list.Add(new GitSetting($"filter.{filter}.required", "false"));
            }
        }

        list.AddRange(Careful);
        return list;
    }

    /// <summary>The parts of a filter's settings that name its programs.</summary>
    private static readonly string[] FilterPrograms = ["clean", "smudge", "process"];

    /// <summary>
    /// The mark of what a repository would run (AG-1.6, repairs.md R-53; the fourth pass, T4): the SHA-256, as
    /// hexadecimal, of the lines as they are, sorted with ordinal comparison, each with its length in front. The scan
    /// gives the risks and, beside them, the value of every setting that is not harmless, the content's hash of every
    /// hook and of every file such a setting names (included settings files among them), and each hooks folder's
    /// listing (<see cref="TrustScan.Mark"/>), and since the seventh pass (T2) the source of every other risk that
    /// names a file, a link or a value (<see cref="Marked"/>). A trust is kept with it, so that a repository whose hook,
    /// program or included file changed is asked about again; until the fourth pass it marked the names alone. Until
    /// the seventh pass (T3) every line was put in lower case, so that a value differing in case alone
    /// ("echo ABC", "echo abc") kept the mark; now only a setting's name is put in git's own form
    /// (<see cref="NameOfSetting"/>), where git itself does not tell case.
    /// </summary>
    public static string Mark(IEnumerable<string> lines) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
            AxKit.Core.SettingsSeal.Text(lines.Order(StringComparer.Ordinal)))));

    /// <summary>
    /// A setting's name for the mark (T3): its section and its variable in lower case, which git reads without case,
    /// and its middle part as written, which git tells by case ([filter "X"] is another filter than [filter "x"]).
    /// git's parser lists names so already; this holds the mark to it whatever a version of git lists.
    /// </summary>
    public static string NameOfSetting(string name)
    {
        var first = name.IndexOf('.');
        var last = name.LastIndexOf('.');
        return first < 0 ? name.ToLowerInvariant()
            : first == last ? name.ToLowerInvariant()
            : $"{name[..first].ToLowerInvariant()}{name[first..(last + 1)]}{name[(last + 1)..].ToLowerInvariant()}";
    }

    // ---- The kinds of risk, and what marks each (the seventh pass, T2) ----

    /// <summary>
    /// Every kind of risk the scan names (<see cref="Risk.Kind"/>), given by the code that adds the risk (the eighth
    /// pass, N5: until then read back from its words, so that words of another form had no kind or another). A new kind
    /// of risk joins this list, the notice's part for it (<see cref="Sort"/>), and a row in the class test of
    /// <c>GitTrustShownTests</c> that changes its source and sees the mark change, or a reason it is not marked
    /// (<see cref="NotMarked"/>). The scan adds no risk without a kind: its one way to add one takes a <see cref="Risk"/>.
    /// </summary>
    public enum RiskKind
    {
        /// <summary>A setting not known to be harmless: its value is marked.</summary>
        Setting,

        /// <summary>A fetch line that writes outside refs/remotes: the setting's value is marked.</summary>
        FetchOutside,

        /// <summary>A value or a .git or commondir file that names another computer or a device path: the value, or the file's content, is marked.</summary>
        OnAnotherComputer,

        /// <summary>A path the scan does not read: the value that names it, or the file's content, is marked.</summary>
        NotReadPlace,

        /// <summary>A hook: its content is marked.</summary>
        Hook,

        /// <summary>A hook, or a hooks folder, axGIT cannot hash (N1): set aside on every changing command, so its content never runs through axGIT; not marked (<see cref="NotMarked"/>).</summary>
        HookSetAside,

        /// <summary>A settings file an include names that the scan does not parse (H-A of the tenth pass): every hook set aside; its path is in the risk's words, so the include's value is marked.</summary>
        IncludeSetAside,

        /// <summary>A link: its target, as written in the link, is marked.</summary>
        Link,

        /// <summary>The alternates: the content of both files is marked.</summary>
        Alternates,

        /// <summary>A .git or commondir file that names a folder outside the work tree: the file's content is marked.</summary>
        OutsideTheWorkTree,

        /// <summary>A legacy remotes or branches file: its content is marked.</summary>
        Legacy,

        /// <summary>A .git file axGIT does not read: its content is marked.</summary>
        GitFileNotRead,

        /// <summary>A submodule's core.worktree elsewhere: its value is marked.</summary>
        WorkTreeElsewhere,

        /// <summary>An index axGIT does not read: not marked (<see cref="NotMarked"/>).</summary>
        IndexNotRead,

        /// <summary>Folders deeper than axGIT looks: not marked (<see cref="NotMarked"/>).</summary>
        TooDeep,
    }

    /// <summary>
    /// Why a kind of risk is not marked by its source: each says that axGIT did not read what is there, so the trust
    /// is given for what it cannot know (the notice names it), and git's own behaviour with it; or that what is there
    /// never runs through axGIT. An index changes at every command git runs, so marking its content would ask again
    /// after every stage and commit. Null for a kind that is marked. Since the eighth pass (N2) a repository inside that
    /// could not be read is no risk but the scan's problem.
    /// </summary>
    public static string? NotMarked(RiskKind kind) => kind switch
    {
        RiskKind.HookSetAside => "The hook is set aside on every command axGIT runs that changes the repository: whatever it holds never runs through axGIT, so the trust is not given for it.",
        RiskKind.IndexNotRead => "The index changes at every command git runs; the trust is given for an index axGIT does not read.",
        RiskKind.TooDeep => "What lies deeper is not read: the trust is given for folders axGIT does not look into.",
        _ => null,
    };

    /// <summary>Whether a kind of risk marks its source (<see cref="NotMarked"/>).</summary>
    public static bool Marked(RiskKind kind) => NotMarked(kind) is null;

    /// <summary>A kind of setting that names a program: its pattern (a regular expression over the whole name, without case) and names of that kind, written out.</summary>
    public sealed record ProgramName(string Pattern, IReadOnlyList<string> Examples);

    /// <summary>The sections whose drivers and tools name programs, and the variables that do.</summary>
    private static readonly string[] DriverSections = ["diff", "merge", "filter", "difftool", "mergetool"];

    private static readonly string[] DriverVariables = ["command", "textconv", "driver", "clean", "smudge", "process", "cmd", "path"];

    /// <summary>
    /// The names known to run a program when one of the commands axGIT runs needs it: the core programs; the
    /// external diff; diff, merge and filter drivers and the tools' commands; a pager for one command; credential
    /// helpers; the signing programs and the command that finds an ssh signing key; the editors; a commit
    /// trailer's command; a hook set in the configuration; the remote's own programs and its helper
    /// (<c>vcs</c>). This list decides no longer whether a repository is asked about (every name outside
    /// <see cref="Inert"/> is): it says which risks the notice calls programs, and which are set to nothing by
    /// their name where they lie in the work tree (T4). Each kind carries names of it written out, and the test of
    /// the second line (<c>GitSessionTests</c>) sets every one of them to a program that leaves a mark and runs
    /// every command axGIT has with <see cref="Overrides"/>: the mark never comes.
    /// </summary>
    public static readonly IReadOnlyList<ProgramName> ProgramNamesTable =
    [
        new(@"core\.(fsmonitor|hookspath|sshcommand|pager|editor|askpass|gitproxy|alternaterefscommand)",
            ["core.fsmonitor", "core.hooksPath", "core.sshCommand", "core.pager", "core.editor", "core.askPass", "core.gitProxy", "core.alternateRefsCommand"]),
        new(@"diff\.external", ["diff.external"]),
        new($@"({string.Join('|', DriverSections)})\..+\.({string.Join('|', DriverVariables)})",
            [.. DriverSections.SelectMany(section => DriverVariables.Select(variable => $"{section}.x.{variable}"))]),
        new(@"pager\..+", ["pager.status", "pager.log", "pager.diff", "pager.show", "pager.branch", "pager.commit"]),
        new(@"credential(\..+)?\.helper", ["credential.helper", "credential.https://cred.example.invalid.helper"]),
        new(@"gpg(\..+)?\.program", ["gpg.program", "gpg.openpgp.program", "gpg.ssh.program", "gpg.x509.program"]),
        new(@"gpg\.ssh\.defaultkeycommand", ["gpg.ssh.defaultKeyCommand"]),
        new(@"sequence\.editor", ["sequence.editor"]),
        new(@"trailer\..+\.(command|cmd)", ["trailer.x.command", "trailer.x.cmd"]),
        new(@"hook\..+\.command", ["hook.x.command"]),
        new(@"remote\..+\.(uploadpack|receivepack|proxy|vcs)", ["remote.origin.uploadpack", "remote.origin.receivepack", "remote.origin.proxy", "remote.origin.vcs"]),
        new(@"uploadpack\.packobjectshook", ["uploadpack.packObjectsHook"]),
    ];

    /// <summary>The kinds of <see cref="ProgramNamesTable"/> as one expression over the whole name.</summary>
    private static readonly Regex ProgramNames =
        new("^(" + string.Join('|', ProgramNamesTable.Select(kind => kind.Pattern)) + ")$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>A proxy for http and https, for every address or for those under one (<c>http.proxy</c>, <c>http.address.proxy</c>); a remote's own, <c>remote.name.proxy</c>, is among the program names.</summary>
    [GeneratedRegex(@"^http(\..+)?\.proxy$", RegexOptions.IgnoreCase)]
    private static partial Regex ProxyNames();

    /// <summary>A hook of the settings, <c>hook.&lt;name&gt;.command</c>, with its name (which may hold dots) as git lists it.</summary>
    [GeneratedRegex(@"^hook\.(.+)\.command$", RegexOptions.IgnoreCase)]
    private static partial Regex SettingsHook();

    /// <summary>Any setting of a hook of the settings, <c>hook.&lt;name&gt;.&lt;variable&gt;</c>, with its name.</summary>
    [GeneratedRegex(@"^hook\.(.+)\.[^.]+$", RegexOptions.IgnoreCase)]
    private static partial Regex SettingsHookPart();
}

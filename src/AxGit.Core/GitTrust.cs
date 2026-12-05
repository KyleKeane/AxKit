using System.Text.RegularExpressions;

namespace AxGit.Core;

/// <summary>
/// What git runs with in a repository the user said to run git in (SPEC.md AG-1.6; the maintainer's decision of
/// 2026-11-30, which pruned twelve review rounds of axGIT's own reading of git's files back to this): ask git, never
/// imitate it. axGIT reads none of git's settings files, paths or shell syntax itself. Before each command it asks
/// git what git resolved (<see cref="GitRemote.SettingsArguments"/>); every git process it starts runs no hook
/// (<see cref="NoHooks"/>), and it works on the repository only while every setting of the repository's own scopes
/// is one of the table of settings known to be harmless (<see cref="Known"/>, <see cref="Unknown"/>; the one look at
/// the prune, 2026-11-30: a table of what is forbidden, git's program keys, is never complete, so the table is of what
/// is allowed, and anything else stops). The user's own global and system settings are theirs and stay in force.
/// What the repository has is shown to the user (Repository hooks, <see cref="RepositoryHooks"/>), who uses it only
/// by their own action, in axTerminal.
///
/// This class is the one table of the words of it (<see cref="QuestionTitle"/>, <see cref="QuestionText"/> and the
/// rest; the spec, the guide and SECURITY.md quote them whole) and of its rules. Pure but for the empty hooks folder.
/// </summary>
public static partial class GitTrust
{
    // ---- The words ----

    /// <summary>The question's title, asked once per repository before axGIT runs git in it at all.</summary>
    public const string QuestionTitle = "Run git in this repository?";

    /// <summary>The question's text after its title.</summary>
    public const string QuestionText = "Its settings can point git at files on other computers, and on Windows reaching one can hand that computer your sign-in hash. axGIT never runs this repository's hooks, and opens it only when every setting it holds is one axGIT knows to be harmless; Repository hooks shows any other.";

    /// <summary>The whole question, as the documents quote it.</summary>
    public const string Question = QuestionTitle + " " + QuestionText;

    // ---- The answer kept ----

    /// <summary>The app the answers are kept under in the bundle's consent file (bundle AX-11.5a, 2026-12-02; in <c>trusted</c> of axGIT.json until then).</summary>
    public static string ConsentApp => AxKit.Core.Dispatch.Of(AxKit.Core.Dispatch.AxGit).ConsentApp;

    /// <summary>What the answer is for, in the words About, Licence lists it with: the repository by its root.</summary>
    public static string ConsentTargetOf(string root) => "Git in the repository " + root.TrimEnd('\\', '/');

    /// <summary>
    /// Whether the user said to run git in the repository at <paramref name="root"/> whose <c>.git</c> is
    /// <paramref name="identity"/> (AG-1.6): an agreement in the consent file, read now, for the same path with the same
    /// lasting identity as its mark. Another repository at the same path (a clone made again) is asked about as a new
    /// one, and one whose identity does not last (a share, a FAT drive, <see cref="FolderIdentity.Lasting"/>) at every
    /// opening.
    /// </summary>
    public static bool Trusts(string consentFile, string root, FolderIdentity? identity) =>
        identity is { Lasting: true } && AxKit.Core.Consent.Given(consentFile, ConsentApp, ConsentTargetOf(root), identity.Text);

    /// <summary>The answer kept for the repository, replacing one for an earlier <c>.git</c> at its path; false when it could not be written, and when the identity does not last, where nothing is kept.</summary>
    public static bool Keep(string consentFile, string root, FolderIdentity? identity, string version, DateTime when) =>
        identity is { Lasting: true } && AxKit.Core.Consent.Record(consentFile, ConsentApp, ConsentTargetOf(root), version, when, identity.Text);

    /// <summary>
    /// What every command says, the opening first, while the repository's own settings hold any that is not
    /// <see cref="Known"/> (<see cref="Unknown"/>): "axGIT does not open this repository: its settings hold
    /// include.path and core.editor that axGIT does not know. Repository hooks shows them; you can use the repository
    /// in axTerminal." Each name once, as git listed it.
    /// </summary>
    public static string NotOpenedFor(IReadOnlyList<ListedSetting> unknown)
    {
        var names = unknown.Select(setting => setting.Name).Distinct(StringComparer.Ordinal).ToList();
        var listed = names.Count < 2 ? string.Join(string.Empty, names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
        return $"axGIT does not open this repository: its settings hold {listed} that axGIT does not know. Repository hooks shows them; you can use the repository in axTerminal.";
    }

    /// <summary>
    /// What the opening and every command say when the repository, its git folder, its common folder or a settings
    /// file of its own lies on another computer (the one look at the allow-list, H2; <see cref="GitSession"/>); the
    /// window says it before the question for a repository on a share, and asks nothing.
    /// </summary>
    public const string OnAnotherComputer = "axGIT does not open a repository on another computer: its files can change between axGIT's check and git's command. Use it in axTerminal.";

    /// <summary>
    /// What the opening and every command say with a git older than 2.44 (<see cref="GitRunner.Oldest"/>; the one look
    /// at the allow-list, H3), after git's own words for its version: "axGIT needs Git 2.44 or later, and this one says
    /// git version 2.43.0: ...".
    /// </summary>
    public static string TooOld(string printed)
    {
        var line = printed.Split('\n').Select(part => part.Trim()).FirstOrDefault(part => part.Length > 0) ?? "nothing";
        return $"axGIT needs Git {GitRunner.Oldest} or later, and this one says {line}: an older git fetches what a partial clone left out by itself, without asking. Update Git, or use the repository in axTerminal.";
    }

    /// <summary>The first line of Repository hooks, before the hooks and the settings.</summary>
    public const string ReportHead = "This is the repository's own code and the settings axGIT does not know. axGIT checked none of it and runs none of it.";

    /// <summary>Repository hooks when there is neither a hook nor a setting axGIT does not know.</summary>
    public const string ReportEmpty = "Nothing: the hooks folder holds no hook, the settings hold no hook, and every setting of the repository's is one axGIT knows.";

    /// <summary>
    /// The sentence said once after a changing command, for the hooks it did not run (<see cref="GitResult.Skipped"/>):
    /// "axGIT did not run the pre-commit hook and the hook lint; Repository hooks shows them." Empty for none.
    /// </summary>
    public static string Skipped(IReadOnlyList<string> names) => names.Count switch
    {
        0 => string.Empty,
        1 => $"axGIT did not run {names[0]}; Repository hooks shows it.",
        _ => $"axGIT did not run {string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}; Repository hooks shows them.",
    };

    /// <summary>The title of the question before a hook is handed to axTerminal.</summary>
    public const string OpenTitle = "Open it in axTerminal?";

    /// <summary>The question's text: the command whole, whose code it is, that nothing of it was checked, and that it is not sent.</summary>
    public static string OpenText(string command) =>
        $"{command}\nThis is the repository's code, not axKit's, and axKit checked nothing of it. axTerminal gets it typed into its command field and does not send it: read it there, and press Enter only if you want to run it.";

    // ---- The empty hooks folder ----

    /// <summary>
    /// The hooks folder every run is given (<see cref="NoHooks"/>): a folder of axKit's own under the local application
    /// data, <c>%LOCALAPPDATA%\AxKit\axGIT-no-hooks</c>, a full path, made when missing and emptied before each use
    /// (<see cref="EmptyHooksFolder"/>). The tests point it at a folder of their own.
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

    // ---- The hooks ----

    /// <summary>
    /// Every hook git knows by its name: the headings of git's own list, githooks (Documentation/githooks.adoc of git
    /// 2.53.0.windows.2, the version on the first line of the fixture <c>tests/fixtures/git/githooks.txt</c>, which
    /// <c>GitTrustTests</c> holds this table to; renewed by hand when git adds one). Each is an event every run turns
    /// off (<see cref="EveryEventOff"/>), and a file of the hooks folder by one of these names is a hook Repository
    /// hooks shows.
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

    /// <summary>
    /// git's switch that turns off every hook of an event, <c>hook.&lt;event&gt;.enabled=false</c> ("no hooks fire for
    /// that event", git-hook of git 2.55.0 and 2.56.1 on git-scm.com), for each event of <see cref="HookNames"/>: a hook
    /// of anyone's settings, a file the global settings include among them. git 2.53, on the development computer,
    /// knows no hooks of the settings and reads these as names of nothing.
    /// </summary>
    public static IReadOnlyList<GitSetting> EveryEventOff => [.. HookNames.Select(hook => new GitSetting($"hook.{hook}.enabled", "false"))];

    /// <summary>
    /// What every git process of a session runs with so that no hook runs (SPEC.md AG-1.6): the empty hooks folder
    /// (<see cref="EmptyHooksFolder"/>, given back after the run with <see cref="ReleaseHooksFolder"/>), every event
    /// off (<see cref="EveryEventOff"/>), and each hook of the settings git listed (<paramref name="listed"/>, any
    /// scope), off by its own two switches (an empty event list and enabled=false, git 2.54 and later).
    /// </summary>
    public static IReadOnlyList<GitSetting> NoHooks(IReadOnlyList<ListedSetting> listed)
    {
        var list = new List<GitSetting> { new("core.hooksPath", EmptyHooksFolder()) };
        list.AddRange(EveryEventOff);
        foreach (var name in SettingsHookNames(listed))
        {
            list.Add(new GitSetting($"hook.{name}.event", string.Empty));
            list.Add(new GitSetting($"hook.{name}.enabled", "false"));
        }

        return list;
    }

    /// <summary>
    /// The names of the hooks of the settings git listed (<c>lint</c> of <c>hook.lint.command</c> or <c>hook.lint.event</c>,
    /// which may hold dots), each once, in git's order; of the settings files alone, never of the command's own scope,
    /// where git lists what axGIT itself gave the question (every event off).
    /// </summary>
    public static IReadOnlyList<string> SettingsHookNames(IReadOnlyList<ListedSetting> listed) =>
        [.. listed.Where(setting => !setting.Scope.Equals("command", StringComparison.OrdinalIgnoreCase))
            .Select(setting => SettingsHookPart().Match(setting.Name)).Where(match => match.Success).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal)];

    /// <summary>Any setting of a hook of the settings, <c>hook.&lt;name&gt;.&lt;variable&gt;</c>, with its name.</summary>
    [GeneratedRegex(@"^hook\.(.+)\.[^.]+$", RegexOptions.IgnoreCase)]
    private static partial Regex SettingsHookPart();

    // ---- The settings known to be harmless (AG-1.6b) ----

    /// <summary>
    /// The scopes git names for the user's own settings and for the command's, which stay in force and are not asked
    /// about: the computer's, the user's, and the command's (axGIT's own settings and any the user's environment gives).
    /// Every other scope git names is the repository's (its <c>config</c> and its <c>config.worktree</c>, what they
    /// include among them, and any scope git may name later): closed, so that a scope nobody listed stops too.
    /// </summary>
    public static readonly IReadOnlyList<string> UserScopes = ["system", "global", "command"];

    /// <summary>
    /// Whether a setting comes from the repository's own settings: any scope but <see cref="UserScopes"/>, what they
    /// include among them; and, whatever scope git names, a setting read from a file inside the repository's folders
    /// (<paramref name="folders"/>: the work tree, the git folder and the common folder; the one look at the allow-list,
    /// H1: the user's own global or system file named by <c>GIT_CONFIG_GLOBAL</c> or <c>GIT_CONFIG_SYSTEM</c> is the
    /// user's only while it lies outside the repository, whose content a pull can change).
    /// </summary>
    public static bool OfRepository(ListedSetting setting, IReadOnlyList<string> folders) =>
        !UserScopes.Contains(setting.Scope, StringComparer.OrdinalIgnoreCase)
        || (OriginFile(setting.Origin, folders.FirstOrDefault()) is { } file && folders.Any(folder => RepositoryFiles.Under(folder, file)));

    /// <summary>
    /// The file a setting was read from, as a full path, from git's origin (<c>file:.git/config</c>, a path relative to
    /// the folder git ran in, <paramref name="root"/>, or a full one, with either slash); null for an origin that is no
    /// file (<c>command line:</c>, a blob, standard input) or a path that cannot be read. Pure.
    /// </summary>
    public static string? OriginFile(string origin, string? root)
    {
        const string FromAFile = "file:";
        if (!origin.StartsWith(FromAFile, StringComparison.Ordinal) || origin.Length == FromAFile.Length)
        {
            return null;
        }

        try
        {
            var path = origin[FromAFile.Length..];
            return Path.GetFullPath(Path.IsPathRooted(path) || root is null ? path : Path.Combine(root, path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    /// A setting known to be harmless: its name as git lists it, in lower case, with a star for a middle part of any
    /// text (<c>remote.*.url</c>), and why, in a few words. <paramref name="Value"/>: known only with this value
    /// exactly (Git LFS's own filter, as <c>git lfs install --local</c> writes it).
    /// </summary>
    public sealed record KnownSetting(string Name, string Reason, string? Value = null);

    /// <summary>
    /// The settings a repository's own scopes may hold for axGIT to work on it (the one look at the prune, 2026-11-30;
    /// the review's second pass of 2026-11-27 had the same rule as <c>Inert</c>, which the prune took away): every
    /// other setting stops every command, the opening first (<see cref="Unknown"/>, <see cref="NotOpenedFor"/>). Here
    /// is what <c>git init</c>, <c>git clone</c> (a partial one among them), a branch that follows a remote,
    /// <c>git remote add</c>, <c>git submodule add</c>, <c>git worktree add</c> and <c>git lfs install --local</c>
    /// write, and what Git for Windows, GitHub's gh and Visual Studio Code note, each checked against git-config's
    /// documentation; and the settings whose effect every run of axGIT's overrides (<see cref="GitRunner.Command"/>,
    /// <see cref="NoHooks"/>). Nothing here names a program (but Git LFS's own filter with its own values, the program
    /// the user installed), an address other than a remote's own, which the reminder names before it is reached
    /// (AG-5.4a), or a file outside the repository; <c>include.path</c> and <c>includeIf.*.path</c> are never here:
    /// what they bring in can change between the question and the command. The one look at the allow-list
    /// (2026-11-30) took out the hooks of the settings, <c>hook.*.command</c>, <c>event</c> and <c>enabled</c> (L1: no
    /// everyday tool writes them, and their safety rested on a git that knows the switch turning them off), and the
    /// user's name and address (L2: what a commit carries is the user's own setting, never the repository's), and
    /// keeps <c>core.symlinks</c> only as <c>false</c> (M1: a link checked out as a link can lead git to another
    /// computer). A new entry needs a reason that shows it runs no program, reaches no server and moves no file's
    /// place; <c>GitTrustTests</c> holds the form.
    /// </summary>
    public static readonly IReadOnlyList<KnownSetting> Known =
    [
        new("core.repositoryformatversion", "the format of the repository's files"),
        new("core.filemode", "whether the executable bit counts"),
        new("core.bare", "whether there is a work tree"),
        new("core.logallrefupdates", "whether branch moves are logged"),
        new("core.symlinks", "links checked out as files, which lead nowhere", "false"),
        new("core.ignorecase", "whether names differ by case"),
        new("core.autocrlf", "line ends converted by git itself"),
        new("core.eol", "which line ends git writes"),
        new("core.safecrlf", "whether git refuses a lossy line end"),
        new("core.precomposeunicode", "how accented names compare"),
        new("core.longpaths", "long paths in Git for Windows"),
        new("core.fscache", "a cache inside Git for Windows"),
        new("core.untrackedcache", "a cache kept in the index"),
        new("core.preloadindex", "the index read on several threads"),
        new("core.sparsecheckout", "only some files in the work tree"),
        new("core.sparsecheckoutcone", "the form of that list"),
        new("core.worktree", "overridden: every run names the work tree"),
        new("core.hookspath", "overridden: every run's hooks folder is empty"),
        new("core.fsmonitor", "overridden: every run sets it off"),
        new("core.unsetenvvars", "overridden: every run sets git's default"),
        new("core.quotepath", "overridden: every run sets it"),
        new("color.ui", "overridden: every run sets it"),
        new("maintenance.auto", "overridden: every run turns it off"),
        new("gc.auto", "overridden: every run turns it off"),
        new("http.followredirects", "overridden: every run follows none"),
        new("submodule.recurse", "overridden: every run enters no submodule"),
        new("remote.*.url", "a remote's address, named before it is reached"),
        new("remote.*.pushurl", "a remote's push address, named before it is reached"),
        new("remote.*.fetch", "which branches a fetch brings; axGIT names its own"),
        new("remote.*.tagopt", "whether a fetch brings tags"),
        new("remote.*.promisor", "a partial clone's remote; no object is fetched by itself"),
        new("remote.*.partialclonefilter", "what a partial clone left out"),
        new("extensions.partialclone", "the remote of a partial clone, of older git"),
        new("remote.*.gh-resolved", "a note of GitHub's gh; git does not read it"),
        new("remote.pushdefault", "which remote a push goes to, named before it is reached"),
        new("branch.*.remote", "which remote a branch follows, named before it is reached"),
        new("branch.*.merge", "which branch of the remote it follows"),
        new("branch.*.rebase", "how a pull joins; axGIT only moves forward"),
        new("branch.*.pushremote", "which remote a branch is pushed to, named before it is reached"),
        new("branch.*.description", "a text about the branch"),
        new("branch.*.vscode-merge-base", "a note of Visual Studio Code; git does not read it"),
        new("branch.*.github-pr-owner-number", "a note of Visual Studio Code; git does not read it"),
        new("branch.*.gh-merge-base", "a note of GitHub's gh; git does not read it"),
        new("push.default", "which branches a push sends"),
        new("pull.rebase", "how a pull joins; axGIT only moves forward"),
        new("pull.ff", "whether a pull may merge; axGIT only moves forward"),
        new("init.defaultbranch", "the first branch's name"),
        new("submodule.*.url", "a submodule's address; axGIT enters no submodule"),
        new("submodule.*.active", "whether a submodule is used; axGIT enters none"),
        new("extensions.worktreeconfig", "the work tree's own settings file, read like the rest"),
        new("extensions.objectformat", "the hash of the objects"),
        new("extensions.refstorage", "how branches are stored"),
        new("lfs.repositoryformatversion", "the format of Git LFS's folder"),
        new("lfs.*.access", "how Git LFS signs in to the server named in the key"),
        new("filter.lfs.clean", "Git LFS's own filter, the program the user installed", "git-lfs clean -- %f"),
        new("filter.lfs.smudge", "Git LFS's own filter, the program the user installed", "git-lfs smudge -- %f"),
        new("filter.lfs.process", "Git LFS's own filter, the program the user installed", "git-lfs filter-process"),
        new("filter.lfs.required", "Git LFS's own filter, the program the user installed", "true"),
    ];

    /// <summary>
    /// A setting's name in the form of the table: the section and the variable in lower case, and a star for a
    /// middle part ("remote.*.url" from remote.Origin.URL). The middle part is what lies between the first dot and
    /// the last, as git reads a name, and may hold dots itself; an empty one is no name of the table's.
    /// </summary>
    public static string Shape(string name)
    {
        name = name.Trim();
        var first = name.IndexOf('.');
        var last = name.LastIndexOf('.');
        if (first < 0 || first == last || last == first + 1)
        {
            return name.ToLowerInvariant();
        }

        return $"{name[..first].ToLowerInvariant()}.*.{name[(last + 1)..].ToLowerInvariant()}";
    }

    /// <summary>
    /// Whether a setting is one of <see cref="Known"/>: by its shape, or, for an entry with a value, by its whole name
    /// and that value exactly. The whole name is compared as git compares it (the one look at the allow-list, L3): the
    /// section and the variable in any case, the middle part exactly (<c>filter.LFS.clean</c> is another filter's).
    /// </summary>
    public static bool IsKnown(ListedSetting setting) =>
        Known.Any(known => known.Value is null
            ? known.Name == Shape(setting.Name)
            : SameName(known.Name, setting.Name.Trim()) && known.Value == setting.Value);

    /// <summary>Whether two names of settings are one for git: the section and the variable in any case, the middle part, between the first dot and the last, exactly.</summary>
    private static bool SameName(string one, string other)
    {
        var (first, last) = (one.IndexOf('.'), one.LastIndexOf('.'));
        var (otherFirst, otherLast) = (other.IndexOf('.'), other.LastIndexOf('.'));
        if (first == last || otherFirst == otherLast)
        {
            return first == last && otherFirst == otherLast && one.Equals(other, StringComparison.OrdinalIgnoreCase);
        }

        return one[..first].Equals(other[..otherFirst], StringComparison.OrdinalIgnoreCase)
            && one[(first + 1)..last].Equals(other[(otherFirst + 1)..otherLast], StringComparison.Ordinal)
            && one[(last + 1)..].Equals(other[(otherLast + 1)..], StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The settings of the repository's own (<see cref="OfRepository"/>, with the repository's <paramref name="folders"/>)
    /// that git listed and that are not <see cref="Known"/>, in git's order: what stops every command, and what
    /// Repository hooks shows.
    /// </summary>
    public static IReadOnlyList<ListedSetting> Unknown(IReadOnlyList<ListedSetting> listed, IReadOnlyList<string> folders) =>
        [.. listed.Where(setting => OfRepository(setting, folders) && !IsKnown(setting))];

    /// <summary>Whether a configuration name sends git's connection through a proxy (AG-5.4b).</summary>
    public static bool NamesAProxy(string name) => ProxyNames().IsMatch(name.Trim());

    /// <summary>A proxy for http and https, for every address or for those under one (<c>http.proxy</c>, <c>http.address.proxy</c>).</summary>
    [GeneratedRegex(@"^http(\..+)?\.proxy$", RegexOptions.IgnoreCase)]
    private static partial Regex ProxyNames();

    // ---- What a changing command would have run ----

    /// <summary>
    /// The hook events a command of axGIT's that changes the repository would fire, by its git subcommand (the first
    /// argument), for the sentence after it (<see cref="Skipped(IReadOnlyList{string})"/>).
    /// </summary>
    public static IReadOnlyList<string> UsedBy(IReadOnlyList<string> arguments) => arguments.FirstOrDefault() switch
    {
        "add" or "restore" => ["post-index-change"],
        "commit" => ["pre-commit", "prepare-commit-msg", "commit-msg", "post-commit", "post-index-change", "reference-transaction"],
        "switch" => ["post-checkout", "post-index-change", "reference-transaction"],
        "fetch" => ["reference-transaction"],
        "pull" => ["post-merge", "post-checkout", "post-index-change", "reference-transaction"],
        "push" => ["pre-push", "reference-transaction"],
        _ => [],
    };

    /// <summary>
    /// What a changing command (<paramref name="arguments"/>) did not run, in words for <see cref="Skipped(IReadOnlyList{string})"/>:
    /// each hook of the hooks folder (<paramref name="folderHooks"/>, the events of its files) and of the settings
    /// for one of its events ("the pre-commit hook", "the hook lint"), each once.
    /// </summary>
    public static IReadOnlyList<string> NotRun(IReadOnlyList<string> arguments, IReadOnlyList<ListedSetting> listed, IReadOnlyList<string> folderHooks)
    {
        var events = UsedBy(arguments);
        var names = new List<string>();
        names.AddRange(events.Where(folderHooks.Contains).Select(hook => $"the {hook} hook"));
        foreach (var hook in SettingsHookNames(listed))
        {
            var hookEvents = listed.Where(setting => setting.Name.Equals($"hook.{hook}.event", StringComparison.OrdinalIgnoreCase)).Select(setting => setting.Value);
            if (hookEvents.Any(events.Contains))
            {
                names.Add($"the hook {hook}");
            }
        }

        return [.. names.Distinct(StringComparer.Ordinal)];
    }
}

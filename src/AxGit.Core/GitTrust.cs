using System.Text.RegularExpressions;

namespace AxGit.Core;

/// <summary>
/// What git runs with in a repository the user said to run git in (SPEC.md AG-1.6; the maintainer's decision of
/// 2026-11-30, which pruned twelve review rounds of axGIT's own reading of git's files back to this): ask git, never
/// imitate it. axGIT reads none of git's settings files, paths or shell syntax itself. Before each command it asks
/// git what git resolved (<see cref="GitRemote.SettingsArguments"/>), and from that answer every git process it
/// starts runs no hook (<see cref="NoHooks"/>) and none of the programs the repository's own settings name
/// (<see cref="Resets"/>, by the table of git's program keys, <see cref="ProgramKeys"/>). The user's own global and
/// system settings are theirs and stay in force. What the repository has is shown to the user (Repository hooks,
/// <see cref="RepositoryHooks"/>), who runs any of it only by their own action, in axTerminal.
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
    public const string QuestionText = "Its settings can point git at files on other computers, and on Windows reaching one can hand that computer your sign-in hash. axGIT never runs this repository's hooks or the programs its settings name; Repository hooks shows them, and you can run one yourself in axTerminal.";

    /// <summary>The whole question, as the documents quote it.</summary>
    public const string Question = QuestionTitle + " " + QuestionText;

    /// <summary>The first line of Repository hooks, before the hooks and the programs.</summary>
    public const string ReportHead = "This is the repository's own code. axGIT checked none of it and runs none of it.";

    /// <summary>Repository hooks when git listed nothing and the hooks folder holds no hook.</summary>
    public const string ReportEmpty = "No hooks and no programs: the hooks folder holds no hook, and the repository's settings name no program.";

    /// <summary>
    /// The sentence said once after a changing command, for what it did not run (<see cref="GitResult.Skipped"/>):
    /// "axGIT did not run the pre-commit hook and filter.x.clean; Repository hooks shows them." Empty for none.
    /// </summary>
    public static string Skipped(IReadOnlyList<string> names) => names.Count switch
    {
        0 => string.Empty,
        1 => $"axGIT did not run {names[0]}; Repository hooks shows it.",
        _ => $"axGIT did not run {string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}; Repository hooks shows them.",
    };

    /// <summary>The title of the question before a hook or a program is handed to axTerminal.</summary>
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

    // ---- The programs of the repository's settings ----

    /// <summary>The scopes git names for the repository's own settings files and what they include: its <c>config</c> and its <c>config.worktree</c>.</summary>
    public static readonly IReadOnlyList<string> RepositoryScopes = ["local", "worktree"];

    /// <summary>The scopes of the user's own settings, which stay in force: the computer's and the user's.</summary>
    public static readonly IReadOnlyList<string> UserScopes = ["system", "global"];

    /// <summary>
    /// The keys of git's settings whose value is a program or a command git runs, from git-config's documentation
    /// (and gitattributes' for <c>filter.*.process</c>) of git 2.53.0.windows.2: the fixture
    /// <c>tests/fixtures/git/program-keys.txt</c>, that version on its first line and these patterns after it, which
    /// <c>GitTrustTests</c> holds this table to; renewed by hand like <c>githooks.txt</c>, by reading the
    /// documentation of a newer git. A star is the middle part of a name, which may hold dots. The hooks folder and the
    /// hooks of the settings are here too, for Repository hooks; a run turns them off by <see cref="NoHooks"/>, not by
    /// <see cref="Resets"/>.
    /// </summary>
    public static readonly IReadOnlyList<string> ProgramKeys =
    [
        "core.fsmonitor", "core.hooksPath", "core.sshCommand", "core.gitProxy", "core.askPass", "core.editor", "core.pager",
        "core.alternateRefsCommand", "diff.external", "diff.*.command", "diff.*.textconv", "difftool.*.cmd", "difftool.*.path",
        "merge.*.driver", "mergetool.*.cmd", "mergetool.*.path", "filter.*.clean", "filter.*.smudge", "filter.*.process",
        "pager.*", "sequence.editor", "interactive.diffFilter", "credential.helper", "credential.*.helper", "gpg.program",
        "gpg.*.program", "gpg.ssh.defaultKeyCommand", "trailer.*.command", "trailer.*.cmd", "hook.*.command",
        "remote.*.uploadpack", "remote.*.receivepack", "remote.*.vcs", "uploadpack.packObjectsHook", "gc.recentObjectsHook",
        "browser.*.cmd", "browser.*.path", "man.*.cmd", "man.*.path", "guitool.*.cmd", "web.browser", "help.browser",
        "instaweb.browser", "sendemail.toCmd", "sendemail.ccCmd", "sendemail.headerCmd", "sendemail.smtpServer",
    ];

    /// <summary>The program keys as one expression over the whole name, without case.</summary>
    private static readonly Regex ProgramKey = new(
        "^(" + string.Join('|', ProgramKeys.Select(key => Regex.Escape(key).Replace(@"\*", ".+"))) + ")$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Whether a setting's name is a key of <see cref="ProgramKeys"/>.</summary>
    public static bool IsProgramKey(string name) => ProgramKey.IsMatch(name);

    /// <summary>Whether a name is one the hooks override turns off (<see cref="NoHooks"/>): the hooks folder, a hook of the settings.</summary>
    private static bool IsHookKey(string name) =>
        name.Equals("core.hookspath", StringComparison.OrdinalIgnoreCase) || SettingsHookPart().IsMatch(name);

    /// <summary>Whether a name is a credential helper's, whose values make one list.</summary>
    private static bool IsCredentialHelper(string name) => CredentialHelper().IsMatch(name);

    [GeneratedRegex(@"^credential(\..+)?\.helper$", RegexOptions.IgnoreCase)]
    private static partial Regex CredentialHelper();

    /// <summary>Whether a setting comes from the repository's own settings files (<see cref="RepositoryScopes"/>), what they include among them.</summary>
    public static bool OfRepository(ListedSetting setting) => RepositoryScopes.Contains(setting.Scope, StringComparer.OrdinalIgnoreCase);

    /// <summary>The program settings of the repository's own settings that git listed, in git's order: what Repository hooks shows, and what <see cref="Resets"/> sets to nothing.</summary>
    public static IReadOnlyList<ListedSetting> RepositoryPrograms(IReadOnlyList<ListedSetting> listed) =>
        [.. listed.Where(setting => OfRepository(setting) && IsProgramKey(setting.Name))];

    /// <summary>
    /// The settings that set every program of the repository's own settings to nothing (SPEC.md AG-1.6), given
    /// through the environment, after every file's (<see cref="GitRunner.SetOverrides"/>):
    /// <list type="bullet">
    /// <item>each name of <see cref="RepositoryPrograms"/> but the hooks' (<see cref="NoHooks"/> has them) set to
    /// nothing, once;</item>
    /// <item>then the user's own values of those names given back, in git's order, from the computer's and the
    /// user's settings (<see cref="UserScopes"/>): the last value of a name is the one git uses, so the user's own
    /// pager or ssh command stays in force; and when a credential helper was set to nothing (an empty value empties
    /// git's list of helpers), every credential helper of the user's own given back, so that the user's sign-in
    /// keeps working;</item>
    /// <item><c>protocol.git.allow=never</c> where the repository names <c>core.gitProxy</c>: git takes the first
    /// proxy command it reads, the repository's, so an empty one after it sets nothing aside;</item>
    /// <item><c>filter.&lt;name&gt;.required=false</c> for a filter whose programs were set to nothing and that the
    /// user's own settings give none, so that a stage or a switch does not stop at a filter that cannot run.</item>
    /// </list>
    /// </summary>
    public static IReadOnlyList<GitSetting> Resets(IReadOnlyList<ListedSetting> listed)
    {
        var names = RepositoryPrograms(listed).Select(setting => setting.Name).Where(name => !IsHookKey(name)).Distinct(StringComparer.Ordinal).ToList();
        var list = names.Select(name => new GitSetting(name, string.Empty)).ToList();
        var credentials = names.Any(IsCredentialHelper);
        var users = listed.Where(setting => UserScopes.Contains(setting.Scope, StringComparer.OrdinalIgnoreCase)).ToList();
        list.AddRange(users
            .Where(setting => names.Contains(setting.Name, StringComparer.Ordinal) || (credentials && IsCredentialHelper(setting.Name)))
            .Select(setting => new GitSetting(setting.Name, setting.Value)));
        if (names.Any(name => name.Equals("core.gitproxy", StringComparison.OrdinalIgnoreCase)))
        {
            list.Add(new GitSetting("protocol.git.allow", "never"));
        }

        foreach (var filter in names.Select(name => FilterProgram().Match(name)).Where(match => match.Success).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal))
        {
            if (!users.Any(setting => FilterProgram().Match(setting.Name) is { Success: true } match && match.Groups[1].Value == filter))
            {
                list.Add(new GitSetting($"filter.{filter}.required", "false"));
            }
        }

        return list;
    }

    /// <summary>A filter's program, with the filter's name.</summary>
    [GeneratedRegex(@"^filter\.(.+)\.(clean|smudge|process)$", RegexOptions.IgnoreCase)]
    private static partial Regex FilterProgram();

    /// <summary>What every git process of a session runs with, from git's answer <paramref name="listed"/>: no hook (<see cref="NoHooks"/>) and no program of the repository's settings (<see cref="Resets"/>).</summary>
    public static IReadOnlyList<GitSetting> Overrides(IReadOnlyList<ListedSetting> listed) => [.. NoHooks(listed), .. Resets(listed)];

    /// <summary>Whether a configuration name sends git's connection through a proxy (AG-5.4b).</summary>
    public static bool NamesAProxy(string name) => ProxyNames().IsMatch(name.Trim());

    /// <summary>A proxy for http and https, for every address or for those under one (<c>http.proxy</c>, <c>http.address.proxy</c>).</summary>
    [GeneratedRegex(@"^http(\..+)?\.proxy$", RegexOptions.IgnoreCase)]
    private static partial Regex ProxyNames();

    // ---- What a changing command would have run ----

    /// <summary>
    /// The hook events and the program keys a command of axGIT's that changes the repository would use, by its git
    /// subcommand (the first argument), for the sentence after it (<see cref="Skipped(IReadOnlyList{string})"/>): a
    /// stage cleans, a discard and a switch check files out, a commit signs, a fetch, a pull and a push reach a
    /// remote. A restore of the index alone (an unstage) checks nothing out.
    /// </summary>
    public static (IReadOnlyList<string> Events, IReadOnlyList<string> Keys) UsedBy(IReadOnlyList<string> arguments)
    {
        string[] remote = ["core.sshCommand", "core.gitProxy", "credential.helper", "credential.*.helper", "remote.*.vcs"];
        string[] checkout = ["filter.*.smudge", "filter.*.process"];
        return arguments.FirstOrDefault() switch
        {
            "add" => (["post-index-change"], ["filter.*.clean", "filter.*.process"]),
            "restore" => (["post-index-change"], arguments.Contains("--worktree") ? checkout : []),
            "commit" => (["pre-commit", "prepare-commit-msg", "commit-msg", "post-commit", "post-index-change", "reference-transaction"], ["gpg.program", "gpg.*.program", "gpg.ssh.defaultKeyCommand"]),
            "switch" => (["post-checkout", "post-index-change", "reference-transaction"], checkout),
            "fetch" => (["reference-transaction"], [.. remote, "remote.*.uploadpack"]),
            "pull" => (["post-merge", "post-checkout", "post-index-change", "reference-transaction"], [.. remote, "remote.*.uploadpack", .. checkout, "merge.*.driver"]),
            "push" => (["pre-push", "reference-transaction"], [.. remote, "remote.*.receivepack"]),
            _ => ([], []),
        };
    }

    /// <summary>
    /// What a changing command (<paramref name="arguments"/>) did not run, in words for <see cref="Skipped(IReadOnlyList{string})"/>:
    /// each hook of the hooks folder (<paramref name="folderHooks"/>, the events of its files) and of the settings
    /// for one of its events ("the pre-commit hook", "the hook lint"), then each program setting of the repository
    /// it would use (its name as git listed it), each once.
    /// </summary>
    public static IReadOnlyList<string> NotRun(IReadOnlyList<string> arguments, IReadOnlyList<ListedSetting> listed, IReadOnlyList<string> folderHooks)
    {
        var (events, keys) = UsedBy(arguments);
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

        var used = new Regex("^(" + string.Join('|', keys.Select(key => Regex.Escape(key).Replace(@"\*", ".+"))) + ")$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        names.AddRange(keys.Count == 0 ? [] : RepositoryPrograms(listed).Select(setting => setting.Name).Where(name => used.IsMatch(name)));
        return [.. names.Distinct(StringComparer.Ordinal)];
    }
}

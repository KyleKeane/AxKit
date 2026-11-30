using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// Repository hooks (docs/axGIT/SPEC.md AG-1.6d, 2026-11-30): the text of a throwaway repository's hooks and the
/// settings axGIT does not know, built from git's own answers through the session; its save; and what Open in axTerminal hands over, the
/// command's parts as axTerminal's arguments, typed into its field and never sent (axTerminal's AT-1.5a).
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitRepositoryHooksTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-hooks");
    private readonly Dictionary<string, string> _env;

    public GitRepositoryHooksTests() => _env = GitTests.Environment(_dir);

    public void Dispose() => _dir.Dispose();

    private string Git(string folder, params string[] arguments)
    {
        var start = new ProcessStartInfo(GitRunner.Program) { WorkingDirectory = folder };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        GitTests.Put(start, _env);
        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
        Assert.True(!result.Stopped && result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Output} {result.Error}");
        return result.Output;
    }

    /// <summary>
    /// A repository with a pre-commit hook of text, a post-checkout hook that is no text, a sample (no hook), a hook of
    /// the settings, and an include whose file names a program: git opens it, and axGIT refuses it for the include and
    /// the program, which it does not know, and Repository hooks is read all the same (M1: until the one look at the
    /// prune it said "nothing" for such settings). The text says first that this is the repository's own code, then
    /// each hook with its event, path and whole text (the one that is no text named with its size), the hook of the
    /// settings with its events and command, and each setting axGIT does not know with its value and the file git
    /// read it from; a setting of the user's own and a known one are not in it. Each line of an item's part gives that
    /// item; the head gives none. Open in axTerminal has git's own run of a hook for each hook, and no command for a
    /// setting (L1: it typed sh -c with the value, which git does not run so for most keys).
    /// </summary>
    [GitFact]
    public async Task The_text_names_every_hook_and_unknown_setting_from_gits_answers()
    {
        var root = Directory.CreateDirectory(Path.Combine(_dir.Path, "repo")).FullName;
        Git(root, "init", "-q");
        var hooks = Path.Combine(root, ".git", "hooks");
        File.WriteAllText(Path.Combine(hooks, "pre-commit"), "#!/bin/sh\necho checking\nexit 0\n");
        File.WriteAllBytes(Path.Combine(hooks, "post-checkout"), [0x4D, 0x5A, 0, 0, 1, 2, 3]);
        var included = _dir.File("programs.cfg", "[filter \"x\"]\n\tclean = sh ./tools/clean.sh\n");
        Git(root, "config", "include.path", included.Replace('\\', '/'));
        Git(root, "config", "hook.lint.command", "lint --all");
        Git(root, "config", "hook.lint.event", "pre-commit");
        Git(root, "config", "user.name", "someone");
        File.AppendAllText(_env["GIT_CONFIG_GLOBAL"], "[core]\n\tpager = less\n");

        var session = new GitSession(root, _env);
        var opened = await session.OpenAsync();
        Assert.True(opened.NotRun && session.Opened, opened.AllText);
        // Since the one look at the allow-list the repository's own hook of the settings (L1) and its name (L2) stop it too.
        Assert.Equal(GitTrust.NotOpenedFor([new("local", "include.path", string.Empty), new("local", "filter.x.clean", string.Empty), new("local", "hook.lint.command", string.Empty), new("local", "hook.lint.event", string.Empty), new("local", "user.name", string.Empty)]), opened.Error);
        var (read, failed) = await session.HooksAsync();
        Assert.Null(failed);
        var text = read!.Text;
        var lines = text.Split('\n');
        Assert.Equal($"Repository hooks of {root}", lines[0]);
        Assert.Equal(GitTrust.ReportHead, lines[1]);
        Assert.Contains("Hook pre-commit, a file of the hooks folder", lines);
        Assert.Contains($"Path: {Path.Combine(hooks, "pre-commit")}", lines);
        Assert.Contains("echo checking", lines);
        Assert.Contains("Its text: not shown, since the file is not text, 7 bytes.", lines);
        Assert.DoesNotContain(lines, line => line.Contains("pre-push.sample", StringComparison.Ordinal));
        Assert.Contains("Hook lint, of the settings", lines);
        Assert.Contains("Events: pre-commit", lines);
        Assert.Contains("Command: lint --all", lines);
        Assert.Contains("Setting include.path, which axGIT does not know", lines);
        Assert.Contains("Setting filter.x.clean, which axGIT does not know", lines);
        Assert.Contains("Value: sh ./tools/clean.sh", lines);
        Assert.Contains(lines, line => line.StartsWith("From: ", StringComparison.Ordinal) && line.EndsWith("programs.cfg", StringComparison.Ordinal));
        Assert.DoesNotContain("core.pager", text);
        Assert.Contains("Setting user.name, which axGIT does not know", lines);
        Assert.DoesNotContain(GitTrust.ReportEmpty, text);

        Assert.Equal(["pre-commit", "post-checkout", "lint", "include.path", "filter.x.clean", "hook.lint.command", "hook.lint.event", "user.name"], read.Items.Select(item => item.Name));
        Assert.Null(read.ItemAt(1));
        var at = Array.IndexOf(lines, "echo checking");
        Assert.Equal("pre-commit", read.ItemAt(at)!.Name);
        Assert.Equal("filter.x.clean", read.ItemAt(Array.IndexOf(lines, "Value: sh ./tools/clean.sh"))!.Name);
        Assert.Contains("echo checking", read.PartOf(read.Items[0]));
        Assert.DoesNotContain("lint --all", read.PartOf(read.Items[0]));

        // The commands Open in axTerminal hands over: git's own run of a hook, for the folder's and the settings' alike; none for a setting.
        Assert.Equal(["git", "hook", "run", "pre-commit"], read.Items[0].Command);
        Assert.Equal(["git", "hook", "run", "pre-commit"], read.Items[2].Command);
        Assert.All(read.Items.Where(item => item.Source == HookSource.Setting), item => Assert.Empty(item.Command));
        Assert.Equal(5, read.Items.Count(item => item.Source == HookSource.Setting));
        Assert.Equal([root, "--command", "git", "hook", "run", "pre-commit"], RepositoryHooks.TerminalArguments(root, read.Items[0]));
        Assert.Equal("git hook run pre-commit", read.Items[0].CommandText);
    }

    /// <summary>A repository with no hook and no program says so in one line; a hooks folder git names that is not there is said as such.</summary>
    [GitFact]
    public async Task A_repository_with_nothing_says_so()
    {
        var root = Directory.CreateDirectory(Path.Combine(_dir.Path, "empty")).FullName;
        Git(root, "init", "-q");
        foreach (var sample in Directory.GetFiles(Path.Combine(root, ".git", "hooks")))
        {
            File.Delete(sample);
        }

        Git(root, "config", "core.hooksPath", "no-such-folder");
        var session = new GitSession(root, _env);
        Assert.True((await session.OpenAsync()).Ok);
        var (read, _) = await session.HooksAsync();
        Assert.Contains("It is not there, so there are no hooks in it.", read!.Text);
        Assert.EndsWith(GitTrust.ReportEmpty, read.Text);
        Assert.Empty(read.Items);
    }

    /// <summary>A hooks folder on another computer is named and never listed; one that is a link is not followed.</summary>
    [Fact]
    public void A_hooks_folder_elsewhere_or_through_a_link_is_not_listed()
    {
        var root = _dir.Path;
        var elsewhere = RepositoryHooks.Make(root, @"\\server.invalid\share\hooks", [], [root]);
        Assert.Contains(RepositoryFiles.NotRead, elsewhere.Text);
        Assert.Empty(RepositoryHooks.FolderHooks(@"\\server.invalid\share\hooks", root));
        Assert.Empty(RepositoryHooks.FolderHooks(@"\\?\C:\Windows", root));
        var none = RepositoryHooks.Make(root, null, [], [root]);
        Assert.Contains("git named no hooks folder.", none.Text);
    }

    /// <summary>Save repository hooks as text: the same text in a file of its own, named by the repository and the time, with Windows' line ends.</summary>
    [Fact]
    public void The_save_writes_the_same_text_as_a_text_file()
    {
        var hooks = RepositoryHooks.Make(Path.Combine(_dir.Path, "my-repo"), null, [new ListedSetting("local", "core.sshcommand", "ssh -v", "file:.git/config")], [Path.Combine(_dir.Path, "my-repo")]);
        var folder = Path.Combine(_dir.Path, "Documents", "axKit", "axGIT");
        var file = hooks.Save(Path.Combine(_dir.Path, "my-repo"), folder, new DateTime(2026, 11, 30, 9, 5, 7));
        Assert.Equal(Path.Combine(folder, "my-repo repository hooks 2026-11-30 090507.txt"), file);
        Assert.Equal(hooks.Text.Replace("\n", "\r\n") + "\r\n", File.ReadAllText(file));
        Assert.Contains("Setting core.sshcommand, which axGIT does not know", File.ReadAllText(file));
    }
}

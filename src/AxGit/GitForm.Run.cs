using System.Diagnostics;
using AxGit.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxGit;

/// <summary>axGIT's window, running git (AG-1.5, AG-D6): every command on a background task, its answer back on this thread.</summary>
public sealed partial class GitForm
{
    // ---- running git (AG-1.5, AG-D6) ----

    /// <summary>
    /// One git command in the repository: the status bar says what runs, the git items are disabled meanwhile, and
    /// the result comes back for the caller to announce. Null when nothing ran: no repository, git missing, a
    /// command still running ("Working…"), or a command the session refused, said with its reason (a stage of
    /// submodules alone; a setting of the repository's that axGIT does not know, AG-1.6b).
    /// </summary>
    private Task<GitResult?> RunGitAsync(IReadOnlyList<string> arguments, TimeSpan timeout, string verb) =>
        RunGitAsync(arguments, timeout, verb, changes: false);

    /// <summary>
    /// A command that changes the repository (stage, unstage, discard, commit, switch, a new branch, fetch, pull,
    /// push): run through the session's one way for it, with no hook (AG-1.6), its result naming the hooks it did
    /// not run (<see cref="GitResult.Skipped"/>, said by <see cref="SkippedWords"/>). Null when nothing ran.
    /// <paramref name="settings"/>: the command's own (a fetch's addresses with no redirect).
    /// </summary>
    private Task<GitResult?> ChangeGitAsync(IReadOnlyList<string> arguments, TimeSpan timeout, string verb, IReadOnlyList<GitSetting>? settings = null) =>
        RunGitAsync(arguments, timeout, verb, changes: true, settings);

    private async Task<GitResult?> RunGitAsync(IReadOnlyList<string> arguments, TimeSpan timeout, string verb, bool changes, IReadOnlyList<GitSetting>? settings = null)
    {
        if (_root is null || _session is not { } session)
        {
            Refuse("No repository");
            return null;
        }

        if (_gitMissing)
        {
            GitMissing();
            return null;
        }

        if (RefusedWhileWorking())
        {
            return null;
        }

        BeginWork($"Working: {verb}…");
        SetGitItems(false);
        UpdateStatusBar();
        var watch = Stopwatch.StartNew();
        GitResult result;
        try
        {
            result = changes ? await session.ChangeAsync(arguments, timeout, default, settings) : await session.RunAsync(arguments, timeout);
            // The subcommand alone (AG-8.2): the arguments hold the commit message and the paths; git's own options before it (a status's --no-optional-locks) left out.
            var subcommand = arguments.FirstOrDefault(argument => !argument.StartsWith('-')) ?? arguments[0];
            Log.Info(result.NotRun
                ? $"git {subcommand}: not run, refused by the session"
                : $"git {subcommand}: exit {result.ExitCode} in {watch.ElapsedMilliseconds} ms{(result.Ok ? string.Empty : ", " + result.FirstLine)}");
        }
        catch (GitNotFoundException)
        {
            GitMissing();
            return null;
        }
        catch (GitNotStartedException ex)
        {
            NotStarted(ex);
            return null;
        }
        finally
        {
            EndWork();
            if (!IsDisposed)
            {
                SetGitItems(true);
                UpdateStatusBar();
            }
        }

        if (result.NotRun)
        {
            if (!IsDisposed)
            {
                Refuse(result.Error);
            }

            return null;
        }

        return result;
    }

    /// <summary>
    /// git is there and did not start (AG-1.5c, <see cref="GitNotStartedException"/>): a refusal with the reason, and
    /// every git command stays as it was, since git is not missing. A start axKit's own door refused, in a run
    /// through axKit Tools the user was not asked about, is said by that run in the door's own sentence, so nothing
    /// is said for it here. The log gets the kind alone.
    /// </summary>
    private void NotStarted(GitNotStartedException ex)
    {
        Log.Info(ex.ByAxKitTools ? "git did not start: refused in a run through axKit Tools" : "git did not start: Windows refused the start");
        if (!ex.ByAxKitTools && !IsDisposed)
        {
            Refuse(NotStartedWords(ex));
        }
    }

    /// <summary>What a start of git that Windows refused is said with: the fact, then Windows' own reason.</summary>
    private static string NotStartedWords(GitNotStartedException ex) => $"Git did not start. Windows said: {ex.Message}";

    private void SetGitItems(bool enabled)
    {
        foreach (var item in _gitItems)
        {
            item.Enabled = enabled && !_gitMissing;
        }
    }

    /// <summary>git is not on the PATH (AG-1.5): a notice each time a command is asked for, with the chime the first time, and every command stays disabled. It holds its keys for a moment each time (docs/axKit/SPEC.md AX-6.4): it comes in place of what the user asked for.</summary>
    private void GitMissing()
    {
        var first = !_gitMissing;
        _gitMissing = true;
        SetGitItems(false);
        UpdateStatusBar();
        ShowNotice(new Notice("Git was not found",
            "axGIT runs the git program, and it is not on this computer: neither on the PATH nor in Program Files. Install it now installs Git for Windows (Windows asks whether the installer may make changes: choose Yes); axGIT then opens the repository. Or install it by hand from git-scm.com.",
        [
            // AG-1.5a: installed, then found the way every git command finds it (GitRunner.Program).
            new OverlayChoice("&Install Git now", () => InstallProgram(ProgramInstall.Git, () => File.Exists(GitRunner.Program), () => // Not a path of the repository's: git's own program, after its install.
            {
                _gitMissing = false;
                SetGitItems(true);
                Do(() => StartAsync(_root ?? _startPath));
            })),
            new OverlayChoice("&Open git-scm.com", () => OpenUrl(ProgramInstall.Git.Page), StaysOpen: true),
            OverlayChoice.Close,
        ])
        {
            Silent = !first,
        }.ByItself());
    }

    /// <summary>A failed command: one announcement when git said one line, a notice with everything it said otherwise (AG-7, the base's rule).</summary>
    private void Failed(string title, GitResult result) => Failed(title, result.AllText);
}

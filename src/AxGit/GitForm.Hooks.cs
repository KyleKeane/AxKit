using AxGit.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxGit;

/// <summary>
/// axGIT's window, Repository hooks (SPEC.md AG-1.6d): the repository's hooks, which axGIT never runs, and
/// the settings of its own axGIT does not know, shown in the details as one plain text, saved as a text file, and a
/// hook handed to axTerminal, typed and not sent, after one question. The text is the Core's
/// (<see cref="RepositoryHooks"/>), from git's own answers.
/// </summary>
public sealed partial class GitForm
{
    /// <summary>The Repository hooks shown last; null with none.</summary>
    private RepositoryHooks? _hooks;

    /// <summary>The details' text as it stood when Repository hooks was shown, so that Open in axTerminal acts only while that text is still there.</summary>
    private string? _hooksShown;

    /// <summary>The hooks whose "did not run" was said in this window for the repository open: each is said once (AG-1.6c).</summary>
    private readonly HashSet<string> _said = new(StringComparer.Ordinal);

    /// <summary>Session → Repository hooks (Ctrl+K): read through git off the window's thread, then shown in the details, the focus there.</summary>
    private async Task ShowHooksAsync()
    {
        if (await ReadHooksAsync() is not { } hooks)
        {
            return;
        }

        _hooks = hooks;
        ShowText("Repository hooks", hooks.Text, focus: true);
        _hooksShown = TextPane.Text;
    }

    /// <summary>Session → Save repository hooks as text: the same text read again, written as a .txt file of its own in axGIT's folder of Documents\axKit (bundle AX-5.11), its path said.</summary>
    private async Task SaveHooksAsync()
    {
        if (_root is not { } root || await ReadHooksAsync() is not { } hooks)
        {
            return;
        }

        string file;
        try
        {
            file = await Task.Run(() => hooks.Save(root, Path.Combine(AppPaths.UserFolder, "axGIT"), DateTime.Now));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Fail($"Repository hooks could not be saved: {ex.Message}");
            return;
        }

        Log.Info("Repository hooks saved");
        Announce($"Saved to {file}", true);
    }

    /// <summary>Repository hooks read through the session, the git items disabled meanwhile; null when nothing was read, which is said.</summary>
    private async Task<RepositoryHooks?> ReadHooksAsync()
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

        BeginWork("Working: repository hooks…");
        SetGitItems(false);
        UpdateStatusBar();
        (RepositoryHooks? Hooks, GitResult? Failed) read;
        try
        {
            read = await session.HooksAsync();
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

        if (IsDisposed || _session != session)
        {
            return null;
        }

        if (read.Failed is { } failed)
        {
            Failed("Repository hooks failed", failed);
            return null;
        }

        return read.Hooks;
    }

    /// <summary>
    /// Session → Open in axTerminal (Ctrl+T): the hook of Repository hooks whose part of the details the caret is in
    /// (a setting has no command: how git uses it depends on its name), after one question that shows its command
    /// whole, says whose code it is and that it was not checked; on yes a new axTerminal window in the repository's folder with the command in its field, each part an argument
    /// of its own, which axTerminal quotes for its shell and never sends (its SPEC AT-1.5a). Only in a folder on a
    /// drive of this computer, as axTask's terminal actions (S-5).
    /// </summary>
    private void OpenHookInTerminal()
    {
        if (_root is not { } root || _hooks is not { } hooks || _hooksShown is null || TextPane.Text != _hooksShown)
        {
            Refuse($"Nothing to open here: {BundleKeys.Text(AxGitKeys.RepositoryHooks).TrimEnd('.')} shows the repository's hooks and settings");
            return;
        }

        var text = TextPane.Text;
        var caret = Math.Min(TextPane.SelectionStart, text.Length);
        var line = 0;
        for (var at = text.IndexOf("\r\n", StringComparison.Ordinal); at >= 0 && at < caret; at = text.IndexOf("\r\n", at + 2, StringComparison.Ordinal))
        {
            line++;
        }

        if (hooks.ItemAt(line) is not { } item)
        {
            Refuse("The caret is on no hook or setting: move to one in the details first");
            return;
        }

        if (item.Command.Count == 0)
        {
            Refuse(item.Source == HookSource.Setting ? $"{item.Name} is a setting: axGIT types no command for it" : $"{item.Name} has no command to type");
            return;
        }

        if (!LocalPaths.IsLocal(root))
        {
            Refuse("axTerminal opens only in a folder on a drive of this computer");
            return;
        }

        // Held by time all the same (Notice.ByUser, AX-6.4): its default hands a repository's command to a window where Enter runs it.
        ShowNotice(Notice.Ask(GitTrust.OpenTitle, GitTrust.OpenText(item.CommandText), "&Open in axTerminal", () =>
        {
            // A new axTerminal window with the command's parts as its arguments; the start itself, of axKit's own
            // program file, is WindowMenu's, where its outside-call comment is.
            WindowMenu.StartWith(Dispatch.AxTerminal, RepositoryHooks.TerminalArguments(root, item));
            Log.Info("A hook was handed to axTerminal");
            Announce($"{item.Name} is in axTerminal's command field, not sent", true);
        }).ByUser());
    }

    /// <summary>
    /// The words a changing command's result ends with (AG-1.6c): what it did not run of what git listed for it,
    /// once each for the repository open (<see cref="_said"/>), as one sentence of the one table
    /// (<see cref="GitTrust.Skipped(IReadOnlyList{string})"/>), after a space; empty when there is nothing new to say.
    /// </summary>
    private string SkippedWords(GitResult result)
    {
        var fresh = result.Skipped.Where(_said.Add).ToList();
        return fresh.Count == 0 ? string.Empty : " " + GitTrust.Skipped(fresh);
    }
}

using AxChatCloud.Core;
using AxChatCloud.Core.Pty;
using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- Claude's process (FR-1): what is Claude's around the console window's StopProcess ----

    /// <summary>Claude Code's arguments: the chosen ones, or the default (FR-9.1).</summary>
    private IReadOnlyList<string> ClaudeArgs => _claudeArgs ?? [ClaudeCodeStream.ContinueOption];

    /// <summary>
    /// Claude Code → Force Claude to restart (Ctrl+Shift+R, FR-1.8): the same folder and arguments; the conversation
    /// stays. A running Claude is stopped only after the Force Claude to restart? notice; a stopped one starts at
    /// once. The steps are the console window's (<see cref="ConsoleForm.RestartProgram"/>): the question first
    /// while there is one, "Restarting", then <see cref="RestartNow"/>.
    /// </summary>
    protected override ConsoleQuestion? RestartQuestion()
    {
        if (!ProcessRunning)
        {
            return null;
        }

        var state = !ClaudeBusy ? string.Empty
            : _model.PromptPending ? "Claude is waiting for your answer. "
            : "Claude is still working. ";
        if (ClaudeBackground is { } background)
        {
            state += $"Claude has work running in the background ({background}). ";
        }

        return new ConsoleQuestion("Force Claude to restart?",
            state + "Restarting immediately quits Claude Code and terminates any processes it runs in the background, then starts it again in the same folder with the same options. The conversation stays in the window.",
            "&Keep Claude running");
    }

    protected override void RestartNow() => Relaunch("Restarting Claude");

    /// <summary>FR-13.2: Claude Code's version as its stream names it; null until it has (FR-13.3 names it).</summary>
    private string? _claudeVersion;

    /// <summary>
    /// Starts Claude in the project folder: the folder, the program and the user's consent first, then the start over
    /// its stream (<see cref="StartStream"/>, MainForm.Stream.cs).
    /// </summary>
    private void StartClaude()
    {
        if (!Directory.Exists(_folder))
        {
            Fail($"The project folder no longer exists: {_folder}. Press {BundleKeys.Text(AxChatCloudKeys.NewSession)} to choose another.");
            return;
        }

        var configured = _options.ClaudePath ?? _settings.ClaudePath;
        var claude = ClaudeCodeProgram.Find(configured);
        if (claude is null)
        {
            // FR-1.9: say where the app looked, offer the install command, or let the user point at claude.exe.
            Log.Error("Claude Code was not found");
            _model.AddSystemLine($"Claude Code was not found. Install it, then press {BundleKeys.Text(AxChatCloudKeys.RestartClaude)}.");
            UpdateStatus();
            ShowClaudeNotFound(ClaudeCodeProgram.Candidates(configured));
            return;
        }

        // Bundle AX-11.4: the first connection to Claude Code waits for the user's consent; Connect starts it.
        if (!HasConsent(ConsentTarget.ClaudeCode, StartClaude, () =>
            {
                _model.AddSystemLine($"Not connected to Claude Code. Press {BundleKeys.Text(AxChatCloudKeys.RestartClaude)} to connect.");
                UpdateStatus();
            }))
        {
            return;
        }

        StartStream(claude);
    }

    /// <summary>A run of Claude Code has started: the window's state for a new run.</summary>
    private void ClaudeStarted()
    {
        _readyAnnounced = false;
        // The old Claude's background work is gone with it, unsignalled (FR-7.10).
        ForgetBackground();
        // Nothing of the old Claude's is handled: its question, if any, is gone with it, none waits behind the message,
        // and a message owed a send behind it is owed nothing and left unsaid, its text in the field (D33, Arrival).
        _wait = null;
        _questionWait.End();
        OwedForgotten();
        // Nor is anything of the old run still owed or still the user's doing: otherwise a bell of the old run that no
        // settle took would say Done in the new one, reply lines of the new run would wait for a Done the old run
        // owed, and what the new Claude first asked would count as caused by an answer given to the old one.
        _bellPending = false;
        _doneAwaitedSince = 0;
        _userActedAt = 0;
        var folder = _folder!;
        // The last folder and the recent list, in the window and the file alike; nothing, and no word, in a run
        // through axKit Tools, nor for a folder the user's own hands did not set: a window's start for a run through the
        // tools, a folder set inside a run (the console window's FolderNotSetByUser; KeepRecent). With the bundle's Keep
        // recent files and folders off (AX-5.12), the last folder alone.
        if (BundleSettings.KeepsRecentLists())
        {
            KeepRecent<AppSettings>(s => s.RememberFolder(folder), namedForTool: FolderNotSetByUser);
        }
        else
        {
            KeepRecent<AppSettings>(s => s.LastProjectFolder = folder, namedForTool: FolderNotSetByUser);
        }

        UpdateStatus();
    }

    /// <summary>
    /// Claude Code's arguments for axKit Tools (FR-9.7, docs/axKit/mcp.md MC-6.9): in every window, and only
    /// while the user lets axKit Tools read at least one app (a standard app's read switch; a
    /// sensitive window's door is opened later, in that window), read from the file at this start. When the
    /// user's own Claude Code file already names the server <c>axkit</c> (MC-6.8, the user added axKit himself), that
    /// entry gives the tools and nothing is added; the log says only that it was found. Otherwise the file that names
    /// this very program file is written when it is missing or names another, and <c>--mcp-config</c> points Claude
    /// Code at it. Off, or a file not readable or writable: nothing, and Claude starts as it always did. Nothing is
    /// asked and nothing is turned on here.
    /// </summary>
    private IReadOnlyList<string> AxKitToolsArguments()
    {
        if (!AxKit.Core.Mcp.McpAccess.AnyRead || PackageIdentity.ProgramPath is not { } program)
        {
            return [];
        }

        try
        {
            var named = UserNamesAxKitServer();
            if (named)
            {
                Log.Info("Claude Code's own configuration already names axKit's server: it is not named a second time");
            }

            var arguments = AxKit.Core.Mcp.McpClaudeCode.SessionArguments(toolsOn: true, named, AppPaths.McpClaudeConfigFile);
            if (arguments.Count > 0 && AxKit.Core.Mcp.McpClaudeCode.WriteConfig(AppPaths.McpClaudeConfigFile, program))
            {
                Log.Info("Wrote the file that gives Claude Code axKit Tools for this conversation");
            }

            return arguments;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Log.Error("axKit Tools were not given to Claude Code: " + ex.Message);
            return [];
        }
    }

    /// <summary>
    /// Whether the user's own Claude Code file (<c>.claude.json</c> in the profile, or in <c>CLAUDE_CONFIG_DIR</c> as
    /// Claude is started with it; a test run's own folder in a run) names the server <c>axkit</c> in its user scope
    /// (MC-6.8). Read only, nothing of it logged; a file that cannot be read counts as naming none.
    /// </summary>
    private static bool UserNamesAxKitServer()
    {
        ClaudeLauncher.BuildEnvironment().TryGetValue(AxChatCloud.Core.ClaudeCodeSettings.ConfigDirVariable, out var configDir);
        var file = AxKit.Core.Mcp.McpClaudeCode.UserFile(AutomationEnvironment.Home ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), configDir);
        try
        {
            return File.Exists(file) && AxKit.Core.Mcp.McpClaudeCode.NamesServer(File.ReadAllText(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// After Install Claude Code now (bundle AX-2.9): Claude where starting looks for it (the path set, or the usual
    /// places), or, when a path set no longer exists, where the installer puts it; that stale path is then cleared, so
    /// that the next start finds the new one.
    /// </summary>
    private bool ClaudeInstalled()
    {
        var configured = _options.ClaudePath ?? _settings.ClaudePath;
        if (ClaudeCodeProgram.Find(configured) is not null)
        {
            return true;
        }

        if (configured is null || ClaudeCodeProgram.Find(null) is null)
        {
            return false;
        }

        _options = _options with { ClaudePath = null };
        ChangeSettings<AppSettings>(s => s.ClaudePath = null);
        return true;
    }

    /// <summary>Claude started once installed, unless one was started meanwhile (Ctrl+Shift+R while the install ran): never a second over the first.</summary>
    private void StartClaudeAfterInstall()
    {
        if (!ProcessRunning)
        {
            StartClaude();
        }
    }

    /// <summary>FR-1.9: where the app looked, the install command with a button that copies it, the install page, and Locate claude.exe.</summary>
    private void ShowClaudeNotFound(IReadOnlyList<string> candidates)
    {
        ShowNotice(new Notice("Claude Code was not found", HelpText.ClaudeNotFound(candidates),
        [
            new OverlayChoice("&Install Claude Code now", () => InstallProgram(ProgramInstall.ClaudeCode, ClaudeInstalled, StartClaudeAfterInstall)),
            new OverlayChoice("Copy install &command", () =>
            {
                CopyText(ClaudeLauncher.InstallCommand, "Copied. Paste it into PowerShell");
            }, StaysOpen: true),
            new OverlayChoice("&Open install instructions", () => OpenUrl(ClaudeLauncher.InstallUrl), StaysOpen: true),
            new OverlayChoice("&Locate claude.exe...", LocateClaude, StaysOpen: true),
            OverlayChoice.Close,
        ]).ByItself());
    }

    /// <summary>The standard file picker; a choice closes the notice, is saved as claudePath and started at once. Cancel keeps the notice.</summary>
    private void LocateClaude()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Locate claude.exe",
            Filter = "Claude Code (claude.exe;claude.cmd)|claude.exe;claude.cmd|Programs (*.exe;*.cmd)|*.exe;*.cmd|All files (*.*)|*.*",
            CheckFileExists = true,
        };
        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        CloseNotice(null);
        var chosen = dialog.FileName;
        ChangeSettings<AppSettings>(s => s.ClaudePath = chosen);
        StartClaude();
    }


    /// <summary>Claude's process ended, its last output in and the process stopped: "Claude stopped".</summary>
    protected override void OnProcessExited(int code)
    {
        // FR-7.10: what ran in the background went with Claude; its going is no end to signal.
        ForgetBackground();
        _model.AddSystemLine($"Claude stopped (exit code {code}). Press {BundleKeys.Text(AxChatCloudKeys.RestartClaude)} to start it again.");
        Announce(StoppedText, false);
    }

    /// <summary>Said when Claude's process ended; a window put away keeps it for its bringing up (<see cref="SaidWhilePutAway"/>).</summary>
    private const string StoppedText = "Claude stopped";

    /// <summary>
    /// The attention timer stops with Claude; the console window stops the control area and the music. Every end
    /// passes here, and <see cref="OnProcessExited"/> only follows it.
    /// </summary>
    protected override void StopProcess(bool terminateAtOnce = false)
    {
        _attention.Stop();
        // A question that waited behind the message unseen goes with the Claude that asked it, and a message owed a send
        // behind a question is owed nothing and left unsaid, its text in the field: no settle follows a stop to say it,
        // and nothing of this run reaches a later one (D33, Arrival).
        EndWait(QuestionWaitEnd.Stopped);
        OwedForgotten();
        // Claude Code over its stream (MainForm.Stream.cs) is let go of first: the base's status bar and music ask
        // whether Claude runs.
        StopStream(terminateAtOnce);
        base.StopProcess(terminateAtOnce);
        // What an AI assistant asked in this run goes with it (MainForm.Mcp.cs), and so does a clear that waited for its
        // turn's end (FR-2.13).
        ForgetOffers();
        ForgetWaitingClear(ConversationClear.DroppedStopped);
    }

    /// <summary>
    /// Stops Claude and starts it again with the current folder and arguments, after the system line. The
    /// conversation stays in the window (Restart Claude) unless <paramref name="clearConversation"/> is set (New
    /// session, a folder change; FR-8.3, FR-8.6), in which case the system line is the first line of the emptied window.
    /// A Claude in the middle of a turn is terminated at once (FR-1.8): the user chose the restart knowing it.
    /// </summary>
    private void Relaunch(string systemLine, bool clearConversation = false)
    {
        StopProcess(terminateAtOnce: ClaudeBusy);
        if (clearConversation)
        {
            _model.Clear();
        }
        else
        {
            _model.NewRun();
        }

        _model.AddSystemLine(systemLine);
        if (_folder is not null)
        {
            StartClaude();
        }
    }
}

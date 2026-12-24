using AxKit.Core;
using AxKit.Forms;
using AxTerminal.Core;

namespace AxTerminal;

/// <summary>
/// axTerminal's window (SPEC.md AT-2): the bundle's console window (<see cref="ConsoleForm"/>: the terminal view, the
/// command field, the control area, the status bar, the pty bridge, the paced writes, the recording, the export,
/// find, the signals and the music) around a shell. What is the shell's stays here: the menus, the marks' state and
/// its announcements, the recent commands, the shells and their folders, the "a program asks" heuristic. One class
/// in partial files, one per section (see src/AxTerminal/CLAUDE.md).
/// </summary>
internal sealed partial class TerminalForm : ConsoleForm
{
    /// <summary>Spoken for plain Escape in the command field (AT-3.5; axChatCloud D20).</summary>
    protected override string EscapeGuardText => $"{BundleKeys.Text(AxTerminalKeys.SendEscape)} sends Escape, {BundleKeys.Text(AxTerminalKeys.Interrupt)} interrupts";

    /// <summary>How long output must have stopped before a cursor row that ends like a question is announced (AT-5.4).</summary>
    private const int AsksQuietMs = 2000;

    private readonly TerminalSettings _settings;
    private readonly TerminalModel _model;
    private ChoiceItems<OutputSpeechMode>? _speechItems;
    private readonly List<(ShellKind Kind, ToolStripMenuItem Item)> _shellItems = [];

    /// <summary>
    /// The shells this computer has (AT-1.2a), looked up once off the window's thread as it starts and again after an
    /// install: the menus read this and never search the PATH as they open, since a network folder on it could hold
    /// them for the network's timeout. Empty until the first look ends: every shell shown meanwhile.
    /// </summary>
    private volatile IReadOnlySet<ShellKind>? _shellsThere;

    /// <summary>Whether the shell is there, as last looked up; true before the first look has ended.</summary>
    private bool ShellThere(ShellKind kind) => _shellsThere is not { } there || there.Contains(kind);

    /// <summary>Looks the shells up again, off the window's thread.</summary>
    private void LookUpShells() =>
        Task.Run(() => _shellsThere = Enum.GetValues<ShellKind>().Where(kind => kind != ShellKind.Custom && ShellLauncher.Find(kind) is not null).ToHashSet());

    /// <summary>The Speak output choices of Options → Speech in menu order (AT-5.3); the text without its mnemonic is what the choice announces.</summary>
    private static readonly (OutputSpeechMode Mode, string Text)[] SpeechChoices =
    [
        (OutputSpeechMode.None, "Speak output: &none"),
        (OutputSpeechMode.All, "Speak output: &all lines"),
    ];

    /// <summary>Looks every half second for a running program that seems to wait on a question (AT-5.4).</summary>
    private readonly System.Windows.Forms.Timer _asks = new() { Interval = 500 };

    /// <summary>The per-frame pass behind the tick and the spoken output (AT-5.2, AT-5.3).</summary>
    private readonly TerminalArrivals _arrivals = new();
    private readonly CommandHistory _history = new();

    /// <summary>The folder the shell was started in; the shell's own directory (<see cref="CurrentDirectory"/>) follows its cd.</summary>
    private string _folder;
    private ShellKind _shell;
    private string? _customShell;

    /// <summary>The user's own shell in use (AT-1.6a), when the shell is one: it starts as the custom shell does, with its own command line and name; null otherwise.</summary>
    private UserShell? _userShell;

    /// <summary>What the title, the system lines and F7 call the shell in use: the user's shell by its name.</summary>
    private string ShellName => _userShell?.Name ?? ShellLauncher.Describe(_shell);

    /// <summary>The command line a custom shell starts with: the user's shell's, or the one typed under Custom.</summary>
    private string? CustomLine => _userShell?.CommandLine ?? _customShell;

    /// <summary>The cursor row announced as a question, not announced again while it stays.</summary>
    private string? _askedRow;

    /// <summary>
    /// <paramref name="handed"/> is a command another window handed over (AT-1.5a), its program and arguments one
    /// each: it is put into the command field as one line for this window's shell, and never sent.
    /// </summary>
    public TerminalForm(string? folder, TerminalSettings settings, string? settingsError, IReadOnlyList<string>? handed = null)
        : this(folder, settings, settingsError, new TerminalModel(settings.PtyColumns, settings.PtyRows))
    {
        if (handed is { Count: > 0 })
        {
            TakeHandedCommand(handed);
        }
    }

    /// <summary>
    /// AT-1.5a: the handed command as one line in the field, the caret after it, quoted for the shell this window
    /// starts (a shell of the user's own and a custom shell have no rule, and get nothing). Nothing here sends: Enter
    /// is the user's. The caution is the field's own name while the line stands in it as it came
    /// (<see cref="HandedCommand.FieldName"/>): NVDA reads a field's name before its text whenever the focus
    /// arrives there, so the caution is heard first and every time. An announcement as the window shows could be cut
    /// off by NVDA's own reading of the opening window (heard once by the NVDA pass of 2026-11-22): a command another
    /// program put there would then be read without its warning.
    /// </summary>
    private void TakeHandedCommand(IReadOnlyList<string> handed)
    {
        var (line, refused) = HandedCommand.Line(_shell, handed);
        if (line is not null)
        {
            SetFieldText(line);
            _handed = handed;
            _handedLine = line;
            Input.AccessibleName = HandedCommand.FieldName;
            // Changed by the user, replaced by a recalled command, sent or deleted, the text is the user's own and
            // the field is the plain command field again; undone back to the line as it came, it has its caution again.
            Input.TextChanged += (_, _) =>
            {
                if (Input.TextLength == 0)
                {
                    _handedLine = null;
                    _handed = null;
                }

                var name = _handedLine is not null && Input.Text == _handedLine ? HandedCommand.FieldName : CommandFieldName;
                if (Input.AccessibleName != name)
                {
                    Input.AccessibleName = name;
                }
            };
        }

        // A system line of the transcript, to read again. Where no line could be made there is no field text to
        // carry the words, so they are also spoken once the window shows (OnShown): a system line alone is not spoken.
        var said = HandedCommand.Said(refused);
        SayAtStart(said);
        _handedSaid = line is null ? said : null;
        Log.Info(line is null ? "A handed command was not put into the field" : "A handed command was put into the field");
    }

    /// <summary>What NVDA calls the command field.</summary>
    private const string CommandFieldName = "Command";

    /// <summary>The handed line while it stands in the field as it came (AT-1.5a); null when none was handed, and once the field was emptied.</summary>
    private string? _handedLine;

    /// <summary>The handed command's parts, kept with <see cref="_handedLine"/> so that the line can be made again for another shell.</summary>
    private IReadOnlyList<string>? _handed;

    /// <summary>
    /// AT-1.5a, at every start of a shell after the first: the handed line, while it still stands in the field as it
    /// came, is made again for the shell that starts now, or taken out when that shell has no quoting rule
    /// (<see cref="HandedCommand.ForNewShell"/>). Said, and kept as a system line: the text of the field changed
    /// under the user. Still nothing is sent.
    /// </summary>
    private void RequoteHandedCommand()
    {
        if (_handed is not { } handed || HandedCommand.ForNewShell(Input.Text, _handedLine, _shell, handed) is not { } made)
        {
            return;
        }

        string said;
        if (made.Line is { } line)
        {
            // The line first, so that the field's name stays the caution as its text changes.
            _handedLine = line;
            SetFieldText(line);
            said = HandedCommand.SaidAgain(ShellName);
        }
        else
        {
            // Emptied, the field is the plain command field again (its TextChanged above).
            Input.Clear();
            said = HandedCommand.Said(made.Refused);
        }

        _model.AddSystemLine(said);
        Announce(said, false);
        Log.Info(made.Line is null ? "A handed command was taken out of the field: the new shell has no quoting rule" : "A handed command was written again for the new shell");
    }

    /// <summary>What to say once the window shows of a handed command that could not be put into the field (AT-1.5a); null otherwise, and once said.</summary>
    private string? _handedSaid;

    /// <summary>The model is made first so that the base and this class both hold it: the base as a LineStore, this class as the shell's.</summary>
    private TerminalForm(string? folder, TerminalSettings settings, string? settingsError, TerminalModel model)
        : base(AxTerminalApp.Name, settings, TerminalSettings.DefaultPath, settingsError, model, AxTerminalKeys.Transcript, "Terminal", CommandFieldName)
    {
        _settings = settings;
        _model = model;
        // A command line, not a message (bundle AX-8.13): the field keeps the two modes, navigation mode reading it by line.
        Input.IsMessageField = false;
        // Bundle AX-9.5a: the remembered folder is looked at only on a drive of this computer.
        string? notOpened = null;
        MarkStartFolder(folder is not null);
        _folder = folder ?? LocalPaths.AtStart(settings.LastFolder, Directory.Exists, out notOpened) ?? Environment.CurrentDirectory;
        SayAtStart(notOpened);
        _shell = settings.ShellKind;
        _customShell = settings.CustomShell;
        _userShell = _shell == ShellKind.Custom ? settings.FindUserShell(settings.UserShellName) : null;
        LookUpShells();
        _model.Ready += OnReady;
        _model.CommandFinished += OnCommandFinished;
        _asks.Tick += (_, _) => CheckForQuestion();
        _outputHold.Tick += OnOutputHold;
        _finishedLate.Tick += OnFinishedLate;
        BuildMenus();
        SetUpScreen();
        SetStatus(TerminalWords.Starting, CurrentDirectory);
        UpdateTitle();
        ApplyTextFont();
        RestoreWindow();
    }

    protected override void OnShown(EventArgs e)
    {
        // The base puts the focus in the field first: a notice shown by what follows (the shell not found) takes it from there and gives it back.
        base.OnShown(e);
        if (_handedSaid is { } said)
        {
            _handedSaid = null;
            Announce(said, false);
        }

        StartShell();
    }

    /// <summary>
    /// AT-1.7: closing now ends the command in the middle of its work: the question first, inside the window (AX-7.2).
    /// After Update and restart, Keep running keeps the installed update for the next start and says so, as axChatCloud's
    /// Keep working does (bundle AX-3.5), so that the restart is never dropped without a word.
    /// </summary>
    protected override ConsoleQuestion? ClosingQuestion()
    {
        if (!CommandRunning)
        {
            return null;
        }

        var consequence = RestartPending
            ? "Closing the window ends the shell and the command with it, and the updated axTerminal starts again."
            : "Closing the window ends the shell and the command with it.";
        // The buttons are the console window's: Close anyway, and Keep running.
        return new ConsoleQuestion("A command is still running", $"{StillRunning()} {consequence}", "&Keep running");
    }

    /// <summary>The shell runs and a command runs in it, as its marks say: a shell without marks never has one.</summary>
    private bool CommandRunning => ProcessRunning && _model.Running;

    /// <summary>The first sentence of every question that would end the running command: "dir is still running.", or with the shell named, "dir is still running in name.".</summary>
    private string StillRunning(string? shell = null) =>
        shell is null ? $"{_model.RunningCommand} is still running." : $"{_model.RunningCommand} is still running in {shell}.";

    /// <summary>The start folder follows the shell's own directory, as long as that still exists: a restart or a switch starts where the shell stood.</summary>
    private void FollowShellFolder() => _folder = Directory.Exists(CurrentDirectory) ? CurrentDirectory : _folder;

    // ---- what the window base and the console window ask for (bundle AX-6.5) ----

    protected override string Shortcuts => HelpText.Shortcuts;

    /// <summary>The music plays while a command runs (AT-5.5).</summary>
    protected override bool Working => _model.Running;

    /// <summary>Ctrl+S, the bundle's save key: the transcript exported (AT-4.7), since the window holds no document of its own.</summary>
    protected override void SaveCommand() => ExportTranscript();

    /// <summary>Ctrl+S, Session → Export transcript…: the transcript as the reader sees it to a UTF-8 Markdown file in the current directory (AT-4.7).</summary>
    private void ExportTranscript() =>
        Export("transcript", "Export the transcript", "Markdown files (*.md)|*.md|Text files (*.txt)|*.txt|All files (*.*)|*.*",
            $"axterminal-{DateTime.Now:yyyy-MM-dd-HHmm}.md", "md",
            Directory.Exists(CurrentDirectory) ? CurrentDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));


    protected override string UpdateRestartText => "closes axTerminal, installs it and starts it again with a new shell in the same folder";

    protected override IEnumerable<string> DiagnosticsLines =>
    [
        $"Shell: {ShellName} ({ShellLauncher.BuildCommandLine(_shell, CustomLine) ?? "(not found)"})",
        $"Folder: {_folder}; current directory: {CurrentDirectory}",
        $"Console size: {_model.Columns}x{_model.Rows}",
        $"State: {StateLabel.Text}; prompt: {_model.Prompt ?? "(none yet)"}; marks: {_model.HasMarks}",
    ];

    /// <summary>The shell's current directory, for the bundle's Recently closed list (AX-9.4).</summary>
    protected override string? PathInHand => CurrentDirectory;


    /// <summary>The shell's current directory as its 9;9 mark reported it, or the folder it started in.</summary>
    private string CurrentDirectory => _model.Directory ?? _folder;
}

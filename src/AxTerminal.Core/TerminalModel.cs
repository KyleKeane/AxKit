using AxKit.Core;
using AxKit.Core.Transcript;

namespace AxTerminal.Core;

/// <summary>What the shell's marks say about it (SPEC.md AT-1.4): no mark yet (no state at all), at its prompt, or running a command.</summary>
public enum ShellState
{
    /// <summary>No mark has arrived from this shell: nothing is hidden and nothing is announced (a custom shell, a shell not ready yet).</summary>
    NoMarks,

    /// <summary>The prompt is up and nothing was sent since.</summary>
    Idle,

    /// <summary>A command was sent and the prompt has not come back.</summary>
    Running,
}

/// <summary>
/// The shell's output as a transcript (SPEC.md AT-4) and the state its integration marks give (AT-1.4): on the
/// bundle's <see cref="LineStore"/>, which holds the lines, the screen, the parser, the bookmarks and the cap. Every
/// row the shell prints is a plain line; the prompt rows, from the A mark to the B mark, are hidden and their text is
/// <see cref="Prompt"/>; a command sent gets its exchange block above the prompt row (AT-3.2); the A mark after a
/// command raises <see cref="CommandFinished"/> with the code the D mark carried (AT-5.1). Without marks there is no
/// state and nothing is hidden. The prompt rows are found by the lines the screen binds to its rows, never by a row
/// number kept past the frame, which a row that scrolled would make wrong.
/// Written against recorded shell sessions, not carved out of Claude's model (AT-D6).
/// </summary>
public sealed class TerminalModel : LineStore
{
    /// <summary>The lines of the current prompt, the A mark's row down to the B mark's row, and the continuation rows of the command after it, hidden (AT-4.2); the first is the anchor of a block.</summary>
    private readonly List<Line> _promptLines = [];

    /// <summary>The line of the row the A mark landed on, until the B mark closes the prompt; null between prompts.</summary>
    private Line? _promptStart;

    /// <summary>The line of the row the B mark landed on, where the echo of the next command starts; the rows a long command wraps onto are found under it (<see cref="HideWrappedEcho"/>).</summary>
    private Line? _promptEnd;

    /// <summary>The lines of the last command as sent (trimmed), which the continuation rows under the prompt echo (AT-3.2); kept until the next prompt's B mark, emptied then.</summary>
    private readonly List<string> _sentLines = [];

    /// <summary>The code the last D mark carried, for the A mark that follows it.</summary>
    private string? _lastCode;

    /// <summary>Set by an A mark that carried the secret: the 9;9 right after it is the shell's own (security rule SR-73).</summary>
    private bool _directoryExpected;

    /// <summary>
    /// The session's secret (security rule SR-73): set, every mark must end in <c>;axkit=&lt;secret&gt;</c>, as the
    /// shell's own prompt prints it (<see cref="ShellLauncher.NewNonce"/>); null for a custom shell and for the recorded
    /// fixtures, whose marks are taken as they come.
    /// </summary>
    public string? MarkNonce { get; set; }

    public TerminalModel(int columns, int rows)
        : base(columns, rows)
    {
        AttachScreen();
    }

    /// <summary>What the marks say the shell is doing (AT-1.4): the one state behind <see cref="HasMarks"/> and <see cref="Running"/>.</summary>
    public ShellState State { get; private set; }

    /// <summary>A mark has arrived from this shell: the state means something (AT-1.4).</summary>
    public bool HasMarks => State != ShellState.NoMarks;

    /// <summary>A command was sent and the prompt has not come back (AT-1.4); false without marks.</summary>
    public bool Running => State == ShellState.Running;

    /// <summary>What <see cref="RunningCommand"/> says for a command sent without recording (AT-3.4).</summary>
    public const string UnrecordedCommand = "a command sent without recording";

    /// <summary>The first line of the running command, for the status bar; <see cref="UnrecordedCommand"/> for one sent without recording.</summary>
    public string? RunningCommand { get; private set; }

    public DateTime? RunningSince { get; private set; }

    /// <summary>The last prompt's text, the rows between the A and B marks joined (AT-2.3); null before the first prompt.</summary>
    public string? Prompt { get; private set; }

    /// <summary>The shell's current directory from the 9;9 mark (AT-2.3); null before the first.</summary>
    public string? Directory { get; private set; }

    /// <summary>
    /// What the shell prints at the start of a continuation row of a multi-line command, which the echo hides with
    /// the prompt rows (AT-3.2): PowerShell's <c>&gt;&gt; </c>, bash's <c>&gt; </c>, cmd's <c>More? </c>; null when the
    /// shell has none known, and then no row is taken for one.
    /// </summary>
    public string? ContinuationPrompt { get; set; } = ">> ";

    /// <summary>The cursor row's visible text, for the window's "a program asks" heuristic (AT-5.4); null when the row is a prompt or empty.</summary>
    public string? CursorRowText => _screen.LineAt(_screen.CursorRow) is { Hidden: false, Text.Length: > 0 } line ? line.Text : null;

    /// <summary>The page of a full-screen program while it holds the alternate screen (AT-9.2), read now; null while the shell writes on the main screen.</summary>
    public AxKit.Core.Vt.ScreenPage? Page => AxKit.Core.Vt.ScreenPage.Read(_screen);

    /// <summary>The first prompt of a run appeared (AT-5.1, "Ready").</summary>
    public event Action? Ready;

    /// <summary>The prompt came back after a command: the exit code the D mark carried, or null (Command Prompt, or no code).</summary>
    public event Action<int?>? CommandFinished;

    /// <summary>The answer to a full-screen program's colour question (AT-9.10), for the window to write to the shell's input as it is.</summary>
    public event Action<string>? Answer;

    /// <summary>
    /// Records that the user sent a command and prints its exchange block (AT-3.2): the input marker, `## Folder` with
    /// the directory under it (<paramref name="directory"/>, the window's current directory, or the shell's own from
    /// the 9;9 mark when none is given; left out when neither is known), `## Command` with the command's lines under
    /// it, a blank line, the output marker and a blank line, above the prompt row while the shell is idle, at the end
    /// while a command runs (an answer to a program).
    /// Returns false for an empty text, which gets no block and counts as no command (AT-3.1, AT-5.1).
    /// <paramref name="record"/> false sends without a block (AT-3.4).
    /// </summary>
    public bool Send(string text, bool record = true, string? directory = null)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()).ToList();
        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        if (lines.Count == 0)
        {
            return false;
        }

        // The block of a command sent to an idle shell goes above the prompt row; an answer to a running program
        // goes at the end, after what the program printed so far.
        var at = State == ShellState.Running ? _lines.Count : AnchorIndex();
        if (State == ShellState.Idle)
        {
            State = ShellState.Running;
            // AT-3.4: a command sent without recording leaves no trace, the status bar and F7 included.
            RunningCommand = record ? lines.First(l => l.Trim().Length > 0).Trim() : UnrecordedCommand;
            RunningSince = Clock();
            _sentLines.Clear();
            _sentLines.AddRange(lines.Select(l => l.Trim()));
        }

        if (!record)
        {
            return false;
        }

        ExchangeCount++;
        var stamp = TimeStamps ? $" ({Clock():HH:mm})" : string.Empty;
        var block = new List<Line> { NewLine(LineKind.InputMarker, $"# Input {ExchangeCount}{stamp}", 1) };
        if ((directory ?? Directory) is { } folder)
        {
            block.Add(NewLine(LineKind.UserMessage, "## Folder", 2));
            block.Add(NewLine(LineKind.UserMessage, folder));
        }

        block.Add(NewLine(LineKind.UserMessage, "## Command", 2));
        foreach (var line in lines)
        {
            block.Add(NewLine(LineKind.UserMessage, line));
        }

        block.Add(NewLine(LineKind.UserMessage, string.Empty));
        block.Add(NewLine(LineKind.OutputMarker, $"# Output {ExchangeCount}{stamp}", 1));
        block.Add(NewLine(LineKind.UserMessage, string.Empty));
        _lines.InsertRange(at, block);
        RaiseChanged();
        return true;
    }

    /// <summary>A line of the window's own (<c>System: …</c>, AT-4.3), above the prompt row while the shell is idle.</summary>
    public override void AddSystemLine(string text)
    {
        _lines.Insert(State == ShellState.Running ? _lines.Count : AnchorIndex(), NewLine(LineKind.System, "System: " + text));
        RaiseChanged();
    }

    /// <summary>
    /// Empties the window (AT-4.4): every line off the screen goes, the lines still on screen are hidden (the prompt
    /// rows stay what they are), and the blocks and bookmarks count from 1 again. A hidden row that the shell writes
    /// over shows again with its new text (<see cref="TextChanged"/>), so what comes next is seen and what was
    /// there is not; the screen itself is left alone, since its cells are what the shell goes on drawing over.
    /// </summary>
    public void Clear()
    {
        _screen.PullRowText();
        _lines.RemoveAll(l => !l.OnScreen);
        foreach (var line in _lines)
        {
            if (!_promptLines.Contains(line))
            {
                line.ChromeHidden = true;
            }
        }

        ExchangeCount = 0;
        ResetBookmarks();
        RaiseChanged();
    }

    /// <summary>
    /// The shell's process ended (AT-1.7): no prompt will come back, so nothing runs; the system line says so. The
    /// lines stay as they are until a restart (<see cref="ResetScreen"/>).
    /// </summary>
    public void ShellExited(int code)
    {
        if (State == ShellState.Running)
        {
            State = ShellState.Idle;
        }

        RunningCommand = null;
        RunningSince = null;
        _sentLines.Clear();
        // At the very end: the prompt row above holds the shell's last words (the exit typed into it).
        _lines.Add(NewLine(LineKind.System, $"System: The shell ended with code {code}"));
        RaiseChanged();
    }

    /// <summary>
    /// Freezes every line still on screen and starts a fresh screen for the next shell in the same window (Restart
    /// shell, AT-1.6): the lines stay, the state is the new shell's.
    /// </summary>
    public void ResetScreen()
    {
        _screen.PullRowText();
        _screen.DetachRows();
        AttachScreen();
        _promptLines.Clear();
        _promptStart = null;
        _promptEnd = null;
        _sentLines.Clear();
        _lastCode = null;
        State = ShellState.NoMarks;
        RunningCommand = null;
        RunningSince = null;
        Prompt = null;
        RaiseChanged();
    }

    protected override void TextChanged(Line line, string text)
    {
        base.TextChanged(line, text);
        if (line.ChromeHidden && !_promptLines.Contains(line))
        {
            // A hidden row written over: an old prompt row after cls, or a row Clear hid, filled with output again.
            line.ChromeHidden = false;
        }
    }

    // ---- internals ----

    /// <summary>The base's fresh screen with the shell's handlers on it: the marks, the directory, and the rows let go on cls.</summary>
    private void AttachScreen()
    {
        var screen = NewScreen();
        // AT-9.1: axTerminal's window shows a full-screen program's page (its screen view), so the alternate screen
        // is kept apart from the main one and never reaches the transcript.
        screen.KeepsAlternateApart = true;
        // AT-9.10: a full-screen program's colour questions answered, so that it need not wait for them.
        screen.AnswersQueries = true;
        screen.Answer += text => Answer?.Invoke(text);
        screen.Mark += OnMark;
        screen.DirectoryChanged += OnDirectory;
        screen.Homed += LetRowsGo;
        screen.Cleared += LetRowsGo;
    }

    /// <summary>
    /// The cursor went to the top left corner, or the screen is being erased: cls, or a program starting the screen
    /// afresh. The rows let go of their lines, which keep the text they had (AT-4.4), so that what is printed on the
    /// rows next gets lines of its own at the end of the transcript instead of landing on the lines the rows had at
    /// the top of it, and so that the erase blanks no line already read.
    /// </summary>
    private void LetRowsGo()
    {
        // AT-9.9: a full-screen program has just left the alternate screen, and the console paints the main screen
        // again as it was (Windows' console: the cursor home, then every row with an erase to its end). The rows keep
        // their lines, so that the repaint lands on the text already read and the hidden prompt rows stay hidden;
        // otherwise it would come again as new lines of the output, the shell's banner and the prompt with it.
        if (_screen.AlternateChangedSinceFrameEnd)
        {
            return;
        }

        for (var r = 0; r < Rows; r++)
        {
            if (_screen.LineAt(r) is not null)
            {
                _screen.PullRowText();
                _screen.DetachRows();
                return;
            }
        }
    }

    /// <summary>
    /// A shell integration mark (AT-1.3). D keeps its code for the A that follows. A ends a running command, or raises
    /// Ready once, and marks the cursor row's line as the start of the prompt (the line is made now, before the prompt
    /// is printed on it, so that the row is found again by identity whatever scrolls in between). B closes the prompt:
    /// the rows from that line's row to the cursor row are hidden and their text becomes <see cref="Prompt"/>.
    /// </summary>
    private void OnMark(char letter, string? rest)
    {
        // Security rule SR-73: In axTerminal, a prompt mark or a folder counts only when it carries the secret of the shell's start.
        // With a secret set, only a mark the shell's own prompt printed counts; a program's output or a file's
        // text that prints a mark cannot know the secret, and is left as it is.
        string? code;
        if (MarkNonce is { } nonce)
        {
            var suffix = ShellTexts.NonceField + nonce;
            if (rest is null || !(rest == suffix || rest.EndsWith(ShellTexts.MarkFieldSeparator + suffix, StringComparison.Ordinal)))
            {
                _directoryExpected = false;
                return;
            }

            code = rest == suffix ? null : rest[..^(suffix.Length + 1)];
        }
        else
        {
            code = rest;
        }

        // AT-9.10: the shell's own mark while a program still holds the alternate screen: the program ended without
        // leaving it (killed, or crashed), and the shell's prompt is back. The main screen again, as on the switch back,
        // so that the prompt and what follows reach the transcript and the window closes the screen view.
        if (_screen.Alternate && letter is ShellTexts.CommandDoneMark or ShellTexts.PromptStartMark or ShellTexts.PromptEndMark)
        {
            _screen.LeaveAlternate();
        }

        _directoryExpected = letter == ShellTexts.PromptStartMark;
        switch (letter)
        {
            case ShellTexts.CommandDoneMark:
                _lastCode = code;
                break;
            case ShellTexts.PromptStartMark:
                _promptStart = _screen.EnsureLine(_screen.CursorRow);
                if (State == ShellState.Running)
                {
                    // The sent lines stay until the B mark, which hides the continuation rows under the old prompt first.
                    State = ShellState.Idle;
                    RunningCommand = null;
                    RunningSince = null;
                    CommandFinished?.Invoke(int.TryParse(_lastCode, out var value) ? value : null);
                }
                else if (State == ShellState.NoMarks)
                {
                    State = ShellState.Idle;
                    Ready?.Invoke();
                }

                _lastCode = null;
                break;
            case ShellTexts.PromptEndMark:
                if (_promptStart is null)
                {
                    // A B without an A since the last prompt (a program inside the shell that marks its own input,
                    // Claude Code among them): no prompt rows to hide. Taken for a prompt, it hid the whole screen.
                    State = State == ShellState.NoMarks ? ShellState.Idle : State;
                    break;
                }

                _screen.PullRowText();
                // The continuation rows of the command just run sit under the old prompt row: hidden before it is
                // forgotten, whether or not a frame ended since they were printed (a burst can hold them and the new prompt).
                HideContinuationRows();
                _sentLines.Clear();
                _promptLines.Clear();
                var first = Math.Max(0, _screen.RowOf(_promptStart));
                var texts = new List<string>();
                for (var r = first; r <= _screen.CursorRow; r++)
                {
                    if (_screen.LineAt(r) is { } line)
                    {
                        line.ChromeHidden = true;
                        _promptLines.Add(line);
                        if (line.Text.Length > 0)
                        {
                            texts.Add(line.Text);
                        }
                    }
                }

                _promptStart = null;
                _promptEnd = _promptLines.Count > 0 ? _promptLines[^1] : null;
                Prompt = string.Join(" ", texts);
                break;
        }
    }

    /// <summary>
    /// The shell's directory (OSC 9;9; security rule SR-73): with a secret set, only the one the prompt prints right after its own A
    /// mark, and only a folder on this computer, so that output naming a share never makes the window authenticate to
    /// it.
    /// </summary>
    private void OnDirectory(string directory)
    {
        if (MarkNonce is not null && !_directoryExpected)
        {
            return;
        }

        _directoryExpected = false;
        if (LocalPaths.IsLocal(directory))
        {
            Directory = directory;
        }
    }

    protected override void CompleteFrame()
    {
        _screen.PullRowText();
        HideContinuationRows();
        if (JoinWrappedLines)
        {
            JoinWrappedRows();
        }

        Trim();
        RaiseChanged();
    }

    /// <summary>
    /// The continuation rows of a multi-line command are the echo's too (AT-3.2): while the command runs, the rows
    /// directly under the prompt rows (found by their lines, wherever the rows are now) whose text is the shell's
    /// <see cref="ContinuationPrompt"/> followed by one of the command's lines, or by nothing, are hidden with them.
    /// An output line that happens to start with the continuation prompt is none of the command's lines and stays.
    /// </summary>
    private void HideContinuationRows()
    {
        if (_promptLines.Count == 0 || _sentLines.Count == 0)
        {
            return;
        }

        HideWrappedEcho();
        if (ContinuationPrompt is null)
        {
            return;
        }

        var row = _screen.RowOf(_promptLines[^1]);
        if (row < 0)
        {
            return;
        }

        var bare = ContinuationPrompt.TrimEnd();
        for (var r = row + 1; r < Rows; r++)
        {
            var line = _screen.LineAt(r);
            if (line is null || !IsContinuationRow(line.Text, bare))
            {
                return;
            }

            if (!line.ChromeHidden)
            {
                line.ChromeHidden = true;
                _promptLines.Add(line);
            }
        }
    }

    /// <summary>
    /// A command longer than the console is wide is echoed over several rows (AT-3.2): the prompt row is filled to its
    /// last column with the command's start, and the rows directly under it hold the rest, a console's width each.
    /// Those rows are the echo's as the prompt row is, and are hidden with it; without this they would be spoken after
    /// "Sent" and stand in the Output block. A row counts only when its text is what the command has at
    /// that place (the whole piece, or its start while the echo is still arriving), so output is never taken.
    /// </summary>
    private void HideWrappedEcho()
    {
        var sent = _sentLines[0];
        var row = _promptEnd is null ? -1 : _screen.RowOf(_promptEnd);
        if (row < 0 || sent.Length == 0)
        {
            return;
        }

        // How much of the command the prompt row holds: its text, filled to the last column, ends with that much of
        // the command's start (the row's own text has lost a space at its end).
        var head = _promptEnd!.Text.PadRight(Columns);
        var held = Math.Min(sent.Length - 1, head.Length);
        while (held > 0 && !head.EndsWith(sent[..held], StringComparison.Ordinal))
        {
            held--;
        }

        if (held == 0)
        {
            return;
        }

        for (var r = row + 1; r < Rows && held < sent.Length; r++, held += Columns)
        {
            var line = _screen.LineAt(r);
            var piece = sent.Substring(held, Math.Min(Columns, sent.Length - held)).TrimEnd();
            if (line is null || line.Text.Length == 0 || !piece.StartsWith(line.Text.TrimEnd(), StringComparison.Ordinal))
            {
                return;
            }

            if (!line.ChromeHidden)
            {
                line.ChromeHidden = true;
                _promptLines.Add(line);
            }

            if (line.Text.TrimEnd().Length < piece.Length)
            {
                // The echo has come this far only; the next frame looks again.
                return;
            }
        }
    }

    /// <summary>Whether a row's text is the continuation prompt with one of the sent lines, or the bare prompt (the host's empty continuation after the last line).</summary>
    private bool IsContinuationRow(string text, string bare)
    {
        if (text == bare)
        {
            return true;
        }

        if (!text.StartsWith(ContinuationPrompt!, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = text[ContinuationPrompt!.Length..].Trim();
        return rest.Length == 0 || _sentLines.Contains(rest);
    }

    /// <summary>A row that fills every column is hard-wrapped by the program; the next row with text continues it (AT-4.1).</summary>
    private void JoinWrappedRows()
    {
        for (var r = 0; r + 1 < Rows; r++)
        {
            var line = _screen.LineAt(r);
            var next = _screen.LineAt(r + 1);
            if (line is { Hidden: false } && next is { Hidden: false, Text.Length: > 0 } && line.Text.Length == Columns)
            {
                next.JoinedToPrevious = true;
            }
        }
    }

    /// <summary>Where a block or a system line goes while the shell is idle: above the prompt rows, or at the end without any.</summary>
    private int AnchorIndex()
    {
        if (_promptLines.Count > 0 && _promptLines[0].OnScreen)
        {
            var index = _lines.LastIndexOf(_promptLines[0]);
            if (index >= 0)
            {
                return index;
            }
        }

        return _lines.Count;
    }
}

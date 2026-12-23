using System.Text;
using AxKit.Core;

namespace AxTerminal.Core;

/// <summary>The shells axTerminal starts (SPEC.md AT-1.2).</summary>
public enum ShellKind
{
    PowerShell7,
    WindowsPowerShell,
    CommandPrompt,
    GitBash,
    Custom,
}

/// <summary>
/// One built-in shell's facts (<see cref="ShellLauncher.BuiltIn"/>): its kind, the name the menus, the system lines and
/// F7 say, the settings file's word (SPEC.md AT-8.1), the Switch shell item's text with its mnemonic, what it prints at
/// the start of a continuation row (AT-3.2), whether a command of several lines needs one more Enter to run (AT-3.1:
/// PowerShell's console host, without PSReadLine while a screen reader is on, ends a block only on an empty line), and
/// how a handed command's parts are quoted for it (AT-1.5a; null for a shell without a rule).
/// </summary>
public sealed record BuiltInShell(ShellKind Kind, string Name, string Key, string MenuText, string ContinuationPrompt, bool ExtraEnterAfterBlock,
    Func<IReadOnlyList<string>, (string? Line, string? Refused)>? Quote);

/// <summary>
/// Finds the shells and builds the command line and the environment the window starts one with (SPEC.md AT-1.2,
/// AT-1.3, AT-D2, AT-D7): PowerShell gets a snippet after its profile that wraps the user's prompt in the integration
/// marks (OSC 133 A, B and D with the exit code, OSC 9;9 with the directory, the Windows Terminal convention) and
/// silences the progress bar; Command Prompt gets the same marks through its PROMPT variable; Git Bash through a
/// PROMPT_COMMAND in its environment; a custom command line gets nothing. The environment keeps the user's and adds
/// TERM and the two pager settings.
/// </summary>
public static class ShellLauncher
{
    /// <summary>
    /// Runs after PowerShell's profile (<c>-NoExit -EncodedCommand</c>, so that no quoting touches it): keeps the
    /// prompt function the profile left and wraps its text in the marks. The exit code follows Windows Terminal's
    /// rule: a new history entry since the last prompt means a command ran; <c>$?</c> true is 0, an error of
    /// PowerShell's own (the newest error belongs to that history entry) is -1, otherwise the last native exit code;
    /// no new entry (a bare Enter, Ctrl+C) gives a D without a code. Written with [char]27 and [char]7, since the
    /// backtick-e escape is PowerShell 7 only.
    /// </summary>
    public const string PromptSnippet = """
        $global:__AxKitPrompt = $function:prompt
        $global:__AxKitHistoryId = -1
        function global:prompt {
            $ok = $?
            $e = [char]27
            $b = [char]7
            $last = Get-History -Count 1
            $lastId = if ($null -ne $last) { $last.Id } else { 0 }
            $out = ''
            if ($global:__AxKitHistoryId -ne -1) {
                $code = $null
                if ($lastId -ne $global:__AxKitHistoryId) {
                    if ($ok) { $code = 0 }
                    else {
                        $code = -1
                        try {
                            $own = ($Error.Count -gt 0 -and $null -ne $Error[0].InvocationInfo -and $Error[0].InvocationInfo.HistoryId -eq $lastId)
                            if (-not $own -and $null -ne $global:LASTEXITCODE) { $code = $global:LASTEXITCODE }
                        } catch { $code = -1 }
                    }
                }
                if ($null -ne $code) { $out += "$e]133;D;$code;axkit=AXKITNONCE$b" } else { $out += "$e]133;D;axkit=AXKITNONCE$b" }
            }
            $global:__AxKitHistoryId = $lastId
            $loc = $executionContext.SessionState.Path.CurrentLocation.Path
            $out += "$e]133;A;axkit=AXKITNONCE$b$e]9;9;`"$loc`"$b"
            $text = if ($global:__AxKitPrompt) { & $global:__AxKitPrompt } else { "PS $loc> " }
            $out += "$text$e]133;B;axkit=AXKITNONCE$b"
            $out
        }
        $global:ProgressPreference = 'SilentlyContinue'
        """;

    /// <summary>
    /// Git Bash's marks: the PROMPT_COMMAND bash runs before every prompt, handed in through the environment so that
    /// no file of the user's is touched (Git's profile sets PS1 and leaves PROMPT_COMMAND alone). The exit code is
    /// read first; D carries it from the second prompt on (the first prompt follows no command); then A and 9;9 with
    /// the directory as a Windows path (a /c/… path is converted in bash itself, anything else through cygpath); and
    /// B is appended to PS1 once, after the profile has set it, so the user's prompt text stays. A profile of the
    /// user's that sets PROMPT_COMMAND itself replaces this, and the shell then runs without marks, as a custom one.
    /// </summary>
    public const string BashPromptCommand =
        "__axkit_code=$?; __axkit_dir=$PWD; "
        + "case \"$__axkit_dir\" in /[A-Za-z]/*) __axkit_dir=\"${__axkit_dir:1:1}:${__axkit_dir:2}\"; __axkit_dir=${__axkit_dir^};; "
        + "/[A-Za-z]) __axkit_dir=\"${__axkit_dir:1:1}:/\"; __axkit_dir=${__axkit_dir^};; "
        + "*) __axkit_dir=$(cygpath -w \"$__axkit_dir\" 2>/dev/null || printf %s \"$__axkit_dir\");; esac; "
        + "__axkit_dir=${__axkit_dir//\\//\\\\}; "
        + "if [ -n \"$__axkit_ran\" ]; then printf '\\033]133;D;%s;axkit=AXKITNONCE\\007' \"$__axkit_code\"; fi; __axkit_ran=1; "
        + "printf '\\033]133;A;axkit=AXKITNONCE\\007\\033]9;9;%s\\007' \"$__axkit_dir\"; "
        + "case \"$PS1\" in *'133;B'*) ;; *) PS1=\"$PS1\"'\\[\\033]133;B;axkit=AXKITNONCE\\007\\]';; esac";

    /// <summary>
    /// The place of the session's secret in the marks (security rule SR-73): every mark the shell's own prompt prints
    /// ends in <c>;axkit=&lt;secret&gt;</c>, which <see cref="NewNonce"/> makes for each start and the model asks for, so
    /// that a mark in a program's output or a file's text, which cannot know the secret, is ignored.
    /// </summary>
    public const string NonceToken = "AXKITNONCE";

    /// <summary>A new secret for one start of the shell: 128 random bits as hexadecimal.</summary>
    public static string NewNonce() => Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));

    /// <summary>A prompt text with the session's secret in its marks.</summary>
    public static string WithNonce(string text, string nonce) => text.Replace(NonceToken, nonce, StringComparison.Ordinal);

    /// <summary>
    /// The built-in shells, one row each, in the order of the menus and the New session notice (SPEC.md AT-1.2,
    /// AT-1.6): the one place of each shell's facts. Describe, Key, Parse, ContinuationPrompt, the settings' check,
    /// <see cref="ShellTexts.EndsBlockOnEmptyLine"/>, <see cref="HandedCommand.Line"/> and the window's two lists read
    /// it; Custom is no row of it.
    /// </summary>
    public static IReadOnlyList<BuiltInShell> BuiltIn { get; } =
    [
        new(ShellKind.PowerShell7, "PowerShell 7", "pwsh", "PowerShell &7", ">> ", ExtraEnterAfterBlock: true, ShellQuote.PowerShell),
        new(ShellKind.WindowsPowerShell, "Windows PowerShell", "powershell", "&Windows PowerShell", ">> ", ExtraEnterAfterBlock: true, ShellQuote.PowerShell),
        new(ShellKind.CommandPrompt, "Command Prompt", "cmd", "&Command Prompt", "More? ", ExtraEnterAfterBlock: false, ShellQuote.Cmd),
        new(ShellKind.GitBash, "Git Bash", "bash", "&Git Bash", "> ", ExtraEnterAfterBlock: false, Quote: null),
    ];

    /// <summary>What the menus and the system lines call the custom shell, which is no row of <see cref="BuiltIn"/>.</summary>
    public const string CustomName = "Custom shell";

    /// <summary>The settings file's word for the custom shell.</summary>
    public const string CustomKey = "custom";

    /// <summary>The row of a built-in shell; null for Custom.</summary>
    public static BuiltInShell? BuiltInOf(ShellKind kind) => BuiltIn.FirstOrDefault(shell => shell.Kind == kind);

    /// <summary>What the menus and the system lines call each shell.</summary>
    public static string Describe(ShellKind kind) => BuiltInOf(kind)?.Name ?? CustomName;

    /// <summary>What a shell prints at the start of a continuation row of a multi-line command (AT-3.2), for the model to hide with the prompt; null for a custom shell, whose rows are all kept.</summary>
    public static string? ContinuationPrompt(ShellKind kind) => BuiltInOf(kind)?.ContinuationPrompt;

    /// <summary>The settings file's word for a shell (SPEC.md AT-8.1) and back; an unknown word is the default.</summary>
    public static string Key(ShellKind kind) => BuiltInOf(kind)?.Key ?? CustomKey;

    public static ShellKind Parse(string? key) =>
        key == CustomKey ? ShellKind.Custom : BuiltIn.FirstOrDefault(shell => shell.Key == key)?.Kind ?? DefaultKind();

    /// <summary>Whether a word is the settings file's word for a shell, the custom one's included (SPEC.md AT-8.1).</summary>
    public static bool IsKey(string? key) => key == CustomKey || BuiltIn.Any(shell => shell.Key == key);

    /// <summary>PowerShell 7 when it is installed, otherwise Windows PowerShell (SPEC.md AT-1.2).</summary>
    public static ShellKind DefaultKind() => Find(ShellKind.PowerShell7) is not null ? ShellKind.PowerShell7 : ShellKind.WindowsPowerShell;

    /// <summary>Where PowerShell 7 is when it is installed for the whole computer: <c>PowerShell\7</c> under Program Files and Program Files (x86).</summary>
    public static IReadOnlyList<string> PowerShell7Folders { get; } = SystemPrograms.ProgramFilesFolders("PowerShell", "7");

    /// <summary>The program of a shell, or null when it is not installed (Custom has none).</summary>
    public static string? Find(ShellKind kind)
    {
        switch (kind)
        {
            case ShellKind.PowerShell7:
                // The agreement is for PowerShell 7 by its name, so its own folder under Program Files, which
                // only an administrator can write, comes before the PATH, and PATH folders off this computer are
                // passed over (a copy from the Store or of the user's own is found there).
                return SystemPrograms.Installed("pwsh.exe", PowerShell7Folders);
            case ShellKind.WindowsPowerShell:
                return Existing(SystemPrograms.PowerShell) ?? SystemPrograms.Installed("powershell.exe", []);
            case ShellKind.CommandPrompt:
                // Windows' own cmd by its full path, never ComSpec, which a program or a profile can point at another
                // program (security rule SR-45; the user's choice of 2026-11-09).
                return Existing(SystemPrograms.Cmd);
            case ShellKind.GitBash:
                return FindGitBash();
            default:
                return null;
        }
    }

    /// <summary>
    /// Git for Windows' own bash, <c>Git\bin\bash.exe</c>: under Program Files, Program Files (x86) or the user's
    /// Programs folder, or next to the git.exe on the PATH (<c>Git\cmd</c>, <c>Git\bin</c> or <c>Git\mingw64\bin</c>).
    /// Never a bash.exe on the PATH itself: in System32 that is WSL's launcher. Program Files is asked of Windows
    /// (<see cref="SystemPrograms.ProgramFilesFolders"/>), not of the environment, which the program that started
    /// axKit sets.
    /// </summary>
    private static string? FindGitBash()
    {
        foreach (var folder in GitBashFolders())
        {
            if (Existing(Path.Combine(folder, "bash.exe")) is { } bash)
            {
                return bash;
            }
        }

        if (SystemPrograms.Installed("git.exe", []) is { } git && Path.GetDirectoryName(git) is { } dir)
        {
            return Existing(Path.GetFullPath(Path.Combine(dir, "..", "bin", "bash.exe")))
                ?? Existing(Path.GetFullPath(Path.Combine(dir, "..", "..", "bin", "bash.exe")));
        }

        return null;
    }

    /// <summary>
    /// The folders Git for Windows' <c>bin</c> is looked for in, in order: <c>Git\bin</c> under Program Files and
    /// Program Files (x86), then under the user's Programs folder (AT-1.2); a folder Windows does not name is left
    /// out, never made relative to the current directory.
    /// </summary>
    public static IReadOnlyList<string> GitBashFolders()
    {
        var folders = SystemPrograms.ProgramFilesFolders("Git", "bin").ToList();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (local.Length > 0)
        {
            folders.Add(Path.Combine(local, "Programs", "Git", "bin"));
        }

        return folders;
    }

    /// <summary>
    /// The command line the pseudo console starts: the shell's program with the snippet for PowerShell, the program
    /// alone for Command Prompt (its marks come through the environment), bash as Git's own shortcut starts it
    /// (<c>--login -i</c>, its marks through the environment too), the custom line as typed. Null when the shell is
    /// not installed or the custom line is empty.
    /// </summary>
    public static string? BuildCommandLine(ShellKind kind, string? customCommandLine = null, string nonce = NonceToken)
    {
        if (kind == ShellKind.Custom)
        {
            return string.IsNullOrWhiteSpace(customCommandLine) ? null : customCommandLine.Trim();
        }

        var program = Find(kind);
        if (program is null)
        {
            return null;
        }

        return kind switch
        {
            ShellKind.CommandPrompt => Quote(program),
            ShellKind.GitBash => $"{Quote(program)} --login -i",
            _ => $"{Quote(program)} -NoLogo -NoExit -EncodedCommand {EncodedSnippet(nonce)}",
        };
    }

    /// <summary>
    /// The command line as the log gets it (SPEC.md AT-8.2): the two PowerShells' ends at <c>-EncodedCommand</c>, since
    /// what follows is the snippet with the start's secret in it, about four thousand characters; the others as they
    /// are started.
    /// </summary>
    public static string? LoggedCommandLine(ShellKind kind, string? customCommandLine = null)
    {
        var line = BuildCommandLine(kind, customCommandLine);
        if (line is null || kind is not (ShellKind.PowerShell7 or ShellKind.WindowsPowerShell))
        {
            return line;
        }

        const string option = " -EncodedCommand ";
        var at = line.IndexOf(option, StringComparison.Ordinal);
        return at < 0 ? line : line[..(at + option.Length)] + "(the prompt snippet)";
    }

    /// <summary>The snippet as <c>-EncodedCommand</c> takes it: base64 of its UTF-16 text.</summary>
    public static string EncodedSnippet(string nonce = NonceToken) => Convert.ToBase64String(Encoding.Unicode.GetBytes(WithNonce(PromptSnippet, nonce).ReplaceLineEndings("\n")));

    /// <summary>
    /// The user's environment, plus TERM for the programs that look, GIT_PAGER and GH_PAGER set to cat, which git and
    /// the GitHub CLI document as "no pager" (AT-D7), and for Command Prompt the PROMPT with the marks around the
    /// prompt it had, for Git Bash the PROMPT_COMMAND with the marks.
    /// </summary>
    public static Dictionary<string, string> BuildEnvironment(ShellKind kind, string nonce = NonceToken)
    {
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            env[(string)entry.Key] = (string?)entry.Value ?? string.Empty;
        }

        env["TERM"] = "xterm-256color";
        env["GIT_PAGER"] = "cat";
        env["GH_PAGER"] = "cat";
        if (kind == ShellKind.CommandPrompt)
        {
            env.TryGetValue("PROMPT", out var current);
            env["PROMPT"] = CommandPromptWithMarks(current, nonce);
        }
        else if (kind == ShellKind.GitBash)
        {
            env["PROMPT_COMMAND"] = WithNonce(BashPromptCommand, nonce);
        }

        return env;
    }

    /// <summary>
    /// Command Prompt's PROMPT with the marks around the prompt text (<c>$e</c> is ESC, <c>$e\</c> the string
    /// terminator, <c>$P</c> the directory): the D without an exit code, since cmd has none to give, A, the directory,
    /// the prompt as it was (<c>$P$G</c> when none was set), B.
    /// </summary>
    public static string CommandPromptWithMarks(string? current, string nonce = NonceToken)
    {
        var text = string.IsNullOrWhiteSpace(current) ? "$P$G" : current;
        return $"$e]133;D;axkit={nonce}$e\\$e]133;A;axkit={nonce}$e\\$e]9;9;$P$e\\" + text + $"$e]133;B;axkit={nonce}$e\\";
    }

    private static string Quote(string path) => path.Contains(' ') ? $"\"{path}\"" : path;

    private static string? Existing(string? path) => path is not null && File.Exists(path) ? path : null;
}

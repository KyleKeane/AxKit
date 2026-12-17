using System.ComponentModel;
using System.Diagnostics;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>How the start of Windows PowerShell for the rule ended (<see cref="FirewallRule.Add"/>).</summary>
public enum FirewallAddEnd
{
    /// <summary>Windows PowerShell ran and ended within <see cref="FirewallRule.AddTime"/>.</summary>
    Ended,

    /// <summary>Windows PowerShell ran and had not ended after <see cref="FirewallRule.AddTime"/>.</summary>
    StillRunning,

    /// <summary>The user said no to Windows' question for administrator rights: nothing ran.</summary>
    Declined,

    /// <summary>Windows did not start Windows PowerShell (or the door of axKit Tools refused it): nothing ran.</summary>
    NotStarted,

    /// <summary>Add refused before any start (<see cref="FirewallRule.AddProblem(string)"/>): a test run, or a path that is no llama-server.exe there on a drive; nothing ran.</summary>
    Refused,
}

/// <summary>
/// The Windows Firewall rule for the llama.cpp server axChatLocal starts (SPEC.md CH-10.6; local-system.md section 6): an
/// outbound block of the server program's own traffic to every address but this computer's loopback. Windows Firewall
/// is the control that keeps the server from the network; axChatLocal offers the rule and says whether it is there. It
/// adds the rule only at the user's own Add the rule now, by starting Windows PowerShell with administrator rights for
/// that one command, Windows asking the user first as its own settings have it (<see cref="Add"/>, the maintainer's
/// decision of 2026-12-15); or
/// it shows the exact command, which the user runs in a PowerShell opened as administrator, and Copy puts it on the
/// clipboard. Whether a rule is there is read from the registry, where Windows keeps its rules (<see cref="RulesNow"/>,
/// read only; <see cref="Blocks"/>, pure). The loopback is left out of the block (<see cref="RemoteAddresses"/>), so
/// that the router still reaches its model processes and answers axChatLocal on 127.0.0.1 whether or not Windows
/// applies an outbound rule to loopback traffic. No rule is ever added unasked, at installation, removed or changed.
/// </summary>
public static class FirewallRule
{
    /// <summary>The rule's name in Windows Firewall.</summary>
    public const string DisplayName = "axKit: axChatLocal's server";

    /// <summary>The registry key, under HKEY_LOCAL_MACHINE, where Windows keeps the rules of the local policy, one text value a rule.</summary>
    public const string RulesKey = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules";

    /// <summary>Every remote address but 127.0.0.1 and ::1 (and the unspecified ::), as New-NetFirewallRule takes ranges.</summary>
    public static readonly IReadOnlyList<string> RemoteAddresses = ["0.0.0.0-127.0.0.0", "127.0.0.2-255.255.255.255", "::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff"];

    /// <summary>How long the window waits for Windows PowerShell's end once Windows' question was answered.</summary>
    public static readonly TimeSpan AddTime = TimeSpan.FromSeconds(60);

    /// <summary>The command for a program: its path in single quotes, every quote in it doubled, so that PowerShell reads it as it is written.</summary>
    public static string Command(string program) =>
        $"New-NetFirewallRule -DisplayName \"{DisplayName}\" -Direction Outbound -Action Block -Program '{Quoted(program)}' -RemoteAddress {string.Join(",", RemoteAddresses)}";

    /// <summary>
    /// A text for inside PowerShell's single quotes: each character that ends such a string doubled, the apostrophe and
    /// the typographic single quotes U+2018 to U+201B, which PowerShell takes as the same quote (a folder's name
    /// written with a typographic apostrophe would end the path's string).
    /// </summary>
    public static string Quoted(string text)
    {
        var quoted = new System.Text.StringBuilder(text.Length + 4);
        foreach (var c in text)
        {
            quoted.Append(c);
            if (c is '\'' or (>= '‘' and <= '‛'))
            {
                quoted.Append(c);
            }
        }

        return quoted.ToString();
    }

    /// <summary>
    /// The command the elevated Windows PowerShell runs: first its module path set to Windows' own modules folder under
    /// <paramref name="systemDirectory"/> alone, so that New-NetFirewallRule is found in Windows' NetSecurity module and
    /// never in a module folder a program running as the user can write to (Documents\WindowsPowerShell\Modules comes
    /// first otherwise), then <see cref="Command"/>, the command the notice shows. Pure.
    /// </summary>
    public static string ElevatedCommand(string program, string systemDirectory) =>
        $"$env:PSModulePath = '{Quoted(Path.Combine(systemDirectory, "WindowsPowerShell", "v1.0", "Modules"))}'; {Command(program)}";

    /// <summary>
    /// The arguments of Windows PowerShell for Add the rule now: no profile, no prompt, and <see cref="ElevatedCommand"/>
    /// as UTF-16LE in Base64 (<c>-EncodedCommand</c>), so that the path never passes through a command line's quoting at
    /// all. Pure.
    /// </summary>
    public static string AddArguments(string program, string systemDirectory) =>
        "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(ElevatedCommand(program, systemDirectory)));

    /// <summary>The file name of the one program Add the rule now adds the rule for: llama.cpp's server.</summary>
    public const string ServerFileName = "llama-server.exe";

    // Security rule SR-79: axChatLocal adds its firewall rule only at the user's Add the rule now.
    /// <summary>
    /// Why Add the rule now starts nothing for <paramref name="program"/>, or null: a window of a test run, live or not
    /// (<paramref name="noRealClaude"/>, the not-live run's variable; <paramref name="runWindow"/>, a window a run asked
    /// for), so that no window script ever brings up Windows' question; or a path that is not llama.cpp's server there on
    /// a drive of this computer: the start's own check (<see cref="LlamaServer.ProgramProblem"/>: a program file, on a
    /// drive, there), the file named <see cref="ServerFileName"/>, no control character. A settings file written by hand
    /// may name any program; this keeps axKit's rule, added with administrator rights, from ever blocking another one.
    /// Reads the disk (whether the file is there): off the window's thread.
    /// </summary>
    public static string? AddProblem(string program, bool noRealClaude, bool runWindow)
    {
        if (noRealClaude || runWindow)
        {
            return NotInRunWords;
        }

        if (program.Any(char.IsControl)
            || !string.Equals(Path.GetFileName(program), ServerFileName, StringComparison.OrdinalIgnoreCase)
            || LlamaServer.ProgramProblem(program) is not null)
        {
            return NotTheServerWords;
        }

        return null;
    }

    /// <summary><see cref="AddProblem(string, bool, bool)"/> for this process: the run's variable and whether a run asked for this window.</summary>
    public static string? AddProblem(string program) =>
        AddProblem(program, ProgramInstall.RefusedInRun(), AutomationEnvironment.Requested);

    /// <summary>
    /// Add the rule now (CH-10.6), axChatLocal's one start with administrator rights: first <see cref="AddProblem(string)"/>,
    /// which refuses with nothing started; then Windows PowerShell, Windows' own by its full path under the system folder
    /// (<see cref="SystemPrograms.PowerShell"/>, never a powershell found on the search path, never PowerShell 7), in the
    /// system folder, through the shell with the verb <c>runas</c>, so that Windows asks the user for administrator
    /// rights as its own settings have it (it asks nothing where User Account Control is off or axKit already runs as
    /// administrator), its window hidden, with <see cref="AddArguments"/>. The start returns only once Windows' question
    /// is answered, and the end is waited for up to <see cref="AddTime"/>: the window calls it off its thread (root rule
    /// 3). It cannot be put into the window's job, which a process with more rights does not join: it runs one command
    /// and ends. What it did is read from the rules afterwards, never from its exit code. No test calls it: a test that
    /// did, with its check broken, would bring up Windows' question; its check is tested in <see cref="AddProblem(string, bool, bool)"/>.
    /// </summary>
    public static FirewallAddEnd Add(string program)
    {
        if (AddProblem(program) is not null)
        {
            return FirewallAddEnd.Refused;
        }

        // Windows' code for a start the user said no to at its question for administrator rights.
        const int cancelled = 1223;
        var start = new ProcessStartInfo(SystemPrograms.PowerShell, AddArguments(program, Environment.SystemDirectory))
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = Environment.SystemDirectory,
        };
        try
        {
            // A run through axKit Tools the user was not asked about starts no program (ToolDoor); thrown as a refused start.
            ToolDoor.StartProgram();
            // Outside call, program, Windows Firewall: Windows PowerShell with administrator rights, Windows asking the
            // user first as its settings have it, running the one command of the rule for the server program, at the
            // user's Add the rule now (CH-10.6).
            using var process = Process.Start(start);
            // Windows gave no process to wait on: the rules are read at once.
            return process is null || process.WaitForExit(AddTime) ? FirewallAddEnd.Ended : FirewallAddEnd.StillRunning;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == cancelled)
        {
            return FirewallAddEnd.Declined;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return FirewallAddEnd.NotStarted;
        }
    }

    /// <summary>
    /// Whether the rule axChatLocal offers is among Windows Firewall's rules, as the registry holds them
    /// (<c>v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Name=axKit: axChatLocal's server|</c>,
    /// fields between bars in any order): a rule named as the offered command names it (<see cref="DisplayName"/>) with <c>Active=TRUE</c>, <c>Dir=Out</c>, <c>Action=Block</c> and <c>App=</c>
    /// the program's path, any case. It looks for that rule, by its name and the program's path, and judges no other
    /// rule of the user's. Pure.
    /// </summary>
    public static bool Blocks(IEnumerable<string> rules, string program)
    {
        foreach (var rule in rules)
        {
            var fields = rule.Split('|');
            if (Has(fields, "Name=" + DisplayName) && Has(fields, "Active=TRUE") && Has(fields, "Dir=Out") && Has(fields, "Action=Block") && Has(fields, "App=" + program))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Has(string[] fields, string field) => fields.Contains(field, StringComparer.OrdinalIgnoreCase);

    /// <summary>Windows Firewall's rules now, each as its text, read from the registry (<see cref="RulesKey"/>, read only); null when they cannot be read.</summary>
    public static IReadOnlyList<string>? RulesNow()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(RulesKey);
            return key is null ? null : [.. key.GetValueNames().Select(name => key.GetValue(name)).OfType<string>()];
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    /// <summary>Whether the rule for the program is there now: <see cref="Blocks"/> over <see cref="RulesNow"/>, null when the rules cannot be read.</summary>
    public static bool? BlocksNow(string program) => RulesNow() is { } rules ? Blocks(rules, program) : null;

    /// <summary>What F7, Safety, says of the rule for a program named <paramref name="name"/>: there (<paramref name="blocked"/> true), not there, or not known (null), each with how to add it where it is not known to be there.</summary>
    public static string SafetyWords(bool? blocked, string name) => blocked switch
    {
        true => $"Windows Firewall has an active rule that blocks outgoing traffic of {name}; it holds while Windows Firewall is on",
        false => $"Windows Firewall has no active rule that blocks outgoing traffic of {name}: Session, Block the server's traffic adds one",
        null => $"Whether a Windows Firewall rule blocks outgoing traffic of {name} is not known: Windows did not let axChatLocal read its rules. Session, Block the server's traffic adds one",
    };

    /// <summary>The notice's title (Session, Block the server's traffic).</summary>
    public const string Title = "Block the server's own network traffic with a Windows Firewall rule";

    /// <summary>The notice's words for the server program, the command last.</summary>
    public static string Words(string program) =>
        "A Windows Firewall rule can block every connection of the server's program, and of the model processes it starts from the same file, to anything but this computer's loopback (127.0.0.1 and ::1). "
        + "axChatLocal starts the server on this computer alone and with options that download nothing; the rule is what holds the program itself to that. "
        + "Add the rule now starts Windows PowerShell with administrator rights for this one command; Windows asks you for them first, unless User Account Control is turned off or axKit already runs as administrator. Then axChatLocal says whether the rule is there. "
        + "Or copy the command and run it yourself in PowerShell opened as administrator. "
        + "Windows Firewall must be on for the rule to work, and Session, Safety says whether a rule is there. A program at another path (a new build) needs the rule again for that path. "
        + "The command: " + Command(program);

    /// <summary>The words when no server program is chosen yet.</summary>
    public const string NoProgramWords = "No server program is chosen yet: Session, A new connection makes a llama.cpp connection with it, then the rule is shown for it";

    /// <summary>The title of the question after Install llama.cpp now installed the server, and its words in the recent actions.</summary>
    public const string InstalledTitle = "Block llama.cpp's server from the network?";

    /// <summary>The words of that question, for the server program's file name, <paramref name="name"/>.</summary>
    public static string InstalledText(string name) =>
        $"llama.cpp is installed. A Windows Firewall rule can hold its server program, {name}, to this computer alone. "
        + "Add the rule now starts Windows PowerShell with administrator rights to add it; Windows asks you for them first, unless User Account Control is turned off or axKit already runs as administrator. "
        + "Session, Block the server's traffic adds it later too.";

    /// <summary>
    /// The sentence added to a start's words while axChatLocal's own rule for the server program (<paramref name="name"/>,
    /// its file's name) is not there: the rule looked for is axKit's, by its name; a rule of the user's own is not judged.
    /// </summary>
    public static string NoRuleAtStartWords(string name) =>
        $"axChatLocal's Windows Firewall rule for {name} is not there: Session, Block the server's traffic adds it";

    /// <summary>The words when the rule is there already: nothing is started.</summary>
    public static string AlreadyWords(string name) => $"Windows Firewall already has the rule for {name}: nothing was started";

    /// <summary>The words while Windows PowerShell is started (Busy): Windows may ask, as its own settings have it.</summary>
    public const string AskingWords = "Adding the rule: Windows may ask you for administrator rights";

    /// <summary>The words of a second Add while one runs.</summary>
    public const string AddingAlreadyWords = "The rule is being added already";

    /// <summary>
    /// What a window says, in the shape of the run's guard refusals (<see cref="ProgramInstall.NotInRun"/>), when Add the
    /// rule now is chosen in a window of a test run, live or not (<see cref="AddProblem(string, bool, bool)"/>): nothing is
    /// started. It names the variable, so that a window of the user's own that carries it by accident says what to take away.
    /// </summary>
    public const string NotInRunWords = $"Nothing was started: this window belongs to a test run, or carries the variable {AutomationEnvironment.NoRealClaudeVariable}, and such a window starts no program with administrator rights.";

    /// <summary>What a window says when the server program's path is not llama.cpp's server there on a drive (<see cref="AddProblem(string, bool, bool)"/>): nothing is started.</summary>
    public const string NotTheServerWords = "Nothing was started: the rule is added only for llama-server.exe, there, on a drive of this computer, and the server program's path names no such file. Choose it on the page of llama.cpp";

    /// <summary>
    /// What is said after Add the rule now: the user's no, a start Windows refused, or, after Windows PowerShell ran, what
    /// the rules say now (<paramref name="blocked"/>, null when they could not be read), never its exit code.
    /// </summary>
    public static string AddedWords(FirewallAddEnd end, bool? blocked, string name) => (end, blocked) switch
    {
        (FirewallAddEnd.Declined, _) => "Not added: Windows was not given administrator rights",
        (FirewallAddEnd.NotStarted, _) => "Not added: Windows did not start Windows PowerShell",
        (FirewallAddEnd.Refused, _) => "Not added: nothing was started",
        (_, true) => $"Added: Windows Firewall has an active rule that blocks outgoing traffic of {name}; it holds while Windows Firewall is on",
        (FirewallAddEnd.StillRunning, false) => $"Not added yet: Windows PowerShell has not ended after {AddTime.TotalSeconds:0} seconds. Session, Safety says whether a rule is there",
        (_, false) => $"Not added: axChatLocal's Windows Firewall rule for {name} is not there. Session, Safety says whether a rule is there",
        (_, null) => "Whether the rule was added is not known: Windows did not let axChatLocal read its rules",
    };
}

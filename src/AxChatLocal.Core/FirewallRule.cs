namespace AxChatLocal.Core;

/// <summary>
/// The Windows Firewall rule for the llama.cpp server axChatLocal starts (SPEC.md CH-10.6; local-system.md section 6): an
/// outbound block of the server program's own traffic to every address but this computer's loopback. Windows Firewall
/// is the control that keeps the server from the network; axChatLocal offers the rule and says whether it is there. It
/// runs nothing itself: it shows the exact command, which the user runs in a PowerShell opened as administrator, and
/// Copy puts it on the clipboard. Whether a rule is there is read from the registry, where Windows keeps its rules
/// (<see cref="RulesNow"/>, read only; <see cref="Blocks"/>, pure). The loopback is left out of the block
/// (<see cref="RemoteAddresses"/>), so that the router still reaches its model processes and answers axChatLocal on
/// 127.0.0.1 whether or not Windows applies an outbound rule to loopback traffic.
/// </summary>
public static class FirewallRule
{
    /// <summary>The rule's name in Windows Firewall.</summary>
    public const string DisplayName = "axKit: axChatLocal's server";

    /// <summary>The registry key, under HKEY_LOCAL_MACHINE, where Windows keeps the rules of the local policy, one text value a rule.</summary>
    public const string RulesKey = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules";

    /// <summary>Every remote address but 127.0.0.1 and ::1 (and the unspecified ::), as New-NetFirewallRule takes ranges.</summary>
    public static readonly IReadOnlyList<string> RemoteAddresses = ["0.0.0.0-127.0.0.0", "127.0.0.2-255.255.255.255", "::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff"];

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
    /// Whether one of Windows Firewall's rules, as the registry holds them
    /// (<c>v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Name=...|</c>, fields between bars in
    /// any order, a path sometimes with a variable such as <c>%SystemRoot%</c>), is an active outbound block for
    /// <paramref name="program"/>: <c>Action=Block</c>, <c>Dir=Out</c>, <c>Active=TRUE</c> and <c>App=</c> its path,
    /// any case, and nothing that narrows it (<see cref="Narrows"/>): a rule for one protocol, some ports, other
    /// remote addresses than the offered command's, a profile, a service or an interface type blocks a part of the
    /// program's traffic and is not counted. A path is compared after the names every account shares
    /// (<see cref="MachineNames"/>) are put in; one with a per cent sign left is not counted, since Windows Firewall
    /// reads a rule outside every account, where a name of this account alone stands for nothing. Pure but for
    /// those names' values.
    /// </summary>
    public static bool Blocks(IEnumerable<string> rules, string program)
    {
        var path = Path.GetFullPath(program);
        foreach (var rule in rules)
        {
            var fields = rule.Split('|');
            var app = fields.FirstOrDefault(field => field.StartsWith("App=", StringComparison.OrdinalIgnoreCase));
            if (app is null || !Has(fields, "Action=Block") || !Has(fields, "Dir=Out") || !Has(fields, "Active=TRUE") || Narrows(fields))
            {
                continue;
            }

            try
            {
                if (Expanded(app[4..]) is { } named && string.Equals(Path.GetFullPath(named), path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // A rule whose path is no path is no rule for this program.
            }
        }

        return false;
    }

    private static bool Has(string[] fields, string field) => fields.Contains(field, StringComparer.OrdinalIgnoreCase);

    /// <summary>The fields of a rule that say nothing of which traffic it blocks: what it does, for which program, and its name, description and group.</summary>
    private static readonly string[] PlainFields = ["Action", "Active", "Dir", "App", "Name", "Desc", "EmbedCtxt"];

    /// <summary>
    /// Whether a rule's fields hold one that narrows it to a part of the program's traffic. The list is of the fields
    /// that do not (<see cref="PlainFields"/>), so that a field this class does not know counts as narrowing:
    /// <c>Protocol</c>, <c>LPort</c>, <c>RPort</c>, <c>Profile</c>, <c>Svc</c>, <c>IFType</c>, a local address, a
    /// user, a package and whatever Windows adds later. The remote addresses (<c>RA4</c>, <c>RA6</c>) may be none, or
    /// exactly the offered command's (<see cref="RemoteAddresses"/>).
    /// </summary>
    private static bool Narrows(string[] fields)
    {
        var remote = new List<string>();
        foreach (var field in fields)
        {
            var equals = field.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0)
            {
                // The version first, and the empty text after the last bar.
                continue;
            }

            var name = field[..equals];
            if (name.Equals("RA4", StringComparison.OrdinalIgnoreCase) || name.Equals("RA6", StringComparison.OrdinalIgnoreCase))
            {
                remote.Add(field[(equals + 1)..]);
            }
            else if (!PlainFields.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return remote.Count > 0
            && !(remote.Count == RemoteAddresses.Count && RemoteAddresses.All(address => remote.Contains(address, StringComparer.OrdinalIgnoreCase)));
    }

    /// <summary>The environment names that stand for the same folder in every account of a computer, which a rule's path may be written with (<c>%SystemRoot%</c>, <c>%ProgramFiles%</c>).</summary>
    private static readonly string[] MachineNames = ["SystemRoot", "windir", "SystemDrive", "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432", "ProgramData"];

    /// <summary>A rule's path with the <see cref="MachineNames"/> put in; null when a per cent sign is left (another name, or a path with the sign in it), which is then no path this class can compare.</summary>
    private static string? Expanded(string path)
    {
        foreach (var name in MachineNames)
        {
            if (System.Environment.GetEnvironmentVariable(name) is { Length: > 0 } value)
            {
                path = path.Replace("%" + name + "%", value, StringComparison.OrdinalIgnoreCase);
            }
        }

        return path.Contains('%', StringComparison.Ordinal) ? null : path;
    }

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

    /// <summary>What F7, Safety, says of the rule for a program named <paramref name="name"/>: there (<paramref name="blocked"/> true), not there, or not known (null), each with how to add it where it is not known to be there.</summary>
    public static string SafetyWords(bool? blocked, string name) => blocked switch
    {
        true => $"Windows Firewall has an active rule that blocks outgoing traffic of {name}; it holds while Windows Firewall is on",
        false => $"Windows Firewall has no active rule that blocks outgoing traffic of {name}: Session, Block the server's traffic shows how to add one",
        null => $"Whether a Windows Firewall rule blocks outgoing traffic of {name} is not known: Windows did not let axChatLocal read its rules. Session, Block the server's traffic shows how to add one",
    };

    /// <summary>The notice's title (Session, Block the server's traffic).</summary>
    public const string Title = "Block the server's own network traffic with a Windows Firewall rule";

    /// <summary>The notice's words for the server program, the command last.</summary>
    public static string Words(string program) =>
        "A Windows Firewall rule can block every connection of the server's program, and of the model processes it starts from the same file, to anything but this computer's loopback (127.0.0.1 and ::1). "
        + "axChatLocal starts the server on this computer alone and with options that download nothing; the rule is what holds the program itself to that. "
        + "axChatLocal runs nothing itself: open PowerShell as administrator and run the command below; Copy the command puts it on the clipboard. "
        + "Windows Firewall must be on for the rule to work, and Session, Safety says whether a rule is there. A program at another path (a new build) needs the rule again for that path. "
        + "The command: " + Command(program);

    /// <summary>The words when no server program is chosen yet.</summary>
    public const string NoProgramWords = "No server program is chosen yet: Session, Choose the server program first, then the rule is shown for it";
}

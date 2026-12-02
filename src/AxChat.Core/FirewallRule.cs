namespace AxChat.Core;

/// <summary>
/// The Windows Firewall rule axChat offers for the llama.cpp server it starts (SPEC.md CH-10.6; local-system.md section 6;
/// batch C5, the maintainer's answer of 2026-12-01: offered, not required): an outbound block of the approved program's
/// own traffic to every address but this computer's loopback, the operating system's boundary for what the watchdog
/// cannot see. axChat runs nothing itself: it shows the exact command, which the user runs in a PowerShell opened as
/// administrator, and Copy puts it on the clipboard. Whether the rule is there is not checked (that would need a
/// program start or COM). The loopback is left out of the block (<see cref="RemoteAddresses"/>), so that the router
/// still reaches its model processes and answers axChat on 127.0.0.1 whether or not Windows applies an outbound rule
/// to loopback traffic, which could not be measured from an account without administrator rights (the notes,
/// docs/axChat/local-system.md section 6). Pure.
/// </summary>
public static class FirewallRule
{
    /// <summary>The rule's name in Windows Firewall.</summary>
    public const string DisplayName = "axKit: axChat's server";

    /// <summary>Every remote address but 127.0.0.1 and ::1 (and the unspecified ::), as New-NetFirewallRule takes ranges.</summary>
    public static readonly IReadOnlyList<string> RemoteAddresses = ["0.0.0.0-127.0.0.0", "127.0.0.2-255.255.255.255", "::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff"];

    /// <summary>The command for a program: its path in single quotes, every quote in it doubled, so that PowerShell reads it as it is written.</summary>
    public static string Command(string program) =>
        $"New-NetFirewallRule -DisplayName \"{DisplayName}\" -Direction Outbound -Action Block -Program '{Quoted(program)}' -RemoteAddress {string.Join(",", RemoteAddresses)}";

    /// <summary>
    /// A text for inside PowerShell's single quotes: each character that ends such a string doubled, the apostrophe and
    /// the typographic single quotes U+2018 to U+201B, which PowerShell takes as the same quote (the second look at
    /// 3923521d, L1: a folder's name written with a typographic apostrophe, U+2019, ended the path's string).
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

    /// <summary>The notice's title (Session, Block the server's traffic).</summary>
    public const string Title = "Block the server's own network traffic with a Windows Firewall rule";

    /// <summary>The notice's words for the approved program, the command last.</summary>
    public static string Words(string program) =>
        "A Windows Firewall rule can block every connection of the server's program, and of the model processes it starts from the same file, to anything but this computer's loopback (127.0.0.1 and ::1). "
        + "It covers what the watchdog cannot see: a connection that opens and closes between two of its checks, and code already running inside the server. "
        + "axChat runs nothing itself: open PowerShell as administrator and run the command below; Copy the command puts it on the clipboard. "
        + "axChat does not check whether the rule is there, and Windows Firewall must be on for it to work. A program at another path (a new build) needs the rule again for that path. "
        + "The command: " + Command(program);

    /// <summary>The words when no server program is chosen yet.</summary>
    public const string NoProgramWords = "No server program is chosen yet: Session, Choose the server program first, then the rule is shown for it";

    /// <summary>What F7, Safety, adds about the rule.</summary>
    public const string SafetyWords = "A Windows Firewall rule that blocks the server's program from anything but the loopback is offered in Session, Block the server's traffic; axChat does not check whether it is there";
}

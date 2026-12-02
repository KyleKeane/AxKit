namespace AxKit.Core.Mcp;

/// <summary>A client the user allowed (docs/axKit/mcp.md MC-6.4): known by its program file; its name as it gave it, for display.</summary>
public sealed record McpClient(string Program, string Name, string Paired);

/// <summary>What a window answered the pairing request with (<see cref="McpAccess.PairingOf"/>, MC-6.4).</summary>
public enum PairingAnswer
{
    Allowed,
    Busy,
    Denied,
    NoAnswer,
}

/// <summary>The shape of <see cref="AppPaths.McpFile"/>: off until the user turns it on, and the paired clients.</summary>
public sealed class McpSettings
{
    public bool Enabled { get; set; }

    public List<McpClient> Clients { get; set; } = [];

    /// <summary>Whether AI tools may run a window's commands (docs/axKit/mcp.md MC-7.2): off until the user turns it on in the axKit menu, AI tools, Let AI tools run commands.</summary>
    public bool RunCommands { get; set; }
}

/// <summary>
/// Whether AI tools may use axKit, and which clients (docs/axKit/mcp.md MC-6.1, MC-6.4): the bundle's one setting,
/// read again at every connection so that turning it off in one window ends every client's access at its next call.
/// The file is written whole through <see cref="SettingsFile"/> and is plain data (bundle AX-5.6): what it says is
/// used, whoever wrote it. The pure parts (the client rule, the hosts refused) are tested in <c>tests/AxKit.Tests</c>.
/// </summary>
public static class McpAccess
{
    /// <summary>
    /// Programs that are never paired (MC-6.4): hosts that run whatever script they are given, so that a pairing would
    /// trust every script; a client is a program of its own (Claude Code's). Node stays allowed, since Claude Code
    /// installed through npm runs as node (MC-6.4); the shells, terminals and runtimes after it came with the security
    /// review of 2026-10-25 (S-52).
    /// </summary>
    public static readonly IReadOnlyList<string> RefusedHosts =
    [
        "cmd.exe", "powershell.exe", "pwsh.exe", "wscript.exe", "cscript.exe", "mshta.exe", "rundll32.exe", "regsvr32.exe",
        "python.exe", "pythonw.exe", "py.exe", "explorer.exe", "conhost.exe",
        "bash.exe", "sh.exe", "wsl.exe", "mintty.exe", "git-bash.exe", "wt.exe", "openconsole.exe", "dotnet.exe",
        "perl.exe", "ruby.exe", "java.exe", "javaw.exe", "bun.exe", "deno.exe",
    ];

    /// <summary>When the setting last changed (turned on or off, a pairing, Forget): what a window heard before it is never handed to a client (S-49).</summary>
    public static DateTime ChangedAtUtc => File.Exists(AppPaths.McpFile) ? File.GetLastWriteTimeUtc(AppPaths.McpFile) : DateTime.MaxValue;

    /// <summary>Whether a program may be paired at all.</summary>
    public static bool MayPair(string program) =>
        !RefusedHosts.Contains(Path.GetFileName(program), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The pairing notice's first paragraph (MC-6.4): who asks and which program file it is, the path with its hidden
    /// and reordering characters made visible (<see cref="DisplayText"/>; review, 2026-11-27), since the program is
    /// what the user allows. The name comes made visible already (<see cref="McpProtocol.ClientName"/>).
    /// </summary>
    public static string PairingAsks(string name, string program) => $"{name} asks to use axKit. It runs as {DisplayText.Visible(program)}.";

    /// <summary>What a client not yet paired is told when no axKit window is open to ask the user in (MC-6.4).</summary>
    public static string NoWindowToAllowIn(string client) => $"Open any axKit window to allow {client}.";

    /// <summary>What a client is told when the window asked about the pairing gave no answer of the user's (MC-6.4): it may ask again at once.</summary>
    public const string WindowDidNotAnswer = "The axKit window did not answer; ask again.";

    /// <summary>
    /// What a window's answer to the pairing request means (MC-6.4). Only an answer that says <c>allowed</c> is the
    /// user's: true allows, false is the user's Deny or a notice left unanswered, and <c>busy</c> beside it is a
    /// window that shows another notice. No answer at all, an answer that does not read, and an answer of another
    /// shape (the window's thread was busy, the window is hidden or failed) are <see cref="PairingAnswer.NoAnswer"/>:
    /// until 2026-11-27 they counted as the user's Deny, with its hold of a minute and "The user did not allow".
    /// </summary>
    public static PairingAnswer PairingOf(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return PairingAnswer.NoAnswer;
        }

        try
        {
            if (System.Text.Json.Nodes.JsonNode.Parse(answer) is not System.Text.Json.Nodes.JsonObject said
                || said["allowed"] is not System.Text.Json.Nodes.JsonValue allowed || !allowed.TryGetValue<bool>(out var yes))
            {
                return PairingAnswer.NoAnswer;
            }

            if (yes)
            {
                return PairingAnswer.Allowed;
            }

            return said["busy"] is System.Text.Json.Nodes.JsonValue busy && busy.TryGetValue<bool>(out var shows) && shows
                ? PairingAnswer.Busy
                : PairingAnswer.Denied;
        }
        catch (System.Text.Json.JsonException)
        {
            return PairingAnswer.NoAnswer;
        }
    }

    /// <summary>The setting as its file holds it; off with no clients when there is no file.</summary>
    public static McpSettings Load() => Load(AppPaths.McpFile);

    /// <summary>
    /// The setting in <paramref name="file"/>, read without being taken as this window's view (R-62,
    /// <see cref="SettingsFile.Read{T}"/>): the menus, the broker's thread and the channel only look at it, and a load
    /// there made a window's next change of it write its old values over another window's. A change loads it with the
    /// view first (<see cref="ToChange"/>).
    /// </summary>
    public static McpSettings Load(string file) => InOrder(SettingsFile.Read<McpSettings>(file, out _, out _));

    /// <summary>The setting loaded to be changed and saved at once: the file taken as this window's view (R-62), so that the save keeps what another window saved since.</summary>
    private static McpSettings ToChange() => InOrder(SettingsFile.Load<McpSettings>(AppPaths.McpFile, out _));

    /// <summary>The setting without the clients a hand edit left empty or without a program.</summary>
    private static McpSettings InOrder(McpSettings settings)
    {
        settings.Clients = [.. (settings.Clients ?? []).Where(client => client?.Program is not null)];
        return settings;
    }

    public static bool Enabled => Load().Enabled;

    /// <summary>MC-7.2: whether AI tools may run commands, read from the setting's file; false whenever the access itself is off.</summary>
    public static bool RunsCommands => RunsCommandsIn(Load());

    /// <summary>MC-7.2: whether these settings let AI tools run commands: the switch on and the access itself on.</summary>
    public static bool RunsCommandsIn(McpSettings settings) => settings is { Enabled: true, RunCommands: true };

    /// <summary>MC-6.1, MC-7.2: the access turned on or off; off turns the run switch off too, so that turning the access on again never brings back running commands unsaid.</summary>
    public static McpSettings Switched(McpSettings settings, bool enabled)
    {
        settings.Enabled = enabled;
        if (!enabled)
        {
            settings.RunCommands = false;
        }

        return settings;
    }

    /// <summary>MC-6.1, MC-7.2: Forget AI tools takes every permission back: every client forgotten and the run switch off.</summary>
    public static McpSettings Forgotten(McpSettings settings)
    {
        settings.Clients = [];
        settings.RunCommands = false;
        return settings;
    }

    /// <summary>MC-7.2: the switch Let AI tools run commands, written.</summary>
    public static void SetRunCommands(bool on)
    {
        var settings = ToChange();
        settings.RunCommands = on;
        Save(settings);
    }

    /// <summary>The access on or off, written.</summary>
    public static void SetEnabled(bool enabled) => Save(Switched(ToChange(), enabled));

    /// <summary>The client paired for this program file, or null.</summary>
    public static McpClient? Find(McpSettings settings, string program) =>
        settings.Clients.FirstOrDefault(client => string.Equals(client.Program, program, StringComparison.OrdinalIgnoreCase));

    /// <summary>The client added, or its earlier pairing replaced.</summary>
    public static void Pair(string program, string name)
    {
        var settings = ToChange();
        settings.Clients = [.. settings.Clients.Where(client => !string.Equals(client.Program, program, StringComparison.OrdinalIgnoreCase)), new McpClient(program, new string(name.Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim(), DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture))];
        Save(settings);
    }

    /// <summary>axKit → AI tools → Forget AI tools: every client forgotten, so that each must be allowed again, and the run switch off (<see cref="Forgotten"/>).</summary>
    public static void ForgetAll()
    {
        Save(Forgotten(ToChange()));
    }

    private static void Save(McpSettings settings) => Write(AppPaths.McpFile, settings);

    /// <summary>What <see cref="Write"/> throws with when the file was passed over: the callers put "was not changed" before it.</summary>
    public const string NotWritten = "the setting's file could not be opened a moment ago, so it is left as it was. Try again.";

    /// <summary>
    /// A setting's file written. Throws <see cref="IOException"/> when nothing was written, because the file was there
    /// and could not be opened at the load just before (repairs.md R-51): "AI tools off", Forget AI tools and the run
    /// switch are never said of a file that still says otherwise (review, 2026-11-27). What another window wrote
    /// meanwhile is kept (R-62).
    /// </summary>
    public static void Write(string file, McpSettings settings)
    {
        if (!SettingsFile.Save(file, settings))
        {
            throw new IOException(NotWritten);
        }
    }
}

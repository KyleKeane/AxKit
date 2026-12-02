namespace AxKit.Core.Mcp;

/// <summary>
/// The shape of <see cref="AppPaths.McpFile"/>: the two switches, both off until the user turns them on. A file of
/// before 2026-12-02 also holds a <c>clients</c> list, the AI tools the user had allowed one by one; it is passed over.
/// </summary>
public sealed class McpSettings
{
    /// <summary>Whether AI tools may read axKit's windows and open apps (docs/axKit/mcp.md MC-6.1): Let AI tools read and open axKit.</summary>
    public bool Enabled { get; set; }

    /// <summary>Whether AI tools may run a window's commands (docs/axKit/mcp.md MC-7.2): off until the user turns it on in the axKit menu, AI tools, Let AI tools run commands.</summary>
    public bool RunCommands { get; set; }
}

/// <summary>
/// Whether AI tools may use axKit (docs/axKit/mcp.md MC-6.1, MC-6.4): the bundle's one setting, two switches, read
/// again at every connection so that turning it off in one window ends every program's access at its next call. The
/// two switches are the permission (the maintainer's decision of 2026-12-02): while the first is on, any program of
/// this Windows account can read axKit's windows, and with the second run their commands; no AI tool is allowed one
/// by one, and none is remembered. The file is written whole through <see cref="SettingsFile"/> and is plain data
/// (bundle AX-5.6): what it says is used, whoever wrote it. The pure parts are tested in <c>tests/AxKit.Tests</c>.
/// </summary>
public static class McpAccess
{
    /// <summary>When the setting last changed (a switch turned on or off): what a window heard before it is never handed to a client (S-49).</summary>
    public static DateTime ChangedAtUtc => File.Exists(AppPaths.McpFile) ? File.GetLastWriteTimeUtc(AppPaths.McpFile) : DateTime.MaxValue;

    /// <summary>The setting as its file holds it; both switches off when there is no file.</summary>
    public static McpSettings Load() => Load(AppPaths.McpFile);

    /// <summary>
    /// The setting in <paramref name="file"/>, read without being taken as this window's view (R-62,
    /// <see cref="SettingsFile.Read{T}"/>): the menus, the broker's thread and the channel only look at it, and a load
    /// there made a window's next change of it write its old values over another window's. A change loads it with the
    /// view first (<see cref="ToChange"/>).
    /// </summary>
    public static McpSettings Load(string file) => SettingsFile.Read<McpSettings>(file, out _, out _);

    /// <summary>The setting loaded to be changed and saved at once: the file taken as this window's view (R-62), so that the save keeps what another window saved since.</summary>
    private static McpSettings ToChange() => SettingsFile.Load<McpSettings>(AppPaths.McpFile, out _);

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

    /// <summary>MC-7.2: the switch Let AI tools run commands, written.</summary>
    public static void SetRunCommands(bool on)
    {
        var settings = ToChange();
        settings.RunCommands = on;
        Save(settings);
    }

    /// <summary>The access on or off, written.</summary>
    public static void SetEnabled(bool enabled) => Save(Switched(ToChange(), enabled));

    private static void Save(McpSettings settings) => Write(AppPaths.McpFile, settings);

    /// <summary>What <see cref="Write"/> throws with when the file was passed over: the callers put "was not changed" before it.</summary>
    public const string NotWritten = "the setting's file could not be opened a moment ago, so it is left as it was. Try again.";

    /// <summary>
    /// A setting's file written. Throws <see cref="IOException"/> when nothing was written, because the file was there
    /// and could not be opened at the load just before (repairs.md R-51): "AI tools off" and the run switch are never
    /// said of a file that still says otherwise (review, 2026-11-27). What another window wrote meanwhile is kept (R-62).
    /// </summary>
    public static void Write(string file, McpSettings settings)
    {
        if (!SettingsFile.Save(file, settings))
        {
            throw new IOException(NotWritten);
        }
    }
}

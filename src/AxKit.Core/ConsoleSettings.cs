namespace AxKit.Core;

/// <summary>
/// What the two console windows, axChatCloud and axTerminal, remember between runs beyond <see cref="WindowSettings"/>
/// (docs/axKit/SPEC.md AX-6.5): the console size, the recent folders, the ticks, and the transcript's options; the
/// sounds and the attention signals are <see cref="SignalSettings"/>', which axChatLocal takes too. Their shared
/// window base (<c>AxKit.Forms/ConsoleForm</c>) reads these without knowing the app; each app's settings class derives
/// from it and adds its own, every property keeping the JSON name it had (the two files were written with the same
/// names before the class existed).
/// </summary>
public abstract class ConsoleSettings : SignalSettings
{

    /// <summary>The folders the program was started in, newest first, for the Open recent folder submenu (axChatCloud FR-8.1, axTerminal AT-1.5).</summary>
    public List<string> RecentFolders { get; set; } = [];

    /// <summary>The pseudo console's size (axTerminal's shell); 240 columns keep long rows from wrapping before the model joins them.</summary>
    public int PtyColumns { get; set; } = 240;

    public int PtyRows { get; set; } = 50;

    /// <summary>A tick whenever a line from the program arrives (axChatCloud FR-7.8, axTerminal AT-5.2).</summary>
    public bool ClickOnNewLine { get; set; } = true;

    /// <summary>The time of sending in the Input and Output markers (axChatCloud FR-4.6, axTerminal AT-3.2).</summary>
    public bool MarkerTimeStamps { get; set; }

    /// <summary>The # markers of the heading lines shown in the view (axChatCloud FR-4.6a); the export keeps them either way.</summary>
    public bool ShowMarkers { get; set; } = true;

    /// <summary>Show rows the program hard-wrapped at the console width as one line (axChatCloud FR-3.2a, axTerminal AT-4.1). File only, no menu item.</summary>
    public bool JoinWrappedLines { get; set; } = true;

    /// <summary>Above this many lines the oldest tenth of the transcript is dropped (axChatCloud FR-3.6).</summary>
    public int MaxTranscriptLines { get; set; } = 20000;

    /// <summary>The folder the program starts in goes to the front of the recent list, a plain list (a window passes the bundle's switch itself, <see cref="RememberRecentFolder(string, bool)"/>, AX-5.12); each class keeps the last folder under its own name as well.</summary>
    protected void RememberRecentFolder(string folder) => RememberRecentFolder(folder, kept: true);

    /// <summary>The folder to the front of <see cref="RecentFolders"/> while <paramref name="kept"/> (the bundle's switch, AX-5.12, given by the caller); not kept, the list is left as it is.</summary>
    public void RememberRecentFolder(string folder, bool kept) => RecentPaths.Remember(RecentFolders, folder, kept);

    /// <summary>The console fields back to their defaults when the file holds nonsense, the window fields with them; each class's Sanitize calls it first.</summary>
    protected void SanitizeConsole()
    {
        SanitizeWindow();
        RecentFolders = RecentPaths.Sanitize(RecentFolders);
        if (PtyColumns is < 20 or > 1000)
        {
            PtyColumns = 240;
        }

        if (PtyRows is < 5 or > 500)
        {
            PtyRows = 50;
        }

        if (MaxTranscriptLines is < 1000 or > 1000000)
        {
            MaxTranscriptLines = 20000;
        }
    }
}

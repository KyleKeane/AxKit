namespace AxKit.Core;

/// <summary>
/// Rolling diagnostic log in <c>%LOCALAPPDATA%\AxKit\logs\&lt;app&gt;.log</c> (docs/axKit/SPEC.md AX-5.1; axChatCloud's
/// FR-13.2). Never throws. Each app names its file with <see cref="UseApp"/> as the first thing its Run does. A line
/// names a file, a folder, a program or a starting line only through <see cref="LogNames"/> (AX-5.1a), and every line
/// goes through <see cref="LogNames.WithoutPaths(string)"/> before it is written.
/// </summary>
public static class Log
{
    private static readonly object Gate = new();

    /// <summary>The folder of the logs: the user's (<see cref="AppPaths.LogsFolder"/>), or a test process's own (<see cref="UseFolder"/>).</summary>
    public static string Directory { get; private set; } = AppPaths.LogsFolder;

    /// <summary><c>axKit.log</c> until an app calls <see cref="UseApp"/>.</summary>
    public static string FilePath { get; private set; } = Path.Combine(AppPaths.LogsFolder, "axKit.log");

    /// <summary>Names the file after the app: <c>axChatCloud.log</c>, <c>axDown.log</c>; a log an earlier version left in another case takes this spelling (AX-5.1).</summary>
    public static void UseApp(string app)
    {
        FilePath = Path.Combine(Directory, app + ".log");
        FileCase.Match(FilePath);
    }

    /// <summary>
    /// Moves the log to another folder, the file keeping its name. For the test projects alone (tests/Shared/TestLog.cs):
    /// a test process is no window of a run, so <see cref="AppPaths.LogsFolder"/> is the user's own folder, and the
    /// tests' lines (among them the errors of the tests that hand a changed settings file to the code) read there as if
    /// the user's settings had been tampered with (measured 2026-11-17: 817 lines in one day). An app never calls it.
    /// </summary>
    public static void UseFolder(string folder)
    {
        lock (Gate)
        {
            Directory = folder;
            FilePath = Path.Combine(folder, Path.GetFileName(FilePath));
        }
    }

    public static void Info(string message) => Write("INFO ", message);

    public static void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message}\r\n{exception}");

    /// <summary>The last lines of the log, for Options → Developer → Copy diagnostics.</summary>
    public static string Tail(int lines)
    {
        try
        {
            lock (Gate)
            {
                if (!File.Exists(FilePath))
                {
                    return string.Empty;
                }

                var all = File.ReadAllLines(FilePath);
                return string.Join("\r\n", all.Skip(Math.Max(0, all.Length - lines)));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    private static void Write(string level, string message)
    {
        // AX-5.1a: a normal log names no path; a full path left in a line (an exception's text, a failure sentence) is
        // written as its kind and its name's length, unless Options, Developer, Detailed log is on (LogNames).
        message = LogNames.WithoutPaths(message);
        try
        {
            lock (Gate)
            {
                System.IO.Directory.CreateDirectory(Directory); // Data written, log: the app's log.
                LogRoll.IfFull(FilePath);
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} [{Environment.ProcessId}] {message}\r\n"); // Data written, log: the app's log.
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A log that cannot be written must never take the app down.
        }
    }
}

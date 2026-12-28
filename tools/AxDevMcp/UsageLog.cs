using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace AxDevMcp;

/// <summary>
/// The usage log (docs/axKit/dev-mcp.md DM-11): one JSON line for every tool call, a call the client cancelled before
/// its turn included, so that what is used, what is not, what costs time and what is given up on is seen; never an
/// argument's value, and a log that cannot be written fails no call.
/// </summary>
public static class UsageLog
{
    /// <summary>The variable that names another file for the log (the tests', on a scratch folder).</summary>
    public const string Variable = "AXDEV_USAGE_LOG";

    /// <summary>The log's file name.</summary>
    public const string FileName = "usage-dev-mcp.jsonl";

    /// <summary>How long a write waits, in all, for a file another writer holds (DM-11.3).</summary>
    public static readonly TimeSpan HeldFor = TimeSpan.FromSeconds(2);

    /// <summary>The log's file (DM-11.2): the outputs folder, never the management repository.</summary>
    public static string DefaultPath => Path.Combine(Path.GetTempPath(), "axkit-work", FileName);

    /// <summary>
    /// Appends one call's line to <paramref name="path"/>: <paramref name="cancelled"/> for a call whose script the
    /// client's cancel stopped (DM-4.3), <paramref name="dropped"/> for a call the client cancelled while it waited its
    /// turn, which never ran. A file held by another writer is tried again until <see cref="HeldFor"/> has passed;
    /// anything else that stops the write drops the line (DM-11.3).
    /// </summary>
    public static void Write(string path, string server, string tool, string? agent, string? unit, long milliseconds, int? exitCode, bool isError, bool cancelled, bool dropped)
    {
        var line = new JsonObject
        {
            ["time"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ["server"] = server,
            ["tool"] = tool,
            ["agent"] = agent,
            ["unit"] = unit,
            ["ms"] = milliseconds,
            ["exit"] = exitCode,
            ["error"] = isError,
            ["cancelled"] = cancelled,
            ["dropped"] = dropped,
        }.ToJsonString() + "\n";
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.AppendAllText(path, line, new UTF8Encoding(false));
                return;
            }
            catch (IOException ex) when (Held(ex) && watch.Elapsed < HeldFor)
            {
                Thread.Sleep(50);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                // The log is for watching the tools; a call never fails for it.
                return;
            }
        }
    }

    /// <summary>Whether a write failed because another process holds the file (a sharing or lock violation).</summary>
    private static bool Held(IOException ex) => (ex.HResult & 0xFFFF) is 32 or 33;
}

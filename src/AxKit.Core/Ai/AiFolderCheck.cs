using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AxKit.Core.Ai;

/// <summary>A file in Claude's working folder that Claude Code obeys: its path from the folder and what it holds, as a SHA-256 in hex.</summary>
public sealed record ObeyedFile(string Path, string Hash);

/// <summary>The obeyed files of one working folder as the user's last yes covered them, in <see cref="AiFolderSnapshot"/>.</summary>
public sealed class SnapshotFolder
{
    public string Folder { get; set; } = string.Empty;

    public List<ObeyedFile> Files { get; set; } = [];
}

/// <summary>
/// What AI help's last yes covered in each working folder (<see cref="AppPaths.AiFolderFilesFile"/>; the closing look at
/// 7ac85f6b, M1): not a trust store. It decides nothing; the notice believes it only while its own mark is the
/// agreement's (<see cref="AiFolderCheck.Compare"/>).
/// </summary>
public sealed class AiFolderSnapshot
{
    public List<SnapshotFolder> Folders { get; set; } = [];
}

/// <summary>What the notice can say of the folder's files since the user's last yes (AH-7.8).</summary>
public enum LastYes
{
    /// <summary>The consent file keeps no yes for the folder's files: never given, taken back or the file deleted.</summary>
    NoneKept,

    /// <summary>A yes is kept and something changed since, but the snapshot is missing, does not read or does not match it.</summary>
    ChangesNotKnown,

    /// <summary>The snapshot matches the yes: what is new, changed and gone is known.</summary>
    ChangesKnown,
}

/// <summary>The folder's obeyed files against the user's last yes; the three lists are empty unless <see cref="State"/> is <see cref="LastYes.ChangesKnown"/>.</summary>
public sealed record SinceLastYes(LastYes State, IReadOnlyList<ObeyedFile> New, IReadOnlyList<ObeyedFile> Changed, IReadOnlyList<ObeyedFile> Gone)
{
    public static readonly SinceLastYes NoneKept = new(LastYes.NoneKept, [], [], []);

    public static readonly SinceLastYes NotKnown = new(LastYes.ChangesNotKnown, [], [], []);
}

/// <summary>The user's Start anyway, for the start that follows it: the folder, the mark of the files as they were shown (<see cref="AiFolderCheck.Mark"/>), and whether the consent file took the agreement.</summary>
public sealed record StartAnyway(string Folder, string Mark, bool Written);

/// <summary>
/// The files in Claude's working folder that can make Claude Code run something by itself and that axKit did not
/// write (docs/axKit/ai-help.md AH-7.8; repairs.md R-54): found by name and place alone, each with a hash, and
/// compared with what the user accepted: one agreement per working folder in the bundle's consent file (bundle
/// AX-11.5a, <see cref="Consent"/>; the file ai-folder-files.json until 2026-12-02 and one agreement per file until the
/// second look at 2032522e, both passed over now), its mark one hash over all the files, a plain file (bundle AX-5.6).
/// Beside it, since the closing look at 7ac85f6b (M1), a snapshot of what the yes covered, each file's path and hash
/// (<see cref="AiFolderSnapshot"/>, in ai-folder-files.json again): it decides nothing and only lets the notice name
/// what is new, changed or gone. Pure but for the files it is given; no network, no reasoning. What counts:
/// <c>.mcp.json</c>; <c>.claude\settings.json</c> and <c>.claude\settings.local.json</c> only for their
/// <c>hooks</c> member (or when they are no JSON), since their other members are the user's answers and change in
/// normal use; every file under <c>.claude\skills</c>, <c>commands</c>, <c>output-styles</c>, <c>plugins</c>,
/// <c>agents</c> and <c>rules</c>, but axKit's two rule files and a file the caller wrote that still holds the
/// caller's text (axHelp's agent). Not counted, by decision: <c>CLAUDE.md</c>, <c>CLAUDE.local.md</c>, and anything
/// outside <c>.claude</c> but <c>.mcp.json</c>. Tested in <c>tests/AxKit.Tests/AiFolderCheckTests</c>.
/// </summary>
public static class AiFolderCheck
{
    /// <summary>Claude Code's file of a folder's own servers.</summary>
    public const string ServersFile = ".mcp.json";

    /// <summary>Claude Code's folder inside a project folder.</summary>
    public const string ClaudeFolder = ".claude";

    /// <summary>Claude Code's two settings files of a folder, inside <see cref="ClaudeFolder"/>.</summary>
    public static readonly IReadOnlyList<string> SettingsFiles = ["settings.json", "settings.local.json"];

    /// <summary>The member of a settings file that names commands Claude Code runs by itself.</summary>
    public const string HooksMember = "hooks";

    /// <summary>The folders inside <see cref="ClaudeFolder"/> whose every file Claude Code loads or can be led by.</summary>
    public static readonly IReadOnlyList<string> Folders = ["skills", "commands", "output-styles", "plugins", "agents", "rules"];

    /// <summary>The hash of a file that is there and could not be read: named until accepted, like any other.</summary>
    public const string NotRead = "not read";

    /// <summary>The notice's title (AH-7.8).</summary>
    public const string NoticeTitle = "Claude's working folder holds files that can run commands";

    /// <summary>How many names the notice lists before "and N more", the two settings files and <c>.mcp.json</c> not counted: they are always named (the closing look at c1bb8699, M1).</summary>
    public const int NamesShown = 20;

    /// <summary>
    /// Every obeyed file of the folder that axKit did not write, in the order of their paths.
    /// <paramref name="written"/> are files the caller wrote there (path from the folder, text as written): one of
    /// them is left out while it holds exactly that text.
    /// </summary>
    public static IReadOnlyList<ObeyedFile> Obeyed(string folder, IReadOnlyList<(string Path, string Text)> written)
    {
        var found = new List<ObeyedFile>();
        var servers = Path.Combine(folder, ServersFile);
        if (File.Exists(servers))
        {
            found.Add(new ObeyedFile(ServersFile, HashOfFile(servers)));
        }

        foreach (var name in SettingsFiles)
        {
            var path = Path.Combine(folder, ClaudeFolder, name);
            if (File.Exists(path) && HooksHash(path) is { } hash)
            {
                found.Add(new ObeyedFile(Path.Combine(ClaudeFolder, name), hash));
            }
        }

        // Hidden and system files count too; the depth is bounded, so that a link back into the folder ends.
        var all = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, MaxRecursionDepth = 16, IgnoreInaccessible = true };
        foreach (var name in Folders)
        {
            var start = Path.Combine(folder, ClaudeFolder, name);
            if (!Directory.Exists(start))
            {
                continue;
            }

            foreach (var path in Directory.EnumerateFiles(start, "*", all))
            {
                var relative = Path.GetRelativePath(folder, path);
                if (IsAxKits(relative) || written.Any(file => Same(file.Path, relative) && Holds(path, file.Text)))
                {
                    continue;
                }

                found.Add(new ObeyedFile(relative, HashOfFile(path)));
            }
        }

        return found.OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>The app the accepted files are kept under in the consent file: AI help's, whose working folder this is.</summary>
    public const string ConsentApp = "AI help";

    /// <summary>What the one agreement of a working folder is for, in the words About, Licence lists it with: the folder's full path.</summary>
    public static string AcceptanceTarget(string folder) =>
        "the files of Claude's working folder, " + Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));

    /// <summary>
    /// The agreement's mark: one SHA-256 in hex over every obeyed file's path and hash, a line each, in the ordinal order
    /// of their paths. Any file changed, added or gone gives another mark.
    /// </summary>
    public static string Mark(IReadOnlyList<ObeyedFile> files)
    {
        var text = new StringBuilder();
        foreach (var file in files.OrderBy(file => file.Path, StringComparer.Ordinal))
        {
            text.Append(file.Path).Append('\t').Append(file.Hash).Append('\n');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    /// <summary>
    /// Every obeyed file of the folder, read now, unless the consent file holds the folder's agreement with the mark
    /// they make now (<see cref="Mark"/>); none when there is none or the user accepted them as they are. Since the
    /// second look at 2032522e (M1) one agreement for the folder, so after any change all of them are returned; the
    /// notice names what changed (<see cref="Compare"/>). It never reads the snapshot.
    /// </summary>
    public static IReadOnlyList<ObeyedFile> NotAccepted(string folder, string consentFile, IReadOnlyList<(string Path, string Text)> written)
    {
        var files = Obeyed(folder, written);
        return files.Count == 0 || Consent.Given(consentFile, ConsentApp, AcceptanceTarget(folder), Mark(files)) ? [] : files;
    }

    /// <summary>
    /// The user's "Start anyway and remember these files": one agreement for the folder, its mark made of the files as
    /// they were shown, so that any change since names them again. One write of the consent file; after it, and only
    /// when it was written, the snapshot of the files (<see cref="Remember"/>), which decides nothing. False when the
    /// agreement could not be written; the answer still counts for this start.
    /// </summary>
    public static bool Accept(string folder, string consentFile, string snapshotFile, IReadOnlyList<ObeyedFile> files, string version, DateTime when)
    {
        if (!Consent.Record(consentFile, ConsentApp, AcceptanceTarget(folder), version, when, Mark(files)))
        {
            return false;
        }

        Remember(folder, snapshotFile, files);
        return true;
    }

    /// <summary>
    /// The snapshot of what the yes covered (the closing look at 7ac85f6b, M1): the folder's entry in
    /// <paramref name="snapshotFile"/> replaced by the files with their paths and hashes. One not written costs only
    /// the names next time: it is logged, nothing is said. A snapshot file that was opened and holds no JSON object ("{
    /// not json", "[]"), which <see cref="SettingsFile.Change{T}"/> refuses, is moved aside whole to
    /// <c>ai-folder-files.json.bad</c> and the change made once more on the file now missing (<see cref="MovedAside"/>;
    /// the closing looks at c1bb8699, L2, and a8331d23, M1: until then every later question said "cannot say which").
    /// Whether it was written.
    /// </summary>
    public static bool Remember(string folder, string snapshotFile, IReadOnlyList<ObeyedFile> files)
    {
        var full = FullFolder(folder);
        void Add(AiFolderSnapshot snapshot) =>
            snapshot.Folders = [.. Sound(snapshot).Folders.Where(entry => !Same(entry.Folder, full)), new SnapshotFolder { Folder = full, Files = [.. files] }];
        var written = SettingsFile.Change<AiFolderSnapshot>(snapshotFile, Add)
            || (MovedAside(snapshotFile) && SettingsFile.Change<AiFolderSnapshot>(snapshotFile, Add));
        if (!written)
        {
            Log.Error("The snapshot of the working folder's files was not written: the next question names them all");
        }

        return written;
    }

    /// <summary>
    /// The snapshot file moved to <c>.bad</c> beside it when it is there, was opened and holds no JSON object
    /// (<see cref="SettingsFile.HoldsNoObject{T}"/>), an earlier <c>.bad</c> replaced: the move keeps the content whole,
    /// so no copy needs checking. Under the file's mutex from the look to the move, so that a snapshot another window
    /// writes in between is never moved. False, the file left as it was, when the mutex was not had, the file reads,
    /// could not be opened, or could not be moved (a folder at <c>.bad</c>); the log says which. The one file of
    /// axKit's own moved aside this way: it decides nothing (AX-5.7).
    /// </summary>
    private static bool MovedAside(string snapshotFile)
    {
        var name = Path.GetFileName(snapshotFile);
        try
        {
            using var mutex = new Mutex(false, SettingsFile.MutexName(snapshotFile));
            if (!FileMutex.Held(mutex, SettingsFile.MutexWaitMilliseconds))
            {
                Log.Error("The snapshot " + name + " was left as it was: another window was writing it");
                return false;
            }

            try
            {
                if (!SettingsFile.HoldsNoObject<AiFolderSnapshot>(snapshotFile))
                {
                    Log.Error("The snapshot " + name + " was left as it was: it is missing, reads, or could not be opened");
                    return false;
                }

                File.Move(snapshotFile, snapshotFile + ".bad", overwrite: true);
                Log.Info("The snapshot " + name + " held no JSON object and was moved aside to " + name + ".bad");
                return true;
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            Log.Error("The snapshot " + name + " held no JSON object and could not be moved aside: it was left as it was", ex);
            return false;
        }
    }

    /// <summary>
    /// What the notice can say of <paramref name="files"/> (the folder's obeyed files now, which the agreement does not
    /// match) since the user's last yes. Read for the notice alone, never for the decision (<see cref="NotAccepted"/>
    /// does not read the snapshot). The snapshot is believed only while the mark made of its own entries is the
    /// agreement's mark; then the files new, changed and gone since, each list in the notice's order.
    /// </summary>
    public static SinceLastYes Compare(string folder, string consentFile, string snapshotFile, IReadOnlyList<ObeyedFile> files)
    {
        var target = AcceptanceTarget(folder);
        // As Consent finds an agreement: the same app and target, whatever their case.
        var agreement = Consent.Read(consentFile).LastOrDefault(item => Same(item.App, ConsentApp) && Same(item.Target, target));
        if (agreement is null)
        {
            return SinceLastYes.NoneKept;
        }

        var full = FullFolder(folder);
        var accepted = Sound(SettingsFile.Load<AiFolderSnapshot>(snapshotFile, out _)).Folders.LastOrDefault(entry => Same(entry.Folder, full))?.Files;
        if (accepted is null || agreement.Mark is null || Mark(accepted) != agreement.Mark)
        {
            return SinceLastYes.NotKnown;
        }

        var before = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in accepted)
        {
            before.TryAdd(file.Path, file.Hash);
        }

        var now = files.Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        return new SinceLastYes(
            LastYes.ChangesKnown,
            InNoticeOrder(files.Where(file => !before.ContainsKey(file.Path))),
            InNoticeOrder(files.Where(file => before.TryGetValue(file.Path, out var hash) && hash != file.Hash)),
            InNoticeOrder(accepted.Where(file => !now.Contains(file.Path))));
    }

    /// <summary>The order the notice names files in: the two settings files and <c>.mcp.json</c> first, then the rest by path.</summary>
    public static IReadOnlyList<ObeyedFile> InNoticeOrder(IEnumerable<ObeyedFile> files) =>
        files.OrderBy(file => Rank(file.Path)).ThenBy(file => file.Path, StringComparer.OrdinalIgnoreCase).ToList();

    private static int Rank(string path) =>
        Same(path, Path.Combine(ClaudeFolder, SettingsFiles[0])) ? 0
        : Same(path, Path.Combine(ClaudeFolder, SettingsFiles[1])) ? 1
        : Same(path, ServersFile) ? 2
        : 3;

    /// <summary>
    /// Whether the start that follows the user's Start anyway (<paramref name="yes"/>, null when there was none) skips
    /// the check of <paramref name="folder"/>, the working folder resolved now, whose obeyed files make
    /// <paramref name="markNow"/> (the closing look at c1bb8699, L1). Never after a yes the consent file took:
    /// <see cref="NotAccepted"/> decides again, and finds the agreement or asks again about what came or changed while
    /// the notice stood open. A yes the file did not take carries the skip for its own folder alone (the closing look at
    /// 7ac85f6b, L2) and only while the files obeyed now make the mark of those shown.
    /// </summary>
    public static bool SkipsCheck(StartAnyway? yes, string folder, string markNow) =>
        yes is { Written: false } && Same(FullFolder(yes.Folder), FullFolder(folder)) && yes.Mark == markNow;

    /// <summary>The folder as the snapshot keys it: its full path without a closing separator.</summary>
    private static string FullFolder(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));

    /// <summary>The snapshot as read (empty when it is missing or cannot be read), its entries without a folder, a file or a hash left out.</summary>
    private static AiFolderSnapshot Sound(AiFolderSnapshot snapshot)
    {
        snapshot.Folders = (snapshot.Folders ?? [])
            .Where(entry => entry is { Folder: not null, Files: not null } && entry.Files.All(file => file is { Path: not null, Hash: not null }))
            .Select(entry => new SnapshotFolder { Folder = Path.TrimEndingDirectorySeparator(entry.Folder), Files = entry.Files })
            .ToList();
        return snapshot;
    }

    /// <summary>
    /// The notice's text (AH-7.8): how many files, then what changed since the user's last yes (<paramref name="since"/>):
    /// when it is known, the files new, changed and no longer among them, each under its heading, and how many others
    /// are as accepted; when it is not, every file, with the one sentence of which case it is. The two settings files
    /// and <c>.mcp.json</c> come first and are always named; the others up to <see cref="NamesShown"/> names over the
    /// whole notice, the rest counted (the closing look at c1bb8699, M1). Then that Claude Code would obey them from its
    /// start, that they may be the user's own, and what the three choices do.
    /// </summary>
    public static string NoticeText(IReadOnlyList<ObeyedFile> files, SinceLastYes since)
    {
        var text = new StringBuilder();
        text.Append(files.Count == 1
            ? "1 file in Claude's working folder can make Claude Code run commands by itself, and axKit did not write it."
            : $"{files.Count} files in Claude's working folder can make Claude Code run commands by themselves, and axKit did not write them.");
        var left = NamesShown;
        if (since.State == LastYes.ChangesKnown)
        {
            // The closing look at c1bb8699, L6: a settings file that gains hooks is not a new file, and one that lost
            // them is not gone, so the headings say "among them".
            text.Append(" Since the last yes axKit kept:\n");
            AppendGroup(text, "New among them:", since.New, ref left);
            AppendGroup(text, "Changed:", since.Changed, ref left);
            AppendGroup(text, "No longer among them:", since.Gone, ref left);
            var others = files.Count - since.New.Count - since.Changed.Count;
            if (others > 0 && since.New.Count + since.Changed.Count == 0)
            {
                text.Append(others == 1 ? "The one that remains is as you accepted it.\n" : $"The {others} that remain are as you accepted them.\n");
            }
            else if (others > 0)
            {
                text.Append(others == 1 ? "The other file is as you accepted it.\n" : $"The other {others} are as you accepted them.\n");
            }
        }
        else
        {
            text.Append(since.State == LastYes.NoneKept
                ? " axKit keeps no yes of yours for this folder's files."
                : " Since your last yes, at least one such file changed, came or went, and axKit cannot say which.");
            text.Append(files.Count == 1 ? " It is:\n" : " They are:\n");
            AppendNames(text, InNoticeOrder(files), ref left);
        }

        text.Append(files.Count == 1
            ? "Claude Code would obey it from its start. It may be your own. "
            : "Claude Code would obey them from its start. They may be your own. ");
        text.Append("Open the folder shows the folder in axFile. Start anyway starts the conversation and does not ask again until one of these files changes or goes, or a new one comes. Cancel starts nothing.");
        return text.ToString();
    }

    /// <summary>
    /// A heading on its own line and the files under it, none when there are none; a group none of whose names is left
    /// room for is the heading and "N files, not named here." on one line (the closing look at c1bb8699, M1).
    /// </summary>
    private static void AppendGroup(StringBuilder text, string heading, IReadOnlyList<ObeyedFile> files, ref int left)
    {
        if (files.Count == 0)
        {
            return;
        }

        if (left == 0 && files.All(file => !AlwaysNamed(file)))
        {
            text.Append(heading).Append(' ').Append(files.Count == 1 ? "1 file, not named here.\n" : $"{files.Count} files, not named here.\n");
            return;
        }

        text.Append(heading).Append('\n');
        AppendNames(text, files, ref left);
    }

    /// <summary>
    /// The files' names one a line, in the order they come in: the two settings files and <c>.mcp.json</c> always (at
    /// most three a group), the others as many as <paramref name="left"/> allows, which counts them alone (the closing
    /// look at c1bb8699, M1); the rest counted as "and N more.".
    /// </summary>
    private static void AppendNames(StringBuilder text, IReadOnlyList<ObeyedFile> files, ref int left)
    {
        var others = files.Count(file => !AlwaysNamed(file));
        var shown = Math.Min(others, left);
        var taken = 0;
        foreach (var file in files)
        {
            if (AlwaysNamed(file) || taken++ < shown)
            {
                text.Append(file.Path).Append('\n');
            }
        }

        left -= shown;
        if (others > shown)
        {
            text.Append("and ").Append(others - shown).Append(" more.\n");
        }
    }

    /// <summary>The two settings files and <c>.mcp.json</c>: named in the notice whatever is left of the cap.</summary>
    private static bool AlwaysNamed(ObeyedFile file) => Rank(file.Path) < 3;

    /// <summary>axKit's two rule files, which the self-repair keeps at axKit's text before every start (AH-7.7).</summary>
    private static bool IsAxKits(string relative) =>
        Same(relative, AiDocumentation.RulePath) || Same(relative, AiToolsRule.RulePath);

    private static bool Same(string path, string other) => string.Equals(path, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the file holds exactly the text; a file that cannot be read does not.</summary>
    private static bool Holds(string path, string text)
    {
        try
        {
            return File.ReadAllText(path) == text;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string HashOfFile(string path)
    {
        try
        {
            return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return NotRead;
        }
    }

    /// <summary>
    /// What a settings file counts for: the hash of its <c>hooks</c> member's text when that names anything (an
    /// "always allow" answer beside it changes nothing here), the hash of the whole file when it is no JSON (Claude
    /// Code's reading of it cannot be known), <see cref="NotRead"/> when it cannot be read, and null when it is JSON
    /// without hooks, which is the user's in normal use.
    /// </summary>
    private static string? HooksHash(string path)
    {
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return NotRead;
        }

        try
        {
            using var json = JsonDocument.Parse(bytes);
            if (json.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            // Every member of the name, should the file hold it twice: whichever Claude Code takes is under the hash.
            var hooks = new StringBuilder();
            foreach (var member in json.RootElement.EnumerateObject())
            {
                if (member.NameEquals(HooksMember) && !IsEmpty(member.Value))
                {
                    hooks.Append(member.Value.GetRawText()).Append('\n');
                }
            }

            return hooks.Length == 0 ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hooks.ToString())));
        }
        catch (JsonException)
        {
            return Convert.ToHexString(SHA256.HashData(bytes));
        }
    }

    /// <summary>A hooks member that names nothing: null, an empty object or an empty list.</summary>
    private static bool IsEmpty(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => true,
        JsonValueKind.Object => !value.EnumerateObject().Any(),
        JsonValueKind.Array => value.GetArrayLength() == 0,
        _ => false,
    };
}

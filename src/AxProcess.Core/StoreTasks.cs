using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Xml;
using AxKit.Core;
using Microsoft.Win32;

namespace AxProcess.Core;

/// <summary>
/// The state Windows keeps for a Store app's startup task (SPEC.md PR-5.9), the DWORD <c>State</c> of the task's key:
/// the numbers are Windows' own. Anything else read there (another number, another kind of value) is
/// <see cref="Unknown"/>.
/// </summary>
public enum StoreTaskState
{
    /// <summary>Not a state Windows is known to write: read as off, and never switched.</summary>
    Unknown = -1,

    /// <summary>Off as the app was installed, never switched.</summary>
    Off = 0,

    /// <summary>Turned off by the user.</summary>
    TurnedOff = 1,

    /// <summary>On.</summary>
    On = 2,

    /// <summary>Turned off by a policy of the computer.</summary>
    OffByPolicy = 3,

    /// <summary>Turned on by a policy of the computer.</summary>
    OnByPolicy = 4,
}

/// <summary>One startup task of one Store package (PR-5.9): the package's family name, the task's id and its state as read.</summary>
public sealed record StoreTask(string Family, string TaskId, StoreTaskState State);

/// <summary>
/// What was read of one task (PR-5.9), the seam between the registry and the rows: the family, the task's id, the
/// value of its <c>State</c> as the registry gave it, the task's display name and the package's, each resolved or
/// null, and whether the package's manifest declares the task (null when the manifest could not be read: such a task
/// is no row, <see cref="StoreTasks.Entries"/>).
/// </summary>
public sealed record StoreTaskRead(string Family, string TaskId, object? State, string? TaskName, string? PackageName, bool? Declared);

/// <summary>
/// The Store apps' startup tasks of the Startup view (SPEC.md PR-5.9). Windows keeps each task's state for the user
/// under <see cref="StartupPlaces.StoreTasksKey"/>, a key per package family and below it one per task with the DWORD
/// <c>State</c>; Task Manager turns a task off by writing 1 and on by writing 2. A task is named by the display name its
/// package's manifest gives it, the name Windows' Startup apps page shows, or else the package's display name, or else
/// the package's own name; a name that is a resource of the package is resolved by Windows (<c>SHLoadIndirectString</c>),
/// which reads the package's resource file and runs nothing of it. <see cref="Read"/> reads; everything else is pure
/// and tested from data (<c>StoreTasksTests</c>). The change itself is <see cref="StartupList.Apply"/>'s.
/// </summary>
public static class StoreTasks
{
    /// <summary>The value of a task's key that holds its state, and the only value axProcess ever writes there.</summary>
    public const string StateValue = "State";

    /// <summary>The key of a package family that holds its full name, and no task.</summary>
    private const string SchemasKey = "Schemas";

    /// <summary>A manifest larger than this is not read: a package's manifest is a few kilobytes.</summary>
    public const int ManifestLimit = 4 * 1024 * 1024;

    /// <summary>The state a value read from <c>State</c> says: a DWORD (an <see cref="int"/> as .NET reads it) of 0 to 4, or <see cref="StoreTaskState.Unknown"/>.</summary>
    public static StoreTaskState StateOf(object? value) =>
        value is int number && number is >= 0 and <= 4 ? (StoreTaskState)number : StoreTaskState.Unknown;

    /// <summary>Whether the task starts with Windows: on, by the user or by a policy.</summary>
    public static bool IsOn(StoreTaskState state) => state is StoreTaskState.On or StoreTaskState.OnByPolicy;

    /// <summary>The value written for Turn off (1, turned off by the user) and Turn on (2), as Task Manager writes them.</summary>
    public static int Written(StartupAction action) => action == StartupAction.TurnOn ? (int)StoreTaskState.On : (int)StoreTaskState.TurnedOff;

    /// <summary>
    /// What is refused for a task before anything is tried: Remove (the entry is the app's own and goes with it), a
    /// state a policy set, and a state axProcess does not know; null when Turn off or Turn on may go on.
    /// </summary>
    public static StartupOutcome? Refusal(StartupAction action, StoreTaskState state) =>
        action == StartupAction.Remove ? StartupOutcome.AppsOwn
        : state is StoreTaskState.OffByPolicy or StoreTaskState.OnByPolicy ? StartupOutcome.Policy
        : state == StoreTaskState.Unknown ? StartupOutcome.UnknownState
        : null;

    /// <summary>
    /// What the change comes to by the value the task's key holds now, read just before the write: gone with its key
    /// or its value; refused as <see cref="Refusal"/> refuses; already so; null when the value is to be written.
    /// </summary>
    public static StartupOutcome? Decide(StartupAction action, object? now)
    {
        if (action == StartupAction.Remove)
        {
            return StartupOutcome.AppsOwn;
        }

        if (now is null)
        {
            return StartupOutcome.Gone;
        }

        var state = StateOf(now);
        return Refusal(action, state) ?? (IsOn(state) == (action == StartupAction.TurnOn) ? StartupOutcome.Already : null);
    }

    /// <summary>The details notice's line of the state (PR-5.3, PR-5.9).</summary>
    public static string DetailOf(StoreTaskState state) => state switch
    {
        StoreTaskState.On => "Enabled",
        StoreTaskState.OnByPolicy => "Enabled by a policy",
        StoreTaskState.OffByPolicy => "Disabled by a policy",
        StoreTaskState.Unknown => "Disabled: Windows keeps a state for it that axProcess does not know",
        _ => "Disabled",
    };

    /// <summary>Whether a name read from the registry is one key's name: not empty, no backslash, not a dot or two.</summary>
    public static bool IsKeyName(string name) =>
        name.Length is > 0 and <= 255 && !name.Contains('\\') && name is not ("." or "..");

    /// <summary>Whether a package's full name is one ("Contoso.Notes_2.1.0.0_x64__abc"): letters, digits, dots, hyphens and underscores, with at least one underscore.</summary>
    public static bool IsFullName(string? name) =>
        name is { Length: > 0 and <= 255 } && name.Contains('_') && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');

    /// <summary>The package's own name, the family name up to its publisher's hash: "Contoso.Notes" of "Contoso.Notes_k3x9w2p0q1z7a".</summary>
    public static string PackageNameOf(string family)
    {
        var underscore = family.LastIndexOf('_');
        return underscore > 0 ? family[..underscore] : family;
    }

    /// <summary>
    /// The name a display name read from a package stands for. Plain text is itself. A resource of the package
    /// (<c>ms-resource:AppName</c>, or <c>@{&lt;full name&gt;?ms-resource:…}</c> as Windows' record of the packages
    /// holds it) is resolved through <paramref name="resolve"/>, Windows' <c>SHLoadIndirectString</c>, and only when
    /// it points into the package's own resources (<see cref="IsOwnResource"/>); any other text that starts with
    /// <c>@</c> names a program's resource, which would load that program's file, and is not resolved. Null when
    /// nothing comes of it, so that the row takes the next name.
    /// </summary>
    public static string? DisplayName(string? raw, string? fullName, Func<string, string?> resolve)
    {
        var text = raw?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (text.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase))
        {
            return IsFullName(fullName) ? References(text, fullName!).Select(reference => Clean(resolve(reference))).FirstOrDefault(name => name is not null) : null;
        }

        if (text.StartsWith('@'))
        {
            if (!IsFullName(fullName))
            {
                return null;
            }

            var prefix = "@{" + fullName + "?ms-resource:";
            return text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && text.EndsWith('}') && text.Length > prefix.Length + 1
                && IsOwnResource(text[prefix.Length..^1], fullName!)
                ? Clean(resolve(text))
                : null;
        }

        return text;
    }

    /// <summary>
    /// The references a manifest's <c>ms-resource:</c> name may stand for, in the order tried: a name alone is in the
    /// package's <c>Resources</c> (tried there first, then at the top); one with a slash before it is from the top;
    /// one with two is whole and must name the package itself. None when the name does not point into the package's
    /// own resources (<see cref="IsOwnResource"/>). The shapes were checked on the development computer on 2026-12-21.
    /// </summary>
    public static IReadOnlyList<string> References(string resource, string fullName)
    {
        var name = fullName[..fullName.IndexOf('_')];
        var rest = resource["ms-resource:".Length..];
        if (!IsOwnResource(rest, fullName))
        {
            return [];
        }

        return rest.StartsWith("//", StringComparison.Ordinal) ? [$"@{{{fullName}?ms-resource:{rest}}}"]
            : rest.StartsWith('/') ? [$"@{{{fullName}?ms-resource://{name}{rest}}}"]
            : [$"@{{{fullName}?ms-resource://{name}/Resources/{rest}}}", $"@{{{fullName}?ms-resource://{name}/{rest}}}"];
    }

    /// <summary>
    /// Whether what follows <c>ms-resource:</c> points into the package's own resources and nowhere else: not
    /// empty, none of <c>{ } @ ?</c> (which could close the reference and begin another, of another package or of a
    /// program's file) and no control character; and when it names a package (<c>//name/…</c>), the name is this
    /// package's own.
    /// </summary>
    public static bool IsOwnResource(string rest, string fullName)
    {
        var name = fullName[..fullName.IndexOf('_')];
        return rest.Length > 0
            && !rest.Any(c => c is '{' or '}' or '@' or '?' || char.IsControl(c))
            && (!rest.StartsWith("//", StringComparison.Ordinal) || rest.StartsWith("//" + name + "/", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The longest name a row is given (PR-5.9): a manifest's text is the package maker's, and a name past this is cut.</summary>
    public const int NameLimit = 100;

    /// <summary>
    /// A name read from a package as it may be shown and said (PR-5.9): cut to <see cref="NameLimit"/> characters,
    /// at the last space past half of it where there is one, with "…" after it; then every character that is not
    /// seen written as its code (<see cref="DisplayText.Visible"/>), a line feed included, so that a row, a notice's
    /// title, a sentence and the log each hold one line of what is there.
    /// </summary>
    public static string Shown(string name)
    {
        var text = name;
        if (text.Length > NameLimit)
        {
            var space = text.LastIndexOf(' ', NameLimit);
            text = (space > NameLimit / 2 ? text[..space] : text[..NameLimit]).TrimEnd() + "…";
        }

        return DisplayText.Visible(text);
    }

    /// <summary>
    /// The startup tasks a package's manifest declares, each id with its display name as written (perhaps a resource,
    /// perhaps none): the elements named <c>StartupTask</c> in any of the manifest's namespaces. Read without a DTD and
    /// without resolving anything outside the text; null when the text is no XML.
    /// </summary>
    public static IReadOnlyDictionary<string, string?>? ManifestTasks(string xml)
    {
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true };
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            var tasks = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "StartupTask" && reader.GetAttribute("TaskId") is { Length: > 0 } id)
                {
                    tasks[id] = reader.GetAttribute("DisplayName");
                }
            }

            return tasks;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>
    /// The rows of what was read (PR-5.9), pure: only a task its package's manifest was read and declares is a row,
    /// so that only a task Windows itself started from that manifest is ever switched; a task the manifest does not
    /// declare, and every task of a package whose manifest could not be read, is left out. Each is named by the
    /// task's display name, else the package's, else the package's own name, as <see cref="Shown"/> gives it; where
    /// two tasks would read alike, each has its task's id after the name, "axKit (AxStart)". No command; on when
    /// Windows holds it on.
    /// </summary>
    public static IReadOnlyList<StartupEntry> Entries(IEnumerable<StoreTaskRead> reads)
    {
        var named = reads.Where(read => read.Declared == true)
            .Select(read => (Read: read, Name: Shown(Clean(read.TaskName) ?? Clean(read.PackageName) ?? PackageNameOf(read.Family))))
            .ToList();
        var shared = named.GroupBy(each => each.Name, StringComparer.OrdinalIgnoreCase)
            .Where(same => same.Count() > 1)
            .Select(same => same.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. named.Select(each =>
        {
            var state = StateOf(each.Read.State);
            var name = shared.Contains(each.Name) ? $"{each.Name} ({Shown(each.Read.TaskId)})" : each.Name;
            return new StartupEntry(name, string.Empty, StartupPlace.StoreApp, IsOn(state), new StoreTask(each.Read.Family, each.Read.TaskId, state));
        })];
    }

    /// <summary>The rows of the places' Store tasks, Windows' own or a test run's stand-in (PR-5.8): read, then <see cref="Entries"/>. Blocking: the window reads on a background task.</summary>
    public static IReadOnlyList<StartupEntry> Read(StartupPlaces places) => Entries(ReadTasks(places, Resolve));

    /// <summary>
    /// What the registry holds of every task, read only: each package family's keys that hold a <c>State</c>; the
    /// package's full name from its <c>Schemas</c> key; its display name and folder from the user's record of the
    /// packages; the tasks' display names from the manifest in that folder. A family that cannot be read is left out.
    /// </summary>
    private static List<StoreTaskRead> ReadTasks(StartupPlaces places, Func<string, string?> resolve)
    {
        var reads = new List<StoreTaskRead>();
        try
        {
            var (hive, path) = places.StoreTasksKey;
            using var root = hive.OpenSubKey(path);
            if (root is null)
            {
                return reads;
            }

            foreach (var family in root.GetSubKeyNames())
            {
                try
                {
                    ReadFamily(reads, places, root, family, resolve);
                }
                catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
                {
                    // A package whose keys the user may not read is left out; the others are listed.
                }
            }
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            // The key cannot be read: no Store app's task is listed.
        }

        return reads;
    }

    private static void ReadFamily(List<StoreTaskRead> reads, StartupPlaces places, RegistryKey root, string family, Func<string, string?> resolve)
    {
        using var package = root.OpenSubKey(family);
        if (package is null)
        {
            return;
        }

        var tasks = new List<(string Id, object State)>();
        foreach (var id in TaskKeys(package.GetSubKeyNames()))
        {
            using var task = package.OpenSubKey(id);
            if (task?.GetValue(StateValue) is { } state)
            {
                tasks.Add((id, state));
            }
        }

        if (tasks.Count == 0)
        {
            return;
        }

        using var schemas = package.OpenSubKey(SchemasKey);
        var fullName = schemas?.GetValue("PackageFullName") as string;
        string? packageName = null;
        IReadOnlyDictionary<string, string?>? manifest = null;
        if (IsFullName(fullName))
        {
            var (packagesHive, packagesPath) = places.PackagesKey;
            using var record = packagesHive.OpenSubKey(packagesPath + @"\" + fullName);
            packageName = DisplayName(record?.GetValue("DisplayName") as string, fullName, resolve);
            manifest = ManifestOf(record?.GetValue("PackageRootFolder") as string);
        }

        reads.AddRange(ReadsOf(family, tasks, fullName, packageName, manifest, resolve));
    }

    /// <summary>
    /// The names under a package family's key that may be tasks: all but <c>Schemas</c>, Windows' own key of the
    /// package's record, which is never a task whatever it holds (PR-5.9).
    /// </summary>
    public static IEnumerable<string> TaskKeys(IEnumerable<string> names) =>
        names.Where(name => !name.Equals(SchemasKey, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// What is known of each task of one package family, pure: whether the manifest declares it (null when there is
    /// no full name that is one, or no manifest was read: such a task is no row, <see cref="Entries"/>), and its name.
    /// </summary>
    public static IReadOnlyList<StoreTaskRead> ReadsOf(
        string family,
        IEnumerable<(string Id, object State)> tasks,
        string? fullName,
        string? packageName,
        IReadOnlyDictionary<string, string?>? manifest,
        Func<string, string?> resolve)
    {
        var known = IsFullName(fullName) ? manifest : null;
        var reads = new List<StoreTaskRead>();
        foreach (var (id, state) in tasks)
        {
            string? taskName = null;
            bool? declared = known is null ? null : known.TryGetValue(id, out taskName);
            reads.Add(new StoreTaskRead(family, id, state, DisplayName(taskName, fullName, resolve), packageName, declared));
        }

        return reads;
    }

    /// <summary>
    /// The startup tasks of the manifest in a package's folder (PR-5.9), read as text; null when the folder is none or
    /// not a full path, there is no manifest, it is longer than <see cref="ManifestLimit"/> bytes, or it is no XML.
    /// </summary>
    public static IReadOnlyDictionary<string, string?>? ManifestOf(string? folder)
    {
        if (string.IsNullOrEmpty(folder) || !Path.IsPathFullyQualified(folder))
        {
            return null;
        }

        try
        {
            var file = new FileInfo(Path.Combine(folder, "AppxManifest.xml"));
            return file.Exists && file.Length <= ManifestLimit ? ManifestTasks(File.ReadAllText(file.FullName)) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
    }

    /// <summary>A name with its spaces trimmed; null when empty or still a reference that did not resolve.</summary>
    private static string? Clean(string? name)
    {
        var text = name?.Trim();
        return string.IsNullOrEmpty(text) || text.StartsWith('@') || text.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase) ? null : text;
    }

    /// <summary>Windows' resolution of a package's resource (<c>@{full name?ms-resource:…}</c>); null when it fails.</summary>
    private static string? Resolve(string reference)
    {
        var buffer = new StringBuilder(512);
        return SHLoadIndirectString(reference, buffer, buffer.Capacity, IntPtr.Zero) == 0 ? buffer.ToString() : null;
    }

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHLoadIndirectString(string source, StringBuilder buffer, int size, IntPtr reserved);
}

using AxKit.Core;
using Microsoft.Win32;

namespace AxProcess.Core;

/// <summary>Where a startup entry is set (SPEC.md PR-5.1, PR-5.9).</summary>
public enum StartupPlace
{
    UserRunKey,
    MachineRunKey,
    MachineRunKey32,
    UserFolder,
    CommonFolder,

    /// <summary>A startup task a Store (MSIX) package declares, its state kept by Windows for the user (PR-5.9).</summary>
    StoreApp,
}

/// <summary>
/// One item of the Startup view (PR-5.1): its name, the command or the file it starts, where it is set, and whether
/// Task Manager has turned it off. A Store app's startup task (PR-5.9) has no command, and its <paramref name="Task"/>
/// says which task of which package it is and the state Windows keeps for it.
/// </summary>
public sealed record StartupEntry(string Name, string Command, StartupPlace Place, bool Enabled, StoreTask? Task = null)
{
    /// <summary>"OneDrive, enabled, current user's Run key"; "Contoso Notes, enabled by a policy, Store app".</summary>
    public string Label => $"{Name}, {StateText}, {PlaceText(Place)}";

    /// <summary>"enabled" or "disabled", and for a Store app's task held by a policy, "enabled by a policy" or "disabled by a policy" (PR-5.9).</summary>
    public string StateText => Task?.State switch
    {
        StoreTaskState.OnByPolicy => "enabled by a policy",
        StoreTaskState.OffByPolicy => "disabled by a policy",
        _ => Enabled ? "enabled" : "disabled",
    };

    /// <summary>
    /// The key a view keeps the selection by: the place, and the value's name for a Run key or the file's name with
    /// its extension for a Startup folder: without the extension, <c>sync.lnk</c> and <c>sync.bat</c> of one folder
    /// would be one row to the view. A Store app's task is its package family's and the task's id.
    /// </summary>
    public string Key => Task is { } task
        ? $"{Place}:{task.Family}\\{task.TaskId}"
        : $"{Place}:{(StartupPlaces.IsFolder(Place) ? Path.GetFileName(Command) : Name)}";

    /// <summary>The lines of the details notice (PR-5.3); a Store app's task, its package, its task and its state (PR-5.9).</summary>
    public IReadOnlyList<string> Details =>
        Task is { } task ? [$"Package {StoreTasks.Shown(task.Family)}", $"Task {StoreTasks.Shown(task.TaskId)}", "Set by its Store app", StoreTasks.DetailOf(task.State)]
        : CommandLine.ProgramOf(Command) is { } program
            ? [$"Command {Command}", $"Set in {PlaceText(Place)}", Enabled ? "Enabled" : "Disabled", $"Program {program}"]
            : [$"Command {Command}", $"Set in {PlaceText(Place)}", Enabled ? "Enabled" : "Disabled"];

    public static string PlaceText(StartupPlace place) => place switch
    {
        StartupPlace.UserRunKey => "current user's Run key",
        StartupPlace.MachineRunKey => "computer's Run key",
        StartupPlace.MachineRunKey32 => "computer's Run key (32-bit)",
        StartupPlace.UserFolder => "your Startup folder",
        StartupPlace.StoreApp => "Store app",
        _ => "all users' Startup folder",
    };

    public static string ListName(int count) => count == 0 ? "Startup, none" : $"Startup, {count}";
}

/// <summary>The program file a command starts (PR-5.3): the quoted path, or the text up to and with ".exe", or the whole command when it names a file.</summary>
public static class CommandLine
{
    public static string? ProgramOf(string command)
    {
        var text = Environment.ExpandEnvironmentVariables(command.Trim());
        if (text.Length == 0)
        {
            return null;
        }

        if (text[0] == '"')
        {
            var close = text.IndexOf('"', 1);
            return close > 1 ? text[1..close] : null;
        }

        var exe = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exe > 0)
        {
            return text[..(exe + 4)];
        }

        // A Startup folder entry, a shortcut or a file, is the path itself; anything else names no file.
        return Path.IsPathRooted(text) ? text : null;
    }
}

/// <summary>
/// Where the five places of the Startup view are (SPEC.md PR-5.1, PR-5.8): Windows' own, or a stand-in of a test
/// run. With <see cref="Root"/> null the Run keys and the StartupApproved keys are the real ones, the user's under
/// HKEY_CURRENT_USER and the computer's under HKEY_LOCAL_MACHINE, and the folders are the two Startup folders. With a
/// root, a key under HKEY_CURRENT_USER\Software\AxKit, the same key paths lie under <c>&lt;root&gt;\User</c> and
/// <c>&lt;root&gt;\Computer</c> and the folders are the run's own, so that a check reads and changes nothing that
/// starts with Windows. <see cref="Administrator"/> says whether the entries of the whole computer may be changed.
/// </summary>
public sealed record StartupPlaces(string? Root, string UserFolder, string CommonFolder, bool Administrator)
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunKey32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    private const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
    private const string Packages = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

    /// <summary>Every stand-in lies under this key of the user's, which is no place Windows starts anything from.</summary>
    public const string StandInParent = @"Software\AxKit\";

    /// <summary>
    /// The places of this process (PR-5.8): the stand-in of its test run when it is a window of one
    /// (<see cref="AppPaths.RunMark"/>), Windows' own otherwise. The only way to the real places for a change, and the
    /// window's alone: no test names it (<c>StartupChangeTests</c> reads the tests' sources for it).
    /// </summary>
    public static StartupPlaces Current => For(AppPaths.RunMark, AutomationEnvironment.Home);

    /// <summary>The places for a run's mark and folder; Windows' own when either is missing (the user's own window).</summary>
    public static StartupPlaces For(string? mark, string? home) =>
        mark is { Length: > 0 } && home is { Length: > 0 }
            ? Under(RunRoot(mark), Path.Combine(home, "AxKit", "startup"))
            : new StartupPlaces(
                null,
                Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
                Environment.IsPrivilegedProcess);

    /// <summary>The key of a test run's stand-in: <c>HKEY_CURRENT_USER\Software\AxKit\Runs\&lt;mark&gt;\Startup</c>.</summary>
    public static string RunRoot(string mark) => StandInParent + @"Runs\" + mark + @"\Startup";

    /// <summary>
    /// A stand-in: the keys under <paramref name="root"/> (under HKEY_CURRENT_USER\Software\AxKit, or it is refused)
    /// and the folders <c>yours</c> and <c>everyone</c> of <paramref name="folder"/>. Never with administrator rights,
    /// so that its computer-wide entries are refused as a user's are.
    /// </summary>
    public static StartupPlaces Under(string root, string folder)
    {
        if (!root.StartsWith(StandInParent, StringComparison.OrdinalIgnoreCase) || root.Length == StandInParent.Length || root.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException($"A stand-in for the startup places lies under {StandInParent}", nameof(root));
        }

        return new StartupPlaces(root.TrimEnd('\\'), Path.Combine(folder, "yours"), Path.Combine(folder, "everyone"), false);
    }

    /// <summary>Whether the place is a Startup folder; otherwise it is a Run key.</summary>
    public static bool IsFolder(StartupPlace place) => place is StartupPlace.UserFolder or StartupPlace.CommonFolder;

    /// <summary>The Run key of a place: the hive and the key's path in it; for the Store apps, the key of their startup tasks.</summary>
    public (RegistryKey Hive, string Path) RunKeyOf(StartupPlace place) => place switch
    {
        StartupPlace.UserRunKey => (Hive(computer: false), Prefix(computer: false) + RunKey),
        StartupPlace.MachineRunKey32 => (Hive(computer: true), Prefix(computer: true) + RunKey32),
        StartupPlace.StoreApp => StoreTasksKey,
        _ => (Hive(computer: true), Prefix(computer: true) + RunKey),
    };

    /// <summary>
    /// The key of every Store app's startup tasks (PR-5.9), the user's own: a key per package family and below it a
    /// key per task with its value <c>State</c>, the one Windows' Startup apps page shows and sets
    /// (<see cref="StartupTaskState.SystemAppData"/>).
    /// </summary>
    public (RegistryKey Hive, string Path) StoreTasksKey => (Hive(computer: false), Prefix(computer: false) + StartupTaskState.SystemAppData);

    /// <summary>The key of one task of one package, below <see cref="StoreTasksKey"/>.</summary>
    public (RegistryKey Hive, string Path) StoreTaskKeyOf(StoreTask task) => (Hive(computer: false), StoreTasksKey.Path + @"\" + task.Family + @"\" + task.TaskId);

    /// <summary>The user's record of the packages installed for him, with each package's display name and folder (PR-5.9), read only.</summary>
    public (RegistryKey Hive, string Path) PackagesKey => (Hive(computer: false), Prefix(computer: false) + Packages);

    /// <summary>
    /// The StartupApproved key of a place (PR-5.2), in the hive of the entry itself: <c>Run</c> for the Run keys of the
    /// user and of the computer, <c>Run32</c> for the computer's 32-bit one, <c>StartupFolder</c> for the folders. A
    /// Store app's task has no such key: its switch is its own key's <c>State</c>, under <see cref="StoreTasksKey"/>.
    /// </summary>
    public (RegistryKey Hive, string Path) ApprovedKeyOf(StartupPlace place)
    {
        if (place == StartupPlace.StoreApp)
        {
            return StoreTasksKey;
        }

        var computer = StartupChange.NeedsAdministrator(place);
        var name = IsFolder(place) ? "StartupFolder" : place == StartupPlace.MachineRunKey32 ? "Run32" : "Run";
        return (Hive(computer), Prefix(computer) + Approved + name);
    }

    /// <summary>The folder of a folder place.</summary>
    public string FolderOf(StartupPlace place) => place == StartupPlace.UserFolder ? UserFolder : CommonFolder;

    private RegistryKey Hive(bool computer) => computer && Root is null ? Registry.LocalMachine : Registry.CurrentUser;

    private string Prefix(bool computer) => Root is null ? string.Empty : Root + (computer ? @"\Computer\" : @"\User\");
}

/// <summary>
/// The Startup view (SPEC.md PR-5): the Run keys of the user and of the computer (and its 32-bit twin) and the two
/// Startup folders, each entry enabled unless its StartupApproved value says Task Manager turned it off (PR-5.2).
/// <see cref="Read()"/> reads the registry and the folders; <see cref="Apply"/> turns an entry off or on, or removes
/// it (PR-5.4 to PR-5.7), in the places it is given, which are a test run's own in a test run (PR-5.8). The decisions
/// and the words are <see cref="StartupChange"/>; <see cref="IsEnabled"/> is pure.
/// </summary>
public static class StartupList
{
    /// <summary>
    /// Whether an entry is on: Task Manager writes 12 bytes under StartupApproved, the first even (02 or 06) when the
    /// entry runs and odd (03 or 01) when it was turned off. No value, or a short one, is on.
    /// </summary>
    public static bool IsEnabled(byte[]? approved) => approved is not { Length: > 0 } || approved[0] % 2 == 0;

    /// <summary>The list of this process's places: Windows' own, or the test run's (<see cref="StartupPlaces.Current"/>).</summary>
    public static IReadOnlyList<StartupEntry> Read() => Read(StartupPlaces.Current);

    public static IReadOnlyList<StartupEntry> Read(StartupPlaces places)
    {
        var entries = new List<StartupEntry>();
        ReadKey(entries, places, StartupPlace.UserRunKey);
        ReadKey(entries, places, StartupPlace.MachineRunKey);
        ReadKey(entries, places, StartupPlace.MachineRunKey32);
        ReadFolder(entries, places, StartupPlace.UserFolder);
        ReadFolder(entries, places, StartupPlace.CommonFolder);
        entries.AddRange(StoreTasks.Read(places));
        return Sorted(entries);
    }

    public static IReadOnlyList<StartupEntry> Sorted(IEnumerable<StartupEntry> entries) =>
        entries.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).ThenBy(entry => entry.Place).ToList();

    /// <summary>
    /// Turn off, Turn on or Remove (PR-5.4 to PR-5.6), blocking; the window runs it on a background task. Nothing is
    /// tried for an entry of the whole computer without administrator rights, or one already in the state asked for
    /// (<see cref="StartupChange.Refusal"/>); an entry that is gone, a refusal of Windows and any other failure are
    /// the outcome, and nothing is changed then.
    /// </summary>
    public static StartupResult Apply(StartupPlaces places, StartupEntry entry, StartupAction action)
    {
        if (StartupChange.Refusal(action, entry, places.Administrator) is { } refused)
        {
            return new StartupResult(refused);
        }

        try
        {
            // A Store app's task asks the door once, in its own member, with the value it writes.
            if (entry.Task is { } task)
            {
                return ApplyStore(places, task, action);
            }

            // A start-up entry turned on, off or removed is a change outside the window (ToolDoor).
            ToolDoor.WriteFile(DoorPath(places, entry));
            if (!Exists(places, entry))
            {
                return new StartupResult(StartupOutcome.Gone);
            }

            if (action == StartupAction.Remove)
            {
                Remove(places, entry);
            }
            else
            {
                // The switch Task Manager sets (PR-5.2, PR-5.4): the entry's value under its StartupApproved key.
                var (hive, path) = places.ApprovedKeyOf(entry.Place);
                using var approved = hive.CreateSubKey(path); // Data written, startup-entries: a start-up entry turned off, on or removed.
                approved.SetValue(StartupChange.ApprovedName(entry), StartupChange.ApprovedBytes(action == StartupAction.TurnOn, DateTime.UtcNow), RegistryValueKind.Binary); // Data written, startup-entries: a start-up entry turned off, on or removed.
            }

            return new StartupResult(StartupOutcome.Done);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException)
        {
            return new StartupResult(StartupOutcome.Denied);
        }
        catch (IOException ex)
        {
            return new StartupResult(StartupOutcome.Failed, ex.Message);
        }
    }

    /// <summary>
    /// A Store app's task turned off or on (PR-5.9): the value <c>State</c> of the task's own key, which must be there
    /// already, set to what Task Manager sets, 1 for off and 2 for on. The key is opened, never made; no other value
    /// and no other key is written. What the key holds now is read first (<see cref="StoreTasks.Decide"/>): a key or a
    /// value gone, a policy's state or one axProcess does not know is said and left as it is.
    /// </summary>
    private static StartupResult ApplyStore(StartupPlaces places, StoreTask task, StartupAction action)
    {
        if (!StoreTasks.IsKeyName(task.Family) || !StoreTasks.IsKeyName(task.TaskId))
        {
            return new StartupResult(StartupOutcome.Gone);
        }

        var (hive, path) = places.StoreTaskKeyOf(task);
        const string name = StoreTasks.StateValue;
        // A start-up entry turned on or off is a change outside the window: the door (ToolDoor) is asked once, with the
        // value's own path, the task's key and the value's name.
        ToolDoor.WriteFile(path + @"\" + name);
        using var key = hive.OpenSubKey(path, writable: true);
        var outcome = StoreTasks.Decide(action, key?.GetValue(name));
        if (key is null || outcome is not null)
        {
            return new StartupResult(outcome ?? StartupOutcome.Gone);
        }

        key.SetValue(name, StoreTasks.Written(action), RegistryValueKind.DWord); // Data written, startup-entries: a start-up entry turned off, on or removed.
        return new StartupResult(StartupOutcome.Done);
    }

    /// <summary>What the file door is asked about for a change of the entry (ToolDoor.WriteFile): its file in a Startup folder, or its Run key's path, which is no file of axKit's folders. A Store app's task asks in <see cref="ApplyStore"/>.</summary>
    private static string DoorPath(StartupPlaces places, StartupEntry entry) =>
        StartupPlaces.IsFolder(entry.Place) ? entry.Command : places.RunKeyOf(entry.Place).Path;

    /// <summary>Whether the entry is still where the list found it: the value in its Run key, or the file in its Startup folder and nowhere else.</summary>
    private static bool Exists(StartupPlaces places, StartupEntry entry)
    {
        if (StartupPlaces.IsFolder(entry.Place))
        {
            var folder = Path.GetFullPath(places.FolderOf(entry.Place)).TrimEnd('\\');
            return string.Equals(Path.GetDirectoryName(Path.GetFullPath(entry.Command)), folder, StringComparison.OrdinalIgnoreCase) && File.Exists(entry.Command);
        }

        var (hive, path) = places.RunKeyOf(entry.Place);
        using var key = hive.OpenSubKey(path);
        return key?.GetValue(entry.Name) is string;
    }

    /// <summary>
    /// The entry taken out for good (PR-5.6): the value of its Run key deleted, or the file in its Startup folder
    /// deleted (not to the Recycle Bin: the question says so). Its StartupApproved value goes with it, so that an entry
    /// of the same name made later is not off from its first day; that it could not be deleted is no failure.
    /// </summary>
    private static void Remove(StartupPlaces places, StartupEntry entry)
    {
        ToolDoor.WriteFile(DoorPath(places, entry));
        if (StartupPlaces.IsFolder(entry.Place))
        {
            File.Delete(entry.Command); // Data written, startup-entries: a start-up entry turned off, on or removed.
        }
        else
        {
            var (hive, path) = places.RunKeyOf(entry.Place);
            using var key = hive.OpenSubKey(path, writable: true);
            key?.DeleteValue(entry.Name, throwOnMissingValue: false); // Data written, startup-entries: a start-up entry turned off, on or removed.
        }

        try
        {
            var (hive, path) = places.ApprovedKeyOf(entry.Place);
            using var approved = hive.OpenSubKey(path, writable: true);
            approved?.DeleteValue(StartupChange.ApprovedName(entry), throwOnMissingValue: false); // Data written, startup-entries: a start-up entry turned off, on or removed.
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            // The entry is gone; a switch left behind for it switches nothing.
        }
    }

    private static void ReadKey(List<StartupEntry> entries, StartupPlaces places, StartupPlace place)
    {
        try
        {
            var (hive, path) = places.RunKeyOf(place);
            using var key = hive.OpenSubKey(path);
            if (key is null)
            {
                return;
            }

            var (approvedHive, approvedPath) = places.ApprovedKeyOf(place);
            using var approved = approvedHive.OpenSubKey(approvedPath);
            foreach (var name in key.GetValueNames())
            {
                if (name.Length == 0 || key.GetValue(name) is not string command)
                {
                    continue;
                }

                entries.Add(new StartupEntry(name, command, place, IsEnabled(approved?.GetValue(name) as byte[])));
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // A key the user may not read is left out.
        }
    }

    /// <summary>
    /// The names a Startup folder's files are listed by (PR-5.1), one for each file in the order given: the file's
    /// name without its extension, and with it for every file whose name another file of the folder has too
    /// (<c>sync.lnk</c> and <c>sync.bat</c>), so that no two rows of one folder read alike: were both to read "sync",
    /// the row acted on could not be told from its twin by ear. Pure.
    /// </summary>
    public static IReadOnlyList<string> FolderNames(IReadOnlyList<string> files)
    {
        var shared = files.GroupBy(file => Path.GetFileNameWithoutExtension(file), StringComparer.OrdinalIgnoreCase)
            .Where(same => same.Count() > 1)
            .Select(same => same.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. files.Select(file => shared.Contains(Path.GetFileNameWithoutExtension(file)) ? Path.GetFileName(file) : Path.GetFileNameWithoutExtension(file))];
    }

    private static void ReadFolder(List<StartupEntry> entries, StartupPlaces places, StartupPlace place)
    {
        var folder = places.FolderOf(place);
        if (folder.Length == 0 || !Directory.Exists(folder))
        {
            return;
        }

        try
        {
            var (approvedHive, approvedPath) = places.ApprovedKeyOf(place);
            using var approved = approvedHive.OpenSubKey(approvedPath);
            var files = Directory.GetFiles(folder).Where(file => !Path.GetFileName(file).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)).ToList();
            var names = FolderNames(files);
            for (var i = 0; i < files.Count; i++)
            {
                entries.Add(new StartupEntry(names[i], files[i], place, IsEnabled(approved?.GetValue(Path.GetFileName(files[i])) as byte[])));
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // The place is skipped; the others are listed.
        }
    }
}

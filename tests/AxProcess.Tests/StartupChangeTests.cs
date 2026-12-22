using AxProcess.Core;
using Microsoft.Win32;

namespace AxProcess.Tests;

/// <summary>
/// Turn off, Turn on and Remove in the Startup view (docs/axProcess/SPEC.md PR-5.4 to PR-5.8). The decisions, the bytes
/// and the words are tested from data, without the registry. The registry and the folders are tested on a stand-in of
/// this test's own (<see cref="StartupPlaces.Under"/>): a key under HKEY_CURRENT_USER\Software\AxKit\Tests and a
/// folder under the temporary folder, both deleted at the end. No test here may change a real start-up entry of the
/// computer, not even one of its own making: none names the real places for a change, which
/// <see cref="No_test_names_the_real_places"/> holds to.
/// </summary>
[Trait("Holds", "user-data")]
public sealed class StartupChangeTests : IDisposable
{
    private static readonly StartupEntry UserEntry = new("KeePassXC", "\"C:\\Program Files\\KeePassXC\\KeePassXC.exe\"", StartupPlace.UserRunKey, true);
    private static readonly StartupEntry ComputerEntry = new("Updater", "C:\\Tools\\updater.exe", StartupPlace.MachineRunKey, true);
    private static readonly StartupEntry FolderEntry = new("Morning", "C:\\Startup\\Morning.lnk", StartupPlace.UserFolder, false);

    private readonly string _root = StartupPlaces.StandInParent + @"Tests\Startup-" + Guid.NewGuid().ToString("N");
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "axkit-startup-" + TempFolder.Run + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);
        // The keys above it go too once they are empty, so that nothing of the tests stays in the registry.
        foreach (var parent in new[] { StartupPlaces.StandInParent + "Tests", StartupPlaces.StandInParent.TrimEnd('\\') })
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(parent);
                if (key is not { SubKeyCount: 0, ValueCount: 0 })
                {
                    break;
                }

                Registry.CurrentUser.DeleteSubKey(parent, throwOnMissingSubKey: false);
            }
            catch (InvalidOperationException)
            {
                // Another test's key came meanwhile: the last one to end takes the parent away.
                break;
            }
        }

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // ---- the decisions, the bytes and the words: no registry ----

    [Theory]
    [InlineData(StartupPlace.UserRunKey, false)]
    [InlineData(StartupPlace.UserFolder, false)]
    [InlineData(StartupPlace.MachineRunKey, true)]
    [InlineData(StartupPlace.MachineRunKey32, true)]
    [InlineData(StartupPlace.CommonFolder, true)]
    public void Only_the_entries_of_the_whole_computer_need_administrator_rights(StartupPlace place, bool needs) =>
        Assert.Equal(needs, StartupChange.NeedsAdministrator(place));

    [Fact]
    public void The_switch_is_Task_Managers_twelve_bytes()
    {
        Assert.Equal(new byte[] { 0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, StartupChange.ApprovedBytes(on: true, DateTime.UtcNow));

        var when = new DateTime(2026, 11, 14, 9, 30, 0, DateTimeKind.Utc);
        var off = StartupChange.ApprovedBytes(on: false, when);
        Assert.Equal(12, off.Length);
        Assert.Equal(new byte[] { 0x03, 0, 0, 0 }, off[..4]);
        Assert.Equal(when.ToFileTimeUtc(), BitConverter.ToInt64(off, 4));

        // What is written reads back as the list reads it (PR-5.2).
        Assert.False(StartupList.IsEnabled(off));
        Assert.True(StartupList.IsEnabled(StartupChange.ApprovedBytes(on: true, when)));
    }

    [Fact]
    public void The_switch_is_named_after_the_value_or_the_file()
    {
        Assert.Equal("KeePassXC", StartupChange.ApprovedName(UserEntry));
        Assert.Equal("Morning.lnk", StartupChange.ApprovedName(FolderEntry));
    }

    [Fact]
    public void What_is_refused_before_anything_is_tried()
    {
        // The user's own entries: only what is already so.
        Assert.Null(StartupChange.Refusal(StartupAction.TurnOff, UserEntry, administrator: false));
        Assert.Equal(StartupOutcome.Already, StartupChange.Refusal(StartupAction.TurnOn, UserEntry, administrator: false));
        Assert.Equal(StartupOutcome.Already, StartupChange.Refusal(StartupAction.TurnOff, FolderEntry, administrator: false));
        Assert.Null(StartupChange.Refusal(StartupAction.TurnOn, FolderEntry, administrator: false));
        Assert.Null(StartupChange.Refusal(StartupAction.Remove, UserEntry, administrator: false));

        // The whole computer's: every change, unless the process has administrator rights.
        foreach (var action in Enum.GetValues<StartupAction>())
        {
            Assert.Equal(StartupOutcome.NeedsAdministrator, StartupChange.Refusal(action, ComputerEntry, administrator: false));
        }

        Assert.Null(StartupChange.Refusal(StartupAction.TurnOff, ComputerEntry, administrator: true));
        Assert.Null(StartupChange.Refusal(StartupAction.Remove, ComputerEntry, administrator: true));
        Assert.Equal(StartupOutcome.Already, StartupChange.Refusal(StartupAction.TurnOn, ComputerEntry, administrator: true));
    }

    [Fact]
    public void Every_outcome_has_its_one_sentence()
    {
        static string Said(StartupAction action, StartupEntry entry, StartupOutcome outcome, string? error = null) =>
            StartupChange.Said(action, entry, new StartupResult(outcome, error));

        Assert.Equal("KeePassXC turned off: it no longer starts with Windows", Said(StartupAction.TurnOff, UserEntry, StartupOutcome.Done));
        Assert.Equal("KeePassXC turned on: it starts with Windows again", Said(StartupAction.TurnOn, UserEntry, StartupOutcome.Done));
        Assert.Equal("KeePassXC removed from the programs that start with Windows", Said(StartupAction.Remove, UserEntry, StartupOutcome.Done));
        Assert.Equal("KeePassXC is already turned off", Said(StartupAction.TurnOff, UserEntry, StartupOutcome.Already));
        Assert.Equal("KeePassXC is already turned on", Said(StartupAction.TurnOn, UserEntry, StartupOutcome.Already));
        Assert.Equal(
            "Updater is set for every user of this computer: turning it off needs administrator rights. Use Task Manager's Startup apps tab, or Settings, Apps, Startup",
            Said(StartupAction.TurnOff, ComputerEntry, StartupOutcome.NeedsAdministrator));
        Assert.Equal(
            "Updater is set for every user of this computer: turning it on needs administrator rights. Use Task Manager's Startup apps tab, or Settings, Apps, Startup",
            Said(StartupAction.TurnOn, ComputerEntry, StartupOutcome.NeedsAdministrator));
        Assert.Equal(
            "Updater is set for every user of this computer: removing it needs administrator rights. Task Manager's Startup apps tab, or Settings, Apps, Startup, turns it off",
            Said(StartupAction.Remove, ComputerEntry, StartupOutcome.NeedsAdministrator));
        Assert.Equal("KeePassXC is no longer among the programs that start with Windows. Nothing changed", Said(StartupAction.TurnOff, UserEntry, StartupOutcome.Gone));
        Assert.Equal("Could not turn off KeePassXC: access is denied. Nothing changed", Said(StartupAction.TurnOff, UserEntry, StartupOutcome.Denied));
        Assert.Equal("Could not turn on KeePassXC: access is denied. Nothing changed", Said(StartupAction.TurnOn, UserEntry, StartupOutcome.Denied));
        Assert.Equal("Could not remove KeePassXC: the disk is gone", Said(StartupAction.Remove, UserEntry, StartupOutcome.Failed, "the disk is gone"));
    }

    [Fact]
    public void The_question_before_a_removal_names_the_entry_its_command_and_its_place()
    {
        Assert.Equal("Remove KeePassXC from the programs that start with Windows?", StartupChange.RemoveQuestion(UserEntry));
        Assert.Equal(
            "Command \"C:\\Program Files\\KeePassXC\\KeePassXC.exe\"\n"
            + "Set in current user's Run key\n"
            + "The entry is deleted from the Run key for good. The program itself stays on the computer.\n"
            + "Turn off is the gentler way: it keeps the entry, and Turn on brings it back.",
            StartupChange.RemoveText(UserEntry));
        Assert.Contains("The file in the Startup folder is deleted for good, not sent to the Recycle Bin.", StartupChange.RemoveText(FolderEntry));
        Assert.Contains("Set in your Startup folder", StartupChange.RemoveText(FolderEntry));
    }

    // ---- the places: Windows' own, or a stand-in (PR-5.8) ----

    [Fact]
    public void A_test_runs_places_are_its_own_key_and_folder()
    {
        var places = StartupPlaces.For("0123456789AB", @"C:\run\home");
        Assert.Equal(@"Software\AxKit\Runs\0123456789AB\Startup", places.Root);
        Assert.Equal(@"C:\run\home\AxKit\startup\yours", places.UserFolder);
        Assert.Equal(@"C:\run\home\AxKit\startup\everyone", places.CommonFolder);
        Assert.False(places.Administrator);

        // Every key of a stand-in is the user's, under the stand-in's root: never a key Windows starts anything from.
        foreach (var place in Enum.GetValues<StartupPlace>())
        {
            foreach (var (hive, path) in new[] { places.RunKeyOf(place), places.ApprovedKeyOf(place) })
            {
                Assert.Equal("HKEY_CURRENT_USER", hive.Name);
                Assert.StartsWith(@"Software\AxKit\Runs\0123456789AB\Startup\", path);
            }
        }

        Assert.Equal(@"Software\AxKit\Runs\0123456789AB\Startup\User\Software\Microsoft\Windows\CurrentVersion\Run", places.RunKeyOf(StartupPlace.UserRunKey).Path);
        Assert.Equal(@"Software\AxKit\Runs\0123456789AB\Startup\Computer\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", places.RunKeyOf(StartupPlace.MachineRunKey32).Path);
    }

    [Fact]
    public void Windows_own_places_are_the_keys_Task_Manager_uses()
    {
        // A stand-in's keys are Windows' own key paths below its User (the user's hive) and its Computer (the
        // computer's), so the paths of the real places are read off a stand-in: no test asks for the real places.
        var places = StartupPlaces.For("0123456789AB", @"C:\run\home");
        const string root = @"Software\AxKit\Runs\0123456789AB\Startup\";
        Assert.Equal(("User", @"Software\Microsoft\Windows\CurrentVersion\Run"), Below(places.RunKeyOf(StartupPlace.UserRunKey)));
        Assert.Equal(("Computer", @"Software\Microsoft\Windows\CurrentVersion\Run"), Below(places.RunKeyOf(StartupPlace.MachineRunKey)));
        Assert.Equal(("Computer", @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"), Below(places.RunKeyOf(StartupPlace.MachineRunKey32)));
        Assert.Equal(("User", @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"), Below(places.ApprovedKeyOf(StartupPlace.UserRunKey)));
        Assert.Equal(("Computer", @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"), Below(places.ApprovedKeyOf(StartupPlace.MachineRunKey)));
        Assert.Equal(("Computer", @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32"), Below(places.ApprovedKeyOf(StartupPlace.MachineRunKey32)));
        Assert.Equal(("User", @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder"), Below(places.ApprovedKeyOf(StartupPlace.UserFolder)));
        Assert.Equal(("Computer", @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder"), Below(places.ApprovedKeyOf(StartupPlace.CommonFolder)));
        Assert.Equal(("User", @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData"), Below(places.RunKeyOf(StartupPlace.StoreApp)));

        static (string, string) Below((RegistryKey Hive, string Path) key)
        {
            Assert.StartsWith(root, key.Path, StringComparison.Ordinal);
            var rest = key.Path[root.Length..];
            var slash = rest.IndexOf('\\');
            return (rest[..slash], rest[(slash + 1)..]);
        }
    }

    [Theory]
    [InlineData(@"Software\Microsoft\Windows\CurrentVersion")]
    [InlineData(@"Software\AxKit\")]
    [InlineData(@"Software\AxKit\..\Microsoft")]
    [InlineData("")]
    public void A_stand_in_outside_axKits_own_key_is_refused(string root) =>
        Assert.Throws<ArgumentException>(() => StartupPlaces.Under(root, Path.GetTempPath()));

    // ---- the registry and the folders, on this test's stand-in ----

    private StartupPlaces Places => StartupPlaces.Under(_root, _folder);

    /// <summary>A value in the stand-in's Run key of a place.</summary>
    private void SeedValue(StartupPlace place, string name, string command)
    {
        var (hive, path) = Places.RunKeyOf(place);
        using var key = hive.CreateSubKey(path);
        key.SetValue(name, command);
    }

    private byte[]? ApprovedValue(StartupPlace place, string name)
    {
        var (hive, path) = Places.ApprovedKeyOf(place);
        using var key = hive.OpenSubKey(path);
        return key?.GetValue(name) as byte[];
    }

    private StartupEntry Entry(string name) => StartupList.Read(Places).Single(entry => entry.Name == name);

    [Fact]
    public void An_entry_of_the_users_Run_key_is_turned_off_and_on_again()
    {
        SeedValue(StartupPlace.UserRunKey, "Alpha", "C:\\Tools\\alpha.exe");
        SeedValue(StartupPlace.UserRunKey, "Beta", "C:\\Tools\\beta.exe");
        Assert.Equal(["Alpha, enabled, current user's Run key", "Beta, enabled, current user's Run key"], StartupList.Read(Places).Select(entry => entry.Label));

        Assert.Equal(StartupOutcome.Done, StartupList.Apply(Places, Entry("Alpha"), StartupAction.TurnOff).Outcome);
        Assert.Equal("Alpha, disabled, current user's Run key", Entry("Alpha").Label);
        Assert.Equal(0x03, ApprovedValue(StartupPlace.UserRunKey, "Alpha")![0]);
        Assert.True(Entry("Beta").Enabled);

        // The list's own record says it is off already: nothing is written a second time.
        Assert.Equal(StartupOutcome.Already, StartupList.Apply(Places, Entry("Alpha"), StartupAction.TurnOff).Outcome);

        Assert.Equal(StartupOutcome.Done, StartupList.Apply(Places, Entry("Alpha"), StartupAction.TurnOn).Outcome);
        Assert.True(Entry("Alpha").Enabled);
        Assert.Equal(new byte[] { 0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, ApprovedValue(StartupPlace.UserRunKey, "Alpha"));

        // Turning off and on deleted nothing: the command is as it was.
        Assert.Equal("C:\\Tools\\alpha.exe", Entry("Alpha").Command);
    }

    [Fact]
    public void A_removed_entry_is_gone_with_its_switch_and_the_others_stay()
    {
        SeedValue(StartupPlace.UserRunKey, "Alpha", "C:\\Tools\\alpha.exe");
        SeedValue(StartupPlace.UserRunKey, "Beta", "C:\\Tools\\beta.exe");
        StartupList.Apply(Places, Entry("Alpha"), StartupAction.TurnOff);
        var alpha = Entry("Alpha");

        Assert.Equal(StartupOutcome.Done, StartupList.Apply(Places, alpha, StartupAction.Remove).Outcome);
        Assert.Equal(["Beta"], StartupList.Read(Places).Select(entry => entry.Name));
        Assert.Null(ApprovedValue(StartupPlace.UserRunKey, "Alpha"));

        // Asked again for the entry that is gone: said as such, nothing changed.
        Assert.Equal(StartupOutcome.Gone, StartupList.Apply(Places, alpha, StartupAction.Remove).Outcome);
        Assert.Equal(StartupOutcome.Gone, StartupList.Apply(Places, alpha, StartupAction.TurnOn).Outcome);
        Assert.Null(ApprovedValue(StartupPlace.UserRunKey, "Alpha"));
        Assert.Equal(["Beta"], StartupList.Read(Places).Select(entry => entry.Name));
    }

    [Fact]
    public void A_file_of_the_users_Startup_folder_is_turned_off_on_and_removed()
    {
        Directory.CreateDirectory(Places.UserFolder);
        var file = Path.Combine(Places.UserFolder, "Morning.lnk");
        File.WriteAllText(file, "a stand-in for a shortcut");
        Assert.Equal("Morning, enabled, your Startup folder", Entry("Morning").Label);

        Assert.Equal(StartupOutcome.Done, StartupList.Apply(Places, Entry("Morning"), StartupAction.TurnOff).Outcome);
        Assert.Equal("Morning, disabled, your Startup folder", Entry("Morning").Label);
        Assert.Equal(0x03, ApprovedValue(StartupPlace.UserFolder, "Morning.lnk")![0]);
        Assert.True(File.Exists(file));

        Assert.Equal(StartupOutcome.Done, StartupList.Apply(Places, Entry("Morning"), StartupAction.TurnOn).Outcome);
        Assert.True(Entry("Morning").Enabled);

        Assert.Equal(StartupOutcome.Done, StartupList.Apply(Places, Entry("Morning"), StartupAction.Remove).Outcome);
        Assert.False(File.Exists(file));
        Assert.Empty(StartupList.Read(Places));
        Assert.Null(ApprovedValue(StartupPlace.UserFolder, "Morning.lnk"));
    }

    /// <summary>
    /// Two files of one Startup folder with one name and different extensions are two rows: were both given the key
    /// of the name without its extension, the view could not tell which of them was selected.
    /// </summary>
    [Fact]
    public void Two_files_of_one_name_and_different_extensions_have_keys_of_their_own()
    {
        Directory.CreateDirectory(Places.UserFolder);
        File.WriteAllText(Path.Combine(Places.UserFolder, "sync.lnk"), "a stand-in for a shortcut");
        File.WriteAllText(Path.Combine(Places.UserFolder, "sync.bat"), "rem a stand-in for a script");
        SeedValue(StartupPlace.UserRunKey, "sync", "C:\\Tools\\sync.exe");

        var entries = StartupList.Read(Places);
        Assert.Equal(3, entries.Count);
        Assert.Equal(3, entries.Select(entry => entry.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(["UserFolder:sync.bat", "UserFolder:sync.lnk", "UserRunKey:sync"], entries.Select(entry => entry.Key).Order(StringComparer.Ordinal));

        // The two files read with their extensions, since they share a name in one folder, so that the rows can be
        // told apart by ear (otherwise all three would read "sync"); the Run key's value is its name alone.
        Assert.Equal(
            ["sync, enabled, current user's Run key", "sync.bat, enabled, your Startup folder", "sync.lnk, enabled, your Startup folder"],
            entries.Select(entry => entry.Label).Order(StringComparer.Ordinal));
        // What is removed and what is switched are still the file and its own switch.
        var script = entries.Single(entry => entry.Name == "sync.bat");
        Assert.Equal("sync.bat", StartupChange.ApprovedName(script));
        Assert.Equal(StartupOutcome.Done, StartupList.Apply(Places, script, StartupAction.Remove).Outcome);
        Assert.False(File.Exists(Path.Combine(Places.UserFolder, "sync.bat")));
        Assert.True(File.Exists(Path.Combine(Places.UserFolder, "sync.lnk")));
        // Alone again, the other file reads by its name without the extension.
        Assert.Contains(StartupList.Read(Places), entry => entry.Label == "sync, enabled, your Startup folder");
    }

    [Fact]
    public void A_folders_files_are_named_without_the_extension_unless_two_share_the_name()
    {
        Assert.Equal(
            ["Backup", "sync.lnk", "SYNC.bat", "notes.v2"],
            StartupList.FolderNames([@"C:\s\Backup.lnk", @"C:\s\sync.lnk", @"C:\s\SYNC.bat", @"C:\s\notes.v2.cmd"]));
        Assert.Empty(StartupList.FolderNames([]));
    }

    /// <summary>End process tree on a process that started this window is refused with its own words (PR-3.3).</summary>
    [Fact]
    public void A_tree_that_holds_the_asking_process_is_known_by_walking_the_parents()
    {
        // 40 started 30, which started 20, which started 10; 50 is nobody's.
        var parents = new Dictionary<int, int> { [10] = 20, [20] = 30, [30] = 40 };
        int? Parent(int id) => parents.TryGetValue(id, out var parent) ? parent : null;
        // Each started a minute before the one it started: 40 first, 10 last.
        var noon = new DateTime(2026, 11, 27, 12, 0, 0);
        DateTime? Started(int id) => noon.AddMinutes(-id);
        Assert.True(ProcessEnd.StartedBy(10, 20, Parent, Started));
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, Started));
        Assert.False(ProcessEnd.StartedBy(10, 50, Parent, Started));
        Assert.False(ProcessEnd.StartedBy(30, 10, Parent, Started));
        // A process is not started by itself.
        Assert.False(ProcessEnd.StartedBy(10, 10, Parent, Started));
        // Ids Windows gave out again can run in a circle: the walk ends.
        var circle = new Dictionary<int, int> { [1] = 2, [2] = 3, [3] = 1 };
        Assert.False(ProcessEnd.StartedBy(1, 9, id => circle[id], _ => null));
        Assert.True(ProcessEnd.StartedBy(1, 3, id => circle[id], _ => null));

        // The process that started 20 has ended, and its id, 30, is another process's now, started after 20. That
        // one started nothing here, and neither did what started it: the walk ends.
        DateTime? Reused(int id) => id == 30 ? noon.AddMinutes(5) : Started(id);
        Assert.True(ProcessEnd.StartedBy(10, 20, Parent, Reused));
        Assert.False(ProcessEnd.StartedBy(10, 30, Parent, Reused));
        Assert.False(ProcessEnd.StartedBy(10, 40, Parent, Reused));
        // Where Windows gives no time the id counts, the careful way: the tree is not ended.
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, _ => null));
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, id => id == 30 ? null : Started(id)));

        // The start times are on the wall clock, which can be set back a little between two starts. A parent that
        // reads younger than its child by a few seconds is still its parent: in doubt the refusal stands. More than
        // the doubt, and it is another process under an old id.
        DateTime? Corrected(int id) => id == 30 ? Started(20) + TimeSpan.FromSeconds(3) : Started(id);
        Assert.True(ProcessEnd.StartedBy(10, 40, Parent, Corrected));
        DateTime? FarOff(int id) => id == 30 ? Started(20) + ProcessEnd.ClockDoubt + TimeSpan.FromSeconds(1) : Started(id);
        Assert.False(ProcessEnd.StartedBy(10, 40, Parent, FarOff));

        Assert.Equal("explorer started this window, so ending it with the processes it started would end axProcess too. End process ends explorer alone", ProcessEnd.HoldsThisWindow("explorer"));
        Assert.Equal("Not every process setup started could be ended: 2 could not, Access is denied", ProcessEnd.NotAllEnded("setup", ["Access is denied.", "Access is denied."]));
        Assert.Equal("Not every process setup started could be ended", ProcessEnd.NotAllEnded("setup", []));
    }

    [Fact]
    public void A_file_outside_the_Startup_folder_is_never_deleted()
    {
        Directory.CreateDirectory(Places.UserFolder);
        var elsewhere = Path.Combine(_folder, "Keep.lnk");
        File.WriteAllText(elsewhere, "not in the Startup folder");

        // An entry whose file is not in its place's folder is not that place's entry: gone, and the file stays.
        var entry = new StartupEntry("Keep", elsewhere, StartupPlace.UserFolder, true);
        Assert.Equal(StartupOutcome.Gone, StartupList.Apply(Places, entry, StartupAction.Remove).Outcome);
        Assert.True(File.Exists(elsewhere));
    }

    [Fact]
    public void An_entry_of_the_whole_computer_is_refused_and_left_as_it_was()
    {
        SeedValue(StartupPlace.MachineRunKey, "Updater", "C:\\Tools\\updater.exe");
        SeedValue(StartupPlace.MachineRunKey32, "Old", "C:\\Tools\\old.exe");
        Directory.CreateDirectory(Places.CommonFolder);
        var file = Path.Combine(Places.CommonFolder, "Everyone.lnk");
        File.WriteAllText(file, "a stand-in for a shortcut");

        foreach (var name in new[] { "Updater", "Old", "Everyone" })
        {
            foreach (var action in Enum.GetValues<StartupAction>())
            {
                Assert.Equal(StartupOutcome.NeedsAdministrator, StartupList.Apply(Places, Entry(name), action).Outcome);
            }
        }

        Assert.Equal(
            ["Everyone, enabled, all users' Startup folder", "Old, enabled, computer's Run key (32-bit)", "Updater, enabled, computer's Run key"],
            StartupList.Read(Places).Select(entry => entry.Label));
        Assert.Null(ApprovedValue(StartupPlace.MachineRunKey, "Updater"));
        Assert.True(File.Exists(file));
    }

    // ---- the safety rule itself ----

    /// <summary>
    /// The ways to the real places are the property the window uses, <c>Current</c> of the places, and <c>For</c>
    /// without a run's mark (PR-5.8). No test source names either, so no test can hand the real places to
    /// <see cref="StartupList.Apply"/>; the one read of the real list (<c>ServiceAndStartupTests</c>) takes no places
    /// and changes nothing.
    /// </summary>
    [Fact]
    public void No_test_names_the_real_places()
    {
        var folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "AxKit.sln")))
        {
            folder = Path.GetDirectoryName(folder);
        }

        Assert.NotNull(folder);
        string[] forbidden = ["StartupPlaces." + "Current", "StartupPlaces." + "For(null,", "StartupPlaces." + "For(string.Empty,", "StartupPlaces." + "For(\"\","];
        var files = Directory.GetFiles(Path.Combine(folder, "tests", "AxProcess.Tests"), "*.cs", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(files);
        Assert.All(files, file =>
        {
            var text = File.ReadAllText(file).Replace(" ", string.Empty, StringComparison.Ordinal);
            Assert.All(forbidden, words => Assert.False(text.Contains(words, StringComparison.Ordinal), $"{Path.GetFileName(file)} names the real startup places"));
        });

        // And every Apply in the tests is given this test's stand-in.
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var apply = "StartupList." + "Apply(";
            for (var at = text.IndexOf(apply, StringComparison.Ordinal); at >= 0; at = text.IndexOf(apply, at + 1, StringComparison.Ordinal))
            {
                Assert.True(text.AsSpan(at + apply.Length).StartsWith("Places,"), $"{Path.GetFileName(file)}: an Apply that is not given the test's own places");
            }
        }
    }
}

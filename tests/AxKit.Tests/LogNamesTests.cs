using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// What a line of the log holds of a file, a folder, a program and a starting line (docs/axKit/SPEC.md AX-5.1a;
/// <see cref="LogNames"/>): its kind and its name's length in a normal log, the full name while Options, Developer,
/// Detailed log is on, and a starting line never beyond its program's name, whatever the switch. A collection that runs
/// alone: one test turns the switch of this process, which every other test's log line would follow meanwhile.
/// </summary>
[Collection(nameof(LogSwitch))]
public sealed class LogNamesTests
{
    [Fact]
    public void A_path_in_axKits_own_folders_keeps_its_name_since_the_names_are_axKits()
    {
        Assert.Equal("axKit's settings folder, axTask.json", LogNames.File(Path.Combine(AppPaths.SettingsFolder, "axTask.json"), detailed: false));
        Assert.Equal(@"axKit's local folder, logs\axTask.log", LogNames.File(Path.Combine(AppPaths.LogsFolder, "axTask.log"), detailed: false));
        Assert.Equal("axKit's settings folder", LogNames.Folder(AppPaths.SettingsFolder + @"\", detailed: false));
        Assert.Equal("axKit's program folder, AxKit.exe", LogNames.File(AppPaths.InstalledExe, detailed: false));
        // A folder whose name only starts like one of them is no part of it.
        Assert.Equal("a .json file, its name 9 characters", LogNames.File(AppPaths.SettingsFolder + @"-old\plan.json", detailed: false));
        // In a line too, through the net.
        Assert.Equal("Settings could not be saved: axKit's settings folder, axTask.json", LogNames.WithoutPaths("Settings could not be saved: " + Path.Combine(AppPaths.SettingsFolder, "axTask.json"), detailed: false));
        Assert.Equal(Path.Combine(AppPaths.SettingsFolder, "axTask.json"), LogNames.File(Path.Combine(AppPaths.SettingsFolder, "axTask.json"), detailed: true));
    }

    /// <summary>
    /// Deeper in axKit's folders a name can be the user's: a recording saved under a name typed, a report named after
    /// its title, a sound put in <c>sounds</c>; the first folder stays, the last part goes as its kind and length.
    /// </summary>
    [Fact]
    public void A_name_the_user_chose_inside_axKits_folders_is_written_as_its_kind_and_length()
    {
        Assert.Equal("axKit's local folder, recordings, a .vt file, its name 14 characters", LogNames.File(Path.Combine(AppPaths.RecordingsFolder, "budget talk.vt"), detailed: false));
        Assert.Equal("axKit's settings folder, reports, a .md file, its name 13 characters", LogNames.File(Path.Combine(AppPaths.ReportsFolder, "Slow start.md"), detailed: false));
        Assert.Equal("axKit's settings folder, sounds, a .wav file, its name 13 characters", LogNames.File(Path.Combine(AppPaths.SoundsFolder, "door bell.wav"), detailed: false));
        Assert.Equal("axKit's settings folder, reports, a folder, its name 4 characters", LogNames.Folder(Path.Combine(AppPaths.ReportsFolder, "2026", "mine"), detailed: false));
        Assert.Equal("axKit's local folder, recordings", LogNames.Folder(AppPaths.RecordingsFolder, detailed: false));
        // In a line, quoted as an exception writes it.
        Assert.Equal("Could not write 'axKit's local folder, recordings, a .vt file, its name 14 characters'.", LogNames.WithoutPaths("Could not write '" + Path.Combine(AppPaths.RecordingsFolder, "budget talk.vt") + "'.", detailed: false));
    }

    /// <summary>.NET's single quotes around a path with an apostrophe in it: the quote followed by a letter is the path's.</summary>
    [Fact]
    public void A_single_quoted_path_with_an_apostrophe_goes_whole()
    {
        Assert.Equal("Could not find file 'a .md file, its name 7 characters'.", LogNames.WithoutPaths(@"Could not find file 'C:\work\John's notes\plan.md'.", detailed: false));
        Assert.Equal("'a .md file, its name 4 characters' and 'a .md file, its name 4 characters'", LogNames.WithoutPaths(@"'C:\a\x.md' and 'D:\b\y.md'", detailed: false));
    }

    [Fact]
    public void A_profile_folder_and_Program_Files_with_spaces_leave_no_word_behind()
    {
        // Written in two parts, so that the privacy scan of the repository finds no account path in this file.
        var profile = @"C:\" + @"Users\First Last";
        string[] programs = [@"C:\Program Files", @"C:\Program Files (x86)"];
        Assert.Equal("Saved a .md file, its name 7 characters, 3 lines",
            LogNames.WithoutPaths("Saved " + profile + @"\Documents\plan.md, 3 lines", detailed: false, profile, programs));
        Assert.Equal("Started a .exe file, its name 8 characters in a file, its name 4 characters",
            LogNames.WithoutPaths(@"Started C:\Program Files\nodejs\node.exe in C:\work", detailed: false, profile, programs));
        Assert.Equal("a .exe file, its name 7 characters is missing",
            LogNames.WithoutPaths(@"C:\Program Files (x86)\Tools\old.exe is missing", detailed: false, profile, programs));
        // The profile folder in another case and with forward slashes, as Git Bash names it.
        Assert.Equal("a .txt file, its name 5 characters",
            LogNames.WithoutPaths("c:/" + "users/first last/a.txt", detailed: false, profile, programs));
        Assert.DoesNotContain("Last", LogNames.WithoutPaths("Opened " + profile + @"\x.md and " + profile + @"\y.md", detailed: false, profile, programs), StringComparison.Ordinal);
    }

    [Fact]
    public void A_long_path_and_the_other_quote_inside_a_quoted_path_go_whole()
    {
        string[] none = [];
        Assert.Equal("Could not find a .md file, its name 7 characters.",
            LogNames.WithoutPaths(@"Could not find \\?\C:\work\deep\plan.md.", detailed: false, null, none));
        Assert.Equal("a .txt file, its name 5 characters is gone",
            LogNames.WithoutPaths(@"\\?\UNC\server\share\a.txt is gone", detailed: false, null, none));
        Assert.Equal("Could not find file \"a .md file, its name 9 characters\".",
            LogNames.WithoutPaths("Could not find file \"C:\\work\\it's mine\\plan's.md\".", detailed: false, null, none));
        Assert.Equal("Access to 'a .md file, its name 7 characters' is denied.",
            LogNames.WithoutPaths("Access to 'C:\\work\\the \"best\" one\\plan.md' is denied.", detailed: false, null, none));
    }

    [Fact]
    public void A_stack_frame_keeps_the_name_of_axKits_own_source_file()
    {
        string[] none = [];
        Assert.Equal(@"   at AxKit.Core.Log.Info() in src\AxKit.Core\Log.cs:line 42",
            LogNames.WithoutPaths(@"   at AxKit.Core.Log.Info() in D:\a\AxKit\AxKit\src\AxKit.Core\Log.cs:line 42", detailed: false, null, none));
        // A file of the user's that is no stack frame, or no file of axKit's source, is written as any other.
        Assert.Equal("Opened a .cs file, its name 6 characters", LogNames.WithoutPaths(@"Opened D:\work\src\AxKit.Core\Log.cs", detailed: false, null, none));
        Assert.Equal("in a .cs file, its name 7 characters:line 3", LogNames.WithoutPaths(@"in D:\work\src\mine\Main.cs:line 3", detailed: false, null, none));
    }

    [Fact]
    public void A_file_is_its_kind_and_its_names_length_unless_the_log_is_detailed()
    {
        Assert.Equal("a .md file, its name 8 characters", LogNames.File(@"C:\work\notes.md", detailed: false));
        Assert.Equal("a .md file, its name 8 characters", LogNames.File(@"C:\WORK\NOTES.MD", detailed: false));
        Assert.Equal("a file, its name 8 characters", LogNames.File(@"D:\work\Makefile", detailed: false));
        Assert.Equal("a .json file, its name 11 characters", LogNames.File("C:/work/plan 1.json", detailed: false));
        Assert.Equal("no file", LogNames.File(null, detailed: false));
        Assert.Equal("no file", LogNames.File("  ", detailed: true));
        Assert.Equal(@"C:\work\notes.md", LogNames.File(@"C:\work\notes.md", detailed: true));
    }

    [Fact]
    public void A_folder_and_a_program_are_written_the_same_way()
    {
        Assert.Equal("a folder, its name 8 characters", LogNames.Folder(@"C:\work\journals\", detailed: false));
        Assert.Equal("a drive's top folder", LogNames.Folder(@"C:\", detailed: false));
        Assert.Equal(@"C:\work\journals", LogNames.Folder(@"C:\work\journals", detailed: true));

        // A process's name, as Windows gives it, and a program's path.
        Assert.Equal("a program, its name 7 characters", LogNames.Program("notepad", detailed: false));
        Assert.Equal("a .exe program, its name 8 characters", LogNames.Program(@"C:\Tools\pwsh.exe", detailed: false));
        Assert.Equal("notepad", LogNames.Program("notepad", detailed: true));
        Assert.Equal("no program", LogNames.Program(string.Empty, detailed: true));
    }

    [Fact]
    public void A_starting_line_is_never_logged_beyond_its_programs_name_whatever_the_switch()
    {
        const string token = "planted-token-0000";
        var lines = new[]
        {
            $"node server.js --token {token}",
            $"\"C:\\Program Files\\Tools\\node.exe\" server.js --api-key={token}",
            $"C:\\Tools\\node.exe {token}",
        };
        foreach (var line in lines)
        {
            foreach (var detailed in new[] { false, true })
            {
                var logged = LogNames.StartLine(line, detailed);
                Assert.DoesNotContain(token, logged, StringComparison.Ordinal);
                Assert.DoesNotContain("server.js", logged, StringComparison.Ordinal);
                Assert.DoesNotContain(@"C:\", logged, StringComparison.Ordinal);
            }
        }

        Assert.Equal("node", LogNames.StartLine(lines[0], detailed: true));
        Assert.Equal("node.exe", LogNames.StartLine(lines[1], detailed: true));
        Assert.Equal("a program, its name 4 characters", LogNames.StartLine(lines[0], detailed: false));
        Assert.Equal("a .exe program, its name 8 characters", LogNames.StartLine(lines[1], detailed: false));
        Assert.Equal("no program", LogNames.StartLine("   ", detailed: true));
    }

    [Fact]
    public void A_full_path_left_in_a_line_is_written_as_its_kind_and_length_and_the_rest_of_the_line_stays()
    {
        // .NET's own words, a path with spaces in quotes: taken whole.
        Assert.Equal("Could not find file 'a .md file, its name 7 characters'.",
            LogNames.WithoutPaths(@"Could not find file 'C:\work\my notes\plan.md'.", detailed: false));
        Assert.Equal("Access to the path \"a .txt file, its name 5 characters\" is denied.",
            LogNames.WithoutPaths("Access to the path \"\\\\server\\share\\a.txt\" is denied.", detailed: false));
        // Without quotes, to the first space; a sentence's comma after it stays the sentence's.
        Assert.Equal("Saved a .md file, its name 8 characters, 3 lines",
            LogNames.WithoutPaths(@"Saved C:\work\notes.md, 3 lines", detailed: false));
        // A path found in a line is written as a file's: the line cannot say whether it is a folder.
        Assert.Equal("Moved a file, its name 3 characters into a file, its name 3 characters",
            LogNames.WithoutPaths("Moved C:/old/one into D:\\new\\two", detailed: false));
        // An address and a line with no path are left alone.
        Assert.Equal("Update available: https://github.com/a/b/releases", LogNames.WithoutPaths("Update available: https://github.com/a/b/releases", detailed: false));
        Assert.Equal("axTask.json: 2 keys skipped", LogNames.WithoutPaths("axTask.json: 2 keys skipped", detailed: false));

        Assert.Equal(@"Saved C:\work\notes.md, 3 lines", LogNames.WithoutPaths(@"Saved C:\work\notes.md, 3 lines", detailed: true));
    }

    [Fact]
    public void Detailed_log_is_off_at_first_and_follows_the_bundles_file_as_it_changes()
    {
        Assert.False(new BundleSettings().DetailedLog);
        Assert.Equal("detailedLog", BundleSettings.DetailedLogMember);
        Assert.False(SettingsFile.Parse<BundleSettings>("{ \"checkForUpdates\": true }").DetailedLog);
        // A test process reads a file no test writes, never the user's own.
        Assert.Equal(TestLog.SettingsPath, LogNames.SettingsPath);

        using var temp = new TempFolder("axkit-lognames");
        var path = Path.Combine(temp.Path, "bundle.json");
        try
        {
            LogNames.SettingsPath = path;
            Assert.False(LogNames.Detailed);

            Assert.True(BundleSettings.Change(path, () => [], settings => settings.DetailedLog = true));
            Assert.Contains($"\"{BundleSettings.DetailedLogMember}\": true", File.ReadAllText(path), StringComparison.Ordinal);
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc));
            Assert.True(LogNames.Detailed);
            Assert.Equal(@"C:\work\notes.md", LogNames.File(@"C:\work\notes.md"));

            Assert.True(BundleSettings.Change(path, () => [], settings => settings.DetailedLog = false));
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 12, 25, 10, 0, 1, DateTimeKind.Utc));
            Assert.False(LogNames.Detailed);
            Assert.Equal("a .md file, its name 8 characters", LogNames.File(@"C:\work\notes.md"));

            // A file that does not read leaves the switch off.
            File.WriteAllText(path, "not json");
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 12, 25, 10, 0, 2, DateTimeKind.Utc));
            Assert.False(LogNames.Detailed);
        }
        finally
        {
            LogNames.SettingsPath = TestLog.SettingsPath;
        }
    }

    [Fact]
    public void The_log_writes_a_path_in_a_line_as_its_kind_and_length()
    {
        var marker = Guid.NewGuid().ToString("N");
        Log.Info($"LogNamesTests {marker}: opened C:\\work\\{marker}.md");
        var line = Log.Tail(500).Split("\r\n").Last(text => text.Contains(marker + ":", StringComparison.Ordinal));
        Assert.EndsWith($"LogNamesTests {marker}: opened a .md file, its name 35 characters", line, StringComparison.Ordinal);
    }
}

/// <summary>Tests that turn the log's switch of this process (<see cref="LogNames.SettingsPath"/>): run alone, after the others.</summary>
[CollectionDefinition(nameof(LogSwitch), DisableParallelization = true)]
public sealed class LogSwitch;

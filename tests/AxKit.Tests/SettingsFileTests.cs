using System.Text.Json;
using AxKit.Core;

namespace AxKit.Tests;

public enum SampleKind
{
    One,
    TwoWords,
}

/// <summary>A settings class as every app writes one: plain properties with defaults, and the members it does not know kept.</summary>
public sealed class SampleSettings
{
    public string Name { get; set; } = "default";
    public int Size { get; set; } = 3;
    public SampleKind Kind { get; set; }
    public List<string> Items { get; set; } = [];

    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, JsonElement>? OtherMembers { get; set; }
}

/// <summary>The shared read and change of a settings file (docs/axKit/SPEC.md AX-5.3, AX-5.7).</summary>
[Trait("Holds", "user-data")]
public sealed class SettingsFileTests
{
    [Fact]
    public void Round_trip_writes_camel_case_json_and_leaves_no_temporary_file()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = Path.Combine(temp.Path, "folder", "sample.json");
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings =>
        {
            settings.Name = "Consolas";
            settings.Size = 14;
            settings.Kind = SampleKind.TwoWords;
        }));
        var json = File.ReadAllText(path);
        Assert.Contains("\"name\": \"Consolas\"", json);
        Assert.Contains("\"kind\": \"twoWords\"", json);
        Assert.False(File.Exists(path + ".tmp"));

        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Null(error);
        Assert.Equal("Consolas", loaded.Name);
        Assert.Equal(14, loaded.Size);
        Assert.Equal(SampleKind.TwoWords, loaded.Kind);
    }

    [Fact]
    public void Missing_file_gives_defaults_without_an_error()
    {
        using var temp = new TempFolder("axkit-tests");
        var loaded = SettingsFile.Load<SampleSettings>(Path.Combine(temp.Path, "sample.json"), out var error);
        Assert.Null(error);
        Assert.Equal("default", loaded.Name);
        Assert.Equal(3, loaded.Size);
    }

    [Fact]
    public void Broken_file_gives_defaults_names_the_file_and_is_never_replaced_by_a_change()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", "{ not json");
        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.NotNull(error);
        Assert.Contains(path, error);
        Assert.Equal(3, loaded.Size);
        Assert.Equal("{ not json", File.ReadAllText(path + ".bad"));
        Assert.Contains(path + ".bad", error);

        // A file that is no object at all gives a change nothing to change: it is left for mending.
        Assert.False(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        Assert.Equal("{ not json", File.ReadAllText(path));
    }

    [Fact]
    public void A_file_that_cannot_be_opened_is_never_replaced()
    {
        // AX-5.3: another program holds the file; the defaults stand in for it and no change writes over it.
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", "{ \"name\": \"mine\", \"size\": 7 }");
        var before = File.ReadAllBytes(path);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
            Assert.Equal("default", loaded.Name);
            Assert.NotNull(error);
            Assert.False(File.Exists(path + ".bad"));
            Assert.False(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        }

        Assert.Equal(before, File.ReadAllBytes(path));

        // Once it is free, a change writes its member over what the file holds.
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        var again = SettingsFile.Load<SampleSettings>(path, out _);
        Assert.Equal("mine", again.Name);
        Assert.Equal(9, again.Size);
    }

    [Fact]
    public void One_value_that_does_not_read_costs_that_value_alone()
    {
        // AX-5.3: a typed word where a number belongs, and a kind that does not exist.
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", "{ \"name\": \"mine\", \"size\": \"wide\", \"kind\": \"twoWords\" }");
        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Equal("mine", loaded.Name);
        Assert.Equal(3, loaded.Size);
        Assert.Equal(SampleKind.TwoWords, loaded.Kind);
        Assert.NotNull(error);
        Assert.Contains("at their defaults: size.", error);
        Assert.Contains(path + ".bad", error);
        Assert.True(File.Exists(path + ".bad"));

        File.WriteAllText(path, "{ \"name\": \"mine\", \"size\": 5, \"kind\": \"no such kind\" }");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        loaded = SettingsFile.Load<SampleSettings>(path, out error);
        Assert.Equal(5, loaded.Size);
        Assert.Equal(SampleKind.One, loaded.Kind);
        Assert.Contains("at their defaults: kind.", error);
        // The window's sentence before it says the file was read: "could not be read, so the defaults are used" is
        // true only of a file nothing could be taken from.
        Assert.Equal(SettingsFile.PartlyReadHeading, SettingsFile.Heading(error!));

        File.WriteAllText(path, "no JSON at all");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(2));
        SettingsFile.Load<SampleSettings>(path, out error);
        Assert.Equal(SettingsFile.NotReadHeading, SettingsFile.Heading(error!));
    }

    /// <summary>
    /// AX-5.3, the maintainer's answer of 2026-12-14, "Keep my value": a value that does not read stays in the file as
    /// the file holds it through a change of another setting and through the saving of the window's place, so the next
    /// load names it again and the default never counts as read; a change of that very setting replaces it.
    /// </summary>
    [Fact]
    public void A_value_that_does_not_read_stays_in_the_file_until_that_setting_is_changed()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "mine", "size": "wide", "items": ["a", { "deep": [1, 2] }] }""");
        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Equal(3, loaded.Size);
        Assert.Empty(loaded.Items);
        Assert.Contains($"{SettingsFile.NotUnderstood}: size, items.", error, StringComparison.Ordinal);

        // A change of another setting, and a change that sets nothing (as a write of the place alone does).
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => { }));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Equal("second", written["name"]!.GetValue<string>());
        Assert.Equal("\"wide\"", written["size"]!.ToJsonString());
        Assert.Equal("""["a",{"deep":[1,2]}]""", written["items"]!.ToJsonString());
        SettingsFile.Load<SampleSettings>(path, out error);
        Assert.Contains($"{SettingsFile.NotUnderstood}: size, items.", error, StringComparison.Ordinal);
        Assert.False(SettingsFile.ValueRead(error, "size"));
        Assert.True(SettingsFile.ValueRead(error, "name"));

        // A change that sets it to the default it was read as leaves the file's value: nothing tells it from no change.
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 3));
        Assert.Equal("\"wide\"", System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!["size"]!.ToJsonString());

        // A change of that very setting writes the new value over it; the other value not read stays.
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Equal(9, written["size"]!.GetValue<int>());
        Assert.Equal("""["a",{"deep":[1,2]}]""", written["items"]!.ToJsonString());
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Items = ["b"]));
        loaded = SettingsFile.Load<SampleSettings>(path, out error);
        Assert.Null(error);
        Assert.Equal(9, loaded.Size);
        Assert.Equal(["b"], loaded.Items);
        Assert.Equal("second", loaded.Name);
    }

    /// <summary>AX-5.3: a value not read whose member the file spells in another case is kept under one name, never written twice.</summary>
    [Fact]
    public void A_value_not_read_in_another_case_is_kept_once()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "Size": "wide", "Kind": "twoWords" }""");
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.Single(written, member => string.Equals(member.Key, "size", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("\"wide\"", written["size"]!.ToJsonString());
        Assert.Equal(SampleKind.TwoWords, SettingsFile.Load<SampleSettings>(path, out _).Kind);
    }

    /// <summary>
    /// AX-5.3 with MC-7.0: the window's place written in a run through axKit Tools, the one change such a run may
    /// write, keeps a value not read as the file holds it; it is no setting the run changed.
    /// </summary>
    [Theory]
    [InlineData(ToolRunState.Unasked)]
    [InlineData(ToolRunState.Allowed)]
    public void The_window_place_keeps_a_value_not_read_in_a_run_through_the_tools_too(ToolRunState state)
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "size": "wide", "fontBold": true }""");
        var place = new WindowPlacement { X = 5, Y = 6, Width = 300, Height = 200 };
        Assert.True(ToolScope.Run(new ToolRun(state, "Claude", null), () => new PlacedSettings().Change(path, settings => settings.Window = place)));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Equal("\"wide\"", written["size"]!.ToJsonString());
        Assert.Equal(5, written["window"]!["x"]!.GetValue<int>());
        Assert.True(written["fontBold"]!.GetValue<bool>());

        // A change of the setting itself in such a run is refused as any setting is, and the value stays.
        Assert.False(ToolScope.Run(new ToolRun(state, "Claude", null), () => SettingsFile.Change<PlacedSettings>(path, settings => settings.Size = 9)));
        Assert.Equal("\"wide\"", System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!["size"]!.ToJsonString());
    }

    /// <summary>
    /// AX-5.3: a file read in part reads in part again after every write, so its .bad copy is made once, of the file as
    /// the user left it, and never made again over it while it is there; a file not read at all is copied as before.
    /// </summary>
    [Fact]
    public void A_file_read_in_part_is_copied_once_and_the_copy_is_never_written_over()
    {
        using var temp = new TempFolder("axkit-tests");
        const string mine = """{ "name": "mine", "size": "wide" }""";
        var path = temp.File("sample.json", mine);
        SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Contains(path + ".bad", error, StringComparison.Ordinal);
        Assert.Equal(mine, File.ReadAllText(path + ".bad"));

        // Writes make the file newer than the copy; the reads after them neither copy nor name a copy.
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "third"));
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(2));
        SettingsFile.Load<SampleSettings>(path, out error);
        Assert.Contains($"{SettingsFile.NotUnderstood}: size.", error, StringComparison.Ordinal);
        Assert.DoesNotContain(".bad", error, StringComparison.Ordinal);
        Assert.Equal(mine, File.ReadAllText(path + ".bad"));

        // A file nothing could be taken from is copied too, under a second name: the older copy stays byte for byte.
        File.WriteAllText(path, "{ not json");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(3));
        SettingsFile.Load<SampleSettings>(path, out error);
        Assert.Contains(path + ".bad-", error, StringComparison.Ordinal);
        Assert.Equal(mine, File.ReadAllText(path + ".bad"));
        var second = Directory.GetFiles(temp.Path, "sample.json.bad-*");
        Assert.Single(second);
        Assert.Contains(second[0], error, StringComparison.Ordinal);
        Assert.Equal("{ not json", File.ReadAllText(second[0]));

        // A third bad read, the file newer again: both copies stay and a third is made; a read of the same file makes none.
        File.WriteAllText(path, "{ still not json");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(4));
        SettingsFile.Load<SampleSettings>(path, out error);
        Assert.Equal(mine, File.ReadAllText(path + ".bad"));
        Assert.Equal("{ not json", File.ReadAllText(second[0]));
        Assert.Equal(2, Directory.GetFiles(temp.Path, "sample.json.bad-*").Length);
        SettingsFile.Load<SampleSettings>(path, out error);
        Assert.DoesNotContain(".bad", error, StringComparison.Ordinal);
        Assert.Equal(2, Directory.GetFiles(temp.Path, "sample.json.bad-*").Length);
    }

    /// <summary>
    /// AX-5.3, AX-5.8: a class without the members it does not know (no OtherMembers, as AI help's, axKit Tools' and the
    /// reports' settings) keeps a value of a member it knows that did not read all the same; the member it does not know
    /// goes, as it always did.
    /// </summary>
    [Fact]
    public void A_class_without_other_members_keeps_a_value_not_read()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "size": "wide", "newer": 1 }""");
        Assert.True(SettingsFile.Change<KnownOnlySettings>(path, settings => settings.Name = "second"));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.Equal("\"wide\"", written["size"]!.ToJsonString());
        Assert.Equal("second", written["name"]!.GetValue<string>());
        Assert.False(written.ContainsKey("newer"));
    }

    /// <summary>
    /// AX-5.3: a member the serializer leaves out of what it writes (null and not written when null) whose value did
    /// not read is put back under the file's name, since the change left it as it was read.
    /// </summary>
    [Fact]
    public void A_value_not_read_of_a_member_not_written_is_put_back_under_its_name()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "count": "many" }""");
        Assert.True(SettingsFile.Change<KnownOnlySettings>(path, settings => settings.Name = "second"));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.Equal("\"many\"", written["count"]!.ToJsonString());

        // Set by the change, it is written as the change made it.
        Assert.True(SettingsFile.Change<KnownOnlySettings>(path, settings => settings.Count = 4));
        Assert.Equal(4, SettingsFile.Load<KnownOnlySettings>(path, out var error).Count);
        Assert.Null(error);
    }

    /// <summary>A settings class without OtherMembers, with a member written only when it has a value.</summary>
    private sealed class KnownOnlySettings
    {
        public string Name { get; set; } = "default";

        public int Size { get; set; } = 3;

        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? Count { get; set; }
    }

    /// <summary>A window's settings class of the test's own: the window base's members and one number.</summary>
    private sealed class PlacedSettings : WindowSettings
    {
        public int Size { get; set; } = 3;

        public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<PlacedSettings>(path, change);
    }

    [Fact]
    public void A_change_keeps_what_another_writer_put_in_the_file_since_this_window_read_it()
    {
        // AX-5.7: two windows of one app; each change writes its own member over the file as it is then.
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "first", "size": 5, "items": ["a"] }""");
        var mine = SettingsFile.Load<SampleSettings>(path, out _);

        File.WriteAllText(path, """{ "name": "theirs", "size": 5, "items": ["a", "b"] }""");
        mine.Size = 9;
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));

        var now = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Null(error);
        Assert.Equal("theirs", now.Name);
        Assert.Equal(9, now.Size);
        Assert.Equal(["a", "b"], now.Items);
    }

    [Fact]
    public void Changes_from_two_threads_both_land()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = Path.Combine(temp.Path, "sample.json");
        // The fact is that no change is lost. A change whose two-second wait for its turn ran out, which eight
        // writers on a slow computer can meet (GitHub's, 2026-12-18), is asked again; and nothing is asserted on a
        // thread of the test's own, where a failure ends the whole test run in place of failing one test.
        var landed = new bool[8];
        var threads = Enumerable.Range(0, 8)
            .Select(i => new Thread(() =>
            {
                for (var attempt = 0; attempt < 10 && !landed[i]; attempt++)
                {
                    landed[i] = SettingsFile.Change<SampleSettings>(path, settings => settings.Items.Add(i.ToString()));
                }
            }))
            .ToList();
        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());
        Assert.DoesNotContain(false, landed);
        Assert.Equal(Enumerable.Range(0, 8).Select(i => i.ToString()), SettingsFile.Load<SampleSettings>(path, out _).Items.Order());
    }

    [Fact]
    public void A_held_lock_gives_false_writes_nothing_and_does_not_hang()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "first" }""");
        using var taken = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var mutex = new Mutex(false, SettingsFile.MutexName(path));
            mutex.WaitOne();
            taken.Set();
            release.Wait();
            mutex.ReleaseMutex();
        });
        holder.Start();
        taken.Wait();
        try
        {
            Assert.False(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
        }
        finally
        {
            release.Set();
            holder.Join();
        }

        Assert.Equal("""{ "name": "first" }""", File.ReadAllText(path));
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
    }

    [Fact]
    public void A_change_that_throws_writes_nothing_and_lets_go_of_the_lock()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "first" }""");
        Assert.Throws<InvalidOperationException>(() => SettingsFile.Change<SampleSettings>(path, settings =>
        {
            settings.Name = "half";
            throw new InvalidOperationException("the change failed");
        }));
        Assert.Equal("""{ "name": "first" }""", File.ReadAllText(path));

        // Another thread takes the lock at once: a lock still held would keep it waiting the full two seconds, for false.
        var written = false;
        var other = new Thread(() => written = SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
        other.Start();
        other.Join();
        Assert.True(written);
        Assert.Equal("second", SettingsFile.Load<SampleSettings>(path, out _).Name);
    }

    [Fact]
    public void A_lock_whose_holder_ended_without_letting_go_is_taken()
    {
        // FileMutex.Held: a mutex abandoned by a thread or process that ended holding it counts as taken by the waiter
        // (Windows hands it over with the AbandonedMutexException), so the change is made and written.
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "first" }""");
        // The holder's mutex is kept here, outside its thread, until the end: a collection that finalized it before the
        // change would close the last handle, and the change would make a new mutex, so the test would pass without an
        // abandoned one.
        using var held = new Mutex(false, SettingsFile.MutexName(path));
        var holder = new Thread(() =>
        {
            held.WaitOne();
            // The thread ends holding it: abandoned.
        });
        holder.Start();
        holder.Join();
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
        Assert.Equal("second", SettingsFile.Load<SampleSettings>(path, out _).Name);
        // And let go after that change: another thread's next one is made too.
        var written = false;
        var other = new Thread(() => written = SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        other.Start();
        other.Join();
        Assert.True(written);
    }

    [Fact]
    public void A_file_that_cannot_be_written_gives_false_and_stays_as_it_was()
    {
        // AX-5.9: a read-only file refuses the change; the window says it once (SettingsFile.NotWritten).
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "first" }""");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            Assert.False(SettingsFile.Change<SampleSettings>(path, settings => settings.Name = "second"));
            Assert.Equal("first", SettingsFile.Load<SampleSettings>(path, out _).Name);
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }

        Assert.StartsWith("Settings could not be saved: ", SettingsFile.NotWritten, StringComparison.Ordinal);
        Assert.EndsWith("What you change lasts until this window closes.", SettingsFile.NotWritten, StringComparison.Ordinal);
    }

    [Fact]
    public void A_window_that_could_not_read_its_file_says_how_saving_comes_back_once_and_no_other_does()
    {
        // After a load that could not read, nothing is written while the window is open, and the start's words say so;
        // the not-written sentence of its first change (AX-5.9) does not say it again, nor does any other window's.
        const string Until = "Nothing is saved until the app is started again.";
        Assert.Equal(Until, SettingsFile.NothingSavedUntilStarted);
        Assert.Equal("The settings file could not be read, so the defaults are used. " + Until, SettingsFile.NotReadHeading);
        Assert.EndsWith(SettingsFile.NothingSavedUntilStarted, SettingsFile.NotReadHeading, StringComparison.Ordinal);
        Assert.DoesNotContain(Until, SettingsFile.PartlyReadHeading, StringComparison.Ordinal);
        Assert.DoesNotContain(Until, SettingsFile.NotWritten, StringComparison.Ordinal);
    }

    /// <summary>
    /// AX-5.3: a value acts outside the file only when it read itself. A load that could not read the file, or that
    /// names the value among those not understood, holds it at its default, which never removes files or writes the Run
    /// key; a value that read is the user's own and acts, whatever other value did not read, since that one stays
    /// unread until the file is mended.
    /// </summary>
    [Fact]
    public void A_value_that_read_acts_whatever_else_did_not_read()
    {
        const string At = @"C:\x\axStart.json";
        Assert.True(SettingsFile.ValueRead(null, "startWithWindows"));
        Assert.False(SettingsFile.ValueRead($"{At}: held", "startWithWindows"));
        Assert.False(SettingsFile.ValueRead($"{At}: {SettingsFile.NotUnderstood}: startWithWindows.", "startWithWindows"));
        Assert.False(SettingsFile.ValueRead($"{At}: {SettingsFile.NotUnderstood}: hotkey, StartWithWindows. A copy is kept as {At}.bad.", "startWithWindows"));
        Assert.True(SettingsFile.ValueRead($"{At}: {SettingsFile.NotUnderstood}: hotkey. A copy is kept as {At}.bad.", "startWithWindows"));
        Assert.True(SettingsFile.ValueRead($"{At}: {SettingsFile.NotUnderstood}: startWithWindowsToo.", "startWithWindows"));

        // The member itself holds the Run key; another member does not.
        Assert.True(SignInStart.AppliesAtStart(packaged: false, testRun: false, loadError: null));
        Assert.False(SignInStart.AppliesAtStart(packaged: false, testRun: false, loadError: $"{At}: held"));
        Assert.False(SignInStart.AppliesAtStart(packaged: false, testRun: false, loadError: $"{At}: {SettingsFile.NotUnderstood}: startWithWindows."));
        Assert.True(SignInStart.AppliesAtStart(packaged: false, testRun: false, loadError: $"{At}: {SettingsFile.NotUnderstood}: hotkey."));
        Assert.False(SignInStart.AppliesAtStart(packaged: true, testRun: false, loadError: null));
        Assert.False(SignInStart.AppliesAtStart(packaged: false, testRun: true, loadError: null));
    }

    /// <summary>AX-5.3: the error a real load gives answers for its own members, so the rule is not held by a hand-made text alone.</summary>
    [Fact]
    public void A_real_load_error_answers_for_each_member()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "mine", "size": "wide" }""");
        SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.False(SettingsFile.ValueRead(error, "size"));
        Assert.True(SettingsFile.ValueRead(error, "name"));
        Assert.True(SettingsFile.ValueRead(error, "kind"));

        var broken = temp.File("broken.json", "{ not json");
        SettingsFile.Load<SampleSettings>(broken, out error);
        Assert.False(SettingsFile.ValueRead(error, "name"));
    }

    /// <summary>
    /// AX-5.7: Change is the one member of SettingsFile that writes a settings file.
    /// Every call that writes, copies, moves, renames or deletes a file in its source stands in a member this table
    /// allows it: Change's write; the copy beside an unreadable file (KeepBadCopy, to path.bad); the rename of a file an
    /// earlier version left in another case (ReadObject, FileCase.Match, AX-5.1). A new writer fails here by name.
    /// </summary>
    [Fact]
    public void Change_is_the_one_member_that_writes_a_settings_file()
    {
        string[] writes = ["SafeFile.", "File.Write", "File.Append", "File.Copy", "File.Move", "File.Replace", "File.Delete", "File.Create", "File.Open", "File.SetAttributes", "new FileStream", "new StreamWriter", "FileCase.Match"];
        // TakeOver (AX-5.2a) writes the new file once, when it is missing, from the old file's bytes: no change of settings.
        // Its delete removes only what its own failed write made, the file having been absent under the lock.
        (string Member, string Call)[] allowed = [("Change", "SafeFile."), ("TakeOver", "SafeFile."), ("TakeOver", "File.Delete"), ("KeepBadCopy", "File.Copy"), ("ReadObject", "FileCase.Match")];
        var source = File.ReadAllLines(Path.Combine(AxKit.TestShared.SourceTexts.RepositoryRoot(), "src", "AxKit.Core", "SettingsFile.cs"));
        var member = new System.Text.RegularExpressions.Regex(@"^    (?:public|private|internal) [^=]*?\b(\w+)(?:<\w+>)?\(");
        var current = string.Empty;
        var found = new List<string>();
        foreach (var line in source)
        {
            if (member.Match(line) is { Success: true } header)
            {
                current = header.Groups[1].Value;
            }

            var code = line.TrimStart();
            if (code.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            // A call by its own name: "File.Write" is not found inside "SafeFile.WriteAllText".
            foreach (var call in writes.Where(call => System.Text.RegularExpressions.Regex.IsMatch(code, @"(?<![\w.])" + System.Text.RegularExpressions.Regex.Escape(call))))
            {
                if (!allowed.Contains((current, call)))
                {
                    found.Add($"{current}: {code}");
                }
            }
        }

        Assert.Empty(found);
        // The table is not stale: each allowed write is still where it says.
        Assert.Contains(source, line => line.Contains("SafeFile.WriteAllText(path", StringComparison.Ordinal));
        Assert.Contains(source, line => line.Contains("File.Copy(path, bad", StringComparison.Ordinal));
        Assert.Contains(source, line => line.Contains("SafeFile.WriteAllBytes(path, bytes)", StringComparison.Ordinal));
        Assert.Contains(source, line => line.Contains("File.Delete(path)", StringComparison.Ordinal));
    }

    /// <summary>AX-5.2a: the new file missing and the old one there: the old file's bytes become the new file, once, and the old file is left exactly as it was.</summary>
    [Fact]
    public void Take_over_copies_the_old_file_once_and_leaves_it_as_it_was()
    {
        using var temp = new TempFolder("axkit-takeover");
        var old = temp.File("axClaude.json", """{ "name": "mine", "size": 9, "kept": [1, 2] }""");
        var bytes = File.ReadAllBytes(old);
        var written = File.GetLastWriteTimeUtc(old);
        var path = Path.Combine(temp.Path, "axChatCloud.json");

        Assert.Null(SettingsFile.TakeOver(old, path));
        Assert.Equal(bytes, File.ReadAllBytes(path));
        Assert.Equal(bytes, File.ReadAllBytes(old));
        Assert.Equal(written, File.GetLastWriteTimeUtc(old));
        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Null(error);
        Assert.Equal("mine", loaded.Name);
        Assert.Equal(9, loaded.Size);

        // Once: a change of the new file is not undone by the next start's take-over, and the old file is never read again.
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 10));
        Assert.Null(SettingsFile.TakeOver(old, path));
        Assert.Equal(10, SettingsFile.Load<SampleSettings>(path, out _).Size);
        Assert.Equal(bytes, File.ReadAllBytes(old));
        Assert.Empty(Directory.GetFiles(temp.Path, "*.tmp"));
    }

    /// <summary>AX-5.2a: both files there: the new one wins and neither is touched; neither there: nothing is made.</summary>
    [Fact]
    public void Take_over_leaves_both_files_when_the_new_one_is_there_and_makes_none_from_nothing()
    {
        using var temp = new TempFolder("axkit-takeover");
        var old = temp.File("axClaude.json", """{ "name": "old" }""");
        var path = temp.File("axChatCloud.json", """{ "name": "new" }""");
        Assert.Null(SettingsFile.TakeOver(old, path));
        Assert.Equal("""{ "name": "new" }""", File.ReadAllText(path));
        Assert.Equal("""{ "name": "old" }""", File.ReadAllText(old));
        Assert.Equal("new", SettingsFile.Load<SampleSettings>(path, out _).Name);

        var nowhere = Path.Combine(temp.Path, "sub", "axChatCloud.json");
        Assert.Null(SettingsFile.TakeOver(Path.Combine(temp.Path, "sub", "axClaude.json"), nowhere));
        Assert.False(File.Exists(nowhere));
        Assert.False(Directory.Exists(Path.Combine(temp.Path, "sub")));
    }

    /// <summary>
    /// AX-5.2a: an old file that could not be copied (another program holds it) gives an error a window takes for a file
    /// not read, so that it writes nothing this run; nothing is made, the old file stays, and the next start takes it over.
    /// </summary>
    [Fact]
    public void Take_over_that_fails_is_a_file_not_read_and_the_next_start_tries_again()
    {
        using var temp = new TempFolder("axkit-takeover");
        var old = temp.File("axClaude.json", """{ "name": "mine" }""");
        var path = Path.Combine(temp.Path, "axChatCloud.json");
        string? error;
        using (new FileStream(old, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            error = SettingsFile.TakeOver(old, path);
        }

        Assert.NotNull(error);
        Assert.True(SettingsFile.NotRead(error));
        Assert.Equal(SettingsFile.NotReadHeading, SettingsFile.Heading(error!));
        Assert.Contains(old, error, StringComparison.Ordinal);
        Assert.False(File.Exists(path));
        Assert.Equal("""{ "name": "mine" }""", File.ReadAllText(old));

        Assert.Null(SettingsFile.TakeOver(old, path));
        Assert.Equal("mine", SettingsFile.Load<SampleSettings>(path, out _).Name);
    }

    /// <summary>AX-5.2a: the take-over runs under the new file's lock, the one Change takes: while another window holds it, nothing is copied and the error is a file not read.</summary>
    [Fact]
    public void Take_over_waits_for_the_new_files_lock_and_gives_up_without_writing()
    {
        using var temp = new TempFolder("axkit-takeover");
        var old = temp.File("axClaude.json", """{ "name": "mine" }""");
        var path = Path.Combine(temp.Path, "axChatCloud.json");
        using var taken = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var mutex = new Mutex(false, SettingsFile.MutexName(path));
            mutex.WaitOne();
            taken.Set();
            release.Wait();
            mutex.ReleaseMutex();
        });
        holder.Start();
        taken.Wait();
        string? error;
        try
        {
            error = SettingsFile.TakeOver(old, path);
        }
        finally
        {
            release.Set();
            holder.Join();
        }

        Assert.True(SettingsFile.NotRead(error));
        Assert.False(File.Exists(path));
        Assert.Null(SettingsFile.TakeOver(old, path));
        Assert.True(File.Exists(path));
    }

    /// <summary>
    /// AX-5.2a: once the new file is there, a start takes no lock, so another window holding the new file's lock costs
    /// it nothing: no wait and no error, the file read as it is.
    /// </summary>
    [Fact]
    public void Take_over_with_the_new_file_there_takes_no_lock()
    {
        using var temp = new TempFolder("axkit-takeover");
        var old = temp.File("axClaude.json", """{ "name": "old" }""");
        var path = temp.File("axChatCloud.json", """{ "name": "new" }""");
        using var taken = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var mutex = new Mutex(false, SettingsFile.MutexName(path));
            mutex.WaitOne();
            taken.Set();
            release.Wait();
            mutex.ReleaseMutex();
        });
        holder.Start();
        taken.Wait();
        string? error;
        try
        {
            // With the lock taken first, this would wait for it and give the not-read error.
            error = SettingsFile.TakeOver(old, path);
        }
        finally
        {
            release.Set();
            holder.Join();
        }

        Assert.Null(error);
        Assert.Equal("""{ "name": "new" }""", File.ReadAllText(path));
        Assert.Equal("""{ "name": "old" }""", File.ReadAllText(old));
    }

    /// <summary>AX-5.2a, the tool door and the settings door (docs/axKit/mcp.md MC-7), asked as for every write of settings: a take-over called inside a run through axKit Tools, asked about or not, writes nothing and is tried again at the next call outside one. (A window axkit_open starts is a process of its own, outside any run, and takes the file over.)</summary>
    [Theory]
    [InlineData(ToolRunState.Unasked)]
    [InlineData(ToolRunState.Allowed)]
    public void Take_over_goes_through_the_tool_door(ToolRunState state)
    {
        using var temp = new TempFolder("axkit-takeover");
        var old = temp.File("axClaude.json", """{ "name": "mine" }""");
        var path = Path.Combine(temp.Path, "axChatCloud.json");
        var error = ToolScope.Run(new ToolRun(state, "Claude", null), () => SettingsFile.TakeOver(old, path));
        Assert.True(SettingsFile.NotRead(error));
        Assert.False(File.Exists(path));
        Assert.Null(SettingsFile.TakeOver(old, path));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void The_members_this_version_does_not_know_are_kept()
    {
        // AX-5.8: a setting a newer version added stays in the file through a change of this version's.
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "first", "newer": { "deep": [1, 2] } }""");
        Assert.True(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Equal("""{"deep":[1,2]}""", written["newer"]!.ToJsonString());
        Assert.Equal(9, written["size"]!.GetValue<int>());
    }

    /// <summary>
    /// AX-5.3: a file that names a member twice in one object, anywhere in it and the case of the names aside, is a file
    /// nothing could be taken from, whichever of the two values reads: which one was meant is not guessed. Nothing
    /// throws out of the reading or a change; the defaults stand, the error says the file could not be read, a copy is
    /// kept beside it, and no change writes over it.
    /// </summary>
    [Theory]
    [InlineData("""{ "name": "first", "name": "second" }""", "name")]
    [InlineData("""{ "size": "wide", "size": 5 }""", "size")]
    [InlineData("""{ "size": 5, "size": "wide" }""", "size")]
    [InlineData("""{ "Name": "first", "name": "second" }""", "name")]
    [InlineData("""{ "name": "mine", "newer": { "deep": 1, "deep": 2 } }""", "deep")]
    [InlineData("""{ "name": "mine", "newer": [ { "ok": 1 }, { "deep": 1, "deep": 2 } ] }""", "deep")]
    [InlineData("""{ "size": 1, "size": 2 }""", "size")]
    // Written escape: a name written with an escape is the name it reads as.
    [InlineData("""{ "name": "first", "\u006eame": "second" }""", "name")]
    // Comments and a trailing comma, which the reading allows, change nothing.
    [InlineData("""{ "size": 1, /* the user's note */ "size": 2, }""", "size")]
    public void A_file_that_names_a_member_twice_is_read_as_a_file_that_cannot_be_read(string text, string doubled)
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", text);
        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Equal("default", loaded.Name);
        Assert.Equal(3, loaded.Size);
        Assert.True(SettingsFile.NotRead(error));
        Assert.Contains($"it names \"{doubled}\" twice.", error);
        Assert.True(File.Exists(path + ".bad"));
        Assert.False(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        Assert.Equal(text, File.ReadAllText(path));
        Assert.Equal("default", SettingsFile.Parse<SampleSettings>(text).Name);
    }

    /// <summary>AX-5.3: one name in two objects, at two depths, is no name used twice: the file reads.</summary>
    [Fact]
    public void A_name_used_once_in_each_of_two_objects_is_not_named_twice()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "name": "a", "newer": { "name": "b" } }""");
        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Null(error);
        Assert.Equal("a", loaded.Name);
        Assert.False(File.Exists(path + ".bad"));
    }

    /// <summary>
    /// AX-5.3: a name or a value that holds a lone surrogate escape, which is no text, makes a file that cannot be read
    /// like any other: nothing throws out of the reading or a change, the defaults stand, and the file is never written.
    /// </summary>
    [Theory]
    [InlineData("""{ "\uD800": 1 }""")]
    [InlineData("""{ "name": "mine", "newer": { "\uDC00": 1 } }""")]
    [InlineData("""{ "\uD800": 1, "\uD800": 2 }""")]
    // And as a value the settings take.
    [InlineData("""{ "name": "\uD800" }""")]
    public void A_lone_surrogate_in_a_name_or_a_value_is_read_as_a_file_that_cannot_be_read(string text)
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", text);
        var loaded = SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Equal("default", loaded.Name);
        Assert.True(SettingsFile.NotRead(error));
        Assert.False(SettingsFile.Change<SampleSettings>(path, settings => settings.Size = 9));
        Assert.Equal(text, File.ReadAllText(path));
        Assert.Equal("default", SettingsFile.Parse<SampleSettings>(text).Name);
    }

    /// <summary>AX-5.3: the error says which name the file used twice, the first doubled name met, in double quotes.</summary>
    [Fact]
    public void The_error_for_a_file_that_names_a_member_twice_says_which_name()
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("sample.json", """{ "size": 1, "name": "a", "size": 2, "name": "b" }""");
        SettingsFile.Load<SampleSettings>(path, out var error);
        Assert.Contains($"{path}: it names \"size\" twice.", error);
    }

    /// <summary>
    /// AX-5.3 and docs/axKit/mcp.md MC-6.1: axKit Tools' switches in a file that names a member twice read as every door
    /// closed, the member at the top or inside the apps, whichever of its values reads; no reading of a door throws.
    /// </summary>
    [Theory]
    [InlineData("""{ "apps": 1, "apps": { "calc": { "read": true, "control": true } } }""")]
    [InlineData("""{ "apps": { "calc": { "read": true, "control": true } }, "apps": 1 }""")]
    [InlineData("""{ "Apps": {}, "apps": { "calc": { "read": true, "control": true } } }""")]
    [InlineData("""{ "apps": { "calc": { "read": false }, "calc": { "read": true, "control": true } } }""")]
    [InlineData("""{ "apps": { "calc": { "read": true, "read": true, "control": true } } }""")]
    public void Switches_of_axKit_Tools_in_a_file_that_names_a_member_twice_read_as_every_door_closed(string text)
    {
        using var temp = new TempFolder("axkit-tests");
        var path = temp.File("mcp.json", text);
        var settings = AxKit.Core.Mcp.McpAccess.Load(path);
        Assert.Empty(settings.Apps);
        Assert.Equal(AxKit.Core.Mcp.ToolsAccess.None, AxKit.Core.Mcp.McpAccess.AccessIn(settings, Dispatch.AxCalc));
        Assert.False(AxKit.Core.Mcp.McpAccess.AnyReadIn(settings));
    }
}

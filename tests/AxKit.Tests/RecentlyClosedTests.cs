using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The Recently closed list of the axKit menu (docs/axKit/SPEC.md AX-9.4): the order, the doubles, the cap, the titles and the file.</summary>
public sealed class RecentlyClosedTests
{
    private static string TempFolder() => Path.Combine(Path.GetTempPath(), "axkit-tests", Guid.NewGuid().ToString("N"));

    /// <summary>A sensitive app is remembered by the app alone (MC-4.6): its entry has no path, and its title is the app's name.</summary>
    [Fact]
    public void A_sensitive_app_is_kept_without_its_path()
    {
        Assert.Equal(string.Empty, RecentlyClosed.PathKept(sensitive: true, @"C:\work\Bank.kdbx"));
        Assert.Equal(@"C:\work\a.md", RecentlyClosed.PathKept(sensitive: false, @"C:\work\a.md"));
        IReadOnlyList<ClosedItem> items = RecentlyClosed.Add([], new("axPass", RecentlyClosed.PathKept(sensitive: true, @"C:\work\Bank.kdbx")));
        Assert.Equal("axPass", RecentlyClosed.Title(items[0]));
        Assert.DoesNotContain("Bank", RecentlyClosed.Title(items[0]));
    }

    /// <summary>
    /// A file that holds a sensitive app's path, whoever wrote it, is read without it (MC-4.6): the menu, axStart and
    /// the next write of the file all get the app alone, once, and the other apps' entries as they are.
    /// </summary>
    [Fact]
    public void A_sensitive_app_s_path_in_the_file_is_never_read_and_is_gone_at_the_next_write()
    {
        var folder = TempFolder();
        var file = Path.Combine(folder, "recently-closed.json");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(file, """
                { "items": [
                    { "app": "axPass", "path": "C:\\work\\Bank.kdbx" },
                    { "app": "axDown", "path": "C:\\work\\a.md" },
                    { "app": "axPass", "path": "C:\\work\\Other.kdbx" },
                    { "app": "axPass", "path": "" }
                ] }
                """);
            var read = RecentlyClosed.Read(file);
            Assert.Equal([new ClosedItem("axPass", string.Empty), new ClosedItem("axDown", @"C:\work\a.md")], read);
            Assert.Equal("axPass", RecentlyClosed.Title(read[0]));

            Assert.True(RecentlyClosed.Remember(file, "axDown", @"C:\work\b.md"));
            Assert.DoesNotContain("kdbx", File.ReadAllText(file));
            Assert.Equal(["axDown", "axPass", "axDown"], RecentlyClosed.Read(file).Select(i => i.App));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>
    /// The bundle's Keep recent files and folders off (docs/axKit/SPEC.md AX-5.12): a window that closes writes nothing,
    /// the list stays as it was, and no file is made; on, the entry is kept. The clear empties the list and counts it.
    /// </summary>
    [Fact]
    public void Off_nothing_is_written_and_the_clear_empties_the_list()
    {
        using var temp = new TempFolder("recently-closed-tests");
        var file = Path.Combine(temp.Path, "recently-closed.json");
        Assert.False(RecentlyClosed.Remember(file, "axDown", @"C:\work\a.md", kept: false));
        Assert.False(File.Exists(file));
        Assert.Equal(0, RecentlyClosed.Clear(file));

        Assert.True(RecentlyClosed.Remember(file, "axDown", @"C:\work\a.md", kept: true));
        Assert.True(RecentlyClosed.Remember(file, "axChatCloud", @"C:\work", kept: true));
        var text = File.ReadAllText(file);
        Assert.False(RecentlyClosed.Remember(file, "axDown", @"C:\work\b.md", kept: false));
        Assert.Equal(text, File.ReadAllText(file));

        Assert.Equal(2, RecentlyClosed.Clear(file));
        Assert.Empty(RecentlyClosed.Read(file));
        Assert.Equal(0, RecentlyClosed.Clear(file));
    }

    [Fact]
    public void The_newest_comes_first_and_an_item_closed_again_moves_to_the_front_once()
    {
        IReadOnlyList<ClosedItem> items = [];
        items = RecentlyClosed.Add(items, new("axDown", @"C:\work\a.md"));
        items = RecentlyClosed.Add(items, new("axChatCloud", @"C:\work"));
        items = RecentlyClosed.Add(items, new("axDown", @"c:\WORK\A.MD"));
        Assert.Equal([@"c:\WORK\A.MD", @"C:\work"], items.Select(i => i.Path));

        // The same path under another app is another item: a folder axChatCloud held is not axDown's file.
        items = RecentlyClosed.Add(items, new("axDown", @"C:\work"));
        Assert.Equal(3, items.Count);
    }

    /// <summary>
    /// AX-1.1a: an entry written under a name the app had before (axDescribe, now axHelp; axClaude, now axChatCloud) is
    /// the app's entry: its title says the present name, the menu opens the app, and the same path closed again under
    /// the present name is the same item, not a second one.
    /// </summary>
    [Fact]
    public void An_entry_under_a_name_the_app_had_before_is_the_apps()
    {
        IReadOnlyList<ClosedItem> items = [];
        items = RecentlyClosed.Add(items, new("axDescribe", string.Empty));
        items = RecentlyClosed.Add(items, new("axDown", @"C:\work\a.md"));
        Assert.Equal("axHelp", RecentlyClosed.Title(items[1]));
        Assert.Same(Dispatch.Of(Dispatch.AxHelp), Dispatch.ByName(items[1].App));
        items = RecentlyClosed.Add(items, new("axHelp", string.Empty));
        Assert.Equal(["axHelp", "axDown"], items.Select(i => i.App));

        items = RecentlyClosed.Add(items, new("axClaude", @"C:\work"));
        items = RecentlyClosed.Add(items, new(Dispatch.Of(Dispatch.AxChatCloud).Name, @"C:\WORK"));
        Assert.Equal(3, items.Count);
        Assert.Same(Dispatch.Of(Dispatch.AxChatCloud), Dispatch.ByName(items[0].App));
    }

    [Fact]
    public void Ten_are_kept()
    {
        IReadOnlyList<ClosedItem> items = [];
        for (var i = 0; i < 12; i++)
        {
            items = RecentlyClosed.Add(items, new("axDown", $@"C:\work\{i}.md"));
        }

        Assert.Equal(RecentlyClosed.Capacity, items.Count);
        Assert.Equal(@"C:\work\11.md", items[0].Path);
        Assert.Equal(@"C:\work\2.md", items[^1].Path);
    }

    [Theory]
    [InlineData("axDown", @"C:\work\notes.md", @"notes.md, axDown, C:\work\notes.md")]
    [InlineData("axChatCloud", @"C:\work\myproject\", @"myproject, axChatCloud, C:\work\myproject\")]
    [InlineData("axChatCloud", @"C:\", @"C:\, axChatCloud")]
    // An entry written before the rename to axChatCloud is said under the app's present name (AX-1.1a).
    [InlineData("axClaude", @"C:\work\myproject\", @"myproject, axChatCloud, C:\work\myproject\")]
    public void The_title_is_the_name_the_app_and_the_full_path(string app, string path, string title) =>
        Assert.Equal(title, RecentlyClosed.Title(new(app, path)));

    [Fact]
    public void An_app_that_holds_no_file_is_kept_by_its_name_once()
    {
        IReadOnlyList<ClosedItem> items = [];
        items = RecentlyClosed.Add(items, new("axProcess", string.Empty));
        items = RecentlyClosed.Add(items, new("axDown", @"C:\work\a.md"));
        items = RecentlyClosed.Add(items, new("axProcess", string.Empty));
        Assert.Equal(["axProcess", "axDown"], items.Select(i => i.App));
        Assert.Equal("axProcess", RecentlyClosed.Title(items[0]));
    }

    [Fact]
    public void The_file_round_trips_and_a_missing_file_is_an_empty_list()
    {
        var folder = TempFolder();
        var file = Path.Combine(folder, "recently-closed.json");
        try
        {
            Assert.Empty(RecentlyClosed.Read(file));
            Assert.True(RecentlyClosed.Remember(file, "axChatCloud", @"C:\work"));
            Assert.True(RecentlyClosed.Remember(file, "axDown", @"C:\work\a.md"));
            var read = RecentlyClosed.Read(file);
            Assert.Equal(["axDown", "axChatCloud"], read.Select(i => i.App));
            Assert.Equal(@"C:\work", read[1].Path);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>What is in the file and is no whole path is not read, and such a path is not written.</summary>
    [Fact]
    public void Only_whole_paths_are_read_from_the_file_and_written_to_it()
    {
        var folder = TempFolder();
        var file = Path.Combine(folder, "recently-closed.json");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(file, """
                { "items": [
                    { "app": "axDown", "path": "--secret" },
                    { "app": "axDown", "path": "C:\\work\\a.md" },
                    { "app": "axFile", "path": "notes" },
                    null,
                    { "app": "", "path": "C:\\work" },
                    { "app": "axDown" },
                    { "app": "axProcess", "path": "" }
                ] }
                """);
            Assert.Equal([@"C:\work\a.md", string.Empty], RecentlyClosed.Read(file).Select(i => i.Path));

            Assert.False(RecentlyClosed.Remember(file, "axDown", "--automation-home"));
            Assert.False(RecentlyClosed.Remember(file, "axDown", "b.md"));
            Assert.True(RecentlyClosed.Remember(file, "axDown", @"C:\work\b.md"));
            Assert.Equal([@"C:\work\b.md", @"C:\work\a.md", string.Empty], RecentlyClosed.Read(file).Select(i => i.Path));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>One writer at a time, so that windows closing together are all on the list.</summary>
    [Fact]
    public void Writers_at_the_same_time_all_end_up_on_the_list()
    {
        var folder = TempFolder();
        var file = Path.Combine(folder, "recently-closed.json");
        try
        {
            // The fact is that no writer's entry is lost. A writer whose two-second wait for its turn ran out, which
            // eight writers on a slow computer can meet (GitHub's, 2026-12-18), asks again; and nothing is asserted
            // on a thread of the test's own, where a failure ends the whole test run in place of failing one test.
            var kept = new bool[8];
            var threads = Enumerable.Range(0, 8)
                .Select(i => new Thread(() =>
                {
                    for (var attempt = 0; attempt < 10 && !kept[i]; attempt++)
                    {
                        kept[i] = RecentlyClosed.Remember(file, "axDown", $@"C:\work\{i}.md");
                    }
                }))
                .ToList();
            threads.ForEach(thread => thread.Start());
            threads.ForEach(thread => thread.Join());
            Assert.DoesNotContain(false, kept);
            Assert.Equal(Enumerable.Range(0, 8).Select(i => $@"C:\work\{i}.md"), RecentlyClosed.Read(file).Select(i => i.Path).Order());
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A writer that does not get its turn gives up after its wait and leaves the file as it is.</summary>
    [Fact]
    public void A_writer_that_waits_too_long_writes_nothing_and_does_not_hang()
    {
        var folder = TempFolder();
        var file = Path.Combine(folder, "recently-closed.json");
        try
        {
            Assert.True(RecentlyClosed.Remember(file, "axDown", @"C:\work\a.md"));
            using var taken = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            var holder = new Thread(() =>
            {
                using var mutex = new Mutex(false, SettingsFile.MutexName(file));
                mutex.WaitOne();
                taken.Set();
                release.Wait();
                mutex.ReleaseMutex();
            });
            holder.Start();
            taken.Wait();
            try
            {
                Assert.False(RecentlyClosed.Remember(file, "axDown", @"C:\work\b.md"));
            }
            finally
            {
                release.Set();
                holder.Join();
            }

            Assert.Equal([@"C:\work\a.md"], RecentlyClosed.Read(file).Select(i => i.Path));
            Assert.True(RecentlyClosed.Remember(file, "axDown", @"C:\work\b.md"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}

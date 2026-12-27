using AxKit.Core;
using AxKit.Core.Mcp;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// What a start does with the file of axKit Tools' switches (<see cref="McpAccess.OnlyStandardAtStart(string)"/>,
/// docs/axKit/mcp.md MC-6.1): an entry that no door is read from (one that is no standard app's) is taken out by the
/// first start that meets one, in one write that changes no door; a file without one is not written at all; a file
/// that names a member twice, an app in two spellings among them, reads as one that cannot be read, every door closed,
/// and no start writes it; a write that fails changes nothing and is a line of the log; and <c>Program.Start</c> calls
/// it before anything reads a door.
/// </summary>
[Trait("Holds", "tools-door")]
[Collection(nameof(LogSwitch))]
public sealed class McpAccessStartTests : IDisposable
{
    private readonly string _logFolderBefore = Log.Directory;
    private readonly TempFolder _scratch = new("axkit-tests");

    /// <summary>
    /// A log of this test's own: the class counts lines of the log, and the shared one of the test processes
    /// (<see cref="TestLog.Folder"/>) is written by every run at the same moment. The LogSwitch collection runs alone
    /// in its process, so that moving the log is seen by no other test of it.
    /// </summary>
    public McpAccessStartTests() => Log.UseFolder(_scratch.Path);

    public void Dispose()
    {
        Log.UseFolder(_logFolderBefore);
        _scratch.Dispose();
    }

    /// <summary>A time well before the test, to tell a file that was written from one that was not.</summary>
    private static readonly DateTime Earlier = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Theory]
    // Beside standard apps' entries in a hand's spelling, one with control and no read among them.
    [InlineData("""{"apps": {"later": {"read": true, "control": true}, "down": {"read": true, "control": false}, "CALC": {"read": true, "control": true}, "task": {"read": false, "control": true}}}""", ToolsAccess.Read, ToolsAccess.ReadAndControl, "CALC,down,task")]
    // A standard app's entry that does not read is closed, and the write, which leaves out what does not read, takes it too.
    [InlineData("""{"apps": {"calc": true, "later": {"read": true, "control": true}, "down": {"read": true, "control": true}}}""", ToolsAccess.ReadAndControl, ToolsAccess.None, "down")]
    [InlineData("""{"apps": {"down": {"read": true, "control": false}, "later": {"read": true, "control": true}}}""", ToolsAccess.Read, ToolsAccess.None, "down")]
    public void An_entry_of_a_verb_no_app_has_is_taken_out_at_a_start_and_no_door_changes(string text, ToolsAccess down, ToolsAccess calc, string kept)
    {
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", text);
        var before = Dispatch.Apps.Select(app => McpAccess.AccessIn(McpAccess.Load(file), app.Verb)).ToList();
        Assert.Equal(down, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxDown));
        Assert.Equal(calc, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxCalc));

        Assert.True(McpAccess.OnlyStandardAtStart(file));

        var written = McpAccess.Load(file);
        Assert.Equal(kept.Split(','), written.Apps.Keys.Order(StringComparer.Ordinal));
        Assert.DoesNotContain("later", File.ReadAllText(file), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, Dispatch.Apps.Select(app => McpAccess.AccessIn(written, app.Verb)).ToList());
        Assert.Equal(down, McpAccess.AccessIn(written, Dispatch.AxDown));
        Assert.Equal(calc, McpAccess.AccessIn(written, Dispatch.AxCalc));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(written, Dispatch.AxTask));

        // Met once: the next start finds nothing to take out and writes nothing.
        File.SetLastWriteTimeUtc(file, Earlier);
        Assert.False(McpAccess.OnlyStandardAtStart(file));
        Assert.Equal(Earlier, File.GetLastWriteTimeUtc(file));
    }

    [Theory]
    // A standard app named twice in two spellings, whichever of them reads, beside an entry of a verb no app has: which
    // entry was meant is not guessed. The file reads as one that cannot be read (bundle AX-5.3), so every door is
    // closed, nothing is taken out of it, and neither a start nor a switch turned writes it.
    [InlineData("""{"apps": {"CALC": true, "calc": {"read": true, "control": true}, "later": {"read": true, "control": true}, "down": {"read": true, "control": true}}}""")]
    [InlineData("""{"apps": {"Down": {"read": "yes"}, "down": {"read": true, "control": true}, "calc": {"read": true, "control": false}}}""")]
    [InlineData("""{"apps": {"down": {"read": true, "control": false}, "DOWN": {"read": true, "control": true}, "later": {"read": true, "control": true}}}""")]
    public void A_file_that_names_an_app_twice_is_not_written_at_a_start_and_every_door_reads_closed(string text)
    {
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", text);
        File.SetLastWriteTimeUtc(file, Earlier);
        var bytes = File.ReadAllBytes(file);
        var read = McpAccess.Load(file);
        Assert.Empty(read.Apps);
        Assert.All(Dispatch.Apps, app => Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(read, app.Verb)));

        Assert.False(McpAccess.OnlyStandardAtStart(file));

        Assert.Equal(bytes, File.ReadAllBytes(file));
        Assert.Equal(Earlier, File.GetLastWriteTimeUtc(file));
        Assert.False(McpAccess.AnyReadIn(McpAccess.Load(file)));

        // A switch turned is refused with the file's own words, which the window shows, and the file stays as it is.
        var thrown = Assert.Throws<IOException>(() => McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxTask, ToolsAccess.Read)));
        Assert.Equal(McpAccess.NoObject, thrown.Message);
        Assert.Equal(bytes, File.ReadAllBytes(file));
        Assert.Equal(Earlier, File.GetLastWriteTimeUtc(file));
    }

    [Fact]
    public void An_entry_of_a_sensitive_app_and_one_under_a_verb_before_a_rename_go_the_same_way()
    {
        // Neither is a standard app's entry: no file opens a sensitive app's door, and a door is kept under the app's
        // present verb alone.
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"apps": {"pass": {"read": true, "control": true}, "claude": {"read": true, "control": true}, "down": {"read": true, "control": true}}}""");

        Assert.True(McpAccess.OnlyStandardAtStart(file));

        var written = McpAccess.Load(file);
        Assert.Equal(["down"], written.Apps.Keys);
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.AccessIn(written, Dispatch.AxDown));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(written, Dispatch.AxChatCloud));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(written, Dispatch.AxPass));
    }

    [Theory]
    // Standard apps alone, in the spelling and the layout of a hand: kept to the byte.
    [InlineData("{ \"apps\": { \"DOWN\": { \"read\": true, \"control\": false },\n  \"calc\": {\"read\":true,\"control\":true} } }")]
    // A standard app's entry that does not read is closed and stays until a switch is turned; so do the members of an older file.
    [InlineData("""{"enabled": true, "clients": [], "apps": {"calc": true, "down": {"read": "yes"}}}""")]
    [InlineData("""{"apps": null}""")]
    [InlineData("{}")]
    // A file that holds no object is left for the user to mend, as at a change.
    [InlineData("")]
    [InlineData("""[{"apps": {"later": {"read": true, "control": true}}}]""")]
    [InlineData("""{"apps": ["later"]}""")]
    public void A_file_with_no_such_entry_is_not_written_at_all(string text)
    {
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", text);
        File.SetLastWriteTimeUtc(file, Earlier);

        Assert.False(McpAccess.OnlyStandardAtStart(file));

        Assert.Equal(text, File.ReadAllText(file));
        Assert.Equal(Earlier, File.GetLastWriteTimeUtc(file));
    }

    [Fact]
    public void A_start_without_the_file_makes_none()
    {
        using var temp = new TempFolder("axkit-tests");
        var file = Path.Combine(temp.Path, "mcp.json");
        Assert.False(McpAccess.OnlyStandardAtStart(file));
        Assert.False(File.Exists(file));
    }

    [Fact]
    public void A_write_that_fails_changes_nothing_and_is_a_line_of_the_log()
    {
        FailedWriteIsALineOfTheLog();
        Assert.Equal(_scratch.Path, Path.GetDirectoryName(Log.FilePath));
    }

    [Fact]
    public async Task Another_writer_of_the_shared_log_does_not_reach_the_assertions()
    {
        // What a test run in another worktree does: it writes the very sentences this class counts to the log the class
        // used to read, all the while the class's own test runs.
        var shared = Path.Combine(TestLog.Folder, Path.GetFileName(Log.FilePath));
        Assert.NotEqual(shared, Log.FilePath);
        using var stop = new CancellationTokenSource();
        var writer = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    File.AppendAllText(shared, $"2026-01-01 00:00:00.000 INFO  [1] {McpAccess.NotTakenOutAtStart}\r\n{McpAccess.TakenOutAtStart}\r\n");
                }
                catch (IOException)
                {
                }
            }
        });
        try
        {
            FailedWriteIsALineOfTheLog();
        }
        finally
        {
            stop.Cancel();
            await writer;
        }

        Assert.Contains(McpAccess.NotTakenOutAtStart, File.ReadAllText(shared), StringComparison.Ordinal);
    }

    private static void FailedWriteIsALineOfTheLog()
    {
        // Another program holds the file open against writing: the start goes on, the file and every door are as they
        // were, and the log says so, with no name out of the file and no count (the file was read before the lock).
        Assert.Equal("axKit Tools: mcp.json holds one entry or more that no door is read from, and this start could not write the file without them (the line on mcp.json before this one says why); the file and every door are as they were, and the next start tries again.", McpAccess.NotTakenOutAtStart);
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"apps": {"zz-later": {"read": true, "control": true}, "down": {"read": true, "control": true}}}""");
        var before = File.ReadAllBytes(file);
        var failed = LinesLogged(McpAccess.NotTakenOutAtStart);
        var written = LinesLogged(McpAccess.TakenOutAtStart);

        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.False(McpAccess.OnlyStandardAtStart(file));
        }

        Assert.Equal(before, File.ReadAllBytes(file));
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxDown));
        Assert.Equal(failed + 1, LinesLogged(McpAccess.NotTakenOutAtStart));
        Assert.DoesNotContain("zz-later", LogText(), StringComparison.Ordinal);

        // Once the file is free, the next start takes the entry out and says so, once.
        Assert.True(McpAccess.OnlyStandardAtStart(file));
        Assert.Equal(["down"], McpAccess.Load(file).Apps.Keys);
        Assert.Equal("axKit Tools: mcp.json held one entry or more that no door is read from; this start wrote the file without them, and no door changed.", McpAccess.TakenOutAtStart);
        Assert.Equal(written + 1, LinesLogged(McpAccess.TakenOutAtStart));
    }

    [Fact]
    public void A_file_that_names_a_member_twice_is_left_as_it_is_and_the_start_goes_on()
    {
        // A member named twice, the first of which does not read: which was meant is not guessed, and nothing throws.
        // The file reads as one that cannot be read (bundle AX-5.3): every door closed, a copy kept beside it, and the
        // reading's own line of the log names the member used twice, never an entry inside it. The start writes
        // nothing and goes on, with no line of its own: not that it could not read the file, not that it took
        // anything out or failed to.
        const string Text = """{"apps": 1, "apps": {"zz-twice": {"read": true, "control": true}}}""";
        const string NotRead = "axKit Tools: mcp.json could not be read at this start (ArgumentException), so nothing was taken out of it or written; the start goes on.";
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", Text);
        File.SetLastWriteTimeUtc(file, Earlier);
        var read = McpAccess.Load(file);
        Assert.Empty(read.Apps);
        Assert.False(McpAccess.AnyReadIn(read));
        // The file's path as a normal log writes every path, its kind and its name's length (bundle AX-5.1a).
        Assert.Contains($"{LogNames.File(file, detailed: false)}: it names \"apps\" twice.", LogText(), StringComparison.Ordinal);
        Assert.True(File.Exists(file + ".bad"));
        var lines = new[] { NotRead, McpAccess.TakenOutAtStart, McpAccess.NotTakenOutAtStart }.Select(LinesLogged).ToList();

        Assert.False(McpAccess.OnlyStandardAtStart(file));

        Assert.Equal(Text, File.ReadAllText(file));
        Assert.Equal(Earlier, File.GetLastWriteTimeUtc(file));
        Assert.Equal(lines, new[] { NotRead, McpAccess.TakenOutAtStart, McpAccess.NotTakenOutAtStart }.Select(LinesLogged).ToList());
        Assert.DoesNotContain("zz-twice", LogText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_start_calls_it_once_as_the_statement_right_after_the_folders_are_taken_over()
    {
        // The line comments go first, so that a call commented out is no call; and the call stands as a statement of
        // its own right after AppPaths.TakeOverUserFolders(), before anything reads a setting: under no condition
        // of its own, and nowhere else in the file.
        var whole = WithoutComments(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit", "Program.cs")));
        var start = WithoutComments(SourceTexts.Member("src/AxKit/Program.cs", "private static void Start(string[] args)", bodyOnly: true));
        Assert.Matches(@"AppPaths\.TakeOverUserFolders\(\);\s*AxKit\.Core\.Mcp\.McpAccess\.OnlyStandardAtStart\(\);", start);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(whole, @"OnlyStandardAtStart\("));
    }

    /// <summary>A source's text without its line comments (HotkeyRegisteredFirstTests' way).</summary>
    private static string WithoutComments(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text.ReplaceLineEndings("\n"), "//.*$", string.Empty, System.Text.RegularExpressions.RegexOptions.Multiline);

    /// <summary>How many lines of the test process's log end with <paramref name="sentence"/>.</summary>
    private static int LinesLogged(string sentence) =>
        LogText().Split('\n').Count(line => line.TrimEnd('\r').EndsWith(sentence, StringComparison.Ordinal));

    /// <summary>The test process's log, read beside whatever test is writing a line to it at the moment.</summary>
    private static string LogText()
    {
        if (!File.Exists(Log.FilePath))
        {
            return string.Empty;
        }

        using var stream = new FileStream(Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

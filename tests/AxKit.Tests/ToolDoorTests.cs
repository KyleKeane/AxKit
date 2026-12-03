using System.ComponentModel;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The doors of the lock-down of 2026-12-03 (docs/axKit/mcp.md MC-7, <see cref="ToolDoor"/>, <see cref="ToolScope"/>):
/// each door refuses in a run through axKit Tools the user was not asked about and passes in a run he allowed and in his
/// own work; the settings door refuses in both runs through the tools; and, read off the sources, every write of a file
/// in src sits in a member that asks a door or is one listed here with its reason, every use of the clipboard is the
/// one piece's, and the run is set in one place alone. A new write, a new clipboard call or a second setter fails here
/// until it is judged.
/// </summary>
public sealed class ToolDoorTests
{
    private static T InRun<T>(ToolRunState state, Func<T> work, List<string>? said = null) =>
        ToolScope.Run(new ToolRun(state, "Claude", said is null ? null : said.Add), work);

    private static void InRun(ToolRunState state, Action work, List<string>? said = null) =>
        InRun(state, () =>
        {
            work();
            return 0;
        }, said);

    [Fact]
    public void Each_door_refuses_only_in_a_run_the_user_was_not_asked_about()
    {
        foreach (var door in Enum.GetValues<Door>())
        {
            Assert.Null(ToolDoor.Check(door));
            Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.Check(door)));
            Assert.Equal(ToolDoor.Refusal(door), InRun(ToolRunState.Unasked, () => ToolDoor.Check(door)));
        }

        Assert.Equal("Not done: a run through axKit Tools that the user was not asked about never writes a file.", ToolDoor.Refusal(Door.WriteFile));
        Assert.Equal("Not done: a run through axKit Tools that the user was not asked about never starts a program.", ToolDoor.Refusal(Door.StartProgram));
        Assert.Equal("Not done: a run through axKit Tools that the user was not asked about never reaches the network.", ToolDoor.Refusal(Door.Network));
        Assert.Equal("Not done: a run through axKit Tools that the user was not asked about never reads the clipboard.", ToolDoor.Refusal(Door.ReadClipboard));
        Assert.Equal("Not done: a run through axKit Tools that the user was not asked about never changes the clipboard.", ToolDoor.Refusal(Door.WriteClipboard));
        Assert.Equal("Not done: a run through axKit Tools that the user was not asked about never sends text to a program.", ToolDoor.Refusal(Door.SendToProgram));
    }

    [Fact]
    public void A_refusal_is_said_once_a_run_and_kept_for_the_answer()
    {
        var said = new List<string>();
        var run = new ToolRun(ToolRunState.Unasked, "Claude", said.Add);
        ToolScope.Run(run, () =>
        {
            ToolDoor.Check(Door.Network);
            ToolDoor.Check(Door.Network);
            ToolDoor.Check(Door.StartProgram);
            return 0;
        });
        Assert.Equal([ToolDoor.Refusal(Door.Network), ToolDoor.Refusal(Door.StartProgram)], said);
        Assert.Equal(said, run.Refusals);
        Assert.Equal(ToolRunState.Outside, ToolScope.State);
    }

    [Fact]
    public void The_run_flows_into_a_task_and_ends_with_its_scope()
    {
        var inTask = InRun(ToolRunState.Unasked, () => Task.Run(() => ToolScope.State).Result);
        Assert.Equal(ToolRunState.Unasked, inTask);

        // A thread started unsafe (a console's reader) begins outside every run.
        var onThread = ToolRunState.Unasked;
        InRun(ToolRunState.Allowed, () =>
        {
            var thread = new Thread(() => onThread = ToolScope.State);
            thread.UnsafeStart();
            thread.Join();
        });
        Assert.Equal(ToolRunState.Outside, onThread);

        Assert.Throws<InvalidOperationException>(() => InRun(ToolRunState.Unasked, () => throw new InvalidOperationException()));
        Assert.Equal(ToolRunState.Outside, ToolScope.State);
    }

    [Fact]
    public void The_throwing_doors_throw_what_their_callers_already_expect()
    {
        Assert.Equal(ToolDoor.Refusal(Door.StartProgram), Assert.Throws<Win32Exception>(() => InRun(ToolRunState.Unasked, ToolDoor.StartProgram)).Message);
        Assert.Equal(ToolDoor.Refusal(Door.Network), Assert.Throws<HttpRequestException>(() => InRun(ToolRunState.Unasked, ToolDoor.Network)).Message);
        Assert.Equal(ToolDoor.Refusal(Door.WriteFile), Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Unasked, () => ToolDoor.WriteFile(@"C:\work\notes.md"))).Message);
        InRun(ToolRunState.Allowed, ToolDoor.StartProgram);
        InRun(ToolRunState.Allowed, ToolDoor.Network);
        ToolDoor.StartProgram();
        ToolDoor.Network();
    }

    [Fact]
    public void Settings_are_refused_in_every_run_through_the_tools()
    {
        Assert.Null(ToolDoor.SettingsCheck());
        Assert.Equal(ToolDoor.SettingsRefusal, InRun(ToolRunState.Unasked, ToolDoor.SettingsCheck));
        Assert.Equal(ToolDoor.SettingsRefusal, InRun(ToolRunState.Allowed, ToolDoor.SettingsCheck));
        Assert.Equal("Not done: settings are changed by the user, never through axKit Tools.", ToolDoor.SettingsRefusal);
    }

    [Fact]
    public void A_programs_question_is_answered_by_the_user_alone()
    {
        // L1 of the second look at c48220bd: refused in both runs through the tools, as settings are.
        Assert.Null(ToolDoor.QuestionCheck());
        Assert.Equal(ToolDoor.QuestionRefusal, InRun(ToolRunState.Unasked, ToolDoor.QuestionCheck));
        Assert.Equal(ToolDoor.QuestionRefusal, InRun(ToolRunState.Allowed, ToolDoor.QuestionCheck));
        Assert.Equal("Not done: what a program asks the user is answered by the user, never through axKit Tools.", ToolDoor.QuestionRefusal);

        // axClaude's stream: the answer and the one caller of the request's Answer for it ask the door first; the
        // interrupt's no on a waiting question too.
        var stream = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxClaude", "MainForm.Stream.cs")).ReplaceLineEndings("\n");
        foreach (var declaration in new[] { "private void StreamAnswer(string given)\n    {\n", "private void StreamAnswered(StreamAsking asking, string? answer)\n    {\n" })
        {
            var start = stream.IndexOf(declaration, StringComparison.Ordinal);
            Assert.True(start >= 0, declaration);
            var body = stream[(start + declaration.Length)..];
            Assert.StartsWith("if (ToolDoor.QuestionCheck() is not null)", Regex.Replace(body, @"^(\s*//[^\n]*\n)*\s*", string.Empty), StringComparison.Ordinal);
        }

        // Every answer to a request goes through StreamAnswered, but the relay's no to a question that cannot be read.
        var answers = Regex.Matches(stream, @"\brequest\.Answer\(").Count;
        Assert.Equal(2, answers);
        Assert.Contains("request.Answer(ClaudeCodeStream.DenyAnswer(AskRelay.NotReadWords));", stream, StringComparison.Ordinal);
        Assert.Contains("if (ToolDoor.QuestionCheck() is not null)\n            {\n                return;\n            }\n\n            UserActedNow();\n            StreamAnswered(asking, StreamAsking.Refusal());", stream, StringComparison.Ordinal);
    }

    [Fact]
    public void A_write_in_axKits_own_folders_is_refused_in_every_run_through_the_tools()
    {
        // M2 of the second look at c48220bd: the settings folder and the local folder are the test process's own
        // (TestToolPaths), so nothing of the user's is reached.
        var settings = Path.Combine(ToolPaths.Folders.SettingsFolder, "axDown.json");
        var log = Path.Combine(ToolPaths.Folders.LocalFolder, "logs", "axDown.log");
        var other = @"C:\work\notes.md";

        Assert.Null(ToolDoor.WriteCheck(settings));
        Assert.Null(ToolDoor.WriteCheck(other, settings, log));
        foreach (var state in new[] { ToolRunState.Allowed, ToolRunState.Unasked })
        {
            Assert.Equal(ToolDoor.SettingsRefusal, InRun(state, () => ToolDoor.WriteCheck(settings)));
            Assert.Equal(ToolDoor.SettingsRefusal, InRun(state, () => ToolDoor.WriteCheck(log)));
            // A move or a copy with axKit's folders on either side, and every spelling of them.
            Assert.Equal(ToolDoor.SettingsRefusal, InRun(state, () => ToolDoor.WriteCheck(other, other, settings)));
            Assert.Equal(ToolDoor.SettingsRefusal, InRun(state, () => ToolDoor.WriteCheck(settings + "::$DATA")));
            Assert.Equal(ToolDoor.SettingsRefusal, InRun(state, () => ToolDoor.WriteCheck(@"\\?\" + settings)));
            Assert.Equal(ToolDoor.SettingsRefusal, InRun(state, () => ToolDoor.WriteCheck(Path.Combine(ToolPaths.Folders.SettingsFolder, "sub", "..", "consent.json"))));
        }

        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.WriteCheck(other)));
        Assert.Equal(ToolDoor.Refusal(Door.WriteFile), InRun(ToolRunState.Unasked, () => ToolDoor.WriteCheck(other)));

        // A file axKit writes for itself at a place it chose passes a run the user allowed, never an unasked one.
        InRun(ToolRunState.Allowed, () => ToolDoor.WriteOwnFile(log));
        Assert.Equal(ToolDoor.Refusal(Door.WriteFile), Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Unasked, () => ToolDoor.WriteOwnFile(log))).Message);
        Assert.Equal(ToolDoor.SettingsRefusal, Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Allowed, () => SafeFile.WriteAllText(settings, "x"))).Message);
        Assert.False(File.Exists(settings));
    }

    [Fact]
    public void Every_write_helper_asks_its_door_in_a_run_the_user_was_not_asked_about()
    {
        // One by one, in a run the user was not asked about: nothing is made, moved or written (F of the second look at c48220bd).
        using var temp = new TempFolder("tooldoor-helpers");
        var file = Path.Combine(temp.Path, "notes.txt");
        File.WriteAllText(file, "mine");
        var refusal = ToolDoor.Refusal(Door.WriteFile);
        void Refused(Action write) =>
            Assert.Equal(refusal, Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Unasked, write)).Message);

        Refused(() => AxFile.Core.FileOperations.CreateFolder(temp.Path, "made"));
        Assert.False(Directory.Exists(Path.Combine(temp.Path, "made")));
        Refused(() => AxFile.Core.FileOperations.CreateFile(temp.Path));
        Refused(() => AxFile.Core.FileOperations.Rename(file, "renamed.txt"));
        Assert.True(File.Exists(file));
        Refused(() => AxFile.Core.Archives.Compress([file], temp.Path));
        Refused(() => AxKit.Core.Conversion.ListConversion.KeepCopy(temp.Path, Path.Combine(temp.Path, "copy")));
        Refused(() => new AxKit.Core.Pty.StreamRecorder(Path.Combine(temp.Path, "recording.vt")).Dispose());
        Refused(() => SafeFile.WriteAllText(file, "unasked"));
        Refused(() => TextDocument.Empty().Write(file, "unasked"));
        Assert.False(InRun(ToolRunState.Unasked, () => AxChatLocal.Core.ChatKeys.Keep(Path.Combine(temp.Path, "keys"), new Uri("http://127.0.0.1:8080/"), "key")));
        Assert.False(Directory.Exists(Path.Combine(temp.Path, "keys")));

        // The shell's operations give the refusal back as their reason; nothing moves.
        var reason = InRun(ToolRunState.Unasked, () => AxFile.Core.FileOperations.CopyOrMoveAsync([file], [Path.Combine(temp.Path, "moved.txt")], move: true).Result);
        Assert.Equal(refusal, reason);
        Assert.Equal(["notes.txt"], Directory.GetFileSystemEntries(temp.Path).Select(Path.GetFileName));
        Assert.Equal("mine", File.ReadAllText(file));
    }

    [Fact]
    public void The_run_flows_into_a_windows_BeginInvoke()
    {
        // A command run for a tool often finishes in a BeginInvoke of the window: the run goes with it, so that its doors still hold there.
        ToolRunState? inside = null;
        ToolRunState? outside = null;
        var thread = new Thread(() =>
        {
            using var form = new System.Windows.Forms.Form { ShowInTaskbar = false };
            _ = form.Handle;
            InRun(ToolRunState.Unasked, () => form.BeginInvoke(() => inside = ToolScope.State));
            form.BeginInvoke(() => outside = ToolScope.State);
            var until = DateTime.UtcNow.AddSeconds(10);
            while ((inside is null || outside is null) && DateTime.UtcNow < until)
            {
                System.Windows.Forms.Application.DoEvents();
                Thread.Sleep(5);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Equal(ToolRunState.Unasked, inside);
        Assert.Equal(ToolRunState.Outside, outside);
    }

    /// <summary>The members that call the door of a file axKit writes for itself (<see cref="ToolDoor.WriteOwnFile"/>, <see cref="SafeFile.WriteOwnText"/>), each at a place axKit chose, never a tool's path.</summary>
    private static readonly (string File, string Member)[] OwnFileWriters =
    [
        ("src/AxKit.Core/SafeFile.cs", "WriteOwnText"),
        ("src/AxKit.Forms/TextEditorForm.Viewer.cs", "ReadClipboardPicture"),
        ("src/AxChatLocal/ChatForm.Server.cs", "Launch"),
        ("src/AxMCP/MCPForm.cs", "OpenLastResult"),
    ];

    [Fact]
    public void A_file_axKit_writes_for_itself_is_a_closed_list()
    {
        var found = new List<(string, string)>();
        foreach (var (file, lines) in Sources())
        {
            if (file == "src/AxKit.Core/ToolDoor.cs")
            {
                continue;
            }

            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("ToolDoor.WriteOwnFile(", StringComparison.Ordinal) || lines[i].Contains("SafeFile.WriteOwnText(", StringComparison.Ordinal))
                {
                    found.Add((file, MemberAt(lines, i).Member));
                }
            }
        }

        Assert.Equal(OwnFileWriters.OrderBy(entry => entry.File + entry.Member, StringComparer.Ordinal), found.Distinct().OrderBy(entry => entry.Item1 + entry.Item2, StringComparer.Ordinal));
    }

    [Fact]
    public void A_file_is_written_by_the_user_and_an_allowed_run_and_never_by_an_unasked_one()
    {
        using var temp = new TempFolder("tooldoor");
        var path = Path.Combine(temp.Path, "a.txt");
        SafeFile.WriteAllText(path, "mine");
        Assert.Equal("mine", File.ReadAllText(path));
        InRun(ToolRunState.Allowed, () => SafeFile.WriteAllText(path, "allowed"));
        Assert.Equal("allowed", File.ReadAllText(path));
        var refused = Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Unasked, () => SafeFile.WriteAllText(path, "unasked")));
        Assert.Equal(ToolDoor.Refusal(Door.WriteFile), refused.Message);
        Assert.Equal("allowed", File.ReadAllText(path));

        // TextDocument's save goes through the same door; an item's edit through Changes passes it (Ctrl+Z undoes it).
        Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Unasked, () => TextDocument.Empty().Write(path, "unasked")));
        var item = Path.Combine(temp.Path, "list", "item.txt");
        InRun(ToolRunState.Unasked, () => Changes.Apply([FileChange.Write(item, null, "an item")]));
        Assert.Equal("an item", File.ReadAllText(item));
    }

    [Fact]
    public void A_settings_change_in_a_run_through_the_tools_writes_the_window_place_alone()
    {
        using var temp = new TempFolder("tooldoor");
        var path = Path.Combine(temp.Path, "axDown.json");
        Assert.True(SettingsFile.Change<PlainSettings>(path, settings => settings.Word = "mine"));
        Assert.False(InRun(ToolRunState.Unasked, () => SettingsFile.Change<PlainSettings>(path, settings => settings.Word = "unasked")));
        Assert.False(InRun(ToolRunState.Allowed, () => SettingsFile.Change<PlainSettings>(path, settings => settings.Word = "allowed")));
        Assert.Equal("mine", SettingsFile.Load<PlainSettings>(path, out _).Word);

        // The window's place passes, whoever moved the window; the place and a setting together do not.
        Assert.True(InRun(ToolRunState.Unasked, () => SettingsFile.Change<PlainSettings>(path, settings => settings.Window = new WindowPlacement { X = 5, Y = 6, Width = 300, Height = 200 })));
        Assert.Equal(5, SettingsFile.Load<PlainSettings>(path, out _).Window!.X);
        Assert.False(InRun(ToolRunState.Allowed, () => SettingsFile.Change<PlainSettings>(path, settings =>
        {
            settings.Window = new WindowPlacement { X = 9 };
            settings.Word = "both";
        })));
        Assert.Equal("mine", SettingsFile.Load<PlainSettings>(path, out _).Word);
    }

    [Fact]
    public void Only_the_window_place_differing_is_told_apart_from_a_setting()
    {
        Assert.True(SettingsFile.OnlyPlaceDiffers("{\"word\":\"a\"}", "{\"word\":\"a\",\"window\":{\"x\":1}}"));
        Assert.True(SettingsFile.OnlyPlaceDiffers("{\"word\":\"a\"}", "{\"word\":\"a\"}"));
        Assert.False(SettingsFile.OnlyPlaceDiffers("{\"word\":\"a\"}", "{\"word\":\"b\"}"));
        Assert.False(SettingsFile.OnlyPlaceDiffers("{\"word\":\"a\"}", "{\"word\":\"a\",\"other\":1}"));
    }

    /// <summary>A settings class of the test's own, with the window's place.</summary>
    private sealed class PlainSettings : WindowSettings
    {
        public string Word { get; set; } = string.Empty;

        public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<PlainSettings>(path, change);
    }

    /// <summary>
    /// The calls that write a file, delete or move one, or make a folder: File's and Directory's, a stream opened for
    /// writing (File.OpenWrite, File.Open or a FileStream with a mode or an access that writes), a FileInfo's or a
    /// DirectoryInfo's (MoveTo, CopyTo, Delete, Create and the rest, on an object whose name says it is one), a picture's
    /// Save, an archive opened to create or update and its entries written out, the registry's writes, and the
    /// shell's and Windows' own file operations (SHFileOperation, IFileOperation, MoveFileEx and its kin). The second
    /// look at c48220bd, F: File.OpenWrite, File.Open, the Info classes, Image.Save, ZipFile.Open, the registry and the
    /// shell went unseen until then.
    /// </summary>
    private static readonly Regex Write = new(
        @"\bFile\.(Write\w*|Append\w*|Create\w*|Copy|Move|Replace|Delete|SetAttributes|SetLastWriteTime\w*|OpenWrite|Encrypt|Decrypt|SetUnixFileMode)\b"
        + @"|\bFile\.Open\([^;]*(FileMode\.(Create\w*|Append|OpenOrCreate|Truncate)|FileAccess\.(Write|ReadWrite))"
        + @"|\bDirectory\.(CreateDirectory|Delete|Move|CreateSymbolicLink|CreateTempSubdirectory)\b"
        + @"|\bnew\s+(StreamWriter)\b|\bnew\s+FileStream\b[^;]*(FileMode\.(Create\w*|Append|OpenOrCreate|Truncate)|FileAccess\.(Write|ReadWrite))"
        + @"|\b\w*(Info|info|Entry|entry|Folder|folder|Directory|directory|Dir|dir)\.(MoveTo|CopyTo|Delete|Create|CreateSubdirectory|CreateText|AppendText|OpenWrite|Replace|Encrypt|Decrypt|CreateAsSymbolicLink|Refresh)\(\s*[^)]*\)\s*;"
        + @"|\bnew\s+(FileInfo|DirectoryInfo)\([^)]*\)\.(MoveTo|CopyTo|Delete|Create\w*|AppendText|OpenWrite|Replace)\b"
        + @"|\b\w*(Image|image|Bitmap|bitmap|Picture|picture|Icon|icon|Shot|shot)\w*\.Save\("
        + @"|\bZipFile\.(CreateFromDirectory|ExtractToDirectory)\b|\bZipFile\.Open\([^;]*ZipArchiveMode\.(Create|Update)|\bnew\s+ZipArchive\([^;]*ZipArchiveMode\.(Create|Update)|\.(ExtractToFile|ExtractToDirectory|CreateEntryFromFile)\("
        + @"|\.(SetValue|CreateSubKey|DeleteValue|DeleteSubKey\w*|DeleteTree)\("
        + @"|\b(SHFileOperation\w*|MoveFile\w*|CopyFile\w*|DeleteFile\w*|ReplaceFile\w*|CreateHardLink\w*|CreateSymbolicLink\w*|SetFileAttributes\w*|RemoveDirectory\w*|CreateDirectoryW)\(|\bIFileOperation\b",
        RegexOptions.CultureInvariant);

    /// <summary>The calls of a write's door: the door of a write of files, with its paths (M2), the settings door of a writer of settings, and the quiet skip of a write that only keeps a read going.</summary>
    private static readonly string[] WriteDoors =
        ["ToolDoor.WriteFile(", "ToolDoor.WriteCheck(", "ToolDoor.WriteOwnFile(", "ToolDoor.SettingsRefused(", "ToolDoor.Skips(Door.WriteFile)", "ToolDoor.Check(Door.WriteFile)"];

    /// <summary>A member's declaration line, at a class's or a nested class's indentation.</summary>
    private static readonly Regex Declaration = new(
        @"^( {4}| {8})(public|private|internal|protected)\b[^=;]*?\b(?<name>\w+)(<[^>()]*>)?\(",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// The members that write a file without asking a door, each with why (the lock-down of 2026-12-03, point 3): the
    /// named exceptions of <see cref="ToolDoor.Exceptions"/>, the door's own piece, and code that never runs in a run
    /// through axKit Tools (the process's start, the automation's runner, a test run's own folders). File and member.
    /// </summary>
    private static readonly (string File, string Member, string Why)[] Judged =
    [
        ("src/AxKit.Core/Changes.cs", "UndoParts", "named exception: an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Changes.cs", "WriteOrRemove", "named exception: an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Changes.cs", "MovePath", "named exception: an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Log.cs", "Write", "named exception: the log"),
        ("src/AxKit.Core/Events/EventLogger.cs", "Write", "named exception: the log of events"),
        ("src/AxTask/TaskForm.History.cs", "RecordHistory", "named exception: a list's history of changes, written with an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Mcp/McpAudit.cs", "Write", "named exception: the AI tools' own log"),
        ("src/AxKit.Core/SafeFile.cs", "Write", "the door's own piece: the door is asked in WriteAllBytes, and WritePastDoor is for the named exceptions"),
        ("src/AxKit.Core/SafeFile.cs", "PutInPlace", "the door's own piece"),
        ("src/AxKit.Core/SafeFile.cs", "TryDelete", "the door's own piece: its temporary file"),
        ("src/AxKit.Core/SettingsFile.cs", "Change", "the settings door, asked in the member, and the window's place past it"),
        ("src/AxKit.Core/SettingsFile.cs", "KeepBadCopy", "the copy of an unreadable settings file beside it, made by any read of it; nothing of the settings changes"),
        ("src/AxKit.Core/FileCase.cs", "Match", "a settings file's name given the case its path has, on a read; nothing in it changes"),
        ("src/AxClip.Core/ClipSettings.cs", "RemoveCopyBeside", "an earlier version's kept history removed from beside the settings file as they are read (CP-D5)"),
        ("src/AxKit/Program.cs", "Start", "the process's start, before any window or tool"),
        ("src/AxKit/Program.cs", "DeleteOldProgramFiles", "the process's start, before any window or tool: the program files an update left behind"),
        ("src/AxKit.Core/AppPaths.cs", "TakeOverFolder", "the process's start: an earlier version's folder moved, before any window"),
        ("src/AxKit.Core/StoreFirstStart.cs", "Mark", "the process's start in the Store's copy"),
        ("src/AxKit.Forms/AutomationChannel.cs", "Serve", "a pipe, not a file"),
        ("src/AxKit.Forms/McpBroker.cs", "Run", "a pipe, not a file"),
        ("src/AxKit.Forms/McpBroker.cs", "Exchange", "a pipe, not a file"),
        ("src/AxKit.Forms/McpChannel.cs", "Answer", "a pipe, not a file"),
        ("src/AxClaude.Core/Streaming/AskRelay.cs", "Run", "a pipe, not a file"),
        ("src/AxClaude.Core/Streaming/StreamHost.cs", "WriteInput", "a program's standard input, not a file; the send door is in StreamHost.Write"),
        ("src/AxAutomate.Core/Window.cs", "Window", "a pipe, not a file"),
        ("src/AxAutomate/AutomateForm.Run.cs", "RunJobs", "a workflow run's own folder under the temporary path; the run is started by an act command, which asks"),
        ("src/AxAutomate.Core/FailedLogs.cs", "Keep", "a workflow run's own logs under the temporary path"),
        ("src/AxAutomate.Core/FailedLogs.cs", "Prune", "a workflow run's own logs under the temporary path"),
        ("src/AxAutomate.Core/Run.cs", "StepOf", "a workflow run's own folder under the temporary path"),
        ("src/AxAutomate.Core/Run.cs", "WriteSilence", "a workflow run's own folder under the temporary path"),
        ("src/AxGit.Core/GitTrust.cs", "EmptyHooksFolder", "axGIT's own empty folder of hooks under the temporary path, made for a git run, which the program door holds (ProcessRun)"),
        ("src/AxGit.Core/GitTrust.cs", "ReleaseHooksFolder", "axGIT's own empty folder of hooks under the temporary path, removed after a git run"),
        ("src/AxKit.Core/ClaudeCodeProgram.cs", "WriteNoHooksSettings", "a configuration in axKit's local folder written right before Claude Code starts, which the program door holds (ProcessRun, PtyHost)"),
        ("src/AxKit.Core/Mcp/McpClaudeCode.cs", "WriteConfig", "a configuration in axKit's local folder written right before Claude Code starts, which the program door holds"),
        ("src/AxClaude.Core/Hooks/ClaudeCodeHooks.cs", "WriteSettings", "a configuration in axKit's local folder written right before Claude Code starts, which the program door holds"),
        ("src/AxClaude.Core/Streaming/AskRelay.cs", "WriteConfig", "a configuration in axKit's local folder written right before Claude Code starts, which the program door holds"),
        ("src/AxClaude.Core/Privacy/GitExclude.cs", "Update", "axClaude's own patterns in the project's .git/info/exclude, written as a session starts, which the program door holds"),
        ("src/AxKit.Core/Ai/AiDocumentation.cs", "Write", "AI help's guides in Claude's working folder, written right before a question, whose program the program door holds"),
        ("src/AxKit.Core/Ai/AiFolderCheck.cs", "MovedAside", "AI help's snapshot of the working folder's files, written after the user's own yes"),
        ("src/AxKit.Core/Ai/AiSettings.cs", "EnsureWorkingFolder", "Claude's working folder made right before a question, whose program the program door holds"),
        ("src/AxFile.Core/Archives.cs", "Add", "an entry written into the archive Compress is making, whose door Compress asked with the archive's path and its temporary one"),
        ("src/AxFile.Core/FileOperations.cs", "SHFileOperationW", "the shell's file operation declared; its one caller, RunShellOperation, asks ToolDoor.WriteCheck with every source and destination"),
        ("src/AxKit.Core/SignInStart.cs", "Apply", "the Run key, a setting: the settings door (ToolDoor.SettingsCheck) is asked in the member, before the key is opened"),
        ("src/AxKit.Core/Pty/PtyHost.cs", "Start", "the pseudo console's input pipe, not a file; the send door is asked where text is written to it"),
    ];

    [Fact]
    public void Every_write_of_a_file_asks_a_door_or_is_judged()
    {
        var unjudged = new List<string>();
        var seen = new HashSet<(string, string)>();
        foreach (var (file, lines) in Sources())
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (!Write.IsMatch(lines[i]))
                {
                    continue;
                }

                var (member, start) = MemberAt(lines, i);
                var body = string.Join("\n", lines[start..(i + 1)]);
                seen.Add((file, member));
                // The door of a write, never any text of ToolDoor's (a settings check or a path check is no write's door).
                if (WriteDoors.Any(door => body.Contains(door, StringComparison.Ordinal)) || Judged.Any(entry => entry.File == file && entry.Member == member))
                {
                    continue;
                }

                unjudged.Add($"{file}:{i + 1} {member}");
            }
        }

        var gone = Judged.Where(entry => !seen.Contains((entry.File, entry.Member))).Select(entry => $"{entry.File} {entry.Member} (judged, no write there now)");
        Assert.True(unjudged.Count == 0 && !gone.Any(),
            "A write of a file asks its door in its member, before the write (ToolDoor.WriteFile or WriteCheck with every path it changes), or is judged here with its reason (docs/axKit/mcp.md MC-7): "
            + string.Join("; ", unjudged.Distinct().Concat(gone)));
    }

    [Fact]
    public void Every_use_of_the_clipboard_is_the_one_piece()
    {
        var found = new List<string>();
        foreach (var (file, lines) in Sources())
        {
            if (file == "src/AxKit.Forms/AxClipboard.cs")
            {
                continue;
            }

            for (var i = 0; i < lines.Length; i++)
            {
                if (Regex.IsMatch(lines[i], @"\bClipboard\.(Get|Set|Clear|Contains)\w*\(|\.(Cut|Copy|Paste)\(\)\s*;"))
                {
                    var (member, start) = MemberAt(lines, i);
                    var body = string.Join("\n", lines[start..(i + 1)]);
                    if (!body.Contains("ToolDoor.", StringComparison.Ordinal))
                    {
                        found.Add($"{file}:{i + 1} {member}");
                    }
                }
            }
        }

        Assert.True(found.Count == 0,
            "The clipboard is read and changed through AxKit.Forms/AxClipboard alone, whose doors refuse a run through axKit Tools the user was not asked about, or after a door in the member: "
            + string.Join("; ", found));
    }

    [Fact]
    public void An_app_starts_freely_outside_a_run_and_in_an_allowed_one()
    {
        // Outside a run and in a run the user allowed, every app starts, with a path or not; in a run he was not asked
        // about only what axkit_open starts without a question (that reads the doors' file, so it is held from the
        // sources below, not here).
        Assert.Null(ToolDoor.AppStart(Dispatch.AxClaude, [@"C:\work"]));
        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(Dispatch.AxClaude, [@"C:\work"])));
        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(Dispatch.AxDown, [@"C:\work\notes.md"])));
    }

    [Fact]
    public void Settings_menus_and_app_starts_ask_their_doors_where_they_are_made()
    {
        var forms = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms");
        string Member(string file, string declaration)
        {
            var text = File.ReadAllText(Path.Combine(forms, file)).ReplaceLineEndings("\n");
            var start = text.IndexOf(declaration, StringComparison.Ordinal);
            Assert.True(start >= 0, $"{file}: {declaration}");
            var end = text.IndexOf("\n    }\n", start, StringComparison.Ordinal);
            return text[start..end];
        }

        // A new window of an app asks the app-start door before the process starts (point 7).
        var startKept = Member("WindowMenu.cs", "public static Process? StartKept(");
        Assert.InRange(startKept.IndexOf("ToolDoor.AppStart(verb, arguments)", StringComparison.Ordinal), 0, startKept.IndexOf("Process.Start(info)", StringComparison.Ordinal));
        // A change of settings asks the settings door before anything changes, in the window or the file (point 4).
        var change = Member("AxKitForm.cs", "protected bool ChangeSettings<T>(");
        Assert.InRange(change.IndexOf("ToolDoor.SettingsCheck() is not null", StringComparison.Ordinal), 0, change.IndexOf("change((T)Settings);", StringComparison.Ordinal));
        // Options is withheld whole, in the one place that withholds the axKit and Window menus, and every toggle too.
        Assert.Contains("CommandPalette.NeverForAiTools(options), CommandPalette.NeverForAiTools(window), CommandPalette.NeverForAiTools(CreateAxKitMenu())", Member("AxKitForm.cs", "protected void PlaceMenuBar("), StringComparison.Ordinal);
        Assert.Contains("CommandPalette.NeverForAiTools(CommandPalette.Marked(new ToolStripMenuItem(text) { CheckOnClick = true", Member("AxKitForm.cs", "protected ToolStripMenuItem Toggle("), StringComparison.Ordinal);
    }

    [Fact]
    public void The_run_is_set_in_one_place_alone()
    {
        var setters = new List<string>();
        foreach (var (file, lines) in Sources())
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("ToolScope.Run(", StringComparison.Ordinal) || (lines[i].Contains("AsyncLocal<ToolRun", StringComparison.Ordinal) && file != "src/AxKit.Core/ToolScope.cs"))
                {
                    setters.Add($"{file}:{i + 1} {MemberAt(lines, i).Member}");
                }
            }
        }

        Assert.Equal(["src/AxKit.Forms/AxKitForm.Mcp.cs InToolRun"], setters.Select(setter => Regex.Replace(setter, @":\d+ ", " ")));
    }

    /// <summary>The member a line is in: the nearest declaration above it, and its line.</summary>
    private static (string Member, int Start) MemberAt(string[] lines, int index)
    {
        for (var i = index; i >= 0; i--)
        {
            var match = Declaration.Match(lines[i]);
            if (match.Success)
            {
                return (match.Groups["name"].Value, i);
            }
        }

        return ("(file)", 0);
    }

    /// <summary>The C# files of src, bin and obj left out, comment lines blanked so the numbers stay.</summary>
    private static IEnumerable<(string File, string[] Lines)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
            if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal))
            {
                continue;
            }

            yield return (relative, [.. File.ReadLines(path).Select(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal) ? string.Empty : line)]);
        }
    }
}

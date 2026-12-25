using System.ComponentModel;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The doors of axKit Tools (docs/axKit/mcp.md MC-7, <see cref="ToolDoor"/>, <see cref="ToolScope"/>): each door
/// refuses in a run through axKit Tools the user was not asked about and passes in a run he allowed and in his own
/// work; the settings door refuses in both runs through the tools; and, read off the sources, every write of a file in
/// src sits in a member that asks a door or is one listed here with its reason, every use of the clipboard is the one
/// piece's, and the run is set in one place alone. A new write, a new clipboard call or a second setter fails here
/// until it is judged.
/// </summary>
[Trait("Holds", "tools-door")]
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
    public void A_sensitive_apps_file_is_never_handed_to_Windows_in_a_run_through_the_tools()
    {
        // The user's own Enter on his database passes; in a run through the tools it is refused, allowed or not, and in
        // any spelling of the extension; a file no sensitive app opens passes in every run.
        const string refusal = "Not done: a file of axPass is opened by the user, never through axKit Tools.";
        Assert.Null(ToolDoor.SensitiveFileCheck(@"C:\work\mine.kdbx"));
        Assert.Equal(refusal, InRun(ToolRunState.Unasked, () => ToolDoor.SensitiveFileCheck(@"C:\work\mine.kdbx")));
        Assert.Equal(refusal, InRun(ToolRunState.Allowed, () => ToolDoor.SensitiveFileCheck(@"C:\work\mine.kdbx")));
        Assert.Equal(refusal, InRun(ToolRunState.Allowed, () => ToolDoor.SensitiveFileCheck(@"C:\work\MINE.KDBX")));
        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.SensitiveFileCheck(@"C:\work\notes.txt")));
        Assert.Null(InRun(ToolRunState.Unasked, () => ToolDoor.SensitiveFileCheck(@"C:\work\list.json")));
        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.SensitiveFileCheck(@"C:\work\no extension")));

        // Every type a sensitive app opens is refused, so a later sensitive app with files of its own is held too.
        foreach (var app in Dispatch.Apps.Where(app => app.Sensitive))
        {
            foreach (var type in app.Types)
            {
                Assert.Equal(ToolDoor.SensitiveFileRefusal(app), InRun(ToolRunState.Allowed, () => ToolDoor.SensitiveFileCheck(@"C:\work\a" + type)));
            }
        }
    }

    [Fact]
    public void No_run_through_the_tools_starts_a_sensitive_app()
    {
        // The user's own start passes; in a run through the tools the door of an app's start refuses every sensitive
        // app, the user's yes to the command or not, with the words that say only the user opens it.
        foreach (var app in Dispatch.Apps.Where(app => app.Sensitive))
        {
            Assert.Null(ToolDoor.AppStart(app.Verb, []));
            Assert.Equal(McpRun.Closed(app.Verb), InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(app.Verb, [])));
            Assert.Equal(McpRun.Closed(app.Verb), InRun(ToolRunState.Unasked, () => ToolDoor.AppStart(app.Verb, [])));
        }

        Assert.Contains(Dispatch.Apps, app => app.Sensitive && app.Name == "axPass");
        Assert.Equal(McpRun.Closed(Dispatch.AxPass), InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(Dispatch.AxPass, [@"C:\work\mine.kdbx"])));
    }

    /// <summary>
    /// The members that start something through the Windows shell without asking the door of a sensitive app's file,
    /// each with why: what they start is never a file of the user's by its type.
    /// </summary>
    private static readonly (string File, string Member, string Why)[] NoFileOfTheUsers =
    [
        ("src/AxChatLocal.Core/FirewallRule.cs", "Add", "Windows PowerShell with axKit's own rule, as administrator"),
        ("src/AxFile.Core/UserPrograms.cs", "StartInfo", "a program the user added to Open with, the file its argument"),
        ("src/AxKit.Core/SignInStart.cs", "OpenWindowsStartupSettings", "Windows' own settings page"),
        ("src/AxKit.Forms/McpBroker.cs", "Open", "axKit itself, by its own program file"),
        ("src/AxKit.Forms/UpdateFlow.cs", "OpenStorePage", "the Store's page of axKit"),
        ("src/AxStart/AppsFolder.cs", "Start", "an entry of Windows' Start menu the user chose in axStart, whose window no tool runs a start in unasked"),
    ];

    [Fact]
    public void Every_file_handed_to_the_Windows_shell_asks_the_door_of_a_sensitive_apps_file()
    {
        // A file started with UseShellExecute goes to the program Windows has for it, which may be axKit and a sensitive
        // app: the member asks ToolDoor.SensitiveFileCheck before the start, or is listed above with why.
        var unheld = new List<string>();
        var seen = new HashSet<(string, string)>();
        foreach (var (file, lines) in Sources())
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (!WriteSites.CodeOf(lines[i]).Contains("UseShellExecute = true", StringComparison.Ordinal))
                {
                    continue;
                }

                var (member, start) = WriteSites.MemberAt(lines, i);
                seen.Add((file, member));
                var body = string.Join("\n", lines[start..(i + 1)]);
                if (!body.Contains("ToolDoor.SensitiveFileCheck(", StringComparison.Ordinal) && !NoFileOfTheUsers.Any(entry => entry.File == file && entry.Member == member))
                {
                    unheld.Add($"{file} {member}");
                }
            }
        }

        Assert.True(unheld.Count == 0, "A start through the Windows shell that does not ask ToolDoor.SensitiveFileCheck and is not listed with why:\n" + string.Join("\n", unheld));
        Assert.Contains(("src/AxFile/FileForm.Operations.cs", "OpenWithWindows"), seen);
        Assert.Empty(NoFileOfTheUsers.Where(entry => !seen.Contains((entry.File, entry.Member))).Select(entry => $"{entry.File} {entry.Member} (listed, no such start there now)"));
    }

    [Fact]
    public void A_programs_question_is_answered_by_the_user_alone()
    {
        // Refused in both runs through the tools, as settings are.
        Assert.Null(ToolDoor.QuestionCheck());
        Assert.Equal(ToolDoor.QuestionRefusal, InRun(ToolRunState.Unasked, ToolDoor.QuestionCheck));
        Assert.Equal(ToolDoor.QuestionRefusal, InRun(ToolRunState.Allowed, ToolDoor.QuestionCheck));
        Assert.Equal("Not done: what a program asks the user is answered by the user, never through axKit Tools.", ToolDoor.QuestionRefusal);

        // axChatCloud's stream: the answer and the one caller of the request's Answer for it ask the door first; the
        // interrupt's no on a waiting question too.
        var stream = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud", "MainForm.Stream.cs")).ReplaceLineEndings("\n");
        foreach (var declaration in new[] { "private void StreamAnswer(string given)\n    {\n", "private bool StreamAnswered(StreamAsking asking, string? answer)\n    {\n" })
        {
            var start = stream.IndexOf(declaration, StringComparison.Ordinal);
            Assert.True(start >= 0, declaration);
            var body = stream[(start + declaration.Length)..];
            Assert.StartsWith("if (ToolDoor.QuestionCheck() is not null)", Regex.Replace(body, @"^(\s*//[^\n]*\n)*\s*", string.Empty), StringComparison.Ordinal);
        }

        // Every answer to a question goes through StreamAnswered, but the no to a question that cannot be read and the
        // window's own yes (SR-103: what the user said yes to for this session, or full permission in the folder,
        // never a question of Claude's own or a plan, and set by no command of axKit Tools): the one writer of an
        // answer's line (its definition and its three calls), and no other line of an answer.
        Assert.Equal(4, Regex.Matches(stream, @"\bWriteAnswer\(").Count);
        Assert.Single(Regex.Matches(stream, @"\bClaudeCodeStream\.AnswerLine\("));
        Assert.Contains("WriteAnswer(asked.Text, ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.NotReadWords));", stream, StringComparison.Ordinal);
        Assert.Contains("WriteAnswer(requestId, answer);", stream, StringComparison.Ordinal);
        // The window's own yes, guard by guard (SR-103). No tool call, or one always asked (a place in axKit's own
        // folders, where the agreement itself is kept): never. The user's yes for this session: at once. Full
        // permission: only by the consent file's word read at this very use (SR-53), and only while it is still on in
        // the window when that word comes back; a question taken back meanwhile is answered by nothing.
        var own = SourceTexts.MemberOfText(stream, "private bool AllowedUnasked(StreamLine line, string requestId, StreamAsking asking)");
        var never = own.IndexOf("if (!asking.IsToolCall || asking.AlwaysAsked)\n        {\n            return false;\n        }", StringComparison.Ordinal);
        Assert.True(never >= 0 && never < own.IndexOf("_sessionYes", StringComparison.Ordinal) && never < own.IndexOf("FullPermission", StringComparison.Ordinal), "AllowedUnasked refuses what is never answered by itself before it asks about any yes");
        Assert.Contains("if (_sessionYes.Covers(asking.Ask))\n        {\n            AllowUnasked(requestId, asking, full: false);\n            return true;\n        }", own, StringComparison.Ordinal);
        Assert.Contains("if (!FullPermissionOn || _folder is not { } folder)\n        {\n            return false;\n        }", own, StringComparison.Ordinal);
        // The word is read on the chain of the window's consent work, after every withdrawal asked before it, and its
        // answer goes to FullPermissionRead alone, with the run it was asked on; a read that fails answers no, and an
        // answer that comes back to another run (a later one, whose question may bear the same id) answers nothing.
        // The question waits on that link with the working music (SPEC.md FR-7.9), which changes nothing of the answer.
        Assert.Contains("var run = _stream;\n        _fullPermissionReads.Add(requestId);\n        OnConsentChain(() => FullPermission.IsGiven(AppPaths.ConsentFile, folder), false, given => FullPermissionRead(line, requestId, asking, run, given), wait: _consentWait.Begin());", own, StringComparison.Ordinal);
        Assert.DoesNotContain("WriteAnswer(", own, StringComparison.Ordinal);
        var read = SourceTexts.MemberOfText(stream, "private void FullPermissionRead(StreamLine line, string requestId, StreamAsking asking, StreamHost? run, bool given)", bodyOnly: true);
        Assert.StartsWith("    {\n        if (run is null || !ReferenceEquals(run, _stream) || !_fullPermissionReads.Remove(requestId))\n        {\n            return;\n        }\n\n        if (given && FullPermissionOn)\n        {\n            AllowUnasked(requestId, asking, full: true);\n            return;\n        }", read, StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(stream, @"\bAllowUnasked\(requestId, asking, full: (true|false)\);").Count);
        Assert.Equal(3, Regex.Matches(stream, @"\bAllowUnasked\(").Count);
        Assert.Contains("WriteAnswer(requestId, ClaudeCodeStream.AllowAnswer(asking.Ask.Input));", SourceTexts.MemberOfText(stream, "private void AllowUnasked(string requestId, StreamAsking asking, bool full)"), StringComparison.Ordinal);
        // Full permission is on in the window's own folder alone, and switched on only once the consent file took it.
        Assert.Contains("private bool FullPermissionOn => _fullPermissionIn is { } given && _folder is { } folder && string.Equals(given.TrimEnd('\\\\', '/'), folder.TrimEnd('\\\\', '/'), StringComparison.OrdinalIgnoreCase);", stream, StringComparison.Ordinal);
        Assert.Contains("if (!kept)\n            {\n                Announce(\"Full permission not given: the consent file could not be written\", true);\n                return;\n            }\n\n            SetFullPermission(folder);", stream, StringComparison.Ordinal);
        // The yes for the session is remembered only for the fourth answer of a question that offers it, and ends with
        // every end of Claude Code's process, with the readings still out.
        Assert.Contains("var forSession = asking.GivesSessionYes(given);", stream, StringComparison.Ordinal);
        Assert.Contains("if (answer is not null && forSession && _askedId is not null)\n            {", stream, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(stream, @"_sessionYes\.Add\("));
        var stop = SourceTexts.MemberOfText(stream, "private void StopStream(bool terminateAtOnce)");
        Assert.Contains("_sessionYes.Clear();", stop, StringComparison.Ordinal);
        Assert.Contains("_fullPermissionReads.Clear();", stop, StringComparison.Ordinal);
        // Forgetting the folder's trust takes full permission back with it.
        Assert.Contains("FullPermission.Withdraw(AppPaths.ConsentFile, folder)", SourceTexts.MemberOfText(stream, "private void ForgetFolderTrust()"), StringComparison.Ordinal);
        Assert.Contains("if (ToolDoor.QuestionCheck() is not null)\n            {\n                return;\n            }\n\n            UserActedNow();\n            StreamAnswered(asking, StreamAsking.Refusal());", stream, StringComparison.Ordinal);

        // What reaches Claude Code while it waits on a question (an answer, Escape, the interrupt, a typed line) asks
        // the door first.
        foreach (var (file, declaration) in new[]
        {
            ("MainForm.Area.cs", "private void SendEscape()\n    {\n"),
            ("MainForm.Area.cs", "private void SendAnswer(string key, bool sound = true)\n    {\n"),
            ("MainForm.Input.cs", "private void Interrupt()\n    {\n"),
        })
        {
            var text = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud", file)).ReplaceLineEndings("\n");
            var start = text.IndexOf(declaration, StringComparison.Ordinal);
            Assert.True(start >= 0, declaration);
            var body = text[(start + declaration.Length)..];
            Assert.StartsWith("if (_model.PromptPending && ToolDoor.QuestionCheck() is not null)", Regex.Replace(body, @"^(\s*//[^\n]*\n)*\s*", string.Empty), StringComparison.Ordinal);
        }

        // A typed line, an empty one included, goes in no run through the tools while Claude Code waits on a question;
        // the gate counts the same question as the window asking.
        var input = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud", "MainForm.Input.cs")).ReplaceLineEndings("\n");
        const string send = "private void SendInput()\n    {\n";
        var sendBody = input[(input.IndexOf(send, StringComparison.Ordinal) + send.Length)..];
        Assert.StartsWith("if (ProgramAsks && ToolDoor.QuestionCheck() is not null)", Regex.Replace(sendBody, @"^(\s*//[^\n]*\n)*\s*", string.Empty), StringComparison.Ordinal);
        var mcp = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud", "MainForm.Mcp.cs"));
        Assert.Contains("protected override bool ProgramAsks => _model.PromptPending;", mcp, StringComparison.Ordinal);
        var gate = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        Assert.Contains("NoticeOpen = NoticeOpen || OfferedRequestShown || OfferedRequestHeld || ProgramAsks,", gate, StringComparison.Ordinal);
    }

    [Fact]
    public void A_write_in_axKits_own_folders_is_refused_in_every_run_through_the_tools()
    {
        // The settings folder and the local folder are the test process's own (TestToolPaths), so nothing of the user's
        // is reached.
        var settings = Path.Combine(ToolPaths.Folders.SettingsFolder, "axDown.json");
        var log = Path.Combine(ToolPaths.Folders.LocalFolder, "logs", "axDown.log");
        var other = @"C:\work\notes.md";

        Assert.Null(ToolDoor.WriteCheck(settings));
        Assert.Null(ToolDoor.WriteCheck(other, settings, log));
        foreach (var state in new[] { ToolRunState.Allowed, ToolRunState.Unasked })
        {
            Assert.Equal(ToolPaths.Words(settings, 0), InRun(state, () => ToolDoor.WriteCheck(settings)));
            Assert.Equal(ToolPaths.Words(log, 0), InRun(state, () => ToolDoor.WriteCheck(log)));
            // A move or a copy with axKit's folders on either side, and every spelling of them.
            Assert.Equal(ToolPaths.Words(settings, 0), InRun(state, () => ToolDoor.WriteCheck(other, other, settings)));
            Assert.Equal(ToolPaths.Words(settings + "::$DATA", 8), InRun(state, () => ToolDoor.WriteCheck(settings + "::$DATA")));
            Assert.Equal(ToolPaths.Words(@"\\?\" + settings, 0), InRun(state, () => ToolDoor.WriteCheck(@"\\?\" + settings)));
            Assert.Equal(ToolPaths.Words(@"\??\" + settings, 9), InRun(state, () => ToolDoor.WriteCheck(@"\??\" + settings)));
            var dotted = Path.Combine(ToolPaths.Folders.SettingsFolder, "sub", "..", "consent.json");
            Assert.Equal(ToolPaths.Words(dotted, 0), InRun(state, () => ToolDoor.WriteCheck(dotted)));
        }

        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.WriteCheck(other)));
        Assert.Equal(ToolDoor.Refusal(Door.WriteFile), InRun(ToolRunState.Unasked, () => ToolDoor.WriteCheck(other)));

        // A file axKit writes for itself at a place it chose passes a run the user allowed, never an unasked one.
        InRun(ToolRunState.Allowed, () => ToolDoor.WriteOwnFile(log));
        Assert.Equal(ToolDoor.Refusal(Door.WriteFile), Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Unasked, () => ToolDoor.WriteOwnFile(log))).Message);
        Assert.False(InRun(ToolRunState.Allowed, () => ToolDoor.SkipsOwnFile(log)));
        Assert.True(InRun(ToolRunState.Unasked, () => ToolDoor.SkipsOwnFile(log)));
        Assert.False(ToolDoor.SkipsOwnFile(log));
        Assert.Equal(ToolPaths.Words(settings, 0), Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Allowed, () => SafeFile.WriteAllText(settings, "x"))).Message);
        Assert.False(File.Exists(settings));

        // A write that only keeps a read going names its paths too: left out quietly where the door would refuse, made
        // in the user's own work and an allowed run elsewhere.
        Assert.True(InRun(ToolRunState.Allowed, () => ToolDoor.Skips(other, settings)));
        Assert.True(InRun(ToolRunState.Unasked, () => ToolDoor.Skips(other)));
        Assert.False(InRun(ToolRunState.Allowed, () => ToolDoor.Skips(other)));
        Assert.False(ToolDoor.Skips(settings));
    }

    [Fact]
    public void An_items_edit_passes_the_file_door_but_never_reaches_axKits_own_folders()
    {
        // MC-7.0a: the exception for an item's edit (Changes) holds outside axKit's folders, in every run; inside them
        // (the saved reports are a list there) every part is refused before anything is written, whatever window serves.
        using var temp = new TempFolder("tooldoor-item-edit");
        var reports = Path.Combine(ToolPaths.Folders.SettingsFolder, "reports-of-item-edit");
        var report = Path.Combine(reports, "A report.json");
        var mine = Path.Combine(temp.Path, "Personal", "Buy milk.json");
        try
        {
            foreach (var state in new[] { ToolRunState.Unasked, ToolRunState.Allowed })
            {
                // A write, a move in or out, and an undo: refused with the rule's words, nothing on the disk.
                var refused = Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Changes.Apply([FileChange.Write(mine, null, "{}"), FileChange.Write(report, null, "{}")])));
                Assert.Equal(ToolPaths.Words(report, 0), refused.Message);
                Assert.False(File.Exists(mine));
                Assert.False(File.Exists(report));
                Assert.Equal(ToolPaths.Words(report, 0), Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Changes.Apply([FileChange.Move(mine, report)]))).Message);
                Assert.Equal(ToolPaths.Words(report, 0), Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Changes.Undo(new Step([FileChange.Write(report, null, "{}")], "Added")))).Message);
                // A move out of the reports folder, and the undo of a move (which moves back in), refused alike.
                Assert.Equal(ToolPaths.Words(report, 0), Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Changes.Apply([FileChange.Move(report, mine)]))).Message);
                Assert.Equal(ToolPaths.Words(report, 0), Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Changes.Undo(new Step([FileChange.Move(report, mine)], "Moved")))).Message);
                // An item's edit into a .git or a .claude part of a path is refused by those rules, wherever the list is.
                var inGit = Path.Combine(temp.Path, "repo", ".git", "Buy milk.json");
                Assert.Equal(ToolPaths.Words(inGit, 2), Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Changes.Apply([FileChange.Write(inGit, null, "{}")]))).Message);
                var inClaude = Path.Combine(temp.Path, "repo", ".claude", "Buy milk.json");
                Assert.Equal(ToolPaths.Words(inClaude, 1), Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Changes.Apply([FileChange.Move(mine, inClaude)]))).Message);
                Assert.False(Directory.Exists(Path.Combine(temp.Path, "repo")));
            }

            // Outside axKit's folders the edit passes even in a run the user was not asked about (Ctrl+Z takes it back).
            InRun(ToolRunState.Unasked, () => Changes.Apply([FileChange.Write(mine, null, "{}")]));
            Assert.True(File.Exists(mine));

            // The user's own edit of his saved reports goes on.
            Changes.Apply([FileChange.Write(report, null, "{}")]);
            Assert.True(File.Exists(report));
        }
        finally
        {
            if (Directory.Exists(reports))
            {
                Directory.Delete(reports, recursive: true);
            }
        }
    }

    [Fact]
    public void A_write_through_a_junction_into_axKits_folders_is_refused_in_an_allowed_run()
    {
        // The junction made under the test's own folder, to the test settings folder, and removed at the end (never
        // what it leads to).
        Directory.CreateDirectory(ToolPaths.Folders.SettingsFolder);
        using var temp = new TempFolder("tooldoor-junction");
        var link = Path.Combine(temp.Path, "toSettings");
        if (!McpTests.MakeJunction(link, ToolPaths.Folders.SettingsFolder))
        {
            return;
        }

        try
        {
            var through = Path.Combine(link, "written.json");
            var refused = InRun(ToolRunState.Allowed, () => ToolDoor.WriteCheck(through));
            Assert.NotNull(refused);
            Assert.StartsWith($"Not done: axKit Tools never reach {through}, which leads to ", refused, StringComparison.Ordinal);
            Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Allowed, () => SafeFile.WriteAllText(through, "x")));
            Assert.False(File.Exists(Path.Combine(ToolPaths.Folders.SettingsFolder, "written.json")));
            // The user's own write through the same link goes on.
            Assert.Null(ToolDoor.WriteCheck(through));
        }
        finally
        {
            Directory.Delete(link);
        }
    }

    [Fact]
    public void A_write_of_a_file_Claude_Code_obeys_is_refused_by_name_in_an_allowed_run()
    {
        // CLAUDE.md, .mcp.json and .git\config in any folder (a rule file anywhere), by every writer; the user's own
        // write passes.
        var claude = Path.Combine(TestToolPaths.Folder, "Claude");
        foreach (var (path, rule) in new[] { (Path.Combine(claude, "CLAUDE.md"), 4), (Path.Combine(claude, ".mcp.json"), 3), (Path.Combine(claude, ".git", "config"), 2), (Path.Combine(claude, ".claude", "settings.json"), 1) })
        {
            Assert.Equal(ToolPaths.Words(path, rule), InRun(ToolRunState.Allowed, () => ToolDoor.WriteCheck(path)));
            Assert.Equal(ToolPaths.Words(path, rule), InRun(ToolRunState.Unasked, () => ToolDoor.WriteCheck(path)));
            Assert.Null(ToolDoor.WriteCheck(path));
        }

        // A rename that would make one: the target is named to the door.
        using var temp = new TempFolder("tooldoor-claude-names");
        var mine = Path.Combine(temp.Path, "notes.md");
        File.WriteAllText(mine, "x");
        Assert.Equal(ToolPaths.Words(Path.Combine(temp.Path, ".mcp.json"), 3),
            Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Allowed, () => AxFile.Core.FileOperations.Rename(mine, ".mcp.json"))).Message);
        Assert.True(File.Exists(mine));
    }

    [Fact]
    public void Every_write_helper_asks_its_door_in_a_run_the_user_was_not_asked_about()
    {
        // One by one, in a run the user was not asked about: nothing is made, moved or written.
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

    /// <summary>
    /// The members that call the door of a file axKit writes for itself (<see cref="ToolDoor.WriteOwnFile"/>,
    /// <see cref="SafeFile.WriteOwnText"/>, <see cref="ToolDoor.SkipsOwnFile"/>), each at a place axKit chose, never a
    /// tool's path, with axKit's own content: the viewer's picture of the clipboard, axChatLocal's models' preset,
    /// axMCP's last result, axPreview's reading script (written as a picture is read), the recordings' folder, and the
    /// pruning of axHelp's screenshots kept by the time (taken at the user's own hotkey alone), the older ones deleted,
    /// and the clipboard's pictures (after the viewer's act command Read the clipboard's picture): deleted as the window
    /// that read them closes, and a window's start deleting what no living window holds.
    /// </summary>
    private static readonly (string File, string Member)[] OwnFileWriters =
    [
        ("src/AxKit.Core/KeptFiles.cs", "KeepNewest"),
        ("src/AxKit.Core/KeptFiles.cs", "ReleasePictures"),
        ("src/AxKit.Core/KeptFiles.cs", "DeleteLeftPictures"),
        ("src/AxKit.Core/SafeFile.cs", "WriteOwnText"),
        ("src/AxKit.Forms/TextEditorForm.Viewer.cs", "ReadClipboardPicture"),
        ("src/AxChatLocal/ChatForm.Server.cs", "Launch"),
        ("src/AxMCP/MCPForm.cs", "OpenLastResult"),
        ("src/AxPreview.Core/PictureText.cs", "EnsureScript"),
        ("src/AxKit.Forms/ConsoleForm.Files.cs", "RecordingsFolder"),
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
                if (lines[i].Contains("ToolDoor.WriteOwnFile(", StringComparison.Ordinal) || lines[i].Contains("SafeFile.WriteOwnText(", StringComparison.Ordinal) || lines[i].Contains("ToolDoor.SkipsOwnFile(", StringComparison.Ordinal))
                {
                    found.Add((file, MemberAt(lines, i).Member));
                }
            }
        }

        Assert.Equal(OwnFileWriters.OrderBy(entry => entry.File + entry.Member, StringComparer.Ordinal), found.Distinct().OrderBy(entry => entry.Item1 + entry.Item2, StringComparer.Ordinal));
    }

    /// <summary>
    /// The members that write a file whole past the file door (<see cref="SafeFile.WritePastDoor(string, string)"/>, and
    /// TextDocument's, which hands its bytes to it): an item's edit and the window's place (<see cref="ToolDoor.Exceptions"/>)
    /// and AI help's guides in Claude's working folder, each judged in <see cref="Judged"/> with its reason; and
    /// TextDocument's own, which passes Changes' write on. A call of SafeFile is no line <see cref="WriteSites"/> finds, so
    /// a write moved there is held here, never left unseen.
    /// </summary>
    private static readonly (string File, string Member)[] PastDoorWriters =
    [
        ("src/AxKit.Core/Ai/AiDocumentation.cs", "Write"),
        ("src/AxKit.Core/Changes.cs", "WriteOrRemove"),
        ("src/AxKit.Core/SettingsFile.cs", "Change"),
        ("src/AxKit.Core/TextDocument.cs", "WritePastDoor"),
    ];

    [Fact]
    public void A_write_past_the_file_door_is_a_closed_list_of_judged_members()
    {
        var found = new List<(string, string)>();
        foreach (var (file, lines) in Sources())
        {
            if (file == "src/AxKit.Core/SafeFile.cs")
            {
                continue;
            }

            for (var i = 0; i < lines.Length; i++)
            {
                if (WriteSites.CodeOf(lines[i]).Contains("WritePastDoor(", StringComparison.Ordinal))
                {
                    found.Add((file, MemberAt(lines, i).Member));
                }
            }
        }

        Assert.Equal(PastDoorWriters.OrderBy(entry => entry.File + entry.Member, StringComparer.Ordinal), found.Distinct().OrderBy(entry => entry.Item1 + entry.Item2, StringComparer.Ordinal));
        var unjudged = PastDoorWriters.Where(entry => entry.File != "src/AxKit.Core/TextDocument.cs" && !Judged.Any(judged => judged.File == entry.File && judged.Member == entry.Member)).Select(entry => $"{entry.File} {entry.Member}").ToList();
        Assert.True(unjudged.Count == 0, "A write past the file door in a member not judged in Judged: " + string.Join("; ", unjudged));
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

    /// <summary>
    /// A file that still holds retired names (the seal, a name the app retires) and a value its sanitizing puts back
    /// (a font size out of range): in a run through the tools the window's place is written at the first try, compared
    /// with the file as the app's own sanitizing reads it; any other change, with or without such names, still fails.
    /// </summary>
    [Theory]
    [InlineData(ToolRunState.Unasked)]
    [InlineData(ToolRunState.Allowed)]
    public void A_place_alone_passes_a_file_with_retired_names_and_nothing_else_does(ToolRunState state)
    {
        using var temp = new TempFolder("tooldoor");
        var path = Path.Combine(temp.Path, "axDown.json");
        const string retired = "{ \"word\": \"mine\", \"fontSize\": 200, \"seal\": \"x\", \"old\": 1 }";
        var place = new WindowPlacement { X = 5, Y = 6, Width = 300, Height = 200 };
        var settings = new RetiringSettings();

        // Another setting, the place with it, and a value the sanitizing also touches: refused, the file as it was.
        File.WriteAllText(path, retired);
        Assert.False(InRun(state, () => settings.Change(path, changed => ((RetiringSettings)changed).Word = "tool")));
        Assert.False(InRun(state, () => settings.Change(path, changed =>
        {
            changed.Window = place;
            ((RetiringSettings)changed).Word = "tool";
        })));
        Assert.False(InRun(state, () => settings.Change(path, changed => changed.FontSize = 12)));
        Assert.Equal(retired, File.ReadAllText(path));

        // The same place given with the sanitizing inside the change, as every app gave it: refused.
        Assert.False(InRun(state, () => SettingsFile.Change<RetiringSettings>(path, changed =>
        {
            changed.Sanitize();
            changed.Window = place;
        })));
        Assert.Equal(retired, File.ReadAllText(path));

        // The place alone: written at the first try, with what the sanitizing makes of the file and nothing else.
        Assert.True(InRun(state, () => settings.Change(path, changed => changed.Window = place)));
        var written = SettingsFile.Load<RetiringSettings>(path, out _);
        Assert.Equal(5, written.Window!.X);
        Assert.Equal("mine", written.Word);
        Assert.Equal(0, written.FontSize);
        Assert.Null(written.OtherMembers);

        // A file without them: another setting still fails, the place still passes.
        Assert.False(InRun(state, () => settings.Change(path, changed => ((RetiringSettings)changed).Word = "tool")));
        Assert.True(InRun(state, () => settings.Change(path, changed => changed.Window = new WindowPlacement { X = 7, Y = 6, Width = 300, Height = 200 })));
        Assert.Equal("mine", SettingsFile.Load<RetiringSettings>(path, out _).Word);
        Assert.Equal(7, SettingsFile.Load<RetiringSettings>(path, out _).Window!.X);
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

    /// <summary>A settings class of the test's own that retires a name of its own besides the seal, as an app's does, and gives its sanitizing to the change.</summary>
    private sealed class RetiringSettings : WindowSettings
    {
        public string Word { get; set; } = string.Empty;

        public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<RetiringSettings>(path, change, sanitize: settings => settings.Sanitize());

        public void Sanitize()
        {
            SanitizeWindow();
            Retire("old");
        }
    }

    /// <summary>
    /// The calls of a write's door, each naming the paths it judges: the door of a write of files, axKit's own file,
    /// and the quiet skip of a write that only keeps a read going. The settings door of a writer of settings names
    /// none: what it holds is every run through the tools.
    /// </summary>
    private static readonly string[] WriteDoors =
        ["ToolDoor.WriteFile(", "ToolDoor.WriteCheck(", "ToolDoor.WriteOwnFile(", "ToolDoor.Skips(", "ToolDoor.SkipsOwnFile("];

    /// <summary>The settings door, which names no path: a writer of settings refused in every run through the tools.</summary>
    private const string SettingsDoor = "ToolDoor.SettingsRefused(";

    /// <summary>
    /// The names in a piece of code that may hold a path: a variable, a field, a parameter or a property, alone or with a
    /// member read off it (<c>info</c> of <c>info.FullName</c>); never a method called, a type (<c>Path</c> of
    /// <c>Path.Combine</c>), a member read off something, or a keyword.
    /// </summary>
    private static HashSet<string> PathWords(string code) =>
        [.. Regex.Matches(code, @"(?<![.\w])(?<word>[A-Za-z_]\w*)(?<next>\s*[(.]?)")
            .Where(match => !match.Groups["next"].Value.Contains('(') && !(match.Groups["next"].Value.Contains('.') && char.IsUpper(match.Groups["word"].Value[0])))
            .Select(match => match.Groups["word"].Value)
            .Where(word => word is not ("true" or "false" or "null" or "new" or "ref" or "out" or "string" or "var" or "default" or "await" or "using" or "is" or "not"))];

    /// <summary>
    /// The names a write line's path is made of in its member: its own names, and, followed back through each local the
    /// member assigns (<c>var target = Path.Combine(folder, name);</c>, a deconstruction, a <c>foreach</c>'s variable,
    /// a pattern's <c>is { } made</c>), the names that local is made of, so that a door naming the folder holds a file
    /// written inside it. What it cannot see: a path made in another member, or a field set elsewhere.
    /// </summary>
    private static HashSet<string> MadeOf(string writeLine, string body)
    {
        var words = PathWords(writeLine);
        var queue = new Queue<string>(words);
        while (queue.TryDequeue(out var word))
        {
            var w = Regex.Escape(word);
            var assigned = Regex.Matches(body,
                @"(?<![.\w])" + w + @"\s*=(?![=>])(?<value>[^;]*)"
                + @"|(?<![.\w])" + w + @"\s+in\b(?<value>[^;{)]*)"
                + @"|(?<value>[\w.]+)\s+is\s+(?:\{\s*\}|\w+)\s+" + w + @"\b"
                + @"|\([^()=;]*(?<![.\w])" + w + @"\s*(?:,[^()=;]*)?\)\s*=(?![=>])(?<value>[^;]*)");
            foreach (var value in assigned.Select(match => match.Groups["value"].Value))
            {
                foreach (var made in PathWords(value).Where(words.Add))
                {
                    queue.Enqueue(made);
                }
            }
        }

        return words;
    }

    /// <summary>The names the door calls of a member's text judge: the arguments of each, up to its statement's end.</summary>
    private static HashSet<string> DoorWords(string body) =>
        [.. WriteDoors.SelectMany(door => Regex.Matches(body, Regex.Escape(door) + @"(?<arguments>[^;]*)")).SelectMany(match => PathWords(match.Groups["arguments"].Value))];

    /// <summary>
    /// The members that write a file without asking a door, each with why: the named exceptions of
    /// <see cref="ToolDoor.Exceptions"/>, the door's own piece, and code that never runs in a run through axKit Tools
    /// (the process's start, the automation's runner, a test run's own folders). File and member.
    /// </summary>
    private static readonly (string File, string Member, string Why)[] Judged =
    [
        ("src/AxKit.Core/Changes.cs", "UndoParts", "named exception: an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Changes.cs", "WriteOrRemove", "named exception: an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Changes.cs", "MovePath", "named exception: an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Log.cs", "Write", "named exception: the log"),
        ("src/AxKit.Core/Events/EventLogger.cs", "Write", "named exception: the log of events"),
        ("src/AxTask/TaskForm.History.cs", "RecordHistory", "named exception: a list's history of changes, written with an item's edit, which Ctrl+Z undoes"),
        ("src/AxKit.Core/Mcp/McpAudit.cs", "Append", "named exception: the log of axKit Tools"),
        ("src/AxKit.Core/LogRoll.cs", "IfFull", "named exception: the roll-over of the logs (the app's, the events', axKit Tools')"),
        ("src/AxKit.Core/SafeFile.cs", "Write", "the door's own piece: the door is asked in WriteAllBytes, and WritePastDoor is for the named exceptions"),
        ("src/AxKit.Core/SafeFile.cs", "PutInPlace", "the door's own piece"),
        ("src/AxKit.Core/SafeFile.cs", "MoveOnceMore", "the door's own piece: its temporary file put in the place Write was asked for"),
        ("src/AxKit.Core/SafeFile.cs", "TryDelete", "the door's own piece: its temporary file"),
        ("src/AxKit.Core/SettingsFile.cs", "Change", "the settings door, asked in the member, and the window's place past it"),
        ("src/AxKit.Core/SettingsFile.cs", "KeepBadCopy", "the copy of an unreadable settings file beside it, made by any read of it; nothing of the settings changes"),
        ("src/AxKit.Core/FileCase.cs", "Match", "a settings file's name given the case its path has, on a read; nothing in it changes"),
        ("src/AxClip.Core/ClipSettings.cs", "RemoveCopyBeside", "an earlier version's kept history removed from beside the settings file as they are read (CP-D5)"),
        ("src/AxKit/Program.cs", "Start", "the process's start, before any window or tool"),
        ("src/AxKit/Program.cs", "DeleteOldProgramFiles", "the process's start, before any window or tool: the program files an update left behind"),
        ("src/AxKit.Core/AppPaths.cs", "TakeOverFolder", "the process's start: an earlier version's folder moved, before any window"),
        ("src/AxKit.Core/StoreFirstStart.cs", "Mark", "the process's start in the Store's copy"),
        ("src/AxKit.Forms/AutomationChannel.cs", "Converse", "a pipe, not a file"),
        ("src/AxKit.Forms/McpBroker.cs", "Run", "a pipe, not a file"),
        ("src/AxKit.Forms/McpBroker.cs", "Exchange", "a pipe, not a file"),
        ("src/AxKit.Forms/McpChannel.cs", "Answer", "a pipe, not a file"),
        ("src/AxChatCloud.Core/Streaming/StreamHost.cs", "WriteInput", "a program's standard input, not a file; the send door is in StreamHost.Write"),
        ("src/AxAutomate.Core/Window.cs", "Window", "a pipe, not a file"),
        ("src/AxAutomate/AutomateForm.Run.cs", "RunJobs", "a workflow run's own folder under the temporary path; the run is started by an act command, which asks"),
        ("src/AxAutomate.Core/FailedLogs.cs", "Keep", "a workflow run's own logs under the temporary path"),
        ("src/AxAutomate.Core/FailedLogs.cs", "Prune", "a workflow run's own logs under the temporary path"),
        ("src/AxAutomate.Core/RunRegistryKey.cs", "Delete", "the registry stand-in of a window script's own run, deleted by the command line over axAutomate's engine; not a file"),
        ("src/AxAutomate.Core/Run.cs", "StepOf","a workflow run's own folder under the temporary path"),
        ("src/AxAutomate.Core/Run.cs", "WriteSilence", "a workflow run's own folder under the temporary path"),
        ("src/AxKit.Core/ClaudeCodeProgram.cs", "WriteNoHooksSettings", "a configuration in axKit's local folder written right before Claude Code starts, which the program door holds (ProcessRun, PtyHost)"),
        ("src/AxKit.Core/Mcp/McpClaudeCode.cs", "WriteConfig", "a configuration in axKit's local folder written right before Claude Code starts, which the program door holds"),
        ("src/AxChatCloud.Core/Privacy/GitExclude.cs", "Update", "axChatCloud's own patterns in the project's .git/info/exclude, written as a session starts, which the program door holds"),
        ("src/AxKit.Core/Ai/AiDocumentation.cs", "Write", "AI help's guides in Claude's working folder, written right before a question, whose program the program door holds"),
        ("src/AxKit.Core/Ai/AiFolderCheck.cs", "MovedAside", "AI help's snapshot of the working folder's files, written after the user's own yes"),
        ("src/AxKit.Core/Ai/AiSettings.cs", "EnsureWorkingFolder", "Claude's working folder made right before a question, whose program the program door holds"),
        ("src/AxFile.Core/Archives.cs", "Add", "an entry written into the archive Compress is making, whose door Compress asked with the archive's path and its temporary one, after every file and folder it reads was judged by ToolDoor.PathCheck (the look at 1730bc60, M1; held below in Every_open_of_a_path_in_a_tool_run_asks_the_judgement)"),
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
            var namesInfoType = WriteSites.NamesInfoType(lines);
            for (var i = 0; i < lines.Length; i++)
            {
                if (WriteSites.WriteIn(lines[i], namesInfoType) is not { } write)
                {
                    continue;
                }

                var (member, start) = WriteSites.MemberAt(lines, i);
                var body = string.Join("\n", lines[start..(i + 1)]);
                seen.Add((file, member));
                if (Judged.Any(entry => entry.File == file && entry.Member == member) || body.Contains(SettingsDoor, StringComparison.Ordinal))
                {
                    continue;
                }

                // The door of a write, never any text of ToolDoor's (a path check is no write's door), and it names
                // what the write line writes: one name of the write call, its path or what the path is made of,
                // followed back through the member's locals, among the door's arguments.
                if (MadeOf(WriteSites.CodeOf(lines[i])[write.Index..], body).Overlaps(DoorWords(body)))
                {
                    continue;
                }

                unjudged.Add($"{file}:{i + 1} {member}" + (WriteDoors.Any(door => body.Contains(door, StringComparison.Ordinal)) ? " (its door names another path)" : string.Empty));
            }
        }

        var gone = Judged.Where(entry => !seen.Contains((entry.File, entry.Member))).Select(entry => $"{entry.File} {entry.Member} (judged, no write there now)");
        Assert.True(unjudged.Count == 0 && !gone.Any(),
            "A write of a file asks its door in its member, before the write, naming the path the write writes (ToolDoor.WriteFile or WriteCheck with every path it changes, Skips or SkipsOwnFile with them for a write that only keeps a read going), or is judged here with its reason (docs/axKit/mcp.md MC-7): "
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
        Assert.Null(ToolDoor.AppStart(Dispatch.AxChatCloud, [@"C:\work"]));
        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(Dispatch.AxChatCloud, [@"C:\work"])));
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

        // A new window of an app asks the app-start door before the process starts.
        var startKept = Member("WindowMenu.cs", "public static Process? StartKept(");
        Assert.InRange(startKept.IndexOf("ToolDoor.AppStart(verb, arguments)", StringComparison.Ordinal), 0, startKept.IndexOf("Process.Start(info)", StringComparison.Ordinal));
        // A change of settings asks the settings door before anything changes, in the window or the file.
        var change = Member("AxKitForm.cs", "protected bool ChangeSettings<T>(");
        Assert.InRange(change.IndexOf("ToolDoor.SettingsCheck() is not null", StringComparison.Ordinal), 0, change.IndexOf("change((T)Settings);", StringComparison.Ordinal));
        // Options is withheld whole, in the one place that withholds the axKit and Window menus, and every toggle too.
        Assert.Contains("CommandPalette.NeverForAxKitTools(options, WithheldReason.Setting), CommandPalette.NeverForAxKitTools(windowMenu, WithheldReason.AcrossWindows), CommandPalette.NeverForAxKitTools(CreateAxKitMenu(), WithheldReason.AcrossWindows)", Member("AxKitForm.cs", "protected void PlaceMenuBar("), StringComparison.Ordinal);
        Assert.Contains("CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem(text) { CheckOnClick = true", Member("AxKitForm.cs", "protected ToolStripMenuItem Toggle("), StringComparison.Ordinal);
    }

    /// <summary>
    /// The program starts that take no path a run through axKit Tools could name, each with why. Every other start in
    /// src judges its path in its member (<see cref="OpenDoors"/>).
    /// </summary>
    private static readonly (string File, string Member, string Why)[] StartsNoToolPath =
    [
        ("src/AxAutomate.Core/Broker.cs", "Start", "AxKit.exe mcp for a workflow run, with the run's own folder"),
        ("src/AxAutomate.Core/Run.cs", "RunCommand", "a workflow's own command line, in the run's own folder, after the act command Run"),
        ("src/AxChatLocal.Core/ServerProcess.cs", "Start", "the server program the user chose in his own picker, with axKit's own options"),
        ("src/AxChatLocal.Core/FirewallRule.cs", "Add", "Windows PowerShell by its full path under the system folder, with the firewall rule's command for the server program's path (typed, picked or from the settings file, refused unless it is llama-server.exe there on a drive), at the user's Add the rule now, a notice's answer no tool gives"),
        ("src/AxChatCloud.Core/Streaming/StreamHost.cs", "Start", "Claude Code, the user's program, in the window's project folder"),
        ("src/AxFile/FileForm.Operations.cs", "ShowFolderInExplorer", "File Explorer on This PC, no path"),
        ("src/AxFile/Shell.cs", "Properties", "the shell's Properties sheet; its two callers, ShowProperties and ShowDriveProperties, ask ToolDoor.PathCheck with the path first"),
        ("src/AxKit.Core/SignInStart.cs", "OpenWindowsStartupSettings", "Windows' Settings page by its ms-settings: address, no path"),
        ("src/AxKit.Core/Updates/Updater.cs", "InstallInPlaceAsync", "the downloaded update's own install script, after the user's Update"),
        ("src/AxKit.Core/Updates/Updater.cs", "StartInstalled", "AxKit.exe again after an update, with the window's own arguments"),
        ("src/AxKit.Forms/AxKitToolsSetup.cs", "RunClaude", "claude mcp add or remove, from the axKit menu, which is withheld from axKit Tools"),
        ("src/AxKit.Forms/ProgramInstaller.cs", "RunInstallerAsync", "the maker's installer of a missing program, after the user's Install it now"),
        ("src/AxKit.Forms/UpdateFlow.cs", "OpenStorePage", "the Store's page by its ms-windows-store: address, no path"),
        ("src/AxKit/Program.cs", "StartedAsOpenWithLink", "the process's start, before any window or tool"),
        ("src/AxKit/Program.cs", "StartHidden", "the process's start, before any window or tool"),
        ("src/AxStart/AppsFolder.cs", "Start", "a program of the Start menu's own list, by its id in the shell's Applications folder, never a tool's text"),
    ];

    /// <summary>The calls that judge a path where it opens: the door of a path, an app's start (which judges its paths), and the judgement itself.</summary>
    private static readonly string[] OpenDoors = ["ToolDoor.PathCheck(", "ToolDoor.AppStart(", "ToolPaths.Judge"];

    [Fact]
    public void Every_open_of_a_path_in_a_tool_run_asks_the_judgement()
    {
        // Every program started with a path (Process.Start, the shell's ShellExecuteEx) asks the judgement in its
        // member, or is listed as taking no path a tool could name. What this cannot see: a start through ProcessRun,
        // PtyHost or CreateProcess (the access layers' programs, a shell, KeePassXC, whose arguments are axKit's
        // own and the user's settings), and a path handed to another program by a pipe.
        var unjudged = new List<string>();
        var seen = new HashSet<(string, string)>();
        foreach (var (file, lines) in Sources())
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (!Regex.IsMatch(lines[i], @"\bProcess\.Start\(|\bShellExecuteExW\(ref\b") || lines[i].Contains(" extern ", StringComparison.Ordinal))
                {
                    continue;
                }

                var (member, start) = MemberAt(lines, i);
                seen.Add((file, member));
                var body = string.Join("\n", lines[start..(i + 1)]);
                if (!OpenDoors.Any(door => body.Contains(door, StringComparison.Ordinal)) && !StartsNoToolPath.Any(entry => entry.File == file && entry.Member == member))
                {
                    unjudged.Add($"{file}:{i + 1} {member}");
                }
            }
        }

        var gone = StartsNoToolPath.Where(entry => !seen.Contains((entry.File, entry.Member))).Select(entry => $"{entry.File} {entry.Member} (listed, no start there now)");
        Assert.True(unjudged.Count == 0 && !gone.Any(),
            "A program started with a path asks ToolDoor.PathCheck (or ToolDoor.AppStart) in its member, before the start, or is listed here as taking no path a tool could name (docs/axKit/mcp.md MC-7.0): "
            + string.Join("; ", unjudged.Concat(gone)));

        // The shared places every other open goes through ask it before anything opens: an app started on a path (the
        // Window menu's starts, axFile's Open in preview, Open with axKit apps, Play folder, a new window), a folder
        // shown in axFile (Enter, Right, the address field, Open recent folder, the bookmarks, Up) and read there, a
        // navigator entering a list on the disk, an editor's or the viewer's file read.
        var root = SourceTexts.RepositoryRoot();
        string Member(string file, string declaration)
        {
            var text = File.ReadAllText(Path.Combine(root, file)).ReplaceLineEndings("\n");
            var at = text.IndexOf(declaration, StringComparison.Ordinal);
            Assert.True(at >= 0, $"{file}: {declaration}");
            return text[at..text.IndexOf("\n    }\n", at, StringComparison.Ordinal)];
        }

        foreach (var (file, declaration, door, before) in new[]
        {
            ("src/AxKit.Forms/WindowMenu.cs", "public static Process? StartKept(", "ToolDoor.AppStart(verb, arguments)", "Process.Start(info)"),
            ("src/AxKit.Core/ToolDoor.cs", "public static string? AppStart(", "PathCheck(argument)", "McpAccess.Of(verb)"),
            ("src/AxFile/FileForm.Browse.cs", "private async Task<bool> ShowFolderAsync(", "ToolDoor.PathCheck(folder)", "FolderListing.Read("),
            ("src/AxFile.Core/FolderListing.cs", "public static Listing Read(", "ToolDoor.PathCheck(folder)", "EnumerateFileSystemInfos()"),
            ("src/AxKit.Forms/ItemForm.cs", "private void OpenList(", "ToolDoor.PathCheck(row.Key)", "EnterList(row)"),
            ("src/AxKit.Forms/TextEditorForm.Files.cs", "ReadDocument(string? path, bool reloading)", "ToolDoor.PathCheck(path)", "TextDocument.Read(path)"),
            ("src/AxFile/FileForm.Operations.cs", "private void OpenWithWindows(", "ToolDoor.PathCheck(entry.Path)", "Process.Start("),
            ("src/AxFile/FileForm.Programs.cs", "private void ShowProperties(", "ToolDoor.PathCheck(entry.Path)", "Shell.Properties("),
            ("src/AxFile/FileForm.Browse.cs", "private void ShowDriveProperties(", "ToolDoor.PathCheck(drive.Path)", "Shell.Properties("),
            ("src/AxFile/FileForm.Programs.cs", "private void ShowWindowsMenu(", "ToolDoor.PathCheck(entry.Path)", "Shell.ShowMenu("),
            // A compress judges every file it reads, an extract every place an entry lands, the zip itself first; a
            // console window's Open recent folder judges the folder as its "in new window" does.
            ("src/AxFile.Core/Archives.cs", "public static string Compress(", "ToolDoor.PathCheck(read)", "ZipFile.Open("),
            ("src/AxFile.Core/Archives.cs", "public static string Extract(", "ToolDoor.PathCheck(zip)", "ZipFile.OpenRead("),
            ("src/AxFile.Core/Archives.cs", "public static string Extract(", "ToolDoor.WriteFile(target, destinations)", "Directory.CreateDirectory(target)"),
            ("src/AxKit.Forms/ConsoleForm.Session.cs", "protected void SwitchFolder(", "ToolDoor.PathCheck(folder)", "StartInFolder(folder)"),
            // A window started from a run through the tools is told so, and judges its paths again where it opens them.
            ("src/AxKit.Forms/WindowMenu.cs", "public static Process? StartKept(", "info.Environment[ToolDoor.ToolStartVariable]", "Process.Start(info)"),
            ("src/AxKit/Program.cs", "private static void Start(", "ToolDoor.JudgedAgainAtStart(launch.Arguments)", "run(launch.Arguments)"),
        })
        {
            var body = Member(file, declaration);
            Assert.InRange(body.IndexOf(door, StringComparison.Ordinal), 0, body.IndexOf(before, StringComparison.Ordinal) - 1);
        }
    }

    [Fact]
    public void The_commands_that_take_a_path_are_a_closed_list()
    {
        // Only these judge a tool's text as a path and run with the path resolved; every other command runs the text as
        // typed. A new one is added here with its reason (docs/axKit/mcp.md MC-7.0).
        var found = Sources()
            .SelectMany(source => source.Lines.Select((line, at) => (source.File, Line: line, At: at)))
            .Where(each => each.Line.Contains("TakesPath = true", StringComparison.Ordinal))
            .Select(each => $"{each.File} {Regex.Match(each.Line, "new Command\\(\"(?<label>[^\"]+)\"").Groups["label"].Value}")
            .ToList();
        Assert.Equal(
            [
                "src/AxFile/FileForm.cs &Go to folder",          // a folder or a file typed into the address field, shown (FillOwnFieldForRun since 2026-12-20, a notice's field before)
                "src/AxFile/FileForm.cs Mo&ve to folder...",     // the entry's Move to folder, on the marks or the entry: a folder typed, written into
            ],
            found);
    }

    [Fact]
    public void A_field_of_the_window_s_own_is_filled_only_in_the_run_of_a_command_that_takes_a_path()
    {
        // MC-7.0, the second reading of 2026-12-20: a tool's text typed into a window's own field (axFile's address
        // field, which goes to what is typed) was judged and asked about as a path only when the command run takes a
        // path. So the base asks the app's hook only on that run's word, read off the command of the item clicked, and
        // the app's mark of its own click is forgotten as every run starts and again as it ends, however it ends.
        var text = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Mcp.cs")).ReplaceLineEndings("\n");
        var fill = CodeOfMember(text, "private void FillForMcp(");
        Assert.Single(Regex.Matches(fill, @"FillOwnFieldForRun\("));
        Assert.Contains("if (takesPath && FillOwnFieldForRun(text) is { } fill)", fill, StringComparison.Ordinal);

        var run = CodeOfMember(text, "private void RunForMcp(");
        Assert.Contains("var takesPath = _commandItems.TryGetValue(item, out var command) && command.TakesPath;", run, StringComparison.Ordinal);
        Assert.Contains("FillForMcp(client, state, text, before, noted ?? (_ => { }), takesPath);", run, StringComparison.Ordinal);
        var click = run.IndexOf("ClickFor(CommandOrigin.ToolCaller", StringComparison.Ordinal);
        Assert.InRange(run.IndexOf("ClearRunField();", StringComparison.Ordinal), 0, click - 1);
        Assert.InRange(run.LastIndexOf("ClearRunField();", StringComparison.Ordinal), run.IndexOf("finally", click, StringComparison.Ordinal), run.Length);

        // Nowhere else in the window base is the hook asked.
        Assert.Equal(2, Regex.Matches(text, @"FillOwnFieldForRun\(").Count);

        // axFile's hook answers only after Go to folder's own click in the run, and forgets that click with the run.
        var axFile = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxFile", "FileForm.Completion.cs")).ReplaceLineEndings("\n");
        Assert.Contains("protected override void ClearRunField() => _addressForRun = false;", axFile, StringComparison.Ordinal);
        Assert.Contains("_addressForRun = ClickedForToolCaller;", CodeOfMember(axFile, "private void GoToFolder("), StringComparison.Ordinal);
    }

    [Fact]
    public void An_app_started_on_a_place_no_tool_reaches_is_refused_in_every_run_through_the_tools()
    {
        // axPreview on a settings file, axFile on a .git folder, in a run the user allowed too; the paths before the
        // first option alone, and outside a run nothing is asked.
        var settings = Path.Combine(ToolPaths.Folders.SettingsFolder, "consent.json");
        foreach (var state in new[] { ToolRunState.Allowed, ToolRunState.Unasked })
        {
            Assert.Equal(ToolPaths.Words(settings, 0), InRun(state, () => ToolDoor.AppStart(Dispatch.AxPreview, [settings])));
            Assert.Equal(ToolPaths.Words(@"C:\work\.git", 2), InRun(state, () => ToolDoor.AppStart(Dispatch.AxFile, [@"C:\work\.git"])));
            Assert.Equal(ToolPaths.Words(@"\\server\share", 10), InRun(state, () => ToolDoor.AppStart(Dispatch.AxFile, [@"\\server\share"])));
        }

        Assert.Null(InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(Dispatch.AxTerminal, [@"C:\work", "--command", @"C:\work\.git\config"])));
        Assert.Null(ToolDoor.AppStart(Dispatch.AxPreview, [settings]));
    }

    [Fact]
    public void A_window_a_run_started_judges_its_paths_again_and_its_children_inherit_nothing()
    {
        // The variable a run's start gives the new process; the paths before the first option judged there, and the
        // variable taken out so that nothing the window starts later inherits it.
        var settings = Path.Combine(ToolPaths.Folders.SettingsFolder, "consent.json");
        try
        {
            Environment.SetEnvironmentVariable(ToolDoor.ToolStartVariable, "1");
            Assert.Equal(ToolPaths.Words(settings, 0), ToolDoor.JudgedAgainAtStart([settings, "--add"]));
            Assert.Null(Environment.GetEnvironmentVariable(ToolDoor.ToolStartVariable));
            // Without the variable, the user's own start: nothing judged.
            Assert.Null(ToolDoor.JudgedAgainAtStart([settings]));
            Environment.SetEnvironmentVariable(ToolDoor.ToolStartVariable, "1");
            Assert.Null(ToolDoor.JudgedAgainAtStart([@"C:\work", "--command", settings]));
        }
        finally
        {
            Environment.SetEnvironmentVariable(ToolDoor.ToolStartVariable, null);
            ToolDoor.JudgedAgainAtStart([]);
        }
    }

    [Fact]
    public void A_window_a_run_started_keeps_the_mark_and_a_place_not_named_by_the_user_is_not_remembered()
    {
        // MC-7.0: the mark is kept for the life of the process once the variable is taken out; a place the user's own
        // hands did not name writes nothing, what he opens himself is remembered, and a run through the tools writes
        // neither.
        try
        {
            Environment.SetEnvironmentVariable(ToolDoor.ToolStartVariable, "1");
            Assert.Null(ToolDoor.JudgedAgainAtStart([]));
            Assert.Null(Environment.GetEnvironmentVariable(ToolDoor.ToolStartVariable));
            Assert.True(ToolDoor.StartedForTool);

            // The user's own start: no mark.
            Assert.Null(ToolDoor.JudgedAgainAtStart([]));
            Assert.False(ToolDoor.StartedForTool);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ToolDoor.ToolStartVariable, null);
            ToolDoor.JudgedAgainAtStart([]);
        }

        Assert.False(ToolDoor.KeepsRecent(namedForTool: true));
        Assert.True(ToolDoor.KeepsRecent(namedForTool: false));
        Assert.False(InRun(ToolRunState.Allowed, () => ToolDoor.KeepsRecent(namedForTool: false)));
        Assert.False(InRun(ToolRunState.Unasked, () => ToolDoor.KeepsRecent(namedForTool: false)));
    }

    [Fact]
    public void A_place_the_user_did_not_name_is_marked_so_wherever_it_is_remembered()
    {
        // Every remembering of a place a start named (a window's own start, a start that handed its place over to a
        // window already open) and of a console window's folder passes whether the user's own hands named it; the code
        // alone is read, comments left out.
        var root = SourceTexts.RepositoryRoot();
        string Text(string file) => File.ReadAllText(Path.Combine(root, file)).ReplaceLineEndings("\n");
        string Code(string file, string declaration) => CodeOfMember(Text(file), declaration);
        string WholeCode(string file) => string.Join("\n", Text(file).Split('\n').Select(WriteSites.CodeOf));

        // axAutomate: its start's folder, through KeepRecent and never past it.
        var automate = Code("src/AxAutomate/AutomateForm.cs", "public AutomateForm(");
        Assert.Contains("KeepRecent<AutomateSettings>(settings => settings.Folder = started, namedForTool: ToolDoor.StartedForTool);", automate, StringComparison.Ordinal);
        Assert.DoesNotContain("ChangeSettings<", automate, StringComparison.Ordinal);

        // axFile: the start's folder, and the parent shown for a start folder that is gone (the same read, _starting).
        var shown = Code("src/AxFile/FileForm.Browse.cs", "private async Task<bool> ShowFolderAsync(");
        Assert.Contains("var namedForTool = _starting && ToolDoor.StartedForTool;", shown, StringComparison.Ordinal);
        Assert.Contains("KeepRecent<FileSettings>(settings => settings.RememberFolder(folder), namedForTool);", shown, StringComparison.Ordinal);
        Assert.Contains("KeepRecent<FileSettings>(settings => settings.LastFolder = folder, namedForTool);", shown, StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(shown, @"KeepRecent<").Count);

        // The text editor shell: the start's file, and the file a start handed over to the viewer by its message's mark.
        Assert.Contains("LoadDocument(path, namedForTool: ToolDoor.StartedForTool);", Code("src/AxKit.Forms/TextEditorForm.cs", "public TextEditorForm("), StringComparison.Ordinal);
        Assert.Contains("KeepRecent<EditorSettings>(settings => settings.RememberFile(path), namedForTool);", Code("src/AxKit.Forms/TextEditorForm.Files.cs", "private void ShowDocument("), StringComparison.Ordinal);
        Assert.Contains("() => ShowHandedOver(path, message.ForTool)", WholeCode("src/AxKit.Forms/TextEditorForm.Viewer.cs"), StringComparison.Ordinal);
        Assert.Contains("LoadDocument(path, namedForTool: forTool)", Code("src/AxKit.Forms/TextEditorForm.Viewer.cs", "private void ShowHandedOver("), StringComparison.Ordinal);

        // axMedia: the start's paths carry the start's mark, and a hand-over its sender's; both remembered by it.
        Assert.Contains("new HandOver(verb, paths, ToolDoor.StartedForTool)", WholeCode("src/AxMedia/AxMediaApp.cs"), StringComparison.Ordinal);
        var apply = Code("src/AxMedia/MediaForm.cs", "private async Task ApplyAsync(");
        Assert.Equal(2, Regex.Matches(apply, @"RememberPath\(message\);").Count);
        Assert.DoesNotContain("RememberPaths(", apply, StringComparison.Ordinal);
        Assert.Contains("KeepRecent<MediaSettings>(settings => settings.Remember(message.Paths[0]), namedForTool: message.ForTool);", Code("src/AxMedia/MediaForm.cs", "private void RememberPath("), StringComparison.Ordinal);

        // The hand-over carries the sending process's mark.
        Assert.Contains("Format(verb, paths, ToolDoor.StartedForTool)", Code("src/AxKit.Forms/AppMessage.cs", "public static bool SendTo("), StringComparison.Ordinal);

        // The console windows: the folder's mark starts as the start's and follows each setting of the folder, the
        // same folder again included; both programs' starts pass it.
        var session = WholeCode("src/AxKit.Forms/ConsoleForm.Session.cs");
        Assert.Contains("protected bool FolderNotSetByUser { get; private set; }", session, StringComparison.Ordinal);
        Assert.DoesNotContain("FolderNotSetByUser { get; private set; } = ", session, StringComparison.Ordinal);
        // Only a folder the start was given is marked at the start; the remembered folder opened when none was given is the user's.
        Assert.Contains("protected void MarkStartFolder(bool given) => FolderNotSetByUser = given && ToolDoor.StartedForTool;", session, StringComparison.Ordinal);
        Assert.Contains("MarkStartFolder(folder is not null);", Code("src/AxTerminal/TerminalForm.cs", "private TerminalForm("), StringComparison.Ordinal);
        Assert.Contains("MarkStartFolder(options.Folder is not null);", Code("src/AxChatCloud/MainForm.cs", "private MainForm("), StringComparison.Ordinal);
        Assert.Contains("_startGivenPath = path is not null;", Code("src/AxFile/FileForm.Browse.cs", "private async Task StartAsync("), StringComparison.Ordinal);
        Assert.Contains("protected void MarkFolderSet() => FolderNotSetByUser = ToolDoor.SettingsClosed;", session, StringComparison.Ordinal);
        foreach (var file in new[] { "src/AxChatCloud/MainForm.Folder.cs", "src/AxTerminal/TerminalForm.NewShell.cs" })
        {
            // The folder left behind joins Recently closed by the mark it had, read before the new folder is marked.
            var set = Code(file, "protected override void SetFolder(").TrimStart('{', '\n', ' ');
            Assert.True(set.StartsWith("var leftNotSetByUser = FolderNotSetByUser;", StringComparison.Ordinal), file + ": SetFolder reads the folder's mark first");
            Assert.InRange(set.IndexOf("MarkFolderSet();", StringComparison.Ordinal), 0, set.IndexOf("KeepClosed(", StringComparison.Ordinal));
            Assert.Matches(@"KeepClosed\((old|_folder), leftNotSetByUser\);", set);
        }

        Assert.Contains("KeepRecent<AppSettings>(s => s.RememberFolder(folder), namedForTool: FolderNotSetByUser);", Code("src/AxChatCloud/MainForm.Process.cs", "private void ClaudeStarted("), StringComparison.Ordinal);
        Assert.Contains("}, namedForTool: FolderNotSetByUser);", Code("src/AxTerminal/TerminalForm.Process.cs", "private void StartShell("), StringComparison.Ordinal);

        // Recently closed: the window's close passes the mark of the place in hand, which each window that may hold a
        // place the user's own hands did not name answers from its own mark; the editor's file left for another, by its.
        Assert.Contains("KeepClosed(RecentlyClosed.PathKept(Sensitive, held), PathInHandNotNamedByUser);", Code("src/AxKit.Forms/AxKitForm.cs", "protected override void OnFormClosing("), StringComparison.Ordinal);
        Assert.Contains("protected override bool PathInHandNotNamedByUser => FolderNotSetByUser;", session, StringComparison.Ordinal);
        Assert.Contains("protected override bool PathInHandNotNamedByUser => _pathNotNamedByUser;", WholeCode("src/AxKit.Forms/TextEditorForm.cs"), StringComparison.Ordinal);
        var showing = Code("src/AxKit.Forms/TextEditorForm.Files.cs", "private void ShowDocument(");
        Assert.InRange(showing.IndexOf("KeepClosed(old, _pathNotNamedByUser);", StringComparison.Ordinal), 0, showing.IndexOf("_pathNotNamedByUser = namedForTool || ToolDoor.SettingsClosed;", StringComparison.Ordinal));
        Assert.Contains("protected override bool PathInHandNotNamedByUser => _folderNotNamedByUser;", WholeCode("src/AxFile/FileForm.cs"), StringComparison.Ordinal);
        Assert.Contains("_folderNotNamedByUser = (_startGivenPath && namedForTool) || ToolDoor.SettingsClosed;", shown, StringComparison.Ordinal);
        Assert.Contains("protected override bool PathInHandNotNamedByUser => FileInHand is { } file && _notNamedByUser.Contains(file);", WholeCode("src/AxMedia/MediaForm.cs"), StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(apply, @"MarkQueued\(\w+, message\.ForTool \|\| ToolDoor\.SettingsClosed\);").Count);
        Assert.Contains("_folderNotNamedByUser = path is not null && ToolDoor.StartedForTool;", automate, StringComparison.Ordinal);
        Assert.Contains("protected override bool PathInHandNotNamedByUser => _folderNotNamedByUser;", WholeCode("src/AxAutomate/AutomateForm.cs"), StringComparison.Ordinal);
        Assert.Contains("protected override bool PathInHandNotNamedByUser => _folder is not null && ToolDoor.StartedForTool;", WholeCode("src/AxMCP/MCPForm.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_new_place_that_remembers_a_path_passes_whether_the_user_named_it()
    {
        // Every call in src that writes a recent list, a last place (KeepRecent) or Recently closed (KeepClosed, and
        // RecentlyClosed.Remember inside it alone) passes the place's mark, a value of its own, never a plain false; the
        // code alone is read, comments and the text of strings left out. Without a mark: this closed list alone.
        var allowed = new Dictionary<(string File, string Call), string>
        {
            [("src/AxKit.Forms/AxKitForm.cs", "KeepRecent(change, namedForTool: false)")] = "the helper without a mark, for the places below",
            [("src/AxKit.Forms/AxKitForm.cs", "RecentlyClosed.Remember(AppName, path)")] = "inside KeepClosed, the one way to Recently closed, under its rule",
            [("src/AxAutomate/AutomateForm.cs", "KeepRecent<AutomateSettings>(settings => settings.Folder = folder)")] = "Ctrl+O: the folder the user chose in Windows' folder picker",
            [("src/AxChatLocal/ChatForm.Connections.cs", "KeepRecent<ChatSettings>(settings => Connections.UsedIn(settings, connection.Saved, connection.Model))")] = "a connection and a model used, no place a start names: axChatLocal opens no path",
            [("src/AxKit.Forms/TextEditorForm.Files.cs", "KeepRecent<EditorSettings>(settings => settings.RememberFile(path))")] = "Save as: the name the user gave in Windows' save dialog",
            [("src/AxMedia/MediaForm.cs", "KeepRecent<MediaSettings>(settings => { foreach (var path in paths) { settings.Remember(path); } })")] = "Add files, Add folder, a recent item: the user's own picker or recent list",
            [("src/AxPass/PassForm.cs", "KeepRecent<PassSettings>(settings => settings.LastDatabase = database)")] = "the database the user unlocked: a sensitive app, which axKit Tools never starts",
            [("src/AxTask/TaskForm.QuickAdd.cs", "KeepRecent<TaskSettings>(settings => settings.QuickAddList = name)")] = "the list chosen in the user's own form, a name and no path",
            [("src/AxTask/TaskForm.cs", "KeepRecent<TaskSettings>(settings => settings.LastList = last)")] = "the list the user went into, a name under the top folder",
            [("src/AxTask/TaskForm.cs", "KeepRecent<TaskSettings>(settings => settings.RememberRow(left, item))")] = "the row the user left a list on",
            [("src/AxTemplate/LauncherForm.cs", "KeepRecent<TemplateSettings>(settings => settings.RecentTemplates = [.. recent])")] = "the templates the user used: axTemplate opens no path",
        };
        var call = new Regex(@"\b(KeepRecent(<\w+>)?|KeepClosed|RecentlyClosed\.Remember)\(", RegexOptions.CultureInvariant);
        var unmarked = new List<string>();
        var seen = new HashSet<(string, string)>();
        foreach (var (file, lines) in WriteSites.Sources(SourceTexts.RepositoryRoot()))
        {
            var code = string.Join("\n", lines.Select(WriteSites.CodeOf));
            foreach (Match match in call.Matches(code))
            {
                // A declaration calls nothing.
                if (code[..match.Index].TrimEnd().EndsWith("void", StringComparison.Ordinal))
                {
                    continue;
                }

                var (arguments, end) = Arguments(code, match.Index + match.Length);
                var text = Regex.Replace(code[match.Index..end], @"\s+", " ").Replace("( ", "(").Replace(" )", ")");
                // RecentlyClosed.Remember takes no mark at all: its one place is the list's.
                var mark = arguments.Count == 2 && !text.StartsWith("RecentlyClosed.", StringComparison.Ordinal) ? arguments[1].Replace("namedForTool:", string.Empty).Trim() : null;
                if (mark is null || mark == "false")
                {
                    if (allowed.ContainsKey((file, text)))
                    {
                        seen.Add((file, text));
                    }
                    else
                    {
                        unmarked.Add($"{file}: {text}");
                    }
                }
            }
        }

        Assert.True(unmarked.Count == 0, "A remembered place passes whether the user's own hands named it (KeepRecent's or KeepClosed's namedForTool, docs/axKit/mcp.md MC-7.0), or joins this test's list with its reason: " + string.Join("; ", unmarked));
        Assert.Equal(allowed.Keys.Order(), seen.Order());
    }

    /// <summary>The arguments of a call whose parenthesis opens just before <paramref name="start"/>, parted at the commas outside brackets, and where the call ends.</summary>
    private static (List<string> Arguments, int End) Arguments(string code, int start)
    {
        var parts = new List<string>();
        var depth = 0;
        var from = start;
        for (var i = start; i < code.Length; i++)
        {
            switch (code[i])
            {
                case '(' or '[' or '{':
                    depth++;
                    break;
                case ')' or ']' or '}' when depth > 0:
                    depth--;
                    break;
                case ')':
                    parts.Add(code[from..i]);
                    return (parts, i + 1);
                case ',' when depth == 0:
                    parts.Add(code[from..i]);
                    from = i + 1;
                    break;
            }
        }

        return (parts, code.Length);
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

    /// <summary>What a failure of the sends' checks starts with: the rule they hold (docs/axKit/security.json).</summary>
    private const string SendRule = "Security rule SR-20: No text or key is sent to a program in a run through axKit Tools the user was not asked about";

    /// <summary>The send door, written with its namespace or without.</summary>
    private static readonly Regex SendDoor = new(@"ToolDoor\.Check\((AxKit\.Core\.)?Door\.SendToProgram\)", RegexOptions.CultureInvariant);

    /// <summary>
    /// A send of keys or text into another program that the sources show by its shape: Windows' SendInput called (bare
    /// in a file that declares it, or through a class), and a process's standard input used. What this cannot see: a
    /// pipe made by hand to a program (the pseudo console's input in PtyHost) and a writer handed in (McpClient's);
    /// those sends are held by name in <see cref="SendsAndTheirDoors"/>.
    /// </summary>
    private static readonly Regex SendShape = new(@"(?<bare>(?<![\w.])SendInput\()|\w\.SendInput\(|\.StandardInput\b", RegexOptions.CultureInvariant);

    /// <summary>
    /// The sends of src that do not ask the send door in their own member, each with why nothing reaches a program in a
    /// run through axKit Tools the user was not asked about. File and member.
    /// </summary>
    private static readonly (string File, string Member, string Why)[] SendsJudged =
    [
        ("src/AxAutomate.Core/Broker.cs", "Send", "a workflow run's own MCP client: AxKit.exe mcp, started by the run with its secret, takes the workflow's calls, which axKit Tools judges as any client's"),
        ("src/AxAutomate.Core/Broker.cs", "Dispose", "the same broker's input closed: nothing is sent"),
        ("src/AxAutomate.Core/Native.cs", "Tap", "the NVDA tier of a workflow run, keys into the run's own windows; only the command line asks for it (axAutomate's window prepares every run with nvda: false)"),
        ("src/AxAutomate.Core/Native.cs", "Send", "the NVDA tier of a workflow run, as Tap"),
        ("src/AxAutomate.Core/Native.cs", "Type", "the NVDA tier of a workflow run, as Tap"),
        ("src/AxAutomate.Core/Native.cs", "KeyDown", "the NVDA tier of a workflow run, as Tap: the real key-down of the step held, sent only while a window of the run is in front"),
        ("src/AxAutomate.Core/Native.cs", "KeyUp", "the NVDA tier of a workflow run, as Tap: the release of the key the step held pressed, on every path out of the step and of the runner"),
        ("src/AxChatCloud.Core/Streaming/StreamHost.cs", "WriteInput", "writes what the queue holds, which StreamHost.Write fills after the send door and CloseInput ends with nothing to send"),
        ("src/AxKit.Core/ProcessRun.cs", "RunAsync", "the input a caller gives the program this starts: ToolDoor.StartProgram at the member's top refuses the start, and so the input, in a run the user was not asked about"),
        ("src/AxMCP.Core/StdioServer.cs", "Start", "the server's input handed to McpClient, whose RequestAsync asks the send door before every request"),
    ];

    /// <summary>
    /// The sends found in <paramref name="sources"/> (<see cref="SendShape"/>) whose member asks no send door above the
    /// send and is not judged, as "file:line member"; and every member a send was found in.
    /// </summary>
    private static (List<string> Unasked, HashSet<(string File, string Member)> Seen) SendsWithoutTheirDoor(IEnumerable<(string File, string[] Lines)> sources, IReadOnlyList<(string File, string Member, string Why)> judged)
    {
        var unasked = new List<string>();
        var seen = new HashSet<(string, string)>();
        foreach (var (file, lines) in sources)
        {
            var declaresSendInput = lines.Any(line => line.Contains(" extern ", StringComparison.Ordinal) && line.Contains(" SendInput(", StringComparison.Ordinal));
            for (var i = 0; i < lines.Length; i++)
            {
                var code = WriteSites.CodeOf(lines[i]);
                if (code.Contains(" extern ", StringComparison.Ordinal) || SendShape.Match(code) is not { Success: true } send || (send.Groups["bare"].Success && !declaresSendInput))
                {
                    continue;
                }

                var (member, start) = MemberAt(lines, i);
                seen.Add((file, member));
                if (judged.Any(entry => entry.File == file && entry.Member == member) || SendDoor.IsMatch(string.Join("\n", lines[start..i].Select(WriteSites.CodeOf))))
                {
                    continue;
                }

                unasked.Add($"{file}:{i + 1} {member}");
            }
        }

        return (unasked, seen);
    }

    /// <summary>
    /// The four sends the rule names (docs/axKit/security.json SR-20), each by its file, its member and the line that
    /// sends: the text into the pseudo console's program, the line into Claude Code's input, the keys into the program
    /// in front, the request to an MCP server.
    /// </summary>
    private static readonly (string File, string Declaration, string Send)[] SendsAndTheirDoors =
    [
        ("src/AxKit.Core/Pty/PtyHost.cs", "public void Write(string text)", "_input.Write("),
        ("src/AxChatCloud.Core/Streaming/StreamHost.cs", "public void Write(string line)", "Enqueue(line);"),
        ("src/AxKit.Forms/KeySender.cs", "private static bool Send(string what, Input[] inputs)", "SendInput("),
        ("src/AxMCP.Core/McpClient.cs", "public async Task<JsonObject> RequestAsync(", "Write(request);"),
    ];

    /// <summary>A member's body without its comments, for the order of a door and the line it guards.</summary>
    private static string CodeOfMember(string text, string declaration) =>
        string.Join("\n", SourceTexts.MemberOfText(text, declaration, bodyOnly: true).Split('\n').Select(WriteSites.CodeOf));

    /// <summary>Where the door stands before the send in a member's code; a problem when it does not.</summary>
    private static string? DoorBeforeSend(string file, string declaration, string send, string code)
    {
        var at = code.IndexOf(send, StringComparison.Ordinal);
        var door = SendDoor.Match(code);
        return at < 0 ? $"{file} {declaration.Trim()}: its send '{send}' is not there"
            : !door.Success || door.Index > at ? $"{file} {declaration.Trim()}: '{send}' is not after the send door, ToolDoor.Check(Door.SendToProgram)"
            : null;
    }

    [Fact]
    public void Every_send_to_a_program_asks_the_send_door_first_or_is_judged()
    {
        var root = SourceTexts.RepositoryRoot();
        var problems = SendsAndTheirDoors
            .Select(each => DoorBeforeSend(each.File, each.Declaration, each.Send, CodeOfMember(File.ReadAllText(Path.Combine(root, each.File)), each.Declaration)))
            .OfType<string>()
            .ToList();

        var (unasked, seen) = SendsWithoutTheirDoor(Sources(), SendsJudged);
        problems.AddRange(unasked.Select(each => each + ": a send without the send door in its member, and not judged"));
        problems.AddRange(SendsJudged.Where(entry => !seen.Contains((entry.File, entry.Member))).Select(entry => $"{entry.File} {entry.Member}: judged, and no send there now"));

        // The queue StreamHost.Write fills is filled there and by CloseInput's end alone, through Enqueue's one add.
        var stream = File.ReadAllText(Path.Combine(root, "src", "AxChatCloud.Core", "Streaming", "StreamHost.cs"));
        var fills = Regex.Matches(stream, @"(?<![\w.])Enqueue\((?<what>[^)]*)\)").Select(match => match.Groups["what"].Value).Where(what => !what.StartsWith("string", StringComparison.Ordinal)).ToList();
        if (!fills.SequenceEqual(["line", "null"]) || Regex.Matches(stream, @"\b_writes\.(Add|TryAdd)\(").Count != 1)
        {
            problems.Add("src/AxChatCloud.Core/Streaming/StreamHost.cs: its queue is filled by " + string.Join(", ", fills) + " and by more than Enqueue's one add, not by Write's line and CloseInput's end alone");
        }

        Assert.True(problems.Count == 0, SendRule + ": every send asks ToolDoor.Check(Door.SendToProgram) in its member before it sends, or is judged here with why:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void A_send_without_its_door_or_with_the_door_after_it_is_found()
    {
        (string, string[])[] planted =
        [
            ("src/Planted/Sender.cs",
            [
                "public sealed class Sender",
                "{",
                "    private static extern uint SendInput(uint count, Input[] inputs, int size);",
                "    public void Asked(Input[] inputs)",
                "    {",
                "        if (ToolDoor.Check(Door.SendToProgram) is not null)",
                "        {",
                "            return;",
                "        }",
                "        SendInput(1, inputs, 40);",
                "    }",
                "    public void Unasked(Process process)",
                "    {",
                "        process.StandardInput.WriteLine(text);",
                "    }",
                "    public void DoorAfter(Input[] inputs)",
                "    {",
                "        SendInput(1, inputs, 40);",
                "        ToolDoor.Check(Door.SendToProgram);",
                "    }",
                "    public void Judged(Process process)",
                "    {",
                "        process.StandardInput.Close();",
                "    }",
                "}",
            ]),
            ("src/Planted/Window.cs",
            [
                "public sealed class Window",
                "{",
                "    protected override void SendField() => SendInput();",
                "    private void Start()",
                "    {",
                "        var start = new ProcessStartInfo(path) { RedirectStandardInput = true, StandardInputEncoding = utf8 };",
                "        // process.StandardInput.WriteLine(text) in a comment is none",
                "    }",
                "}",
            ]),
        ];

        var (unasked, seen) = SendsWithoutTheirDoor(planted, [("src/Planted/Sender.cs", "Judged", "a test's")]);

        Assert.Equal(["src/Planted/Sender.cs:14 Unasked", "src/Planted/Sender.cs:18 DoorAfter"], unasked);
        Assert.Equal(4, seen.Count);

        // A member of the four whose door went, or stands after its send.
        const string asked = "{\n    if (ToolDoor.Check(Door.SendToProgram) is not null)\n    {\n        return;\n    }\n    _input.Write(bytes, 0, bytes.Length);\n}";
        Assert.Null(DoorBeforeSend("f", "d", "_input.Write(", asked));
        Assert.NotNull(DoorBeforeSend("f", "d", "_input.Write(", "{\n    _input.Write(bytes, 0, bytes.Length);\n}"));
        Assert.NotNull(DoorBeforeSend("f", "d", "_input.Write(", "{\n    _input.Write(bytes, 0, bytes.Length);\n    ToolDoor.Check(Door.SendToProgram);\n}"));
        Assert.NotNull(DoorBeforeSend("f", "d", "_input.Write(", "{\n    ToolDoor.Check(Door.SendToProgram);\n}"));
    }

    /// <summary>The member a line is in (<see cref="WriteSites.MemberAt"/>).</summary>
    private static (string Member, int Start) MemberAt(string[] lines, int index) => WriteSites.MemberAt(lines, index);

    /// <summary>The C# files of src (<see cref="WriteSites.Sources"/>), comment lines blanked so the numbers stay.</summary>
    private static IEnumerable<(string File, string[] Lines)> Sources() =>
        WriteSites.Sources(SourceTexts.RepositoryRoot()).Select(source => (source.File, source.Lines.Select(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal) ? string.Empty : line).ToArray()));
}

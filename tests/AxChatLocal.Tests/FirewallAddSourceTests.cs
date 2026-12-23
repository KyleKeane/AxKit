using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// The one start of axChatLocal with administrator rights (SPEC.md CH-10.6, the maintainer's decision of 2026-12-15),
/// read off the sources, since the real start makes Windows ask for administrator rights and no test may cause that:
/// it is in one method, <c>FirewallRule.Add</c>, of Windows PowerShell by its full path under the system folder, with the
/// verb <c>runas</c> once and the door of axKit Tools before it; no other file of axChatLocal has the verb; the window
/// asks the rules first, refuses in a test run or for a path that is not the server before the start, and says what the
/// rules say afterwards; the notice's first answer is Add the rule now, held by time; the question after an install
/// comes by itself, only when the rule is not known to be there, and both its answers end on the page; a start reads
/// the rules with its other checks. What Add refuses is tested by behaviour, in FirewallRuleTests. The server a start
/// made is one record in the window (CH-10.1), its key with it, set once and let go by <c>ServerGone</c> or the
/// window's close; a start that throws before both its checks passed lets it go and stops the server, so that its key
/// never goes to a server that was not checked; no string field of the window named like a key keeps one beside it (a
/// started connection's <c>Connection.Key</c> is the connection's own copy, dropped with it).
/// </summary>
[Trait("Holds", "trust")]
[Trait("Holds", "tools-door")]
public sealed class FirewallAddSourceTests
{
    private static string Source(string path) =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), path.Replace('/', Path.DirectorySeparatorChar))).ReplaceLineEndings("\n");

    /// <summary>The text of a member, from its declaration line to the line that closes it, four spaces in.</summary>
    private static string Member(string text, string declaration)
    {
        var start = text.IndexOf(declaration, StringComparison.Ordinal);
        Assert.True(start >= 0, $"not found: {declaration}");
        var end = text.IndexOf("\n    }\n", start, StringComparison.Ordinal);
        return text[start..end];
    }

    private static int At(string text, string part)
    {
        var at = text.IndexOf(part, StringComparison.Ordinal);
        Assert.True(at >= 0, $"not found: {part}");
        return at;
    }

    [Fact]
    public void The_one_elevated_start_is_FirewallRule_Add_of_the_system_folders_Windows_PowerShell()
    {
        var rule = Source("src/AxChatLocal.Core/FirewallRule.cs");
        var add = Member(rule, "public static FirewallAddEnd Add(string program)");

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(rule, "\"runas\""));
        Assert.Contains("Verb = \"runas\",", add, StringComparison.Ordinal);
        Assert.Contains("new ProcessStartInfo(SystemPrograms.PowerShell, AddArguments(program, Environment.SystemDirectory))", add, StringComparison.Ordinal);
        Assert.Contains("UseShellExecute = true,", add, StringComparison.Ordinal);
        Assert.Contains("WindowStyle = ProcessWindowStyle.Hidden,", add, StringComparison.Ordinal);
        // In the system folder, never axKit's current folder (a share, a folder since removed).
        Assert.Contains("WorkingDirectory = Environment.SystemDirectory,", add, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(rule, @"\bProcess\.Start\("));
        // Its own check first, the run and the path (tested by behaviour in FirewallRuleTests), then the door, then the start.
        Assert.True(At(add, "if (AddProblem(program) is not null)") < At(add, "var start = new ProcessStartInfo("), "Add refuses before anything is made for a start");
        Assert.Contains("AddProblem(program, ProgramInstall.RefusedInRun(), AutomationEnvironment.Requested)", rule, StringComparison.Ordinal);
        Assert.True(At(add, "ToolDoor.StartProgram();") < At(add, "Process.Start(start)"), "the door of axKit Tools is asked before the start");
        Assert.Contains("when (ex.NativeErrorCode == cancelled)", add, StringComparison.Ordinal);
        Assert.Contains("const int cancelled = 1223;", add, StringComparison.Ordinal);
        Assert.Contains("process.WaitForExit(AddTime)", add, StringComparison.Ordinal);
        // Windows PowerShell 5.1 by its full path under the system folder, never a name looked up on the PATH.
        Assert.Contains("Path.Combine(Environment.SystemDirectory, \"WindowsPowerShell\", \"v1.0\", \"powershell.exe\")", Source("src/AxKit.Core/SystemPrograms.cs"), StringComparison.Ordinal);

        var root = SourceTexts.RepositoryRoot();
        var others = new[] { "AxChatLocal", "AxChatLocal.Core" }
            .SelectMany(project => Directory.GetFiles(Path.Combine(root, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.EndsWith($"{Path.DirectorySeparatorChar}FirewallRule.cs", StringComparison.Ordinal))
            // The verb as a word, any case (RunAsync is no verb), or any verb set for a start.
            .Where(file => System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(file), @"\brunas\b|\bVerb\s*=", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            .Select(file => Path.GetRelativePath(root, file))
            .ToList();
        Assert.True(others.Count == 0, "Only FirewallRule.Add starts a program with administrator rights: " + string.Join(", ", others));
        // The window starts it only through Add, in the one method that adds the rule.
        var server = Source("src/AxChatLocal/ChatForm.Server.cs");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(server, @"FirewallRule\.Add\("));
        Assert.Contains("FirewallRule.Add(program)", Member(server, "private void AddFirewallRule(string program, Action<EventKind, string> said)"), StringComparison.Ordinal);
    }

    [Fact]
    public void Add_reads_the_rules_refuses_in_a_run_then_starts_and_says_what_the_rules_say()
    {
        var add = Member(Source("src/AxChatLocal/ChatForm.Server.cs"), "private void AddFirewallRule(string program, Action<EventKind, string> said)");

        var busy = At(add, "if (_addingRule)");
        var before = At(add, "var before = await Task.Run(() => FirewallRule.BlocksNow(program));");
        var already = At(add, "if (before == true)");
        var guard = At(add, "var problem = await Task.Run(() => FirewallRule.AddProblem(program));");
        var asking = At(add, "Announce(EventKind.Busy, FirewallRule.AskingWords, true);");
        var start = At(add, "var end = await Task.Run(() => FirewallRule.Add(program));");
        var after = At(add, "after = await Task.Run(() => FirewallRule.BlocksNow(program));");
        var words = At(add, "FirewallRule.AddedWords(end, after, name)");
        Assert.True(busy < before && before < already && already < guard && guard < asking && asking < start && start < after && after < words,
            "one at a time; the rules read; the rule there already starts nothing; the run and the path refused before Windows is said to ask; the start; the rules again; what they say");
        Assert.Contains("said(EventKind.Refused, problem);", add, StringComparison.Ordinal);
        Assert.Contains("_addingRule = false;", add[At(add, "finally")..], StringComparison.Ordinal);
        // Nothing is said once the window has closed, and the log holds fixed words alone, never the program's path.
        Assert.True(System.Text.RegularExpressions.Regex.Matches(add, @"if \(IsDisposed\)").Count >= 3);
        Assert.DoesNotContain("Log.Info($", add, StringComparison.Ordinal);
        Assert.DoesNotContain("+ program", add, StringComparison.Ordinal);
    }

    /// <summary>
    /// Bundle AX-7.3c (every refusal says why, and Options, Say why a command is refused turns the reasons off): after an
    /// install, a refused rule's reason goes alone with the refused kind and the page's words after it with their own,
    /// so that the switch never drops what the install did; any other outcome stays one sentence with the page's words.
    /// </summary>
    [Fact]
    public void After_an_install_a_refused_rules_reason_is_said_apart_from_the_pages_words()
    {
        var source = Source("src/AxChatLocal/ChatForm.Server.cs");
        var back = Member(source, "private void BackFromLlamaInstall(KeptConnection values, PageMode mode, string? failure, string? found)");
        Assert.DoesNotContain("SayRuleOutcome(", back, StringComparison.Ordinal);
        Assert.Contains("SayOutcomeAndPage(kind, outcome, words, false)", back, StringComparison.Ordinal);

        var apart = Member(source, "private void SayOutcomeAndPage(EventKind kind, string? outcome, string page, bool interrupt)");
        var refused = At(apart, "if (outcome is not null && kind == EventKind.Refused)");
        var reason = At(apart, "SayRuleOutcome(kind, outcome, interrupt);");
        var page = At(apart, "Announce(EventKind.Said, page, false);");
        var joined = At(apart, "SayRuleOutcome(kind, (outcome is null ? string.Empty : outcome + \". \") + page, interrupt);");
        Assert.True(refused < reason && reason < page && page < joined, "a refusal's reason alone, then the page's words as said; any other outcome joined to them");
    }

    [Fact]
    public void The_notices_first_answer_is_Add_the_rule_now_and_it_holds_by_time()
    {
        var show = Member(Source("src/AxChatLocal/ChatForm.Server.cs"), "private void ShowFirewallRule()");

        var add = At(show, "new OverlayChoice(\"&Add the rule now\", () => AddFirewallRule(program, ");
        var copy = At(show, "new OverlayChoice(\"&Copy the command\"");
        var close = At(show, "new OverlayChoice(\"C&lose\"");
        Assert.True(add < copy && copy < close, "Add the rule now, Copy the command, Close");
        Assert.Contains("IsDefault: true),\n", show[add..copy], StringComparison.Ordinal);
        Assert.DoesNotContain("IsDefault", show[copy..], StringComparison.Ordinal);
        Assert.Contains("StaysOpen: true", show[copy..close], StringComparison.Ordinal);
        Assert.Contains("IsCancel: true", show[close..], StringComparison.Ordinal);
        // Made the user's, but its default starts a program: Notice.ByUser leaves it held by time (bundle AX-6.4).
        Assert.Contains("}.ByUser());", show, StringComparison.Ordinal);
        Assert.DoesNotContain("defaultLosesNothing", show, StringComparison.Ordinal);
    }

    [Fact]
    public void After_an_install_the_question_comes_only_without_the_rule_and_both_answers_end_on_the_page()
    {
        var back = Member(Source("src/AxChatLocal/ChatForm.Server.cs"), "private void BackFromLlamaInstall(KeptConnection values, PageMode mode, string? failure, string? found)");

        var nothingFound = At(back, "if (found is null || NoticeOpen)");
        var read = At(back, "var blocked = await Task.Run(() => FirewallRule.BlocksNow(found));");
        var there = At(back, "if (blocked == true)");
        var question = At(back, "ShowNotice(new Notice(FirewallRule.InstalledTitle, FirewallRule.InstalledText(Path.GetFileName(found)),");
        Assert.True(nothingFound < read && read < there && there < question,
            "no question without a server found or over another notice; the rules read off the thread; none when the rule is there");
        var choices = back[question..];
        var add = At(choices, "new OverlayChoice(\"&Add the rule now\", () => AddFirewallRule(found, Back), IsDefault: true),");
        var notNow = At(choices, "new OverlayChoice(\"&Not now\", () => Back(EventKind.Done, null), IsCancel: true),");
        Assert.True(add < notNow);
        Assert.Contains("Recorded = FirewallRule.InstalledTitle,", choices, StringComparison.Ordinal);
        // It arrives by itself, after a program: the chime of such a notice and its hold, never made the user's.
        Assert.Contains("]).ByItself() with", choices, StringComparison.Ordinal);
        Assert.DoesNotContain("ByUser", back, StringComparison.Ordinal);
        // Back brings the page on the button, its words after the page's opening, the rule's outcome before them; with
        // no page (another notice, a reply coming: ShowLlamaPage refuses then) the words alone, never the page's.
        var page = back[At(back, "void Back(EventKind kind, string? outcome)")..nothingFound];
        Assert.True(At(page, "if (NoticeOpen || Replying)") < At(page, "ShowLlamaPage(shown, mode, failure, backFromInstall: true);"));
        Assert.True(At(page, "ShowLlamaPage(shown, mode, failure, backFromInstall: true);") < At(page, "BeginInvoke(() => SayOutcomeAndPage(kind, outcome, words, false));"));
    }

    [Fact]
    public void A_start_reads_the_rules_with_its_checks_and_says_the_sentence_after_its_words()
    {
        var server = Source("src/AxChatLocal/ChatForm.Server.cs");
        var launch = Member(server, "private static Launched Launch(string program, string folder, string chatModel, int contextSize, int modelsMax)");
        Assert.True(At(launch, "LlamaServer.ProgramProblem(program)") < At(launch, "var noRule = FirewallRule.BlocksNow(program) == false;"),
            "known absent alone, not \"not known\"; read off the window's thread with the start's checks");
        Assert.Contains("key, null, noRule)", launch, StringComparison.Ordinal);
        Assert.Contains("ConnectToServer(record, chatModel, started.NoRule ? \". \" + FirewallRule.NoRuleAtStartWords(Path.GetFileName(program)) : string.Empty);", server, StringComparison.Ordinal);
        var window = Source("src/AxChatLocal/ChatForm.cs");
        Assert.Contains("Announce(EventKind.Ready, $\"Connected to {connection.Dialect.Name}, model {model}{after}\", true);", window, StringComparison.Ordinal);
        Assert.Contains("Connect(connection with { Model = offered[index] }, after);", window, StringComparison.Ordinal);
    }

    /// <summary>Every source file of the window, one after the other.</summary>
    private static string WindowSources()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatLocal");
        return string.Join("\n", Directory.GetFiles(folder, "*.cs", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal)
            .Select(file => File.ReadAllText(file).ReplaceLineEndings("\n")));
    }

    [Fact]
    public void The_running_server_is_set_at_its_start_and_let_go_by_ServerGone_or_the_close_alone()
    {
        var sets = System.Text.RegularExpressions.Regex.Matches(WindowSources(), @"\b_running\s*=(?!=)[^;]*;").Select(match => match.Value).ToList();
        Assert.Equal(["_running = null;", "_running = null;", "_running = record;"], sets.Order(StringComparer.Ordinal).ToList());

        var server = Source("src/AxChatLocal/ChatForm.Server.cs");
        Assert.Contains("_running = null;", Member(server, "private void ServerGone()"), StringComparison.Ordinal);
        Assert.Contains("_running = null;", Member(Source("src/AxChatLocal/ChatForm.cs"), "protected override void OnFormClosing(FormClosingEventArgs e)"), StringComparison.Ordinal);
        foreach (var place in new[] { "private void StopServer()", "private void StopAtStart(ServerProcess server, string words, string logWords, string saved)", "private void WatchServer(ServerProcess server)" })
        {
            Assert.Contains("ServerGone();", Member(server, place), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_start_that_throws_before_its_checks_passed_lets_the_server_go_and_stops_it()
    {
        // CH-10.1: the two checks before the key goes to the server. An exception on the way leaves no live server in
        // the record, which a second start for the same title would connect to with the key.
        var start = Member(Source("src/AxChatLocal/ChatForm.Server.cs"), "private void StartServer(string saved, bool fromPage = false)");
        Assert.True(At(start, "var checksPassed = false;") < At(start, "_running = record;"));
        Assert.True(At(start, "if (!ChatKeys.Refused(open.Status))") < At(start, "checksPassed = true;"), "passed only after the second check");
        Assert.True(At(start, "checksPassed = true;") < At(start, "ConnectToServer(record, chatModel,"), "passed before the key goes");
        var caught = start[At(start, "catch (Exception)")..At(start, "finally")];
        // The two calls inside the if's own block, the process stopped first, then let go, then the first exception on.
        const string Guard = "if (record is not null && !checksPassed && ReferenceEquals(_running, record))\n                {\n";
        var block = caught[(At(caught, Guard) + Guard.Length)..At(caught, "\n                }\n\n                throw;")];
        Assert.True(At(block, "record.Process.Stop();") < At(block, "ServerGone();"), "stopped first, as Stop the server does");
        Assert.Contains("axChatLocal: the server was stopped at its start: the start failed before its checks passed", block, StringComparison.Ordinal);
        Assert.Contains("catch (Exception gone)", block, StringComparison.Ordinal);
        Assert.DoesNotContain("throw", block, StringComparison.Ordinal);
        // StopAtStart in the same order.
        var stopAtStart = Member(Source("src/AxChatLocal/ChatForm.Server.cs"), "private void StopAtStart(ServerProcess server, string words, string logWords, string saved)");
        Assert.True(At(stopAtStart, "server.Stop();") < At(stopAtStart, "ServerGone();"));
    }

    [Fact]
    public void The_key_of_the_server_is_held_in_its_record_and_in_no_string_field_of_the_window_named_like_a_key()
    {
        var server = Source("src/AxChatLocal/ChatForm.Server.cs");
        Assert.Contains("private sealed record RunningServer(ServerProcess Process, string Connection, string Program, string Folder, int ContextSize, string Key)", server, StringComparison.Ordinal);
        // A record's own text names every member: this one names none, never the key.
        Assert.Contains("public override string ToString() => nameof(RunningServer);", server, StringComparison.Ordinal);
        var keyFields = System.Text.RegularExpressions.Regex.Matches(WindowSources(), @"private\s+(readonly\s+)?string\??\s+_\w*[Kk]ey\b").Select(match => match.Value).ToList();
        Assert.True(keyFields.Count == 0, "No string field of the window named like a key keeps the server's key beside its record: " + string.Join(", ", keyFields));
    }
}

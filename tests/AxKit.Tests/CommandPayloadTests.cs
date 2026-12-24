using System.Text.RegularExpressions;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// docs/axKit/mcp.md MC-7.3a, MC-7.5a: the question for a tool's run says what the command would send, read from the
/// command's own definition; what of a window a tool may read is one rule; a change run is said where the user is. The
/// words are pure (McpRun, McpAccess); the declarations and the rule are read from the sources, as CommandMarkTests
/// reads the marks.
/// </summary>
[Trait("Holds", "tools-door")]
public class CommandPayloadTests
{
    private static string Root => SourceTexts.RepositoryRoot();

    private static string Source(string file) => File.ReadAllText(Path.Combine(Root, file)).ReplaceLineEndings("\n");

    // ---- the words of a payload (pure) ----

    [Fact]
    public void A_fields_text_is_said_as_it_would_go()
    {
        Assert.Equal("an empty line, Enter alone, which runs or answers whatever the program's line holds now", McpRun.SentText(string.Empty).Words);
        Assert.Equal(McpRun.EmptyLine, McpRun.SentText(string.Empty).Words);
        // The line count first, every time.
        Assert.Equal("1 line: git status", McpRun.SentText("git status").Words);
        Assert.Equal("2 lines, line 1: git status; line 2: exit", McpRun.SentText("git status\nexit").Words);
        Assert.Equal("3 lines, line 1: a; line 2 empty; line 3: b", McpRun.SentText("a\r\n\r\nb").Words);
        // Nothing hidden: a character no one hears is written out, so what is heard is what goes.
        Assert.DoesNotContain("rm\u200B -rf", McpRun.SentText("rm\u200B -rf").Words, StringComparison.Ordinal);
        // The raw text is kept beside the words, for the Yes to compare.
        Assert.Equal("a\r\n\r\nb", McpRun.SentText("a\r\n\r\nb").Raw);
    }

    /// <summary>
    /// A one-line field that reads like two lines, a line that holds a line break's words, and a line that says
    /// "empty" are each heard otherwise than the text they imitate; and the Yes compares the raw text, whatever the
    /// words.
    /// </summary>
    [Fact]
    public void No_text_is_heard_as_another_and_the_yes_compares_the_raw_text()
    {
        var two = McpRun.SentText("git status\nexit");
        var lookalike = McpRun.SentText("2 lines, line 1: git status; line 2: exit");
        Assert.NotEqual(two.Words, lookalike.Words);
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(two, lookalike));

        // A line that holds "; line 2: " never reads as the break before line 2.
        var split = McpRun.SentText("a; line 2: b\nc");
        var other = McpRun.SentText("a\nb; line 2: c");
        Assert.NotEqual(split.Words, other.Words);
        Assert.DoesNotContain("a; line 2: b", split.Words, StringComparison.Ordinal);

        // An empty line of several is told from a line that says "empty".
        Assert.NotEqual(McpRun.SentText("a\n").Words, McpRun.SentText("a\nempty").Words);

        // Words alike, raw texts apart: the Yes refuses (a payload's words could be made to match).
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(new RunPayload("same", "one"), new RunPayload("same", "two")));
        Assert.Null(McpRun.PayloadRefusal(new RunPayload("said once", "x"), new RunPayload("said again", "x")));
    }

    [Fact]
    public void A_key_a_call_and_a_line_put_in_the_field_are_named()
    {
        Assert.Equal("the key Ctrl+C, the interrupt", McpRun.SentKey("Ctrl+C, the interrupt").Words);
        Assert.Equal("the tool search, with the arguments {\"query\":\"x\"}", McpRun.SentCall("tool", "search", "{\"query\":\"x\"}").Words);
        Assert.Equal("the prompt summary, with no arguments", McpRun.SentCall("prompt", "summary", "{}").Words);
        Assert.Equal("nothing yet; it puts the line into the field, which then holds what your next Enter sends: 1 line: git push --force", McpRun.PutInField("git push --force").Words);
        Assert.Equal("git push --force", McpRun.PutInField("git push --force").Raw);
        Assert.Equal(McpRun.NothingIntoField, McpRun.PutInField(null).Words);
    }

    /// <summary>axClip's Paste names the window that takes the paste, then the clip whole; the window's handle is compared at the Yes.</summary>
    [Fact]
    public void A_paste_names_its_window_and_the_clip_whole()
    {
        var clip = "harmless paragraph\nRemove-Item -Recurse $HOME";
        var window = McpRun.WindowNamed("pwsh", "work - PowerShell");
        Assert.Equal("the window work - PowerShell, of pwsh", window);
        var paste = McpRun.SentPaste(clip, window, 4242);
        Assert.Equal("the key Ctrl+V into the window work - PowerShell, of pwsh, after the clip is put on the clipboard; the clip, 2 lines, line 1: harmless paragraph; line 2: Remove-Item -Recurse $HOME", paste.Words);
        // The window first, so that a name cut to its first 200 characters still says where it goes.
        Assert.StartsWith("the key Ctrl+V into the window work - PowerShell", McpRun.ShownText(McpRun.SentPaste(new string('x', 5000), window, 4242).Words), StringComparison.Ordinal);
        // Another window, or another clip, is another payload.
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(paste, McpRun.SentPaste(clip, window, 4343)));
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(paste, McpRun.SentPaste(clip + " ", window, 4242)));
        Assert.Equal("nothing: no clip is selected", McpRun.SentPaste(null, window, 4242).Words);
        Assert.StartsWith("nothing to a program, since none was in front", McpRun.SentPaste(clip, window, 0).Words, StringComparison.Ordinal);
        Assert.Equal("a window whose name and program cannot be read", McpRun.WindowNamed(null, " "));
        Assert.Equal("a window without a title, of notepad", McpRun.WindowNamed("notepad", null));
        Assert.Equal("the window a\u2039U+202E\u203Ab, of a program that cannot be read", McpRun.WindowNamed(null, "a\u202Eb"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("git status")]
    [InlineData("a\nb")]
    public void The_question_carries_the_payload_in_its_name_its_text_and_its_explanation(string field)
    {
        var payload = McpRun.SentText(field).Words;
        var name = McpRun.AskName("claude", "Send without recording", "Shell", string.Empty, payload: payload);
        var text = McpRun.AskText("claude", "Send without recording", "Shell", string.Empty, payload: payload);
        var explain = McpRun.ExplainText("claude", "Send without recording", "Shell", string.Empty, payload: payload);
        Assert.Contains("It sends: ", name, StringComparison.Ordinal);
        Assert.Contains($"It sends:\n\n{payload}\n\n", text, StringComparison.Ordinal);
        Assert.Contains($"# What it sends\n\n{payload}\n\n", explain, StringComparison.Ordinal);
        // The name before the caution: the caution stays the last thing heard of it (AX-11.12).
        Assert.True(name.IndexOf("It sends: ", StringComparison.Ordinal) < name.IndexOf(AxKit.Core.AiCaution.Asked(McpRun.Speaker("claude")), StringComparison.Ordinal));

        // Without a payload the question is as before.
        Assert.DoesNotContain("It sends", McpRun.AskName("claude", "Clear transcript", "Session", string.Empty), StringComparison.Ordinal);
        Assert.DoesNotContain("What it sends", McpRun.ExplainText("claude", "Clear transcript", "Session", string.Empty), StringComparison.Ordinal);
    }

    /// <summary>
    /// MC-7.3a: an empty field sends Enter alone, which a program under the window takes as running or answering
    /// whatever its line holds, so the question says that in its own words, whole in its name (read at every arrival),
    /// its text and its explanation, and for a line or a template that leaves the field empty too.
    /// </summary>
    [Fact]
    public void The_question_for_an_empty_line_says_what_Enter_alone_does()
    {
        var empty = McpRun.SentText(string.Empty);
        Assert.Equal(string.Empty, empty.Raw);
        foreach (var part in new[] { "an empty line", "Enter alone", "runs or answers", "the program's line holds now" })
        {
            Assert.Contains(part, empty.Words, StringComparison.Ordinal);
        }

        // A send's name holds the words whole, before the caution: alone they are shorter than the name's cut.
        Assert.True(empty.Words.Length <= McpRun.TargetShownLength);
        var name = McpRun.AskName("claude", "Send without recording", "Shell", string.Empty, payload: empty.Words);
        Assert.Contains(" It sends: an empty line, Enter alone, which runs or answers whatever the program's line holds now. Asked by Claude, an AI", name, StringComparison.Ordinal);
        Assert.Contains($"It sends:\n\n{McpRun.EmptyLine}\n\n", McpRun.AskText("claude", "Send without recording", "Shell", string.Empty, payload: empty.Words), StringComparison.Ordinal);
        Assert.Contains($"# What it sends\n\n{McpRun.EmptyLine}\n\n", McpRun.ExplainText("claude", "Send without recording", "Shell", string.Empty, payload: empty.Words), StringComparison.Ordinal);

        // No text reads as it: a line that holds the same words says its count of lines first.
        Assert.StartsWith("1 line: ", McpRun.SentText(McpRun.EmptyLine).Words, StringComparison.Ordinal);
        // The field left empty by what is put into it: the next Enter is said the same, and the name, which cuts what
        // it sends at its first 200 characters, has the empty line's words whole in each.
        var line = McpRun.PutInField(string.Empty).Words;
        var template = McpRun.PutTemplateInField(string.Empty, clipboardLeftEmpty: false).Words;
        Assert.EndsWith("what your next Enter sends: " + McpRun.EmptyLine, line, StringComparison.Ordinal);
        Assert.EndsWith("what your next Enter sends: " + McpRun.EmptyLine, template, StringComparison.Ordinal);
        Assert.Contains(McpRun.EmptyLine, McpRun.ShownText(line), StringComparison.Ordinal);
        Assert.Contains(McpRun.EmptyLine, McpRun.ShownText(template), StringComparison.Ordinal);

        // A template that is the clipboard's place alone leaves the field empty: the empty line's words come first
        // there, whole in the name; of the clipboard's words the name has the beginning, the explanation all.
        var clipboardAlone = McpRun.PutTemplateInField(string.Empty, clipboardLeftEmpty: true).Words;
        Assert.Equal("nothing yet; it puts the template into the field, which then holds what your next Enter sends: " + McpRun.EmptyLine + McpRun.TemplateClipboardLeftEmpty, clipboardAlone);
        Assert.True(clipboardAlone.Length > McpRun.TargetShownLength);
        Assert.Contains(McpRun.EmptyLine + " (the clipboard's", McpRun.ShownText(clipboardAlone), StringComparison.Ordinal);
        Assert.EndsWith(McpRun.MoreFollows, McpRun.ShownText(clipboardAlone), StringComparison.Ordinal);
        Assert.Contains($"# What it sends\n\n{clipboardAlone}\n\n", McpRun.ExplainText("claude", "Greeting", "Actions, Insert template", string.Empty, payload: clipboardAlone), StringComparison.Ordinal);
    }

    /// <summary>
    /// MC-7.3a: where a send takes nothing from an empty field (axChatCloud, axChatLocal, axCalc) or an empty clip
    /// (axClip), the question says that nothing goes, never the empty line's words, which are axTerminal's alone; the
    /// raw text is still what the Yes compares, and a field with text is said as it goes.
    /// </summary>
    [Fact]
    public void A_send_that_takes_nothing_from_an_empty_field_says_nothing_goes()
    {
        Assert.Equal("nothing: the field holds no text", McpRun.NothingFromField);
        foreach (var blank in new[] { string.Empty, " ", "\t", "\u00A0", " \n " })
        {
            var payload = McpRun.SentOrNothing(blank);
            Assert.Equal(McpRun.NothingFromField, payload.Words);
            Assert.Equal(blank, payload.Raw);
        }

        Assert.Equal(McpRun.SentText("1 + 1").Words, McpRun.SentOrNothing("1 + 1").Words);
        Assert.Equal(McpRun.SentText(" a\nb").Raw, McpRun.SentOrNothing(" a\nb").Raw);
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.SentOrNothing(string.Empty), McpRun.SentOrNothing("y")));

        var window = McpRun.WindowNamed("pwsh", "work - PowerShell");
        Assert.Equal("nothing: the clip is empty", McpRun.SentPaste(string.Empty, window, 4242).Words);
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.SentPaste(string.Empty, window, 4242), McpRun.SentPaste(string.Empty, window, 4343)));
        Assert.DoesNotContain(McpRun.EmptyLine, McpRun.SentPaste(string.Empty, window, 4242).Words, StringComparison.Ordinal);

        // Each such window's send declares its payload so; axTerminal's is the empty line's, by its own send's judgement.
        Assert.Contains("() => AxKit.Core.Mcp.McpRun.SentOrNothing(Input.Text.Replace(\"\\r\\n\", \"\\n\").Trim())", Source("src/AxChatCloud/MainForm.Ui.cs"), StringComparison.Ordinal);
        Assert.Contains("Payload = () => AxKit.Core.Mcp.McpRun.SentOrNothing(Input.Text.TrimEnd())", Source("src/AxChatLocal/ChatForm.cs"), StringComparison.Ordinal);
        Assert.Contains("Payload = () => AxKit.Core.Mcp.McpRun.SentOrNothing(Input.Text)", Source("src/AxCalc/CalcForm.cs"), StringComparison.Ordinal);
        Assert.Contains("() => AxKit.Core.Mcp.McpRun.SentText(ShellTexts.FieldSends(Input.Text))", Source("src/AxTerminal/TerminalForm.Ui.cs"), StringComparison.Ordinal);
        Assert.Contains("var text = ShellTexts.FieldSends(Input.Text);", Source("src/AxTerminal/TerminalForm.Input.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_payload_that_changed_since_the_question_is_not_sent()
    {
        Assert.Null(McpRun.PayloadRefusal(McpRun.SentText("git status"), McpRun.SentText("git status")));
        Assert.Null(McpRun.PayloadRefusal(null, null));
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.SentText("git status"), McpRun.SentText("git status; rm -rf .")));
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.SentText(string.Empty), McpRun.SentText("y")));
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.SentText("y"), null));
    }

    // ---- what the recent actions keep (pure) ----

    /// <summary>
    /// A declared payload never reaches the recent actions, in any window: what they keep of the question is its name
    /// without what it sends, and AI help's context and the fuller report are made from those lines alone
    /// (<see cref="AxKit.Core.RecentActions.Lines"/>; AxKitForm.Ai.cs, ReportFlow.cs).
    /// </summary>
    [Fact]
    public void A_payload_never_reaches_the_recent_actions_AI_help_or_the_report()
    {
        const string passphrase = "correct horse battery staple";
        var payload = McpRun.SentText(passphrase).Words;
        var with = McpRun.AskName("claude", "Send &without recording", "Shell", string.Empty, payload: payload);
        var without = McpRun.AskName("claude", "Send &without recording", "Shell", string.Empty);
        Assert.Contains(passphrase, with, StringComparison.Ordinal);
        Assert.DoesNotContain(passphrase, without, StringComparison.Ordinal);

        // A standard window and a sensitive one alike.
        foreach (var sensitive in new[] { false, true })
        {
            var recorded = McpRun.QuestionRecorded(sensitive, "claude", "Send &without recording", "Shell", opens: false, "axTerminal", sends: true, without);
            Assert.NotNull(recorded);
            var recent = new AxKit.Core.RecentActions();
            recent.Add(AxKit.Core.RecentActionKind.Notice, recorded ?? with, DateTime.UtcNow);
            Assert.All(recent.Lines(DateTime.UtcNow), line => Assert.DoesNotContain(passphrase, line, StringComparison.Ordinal));
        }

        // A question that sends nothing is kept by its name, as before.
        Assert.Null(McpRun.QuestionRecorded(false, "claude", "&Clear transcript", "Session", opens: false, "axTerminal", sends: false, without));

        // The window keeps the recorded words, never the name with the payload; the list that shows it is the user's alone.
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        Assert.Contains("Recorded = McpRun.QuestionRecorded(Sensitive, client, label, menu, opens, AppName, sends: payload is not null, toolName),", mcp, StringComparison.Ordinal);
        Assert.Contains("Recent.Add(RecentActionKind.Notice, RecentActions.NoticeText(Sensitive, request.Name, request.Recorded), DateTime.UtcNow);", mcp, StringComparison.Ordinal);
        Assert.Contains("Recent.Lines(", Source("src/AxKit.Forms/AxKitForm.Ai.cs"), StringComparison.Ordinal);
        Assert.Contains("Recent.Lines(", Source("src/AxKit.Forms/ReportFlow.cs"), StringComparison.Ordinal);
    }

    // ---- what is said where the user is (pure) ----

    [Fact]
    public void A_run_behind_another_axKit_window_is_said_there_in_its_words()
    {
        Assert.Equal("axTerminal, work: Clear transcript, run by Claude", McpRun.HeardInFront("axTerminal", "work, axTerminal, C:\\work, PowerShell", "&Clear transcript", "Session", "claude", sensitive: false));
        Assert.Equal("axCalc: Clear, run by Claude", McpRun.HeardInFront("axCalc", "axCalc", "C&lear", "Edit", "claude", sensitive: false));
        Assert.Equal("Not done: no axKit window is in front, so the user would not hear it.", McpRun.NotHeard);
    }

    /// <summary>
    /// Security rule SR-34: what a window said is handed to a program only from after the bound, never at it: a
    /// sensitive window's door opening (when its pipe started; the switches' file is not asked then), a standard
    /// window's last change of the switches. The window bounds and filters by these two, from its pipe's start, and a
    /// closed door drops what it kept before it answers.
    /// </summary>
    [Fact]
    public void What_a_window_said_while_its_door_was_closed_is_never_handed_over()
    {
        const string rule = "Security rule SR-34: What a window said while its door was closed is never handed to a program later";
        var opened = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);
        var changed = opened.AddMinutes(-5);
        (DateTime At, string Text)[] said =
        [
            (changed.AddSeconds(-1), "before both"),
            (changed, "at the change"),
            (opened.AddSeconds(-1), "between"),
            (opened, "at the opening"),
            (opened.AddSeconds(1), "after both"),
        ];

        Assert.True(McpRun.SaidBound(sensitive: true, opened, () => throw new InvalidOperationException("the switches' file was asked")) == opened, rule + ": a sensitive window's bound is not its door's opening.");
        Assert.True(McpRun.SaidBound(sensitive: false, opened, () => changed) == changed, rule + ": a standard window's bound is not the switches' change.");
        Assert.True(McpRun.SaidAfter(said, opened).SequenceEqual(["after both"]), rule + ": words said before the door opened, or at that moment, are handed over.");
        Assert.True(McpRun.SaidAfter(said, changed).SequenceEqual(["between", "at the opening", "after both"]), rule + ": words said before the switches changed, or at that moment, are handed over.");

        var channel = Source("src/AxKit.Forms/McpChannel.cs");
        var answer = Regex.Replace(SourceTexts.MemberOfText(channel, "private object Said()", bodyOnly: true), @"//[^\n]*", string.Empty);
        var bound = answer.IndexOf("var since = McpRun.SaidBound(_form.Sensitive, _startedUtc, () => McpAccess.ChangedAtUtc);", StringComparison.Ordinal);
        Assert.True(bound >= 0 && answer.IndexOf("var said = McpRun.SaidAfter(_said, since);", StringComparison.Ordinal) > bound && answer.Split("_said").Length == 3,
            rule + ": McpChannel.Said hands over what McpRun.SaidAfter does not give, or bounds it otherwise.");
        Assert.Contains("private readonly DateTime _startedUtc = DateTime.UtcNow;", channel, StringComparison.Ordinal);
        var to = Regex.Replace(SourceTexts.MemberOfText(channel, "private string AnswerTo(string verb, string argument)", bodyOnly: true), @"//[^\n]*", string.Empty);
        var closed = to.IndexOf("if (Door() == ToolsAccess.None)", StringComparison.Ordinal);
        var dropped = to.IndexOf("DropSaid();", StringComparison.Ordinal);
        Assert.True(closed >= 0 && dropped > closed && dropped < to.IndexOf("return ", StringComparison.Ordinal), rule + ": a closed door does not drop what the window kept before it answers.");
    }

    [Fact]
    public void A_locked_or_left_session_closes_a_sensitive_door()
    {
        Assert.Equal("Windows locked", McpRun.SessionSwitchCloses("SessionLock"));
        Assert.Equal("the user switched away", McpRun.SessionSwitchCloses("ConsoleDisconnect"));
        Assert.Equal("the remote session ended", McpRun.SessionSwitchCloses("RemoteDisconnect"));
        Assert.Equal("the user signed out", McpRun.SessionSwitchCloses("SessionLogoff"));
        Assert.Null(McpRun.SessionSwitchCloses("SessionUnlock"));
        Assert.Null(McpRun.SessionSwitchCloses("ConsoleConnect"));
        // Every reason Windows has is one of the two (the enumeration's names, read here so a new one is seen).
        foreach (var reason in Enum.GetNames<Microsoft.Win32.SessionSwitchReason>())
        {
            Assert.True(McpRun.SessionSwitchCloses(reason) is not null || reason is "SessionUnlock" or "ConsoleConnect" or "RemoteConnect" or "SessionLogon" or "SessionRemoteControl", reason);
        }
    }

    [Fact]
    public void The_computers_sleep_closes_a_sensitive_door()
    {
        Assert.Equal("the computer went to sleep", McpRun.PowerModeCloses("Suspend"));
        Assert.Null(McpRun.PowerModeCloses("Resume"));
        Assert.Null(McpRun.PowerModeCloses("StatusChange"));
        // Every change of power Windows names is one of the two (the enumeration's names, read here so a new one is seen).
        foreach (var mode in Enum.GetNames<Microsoft.Win32.PowerModes>())
        {
            Assert.True((McpRun.PowerModeCloses(mode) is not null) == (mode == "Suspend"), mode);
        }

        // The window base listens to the sleep where it listens to the session's switches: from a sensitive door's
        // opening alone (a standard window throws before it), let go as the door closes and as the window ends, and
        // the close goes through the one close of a door by a cause, which does nothing while no sensitive door is open.
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var open = SourceTexts.MemberOfText(mcp, "internal void OpenSensitiveDoor(ToolsAccess access)", bodyOnly: true);
        var thrown = open.IndexOf("throw new InvalidOperationException", StringComparison.Ordinal);
        var listens = open.IndexOf("Microsoft.Win32.SystemEvents.PowerModeChanged += DoorOnPowerModeChanged;", StringComparison.Ordinal);
        Assert.True(thrown >= 0 && listens > thrown, "OpenSensitiveDoor does not listen to the computer's sleep after its refusal of a standard window.");
        Assert.Single(Regex.Matches(mcp, @"PowerModeChanged \+= "));
        Assert.Contains("Microsoft.Win32.SystemEvents.PowerModeChanged -= DoorOnPowerModeChanged;", SourceTexts.MemberOfText(mcp, "internal void CloseSensitiveDoor()", bodyOnly: true), StringComparison.Ordinal);
        Assert.Contains("Microsoft.Win32.SystemEvents.PowerModeChanged -= DoorOnPowerModeChanged;", SourceTexts.MemberOfText(Source("src/AxKit.Forms/AxKitForm.KeyTest.cs"), "protected override void OnFormClosed(FormClosedEventArgs e)", bodyOnly: true), StringComparison.Ordinal);
        var sleep = SourceTexts.MemberOfText(mcp, "private void DoorOnPowerModeChanged(", bodyOnly: true);
        Assert.True(sleep.Contains("McpRun.PowerModeCloses(e.Mode.ToString()) is not { } cause", StringComparison.Ordinal) && sleep.Contains("BeginInvoke(() => CloseSensitiveDoorFor(cause));", StringComparison.Ordinal),
            "DoorOnPowerModeChanged does not close the door by McpRun.PowerModeCloses through CloseSensitiveDoorFor.");
        Assert.Contains("if (!SensitiveDoorOpen)", SourceTexts.MemberOfText(mcp, "protected internal bool CloseSensitiveDoorFor(string cause)", bodyOnly: true), StringComparison.Ordinal);
    }

    // ---- axClip's door asks about the history (pure) ----

    [Fact]
    public void The_door_notice_names_the_history_and_offers_to_clear_it_first()
    {
        Assert.Null(McpAccess.HeldAtDoor("history", 0));
        Assert.Equal(["Read", "Read and control"], McpAccess.DoorAnswers("history", 0));

        Assert.Equal("The history holds 1 item; a program can read it.", McpAccess.HeldAtDoor("history", 1));
        Assert.Equal(
            ["Clear the history, then open for Read", "Keep the 1 item and open for Read", "Clear the history, then open for Read and control", "Keep the 1 item and open for Read and control"],
            McpAccess.DoorAnswers("history", 1));

        Assert.Equal("The history holds 14 items; a program can read every one.", McpAccess.HeldAtDoor("history", 14));
        Assert.Equal(
            ["Clear the history, then open for Read", "Keep the 14 items and open for Read", "Clear the history, then open for Read and control", "Keep the 14 items and open for Read and control"],
            McpAccess.DoorAnswers("history", 14));

        // The rows of a list: no letters (a question is a list, answered with the arrows and Enter).
        Assert.All(McpAccess.DoorAnswers("history", 14), answer => Assert.DoesNotContain('&', answer));

        // The list's name: the title, why it asks again, and what the window holds.
        Assert.Equal("Open this window to axKit Tools? The history holds 14 items; a program can read every one.", McpAccess.DoorName(null, McpAccess.HeldAtDoor("history", 14), "It holds passwords."));
        Assert.Equal("Open this window to axKit Tools? It holds passwords.", McpAccess.DoorName(null, null, "It holds passwords."));
        Assert.StartsWith("Open this window to axKit Tools? The history changed", McpAccess.DoorName(McpAccess.HeldChanged("history", 14, 15), "x", "y"), StringComparison.Ordinal);

        Assert.Equal("The history changed while you were asked: it held 14 items and holds 15 now. Nothing was opened or cleared; you are asked again.", McpAccess.HeldChanged("history", 14, 15));
        // At the cap a copy leaves the count as it was, and is still a change.
        Assert.Equal("The history changed while you were asked: it still holds 50 items, not the same. Nothing was opened or cleared; you are asked again.", McpAccess.HeldChanged("history", 50, 50));
    }

    [Fact]
    public void The_door_question_is_the_window_bases_and_axClip_only_says_what_it_holds()
    {
        var setup = Source("src/AxKit.Forms/AxKitToolsSetup.cs");
        Assert.Contains("var holding = _form.HoldingAtDoor;", setup, StringComparison.Ordinal);
        // The count and the change counter are asked again at the answer, and the clearing comes before the door opens.
        var open = setup[setup.IndexOf("void Open(ToolsAccess access, bool clear)", StringComparison.Ordinal)..];
        Assert.True(open.IndexOf("holding?.Count()", StringComparison.Ordinal) < open.IndexOf("holding!.Clear();", StringComparison.Ordinal));
        Assert.True(open.IndexOf("holding.Changes() != changes", StringComparison.Ordinal) < open.IndexOf("holding!.Clear();", StringComparison.Ordinal));
        Assert.True(open.IndexOf("holding!.Clear();", StringComparison.Ordinal) < open.IndexOf("_form.OpenSensitiveDoor(access);", StringComparison.Ordinal));
        // One list, as every question is (Enter forward, Escape back, any letter reads it again), never buttons.
        Assert.Contains("_form.ShowDoorQuestion(McpAccess.DoorName(", setup, StringComparison.Ordinal);
        Assert.DoesNotContain("new Notice(\"Open this window to axKit Tools?\"", setup, StringComparison.Ordinal);
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var door = mcp[mcp.IndexOf("internal bool ShowDoorQuestion(", StringComparison.Ordinal)..];
        Assert.Contains("typed: () => Announce(EventKind.QuestionReadAgain, name, true)", door, StringComparison.Ordinal);
        Assert.Contains("hold: true", door, StringComparison.Ordinal);
        var clip = Source("src/AxClip/ClipForm.cs");
        Assert.Contains("protected override DoorHolding? HoldingAtDoor => new(\"history\", () => _history.Items.Count, () => _history.Changes, ClearNow, CopiedWhileOpen);", clip, StringComparison.Ordinal);
        Assert.DoesNotContain("Open this window to axKit Tools?", clip, StringComparison.Ordinal);
        // CP-6.4: the details say, in axClip's own words, that a copy made while the door is open joins the history and
        // can be read there; the setup puts the sentence last of the details' first paragraph.
        Assert.Contains("private const string CopiedWhileOpen = \"What you copy while it is open to axKit Tools joins the history, and an AI assistant can read it there.\";", clip, StringComparison.Ordinal);
        Assert.Contains("var whileOpen = holding is null ? string.Empty : \" \" + holding.WhileOpen;", setup, StringComparison.Ordinal);
        Assert.Contains("{McpRun.SessionClose}.{staysUp}{whileOpen}\\n\\n\"", setup, StringComparison.Ordinal);
    }

    [Fact]
    public void No_typed_character_jumps_to_an_answer_of_the_question_that_lets_a_command_act()
    {
        // MC-7.3: "2. Yes, run it" is never reached by a typed 2. Every character but Space reads the question's name
        // again; that a list given typed moves at no digit is held by its behaviour (ControlAreaKeyMessageTests,
        // A_list_that_reads_its_question_again_moves_at_no_typed_digit). Here, that both windows' lists of the question
        // are given it, read with the spaces and the lines made one, so that a new layout of the call changes nothing.
        static string Squeezed(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");
        // Said on the list itself (EventDoor.SayOn), so that the name, which carries the payload, is never recorded.
        const string ReadsTheName = "typed: () => EventDoor.SayOn(EventKind.QuestionReadAgain, area, request.Name, true)";
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var offered = mcp[mcp.IndexOf("protected bool ShowOfferedRequestIn(", StringComparison.Ordinal)..];
        offered = Squeezed(offered[..offered.IndexOf("\n    }\n", StringComparison.Ordinal)]);
        Assert.Contains(ReadsTheName, offered, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(offered, @"\.ShowList\("));

        // axChatCloud asks it in its control area, through its one way a list reaches it, with the same words.
        var chat = Source("src/AxChatCloud/MainForm.Mcp.cs");
        var ask = chat[chat.IndexOf("private void AskOffer(", StringComparison.Ordinal)..];
        ask = Squeezed(ask[..ask.IndexOf("\n    }\n", StringComparison.Ordinal)]);
        Assert.Contains(ReadsTheName.Replace(", area,", ", Area,", StringComparison.Ordinal), ask, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(ask, @"AreaList\("));
        // AreaList hands typed on to the list, so that the window's lists cannot leave it out by the way they are made.
        var area = Source("src/AxChatCloud/MainForm.Area.cs");
        var list = area[area.IndexOf("private void AreaList(", StringComparison.Ordinal)..];
        list = Squeezed(list[..list.IndexOf("\n    }\n", StringComparison.Ordinal)]);
        Assert.Matches(@"Area\.ShowList\(.*\btyped\);", list);
    }

    // ---- the transcript's line, put into the field ----

    [Fact]
    public void The_question_shows_what_the_field_would_be_made_of_by_the_same_call()
    {
        var conversation = Source("src/AxKit.Forms/ConversationForm.cs");
        Assert.Contains("McpRun.PutInField(Transcript.ChosenLine() is { } line ? FieldWithChosenLine(line.Number, line.Count, line.Text) : null)", conversation, StringComparison.Ordinal);
        var view = Source("src/AxKit.Forms/TranscriptView.cs");
        var choose = view[view.IndexOf("void ChooseLine(", StringComparison.Ordinal)..];
        Assert.Contains("ChosenLine()", choose[..choose.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        // Each window fills its field by the same method the question reads.
        Assert.Contains("Taken(", Source("src/AxKit.Forms/ConsoleForm.Field.cs"), StringComparison.Ordinal);
        Assert.Contains("Input.Text = FieldWithChosenLine(", Source("src/AxChatLocal/ChatForm.cs"), StringComparison.Ordinal);
        Assert.Contains("FieldWithChosenLine(0, 0, line)", Source("src/AxCalc/CalcForm.cs"), StringComparison.Ordinal);
    }

    // ---- axTerminal's program that asks ----

    [Fact]
    public void A_question_in_the_shell_holds_the_tools_back_by_the_asks_heuristic()
    {
        var model = Source("src/AxTerminal/TerminalForm.Model.cs");
        Assert.Contains("protected override bool ProgramAsks =>", model, StringComparison.Ordinal);
        var asks = model[model.IndexOf("protected override bool ProgramAsks =>", StringComparison.Ordinal)..];
        Assert.Contains("ShellTexts.EndsLikeQuestion(row)", asks[..asks.IndexOf(";\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.True(AxTerminalEndsLikeQuestion("Continue? [y/N]"));
    }

    private static bool AxTerminalEndsLikeQuestion(string row) => AxTerminal.Core.ShellTexts.EndsLikeQuestion(row);

    // ---- the declarations (sources) ----

    /// <summary>
    /// The commands of the survey's kind X (they send text or a key to a program that acts on it) and the one that puts a
    /// line a tool chose into the field the user sends next: each declares its payload where it is made.
    /// </summary>
    private static readonly (string File, string Label)[] MustCarry =
    [
        ("src/AxChatCloud/MainForm.Ui.cs", "Send &message"),
        ("src/AxChatCloud/MainForm.Ui.cs", "&Interrupt"),
        ("src/AxChatCloud/MainForm.ClaudeCodeSettings.cs", "setting.Target"),
        ("src/AxTerminal/TerminalForm.Ui.cs", "&Interrupt"),
        ("src/AxTerminal/TerminalForm.Ui.cs", "Send &Escape"),
        ("src/AxTerminal/TerminalForm.Ui.cs", "Send &without recording"),
        ("src/AxTerminal/TerminalForm.Ui.cs", "\"&Up\""),
        ("src/AxTerminal/TerminalForm.Ui.cs", "Ctrl+D (&end of input)"),
        ("src/AxChatLocal/ChatForm.cs", "Send the &message"),
        ("src/AxClip/ClipForm.cs", "&Paste"),
        ("src/AxMCP/MCPForm.cs", "CallPayload"),
        ("src/AxKit.Forms/ConversationForm.cs", "chooseText"),
    ];

    [Fact]
    public void Every_command_that_sends_declares_what_it_sends()
    {
        foreach (var (file, label) in MustCarry)
        {
            var lines = Source(file).Split('\n').Where(line => line.Contains(label, StringComparison.Ordinal)).ToList();
            Assert.True(lines.Count > 0, $"{file} has no line with {label}");
            Assert.True(lines.Any(line => line.Contains("Payload =", StringComparison.Ordinal) || line.Contains("CommandPalette.Carrying(", StringComparison.Ordinal) || line.Contains("Payload = CallPayload", StringComparison.Ordinal)), $"{file}: {label} declares no payload");
        }
    }

    /// <summary>
    /// The act commands of every window that send nothing the question does not show (read from every source,
    /// <see cref="ActCommands"/>), each with its reason: P a program started, by the selection or a form the user
    /// fills; FW a file written through the Windows picker or a form; S the window's own text or the selection onto the
    /// clipboard, where no program acts on it; T a setting; R the selection's own operation (files, a repository, a
    /// process, a list), named in the question; W withheld whole, in a submenu that is never for the tools. A path a
    /// tool gives is asked as a path (Command.TakesPath). Each by its file and the first text of its statement; a new
    /// one fails here until it declares its payload, is never for the tools, or is named here with its reason.
    /// </summary>
    private static readonly (string File, string First)[] SendsNothingChosen =
    [
        ("src/AxAutomate/AutomateForm.cs", "&Stop the run"), // ends a run
        ("src/AxCalc/CalcForm.cs", "&Save history..."), // FW, the Windows picker
        ("src/AxCalc/CalcForm.cs", "&Copy answer"), // S, the answer the window shows
        ("src/AxCalc/CalcForm.cs", "&Hexadecimal"), // S, the same in another base
        ("src/AxCalc/CalcForm.cs", "&Binary"), // S, the same
        ("src/AxCalc/CalcForm.cs", "&Octal"), // S, the same
        ("src/AxCalc/CalcForm.cs", "Clear va&riables..."), // R, asked again by its own question
        ("src/AxCalc/CalcForm.cs", "Clear &history..."), // R, asked again by its own question
        ("src/AxChatLocal/ChatForm.Connections.cs", "&No saved connections"), // P, a saved connection by its title, which connects or starts the user's chosen program
        ("src/AxChatLocal/ChatForm.cs", "&New conversation..."), // R, the conversation shown, asked again by its own question when it is kept nowhere
        ("src/AxChatLocal/ChatForm.cs", "&Save conversation as text..."), // FW, the Windows picker
        ("src/AxChatLocal/ChatForm.cs", "S&tart the server"), // P, the user's chosen program
        ("src/AxChatLocal/ChatForm.cs", "S&top the reply"), // ends the reply that runs: the request is cancelled, nothing sent
        ("src/AxChatCloud/MainForm.Ui.cs", "&New session..."), // P, a form the user fills
        ("src/AxChatCloud/MainForm.Ui.cs", "&Open folder..."), // P, the Windows picker
        ("src/AxChatCloud/MainForm.Ui.cs", "Open folder in new &window..."), // P, the Windows picker
        ("src/AxChatCloud/MainForm.Ui.cs", "&Export conversation..."), // FW, the Windows picker
        ("src/AxChatCloud/MainForm.Ui.cs", "En&d Claude and close this window"), // ends Claude Code
        ("src/AxChatCloud/MainForm.Ui.cs", "Force Claude to res&tart"), // P, the same command line
        ("src/AxChatCloud/MainForm.Ui.cs", "&Keep recordings and exported conversations out of git"), // FW, the git exclude, Options: withheld whole
        ("src/AxClip/ClipForm.cs", "&Copy without pasting"), // S, the selected clip onto the clipboard
        ("src/AxFile/FileForm.Browse.cs", "&Eject this drive"), // R, the drive named
        ("src/AxFile/FileForm.Browse.cs", "Drive p&roperties"), // P, Windows' own dialog, which the user answers
        ("src/AxFile/FileForm.Programs.cs", "Windows &default"), // P, the selected file in its program
        ("src/AxFile/FileForm.Programs.cs", "&Choose a program..."), // P, Windows' Open with dialog, which the user answers
        ("src/AxFile/FileForm.Programs.cs", "{program.Name} ({program.Path})"), // P, the user's own program, named, on the selected file
        ("src/AxFile/FileForm.cs", "&New folder..."), // R, a name the user types in its notice
        ("src/AxFile/FileForm.cs", "New text &file"), // R, an empty file, its name typed in the rename box
        ("src/AxFile/FileForm.cs", "New &Markdown file"), // R, the same
        ("src/AxFile/FileForm.cs", "New &JSON file"), // R, the same
        // The entry's Context acts on the marked entries while any are marked, else on the selected entry (bundle
        // AX-8.16; the Selection submenu that held a second item of each of these is gone since 2026-12-19).
        ("src/AxFile/FileForm.cs", "Add to axMedia's &queue"), // P, axMedia on the marked files or the selected one
        ("src/AxFile/FileForm.cs", "&Open"), // P, the selected entry in its program
        ("src/AxFile/FileForm.cs", "Cu&t"), // S, the marked or selected files' names onto the clipboard
        ("src/AxFile/FileForm.cs", "&Copy"), // S, the same
        ("src/AxFile/FileForm.cs", "Rena&me"), // R, a name typed in the rename box
        ("src/AxFile/FileForm.cs", "&Delete"), // R, the marked or selected entries, to the Recycle Bin
        ("src/AxFile/FileForm.cs", "Mo&ve to folder..."), // R, a folder asked as a path
        ("src/AxFile/FileForm.cs", "Compress to &zip"), // R, the marked or selected entries, judged by the tools' paths
        ("src/AxFile/FileForm.cs", "E&xtract here"), // R, every entry judged before anything is written
        ("src/AxFile/FileForm.cs", "Copy &path"), // S, the marked or selected paths
        ("src/AxFile/FileForm.cs", "Prope&rties"), // P, Windows' own dialog, which the user answers
        ("src/AxFile/FileForm.cs", "Windows men&u..."), // P, the shell's menu, which the user answers
        ("src/AxHelp/HelpForm.cs", "&Open the conversation"), // P, Claude Code in an axChatCloud window
        ("src/AxHelp/HelpForm.cs", "Put a picture &file into the conversation..."), // P, the Windows picker
        ("src/AxHelp/HelpForm.cs", "&Keep the conversation ready in the background"), // T
        ("src/AxKit.Forms/AxKitForm.Ai.cs", "menu.DropDownItems.Add(Item(AskAboutThisWindowLabel, AskAboutThisWindow, BundleKeys.AskClaude, CommandMark.Act));"), // AI help's field, which the user types and sends
        ("src/AxKit.Forms/AxKitForm.Mcp.cs", "axKit Tools can &read this app"), // W, the axKit Tools submenu
        ("src/AxKit.Forms/AxKitForm.Mcp.cs", "axKit Tools can &control this app"), // W, the same
        ("src/AxKit.Forms/AxKitForm.Mcp.cs", "Read on for &all apps"), // W, the same
        ("src/AxKit.Forms/AxKitForm.Mcp.cs", "Co&ntrol on for all apps"), // W, the same
        ("src/AxKit.Forms/AxKitForm.Mcp.cs", "O&ff for all apps"), // W, the same
        ("src/AxKit.Forms/AxKitForm.Mcp.cs", "A&dd axKit to Claude Code"), // W, the same
        ("src/AxKit.Forms/AxKitForm.Mcp.cs", "Read the &log"), // W, the same
        ("src/AxKit.Forms/AxKitForm.cs", "CommandPalette.Marked(_checkItem, CommandMark.Act).Click += (_, _) => CheckForUpdates(manual: true);"), // GitHub's release list, read
        ("src/AxKit.Forms/AxKitForm.cs", "CommandPalette.Marked(_updateItem, CommandMark.Act).Click += (_, _) => OfferKnownUpdate();"), // the update's own question, which the user answers
        ("src/AxKit.Forms/AxKitForm.cs", "Check for &updates at start"), // T
        ("src/AxKit.Forms/AxKitForm.cs", "E&xit"), // ends the window
        ("src/AxKit.Forms/AxKitForm.cs", "&Test a key"), // takes the window's keys until the user ends it
        ("src/AxKit.Forms/AxKitForm.cs", "&Copy diagnostics"), // S, the window's diagnostics
        ("src/AxKit.Forms/AxKitForm.cs", "resources.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem(label, null, (_, _) => OpenUrl(url)), CommandMark.Act));"), // P, the browser on a fixed page of the bundle's
        ("src/AxKit.Forms/AxKitForm.cs", "axKit on Git&Hub"), // P, the browser on the repository's page
        ("src/AxKit.Forms/ConsoleForm.cs", "RecordItem = CommandPalette.Marked(new ToolStripMenuItem(RecordItemText), CommandMark.Act);"), // FW, the recording's file
        ("src/AxKit.Forms/ConsoleForm.cs", "&No recent folders"), // P, the program again in a recent folder
        ("src/AxKit.Forms/ConsoleForm.cs", "&No recent folders"), // P, the same in a new window
        ("src/AxKit.Forms/ConversationForm.cs", "&Copy the selection"), // S, the user's own selection onto the clipboard
        ("src/AxKit.Forms/HotkeyForm.cs", "&Start with Windows"), // T, the user's Run key
        ("src/AxKit.Forms/HotkeyForm.cs", "&Quit {AppName}"), // ends the program
        ("src/AxKit.Forms/ItemForm.cs", "Undo"), // a key alone, no menu item a tool runs; each window's Undo item states its own
        ("src/AxKit.Forms/ItemForm.cs", "Delete"), // R, the selected row, by each app's own question
        ("src/AxKit.Forms/TextEditorForm.Viewer.cs", "Re&load"), // P, Windows PowerShell for a picture's text, the open file named
        ("src/AxKit.Forms/TextEditorForm.Viewer.cs", "Read the clipboard's &picture"), // brings the clipboard in, behind its read door
        ("src/AxKit.Forms/TextEditorForm.Viewer.cs", "&Windows' program for it"), // P, the open file in its program
        ("src/AxKit.Forms/TextEditorForm.Viewer.cs", "&Choose another program..."), // P, Windows' Open with dialog
        ("src/AxKit.Forms/TextEditorForm.cs", "&Undo"), // R, the newest edit of the text, said; the next change empties the redo side
        ("src/AxKit.Forms/TextEditorForm.cs", "&New"), // R, the document shown, asked again by its own question when it has unsaved changes
        ("src/AxKit.Forms/TextEditorForm.cs", "&Save"), // FW, the open file
        ("src/AxKit.Forms/TextEditorForm.cs", "Save &as..."), // FW, the Windows picker
        ("src/AxKit.Forms/TextEditorForm.cs", "Cu&t"), // S, the user's selection
        ("src/AxKit.Forms/TextEditorForm.cs", "&Copy"), // S, the same
        ("src/AxKit.Forms/WindowMenu.cs", "&Close all windows"), // ends the windows
        ("src/AxMCP/MCPForm.cs", "&Add server..."), // T, a form the user fills, the server kept only by the user's own Add
        ("src/AxMCP/MCPForm.cs", "&Start, or open"), // P, the server's command line after its own consent
        ("src/AxMCP/MCPForm.cs", "S&top"), // ends the server
        ("src/AxMCP/MCPForm.cs", "Re&move"), // a server of the user's list, undone by Ctrl+Z
        ("src/AxMCP/MCPForm.cs", "&Refresh"), // the files read again and a running server's fixed requests for its lists, no text of the tool's
        ("src/AxMedia/MediaForm.cs", "&Clear queue"), // ends playback and empties the queue, no undo
        ("src/AxMedia/MediaForm.cs", "R&emove"), // R, the selected files out of the queue, no undo
        ("src/AxPass/PassForm.cs", "&New database..."), // FW, the Windows picker and a master password the user types
        ("src/AxPass/PassForm.cs", "&Back up now"), // FW, a copy beside the database
        ("src/AxPass/PassForm.cs", "&Refresh"), // P, KeePassXC's tool on the open database, read only
        ("src/AxPass/PassForm.cs", "New &entry..."), // R, a form the user fills
        ("src/AxPass/PassForm.cs", "New &group..."), // R, the same
        ("src/AxPass/PassForm.cs", "To the &Recycle Bin"), // R, the selected entry, asked again
        ("src/AxPass/PassForm.cs", "Rena&me"), // R, a name typed in the rename box
        ("src/AxPass/PassForm.cs", "To the Recycle &Bin"), // R, the selected group, asked again
        ("src/AxPass/PassForm.cs", "&Change..."), // R, the field's form, which the user fills
        ("src/AxPass/PassForm.cs", "&KeePassXC's tool..."), // T, the Windows picker
        ("src/AxPass/PassForm.cs", "Move to a gr&oup..."), // R, the selected entry, to a group the user chooses
        ("src/AxProcess/ProcessForm.cs", "&Details"), // R, the selected process's notice; what its buttons do is the user's to choose
        ("src/AxProcess/ProcessForm.cs", "&Details"), // R, the selected service's notice, the same
        ("src/AxProcess/ProcessForm.cs", "&Details"), // R, the selected startup entry's notice, the same
        ("src/AxProcess/ProcessForm.cs", "&Copy line"), // S, the selected line
        ("src/AxProcess/ProcessForm.cs", "&End process..."), // R, the selected process, asked again
        ("src/AxProcess/ProcessForm.cs", "End process &tree..."), // R, the same
        ("src/AxProcess/ProcessForm.cs", "&Start"), // R, the selected service
        ("src/AxProcess/ProcessForm.cs", "S&top"), // R, the same
        ("src/AxProcess/ProcessForm.cs", "&Restart"), // R, the same
        ("src/AxProcess/ProcessForm.cs", "Turn &off"), // R, the selected startup entry
        ("src/AxProcess/ProcessForm.cs", "Turn o&n"), // R, the same
        ("src/AxProcess/ProcessForm.cs", "&Remove..."), // R, the same, asked again
        ("src/AxStart/StartForm.cs", "&Start"), // P, the selected program
        ("src/AxStart/StartForm.cs", "Start as &administrator"), // P, the same, Windows' own question first
        ("src/AxTask/TaskForm.Actions.cs", "&"), // P, a list's action, the user's configuration; one with a hidden field is never for the tools
        ("src/AxTask/TaskForm.Commands.cs", "&No recent top folders"), // R, a recent top folder
        ("src/AxTask/TaskForm.cs", "Add &Done to every item"), // R, the list named
        ("src/AxTask/TaskForm.cs", "Remove Do&ne from every item"), // R, the same
        ("src/AxTask/TaskForm.cs", "Sto&p the running action"), // ends an action
        ("src/AxTask/TaskForm.cs", "Ar&chive"), // R, the selected list
        ("src/AxTask/TaskForm.cs", "Ar&chive"), // R, the selected item
        ("src/AxTemplate/LauncherForm.cs", "&Copy without putting in"), // S, the filled template onto the clipboard, where no program acts on it
        ("src/AxTerminal/TerminalForm.NewShell.cs", "var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem(ShellMenuLabels.Switch(i, shell, taken), null, (_, _) => SwitchShell(shell))"), // P, the user's own shell by its name
        ("src/AxTerminal/TerminalForm.Ui.cs", "&New session..."), // P, a form the user fills
        ("src/AxTerminal/TerminalForm.Ui.cs", "var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem(text, null, (_, _) => SwitchShell(kind)), CommandMark.Act));"), // P, a built-in shell by its name
        ("src/AxTerminal/TerminalForm.Ui.cs", "Install &PowerShell 7..."), // P, winget, asked again by its own notice
        ("src/AxTerminal/TerminalForm.Ui.cs", "Install Git, for Git &Bash..."), // P, the same
        ("src/AxTerminal/TerminalForm.Ui.cs", "C&ustom shell..."), // P, a form the user fills
        ("src/AxTerminal/TerminalForm.Ui.cs", "&Add a shell..."), // T, two notices the user fills
        ("src/AxTerminal/TerminalForm.Ui.cs", "Res&tart shell"), // P, the same shell
        ("src/AxTerminal/TerminalForm.Ui.cs", "&Export transcript..."), // FW, the Windows picker
        ("src/AxTerminal/TerminalForm.Ui.cs", "&Clear transcript"), // empties the transcript, the user's record of what ran, no undo
    ];

    /// <summary>
    /// Every act command of every window (read from the sources, never a hand list of the windows that send): each
    /// declares its payload (<c>Payload =</c>, <c>CommandPalette.Carrying</c>), is never run for the tools
    /// (<c>CommandPalette.NeverForAxKitTools</c>), has a key alone and no menu item a tool can run (<c>AddKey</c>), or is
    /// named in <see cref="SendsNothingChosen"/> with what its question shows instead. A new act command fails here,
    /// listed in the words to paste, until one of these is true.
    /// </summary>
    [Fact]
    public void Every_act_command_declares_its_payload_is_never_for_the_tools_or_is_named()
    {
        var found = ActCommands().ToList();
        var named = SendsNothingChosen.ToList();
        var missing = found.ToList();
        foreach (var entry in named)
        {
            missing.Remove(entry);
        }

        var extra = named.ToList();
        foreach (var entry in found)
        {
            extra.Remove(entry);
        }

        Assert.True(missing.Count == 0 && extra.Count == 0,
            "Act commands without a payload that SendsNothingChosen does not name:\n"
            + string.Join("\n", missing.Select(entry => $"        (\"{entry.File}\", \"{entry.First.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\"),"))
            + "\nNamed and no longer found:\n" + string.Join("\n", extra.Select(entry => $"{entry.File}: {entry.First}")));
    }

    /// <summary>
    /// The act commands of every source outside AxKit.Core that send nothing declared: each by its file and the first
    /// text of its statement (the first string written in it, or its first line), the statement read from the line of
    /// the mark back to where its parentheses open and on to where they close, so that a mark on a later line of an
    /// item is read with the item's start.
    /// </summary>
    private static IEnumerable<(string File, string First)> ActCommands()
    {
        var src = Path.Combine(Root, "src");
        var files = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Root, path).Replace('\\', '/'))
            .Where(file => !file.StartsWith("src/AxKit.Core/", StringComparison.Ordinal) && !file.Contains("/bin/", StringComparison.Ordinal) && !file.Contains("/obj/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var lines = Source(file).Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].Contains("CommandMark.Act", StringComparison.Ordinal) || lines[i].Contains("public static", StringComparison.Ordinal))
                {
                    continue;
                }

                var start = i;
                while (start > 0 && Balance(lines, start, i) < 0)
                {
                    start--;
                }

                var end = i;
                while (end < lines.Length - 1 && Balance(lines, start, end) > 0)
                {
                    end++;
                }

                var statement = string.Join("\n", lines[start..(end + 1)]);
                if (statement.Contains("Payload =", StringComparison.Ordinal) || statement.Contains("Carrying(", StringComparison.Ordinal)
                    || statement.Contains("NeverForAxKitTools(", StringComparison.Ordinal) || statement.Contains("AddKey(", StringComparison.Ordinal))
                {
                    continue;
                }

                var literal = Regex.Match(statement, "\"([^\"]*)\"");
                var first = lines[start];
                var comment = first.IndexOf(" //", StringComparison.Ordinal);
                yield return (file, literal.Success ? literal.Groups[1].Value : (comment >= 0 ? first[..comment] : first).Trim());
            }
        }
    }

    /// <summary>Opening minus closing parentheses and braces over the lines, outside strings and characters.</summary>
    private static int Balance(string[] lines, int from, int to)
    {
        var balance = 0;
        for (var i = from; i <= to; i++)
        {
            var code = Regex.Replace(lines[i], "\"(?:[^\"\\\\]|\\\\.)*\"|'(?:[^'\\\\]|\\\\.)'", string.Empty);
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            code = comment >= 0 ? code[..comment] : code;
            balance += code.Count(c => c is '(' or '{') - code.Count(c => c is ')' or '}');
        }

        return balance;
    }

    [Fact]
    public void The_question_with_a_payload_is_the_users_alone()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        // The window's run asks with the declared payload, and the Yes sends only what the question showed.
        Assert.Contains("CommandPalette.PayloadOf(found.Item)", mcp, StringComparison.Ordinal);
        Assert.Contains("McpRun.PayloadRefusal(payload,", mcp, StringComparison.Ordinal);        // The list, its explanation and a notice in its place are withheld from axKit Tools; the tools read the
        // question by its name without the payload.
        Assert.Contains("var toolName = McpRun.AskName(client, label, menu, target.Shown, text, opens, AppName);", mcp, StringComparison.Ordinal);
        Assert.Contains("NotForAxKitTools = true,\n            ToolName = toolName,", mcp, StringComparison.Ordinal);
        Assert.Contains("public Notice ExplainNotice() => (Notice.Plain(ExplainTitle, ExplainText) with { NotForAxKitTools = NotForAxKitTools }).ByUser();", mcp, StringComparison.Ordinal);
        Assert.DoesNotContain("Notice.Plain(request.ExplainTitle, request.ExplainText)", Source("src/AxChatCloud/MainForm.Mcp.cs"), StringComparison.Ordinal);
        Assert.Contains("OfferedRequestShownIn(Area, request);", Source("src/AxChatCloud/MainForm.Mcp.cs"), StringComparison.Ordinal);
    }

    // ---- one rule of what a tool may read (sources) ----

    [Fact]
    public void State_list_text_and_field_read_through_one_rule()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var channel = Source("src/AxKit.Forms/McpChannel.cs");
        var state = mcp[mcp.IndexOf("internal object McpState()", StringComparison.Ordinal)..];
        Assert.Contains(": ReadingForTools(focused);", state[..state.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.DoesNotContain("WindowReading.ValueOf(focused)", state[..state.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.Contains("name = _form.ReadingForTools(list).Name", channel, StringComparison.Ordinal);
        Assert.Contains("name = _form.ReadingForTools(focused).Name", channel, StringComparison.Ordinal);
        Assert.DoesNotContain("name = list.AccessibleName", channel, StringComparison.Ordinal);
        Assert.True(Before(Body(mcp, "internal object McpFocusField("), FieldWithheld, "form.Reach("));
        // The message field and the command field give their names alone: not the window's text for the tools.
        Assert.Contains("!ReferenceEquals(McpMainText(box), box)", mcp, StringComparison.Ordinal);
    }

    /// <summary>
    /// Security rule SR-106: a notice or a question withheld from axKit Tools keeps the window's text from them in four
    /// branches, the value of <c>ReadingForTools</c>, the list answer, the text answer and the field tool, each pinned in the source with
    /// what it returns and before what it guards (<see cref="WithholdingProblems"/>); the planted test below shows each
    /// branch's absence found.
    /// </summary>
    [Fact]
    public void A_withheld_notice_keeps_the_value_the_list_and_the_text_from_the_tools()
    {
        Assert.Empty(WithholdingProblems(Source("src/AxKit.Forms/AxKitForm.Mcp.cs"), Source("src/AxKit.Forms/McpChannel.cs")));
    }

    [Fact]
    public void A_withholding_branch_taken_out_is_found()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var channel = Source("src/AxKit.Forms/McpChannel.cs");
        Assert.Equal(["the definition of WithholdsFromAxKitTools"], WithholdingProblems(mcp.Replace(WithholdsDefinition, string.Empty, StringComparison.Ordinal), channel));
        Assert.Equal(["ReadingForTools gives no value while withheld"], WithholdingProblems(mcp.Replace(ValueWithheld, string.Empty, StringComparison.Ordinal), channel));
        Assert.Equal(["List answers no list while withheld"], WithholdingProblems(mcp, channel.Replace(ListWithheld, string.Empty, StringComparison.Ordinal)));
        Assert.Equal(["Text answers no text while withheld"], WithholdingProblems(mcp, channel.Replace(TextWithheld, string.Empty, StringComparison.Ordinal)));
        Assert.Equal(["McpFocusField reaches no field while withheld"], WithholdingProblems(mcp.Replace(FieldWithheld, string.Empty, StringComparison.Ordinal), channel));
    }

    private const string FieldWithheld = "        if (WithholdsFromAxKitTools)\n        {\n            return new { error = McpChannel.WithheldWords };\n        }\n";

    private const string WithholdsDefinition = "internal bool WithholdsFromAxKitTools => NoticeOpen && Overlay.Shown is { NotForAxKitTools: true } || WithheldRequestShown;";
    private const string ValueWithheld = "        if (WithholdsFromAxKitTools)\n        {\n            return (control.AccessibleName, null);\n        }\n";
    private const string ListWithheld = "        if (_form.WithholdsFromAxKitTools && !ReferenceEquals(list, _form.WithheldRequestList))\n        {\n            return new { error = WithheldWords };\n        }\n";
    private const string TextWithheld = "        if (_form.WithholdsFromAxKitTools)\n        {\n            return new { error = WithheldWords };\n        }\n";

    /// <summary>The branches of SR-106 missing from the two sources, or out of place: each must stand in its method before the line it guards.</summary>
    private static List<string> WithholdingProblems(string mcp, string channel)
    {
        var problems = new List<string>();
        if (!mcp.Contains(WithholdsDefinition, StringComparison.Ordinal))
        {
            problems.Add("the definition of WithholdsFromAxKitTools");
        }

        if (!Before(Body(mcp, "internal (string? Name, string? Value) ReadingForTools(Control control)"), ValueWithheld, "return (control.AccessibleName, WindowReading.ValueOf(control));"))
        {
            problems.Add("ReadingForTools gives no value while withheld");
        }

        if (!Before(Body(channel, "private object List()"), ListWithheld, "return new { name = _form.ReadingForTools(list).Name"))
        {
            problems.Add("List answers no list while withheld");
        }

        if (!Before(Body(channel, "private object Text()"), TextWithheld, "_form.McpMainText(focused)"))
        {
            problems.Add("Text answers no text while withheld");
        }

        if (!Before(Body(mcp, "internal object McpFocusField("), FieldWithheld, "form.Reach("))
        {
            problems.Add("McpFocusField reaches no field while withheld");
        }

        return problems;
    }

    /// <summary>The body of the method whose signature is <paramref name="signature"/>, to its closing brace at four spaces; empty when there is none.</summary>
    private static string Body(string source, string signature)
    {
        var start = source.IndexOf(signature, StringComparison.Ordinal);
        if (start < 0)
        {
            return string.Empty;
        }

        var end = source.IndexOf("\n    }\n", start, StringComparison.Ordinal);
        return end < 0 ? source[start..] : source[start..end];
    }

    /// <summary>Whether <paramref name="guard"/> stands in <paramref name="body"/> and before <paramref name="guarded"/>, which stands there too.</summary>
    private static bool Before(string body, string guard, string guarded)
    {
        var at = body.IndexOf(guard, StringComparison.Ordinal);
        var then = body.IndexOf(guarded, StringComparison.Ordinal);
        return at >= 0 && then > at;
    }

    /// <summary>
    /// Security rule SR-109: axChatCloud's override counts the requests that wait, the one shown and the one behind the
    /// message, against <c>McpRun.MaxWaiting</c> and answers false before it adds one, so that the base asks in a notice.
    /// </summary>
    [Fact]
    public void AxChatCloud_keeps_at_most_MaxWaiting_requests_waiting()
    {
        Assert.Empty(OfferLimitProblems(Source("src/AxChatCloud/MainForm.Mcp.cs")));
        Assert.Equal(3, McpRun.MaxWaiting);
    }

    [Fact]
    public void The_limit_of_waiting_requests_taken_out_is_found()
    {
        var source = Source("src/AxChatCloud/MainForm.Mcp.cs");
        Assert.Equal(["ShowOfferedRequest refuses past McpRun.MaxWaiting before it adds the request"], OfferLimitProblems(source.Replace(OfferLimit, string.Empty, StringComparison.Ordinal)));
    }

    private const string OfferLimit = "        if (_offers.Count + (_offerShown is null ? 0 : 1) + (RequestWaits ? 1 : 0) >= McpRun.MaxWaiting)\n        {\n            return false;\n        }\n";

    /// <summary>
    /// Security rule SR-110, its second branch: a window its user put away answers nothing, the broker's hello included,
    /// refused in <c>AnswerTo</c> before any verb is answered. Each check is shown failing on the line taken out in memory.
    /// </summary>
    [Fact]
    public void A_window_put_away_answers_the_tools_nothing()
    {
        var channel = Source("src/AxKit.Forms/McpChannel.cs");
        Assert.True(PutAwayRefused(channel));
        Assert.False(PutAwayRefused(channel.Replace("if (_form.PutAway)", "if (false)", StringComparison.Ordinal)));
    }

    private static bool PutAwayRefused(string channel) =>
        Before(Body(channel, "private string AnswerTo(string verb, string argument)"), "if (_form.PutAway)\n            {\n", "return verb switch")
        && Body(channel, "private string AnswerTo(string verb, string argument)").Contains("return JsonSerializer.Serialize(new { error = \"This window is hidden: its user put it away", StringComparison.Ordinal);

    /// <summary>
    /// Security rule SR-112, the parts no behaviour test reaches: a run's text is never typed into a notice's hidden
    /// field (refused with <c>McpRun.TextHidden</c> before the notice is filled), and <c>axkit_window_field</c> moves the
    /// focus and selects, never typing, checking or pressing: neither <c>McpFocusField</c> nor <c>FormControls.Reach</c>
    /// sets a text, a check or clicks. Each check is shown failing on a planted line in memory.
    /// </summary>
    [Fact]
    public void A_runs_text_skips_a_hidden_field_and_the_field_tool_never_types()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var controls = Source("src/AxKit.Forms/FormControls.cs");
        Assert.True(HiddenFieldSkipped(mcp));
        Assert.False(HiddenFieldSkipped(mcp.Replace("if (input.Hidden)", "if (false)", StringComparison.Ordinal)));
        Assert.Empty(FieldToolTypes(mcp, controls));
        Assert.Equal(["FormControls.Reach sets '.Text ='"], FieldToolTypes(mcp, controls.Replace("found.Control.Select();", "found.Control.Select();\n        found.Control.Text = wanted;", StringComparison.Ordinal)));
        Assert.Equal(["McpFocusField sets '.PerformClick('"], FieldToolTypes(mcp.Replace("form.Reach(field, selectContents);", "form.Reach(field, selectContents);\n        AcceptButton?.PerformClick();", StringComparison.Ordinal), controls));
    }

    private static bool HiddenFieldSkipped(string mcp)
    {
        var hidden = mcp.IndexOf("if (input.Hidden)\n            {\n                noted(McpRun.TextHidden);\n                return;\n            }", StringComparison.Ordinal);
        return hidden >= 0 && mcp.IndexOf("Overlay.Fill(text)", hidden, StringComparison.Ordinal) > hidden;
    }

    private static List<string> FieldToolTypes(string mcp, string controls)
    {
        string[] acts = [".Text =", ".Checked =", "SetItemChecked(", ".PerformClick(", "SendKeys", ".Fill("];
        var problems = new List<string>();
        foreach (var (name, body) in new[] { ("McpFocusField", Body(mcp, "internal object McpFocusField(")), ("FormControls.Reach", Body(controls, "public string? Reach(string wanted, bool selectContents)")) })
        {
            if (body.Length == 0)
            {
                problems.Add(name + " not found");
                continue;
            }

            problems.AddRange(acts.Where(act => body.Contains(act, StringComparison.Ordinal)).Select(act => $"{name} sets '{act}'"));
        }

        return problems;
    }

    /// <summary>
    /// Security rule SR-119, the two bounds no behaviour test reaches: the broker reads a window's answer to
    /// <c>MaxAnswer</c>, eight times a window's longest text, and the redaction's e-mail pattern runs without
    /// backtracking. Each check is shown failing on the bound taken out in memory.
    /// </summary>
    [Fact]
    public void The_brokers_answer_and_the_email_pattern_are_bounded()
    {
        var broker = Source("src/AxKit.Forms/McpBroker.cs");
        var redaction = Source("src/AxKit.Core/Redaction.cs");
        Assert.True(AnswerBounded(broker));
        Assert.False(AnswerBounded(broker.Replace("UserPipe.ReadLine(reader, MaxAnswer)", "reader.ReadLine()", StringComparison.Ordinal)));
        Assert.True(PatternBounded(redaction));
        Assert.False(PatternBounded(redaction.Replace(", RegexOptions.NonBacktracking)]", ")]", StringComparison.Ordinal)));
    }

    private static bool AnswerBounded(string broker) =>
        broker.Contains("private const int MaxAnswer = 8 * McpChannel.MaxText;", StringComparison.Ordinal)
        && broker.Contains("UserPipe.ReadLine(reader, MaxAnswer)", StringComparison.Ordinal)
        && !broker.Contains("reader.ReadLine()", StringComparison.Ordinal);

    private static bool PatternBounded(string redaction) =>
        redaction.Contains("[GeneratedRegex(@\"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\\.[A-Za-z]{2,}\", RegexOptions.NonBacktracking)]", StringComparison.Ordinal);

    /// <summary>What of SR-109 is missing from axChatCloud's <c>ShowOfferedRequest</c>.</summary>
    private static List<string> OfferLimitProblems(string source) =>
        Before(Body(source, "protected override bool ShowOfferedRequest(OfferedRequest request)"), OfferLimit, "_offers.Add(request);")
            ? []
            : ["ShowOfferedRequest refuses past McpRun.MaxWaiting before it adds the request"];

    /// <summary>
    /// A request a window holds to ask later (axTerminal's screen view, docs/axTerminal/SPEC.md AT-9.11) keeps
    /// axkit_window_field out as a shown question does: refused before the form is looked for, since the gate's state
    /// for the field tool sets the notice aside, and the held request with it (MC-7.10). Pinned in the source; script 16
    /// of axTerminal asks it live.
    /// </summary>
    [Fact]
    public void The_field_tool_is_refused_while_a_request_is_held()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var start = mcp.IndexOf("internal object McpFocusField(", StringComparison.Ordinal);
        var field = mcp[start..mcp.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
        var held = field.IndexOf("if (OfferedRequestHeld)\n        {\n            return new { error = McpRun.RequestWaits };", StringComparison.Ordinal);
        Assert.True(held > 0, "McpFocusField refuses with McpRun.RequestWaits while a request is held");
        Assert.True(held < field.IndexOf("OpenForm() is not", StringComparison.Ordinal), "the held request is refused before the form is looked for");
    }

    /// <summary>
    /// axTerminal's held request (AT-9.11), what no run on the hidden desktop reaches or holds, pinned in the source:
    /// the line said again once when the window comes to the front while the view still shows, after it was said only
    /// behind; the question waiting out the key test; the timer disposed with the window.
    /// </summary>
    [Fact]
    public void A_held_request_is_said_again_in_front_waits_out_the_key_test_and_its_timer_goes_with_the_window()
    {
        var screen = Source("src/AxTerminal/TerminalForm.Screen.cs");
        var start = screen.IndexOf("protected override void OnActivated(EventArgs e)", StringComparison.Ordinal);
        Assert.True(start > 0);
        var activated = screen[start..screen.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
        Assert.Contains("if (_unheardRequestLine is { } line && ScreenShown)\n        {\n            _unheardRequestLine = null;\n            Announce(EventKind.AiAsksToRun, line, false);", activated, StringComparison.Ordinal);
        Assert.Contains("_unheardRequestLine = BundleWindows.InFront() == Handle ? null : line;", screen, StringComparison.Ordinal);
        var showStart = screen.IndexOf("private void ShowHeldRequest()", StringComparison.Ordinal);
        var show = screen[showStart..screen.IndexOf("\n    }\n", showStart, StringComparison.Ordinal)];
        Assert.Contains("if (ScreenShown || KeyTestRunning || McpRun.IsUserBusy(", show, StringComparison.Ordinal);
        Assert.Contains("Disposed += (_, _) =>\n        {\n            _heldRequestTimer.Dispose();", screen, StringComparison.Ordinal);
    }

    [Fact]
    public void Find_over_a_withheld_notice_is_withheld_and_its_word_is_not_shown_again()
    {
        var find = Source("src/AxKit.Forms/AxKitForm.Find.cs");
        Assert.Contains("withheld: notice.NotForAxKitTools));", find, StringComparison.Ordinal);
        Assert.Contains("NotForAxKitTools = withheld,", find, StringComparison.Ordinal);
        Assert.Contains("_findTextWithheld && !withheld ? string.Empty : _findText", find, StringComparison.Ordinal);
    }

    // ---- the scope on a timer ----

    [Fact]
    public void Every_timer_of_the_window_base_carries_the_run_that_started_it()
    {
        var form = Source("src/AxKit.Forms/AxKitForm.cs");
        var timers = Regex.Matches(form, @"new System\.Windows\.Forms\.Timer").Count;
        Assert.Equal(timers, Regex.Matches(form, @"var context = ExecutionContext\.Capture\(\);").Count);
        Assert.Equal(timers, Regex.Matches(form, @"Carried\(context, ").Count);
        Assert.Contains("_ => OnWindow(() => _form.AsToolCall(ClientOf(argument), () => Execute(verb))),", Source("src/AxKit.Forms/McpChannel.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_timers_tick_runs_in_the_context_it_was_started_in()
    {
        // What After does, without a window: a WinForms timer's tick alone runs outside the run; through the captured
        // context it is the run's.
        AxKit.Core.ToolRunState? plain = null;
        AxKit.Core.ToolRunState? carried = null;
        var thread = new Thread(() =>
        {
            using var form = new System.Windows.Forms.Form { ShowInTaskbar = false };
            _ = form.Handle;
            AxKit.Core.ToolScope.Run(new AxKit.Core.ToolRun(AxKit.Core.ToolRunState.Unasked, "test", null), () =>
            {
                var context = ExecutionContext.Capture();
                var one = new System.Windows.Forms.Timer { Interval = 1 };
                one.Tick += (_, _) =>
                {
                    one.Dispose();
                    plain = AxKit.Core.ToolScope.State;
                    ExecutionContext.Run(context!, _ => carried = AxKit.Core.ToolScope.State, null);
                };
                one.Start();
                return 0;
            });
            var until = DateTime.UtcNow.AddSeconds(10);
            while (carried is null && DateTime.UtcNow < until)
            {
                System.Windows.Forms.Application.DoEvents();
                Thread.Sleep(5);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Equal(AxKit.Core.ToolRunState.Outside, plain);
        Assert.Equal(AxKit.Core.ToolRunState.Unasked, carried);
    }

    // ---- said where the user is (sources) ----

    [Fact]
    public void A_change_run_is_said_in_front_or_not_done()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var run = mcp[mcp.IndexOf("internal (string? Error, string Label, bool Asked, int Ticket) McpRunCommand(", StringComparison.Ordinal)..];
        Assert.True(run.IndexOf("var heardIn = mark == CommandMark.Read ? 0 : HeardIn();", StringComparison.Ordinal) < run.IndexOf("var ticket = ++_mcpRunTickets;", StringComparison.Ordinal));
        Assert.Contains("return (McpRun.NotHeard, label, false, 0);", run, StringComparison.Ordinal);
        // Asked again inside the posted run, and said there before it runs; not run when the window in front did not
        // take the words.
        Assert.True(run.IndexOf("!SaidWhereHeard(HeardIn(), label, menus, client)", StringComparison.Ordinal) < run.IndexOf("RunForMcp(client, ToolRunState.Unasked", StringComparison.Ordinal));
        Assert.True(run.IndexOf("BeginInvoke(", StringComparison.Ordinal) < run.IndexOf("!SaidWhereHeard(HeardIn(), label, menus, client)", StringComparison.Ordinal));
        Assert.Contains("heardIn == 0 || heardIn > 0 && BundleWindows.ShowsDoor(heardIn) && AppMessage.SendTo(heardIn, AppName, AppMessage.Said, [McpRun.HeardInFront(AppName, Title, label, menus, client, Sensitive)]);", mcp, StringComparison.Ordinal);
        Assert.False(AxKit.Forms.AppMessage.TakesFocus(AxKit.Forms.AppMessage.Said));
        Assert.Contains("handOver.Verb == AppMessage.Said ? SayHandedOver(handOver) : TakeHandOver(handOver)", Source("src/AxKit.Forms/AxKitForm.cs"), StringComparison.Ordinal);
        Assert.Contains("var front = BundleWindows.InFront();", mcp, StringComparison.Ordinal);
    }

    /// <summary>Every typed tool that changes something is said where the user is first, or not done.</summary>
    [Fact]
    public void Every_changing_typed_tool_is_said_in_front_or_not_done()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        Assert.Contains("if (NotHeardRefusal(McpRun.ToolHeardLabel(tool), client) is { } unheard)", Between(mcp, "internal object McpApp(", "\n    }\n"), StringComparison.Ordinal);
        var field = Between(mcp, "internal object McpFocusField(", "\n    }\n");
        Assert.True(field.IndexOf("NotHeardRefusal(McpRun.FieldHeardLabel(name), client)", StringComparison.Ordinal) is > 0 and var refusal
            && refusal < field.IndexOf("form.Reach(", StringComparison.Ordinal));
        Assert.Contains("NotHeardRefusal(McpRun.ToolHeardLabel(McpTools.DraftReport), client)", Between(mcp, "McpDraftReport(", "\n    }\n"), StringComparison.Ordinal);
        Assert.Equal("Add an item", McpRun.ToolHeardLabel(McpTools.TaskAdd));
        Assert.Equal("Draft a report", McpRun.ToolHeardLabel(McpTools.DraftReport));
        Assert.Equal("Move to the field Search", McpRun.FieldHeardLabel("Search"));
    }

    /// <summary>The window that says a run adds the marking words itself; the sender's text never carries them.</summary>
    [Fact]
    public void The_receiver_marks_what_it_says_for_a_tool()
    {
        Assert.Equal("axKit Tools: axCalc: Clear, run by Claude", McpRun.SaidInFront("axCalc: Clear, run by Claude"));
        // A sender's text that pretends to be something else is still marked, and nothing hidden in it is heard as nothing.
        Assert.StartsWith(McpRun.SaidMark, McpRun.SaidInFront("Update installed"), StringComparison.Ordinal);
        Assert.DoesNotContain("‮", McpRun.SaidInFront("a‮b"), StringComparison.Ordinal);
        Assert.Contains("McpRun.SaidInFront(", Source("src/AxKit.Forms/AxKitForm.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain(McpRun.SaidMark, McpRun.HeardInFront("axCalc", "axCalc", "C&lear", "Edit", "claude", sensitive: false), StringComparison.Ordinal);
    }

    // ---- a command that acts on no selection (sources and pure) ----

    /// <summary>
    /// The commands that act on no selection, each with its reason: a command that acts on the selection and is
    /// wrapped so would ask without naming what it acts on, so a new one joins here with its reason.
    /// </summary>
    private static readonly (string File, string Text, string Why)[] ActsOnNoSelection =
    [
        ("src/AxPass/PassForm.cs", "CommandPalette.ActsOnNoSelection(Item(\"&Undo\", Undo, ItemKeys.Undo, CommandMark.Act))", "Undo undoes the newest change to the database, wherever it was"),
        ("src/AxTask/TaskForm.cs", "CommandPalette.ActsOnNoSelection(Item(\"&Undo\", Undo, ItemKeys.Undo, CommandMark.Act))", "Undo takes back the newest step of the window, wherever it was"),
        ("src/AxMedia/MediaForm.cs", "CommandPalette.ActsOnNoSelection(CommandPalette.Marked(new ToolStripMenuItem(\"&Clear queue\"", "Clear queue empties the whole queue, whatever is selected"),
        ("src/AxFile/FileForm.cs", "CommandPalette.ActsOnNoSelection(Add(actions, new Command(\"Un&do\"", "Undo takes back the newest file operation, whatever is selected"),
    ];

    /// <summary>
    /// MC-7.3: an item window's Undo (axPass's, axTask's) undoes the last step whatever is selected, axFile's Undo the
    /// newest file operation, and axMedia's Clear queue empties the whole queue, so a tool's question for it names no target, and its Yes is not refused
    /// because the selection moved: the item is marked so, and the window reads the mark.
    /// </summary>
    [Fact]
    public void A_command_that_acts_on_no_selection_names_no_target_and_its_yes_stands_when_the_selection_moves()
    {
        foreach (var (file, text, why) in ActsOnNoSelection)
        {
            Assert.True(Source(file).Contains(text, StringComparison.Ordinal), $"{file}: {why}");
        }

        // Those are the only commands so marked.
        var marked = Directory.GetFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => Path.GetFileName(path) != "CommandPalette.cs")
            .Sum(path => Regex.Matches(File.ReadAllText(path), @"ActsOnNoSelection\(").Count);
        Assert.Equal(ActsOnNoSelection.Length, marked);

        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        Assert.Contains("AskToRunMcp(client, label, menus, CommandPalette.ActsOnSelection(found.Item),", mcp, StringComparison.Ordinal);
        var ask = Between(mcp, "private void AskToRunMcp(", "\n    }\n");
        Assert.Contains("RunTarget TargetNow() => onSelection ? McpTarget() : RunTarget.None;", ask, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(ask, @"McpTarget\(\)"));

        // The run with no target: none at the question and none at the Yes, which nothing refuses.
        Assert.Null(McpRun.TargetRefusal(RunTarget.None, RunTarget.None));

        using var item = new System.Windows.Forms.ToolStripMenuItem("&Undo");
        Assert.True(AxKit.Forms.CommandPalette.ActsOnSelection(item));
        Assert.Same(item, AxKit.Forms.CommandPalette.ActsOnNoSelection(item));
        Assert.False(AxKit.Forms.CommandPalette.ActsOnSelection(item));
    }

    /// <summary>No question about a tool's own run is read by the tools, whether it carries a payload or not.</summary>
    [Fact]
    public void Every_question_about_a_tools_run_is_withheld_from_the_tools()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        var ask = Between(mcp, "private void AskToRunMcp(", "\n    }\n");
        Assert.DoesNotContain("NotForAxKitTools = payload is not null", ask, StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(ask, @"NotForAxKitTools = true").Count);
    }

    // ---- a template put into the field the user sends next ----

    /// <summary>MC-7.3a: a template put into a conversation window's field is said as the field would hold it, the clipboard's place named when it stays empty.</summary>
    [Fact]
    public void A_template_put_into_the_field_is_said_as_the_field_would_hold_it()
    {
        Assert.Equal("nothing yet; it puts the template into the field, which then holds what your next Enter sends: 1 line: git push --force", McpRun.PutTemplateInField("git push --force", clipboardLeftEmpty: false).Words);
        Assert.Equal("git push --force", McpRun.PutTemplateInField("git push --force", clipboardLeftEmpty: false).Raw);
        // The clipboard's words come before the field's text, so that the list's name, which cuts a long payload, keeps them.
        var withClip = McpRun.PutTemplateInField(new string('x', 400), clipboardLeftEmpty: true).Words;
        Assert.StartsWith("nothing yet; it puts the template into the field" + McpRun.TemplateClipboardLeftEmpty + ", which then holds", withClip, StringComparison.Ordinal);
        Assert.Contains(McpRun.TemplateClipboardLeftEmpty, McpRun.ShownText(withClip), StringComparison.Ordinal);
        Assert.Equal(McpRun.NoFieldForTemplate, McpRun.PutTemplateInField(null, clipboardLeftEmpty: true).Words);
        // Another field is another payload, whatever the words.
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.PutTemplateInField("ls", false), McpRun.PutTemplateInField("ls -la", false)));
    }

    /// <summary>
    /// MC-7.3a: in a conversation window the templates are act and carry the field as it would be; the run puts in the
    /// text the question showed, its file not read again, and reads no clipboard, asked or not; the editors' stay change.
    /// </summary>
    [Fact]
    public void A_conversation_windows_template_asks_first_with_the_field_as_it_would_be()
    {
        var templates = Source("src/AxKit.Forms/AxKitForm.Templates.cs");
        Assert.Contains("actions.DropDownItems.Add(CreateInsertTemplateMenu([], InsertIntoTemplateField, TemplatePayload));", Source("src/AxKit.Forms/AxKitForm.cs"), StringComparison.Ordinal);
        Assert.Contains("private ToolStripMenuItem CreateTemplatesMenu(IReadOnlyList<EditorTemplate> own) => CreateInsertTemplateMenu(own, InsertTemplate);", Source("src/AxKit.Forms/TextEditorForm.Templates.cs"), StringComparison.Ordinal);
        var sent = Between(templates, "private void InsertSentNext(", "\n    }\n");
        Assert.True(sent.IndexOf("InsertUserTemplate(template, insert);", StringComparison.Ordinal) < sent.IndexOf("insert(template.Title, template.Text);", StringComparison.Ordinal));
        Assert.Contains("if (ToolScope.State == ToolRunState.Outside)", sent, StringComparison.Ordinal);
        Assert.Contains("InsertInto(field, name, template, readClipboard: ToolScope.State == ToolRunState.Outside);", Between(templates, "private void InsertIntoTemplateField(", "\n    }\n"), StringComparison.Ordinal);
        // The payload and the insert make the field's text by the same method, the clipboard's place empty in the payload.
        var payload = Between(templates, "private AxKit.Core.Mcp.RunPayload TemplatePayload(", "\n    }\n");
        Assert.Contains("Made(field, template, string.Empty)", payload, StringComparison.Ordinal);
        Assert.Contains("TextTemplate.Into(field.Text, field.SelectionStart, field.SelectionLength,", payload, StringComparison.Ordinal);
        Assert.Contains("Made(field, template, clipboard)", Between(templates, "private void InsertInto(", "\n    }\n"), StringComparison.Ordinal);
        // The payload and the insert ask the field the same: one condition.
        Assert.Contains("if (TemplateFieldNow() is not { } field)", payload, StringComparison.Ordinal);
        Assert.Contains("if (TemplateFieldNow() is not { } field)", Between(templates, "private void InsertIntoTemplateField(", "\n    }\n"), StringComparison.Ordinal);
        Assert.Single(Regex.Matches(templates, @"TemplateField is "));
    }

    // ---- the target whole ----

    /// <summary>MC-7.3: the explanation gives a target whole, one name a line; a list's name or a notice that cuts it says how many more there are.</summary>
    [Fact]
    public void The_explanation_gives_the_target_whole_and_a_cut_target_says_how_many_more()
    {
        var names = Enumerable.Range(1, 40).Select(i => $"report number {i:00} of the quarter.pdf").ToList();
        var shown = $"{McpRun.Names(names)} in files";
        Assert.True(shown.Length > McpRun.TargetShownLength);

        var cut = McpRun.ShownTarget(shown, names);
        // The first five names stand whole in 200 characters; the sixth is cut and counted among the rest.
        Assert.EndsWith("... and 35 more, 40 in all", cut, StringComparison.Ordinal);
        Assert.Contains("and 35 more, 40 in all", McpRun.AskName("claude", "&Delete", "File", shown, names: names), StringComparison.Ordinal);
        Assert.Contains("and 35 more, 40 in all", McpRun.AskText("claude", "&Delete", "File", shown, names: names), StringComparison.Ordinal);

        // The explanation starts with the words whole, the folder in them, then each selected thing, then the folder's path.
        var explain = McpRun.ExplainText("claude", "&Delete", "File", shown, names: names, folder: @"C:\work\files");
        Assert.Contains("# What it would act on\n\n" + shown + "\n\nThe 40 selected, one a line:\n\n" + string.Join("\n", names) + "\n\nIn the folder C:\\work\\files\n\n", explain, StringComparison.Ordinal);
        Assert.Contains(" in files", explain, StringComparison.Ordinal);
        // The notice, whose first sentence cuts the target, gives it whole as well.
        Assert.Contains("What it would act on, whole:\n\n" + shown + "\n\nThe 40 selected, one a line:\n\n" + string.Join("\n", names), McpRun.AskText("claude", "&Delete", "File", shown, names: names, folder: @"C:\work\files"), StringComparison.Ordinal);
        Assert.DoesNotContain("What it would act on, whole", McpRun.AskText("claude", "&Delete", "File", "a.txt and b.txt in files", names: ["a.txt", "b.txt"]), StringComparison.Ordinal);

        // A target of one thing is given whole in the explanation, however long, and cut with three dots elsewhere.
        var one = new string('a', 500);
        Assert.Contains("# What it would act on\n\n" + one + "\n\n", McpRun.ExplainText("claude", "&Open", "File", one), StringComparison.Ordinal);
        Assert.EndsWith("...", McpRun.ShownTarget(one), StringComparison.Ordinal);
        Assert.Equal(McpRun.ShownTarget(one), McpRun.ShownTarget(one, [one]));
        // Short, nothing is cut or counted.
        Assert.Equal("a.txt and b.txt in files", McpRun.ShownTarget("a.txt and b.txt in files", ["a.txt", "b.txt"]));

        // The windows hand the names over: axFile's selected entries and its folder, the item windows' selected rows.
        Assert.Contains("{ Names = selected, Folder = RealFolder ?? string.Empty }", Source("src/AxFile/FileForm.cs"), StringComparison.Ordinal);
        Assert.Contains("{ Names = SelectedNames() }", Source("src/AxKit.Forms/ItemForm.cs"), StringComparison.Ordinal);
        var ask = Between(Source("src/AxKit.Forms/AxKitForm.Mcp.cs"), "private void AskToRunMcp(", "\n    }\n");
        Assert.Single(Regex.Matches(ask, @"target\.Names\)"));
        Assert.Equal(2, Regex.Matches(ask, @"target\.Names, target\.Folder\)").Count);
    }

    /// <summary>
    /// MC-7.3: the heading over the names says what they are for every count, the selected; in an item window whose
    /// words name the row you are on and a count, one selected row that is another is never read as the row's whole
    /// name, and a cut of those words counts nothing, since they do not list the names.
    /// </summary>
    [Fact]
    public void The_names_are_the_selected_under_one_heading_whatever_the_count()
    {
        var whole = McpRun.TargetWhole("Fix the tap, and 1 selected", ["Buy milk"]);
        Assert.Equal("Fix the tap, and 1 selected\n\nThe 1 selected, one a line:\n\nBuy milk", whole);
        Assert.Equal("Fix the tap", McpRun.TargetWhole("Fix the tap"));

        var row = new string('t', 300);
        Assert.EndsWith("...", McpRun.ShownTarget($"{row}, and 3 selected", ["Buy milk", "Call Sam", "Pay rent"]), StringComparison.Ordinal);
    }

    // ---- the Yes compares last ----

    /// <summary>
    /// MC-7.3: the Yes reads the door first, its one await, and then compares the target, the payload and the path and
    /// runs, with no await in between, so that nothing the run depends on is read before an await and used after it.
    /// </summary>
    [Fact]
    public void The_yes_reads_the_door_first_and_compares_last()
    {
        var ask = Between(Source("src/AxKit.Forms/AxKitForm.Mcp.cs"), "private void AskToRunMcp(", "\n    }\n");
        var yes = ask[ask.IndexOf("void Yes()", StringComparison.Ordinal)..ask.IndexOf("void No()", StringComparison.Ordinal)];
        Assert.Single(Regex.Matches(yes, @"\bawait\b"));
        var door = yes.IndexOf("await Task.Run(() => ToolsDoor);", StringComparison.Ordinal);
        Assert.True(door > 0);
        foreach (var step in new[] { "McpRun.TargetRefusal(target, TargetNow())", "McpRun.PayloadRefusal(payload,", "ToolPaths.RefusalOfText(text, McpTextFolder)", "WhyNotRunForMcp(allowed)", "RunForMcp(client, ToolRunState.Allowed, label, item, text);" })
        {
            Assert.True(yes.IndexOf(step, StringComparison.Ordinal) > door, step);
        }
    }

    // ---- what changes a kept setting is the user's ----

    /// <summary>
    /// axTerminal's Remove a shell is never for axKit Tools (it changes a kept setting), and a removal the settings
    /// refused never ends the shell in use.
    /// </summary>
    [Fact]
    public void Remove_a_shell_is_never_for_the_tools_and_a_refused_removal_keeps_the_shell()
    {
        Assert.Contains("var removeShell = CommandPalette.NeverForAxKitTools(new ToolStripMenuItem(\"Remo&ve a shell\"), WithheldReason.Setting);", Source("src/AxTerminal/TerminalForm.Ui.cs"), StringComparison.Ordinal);
        var remove = Between(Source("src/AxTerminal/TerminalForm.NewShell.cs"), "private void RemoveShellInUse(", "\n    }\n");
        var check = remove.IndexOf("if (!ForgetUserShell(shell))", StringComparison.Ordinal);
        Assert.True(check > 0 && check < remove.IndexOf("ForceSwitch(fallback, null);", StringComparison.Ordinal));
    }

    /// <summary>
    /// axMedia's Faster, Slower and Normal speed change the kept speed, and axChatCloud's Forget this folder's trust
    /// writes the consent file: kept settings, never for axKit Tools (mcp.md MC-7.0), so that a tool's run never half
    /// does one and hears "Not done".
    /// </summary>
    [Fact]
    public void The_speed_and_a_folders_trust_are_never_for_the_tools()
    {
        var media = Source("src/AxMedia/MediaForm.cs");
        Assert.Contains("CommandPalette.NeverForAxKitTools(Add(play, new Command(\"Fa&ster\"", media, StringComparison.Ordinal);
        Assert.Contains("CommandPalette.NeverForAxKitTools(Add(play, new Command(\"S&lower\"", media, StringComparison.Ordinal);
        Assert.Contains("CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem(\"N&ormal speed\"", media, StringComparison.Ordinal);
        Assert.Contains("CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem(\"Forget this folder's tr&ust\"", Source("src/AxChatCloud/MainForm.Ui.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// axMCP's Undo is never for axKit Tools (it changes Your servers, which the settings door refuses in every run
    /// through them), and a step whose undo the settings refused stays for the user's next Ctrl+Z, "Undone" unsaid.
    /// </summary>
    [Fact]
    public void AxMCPs_undo_is_never_for_the_tools_and_a_refused_undo_keeps_its_step()
    {
        var form = Source("src/AxMCP/MCPForm.cs");
        Assert.Contains("CommandPalette.NeverForAxKitTools(Item(\"&Undo\", Undo, ItemKeys.Undo, CommandMark.Act), WithheldReason.Setting)", form,StringComparison.Ordinal);
        var undo = Between(form, "protected override void Undo()", "\n    }\n");
        var check = undo.IndexOf("if (!step.Undo())", StringComparison.Ordinal);
        Assert.True(check > 0, "the refused undo is checked");
        Assert.True(check < undo.IndexOf("_undo = null;", StringComparison.Ordinal), "the step is dropped only after its undo went through");
        Assert.True(undo.IndexOf("_undo = null;", StringComparison.Ordinal) < undo.IndexOf("Announce(\"Undone: \"", StringComparison.Ordinal), "Undone is said only after");
    }

    /// <summary>
    /// MC-7.3a: an item window's Undo asked for a tool says the step it takes back by its own words, and the Yes
    /// compares them, so that a Yes after another step came runs nothing; axMCP's Change... names the argument it sets.
    /// </summary>
    [Fact]
    public void An_undo_asked_for_a_tool_says_what_it_takes_back()
    {
        Assert.Equal("nothing; it takes back: Done: Fix the tap", McpRun.TakesBack("Done: Fix the tap").Words);
        Assert.Equal("Done: Fix the tap", McpRun.TakesBack("Done: Fix the tap").Raw);
        Assert.Equal(McpRun.NothingToTakeBack, McpRun.TakesBack(null).Words);
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.TakesBack("Done: Fix the tap"), McpRun.TakesBack("Added Buy milk")));
        Assert.Contains("() => AxKit.Core.Mcp.McpRun.TakesBack(_undo.Newest?.Said)", Source("src/AxTask/TaskForm.cs"), StringComparison.Ordinal);
        Assert.Contains("() => AxKit.Core.Mcp.McpRun.TakesBack(_undo.Count == 0 ? null : _undo[^1].Said)", Source("src/AxPass/PassForm.cs"), StringComparison.Ordinal);
        Assert.Contains("Payload = () => AxKit.Core.Mcp.McpRun.TakesBack(_actions.Newest()?.Text)", Source("src/AxFile/FileForm.cs"), StringComparison.Ordinal);

        var history = new AxKit.Core.StepHistory(2);
        Assert.Null(history.Newest);
        history.Add(new AxKit.Core.Step([], "first"));
        history.Add(new AxKit.Core.Step([], "second"));
        Assert.Equal("second", history.Newest?.Said);
        Assert.Equal(2, history.Count);

        Assert.Contains("$\"{key}\\n{title}\"", Between(Source("src/AxMCP/MCPForm.cs"), "private AxKit.Core.Mcp.RunPayload ArgumentPayload()", "\n    }\n"), StringComparison.Ordinal);
    }

    /// <summary>
    /// MC-7.0 (the maintainer's decision of 2026-12-16): a tool changes axTask's items unasked because Ctrl+Z takes
    /// its changes back, so axTask keeps every step until the window closes; under a cap enough of a tool's changes
    /// pushed the user's older steps, and its own first ones, out of reach.
    /// </summary>
    [Fact]
    public void AxTask_keeps_every_step_of_a_session_for_Ctrl_Z()
    {
        Assert.Contains("private readonly StepHistory _undo = new(StepHistory.NoCap);", Source("src/AxTask/TaskForm.Commands.cs"), StringComparison.Ordinal);

        var history = new AxKit.Core.StepHistory(AxKit.Core.StepHistory.NoCap);
        for (var i = 1; i <= 500; i++)
        {
            history.Add(new AxKit.Core.Step([], $"step {i}"));
        }

        Assert.Equal(500, history.Count);
        Assert.Equal("step 500", history.Newest?.Said);
    }

    /// <summary>
    /// MC-7.3a: the name of a question about a tool's run carries what the run would send, and it never reaches the
    /// recent actions, which go to AI help and a report: the re-read at a typed key is said on the question's list,
    /// never through the window's Announce (which records), and the focus a report or AI help describes is the
    /// request's tool name while the question waits.
    /// </summary>
    [Fact]
    public void A_questions_payload_never_reaches_the_recent_actions()
    {
        var show = Between(Source("src/AxKit.Forms/AxKitForm.Mcp.cs"), "protected bool ShowOfferedRequestIn(", "\n    }\n");
        Assert.Contains("typed: () => EventDoor.SayOn(EventKind.QuestionReadAgain, area, request.Name, true)", show, StringComparison.Ordinal);
        Assert.Contains("typed: () => EventDoor.SayOn(EventKind.QuestionReadAgain, Area, request.Name, true)", Source("src/AxChatCloud/MainForm.Mcp.cs"), StringComparison.Ordinal);
        var announced = Directory.GetFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => File.ReadAllText(path).Contains("Announce(EventKind.QuestionReadAgain, request.Name", StringComparison.Ordinal))
            .ToList();
        Assert.Empty(announced);

        // The door's SayOn says on the control and records nothing; the window's Speak is what records.
        var sayOn = Between(Source("src/AxKit.Forms/EventDoor.cs"), "public static bool SayOn(", "\n    }\n");
        Assert.DoesNotContain("Recent", sayOn, StringComparison.Ordinal);

        var focus = Between(Source("src/AxKit.Forms/AxKitForm.Report.cs"), "internal string FocusDescription(", "\n    }\n");
        var withheld = focus.IndexOf("ReferenceEquals(control, WithheldRequestList) ? _requestShown?.ToolName", StringComparison.Ordinal);
        Assert.True(withheld > 0, "the question's list is named by its tool name");
        Assert.True(withheld < focus.IndexOf("control.AccessibleName", StringComparison.Ordinal), "before the control's own name is read");
    }

    /// <summary>
    /// MC-3.1: the question's words about an act hold for one that stays in the window as well (Clear transcript, an
    /// Undo, a template): it acts outside, or inside it takes away what no Ctrl+Z brings back or fills what the user
    /// sends next; and a payload is compared at the Yes, whatever it is, so the explanation says Yes runs, not sends.
    /// </summary>
    [Fact]
    public void The_question_says_an_act_may_take_away_what_no_ctrl_z_brings_back()
    {
        Assert.Contains("It acts outside this window, or inside it takes away what no undo brings back or fills what you send next: it may delete", McpRun.ExplainText("claude", "&Clear transcript", "Session", string.Empty), StringComparison.Ordinal);
        Assert.Contains("It acts outside the window, or inside it takes away what no undo brings back or fills what you send next: it may delete", McpRun.AskText("claude", "&Clear transcript", "Session", string.Empty), StringComparison.Ordinal);
        Assert.Contains("This is what the window holds now; Yes runs it only while this is still the same.", McpRun.ExplainText("claude", "&Undo", "Actions", string.Empty, payload: "nothing; it takes back: Done: Fix the tap"), StringComparison.Ordinal);
    }

    private static string Between(string text, string start, string end)
    {
        var from = text.IndexOf(start, StringComparison.Ordinal);
        Assert.True(from >= 0, start);
        var to = text.IndexOf(end, from, StringComparison.Ordinal);
        return text[from..(to < 0 ? text.Length : to)];
    }

    /// <summary>The stand-in for the window in front is a test run's alone: outside a run Windows' foreground decides.</summary>
    [Fact]
    public void Only_a_test_run_has_a_stand_in_for_the_window_in_front()
    {
        var windows = Source("src/AxKit.Forms/BundleWindows.cs");
        var inFront = windows[windows.IndexOf("public static nint InFront()", StringComparison.Ordinal)..];
        inFront = inFront[..inFront.IndexOf("private static bool OnThisDesktop", StringComparison.Ordinal)];
        Assert.Contains("if (AppPaths.RunMark is null || OnThisDesktop(front))", inFront, StringComparison.Ordinal);
        Assert.True(inFront.IndexOf("return front;", StringComparison.Ordinal) < inFront.IndexOf("Visible()", StringComparison.Ordinal));
    }
}

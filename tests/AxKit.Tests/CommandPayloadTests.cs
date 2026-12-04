using System.Text.RegularExpressions;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The lock-down, round 2 (docs/axKit/mcp.md MC-7.3a, MC-7.5a): the question for a tool's run says what the command
/// would send, read from the command's own definition; what of a window a tool may read is one rule; a change run is
/// said where the user is. The words are pure (McpRun, McpAccess); the declarations and the rule are read from the
/// sources, as CommandMarkTests reads the marks.
/// </summary>
public class CommandPayloadTests
{
    private static string Root => SourceTexts.RepositoryRoot();

    private static string Source(string file) => File.ReadAllText(Path.Combine(Root, file)).ReplaceLineEndings("\n");

    // ---- the words of a payload (pure) ----

    [Fact]
    public void A_fields_text_is_said_as_it_would_go()
    {
        Assert.Equal("an empty line", McpRun.SentText(string.Empty));
        Assert.Equal(McpRun.EmptyLine, McpRun.SentText(string.Empty));
        Assert.Equal("git status", McpRun.SentText("git status"));
        Assert.Equal("2 lines, line 1: git status; line 2: exit", McpRun.SentText("git status\nexit"));
        Assert.Equal("3 lines, line 1: a; line 2: empty; line 3: b", McpRun.SentText("a\r\n\r\nb"));
        // Nothing hidden: a character no one hears is written out, so what is heard is what goes.
        Assert.NotEqual("rm\u200B -rf", McpRun.SentText("rm\u200B -rf"));
    }

    [Fact]
    public void A_key_a_call_and_a_line_put_in_the_field_are_named()
    {
        Assert.Equal("the key Ctrl+C, the interrupt", McpRun.SentKey("Ctrl+C, the interrupt"));
        Assert.Equal("the tool search, with the arguments {\"query\":\"x\"}", McpRun.SentCall("tool", "search", "{\"query\":\"x\"}"));
        Assert.Equal("the prompt summary, with no arguments", McpRun.SentCall("prompt", "summary", "{}"));
        Assert.Equal("nothing yet; it puts this line into the field, which your next Enter sends: git push --force", McpRun.PutInField("git push --force"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("git status")]
    [InlineData("a\nb")]
    public void The_question_carries_the_payload_in_its_name_its_text_and_its_explanation(string field)
    {
        var payload = McpRun.SentText(field);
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

    [Fact]
    public void A_payload_that_changed_since_the_question_is_not_sent()
    {
        Assert.Null(McpRun.PayloadRefusal("git status", "git status"));
        Assert.Null(McpRun.PayloadRefusal(null, null));
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal("git status", "git status; rm -rf ."));
        Assert.Equal(McpRun.PayloadChanged, McpRun.PayloadRefusal(McpRun.EmptyLine, "y"));
    }

    // ---- what is said where the user is (pure) ----

    [Fact]
    public void A_run_behind_another_axKit_window_is_said_there_in_its_words()
    {
        Assert.Equal("axTerminal, work: Clear transcript, run by Claude", McpRun.HeardInFront("axTerminal", "work, axTerminal, C:\\work, PowerShell", "&Clear transcript", "claude"));
        Assert.Equal("axCalc: Clear, run by Claude", McpRun.HeardInFront("axCalc", "axCalc", "C&lear", "claude"));
        Assert.Equal("Not done: no axKit window is in front, so the user would not hear it.", McpRun.NotHeard);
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

    // ---- axClip's door asks about the history (pure) ----

    [Fact]
    public void The_door_notice_names_the_history_and_offers_to_clear_it_first()
    {
        Assert.Null(McpAccess.HeldAtDoor("history", 0));
        Assert.Equal(["&Read", "Read &and control"], McpAccess.DoorAnswers("history", 0));

        Assert.Equal("The history holds 1 item; a program can read it.", McpAccess.HeldAtDoor("history", 1));
        Assert.Equal(
            ["Clear the history, then open for &Read", "&Keep the 1 item and open for Read", "Clear the history, then open for Read &and control", "Keep the 1 item and open for Read and c&ontrol"],
            McpAccess.DoorAnswers("history", 1));

        Assert.Equal("The history holds 14 items; a program can read every one.", McpAccess.HeldAtDoor("history", 14));
        Assert.Equal(
            ["Clear the history, then open for &Read", "&Keep the 14 items and open for Read", "Clear the history, then open for Read &and control", "Keep the 14 items and open for Read and c&ontrol"],
            McpAccess.DoorAnswers("history", 14));

        // Each answer has its own letter, none the Cancel's C, and the clearing answers keep the plain notice's R and A.
        var letters = McpAccess.DoorAnswers("history", 14).Select(answer => char.ToLowerInvariant(answer[answer.IndexOf('&') + 1])).ToList();
        Assert.Equal(['r', 'k', 'a', 'o'], letters);

        Assert.Equal("The history changed while you were asked: it held 14 items and holds 15 now. Nothing was opened or cleared; you are asked again.", McpAccess.HeldChanged("history", 14, 15));
    }

    [Fact]
    public void The_door_notice_is_the_window_bases_and_axClip_only_says_what_it_holds()
    {
        var setup = Source("src/AxKit.Forms/AiToolsSetup.cs");
        Assert.Contains("var holding = _form.HoldingAtDoor;", setup, StringComparison.Ordinal);
        // The count is asked again at the answer, and the clearing comes before the door opens.
        var open = setup[setup.IndexOf("void Open(ToolsAccess access, bool clear)", StringComparison.Ordinal)..];
        Assert.True(open.IndexOf("holding?.Count()", StringComparison.Ordinal) < open.IndexOf("holding!.Clear();", StringComparison.Ordinal));
        Assert.True(open.IndexOf("holding!.Clear();", StringComparison.Ordinal) < open.IndexOf("_form.OpenSensitiveDoor(access);", StringComparison.Ordinal));
        var clip = Source("src/AxClip/ClipForm.cs");
        Assert.Contains("protected override DoorHolding? HoldingAtDoor => new(\"history\", () => _history.Items.Count, ClearNow);", clip, StringComparison.Ordinal);
        Assert.DoesNotContain("Open this window to axKit Tools?", clip, StringComparison.Ordinal);
    }

    // ---- the declarations (sources) ----

    /// <summary>
    /// The commands of the survey's kind X (they send text or a key to a program that acts on it) and the one that puts a
    /// line a tool chose into the field the user sends next: each declares its payload where it is made.
    /// </summary>
    private static readonly (string File, string Label)[] MustCarry =
    [
        ("src/AxClaude/MainForm.Ui.cs", "Send &message"),
        ("src/AxClaude/MainForm.Ui.cs", "Send &queued messages now"),
        ("src/AxClaude/MainForm.Ui.cs", "Ctrl+&C"),
        ("src/AxClaude/MainForm.Ui.cs", "&Interrupt"),
        ("src/AxClaude/MainForm.ClaudeCodeSettings.cs", "setting.Target"),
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

    /// <summary>The files of the windows over a program that acts on text (the survey's X and N kinds): every act command on a menu there declares its payload or is named here with what the question shows instead.</summary>
    private static readonly string[] SendingWindows =
    [
        "src/AxClaude/MainForm.Ui.cs", "src/AxClaude/MainForm.ClaudeCodeSettings.cs", "src/AxTerminal/TerminalForm.Ui.cs",
        "src/AxChatLocal/ChatForm.cs", "src/AxMCP/MCPForm.cs", "src/AxClip/ClipForm.cs", "src/AxKit.Forms/ConversationForm.cs",
    ];

    /// <summary>
    /// The act commands of those windows that send nothing a tool chose (kind P, FW, FD or T: a program started, a file
    /// written through the Windows picker, a server stopped, a setting): the question names the command and the
    /// selection, and a path a tool gives is asked as a path (Command.TakesPath). Each by its file and the first text of
    /// its line; a new one fails here until it declares its payload or is named with its reason.
    /// </summary>
    private static readonly (string File, string First)[] SendsNothingChosen =
    [
        ("src/AxClaude/MainForm.Ui.cs", "&New session..."), // P, a form the user fills
        ("src/AxClaude/MainForm.Ui.cs", "&Open folder..."), // P, the Windows picker
        ("src/AxClaude/MainForm.Ui.cs", "Open folder in new &window..."), // P, the Windows picker
        ("src/AxClaude/MainForm.Ui.cs", "&Export conversation..."), // FW, the Windows picker
        ("src/AxClaude/MainForm.Ui.cs", "En&d Claude and close this window"), // ends Claude Code
        ("src/AxClaude/MainForm.Ui.cs", "Force Claude to res&tart"), // P, the same command line
        ("src/AxClaude/MainForm.Ui.cs", "&Review answers before they go to Claude"), // T, Options: withheld whole
        ("src/AxClaude/MainForm.Ui.cs", "AxKit.exe ask"), // T, Options: withheld whole
        ("src/AxClaude/MainForm.Ui.cs", "(continued)"), // FW, the git exclude, Options: withheld whole
        ("src/AxClaude/MainForm.Ui.cs", "Events from Claude Code's &hooks"), // T, Options: withheld whole
        ("src/AxClaude/MainForm.Ui.cs", "&Ground the conversation in Claude Code's session file"), // T, Options: withheld whole
        ("src/AxClaude/MainForm.ClaudeCodeSettings.cs", "ToolStripMenuItem(setting.Name"), // T, Claude Code's settings file, behind the settings door
        ("src/AxClaude/MainForm.ClaudeCodeSettings.cs", "ToolStripMenuItem(setting.Choices[i].Text"), // T, the same
        ("src/AxTerminal/TerminalForm.Ui.cs", "&New session..."), // P, a form the user fills
        ("src/AxTerminal/TerminalForm.Ui.cs", "ToolStripMenuItem(text"), // P, a built-in shell by its name
        ("src/AxTerminal/TerminalForm.Ui.cs", "Install &PowerShell 7..."), // P, winget, asked again by its own notice
        ("src/AxTerminal/TerminalForm.Ui.cs", "Install Git, for Git &Bash..."), // P, the same
        ("src/AxTerminal/TerminalForm.Ui.cs", "C&ustom shell..."), // P, a form the user fills
        ("src/AxTerminal/TerminalForm.Ui.cs", "&Add a shell..."), // T, two notices the user fills
        ("src/AxTerminal/TerminalForm.Ui.cs", "Res&tart shell"), // P, the same shell
        ("src/AxTerminal/TerminalForm.Ui.cs", "&Export transcript..."), // FW, the Windows picker
        ("src/AxChatLocal/ChatForm.cs", "&Save conversation as text..."), // FW, the Windows picker
        ("src/AxChatLocal/ChatForm.cs", "S&tart the server"), // P, the user's chosen program
        ("src/AxChatLocal/ChatForm.cs", "Sto&p the server"), // never for axKit Tools
        ("src/AxMCP/MCPForm.cs", "&Start, or open"), // P, the server's command line after its own consent
        ("src/AxMCP/MCPForm.cs", "S&top"), // ends the server
        ("src/AxMCP/MCPForm.cs", "Re&move"), // a server of the user's list, undone by Ctrl+Z
        ("src/AxClip/ClipForm.cs", "C&lear history..."), // never for axKit Tools
        ("src/AxClip/ClipForm.cs", "&Copy without pasting"), // S, the selected clip onto the clipboard
        ("src/AxKit.Forms/ConversationForm.cs", "&Copy the selection"), // S, the user's own selection onto the clipboard
    ];

    [Fact]
    public void Every_act_command_of_a_sending_window_declares_its_payload_or_is_named()
    {
        var found = new List<(string, string)>();
        foreach (var file in SendingWindows)
        {
            foreach (var line in Source(file).Split('\n'))
            {
                if (!line.Contains("CommandMark.Act", StringComparison.Ordinal) || line.Contains("AddKey(", StringComparison.Ordinal)
                    || line.Contains("Payload =", StringComparison.Ordinal) || line.Contains("Carrying(", StringComparison.Ordinal))
                {
                    continue;
                }

                var literal = Regex.Match(line, "\"([^\"]*)\"");
                var item = Regex.Match(line, @"ToolStripMenuItem\(([^),]*)");
                found.Add((file, literal.Success ? literal.Groups[1].Value : item.Success ? item.Value : "(continued)"));
            }
        }

        Assert.Equal(SendsNothingChosen.OrderBy(entry => entry.File, StringComparer.Ordinal).ThenBy(entry => entry.First, StringComparer.Ordinal),
            found.OrderBy(entry => entry.Item1, StringComparer.Ordinal).ThenBy(entry => entry.Item2, StringComparer.Ordinal));
    }

    [Fact]
    public void The_question_with_a_payload_is_the_users_alone()
    {
        var mcp = Source("src/AxKit.Forms/AxKitForm.Mcp.cs");
        // The window's run asks with the declared payload, and the Yes sends only what the question showed.
        Assert.Contains("CommandPalette.PayloadOf(found.Item)", mcp, StringComparison.Ordinal);
        Assert.Contains("McpRun.PayloadRefusal(payload,", mcp, StringComparison.Ordinal);
        // The list, its explanation and a notice in its place are withheld from the AI tools; the tools read the
        // question by its name without the payload.
        Assert.Contains("NotForAiTools = payload is not null,\n            ToolName = McpRun.AskName(client, label, menu, target.Shown, text, opens, AppName),", mcp, StringComparison.Ordinal);
        Assert.Contains("public Notice ExplainNotice() => (Notice.Plain(ExplainTitle, ExplainText) with { NotForAiTools = NotForAiTools }).ByUser();", mcp, StringComparison.Ordinal);
        Assert.DoesNotContain("Notice.Plain(request.ExplainTitle, request.ExplainText)", Source("src/AxClaude/MainForm.Mcp.cs"), StringComparison.Ordinal);
        Assert.Contains("OfferedRequestShownIn(Area, offer.Request);", Source("src/AxClaude/MainForm.Mcp.cs"), StringComparison.Ordinal);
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
        var field = mcp[mcp.IndexOf("internal object McpFocusField(", StringComparison.Ordinal)..];
        Assert.True(field.IndexOf("if (WithholdsFromAiTools)", StringComparison.Ordinal) < field.IndexOf("form.Reach(", StringComparison.Ordinal));
        // The message field and the command field give their names alone: not the window's text for the tools.
        Assert.Contains("!ReferenceEquals(McpMainText(box), box)", mcp, StringComparison.Ordinal);
    }

    [Fact]
    public void Find_over_a_withheld_notice_is_withheld_and_its_word_is_not_shown_again()
    {
        var find = Source("src/AxKit.Forms/AxKitForm.Find.cs");
        Assert.Contains("withheld: notice.NotForAiTools));", find, StringComparison.Ordinal);
        Assert.Contains("NotForAiTools = withheld,", find, StringComparison.Ordinal);
        Assert.Contains("_findTextWithheld && !withheld ? string.Empty : _findText", find, StringComparison.Ordinal);
    }

    // ---- the scope on a timer (the look at c48220bd, L2, L3) ----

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
        Assert.True(run.IndexOf("AppMessage.SendTo(heardIn, AppName, AppMessage.Said,", StringComparison.Ordinal) < run.IndexOf("RunForMcp(client, ToolRunState.Unasked", StringComparison.Ordinal));
        Assert.False(AxKit.Forms.AppMessage.TakesFocus(AxKit.Forms.AppMessage.Said));
        Assert.Contains("handOver.Verb == AppMessage.Said ? SayHandedOver(handOver) : TakeHandOver(handOver)", Source("src/AxKit.Forms/AxKitForm.cs"), StringComparison.Ordinal);
        Assert.Contains("var front = BundleWindows.InFront();", mcp, StringComparison.Ordinal);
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

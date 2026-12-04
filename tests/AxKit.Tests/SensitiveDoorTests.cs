using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// A sensitive window's door of axKit Tools (docs/axKit/mcp.md MC-4.6) opens one way only: the user's answer to the
/// question "Open this window to axKit Tools?", shown by the menu item in that window. No command line option,
/// environment variable, settings member, debug switch, compile symbol or tool call opens it; a test opens it as the
/// user does, with the menu and a key, on a desktop of its own (tests/scripts/mcp/09-sensitive-door.txt). Read in the
/// sources, since a way in that nobody meant is what the test is for.
/// </summary>
public sealed partial class SensitiveDoorTests
{
    private const string Name = "OpenSensitiveDoor";

    /// <summary>
    /// Every use of the function's name in the sources, a call or a method group (<c>Action&lt;ToolsAccess&gt; open =
    /// _form.OpenSensitiveDoor;</c>) alike (the second look at 15d63a62, L6: until then only the name with its
    /// parenthesis was looked for, and a method group handed on passed), but its declaration; and that one use is in
    /// AiToolsSetup.OpenThisWindow, inside its local Open, which the notice's two answers alone call. A direct open
    /// before the notice, in OpenThisWindow itself, fails here too.
    /// </summary>
    [Fact]
    public void The_door_opens_only_from_the_answer_of_its_notice()
    {
        var root = SourceTexts.RepositoryRoot();
        var uses = new List<string>();
        foreach (var file in SourceFiles(root))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var code = line.TrimStart();
                if (code.StartsWith("///", StringComparison.Ordinal) || code.StartsWith("//", StringComparison.Ordinal) || !NameUse().IsMatch(line))
                {
                    continue;
                }

                if (line.Contains("internal void " + Name + "(", StringComparison.Ordinal))
                {
                    continue;
                }

                uses.Add($"{Path.GetRelativePath(root, file)}:{i + 1}: {code}");
            }
        }

        var use = Assert.Single(uses);
        Assert.True(use.StartsWith(Path.Combine("src", "AxKit.Forms", "AiToolsSetup.cs") + ":", StringComparison.Ordinal), $"AxKitForm.OpenSensitiveDoor is used only by AiToolsSetup.OpenThisWindow, the answer of its notice; found: {use}");
        Assert.Contains("_form." + Name + "(access);", use, StringComparison.Ordinal);

        // Inside OpenThisWindow's local Open, and Open called only by the actions of its notice's two answers.
        var setup = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AiToolsSetup.cs")).ReplaceLineEndings("\n");
        // The notice is the private overload's, which the menu's OpenThisWindow() calls and which calls itself again
        // when the count of what the window holds changed before the answer (the lock-down, round 2, point 3).
        Assert.Contains("public void OpenThisWindow() => OpenThisWindow(changed: null);", setup, StringComparison.Ordinal);
        var start = setup.IndexOf("private void OpenThisWindow(string? changed)", StringComparison.Ordinal);
        var end = setup.IndexOf("\n    }\n", start, StringComparison.Ordinal);
        var body = setup[start..end];
        var local = body.IndexOf("void Open(ToolsAccess access, bool clear)", StringComparison.Ordinal);
        Assert.True(local >= 0, "OpenThisWindow opens the door in its local function Open(ToolsAccess access, bool clear)");
        var localEnd = body.IndexOf("\n        }\n", local, StringComparison.Ordinal);
        var localBody = body[local..localEnd];
        Assert.Contains(Name + "(", localBody, StringComparison.Ordinal);
        var outside = body[..local] + body[localEnd..];
        Assert.DoesNotContain(Name, outside, StringComparison.Ordinal);
        // The question is one list over the window, as every question is (the closing look at d24044ba): its rows are
        // the answers, and the details and Cancel rows the window base adds open nothing.
        Assert.Contains("_form.ShowDoorQuestion(McpAccess.DoorName(", body, StringComparison.Ordinal);
        // The local's every use but its declaration, a call or a method group, is one of the answers' lambdas (the
        // question's title, "Open this window ...", is a text).
        // The two plain answers, and the four of a window that holds items (axClip's history).
        var opens = Regex.Matches(outside, @"\bOpen\b(?! this window)").Select(match => outside[Math.Max(0, match.Index - 6)..Math.Min(outside.Length, match.Index + 30)]).ToList();
        Assert.Equal(6, opens.Count);
        Assert.All(opens, open => Assert.Contains("() => Open(ToolsAccess.", open, StringComparison.Ordinal));
        Assert.Contains("() => Open(ToolsAccess.Read, clear: false)", outside, StringComparison.Ordinal);
        Assert.Contains("() => Open(ToolsAccess.ReadAndControl, clear: false)", outside, StringComparison.Ordinal);
        Assert.Contains("() => Open(ToolsAccess.Read, clear: true)", outside, StringComparison.Ordinal);
        Assert.Contains("() => Open(ToolsAccess.ReadAndControl, clear: true)", outside, StringComparison.Ordinal);

        // And OpenThisWindow from the Session menu's item alone, by a call or a method group.
        var menuUses = new List<string>();
        foreach (var file in SourceFiles(root))
        {
            foreach (var line in File.ReadAllLines(file))
            {
                var code = line.TrimStart();
                if (!code.StartsWith("//", StringComparison.Ordinal) && !code.StartsWith("public void OpenThisWindow()", StringComparison.Ordinal)
                    && !code.StartsWith("private void OpenThisWindow(string? changed)", StringComparison.Ordinal)
                    && !code.StartsWith("OpenThisWindow(McpAccess.HeldChanged(", StringComparison.Ordinal) && Regex.IsMatch(line, @"\bOpenThisWindow\b"))
                {
                    menuUses.Add($"{Path.GetRelativePath(root, file)}: {code}");
                }
            }
        }

        var menuUse = Assert.Single(menuUses);
        Assert.Contains("_aiTools.OpenThisWindow()", menuUse, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_but_the_two_methods_sets_the_door()
    {
        var root = SourceTexts.RepositoryRoot();
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        // Two writes: the open (the access answered) and the close (None).
        Assert.Equal(2, DoorWrite().Matches(form).Count);
        Assert.Contains("_sensitiveDoor = (int)access;", form, StringComparison.Ordinal);
        Assert.Contains("_sensitiveDoor = (int)ToolsAccess.None;", form, StringComparison.Ordinal);
        foreach (var file in SourceFiles(root).Where(file => !file.EndsWith("AxKitForm.Mcp.cs", StringComparison.Ordinal)))
        {
            Assert.False(File.ReadAllText(file).Contains("_sensitiveDoor", StringComparison.Ordinal), $"{Path.GetRelativePath(root, file)} names the door's field, which is AxKitForm.Mcp.cs's alone");
        }
    }

    [Fact]
    public void No_environment_variable_start_option_or_symbol_decides_the_door()
    {
        // The files where the door is kept, opened and asked: none reads the environment, the command line, a test
        // run's flag or a compile symbol. AddToClaudeCode's refusal in a test run (AutomationEnvironment.Requested) only
        // refuses; it is checked to stay outside the door's methods.
        var root = SourceTexts.RepositoryRoot();
        foreach (var name in new[] { "AxKitForm.Mcp.cs", "McpChannel.cs" })
        {
            var text = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", name));
            foreach (var sign in new[] { "GetEnvironmentVariable", "GetCommandLineArgs", "StartupOptions", "AutomationEnvironment", "#if" })
            {
                Assert.False(text.Contains(sign, StringComparison.Ordinal), $"src/AxKit.Forms/{name} uses {sign}: nothing but the user's answer in the window decides a sensitive window's door");
            }
        }

        var setup = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AiToolsSetup.cs")).ReplaceLineEndings("\n");
        var start = setup.IndexOf("public void OpenThisWindow()", StringComparison.Ordinal);
        var end = setup.IndexOf("public void AddToClaudeCode()", StringComparison.Ordinal);
        var door = setup[start..end];
        foreach (var sign in new[] { "GetEnvironmentVariable", "GetCommandLineArgs", "StartupOptions", "AutomationEnvironment", "#if" })
        {
            Assert.False(door.Contains(sign, StringComparison.Ordinal), $"AiToolsSetup's door methods use {sign}");
        }

        // No settings member names it: the file of axKit Tools holds the standard apps alone.
        var access = File.ReadAllText(Path.Combine(root, "src", "AxKit.Core", "Mcp", "McpAccess.cs"));
        Assert.DoesNotContain("SensitiveDoor", access, StringComparison.Ordinal);
    }

    private static IEnumerable<string> SourceFiles(string root) =>
        Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>The body of the member whose signature holds <paramref name="signature"/>, from its opening brace at four spaces to its closing one.</summary>
    private static string Member(string text, string signature)
    {
        var at = text.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(at >= 0, $"no member {signature.Trim()}");
        var opened = text.IndexOf("\n    {\n", at, StringComparison.Ordinal);
        return text[opened..text.IndexOf("\n    }\n", opened, StringComparison.Ordinal)];
    }

    [GeneratedRegex(@"_sensitiveDoor\s*=[^=]")]
    private static partial Regex DoorWrite();

    [GeneratedRegex(@"\bOpenSensitiveDoor\b")]
    private static partial Regex NameUse();

    [GeneratedRegex(@"\bTopMost\s*=[^=]")]
    private static partial Regex TopMostSet();

    /// <summary>
    /// The door closes as the window hides (the second look at 15d63a62, M1): axClip's Alt+F4, Escape, Hide, its hotkey
    /// and, while its door is closed, the loss of the front only hide its window, and a hidden axClip runs from sign-in to sign-out, while the
    /// notice says the door lasts until the window closes or hides. HotkeyForm.HideWindow, the one place a hotkey
    /// window hides, closes it first; no other sensitive window hides. Read in the source: a unit test never shows a
    /// window (tests/scripts/mcp/10-sensitive-door-hides.txt plays it).
    /// </summary>
    [Fact]
    public void The_door_closes_as_the_window_hides()
    {
        var root = SourceTexts.RepositoryRoot();
        var hotkey = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "HotkeyForm.cs")).ReplaceLineEndings("\n");
        var start = hotkey.IndexOf("protected void HideWindow(", StringComparison.Ordinal);
        var end = hotkey.IndexOf("\n    }\n", start, StringComparison.Ordinal);
        var body = hotkey[start..end];
        // Through the one close with its log line (the lock-down, round 2, point 4a: the same words as Windows' lock).
        var close = body.IndexOf("CloseSensitiveDoorFor(\"the window hid\");", StringComparison.Ordinal);
        Assert.True(close >= 0, "HotkeyForm.HideWindow closes a sensitive window's door");
        Assert.True(close < body.IndexOf("Hide();", StringComparison.Ordinal), "the door closes before the window hides");
        Assert.Single(Regex.Matches(hotkey, @"(?<![A-Za-z])Hide\(\);"));

        // The three sensitive apps' own code never hides their window.
        foreach (var app in new[] { "AxClip", "AxPass", "AxChatLocal" })
        {
            foreach (var file in Directory.GetFiles(Path.Combine(root, "src", app), "*.cs", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                Assert.DoesNotMatch(@"(?m)(?<![A-Za-z.])Hide\(\);|\bthis\.Hide\(\);|\bthis\.Visible\s*=\s*false|^\s*Visible\s*=\s*false", File.ReadAllText(file));
            }
        }
    }

    /// <summary>
    /// The one hide nobody asked for waits while the door is open (the closing look at 54fc94be, M1): a hotkey window
    /// hides when another program comes to the front, and that hide closed axClip's door as the user went to the
    /// assistant. HideIfAnotherProgramIsInFront asks the door before it hides, and the door's notice in a hotkey window
    /// says so. The decision is HotkeyWindow.WhenAnotherProgramIsInFront's, tested by table (HotkeyWindowTests; the
    /// closing look at 322f76d5: until then this test read the condition's text, and passed for its opposite too);
    /// here, that HotkeyForm calls it, and that a window kept up remembers the program that came in front (L2, CP-D3)
    /// and is on top of every program only while its door is closed (M1), set by the door's own open and close. Read in
    /// the source, as the test above: a unit test never shows a window (tests/scripts/mcp/10-sensitive-door-hides.txt
    /// plays it).
    /// </summary>
    [Fact]
    public void The_automatic_hide_waits_while_the_door_is_open()
    {
        var root = SourceTexts.RepositoryRoot();
        var hotkey = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "HotkeyForm.cs")).ReplaceLineEndings("\n");
        var start = hotkey.IndexOf("private void HideIfAnotherProgramIsInFront()", StringComparison.Ordinal);
        Assert.True(start >= 0, "HotkeyForm has HideIfAnotherProgramIsInFront");
        var body = hotkey[start..hotkey.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
        var decided = body.IndexOf("var step = HotkeyWindow.WhenAnotherProgramIsInFront(Visible, NoticeOpen, SensitiveDoorOpen);", StringComparison.Ordinal);
        Assert.True(decided >= 0, "the automatic hide asks HotkeyWindow.WhenAnotherProgramIsInFront with the window's visibility, its notice and its door");
        Assert.Single(Regex.Matches(body, @"\bSensitiveDoorOpen\b"));
        Assert.Single(Regex.Matches(body, @"\bNoticeOpen\b"));
        var hide = body.IndexOf("HideWindow(", StringComparison.Ordinal);
        var nothing = body.IndexOf("if (step == AnotherProgramInFront.Nothing)", StringComparison.Ordinal);
        Assert.True(decided < nothing && nothing < hide && body.IndexOf("return;", nothing, StringComparison.Ordinal) < hide, "nothing to do returns before the window hides");
        var keep = body.IndexOf("if (step == AnotherProgramInFront.KeepUp)", StringComparison.Ordinal);
        Assert.True(keep > decided && keep < hide, "a window kept up returns before the window hides");
        var kept = body[keep..hide];
        Assert.True(kept.IndexOf("_front.Remember();", StringComparison.Ordinal) is var remember and >= 0 && remember < kept.IndexOf("return;", StringComparison.Ordinal), "a window kept up remembers the program that came in front, for the front's return and the paste (CP-D3)");
        // NVDA's own windows and this process's are never remembered: the branch comes after both are passed over.
        Assert.True(body.IndexOf("StartsWith(\"nvda\"", StringComparison.Ordinal) < keep && body.IndexOf("owner == (uint)Environment.ProcessId", StringComparison.Ordinal) < keep, "NVDA and this process are passed over before a window kept up remembers");
        Assert.Single(Regex.Matches(hotkey, @"BeginInvoke\(\(\) => HideIfAnotherProgramIsInFront\(\)\)"));

        // M1: on top of every program as the hotkey shows it, an ordinary window while the door is open; set in the
        // door's own open and close alone, and nowhere else in the sources.
        Assert.Contains("TopMost = HotkeyWindow.OnTop(doorOpen: false);", hotkey, StringComparison.Ordinal);
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs")).ReplaceLineEndings("\n");
        Assert.Contains("PlaceForDoor();", Member(form, "internal void OpenSensitiveDoor("), StringComparison.Ordinal);
        Assert.Contains("PlaceForDoor();", Member(form, "internal void CloseSensitiveDoor("), StringComparison.Ordinal);
        Assert.Contains("TopMost = HotkeyWindow.OnTop(SensitiveDoorOpen);", Member(form, "private void PlaceForDoor("), StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(form, @"\bPlaceForDoor\(\);").Count);
        var setters = SourceFiles(root).SelectMany(file => File.ReadAllLines(file).Where(line => TopMostSet().IsMatch(line)).Select(line => $"{Path.GetFileName(file)}: {line.Trim()}")).ToList();
        Assert.Equal(new[] { "AxKitForm.Mcp.cs: TopMost = HotkeyWindow.OnTop(SensitiveDoorOpen);", "HotkeyForm.cs: TopMost = HotkeyWindow.OnTop(doorOpen: false);" }, setters.Order(StringComparer.Ordinal).ToArray());

        var setup = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AiToolsSetup.cs")).ReplaceLineEndings("\n");
        var open = setup[setup.IndexOf("public void OpenThisWindow()", StringComparison.Ordinal)..setup.IndexOf("public void CloseThisWindow()", StringComparison.Ordinal)];
        Assert.Contains("_form is HotkeyForm ? $\" {app.Name} stays up while it is open to axKit Tools; hiding it closes it to them.\"", open, StringComparison.Ordinal);
    }

    /// <summary>
    /// The pipe's reads ask a sensitive window's door again on the window's thread (the second look at 15d63a62, L3), as
    /// run, field, report and app do: McpChannel.Execute, where state, list, text, commands and said are answered,
    /// starts with it.
    /// </summary>
    [Fact]
    public void The_reads_ask_the_door_again_on_the_windows_thread()
    {
        var root = SourceTexts.RepositoryRoot();
        var channel = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs")).ReplaceLineEndings("\n");
        var start = channel.IndexOf("private string Execute(string verb)", StringComparison.Ordinal);
        var body = channel[start..channel.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
        var asked = body.IndexOf("_form.ClosedRefusal()", StringComparison.Ordinal);
        Assert.True(asked >= 0, "McpChannel.Execute asks the door again");
        Assert.True(asked < body.IndexOf("\"state\" =>", StringComparison.Ordinal), "the door is asked before any read is answered");

        // The closing look at 54fc94be, L2 and L3: every other request the window answers on its thread asks it first
        // too, the second half of a run, an app asked for and an app started among them; the run's answer refuses then.
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs")).ReplaceLineEndings("\n");
        foreach (var signature in new[] { "McpAfterRun(", "McpAskToOpen(", "McpStartApp(", "McpFocusField(", "McpDraftReport(", "McpApp(string tool" })
        {
            var member = Member(form, " " + signature);
            Assert.True(member.TrimStart('\n', ' ', '{').StartsWith("if (ClosedRefusal() is { }", StringComparison.Ordinal), $"{signature} asks the door first, on the window's thread (ClosedRefusal)");
        }

        // A run asks it as the gate's condition 7, with the gate's other conditions, before anything else but its text.
        var command = Member(form, " McpRunCommand(");
        Assert.Contains("var state = McpGateState(allowed);", command, StringComparison.Ordinal);
        Assert.Contains("AppServesNoAiTool = ClosedRefusal() is not null,", Member(form, "private CommandState McpGateState("), StringComparison.Ordinal);

        // The closing look at 322f76d5, L5: the posted halves of a run (the posted click, the user's Run of an act) ask
        // it too, through WhyNotRunForMcp, first.
        Assert.True(Member(form, "private string? WhyNotRunForMcp(").TrimStart('\n', ' ', '{').StartsWith("if (ClosedRefusal() is { }", StringComparison.Ordinal), "WhyNotRunForMcp asks the door first, on the window's thread (ClosedRefusal)");

        // The run's answer reads the window's second half, and McpRun.RunAnswer shapes it with the door's refusal (L1:
        // what ran is kept, nothing of the window given; McpTests holds the shape).
        var run = channel[channel.IndexOf("private string Run(string argument)", StringComparison.Ordinal)..];
        run = run[..run.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var after = run.IndexOf("_form.McpAfterRun(ticket)", StringComparison.Ordinal);
        Assert.True(after >= 0, "the run's answer reads the window's second half");
        Assert.True(run.IndexOf("McpRun.RunAnswer(label, asked, ran, notRun, textNote, said, notice, noticeText, dialog, closed)", after, StringComparison.Ordinal) > after, "a door closed while the run's answer listened is handed to McpRun.RunAnswer");
        Assert.Contains("McpRun.GoneAnswer(label, said, _form.Sensitive)", run, StringComparison.Ordinal);
        Assert.DoesNotContain("new { error = closed }", run, StringComparison.Ordinal);
        var afterRun = Member(form, " McpAfterRun(int ticket)");
        var closedBranch = afterRun[..afterRun.IndexOf("\n        }\n", StringComparison.Ordinal)];
        Assert.Contains("return (closed, null, null, false, closedRan, closedNotRun, closedNote);", closedBranch, StringComparison.Ordinal);
        Assert.DoesNotContain("Notice", closedBranch, StringComparison.Ordinal);
        Assert.DoesNotContain("Dialog", closedBranch, StringComparison.Ordinal);
    }
}

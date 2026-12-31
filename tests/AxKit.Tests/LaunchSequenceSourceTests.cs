using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The launch sequence (docs/axKit/framework.md FW-6.5; security record SR-104), read from the sources, since no test can
/// press a system-wide key nor take another program's selection: every app that starts with the selection of the program
/// in front goes through <c>AxKit.Forms/LaunchSelection</c> (the window in front noted, the one take read, the line made
/// by <c>LaunchText</c>), a hotkey window by its one call (<c>HotkeyForm.ShowWithSelection</c> or, for axHelp, whose field
/// is its conversation's, <c>HotkeyForm.TakeSelectionThen</c>), and puts the line in its first field selected whole; no
/// app reads the selection another way, axTemplate's launcher included; the take is reached from a hotkey's press alone,
/// never a second start's hand-over, so that nothing a program starts (axKit Tools among them) takes another program's
/// selection; the sequence refuses a shown window, a window of its own process and, in a test run, a window of another
/// program than the run's own, reads only from the window it judged, takes every failure for no selection, and logs no
/// text.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed class LaunchSequenceSourceTests
{
    /// <summary>
    /// The apps of the launch sequence, the one list: each with the file whose start takes the selection, the calls of the
    /// sequence it makes there, and, where the app makes the line its own by one function, that function's file and its
    /// call of <c>LaunchText.From</c> (axHelp's line is the take's own; axTemplate keeps the text whole with its place). A
    /// new app joins here and in its specification in the same change.
    /// </summary>
    private static readonly (string App, string Start, string[] Calls, string? Cleaning, string? CleaningCall)[] Apps =
    [
        ("axOpen", "src/AxOpen/StartForm.cs", ["protected override bool OnHotkey() => ShowWithSelection(ProgramMatch.SearchFrom);"],
            "src/AxOpen.Core/ProgramMatch.cs", "public static string SearchFrom(string? selection) => LaunchText.From(selection);"),
        ("axClipboard", "src/AxClipboard/ClipForm.cs", ["protected override bool OnHotkey() => ShowWithSelection(ClipHistory.SearchFrom);"],
            "src/AxClipboard.Core/ClipHistory.cs", "public static string SearchFrom(string? selection) => LaunchText.From(selection);"),
        ("axHelp", "src/AxHelp/HelpForm.cs", ["TakeSelectionThen(selection => OpenConversation(selection.Length > 0 ? selection : null, selected: selection.Length > 0))"],
            null, null),
        ("axList", "src/AxList/AxListApp.cs", ["LaunchSelection.FrontToTakeFrom(shown: false)", "LaunchSelection.Take(back)"],
            "src/AxList.Core/QuickTask.cs", "public static string TitleFrom(string? selection) => LaunchText.From(selection, ItemFiles.MaxStem);"),
        ("axTemplate", "src/AxTemplate/LauncherForm.cs", ["LaunchSelection.FrontToTakeFrom(shown: false)", "LaunchSelection.TakeInHandAsync(target, taking)"],
            null, null),
    ];

    /// <summary>The hotkey window, whose one call is the sequence for the apps on it.</summary>
    private const string Hotkey = "src/AxKit.Forms/HotkeyForm.cs";

    /// <summary>
    /// The one file beside the take that reads another program's selection, and why: axTemplate's launcher, whose Put
    /// in reads the selection again for a template's <c>{selection}</c> as Enter is pressed, and whose Ctrl+Enter sends the
    /// copy key for it (docs/axTemplate/SPEC.md TP-4.2): what Put in types, not what a start takes.
    /// </summary>
    private const string PutInReads = "src/AxTemplate/LauncherForm.cs";

    private static string Root => SourceTexts.RepositoryRoot();

    private static string Read(string file) => File.ReadAllText(Path.Combine(Root, file.Replace('/', Path.DirectorySeparatorChar))).ReplaceLineEndings("\n");

    /// <summary>A file's text with its comment lines taken out.</summary>
    private static string Code(string file) => string.Join("\n", Read(file).Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    /// <summary>Every C# file of src by its path from the root, bin and obj left out, with its text, comment lines taken out.</summary>
    private static List<(string File, string Code)> Sources()
    {
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Root, path).Replace(separator, '/'))
            .Where(file => !file.Contains("/obj/", StringComparison.Ordinal) && !file.Contains("/bin/", StringComparison.Ordinal))
            .Select(file => (file, Code(file)))
            .ToList();
    }

    /// <summary>The text of the member that starts at <paramref name="signature"/> in a file's code without comments, up to the next member of the class or the file's end.</summary>
    private static string MemberRun(string code, string signature)
    {
        var at = code.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(at >= 0, signature);
        var next = Regex.Match(code[(at + signature.Length)..], @"\n    (public|protected|private|internal)\b");
        return next.Success ? code.Substring(at, signature.Length + next.Index) : code[at..];
    }

    [Fact]
    public void Every_app_of_the_sequence_takes_through_it_and_makes_the_line_its_own_by_one_function()
    {
        foreach (var (app, start, calls, cleaning, cleaningCall) in Apps)
        {
            var text = Read(start);
            foreach (var call in calls)
            {
                Assert.True(text.Contains(call, StringComparison.Ordinal), $"{app}: {start} does not call {call}");
            }

            if (cleaning is not null)
            {
                Assert.True(Read(cleaning).Contains(cleaningCall!, StringComparison.Ordinal), $"{app}: {cleaning} does not make its line by LaunchText.From");
            }
        }

        // Each app's first field comes up with the line selected whole, so that typing replaces it. axList: the form in
        // its Title, selected exactly when a title was taken (TK-10.2).
        Assert.Contains("ItemDocument.TitleField, selectContents: quick.Title.Length > 0);", Read("src/AxList/TaskForm.QuickAdd.cs"), StringComparison.Ordinal);

        // A hotkey window (axOpen, axClipboard): the words marked to be selected before the window shows, and selected whole
        // as it shows (after the app's PrepareShowing) or at once when it had the focus already.
        var taken = SourceTexts.Member(Hotkey, "protected void ShowTaken(string words)");
        var marked = taken.IndexOf("_selectTaken = true;", StringComparison.Ordinal);
        var shown = taken.IndexOf("ShowWindowInFront(words, said: null);", StringComparison.Ordinal);
        Assert.True(marked > 0 && shown > marked && taken.IndexOf("SearchField.SelectAll();", shown, StringComparison.Ordinal) > shown);
        var showing = SourceTexts.Member(Hotkey, "protected void ShowWindowInFront(bool keepText = false)");
        var prepared = showing.IndexOf("PrepareShowing(", StringComparison.Ordinal);
        var asked = showing.IndexOf("if (_selectTaken)", StringComparison.Ordinal);
        Assert.True(prepared > 0 && asked > prepared && showing.IndexOf("SearchField.SelectAll();", asked, StringComparison.Ordinal) > asked);
        Assert.True(asked < showing.IndexOf("Show();", StringComparison.Ordinal));

        // axHelp: the conversation's field takes it selected whole, by the hand-over that carries text between the two
        // processes, never a command line: a selection is never the start's --message.
        var selection = Read("src/AxChatCloud/MainForm.cs");
        var handed = selection.IndexOf("AppMessage.Selection when message.Paths.Count == 1", StringComparison.Ordinal);
        Assert.True(handed > 0 && selection.IndexOf("Input.Select(start, Input.Text.Length - start);", handed, StringComparison.Ordinal) > handed);
        Assert.True(selection.IndexOf("Announce(TextAdded, true);", handed, StringComparison.Ordinal) > handed);
        var help = Read("src/AxHelp/HelpForm.cs");
        // A conversation not open starts hidden and comes up by that hand-over, never shown without the text.
        Assert.Contains("StartConversation(folder, selected ? null : message, hidden: selected);", help, StringComparison.Ordinal);
        Assert.Contains("selected ? AppMessage.Selection : AppMessage.Message", help, StringComparison.Ordinal);
        Assert.Contains("AppMessage.SendTo(open, ConversationTitle, AppMessage.Selection, [selection])", help, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_the_apps_of_the_list_use_the_sequence_and_none_reads_the_selection_another_way()
    {
        var starts = Apps.Select(app => app.Start).ToHashSet(StringComparer.Ordinal);
        foreach (var (file, code) in Sources())
        {
            if (file is "src/AxKit.Forms/LaunchSelection.cs" or "src/AxKit.Forms/SelectionInFront.cs")
            {
                continue;
            }

            if (Regex.IsMatch(code, @"LaunchSelection\.(Take|TakeAsync|TakeInHandAsync|FrontToTakeFrom)\(") || Regex.IsMatch(code, @"\b(ShowWithSelection|TakeSelectionThen)\("))
            {
                Assert.True(file == Hotkey || starts.Contains(file), $"{file} uses the launch sequence and is not in its list: add the app to Apps and to its specification");
            }

            // The one take is the sequence's alone, axTemplate's launcher included.
            Assert.False(Regex.IsMatch(code, @"SelectionInFront\.(Of|InHand)\("), $"{file} reads the selection past the launch sequence");
            if (file == "src/AxKit.Forms/FocusedText.cs")
            {
                continue;
            }

            Assert.False(code.Contains("FocusedText.InHand(", StringComparison.Ordinal), $"{file} takes the text in hand past the launch sequence");
            if (file == PutInReads)
            {
                continue;
            }

            // No other reader of another program's text in hand, and no copy key to take it.
            foreach (var never in new[] { "FocusedText.SelectedText", "KeySender.SendCtrlC(" })
            {
                Assert.False(code.Contains(never, StringComparison.Ordinal), $"{file} takes the text in hand another way: {never}");
            }
        }
    }

    /// <summary>
    /// The 2026-12-22 brief's rule: no start by a program takes another program's selection. A hotkey window's take is in
    /// its hotkey's press alone (<c>OnHotkey</c>; axTemplate's three keys, <c>SearchAsync</c>, <c>ReplaceAtOnceAsync</c> and
    /// <c>NewTemplateAsync</c>, which the hotkeys alone start), and no second start's hand-over (what axKit Tools'
    /// axkit_open and every program's start reach) reaches it; a test run's door hands words over in place of a take.
    /// </summary>
    [Fact]
    public void The_take_is_reached_by_a_hotkey_press_alone_never_by_a_start()
    {
        foreach (var file in new[] { "src/AxOpen/StartForm.cs", "src/AxClipboard/ClipForm.cs", "src/AxHelp/HelpForm.cs" })
        {
            var code = Code(file);
            var calls = Regex.Matches(code, @"\b(ShowWithSelection|TakeSelectionThen)\(").ToList();
            Assert.Single(calls);
            var onHotkey = code.IndexOf("protected override bool OnHotkey()", StringComparison.Ordinal);
            Assert.True(onHotkey >= 0 && calls[0].Index > onHotkey && calls[0].Index < onHotkey + MemberRun(code, "protected override bool OnHotkey()").Length, $"{file}: the take is not in OnHotkey");
            Assert.DoesNotContain("LaunchSelection", MemberRun(code, "protected override Action? TakeHandOver(HandOver message)"), StringComparison.Ordinal);
            // The app reaches the sequence by that one call alone, never by LaunchSelection itself from another member.
            Assert.False(code.Contains("LaunchSelection.", StringComparison.Ordinal), $"{file}: LaunchSelection used past the hotkey window's one call");
        }

        var hotkey = Code(Hotkey);
        // OnHotkey, where the take is, is called once, in the branch of the main hotkey's WM_HOTKEY: a press alone.
        var onHotkeyCalls = Regex.Matches(hotkey, @"\bOnHotkey\(\)").Select(match => match.Index)
            .Where(at => !hotkey[..at].EndsWith("protected virtual bool ", StringComparison.Ordinal)).ToList();
        Assert.Single(onHotkeyCalls);
        var branch = hotkey.IndexOf("if (m.Msg == WM_HOTKEY && m.WParam == HotkeyId)", StringComparison.Ordinal);
        Assert.True(branch > 0 && onHotkeyCalls[0] > branch && onHotkeyCalls[0] < hotkey.IndexOf("return;", branch, StringComparison.Ordinal), "OnHotkey is called outside the main hotkey's branch");
        Assert.DoesNotContain("TakeSelectionThen", MemberRun(hotkey, "protected override Action? TakeHandOver(HandOver message)"), StringComparison.Ordinal);
        Assert.DoesNotContain("ShowWithSelection", MemberRun(hotkey, "protected override Action? TakeHandOver(HandOver message)"), StringComparison.Ordinal);

        var launcher = Code("src/AxTemplate/LauncherForm.cs");
        var takes = Regex.Matches(launcher, @"TakeInHandAsync\(TextInHand\.Taking\.\w+\)").Select(match => match.Index).ToList();
        Assert.Equal(3, takes.Count);
        foreach (var member in new[] { "private async Task SearchAsync()", "private async Task ReplaceAtOnceAsync()", "private async Task NewTemplateAsync()" })
        {
            var at = launcher.IndexOf(member, StringComparison.Ordinal);
            Assert.Contains(takes, take => take > at && take < at + MemberRun(launcher, member).Length);
        }

        var handOver = launcher[launcher.IndexOf("private async Task TakeRequestAsync(string kind, string words)", StringComparison.Ordinal)..];
        Assert.DoesNotContain("TakeInHandAsync", handOver[..handOver.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    /// <summary>
    /// The window taken from is none while the app's window shows, none of this process, and in a test run none of another
    /// program than the run's own (<c>LaunchSelection.Takes</c>, its rule tested in <c>LaunchSelectionTests</c>): the
    /// program file of the window's process asked in a test run alone, and compared with this process's own.
    /// </summary>
    [Fact]
    public void The_window_taken_from_is_none_while_shown_of_this_process_or_in_a_test_run_of_another_program()
    {
        var front = SourceTexts.Member("src/AxKit.Forms/LaunchSelection.cs", "public static nint FrontToTakeFrom(bool shown)");
        var refused = front.IndexOf("if (shown)", StringComparison.Ordinal);
        var asked = front.IndexOf("User32.GetForegroundWindow()", StringComparison.Ordinal);
        Assert.True(refused > 0 && asked > refused);
        Assert.Contains("var testRun = AutomationEnvironment.Requested;", front, StringComparison.Ordinal);
        Assert.Contains("return Takes(owner == (uint)Environment.ProcessId, testRun, testRun && RunMembership.Reaches((int)owner), testRun ? ThisProgram.ImageOf(owner) : null, Environment.ProcessPath) ? front : 0;", front, StringComparison.Ordinal);
        Assert.Contains("!ofThisProcess && (!testRun || (frontOfRun && ThisProgram.SameFile(frontProgram, thisProgram)));", Code("src/AxKit.Forms/LaunchSelection.cs"), StringComparison.Ordinal);
        Assert.Contains("var front = LaunchSelection.FrontToTakeFrom(Visible);", SourceTexts.Member(Hotkey, "protected bool TakeSelectionThen(Action<string> taken)"), StringComparison.Ordinal);

        // Put in's window (TP-4.2) by the same rule: in a test run, none that is not the run's own.
        var ofRun = SourceTexts.Member("src/AxKit.Forms/LaunchSelection.cs", "public static nint WindowOfRun(nint window)");
        Assert.Contains("if (!AutomationEnvironment.Requested)", ofRun, StringComparison.Ordinal);
        Assert.Contains("return Takes(owner == (uint)Environment.ProcessId, testRun: true, RunMembership.Reaches((int)owner), ThisProgram.ImageOf(owner), Environment.ProcessPath) ? window : 0;", ofRun, StringComparison.Ordinal);
        Assert.Contains("var target = LaunchSelection.WindowOfRun(taken is not null ? taken.Target : ForegroundBefore);", Read("src/AxTemplate/LauncherForm.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// The take reads only from the window it judged: <c>SelectionInFront.InHand</c> hands its window to
    /// <c>FocusedText.InHand</c>, and every read of FocusedText goes through the one place that asks UI Automation's focused
    /// element, <c>FocusedIn</c>, which gives the element only when its top-level window is that window
    /// (<c>FocusedText.InWindow</c>, tested in <c>LaunchSelectionTests</c>); the text in hand asks it before anything else.
    /// </summary>
    [Fact]
    public void The_take_reads_only_from_the_window_it_judged()
    {
        Assert.Contains("FocusedText.InHand(window, taking)", SourceTexts.Member("src/AxKit.Forms/SelectionInFront.cs", "public static (string Text, FocusedText.Place Where)? InHand(nint window, TextInHand.Taking taking, int waitMs = ReadMs)"), StringComparison.Ordinal);

        var focused = Code("src/AxKit.Forms/FocusedText.cs");
        Assert.Single(Regex.Matches(focused, @"\.GetFocusedElement\(\)"));
        var within = SourceTexts.MemberOfText(focused, "private static IUIAutomationElement? FocusedIn(IUIAutomation automation, nint window)");
        Assert.Contains("automation.GetFocusedElement()", within, StringComparison.Ordinal);
        // The element comes back on the line of the window's check alone, and every other way out is null.
        var returns = within.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith("return ", StringComparison.Ordinal)).ToList();
        Assert.Equal(new[] { "return null;", "return InWindow(GetAncestor(handle, RootAncestor), window) ? element : null;", "return null;" }, returns);
        var body = within.TrimEnd().Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        Assert.Equal(new[] { "return null;", "}" }, body.TakeLast(2));
        // GetAncestor's GA_ROOT: the top-level window itself, never its owner (GA_ROOTOWNER, 3).
        Assert.Contains("private const uint RootAncestor = 2;", focused, StringComparison.Ordinal);
        Assert.Contains("return FocusedIn(automation, window)?.GetCurrentPattern(TextPatternId) as IUIAutomationTextPattern;", MemberRun(focused, "private static IUIAutomationTextPattern? Pattern(nint window)"), StringComparison.Ordinal);
        Assert.Contains("public static bool InWindow(nint elementRoot, nint window) => window != 0 && elementRoot == window;", focused, StringComparison.Ordinal);

        var inHand = MemberRun(focused, "public static (string Text, Place Where)? InHand(nint window, TextInHand.Taking taking)");
        var judged = inHand.IndexOf("FocusedIn(automation, window)", StringComparison.Ordinal);
        Assert.True(judged > 0 && judged < inHand.IndexOf("GetCurrentPropertyValue(", StringComparison.Ordinal) && judged < inHand.IndexOf("GetCurrentPattern(", StringComparison.Ordinal));

        // Every other reader is given its window and reads through Pattern(window), never a focus of its own.
        foreach (var reader in new[]
        {
            "public static bool Readable(nint window)", "public static string? SelectedText(nint window)",
            "public static bool SelectAndCheck(Place place, string expected, nint window)", "public static int? MarksBeforeCaret(nint window, string mark)",
            "public static bool SelectMarkBeforeCaret(nint window, string mark, int marksBefore, int maxMs)",
        })
        {
            Assert.Contains("Pattern(window)", MemberRun(focused, reader), StringComparison.Ordinal);
        }

        // axTemplate's launcher gives every reader the window it pastes into, never the window in front at the call.
        var calls = Regex.Matches(Code("src/AxTemplate/LauncherForm.cs"), @"FocusedText\.(Readable|SelectedText|SelectAndCheck|MarksBeforeCaret|SelectMarkBeforeCaret)\(([^;]*)\)").ToList();
        Assert.Equal(5, calls.Count);
        Assert.All(calls, call => Assert.Matches(@"^(target|where, inHand\.Whole, taken\.Target)\b", call.Groups[2].Value));
        Assert.All(calls, call => Assert.DoesNotContain("GetForegroundWindow", call.Groups[2].Value, StringComparison.Ordinal));
    }

    [Fact]
    public void The_read_is_the_one_take_any_failure_is_no_selection_and_the_line_is_made_at_once()
    {
        foreach (var (signature, read, none) in new[]
        {
            ("public static async Task<string> TakeAsync(nint front)", "return LaunchText.From(await Task.Run(() => SelectionInFront.Of(front)));", "return string.Empty;"),
            ("public static string Take(nint front)", "return LaunchText.From(SelectionInFront.Of(front));", "return string.Empty;"),
            ("public static async Task<(string Text, FocusedText.Place Where)?> TakeInHandAsync(nint front, TextInHand.Taking taking)", "return await Task.Run(() => SelectionInFront.InHand(front, taking, Timeout.Infinite));", "return null;"),
        })
        {
            var take = SourceTexts.Member("src/AxKit.Forms/LaunchSelection.cs", signature);
            var empty = take.IndexOf("if (front == 0)", StringComparison.Ordinal);
            var at = take.IndexOf(read, StringComparison.Ordinal);
            var caught = take.IndexOf("catch (Exception ex)", StringComparison.Ordinal);
            Assert.True(empty > 0 && at > empty && caught > at, signature);
            Assert.Contains(none, take[caught..], StringComparison.Ordinal);
        }
    }

    /// <summary>The sequence's log says that a read failed, by the exception's kind alone: every log call of its files is fixed words, and no app's log line holds the selection.</summary>
    [Fact]
    public void The_sequence_logs_no_text()
    {
        var calls = Regex.Matches(Read("src/AxKit.Forms/LaunchSelection.cs"), @"\bLog\.\w+\([^;]*;").Select(match => match.Value).ToList();
        Assert.NotEmpty(calls);
        Assert.All(calls, call => Assert.Matches(@"^Log\.Info\(""[^""]*""( \+ ex\.GetType\(\)\.Name)?\);$", call));

        foreach (var file in new[] { Hotkey, "src/AxOpen/StartForm.cs", "src/AxClipboard/ClipForm.cs", "src/AxHelp/HelpForm.cs", "src/AxTemplate/LauncherForm.cs" })
        {
            foreach (Match call in Regex.Matches(Read(file), @"\bLog\.\w+\([^;]*;"))
            {
                Assert.False(Regex.IsMatch(call.Value, @"[{+]\s*(selection|words|message|taken|read|inHand)\b"), $"{file}: a log line may hold the selection: {call.Value}");
            }
        }
    }
}

using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// Every window's title says the state of its door of axKit Tools (docs/axKit/SPEC.md AX-9.6; the maintainer's decision,
/// 2026-12-02): the two pure functions that put the words on a title and take them off
/// (<see cref="McpAccess.TitleWithDoor"/>, <see cref="McpAccess.TitleWithoutDoor"/>), and, read off the sources, that
/// the words are written in one place, that only the window base sets a window's title for Windows, when the base
/// sets it, and that the readers of another window's title take the words off.
/// </summary>
public sealed class WindowTitleTests
{
    [Fact]
    public void A_title_ends_in_the_doors_state_in_three_words()
    {
        Assert.Equal("axCalc (axKit Tools: none)", McpAccess.TitleWithDoor("axCalc", ToolsAccess.None));
        Assert.Equal("axCalc (axKit Tools: read)", McpAccess.TitleWithDoor("axCalc", ToolsAccess.Read));
        Assert.Equal("axCalc (axKit Tools: read and control)", McpAccess.TitleWithDoor("axCalc", ToolsAccess.ReadAndControl));
        Assert.Equal(@"notes.md, axDown, C:\work\notes.md (axKit Tools: read)", McpAccess.TitleWithDoor(@"notes.md, axDown, C:\work\notes.md", ToolsAccess.Read));
    }

    [Fact]
    public void The_words_added_come_back_off_and_leave_the_title_as_it_was()
    {
        string[] titles =
        [
            "axCalc",
            string.Empty,
            @"notes.md, axDown, C:\work\notes.md",
            @"work, axTerminal, C:\work, PowerShell",
            @"draft (old), axFile, C:\work\draft (old)",
            // A name that itself ends in the words keeps them: the adding takes nothing off.
            "axCalc (axKit Tools: read)",
            @"x (axKit Tools: none), axFile, C:\work\x (axKit Tools: none)",
        ];
        foreach (var title in titles)
        {
            foreach (var access in Enum.GetValues<ToolsAccess>())
            {
                Assert.Equal(title, McpAccess.TitleWithoutDoor(McpAccess.TitleWithDoor(title, access)));
            }
        }

        // The true state is always the last words.
        Assert.Equal(@"x (axKit Tools: none), axFile, C:\work\x (axKit Tools: none) (axKit Tools: read)", McpAccess.TitleWithDoor(@"x (axKit Tools: none), axFile, C:\work\x (axKit Tools: none)", ToolsAccess.Read));
    }

    [Fact]
    public void The_words_come_off_once_and_nothing_else_does()
    {
        // A path that ends in parentheses of its own keeps them, with the words and without.
        Assert.Equal(@"draft (old), axFile, C:\work\draft (old)", McpAccess.TitleWithoutDoor(@"draft (old), axFile, C:\work\draft (old) (axKit Tools: read)"));
        Assert.Equal(@"draft (old), axFile, C:\work\draft (old)", McpAccess.TitleWithoutDoor(@"draft (old), axFile, C:\work\draft (old)"));
        Assert.Equal(@"draft (old), axFile, C:\work\draft (old) (axKit Tools: read)", McpAccess.TitleWithDoor(@"draft (old), axFile, C:\work\draft (old)", ToolsAccess.Read));
        // Only the exact words, after one space, at the very end.
        Assert.Equal("axCalc(axKit Tools: read)", McpAccess.TitleWithoutDoor("axCalc(axKit Tools: read)"));
        Assert.Equal("axCalc (axKit Tools: write)", McpAccess.TitleWithoutDoor("axCalc (axKit Tools: write)"));
        Assert.Equal("axCalc (axKit Tools: read) ", McpAccess.TitleWithoutDoor("axCalc (axKit Tools: read) "));
        Assert.Equal("axCalc (axKit Tools: none)", McpAccess.TitleWithoutDoor("axCalc (axKit Tools: none) (axKit Tools: read)"));
        Assert.Equal(string.Empty, McpAccess.TitleWithoutDoor(string.Empty));
    }

    [Fact]
    public void A_title_of_an_earlier_version_shows_no_door_and_gets_no_hand_over_of_one()
    {
        // BundleWindows.ShowsDoor's rule: a title the take-off shortens is a window that knows "door" and "said".
        static bool ShowsDoor(string title) => McpAccess.TitleWithoutDoor(title).Length < title.Length;
        Assert.False(ShowsDoor("axMedia"));
        Assert.False(ShowsDoor(@"03 Chapter 3.mp3, axMedia, C:\books\03 Chapter 3.mp3"));
        Assert.False(ShowsDoor(string.Empty));
        foreach (var access in Enum.GetValues<ToolsAccess>())
        {
            Assert.True(ShowsDoor(McpAccess.TitleWithDoor("axMedia", access)));
        }
    }

    [Fact]
    public void The_more_open_of_two_doors_is_the_one_a_call_keeps_in_the_title()
    {
        Assert.Equal(ToolsAccess.None, McpAccess.Higher(ToolsAccess.None, ToolsAccess.None));
        Assert.Equal(ToolsAccess.Read, McpAccess.Higher(ToolsAccess.None, ToolsAccess.Read));
        Assert.Equal(ToolsAccess.Read, McpAccess.Higher(ToolsAccess.Read, ToolsAccess.None));
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.Higher(ToolsAccess.Read, ToolsAccess.ReadAndControl));
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.Higher(ToolsAccess.ReadAndControl, ToolsAccess.None));
    }

    [Fact]
    public void A_title_read_back_without_the_words_names_its_app_as_before()
    {
        // What BundleWindows.TitleOf gives the Window menu, Close all windows and AxKitWindows.AppOf.
        Assert.Equal("axCalc", AxKitWindows.AppOf(McpAccess.TitleWithoutDoor("axCalc (axKit Tools: read)")));
        Assert.Equal("axDown", AxKitWindows.AppOf(McpAccess.TitleWithoutDoor(@"notes.md, axDown, C:\work\notes.md (axKit Tools: none)")));
        Assert.Equal("axTerminal", AxKitWindows.AppOf(McpAccess.TitleWithoutDoor(@"work, axTerminal, C:\work, PowerShell (axKit Tools: read and control)")));
        var windows = new[]
        {
            new AxKitWindow(1, McpAccess.TitleWithoutDoor("axCalc (axKit Tools: read)")),
            new AxKitWindow(2, McpAccess.TitleWithoutDoor(@"notes.md, axDown, C:\work\notes.md (axKit Tools: none)")),
        };
        Assert.Equal([1, 2], AxKitWindows.Others(windows, 0).Select(window => (int)window.Handle));
        Assert.Equal("&1. axCalc", AxKitWindows.Label(0, windows[0].Title));
    }

    [Fact]
    public void The_doors_words_are_written_in_one_place()
    {
        var writers = SourceTexts.LiteralsUnder("src").Where(literal => literal.Text.Contains("(axKit Tools:", StringComparison.Ordinal)).Select(literal => literal.File).Distinct().ToList();
        Assert.Equal(["src/AxKit.Core/Mcp/McpAccess.cs"], writers);
        // The three words reach no title from elsewhere: outside McpAccess they are called for axkit_apps' "tools" alone.
        var wordsCallers = SourceFiles().Where(file => CodeLines(file.Path).Any(line => line.Text.Contains("McpAccess.Words(", StringComparison.Ordinal))).Select(file => file.Relative).ToList();
        Assert.Equal(["src/AxKit.Forms/McpBroker.cs"], wordsCallers);
    }

    [Fact]
    public void Only_the_window_base_puts_the_door_on_a_title_and_sets_a_windows_text()
    {
        var files = SourceFiles();
        var forms = FormClasses(files.Select(file => CodeText(file.Path)));
        var formDeclaration = new Regex(@"\bclass\s+(\w+)");
        // A window's own Text set or added to as a statement, an expression body, a lambda or after an if ("Text = x;",
        // "=> Text = x;", "if (c) Text = x;", "Text +="), in a file of a class that is a form; never a control's in an
        // initializer ("new Label { Text = x }", a member line that ends in a comma) or a record's copy ("with { Text = x }").
        var setsOwnText = new Regex(@"(?<![\w.])Text\s*\+?=(?![=>])");
        // A form's Text set through a field, a parameter or the base, in any file.
        var setsFormsText = new Regex(@"\b(base|this|form|_form|owner|_owner|window|_window)\.Text\s*\+?=(?![=>])");
        // The one place: the base gives Windows the title with the door's state.
        const string allowed = "src/AxKit.Forms/AxKitForm.cs: private void ShowTitle() => Text = McpAccess.TitleWithDoor(_title, ShownDoor);";
        var composers = new List<string>();
        var setters = new List<string>();
        foreach (var file in files)
        {
            var isForm = formDeclaration.Matches(CodeText(file.Path)).Any(match => forms.Contains(match.Groups[1].Value));
            foreach (var (number, code) in CodeLines(file.Path))
            {
                if (code.Contains("TitleWithDoor(", StringComparison.Ordinal) && file.Relative != "src/AxKit.Core/Mcp/McpAccess.cs")
                {
                    composers.Add(file.Relative);
                }

                var initializer = code.EndsWith(',') || code.Contains("with {", StringComparison.Ordinal) || code.Contains("new ", StringComparison.Ordinal) && code.Contains('{');
                var statement = code.EndsWith(';') || code.EndsWith('=');
                var sets = isForm && !initializer && statement && setsOwnText.IsMatch(code) || setsFormsText.IsMatch(code);
                if (sets && $"{file.Relative}: {code}" != allowed)
                {
                    setters.Add($"{file.Relative}:{number}: {code}");
                }
            }
        }

        // The forms are found: the check reads the classes it means.
        Assert.Contains("AxKitForm", forms);
        Assert.Contains("CalcForm", forms);
        Assert.Contains("HotkeyForm", forms);
        Assert.Equal(["src/AxKit.Forms/AxKitForm.cs"], composers.Distinct());
        Assert.True(
            setters.Count == 0,
            "A window sets Title, which the base shows with the door's state, never Text: " + string.Join("; ", setters)
            + ". A class that is no window, set beside a form, goes into a file of its own; a variable that is no form is named"
            + " otherwise than base, this, form, owner or window. Nothing is added to an allowed list.");
        // The door the title says on a place in axKit's own folders, none, is held by the window script
        // tests/scripts/mcp/17-axkit-place.txt (docs/axKit/mcp.md MC-7.0a).
        var form = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs"));
        Assert.Contains("internal void TitleFollowsDoor() => TitleFollows(ToolsDoor);", form, StringComparison.Ordinal);
        Assert.Contains("internal void TitleFollowsCall(ToolsAccess answeredBy) => TitleFollows(Sensitive ? ToolsDoor : McpAccess.Higher(ToolsDoor, answeredBy));", form, StringComparison.Ordinal);
    }

    [Fact]
    public void No_window_sets_its_title_to_a_path_but_through_the_base()
    {
        // docs/axKit/mcp.md MC-7.0a: the place a window holds is the path its title names, recorded by SetTitle and
        // SetFixedTitle. Title set directly as a statement (a dialog's "Title = ..." in an initializer ends in a comma)
        // names the app alone, never a path, so that no place goes unrecorded.
        var direct = new List<string>();
        foreach (var file in SourceFiles())
        {
            foreach (var (_, code) in CodeLines(file.Path))
            {
                if (Regex.IsMatch(code, @"^Title\s*=[^=>]") && code.EndsWith(';'))
                {
                    direct.Add($"{file.Relative}: {code}");
                }
            }
        }

        Assert.Equal(
            [
                // axHelp's window: "axHelp" alone.
                "src/AxHelp/HelpForm.cs: Title = AxHelpApp.WindowTitle;",
                // The base itself, after it recorded the place (TitleHolding).
                "src/AxKit.Forms/AxKitForm.cs: Title = title;",
                // The conversation window's and the hotkey window's first title: the app's name.
                "src/AxKit.Forms/ConversationForm.cs: Title = appName;",
                "src/AxKit.Forms/HotkeyForm.cs: Title = appName;",
            ],
            direct);
        // The place first, read without a title of its own, then the one title: Windows gets one title, not two in a row.
        var form = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs")).ReplaceLineEndings("\n");
        var holding = form[form.IndexOf("private void TitleHolding(", StringComparison.Ordinal)..];
        holding = holding[..holding.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var place = holding.IndexOf("AxKitWindows.PlaceOf(holding)", StringComparison.Ordinal);
        var read = holding.IndexOf("ReadPlaces();", StringComparison.Ordinal);
        var title = holding.IndexOf("Title = title;", StringComparison.Ordinal);
        Assert.True(place > 0 && read > place && title > read, "TitleHolding records the place, reads the places, then sets the title once");
        Assert.DoesNotContain("PlacesChanged();", holding, StringComparison.Ordinal);
    }

    [Fact]
    public void The_title_follows_the_door_at_the_windows_moments()
    {
        var root = SourceTexts.RepositoryRoot();
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.cs"));
        // As the handle is made, and first as the window is activated, before anything else can take the time.
        var created = Body(form, "protected override void OnHandleCreated(EventArgs e)");
        Assert.Contains("TitleFollowsDoor();", created, StringComparison.Ordinal);
        // As a hidden window is shown again, which may come without an activation.
        var shown = Body(form, "protected override void OnVisibleChanged(EventArgs e)");
        Assert.Contains("if (Visible)\n        {\n            TitleFollowsDoor();", shown.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        var activated = Body(form, "protected override void OnActivated(EventArgs e)");
        var afterBase = activated.IndexOf("base.OnActivated(e);", StringComparison.Ordinal);
        var follows = activated.IndexOf("TitleFollowsDoor();", StringComparison.Ordinal);
        Assert.True(afterBase >= 0 && follows > afterBase && follows < activated.IndexOf("if (NoticeOpen)", StringComparison.Ordinal), "OnActivated sets the title right after base.OnActivated");
        // The hand-over a switch sends to every other window: its title again, nothing else, never to the front.
        Assert.Contains("handOver.Verb == AppMessage.Door ? (Action)TitleFollowsDoor", form, StringComparison.Ordinal);
        Assert.False(AxKit.Forms.AppMessage.TakesFocus(AxKit.Forms.AppMessage.Door));
        Assert.Empty(AxKit.Forms.AppMessage.Parse(AxKit.Forms.AppMessage.Format(AxKit.Forms.AppMessage.Door, []))!.Paths);

        // A switch: this window's title before the words, every other window's from a task.
        var setup = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitToolsSetup.cs"));
        foreach (var (method, words) in new[] { ("private bool SetOne(", "_form.Announce(McpAccess.Said("), ("private bool SetAll(", "_form.Announce(McpAccess.SaidForAll(") })
        {
            var body = Body(setup, method);
            var title = body.IndexOf("_form.TitleFollowsDoor();", StringComparison.Ordinal);
            var others = body.IndexOf("OthersFollow();", StringComparison.Ordinal);
            var said = body.IndexOf(words, StringComparison.Ordinal);
            Assert.True(title >= 0 && others > title && said > others, method + " sets the title and tells the other windows before the words");
        }

        var tell = Body(setup, "private void OthersFollow()");
        Assert.Contains("Task.Run(", tell, StringComparison.Ordinal);
        Assert.Contains("BundleWindows.Visible().Where(window => window.Handle != own && BundleWindows.ShowsDoor(window.Handle))", tell, StringComparison.Ordinal);
        Assert.Contains("AppMessage.SendTo(window.Handle, AxKitWindows.AppOf(window.Title), AppMessage.Door, []);", tell, StringComparison.Ordinal);
    }

    [Fact]
    public void A_call_reads_the_door_in_one_place_and_the_title_is_set_before_its_hop()
    {
        var channel = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "McpChannel.cs"));
        var reads = CodeLines(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "McpChannel.cs")).Where(line => line.Text.Contains("ToolsDoor", StringComparison.Ordinal)).Select(line => line.Text).ToList();
        Assert.Equal(["var door = _form.ToolsDoor;"], reads);
        Assert.Contains("var door = _form.ToolsDoor;", Body(channel, "private ToolsAccess Door()"), StringComparison.Ordinal);
        Assert.Contains("_form.BeginInvoke(() => _form.TitleFollowsCall(door));", Body(channel, "private ToolsAccess Door()"), StringComparison.Ordinal);
        // The title's change is posted before the call's own hop to the window's thread, which then waits behind it.
        var answer = Body(channel, "private string AnswerTo(string verb, string argument)");
        var door = answer.IndexOf("if (Door() == ToolsAccess.None)", StringComparison.Ordinal);
        var hop = answer.IndexOf("OnWindow(", StringComparison.Ordinal);
        Assert.True(door >= 0 && hop > door, "AnswerTo reads the door before its hop");
    }

    [Fact]
    public void The_readers_of_another_windows_title_take_the_words_off()
    {
        var root = SourceTexts.RepositoryRoot();
        var bundle = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "BundleWindows.cs"));
        Assert.Contains("private static string TitleOf(nint handle) => McpAccess.TitleWithoutDoor(RawTitle(handle));", bundle, StringComparison.Ordinal);
        // A hand-over a window of an earlier version does not know goes only to a title that shows the words.
        Assert.Contains("return McpAccess.TitleWithoutDoor(title).Length < title.Length;", Body(bundle, "public static bool ShowsDoor(nint handle)"), StringComparison.Ordinal);
        // The second start's search compares each title without the words; never Windows' search by a whole title.
        Assert.Contains("if (TitleOf(handle) == title)", bundle, StringComparison.Ordinal);
        Assert.DoesNotContain("FindWindowEx", bundle, StringComparison.Ordinal);
        // The one read from Windows asks the length first, so that a long title is read whole, its end with it.
        Assert.Contains("private static string RawTitle(nint handle) => WindowText(handle).Text;", bundle, StringComparison.Ordinal);
        Assert.Contains("var buffer = new StringBuilder(length + 1);", Body(bundle, "internal static (int Count, string Text) WindowText(nint window)"), StringComparison.Ordinal);
        // WindowOwner reads through it and takes the words off the text Windows counted, null for none.
        var owner = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "WindowOwner.cs"));
        Assert.Contains("var (count, text) = BundleWindows.WindowText(window);", owner, StringComparison.Ordinal);
        Assert.Contains("return count <= 0 ? null : McpAccess.TitleWithoutDoor(text[..count]);", owner, StringComparison.Ordinal);
        // No other file of src reads a window's title from Windows, by any of its names.
        var readsTitle = new Regex(@"\b(GetWindowTextW?|InternalGetWindowText)\s*\(|\bMainWindowTitle\b");
        var readers = SourceFiles().Where(file => CodeLines(file.Path).Any(line => readsTitle.IsMatch(line.Text))).Select(file => file.Relative).ToList();
        Assert.Equal(["src/AxKit.Forms/BundleWindows.cs"], readers);
    }

    /// <summary>Every C# file of src, outside bin and obj, by its path from the repository's root, in ordinal order.</summary>
    private static List<(string Path, string Relative)> SourceFiles()
    {
        var root = SourceTexts.RepositoryRoot();
        return Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(file => (Path: file, Relative: Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/')))
            .Where(file => !file.Relative.Contains("/obj/", StringComparison.Ordinal) && !file.Relative.Contains("/bin/", StringComparison.Ordinal))
            .OrderBy(file => file.Relative, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>A file's code lines as one text, comment lines left out (so that "class X" in a comment declares nothing).</summary>
    private static string CodeText(string path) => string.Join("\n", CodeLines(path).Select(line => line.Text));

    /// <summary>A file's lines trimmed, with their numbers, comment lines left out.</summary>
    private static IEnumerable<(int Number, string Text)> CodeLines(string path) =>
        File.ReadLines(path).Select((line, index) => (Number: index + 1, Text: line.Trim())).Where(line => !line.Text.StartsWith("//", StringComparison.Ordinal));

    /// <summary>The classes of the sources that derive from WinForms' Form, through any number of the bundle's own.</summary>
    private static HashSet<string> FormClasses(IEnumerable<string> texts)
    {
        var declaration = new Regex(@"\bclass\s+(\w+)\s*:\s*([\w.]+)");
        var bases = new List<(string Name, string Base)>();
        foreach (var text in texts)
        {
            foreach (Match match in declaration.Matches(text))
            {
                var baseName = match.Groups[2].Value;
                bases.Add((match.Groups[1].Value, baseName[(baseName.LastIndexOf('.') + 1)..]));
            }
        }

        var forms = new HashSet<string>(StringComparer.Ordinal) { "Form" };
        var grew = true;
        while (grew)
        {
            grew = false;
            foreach (var (name, baseName) in bases)
            {
                if (forms.Contains(baseName) && forms.Add(name))
                {
                    grew = true;
                }
            }
        }

        forms.Remove("Form");
        return forms;
    }

    /// <summary>A member's text from its signature to the closing brace at its own indentation.</summary>
    private static string Body(string text, string signature)
    {
        var start = text.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, "Not found: " + signature);
        var end = text.IndexOf("\n    }", start, StringComparison.Ordinal);
        return text[start..(end < 0 ? text.Length : end)];
    }
}

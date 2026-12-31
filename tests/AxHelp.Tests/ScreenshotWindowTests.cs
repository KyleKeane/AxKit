using AxHelp.Core;
using AxKit.Core;

namespace AxHelp.Tests;

/// <summary>
/// SPEC.md HE-3.1a: the screenshot key takes no picture when the window in front is axKit's and of a sensitive app or
/// of one whose app cannot be told, nor when such a window of axKit's lies over it inside the picture; another
/// program's window is not judged.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class ScreenshotWindowTests
{
    private static readonly ScreenArea Screen = new(0, 0, 1920, 1080);

    private static SeenWindow Window(string? title, string? commandLine, params string[] owners) =>
        new([.. title is null ? [] : new[] { title }, .. owners], commandLine, Screen);

    /// <summary>The window in front alone, nothing over it.</summary>
    private static string? Front(string? title, string? commandLine, params string[] owners) =>
        ScreenshotWindow.Refusal(Window(title, commandLine, owners), [], Screen);

    [Theory]
    [InlineData("axClipboard", "\"C:\\Program Files\\AxKit\\AxKit.exe\" clipboard --hidden", "axClipboard")]
    [InlineData("Work, axPass, D:\\safe\\work.kdbx", "\"C:\\Program Files\\AxKit\\AxKit.exe\" pass", "axPass")]
    [InlineData("A model, axChatLocal", "AxKit.exe chatlocal", "axChatLocal")]
    // By the title alone, the command line unread.
    [InlineData("Work, axPass, D:\\safe\\work.kdbx", null, "axPass")]
    // By the verb alone: a name of the user's that makes the title name another app, or a Windows dialog of the app.
    [InlineData("a, axCalc, D:\\x, axChatLocal", "AxKit.exe chatlocal", "axChatLocal")]
    [InlineData("Open", "AxKit.exe pass", "axPass")]
    [InlineData(null, "AxKit.exe CLIPBOARD", "axClipboard")]
    // A console command of the Store's package: the app is the command's own name (AX-13.2).
    [InlineData("Open", "\"D:\\Programs\\Microsoft\\WindowsApps\\axPass.exe\"", "axPass")]
    [InlineData(null, "axClipboard.exe --hidden", "axClipboard")]
    // With the command line telling no app, a sensitive app's name as any part of the title.
    [InlineData("axDown, axPass, notes", null, "axPass")]
    [InlineData("axDown, axPass, notes", "AxKit.exe", "axPass")]
    public void A_sensitive_apps_window_is_refused_with_the_app_named(string? title, string? commandLine, string app)
    {
        Assert.Equal(ScreenshotWindow.Sensitive(app), Front(title, commandLine));
        Assert.True(Dispatch.ByName(app)!.Sensitive);
    }

    [Fact]
    public void A_dialog_is_judged_by_the_window_that_owns_it()
    {
        // Save As of axPass, in a copy whose command line tells nothing: the owner's title names the app.
        Assert.Equal(ScreenshotWindow.Sensitive("axPass"), Front("Save As", "AxKit.exe", "Work, axPass, D:\\safe\\work.kdbx"));
        // The same dialog of axDown is taken, and needs no verb.
        Assert.Null(Front("Save As", "AxKit.exe", "notes.md, axDown, C:\\work\\notes.md"));
        Assert.Null(Front("Open", null, "notes.md, axDown, C:\\work\\notes.md"));
        // An owner of a sensitive app is enough whatever the dialog's own title says.
        Assert.Equal(ScreenshotWindow.Sensitive("axClipboard"), Front("notes.md, axDown, C:\\x", "AxKit.exe", "axClipboard"));
    }

    [Fact]
    public void A_told_command_line_stands_and_a_title_can_only_add_a_sensitive_app()
    {
        // axDown's process: a part of its file's name that is a sensitive app's name does not refuse it...
        Assert.Null(Front("axPass, axDown, C:\\notes\\axPass", "AxKit.exe down C:\\notes\\axPass"));
        // ...while a title that names a sensitive app as its app does, whatever the process.
        Assert.Equal(ScreenshotWindow.Sensitive("axPass"), Front("Work, axPass, D:\\safe\\work.kdbx", "AxKit.exe down"));
    }

    [Fact]
    public void The_refusals_name_the_app_and_what_axHelp_does()
    {
        Assert.Equal("No screenshot: axPass is a sensitive app, and axHelp takes no picture of its windows", ScreenshotWindow.Sensitive("axPass"));
        Assert.Equal("No screenshot: a window of axPass is in the picture, and axHelp takes no picture of a sensitive app's windows", ScreenshotWindow.InPicture("axPass"));
        Assert.Equal("No screenshot: axHelp cannot tell which app of axKit this window belongs to", ScreenshotWindow.Untold);
    }

    [Fact]
    public void Every_sensitive_app_is_refused_by_its_name_by_its_verb_and_by_its_command()
    {
        foreach (var app in Dispatch.Apps.Where(app => app.Sensitive))
        {
            Assert.Equal(ScreenshotWindow.Sensitive(app.Name), Front(AxKitWindows.Title(app.Name, new Opened("Something")), null));
            Assert.Equal(ScreenshotWindow.Sensitive(app.Name), Front(null, "AxKit.exe " + app.Verb));
            Assert.Equal(ScreenshotWindow.Sensitive(app.Name), Front(null, $"C:\\x\\{app.Name}.exe"));
        }

        foreach (var app in Dispatch.Apps.Where(app => !app.Sensitive))
        {
            Assert.Null(Front(AxKitWindows.Title(app.Name, new Opened("Something")), "AxKit.exe " + app.Verb));
            Assert.Null(Front("Open", $"C:\\x\\{app.Name}.exe"));
        }
    }

    [Theory]
    // A window of axKit's whose app neither its titles nor its command line tells: refused, the safe side. A start
    // without a verb (a package entry, AxKit.exe on a file) is one.
    [InlineData("Open", null)]
    [InlineData(null, null)]
    [InlineData("Open", "AxKit.exe")]
    [InlineData("Open", "AxKit.exe nosuchverb")]
    [InlineData("Open", "AxKit.exe D:\\safe\\work.kdbx")]
    [InlineData("", "")]
    public void A_window_of_axKits_whose_app_cannot_be_told_is_refused(string? title, string? commandLine) =>
        Assert.Equal(ScreenshotWindow.Untold, Front(title, commandLine));

    [Theory]
    // A standard app's window, by its title or, where the title names none (axHelp's own window, a Windows dialog), by its verb.
    [InlineData("notes.md, axDown, C:\\work\\notes.md", "AxKit.exe down C:\\work\\notes.md")]
    [InlineData("axHelp hotkeys", "AxKit.exe help --hidden")]
    [InlineData("axHelp", "AxKit.exe chatcloud C:\\work --title axHelp")]
    [InlineData("Open", "AxKit.exe down")]
    [InlineData("axCalc", null)]
    public void A_standard_apps_window_is_taken(string? title, string? commandLine) =>
        Assert.Null(Front(title, commandLine));

    [Fact]
    public void Another_programs_window_in_front_is_not_judged()
    {
        Assert.Null(ScreenshotWindow.Refusal(null, [], Screen));
    }

    [Fact]
    public void A_sensitive_window_over_the_window_in_front_refuses_where_it_meets_the_picture()
    {
        var picture = new ScreenArea(100, 100, 900, 700);
        var axPassOver = new SeenWindow(["Work, axPass, D:\\safe\\work.kdbx"], "AxKit.exe pass", new(800, 600, 1200, 900));
        var axPassBeside = new SeenWindow(["Work, axPass, D:\\safe\\work.kdbx"], "AxKit.exe pass", new(900, 0, 1300, 400));
        var axDownOver = new SeenWindow(["notes.md, axDown, C:\\work\\notes.md"], "AxKit.exe down", new(0, 0, 1920, 1080));
        var untoldOver = new SeenWindow([], "AxKit.exe", new(200, 200, 300, 300));

        // Another program in front (the desktop, a browser): an axPass window over it inside the picture refuses it.
        Assert.Equal(ScreenshotWindow.InPicture("axPass"), ScreenshotWindow.Refusal(null, [axDownOver, axPassOver], picture));
        // Beside the picture, sharing no pixel with it, it costs nothing; a standard app's window over it neither.
        Assert.Null(ScreenshotWindow.Refusal(null, [axPassBeside, axDownOver], picture));
        // A window of axKit's over it whose app cannot be told is refused too.
        Assert.Equal(ScreenshotWindow.Untold, ScreenshotWindow.Refusal(null, [untoldOver], picture));
        // The window in front is judged first, by its own words.
        var front = new SeenWindow(["A model, axChatLocal"], "AxKit.exe chatlocal", picture);
        Assert.Equal(ScreenshotWindow.Sensitive("axChatLocal"), ScreenshotWindow.Refusal(front, [axPassOver], picture));
    }

    [Fact]
    public void The_window_asks_before_anything_is_written()
    {
        var root = SourceTexts.RepositoryRoot();
        var source = File.ReadAllText(Path.Combine(root, "src", "AxHelp", "HelpForm.cs")).ReplaceLineEndings("\n");
        var take = source[source.IndexOf("private void TakeScreenshot(nint window)", StringComparison.Ordinal)..];
        take = take[..take.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var asked = take.IndexOf("ScreenshotWindow.Refusal(", StringComparison.Ordinal);
        Assert.True(asked > 0);
        // The window in front and every window of axKit's over it (every one on view when the picture is not the window's
        // own rectangle), against the part of the screen the copy takes.
        Assert.Contains("var (bounds, own) = ScreenPicture.Bounds(window);", take, StringComparison.Ordinal);
        Assert.Contains("WindowOwner.InPicture(window, allOnView: !own)", take, StringComparison.Ordinal);
        Assert.Contains("ScreenPicture.Capture(bounds, path)", take, StringComparison.Ordinal);
        // Before the working folder is made ready, the picture taken, the clipboard written or the conversation opened.
        Assert.True(asked < take.IndexOf("AiWorkingFolder(", StringComparison.Ordinal));
        Assert.True(asked < take.IndexOf("ScreenPicture.Capture(", StringComparison.Ordinal));
        Assert.True(asked < take.IndexOf("CopyText(", StringComparison.Ordinal));
        Assert.True(asked < take.IndexOf("OpenConversation(", StringComparison.Ordinal));
        // The hotkey reaches the picture by this one method, and no other place of the sources takes a picture.
        Assert.Contains("[new(null, () => TakeScreenshot(GetForegroundWindow()))]", source, StringComparison.Ordinal);
        var callers = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Sum(file => File.ReadAllLines(file)
                .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                .Sum(line => System.Text.RegularExpressions.Regex.Matches(line, @"ScreenPicture\.Capture\(").Count));
        Assert.Equal(1, callers);
    }

    /// <summary>
    /// HE-3.1b (bundle AX-7.3e): a picture that could not be copied or written is heard where the key was pressed: the
    /// sound of a failure, then one fixed sentence through the door, a Windows notification from the hidden window. The
    /// reason, whose text can name the working folder's path, is logged and never said or shown.
    /// </summary>
    [Fact]
    public void A_picture_that_could_not_be_taken_is_a_failure_heard_from_behind_in_fixed_words()
    {
        var root = SourceTexts.RepositoryRoot();
        var source = File.ReadAllText(Path.Combine(root, "src", "AxHelp", "HelpForm.cs")).ReplaceLineEndings("\n");
        var take = source[source.IndexOf("private void TakeScreenshot(nint window)", StringComparison.Ordinal)..];
        take = take[..take.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var failed = take[take.IndexOf("if (ScreenPicture.Capture(bounds, path) is { } problem)", StringComparison.Ordinal)..];
        failed = failed[..failed.IndexOf("return;", StringComparison.Ordinal)];
        var sound = failed.IndexOf("EventDoor.Raise(EventKind.Failed);", StringComparison.Ordinal);
        var words = failed.IndexOf($"EventDoor.SayOrNotify(EventKind.Failed, this, {nameof(ScreenshotWindow)}.{nameof(ScreenshotWindow.NotTaken)});", StringComparison.Ordinal);
        Assert.True(sound > 0 && words > sound, "the failure's sound, then the fixed sentence through the door");
        Assert.DoesNotContain("Announce(", failed, StringComparison.Ordinal);
        // The reason is named twice, where it is caught and in the log, and nowhere else.
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(failed, @"\bproblem\b").Count);
        Assert.Contains("Log.Info(\"The screenshot could not be taken: \" + problem);", failed, StringComparison.Ordinal);
        // What is logged is the kind of the failure, never the exception's message: a file error's message holds the full path.
        var picture = File.ReadAllText(Path.Combine(root, "src", "AxHelp", "ScreenPicture.cs"));
        Assert.Contains("return ex.GetType().Name;", picture, StringComparison.Ordinal);
        Assert.DoesNotContain(".Message", picture, StringComparison.Ordinal);
    }

    [Fact]
    public void The_picture_is_the_window_in_fronts_own_rectangle_or_a_whole_screen_said_as_such()
    {
        var primary = new ScreenArea(0, 0, 1920, 1080);
        var second = new ScreenArea(1920, 0, 3840, 1080);
        // A window on its screen: its rectangle, its own.
        Assert.Equal((new ScreenArea(100, 100, 900, 700), true), ScreenshotWindow.PictureOf(new(100, 100, 900, 700), primary, primary));
        // Half off its screen: kept to the screen, still its own.
        Assert.Equal((new ScreenArea(1800, 100, 1920, 700), true), ScreenshotWindow.PictureOf(new(1800, 100, 2100, 700), primary, primary));
        // A rectangle that does not meet its screen (minimized at -32000, off the screen): that whole screen, not its own.
        Assert.Equal((primary, false), ScreenshotWindow.PictureOf(new(-32000, -32000, -31840, -31972), primary, primary));
        Assert.Equal((second, false), ScreenshotWindow.PictureOf(new(5000, 0, 5400, 400), second, primary));
        // No rectangle, or an empty one: the primary screen, not its own.
        Assert.Equal((primary, false), ScreenshotWindow.PictureOf(null, second, primary));
        Assert.Equal((primary, false), ScreenshotWindow.PictureOf(new(100, 100, 100, 700), primary, primary));
    }

    [Fact]
    public void A_whole_screens_picture_judges_a_sensitive_window_anywhere_on_it()
    {
        // The window in front lies off its screen, so the picture is the whole screen: an axPass window on view refuses it,
        // wherever on that screen it is, and one whose rectangle Windows does not give counts as in the picture.
        var (picture, own) = ScreenshotWindow.PictureOf(new(-32000, -32000, -31840, -31972), Screen, Screen);
        Assert.False(own);
        var axPassCorner = new SeenWindow(["Work, axPass, D:\\safe\\work.kdbx"], "AxKit.exe pass", new(1700, 900, 1920, 1080));
        Assert.Equal(ScreenshotWindow.InPicture("axPass"), ScreenshotWindow.Refusal(null, [axPassCorner], picture));
        var axPassNoRectangle = new SeenWindow(["Work, axPass, D:\\safe\\work.kdbx"], "AxKit.exe pass", null);
        Assert.Equal(ScreenshotWindow.InPicture("axPass"), ScreenshotWindow.Refusal(null, [axPassNoRectangle], new(100, 100, 200, 200)));
    }
}

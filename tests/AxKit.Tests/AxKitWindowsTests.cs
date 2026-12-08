using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The window lists of the axKit menu (docs/axKit/SPEC.md AX-9): the app from a title, Open windows and each app's windows from the Z order, and the labels.</summary>
public sealed class AxKitWindowsTests
{
    /// <summary>
    /// In Z order, the most recently used first; handle 3 is the bundle's own message box, no app's window. Handle 4 is a
    /// window of the version before the rename to axChatCloud, still open during the update: its title says axClaude.
    /// </summary>
    private static readonly IReadOnlyList<AxKitWindow> Windows =
    [
        new(1, "notes.md, axDown, *C:\\work\\notes.md"),
        new(2, "my - project, axChatCloud, C:\\my - project"),
        new(3, "axKit"),
        new(4, "axClaude"),
        new(5, "Untitled, axDown"),
    ];

    [Theory]
    [InlineData("notes.md, axDown, C:\\work\\notes.md", "axDown")]
    [InlineData("notes.md, axDown, *C:\\work\\notes.md", "axDown")]
    [InlineData("music, axFile, C:\\work\\music", "axFile")]
    [InlineData("axChatCloud", "axChatCloud")]
    [InlineData("myproject, axChatCloud, C:\\src\\myproject", "axChatCloud")]
    // An older window's title names the app by the name it had (AX-1.1a): still found as an app's.
    [InlineData("myproject, axClaude, C:\\src\\myproject", "axClaude")]
    [InlineData("Smith, John.docx, axDown, C:\\letters\\Smith, John.docx", "axDown")]
    [InlineData("axDown, axFile, C:\\src\\axDown", "axFile")]
    [InlineData("work, axTerminal, C:\\work, PowerShell", "axTerminal")]
    [InlineData("This PC, axFile", "axFile")]
    // What is open holds an app's name as a part of its own: the app is the last one named before the path.
    [InlineData("ideas, axTask, axFile, C:\\stuff\\ideas, axTask", "axFile")]
    [InlineData("ideas, axTask.md, axDown, *C:\\stuff\\ideas, axTask.md", "axDown")]
    [InlineData("for axDown, axTask, axDown, \\\\server\\share\\for axDown, axTask", "axDown")]
    [InlineData("ideas, axTask, axDown", "axDown")]
    [InlineData("C:\\, axFile", "axFile")]
    public void The_app_is_the_part_after_what_is_open(string title, string app) => Assert.Equal(app, AxKitWindows.AppOf(title));

    [Theory]
    [InlineData("axDown", null, null, "axDown")]
    [InlineData("axDown", "Untitled", null, "Untitled, axDown")]
    [InlineData("axDown", "notes.md", "*C:\\work\\notes.md", "notes.md, axDown, *C:\\work\\notes.md")]
    [InlineData("axChatCloud", "myproject", "C:\\src\\myproject", "myproject, axChatCloud, C:\\src\\myproject")]
    [InlineData("axFile", "C:\\", "C:\\", "C:\\, axFile")]
    public void The_title_is_what_is_open_then_the_app_then_the_path(string app, string? name, string? path, string title) =>
        Assert.Equal(title, AxKitWindows.Title(app, name is null ? null : new Opened(name, path)));

    [Theory]
    // MC-4.6: a sensitive app's window is kept by its app's name alone; another app's by its title.
    [InlineData("Bank, axPass, C:\\vault\\Bank.kdbx", "axPass")]
    [InlineData("axClip", "axClip")]
    [InlineData("Work server, axChatLocal", "axChatLocal")]
    [InlineData("notes.md, axDown, *C:\\work\\notes.md", "notes.md, axDown, *C:\\work\\notes.md")]
    [InlineData("music, axFile, C:\\work\\music", "music, axFile, C:\\work\\music")]
    // A title of another program, which names no app of axKit, is kept as it is (axHelp's screenshot, HE-3.1).
    [InlineData("Untitled - Notepad", "Untitled - Notepad")]
    [InlineData("Bank.kdbx - KeePassXC", "Bank.kdbx - KeePassXC")]
    public void A_sensitive_window_s_title_is_kept_as_its_app_s_name(string title, string kept)
    {
        Assert.Equal(kept, AxKitWindows.KeptTitle(title));
        if (Dispatch.ByName(AxKitWindows.AppOf(title)) is { } app)
        {
            Assert.Equal(kept, AxKitWindows.KeptTitle(app, title));
        }
    }

    [Fact]
    public void A_path_gives_its_name_and_itself()
    {
        Assert.Equal(new Opened("myproject", "C:\\src\\myproject"), Opened.At("C:\\src\\myproject"));
        Assert.Equal("music, axFile, C:\\work\\music\\", AxKitWindows.Title("axFile", Opened.At("C:\\work\\music\\")));
    }

    [Fact]
    public void Open_windows_is_every_other_app_window_in_the_order_given()
    {
        Assert.Equal([2, 4, 5], AxKitWindows.Others(Windows, 1).Select(w => (int)w.Handle));
        Assert.Equal([1, 2, 4, 5], AxKitWindows.Others(Windows, 0).Select(w => (int)w.Handle));
    }

    /// <summary>
    /// The app's windows include one of the version before its rename, whose title says the name it had (handle 4,
    /// axClaude): the app is told by Dispatch.ByName, never by the letters of the name.
    /// </summary>
    [Fact]
    public void An_apps_list_keeps_the_current_window()
    {
        Assert.Equal("axChatCloud", Dispatch.Of(Dispatch.AxChatCloud).Name);
        Assert.Equal([2, 4], AxKitWindows.Of(Windows, Dispatch.Of(Dispatch.AxChatCloud)).Select(w => (int)w.Handle));
        Assert.Equal([1, 5], AxKitWindows.Of(Windows, Dispatch.Of(Dispatch.AxDown)).Select(w => (int)w.Handle));
    }

    [Fact]
    public void Labels_number_the_items_and_name_the_apps_with_the_letter_after_Ax()
    {
        Assert.Equal("&1. notes.md, axDown", AxKitWindows.Label(0, "notes.md, axDown"));
        Assert.Equal("&9. a", AxKitWindows.Label(8, "a"));
        Assert.Equal("&a. a", AxKitWindows.Label(9, "a"));
        Assert.Equal("&z. a", AxKitWindows.Label(34, "a"));
        // Past the letters, the number alone, so that a pick is written by its number, never by the title.
        Assert.Equal("36. Q && A", AxKitWindows.Label(35, "Q & A"));
        Assert.Equal("Session, Saved connections, entry 36", RecentActions.CommandText(AxKitWindows.Label(35, "Work model"), ["&Session", "Saved &connections"], null));
        Assert.Equal("&2. Q && A, axDown", AxKitWindows.Label(1, "Q & A, axDown"));
        Assert.Equal("ax&ChatCloud, access layer for Claude Code", AxKitWindows.AppLabel(Dispatch.Of(Dispatch.AxChatCloud)));
        Assert.Equal("ax&Down", AxKitWindows.AppLabel(Dispatch.Of(Dispatch.AxDown)));
    }
}

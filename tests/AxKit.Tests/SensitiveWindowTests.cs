using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// <see cref="SensitiveWindow.AppOf"/>, the one judgement of which sensitive app a window of axKit's belongs to (bundle
/// AX-11.13): axHelp's screenshot (HE-3.1a, judged further in <c>AxHelp.Tests/ScreenshotWindowTests</c>) and
/// axTemplate's text in hand (TP-4.9) both ask it.
/// </summary>
public class SensitiveWindowTests
{
    [Fact]
    public void A_sensitive_apps_window_is_told_by_its_title_or_its_command_line()
    {
        Assert.Equal("axPass", SensitiveWindow.AppOf(new SeenWindow(["Work, axPass, D:\\safe\\work.kdbx"], "AxKit.exe pass", null)).Sensitive?.Name);
        Assert.Equal("axPass", SensitiveWindow.AppOf(new SeenWindow([], "AxKit.exe pass", null)).Sensitive?.Name);
    }

    [Fact]
    public void Another_apps_window_is_told_and_not_sensitive()
    {
        var (sensitive, told) = SensitiveWindow.AppOf(new SeenWindow(["notes.md, axDown, C:\\work\\notes.md"], "AxKit.exe down", null));
        Assert.Null(sensitive);
        Assert.True(told);
    }

    [Fact]
    public void A_window_whose_app_nothing_names_is_not_told()
    {
        var (sensitive, told) = SensitiveWindow.AppOf(new SeenWindow([], "AxKit.exe", null));
        Assert.Null(sensitive);
        Assert.False(told);
    }

    [Fact]
    public void Without_a_command_line_a_sensitive_apps_name_in_any_part_of_a_title_is_enough()
    {
        // A database named "axDown, notes" must not pass axPass's window off as axDown's.
        Assert.Equal("axPass", SensitiveWindow.AppOf(new SeenWindow(["axDown, notes, axPass"], null, null)).Sensitive?.Name);
    }
}

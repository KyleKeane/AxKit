using System.Runtime.InteropServices;
using System.Windows.Forms;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The conversation view's hold for the screen reader's Say all (axClaude FR-3.3): a selection message the view did
/// not send itself, while it has the focus, holds the output for four seconds. The view's own messages are never
/// taken for the reader's, the one the focus brings included (the NVDA pass of 2026-12-02: since 23c507ae the text
/// box puts the caret back as the focus arrives, and every move into a conversation held the output, so a bookmark
/// was announced and k did not find it). Run on a desktop of its own, where the window can have the focus without
/// coming near the user's screen.
/// </summary>
public sealed class TranscriptViewTests
{
    [Fact]
    public void The_focus_arriving_does_not_hold_the_output_as_a_Say_all_would()
    {
        string? failure = null;
        // No single-threaded apartment: such a thread has COM's hidden window at once, and a thread with a window cannot
        // move to another desktop (ERROR_BUSY). A form with a text field and the view needs nothing of OLE.
        var thread = new Thread(() => failure = OnOwnDesktop(FocusThenSync)) { IsBackground = true };
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "the test's window did not end in time");
        Assert.Null(failure);
    }

    /// <summary>The view gets the focus from another control, and a new line is synced at once: it is in the text at once.</summary>
    private static string? FocusThenSync()
    {
        using var form = new Form { ShowInTaskbar = false, Width = 400, Height = 300 };
        var other = new TextBox { Dock = DockStyle.Top };
        var view = new TranscriptView(AxCalc.AxCalcKeys.Transcript, "Conversation") { Dock = DockStyle.Fill };
        form.Controls.Add(view);
        form.Controls.Add(other);
        form.Show();
        Application.DoEvents();
        view.Sync([new Line(1, LineKind.Plain, "first line")]);
        other.Focus();
        Application.DoEvents();
        // The focus is asked for until it is there, for five seconds at most: in a full run, with every other test
        // class at work beside this one, the first asking was once not answered in time (the push check of 2026-12-02).
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (!view.Focused && waited.ElapsedMilliseconds < 5000)
        {
            form.Activate();
            view.Focus();
            Application.DoEvents();
            if (!view.Focused)
            {
                Thread.Sleep(20);
            }
        }

        if (!view.Focused)
        {
            return "the view did not get the focus on the test's desktop";
        }

        view.Sync([new Line(1, LineKind.Plain, "first line"), new Line(2, LineKind.Plain, "second line")]);
        return view.Text.Contains("second line", StringComparison.Ordinal) ? null : "the new line was held back after the focus arrived";
    }

    /// <summary><paramref name="body"/> on this thread, moved to a new desktop first; its answer, or what it threw.</summary>
    private static string? OnOwnDesktop(Func<string?> body)
    {
        // Every right on a desktop of this thread's own, never switched to: the user's screen is never touched.
        var desktop = CreateDesktopW("axkit-test-" + Guid.NewGuid().ToString("N"), 0, 0, 0, 0x000F01FF, 0);
        if (desktop == 0)
        {
            return "no desktop: " + Marshal.GetLastWin32Error();
        }

        try
        {
            if (!SetThreadDesktop(desktop))
            {
                return "the thread was not moved to its desktop: " + Marshal.GetLastWin32Error();
            }

            return body();
        }
        catch (Exception ex)
        {
            return ex.ToString();
        }
        finally
        {
            CloseDesktop(desktop);
        }
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern nint CreateDesktopW(string name, nint device, nint mode, uint flags, uint access, nint attributes);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetThreadDesktop(nint desktop);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseDesktop(nint desktop);
}

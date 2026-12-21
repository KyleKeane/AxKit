using System.Reflection;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The words of a hotkey window that is not in front (docs/axKit/SPEC.md AX-7.3e; the maintainer's decisions of
/// 2026-12-21): NVDA speaks no UI Automation notification of a program that is not in front, so the door gives them as
/// a Windows notification (<see cref="EventDoor.SayOrNotify"/>), and the record of what was said, which the window
/// scripts and axKit Tools read, holds them after "Notified: ": the one place a check sees that the notification was
/// asked for with its words, no door made for tests. Run on a hotkey window made here and never shown, on a thread of
/// its own; the tests run on a desktop of their own (test.ps1), which is not the one in front, so nothing is shown on
/// the user's.
/// </summary>
[Trait("Holds", "events")]
public sealed class BackgroundWordsTests
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private const string Words = "No matching template";

    [Fact]
    public void A_hotkey_window_not_in_front_gives_its_words_as_a_notification_and_the_record_says_so()
    {
        using var folder = new TempFolder("background-words");
        var raised = typeof(EventDoor).Assembly.GetType("AxKit.Forms.Announcer")!.GetEvent("Raised", BindingFlags.Static | BindingFlags.Public)!;
        var noted = typeof(EventDoor).GetEvent("Noted", BindingFlags.Static | BindingFlags.NonPublic)!;
        var heard = new List<string>();
        var kinds = new List<EventKind>();
        List<(string Text, bool Interrupt)>? held = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var threadId = Environment.CurrentManagedThreadId;
            Action<string, bool> listen = (text, _) =>
            {
                if (Environment.CurrentManagedThreadId == threadId)
                {
                    heard.Add(text);
                }
            };
            Action<EventKind> note = kind =>
            {
                if (Environment.CurrentManagedThreadId == threadId)
                {
                    kinds.Add(kind);
                }
            };
            raised.GetAddMethod()!.Invoke(null, [listen]);
            noted.GetAddMethod(nonPublic: true)!.Invoke(null, [note]);
            var muted = EventDoor.Muted;
            EventDoor.Muted = true;
            try
            {
                using var window = new ProbeWindow(Path.Combine(folder.Path, "axStart.json"));
                EventDoor.SayOrNotify(EventKind.NothingFound, window, Words);
                held = [.. (List<(string Text, bool Interrupt)>)typeof(AxKitForm).GetField("_beforeActivation", Any)!.GetValue(window)!];
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                EventDoor.Muted = muted;
                noted.GetRemoveMethod(nonPublic: true)!.Invoke(null, [note]);
                raised.GetRemoveMethod()!.Invoke(null, [listen]);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.True(failure is null, failure?.ToString());

        // The record has the words, marked as given by a notification; the window spoke nothing and kept nothing for its
        // activation; the kind was noted at the door once.
        Assert.Equal("Notified: " + Words, Assert.Single(heard));
        Assert.Empty(held!);
        Assert.Equal([EventKind.NothingFound], kinds);
    }

    /// <summary>The door decides by the window itself, and the window's own speaking is the path of a window in front: no other place asks it.</summary>
    [Fact]
    public void The_door_alone_shows_a_notification_and_a_window_in_front_speaks_as_ever()
    {
        var root = SourceTexts.RepositoryRoot();
        var door = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "EventDoor.cs"));
        Assert.Contains("if (window.Visible && window.ContainsFocus)", door, StringComparison.Ordinal);
        Assert.Contains("Say(kind, window, words, interrupt: true);", door, StringComparison.Ordinal);
        var callers = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("BackgroundNotice.Show(", StringComparison.Ordinal))
            .Select(file => Path.GetFileName(file))
            .ToList();
        Assert.Equal(["EventDoor.cs"], callers);
    }

    /// <summary>A hotkey window of the test's own, never shown: a field and its matches, nothing else.</summary>
    private sealed class ProbeWindow : HotkeyForm
    {
        public ProbeWindow(string settingsPath)
            // An app of Dispatch.Apps by name, as the window base asks (axStart: not sensitive, no door to open).
            : base("axStart", new ProbeSettings(), settingsPath, null, hidden: true)
        {
            SearchField.AccessibleName = "Search the probe";
            Matches.AccessibleName = "Matches, 0";
            Controls.AddRange([Overlay, Matches, SearchField]);
        }

        protected override void OnShown(EventArgs e)
        {
        }

        protected override string? PathInHand => null;

        protected override bool SavesWindowPlace => false;

        protected override void PrepareShowing(Rectangle area, bool keepText)
        {
        }

        protected override void AfterShowing()
        {
        }

        protected override int MatchCount => 0;

        protected override string SpokenMatch(int index) => string.Empty;

        protected override string NothingSaid => "Nothing matches";

        protected override void Refill() => ShowMatches([], NothingSaid, "Matches, 0", 0);

        protected override string Shortcuts => string.Empty;

        protected override void HideForNotice() => SearchField.Visible = false;

        protected override void ShowAfterNotice() => SearchField.Visible = true;

        protected override Control FocusTarget => SearchField;

        protected override void ApplyFont(Font font) => SearchField.Font = font;
    }

    /// <summary>The probe's settings: a hotkey no script and no app of the bundle uses; nothing is written.</summary>
    private sealed class ProbeSettings : HotkeySettings
    {
        protected override Hotkey DefaultHotkey => Hotkey.Parse("Ctrl+Alt+Shift+F6")!;

        public override bool Change(string path, Action<WindowSettings> change) => false;
    }
}

using System.Text.RegularExpressions;
using AxHelp.Core;
using AxKit.Core;

namespace AxHelp.Tests;

/// <summary>
/// axHelp's keys are pressed in another program, where NVDA would not hear axHelp's hidden window (bundle AX-7.3e, the
/// maintainer's decision of 2026-12-21, "Yes, all four the same way"): a key that did nothing is heard there, the
/// kind's sound and then its words through the door's words from behind (<c>EventDoor.SayOrNotify</c>, a Windows
/// notification from the hidden window), never the window's own Announce. Read from the window's sources, since no test
/// can press a hotkey: the screenshot key's refusal (SPEC.md HE-3.1a) and a conversation that did not start (HE-2.1a).
/// The picture that could not be taken (HE-3.1b) is <c>ScreenshotWindowTests</c>'; the working folder that could not
/// be made is the bundle's, <c>tests/AxKit.Tests/BackgroundWordsTests</c>.
/// </summary>
[Trait("Holds", "events")]
public sealed class FailuresFromBehindTests
{
    private static string Source() =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxHelp", "HelpForm.cs")).ReplaceLineEndings("\n");

    /// <summary>The body of the member that starts with <paramref name="start"/>, to its closing brace at four spaces.</summary>
    private static string Member(string source, string start)
    {
        var at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, start);
        var body = source[at..];
        return body[..body.IndexOf("\n    }\n", StringComparison.Ordinal)];
    }

    [Fact]
    public void The_screenshot_keys_refusal_is_its_sound_and_then_its_own_words_from_behind()
    {
        var take = Member(Source(), "private void TakeScreenshot(nint window)");
        var refused = take[take.IndexOf("ScreenshotWindow.Refusal(", StringComparison.Ordinal)..];
        refused = refused[..refused.IndexOf("return;", StringComparison.Ordinal)];
        var sound = refused.IndexOf("EventDoor.Raise(EventKind.Refused);", StringComparison.Ordinal);
        var words = refused.IndexOf($"EventDoor.SayOrNotify(EventKind.Refused, this, refused, {nameof(ScreenshotWindow)}.{nameof(ScreenshotWindow.Notified)}(refused));", StringComparison.Ordinal);
        Assert.True(sound > 0 && words > sound, "the refused sound, then the refusal's words through the door, the notification's without the app's name");
        Assert.DoesNotContain("Refuse(", refused, StringComparison.Ordinal);
        Assert.DoesNotContain("Announce(", refused, StringComparison.Ordinal);
    }

    /// <summary>
    /// The refusal's words name a sensitive app by the bundle's own name for it, as they always did, and hold nothing of
    /// a window's title: the notification stays in Windows' notification centre.
    /// </summary>
    [Fact]
    public void The_refusals_words_hold_no_title_of_the_window()
    {
        var title = "Work, axPass, D:\\safe\\work.kdbx";
        var front = new SeenWindow([title], "AxKit.exe pass", new ScreenArea(0, 0, 800, 600));
        var said = ScreenshotWindow.Refusal(front, [], new ScreenArea(0, 0, 800, 600));
        Assert.Equal(ScreenshotWindow.Sensitive(Dispatch.Of(Dispatch.AxPass).Name), said);
        Assert.DoesNotContain("work.kdbx", said, StringComparison.Ordinal);
        Assert.DoesNotContain("Work,", said, StringComparison.Ordinal);
    }

    /// <summary>
    /// No sentence a notification of axHelp's gives names a sensitive app (HE-3.1a, bundle AX-7.3e): Windows keeps a
    /// notification with its time, so a name there would be a trail of which sensitive app was in front when. Both named
    /// refusals of every sensitive app become the one fixed sentence; the other notified sentences name none either.
    /// </summary>
    [Fact]
    public void No_notified_sentence_names_a_sensitive_app()
    {
        var sensitive = Dispatch.Apps.Where(app => app.Sensitive).Select(app => app.Name).ToList();
        Assert.NotEmpty(sensitive);
        var notified = new List<string> { ScreenshotWindow.SensitiveNotified, ScreenshotWindow.Untold, ScreenshotWindow.NotTaken, Conversation.NotStarted };
        foreach (var app in sensitive)
        {
            Assert.Equal(ScreenshotWindow.SensitiveNotified, ScreenshotWindow.Notified(ScreenshotWindow.Sensitive(app)));
            Assert.Equal(ScreenshotWindow.SensitiveNotified, ScreenshotWindow.Notified(ScreenshotWindow.InPicture(app)));
        }

        Assert.Equal(ScreenshotWindow.Untold, ScreenshotWindow.Notified(ScreenshotWindow.Untold));
        foreach (var sentence in notified)
        {
            foreach (var app in sensitive)
            {
                Assert.DoesNotContain(app, sentence, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void A_conversation_that_did_not_start_is_a_failure_heard_from_behind_in_fixed_words()
    {
        var source = Source();
        var open = Member(source, "private void OpenConversation(string? message, StartAnyway? yes = null, bool? shownBefore = null, bool selected = false)");
        // The key's selection (HE-2.10) is never on the command line: the window starts hidden and the hand-over brings it up.
        var start = open.IndexOf("StartConversation(folder, selected ? null : message, hidden: selected);", StringComparison.Ordinal);
        Assert.True(start > 0);
        var failed = open[start..];
        failed = failed[failed.IndexOf("if (_conversation is null)", StringComparison.Ordinal)..];
        failed = failed[..failed.IndexOf("else", StringComparison.Ordinal)];
        var sound = failed.IndexOf("EventDoor.Raise(EventKind.Failed);", StringComparison.Ordinal);
        var words = failed.IndexOf($"EventDoor.SayOrNotify(EventKind.Failed, this, {nameof(Conversation)}.{nameof(Conversation.NotStarted)});", StringComparison.Ordinal);
        Assert.True(sound > 0 && words > sound, "the failure's sound, then the fixed sentence through the door");
        Assert.DoesNotContain("Announce(", failed, StringComparison.Ordinal);
        // The front goes back to the program the key was pressed in whether the start failed or not.
        Assert.True(open.IndexOf("Do(GiveForegroundBackLaterAsync);", start, StringComparison.Ordinal) > start + failed.Length);

        // The start ahead at sign-in (HE-2.7) is no key of the user's: it says nothing, whatever comes of it.
        Assert.DoesNotContain("SayOrNotify(", Member(source, "private void StartConversationHidden()"), StringComparison.Ordinal);

        // The sentence names the app that did not start by its own name.
        Assert.StartsWith(Dispatch.Of(Dispatch.AxChatCloud).Name + " ", Conversation.NotStarted, StringComparison.Ordinal);
    }

    /// <summary>
    /// HE-2.10: a conversation started hidden for the key's selection never stays hidden without a word. A hand-over its
    /// window did not take is tried once more; refused again, the window is brought up by the plain "show" a press hands
    /// over, and a conversation whose process ended before its window came is a start that did not happen: both are the
    /// failure's sound and <see cref="Conversation.NotStarted"/> through the door, as a failed start is, never the
    /// selection's words.
    /// </summary>
    [Fact]
    public void A_selection_the_hidden_conversation_did_not_take_is_a_failure_heard_from_behind()
    {
        var source = Source();
        var hand = Member(source, "private void HandSelectionWhenOpen(bool again = false)");
        var taken = hand.IndexOf("AppMessage.SendTo(open, ConversationTitle, AppMessage.Selection, [selection])", StringComparison.Ordinal);
        var retried = hand.IndexOf("After(300, () => HandSelectionWhenOpen(again: true));", StringComparison.Ordinal);
        var shown = hand.IndexOf("AppMessage.SendTo(open, ConversationTitle, AppMessage.Show, [])", StringComparison.Ordinal);
        Assert.True(taken > 0 && retried > taken && shown > retried, "the hand-over, once more, then the plain show");
        var failures = Regex.Matches(hand, @"SayNotHandedOver\(\);").Select(match => match.Index).ToList();
        Assert.Equal(2, failures.Count);
        Assert.True(failures[0] > shown, "the window brought up, then the failure said");
        Assert.True(failures[1] > hand.IndexOf("if (ConversationProcessRuns)", StringComparison.Ordinal), "a process ended without its window is a failure said");

        var said = Member(source, "private void SayNotHandedOver()");
        var sound = said.IndexOf("EventDoor.Raise(EventKind.Failed);", StringComparison.Ordinal);
        var words = said.IndexOf($"EventDoor.SayOrNotify(EventKind.Failed, this, {nameof(Conversation)}.{nameof(Conversation.NotStarted)});", StringComparison.Ordinal);
        Assert.True(sound > 0 && words > sound, "the failure's sound, then the fixed sentence through the door");
        Assert.DoesNotContain("selection", said, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// HE-2.10: one selection waits for a conversation started hidden. A later press while it waits replaces it and hands
    /// nothing itself, so that the field gets one text, selected whole, and an Enter never sends two.
    /// </summary>
    [Fact]
    public void A_later_press_replaces_the_selection_that_waits_and_hands_nothing_itself()
    {
        var source = Source();
        var open = Member(source, "private void OpenConversation(string? message, StartAnyway? yes = null, bool? shownBefore = null, bool selected = false)");
        var waits = open.IndexOf("if (_pendingSelection is not null)", StringComparison.Ordinal);
        Assert.True(waits > 0 && waits < open.IndexOf("FindConversation()", StringComparison.Ordinal), "the waiting selection is asked about before any hand-over");
        var branch = open[waits..];
        branch = branch[..branch.IndexOf("return;", StringComparison.Ordinal)];
        Assert.Contains("_pendingSelection = message;", branch, StringComparison.Ordinal);
        Assert.DoesNotContain("AppMessage.", branch, StringComparison.Ordinal);
        Assert.Contains("_pendingSelection = message;", open[open.IndexOf("StartConversation(folder", StringComparison.Ordinal)..], StringComparison.Ordinal);

        var hand = Member(source, "private void HandSelectionWhenOpen(bool again = false)");
        Assert.Contains("_pendingSelection is not { } selection", hand, StringComparison.Ordinal);
    }
}

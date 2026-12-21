using System.Windows.Forms.Automation;

namespace AxKit.Forms;

/// <summary>
/// One UI Automation notification on a control (AX-7.1): NVDA speaks it without a focus change. "Most recent" cancels
/// what is queued, for the result of the user's own key; "all" queues behind it, for status. False when the control has
/// no handle yet, so that the caller can fall back to a selection. Internal, and called by the door alone
/// (<see cref="EventDoor"/>, docs/axKit/events.md section 10): words reach NVDA only as the words of an
/// event; the apps cannot name it, and <c>EventDoorTests</c> holds the shared pieces to it.
/// </summary>
internal static class Announcer
{
    /// <summary>Every notification raised, with whether it interrupts: the automation channel's record of what was said (docs/axKit/automation.md).</summary>
    public static event Action<string, bool>? Raised;

    public static bool Raise(Control source, string text, bool interrupt)
    {
        if (!source.IsHandleCreated)
        {
            return false;
        }

        Raised?.Invoke(text, interrupt);
        var processing = interrupt ? AutomationNotificationProcessing.MostRecent : AutomationNotificationProcessing.All;
        return source.AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.ActionCompleted, processing, text);
    }

    /// <summary>What the record of what was said puts before words that were not spoken (<see cref="NotSpoken"/>).</summary>
    public const string NotSpokenMark = "Not spoken: ";

    /// <summary>
    /// Words the window did not speak because the user turned them off (a refusal's, Options, Say why a command is
    /// refused; docs/axKit/SPEC.md AX-7.3c): no notification, and the record of what was said (<see cref="Raised"/>) gets
    /// them after <see cref="NotSpokenMark"/>, so that a tool's answer and a window script still have the reason and
    /// can tell that the user did not hear it.
    /// </summary>
    public static void NotSpoken(string text, bool interrupt) => Raised?.Invoke(NotSpokenMark + text, interrupt);

    /// <summary>What the record of what was said puts before words a hotkey window that is not in front gave as a Windows notification (<see cref="Notified"/>).</summary>
    public const string NotifiedMark = "Notified: ";

    /// <summary>
    /// Words of a hotkey window that is not in front, which NVDA would not speak as a notification of the window's and
    /// which go to a Windows notification instead (<see cref="BackgroundNotice"/>; docs/axKit/SPEC.md AX-7.3e): the record
    /// of what was said (<see cref="Raised"/>) gets them after <see cref="NotifiedMark"/>, also where nothing could be
    /// shown (a window script's run on its own desktop), so that a script and axKit Tools have the words and can tell
    /// how they reached the user. No UI Automation notification.
    /// </summary>
    public static void Notified(string text) => Raised?.Invoke(NotifiedMark + text, true);
}

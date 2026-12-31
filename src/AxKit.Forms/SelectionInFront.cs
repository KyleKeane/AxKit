using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The text in hand of the program in front, the one take of every app that starts from it (the launch sequence,
/// <see cref="LaunchSelection"/>: axOpen's search, axClipboard's search, axHelp's conversation, axList's Add a task and
/// axTemplate's three keys; the maintainer, 2026-12-21: "Yes, the selection"), read through <see cref="FocusedText.InHand"/>:
/// UI Automation alone, no key sent, nothing selected, the clipboard never touched (SR-104), with the same refusals for
/// every app: nothing from a console, from a window of axKit's whose app is sensitive or cannot be told, from a field
/// that says it is a password or one that gives no text; and only from the window judged: the focused element is read
/// only when it is in that window (<see cref="FocusedText.InWindow"/>), so that a focus anywhere else gives nothing. The selection alone, or for axTemplate's Replace at once and
/// New template the word at the caret when nothing is selected (<see cref="TextInHand.Taking"/>). The read is given up
/// after <see cref="ReadMs"/> for a start (axOpen, axClipboard, axHelp, axList); axTemplate's keys wait for it with no bound
/// of axKit's (<see cref="InHand"/>'s <c>waitMs</c>). Never logs the text.
/// </summary>
public static class SelectionInFront
{
    /// <summary>How long the read may take before nothing is taken, in milliseconds: a program that does not answer must not hold the start.</summary>
    public const int ReadMs = 1500;

    /// <summary>
    /// The selection of <paramref name="window"/>, the program in front, whole as it was read; null when nothing is
    /// selected or nothing may be taken. Reads on a thread of the pool (UI Automation's client wants one without a window).
    /// </summary>
    public static string? Of(nint window) => InHand(window, TextInHand.Taking.SelectionAlone)?.Text;

    /// <summary>
    /// The text in hand of <paramref name="window"/> as <paramref name="taking"/> says, whole as it was read, with its
    /// place in its field (<see cref="FocusedText.Place"/>, for axTemplate's paste over it); null when nothing is in hand,
    /// nothing may be taken, or the focused element is not in <paramref name="window"/>. The read is given up after <paramref name="waitMs"/>, <see cref="ReadMs"/> for a start;
    /// axTemplate's keys pass <see cref="Timeout.Infinite"/>, UI Automation's own client timeouts their only bound, as
    /// they had before the take was shared (docs/axTemplate/SPEC.md TP-4.9). The log says whether a text was taken and how
    /// long the read took, never the text.
    /// </summary>
    public static (string Text, FocusedText.Place Where)? InHand(nint window, TextInHand.Taking taking, int waitMs = ReadMs)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (window == 0 || WindowInFront.LineBreaksOf(window) == LineBreaks.EachLineRuns || SensitiveOrUntold(window))
        {
            Log.Info(TextInHand.TakeLine(taken: false, clock.ElapsedMilliseconds));
            return null;
        }

        (string Text, FocusedText.Place Where)? text;
        try
        {
            // Security rule SR-104: The keys that take the text in hand.
            var read = Task.Run(() => FocusedText.InHand(window, taking));
            text = read.Wait(waitMs) && read.Result is { Text.Length: > 0 } taken ? taken : null;
        }
        catch (Exception ex)
        {
            // Every failure of the read, whatever UI Automation threw, is no selection: the app opens empty. The kind alone is logged.
            Log.Info("The selection could not be read: " + (ex is AggregateException { InnerException: { } inner } ? inner : ex).GetType().Name);
            text = null;
        }

        Log.Info(TextInHand.TakeLine(text is not null, clock.ElapsedMilliseconds));
        return text;
    }

    // Security rule SR-104: The keys that take the text in hand.
    private static bool SensitiveOrUntold(nint window) =>
        WindowOwner.InPicture(window, allOnView: false).Front is { } front && SensitiveWindow.AppOf(front) is var (sensitive, told) && (sensitive is not null || !told);
}

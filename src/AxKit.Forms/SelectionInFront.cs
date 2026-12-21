using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The text selected in the program in front, for an app that starts from it (axTask's Add a task, the maintainer,
/// 2026-12-21: "Yes, the selection"): the one take of axTemplate's launcher (<see cref="FocusedText.InHand"/>, UI
/// Automation alone, no key sent, nothing selected, the clipboard never touched, SR-104) with the same refusals: nothing
/// from a console, from a window of axKit's whose app is sensitive or cannot be told, from a field that says it is a
/// password or one that gives no text. The selection alone, never the word at the caret. Never logs the text.
/// </summary>
public static class SelectionInFront
{
    /// <summary>How long the read may take before nothing is taken, in milliseconds: a program that does not answer must not hold the start.</summary>
    public const int ReadMs = 1500;

    /// <summary>
    /// The selection of <paramref name="window"/>, the program in front, whole as it was read; null when nothing is
    /// selected or nothing may be taken. Reads on a thread of the pool (UI Automation's client wants one without a window).
    /// </summary>
    public static string? Of(nint window)
    {
        if (window == 0 || WindowInFront.LineBreaksOf(window) == LineBreaks.EachLineRuns || SensitiveOrUntold(window))
        {
            Log.Info(TextInHand.TakeLine(taken: false, 0));
            return null;
        }

        var clock = System.Diagnostics.Stopwatch.StartNew();
        string? text;
        try
        {
            var read = Task.Run(() => FocusedText.InHand(TextInHand.Taking.SelectionAlone));
            text = read.Wait(ReadMs) && read.Result is { Text.Length: > 0 } taken ? taken.Text : null;
        }
        catch (Exception ex)
        {
            // Every failure of the read, whatever UI Automation threw, is no selection: the form opens empty. The kind alone is logged.
            Log.Info("The selection could not be read: " + (ex is AggregateException { InnerException: { } inner } ? inner : ex).GetType().Name);
            text = null;
        }

        Log.Info(TextInHand.TakeLine(text is not null, clock.ElapsedMilliseconds));
        return text;
    }

    // Security rule SR-104: The keys that take the text in hand, axTemplate's three and axTask's Add a task, send no key and take nothing from a password field or a sensitive app's window.
    private static bool SensitiveOrUntold(nint window) =>
        WindowOwner.InPicture(window, allOnView: false).Front is { } front && SensitiveWindow.AppOf(front) is var (sensitive, told) && (sensitive is not null || !told);
}

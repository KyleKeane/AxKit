using System.Globalization;
using System.Text.Json;

namespace AxAutomate.Core;

/// <summary>
/// What a step <c>held &lt;ms&gt; &lt;repeats&gt; &lt;key&gt; [&lt;press&gt; ...]</c> asks (docs/axKit/automation.md
/// section 2, "held"): one key held down, its key-downs <c>ms</c> apart, the first the press and <c>repeats</c> more the
/// repeats a held key makes, then the presses written after the key, each a tap while the key is still down, and one
/// pace later the key let go. The key is one key with no modifier, as a held key repeats alone; a press while it is down
/// may have its own. With the word <c>resent</c> first (<see cref="Resent"/>), the key is held as NVDA passes it on in
/// a text: every key-down without the repeat's mark, and a key-up <see cref="ResentUpMs"/> after each.
/// </summary>
public sealed record HeldPlan(int Pace, int Repeats, string Key, IReadOnlyList<string> While, bool Resent = false)
{
    /// <summary>The word before the pace that asks for the key as NVDA passes it on (<see cref="Resent"/>).</summary>
    public const string ResentWord = "resent";

    /// <summary>
    /// How long after each key-down its key-up comes when the key is <see cref="Resent"/>: the middle of what was
    /// measured of NVDA in a text (src/AxKit.Forms/notes/gotchas.md, 2026-12-22: each key-up 2 to 17 ms after its
    /// key-down, the middle 4 to 8 ms, and the next key-down 19 to 51 ms after the one before), so that each key-up
    /// comes before the next key-down, and before a press while the key is down (Escape came 0.7 ms after an Enter
    /// key-up there). The first key-down's key-up included: an order not measured where the first key-down goes to a
    /// list (NVDA has no script of its own there, so its first key-up most likely follows its first key-down sent on in
    /// a text); the step reproduces the symptom by this one order.
    /// </summary>
    public const int ResentUpMs = 8;

    /// <summary>When the key-up after the <paramref name="index"/>th key-down goes (from 0), for a <see cref="Resent"/> key; null for a key held as a keyboard holds it, whose one key-up is <see cref="UpAt"/>.</summary>
    public long? ResentUpAt(int index) => Resent ? DownAt(index) + ResentUpMs : null;

    /// <summary>The longest pace: a held key repeats every 30 ms or so, and a second between two key-downs is no repeat a keyboard makes.</summary>
    public const int MaxPace = 1000;

    /// <summary>The most repeats one step makes: a key held for some seconds.</summary>
    public const int MaxRepeats = 100;

    /// <summary>How many key-downs the key makes: the press and its repeats.</summary>
    public int Downs => Repeats + 1;

    /// <summary>When the <paramref name="index"/>th key-down goes (from 0), in milliseconds after the first.</summary>
    public long DownAt(int index) => (long)index * Pace;

    /// <summary>When the <paramref name="index"/>th press while the key is down goes (from 0), one pace after the key-down or press before it.</summary>
    public long PressAt(int index) => (long)(Downs + index) * Pace;

    /// <summary>When the key is let go: one pace after the last key-down or press.</summary>
    public long UpAt => (long)(Downs + While.Count) * Pace;

    /// <summary>The plan of a step's words after <c>held</c>, or null when they are not one (<see cref="ScriptLines.BadNumber"/> says so before a run).</summary>
    public static HeldPlan? Parse(string rest)
    {
        var words = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var resent = words.Length > 0 && words[0] == ResentWord;
        if (resent)
        {
            words = words[1..];
        }

        if (words.Length < 3
            || !int.TryParse(words[0], NumberStyles.None, CultureInfo.InvariantCulture, out var pace) || pace is < 1 or > MaxPace
            || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var repeats) || repeats > MaxRepeats
            || words[2].Contains('+') || AxKit.Core.KeyChord.Code(words[2]) is null
            // Each press while the key is down a chord of the one vocabulary, so that a misspelt one is refused before a run.
            || words[3..].Any(press => AxKit.Core.KeyChord.Parse(press) is null)
            // A resent key's key-up comes before the next key-down.
            || resent && pace <= ResentUpMs)
        {
            return null;
        }

        var plan = new HeldPlan(pace, repeats, words[2].ToLowerInvariant(), words[3..], resent);
        // The longest one step may hold a key: on the user's desktop a key held is the one thing a stopped runner can leave behind.
        return plan.UpAt > MaxLengthMs ? null : plan;
    }

    /// <summary>The longest one step holds its key, from its first key-down to its key-up: five seconds.</summary>
    public const int MaxLengthMs = 5000;
}

/// <summary>
/// Whether the keys a step sent reached the window (docs/axKit/automation.md section 3, "A key that did not arrive"),
/// pure: the NVDA tier asks the window's channel for the number of key-downs its message loop has taken
/// (<c>keydowns</c>) before a key step's first press, and again when a later step fails or the script fails after its
/// steps; when the window took fewer than the step sent, the failure's detail gains one sentence. A fact added to a
/// failure, never a failure of its own: a key may rightly pass the window's loop by (a Windows dialog, the shell's menu,
/// a key NVDA keeps for itself).
/// </summary>
public static class KeysTaken
{
    /// <summary>The channel's request: the count of key-downs the window's own loop has taken, never which keys.</summary>
    public const string Request = "keydowns";

    /// <summary>The count in the channel's answer to <see cref="Request"/>, <c>{"taken":17}</c>; null for any other answer (an error, a window from before the request).</summary>
    public static int? Count(string answer)
    {
        try
        {
            using var document = JsonDocument.Parse(answer);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object && root.TryGetProperty("taken", out var taken) && taken.TryGetInt32(out var count) ? count : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The sentence for a step on line <paramref name="line"/> that sent <paramref name="sent"/> keys, of which the
    /// window's loop took <paramref name="taken"/> key-downs since: "The window took none of the 1 key sent by line
    /// 132.", "The window took 2 of the 3 keys sent by line 40."; null when every key arrived, when none was sent, and
    /// when the count went back (a window begun again).
    /// </summary>
    public static string? Sentence(int sent, int taken, int line)
    {
        if (sent <= 0 || taken < 0 || taken >= sent)
        {
            return null;
        }

        var keys = AxKit.Core.MenuText.Count(sent, "key");
        return $"The window took {(taken == 0 ? "none" : taken.ToString(CultureInfo.InvariantCulture))} of the {keys} sent by line {line.ToString(CultureInfo.InvariantCulture)}.";
    }
}

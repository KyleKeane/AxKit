using System.Globalization;
using System.Text.Json;

namespace AxAutomate.Core;

/// <summary>
/// What a step <c>held &lt;ms&gt; &lt;repeats&gt; &lt;key&gt; [&lt;press&gt; ...]</c> asks (docs/axKit/automation.md
/// section 2, "held"): one key held down, its key-downs <c>ms</c> apart, the first the press and <c>repeats</c> more the
/// repeats a held key makes, then the presses written after the key, each a tap while the key is still down, and one
/// pace later the key let go. The key is one key with no modifier, as a held key repeats alone; a press while it is down
/// may have its own.
/// </summary>
public sealed record HeldPlan(int Pace, int Repeats, string Key, IReadOnlyList<string> While)
{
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
        if (words.Length < 3
            || !int.TryParse(words[0], NumberStyles.None, CultureInfo.InvariantCulture, out var pace) || pace is < 1 or > MaxPace
            || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var repeats) || repeats > MaxRepeats
            || words[2].Contains('+') || AxKit.Core.KeyChord.Code(words[2]) is null
            // Each press while the key is down a chord of the one vocabulary, so that a misspelt one is refused before a run.
            || words[3..].Any(press => AxKit.Core.KeyChord.Parse(press) is null))
        {
            return null;
        }

        var plan = new HeldPlan(pace, repeats, words[2].ToLowerInvariant(), words[3..]);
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

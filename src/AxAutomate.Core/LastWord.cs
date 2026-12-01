using System.Text.Json;

namespace AxAutomate.Core;

/// <summary>
/// The rule of <c>expect last</c> (docs/axKit/SPEC.md AX-7.14; the maintainer's report of 2026-11-30, a burst of arrows
/// in a question that ended on the answer before the one landed on), pure: the window's channel answers <c>last</c>
/// with its last word (<c>word</c>: the row a list sent its focus for again, or its last announcement, whichever came
/// later), when it came (<c>at</c>, ms of the window's clock), when its last key was posted (<c>keyAt</c>) and the row
/// its list rests on (<c>selected</c>). The check holds when the word came after the last key and names that row whole
/// (<see cref="Names"/>). It checks axKit's own resend, not what NVDA heard: that hearing stays owed. Tested in
/// <c>LastWordTests</c>.
/// </summary>
public static class LastWord
{
    public static bool Rests(string answer)
    {
        try
        {
            using var document = JsonDocument.Parse(answer);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var word = Text(root, "word");
            var selected = Text(root, "selected");
            return word.Length > 0 && selected.Length > 0
                && Number(root, "at") >= Number(root, "keyAt")
                && Names(word, selected);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Whether the word names the row, whole: the row itself, or the row with what a hotkey window adds after a comma
    /// ("Notepad, 3 of 5"). Never a part of it either way (the third look at K3, L3): "Yes" said while the list rests on
    /// "Yes, and don't ask again" is the answer before, not the one landed on.
    /// </summary>
    private static bool Names(string word, string selected) =>
        word == selected || word.StartsWith(selected + ", ", StringComparison.Ordinal);

    private static string Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;

    private static long Number(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt64() : -1;
}

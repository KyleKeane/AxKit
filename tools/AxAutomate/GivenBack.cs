using System.Text.Json;

namespace AxAutomate.Core;

/// <summary>
/// What a window gave back to the stand-in of Claude Code's stream with its answer to a question of a tool call
/// (docs/axKit/automation.md, "The stand-in of the stream"; tools/AxAutomate/StreamStandIn.cs), judged against what the
/// question carried, pure: whether the answer's permission updates are Claude Code's own suggestions unchanged, and
/// whether the call's input came back as it was asked. In fixed words, for the stand-in's log, which holds kinds and
/// numbers and never a value: a script finds them there (<c>run findstr</c>), so that what the lasting yes sends back is
/// held by a window check as well as by the unit tests of the answer's JSON (axChatCloud's script 111). Tested in
/// <c>GivenBackTests</c>.
/// </summary>
public static class GivenBack
{
    /// <summary>The permission updates given back are the question's suggestions, member for member and in their order.</summary>
    public const string Unchanged = "the updates are Claude Code's suggestions unchanged";

    /// <summary>Permission updates were given back that are not the question's suggestions (some changed, added or left out, or none was suggested).</summary>
    public const string Changed = "the updates are not Claude Code's suggestions as asked";

    /// <summary>The answer's input is the call's input as it was asked.</summary>
    public const string InputAsAsked = "the input as asked";

    /// <summary>The answer's input differs from the call's input as it was asked.</summary>
    public const string InputChanged = "the input changed";

    /// <summary>
    /// The words for an answer: <see cref="Unchanged"/> or <see cref="Changed"/> when it gave permission updates back,
    /// then <see cref="InputAsAsked"/> or <see cref="InputChanged"/> when it gave an input back, joined by a comma; null
    /// when it gave neither (a no, or a yes with nothing more). <paramref name="suggestions"/> and
    /// <paramref name="input"/> are what the question carried (null when it carried none), <paramref name="answer"/>
    /// the answer's own object (the control response's inner <c>response</c>).
    /// </summary>
    public static string? Words(JsonElement? suggestions, JsonElement? input, JsonElement answer)
    {
        if (answer.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var words = new List<string>();
        if (answer.TryGetProperty("updatedPermissions", out var updates) && updates.ValueKind == JsonValueKind.Array && updates.GetArrayLength() > 0)
        {
            words.Add(suggestions is { } asked && JsonElement.DeepEquals(asked, updates) ? Unchanged : Changed);
        }

        if (answer.TryGetProperty("updatedInput", out var given))
        {
            words.Add(input is { } call && JsonElement.DeepEquals(call, given) ? InputAsAsked : InputChanged);
        }

        return words.Count == 0 ? null : string.Join(", ", words);
    }
}

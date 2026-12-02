using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxTask.Core;

/// <summary>
/// What the actions of a list share with the action keys they grew from (RP-8, SPEC.md TK-7a): a set of fields
/// applied to an item and said, and the rule that keeps an open off a folder that is not on this computer.
/// </summary>
public static class ActionKeys
{
    /// <summary>The item with the fields set (RP-8.1): a field the item lacks is added at the end, with the value's type.</summary>
    public static ItemDocument ApplySet(ItemDocument item, IReadOnlyDictionary<string, JsonNode?> set)
    {
        foreach (var (title, value) in set)
        {
            var index = item.IndexOf(title);
            if (index < 0)
            {
                item = item.WithField(-1, title, TypeFor(value), []);
                index = item.IndexOf(title);
            }

            item = item.WithValue(index, value);
        }

        return item;
    }

    /// <summary>"Kind: Bug", "Done: done", several joined with commas.</summary>
    public static string SpokenSet(IReadOnlyDictionary<string, JsonNode?> set) =>
        string.Join(", ", set.Select(pair => $"{pair.Key}: {SpokenValue(pair.Value)}"));

    private static string TypeFor(JsonNode? value) => value switch
    {
        JsonValue v when v.TryGetValue<bool>(out _) => FieldTypes.Check,
        JsonValue v when v.GetValueKind() == JsonValueKind.Number => FieldTypes.Number,
        _ => FieldTypes.Text,
    };

    private static string SpokenValue(JsonNode? value) => value switch
    {
        JsonValue v when v.TryGetValue<bool>(out var flag) => flag ? "done" : "not done",
        null => "empty",
        _ => value.ToJsonString().Trim('"'),
    };

    /// <summary>
    /// Why an open action must not start the app <paramref name="verb"/> on <paramref name="path"/>; null when it may.
    /// axClaude and axTerminal start a program there (Claude Code, a shell), and a list.json may come from a list the
    /// user did not write (a shared or synced folder, a cloned repository), so a folder off this computer, a share or a
    /// mapped drive, is refused as S-5 refuses links there; the AI tools start the two only after the user's yes in a window (McpTools.AsksFirst), the
    /// user's own key may, on this computer (the user's decision of 2026-11-09). Asking the drive's kind touches no network.
    /// </summary>
    public static string? OpenRefusal(string verb, string path) =>
        verb is Dispatch.AxClaude or Dispatch.AxTerminal && !LocalPaths.IsLocal(path)
            ? $"Not started: {Dispatch.Of(verb).Name} would run in a folder that is not on a drive of this computer"
            : null;
}

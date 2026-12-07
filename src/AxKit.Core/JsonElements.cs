using System.Text.Json;

namespace AxKit.Core;

/// <summary>
/// What the readers of a parsed element ask of it (GitHub's answers, the reports' envelope, the automation channel's
/// requests, Claude Code's stream), written once, so that no copy of it throws on an element that is no object.
/// </summary>
public static class JsonElements
{
    /// <summary>The string property of an object, or null when the element is no object, has no such property or it is not a string.</summary>
    public static string? GetString(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
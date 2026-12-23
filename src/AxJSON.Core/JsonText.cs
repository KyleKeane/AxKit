namespace AxJSON.Core;

/// <summary>
/// The small rules of a JSON text that the formatter, the offers and the moves share, written once: the text's own
/// line ending, the indentation of a line, a separator without a comment, the child of a container that holds the
/// caret, and the sentence of a document that is not JSON.
/// </summary>
internal static class JsonText
{
    /// <summary>The text's own line ending; Windows' for a text with no line break at all, since the edit control holds those (such a text would otherwise get bare line feeds).</summary>
    internal static string NewLine(string text) => text.Contains('\n') && !text.Contains("\r\n", StringComparison.Ordinal) ? "\n" : "\r\n";

    /// <summary>The white space a line starts with, for the line that holds a position.</summary>
    internal static string IndentOf(string text, int position)
    {
        var start = position == 0 ? 0 : text.LastIndexOf('\n', position - 1) + 1;
        var end = start;
        while (end < text.Length && text[end] is ' ' or '\t')
        {
            end++;
        }

        return text[start..end];
    }

    /// <summary>A separator of nothing but white space and at most its comma: no comment in it.</summary>
    internal static bool Plain(string between) => between.Trim() is "" or ",";

    /// <summary>The last child of a container that holds the caret, a member's key counting as the member and the place just after a value's last character as that value; null for none.</summary>
    internal static JsonNode? ChildAt(JsonNode container, int caret) =>
        container.Children.LastOrDefault(child => caret >= child.KeyStart && caret <= child.End);

    /// <summary>The sentence of a document the parser found a problem in, with the problem's line (<see cref="JsonWords.NotValid"/>).</summary>
    internal static string NotValid(string text, JsonProblem problem) => JsonWords.NotValid(JsonOutline.Line(text, problem.Start), problem.Message);
}

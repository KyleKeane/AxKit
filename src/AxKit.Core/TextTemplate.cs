namespace AxKit.Core;

/// <summary>What a template makes at the caret: the text that goes in, and where in it the caret lands (an offset into <paramref name="Text"/>).</summary>
public sealed record TemplateText(string Text, int Caret);

/// <summary>
/// A template of an editor (docs/axDown/SPEC.md AD-13, 2026-11-23; the maintainer: "the simple template injection
/// with cursor placement ... please build the simeple framework and then we can extend it later"): plain text put in
/// at the caret, in the place of the selection, with three marks of its own and nothing else to learn:
/// <list type="bullet">
/// <item><c>{caret}</c>: where the caret lands. The first one counts; without one the caret lands after the text.</item>
/// <item><c>{selection}</c>: the text that was selected when the template was chosen, empty when nothing was. A
/// link's template is <c>[{selection}]({caret})</c>: the selected words become the link's text and the caret
/// waits where the address goes.</item>
/// <item><c>{clipboard}</c>: the clipboard's text at that moment, empty when it holds none.</item>
/// </list>
/// Every other character is the template's own, braces included. What comes in through a mark is put in as it is
/// and never read for marks itself: a selection that holds "{caret}" stays those seven characters. Line endings
/// become the edit control's, CR LF. Placeholders to fill and to find with a key, and a form behind a template,
/// are not here: paused at the maintainer's word.
/// </summary>
public static class TextTemplate
{
    public const string CaretMark = "{caret}";
    public const string SelectionMark = "{selection}";
    public const string ClipboardMark = "{clipboard}";

    /// <summary>The template's text with its marks filled, and the caret's place in it.</summary>
    public static TemplateText Expand(string template, string selection, string clipboard)
    {
        var text = new System.Text.StringBuilder();
        var caret = -1;
        var at = 0;
        var source = Lines(template);
        while (at < source.Length)
        {
            if (source[at] == '{')
            {
                if (Starts(source, at, CaretMark))
                {
                    // The first mark is the caret's place; a second one is dropped, never left in the text.
                    caret = caret < 0 ? text.Length : caret;
                    at += CaretMark.Length;
                    continue;
                }

                if (Starts(source, at, SelectionMark))
                {
                    text.Append(Lines(selection));
                    at += SelectionMark.Length;
                    continue;
                }

                if (Starts(source, at, ClipboardMark))
                {
                    text.Append(Lines(clipboard));
                    at += ClipboardMark.Length;
                    continue;
                }
            }

            text.Append(source[at]);
            at++;
        }

        return new TemplateText(text.ToString(), caret < 0 ? text.Length : caret);
    }

    /// <summary>Whether a filled template holds more than one line.</summary>
    public static bool HasLines(TemplateText made) => made.Text.AsSpan().IndexOfAny('\r', '\n') >= 0;

    /// <summary>
    /// A filled template made one line, for a field that holds one (docs/axTemplate/SPEC.md TP-4.8; the maintainer's
    /// question of 2026-11-24): each line break, with the spaces and tabs around it, becomes one space, and the breaks
    /// at the start and the end go; the caret stays before the same character, or at the space a break became.
    /// </summary>
    public static TemplateText OneLine(TemplateText made)
    {
        var source = made.Text;
        var text = new System.Text.StringBuilder(source.Length);
        var caret = -1;
        var at = 0;
        while (at < source.Length)
        {
            if (at == made.Caret)
            {
                caret = text.Length;
            }

            if (source[at] is not ('\r' or '\n'))
            {
                text.Append(source[at]);
                at++;
                continue;
            }

            // The break and the blanks on both sides of it, one space in their place unless at an end.
            while (text.Length > 0 && text[^1] is ' ' or '\t')
            {
                text.Length--;
            }

            // A caret among the blanks just taken away stays where they were.
            caret = Math.Min(caret, text.Length);
            var end = at;
            while (end < source.Length && source[end] is '\r' or '\n' or ' ' or '\t')
            {
                end++;
            }

            if (caret < 0 && made.Caret > at && made.Caret <= end)
            {
                caret = text.Length + (text.Length > 0 && end < source.Length ? 1 : 0);
            }

            if (text.Length > 0 && end < source.Length)
            {
                text.Append(' ');
            }

            at = end;
        }

        var result = text.ToString();
        return new TemplateText(result, Math.Min(caret < 0 ? result.Length : caret, result.Length));
    }

    /// <summary>
    /// A field's whole text with <paramref name="made"/> in the place of its selection (<paramref name="start"/>,
    /// <paramref name="length"/>), as typing it there would leave it: what a question shows a field would hold. A
    /// selection past the text's end is taken as its end.
    /// </summary>
    public static string Into(string text, int start, int length, string made)
    {
        var from = Math.Clamp(start, 0, text.Length);
        var to = Math.Clamp(from + Math.Max(length, 0), from, text.Length);
        return string.Concat(text.AsSpan(0, from), made, text.AsSpan(to));
    }

    /// <summary>The name a template file gives its menu item: the file's name without its extension.</summary>
    public static string NameOf(string path) => Path.GetFileNameWithoutExtension(path);

    private static bool Starts(string text, int at, string mark) => string.CompareOrdinal(text, at, mark, 0, mark.Length) == 0;

    /// <summary>Every line ending as the edit control has it.</summary>
    private static string Lines(string text) => text.ReplaceLineEndings("\r\n");
}

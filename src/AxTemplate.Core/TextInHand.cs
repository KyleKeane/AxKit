using System.Globalization;

namespace AxTemplate.Core;

/// <summary>
/// The text in hand (SPEC.md TP-4.9): what the launcher's keys beside its own take from the program in front, the
/// selection there, or with nothing selected the word the caret is in or directly after. <see cref="Text"/> is the
/// text without the blanks at its ends, which are no part of it; they are kept apart (<see cref="Lead"/>,
/// <see cref="Trail"/>) and stand around what is put in its place, so that a selection that took a space with the
/// word (a double click in Word) keeps that space. Pure; tested in <c>TextInHandTests</c>.
/// </summary>
public sealed record TextInHand(string Text, string Lead, string Trail)
{
    /// <summary>What Search with the text and New template from the text say when nothing was taken (TP-4.9; a first draft for the maintainer's ear).</summary>
    public const string NothingTaken = "No text taken: select it first";

    /// <summary>How far the word at the caret is looked for on each side, in characters: a longer run of letters is no word a template is named by.</summary>
    public const int WordReach = 64;

    /// <summary>The text in hand of <paramref name="taken"/>, what the program gave; null when it holds nothing but blanks.</summary>
    public static TextInHand? From(string? taken)
    {
        if (string.IsNullOrWhiteSpace(taken))
        {
            return null;
        }

        var text = taken.Trim();
        var start = taken.IndexOf(text, StringComparison.Ordinal);
        return new TextInHand(text, taken[..start], taken[(start + text.Length)..]);
    }

    /// <summary>Whether the text holds more than one line: it is then the template's <c>{selection}</c> and what is replaced, never the search field's text nor a name to match.</summary>
    public bool HasLines => Text.AsSpan().IndexOfAny('\r', '\n') >= 0;

    /// <summary>The text as it was taken, blanks at its ends and all: what its place must read back as before it is pasted over (TP-4.10).</summary>
    public string Whole => Lead + Text + Trail;

    /// <summary>What the launcher's search field is given (TP-4.9): the text of one line; empty for several lines.</summary>
    public string FieldText => HasLines ? string.Empty : Text;

    /// <summary>A template's text as it is put in in the text's place: the blanks that stood around the text in hand around it, so that the replacement keeps them.</summary>
    public string Around(string template) => Lead + template + Trail;

    /// <summary>
    /// The word at the caret (TP-4.9): <paramref name="before"/> is the field's text up to the caret, as far as it
    /// was read back, <paramref name="after"/> from the caret on. The word the caret is in, or with the caret right
    /// after a word and no word under it, that word; how many characters it reaches back and forward from the caret.
    /// (0, 0) when the caret touches no word. A word is letters, digits and the marks joined to them, with the
    /// underscore, and a hyphen or an apostrophe between two of those ("e-mail", "don't").
    /// </summary>
    public static (int Back, int Forward) WordAt(string before, string after)
    {
        var back = 0;
        while (back < before.Length && Joins(before, before.Length - 1 - back, after, backward: true))
        {
            back++;
        }

        var forward = 0;
        while (forward < after.Length && Joins(after, forward, before, backward: false))
        {
            forward++;
        }

        // A hyphen or an apostrophe is part of a word only between two of its letters: one at an end is trimmed.
        while (back > 0 && IsJoiner(before[before.Length - back]))
        {
            back--;
        }

        while (forward > 0 && IsJoiner(after[forward - 1]))
        {
            forward--;
        }

        return (back, forward);
    }

    /// <summary>Whether the character at <paramref name="at"/> of <paramref name="text"/> belongs to the word: a word character, or a joiner with a word character on each side.</summary>
    private static bool Joins(string text, int at, string other, bool backward)
    {
        var c = text[at];
        if (IsWordCharacter(c))
        {
            return true;
        }

        if (!IsJoiner(c))
        {
            return false;
        }

        // The characters on either side of the joiner, the other side of the caret counting where the text ends.
        char? previous = at > 0 ? text[at - 1] : backward ? null : other.Length > 0 ? other[^1] : null;
        char? next = at < text.Length - 1 ? text[at + 1] : backward && other.Length > 0 ? other[0] : null;
        return previous is { } p && IsWordCharacter(p) && next is { } n && IsWordCharacter(n);
    }

    private static bool IsJoiner(char c) => c is '-' or '\'' or '’';

    private static bool IsWordCharacter(char c) =>
        char.IsLetterOrDigit(c) || c == '_' || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
}

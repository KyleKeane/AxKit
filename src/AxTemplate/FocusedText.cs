using System.Runtime.InteropServices;
using AxKit.Core;
using AxTemplate.Core;

namespace AxTemplate;

/// <summary>
/// The text of the field that has the focus in another program, through UI Automation, the channel a screen reader
/// reads it by (docs/axTemplate/SPEC.md TP-2.3, TP-D10; the maintainer, 2026-11-23: "insert the full template and
/// then search for each pattern to select it ... or place the caret there by deleting the content that is there").
/// After a paste the template's caret mark is searched for back from the caret, so the nearest one, the one just
/// pasted, and selected; the caller then sends Delete, which leaves the caret in its place. A program that gives no
/// text this way (a terminal, many older programs) is told by <see cref="Readable"/> before the paste, and gets the
/// Left keys instead. Every call runs on a thread of the pool (UI Automation's client wants one without a window
/// of its own, never the UI thread), and every failure is false, logged without the text.
/// </summary>
public static class FocusedText
{
    private const int TextPatternId = 10014;

    /// <summary>UI Automation's <c>UIA_IsPasswordPropertyId</c>.</summary>
    private const int IsPasswordPropertyId = 30019;
    private const int EndpointStart = 0;
    private const int EndpointEnd = 1;

    /// <summary>UI Automation's <c>TextUnit_Character</c>.</summary>
    private const int CharacterUnit = 0;

    /// <summary>Whether the focused field gives its text and its caret: the mark can then be found after the paste.</summary>
    public static bool Readable()
    {
        try
        {
            var text = Pattern();
            return text?.GetSelection()?.Length > 0;
        }
        catch (Exception ex) when (Failed(ex))
        {
            Log.Info("The focused field's text could not be read: " + ex.GetType().Name);
            return false;
        }
    }

    /// <summary>
    /// The text selected in the focused field, read without a key (TP-4.2; the maintainer, 2026-11-23: "{selection}
    /// is not working as expected"): empty when nothing is selected, null when the field gives no text. No copy key
    /// is sent, so a terminal's running command is never stopped by it.
    /// </summary>
    public static string? SelectedText()
    {
        try
        {
            return Pattern()?.GetSelection() is { Length: > 0 } selection ? selection.GetElement(0).GetText(-1) ?? string.Empty : null;
        }
        catch (Exception ex) when (Failed(ex))
        {
            Log.Info("The focused field's selection could not be read: " + ex.GetType().Name);
            return null;
        }
    }

    /// <summary>
    /// Where a text in hand stands in the field it was read from (TP-4.9, TP-4.10): the range of UI Automation that
    /// held it, kept from the reading to the paste and selected only then (<see cref="SelectAndCheck"/>), so that
    /// nothing in the program changes before a template is known.
    /// </summary>
    public sealed class Place
    {
        private readonly IUIAutomationTextRange _range;

        internal Place(object range) => _range = (IUIAutomationTextRange)range;

        internal void Select() => _range.Select();
    }

    /// <summary>
    /// The text in hand of the launcher's three keys (TP-4.9), read through UI Automation alone, no key sent and nothing
    /// selected: the selected text; with an empty selection, for a key that takes it
    /// (<see cref="TextInHand.LooksForWord"/>), the word the caret is in or directly after
    /// (<see cref="TextInHand.WordAt"/> on the text read back and forward from the caret), its range kept as the
    /// <see cref="Place"/>. Empty text when nothing is selected and the key takes the selection alone (the search), when
    /// the caret touches no word, or the word read back is not the one the characters counted reach (a program whose
    /// characters are not the text's). Null when the field gives no text, when it says it is a password (IsPassword,
    /// asked before any text is read), and on any failure: the caller then takes nothing, and the log says no more than
    /// that.
    /// </summary>
    public static (string Text, Place Where)? InHand(TextInHand.Taking taking)
    {
        try
        {
            var automation = (IUIAutomation)new CUIAutomation();
            if (automation.GetFocusedElement() is not { } element || element.GetCurrentPropertyValue(IsPasswordPropertyId) is not false)
            {
                // A password field, or one that does not say it is none: nothing of it is read.
                return null;
            }

            if (element.GetCurrentPattern(TextPatternId) is not IUIAutomationTextPattern text || text.GetSelection() is not { Length: > 0 } selection)
            {
                return null;
            }

            var caret = selection.GetElement(0);
            var selected = caret.GetText(-1) ?? string.Empty;
            if (!TextInHand.LooksForWord(taking, selected))
            {
                // A selection, or none where the key takes the selection alone: no word is read.
                return (selected, new Place(caret.Clone()));
            }

            var before = caret.Clone();
            before.MoveEndpointByUnit(EndpointStart, CharacterUnit, -TextInHand.WordReach);
            var after = caret.Clone();
            after.MoveEndpointByUnit(EndpointEnd, CharacterUnit, TextInHand.WordReach);
            var beforeText = before.GetText(-1) ?? string.Empty;
            var afterText = after.GetText(-1) ?? string.Empty;
            var (back, forward) = TextInHand.WordAt(beforeText, afterText);
            if (back + forward == 0)
            {
                return (string.Empty, new Place(caret));
            }

            var word = caret.Clone();
            word.MoveEndpointByUnit(EndpointStart, CharacterUnit, -back);
            word.MoveEndpointByUnit(EndpointEnd, CharacterUnit, forward);
            var expected = beforeText[^back..] + afterText[..forward];
            if (!string.Equals(word.GetText(-1), expected, StringComparison.Ordinal))
            {
                // TP-7.3: that it did not agree, never the word.
                Log.Info("The word at the caret did not read back as counted; nothing taken");
                return (string.Empty, new Place(caret));
            }

            return (expected, new Place(word));
        }
        catch (Exception ex) when (Failed(ex))
        {
            Log.Info("The focused field's text in hand could not be read: " + ex.GetType().Name);
            return null;
        }
    }

    /// <summary>
    /// The one check before a text in hand is pasted over (TP-4.10, the second look's finding of 2026-12-19): its
    /// <paramref name="place"/> selected, then the focused field's selection read again; true only when that reads
    /// exactly <paramref name="expected"/>, the text as it was taken, blanks and all. False for a field that is gone,
    /// changed or gives no text, and on any failure: the caller then pastes nothing.
    /// </summary>
    public static bool SelectAndCheck(Place place, string expected)
    {
        try
        {
            place.Select();
            return Pattern()?.GetSelection() is { Length: > 0 } selection
                && string.Equals(selection.GetElement(0).GetText(-1), expected, StringComparison.Ordinal);
        }
        catch (Exception ex) when (Failed(ex))
        {
            Log.Info("The text in hand could not be selected again: " + ex.GetType().Name);
            return false;
        }
    }

    /// <summary>
    /// What UI Automation's client throws when a provider fails (the reader's finding F9 of 2026-12-19): a COM error,
    /// and the errors it maps to other types, a timeout (UIA_E_TIMEOUT), an operation the element no longer allows
    /// (UIA_E_INVALIDOPERATION, UIA_E_ELEMENTNOTAVAILABLE), access denied and an argument refused.
    /// </summary>
    private static bool Failed(Exception ex) =>
        ex is COMException or TimeoutException or InvalidOperationException or UnauthorizedAccessException or ArgumentException or InvalidCastException;

    /// <summary>
    /// How many times the mark stands before the caret now, asked before the paste key is sent (TP-D10): a document
    /// may hold <c>{caret}</c> already (a template's own text, open in an editor), and
    /// <see cref="SelectMarkBeforeCaret"/> takes a mark for the pasted one only when there are more than this.
    /// Null when the field gives no text.
    /// </summary>
    public static int? MarksBeforeCaret(string mark)
    {
        try
        {
            return Pattern() is { } text && text.GetSelection() is { Length: > 0 } selection
                ? PasteTarget.MarksIn(BeforeCaret(text, selection).GetText(-1) ?? string.Empty, mark)
                : null;
        }
        catch (Exception ex) when (Failed(ex))
        {
            Log.Info("The caret's mark could not be counted: " + ex.GetType().Name);
            return null;
        }
    }

    /// <summary>
    /// The mark nearest before the caret selected, once the paste has put it there: tried every 50 ms for
    /// <paramref name="maxMs"/>, so that a program that pastes slowly is waited for. A mark counts as the pasted one
    /// only when more of them stand before the caret than <paramref name="marksBefore"/>, the count taken before
    /// the paste: were the nearest mark taken whatever it was, then where the paste came late or not at all, a
    /// <c>{caret}</c> the document held already would be selected and deleted. False when it never came.
    /// </summary>
    public static bool SelectMarkBeforeCaret(string mark, int marksBefore, int maxMs)
    {
        for (var waited = 0; waited <= maxMs; waited += 50)
        {
            try
            {
                if (Pattern() is { } text && text.GetSelection() is { Length: > 0 } selection)
                {
                    var before = BeforeCaret(text, selection);
                    if (before.FindText(mark, true, false) is { } found && PasteTarget.MarksIn(before.GetText(-1) ?? string.Empty, mark) > marksBefore)
                    {
                        found.Select();
                        return true;
                    }
                }
            }
            catch (Exception ex) when (Failed(ex))
            {
                Log.Info("The caret's mark could not be searched for: " + ex.GetType().Name);
                return false;
            }

            Thread.Sleep(50);
        }

        return false;
    }

    /// <summary>The field's text from its start to the caret (the start of the selection).</summary>
    private static IUIAutomationTextRange BeforeCaret(IUIAutomationTextPattern text, IUIAutomationTextRangeArray selection)
    {
        var before = text.DocumentRange.Clone();
        before.MoveEndpointByRange(EndpointEnd, selection.GetElement(0), EndpointStart);
        return before;
    }

    private static IUIAutomationTextPattern? Pattern()
    {
        var automation = (IUIAutomation)new CUIAutomation();
        var element = automation.GetFocusedElement();
        return element?.GetCurrentPattern(TextPatternId) as IUIAutomationTextPattern;
    }

    // The UI Automation client's interfaces, declared in vtable order (UIAutomationClient.h); a method this class
    // never calls holds its slot with no arguments.

    [ComImport]
    [Guid("ff48dba4-60ef-4201-aa87-54103eef594e")]
    private class CUIAutomation
    {
    }

    [ComImport]
    [Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomation
    {
        void CompareElements();

        void CompareRuntimeIds();

        void GetRootElement();

        void ElementFromHandle();

        void ElementFromPoint();

        IUIAutomationElement GetFocusedElement();
    }

    [ComImport]
    [Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomationElement
    {
        void SetFocus();

        void GetRuntimeId();

        void FindFirst();

        void FindAll();

        void FindFirstBuildCache();

        void FindAllBuildCache();

        void BuildUpdatedCache();

        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCurrentPropertyValue(int propertyId);

        void GetCurrentPropertyValueEx();

        void GetCachedPropertyValue();

        void GetCachedPropertyValueEx();

        void GetCurrentPatternAs();

        void GetCachedPatternAs();

        [return: MarshalAs(UnmanagedType.IUnknown)]
        object? GetCurrentPattern(int patternId);
    }

    [ComImport]
    [Guid("32eba289-3583-42c9-9c59-3b6d9a1e9b6a")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomationTextPattern
    {
        void RangeFromPoint();

        void RangeFromChild();

        IUIAutomationTextRangeArray? GetSelection();

        void GetVisibleRanges();

        IUIAutomationTextRange DocumentRange { get; }
    }

    [ComImport]
    [Guid("ce4ae76a-e717-4c98-81ea-47371d028eb6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomationTextRangeArray
    {
        int Length { get; }

        IUIAutomationTextRange GetElement(int index);
    }

    [ComImport]
    [Guid("a543cc6a-f4ae-494b-8239-c814481187a8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomationTextRange
    {
        IUIAutomationTextRange Clone();

        void Compare();

        void CompareEndpoints();

        void ExpandToEnclosingUnit();

        void FindAttribute();

        IUIAutomationTextRange? FindText([MarshalAs(UnmanagedType.BStr)] string text, [MarshalAs(UnmanagedType.Bool)] bool backward, [MarshalAs(UnmanagedType.Bool)] bool ignoreCase);

        void GetAttributeValue();

        void GetBoundingRectangles();

        void GetEnclosingElement();

        [return: MarshalAs(UnmanagedType.BStr)]
        string? GetText(int maxLength);

        void Move();

        int MoveEndpointByUnit(int endpoint, int unit, int count);

        void MoveEndpointByRange(int endpoint, IUIAutomationTextRange range, int targetEndpoint);

        void Select();
    }
}

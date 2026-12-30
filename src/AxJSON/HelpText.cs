using System.Reflection;
using AxKit.Core;
using AxKit.Forms;

namespace AxJSON;

/// <summary>The texts axJSON shows as notices: the keyboard shortcuts (F1) and the user guide; About is the bundle's (<c>AxKit.Core.BundleAbout</c>).</summary>
public static class HelpText
{
    // From the table itself, not AxJSONApp.Name: that class's App reads the texts below as it is made, so a first
    // read of this class through it would hand App a Shortcuts not yet made, null.
    private static readonly string Name = Dispatch.Of(Dispatch.AxJSON).Name;

    /// <summary>The F1 text (SPEC.md AJ-2.2, AJ-2.3): a first line naming the text's own keys, then one Markdown heading per group (bundle AX-7.2): the bundle-wide keys, the editor shell's and axJSON's own, what the edit control does itself. The first line and the bundle's section come from <c>BundleHelp</c>; every key with its command follows from the window's own list (AX-7.2a), so this part says only what a key does in context.</summary>
    public static readonly string Shortcuts = BundleHelp.Section(
        Name,
        [],
        altF4: "close axJSON (asks first when there are unsaved changes)") + $$"""
        ## axJSON
          The Go to line field also says where you are, like "Go to line (now line 12, column 4)". {{BundleKeys.Text(EditorKeys.SayLine)}} says the line with no field, "Line 12 of 40".
          Options, Text, Say line numbers: while it is checked, a key that takes you to another line, an arrow, a page key or a jump, is followed by the line's number, "Line 12", after the line is read. Typing says none.
          The Navigation menu's Next and Previous keys move by the JSON of the text. A key is said with its value, "model: opus", or its size, "permissions, object with 2 keys". An object is said with its key and its number of keys, an array with its key and its number of items, and an item of an array with its place, "Item 2 of 5, Read".
          An error is the place where the file stops being JSON, said with the line and what was expected there; "No next error" means the file is valid.
          Format puts two spaces per level and one key per line; a trailing comma, a missing comma, single quotes, an unquoted key and a comment are repaired on the way and named.
          {{BundleKeys.Text(AxJSONKeys.ChooseValue)}}, {{BundleKeys.Text(AxJSONKeys.NextValue)}}, {{BundleKeys.Text(AxJSONKeys.PreviousValue)}} and {{BundleKeys.Text(AxJSONKeys.AddMember)}} choose instead of typing, in a list's configuration of axTask (list.json) and in an item of a list.
            Choose a value lists the values the member at the caret can take: "type", "does", "key", a choice's options, true or false. Up and Down move in the list, Enter writes the one chosen, and Escape leaves.
            Next value and Previous value write the value in line and say it with its place, "type: date, 4 of 8".
            Add a member lists the members the object at the caret can have and does not have yet, each with what it is; Enter adds the one chosen with a first value and puts the caret on it.
          Moves and jumps by value: the unit is the value the caret is in, a member with its name or an element of an array, or the value on the caret's line, and its parent the object or array that holds it.
            In a JSON file {{BundleKeys.Text(AxJSONKeys.PreviousSibling)}} and {{BundleKeys.Text(AxJSONKeys.NextSibling)}} go to the previous or the next sibling, {{BundleKeys.Text(AxJSONKeys.PreviousParentSibling)}} and {{BundleKeys.Text(AxJSONKeys.NextParentSibling)}} to the parent's, {{BundleKeys.Text(AxJSONKeys.FirstSibling)}} and {{BundleKeys.Text(AxJSONKeys.LastSibling)}} to the first or the last sibling; in a file of another kind they go by line and paragraph, as in every text.
            {{BundleKeys.Text(AxJSONKeys.ValueUp)}} and {{BundleKeys.Text(AxJSONKeys.ValueDown)}} move the value one place among its siblings, {{BundleKeys.Text(AxJSONKeys.ValueFirst)}} and {{BundleKeys.Text(AxJSONKeys.ValueLast)}} first or last; {{BundleKeys.Text(AxJSONKeys.ValueIn)}} moves it into the value before it, an object or an array, as its last, and {{BundleKeys.Text(AxJSONKeys.ValueOut)}} out of its parent, after it. With Shift as well, each moves the parent.
            A member goes only into an object without a member of its name, an element only into an array; where it cannot go you hear why and nothing changes. Undo takes one move back.
          Actions, Insert template puts in, at the caret, every template of axTemplate checked for axJSON or for every axKit app; Options, General, Templates in axTemplate opens axTemplate, where you write them. In a template {caret} is where the caret lands, {selection} the text you had selected, {clipboard} the clipboard's text.

        ## The text
          Arrow keys, Home, End, Ctrl+Home, Ctrl+End, Ctrl+Left and Ctrl+Right move as in any text.
          Page Up and Page Down move one screen, or to the first or the last line.
          Shift with any of them selects.
          {{EditKeys.KeysLine(editable: true)}}
          In a JSON file the six keys of lines and paragraphs go by value instead, as the axJSON section says.
          Undo goes back as far as the file was opened here. {{BundleKeys.Text(EditorKeys.RedoAlso)}} redoes too.
          Enter makes a new line, and Tab types a tab character. {{BundleKeys.Text(BundleKeys.MainAction)}} saves, as {{BundleKeys.Text(BundleKeys.Save)}} does.
        """ + BundleHelp.NoticesSection(Name, "the text");

    /// <summary>docs/axJSON/user-guide.md, embedded by AxJSON.csproj.</summary>
    public static string UserGuide() => EmbeddedText.Read(Assembly.GetExecutingAssembly(), "UserGuide.md", "docs/axJSON/user-guide.md");
}

using AxJSON.Core;

namespace AxJSON.Tests;

/// <summary>
/// axJSON's moves and jumps (docs/axJSON/SPEC.md AJ-6, batch K4): Alt with an arrow moves the value the caret is in,
/// Alt+Shift its parent; Ctrl with an arrow goes to a sibling, Ctrl+Shift to the parent's, Ctrl with Page to the first
/// and the last. Nested objects and arrays, the first and the last places, commas, empty containers, a document that is
/// one value, and the refusals with their words.
/// </summary>
public sealed class JsonMoveTests
{
    private const string Nested = """
        {
          "a": 1,
          "b": {
            "x": true
          },
          "c": [1, 2]
        }
        """;

    private static string Apply(string text, JsonEdit edit) => text[..edit.Start] + edit.Text + text[(edit.Start + edit.Length)..];

    private static int At(string text, string what, int skip = 0)
    {
        var at = text.IndexOf(what, StringComparison.Ordinal);
        for (var i = 0; i < skip; i++)
        {
            at = text.IndexOf(what, at + 1, StringComparison.Ordinal);
        }

        return at;
    }

    private static void Refused(JsonEdit edit, int caret, string said)
    {
        Assert.Equal(said, edit.Said);
        Assert.True(edit.Edge);
        Assert.Equal(0, edit.Length);
        Assert.Equal(string.Empty, edit.Text);
        Assert.Equal(caret, edit.Caret);
    }

    // ---- Alt+Up and Alt+Down, Alt+Page ----

    [Fact]
    public void Alt_Down_moves_a_member_after_the_next_with_its_own_lines_and_the_commas_in_place()
    {
        var caret = At(Nested, "\"a\"");
        var edit = JsonMove.Step(Nested, caret, 1, parent: false);
        var result = Apply(Nested, edit);
        Assert.Equal("""
            {
              "b": {
                "x": true
              },
              "a": 1,
              "c": [1, 2]
            }
            """, result);
        Assert.Equal("a moved after b, 2 of 3", edit.Said);
        Assert.False(edit.Edge);
        Assert.Equal(At(result, "\"a\""), edit.Caret);
    }

    [Fact]
    public void At_the_first_place_nothing_moves_and_it_is_said()
    {
        var caret = At(Nested, "\"a\"");
        Refused(JsonMove.Step(Nested, caret, -1, parent: false), caret, "a is the first in its object: nothing moved");
        var last = At(Nested, "\"c\"");
        Refused(JsonMove.Step(Nested, last, 1, parent: false), last, "c is the last in its object: nothing moved");
    }

    [Fact]
    public void An_element_moves_in_an_array_on_one_line_and_its_trailing_comma_stays()
    {
        const string text = "[1, 2, 3,]";
        var edit = JsonMove.Step(text, 7, -1, parent: false);
        Assert.Equal("[1, 3, 2,]", Apply(text, edit));
        Assert.Equal("3 moved before 2, 2 of 3", edit.Said);
        Assert.Equal(4, edit.Caret);
    }

    [Fact]
    public void The_caret_stays_where_it_was_in_the_moved_value()
    {
        const string text = """{"a": "xyz", "b": 1}""";
        var edit = JsonMove.Step(text, At(text, "y"), 1, parent: false);
        var result = Apply(text, edit);
        Assert.Equal("""{"b": 1, "a": "xyz"}""", result);
        Assert.Equal(At(result, "y"), edit.Caret);
    }

    [Fact]
    public void Alt_Shift_Up_moves_the_parent_and_the_caret_stays_inside_it()
    {
        var edit = JsonMove.Step(Nested, At(Nested, "\"x\""), -1, parent: true);
        var result = Apply(Nested, edit);
        Assert.Equal("""
            {
              "b": {
                "x": true
              },
              "a": 1,
              "c": [1, 2]
            }
            """, result);
        Assert.Equal("b moved before a, 1 of 3", edit.Said);
        Assert.Equal(At(result, "\"x\""), edit.Caret);
    }

    [Fact]
    public void Alt_Page_moves_a_value_last_and_first_the_others_keeping_their_order()
    {
        const string text = "[1, 2, 3]";
        var last = JsonMove.ToEdge(text, 1, toEnd: true, parent: false);
        Assert.Equal("[2, 3, 1]", Apply(text, last));
        Assert.Equal("1 moved last, 3 of 3", last.Said);
        Assert.Equal(7, last.Caret);
        var first = JsonMove.ToEdge(text, 7, toEnd: false, parent: false);
        Assert.Equal("[3, 1, 2]", Apply(text, first));
        Assert.Equal("3 moved first, 1 of 3", first.Said);
        Refused(JsonMove.ToEdge(text, 1, toEnd: false, parent: false), 1, "1 is the first in its array: nothing moved");
    }

    [Fact]
    public void Alt_Shift_Page_moves_the_parent_to_its_edge()
    {
        var edit = JsonMove.ToEdge(Nested, At(Nested, "\"x\""), toEnd: true, parent: true);
        var result = Apply(Nested, edit);
        Assert.Equal("""
            {
              "a": 1,
              "c": [1, 2],
              "b": {
                "x": true
              }
            }
            """, result);
        Assert.Equal("b moved last, 3 of 3", edit.Said);
        Assert.Equal(At(result, "\"x\""), edit.Caret);
    }

    // ---- Alt+Right and Alt+Left ----

    [Fact]
    public void Alt_Right_moves_a_member_into_the_object_before_it_as_its_last()
    {
        var edit = JsonMove.Into(Nested, At(Nested, "\"c\""), parent: false);
        var result = Apply(Nested, edit);
        Assert.Equal("""
            {
              "a": 1,
              "b": {
                "x": true,
                "c": [1, 2]
              }
            }
            """, result);
        Assert.Equal("c moved into b, 2 of 2", edit.Said);
        Assert.Equal(At(result, "\"c\""), edit.Caret);
    }

    [Fact]
    public void Alt_Right_into_an_empty_object_opens_it_and_indents_the_value_s_own_lines()
    {
        const string text = """
            {
              "box": {},
              "item": {
                "name": "n"
              }
            }
            """;
        var edit = JsonMove.Into(text, At(text, "\"name\""), parent: true);
        var result = Apply(text, edit);
        Assert.Equal("""
            {
              "box": {
                "item": {
                  "name": "n"
                }
              }
            }
            """, result);
        Assert.Equal("item moved into box, 1 of 1", edit.Said);
        Assert.Equal(At(result, "\"name\""), edit.Caret);
    }

    [Fact]
    public void The_text_s_own_line_ends_are_kept()
    {
        var text = "{\r\n  \"box\": {},\r\n  \"item\": {\r\n    \"name\": \"n\"\r\n  }\r\n}";
        var result = Apply(text, JsonMove.Into(text, At(text, "\"item\""), parent: false));
        Assert.Equal("{\r\n  \"box\": {\r\n    \"item\": {\r\n      \"name\": \"n\"\r\n    }\r\n  }\r\n}", result);
    }

    [Fact]
    public void An_element_goes_into_an_array_on_one_line_and_out_again()
    {
        const string text = "[[1, 2], 3]";
        var into = JsonMove.Into(text, 9, parent: false);
        var inside = Apply(text, into);
        Assert.Equal("[[1, 2, 3]]", inside);
        Assert.Equal("3 moved into the array before it, 3 of 3", into.Said);
        Assert.Equal(8, into.Caret);
        var back = JsonMove.Out(inside, 8, parent: false);
        Assert.Equal(text, Apply(inside, back));
        Assert.Equal("3 moved out of the array it was in, 2 of 2", back.Said);
        Assert.Equal(9, back.Caret);
    }

    [Fact]
    public void Alt_Left_moves_a_member_out_after_its_parent_and_leaves_the_parent_empty()
    {
        var edit = JsonMove.Out(Nested, At(Nested, "\"x\""), parent: false);
        var result = Apply(Nested, edit);
        Assert.Equal("""
            {
              "a": 1,
              "b": {},
              "x": true,
              "c": [1, 2]
            }
            """, result);
        Assert.Equal("x moved out of b, 3 of 4", edit.Said);
        Assert.Equal(At(result, "\"x\""), edit.Caret);
    }

    [Fact]
    public void Alt_Shift_Left_moves_the_parent_out_and_its_lines_one_step_shallower()
    {
        const string text = """
            {
              "outer": {
                "inner": {
                  "k": 1
                }
              }
            }
            """;
        var edit = JsonMove.Out(text, At(text, "\"k\""), parent: true);
        var result = Apply(text, edit);
        Assert.Equal("""
            {
              "outer": {},
              "inner": {
                "k": 1
              }
            }
            """, result);
        Assert.Equal("inner moved out of outer, 2 of 2", edit.Said);
        Assert.Equal(At(result, "\"k\""), edit.Caret);
    }

    [Fact]
    public void Alt_Right_is_refused_with_words_where_the_value_before_cannot_hold_it()
    {
        Refused(JsonMove.Into("[1, 2]", 1, parent: false), 1, "Nothing before 1 to go into: nothing moved");
        Refused(JsonMove.Into("[1, 2]", 4, parent: false), 4, "The value before 2 is no object or array: nothing moved");
        const string member = """{"list": [], "item": 1}""";
        var item = At(member, "\"item\"");
        Refused(JsonMove.Into(member, item, parent: false), item, "The value before item is an array, and a member with a name cannot go into it: nothing moved");
        const string element = """[{"a": 1}, 2]""";
        Refused(JsonMove.Into(element, 11, parent: false), 11, "The value before 2 is an object, and a value without a name cannot go into it: nothing moved");
        const string named = """{"o": {"k": 1}, "k": 2}""";
        var second = At(named, "\"k\"", skip: 1);
        Refused(JsonMove.Into(named, second, parent: false), second, "o has a member named k already: nothing moved");
    }

    [Fact]
    public void A_comment_beside_a_value_that_would_leave_its_place_refuses_the_move()
    {
        const string text = """
            {
              "o": {},
              // about k
              "k": 2
            }
            """;
        var caret = At(text, "\"k\"");
        Refused(JsonMove.Into(text, caret, parent: false), caret, "A comment stands beside k: move it by hand. Nothing moved");
        const string inTarget = """
            {
              "o": { /* none yet */ },
              "k": 2
            }
            """;
        var k = At(inTarget, "\"k\"");
        Refused(JsonMove.Into(inTarget, k, parent: false), k, "A comment stands beside k: move it by hand. Nothing moved");
        // A swap loses nothing: the comment stays at its place between the values.
        var swapped = Apply(text, JsonMove.Step(text, caret, -1, parent: false));
        Assert.Contains("\"k\": 2,\n  // about k\n  \"o\": {}", swapped.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Alt_Left_is_refused_with_words_at_the_top_level_and_where_the_parent_s_container_cannot_hold_it()
    {
        const string top = """{"a": 1}""";
        var a = At(top, "\"a\"");
        Refused(JsonMove.Out(top, a, parent: false), a, "a is at the top level: nothing moved");
        const string named = """{"o": {"k": 1}, "k": 2}""";
        var inner = At(named, "\"k\"");
        Refused(JsonMove.Out(named, inner, parent: false), inner, "The object around o has a member named k already: nothing moved");
        const string list = """{"list": [1]}""";
        Refused(JsonMove.Out(list, 10, parent: false), 10, "1 has no name, and the object around its parent takes only members with one: nothing moved");
        const string array = """[{"a": 1}]""";
        Refused(JsonMove.Out(array, 2, parent: false), 2, "a has a name, and the array around its parent takes values without one: nothing moved");
    }

    [Fact]
    public void A_document_of_one_value_an_empty_one_and_one_that_is_not_JSON_say_why_nothing_moved()
    {
        Refused(JsonMove.Step("42", 0, 1, parent: false), 0, "The caret is on the whole document: put it on a value inside. Nothing moved");
        Refused(JsonMove.Into("{}", 1, parent: false), 1, "The caret is on the whole document: put it on a value inside. Nothing moved");
        Refused(JsonMove.Step("""{"a": 1}""", 2, 1, parent: true), 2, "The value is at the top level: it has no parent to move. Nothing moved");
        Refused(JsonMove.Out("  ", 0, parent: false), 0, "The document is empty: nothing moved");
        Refused(JsonMove.ToEdge("""{"a": }""", 2, toEnd: true, parent: false), 2, "Not valid JSON: line 1, expected a value, found '}'. Nothing moved");
    }

    // ---- the value on the caret's line (the second look at c819ad0e, H1) ----

    /// <summary>Two members in an object, a blank line, a member of the document: built with the line ending given, so that nothing hangs on the file's own.</summary>
    private static string Lines(string newline) =>
        string.Join(newline, "{", "  \"settings\": {", "    \"a\": 1,", "    \"b\": 2", "  },", string.Empty, "  \"z\": 0", "}");

    private static int LineStart(string text, int position) => text.LastIndexOf('\n', position) + 1;

    /// <summary>The end of the line that holds a position, before its line ending: where End puts the caret.</summary>
    private static int LineEnd(string text, int position)
    {
        var end = text.IndexOf('\n', position);
        end = end < 0 ? text.Length : end;
        return end > 0 && text[end - 1] == '\r' ? end - 1 : end;
    }

    [Theory]
    [InlineData("\n", "start")]
    [InlineData("\n", "indentation")]
    [InlineData("\n", "key")]
    [InlineData("\n", "end")]
    [InlineData("\r\n", "start")]
    [InlineData("\r\n", "end")]
    public void Anywhere_on_a_nested_member_s_line_the_member_is_the_unit(string newline, string where)
    {
        var text = Lines(newline);
        var key = At(text, "\"a\"");
        var caret = where switch
        {
            "start" => LineStart(text, key),
            "indentation" => LineStart(text, key) + 2,
            "key" => key,
            _ => LineEnd(text, key),
        };
        var edit = JsonMove.Step(text, caret, 1, parent: false);
        var result = Apply(text, edit);
        Assert.Equal("a moved after b, 2 of 2", edit.Said);
        Assert.Contains("\"b\": 2," + newline + "    \"a\": 1" + newline + "  }", result, StringComparison.Ordinal);
        var moved = At(result, "\"a\"");
        Assert.InRange(edit.Caret, moved, moved + "\"a\": 1".Length);

        // The jumps go by the same unit: Ctrl+Down to b, Ctrl+Shift+Down to the member after settings.
        Assert.Equal("b: 2", JsonMove.NextSibling(text, caret)!.Spoken);
        Assert.Null(JsonMove.PreviousSibling(text, caret));
        Assert.Equal("z: 0", JsonMove.NextParentSibling(text, caret)!.Spoken);
    }

    [Fact]
    public void Anywhere_on_a_member_s_line_of_the_document_the_member_is_the_unit()
    {
        var text = Lines("\n");
        var z = At(text, "\"z\"");
        var up = JsonMove.Step(text, LineStart(text, z), -1, parent: false);
        Assert.Equal("z moved before settings, 1 of 2", up.Said);
        Assert.Equal(At(Apply(text, up), "\"z\""), up.Caret);

        // After the comma that closes settings' bracket line: settings.
        var close = At(text, "},");
        var down = JsonMove.Step(text, LineEnd(text, close), 1, parent: false);
        Assert.Equal("settings moved after z, 2 of 2", down.Said);
        Assert.Equal("z: 0", JsonMove.NextSibling(text, LineStart(text, close))!.Spoken);
    }

    [Fact]
    public void On_a_container_s_own_bracket_lines_blank_lines_and_comment_lines_the_container_is_the_unit()
    {
        var text = Lines("\n");
        var whole = "The caret is on the whole document: put it on a value inside. Nothing moved";
        var afterBrace = LineEnd(text, 0);
        Refused(JsonMove.Step(text, afterBrace, 1, parent: false), afterBrace, whole);
        var blank = text.IndexOf("\n\n", StringComparison.Ordinal) + 1;
        Refused(JsonMove.Step(text, blank, 1, parent: false), blank, whole);
        Assert.Equal("z: 0", JsonMove.NextSibling(text, blank)!.Spoken);

        // On the closing line of settings, at its start: settings.
        var close = LineStart(text, At(text, "},"));
        Assert.Equal("settings moved after z, 2 of 2", JsonMove.Step(text, close, 1, parent: false).Said);

        // A comment line inside an object: the object.
        const string commented = "{\n  \"o\": {\n    // about a\n    \"a\": 1\n  }\n}";
        var comment = At(commented, "// about") + 3;
        Refused(JsonMove.Step(commented, comment, 1, parent: false), comment, "o is the last in its object: nothing moved");

        // The jumps: from a comment line or a blank line, among the container's values; from its bracket lines, among its siblings.
        Assert.Equal("a: 1", JsonMove.NextSibling(commented, comment)!.Spoken);
        Assert.Null(JsonMove.NextSibling(commented, LineEnd(commented, At(commented, "{\n    //"))));
    }

    [Fact]
    public void In_a_container_on_one_line_the_value_starting_after_the_caret_is_the_unit_and_the_brackets_are_the_container_s()
    {
        const string text = "{\"c\": [1, 2], \"d\": 0}";
        var space = At(text, " 2");
        Assert.Equal("2 is the last in its array: nothing moved", JsonMove.Step(text, space, 1, parent: false).Said);
        var bracket = At(text, "[");
        Assert.Equal("c moved after d, 2 of 2", JsonMove.Step(text, bracket, 1, parent: false).Said);
    }

    // ---- what the second look found besides (M2, L3) ----

    [Fact]
    public void A_swap_with_an_identical_neighbour_changes_no_character_and_puts_the_caret_at_the_new_place()
    {
        const string text = "[1, 1, 2]";
        var first = JsonMove.Step(text, 1, 1, parent: false);
        Assert.False(first.Edge);
        Assert.Equal(0, first.Length);
        Assert.Equal(string.Empty, first.Text);
        Assert.Equal("1 moved after 1, 2 of 3", first.Said);
        Assert.Equal(4, first.Caret);
        var second = JsonMove.Step(text, first.Caret, 1, parent: false);
        Assert.Equal("[1, 2, 1]", Apply(text, second));
        Assert.Equal("1 moved after 2, 3 of 3", second.Said);
    }

    [Fact]
    public void Into_a_container_whose_bracket_closes_its_last_value_s_line_the_bracket_stays_on_that_line()
    {
        const string text = "[\n  [1,\n   2],\n  3\n]";
        var edit = JsonMove.Into(text, At(text, "3"), parent: false);
        Assert.Equal("[\n  [1,\n   2,\n   3]\n]", Apply(text, edit));
        Assert.Equal("3 moved into the array before it, 3 of 3", edit.Said);
    }

    // ---- Ctrl with an arrow, Ctrl+Shift, Ctrl with Page ----

    [Fact]
    public void Ctrl_Down_and_Up_go_to_the_next_and_the_previous_sibling_and_stop_at_the_ends()
    {
        var next = JsonMove.NextSibling(Nested, At(Nested, "\"a\""));
        Assert.Equal(At(Nested, "\"b\""), next!.Start);
        Assert.Equal("b, object with 1 key", next.Spoken);
        Assert.Null(JsonMove.NextSibling(Nested, At(Nested, "\"c\"")));
        Assert.Equal("a: 1", JsonMove.PreviousSibling(Nested, At(Nested, "\"b\""))!.Spoken);
        Assert.Null(JsonMove.PreviousSibling(Nested, At(Nested, "\"a\"")));
        // In an array: an element with its place.
        var item = JsonMove.NextSibling(Nested, At(Nested, "[1") + 1);
        Assert.Equal("Item 2 of 2, 2", item!.Spoken);
    }

    [Fact]
    public void From_the_document_s_brace_or_its_end_Ctrl_Down_and_Up_reach_its_first_and_last_member()
    {
        Assert.Equal("a: 1", JsonMove.NextSibling(Nested, 0)!.Spoken);
        Assert.Null(JsonMove.PreviousSibling(Nested, 0));
        Assert.Equal("c, array with 2 items", JsonMove.PreviousSibling(Nested, Nested.Length)!.Spoken);
        Assert.Null(JsonMove.NextSibling("42", 0));
    }

    [Fact]
    public void Ctrl_Shift_Down_and_Up_go_to_the_parent_s_siblings()
    {
        var x = At(Nested, "\"x\"");
        Assert.Equal("c, array with 2 items", JsonMove.NextParentSibling(Nested, x)!.Spoken);
        Assert.Equal("a: 1", JsonMove.PreviousParentSibling(Nested, x)!.Spoken);
        Assert.Null(JsonMove.NextParentSibling(Nested, At(Nested, "\"a\"")));
    }

    [Fact]
    public void Ctrl_Page_goes_to_the_first_and_the_last_sibling_and_not_again_where_the_caret_is()
    {
        var c = At(Nested, "\"c\"");
        Assert.Equal(At(Nested, "\"a\""), JsonMove.FirstSibling(Nested, c)!.Start);
        Assert.Equal(c, JsonMove.LastSibling(Nested, At(Nested, "\"a\""))!.Start);
        Assert.Null(JsonMove.FirstSibling(Nested, At(Nested, "\"a\"")));
        // From inside the first value, to its start.
        Assert.Equal(At(Nested, "\"a\""), JsonMove.FirstSibling(Nested, At(Nested, "1,"))!.Start);
    }

    [Theory]
    [InlineData(@"C:\work\settings.json", true)]
    [InlineData(@"C:\work\tsconfig.JSONC", true)]
    [InlineData(".json", true)]
    [InlineData(@"C:\work\notes.txt", false)]
    [InlineData(@"C:\work\json", false)]
    public void A_JSON_file_is_known_by_its_name(string path, bool json) => Assert.Equal(json, JsonOutline.IsJsonFile(path));
}

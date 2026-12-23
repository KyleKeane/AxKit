namespace AxJSON.Core;

/// <summary>
/// Every sentence axJSON's formatter, offers and moves say (docs/axJSON/SPEC.md AJ-2.3, AJ-5, AJ-6), written once: a
/// constant for each fixed sentence and a function for each with holes. The code says them from here and the tests
/// compare with them (docs/axKit/working-process.md section 3); this is also the table a translation reads later.
/// </summary>
public static class JsonWords
{
    // ---- Format (AJ-2.3) ----

    public const string Formatted = "Formatted";

    public const string AlreadyFormatted = "Already formatted";

    public const string NothingToFormat = "Nothing to format";

    /// <summary>"Formatted, repaired: 2 trailing commas, 1 unquoted key".</summary>
    public static string FormattedRepaired(string repairs) => "Formatted, repaired: " + repairs;

    /// <summary>One kind of repair with its count, "2 trailing commas".</summary>
    public static string Repair(RepairKind kind, int count) => $"{count} {RepairName(kind)}{(count == 1 ? string.Empty : "s")}";

    /// <summary>"Not valid JSON: line 12, expected a comma or a closing brace after model, found a string": the parser's problem with its line.</summary>
    public static string NotValid(int line, string message) => $"Not valid JSON: line {line}, {message}";

    private static string RepairName(RepairKind kind) => kind switch
    {
        RepairKind.Comment => "comment",
        RepairKind.SingleQuotedString => "single-quoted string",
        RepairKind.UnquotedKey => "unquoted key",
        RepairKind.TrailingComma => "trailing comma",
        _ => "missing comma",
    };

    // ---- the options (AJ-5) ----

    public const string NoOptionsForFile = "axJSON has no options for this file: it has them for a list's configuration and for an item of a list";

    public const string NoValuesHere = "No list of values here: put the caret on a member that has one, such as type or does";

    public const string NoMembersHere = "No members to add here: put the caret in an object";

    public const string NoMembersForObject = "axJSON has no list of members for this object";

    /// <summary>A member with a value or with what it is: "type: date", "type: What the field holds"; a list's name, its lines and the value chosen.</summary>
    public static string KeyAndValue(string key, string value) => $"{key}: {value}";

    /// <summary>"Sprint is not a member axJSON has options for".</summary>
    public static string NotAnOptionsMember(string key) => $"{key} is not a member axJSON has options for";

    /// <summary>"name takes any value. The action's name, as the menu shows it".</summary>
    public static string AnyValue(string key, string what) => $"{key} takes any value. {what}";

    /// <summary>A value stepped in line, with its place among the member's values: "type: date, 4 of 8".</summary>
    public static string Stepped(string key, string value, int place, int count) => $"{key}: {value}, {place} of {count}";

    /// <summary>A value at the last or the first of the member's values, where a step changes nothing: "does: terminal, the last of 5".</summary>
    public static string SteppedToEnd(string key, string value, bool last, int count) => $"{key}: {value}, the {(last ? "last" : "first")} of {count}";

    /// <summary>"An item of a list has every member it can have".</summary>
    public static string EveryMember(string what) => $"{what} has every member it can have";

    /// <summary>The name of the list of members to add: "Add a member to an action of the list".</summary>
    public static string AddMemberTo(string what) => $"Add a member to {Lower(what)}";

    /// <summary>"Added key: The key that runs it; without one it runs from the menu".</summary>
    public static string Added(string name, string what) => $"Added {name}: {what}";

    /// <summary>"details was not added: a comment stands before the object's closing brace. Add it by hand".</summary>
    public static string NotAdded(string name) => $"{name} was not added: a comment stands before the object's closing brace. Add it by hand";

    private static string Lower(string what) => what.Length == 0 ? what : char.ToLowerInvariant(what[0]) + what[1..];

    // ---- the moves (AJ-6.1) ----

    public const string DocumentEmpty = "The document is empty: nothing moved";

    public const string NoParent = "The value is at the top level: it has no parent to move. Nothing moved";

    public const string WholeDocument = "The caret is on the whole document: put it on a value inside. Nothing moved";

    /// <summary>A move refused because the document is not JSON: "Not valid JSON: line 1, expected a value, found '}'. Nothing moved".</summary>
    public static string NotValidNothingMoved(int line, string message) => $"{NotValid(line, message)}. Nothing moved";

    /// <summary>"model moved after permissions, 2 of 3", or "before".</summary>
    public static string MovedPast(string who, bool before, string passed, int place, int count) =>
        $"{who} moved {(before ? "before" : "after")} {passed}, {place} of {count}";

    /// <summary>"model moved first, 1 of 3", or "last".</summary>
    public static string MovedToEdge(string who, bool last, int place, int count) => $"{who} moved {(last ? "last" : "first")}, {place} of {count}";

    /// <summary>"model is the first in its object: nothing moved", "2 is the last in its array: nothing moved".</summary>
    public static string AtEdge(string who, bool last, bool inObject) =>
        $"{who} is the {(last ? "last" : "first")} in {(inObject ? "its object" : "its array")}: nothing moved";

    /// <summary>"model moved into settings, 3 of 3": <paramref name="into"/> a member's name or <see cref="ContainerBefore"/>.</summary>
    public static string MovedInto(string who, string into, int count) => $"{who} moved into {into}, {count} of {count}";

    /// <summary>"model moved out of settings, 2 of 3": <paramref name="outOf"/> a member's name or <see cref="ContainerWasIn"/>.</summary>
    public static string MovedOut(string who, string outOf, int place, int count) => $"{who} moved out of {outOf}, {place} of {count}";

    /// <summary>An element's container before it, "the array before it".</summary>
    public static string ContainerBefore(bool isObject) => $"the {(isObject ? "object" : "array")} before it";

    /// <summary>An element's container it came out of, "the array it was in".</summary>
    public static string ContainerWasIn(bool isObject) => $"the {(isObject ? "object" : "array")} it was in";

    public static string NothingBefore(string who) => $"Nothing before {who} to go into: nothing moved";

    public static string BeforeIsNoContainer(string who) => $"The value before {who} is no object or array: nothing moved";

    public static string BeforeIsArray(string who) => $"The value before {who} is an array, and a member with a name cannot go into it: nothing moved";

    public static string BeforeIsObject(string who) => $"The value before {who} is an object, and a value without a name cannot go into it: nothing moved";

    /// <summary>"o has a member named k already: nothing moved".</summary>
    public static string HasMemberAlready(string holder, string key) => $"{holder} has a member named {key} already: nothing moved";

    /// <summary>"The object around o has a member named k already: nothing moved".</summary>
    public static string AroundHasMemberAlready(string parent, string key) => $"The object around {parent} has a member named {key} already: nothing moved";

    public static string CommentBeside(string who) => $"A comment stands beside {who}: move it by hand. Nothing moved";

    public static string AtTopLevel(string who) => $"{who} is at the top level: nothing moved";

    public static string NoNameForObject(string who) => $"{who} has no name, and the object around its parent takes only members with one: nothing moved";

    public static string NameForArray(string who) => $"{who} has a name, and the array around its parent takes values without one: nothing moved";
}

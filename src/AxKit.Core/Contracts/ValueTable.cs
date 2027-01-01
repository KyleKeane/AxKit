namespace AxKit.Core.Contracts;

/// <summary>The fifteen kinds of value that fields, settings, tools, utilities and workflows share.</summary>
public enum ValueKind
{
    /// <summary>One line of text. A user name is one.</summary>
    Text,

    /// <summary>A text of several lines.</summary>
    LongText,
    Number,
    Date,
    DateAndTime,
    YesNo,

    /// <summary>One of a list.</summary>
    Choice,

    /// <summary>Several of a list.</summary>
    Choices,

    /// <summary>A list of words.</summary>
    Words,

    /// <summary>An address.</summary>
    Link,
    Secret,

    /// <summary>A file or a folder.</summary>
    Path,

    /// <summary>A length of time.</summary>
    Duration,

    /// <summary>A command line. A change to one that is kept is asked as a grave alert.</summary>
    Command,

    /// <summary>A colour or a font.</summary>
    Look,
}

/// <summary>How a value is said.</summary>
public enum ValueSaid
{
    /// <summary>The value itself.</summary>
    AsItIs,

    /// <summary>The first line, and how many more there are.</summary>
    FirstLineAndCount,

    /// <summary>The day, the month in letters, the year, then the weekday.</summary>
    LongDate,

    /// <summary>The same, then the hours and minutes.</summary>
    LongDateAndTime,

    /// <summary>By its place: a setting on or off, a row checked or not checked, a task done or not done.</summary>
    StateByPlace,

    /// <summary>The names, then how many.</summary>
    NamesThenCount,

    /// <summary>How many, then each.</summary>
    CountThenEach,

    /// <summary>That it is hidden, never the value.</summary>
    Hidden,

    /// <summary>The name, then where it is.</summary>
    NameThenPlace,
}

/// <summary>How it is said that there is no value.</summary>
public enum EmptySaid
{
    Empty,
    None,

    /// <summary>There always is one.</summary>
    NeverEmpty,

    /// <summary>That it lasts until the user ends it, where that is offered.</summary>
    UntilEnded,

    /// <summary>That it is as Windows has it.</summary>
    AsWindows,
}

/// <summary>How what the user gives is checked before it is taken.</summary>
public enum ValueCheck
{
    /// <summary>Anything is taken as typed.</summary>
    AsTyped,

    /// <summary>As typed, and a second line is refused.</summary>
    OneLine,

    /// <summary>As typed, and never read back.</summary>
    NeverReadBack,
    IsNumber,

    /// <summary>A date in digits or in words, today, tomorrow, yesterday, a number of days on, or a weekday.</summary>
    IsDate,

    /// <summary>A date, a space, then hours and minutes.</summary>
    IsDateAndTime,

    /// <summary>It is one of the options.</summary>
    IsOption,

    /// <summary>Nothing is typed, so nothing wrong can be given: it is turned on or off, or picked.</summary>
    Picked,

    /// <summary>Each line is one.</summary>
    OnePerLine,

    /// <summary>A path typed, or picked in Windows' own dialog.</summary>
    IsPath,
}

/// <summary>What the value is changed in.</summary>
public enum ValueEditor
{
    Field,
    HiddenField,
    LongText,
    List,
    ListWithSettings,

    /// <summary>A list in which several rows can be selected.</summary>
    ListOfSeveral,

    /// <summary>A list, with a field that adds to it.</summary>
    ListWithField,

    /// <summary>A field with a list of places under it.</summary>
    PlacePicker,

    /// <summary>Windows' own dialog.</summary>
    WindowsPicker,
}

/// <summary>One kind of value. <paramref name="Decided"/> false: the whole row is proposed, and nothing is built on it before the maintainer's yes.</summary>
public sealed record ValueRow(
    ValueKind Id,
    ValueSaid Said,
    EmptySaid Empty,
    ValueCheck Check,
    ValueEditor Editor,
    bool Decided);

/// <summary>The kinds of value of release 6: eight kept from today, one decided, and six that wait for the maintainer.</summary>
public static class ValueTable
{
    /// <summary>Every kind once, in the order of <see cref="ValueKind"/>.</summary>
    public static IReadOnlyList<ValueRow> Rows { get; } =
    [
        new(ValueKind.Text, ValueSaid.AsItIs, EmptySaid.Empty, ValueCheck.OneLine, ValueEditor.Field, Decided: true),
        new(ValueKind.LongText, ValueSaid.FirstLineAndCount, EmptySaid.Empty, ValueCheck.AsTyped, ValueEditor.LongText, Decided: true),
        new(ValueKind.Number, ValueSaid.AsItIs, EmptySaid.Empty, ValueCheck.IsNumber, ValueEditor.Field, Decided: true),
        new(ValueKind.Date, ValueSaid.LongDate, EmptySaid.Empty, ValueCheck.IsDate, ValueEditor.Field, Decided: true),
        new(ValueKind.DateAndTime, ValueSaid.LongDateAndTime, EmptySaid.Empty, ValueCheck.IsDateAndTime, ValueEditor.Field, Decided: true),
        new(ValueKind.YesNo, ValueSaid.StateByPlace, EmptySaid.NeverEmpty, ValueCheck.Picked, ValueEditor.ListWithSettings, Decided: true),
        new(ValueKind.Choice, ValueSaid.AsItIs, EmptySaid.Empty, ValueCheck.IsOption, ValueEditor.List, Decided: true),
        new(ValueKind.Choices, ValueSaid.NamesThenCount, EmptySaid.None, ValueCheck.Picked, ValueEditor.ListOfSeveral, Decided: false),
        new(ValueKind.Words, ValueSaid.CountThenEach, EmptySaid.None, ValueCheck.OnePerLine, ValueEditor.ListWithField, Decided: false),
        new(ValueKind.Link, ValueSaid.AsItIs, EmptySaid.Empty, ValueCheck.AsTyped, ValueEditor.Field, Decided: true),
        new(ValueKind.Secret, ValueSaid.Hidden, EmptySaid.Empty, ValueCheck.NeverReadBack, ValueEditor.HiddenField, Decided: true),
        new(ValueKind.Path, ValueSaid.NameThenPlace, EmptySaid.Empty, ValueCheck.IsPath, ValueEditor.PlacePicker, Decided: false),
        new(ValueKind.Duration, ValueSaid.AsItIs, EmptySaid.UntilEnded, ValueCheck.IsOption, ValueEditor.List, Decided: false),
        new(ValueKind.Command, ValueSaid.AsItIs, EmptySaid.Empty, ValueCheck.AsTyped, ValueEditor.Field, Decided: false),
        new(ValueKind.Look, ValueSaid.AsItIs, EmptySaid.AsWindows, ValueCheck.Picked, ValueEditor.WindowsPicker, Decided: false),
    ];

    /// <summary>The row of a kind.</summary>
    public static ValueRow Of(ValueKind id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The kinds of value of release 6",
        ["Kind", "How it is said", "With no value", "Checked", "Changed in", "Decided"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            TablePage.Words(row.Said),
            TablePage.Words(row.Empty),
            TablePage.Words(row.Check),
            TablePage.Words(row.Editor),
            row.Decided ? "yes" : "not decided",
        ]));
}

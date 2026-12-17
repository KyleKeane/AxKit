using System.Text;
using System.Text.Json.Nodes;
using AxKit.Core.Conversion;

namespace AxKit.Core.Reports;

/// <summary>
/// The user's reports as an axTask list (docs/axKit/reports.md RP-5): the folder, its <c>list.json</c> with the
/// fields of a report and the actions for its kinds, and each report as one item file, written before anything is
/// sent and read again for the unsent ones. The files are of the lists' one shape (<see cref="ListConfig"/>,
/// <see cref="FlatItem"/>; docs/axTask/forms-framework.md section 13); a list an earlier version of axKit made is
/// converted when it is met (<see cref="EnsureList"/>), so that a report that waits in it is still sent.
/// </summary>
public static class ReportFiles
{
    public const string KindField = "Kind";
    public const string ReportField = "Report";
    public const string AppField = "App";
    public const string WhereField = "Where";
    public const string ActionsField = "Actions";
    public const string LogField = "Log";
    public const string CreatedField = "Created";
    public const string StatusField = "Status";
    public const string IssueField = "Issue";
    public const string NumberField = "Number";

    private static readonly UTF8Encoding Utf8 = new(false);

    /// <summary>The fields of a report item (RP-5.2), in the order the detail pane shows them, each with the value a new one starts with.</summary>
    public static IReadOnlyList<ItemField> Template { get; } =
    [
        new(KindField, FieldTypes.Choice, JsonValue.Create(ReportKinds.Name(ReportKind.Feedback)), ReportKinds.Names),
        new(ReportField, FieldTypes.LongText, JsonValue.Create(string.Empty), []),
        new(AppField, FieldTypes.Text, JsonValue.Create(string.Empty), []),
        new(WhereField, FieldTypes.Text, JsonValue.Create(string.Empty), []),
        new(ActionsField, FieldTypes.LongText, JsonValue.Create(string.Empty), []),
        new(LogField, FieldTypes.LongText, JsonValue.Create(string.Empty), []),
        new(CreatedField, FieldTypes.DateTime, JsonValue.Create(string.Empty), []),
        new(StatusField, FieldTypes.Text, JsonValue.Create(ReportStatus.Draft), []),
        new(IssueField, FieldTypes.Link, JsonValue.Create(string.Empty), []),
        new(NumberField, FieldTypes.Number, JsonValue.Create(string.Empty), []),
    ];

    /// <summary>What the list says of itself, its Notes (RP-5.1).</summary>
    public const string ListNotes =
        "Your reports to axKit's maintainer, from F4 in any window: each one is saved here first, as you wrote it, then sent encrypted to a private repository on GitHub, where only the maintainer's key can read it; Status says whether it went, and Number is the report's number there, to quote to the maintainer. Delete removes a report from this list only.";

    /// <summary>
    /// The Notes of lists earlier versions made: of 5.1.0 to 5.8.0, when a report was a public issue, and of the words
    /// that called the repository one "that only the maintainer can read"; <see cref="EnsureList"/> replaces exactly these.
    /// </summary>
    public static readonly IReadOnlyList<string> ListNotesBefore =
    [
        "Your reports to axKit's maintainer, from F4 in any window: each one is saved here first, then sent to GitHub as a public issue; Status says whether it went, and Issue is its address once it has. Delete removes a report from this list only.",
        "Your reports to axKit's maintainer, from F4 in any window: each one is saved here first, as you wrote it, then sent encrypted to a private repository on GitHub that only the maintainer can read; Status says whether it went, and Number is the report's number there, to quote to the maintainer. Delete removes a report from this list only.",
    ];

    /// <summary>The list's configuration (RP-5.1, RP-8.5): what the list is, the fields of a report with their first values (Feedback, Draft), and the three actions that set the kind.</summary>
    public static ListConfig ListConfiguration() =>
        ListConfig.New(Template)
            .WithDetail("Notes", JsonValue.Create(ListNotes))
            .WithExtra(ListConfig.ActionsKey, new JsonArray(
                Action("Make it a bug", 1, ReportKinds.Name(ReportKind.Bug)),
                Action("Make it a feature request", 2, ReportKinds.Name(ReportKind.Feature)),
                Action("Make it feedback", 3, ReportKinds.Name(ReportKind.Feedback))));

    /// <summary>The text of the list's <c>list.json</c> as it is first written.</summary>
    public static string ListText() => ListConfiguration().ToText();

    private static JsonObject Action(string name, int digit, string kind) =>
        new() { ["name"] = name, ["key"] = $"Ctrl+{digit}", ["does"] = "set", ["set"] = new JsonObject { [KindField] = kind } };

    /// <summary>A report as an item of the list, with its status.</summary>
    public static FlatItem ToItem(Report report, string status) =>
        FlatItem.New(report.Title, ListConfiguration())
            .With(KindField, JsonValue.Create(ReportKinds.Name(report.Kind)))
            .With(ReportField, JsonValue.Create(report.Words))
            .With(AppField, JsonValue.Create(report.App))
            .With(WhereField, JsonValue.Create(report.Where))
            .With(ActionsField, JsonValue.Create(string.Join("\r\n", report.Actions)))
            .With(LogField, JsonValue.Create(string.Join("\r\n", report.Log)))
            .With(CreatedField, JsonValue.Create(FieldTypes.DateTimeText(report.Created)))
            .With(StatusField, JsonValue.Create(status));

    /// <summary>The report an item holds, as the sender reads an unsent one; null when the item is not a report (no Report value).</summary>
    public static Report? FromItem(FlatItem item)
    {
        if (!item.Has(ReportField))
        {
            return null;
        }

        var created = FieldTypes.ReadDateTime(item.Value(CreatedField)) ?? DateTime.UtcNow;
        return new Report(
            item.Title.Trim().Length > 0 ? item.Title.Trim() : "Report",
            ReportKinds.Parse(item.Text(KindField)) ?? ReportKind.Feedback,
            item.Text(ReportField),
            item.Text(AppField),
            item.Text(WhereField),
            Lines(item.Text(ActionsField)),
            Lines(item.Text(LogField)),
            created);
    }

    public static string Status(FlatItem item) => item.Text(StatusField);

    /// <summary>The item with its status set; an item that holds no Status is left as it is.</summary>
    public static FlatItem WithStatus(FlatItem item, string status) => Set(item, StatusField, status);

    /// <summary>The item once its issue exists (RP-6.1): Sent, with the issue's number and address.</summary>
    public static FlatItem WithSent(FlatItem item, int number, string url)
    {
        item = Set(item, StatusField, ReportStatus.Sent);
        item = Set(item, IssueField, url);
        return Set(item, NumberField, number.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// The folder and its <c>list.json</c>, made when missing (RP-5.1): before a report is written, and before axTask
    /// opens the list. A list an earlier version made keeps everything the user set in it: one of the earlier shape
    /// is converted first, a copy of it kept beside the folder (AF-13.6), so that the reports that wait in it are
    /// read and sent; and its Notes, when they are still the words of an earlier version
    /// (<see cref="ListNotesBefore"/>), become <see cref="ListNotes"/>. A list that cannot be converted or read is left as it is, and the reason logged.
    /// </summary>
    public static void EnsureList(string folder)
    {
        // Not in a run through axKit Tools the user was not asked about, nor at a place no tool reaches (ToolDoor):
        // the list is read as it is, and made or brought up to date the next time the user opens it himself.
        var list = Path.Combine(folder, ListConfig.FileName);
        if (ToolDoor.Skips(folder, list))
        {
            return;
        }

        Directory.CreateDirectory(folder); // Data written, reports: a saved report, or the reports' list.
        try
        {
            if (ListConversion.IsEarlier(folder))
            {
                var plan = ListConversion.Plan(folder);
                ListConversion.KeepCopy(folder, Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(folder)) ?? folder);
                ListConversion.Apply(plan); // Data written, reports: a saved report, or the reports' list.
                Log.Info($"The reports list was converted from axKit's earlier format: {plan.Files.Count} files written, a copy kept beside it");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
            Log.Error("The reports list is in axKit's earlier format and could not be converted", ex);
        }

        if (!File.Exists(list))
        {
            File.WriteAllText(list, ListText(), Utf8); // Data written, reports: a saved report, or the reports' list.
            return;
        }

        try
        {
            var config = ListConfig.Parse(File.ReadAllText(list));
            if (ListNotesBefore.Contains(config.Detail("Notes")))
            {
                SafeFile.WriteAllText(list, config.WithDetail("Notes", JsonValue.Create(ListNotes)).ToText(), Utf8); // Data written, reports: a saved report, or the reports' list.
            }
        }
        catch (InvalidDataException)
        {
            // A list.json the user changed into something else is theirs: left as it is.
        }
    }

    /// <summary>
    /// Writes a report into the folder (RP-5.1): the folder and its <c>list.json</c> made when missing, the item named
    /// after its title beside the taken names; the item's path. What waits in the folder is sent (RP-6.9, the
    /// maintainer's decision of 2026-12-02): the folder is the user's own, and no list is kept of which of its files
    /// the form wrote.
    /// </summary>
    public static string Save(Report report, string status, string folder)
    {
        EnsureList(folder);
        var path = ItemFiles.FreePath(folder, ItemFiles.FileStem(report.Title), ".json");
        SafeFile.WriteAllText(path, ToItem(report, status).ToText(), Utf8); // Data written, reports: a saved report, or the reports' list.
        return path;
    }

    /// <summary>Writes an item back to its file (the status changed, the issue known).</summary>
    public static void Write(string path, FlatItem item) => SafeFile.WriteAllText(path, item.ToText(), Utf8); // Data written, reports: a saved report, or the reports' list.

    /// <summary>The items of the folder that wait to be sent (RP-6.7), oldest first by their Created value, each with its path; none when the folder is missing.</summary>
    public static IReadOnlyList<(string Path, FlatItem Item)> Unsent(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return [];
        }

        var unsent = new List<(string Path, FlatItem Item, DateTime Created)>();
        foreach (var path in Directory.EnumerateFiles(folder, "*.json"))
        {
            if (Path.GetFileName(path).Equals(ListConfig.FileName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            FlatItem item;
            try
            {
                item = FlatItem.Parse(File.ReadAllText(path));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                continue;
            }

            if (item.Has(ReportField) && ReportStatus.AwaitsSending(Status(item)))
            {
                unsent.Add((path, item, FieldTypes.ReadDateTime(item.Value(CreatedField)) ?? File.GetCreationTimeUtc(path)));
            }
        }

        return unsent.OrderBy(entry => entry.Created).Select(entry => (entry.Path, entry.Item)).ToList();
    }

    /// <summary>A value set where the item holds one of that name: an item that lacks the field is not given it.</summary>
    private static FlatItem Set(FlatItem item, string field, string value) =>
        item.Has(field) ? item.With(field, JsonValue.Create(value)) : item;

    private static IReadOnlyList<string> Lines(string text) =>
        text.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

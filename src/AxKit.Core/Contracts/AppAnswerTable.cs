namespace AxKit.Core.Contracts;

/// <summary>
/// The contract tables that speak of apps, each by the name of its class without "Table". Every app answers in each: with its
/// rows, with none and the decision that says so, or, while it is planned, with not decided.
/// </summary>
public enum TableOfApps
{
    Window,
    Key,
    File,
    Connection,
    Permission,
    Setting,
    Database,
    Event,
    DeleteMark,
    Number,
    Utility,
}

/// <summary>
/// The apps that have no row of their own in one table. <paramref name="None"/>: those apps; <paramref name="Decision"/>: the
/// decision that says so; <paramref name="Why"/>: what it comes to, in a sentence.
/// </summary>
public sealed record AppAnswerRow(TableOfApps Id, IReadOnlyList<AppId> None, string Decision, string Why);

/// <summary>
/// What a table says of an app it has no row of (src/AxKit.Core/notes/contracts.md), so that no table is silent on an app. A
/// table can stand here in several rows, one for each decision. An app that has neither a row nor a decision is not written
/// here: it is a gap, which the checker of the core names (tools/Core, the law app-answered). A row changes only at the
/// maintainer's yes.
/// </summary>
public static class AppAnswerTable
{
    public static readonly IReadOnlyList<AppAnswerRow> Rows =
    [
        new(TableOfApps.DeleteMark, [
                AppId.Clipboard, AppId.Edit, AppId.File, AppId.Help, AppId.Inbox, AppId.Network, AppId.Open, AppId.Read,
                AppId.Settings, AppId.Terminal, AppId.Utilities,
            ],
            "D-693", "what can carry the mark is a closed list"),
    ];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The apps that have no row in a table",
        ["Table", "Apps", "Decision", "Why"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            string.Join(", ", row.None.Select(app => AppTable.Of(app).Name)),
            row.Decision,
            row.Why,
        ]));
}

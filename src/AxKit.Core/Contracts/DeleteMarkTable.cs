namespace AxKit.Core.Contracts;

/// <summary>What can carry the mark "Ask for the master password before deleting for good".</summary>
public enum Marked
{
    /// <summary>A database of axVault.</summary>
    Database,

    /// <summary>One entry in it.</summary>
    Entry,

    /// <summary>The database axVault keeps the former master passwords in.</summary>
    OldMasterPasswords,
    List,
    Conversation,

    /// <summary>A database of axWorkflow.</summary>
    WorkflowDatabase,

    /// <summary>One workflow in it.</summary>
    Workflow,
}

/// <summary>How the mark stands on something new.</summary>
public enum MarkAt
{
    Off,

    /// <summary>On, and it cannot be taken off.</summary>
    AlwaysOn,
}

/// <summary>One thing that can carry the mark.</summary>
public sealed record DeleteMarkRow(Marked Id, AppId App, MarkAt First);

/// <summary>
/// The mark that asks for the master password before something is deleted for good (src/AxKit.Core/notes/contracts.md). It
/// is asked also while the thing is unlocked, and never for a move to Archived, which can be undone. The user's hands
/// alone set it and take it off. A row changes only at the maintainer's yes.
/// </summary>
public static class DeleteMarkTable
{
    public static readonly IReadOnlyList<DeleteMarkRow> Rows =
    [
        new(Marked.Database, AppId.Vault, MarkAt.Off),
        new(Marked.Entry, AppId.Vault, MarkAt.Off),
        new(Marked.OldMasterPasswords, AppId.Vault, MarkAt.AlwaysOn),
        new(Marked.List, AppId.List, MarkAt.Off),
        new(Marked.Conversation, AppId.Ai, MarkAt.Off),
        new(Marked.WorkflowDatabase, AppId.Workflow, MarkAt.Off),
        new(Marked.Workflow, AppId.Workflow, MarkAt.Off),
    ];

    /// <summary>The row of a thing.</summary>
    public static DeleteMarkRow Of(Marked id) => Rows[(int)id];

    /// <summary>
    /// Whether a delete asks for the master password: one thing that goes by it is marked. <paramref name="goes"/> is all
    /// that goes, the thing itself and everything inside it, each with whether the user marked it: a database with its
    /// entries, a group or a section, which carries no mark, with what is in it. What is unlocked at the time changes nothing.
    /// </summary>
    public static bool AsksForTheMasterPassword(IEnumerable<(DeleteMarkRow Row, bool MarkedByTheUser)> goes, bool forGood) =>
        forGood && goes.Any(one => one.Row.First == MarkAt.AlwaysOn || one.MarkedByTheUser);

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "What can ask for the master password before it is deleted for good",
        ["What", "App", "At first"],
        Rows.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), AppTable.Of(row.App).Name, TablePage.Words(row.First)]));
}

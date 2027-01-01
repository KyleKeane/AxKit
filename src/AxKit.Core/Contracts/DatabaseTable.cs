namespace AxKit.Core.Contracts;

/// <summary>What an encrypted database shows while it is locked. To use anything in it asks for the master password either way.</summary>
public enum DatabaseShows
{
    /// <summary>Its own title alone. The titles in it are encrypted with the rest.</summary>
    Hidden,

    /// <summary>
    /// The titles in it too, which are then kept unencrypted: any program can read them on the disk, and that is said
    /// before it is turned on. Everything else of an entry or a workflow stays encrypted.
    /// </summary>
    Discoverable,
}

/// <summary>
/// The databases of one app. <paramref name="First"/> is how a new one shows; <paramref name="Store"/> the file it is,
/// and <paramref name="Titles"/> where the titles of the discoverable ones are kept.
/// </summary>
public sealed record DatabaseRow(AppId App, DatabaseShows First, FileId Store, FileId Titles);

/// <summary>
/// The apps whose databases are hidden or discoverable, as the user sets each (src/AxKit.Core/notes/contracts.md).
/// Discoverable opens nothing to a program through axKit. Every one takes part in the search its app's key opens, and no
/// switch leaves one out (the maintainer, 2027-01-01). A row changes only at the maintainer's yes.
/// </summary>
public static class DatabaseTable
{
    public static readonly IReadOnlyList<DatabaseRow> Rows =
    [
        new(AppId.Vault, DatabaseShows.Hidden, FileId.VaultDatabases, FileId.VaultTitles),
        new(AppId.Workflow, DatabaseShows.Hidden, FileId.Workflows, FileId.WorkflowTitles),
    ];

    /// <summary>
    /// Whether a database of axVault with fields of these kinds, those in Archived among them, may be unencrypted: only while it holds templates alone.
    /// As soon as a password or a user name is to go in, it is encrypted, before that is written (the maintainer,
    /// 2027-01-01; that it is before, the assistant's). Nothing makes it unencrypted again while it holds one.
    /// </summary>
    public static bool MayBeUnencrypted(IEnumerable<FieldKind> holds) => holds.All(kind => !FieldSwitchTable.Of(kind).Encrypts);

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The databases that are hidden or discoverable",
        ["App", "A new one", "The database", "The titles of the discoverable ones"],
        Rows.Select(row => (IReadOnlyList<string>)
            [AppTable.Of(row.App).Name, TablePage.Words(row.First), FileTable.Of(row.Store).Name, FileTable.Of(row.Titles).Name]));
}

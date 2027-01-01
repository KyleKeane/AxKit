namespace AxKit.Core.Contracts;

/// <summary>What a field of an entry in axVault allows, one switch each.</summary>
public enum FieldSwitch
{
    /// <summary>Copied to the clipboard.</summary>
    Copied,

    /// <summary>Said in a row of a list.</summary>
    SaidInARow,

    /// <summary>Found by a search.</summary>
    Searched,

    /// <summary>Put into the program the user came from.</summary>
    PutIntoAnotherProgram,

    /// <summary>Read by an AI or any other program.</summary>
    ReadByAiAndPrograms,

    /// <summary>Shown in the picture axHelp takes.</summary>
    ShownInAPicture,
}

/// <summary>What kind a field of an entry is: what its switches start on, which of them are locked, and whether its database is encrypted.</summary>
public enum FieldKind
{
    Password,
    UserName,
    Template,
}

/// <summary>How a switch stands in a new field.</summary>
public enum SwitchAt
{
    Off,
    On,

    /// <summary>Off, and it cannot be turned on. The switch is there and says why.</summary>
    LockedOff,
}

/// <summary>
/// One kind of field. <paramref name="First"/> has one value for each <see cref="FieldSwitch"/>, in its order;
/// <paramref name="Encrypts"/> is whether a database that holds one is encrypted (<see cref="DatabaseTable.MayBeUnencrypted"/>).
/// </summary>
public sealed record FieldSwitchRow(FieldKind Id, IReadOnlyList<SwitchAt> First, bool Encrypts)
{
    public SwitchAt At(FieldSwitch one) => First[(int)one];
}

/// <summary>
/// What a change of a field's kind does. <paramref name="EmptiesTheValue"/>: the value goes first, its earlier ones with
/// it, and the user is told before anything changes and can leave it. <paramref name="Switches"/> is how they stand after it.
/// </summary>
public sealed record KindChange(bool EmptiesTheValue, IReadOnlyList<SwitchAt> Switches);

/// <summary>
/// The switches of a field in axVault (src/AxKit.Core/notes/contracts.md). They are kept in the database. No switch opens
/// axVault to a program or to its picture: it is protected, and what is on there counts in no row of
/// <see cref="PermissionTable"/>. A row changes only at the maintainer's yes.
/// </summary>
public static class FieldSwitchTable
{
    public static readonly IReadOnlyList<FieldSwitchRow> Rows =
    [
        new(FieldKind.Password, [SwitchAt.LockedOff, SwitchAt.LockedOff, SwitchAt.Off, SwitchAt.On, SwitchAt.LockedOff, SwitchAt.Off], Encrypts: true),
        new(FieldKind.UserName, [SwitchAt.On, SwitchAt.On, SwitchAt.On, SwitchAt.On, SwitchAt.Off, SwitchAt.Off], Encrypts: true),
        new(FieldKind.Template, [SwitchAt.On, SwitchAt.On, SwitchAt.On, SwitchAt.On, SwitchAt.Off, SwitchAt.Off], Encrypts: false),
    ];

    /// <summary>The row of a kind of field.</summary>
    public static FieldSwitchRow Of(FieldKind id) => Rows[(int)id];

    /// <summary>
    /// The change of a field's kind. A lock is the kind's, so it goes with the password; what was the password goes before
    /// it. No change of kind turns a switch on: one that was locked is off after it, and the user's hands turn it on.
    /// </summary>
    public static KindChange Change(FieldKind from, IReadOnlyList<SwitchAt> now, FieldKind to) => new(
        EmptiesTheValue: from == FieldKind.Password && to != FieldKind.Password,
        Switches: [.. Enum.GetValues<FieldSwitch>().Select(one => After(now[(int)one], Of(to).At(one)))]);

    private static SwitchAt After(SwitchAt now, SwitchAt first) =>
        first == SwitchAt.LockedOff ? SwitchAt.LockedOff
        : now == SwitchAt.On && first == SwitchAt.On ? SwitchAt.On
        : SwitchAt.Off;

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The switches of a field in axVault",
        ["Kind", .. Enum.GetValues<FieldSwitch>().Select(one => TablePage.Words(one)), "Its database is always encrypted"],
        Rows.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), .. row.First.Select(one => TablePage.Words(one)), row.Encrypts ? "yes" : "no"]));
}

namespace AxKit.Core.Reports;

/// <summary>The file of <see cref="ReportWritten"/>: the names, null until the list is kept.</summary>
public sealed class ReportWrittenList
{
    public List<string>? Names { get; set; }
}

/// <summary>
/// The report files axKit's report form wrote (docs/axKit/reports.md RP-6.9; repairs.md R-57), so that the sender
/// sends those and no other: an item file that is not on the list stays in the reports folder and never goes out
/// with the user's next report. The list is a plain file (bundle AX-5.6): what it names is sent.
/// Each report is on the list twice: by its file's name, and by the id the form wrote into the file
/// (<see cref="ReportFiles.IdKey"/>, an entry that starts with <see cref="IdMark"/>, which no file name can). Not by
/// content: a report the user changed in axTask is still theirs, and by its id it stays so when axTask renamed its
/// file with its title. The list is "not kept yet" until the first report this version saves, so that a report an
/// earlier version saved and could not send is not left behind: until then the sender sends as it did, and the first
/// save takes the reports that wait at that moment onto the list, by name alone, since they carry no id. Tested in
/// <c>tests/AxKit.Tests/ReportSenderTests</c>.
/// </summary>
public static class ReportWritten
{
    /// <summary>What an id's entry of the list starts with; a colon, so that it is no file's name.</summary>
    public const string IdMark = "id:";

    /// <summary>The list's entries, in lower case: file names and ids; null while the list is not kept yet (no file, or a file without names).</summary>
    public static IReadOnlyList<string>? Names(string file) => Names(file, toChange: false);

    /// <summary>
    /// <see cref="Names(string)"/>, the file loaded with this window's view of it when the list is changed and saved
    /// next (<see cref="Add"/>), read without it when it is only looked at (R-62, <see cref="SettingsFile.Read{T}"/>).
    /// </summary>
    private static IReadOnlyList<string>? Names(string file, bool toChange)
    {
        var list = toChange ? SettingsFile.Load<ReportWrittenList>(file, out _) : SettingsFile.Read<ReportWrittenList>(file, out _, out _);
        return list.Names?.Where(name => name is not null).Select(name => name.ToLowerInvariant()).ToList();
    }

    /// <summary>
    /// Whether a report file is one the form wrote: the list is not kept yet, or its name is on the list, or the id
    /// it carries is (<paramref name="id"/>, <see cref="ReportFiles.IdOf"/>; null for a file without one).
    /// </summary>
    public static bool Holds(IReadOnlyList<string>? names, string path, string? id) =>
        names is null
        || names.Contains(Path.GetFileName(path).ToLowerInvariant())
        || (id is not null && names.Contains(IdMark + id.ToLowerInvariant()));

    /// <summary>
    /// A report file's name and its id put on the list, before the file itself is written
    /// (<see cref="ReportFiles.Save"/>). The first time, the list starts with the reports that wait in
    /// <paramref name="folder"/> at that moment (those an earlier version saved). Throws as
    /// <see cref="File.WriteAllText(string, string)"/> does.
    /// </summary>
    public static void Add(string file, string path, string folder, string id)
    {
        var names = Names(file, toChange: true)?.ToList()
            ?? ReportFiles.Unsent(folder).Select(unsent => Path.GetFileName(unsent.Path).ToLowerInvariant()).ToList();
        foreach (var entry in new[] { Path.GetFileName(path).ToLowerInvariant(), IdMark + id.ToLowerInvariant() })
        {
            if (!names.Contains(entry))
            {
                names.Add(entry);
            }
        }

        SettingsFile.Save(file, new ReportWrittenList { Names = names });
    }

    /// <summary>What the user is told beside what was sent (RP-6.9); empty when every waiting file was the form's.</summary>
    public static string NotSentSentence(int count) => count switch
    {
        0 => string.Empty,
        1 => "1 file in the reports folder was not written by axKit's report form and was not sent.",
        _ => $"{count} files in the reports folder were not written by axKit's report form and were not sent.",
    };
}

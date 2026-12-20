namespace AxFile.Core;

/// <summary>One completion of a typed path: the text the field takes ("C:\Windows\", with a backslash after a folder), the label said with it ("Windows, folder") and the entry's name alone, which the label starts with ("Windows"; empty when not known), so that "bookmark" can be said after it as a row of the folder list says it (AF-3.9).</summary>
public sealed record Completion(string Text, string Label, string Name = "")
{
    /// <summary>The label, with "bookmark" right after the name when the entry is one, as <see cref="Entry.RowLabel"/> does: "Windows, bookmark, folder".</summary>
    public string LabelFor(bool bookmark) =>
        bookmark && Name.Length > 0 && Label.StartsWith(Name, StringComparison.Ordinal) ? Name + ", bookmark" + Label[Name.Length..] : Label;
}

/// <summary>
/// Completion in the address field and Move to folder's field (SPEC.md AF-3.3, AF-D12): the typed text split into a folder and the start of a
/// name, the entries of that folder whose names start with it, in the list's order, and the text one level back
/// (<see cref="BackALevel"/>). Pure apart from the read.
/// </summary>
public static class PathCompletion
{
    /// <summary>
    /// The folder a typed text completes in and the start of a name: "C:\Us" is C:\ and "Us"; environment variables are
    /// expanded; a text without a backslash is a name in <paramref name="shown"/>, the folder shown, and a relative
    /// folder is taken from there too. A null folder means the drives, for an empty text or at This PC.
    /// </summary>
    public static (string? Folder, string Start) Split(string typed, string? shown)
    {
        var text = Environment.ExpandEnvironmentVariables(typed.Trim().Trim('"')).Replace('/', '\\');
        var here = shown is null || FolderListing.IsThisPC(shown) ? null : shown;
        var cut = text.LastIndexOf('\\');
        if (cut < 0)
        {
            // An empty text is the drives, the level above every drive's root that Alt+Left reaches (AF-3.3); "C:"
            // alone is the start of a drive's root, as is any text at This PC.
            return (text.Length == 0 || text.Length == 2 && text[1] == ':' ? null : here, text);
        }

        var folder = text[..(cut + 1)];
        if (!Path.IsPathRooted(folder))
        {
            if (here is null)
            {
                return (null, text);
            }

            folder = Path.Combine(here, folder);
        }

        return (folder, text[(cut + 1)..]);
    }

    /// <summary>
    /// The completions of <paramref name="start"/> in <paramref name="folder"/>: its entries whose names start with it,
    /// any case, folders first in natural order, hidden and period-named entries as the list shows them (AF-2.2); for a
    /// null folder, the ready drives whose root starts with it ("C:\", "Local Disk (C:), drive"). Empty when the folder
    /// cannot be read.
    /// </summary>
    public static IReadOnlyList<Completion> Candidates(string? folder, string start, bool showHidden, bool showDotFiles)
    {
        if (folder is null)
        {
            return FolderListing.Drives(askNetworkDrives: true)
                .Where(drive => drive.Path.StartsWith(start, StringComparison.OrdinalIgnoreCase))
                .Select(drive => new Completion(drive.Path, drive.Label, drive.Name))
                .ToList();
        }

        IReadOnlyList<Entry> entries;
        try
        {
            entries = FolderListing.Read(folder, showHidden, showDotFiles).Entries;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return [];
        }

        var prefix = folder.EndsWith('\\') ? folder : folder + "\\";
        return entries
            .Where(entry => entry.Name.StartsWith(start, StringComparison.OrdinalIgnoreCase))
            .Select(entry => new Completion(prefix + entry.Name + (entry.IsFolder ? "\\" : string.Empty), entry.Label, entry.Name))
            .ToList();
    }

    /// <summary>"Windows, folder, 2 of 5": what a completion says when the field takes it; "Windows, bookmark, folder, 2 of 5" for a bookmark (AF-3.9).</summary>
    public static string Spoken(Completion completion, int index, int count, bool bookmark = false) => $"{completion.LabelFor(bookmark)}, {index + 1} of {count}";

    /// <summary>"Windows, folder": what Alt+Right says of the entry it goes into, its name and kind without the place among the matches, never a path (the maintainer's word of 2026-12-19); "bookmark" after the name for a bookmark.</summary>
    public static string SpokenInto(Completion completion, bool bookmark = false) => completion.LabelFor(bookmark);

    /// <summary>What Alt+Left says when it leaves the field empty: an empty field completes among the drives.</summary>
    public const string DrivesWord = "Drives";

    /// <summary>
    /// Alt+Left in the field (AF-3.3): the text one level back, cut in the text alone, no folder read, and the word said
    /// for it, the name of the folder the new text ends in ("sam", "C:" for a drive's root, a variable as typed,
    /// <see cref="DrivesWord"/> for the empty field). <c>C:\Work\sam\Doc</c> becomes <c>C:\Work\sam\</c>; a text
    /// ending in a backslash loses that folder too, <c>C:\Work\sam\</c> becoming <c>C:\Work\</c>; a drive's root and a
    /// text without a backslash become empty; an environment variable is one part, <c>%USERPROFILE%\Downloads\</c>
    /// becoming <c>%USERPROFILE%\</c>, then empty; a network path keeps its server and share together,
    /// <c>\\server\share\folder\</c> becoming <c>\\server\share\</c>, then empty, never <c>\\server\</c>, which Windows
    /// cannot list. Null for an empty text: there is no level back, and the field sounds the edge.
    /// </summary>
    public static (string Text, string Said)? BackALevel(string typed)
    {
        var text = typed.Trim().Trim('"').Replace('/', '\\');
        if (text.Length == 0)
        {
            return null;
        }

        // The folder the text ends in goes with the backslash after it; then the name after the last backslash.
        var body = text.EndsWith('\\') ? text[..^1] : text;
        var cut = body.LastIndexOf('\\');
        var back = cut < 0 ? string.Empty : body[..(cut + 1)];

        // A network path below its share: "\\server\" and "\\" are no folder, so the share's level is the last.
        if (text.StartsWith(@"\\", StringComparison.Ordinal) && (back.Length <= 2 || back[2..].Count(c => c == '\\') < 2))
        {
            back = string.Empty;
        }

        if (back.Length == 0)
        {
            return (string.Empty, DrivesWord);
        }

        var folder = back.TrimEnd('\\');
        var name = folder[(folder.LastIndexOf('\\') + 1)..];
        return (back, name.Length > 0 ? name : back);
    }
}

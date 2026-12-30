using System.Text.Json.Nodes;

namespace AxKit.Core;

/// <summary>
/// A template as the windows use it (SPEC.md TP-2.2): its name, the text that is put in, the places inside axKit it
/// also shows in (the titles of its checked fields), and its file.
/// </summary>
public sealed record Template(string Title, string Text, IReadOnlyList<string> ShowsIn, string Path)
{
    /// <summary>
    /// Whether the template shows in the command palette of the app of this name: checked for it, for a name the app
    /// had before (<see cref="Dispatch.FormerNamesOf"/>, AX-1.1a: a template checked for axClaude shows in axChatCloud,
    /// since the folder's configuration keeps the old check beside the new one and takes no field away), or for every
    /// axKit app (TP-5.1).
    /// </summary>
    public bool ShowsInApp(string app) =>
        ShowsIn.Contains(TemplateStore.EveryAppField, StringComparer.OrdinalIgnoreCase) || ShowsIn.Contains(app, StringComparer.OrdinalIgnoreCase)
        || (Dispatch.ByName(app) is { } known && Dispatch.FormerNamesOf(known).Any(former => ShowsIn.Contains(former, StringComparer.OrdinalIgnoreCase)));
}

/// <summary>
/// A file of the templates' folder as the browser holds it: its path, its text as it was read (null when it could
/// not be), and its item (null when the text is none: TP-2.4, "not a template").
/// </summary>
public sealed record TemplateFile(string Path, string? Text, FlatItem? Item)
{
    /// <summary>The template's name: the item's Title, or the file's name where it has none or is no item.</summary>
    public string Title => Item is { Title.Length: > 0 } item ? item.Title : System.IO.Path.GetFileNameWithoutExtension(Path);
}

/// <summary>The folder as the browser holds it: the configuration its items are read through, and its item files in the order of their names.</summary>
public sealed record TemplateList(ListConfig Config, IReadOnlyList<TemplateFile> Files);

/// <summary>What a folder of templates holds: the templates in the order of their names, and the names of the files that are none (TP-2.4).</summary>
public sealed record TemplateFolder(IReadOnlyList<Template> Templates, IReadOnlyList<string> NotTemplates);

/// <summary>
/// The templates' folder as a list of the bundle's item format (SPEC.md TP-2; docs/axKit/item-apps.md IA-4,
/// docs/axTask/forms-framework.md sections 11 and 13): its <c>list.json</c> names the fields of a template, and
/// every other <c>.json</c> file is one template, an item read through it (<see cref="ListConfig"/>,
/// <see cref="FlatItem"/>). A template's fields are its Title, its <see cref="TextField"/>, and one check for each
/// place it also shows inside axKit: <see cref="EveryAppField"/>, then one for each app, by the app's name. Nothing
/// here knows a window; the windows read and write through it.
/// </summary>
public static class TemplateStore
{
    /// <summary>The field that holds what is put in.</summary>
    public const string TextField = "Text";

    /// <summary>
    /// The check that showed a template in every axKit app's command palette, retired (the maintainer, 2026-11-23:
    /// "every axkit app should be a button that checks all items in the list of checkboxes"): the form's Check all does
    /// it. A template whose file still has it checked shows in every app; the folder's configuration loses it.
    /// </summary>
    public const string EveryAppField = "Every axKit app";

    /// <summary>The path of the folder's configuration.</summary>
    public static string ConfigurationPath(string folder) => Path.Combine(folder, ListConfig.FileName);

    /// <summary>The fields a template has, in the form's order: the text, then one check for each app named.</summary>
    public static IReadOnlyList<ItemField> Fields(IEnumerable<string> apps) =>
    [
        new ItemField(TextField, FieldTypes.LongText, FieldTypes.Empty(FieldTypes.LongText), []),
        .. apps.Select(app => new ItemField(app, FieldTypes.Check, FieldTypes.Empty(FieldTypes.Check), [])),
    ];

    /// <summary>
    /// The folder's configuration as it should be written, or null when the one there has every field already
    /// (TP-2.1): made new when there is none; a field a newer version brings (a new app's check) added after the
    /// ones there; no field taken away but the retired <see cref="EveryAppField"/>, so that what the user added in
    /// axJSON stays. A configuration that does not read is left alone: null, and the templates are read as plain
    /// items until the user mends it.
    /// </summary>
    public static string? ConfigurationToWrite(string? existing, IEnumerable<string> apps)
    {
        var wanted = Fields(apps);
        if (existing is null)
        {
            return ListConfig.New(wanted).ToText();
        }

        ListConfig config;
        try
        {
            config = ListConfig.Parse(existing);
        }
        catch (InvalidDataException)
        {
            return null;
        }

        // A configuration with something passed over (AF-11.7) is the user's to mend first: nothing writes a file
        // again at every start, which no one asked for, while the user is mending it.
        if (config.Problems.Count > 0)
        {
            return null;
        }

        var missing = wanted.Where(field => config.IndexOf(field.Title) < 0).ToList();
        var retired = config.IndexOf(EveryAppField) >= 0;
        return missing.Count == 0 && !retired
            ? null
            : config.WithItemFields([.. config.ItemFields.Where(field => field.Title != EveryAppField), .. missing]).ToText();
    }

    /// <summary>The configuration in a text, or the one a folder without a readable file gets: the fields for no app.</summary>
    public static ListConfig Configuration(string? text)
    {
        if (text is not null)
        {
            try
            {
                return ListConfig.Parse(text);
            }
            catch (InvalidDataException)
            {
                // Read as below: the Title and the Text still show.
            }
        }

        return ListConfig.New(Fields([]));
    }

    /// <summary>A template from its file's text, or null when the text is no item (TP-2.4).</summary>
    public static Template? Parse(string path, string text)
    {
        FlatItem item;
        try
        {
            item = FlatItem.Parse(text);
        }
        catch (InvalidDataException)
        {
            return null;
        }

        var title = item.Title.Length > 0 ? item.Title : System.IO.Path.GetFileNameWithoutExtension(path);
        var showsIn = item.Values
            .Where(pair => FieldTypes.IsTrue(pair.Value))
            .Select(pair => pair.Key)
            .ToList();
        return new Template(title, item.Text(TextField), showsIn, path);
    }

    /// <summary>
    /// Every item file of the folder as the browser shows it (TP-8.2), in the order of the names: the file's text
    /// and its item, or neither for a file that could not be read and no item for one that is none. Reads the
    /// disk: call it off the UI thread. A folder that is not there holds nothing.
    /// </summary>
    public static IReadOnlyList<TemplateFile> Files(string folder)
    {
        var files = new List<TemplateFile>();
        if (!Directory.Exists(folder))
        {
            return files;
        }

        foreach (var path in Directory.GetFiles(folder, "*.json"))
        {
            if (string.Equals(System.IO.Path.GetFileName(path), ListConfig.FileName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? text = null;
            FlatItem? item = null;
            try
            {
                text = TextDocument.Read(path).Text;
                item = FlatItem.Parse(text);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException)
            {
                // Listed as no template (TP-2.4): the text when it was read, no item. InvalidOperationException is
                // TextDocument.Read's word for a file that is no text or too large; uncaught, one such file in the
                // folder would take every template away without a word.
            }

            files.Add(new TemplateFile(path, text, item));
        }

        files.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Title, b.Title));
        return files;
    }

    /// <summary>The folder's Archive (TP-D9, 2026-11-24): where a deleted template goes, as axTask's Archive; a folder inside the templates' folder, which neither the browser nor the launcher reads.</summary>
    public static string ArchiveFolder(string folder) => System.IO.Path.Combine(folder, "Archive");

    /// <summary>
    /// Every template of the folder (TP-2.1), in the order of their names, and the files that are none. Reads the
    /// disk: call it off the UI thread.
    /// </summary>
    public static TemplateFolder Read(string folder)
    {
        var files = Files(folder);
        return new TemplateFolder(
            [.. files.Where(file => file.Item is not null).Select(file => Parse(file.Path, file.Text!)!)],
            [.. files.Where(file => file.Item is null).Select(file => file.Title)]);
    }

    /// <summary>
    /// The apps that get a check of their own (TP-2.2, TP-5.2), by name, in the bundle's order: the ones whose window
    /// has a field or a text that Actions, Insert template puts a template into (the editors, the conversation windows),
    /// and the ones whose forms are where text is written (axTask, axPass, axMCP; the maintainer's answer of
    /// 2026-11-24, "Insert template in forms too"), where Shift+F10 in a form's field lists the templates (TP-5.5); a
    /// form of any app here has that menu. A new one says so on its line of <see cref="Dispatch.Apps"/>
    /// (<see cref="App.TemplateCheck"/>), the one place the list is read from; the folder's configuration gains its check the
    /// next time axTemplate reads it (<see cref="ConfigurationToWrite"/>). Other notices' fields are reached by the launcher.
    /// </summary>
    public static readonly IReadOnlyList<string> AppsWithField = [.. Dispatch.Apps.Where(app => app.TemplateCheck).Select(app => app.Name)];

    /// <summary>
    /// The folder made ready and read (TP-2.1, TP-2.5): made when it is not there, its configuration written when
    /// there is none and given the fields a newer version brings, then every item file. Reads and writes the disk:
    /// call it off the UI thread.
    /// </summary>
    public static TemplateList Open(string folder)
    {
        // Not in a run through axKit Tools the user was not asked about, nor at a place no tool reaches (ToolDoor):
        // the folder is read as it is, and made and given its configuration the next time the user opens it himself.
        var path = ConfigurationPath(folder);
        if (!ToolDoor.Skips(folder, path))
        {
            Directory.CreateDirectory(folder); // Data written, item-lists: the templates folder and its list.
        }

        string? existing;
        try
        {
            existing = Changes.ReadOrNull(path);
        }
        catch (InvalidOperationException)
        {
            // A configuration that is no text (TextDocument.Read's word for it) is one that does not read: left as
            // it is on disk, nothing written over it, and the templates read through the fields for no app.
            return new TemplateList(Configuration(null), Files(folder));
        }

        if (ConfigurationToWrite(existing, AppsWithField) is { } text && !ToolDoor.Skips(folder, path))
        {
            Changes.Apply([FileChange.Write(path, existing, text)]); // Data written, item-lists: the templates folder and its list.
            existing = text;
        }

        return new TemplateList(Configuration(existing), Files(folder));
    }

    /// <summary>Whether a step moves a file between two folders (a template into the Archive, TP-D9): its undo is read from the disk again, not worked out by <see cref="After"/>.</summary>
    public static bool MovesAcrossFolders(IReadOnlyList<FileChange> parts) =>
        parts.Any(part => part.IsMove && !SameFolder(part.Path, part.To!));

    private static bool SameFolder(string a, string b) =>
        string.Equals(System.IO.Path.GetDirectoryName(a), System.IO.Path.GetDirectoryName(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The files as they are after a change the browser made itself, or after its undo, without reading the disk
    /// again: a file written is read from its new text, one removed is gone, one moved has its new path.
    /// </summary>
    public static IReadOnlyList<TemplateFile> After(IReadOnlyList<TemplateFile> files, IReadOnlyList<FileChange> parts, bool undone = false)
    {
        var now = files.ToDictionary(file => file.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var part in undone ? parts.Reverse() : parts)
        {
            if (part.IsMove)
            {
                var (from, to) = undone ? (part.To!, part.Path) : (part.Path, part.To!);
                // A move out of the folder (into the Archive, TP-D9) leaves the list; the window reads the folder again
                // for a move back in, since what was moved away is not held here (MovesAcrossFolders).
                if (now.Remove(from, out var moved) && SameFolder(from, to))
                {
                    now[to] = moved with { Path = to };
                }

                continue;
            }

            var text = undone ? part.Before : part.After;
            if (text is null)
            {
                now.Remove(part.Path);
                continue;
            }

            FlatItem? item = null;
            try
            {
                item = FlatItem.Parse(text);
            }
            catch (InvalidDataException)
            {
                // No template, as a file read from the disk that is no item.
            }

            now[part.Path] = new TemplateFile(part.Path, text, item);
        }

        var list = now.Values.ToList();
        list.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Title, b.Title));
        return list;
    }

    /// <summary>
    /// Why a name cannot be a template's (TP-8.4): empty, or one a template of the folder has already, case
    /// ignored; null when it can. <paramref name="own"/> is the name of the template being renamed, which it may keep.
    /// </summary>
    public static string? NameRefused(string name, IEnumerable<string> names, string? own = null)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return "Type the template's name";
        }

        return !string.Equals(trimmed, own, StringComparison.OrdinalIgnoreCase) && names.Any(other => string.Equals(other, trimmed, StringComparison.OrdinalIgnoreCase))
            ? $"There is a template called {trimmed} already"
            : null;
    }

    /// <summary>
    /// How many Left keys set the caret after a paste in another program (TP-2.3, TP-D5): one for every character
    /// of the text after the caret's place as a person counts them, a line ending counting as one, and so do an
    /// emoji of two units, a letter with the accent written after it and signs joined into one (a text element;
    /// counted in units, the caret would go one place too far for each emoji in the tail).
    /// </summary>
    public static int LeftKeys(TemplateText made)
    {
        var tail = made.Text[Math.Clamp(made.Caret, 0, made.Text.Length)..];
        return new System.Globalization.StringInfo(tail.ReplaceLineEndings("\n")).LengthInTextElements;
    }

    /// <summary>
    /// The text to paste with the caret's mark left in its place (TP-2.3, TP-D10): it is found after the paste,
    /// searched back from the caret, and deleted, which leaves the caret there. Null when the caret ends the text
    /// (nothing to place) or when the text after it holds the mark itself (from the clipboard or the selection),
    /// which the search back would find first: then the Left keys place it.
    /// </summary>
    public static string? WithCaretMark(TemplateText made)
    {
        if (made.Caret >= made.Text.Length)
        {
            return null;
        }

        var caret = Math.Max(made.Caret, 0);
        return made.Text[caret..].Contains(TextTemplate.CaretMark, StringComparison.Ordinal) ? null : made.Text.Insert(caret, TextTemplate.CaretMark);
    }

    /// <summary>What is said of a template whose text makes nothing to copy or put in: the clipboard takes no empty text (TP-4.7, TP-8.4).</summary>
    public static string NoTextYet(string title) => $"{title} has no text yet";

    /// <summary>The value of a check as the item's file holds it.</summary>
    public static JsonNode Checked(bool value) => JsonValue.Create(value);
}

using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Forms;
using AxTemplate.Core;
using static AxKit.Forms.User32;

namespace AxTemplate;

/// <summary>
/// A form of a new template asked for by the launcher's New template from the selected text or word (SPEC.md TP-4.11):
/// its Text, the window the front goes back to when it ends (0 for none), and the templates' folder as it was read
/// before the window was made (<see cref="BrowserForm.ReadForQuickAdd"/>), or what that read threw.
/// </summary>
public sealed record QuickAdd(string Text, nint Back)
{
    /// <summary>The folder as read before the window was made; null when the read failed.</summary>
    public TemplateList? Folder { get; init; }

    /// <summary>What the read of the folder threw; null when it was read.</summary>
    public Exception? ReadFailure { get; init; }
}

/// <summary>
/// axTemplate's browser (SPEC.md TP-8): the templates as one level of the bundle's item window
/// (<see cref="ItemForm"/>), each row a template's name, and the pane of its fields beside it: Title, Text and the
/// checks of the places it also shows in. Everything of the navigator (the keys, the selection, filter and sort,
/// the Context menu, the form of a field) is the item window's; this class reads the folder
/// (<see cref="TemplateStore"/>) and writes the changes, each one a <see cref="Step"/> that Ctrl+Z takes back.
/// Making, renaming, changing and deleting a template are never run through axKit Tools (TP-D7): their menu items are
/// withheld from axKit Tools, and a key is never theirs.
/// </summary>
public sealed class BrowserForm : ItemForm
{
    /// <summary>
    /// A form of a new template that the launcher's New template from the selected text or word opens (TP-4.11), held
    /// until the form ends: the template's Text, and the window of the program the user was in, which gets the front
    /// back (0 for none). Null for the browser's own start.
    /// </summary>
    private QuickAdd? _quick;

    /// <summary>Whether that form has been opened (or the folder's read failed before it could be): its end is the window's.</summary>
    private bool _quickOpened;

    /// <summary>The window of New template from the text is the answer to his own key: the word Attention is never said before its form (TP-4.11, bundle AX-6.4); the browser of a plain start, and one he chose to stay in, says it as every window.</summary>
    protected override bool OpenedByGlobalKey => _quick is not null && !_stay;

    /// <summary>Add and stay in Templates was pressed in that form: the window stays, an ordinary browser.</summary>
    private bool _stay;

    /// <summary>What Add and stay in Templates added ("Added Thanks"), said once the focus is in the list, after NVDA has read it as a window's list at its opening.</summary>
    private string? _saidAfterStay;

    /// <summary>
    /// The window's title while it is only the form of a new template from the text (TP-4.11): what it is for Alt+Tab
    /// and NVDA's title key, without "New template", which the form's own opening says.
    /// </summary>
    private const string QuickTitle = "Template from your text";

    private readonly string _folder;
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _listMenu = new("&List");
    private readonly ToolStripMenuItem _templateMenu = new("&Template");
    private readonly ToolStripMenuItem _fieldMenu = new("Fiel&d");
    /// <summary>The changes Ctrl+Z can take back, fifty at most, the oldest dropped.</summary>
    private readonly StepHistory _undo = new(50);

    private ListConfig _config = TemplateStore.Configuration(null);
    private IReadOnlyList<TemplateFile> _files = [];

    /// <summary>Whether the folder has been read once: until then the empty list says that it is being read.</summary>
    private bool _read;

    /// <param name="quick">The launcher's New template from the selected text or word (TP-4.11), the folder read already: the window comes up already in the form of a new template with this text (or in the error of the read), and the form's end closes it; null for the browser's own start.</param>
    public BrowserForm(TemplateSettings settings, string? settingsError, QuickAdd? quick = null)
        : base(AxTemplateApp.Name, settings, TemplateSettings.DefaultPath, settingsError)
    {
        _quick = quick;
        _folder = AppPaths.TemplatesRoot;
        if (quick?.Folder is { } read)
        {
            (_config, _files, _read) = (read.Config, read.Files, true);
        }
        else if (quick is not null)
        {
            // The read failed: the error stands in the form's place as the window opens (OnLoad).
            _read = true;
        }

        // ---- menus and keys: one command list (docs/axKit/app-kit.md AK-2), each key from the tables (TP-7.1) ----
        // The shared keys (ItemKeys) are ItemForm's commands, registered after these by PlaceControls; the items here
        // for them only show them. F5 is this window's own: the folder is read again off the UI thread (TP-8.5).
        var session = new ToolStripMenuItem("&Session");
        Add(session, new Command("&Refresh", ItemKeys.Refresh, () => Do(() => ReadFolderAsync(SelectedKey(), announce: true))) { When = NotRenaming, Mark = CommandMark.Read });
        session.DropDownItems.Add(CreateShowInMenu("Show the templates' folder &in",
            Item("File &Explorer", () => OpenInExplorer(_folder), Keys.None, CommandMark.Open), () => _folder, FolderMissing));
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(CreateExitItem());

        var actions = new ToolStripMenuItem("");
        actions.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("&New template...", NewItem, ItemKeys.New, CommandMark.Change), WithheldReason.Template));
        actions.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("&Undo", Undo, ItemKeys.Undo, CommandMark.Change), WithheldReason.Template));
        actions.DropDownItems.Add(new ToolStripSeparator());
        actions.DropDownItems.Add(Item("Select &all", SelectAllRows, SelectionKeys.SelectAll, CommandMark.Change));
        actions.DropDownItems.Add(Item("&Deselect all", SelectNoRows, SelectionKeys.SelectNone, CommandMark.Change));


        // Context acts on what the keys act on (AX-8.16): while templates are selected Archive acts on them, and an item
        // for the template you are on alone (ForOneRow) is there and unavailable.
        _templateMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("&Open its form", OpenFormOfSelected, ItemKeys.Open, CommandMark.Open)));
        // Act, as every copy is: it writes the user's clipboard (docs/axKit/mcp.md MC-D7; CommandMarkTests). And never
        // for axKit Tools, as the other commands on a template (TP-D7): a tool has no use for the user's clipboard.
        CommandPalette.ForOneRow(CommandPalette.NeverForAxKitTools(Add(_templateMenu, new Command("&Copy its text", BundleKeys.MainAction, CopySelected) { When = NotRenaming, Mark = CommandMark.Act }), WithheldReason.Template));
        CommandPalette.ForOneRow(Add(_templateMenu, new Command("Open its file in ax&JSON", AxTemplateKeys.OpenInJson, OpenInJson) { When = NotRenaming, Mark = CommandMark.Open }));
        _templateMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("Read in &full", ReadAll, ItemKeys.ReadAll, CommandMark.Read)));
        _templateMenu.DropDownItems.Add(new ToolStripSeparator());
        _templateMenu.DropDownItems.Add(CommandPalette.ForOneRow(CommandPalette.NeverForAxKitTools(Item("&Rename", RenameSelected, ItemKeys.Rename, CommandMark.Change), WithheldReason.Template)));
        _templateMenu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("Ar&chive", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act), WithheldReason.Template));
        _templateMenu.DropDownItems.Add(new ToolStripSeparator());
        _templateMenu.DropDownItems.Add(Item("Se&lect or deselect", SelectRow, SelectionKeys.Select, CommandMark.Change));
        _templateMenu.DropDownItems.Add(Item("Select to &here", SelectToHere, SelectionKeys.SelectTo, CommandMark.Change));

        _fieldMenu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("&Change...", OpenFormAtField, ItemKeys.Open, CommandMark.Change), WithheldReason.Template));
        _fieldMenu.DropDownItems.Add(Item("&Read in full", ReadAll, ItemKeys.ReadAll, CommandMark.Read));

        var options = new ToolStripMenuItem("&Options");
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, HelpText.ResourcesLabel, HelpText.Resources);

        PlaceMenuBar(_menu, session, actions, new ToolStripMenuItem(), CreateContextMenu(_listMenu, _templateMenu, _fieldMenu), options, help);
        PlaceControls(_menu);
        Fill(select: null);
        if (quick is null)
        {
            Do(() => ReadFolderAsync(select: null, announce: false));
        }
    }

    /// <summary>
    /// TP-4.11: the templates' folder read for the form of a new template from the text, before its window is made, so
    /// that the window comes up already in the form and nothing of the browser is shown or read first. The launcher
    /// calls it off its window's thread; what the read throws is kept, and the window shows it in the form's place.
    /// </summary>
    public static QuickAdd ReadForQuickAdd(string text, nint back)
    {
        try
        {
            return new QuickAdd(text, back) { Folder = TemplateStore.Open(AppPaths.TemplatesRoot) };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
            // Everything a read of a file throws, as ReadFolderAsync catches it.
            return new QuickAdd(text, back) { ReadFailure = ex };
        }
    }

    /// <summary>
    /// TP-4.11: a window made for the form of a new template from the text opens in that form, before it is first
    /// shown: the focus waits in the form's first field (a control selected before the showing is the one the window
    /// focuses as it is activated), so that NVDA reads the window's title, then the name field, then the form's own
    /// words, and never the list. A folder that could not be read shows its error in the form's place.
    /// </summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_quick is not { } quick || _quickOpened)
        {
            return;
        }

        _quickOpened = true;
        if (quick.ReadFailure is { } failure)
        {
            Failed("The folder could not be read", failure, "The templates' folder could not be read: " + failure.Message);
            return;
        }

        OpenQuickForm(quick.Text);
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    protected override IEnumerable<string> DiagnosticsLines => [$"Templates: {_files.Count(file => file.Item is not null)}, files that are none: {_files.Count(file => file.Item is null)}"];

    protected override IReadOnlyList<string> RestartArguments() => [Dispatch.AxTemplate];

    /// <summary>TP-8.5: back in this window, the folder is read again, and shown again only when it changed (an edit in axJSON, the launcher's nothing).</summary>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (_read && Working is null && !NoticeOpen && NotRenaming())
        {
            Do(() => ReadFolderAsync(SelectedKey(), announce: false, onlyWhenChanged: true));
        }
    }

    // ---- the folder (TP-2.5, TP-8.5) ----

    /// <summary>
    /// The folder made ready and read off the UI thread, then shown with the selection on <paramref name="select"/>.
    /// The navigator's read (<see cref="ItemForm.BeginRead"/>): a later read wins over one still under way.
    /// </summary>
    private async Task ReadFolderAsync(string? select, bool announce, bool onlyWhenChanged = false)
    {
        var read = BeginRead();
        TemplateList list;
        try
        {
            var folder = _folder;
            list = await Task.Run(() => TemplateStore.Open(folder));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
            // Everything a read of a file throws (TextDocument.Read's InvalidOperationException for one that is no
            // text among it): the window says it and shows what it has, never an empty list without a word.
            if (EndRead(read))
            {
                _read = true;
                Fill(select);
                Failed("The folder could not be read", ex, "The templates' folder could not be read: " + ex.Message);
            }

            return;
        }

        if (!EndRead(read))
        {
            return;
        }

        var same = _read && list.Config.ToText() == _config.ToText()
            && list.Files.Select(file => (file.Path, file.Text)).SequenceEqual(_files.Select(file => (file.Path, file.Text)));
        (_config, _files, _read) = (list.Config, list.Files, true);
        if (onlyWhenChanged && same)
        {
            // Nothing changed: the list is left as it is, so that nothing is read out again on coming back.
            return;
        }

        Fill(select);
        if (announce)
        {
            Announce("Refreshed: " + Navigator.AccessibleName, true);
        }
    }

    protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel()
    {
        var rows = _files
            .Select(file => new ItemRow(false, file.Path, file.Title, file.Item is null ? file.Title + ", not a template" : file.Title, file))
            .ToList();
        var count = _files.Count(file => file.Item is not null);
        // TP-4.11: while the window is only the form of a new template from the text, its title says so; Add and stay
        // in Templates makes it the browser's.
        var title = _quick is not null && !_stay ? new Opened(QuickTitle) : new Opened("Templates", _folder);
        return (rows, $"Templates, {count} {(count == 1 ? "template" : "templates")}", title, _folder);
    }

    protected override string? EmptyLine => _read ? $"No templates yet: {BundleKeys.Text(ItemKeys.New)} makes one" : "Reading the templates";

    /// <summary>What a file that is no template is said to be, its key from the table.</summary>
    private static string NotATemplate => $"Not a template: {BundleKeys.Text(AxTemplateKeys.OpenInJson)} opens the file in axJSON to mend";

    /// <summary>One level without sections: Ctrl+Shift+N, Ctrl+Up and Ctrl+Down have nothing to do here, and are no commands of this window.</summary>
    protected override IReadOnlyCollection<Keys> KeysWithoutUse => AxTemplateKeys.WithoutUse;

    protected override void NewList()
    {
    }

    protected override bool HasSelection => true;

    protected override string RowNoun => "template";

    // ---- the fields (TP-8.3) ----

    protected override ItemDetail DetailOf(ItemRow? row)
    {
        switch (row)
        {
            case { Tag: TemplateFile { Item: { } item } file }:
                var shown = ItemView.Of(item, _config);
                return new ItemDetail("Fields of " + row.Name, file.Path, ItemView.Document(shown),
                    shown.KeptLine is { } kept ? [new ItemDetailLine(kept)] : [], file);
            case { Tag: TemplateFile file }:
                return new ItemDetail("Details of " + row.Name, file.Path, null,
                [
                    new ItemDetailLine(row.Label),
                    new ItemDetailLine(file.Text is null
                        ? "The file could not be read: F5 reads the folder again"
                        : $"The file is JSON that is not an item, or not JSON: {BundleKeys.Text(AxTemplateKeys.OpenInJson)} in the navigator opens it in axJSON to mend"),
                ]);
            default:
                return new ItemDetail("Details, nothing selected", null, null,
                    [new ItemDetailLine(_read ? (_files.Count == 0 ? $"No templates yet: {BundleKeys.Text(ItemKeys.New)} in the navigator makes one" :"Nothing selected") : "Reading the templates")]);
        }
    }

    /// <summary>A field of the pane changed (not the Title, which is a rename): only what changed is written into the item's file.</summary>
    protected override void SaveFields(ItemDetail detail, ItemDocument changed, string said, int selectField)
    {
        if (detail.Source is not TemplateFile { Item: { } item, Text: { } text } file || detail.Document is not { } shown || !Fresh(file))
        {
            return;
        }

        var after = ItemView.Changed(item, shown, changed, _config).ToText();
        if (Commit(new Step([FileChange.Write(file.Path, text, after)], said), file.Path))
        {
            SelectField(selectField);
        }
    }

    // ---- new, rename, delete, undo (TP-8.4) ----

    /// <summary>
    /// Ctrl+N (TP-8.4; the maintainer, 2026-11-23: "adding a new template should open the full form rather than the
    /// smaller naming dialog"): the template's form, empty, the item window's own; Add makes the template with
    /// everything typed in it, a name another template has refused in the form.
    /// </summary>
    protected override void NewItem() =>
        OpenItemForm(NewTemplateForm(string.Empty, "&Add", "The template shows in the launcher once it is added. The marks {caret}, {selection} and {clipboard} in the Text work as the guide says."), null);

    /// <summary>
    /// TP-4.11: the form Ctrl+N opens, with <paramref name="text"/>, the launcher's text in hand, as its Text and the
    /// focus on the name, and two buttons that add: Add and go back, the default (Enter in the name, Ctrl+Enter), after
    /// which the program the user was in has the front again; Add and stay in Templates (Alt+S, its mnemonic), after
    /// which this window stays on the new template. Escape goes back and adds nothing. Opened as the window loads,
    /// before it is first shown (<see cref="OnLoad"/>).
    /// </summary>
    private void OpenQuickForm(string text) =>
        OpenItemForm(NewTemplateForm(text, "Add and &go back",
            $"Its Text is what you had selected, or the word at the caret. Add and go back adds it and goes back to where you were; Add and stay in Templates, {BundleKeys.Text(Keys.Alt | Keys.S)}, adds it and stays here; Escape goes back and adds nothing.",
            stayButton: "Add and &stay in Templates"), null);

    /// <summary>
    /// The form of a new template, for Ctrl+N and for the launcher's New template (TP-8.4, TP-4.11): titled "New
    /// template", over an empty template, its Text <paramref name="text"/> when there is one; a name another template
    /// has is refused in the form; <paramref name="button"/> adds and closes the form, and <paramref name="stayButton"/>,
    /// when given, adds and keeps this window on the new template (<see cref="OnNoticeClosed"/>).
    /// </summary>
    private ItemFormSource NewTemplateForm(string text, string button, string note, string? stayButton = null)
    {
        var fresh = FlatItem.New(string.Empty, _config);
        var shown = ItemView.Document(ItemView.Of(fresh, _config));
        // The empty document stays what the change is worked out from, so that a text in hand is written as typed.
        // With no text in hand the Text is empty and nothing more is said (the maintainer's decision of 2026-12-20: the
        // words of no text taken went everywhere).
        var start = text.Length > 0 && ItemChange.Set(shown, ItemChange.Key(TemplateStore.TextField), JsonValue.Create(text)).Item is { } withText ? withText : shown;
        return new ItemFormSource("the new template", start, (changed, _) => AddTemplate(fresh, shown, changed))
        {
            Title = "New template",
            Button = button,
            Also = stayButton is null ? null : (stayButton, (changed, _) =>
            {
                _stay = true;
                // Its words wait until the focus is in the list (OnNoticeClosed), so that NVDA's reading of the list
                // does not cut them off.
                _saidAfterStay = AddTemplate(fresh, shown, changed, sayNow: false);
            }),
            Refuse = changed => TemplateStore.NameRefused(changed.Title, Names()) is { } why ? (ItemDocument.TitleField, why) : null,
            Note = note,
        };
    }

    /// <summary>
    /// TP-4.11: the end of the form the launcher's key opened, by Add and go back, Escape or an error, gives the front
    /// back to the program the user was in and closes this window; Add and stay in Templates keeps it, an ordinary
    /// browser, whose list takes the focus as the notice closes and is read as a window's list at its opening, and what
    /// was added is said after it.
    /// </summary>
    protected override void OnNoticeClosed()
    {
        base.OnNoticeClosed();
        if (_quick is not { } quick || !_quickOpened)
        {
            return;
        }

        _quick = null;
        if (_stay)
        {
            _stay = false;
            if (_saidAfterStay is { } said)
            {
                _saidAfterStay = null;
                // Posted: the window base gives the list the focus after this, and NVDA reads it first.
                BeginInvoke(() => Announce(said, false));
            }

            return;
        }

        // The front given at once, while this window still has it, which allows it, and before the window base gives
        // the focus back to the list under the form: the list's focus then comes in a window behind, which NVDA does not
        // read. Then the window closes.
        if (quick.Back != 0)
        {
            SetForegroundWindow(quick.Back);
        }

        BeginInvoke(Close);
    }

    /// <summary>A new template written from its form, the window on it; "Added" and its name said, or, when <paramref name="sayNow"/> is false, given back for the caller to say (null when it could not be written).</summary>
    private string? AddTemplate(FlatItem fresh, ItemDocument shown, ItemDocument changed, bool sayNow = true)
    {
        var title = changed.Title.Trim();
        var path = ItemFiles.FreePath(_folder, ItemFiles.FileStem(title), ".json");
        var said = "Added " + title;
        return Commit(new Step([FileChange.Write(path, null, ItemView.Changed(fresh, shown, changed, _config).ToText())], said), path, sayNow) ? said : null;
    }

    protected override string? RenameRefused(ItemRow row) =>
        row.Tag is TemplateFile { Item: not null } ? null : NotATemplate;

    protected override string? RefusedName(ItemRow row, string name) => TemplateStore.NameRefused(name, Names(), own: row.Name);

    /// <summary>F2, and the Title field of the pane: the name written into the item, and the file renamed with it.</summary>
    protected override void RenameItem(ItemRow row, string title)
    {
        if (row.Tag is not TemplateFile { Item: { } item, Text: { } text } file)
        {
            return;
        }

        var name = title.Trim();
        if (TemplateStore.NameRefused(name, Names(), own: row.Name) is { } why)
        {
            Announce(why, true);
            return;
        }

        if (!Fresh(file))
        {
            return;
        }

        var (renamed, change) = ItemChange.SetFile(item, _config, ItemChange.Titled([new(ItemDocument.TitleField, JsonValue.Create(name))]));
        if (renamed is null)
        {
            Refuse(change.Refused!);
            return;
        }

        var parts = new List<FileChange> { FileChange.Write(file.Path, text, renamed.ToText()) };
        var (to, move) = FileForName(file, name);
        if (move is not null)
        {
            parts.Add(move);
        }

        Commit(new Step(parts, "Renamed " + name), to);
    }

    /// <summary>
    /// The file of a template renamed to <paramref name="name"/> (F2, the pane's Title, the form's save): a free path
    /// of that name in the folder, its own file counted free, and the move to it; a change of capitals alone keeps the
    /// file and needs no move, since Windows holds both names for the same one.
    /// </summary>
    private (string To, FileChange? Move) FileForName(TemplateFile file, string name)
    {
        var to = ItemFiles.FreePath(_folder, ItemFiles.FileStem(name), ".json", own: file.Path);
        return string.Equals(to, file.Path, StringComparison.OrdinalIgnoreCase) ? (file.Path, null) : (to, FileChange.Move(file.Path, to));
    }

    /// <summary>
    /// Delete: the selected templates, or the one the navigator is on, after a question, moved into the folder's
    /// Archive (TP-D9; the maintainer's answer of 2026-11-24: "make an archive directory just like we do with axtask so
    /// old items can be recovered"), where axFile reaches them and the browser and the launcher do not; Ctrl+Z brings
    /// them back while the window is open, and later they are moved back by hand.
    /// </summary>
    protected override void DeleteRow(ItemRow row)
    {
        var rows = RowsInHand();
        var files = rows.Select(one => one.Tag).OfType<TemplateFile>().ToList();
        if (files.FirstOrDefault(file => file.Text is null) is { } unread)
        {
            Announce($"{unread.Title} could not be read: move its file away in axFile", true);
            return;
        }

        var what = files.Count == 1 ? files[0].Title : $"{files.Count} templates";
        ShowNotice(Notice.Ask($"Archive {what}?", $"It moves to the Archive folder beside your templates, where axFile finds it; {BundleKeys.Text(ItemKeys.Undo)} brings it back while this window is open.", "&Archive", () =>
        {
            if (!files.All(Fresh))
            {
                return;
            }

            var archive = TemplateStore.ArchiveFolder(_folder);
            try
            {
                ToolDoor.WriteFile(archive);
                Directory.CreateDirectory(archive); // Data written, item-lists: a template's change, or its undo.
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Failed("Archive", $"The Archive folder could not be made: {ex.Message}");
                return;
            }

            // Each to a name of its own there: an earlier template of the same name may be archived already.
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var parts = new List<FileChange>();
            foreach (var file in files)
            {
                var to = ItemFiles.FreePath(archive, Path.GetFileNameWithoutExtension(file.Path), ".json");
                for (var n = 2; !taken.Add(to); n++)
                {
                    to = Path.Combine(archive, $"{Path.GetFileNameWithoutExtension(file.Path)} {n}.json");
                }

                parts.Add(FileChange.Move(file.Path, to));
            }

            // The selection lands on the row after the last one archived, or the one before the first.
            var gone = rows.Select(one => one.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var last = Rows.ToList().FindLastIndex(one => gone.Contains(one.Key));
            var next = Rows.Skip(last + 1).FirstOrDefault() ?? Rows.LastOrDefault(one => !gone.Contains(one.Key));
            Commit(new Step(parts, "Archived " + what), next?.Key);
        }).ByUser(defaultLosesNothing: "the Archive folder keeps the file, and Undo brings it back"));
    }

    protected override void Undo()
    {
        if (_undo.TakeLast() is not { } step)
        {
            Refuse("Nothing to undo");
            return;
        }

        try
        {
            if (Changes.CheckUndo(step) is { } why)
            {
                Refuse($"Cannot undo {step.Said}: {why}");
                return;
            }

            Changes.Undo(step); // Data written, item-lists: a template's change, or its undo.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Failed("A change could not be undone", ex, $"{step.Said} could not be undone: {ex.Message}");
            Do(() => ReadFolderAsync(SelectedKey(), announce: false));
            return;
        }

        Log.Info("Undone a step");
        if (TemplateStore.MovesAcrossFolders(step.Parts))
        {
            // Back from the Archive (TP-D9): the folder read again, the template selected where it is again.
            Announce("Undone: " + step.Said, true);
            Do(() => ReadFolderAsync(step.Parts[0].Path, announce: false));
            return;
        }

        _files = TemplateStore.After(_files, step.Parts, undone: true);
        // The selection on what the step touched first, where it is again.
        Fill(step.Parts[0].Path);
        Announce("Undone: " + step.Said, true);
    }

    // ---- the template's own commands ----

    /// <summary>Ctrl+Enter (TP-8.4): the template's text on the clipboard with every mark filled with nothing, for a look at what it makes.</summary>
    private void CopySelected() => WithTemplate(file =>
    {
        var made = TextTemplate.Expand(file.Item!.Text(TemplateStore.TextField), string.Empty, string.Empty).Text;
        if (made.Length == 0)
        {
            // The clipboard takes no empty text; a new template has none yet.
            Announce(TemplateStore.NoTextYet(file.Title) + ": Enter opens its form", true);
            return;
        }

        CopyText(made, "Copied");
    });

    /// <summary>Ctrl+J: the template's file in axJSON, where a field is added or a broken file mended.</summary>
    private void OpenInJson() => WithRow(row =>
    {
        if (row.Tag is TemplateFile file)
        {
            WindowMenu.Start(Dispatch.AxJSON, file.Path);
        }
    });

    /// <summary>A command on the template the navigator is on; a file that is none says so.</summary>
    private void WithTemplate(Action<TemplateFile> command) => WithRow(row =>
    {
        if (row.Tag is TemplateFile { Item: not null } file)
        {
            command(file);
        }
        else
        {
            Announce(NotATemplate, true);
        }
    });

    // ---- the template's form (TP-8.3a): the item window's, as axTask's ----

    /// <summary>
    /// A template's form (the maintainer, 2026-11-23: "enter on any template should open a form with all fields"):
    /// the item window's own (ItemForm.Form.cs), the same as axTask's, over the document the pane shows. A new name
    /// that another template has is refused in the form, and a save writes every change as one step, the file renamed
    /// with a new Title, as F2 does.
    /// </summary>
    protected override ItemFormSource? FormOf(ItemRow row)
    {
        if (row.Tag is not TemplateFile { Item: { } item, Text: not null } file)
        {
            return null;
        }

        var shown = ItemView.Document(ItemView.Of(item, _config));
        return new ItemFormSource(file.Title, shown, (changed, said) => SaveTemplateForm(file, shown, changed, said))
        {
            Refuse = changed => TemplateStore.NameRefused(changed.Title.Trim(), Names(), own: file.Title) is { } why ? (ItemDocument.TitleField, why) : null,
            Note = "The marks {caret}, {selection} and {clipboard} in the Text work as the guide says.",
        };
    }

    private void SaveTemplateForm(TemplateFile file, ItemDocument shown, ItemDocument changed, string said)
    {
        if (!Fresh(file))
        {
            return;
        }

        var name = changed.Title.Trim().Length > 0 ? changed.Title.Trim() : file.Title;
        var parts = new List<FileChange> { FileChange.Write(file.Path, file.Text, ItemView.Changed(file.Item!, shown, changed, _config).ToText()) };
        // The file is moved only for a changed name: a file whose name is not its Title's keeps it while the Title stays.
        var (to, move) = name == file.Title ? (file.Path, null) : FileForName(file, name);
        if (move is not null)
        {
            parts.Add(move);
        }

        Commit(new Step(parts, said), to);
    }

    // ---- the changes (IA-5.4, IA-5.5) ----

    private IEnumerable<string> Names() => _files.Where(file => file.Item is not null).Select(file => file.Title);

    /// <summary>
    /// Whether the file is still as it was read (IA-5.5): a change is made only then. When it is not (an edit in
    /// axJSON since), the folder is read again and that is said, and nothing is changed.
    /// </summary>
    private bool Fresh(TemplateFile file)
    {
        string? now;
        try
        {
            now = Changes.ReadOrNull(file.Path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Failed("A file could not be read", ex, $"{file.Title} could not be read: {ex.Message}");
            return false;
        }

        if (now == file.Text)
        {
            return true;
        }

        Announce("The template changed on disk; it is read again", true);
        Do(() => ReadFolderAsync(SelectedKey(), announce: false));
        return false;
    }

    /// <summary>
    /// An error the user must see, shown as a notice in full. The log gets <paramref name="logged"/> and the kind of
    /// the failure alone (TP-7.3): the window base's <c>Fail</c> would write the shown words, which name a template
    /// and its file, into the log.
    /// </summary>
    private void Failed(string logged, Exception ex, string shown)
    {
        Log.Error($"{logged}: {ex.GetType().Name}");
        ShowError("Error", shown);
    }

    /// <summary>A step applied, kept for Ctrl+Z, the panes filled on <paramref name="select"/>, its words said unless <paramref name="sayNow"/> is false (the caller says them later). The files are small and on this computer: written here, as axTask's.</summary>
    private bool Commit(Step step, string? select, bool sayNow = true)
    {
        try
        {
            Changes.Apply(step.Parts); // Data written, item-lists: a template's change, or its undo.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Failed("A change could not be written", ex, $"{step.Said} could not be done: {ex.Message}");
            Do(() => ReadFolderAsync(SelectedKey(), announce: false));
            return false;
        }

        // TP-7.3: that a template changed, never its name or its text.
        Log.Info("A change written");
        _files = TemplateStore.After(_files, step.Parts);
        _undo.Add(step);

        Fill(select);
        if (sayNow)
        {
            Announce(step.Said, true);
        }

        return true;
    }
}

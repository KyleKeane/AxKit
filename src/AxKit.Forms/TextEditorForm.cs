using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The text editor window every editor app of the bundle is (docs/axDown/SPEC.md §5, docs/axJSON/SPEC.md AJ-D4):
/// a menu bar, one plain multi-line edit control named after the file, and a status bar, with the app's own name,
/// file types, keys, texts and commands as data (<see cref="EditorApp"/>). The notices, the fonts, the window's
/// place, the update flow and find are the bundle's window base (<see cref="AxKitForm"/>); the question area
/// (<see cref="ControlArea"/>) holds the Go to line field under the editor. The caret moves only on the user's
/// command, and nothing is spoken unless asked for or a command finishes (AD-2.6, AD-7). What the viewer alone does
/// is <c>TextEditorForm.Viewer.cs</c>.
/// </summary>
public sealed partial class TextEditorForm : AxKitForm
{
    private const string Untitled = "Untitled";

    private readonly EditorApp _app;
    private readonly EditorSettings _settings;
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _recentFilesItem = new("Open &recent file");

    /// <summary>The clipboard's pictures this window read, open for reading until it closes (<see cref="KeptFiles.HoldPicture"/>).</summary>
    private readonly List<FileStream> _heldPictures = [];
    private readonly AxKitTextBox _editor = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _fileLabel;
    private readonly ToolStripStatusLabel _positionLabel;
    private readonly ControlArea _area = new();

    /// <summary>
    /// The type's places (<see cref="EditorPlaces"/>, docs/axKit/workflow-graph.md WG-1.1): the text, and the details
    /// list of a text shown read-only; Go to line and the options of a place, in the choice under the text, are over it.
    /// </summary>
    protected internal override IReadOnlyList<(Place Place, Control Control)> Places =>
        _details is null ? [(EditorPlaces.Text, _editor)] : [(EditorPlaces.Text, _editor), (EditorPlaces.Details, _details)];
    private readonly ToolStripMenuItem _wordWrapItem;
    private readonly System.Windows.Forms.Timer _statusTimer = new() { Interval = 300 };

    // ---- undo and redo (AD-2.5): the window's own history over the text, one step per change ----
    private readonly EditHistory _history = new();

    /// <summary>Edit → Undo and Redo, in the Edit menu with their keys and in the text's context menu (AD-4.1).</summary>
    private readonly Command _undo;
    private readonly Command _redo;

    /// <summary>A second without a change ends a run of typing, so that the next key starts a step of its own.</summary>
    private readonly System.Windows.Forms.Timer _runTimer = new() { Interval = 1000 };

    /// <summary>The text as the history last saw it: the before of the next change.</summary>
    private string _text = string.Empty;

    /// <summary>Where the caret was when a character, Backspace or Delete was typed, until the change it makes is recorded; -1 otherwise.</summary>
    private int _typedAt = -1;

    /// <summary>A character, Enter or Tab was typed with text selected: the control first takes the selection out, then puts the character in, and both changes are that key's (AD-2.5).</summary>
    private bool _typedOverSelection;
    private bool _replaying;

    private TextDocument _document = TextDocument.Empty();
    private string? _path;

    /// <summary>
    /// What a command of the editor acts on, for the question an act command run through axKit Tools asks (MC-7.3): the document's
    /// full path, so that Save names the file it writes, and the user's Yes is refused when another file is open by
    /// then; a document never saved says what the base says.
    /// </summary>
    protected override AxKit.Core.Mcp.RunTarget McpTarget() => _path is { } path ? AxKit.Core.Mcp.RunTarget.Of(path) : base.McpTarget();

    /// <summary>
    /// The bundle's text keys the app gives its structure's meaning in a document of its kind (axDown's and axPreview's
    /// Ctrl+Shift+Up and Down and Ctrl+Page Up and Down by heading in a Markdown file, AD-2.3b; axJSON's Ctrl+Up and
    /// Down, Ctrl+Shift with them and Ctrl+Page by value in a JSON file, AJ-6.2), and the menu items of the places:
    /// given to the text and made available as each document is shown (<see cref="ShowKind"/>).
    /// </summary>
    private readonly List<Keys> _structureTextKeys = [];
    private readonly List<ToolStripMenuItem> _placeItems = [];

    /// <summary>Whether the document is of the app's structured kind (<see cref="EditorApp.StructuredFile"/>, Markdown where the app names none), by its file's name; a new document by the app's own kind.</summary>
    private bool StructuredDocument => (_app.StructuredFile ?? MarkdownOutline.IsMarkdownFile)(_path ?? "." + _app.DefaultExtension);

    /// <summary>
    /// The keys of the document's kind: in a document of the app's structured kind the text leaves the structure's
    /// keys to the window's commands, in navigation mode too (<see cref="AxKitTextBox.WindowTextKeys"/>), and the places
    /// are available; in any other they are the text's own, by line and paragraph (AX-8.19), and the places unavailable.
    /// </summary>
    private void ShowKind()
    {
        var structured = StructuredDocument;
        _editor.WindowTextKeys = structured ? _structureTextKeys : [];
        foreach (var item in _placeItems)
        {
            item.Enabled = structured;
        }
    }

    /// <summary>
    /// The write time of the file as this window read or wrote it; null when what is on disk under the path is not
    /// what the window holds: the path named no file when it was opened (AD-3.7), or a reload failed (AD-3.6). A file
    /// there then is one another program made or changed, and Save asks before writing over it (AD-3.6).
    /// </summary>
    private DateTime? _lastWriteTime;

    /// <summary>The write time of the file a reload could not read (AD-3.6): coming back to the window does not try that same file again.</summary>
    private DateTime? _reloadFailed;

    /// <summary>What is said when something chosen from an offered list (AJ-5) is not put in, because the text is no longer the one the list was made for.</summary>
    private const string OfferOutOfDate = "The text changed: nothing put in";

    /// <summary>The write time already said as "changed on disk" while there were unsaved changes, so that it is said once (AD-3.6).</summary>
    private DateTime? _changeNoticed;
    private bool _changed;
    private bool _loading;
    private bool _closeConfirmed;

    public TextEditorForm(EditorApp app, string? path, EditorSettings settings, string? settingsError)
        : base(app.Name, settings, AppPaths.SettingsFile(app.SettingsName), settingsError)
    {
        _app = app;
        _settings = settings;
        // Undo is act, asked first for axKit Tools (mcp.md MC-7.0): the next change after it empties the redo side, a
        // tool's change or the user's next key, and what it took back is gone; Redo only makes a step again.
        _undo = new Command("&Undo", EditorKeys.Undo, Undo) { Mark = CommandMark.Act };
        _redo = new Command("&Redo", EditorKeys.Redo, Redo) { Mark = CommandMark.Change };

        // ---- menus and keys (AD-4, AD-5): one command list (docs/axKit/app-kit.md AK-2), each key from the tables ----
        // File is the thing worked on, in the standard order of a File menu (AD-4.1, bundle AX-6): New, Open and the
        // recent files, then Save and Save as where every Windows program has them, then the extras, then Exit.
        // axChatCloud's Session menu has the same order with the Save slot empty and its export before Exit.
        // In the viewer (AP-3.2) the commands that write are not made at all, so that their keys do nothing there.
        var file = new ToolStripMenuItem("&Session");
        if (_app.ReadOnly)
        {
            Add(file, new Command("&New window", EditorKeys.NewDocument, NewWindow) { Mark = CommandMark.Open });
        }
        else
        {
            // New is act, asked first for axKit Tools: on unsaved changes it opens the window's own question, whose
            // answers write the file or drop the changes; the tool's question comes first, the window's after it.
            Add(file, new Command("&New", EditorKeys.NewDocument, NewDocument) { Mark = CommandMark.Act });
            // No key: Ctrl+N makes a new one of what the window holds, a document here.
            Add(file, new Command("New &window", Keys.None, NewWindow) { Mark = CommandMark.Open });
        }

        Add(file, new Command("&Open...", EditorKeys.Open, OpenFile) { Mark = CommandMark.Open });
        CommandPalette.RefreshedOnOpening(_recentFilesItem, FillRecentFiles);
        FillRecentFiles();
        file.DropDownItems.Add(_recentFilesItem);
        file.DropDownItems.Add(new ToolStripSeparator());
        if (_app.ReadOnly)
        {
            AddViewerFileItems(file);
        }
        else
        {
            // Ctrl+S is the base's key (SaveCommand), so Save stays an item that shows it.
            // Save and Save as write the document's file: act, asked first for axKit Tools with the file's full path
            // (mcp.md MC-7).
            file.DropDownItems.Add(Item("&Save", () => Save(), BundleKeys.Save, CommandMark.Act));
            // Ctrl+Enter, the bundle's main action (AX-8.10), is a second key of Save in an editor that gives no main
            // action of its own, axJSON (the maintainer, 2026-11-26); axDown's is its new section or list item (AD-12.8,
            // Actions, below); the viewer has none, so there it plays the edge sound.
            if (_app.MainAction is null)
            {
                AddKey(KeyKind.Acts, new Command("Save", BundleKeys.MainAction, () => Save()) { Mark = CommandMark.Act });
            }
            Add(file, new Command("Save &as...", EditorKeys.SaveAs, () => SaveAs()) { Mark = CommandMark.Act });
            file.DropDownItems.Add(new ToolStripSeparator());
        }

        // Show current file in ▸ File Explorer and the other apps' windows on the file or its folder (AD-4.1).
        // axChatCloud and axTerminal on the file's folder, axFile with the file selected.
        // No key: Ctrl+W opens File Explorer in no window.
        var explorer = new Command("File &Explorer", Keys.None, ShowInExplorer) { Mark = CommandMark.Open };
        file.DropDownItems.Add(CreateShowInMenu("Show current file &in", Add(explorer), FileOrSay, FileMissing));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(CreateExitItem());

        // Actions (AX-9.1): Undo, Redo and the app's own commands on the whole text; none in the viewer (AP-3.1), whose
        // Actions says so. Context: the clipboard on the selection, the control's own Ctrl+A and Ctrl+C in the viewer.
        var edit = new ToolStripMenuItem();
        var context = new ToolStripMenuItem();
        AddClipboardItems(context.DropDownItems);
        if (context.DropDownItems.Count > 0 && context.DropDownItems[0] is ToolStripSeparator)
        {
            context.DropDownItems.RemoveAt(0);
        }

        if (!_app.ReadOnly)
        {
            Add(edit, _undo);
            Add(edit, _redo);
            AddKey(KeyKind.Acts, _redo with { Key = EditorKeys.RedoAlso });
            if (_app.Commands.Count > 0)
            {
                // The app's own commands on the whole text (AJ-2.3), after the control's own.
                edit.DropDownItems.Add(new ToolStripSeparator());
                foreach (var command in _app.Commands)
                {
                    Add(edit, new Command(command.Label, command.Key, () => RunCommand(command)) { Mark = CommandMark.Change });
                }
            }

            if (_app.Offers is { Count: > 0 } offers)
            {
                // The app's lists at the caret (AJ-5), after its commands on the whole text.
                edit.DropDownItems.Add(new ToolStripSeparator());
                foreach (var offer in offers)
                {
                    Add(edit, new Command(offer.Label, offer.Key, () => RunOffer(offer)) { Mark = CommandMark.Change });
                }
            }

            if (_app.MainAction is { } main)
            {
                // The app's main action at the caret (AD-12.8, AX-8.10 rule 3), first of the changes where the user is:
                // one undo step and one sentence, as Format's. Its key acts while the text has the focus; in the field
                // under it Ctrl+Enter has no main action, the edge sound.
                edit.DropDownItems.Add(new ToolStripSeparator());
                Add(edit, new Command(main.Label, BundleKeys.MainAction, () => RunChange(main)) { Mark = CommandMark.Change, When = () => _editor.Focused });
            }

            if (_app.Format is { Count: > 0 } changes)
            {
                // The app's changes of the format where the user is (AD-12), in a submenu of their own, in the group of
                // the main action where there is one.
                if (_app.MainAction is null)
                {
                    edit.DropDownItems.Add(new ToolStripSeparator());
                }

                var format = new ToolStripMenuItem("&Format");
                foreach (var change in changes)
                {
                    Add(format, new Command(change.Label, change.Key, () => RunChange(change)) { Mark = CommandMark.Change });
                }

                edit.DropDownItems.Add(format);
            }

            if (_app.Moves is { Count: > 0 } moves)
            {
                // The app's moves of what the caret is in (AD-12.7, AJ-6.1): one undo step and one sentence each, as
                // Format's; after Format's submenu, or after a separator of their own where there is none (axJSON).
                if (_app.Format is not { Count: > 0 })
                {
                    edit.DropDownItems.Add(new ToolStripSeparator());
                }

                var move = new ToolStripMenuItem("&Move");
                foreach (var change in moves)
                {
                    Add(move, new Command(change.Label, change.Key, () => RunChange(change)) { Mark = CommandMark.Change });
                }

                edit.DropDownItems.Add(move);
            }

            if (_app.Templates is { } templates)
            {
                // The app's templates and the user's own (AD-13), put in at the caret.
                if (_app.Format is not { Count: > 0 } && _app.Moves is not { Count: > 0 })
                {
                    edit.DropDownItems.Add(new ToolStripSeparator());
                }

                edit.DropDownItems.Add(CreateTemplatesMenu(templates));
            }
        }

        // Every item of Navigation moves the caret: read for the gate, the place for the contract (app-kit.md AK-2.7).
        var navigate = new ToolStripMenuItem();
        Add(navigate, new Command("&Find...", BundleKeys.Find, ShowFindInEditor) { Mark = CommandMark.Read, Text = TextTaken.Free, Moves = true });
        Add(navigate, new Command("Find &next", BundleKeys.FindNext, () => FindInEditor(1)) { Mark = CommandMark.Read, Moves = true });
        Add(navigate, new Command("Find pre&vious", BundleKeys.FindPrevious, () => FindInEditor(-1)) { Mark = CommandMark.Read, Moves = true });
        Add(navigate, new Command("Find fi&rst...", Keys.None, ShowFindFirstInEditor) { Mark = CommandMark.Read, Text = TextTaken.Free, Moves = true });
        Add(navigate, new Command("&Go to line...", EditorKeys.GoToLine, ShowGoToLine) { Mark = CommandMark.Read, Text = TextTaken.Free, Moves = true });
        // AD-2.9: the line said on demand, whether or not Say line numbers is on; Go to line's other form (AX-8.18 rule 5).
        Add(navigate, new Command("Sa&y the line number", EditorKeys.SayLine, SayLine) { Mark = CommandMark.Read });
        navigate.DropDownItems.Add(new ToolStripSeparator());
        // One item per kind under Next and under Previous, from the key pairs of the app's table (AD-D7, AX-7.2).
        var next = new ToolStripMenuItem("Ne&xt");
        var previous = new ToolStripMenuItem("&Previous");
        foreach (var jump in _app.Jumps)
        {
            var toNext = new Command(TextJump.MenuLabel(jump), jump.Next, () => JumpTo(jump, 1)) { Mark = CommandMark.Read, Moves = true };
            var toPrevious = new Command(TextJump.MenuLabel(jump), jump.Previous, () => JumpTo(jump, -1)) { Mark = CommandMark.Read, Moves = true };
            Add(next, toNext);
            Add(previous, toPrevious);
            // A pair's second keys (axDown's Ctrl+Shift+Down and Up by heading, AD-2.3b), the same commands, in the
            // place of the bundle's paragraph keys in a document of the app's kind alone; in any other the keys fall through to
            // the text, by paragraph (AX-8.19).
            foreach (var (command, also) in new[] { (toNext, jump.NextAlso), (toPrevious, jump.PreviousAlso) })
            {
                if (also != Keys.None)
                {
                    AddKey(KeyKind.Moves, command with { Key = also, When = () => StructuredDocument });
                    _structureTextKeys.Add(also);
                }
            }
        }

        navigate.DropDownItems.Add(next);
        navigate.DropDownItems.Add(previous);
        if (_app.Places is { Count: > 0 } places)
        {
            // The places of the text's structure: axDown's heading section's start and end on Ctrl+Page Up and Down (AD-2.3b),
            // axJSON's siblings of a value (AJ-6.2), in a document of the app's kind; in any other the items are unavailable and the keys the text's own.
            foreach (var place in places)
            {
                _placeItems.Add(Add(navigate, new Command(place.Label, place.Key, () => GoToPlace(place)) { Mark = CommandMark.Read, Moves = true, When = () => StructuredDocument }));
                _structureTextKeys.Add(place.Key);
            }
        }

        // Options, as axChatCloud's (AD-4.3): every setting in the submenu for what it is about, none outside one.
        // The item goes into the Text submenu the base makes, so it is made from the command here and its key added.
        var options = new ToolStripMenuItem();
        var wordWrap = new Command("&Word wrap", EditorKeys.WordWrap, ToggleWordWrap) { Mark = CommandMark.Change };
        _wordWrapItem = CommandPalette.AsChoice(Add(wordWrap));
        _wordWrapItem.Checked = WordWrapPreference;
        // AD-2.9: the line said after a key of the user's takes the caret to another line; the editor's own setting, in
        // its settings file, off at first.
        var sayLines = Toggle("&Say line numbers", _settings.SayLineNumbers, ToggleSayLineNumbers);
        options.DropDownItems.Add(CreateTextMenu(_wordWrapItem, sayLines));
        // General: the templates folder, for an editor that has templates (AD-13.4).
        options.DropDownItems.Add(_app.Templates is null
            ? CreateGeneralMenu()
            : CreateGeneralMenu(CommandPalette.Marked(new ToolStripMenuItem("&Templates in axTemplate", null, (_, _) => OpenTemplates()), CommandMark.Open)));
        options.DropDownItems.Add(CreateDeveloperMenu());

        // As axChatCloud's Claude Code resources: where the file format is explained, in the browser (AD-4.4).
        var help = CreateHelpMenu(_app.UserGuide, _app.ResourcesLabel, _app.Resources);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        PlaceMenuBar(_menu, file, edit, navigate, context, options, help);

        // The keys without a menu item: one main control, the editor, or the Go to line field while it shows; in the
        // viewer with its Details list, the text and the list in turn (AP-6.1); the viewer's line number. The keys the
        // edit control would act on first are OnEditorKeyDown's (AD-5.1).
        // Named for what it moves between: an editor has no Details list, only the field under the text while one shows
        // (Go to line, Find); the key stays taken there, so that Ctrl+Tab never types a tab into the text.
        var panes = _app.ReadOnly && _app.Details is not null ? "Between the text and the details" : "Between the text and the field under it";
        foreach (var key in new[] { BundleKeys.NextControl, BundleKeys.PreviousControl, BundleKeys.NextControlAlso })
        {
            AddKey(KeyKind.Moves, new Command(panes, key, SwitchPane) { Mark = CommandMark.Open });
        }

        if (_app.ReadOnly)
        {
            AddViewerKeys();
        }

        // ---- the editor (AD-2) ----
        _editor.Multiline = true;
        _editor.AcceptsTab = true;
        _editor.AcceptsReturn = true;
        if (_app.ReadOnly)
        {
            SetUpViewer();
        }

        // Word wrap is the bundle's one setting, in the theme file (docs/axKit/theme.md TH-6), read by the base before this.
        _editor.WordWrap = WordWrapPreference;
        _editor.ScrollBars = WordWrapPreference ? ScrollBars.Vertical : ScrollBars.Both;
        _editor.HideSelection = false;
        _editor.Dock = DockStyle.Fill;
        _editor.TabIndex = 0;
        // Shift+F10, the Applications key and a right click open the bar's Context menu in place of the EDIT control's,
        // whose Undo reaches the control's buffer (AD-D1, AX-9.11).
        ContextFromControl(_editor);
        _editor.KeyDown += OnEditorKeyDown;
        _editor.KeyPress += OnEditorKeyPress;
        // AD-2.9: every key down in the text, the window's commands' and navigation mode's among them, before it acts.
        _editor.PreviewKeyDown += (_, _) => LineKeyDown();
        // A run whose key-up went elsewhere (a notice the key opened) ends as the text loses the focus.
        _editor.Leave += (_, _) =>
        {
            _lineBurst = false;
            _lineTimer.Stop();
        };
        _editor.KeyUp += (_, _) =>
        {
            _typedAt = -1;
            _typedOverSelection = false;
            ScheduleStatus();
            LineKeyUp();
        };
        _editor.MouseUp += (_, _) => ScheduleStatus();
        _editor.TextChanged += OnTextChanged;
        // AX-8.13: navigation mode's letters are the app's own jump keys without Ctrl (h where Ctrl+H is), and the
        // status bar names the mode.
        _editor.NavigationJumps = TextJump.Letters(_app.Jumps);
        _editor.ModeChanged += (_, _) => UpdateStatus();
        // AX-7.9: an editor whose outline has Markdown headings (axDown, axPreview; not axJSON) sounds them as the caret
        // reaches one on the user's key.
        if (_app.Jumps.Any(jump => jump.Name == MarkdownOutline.Name(ElementKind.Heading)))
        {
            FollowHeadings(_editor);
        }
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            UpdateStatus();
        };
        _runTimer.Tick += (_, _) =>
        {
            _runTimer.Stop();
            _history.Break();
        };
        _lineTimer.Tick += (_, _) => LineAtRest();

        // ---- the status bar (AD-9): the bundle's pair, no AccessibleName, no Spring ----
        (_fileLabel, _positionLabel) = StatusLayout.Pair(_status);

        // A notice's text takes the heading letters of every window and the editor's own pairs as well (AX-7.2).
        Overlay.Jumps = [.. TextJump.HeadingLetters, .. _app.Jumps];
        _area.TabIndex = 1;
        SizeChanged += (_, _) => _area.FitHeight();

        // Docked from the last control to the first: the menu takes the top, the status bar the bottom, the viewer's
        // Details list the third above it (AP-6.1), the question area the strip above that, under the text, and the
        // editor (or the notice over it) what is left.
        Control[] body = _details is null ? [_editor, _area, _status] : [_editor, _area, _details, _status];
        PlaceControls(_menu, body);
        FitDetails();
        ShowKind();
        // The start's file: in a window a run through axKit Tools started, not named by the user's own hands (KeepRecent).
        LoadDocument(path, namedForTool: ToolDoor.StartedForTool);
    }

    private string DocumentName => _path is null ? Untitled : Path.GetFileName(_path);

    /// <summary>
    /// The Edit menu's and the text's context menu's items after the window's own Undo and Redo (AD-4.1): the control's
    /// Cut, Copy, Paste and Select all, whose keys are the control's own; in the viewer Copy and Select all alone. The
    /// EDIT control's own menu would undo through the control's buffer, outside the window's history (AD-D1).
    /// </summary>
    private void AddClipboardItems(ToolStripItemCollection items)
    {
        if (!_app.ReadOnly)
        {
            items.Add(new ToolStripSeparator());
            items.Add(CommandPalette.Marked(new ToolStripMenuItem("Cu&t", null, (_, _) =>
            {
                // Security rule SR-19: The clipboard is neither read nor changed in a run through axKit Tools the user was not asked about.
                // The EDIT control's own clipboard calls, behind the clipboard's door (ToolDoor; AxClipboard holds every other call).
                if (!RefusedInNavigation(_editor) && ToolDoor.Check(Door.WriteClipboard) is null)
                {
                    _editor.Cut();
                }
            }) { ShortcutKeyDisplayString = "Ctrl+X" }, CommandMark.Act));
        }

        items.Add(CommandPalette.Marked(new ToolStripMenuItem("&Copy", null, (_, _) =>
        {
            if (ToolDoor.Check(Door.WriteClipboard) is null)
            {
                _editor.Copy();
            }
        }) { ShortcutKeyDisplayString = "Ctrl+C" }, CommandMark.Act));
        if (!_app.ReadOnly)
        {
            // Security rule SR-108: A command whose question could not show what it would send is never offered to axKit Tools.
            // Never for axKit Tools: what it puts into the text is the clipboard's, which any program may have set and
            // which a question asked inside a tool's call cannot read.
            items.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("&Paste", null, (_, _) =>
            {
                if (RefusedInNavigation(_editor) || ToolDoor.Check(Door.ReadClipboard) is not null)
                {
                    return;
                }

                _editor.Paste();
                SayPasteAfter(_editor);
            }) { ShortcutKeyDisplayString = "Ctrl+V" }, CommandMark.Act), WithheldReason.Clipboard));
        }

        // Change, as every list's Select all (docs/axKit/command-exceptions.json: one name, one mark).
        items.Add(CommandPalette.Marked(new ToolStripMenuItem("Select &all", null, (_, _) => _editor.SelectAll()) { ShortcutKeyDisplayString = "Ctrl+A" }, CommandMark.Change));
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => _app.Shortcuts;

    protected override void HideForNotice()
    {
        _editor.Visible = false;
        _area.Visible = false;
        if (_details is not null)
        {
            _details.Visible = false;
        }
    }

    protected override void ShowAfterNotice()
    {
        _editor.Visible = true;
        _area.Visible = _area.Current is not null;
        if (_details is not null)
        {
            _details.Visible = true;
        }
    }

    /// <summary>An AI's request is a list under the editor, where Go to line shows its field (MC-7.3); the editor has the focus again when it is answered.</summary>
    protected override bool ShowOfferedRequest(OfferedRequest request) => ShowOfferedRequestIn(_area, request, () => { }, () => _editor.Select());

    /// <summary>The editor, or the Go to line field while it shows.</summary>
    protected override Control FocusTarget => _area.Current ?? _editor;

    protected override Control AnnounceSource => _editor;

    /// <summary>Ctrl+S: into the file (AD-3.5); nothing to save in the viewer (AP-3.2), which the base says.</summary>
    protected override void SaveCommand()
    {
        if (_app.ReadOnly)
        {
            base.SaveCommand();
            return;
        }

        Save();
    }

    protected override void ApplyFont(Font font)
    {
        _editor.Font = font;
        _area.Font = font;
        _area.MinimumHeight = TextRenderer.MeasureText("Wg", font).Height * 2 + 12;
        _area.FitHeight();
    }


    protected override string UpdateRestartText => _app.ReadOnly
        ? $"closes {_app.Name}, installs it and starts it again on the same file"
        : $"closes {_app.Name} (asking first when there are unsaved changes), installs it and starts it again on the same file";

    protected override IEnumerable<string> DiagnosticsLines => [$"File: {_path ?? "(none)"} ({_page?.Kind ?? "text"}, {_document.EncodingName}, {_document.LineEndingName})"];

    protected override void OnShown(EventArgs e)
    {
        if (!NoticeOpen)
        {
            _editor.Select();
        }

        DeleteLeftClipboardPictures();
        base.OnShown(e);
    }

    /// <summary>
    /// Back in this window: a file another program changed meanwhile is reloaded, or noted (AD-3.6). Not when one of
    /// the Windows dialogs (Open, Save as, the font) is closing, which activates the window before the command has
    /// gone on: "Reloaded" would otherwise be said in the middle of Save as.
    /// </summary>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (!DialogShowing)
        {
            CheckDisk();
        }
    }

    /// <summary>The file, for Recently closed (AX-9.4); an untitled text is left out.</summary>
    protected override string? PathInHand => IsClipboardPicture(_path) ? string.Empty : _path;

    /// <summary>Whether the file shown was not named by the user's own hands (set where it is shown, <c>ShowDocument</c>, and by Save as).</summary>
    private bool _pathNotNamedByUser;

    /// <summary>The file shown joins no Recently closed when the user's own hands did not name it.</summary>
    protected override bool PathInHandNotNamedByUser => _pathNotNamedByUser;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_changed && !_closeConfirmed)
        {
            // AD-6.1: unsaved changes are never lost without asking, also when Windows closes the window.
            e.Cancel = true;
            AskToSave(() =>
            {
                _closeConfirmed = true;
                Close();
            }, KeepWorkingAfterUpdate);
            base.OnFormClosing(e);
            return;
        }

        base.OnFormClosing(e);
    }

    // ---- keys (AD-5): every key comes from BundleKeys, EditorKeys or the app's table; the window's are its command
    // list (made with the menus above), and here are only the keys the edit control would act on first ----

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        // AD-2.3: the bundle's page and paragraph keys are the control's own (AxKitTextBox), after this handler; the status bar follows on KeyUp.
        if (e.Control && !e.Alt && e.KeyCode is Keys.H or Keys.I or Keys.J or Keys.M)
        {
            // AD-5.1: in an EDIT control these arrive as Backspace, Tab, line feed and Enter characters.
            e.Handled = e.SuppressKeyPress = true;
            return;
        }

        if (e.Alt && !e.Control && e.KeyCode == Keys.Back)
        {
            // The EDIT control's own undo key (AD-D1): the window's Undo in its place, nothing in the viewer.
            e.Handled = e.SuppressKeyPress = true;
            if (!_app.ReadOnly)
            {
                Undo();
            }

            return;
        }

        if (e.KeyCode == Keys.Delete && !e.Shift)
        {
            // Delete, and Ctrl+Delete for a word, come as no character: typed for the history (AD-2.5); Shift+Delete is a cut.
            _typedAt = _editor.SelectionStart;
        }
    }

    /// <summary>A character, Backspace, Enter or Tab about to change the text: where it was typed, for the history's runs (AD-2.5); the control characters of Ctrl+letter are not typing.</summary>
    private void OnEditorKeyPress(object? sender, KeyPressEventArgs e)
    {
        if (e.KeyChar >= ' ' || e.KeyChar is '\b' or '\r' or '\t')
        {
            _typedAt = _editor.SelectionStart;
            _typedOverSelection = e.KeyChar != '\b' && _editor.SelectionLength > 0;
        }
    }

    // ---- undo and redo (AD-2.5) ----

    private void Undo()
    {
        if (RefusedInNavigation(_editor))
        {
            return;
        }

        if (_history.Undo() is not { } step)
        {
            Announce("Nothing to undo", true);
            return;
        }

        Replace(step.Start, step.Inserted.Length, step.Removed);
        Announce("Undone", true);
    }

    private void Redo()
    {
        if (RefusedInNavigation(_editor))
        {
            return;
        }

        if (_history.Redo() is not { } step)
        {
            Announce("Nothing to redo", true);
            return;
        }

        Replace(step.Start, step.Removed.Length, step.Inserted);
        Announce("Redone", true);
    }

    /// <summary>A step applied through the selection, as Format is, so that NVDA hears only the announcement; the caret lands after the text put in, where the change was.</summary>
    private void Replace(int start, int length, string text)
    {
        _replaying = true;
        _editor.Select(start, length);
        _editor.SelectedText = text;
        _replaying = false;
        _text = _editor.Text;
        _runTimer.Stop();
        _editor.PlaceCaret(start + text.Length);
        _editor.ScrollToCaret();
        UpdateStatus();
    }

    /// <summary>An app command on the whole text (AJ-2.3): the text replaced in one undo step, the caret kept at its offset, one announcement.</summary>
    private void RunCommand(EditorCommand command)
    {
        if (RefusedInNavigation(_editor))
        {
            return;
        }

        var result = command.Run(_editor.Text);
        if (result.Text != _editor.Text)
        {
            var caret = _editor.SelectionStart;
            var before = _editor.Text;
            // One undo step for the whole command (AJ-2.3): the control reports the replacement as two changes, the
            // text removed and the text put in, which would be two steps, the first leaving an empty document; so the
            // change is recorded here, once.
            _replaying = true;
            _editor.SelectAll();
            _editor.SelectedText = result.Text;
            _replaying = false;
            _history.Record(before, _editor.Text, _editor.SelectionStart, -1);
            _text = _editor.Text;
            _editor.ClearUndo();
            _editor.PlaceCaret(Math.Min(caret, result.Text.Length));
            _editor.ScrollToCaret();
            UpdateStatus();
        }

        Announce(result.Message, true);
    }

    /// <summary>
    /// An app's list at the caret (AJ-5): the offer is asked for the text, the caret and the file; with no list its
    /// sentence is said and nothing else happens. The list takes the place of the Go to line field and the focus;
    /// Enter writes the chosen line's change, Escape leaves, and either way the focus is back in the text. The
    /// caret moves only by the user's own choice (AX-7). A choice made after the text changed under the list is not
    /// put in, and that is said (<see cref="OfferOutOfDate"/>).
    /// </summary>
    private void RunOffer(EditorOffer offer)
    {
        if (RefusedInNavigation(_editor))
        {
            return;
        }

        var offered = offer.At(_editor.Text, _editor.SelectionStart, _path);
        if (offered.Edit is { } atOnce)
        {
            // A change with no list: a value stepped in line (AJ-5.2).
            ApplyEdit(atOnce);
            return;
        }

        if (offered.Lines is not { Count: > 0 } lines || offered.Choose is not { } choose)
        {
            if (offered.Edge)
            {
                EventDoor.Raise(EventKind.Edge);
            }

            Announce(offered.Said ?? "Nothing to choose here", true);
            return;
        }

        // The text the offer was made for: a change made meanwhile (a reload on coming back to the window, a
        // command run through axKit Tools) refuses the edit, whose places are the old text's, and says so.
        var offeredFor = _editor.Text;
        _area.ShowList(offered.Name, lines, offered.Selected, ticked: null, focus: true, hold: false, byItself: false,
            choose: (chosen, _) =>
            {
                _area.Clear();
                _editor.Select();
                if (_editor.Text == offeredFor)
                {
                    ApplyEdit(choose(chosen));
                }
                else
                {
                    Refuse(OfferOutOfDate);
                }
            },
            escape: () =>
            {
                _area.Clear();
                _editor.Select();
            });
    }

    /// <summary>An app's change of the format where the user is (AD-12): asked for the text and the selection, written as one undo step and said; nothing in navigation mode.</summary>
    private void RunChange(EditorChange change)
    {
        if (RefusedInNavigation(_editor))
        {
            return;
        }

        // A selection whose active end is its start keeps it there after a move that selects again (AD-12.7).
        var (anchor, caret) = EditKeys.SelectionEnds(_editor);
        if (change.AtCaret)
        {
            // What the caret is in, whichever end of a selection it stands at.
            ApplyEdit(change.At(_editor.Text, caret, 0));
            return;
        }

        ApplyEdit(change.At(_editor.Text, _editor.SelectionStart, _editor.SelectionLength), caretAtStart: caret < anchor);
    }

    /// <summary>
    /// One change to the text as one undo step (as <see cref="RunCommand"/> records its own), the caret where the edit
    /// puts it, or the selection it gives with its active end at the start when <paramref name="caretAtStart"/>, and
    /// its sentence said; a change of no characters moves the caret too unless it is the edge, with no undo step.
    /// </summary>
    private void ApplyEdit(TextEdit edit, bool caretAtStart = false)
    {
        if (edit.Edge)
        {
            EventDoor.Raise(EventKind.Edge);
        }

        // A change of no characters that is no edge still puts the caret where it says, with no undo step: a value
        // swapped with an identical one (axJSON's "[1, 1, 2]") has a new place.
        if (!edit.Edge || edit.Length > 0 || edit.Text.Length > 0)
        {
            if (edit.Length > 0 || edit.Text.Length > 0)
            {
                var before = _editor.Text;
                _replaying = true;
                _editor.Select(edit.Start, edit.Length);
                _editor.SelectedText = edit.Text;
                _replaying = false;
                _history.Record(before, _editor.Text, _editor.SelectionStart, -1);
                _text = _editor.Text;
                _editor.ClearUndo();
            }

            var from = Math.Clamp(edit.Caret, 0, _editor.TextLength);
            var to = Math.Clamp(edit.Caret + edit.Selected, from, _editor.TextLength);
            if (caretAtStart)
            {
                EditKeys.Select(_editor, to, from);
            }
            else
            {
                EditKeys.Select(_editor, from, to);
            }

            _editor.ScrollToCaret();
            UpdateStatus();
        }

        // An edge with no words is the edge sound alone (axDown's main action before the first heading, AD-12.8).
        if (edit.Said.Length > 0)
        {
            Announce(edit.Said, true);
        }
    }

    // ---- find and go to line (AD-6.3, AD-6.4) ----

    /// <summary>
    /// Ctrl+F: the Find notice, whose Find next is <see cref="FindInEditor"/>, so that the status bar follows the
    /// match whoever opened the notice. Were the notice to search by the base alone, the line and column would come
    /// right only by the key-up of the key that had opened or answered it: wrong after a Find run through axKit Tools.
    /// </summary>
    private void ShowFindInEditor() => ShowFind(_ => FindInEditor(1));

    /// <summary>
    /// Navigate, Find first (AD-6.3a): the Find notice, whose Find next searches from the top of the file, so that the
    /// first place the text stands is found wherever the caret was; F3 then goes on from there. A menu command with no
    /// key, so that the palette and axKit Tools reach it with its text (docs/axKit/mcp.md MC-7.9).
    /// </summary>
    private void ShowFindFirstInEditor() => ShowFind(_ =>
    {
        // "Not found" leaves the caret where it was.
        var (start, length) = (_editor.SelectionStart, _editor.SelectionLength);
        var atRowEnd = _editor.CaretLeftAtRowEnd;
        var before = LineBeforeMove();
        _editor.Select(0, 0);
        if (FindNext(_editor, 1))
        {
            ScheduleStatus();
            LineMoved(before);
        }
        else if (length > 0)
        {
            _editor.Select(start, length);
        }
        else
        {
            // Back where the user left it, at the end of a wrapped row too (AX-8.9).
            _editor.PlaceCaret(start, atRowEnd);
        }
    });

    /// <summary>F3 and Shift+F3, and the Find notice's Find next: the base's find on the editor, then the status bar for the new caret; the Find notice when nothing was searched for yet.</summary>
    private void FindInEditor(int direction)
    {
        if (FindText.Length == 0)
        {
            ShowFindInEditor();
            return;
        }

        var before = LineBeforeMove();
        if (FindNext(_editor, direction))
        {
            ScheduleStatus();
            LineMoved(before);
        }
    }

    private void ShowGoToLine()
    {
        var (line, column, lines) = Position();
        _area.ShowField($"Go to line (now line {line}, column {column})", focus: true, hold: false,
            enter: text =>
            {
                _area.Clear();
                _editor.Select();
                if (int.TryParse(text.Trim(), out var wanted))
                {
                    GoToLine(Math.Clamp(wanted, 1, lines), lines);
                }
                else
                {
                    Announce("Not a line number", true);
                }
            },
            escape: () =>
            {
                _area.Clear();
                _editor.Select();
            });
    }

    private void GoToLine(int line, int lines)
    {
        MoveTo(line, 1);
        Announce($"Line {line} of {lines}", true);
    }

    /// <summary>The caret to a line and column of the text (1-based), clamped to what is there (<see cref="TextLines"/>); the status bar follows.</summary>
    private void MoveTo(int line, int column)
    {
        _editor.PlaceCaret(TextLines.IndexOf(_editor.Text, line, column));
        _editor.ScrollToCaret();
        UpdateStatus();
    }

    /// <summary>A Navigate menu item: the shared jump on the editor (AD-D7), then the status bar.</summary>
    private void JumpTo(TextJump jump, int direction)
    {
        var before = LineBeforeMove();
        TextJump.Jump(_editor, jump, direction, Announce);
        UpdateStatus();
        LineMoved(before);
    }

    /// <summary>
    /// A place of the text's structure (AD-2.3b): the caret there and what is there said, one announcement; the edge
    /// sound alone where the caret is there already or there is none, as the bundle's paragraph keys (AX-8.19).
    /// </summary>
    private void GoToPlace(EditorPlace place)
    {
        // From the caret, whichever end of a selection it stands at, as the moves.
        if (place.At(_editor.Text, EditKeys.SelectionEnds(_editor).Caret) is not { } found)
        {
            EventDoor.Raise(EventKind.Edge);
            return;
        }

        var before = LineBeforeMove();
        _editor.PlaceCaret(found.Start);
        _editor.ScrollToCaret();
        Announce(found.Spoken, true);
        UpdateStatus();
        LineMoved(before);
    }

    /// <summary>The caret's line and column, counting the file's lines (not the wrapped rows), and the number of lines.</summary>
    private (int Line, int Column, int Lines) Position() => TextLines.Position(_editor.Text, _editor.SelectionStart);

    // ---- the line on demand and the spoken line numbers (AD-2.9; the maintainer's ask of 2026-12-30) ----

    /// <summary>The words said, while Say line numbers is on, when a key of the user's took the caret to another line: "Line 12".</summary>
    internal static string LineSaid(int line) => $"Line {line}";

    /// <summary>
    /// Navigate, Say the line number (Shift+F12), and the viewer's l: the caret's line of the file, counted as the status bar
    /// counts it, and the number of lines, "Line 12 of 40" (AP-2.3), whatever the setting.
    /// </summary>
    private void SayLine()
    {
        var (line, _, lines) = Position();
        Announce($"Line {line} of {lines}", true);
    }

    /// <summary>
    /// The pause after the last key of a run before the line is said: the bundle's gap of a run of keys
    /// (<see cref="KeyRun.GapMs"/>, the one <see cref="RestingRow"/> waits after a burst of arrows), so that a held arrow
    /// or a quick run of them says the line it rests on once, and nothing between two of its keys.
    /// </summary>
    private readonly System.Windows.Forms.Timer _lineTimer = new() { Interval = KeyRun.GapMs };

    /// <summary>A run of keys in the text is on: its first key went down and its line is <see cref="_lineBefore"/>.</summary>
    private bool _lineBurst;

    /// <summary>The caret's line of the file as the run's first key went down.</summary>
    private int _lineBefore;

    /// <summary>The text changed during the run (typing, Enter, a command's edit, a reload): the run says no line.</summary>
    private bool _textChangedInBurst;

    /// <summary>
    /// Options, Text, Say line numbers turned over: kept in the editor's settings file. Its new state, "Say line
    /// numbers, checked", is the base's to say for a toggle run from the palette (<c>AxKitForm.Commands.cs</c>), as for
    /// every <c>Toggle</c>; the menu itself shows it.
    /// </summary>
    private void ToggleSayLineNumbers(bool on)
    {
        ChangeSettings<EditorSettings>(settings => settings.SayLineNumbers = on);
        _lineBurst = false;
        _lineTimer.Stop();
    }

    /// <summary>A key goes down in the text (before the window's commands and navigation mode take it): the first of a run notes the line the caret is on.</summary>
    private void LineKeyDown()
    {
        if (!_settings.SayLineNumbers || _lineBurst)
        {
            return;
        }

        _lineBurst = true;
        _lineBefore = Position().Line;
        _textChangedInBurst = false;
    }

    /// <summary>A key let go in the text: the pause after the run starts again.</summary>
    private void LineKeyUp()
    {
        if (_lineBurst)
        {
            _lineTimer.Stop();
            _lineTimer.Start();
        }
    }

    /// <summary>The caret's line before a command of the user's moves it (a jump, a place, find), while Say line numbers is on; 0 otherwise.</summary>
    private int LineBeforeMove() => _settings.SayLineNumbers ? Position().Line : 0;

    /// <summary>
    /// A command of the user's moved the caret (a jump, a place, find, from a key, the menu, the palette or the Find
    /// notice): the line is said after the pause, unless the run its key began is on, which keeps its own first line.
    /// </summary>
    private void LineMoved(int before)
    {
        if (!_settings.SayLineNumbers)
        {
            return;
        }

        if (!_lineBurst)
        {
            _lineBurst = true;
            _lineBefore = before;
            _textChangedInBurst = false;
        }

        _lineTimer.Stop();
        _lineTimer.Start();
    }

    /// <summary>
    /// The run is over: while Say line numbers is on, the caret on another line of the file than at the run's start,
    /// and the text unchanged by the run, "Line 12" is said, once. Not interrupting (<see cref="Announcer"/>'s
    /// <c>AutomationNotificationProcessing.All</c>): NVDA queues it after its own reading of the line the key reached,
    /// which a "most recent" notification would cut off. A notice over the text says nothing of it.
    /// </summary>
    private void LineAtRest()
    {
        _lineTimer.Stop();
        var (burst, before, changed) = (_lineBurst, _lineBefore, _textChangedInBurst);
        _lineBurst = false;
        if (!burst || changed || !_settings.SayLineNumbers || NoticeOpen)
        {
            return;
        }

        var line = Position().Line;
        if (line != before)
        {
            Announce(LineSaid(line), false);
        }
    }

    // ---- title and status (AD-9, AD-10) ----

    private void UpdateTitle()
    {
        // The file's name, the app's name, the file's full path (AX-9.6, the maintainer's word of 2026-11-26); the
        // star of unsaved changes before the path; an untitled text by its name, the star before it.
        var star = _changed ? "*" : string.Empty;
        SetTitle(_path is null ? new Opened(star + DocumentName) : new Opened(DocumentName, star + _path));
        _editor.AccessibleName = DocumentName;
        UpdateEditItem();
    }

    private void ScheduleStatus()
    {
        _statusTimer.Stop();
        _statusTimer.Start();
    }

    private void UpdateStatus()
    {
        var (line, column, _) = Position();
        _fileLabel.Text = DocumentName + (_changed ? ", unsaved changes" : string.Empty) + (_editor.NavigationMode ? ", " + TextModes.StatusPart : string.Empty);
        // AP-7.4: a text names its encoding and line ending; another kind's page its renderer's name.
        _positionLabel.Text = _page is { IsText: false } page
            ? $"Line {line}, Column {column} · {page.Kind}"
            : $"Line {line}, Column {column} · {_document.EncodingName} · {_document.LineEndingName}";
        StatusLayout.Fit(_status, _fileLabel, _positionLabel);
    }

    // ---- word wrap (AD-2.4): the bundle's one setting, in the theme file's display settings (docs/axKit/theme.md TH-6) ----

    /// <summary>Options, Text, Word wrap (F11): written into the theme file, so that every editor window takes it when next activated.</summary>
    private void ToggleWordWrap()
    {
        var on = !_editor.WordWrap;
        if (SetWordWrapPreference(on) is { } problem)
        {
            Failed("Theme file", "The theme file could not be changed: " + problem);
            return;
        }

        ApplyWordWrap(on);
        Announce(MenuText.CheckSaid("Word wrap", on), true);
    }

    /// <summary>TH-6.2: the theme file changed under another window's word wrap (F11) or in axJSON; the text follows it, the caret kept.</summary>
    protected override void OnThemeChanged()
    {
        if (_editor.WordWrap != WordWrapPreference)
        {
            ApplyWordWrap(WordWrapPreference);
        }
    }

    private void ApplyWordWrap(bool on)
    {
        // Changing WordWrap recreates the control's handle, which loses the caret; it is put back (AD-2.4).
        var start = _editor.SelectionStart;
        var length = _editor.SelectionLength;
        _loading = true;
        _editor.WordWrap = on;
        _editor.ScrollBars = on ? ScrollBars.Vertical : ScrollBars.Both;
        _loading = false;
        if (length > 0)
        {
            _editor.Select(start, length);
        }
        else
        {
            _editor.PlaceCaret(start);
        }

        _editor.ScrollToCaret();
        _wordWrapItem.Checked = on;
    }
}

using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Forms;
using AxTemplate.Core;
using static AxKit.Forms.User32;

namespace AxTemplate;

/// <summary>
/// axTemplate's launcher (SPEC.md TP-1.2, TP-3, TP-4): the bundle's background window behind a hotkey
/// (<see cref="HotkeyForm"/>), as axClip's: one field with the caret always in it, "Search templates", and under it
/// the list of the templates that match, never focused. Enter puts the template into the program that was in
/// front, by the clipboard and that program's own paste key (TP-D3); Ctrl+Enter takes that program's selection
/// first; Shift+Enter only copies it; F7 reads it; Ctrl+B opens the browser. The launcher makes, changes and
/// deletes nothing (TP-4.6).
/// </summary>
public sealed class LauncherForm : HotkeyForm
{
    /// <summary>How long after the window hid a paste waits for the program to be in front again (TP-4.1, axClip's CP-4.1).</summary>
    private const int PasteDelayMs = 150;

    /// <summary>How long after the paste key the Left keys wait, so that the program has taken the paste before its caret is moved (TP-2.3); at 150 ms a slow program has not yet taken the paste.</summary>
    private const int SettleMs = 300;

    /// <summary>How long the keys of the user's hand may stay down before the sequence goes on anyway (TP-D10).</summary>
    private const int ModifiersMs = 1500;

    /// <summary>How long the pasted caret mark is searched for, a slow program's paste included (TP-D10).</summary>
    private const int MarkMs = 3000;

    private readonly TemplateSettings _settings;
    private readonly string _folder = AppPaths.TemplatesRoot;
    private readonly MenuStrip _menu = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _countLabel;
    private readonly ToolStripStatusLabel _keyLabel;

    private IReadOnlyList<Template> _templates = [];
    private IReadOnlyList<Template> _matches = [];

    /// <summary>The clipboard's text at the moment the launcher came up (TP-2.3): what <c>{clipboard}</c> stands for.</summary>
    private string _clipboard = string.Empty;

    /// <summary>Whether that text was copied as private (a password manager's marks, <see cref="PrivateClipboard.HoldsPrivateCopy"/>): such a text is never put back after a paste (TP-4.3).</summary>
    private bool _clipboardPrivate;

    /// <summary>The latest read of the folder: an earlier one that ends later is dropped.</summary>
    private int _reads;

    public LauncherForm(bool hidden, TemplateSettings settings, string? settingsError)
        : base(AxTemplateApp.Name, settings, TemplateSettings.DefaultPath, settingsError, hidden)
    {
        _settings = settings;

        // ---- menus and keys (TP-7.1): one command list (docs/axKit/app-kit.md AK-2), each key from the table; the
        // match keys first, as in axClip ----
        AddMatchKeys(AxTemplateKeys.NextMatch, AxTemplateKeys.PreviousMatch, AxTemplateKeys.FirstMatch, AxTemplateKeys.LastMatch);
        var session = new ToolStripMenuItem();
        Add(session, new Command("Open the &browser", AxTemplateKeys.OpenBrowser, OpenBrowser) { Mark = CommandMark.Open });
        AddHideAndQuit(session, AxTemplateKeys.Hide);
        var context = new ToolStripMenuItem();
        // Never for axKit Tools: what goes into the program in front is the template filled with the clipboard's text
        // and the other program's selection, read only after the window hid, so no question could show it whole
        // before it is typed there.
        CommandPalette.NeverForAxKitTools(Add(context, new Command("&Put in", AxTemplateKeys.PutIn, () => PutIn(takeSelection: false)) { Mark = CommandMark.Act }));
        // Ctrl+Enter is the bundle's main action (AX-8.10): here, the template put in around what is selected in
        // the program in front, which is sent the copy key for it (TP-4.2, TP-D4).
        CommandPalette.NeverForAxKitTools(Add(context, new Command("Put in, with that program's &selection", BundleKeys.MainAction, () => PutIn(takeSelection: true)) { Mark = CommandMark.Act }));
        Add(context, new Command("&Copy without putting in", AxTemplateKeys.CopyOnly, CopyOnly) { Mark = CommandMark.Act });
        Add(context, new Command("&Read in full", AxTemplateKeys.ReadInFull, ReadInFull) { Mark = CommandMark.Read });

        var options = new ToolStripMenuItem();
        options.DropDownItems.Add(HotkeyItem());
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu(StartWithWindowsItem(), SayFirstMatchItem()));
        // A submenu of choices: on Options itself, since a menu item is never deeper than three (AX-9).
        options.DropDownItems.Add(GiveBackMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "axTemplate &resources",
            [("The &marks of a template", "https://github.com/KyleKeane/AxKit/blob/main/docs/axTemplate/user-guide.md")]);

        PlaceMenuBar(_menu, session, new ToolStripMenuItem(), new ToolStripMenuItem(), context, options, help);
        MainMenuStrip = _menu;

        // ---- the field and the matches (TP-3.1): HotkeyForm's, named here ----
        SearchField.AccessibleName = "Search templates";
        Matches.DoubleClick += (_, _) => PutIn(takeSelection: false);

        (_countLabel, _keyLabel) = StatusLayout.Pair(_status);

        Controls.AddRange([Overlay, Matches, SearchField, _status, _menu]);
        ApplyTextFont();
        Fill();
        Do(() => ReadFolderAsync());
    }

    // ---- what the window bases ask for ----

    protected override string Shortcuts => HelpText.LauncherShortcuts;

    protected override void HideForNotice()
    {
        SearchField.Visible = false;
        Matches.Visible = false;
    }

    protected override void ShowAfterNotice()
    {
        SearchField.Visible = true;
        Matches.Visible = true;
    }

    protected override Control FocusTarget => SearchField;

    protected override void ApplyFont(Font font)
    {
        SearchField.Font = font;
        Matches.Font = font;
    }

    protected override IEnumerable<string> DiagnosticsLines =>
    [
        $"Templates: {_templates.Count}",
        $"Hotkey: {_settings.Key}, {(HotkeyRegistered ? "registered" : "not registered")}",
    ];

    protected override IReadOnlyList<string> RestartArguments() => [Dispatch.AxTemplate, AxTemplateApp.LauncherArgument];

    /// <summary>
    /// The field emptied, the clipboard's text taken for <c>{clipboard}</c> (TP-2.3), the folder read again off the
    /// UI thread (TP-2.5), and the window centred on the screen of the program that had the focus.
    /// </summary>
    protected override void PrepareShowing(Rectangle area, bool keepText)
    {
        if (!NoticeOpen && !keepText)
        {
            SearchField.Clear();
        }

        // The marks first, then the text, and the sequence number around both: a copy that landed in between
        // counts as private, the safe answer when the marks may be another copy's.
        var sequence = PrivateClipboard.Sequence;
        var marked = PrivateClipboard.HoldsPrivateCopy(Handle);
        _clipboard = ClipboardText();
        _clipboardPrivate = marked || PrivateClipboard.Sequence != sequence;
        Fill();
        Do(() => ReadFolderAsync());
        var width = Math.Max(MinimumSize.Width, area.Width / 3);
        // The bar's height at that width, every row of it (bundle AX-9.1: it wraps in a narrow window), not at the width it has now.
        var bar = MenuBarHeightAt(_menu, width - (Width - ClientSize.Width));
        var height = Math.Max(MinimumSize.Height, Height - ClientSize.Height + bar + SearchField.Height + Matches.ItemHeight * 12 + _status.Height + 4);
        Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height);
    }

    protected override void AfterShowing()
    {
        if (!NoticeOpen)
        {
            SearchField.Select();
        }
    }

    // ---- the templates (TP-2.5, TP-3) ----

    /// <summary>The folder read off the UI thread, then the list made again with the selection kept where its template still is.</summary>
    private async Task ReadFolderAsync()
    {
        var read = ++_reads;
        TemplateFolder folder;
        try
        {
            var path = _folder;
            folder = await Task.Run(() =>
            {
                TemplateStore.Open(path);
                return TemplateStore.Read(path);
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
            // TP-7.3: that it failed, never a name.
            Log.Error("The templates' folder could not be read: " + ex.GetType().Name);
            return;
        }

        if (read != _reads || IsDisposed)
        {
            return;
        }

        var keep = Selected?.Path;
        _templates = folder.Templates;
        Fill(keep);
    }

    private Template? Selected => Matches.SelectedIndex >= 0 && Matches.SelectedIndex < _matches.Count ? _matches[Matches.SelectedIndex] : null;

    protected override int MatchCount => _matches.Count;

    protected override string SpokenMatch(int index) => TemplateMatch.Spoken(_matches[index], index, _matches.Count);

    protected override string NothingSaid => TemplateMatch.Nothing(SearchField.Text, _templates.Count);

    protected override void Refill() => Fill();

    /// <summary>The list made again from the typed text (TP-3.2), the selection on the template of <paramref name="keep"/> when it still matches, the first otherwise.</summary>
    private void Fill(string? keep = null)
    {
        _matches = TemplateMatch.Find(_templates, SearchField.Text, _settings.RecentTemplates);
        var index = keep is null ? 0 : Math.Max(0, _matches.ToList().FindIndex(template => string.Equals(template.Path, keep, StringComparison.OrdinalIgnoreCase)));
        ShowMatches(_matches.Select(template => template.Title).ToList(), NothingSaid, $"Templates, {_matches.Count}", index);
        var count = _templates.Count;
        _countLabel.Text = count == 1 ? "1 template" : $"{count} templates";
        _keyLabel.Text = _settings.Key.ToString();
        StatusLayout.Fit(_status, _countLabel, _keyLabel);
    }

    // ---- using a template (TP-4) ----

    /// <summary>
    /// The text of the selected template, its file read again off the UI thread so that a change made in the browser
    /// a moment ago is in (TP-2.5), and its name put first among the ones used last; null, with the reason said,
    /// when no template is selected or it has no text.
    /// </summary>
    private async Task<string?> TextAsync()
    {
        if (Selected is not { } template)
        {
            Announce(NothingSaid, true);
            return null;
        }

        var text = template.Text;
        try
        {
            text = await Task.Run(() =>
                Changes.ReadOrNull(template.Path) is { } now && TemplateStore.Parse(template.Path, now) is { } fresh ? fresh.Text : template.Text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // The text as the folder's read gave it.
        }

        if (text.Length == 0)
        {
            Announce(TemplateStore.NoTextYet(template.Title) + $": {BundleKeys.Text(AxTemplateKeys.OpenBrowser)} opens the browser, where it is written", true);
            return null;
        }

        var recent = TemplateMatch.Used(_settings.RecentTemplates, template.Title);
        KeepRecent<TemplateSettings>(settings => settings.RecentTemplates = [.. recent]);
        return text;
    }

    /// <summary>What is said of a template whose marks stand for nothing just now, so that it makes no text: the clipboard takes no empty text.</summary>
    private const string MakesNothing = "This template makes no text now: what its marks stand for is empty";

    /// <summary>
    /// Options, Wait before the clipboard comes back (TP-4.3, TP-D6): one checked item per choice of
    /// <see cref="TemplateSettings.GiveBackChoices"/>; a choice is saved and said.
    /// </summary>
    private ToolStripMenuItem GiveBackMenu()
    {
        var menu = new ToolStripMenuItem("&Wait before the clipboard comes back");
        foreach (var choice in TemplateSettings.GiveBackChoices)
        {
            // The mnemonic on the digit that tells the choices apart: 0.&3, 0.&6, &1, &2, &4.
            var words = TemplateSettings.SaidWait(choice);
            var said = (choice < 1000 ? words.Insert(2, "&") : "&" + words) + (choice == TemplateSettings.DefaultGiveBackMs ? ", the default" : "");
            var item = CommandPalette.Marked(new ToolStripMenuItem(said, null, (_, _) =>
            {
                ChangeSettings<TemplateSettings>(settings => settings.GiveBackMs = choice);
                Announce($"The clipboard comes back {TemplateSettings.SaidWait(choice)} after a template is put in", true);
            }), CommandMark.Change);
            menu.DropDownItems.Add(item);
        }

        menu.DropDownOpening += (_, _) =>
        {
            for (var i = 0; i < TemplateSettings.GiveBackChoices.Count; i++)
            {
                ((ToolStripMenuItem)menu.DropDownItems[i]).Checked = TemplateSettings.GiveBackChoices[i] == _settings.GiveBackMs;
            }
        };
        return menu;
    }

    /// <summary>
    /// TP-4.8: a template of several lines for a terminal, which runs each line as it is pasted: asked in the launcher
    /// before it hides, one line the first answer, as it is the second, nothing the cancel.
    /// </summary>
    private void AskBeforeLinesRun(bool takeSelection, int lines)
    {
        var title = Selected?.Title ?? "This template";
        // Not ByUser (AX-6.4): it is asked after the template's text is read, an await after the user's key.
        ShowNotice(new Notice($"{PasteTarget.ConsoleQuestion(title, lines)}. Put it in how?", "Put it in on one line: its lines joined by spaces, nothing run until you press Enter. Put it in as it is: each line runs as it arrives. Cancel: nothing is put in.",
        [
            new OverlayChoice("Put it in on &one line", () => PutIn(takeSelection, LineBreaks.OneLine), IsDefault: true),
            new OverlayChoice("Put it in &as it is, each line runs", () => PutIn(takeSelection, LineBreaks.Kept)),
            new OverlayChoice("&Cancel", IsCancel: true),
        ]));
    }

    /// <summary>
    /// Enter (TP-4.1) and Ctrl+Enter (TP-4.2): the window hides and gives the front back; once the program it came
    /// from is in front again, Ctrl+Enter first sends it the copy key and takes what it copies as the template's
    /// selection; then the filled text goes on the clipboard, marked as not for a clipboard history (TP-4.3), the
    /// paste key is sent, the caret is moved back to its mark by Left keys (TP-2.3), and the clipboard's text of
    /// before is given back. When another window is in front by then, no key is sent and the text waits on the
    /// clipboard. A template of several lines (TP-4.8) goes into a field of one line made one line, and into a
    /// terminal only after a question, <paramref name="breaks"/> then the answer.
    /// </summary>
    private void PutIn(bool takeSelection, LineBreaks? breaks = null) => Do(async () =>
    {
        if (await TextAsync() is not { } text)
        {
            return;
        }

        var before = _clipboard;
        var beforeWasPrivate = _clipboardPrivate;
        if (!takeSelection && TextTemplate.Expand(text, string.Empty, before).Text.Length == 0)
        {
            Announce(MakesNothing, true);
            return;
        }

        var target = ForegroundBefore;
        var lineBreaks = breaks ?? WindowInFront.LineBreaksOf(target);
        var preview = TextTemplate.Expand(text, string.Empty, before);
        if (breaks is null && lineBreaks == LineBreaks.EachLineRuns && TextTemplate.HasLines(preview))
        {
            AskBeforeLinesRun(takeSelection, PasteTarget.LinesOf(preview.Text));
            return;
        }

        // TP-7.3: that a template was put in, never its name or its text.
        Log.Info("Hidden: a template put in");
        HideWindow();
        await Task.Delay(PasteDelayMs);
        if (target == 0 || GetForegroundWindow() != target)
        {
            // TP-4.1: nothing typed into a window the user did not come from; the text waits on the clipboard, as a
            // private copy when it holds the text of one (TP-4.3).
            LeaveOnClipboard(TextTemplate.Expand(text, string.Empty, before).Text, PasteTarget.CopiedAsPrivate(text, beforeWasPrivate));
            Log.Info("The paste was left undone: another window is in front");
            return;
        }

        // A key the user still holds (Ctrl of the hotkey or of Ctrl+Enter) would join every key sent from here.
        if (!await KeySender.WaitForModifiersUpAsync(ModifiersMs))
        {
            Log.Info("A modifier key was still down when the keys were sent");
        }

        // TP-4.2: Ctrl+Enter sends the copy key; Enter reads the selection through UI Automation where the field gives
        // its text, for a template that has {selection}, with no key sent.
        var selection = takeSelection ? await TakeSelectionAsync()
            : text.Contains(TextTemplate.SelectionMark, StringComparison.Ordinal) ? await Task.Run(FocusedText.SelectedText) ?? string.Empty
            : string.Empty;
        var made = TextTemplate.Expand(text, selection, before);
        if (PasteTarget.MadeOneLine(breaks, lineBreaks, TextTemplate.HasLines(made)))
        {
            // TP-4.8: a field of one line keeps only a paste's first line; and a terminal runs each line, so lines
            // that came with the selection, after the question could be asked, go in on one line, nothing run.
            made = TextTemplate.OneLine(made);
            Log.Info("The template was put in on one line");
        }

        if (made.Text.Length == 0)
        {
            Log.Info("Nothing was pasted: the template made no text");
            return;
        }

        // TP-D10: where the field gives its text, the mark is pasted and found; elsewhere the Left keys place the caret.
        var marked = TemplateStore.WithCaretMark(made);
        var findMark = marked is not null && await Task.Run(FocusedText.Readable);
        // The marks the text holds before the caret already, counted before the paste: only one more is the pasted one.
        var marksBefore = findMark ? await Task.Run(() => FocusedText.MarksBeforeCaret(TextTemplate.CaretMark)) : null;
        findMark = marksBefore is not null;
        uint sequence;
        try
        {
            sequence = PrivateClipboard.Copy(findMark ? marked! : made.Text);
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException)
        {
            Log.Error("The clipboard could not be written: " + ex.GetType().Name);
            return;
        }

        KeySender.SendCtrlV();
        Log.Info("Pasted");
        if (findMark)
        {
            // The mark's coming tells that the paste is in, however slow the program: then it is selected and
            // deleted, and the clipboard can go back at once.
            var found = await Task.Run(() => FocusedText.SelectMarkBeforeCaret(TextTemplate.CaretMark, marksBefore ?? 0, MarkMs));
            if (found && GetForegroundWindow() == target)
            {
                KeySender.SendDelete();
                Log.Info("The caret placed at its mark");
            }
            else
            {
                Log.Info("The caret's mark was not found after the paste; it stays in the text");
            }

            await Task.Delay(SettleMs);
        }
        else
        {
            // The program takes the paste before the caret moves and before the clipboard changes back.
            await Task.Delay(SettleMs);
            if (GetForegroundWindow() == target)
            {
                KeySender.SendLeft(TemplateStore.LeftKeys(made));
            }

            // How long is the user's setting (TP-4.3, Options, Wait before the clipboard comes back): a program that pastes late would paste the old text.
            await Task.Delay(_settings.GiveBackMs);
        }

        GiveBack(before, beforeWasPrivate, sequence);
    });

    /// <summary>
    /// The other program's selection (TP-4.2): the copy key sent to it, and what it then puts on the clipboard, told
    /// by the clipboard's sequence number, waited for half a second at most; empty when it copies nothing. The
    /// clipboard's own text of before is given back after the paste.
    /// </summary>
    private static async Task<string> TakeSelectionAsync()
    {
        var sequence = PrivateClipboard.Sequence;
        KeySender.SendCtrlC();
        for (var tries = 0; tries < 10 && PrivateClipboard.Sequence == sequence; tries++)
        {
            await Task.Delay(50);
        }

        return PrivateClipboard.Sequence == sequence ? string.Empty : ClipboardText();
    }

    /// <summary>
    /// TP-4.3: the text the clipboard held when the launcher came up, put back when it was plain text, not copied as
    /// private, and nothing else was copied since the template went on it (<see cref="PasteTarget.GivesBack"/>). A
    /// private copy (a password) is not put back: the template stays on the clipboard, marked as it was put there.
    /// </summary>
    private static void GiveBack(string before, bool beforeWasPrivate, uint sequence)
    {
        if (!PasteTarget.GivesBack(before, beforeWasPrivate, PrivateClipboard.Sequence == sequence))
        {
            if (beforeWasPrivate && before.Length > 0)
            {
                Log.Info("The clipboard's text of before was a private copy: not put back");
            }

            return;
        }

        LeaveOnClipboard(before);
    }

    /// <summary>
    /// A text put on the clipboard from the hidden window: a clipboard another program holds is logged, since there
    /// is no window to say it in. With <paramref name="asPrivate"/> it is put there as a private copy, marked as not
    /// for a clipboard history (TP-4.3): a template filled from a private copy carries that text, and left as plain
    /// text it would leave a password inside it open to the clipboard histories.
    /// </summary>
    private static void LeaveOnClipboard(string text, bool asPrivate = false)
    {
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            if (asPrivate)
            {
                PrivateClipboard.Copy(text);
            }
            else
            {
                AxClipboard.SetText(text);
            }
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException)
        {
            Log.Info("The clipboard could not be written: " + ex.GetType().Name);
        }
    }

    /// <summary>Shift+Enter (TP-4.4): the filled text on the clipboard for the user's own paste, and the window hidden.</summary>
    private void CopyOnly() => Do(async () =>
    {
        if (await TextAsync() is not { } text)
        {
            return;
        }

        var made = TextTemplate.Expand(text, string.Empty, _clipboard);
        if (made.Text.Length == 0)
        {
            Announce(MakesNothing, true);
        }
        // A text filled from a private copy (a password) stays a private copy (TP-4.3).
        else if (PasteTarget.CopiedAsPrivate(text, _clipboardPrivate))
        {
            LeaveOnClipboard(made.Text, asPrivate: true);
            HideWindow();
        }
        // No word of it (the maintainer's choice of 2026-11-23, with axClip's): NVDA speaks the window the hide gives the
        // front back to, and never heard a "Copied" said as the window hid. Coming back is the sign.
        else if (CopyText(made.Text, null))
        {
            HideWindow();
        }
    });

    /// <summary>F7 (TP-4.8): the template's own text, marks and all, in a notice.</summary>
    private void ReadInFull()
    {
        if (Selected is not { } template)
        {
            Announce(NothingSaid, true);
            return;
        }

        var lines = template.Text.ReplaceLineEndings("\n").Split('\n').Length;
        ShowNotice(Notice.Plain($"{template.Title}, {lines} {(lines == 1 ? "line" : "lines")}", template.Text).ByUser());
    }

    /// <summary>Ctrl+B (TP-4.6): the browser, a window of its own; the launcher hides and leaves the front to it.</summary>
    private void OpenBrowser()
    {
        Log.Info("Hidden: the browser opened");
        HideWindow(giveBack: false);
        WindowMenu.Start(Dispatch.AxTemplate, null);
    }

    /// <summary>The clipboard's text now; empty when it holds none or another program holds it open.</summary>
    private static string ClipboardText()
    {
        try
        {
            return AxClipboard.ContainsText() ? AxClipboard.GetText() : string.Empty;
        }
        catch (ExternalException)
        {
            return string.Empty;
        }
    }
}

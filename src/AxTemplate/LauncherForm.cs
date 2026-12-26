using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Core.Events;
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

    /// <summary>
    /// The selection the search key took (TP-4.9), while the launcher shows for it: Put in puts the template in in its
    /// place, after the one check (<see cref="PlaceHolds"/>), and that text is the template's <c>{selection}</c>; null
    /// when nothing was taken, the launcher as a second start or the plain key shows it.
    /// </summary>
    private Taken? _taken;

    /// <summary>Whether the showing under way gives the field its text selected whole (TP-4.9): a selection of one line taken, so that typing replaces it and Backspace clears it.</summary>
    private bool _fieldSelected;

    /// <summary>Whether a key that takes the text in hand noted the clipboard's text before anything was copied: the next showing keeps that note.</summary>
    private bool _clipboardNoted;

#if AXKIT_TEST_BUILD
    /// <summary>A request of the start that made this window (<c>--search</c> or <c>--replace</c> with its words), carried out once the window is made; null for none. The Test build's alone (docs/axKit/test-build.json).</summary>
    private readonly (string Kind, string Words)? _firstRequest;
#endif

    public LauncherForm(bool hidden, TemplateSettings settings, string? settingsError, (string Kind, string Words)? request = null)
        : base(AxTemplateApp.Name, settings, TemplateSettings.DefaultPath, settingsError, hidden)
    {
        _settings = settings;
#if AXKIT_TEST_BUILD
        _firstRequest = request;
#endif

        // ---- menus and keys (TP-7.1): one command list (docs/axKit/app-kit.md AK-2), each key from the table; the
        // match keys first, as in axClip ----
        AddMatchKeys(AxTemplateKeys.NextMatch, AxTemplateKeys.PreviousMatch, AxTemplateKeys.FirstMatch, AxTemplateKeys.LastMatch);
        var session = new ToolStripMenuItem();
        Add(session, new Command("Open the &browser", AxTemplateKeys.OpenBrowser, OpenBrowser) { Mark = CommandMark.Open });
        AddHideAndQuit(session, AxTemplateKeys.Hide);
        var context = new ToolStripMenuItem();
        // Security rule SR-108: A command whose question could not show what it would send is never offered to axKit Tools.
        // Never for axKit Tools: what goes into the program in front is the template filled with the clipboard's text
        // and the other program's selection, read only after the window hid, so no question could show it whole
        // before it is typed there.
        CommandPalette.NeverForAxKitTools(Add(context, new Command("&Put in", AxTemplateKeys.PutIn, () => PutIn(takeSelection: false)) { Mark = CommandMark.Act }), WithheldReason.PutIn);
        // Security rule SR-108: A command whose question could not show what it would send is never offered to axKit Tools.
        // Ctrl+Enter is the bundle's main action (AX-8.10): here, the template put in around what is selected in
        // the program in front, which is sent the copy key for it (TP-4.2, TP-D4).
        CommandPalette.NeverForAxKitTools(Add(context, new Command("Put in, with that program's &selection", BundleKeys.MainAction, () => PutIn(takeSelection: true)) { Mark = CommandMark.Act }), WithheldReason.PutIn);
        Add(context, new Command("&Copy without putting in", AxTemplateKeys.CopyOnly, CopyOnly) { Mark = CommandMark.Act });
        Add(context, new Command("&Read in full", AxTemplateKeys.ReadInFull, ReadInFull) { Mark = CommandMark.Read });

        var options = new ToolStripMenuItem();
        // TP-1.3: the launcher's three system-wide keys, each the user's to change.
        options.DropDownItems.Add(HotkeysMenu("&Search"));
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu(StartWithWindowsItem(), SayFirstMatchItem()));
        // A submenu of choices: on Options itself, since a menu item is never deeper than three (AX-9).
        options.DropDownItems.Add(GiveBackMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, HelpText.ResourcesLabel, HelpText.Resources);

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
        $"Replace at once: {(object?)_settings.ReplaceKey ?? "no key"}, {(ExtraHotkeyRegistered(0) ? "registered" : "not registered")}",
        $"New template from the selected text or word: {(object?)_settings.NewTemplateKey ?? "no key"}, {(ExtraHotkeyRegistered(1) ? "registered" : "not registered")}",
    ];

    protected override IReadOnlyList<string> RestartArguments() => [Dispatch.AxTemplate, AxTemplateApp.LauncherArgument];

    /// <summary>
    /// TP-1.3: the launcher's two keys beside its own, in this order (the start registers their keys in it,
    /// AxTemplateApp.Run, and the diagnostics read them by it): Replace at once,
    /// New template from the selected text or word. Neither is a menu item a tool could run (TP-D7): what they take and
    /// type is read from another program after the key. The launcher's own key, the search, takes the selection
    /// (<see cref="OnHotkey"/>).
    /// </summary>
    protected override IReadOnlyList<ExtraHotkey> ExtraHotkeys =>
    [
        new("&Replace at once", () => Do(ReplaceAtOnceAsync),
            text => ChangeSettings<TemplateSettings>(settings => settings.ReplaceHotkeyText = text)),
        new("&New template from the selected text or word", () => Do(NewTemplateAsync),
            text => ChangeSettings<TemplateSettings>(settings => settings.NewTemplateHotkeyText = text)),
    ];

    /// <summary>
    /// The search, the launcher's own key (TP-4.9, the maintainer's decision of 2026-12-20, "Merge, selection only"): the
    /// selection of the program in front read first, then the launcher shown with it (<see cref="SearchAsync"/>); the
    /// base's own showing is not used. The base hides the window itself when the key is pressed in it.
    /// </summary>
    protected override bool OnHotkey()
    {
        if (_searching)
        {
            // A second press while the first one's read of the program in front has not ended (the reader's finding of
            // 2026-12-20): one read, one showing. The press is heard as a press the window passes over (bundle AX-7.3e,
            // the maintainer's decision of 2026-12-21, "minimal messages, never silence"): the refused sound alone, as a
            // press a question's hold takes (AX-6.4), and no words, since the first press's launcher comes up the moment
            // its read ends and says itself (TP-4.9).
            Log.Info("The search key pressed while its read ran: passed over");
            EventDoor.Raise(EventKind.Refused);
            return true;
        }

        Do(SearchAsync);
        return true;
    }

    /// <summary>Whether the search key's read of the program in front runs now (<see cref="SearchAsync"/>): a press of the key meanwhile is passed over.</summary>
    private bool _searching;

    /// <summary>
    /// What the search key took is kept for the showing it was taken for and no longer (the reader's finding of
    /// 2026-12-20): as the window hides, by any way, the selection taken and the field's text go, so that a hidden
    /// launcher holds nothing of another program's text.
    /// </summary>
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible && !Disposing && !IsDisposed)
        {
            _taken = null;
            SearchField.Clear();
        }
    }

#if AXKIT_TEST_BUILD
    /// <summary>A second start's "show" (TP-1.2): with <c>--search</c> or <c>--replace</c> and its words, that request; otherwise the window's own showing, nothing taken, the base's, which Release has alone (docs/axKit/test-build.json).</summary>
    protected override Action? TakeHandOver(HandOver message) =>
        AxTemplateApp.Requests && message.Verb == AppMessage.Show && message.Paths.Count == 2 && message.Paths[0] is AxTemplateApp.SearchRequest or AxTemplateApp.ReplaceRequest
            ? () => Do(() => TakeRequestAsync(message.Paths[0], message.Paths[1]))
            : base.TakeHandOver(message);

    /// <summary>The first start's request carried out once the window is made; the Test build's alone.</summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_firstRequest is { } request)
        {
            // Posted after the base's own showing, so that the words go into the window it shows.
            BeginInvoke(() => Do(() => TakeRequestAsync(request.Kind, request.Words)));
        }
    }
#endif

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

        // TP-4.9: a selection of one line taken is in the field, selected whole before the window shows, so that the
        // focus arrives on it so.
        if (_fieldSelected)
        {
            _fieldSelected = false;
            SearchField.SelectAll();
        }

        // A key that took the text in hand noted the clipboard as it took it (TP-4.9); a showing with nothing taken
        // notes it now, and has no text in hand.
        if (_clipboardNoted)
        {
            _clipboardNoted = false;
        }
        else
        {
            _taken = null;
            (_clipboard, _clipboardPrivate) = NoteClipboard();
        }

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

        var text = await FreshTextAsync(template);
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
            var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem(said, null, (_, _) =>
            {
                ChangeSettings<TemplateSettings>(settings => settings.GiveBackMs = choice);
                Announce($"The clipboard comes back {TemplateSettings.SaidWait(choice)} after a template is put in", true);
            }), CommandMark.Change));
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
    /// terminal only after a question, <paramref name="breaks"/> then the answer. Where the search key took a
    /// selection (TP-4.9), Enter and Ctrl+Enter are one: the template goes in in that selection's place after the one
    /// check, the selection its <c>{selection}</c>, and no copy key is sent.
    /// </summary>
    private void PutIn(bool takeSelection, LineBreaks? breaks = null) => Do(async () =>
    {
        if (await TextAsync() is not { } text)
        {
            return;
        }

        var before = _clipboard;
        var beforeWasPrivate = _clipboardPrivate;
        // TP-4.9: the selection the search key took, already read: no copy key, Ctrl+Enter's included, and its place
        // checked before the paste; its window, the one it was read from, is the one pasted into.
        var taken = _taken;
        var inHand = taken?.InHand;
        if (!takeSelection && TextTemplate.Expand(text, inHand?.Text ?? string.Empty, before).Text.Length == 0)
        {
            Announce(MakesNothing, true);
            return;
        }

        // In a test run only a window of the run's own is read and pasted into (the take's own rule, SR-104).
        var target = LaunchSelection.WindowOfRun(taken is not null ? taken.Target : ForegroundBefore);
        var lineBreaks = breaks ?? WindowInFront.LineBreaksOf(target);
        var preview = TextTemplate.Expand(text, string.Empty, before);
        if (breaks is null && lineBreaks == LineBreaks.EachLineRuns && TextTemplate.HasLines(preview))
        {
            AskBeforeLinesRun(takeSelection, PasteTarget.LinesOf(preview.Text));
            return;
        }

        // TP-7.3: that a template was put in, never its name or its text.
        Log.Info("Hidden: a template put in");
        var field = SearchField.Text;
        _taken = null;
        HideWindow();
        await Task.Delay(PasteDelayMs);
        if (inHand is not null && GetForegroundWindow() != target)
        {
            // TP-4.10's one check, its first half: the window the text in hand was read from is in front.
            NotPutIn(taken!, field);
            return;
        }

        if (target == 0 || GetForegroundWindow() != target)
        {
            // TP-4.1: nothing typed into a window the user did not come from; the text waits on the clipboard, as a
            // private copy when it holds the text of one (TP-4.3).
            LeaveOnClipboard(TextTemplate.Expand(text, inHand?.Text ?? string.Empty, before).Text, PasteTarget.CopiedAsPrivate(text, beforeWasPrivate));
            Log.Info("The paste was left undone: another window is in front");
            return;
        }

        // A key the user still holds (Ctrl of the hotkey or of Ctrl+Enter) would join every key sent from here.
        if (!await KeySender.WaitForModifiersUpAsync(ModifiersMs))
        {
            Log.Info("A modifier key was still down when the keys were sent");
        }

        if (inHand is not null && !await PlaceHolds(taken!))
        {
            // Its second half: the text in hand selected in its place reads back as it was taken.
            NotPutIn(taken!, field);
            return;
        }

        // TP-4.9: the text in hand, read before the launcher showed and selected in its place just now, with the blanks
        // that stood around it kept around the template. TP-4.2: Ctrl+Enter sends the copy key;
        // Enter reads the selection through UI Automation where the field gives its text, for a template that has
        // {selection}, with no key sent.
        var selection = inHand is not null ? inHand.Text
            : takeSelection ? await TakeSelectionAsync()
            : text.Contains(TextTemplate.SelectionMark, StringComparison.Ordinal) ? await Task.Run(() => FocusedText.SelectedText(target)) ?? string.Empty
            : string.Empty;
        // TP-4.1 (the maintainer's decision of 2026-12-21, "Yes, the same sound"): the sound of success the moment the
        // paste key went out, as Replace at once's, never when nothing was pasted; no words (the program in front shows
        // the text).
        await PasteAsync(target, TextTemplate.Expand(inHand?.Around(text) ?? text, selection, before), breaks, lineBreaks, before, beforeWasPrivate, () => EventDoor.Raise(EventKind.Succeeded));
    });

    /// <summary>
    /// The paste itself (TP-4.1, TP-D10), once the program <paramref name="target"/> is in front and no key of the
    /// user's hand is down: the filled text <paramref name="made"/> made one line where the place keeps one line
    /// (TP-4.8), put on the clipboard as a private copy, the paste key, the caret placed at its mark or by the Left keys,
    /// and the clipboard's text of before given back (TP-4.3). Put in and Replace at once both end here.
    /// <paramref name="sent"/> runs right after the paste key went out, and never when nothing was pasted (a template
    /// that made no text, a clipboard that could not be written, <paramref name="target"/> no longer in front just
    /// before the key, or a key Windows did not take, <see cref="KeySender.SendCtrlV"/>): the sound of success of both.
    /// A program running as administrator refuses the keys without Windows saying so, so there the sound plays though
    /// nothing went in. When the key was not sent, <paramref name="notSent"/> null (Enter) leaves the text on the
    /// clipboard, as Enter does when another window is in front (TP-4.1); given (Replace at once), the clipboard's text
    /// of before is given back and <paramref name="notSent"/> runs, the place's own failure.
    /// </summary>
    private async Task PasteAsync(nint target, TemplateText made, LineBreaks? breaks, LineBreaks lineBreaks, string before, bool beforeWasPrivate, Action? sent = null, Action? notSent = null)
    {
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
        var findMark = marked is not null && await Task.Run(() => FocusedText.Readable(target));
        // The marks the text holds before the caret already, counted before the paste: only one more is the pasted one.
        var marksBefore = findMark ? await Task.Run(() => FocusedText.MarksBeforeCaret(target, TextTemplate.CaretMark)) : null;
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

        // The window the paste is meant for, checked once more just before the key; the success only when it was in front
        // and Windows took every key of the paste.
        if (GetForegroundWindow() != target || !KeySender.SendCtrlV())
        {
            Log.Info("The paste was not made: another window came in front, or Windows did not take the paste key");
            if (notSent is null)
            {
                // Enter: the text waits on the clipboard for the user's own paste, without the caret's mark (TP-4.1).
                if (findMark)
                {
                    LeaveOnClipboard(made.Text, asPrivate: true);
                }
            }
            else
            {
                GiveBack(before, beforeWasPrivate, sequence);
                notSent();
            }

            return;
        }

        Log.Info("Pasted");
        sent?.Invoke();
        if (findMark)
        {
            // The mark's coming tells that the paste is in, however slow the program: then it is selected and
            // deleted, and the clipboard can go back at once.
            var found = await Task.Run(() => FocusedText.SelectMarkBeforeCaret(target, TextTemplate.CaretMark, marksBefore ?? 0, MarkMs));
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
    }

    // ---- the keys beside the launcher's own (TP-4.9 to TP-4.11) ----

    /// <summary>
    /// What a key beside the launcher's own took (TP-4.9): the text in hand, null for none; the window it was read
    /// from, which a paste goes to and the front goes back to; the clipboard's text as it was then, with whether it was
    /// copied as private (TP-4.3), for <c>{clipboard}</c> and to be given back; and where the text stands in its field
    /// (<see cref="FocusedText.Place"/>), selected only right before a paste, null for words a test run handed over,
    /// which have no place and so are never pasted over.
    /// </summary>
    private sealed record Taken(TextInHand? InHand, nint Target, string Before, bool BeforePrivate, FocusedText.Place? Where = null);

    /// <summary>
    /// The one check before the text in hand is pasted over (TP-4.10, the second look's finding of 2026-12-19), once its
    /// window is in front again: its place selected, and the selection read back as the text was taken. False for a
    /// text with no place.
    /// </summary>
    private static async Task<bool> PlaceHolds(Taken taken)
    {
        if (taken.InHand is not { } inHand || taken.Where is not { } where)
        {
            return false;
        }

        var holds = await Task.Run(() => FocusedText.SelectAndCheck(where, inHand.Whole, taken.Target));
        if (!holds)
        {
            Log.Info("Not put in: the text in hand did not read back in its place");
        }

        return holds;
    }

    /// <summary>The words said when the one check fails after Enter in the launcher (TP-4.10): nothing was pasted or sent.</summary>
    private const string PlaceChanged = "Not put in: the place of the text changed";

    /// <summary>The check failed after Enter in the launcher: nothing pasted, the launcher shown again with what its field held and <see cref="PlaceChanged"/>. Replace at once's own failure shows no window and gives the same words from behind (<see cref="NothingReplaced"/>).</summary>
    private void NotPutIn(Taken taken, string field) => ShowFor(taken, field, PlaceChanged);

    /// <summary>The clipboard's text now and whether it was copied as private (TP-4.3): the marks first, then the text, and the sequence number around both, so that a copy that landed in between counts as private, the safe answer when the marks may be another copy's.</summary>
    private (string Text, bool Private) NoteClipboard()
    {
        var sequence = PrivateClipboard.Sequence;
        var marked = PrivateClipboard.HoldsPrivateCopy(Handle);
        var text = ClipboardText();
        return (text, marked || PrivateClipboard.Sequence != sequence);
    }

    /// <summary>
    /// The text in hand of the program in front (TP-4.9), the same for the three keys, read through UI Automation alone:
    /// no key is sent to the program, nothing in it is selected, and the clipboard is only noted (for <c>{clipboard}</c>),
    /// never written. <paramref name="taking"/> says what is read where nothing is selected: the word at the caret for
    /// Replace at once and New template, nothing for the search (<see cref="TextInHand.Taking"/>). Nothing is taken from
    /// a console (TP-D4), from a window of a sensitive app of axKit's or of one whose app cannot be told (the judgement
    /// of axHelp's screenshot, <see cref="SensitiveWindow.AppOf"/>), from a field that says it is a password, or from
    /// one that gives no text: no copy key in its place (TP-D11: in axPass it is Copy password, in axFile it copies
    /// files, in a terminal not on the console list it ends the running command, and it costs the user's clipboard).
    /// Null when a window of this process is in front: the keys take the text of another program; with no window in
    /// front, or in a test run with a window in front that is not the run's own, the empty take (nothing
    /// read); the text is read only from the focused element in the window in front. The take is the bundle's launch sequence's
    /// (<see cref="LaunchSelection.TakeInHandAsync"/> over <see cref="SelectionInFront.InHand"/>, the same refusals for
    /// every app, SR-104), waited for as long as the program takes, with no bound of axKit's on the read (TP-4.9); its log
    /// says how long the read took, in milliseconds, and never the text (TP-7.3).
    /// </summary>
    private async Task<Taken?> TakeInHandAsync(TextInHand.Taking taking)
    {
        var target = LaunchSelection.FrontToTakeFrom(shown: false);
        if (target == 0)
        {
            // The sequence refused the window in front: one of this process (null), or none at all, or in a test run a
            // window that is not the run's own (the empty take: the search shows plainly, New template
            // opens its form empty).
            var front = GetForegroundWindow();
            GetWindowThreadProcessId(front, out var owner);
            if (front != 0 && owner == (uint)Environment.ProcessId)
            {
                Log.Info("A key that takes the text in hand, pressed in axTemplate itself: nothing taken");
                return null;
            }

            Log.Info("A key that takes the text in hand, with no window in front or, in a test run, another program's: nothing taken");
            var (noted, notedPrivate) = NoteClipboard();
            return new Taken(null, front, noted, notedPrivate);
        }

        var (before, beforePrivate) = NoteClipboard();
        return await LaunchSelection.TakeInHandAsync(target, taking) is { } read
            ? new Taken(TextInHand.From(read.Text), target, before, beforePrivate, read.Where)
            : new Taken(null, target, before, beforePrivate);
    }

    /// <summary>
    /// The launcher brought up with a text in hand: by the search with a selection taken (TP-4.9), and again when the one
    /// check fails after its Enter (TP-4.10); never by Replace at once, which shows no window. What was taken is kept for
    /// Put in, the clipboard as it was noted, and the field given <paramref name="field"/>, selected whole when it holds
    /// a text (so that typing replaces it and Backspace clears it), with <paramref name="said"/> said in place of the
    /// first match when given. The note holds for this showing alone: when the launcher already had the focus, no
    /// showing reads it, and the next showing by the launcher's own key starts afresh (the reader's finding F8 of
    /// 2026-12-19).
    /// </summary>
    private void ShowFor(Taken taken, string field, string? said)
    {
        _taken = taken;
        (_clipboard, _clipboardPrivate) = (taken.Before, taken.BeforePrivate);
        _clipboardNoted = true;
        _fieldSelected = field.Length > 0;
        ShowWindowInFront(field, said);
        if (_fieldSelected)
        {
            // The window had the focus already, so no showing came through PrepareShowing: the text selected here.
            _fieldSelected = false;
            SearchField.SelectAll();
        }

        _clipboardNoted = false;
    }

    /// <summary>
    /// The search (TP-4.9), the launcher's own key, Ctrl+Shift+Right bracket: the selection of the program in front read
    /// (<see cref="TextInHand.Taking.SelectionAlone"/>, never the word at the caret), then the launcher with it in the
    /// field, selected whole, and the matches made from it; Enter puts the chosen template in in its place after the one
    /// check (<see cref="PlaceHolds"/>), also when the filter was changed or cleared; Escape leaves the program as it was.
    /// A selection of several lines leaves the field empty and says so; with no selection, or none that can be taken, the
    /// launcher shows as a second start shows it, with nothing said beyond its own opening.
    /// </summary>
    private async Task SearchAsync()
    {
        _searching = true;
        Taken? taken;
        try
        {
            taken = await TakeInHandAsync(TextInHand.Taking.SelectionAlone);
        }
        finally
        {
            _searching = false;
        }

        if (taken is { InHand: { } inHand })
        {
            ShowFor(taken, inHand.FieldText, inHand.SaidAsShown);
            return;
        }

        _taken = null;
        ShowWindowInFront();
    }

    /// <summary>Replace at once (TP-4.10), Ctrl+Shift+Left bracket: the text in hand read and replaced by the one template it names, or nothing changed and the sound of nothing found; the launcher is never shown.</summary>
    private async Task ReplaceAtOnceAsync()
    {
        if (await TakeInHandAsync(TextInHand.Taking.SelectionOrWord) is { } taken)
        {
            await ReplaceAsync(taken);
            return;
        }

        // Pressed in a window of axTemplate's own: the key's one other outcome, as for any text not taken.
        NothingReplaced("pressed in axTemplate itself", NoTextTaken);
    }

    /// <summary>
    /// The text in hand replaced by the one template it names (TP-4.10, <see cref="TemplateMatch.Fitting"/>), in the
    /// program it was read from, once the one check holds: that window in front, the text's place selected and read back
    /// as it was taken. Two outcomes alone, and the launcher is never shown: the text replaced, or nothing in the program
    /// changed and <see cref="NothingReplaced"/>, the sound of nothing found and then why in words (with no text in hand,
    /// a text of several lines, no template or several that fit, a template that makes no text, and the check failing),
    /// by a Windows notification from the hidden launcher (the maintainer's decisions of 2026-12-21). A shown launcher,
    /// which only a test run's door reaches this way, keeps its field and its list as they were, and says the words.
    /// </summary>
    private async Task ReplaceAsync(Taken taken)
    {
        if (taken.InHand is not { } inHand)
        {
            NothingReplaced("no text in hand", NoTextTaken);
            return;
        }

        if (inHand.HasLines)
        {
            // Several lines name no template (TemplateMatch.Fitting matches a name, which is one line).
            NothingReplaced("a text of several lines", NoMatchingTemplate);
            return;
        }

        // The folder read again (TP-2.5), or the templates as they were last read; the launcher's list is not made again.
        var templates = _templates;
        try
        {
            var path = _folder;
            templates = (await Task.Run(() => TemplateStore.Read(path))).Templates;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
            // TP-7.3: that it failed, never a name.
            Log.Error("The templates' folder could not be read: " + ex.GetType().Name);
        }

        IReadOnlyList<Template> fitting = TemplateMatch.Fitting(templates, inHand.Text);
        if (fitting.Count > 1)
        {
            // TP-4.10: several names fit, so none is meant; nothing is replaced unasked. The search with the selection lists them.
            NothingReplaced("several templates fit", SeveralMatch);
            return;
        }

        if (fitting is not [var best])
        {
            NothingReplaced("no matching template", NoMatchingTemplate);
            return;
        }

        var text = await FreshTextAsync(best);
        if (TextTemplate.Expand(text, inHand.Text, taken.Before).Text.Length == 0)
        {
            NothingReplaced("the template makes no text", MakesNoText);
            return;
        }

        // The keys of the hotkey still down would join the paste key (TP-D10).
        if (!await KeySender.WaitForModifiersUpAsync(ModifiersMs))
        {
            Log.Info("A modifier key was still down when the keys were sent");
        }

        // TP-4.10's one check: the window the text was read from in front, and the text, selected in its place, as it
        // was taken; else nothing is pasted or sent.
        if (taken.Target == 0 || GetForegroundWindow() != taken.Target || !await PlaceHolds(taken))
        {
            NothingReplaced("not put in, the place of the text changed", PlaceChanged);
            return;
        }

        var recent = TemplateMatch.Used(_settings.RecentTemplates, best.Title);
        KeepRecent<TemplateSettings>(settings => settings.RecentTemplates = [.. recent]);
        // TP-7.3: that a template was put in, never its name or the text it replaced.
        Log.Info("Replace at once: a template put in");
        // TP-4.10: the sound of success the moment the paste key went out, never when nothing was pasted, and nothing
        // in words (the program in front shows the text); a paste not made at the last moment (its window no longer in
        // front, or a key Windows did not take) is the one failure, with the check's own words.
        await PasteAsync(taken.Target, TextTemplate.Expand(inHand.Around(text), inHand.Text, taken.Before), null, WindowInFront.LineBreaksOf(taken.Target), taken.Before, taken.BeforePrivate, () => EventDoor.Raise(EventKind.Succeeded),
            () => NothingReplaced("not put in, the paste was not made", PlaceChanged));
    }

    /// <summary>
    /// Replace at once's one outcome besides the replacement (TP-4.10): nothing in the program changed, no window shown,
    /// the sound of nothing found, the same for every reason, raised at the door (it plays from the hidden window, which
    /// is not put away), and then <paramref name="words"/>, one of the fixed sentences below, by the door's
    /// <see cref="EventDoor.SayOrNotify"/>: a Windows notification from the hidden launcher, which NVDA reads, or said
    /// by the launcher when it is in front. Never a name, a text or a word of the user's: the notification stays in
    /// Windows' notification centre. The log says which <paramref name="outcome"/>, one of the method's own fixed words
    /// (TP-7.3).
    /// </summary>
    private void NothingReplaced(string outcome, string words)
    {
        Log.Info("Replace at once: " + outcome);
        EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);
        EventDoor.SayOrNotify(EventKind.NothingFound, this, words);
    }

    /// <summary>Replace at once with no text in hand (TP-4.10): nothing selected and no word at the caret, a field that gives no text, a password field, a console, a sensitive window, or a window of axTemplate's own.</summary>
    private const string NoTextTaken = "No text taken";

    /// <summary>Replace at once with a text that names no template, or a text of several lines (TP-4.10).</summary>
    private const string NoMatchingTemplate = "No matching template";

    /// <summary>Replace at once with a text that several templates' names fit, so that none is meant (TP-4.10).</summary>
    private const string SeveralMatch = "Several templates match";

    /// <summary>Replace at once with the one template that fits making no text: none written yet, or its marks empty just now (TP-4.7, TP-4.10). Its name is not said: it is the text in hand.</summary>
    private const string MakesNoText = "The template makes no text";

    /// <summary>A template's text with its file read again off the UI thread (TP-2.5), or its text as the folder's read gave it.</summary>
    private static async Task<string> FreshTextAsync(Template template)
    {
        try
        {
            return await Task.Run(() =>
                Changes.ReadOrNull(template.Path) is { } now && TemplateStore.Parse(template.Path, now) is { } fresh ? fresh.Text : template.Text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return template.Text;
        }
    }

    /// <summary>
    /// New template from the selected text or word (TP-4.11), Ctrl+Shift+Backslash: the text in hand read, nothing
    /// in the program changed (nothing selected, nothing sent), and the browser's own form of a new template in a
    /// window of this process, its Text the text in hand, which so never leaves the process (no command line, no file
    /// but the template). The form goes back to the program when it ends, unless the user stays in Templates. The folder
    /// is read off this thread before the window is made, so that the window comes up already in its form and nothing
    /// of the browser is shown or read first; while the read runs nothing is shown and nothing said.
    /// </summary>
    private async Task NewTemplateAsync()
    {
        if (await TakeInHandAsync(TextInHand.Taking.SelectionOrWord) is not { } taken)
        {
            // Pressed in a window of axTemplate's own (TP-4.9): nothing taken and no form, the sound of nothing found.
            EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);
            return;
        }

        var text = taken.InHand?.Text ?? string.Empty;
        var target = taken.Target;
        var quick = await Task.Run(() => BrowserForm.ReadForQuickAdd(text, target));
        var settings = TemplateSettings.Load(TemplateSettings.DefaultPath, out var settingsError);
        var browser = new BrowserForm(settings, settingsError, quick);
        Log.Info("A new template's form opened from the hotkey");
        browser.Show();
        WindowMenu.Activate(browser.Handle);
    }

#if AXKIT_TEST_BUILD
    /// <summary>
    /// A start's request in a test run of the Test build alone (TP-1.2, <see cref="AxTemplateApp.Requests"/>): <c>--search</c> with words
    /// shows the launcher as the search key does with a selection taken, the words that selection (a plain second
    /// start is the key with none); <c>--replace</c> with words does what Replace at once does with them: the sound of
    /// nothing found and why, no window shown, and a launcher on view left with its field and its list as they were,
    /// saying why itself. Nothing is taken from a program: the words are the start's own (the door the window scripts
    /// use, docs/axKit/automation.md), and with no place in any program they are never pasted over: a template they name
    /// ends in the failed check, the same sound and "Not put in".
    /// </summary>
    private async Task TakeRequestAsync(string kind, string words)
    {
        var (before, beforePrivate) = NoteClipboard();
        var target = Visible && ContainsFocus ? ForegroundBefore : GetForegroundWindow();
        var taken = new Taken(TextInHand.From(words), target, before, beforePrivate);
        if (kind == AxTemplateApp.ReplaceRequest)
        {
            await ReplaceAsync(taken);
            return;
        }

        if (taken.InHand is { } inHand)
        {
            ShowFor(taken, inHand.FieldText, inHand.SaidAsShown);
            return;
        }

        _taken = null;
        ShowWindowInFront();
    }
#endif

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

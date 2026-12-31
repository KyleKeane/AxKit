using System.Diagnostics;
using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Core.Audio;
using AxKit.Core.Events;
using AxKit.Core.Mcp;
using AxKit.Core.Updates;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The window every app of the bundle is built on (docs/axKit/SPEC.md AX-6.5): what the windows share and no app
/// copies. One class in partial files, one per section: this file (the hooks a window fills in, the menus every
/// window has, the keys, the window's place, the settings, the ways out to the system), <c>AxKitForm.Notices.cs</c>
/// (the notice flow with its one focus rule, and <see cref="Announce"/>), <c>AxKitForm.Find.cs</c> (find in a text
/// box, a list, a transcript and a notice's text), <c>AxKitForm.Fonts.cs</c> (the text font with its size keys and
/// picker), <c>AxKitForm.Palette.cs</c> (the command palette, AX-10) and <c>AxKitForm.Commands.cs</c> (the window's
/// commands as data, for the automation channel). The services with a flow of their own are
/// plain classes the window holds, each made in the constructor with the window as its one collaborator:
/// <see cref="UpdateFlow"/> (AX-3), <see cref="ProgramInstaller"/>
/// (AX-2.9), <see cref="ReportFlow"/>, <see cref="AiHelpFlow"/> and <see cref="AxKitToolsSetup"/>; the partial file of
/// each (<c>AxKitForm.Updates.cs</c>, <c>.Install.cs</c>, <c>.Report.cs</c>, <c>.Ai.cs</c>, <c>.Mcp.cs</c>) keeps the
/// members a window calls, the menu items and the hooks. A window derives from it, adds its controls (the
/// <see cref="Overlay"/> first, so that it docks over the rest), and fills in the hooks listed under "what the window
/// fills in".
/// </summary>
public abstract partial class AxKitForm : Form
{
    private const int SC_KEYMENU = 0xF100;
    private const int VK_MENU = 0x12;

    /// <summary>How long after an activation with Alt held a menu-bar Alt is taken as that Alt's release (see <see cref="WndProc"/>).</summary>
    private const int AltCarriedOverMs = 1500;

    /// <summary>Until when (<see cref="Environment.TickCount64"/>) a menu-bar Alt is the release of an Alt held as the window was activated; 0 when none was.</summary>
    private long _altCarriedOverUntil;

    /// <summary>Why the settings file could not be read, reported once the window shows; null when it was read.</summary>
    private readonly string? _settingsError;

    /// <summary>
    /// What the window's load said of the settings file, null when it read the whole file (AX-5.3): a derived window
    /// asks <see cref="SettingsFile.ValueRead"/> of it, with the member that decides, before a value of its settings
    /// acts on anything outside the file (axChatLocal's removal by age, the hotkey windows' Run key).
    /// </summary>
    protected string? SettingsLoadError => _settingsError;

    /// <param name="settingsError">What the settings loader reported for a file it could not read; the defaults are in use then (AX-5.3).</param>
    protected AxKitForm(string appName, WindowSettings settings, string settingsPath, string? settingsError = null)
    {
        // The thread's first message filter: the count of the user's moment sees every message (UserKeyMoment).
        MessageCount.Start();
        AppName = appName;
        Settings = settings;
        SettingsPath = settingsPath;
        _settingsError = settingsError;
        // The services the window holds, each a plain class with this window as its one collaborator.
        _installer = new ProgramInstaller(this);
        _updates = new UpdateFlow(this);
        _reports = new ReportFlow(this);
        _ai = new AiHelpFlow(this);
        _axKitTools = new AxKitToolsSetup(this);
        // AX-6.6a: the window's keys from an open drop-down of its menus.
        AddMenuKeyFilter();
        // With the role Window, NVDA speaks the window when it opens ("notes.md, axDown, C:\work\notes.md window") before the focused
        // control; without it the window is a nameless pane to NVDA and the app is never named (AX-7.1).
        AccessibleRole = AccessibleRole.Window;
        MinimumSize = new Size(500, 300);
        Size = new Size(900, 600);
        StartPosition = FormStartPosition.WindowsDefaultLocation;
        Overlay.Chosen += OnNoticeChoice;
        // AX-7.9: every notice's text moves by headings (h, 1 to 6), so a key onto one plays the heading sound.
        FollowHeadings(Overlay.BodyText);
        WireAnnouncing();
        // The log of events, as the bundle's switch says (off unless the user turned it on); read again at activation.
        EventLogger.FollowSettings(BundleSettings.DefaultPath);
        // The words of a refusal, as the bundle's switch says (on unless the user turned them off); read again at activation.
        _refusalWords.FollowSettings(BundleSettings.DefaultPath);
        // The theme file now, before the window's own constructor, which may take a display setting from it (TH-6);
        // painted in OnLoad once the controls exist. A Windows app theme change repaints every class from the theme's
        // defaults (docs/axKit/theme.md TH-3).
        LoadTheme();
        SystemColorsChanged += (_, _) => PaintTheme(this);
        _matchesSpeak.Tick += (_, _) => SayFirstMatch();
        // Both reach GitHub: act for axKit Tools (docs/axKit/app-kit.md AK-2.5).
        CommandPalette.Marked(_checkItem, CommandMark.Act).Click += (_, _) => CheckForUpdates(manual: true);
        CommandPalette.Marked(_updateItem, CommandMark.Act).Click += (_, _) => OfferKnownUpdate();
    }

    /// <summary>The app's name, which stands in the title of its windows after what they hold and names them in the Window menu (AX-9.6).</summary>
    protected internal string AppName { get; }

    /// <summary>The app's name as the user meets it (AX-11.2): "axChatCloud, access layer for Claude Code" for an access layer, the name alone otherwise; a window's title has the name alone (AX-9.6).</summary>
    private string AppTitle => Dispatch.ByName(AppName)?.Title ?? AppName;

    /// <summary>
    /// The title (AX-9.6, the maintainer's word of 2026-11-26): what the window holds open first, then the app's name
    /// alone, then the full path, so that NVDA says the place before the app as the focus lands on a new window
    /// ("music, axFile, C:\work\music"); the app's name alone for nothing open (<see cref="AxKitWindows.Title"/>).
    /// </summary>
    protected void SetTitle(Opened? opened) => SetTitle(opened, null);

    /// <summary>
    /// <see cref="SetTitle(Opened?)"/> with a last part after the path (axTerminal's shell, "work, axTerminal, C:\work,
    /// PowerShell"). The path the title names is kept as the place the window holds (<see cref="PlacesHeld"/>), the mark
    /// of unsaved changes before it left out.
    /// </summary>
    protected void SetTitle(Opened? opened, string? after)
    {
        var title = AxKitWindows.Title(AppName, opened);
        TitleHolding(after is null ? title : title + AxKitWindows.Separator + after, opened);
    }

    /// <summary>
    /// A title the app fixes whatever the window holds (axChatCloud's <c>--title</c>, axHelp's conversation: "axHelp"
    /// alone), with what it holds kept as the place, as <see cref="SetTitle(Opened?, string?)"/> keeps it.
    /// </summary>
    protected void SetFixedTitle(string title, Opened? holding) => TitleHolding(title, holding);

    /// <summary>
    /// The place the window holds set first (<see cref="AxKitWindows.PlaceOf"/>, <see cref="ReadPlaces"/>), then the
    /// title, so that Windows gets one title, with the door the window has there, not two in a row.
    /// </summary>
    private void TitleHolding(string title, Opened? holding)
    {
        _titlePlace = AxKitWindows.PlaceOf(holding);
        ReadPlaces();
        Title = title;
    }

    /// <summary>The full path of the file or folder the title names (<see cref="SetTitle(Opened?, string?)"/>); null for a window that names none.</summary>
    private string? _titlePlace;

    /// <summary>
    /// The files and folders the window holds open, which axKit Tools ask about (docs/axKit/mcp.md MC-7.0a): a window
    /// that holds one in axKit's own folders serves no tool (<see cref="ClosedRefusal"/>). By default the path its
    /// title names; a window that reaches more than its title names adds it (axList's top folders and project folders,
    /// whose lists the typed tools read whatever level is shown) and calls <see cref="PlacesChanged"/> when they change.
    /// Read on the window's thread alone, by <see cref="PlacesChanged"/>.
    /// </summary>
    protected virtual IEnumerable<string> PlacesHeld => _titlePlace is { } place ? [place] : [];

    /// <summary>
    /// What the window holds, as the strings <see cref="PlacesHeld"/> gave when they last changed, each once: set on the
    /// window's thread, read whole on any thread. The pipe of axKit Tools judges this very array on its own thread at
    /// each request (<see cref="PlaceJudged"/>), so that no path is judged on the window's thread (bundle rule 3).
    /// </summary>
    private volatile string[] _places = [];

    /// <summary>
    /// Whether a place the window holds is in axKit's own folders as written (<see cref="ToolDoor.IsAxKitPlaceAsWritten"/>,
    /// nothing asked of the disk): the title then says "axKit Tools: none" (AX-9.6, MC-7.0a), and nothing the window says
    /// is kept for a program (<c>McpChannel</c>). Set with <see cref="_places"/>.
    /// </summary>
    private volatile bool _onAxKitPlaceAsWritten;

    /// <summary>The places of <see cref="_places"/> as the pipe judged them last, with the refusal they gave (null for none).</summary>
    internal sealed record PlaceVerdict(string[] Places, string? Refusal);

    private volatile PlaceVerdict? _placeJudged;

    /// <summary>The places the window holds now, for the pipe's judgement on its own thread.</summary>
    internal string[] HeldPlaces => _places;

    /// <summary>Whether a place the window holds is in axKit's own folders as written (<see cref="_onAxKitPlaceAsWritten"/>), on any thread.</summary>
    internal bool OnAxKitPlaceAsWritten => _onAxKitPlaceAsWritten;

    /// <summary>The pipe's judgement of <paramref name="places"/> (<see cref="HeldPlaces"/> as it read them), handed in before the request goes to the window's thread.</summary>
    internal void PlaceJudged(string[] places, string? refusal) => _placeJudged = new PlaceVerdict(places, refusal);

    /// <summary>
    /// The places the window holds read again (<see cref="PlacesHeld"/>), on the window's thread, by every title with a
    /// path and by a window whose places change otherwise (axList's folders): kept as a new array only when they
    /// changed, so that a judgement of the pipe stays the judgement of what the window holds. As a place in axKit's own
    /// folders comes, the title says "none" and what the window said is no longer kept for a program, and what was kept is
    /// dropped (security rule SR-34: nothing heard where no tool may read is handed over later).
    /// </summary>
    protected void PlacesChanged()
    {
        if (ReadPlaces())
        {
            ShowTitle();
        }
    }

    /// <summary><see cref="PlacesChanged"/> without the title shown; whether the door the title shows changed.</summary>
    private bool ReadPlaces()
    {
        var places = PlacesHeld.Where(place => place.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (places.SequenceEqual(_places, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        _places = places;
        var onPlace = places.Any(ToolDoor.IsAxKitPlaceAsWritten);
        if (onPlace == _onAxKitPlaceAsWritten)
        {
            return false;
        }

        _onAxKitPlaceAsWritten = onPlace;
        if (onPlace)
        {
            DropSaidForTools();
        }

        return true;
    }

    /// <summary>
    /// The refusal of a place the window holds (MC-7.0a), on the window's thread, never judging a path there: the pipe's
    /// judgement when it was of the places the window holds now (<see cref="PlaceJudged"/>), else, the places having
    /// changed since, the judgement of the paths as written (<see cref="ToolDoor.IsAxKitPlaceAsWritten"/>), until the
    /// next request judges them in full.
    /// </summary>
    private string? PlaceRefusal()
    {
        var places = _places;
        // Security rule SR-28: A window that holds a file or folder in axKit's own folders answers no request through axKit Tools.
        return _placeJudged is { } judged && ReferenceEquals(judged.Places, places)
            ? judged.Refusal
            : McpRun.PlaceRefusal(AppVerb, places, ToolDoor.IsAxKitPlaceAsWritten);
    }

    /// <summary>The window's title as the app gives it, without the door's words (<see cref="Title"/>).</summary>
    private string _title = string.Empty;

    /// <summary>
    /// The door of axKit Tools that the title Windows shows last said (<see cref="ToolsAccess"/> as a number, so that
    /// the pipe's thread reads it whole and compares it with the door it read for a call, <see cref="TitleBehind"/>).
    /// </summary>
    private volatile int _titleDoor = (int)ToolsAccess.None;

    /// <summary>
    /// The window's title without the door's words (AX-9.6): what every reader inside the process reads (the
    /// hello and state of axKit Tools, the automation channel's <c>title</c>, a report's window line, AI help's context, the words said
    /// in the window in front), and what a window sets in place of <see cref="Control.Text"/>. Setting it gives Windows
    /// the title with the door's state after it, as the window last read the door (<see cref="TitleFollowsDoor"/>):
    /// "axCalc (axKit Tools: none)". <see cref="Control.Text"/> stays the title Windows shows, since WinForms itself
    /// reads it as the window's accessible name, which NVDA says as the window comes to the front; only this base sets
    /// it (<c>WindowTitleTests</c>).
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    protected internal string Title
    {
        get => _title;
        set
        {
            _title = value;
            ShowTitle();
        }
    }

    /// <summary>
    /// What AI help's context and a report's fuller form hold of the title (<see cref="AxKitWindows.KeptTitle(App, string)"/>):
    /// a sensitive window's is the app's name alone (MC-4.6).
    /// </summary>
    internal string KeptTitle => AxKitWindows.KeptTitle(Dispatch.Of(AppVerb), Title);

    // Security rule SR-2: Every window's title says what axKit Tools may do there.
    /// <summary>The title with the door's words given to Windows; nothing said (the maintainer's ear decides how NVDA reads a changed title, nvda-test-record.md).</summary>
    private void ShowTitle() => Text = McpAccess.TitleWithDoor(_title, ShownDoor);

    /// <summary>The door the title says: none while a place the window holds is in axKit's own folders (MC-7.0a), whatever the switches; else the door last read.</summary>
    private ToolsAccess ShownDoor => _onAxKitPlaceAsWritten ? ToolsAccess.None : (ToolsAccess)_titleDoor;

    /// <summary>
    /// The door read and the title set from it: the place that reads the window's door for its title, but for the run
    /// after the user's Yes, which sets it from the door it read (AxKitForm.Mcp.cs), and a call's posted change
    /// (<see cref="TitleFollowsCall"/>). Called on the window's thread as its handle is made, as it is shown again, as
    /// it is activated, after this window turned a switch or its sensitive door (before the words that say so), and when another
    /// window turned a switch (<see cref="AppMessage.Door"/>). A standard window reads its app's switches from the file
    /// here, on the window's thread, as the axKit Tools submenu does as it opens: the title is set before NVDA reads
    /// it at the switch, which a read in a task would miss. The cost is one small file's read, and up to three tenths
    /// of a second while another program holds the file (<c>SettingsFile</c> tries again three times).
    /// </summary>
    internal void TitleFollowsDoor() => TitleFollows(ToolsDoor);

    /// <summary>
    /// The title set again for a call of axKit Tools that found the door other than the title said, posted by the
    /// pipe (<c>McpChannel</c>) and run on the window's thread: a standard window's from the more open of the door
    /// read now and <paramref name="answeredBy"/>, the door the call was answered by, so that a read that fails here
    /// (the file held: every door reads closed) never says "none" while a program reads the window; a sensitive
    /// window's from its door as it is now, which is in memory and cannot fail, so that a close made meanwhile wins.
    /// A standard door closed in the very moment between the call's read and this change leaves the title saying the
    /// call's door; the next call, activation, hand-over or switch of this window sets it right.
    /// </summary>
    internal void TitleFollowsCall(ToolsAccess answeredBy) => TitleFollows(Sensitive ? ToolsDoor : McpAccess.Higher(ToolsDoor, answeredBy));

    /// <summary>The title set, on the window's thread, from a door just read; Windows' title is left as it is when it says the same already.</summary>
    private void TitleFollows(ToolsAccess door)
    {
        _titleDoor = (int)door;
        ShowTitle();
    }

    /// <summary>Whether the title says another state than <paramref name="door"/>, the door a call read on the pipe's thread.</summary>
    internal bool TitleBehind(ToolsAccess door) => _titleDoor != (int)door;

    /// <summary>The app's settings as the base needs them: the font, the update check and the window's place.</summary>
    protected WindowSettings Settings { get; }

    /// <summary>The file the app's settings are kept in.</summary>
    private string SettingsPath { get; }

    /// <summary>The notices panel (AX-7.2); the window adds it to its controls first, so that it docks over the rest.</summary>
    protected internal OverlayPanel Overlay { get; } = new();

    /// <summary>A notice holds the window: the main controls are hidden, the menu and the shortcuts wait.</summary>
    protected internal bool NoticeOpen { get; private set; }

    // ---- what the window fills in ----

    /// <summary>The F1 text.</summary>
    protected abstract string Shortcuts { get; }

    /// <summary>Hides the main controls while a notice shows; <see cref="ShowAfterNotice"/> brings them back.</summary>
    protected abstract void HideForNotice();

    /// <summary>Shows the main controls again as a notice closes, each as it was in place before (<see cref="HideForNotice"/>).</summary>
    protected abstract void ShowAfterNotice();

    /// <summary>
    /// The control the focus goes to after a notice when the control that had it before is gone or hidden (an
    /// answered question's list, the message field behind a question), and the one announcements are raised on
    /// unless <see cref="AnnounceSource"/> says otherwise.
    /// </summary>
    protected abstract Control FocusTarget { get; }

    /// <summary>The control <see cref="Announce"/> raises on while no notice shows; the focus target unless the window says otherwise (a transcript, the list that has the focus).</summary>
    protected virtual Control AnnounceSource => FocusTarget;

    /// <summary>The words About, Licence says in place of the target of an agreement whose mark is <paramref name="mark"/>, worked out as About opens and never kept; null (the default) leaves the stored target. A window that can tell what a mark stands for overrides it (axList: the actions of its open list).</summary>
    protected virtual string? AgreementWords(string mark) => null;

    /// <summary>Whether an unprompted notice plays the chime; a window with a sound setting says.</summary>
    protected virtual bool NoticeChime => true;

    /// <summary>The first notice of a chain opened, with <paramref name="focusBefore"/> the control that had the focus (null when none had it); the next notice of the same chain does not call here.</summary>
    protected virtual void OnNoticeOpened(Control? focusBefore)
    {
    }

    /// <summary>The last notice of a chain closed, before the focus goes back.</summary>
    protected virtual void OnNoticeClosed()
    {
    }

    /// <summary>Gives the window's controls the text font; the notice gets it from the base.</summary>
    protected abstract void ApplyFont(Font font);

    /// <summary>
    /// How the installed new version starts this window again after Update and restart (AX-3.2): the app's verb and
    /// the path in hand when there is one, every window's case but axChatCloud's (<c>--continue</c> after a sent message).
    /// </summary>
    protected virtual IReadOnlyList<string> RestartArguments() => PathInHand is { Length: > 0 } path ? [AppVerb, path] : [AppVerb];

    /// <summary>What Update and restart does to this window, in the update notice: "closes axDown (asking first…), installs it and starts it again on the same file".</summary>
    protected virtual string UpdateRestartText => $"closes {AppName}, installs it and starts it again";

    /// <summary>A step of the update worth a line of the window's own (axChatCloud writes it into the conversation); nothing by default.</summary>
    protected virtual void UpdateNoted(string message)
    {
    }

    /// <summary>The window's own lines of Copy diagnostics, after the version line.</summary>
    protected virtual IEnumerable<string> DiagnosticsLines => [];

    /// <summary>The window's own keys, from its table; true when the key was handled. Called when no notice shows and after the common keys.</summary>
    protected virtual bool ProcessWindowKey(Keys keyData) => false;

    /// <summary>Ctrl+S, the bundle's save key (AX-8.2): the window saves what it holds; a window with nothing to save says so, which is the default.</summary>
    protected virtual void SaveCommand() => Announce("Nothing to save here", true);

    /// <summary>
    /// What the window does with a hand-over from a starting process of its app (<see cref="AppMessage"/>, AM-1.3):
    /// the action, run after the sender has its answer, so that the sender never waits on a read; null when the
    /// window does not take the message, which is the default (the sender then opens a window of its own).
    /// </summary>
    protected virtual Action? TakeHandOver(HandOver message) => null;

    private readonly List<string> _startNotes = [];

    private bool _startUpDone;

    /// <summary>
    /// A sentence about the start itself, said once the window shows (AX-9.5a: a remembered path on the network
    /// that was not opened, <see cref="LocalPaths.AtStart"/>; AX-11.14: <see cref="SeenInScreenPictures"/>): kept until
    /// the first showing when the window is still being made, each in the order given, said at once after it. Null says nothing.
    /// </summary>
    protected void SayAtStart(string? sentence)
    {
        if (sentence is null)
        {
            return;
        }

        if (_startUpDone)
        {
            StartNote(sentence);
        }
        else
        {
            _startNotes.Add(sentence);
        }
    }

    /// <summary>How <see cref="SayAtStart"/> says it: one announcement that interrupts nothing, unless the window says it another way (the console windows write a system line).</summary>
    protected virtual void StartNote(string sentence) => Announce(sentence, false);

    /// <summary>The settings file could not be read and the defaults are in use, or some of its values were not understood and the rest is in use (AX-5.3; <c>SettingsFile.Heading</c> says which): a notice at the first showing, unless the window says it another way (the console windows write a system line).</summary>
    protected virtual void SettingsNotRead(string error) =>
        ShowNotice(Notice.Plain("Settings", $"{SettingsFile.Heading(error)}\n{error}").ByItself());

    // ---- the menus every window has (AX-6.5, AX-9) ----

    /// <summary>
    /// The eight menus of every window's bar, in their order, each with its letter (AX-9.1, B-19; the user's word of
    /// 2026-11-11): Session, Actions, Navigation, Context, Options, Window, axKit, Help. <see cref="PlaceMenuBar"/>
    /// names them; a test fails on a bar placed another way.
    /// </summary>
    public static readonly IReadOnlyList<string> BarMenus = ["&Session", "&Actions", "&Navigation", "&Context", "&Options", "&Window", "ax&Kit", "&Help"];

    /// <summary>Whether the name of a program's menu (<see cref="PlaceMenuBar"/>'s program, AX-9.1) has a letter, and one that no menu of <see cref="BarMenus"/> has.</summary>
    public static bool ProgramMenuNameFits(string name)
    {
        var at = name.IndexOf('&');
        if (at < 0 || at + 1 >= name.Length || !char.IsLetter(name[at + 1]))
        {
            return false;
        }

        var letter = char.ToUpperInvariant(name[at + 1]);
        return !BarMenus.Any(menu => char.ToUpperInvariant(menu[menu.IndexOf('&') + 1]) == letter);
    }

    /// <summary>
    /// Puts the window's bar together, the one way every window does (AX-9.1, B-19): its Session, Actions, Navigation,
    /// Context and Options menus, named here whatever the window called them, then Window, axKit and the window's Help
    /// (<see cref="CreateHelpMenu"/>). Actions, Navigation and Context are never empty: one with nothing yet holds one
    /// enabled item that says so. Context is the window's <see cref="ContextBarMenu"/> where it has one, which Shift+F10,
    /// the Applications key and a right click open (<see cref="OpenBarMenu"/> with <see cref="ContextBarMenu.Letter"/>).
    /// A window over an outside program gives <paramref name="program"/> too, the menu of what it has only because of
    /// that program, named for the program by the window itself (rule 12 of the root CLAUDE.md; the maintainer,
    /// 2026-12-14): it stands between Context and Options, its letter one no menu of the bar has
    /// (<see cref="ProgramMenuNameFits"/>; another is logged as an error where the bar is placed).
    /// </summary>
    protected void PlaceMenuBar(MenuStrip bar, ToolStripMenuItem session, ToolStripMenuItem actions, ToolStripMenuItem navigation, ToolStripMenuItem context, ToolStripMenuItem options, ToolStripMenuItem help, ToolStripMenuItem? program = null)
    {
        ToolStripMenuItem[] own = [session, actions, navigation, context, options];
        for (var i = 0; i < own.Length; i++)
        {
            own[i].Text = BarMenus[i];
        }

        // TP-5: a window with a field to write in gets the templates for it at the end of its Actions. The field is the
        // one the user sends next, so each template is act for axKit Tools and its question shows the field as it would
        // be (mcp.md MC-7.3a).
        if (TemplateField is not null)
        {
            if (actions.DropDownItems.Count > 0)
            {
                actions.DropDownItems.Add(new ToolStripSeparator());
            }

            actions.DropDownItems.Add(CreateInsertTemplateMenu([], InsertIntoTemplateField, TemplatePayload));
        }

        SayWhenEmpty(actions, "No actions here yet");
        SayWhenEmpty(navigation, "Nothing to move to here yet");
        SayWhenEmpty(context, "Nothing for the focus here yet");
        // AX-9.1: one Options menu, the app's settings and then, after a separator, the settings of all of axKit, the
        // same in every window.
        AddBundleOptions(options);
        // MC-4.6 (the maintainer's decision of 2026-12-03): a sensitive window's door is in its Session menu, which
        // holds what lasts for this window alone.
        if (Sensitive)
        {
            AddSessionDoor(session);
        }

        var windowMenu = CreateWindowMenu();
        windowMenu.Text = BarMenus[5];
        help.Text = BarMenus[7];
        bar.Items.Clear();
        // The bundle's own menus, Window and axKit, are never for axKit Tools, whole and in every window: what they hold
        // reaches past the window (another app started, every window closed, another window brought to the front, the
        // doors of axKit Tools). A tool's ways across the apps are axkit_windows and axkit_open, which ask each app's
        // door; the items keep their marks for the palette. Nor is Options, whole and in every window
        // (docs/axKit/mcp.md MC-7): settings are changed by the user, never through axKit Tools.
        bar.Items.AddRange([session, actions, navigation, context]);
        if (program is not null)
        {
            var name = program.Text ?? string.Empty;
            if (!ProgramMenuNameFits(name))
            {
                Log.Error($"The program's menu {MenuText.Plain(name)} has no letter of its own on the bar");
            }

            bar.Items.Add(program);
        }

        // Security rule SR-10: No program runs the command palette.
        bar.Items.AddRange([CommandPalette.NeverForAxKitTools(options, WithheldReason.Setting), CommandPalette.NeverForAxKitTools(windowMenu, WithheldReason.AcrossWindows), CommandPalette.NeverForAxKitTools(CreateAxKitMenu(), WithheldReason.AcrossWindows), help]);
        WrapMenuBar(bar);
        // AX-9.1: never deeper than the bar's menu, a submenu and an item; a deeper one is a defect, logged where it was made.
        foreach (var path in MenuShape.TooDeep(bar.Items))
        {
            Log.Error($"A menu item deeper than {MenuShape.MaxDepth}: {path}");
        }
    }

    /// <summary>
    /// The bar wraps onto more rows when the window is narrower than its menus (AX-9.1; the maintainer's report of
    /// 2026-12-16, "Menus were fewer" in axOpen): a bar in one row, as WinForms lays it out by default, leaves out the
    /// menus that do not fit its width, and neither Alt with their letter nor the arrows reach them. In rows, every menu
    /// is placed at every width and text size; Left and Right still go through them in the bar's order (WinForms walks
    /// the bar by the order of its items, not by where they stand), and Alt alone and F10 open the bar as before.
    /// <see cref="PlaceMenuBar"/> calls it for every bar; public for <c>MenuBarLayoutTests</c>.
    /// </summary>
    public static void WrapMenuBar(MenuStrip bar) => bar.LayoutStyle = ToolStripLayoutStyle.Flow;

    /// <summary>
    /// The height of <paramref name="bar"/>, every row of it, in a window whose inside is <paramref name="clientWidth"/>
    /// wide (<see cref="WrapMenuBar"/>): what a window that sizes itself from its bar asks before it takes that width
    /// (the hotkey windows' <c>PrepareShowing</c>), since the bar's own height is the one of the width it had before.
    /// </summary>
    public static int MenuBarHeightAt(MenuStrip bar, int clientWidth) => bar.GetPreferredSize(new Size(clientWidth, 0)).Height;

    /// <summary>
    /// Shift+F10, the Applications key and a right click on a control whose own context menu Windows would show (an
    /// edit control's: Undo through its own buffer, AD-D1) open the bar's Context menu instead (AX-9.11: one
    /// behaviour everywhere). The control gets a context menu that never shows: its opening is cancelled and Context
    /// opened as Alt and C open it, once the keys that asked are up.
    /// </summary>
    protected void ContextFromControl(Control control)
    {
        var stand = new ContextMenuStrip();
        // An empty strip never raises Opening; the item is never seen.
        stand.Items.Add(new ToolStripMenuItem(BarMenus[3]));
        stand.Opening += (_, e) =>
        {
            e.Cancel = true;
            BeginInvoke(() => OpenBarMenu(ContextBarMenu.Letter));
        };
        control.ContextMenuStrip = stand;
    }

    /// <summary>A bar menu with no items gets one enabled item that says <paramref name="said"/> when chosen (AX-9.1: a menu is never empty, WinForms skipping a disabled item).</summary>
    private void SayWhenEmpty(ToolStripMenuItem menu, string said)
    {
        if (menu.DropDownItems.Count == 0)
        {
            menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&" + said, null, (_, _) => Announce(said, true)), CommandMark.Read));
        }
    }

    /// <summary>The Window menu (AX-9.1): Open windows, Recently closed, Close all windows; the window puts it after Options, which follows its own menus (Navigate last of them).</summary>
    private WindowMenu CreateWindowMenu() => new(this);

    /// <summary>
    /// The axKit menu (AX-9.1; the user's order of 2026-11-10: Navigate, Options, Window, axKit, Help): what is the
    /// bundle's rather than the app's and no setting: the apps and the access layers, then the two services, each a
    /// submenu with its switch and its commands: Claude (AI help, <c>AxKitForm.Ai.cs</c>) and axKit Tools (MC-6.1,
    /// <c>AxKitForm.Mcp.cs</c>). The bundle's settings are the end of Options (<see cref="AddBundleOptions"/>).
    /// </summary>
    private ToolStripMenuItem CreateAxKitMenu()
    {
        var menu = new ToolStripMenuItem(BarMenus[6]);
        // AX-9.2: the bundle's apps first, the access layers after them.
        var (apps, layers) = WindowMenu.CreateAppMenus();
        menu.DropDownItems.Add(apps);
        menu.DropDownItems.Add(layers);
        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add(CreateClaudeMenu());
        menu.DropDownItems.Add(CreateMcpMenu());
        return menu;
    }

    /// <summary>
    /// The end of every window's Options (AX-9.1): a separator, then the settings of all of axKit, the same in every
    /// window: Theme (the theme file, TH-4, <c>AxKitForm.Theme.cs</c>), Open the sounds folder (AX-7.12), Edit app keys
    /// file (AX-8.18 rule 6), Check for updates at start (AX-3.1), Keep a log of events, Say why a command is refused
    /// (AX-7.3c, <see cref="ToggleRefusalWords"/>) and Word said before a question (<see cref="AskQuestionWord"/>). A new bundle-wide setting
    /// joins here, never an app's own part of Options.
    /// </summary>
    private void AddBundleOptions(ToolStripMenuItem options)
    {
        options.DropDownItems.Add(new ToolStripSeparator());
        options.DropDownItems.Add(CreateThemeMenu());
        // AX-7.12: the user's own sounds, a WAV file named as a sound in place of the built-in one.
        options.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Open the s&ounds folder", null, (_, _) => OpenSoundsFolder()), CommandMark.Open));
        // AX-8.18 rule 6 (the maintainer's decision of 2026-11-25): the user's own app keys, a file over the defaults.
        options.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Edit app &keys file...", null, (_, _) => EditAppKeysFile()), CommandMark.Open));
        if (!PackageIdentity.IsPackaged)
        {
            // AX-3.1 (the maintainer's answer of 2026-11-24, "One switch for all"): the update check at start is the
            // bundle's, one switch for every app, read as the menu opens since another window may have changed it.
            // The Store's copy makes no check at start (AX-13.3), so it has no switch. Act for axKit Tools: on, it is a
            // network contact at every start.
            var check = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("Check for &updates at start", null, (_, _) => ToggleBundleUpdateCheck()), CommandMark.Act));
            options.DropDownItems.Add(check);
            CommandPalette.RefreshedOnOpening(options, () => check.Checked = BundleSettings.Read().CheckForUpdates);
        }

        // Events.md section 9 point 5 (the maintainer's decision of 2026-11-25): the log of events, off until the user
        // turns it on; times and kinds only, on this computer. A change: it writes a file of axKit's own folder and
        // reaches nothing outside.
        var eventLog = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("Keep a log of &events", null, (_, _) => ToggleEventLog()), CommandMark.Change));
        options.DropDownItems.Add(eventLog);
        CommandPalette.RefreshedOnOpening(options, () => eventLog.Checked = BundleSettings.Read().KeepEventLog);
        // AX-5.12 (the maintainer's answer of 2026-12-25): the apps' recent lists and the Window menu's Recently closed are
        // a history, off at first for a fresh install, with its clear. Read as the menu opens, since another window may
        // have changed it. Both a change: they write axKit's own files and reach nothing outside.
        var recentLists = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("Keep recent &files and folders", null, (_, _) => ToggleRecentLists()), CommandMark.Change));
        options.DropDownItems.Add(recentLists);
        CommandPalette.RefreshedOnOpening(options, () => recentLists.Checked = BundleSettings.KeepsRecentLists());
        options.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Clear rece&nt files and folders...", null, (_, _) => AskClearRecentLists()), CommandMark.Change));
        // AX-7.3c (the maintainer's rule of 2026-12-21, on by default at his answer): the words of every refusal after its
        // sound, or the sound alone. A change: it writes the bundle's file and reaches nothing outside.
        var refusalWords = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("Sa&y why a command is refused", null, (_, _) => ToggleRefusalWords()), CommandMark.Change));
        options.DropDownItems.Add(refusalWords);
        CommandPalette.RefreshedOnOpening(options, () => refusalWords.Checked = BundleSettings.Read().SayWhyRefused);
        // The maintainer's wishes of 2026-12-15 and 2026-12-20: the user's own word, "Attention" by default, said before
        // the kind as a list that arrived by itself takes the focus. A change: it writes the bundle's file and reaches
        // nothing outside.
        options.DropDownItems.Add(CommandPalette.TakingText(CommandPalette.Marked(new ToolStripMenuItem("Word said before a &question...", null, (_, _) => AskQuestionWord()), CommandMark.Change), TextTaken.Free));
    }

    /// <summary>The title of the notice of Options, Word said before a question, and the words of its failure.</summary>
    private const string QuestionWordTitle = "Word said before a question";

    /// <summary>
    /// Options, Word said before a question (<see cref="QuestionOpening"/>, <see cref="BundleSettings.QuestionWord"/>): the
    /// one-field notice with the word as the file holds it now; Enter saves it, cleaned, for every window from its next
    /// question, Escape leaves it. The word is the user's text: the notice is withheld from axKit Tools, and what is said
    /// after the save names no word, since a window's words go into its recent actions (a report's).
    /// </summary>
    private void AskQuestionWord() =>
        AskText(QuestionWordTitle,
            $"Said first when a question arrives by itself, then the question, whose name starts with its kind, \"{QuestionOpening.QuestionKind}\", \"{QuestionOpening.PermissionKind}\", \"{QuestionOpening.ApprovalKind}\" or \"{QuestionOpening.AutomationKind}\". "
            + $"The word is \"{QuestionOpening.DefaultWord}\" until you save another. "
            + "Not said before a list you open yourself, or a question you bring up with your own key. "
            + $"Empty says no word: the kind alone where the name does not say it or something is cut off. At most {QuestionOpening.MaxWordLength} characters: more is cut. Every window says it from its next question.",
            "Word:", "Type the word said before a question, or leave it empty", BundleSettings.ReadQuestionWord(), "&Save", SaveQuestionWord,
            required: false, emptyMessage: string.Empty, byUser: true, withheld: true);

    /// <summary>The word typed, cleaned (<see cref="QuestionOpening.Cleaned"/>), saved in the bundle's file, and said as saved without the word itself.</summary>
    private void SaveQuestionWord(string typed)
    {
        var word = QuestionOpening.Cleaned(typed);
        if (!BundleSettings.Change(settings => settings.QuestionWord = word))
        {
            Failed(QuestionWordTitle, BundleNotWritten);
            return;
        }

        Announce(EventKind.Changed, word.Length == 0 ? "Saved: no word, a question says its kind alone"
            : QuestionOpening.Cut(typed) ? $"Saved, cut to {QuestionOpening.MaxWordLength} characters"
            : "Saved", true);
    }

    /// <summary>Options, Keep a log of events: the bundle's switch turned over and saved, followed by this process at once and by every other window at its next activation, its new state said.</summary>
    private void ToggleEventLog()
    {
        var on = !BundleSettings.Read().KeepEventLog;
        if (!BundleSettings.Change(settings => settings.KeepEventLog = on))
        {
            Failed("Keep a log of events", BundleNotWritten);
            return;
        }

        EventLogger.FollowSettings(BundleSettings.DefaultPath);
        EventLogger.On = on;
        Announce(EventKind.Changed, MenuText.CheckSaid("Keep a log of events", on), true);
    }

    /// <summary>The name of Options, Keep recent files and folders, said with "checked" or "not checked".</summary>
    internal const string KeepRecentListsLabel = "Keep recent files and folders";

    /// <summary>
    /// Options, Keep recent files and folders (AX-5.12): the bundle's switch turned over as it reads now (never set, as
    /// <see cref="BundleSettings.KeepsRecentLists()"/> decides it) and saved, so that it is set from then on; every
    /// window follows it at its next remembering of a place; its new state said.
    /// </summary>
    private void ToggleRecentLists()
    {
        var on = !BundleSettings.KeepsRecentLists();
        if (!BundleSettings.Change(settings => settings.KeepRecentLists = on))
        {
            Failed(KeepRecentListsLabel, BundleNotWritten);
            return;
        }

        Announce(EventKind.Changed, MenuText.CheckSaid(KeepRecentListsLabel, on), true);
    }

    /// <summary>
    /// Options, Clear recent files and folders... (AX-5.12): the entries counted, and a question in the window's notice
    /// (AX-7.2), Enter on Clear, Escape leaving everything as it was; with nothing to clear, that said and no question.
    /// </summary>
    private void AskClearRecentLists()
    {
        var count = RecentPaths.CountAll();
        if (count == 0)
        {
            Announce(RecentPaths.NothingToClear, true);
            return;
        }

        ShowNotice(Notice.Ask(RecentPaths.ClearQuestion, RecentPaths.ClearText(count, BundleSettings.KeepsRecentLists()), "C&lear", ClearRecentLists));
    }

    /// <summary>
    /// Clear's answer: the switch saved first as it reads, where it was never set (<see cref="BundleSettings.SettleRecentLists()"/>),
    /// so that the emptied lists never turn it off; then every app's recent lists and Recently closed emptied
    /// (<see cref="RecentPaths.ClearAll()"/>), this window's own list with them (<see cref="RecentListsCleared"/>), and
    /// the count said. A file that could not be written is said after it.
    /// </summary>
    private void ClearRecentLists()
    {
        if (!BundleSettings.SettleRecentLists())
        {
            Failed(RecentPaths.ClearQuestion, BundleNotWritten);
            return;
        }

        var (cleared, whole) = RecentPaths.ClearAll();
        RecentListsCleared();
        Announce(RecentPaths.ClearedSaid(cleared), true);
        if (!whole)
        {
            Failed(RecentPaths.ClearQuestion, RecentPaths.NotAllCleared);
        }
    }

    /// <summary>
    /// What a window with a recent list of its own does after Clear recent files and folders emptied the files: its own
    /// list emptied in its settings too (through <see cref="ChangeSettings{T}"/>), so that its Open recent shows none at
    /// once. Nothing in a window without one.
    /// </summary>
    protected virtual void RecentListsCleared()
    {
    }

    /// <summary>The name of Options, Say why a command is refused, said with "checked" or "not checked".</summary>
    internal const string SayWhyRefusedLabel = "Say why a command is refused";

    /// <summary>
    /// Options, Say why a command is refused (AX-7.3c): the bundle's switch turned over and saved, followed by this
    /// window at once (<see cref="_refusalWords"/>, which the door asks) and by every other window at its next
    /// activation, its new state said; the words of the switch itself are no refusal, so they are said either way.
    /// </summary>
    private void ToggleRefusalWords()
    {
        var on = !BundleSettings.Read().SayWhyRefused;
        if (!BundleSettings.Change(settings => settings.SayWhyRefused = on))
        {
            Failed(SayWhyRefusedLabel, BundleNotWritten);
            return;
        }

        _refusalWords.FollowSettings(BundleSettings.DefaultPath);
        _refusalWords.On = on;
        Announce(EventKind.Changed, MenuText.CheckSaid(SayWhyRefusedLabel, on), true);
    }

    /// <summary>
    /// The switch Say why a command is refused as this window last read it from the bundle's settings (as it is made,
    /// at each activation, and at once when it is turned here). Each window keeps its own, so that one window's state
    /// is never another's.
    /// </summary>
    private readonly RefusalWords _refusalWords = new();

    /// <summary>Whether the words of <paramref name="kind"/> are not spoken in this window: a refusal's while the switch is off. The door alone asks it (<see cref="EventDoor"/>).</summary>
    internal bool DropsWords(EventKind kind) => _refusalWords.Drops(kind);

    /// <summary>What a switch of the bundle's says when its file was not written (the reason is in the log).</summary>
    private const string BundleNotWritten = "The bundle's settings could not be written.";

    /// <summary>
    /// Options, Open the sounds folder (AX-7.12): the folder made when it is missing, with the file that lists the names a
    /// sound file may have written again, and shown in axFile.
    /// </summary>
    private void OpenSoundsFolder()
    {
        try
        {
            ToolDoor.SettingsRefused();
            Directory.CreateDirectory(AppPaths.SoundsFolder); // Data written, sounds-names: the sounds folder's list of names.
            File.WriteAllText(Path.Combine(AppPaths.SoundsFolder, CustomSounds.NamesFile), CustomSounds.NamesText()); // Data written, sounds-names: the sounds folder's list of names.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Failed("Sounds folder", "The sounds folder could not be made: " + ex.Message);
            return;
        }

        WindowMenu.Start(Dispatch.AxFile, AppPaths.SoundsFolder);
        Announce("The sounds folder, in axFile: a WAV file named as a sound plays in its place from the next start; sound names.txt lists the names", true);
    }

    /// <summary>
    /// Options, Edit app keys file (AX-8.18 rule 6): the file written with every app's key as it holds now when there is
    /// none, then axJSON on it, as Theme, Edit theme file does. A change holds in the windows opened after it.
    /// </summary>
    private void EditAppKeysFile()
    {
        var path = AppPaths.AppKeysFile;
        try
        {
            ToolDoor.SettingsRefused();
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, app-keys: the user's file of app keys.
                File.WriteAllText(path, AppLaunchKeys.Template(AppLaunchKeys.Current)); // Data written, app-keys: the user's file of app keys.
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Failed("App keys file", "The app keys file could not be written: " + ex.Message);
            return;
        }

        WindowMenu.Start(Dispatch.AxJSON, path);
    }

    /// <summary>Options, Check for updates at start: the bundle's one switch turned over and saved, its new state said.</summary>
    private void ToggleBundleUpdateCheck()
    {
        var on = !BundleSettings.Read().CheckForUpdates;
        if (!BundleSettings.Change(settings => settings.CheckForUpdates = on))
        {
            Failed("Check for updates at start", BundleNotWritten);
            return;
        }

        Announce(MenuText.CheckSaid("Check for updates at start", on), true);
    }

    /// <summary>
    /// The "Show current folder in" submenu of a window (AX-9.10; one builder for every window): the
    /// window's File Explorer item, then every app of <see cref="Dispatch.Apps"/> that is offered there
    /// (<see cref="App.ShowIn"/>) but the window's own, in the bundle's order, each a new window on the file or folder
    /// <paramref name="place"/> gives (a folder's app gets a file's folder, <see cref="Dispatch.PathFor"/>).
    /// <paramref name="place"/> says itself why there is none and returns null; a path that is gone is said as
    /// <paramref name="missing"/> (<see cref="FolderMissing"/> or <see cref="FileMissing"/>) and starts nothing.
    /// </summary>
    protected ToolStripMenuItem CreateShowInMenu(string text, ToolStripMenuItem explorer, Func<string?> place, string missing)
    {
        var menu = new ToolStripMenuItem(text);
        menu.DropDownItems.Add(explorer);
        foreach (var app in Dispatch.Apps.Where(app => app.ShowIn && !string.Equals(app.Name, AppName, StringComparison.OrdinalIgnoreCase)))
        {
            menu.DropDownItems.Add(WindowMenu.OpensApp(new ToolStripMenuItem(AxKitWindows.AppLabel(app), null, (_, _) =>
            {
                if (place() is { } path && !SaidMissing(path, missing) && Dispatch.PathFor(app, path, Directory.Exists(path)) is { } target)
                {
                    WindowMenu.Start(app.Verb, target);
                }
            }), app.Verb));
        }

        return menu;
    }

    /// <summary>What a Show in command says of a folder that is gone (AX-9.10): one wording in every window.</summary>
    protected const string FolderMissing = "Folder missing";

    /// <summary>What a Show in command says of a file that is gone (AX-9.10).</summary>
    protected const string FileMissing = "File missing";

    /// <summary>Whether <paramref name="path"/> is gone, then said as <paramref name="missing"/>: a Show in command on it starts nothing (AX-9.10).</summary>
    private bool SaidMissing(string path, string missing)
    {
        if (Path.Exists(path))
        {
            return false;
        }

        Announce(missing, true);
        return true;
    }

    /// <summary>
    /// A menu item whose key the window handles itself: the item only shows the key (AX-8), and holds it as a value
    /// for the window's list of its commands (<see cref="CommandPalette.Keyed"/>, docs/axKit/user-workflows.md WF-2.1).
    /// </summary>
    protected static ToolStripMenuItem Item(string text, Action action, Keys key, CommandMark mark)
    {
        var item = CommandPalette.Marked(new ToolStripMenuItem(text, null, (_, _) => action()), mark);
        if (key != Keys.None)
        {
            item.ShortcutKeyDisplayString = BundleKeys.Text(key);
            CommandPalette.Keyed(item, key);
        }

        return item;
    }

    /// <summary>A checked menu item for a setting: flipping it applies the value, which saves the setting through <see cref="ChangeSettings{T}"/>.</summary>
    protected ToolStripMenuItem Toggle(string text, bool initial, Action<bool> apply, CommandMark mark = CommandMark.Change)
    {
        // A setting is a change (docs/axKit/app-kit.md AK-2.5); one whose effect reaches past the app's own settings (the
        // Run key, a network contact, a file in the user's repository, a check the user relies on) says act.
        // A toggle is a setting, wherever its menu is: withheld from axKit Tools as Options is (settings are changed
        // by the user, never through axKit Tools).
        var item = CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem(text) { CheckOnClick = true, Checked = initial }, mark), WithheldReason.Setting);
        item.CheckedChanged += (_, _) => apply(item.Checked);
        return item;
    }

    /// <summary>The last item of every first menu (AX-6): Exit, closing the window as Alt+F4 does, which is Windows' own key.</summary>
    protected ToolStripMenuItem CreateExitItem() => CommandPalette.Marked(new ToolStripMenuItem("E&xit", null, (_, _) => Close()) { ShortcutKeyDisplayString = "Alt+F4" }, CommandMark.Act); // Ends the window, and with it what the window runs (Claude Code, a shell, a player).

    /// <summary>Options → Text (AX-6.5): the window's own items first, then what every window has: Say new line (AX-7.8), Sound on headings (AX-7.9), Entry sounds (AX-7.11), Sound on opening a window (AX-7.11a), Font…, Larger text, Smaller text, Windows text size.</summary>
    protected ToolStripMenuItem CreateTextMenu(params ToolStripItem[] own)
    {
        var menu = new ToolStripMenuItem("&Text");
        menu.DropDownItems.AddRange(own);
        if (own.Length > 0)
        {
            menu.DropDownItems.Add(new ToolStripSeparator());
        }

        menu.DropDownItems.Add(CreateSayNewLineItem(menu));
        menu.DropDownItems.Add(CreateHeadingSoundItem(menu));
        menu.DropDownItems.Add(CreateOpeningSoundsItem(menu));
        menu.DropDownItems.Add(CreateWindowSoundItem(menu));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Font...", null, (_, _) => ChooseFont()), CommandMark.Change));
        menu.DropDownItems.Add(Item("&Larger text", () => ChangeTextSize(1), BundleKeys.LargerText, CommandMark.Change));
        menu.DropDownItems.Add(Item("S&maller text", () => ChangeTextSize(-1), BundleKeys.SmallerText, CommandMark.Change));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Windows &text size", null, (_, _) => UseSystemFont()), CommandMark.Change));
        return menu;
    }

    /// <summary>
    /// Options → General: the window's own general items; the update check at start is one switch for the bundle
    /// (AX-3.1).
    /// </summary>
    protected ToolStripMenuItem CreateGeneralMenu(params ToolStripItem[] own)
    {
        var menu = new ToolStripMenuItem("&General");
        menu.DropDownItems.AddRange(own);
        // A window with no item of its own would show an empty General: the menus and the command list pass over an
        // item that is not Available.
        menu.Available = menu.DropDownItems.Count > 0;
        return menu;
    }

    /// <summary>Options → Developer: Open settings file, Detailed log (AX-5.1a), the window's own items.</summary>
    protected ToolStripMenuItem CreateDeveloperMenu(params ToolStripItem[] own)
    {
        var menu = new ToolStripMenuItem("De&veloper");
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Open settings &file", null, (_, _) => OpenSettingsFile()), CommandMark.Open));
        // AX-5.1a (the maintainer's answer of 2026-12-25 to the data audit, question 3): the bundle's switch that has the
        // logs name files, folders and programs in full, off at first; read as the menu opens, since another window may
        // have changed it. A change: it writes the bundle's file and reaches nothing outside.
        var detailed = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem("&Detailed log", null, (_, _) => ToggleDetailedLog()), CommandMark.Change));
        menu.DropDownItems.Add(detailed);
        CommandPalette.RefreshedOnOpening(menu, () => detailed.Checked = BundleSettings.Read().DetailedLog);
        menu.DropDownItems.AddRange(own);
        return menu;
    }

    /// <summary>The name of Options, Developer, Detailed log, said with "checked" or "not checked".</summary>
    internal const string DetailedLogLabel = "Detailed log";

    /// <summary>
    /// Options, Developer, Detailed log (AX-5.1a): the bundle's switch turned over and saved, its new state said; every
    /// window's log follows it from its next line (<see cref="LogNames.Detailed"/> reads the file again when it changed).
    /// </summary>
    private void ToggleDetailedLog()
    {
        var on = !BundleSettings.Read().DetailedLog;
        if (!BundleSettings.Change(settings => settings.DetailedLog = on))
        {
            Failed(DetailedLogLabel, BundleNotWritten);
            return;
        }

        Log.Info(on ? "Detailed log on: files, folders and programs are named in full" : "Detailed log off: files, folders and programs are named by their kind and their name's length");
        Announce(EventKind.Changed, MenuText.CheckSaid(DetailedLogLabel, on), true);
    }

    /// <summary>
    /// Help → Diagnostics (AX-9.1, 2026-11-15, the user's submenu): what finds out why something does not work, the
    /// same in every window: Test a key (AX-8.12, <c>AxKitForm.KeyTest.cs</c>) and Copy diagnostics. Test a key is act
    /// for axKit Tools: it takes the window's keys until the user ends it, so the user is asked first.
    /// </summary>
    private ToolStripMenuItem CreateDiagnosticsMenu()
    {
        var menu = new ToolStripMenuItem("&Diagnostics");
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Test a key", null, (_, _) => StartKeyTest()), CommandMark.Act));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Copy diagnostics", null, (_, _) => CopyDiagnostics()), CommandMark.Act));
        return menu;
    }

    /// <summary>
    /// Help (AX-9.1: the user's help in one menu): Command palette… (F1 and Ctrl+Comma, AX-10),
    /// Keyboard shortcuts (the F1 text as a text, no key), User guide, Sounds (every sound in words, <see cref="BundleAbout.SoundsPage"/>), the app's pages in the browser; Send a report… (F4), Your
    /// reports (docs/axKit/reports.md RP-2.2) and Diagnostics (<see cref="CreateDiagnosticsMenu"/>); the window's Check for updates and Update to items (AX-3.1) and About,
    /// the bundle's sections (AX-9.9, <see cref="BundleAbout"/>), each shown as a notice of this window.
    /// </summary>
    protected ToolStripMenuItem CreateHelpMenu(Func<string> userGuide, string resourcesLabel, IEnumerable<(string Label, string Url)> pages)
    {
        // Kept for a question about this window (docs/axKit/ai-help.md AH-6.2), which gives Claude the guide to answer from.
        _userGuide = userGuide;
        var help = new ToolStripMenuItem("&Help");
        // Never for axKit Tools: the palette runs whatever line its field finds, so a run of it with a text would choose
        // any command of the window, withheld or act, as the user's own. A tool's list of the window's commands is
        // axkit_window_commands; F1 and Ctrl+Comma are keys with no item of their own here.
        help.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("Command &palette...", ShowCommandPalette, BundleKeys.CommandPalette, CommandMark.Read), WithheldReason.Palette));
        // The F1 text as a text of its own, with its heading keys and find (AX-7.2a): F1 is the palette, whose list
        // with nothing typed gives the same lines.
        help.DropDownItems.Add(Item("&Keyboard shortcuts", ShowShortcuts, Keys.None, CommandMark.Read));
        help.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("User &guide", null, (_, _) => ShowNotice(Notice.Plain("User guide", userGuide()).ByUser())), CommandMark.Read));
        // Every sound in a user's words, the same page in every window (docs/axKit/sounds.md, written from families.json).
        help.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("S&ounds", null, (_, _) => ShowNotice(Notice.Plain(BundleAbout.SoundsPageTitle, BundleAbout.SoundsPage()).ByUser())), CommandMark.Read));
        var resources = new ToolStripMenuItem(resourcesLabel);
        foreach (var (label, url) in pages)
        {
            resources.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem(label, null, (_, _) => OpenUrl(url)), CommandMark.Act));
        }

        help.DropDownItems.Add(resources);
        help.DropDownItems.Add(new ToolStripSeparator());
        // Reports (RP-2.2): the report itself, with its bundle key shown and held as a value (WF-2.1), and the list of
        // them in axList.
        help.DropDownItems.Add(CommandPalette.Keyed(CommandPalette.Marked(new ToolStripMenuItem("&Send a report...", null, (_, _) => ShowReport())
        {
            ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Report),
        }, CommandMark.Open), BundleKeys.Report));
        // Never for the tools: Your reports can send, to GitHub, reports the user chose to send (rule 8: only the user).
        help.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("&Your reports", null, (_, _) => OpenReports()), CommandMark.Act), WithheldReason.SendsReports));
        help.DropDownItems.Add(CreateDiagnosticsMenu());
        help.DropDownItems.Add(new ToolStripSeparator());
        help.DropDownItems.Add(_checkItem);
        help.DropDownItems.Add(_updateItem);
        var about = new ToolStripMenuItem("&About");
        about.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Version", null, (_, _) => ShowNotice(Notice.Plain(BundleAbout.VersionTitle, BundleAbout.Version(LatestReleaseState)).ByUser())), CommandMark.Read));
        // Security rule SR-107: Every question about a run through axKit Tools.
        // The list of agreements holds folder, repository and file paths: never for axKit Tools, neither the item nor
        // the notice's text.
        about.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("&Licence", null, (_, _) => ShowNotice((Notice.Plain(BundleAbout.LicenceTitle, BundleAbout.LicenceWithAgreements(Consent.Read(AppPaths.ConsentFile), AgreementWords)) with { NotForAxKitTools = true }).ByUser())), CommandMark.Read), WithheldReason.Agreements));
        about.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Attribution", null, (_, _) => ShowNotice(Notice.Plain(BundleAbout.AttributionTitle, BundleAbout.Attribution).ByUser())), CommandMark.Read));
        about.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Privacy", null, (_, _) => ShowNotice(Notice.Plain(BundleAbout.PrivacyTitle, BundleAbout.Privacy()).ByUser())), CommandMark.Read));
        about.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Third-party &notices", null, (_, _) => ShowNotice(Notice.Plain(BundleAbout.NoticesTitle, BundleAbout.Notices()).ByUser())), CommandMark.Read));
        about.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("axKit &guide", null, (_, _) => ShowNotice(Notice.Plain(BundleAbout.GuideTitle, BundleAbout.Guide()).ByUser())), CommandMark.Read));
        about.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("axKit on Git&Hub", null, (_, _) => OpenUrl(UpdateCheck.RepositoryPage)), CommandMark.Act));
        help.DropDownItems.Add(about);
        return help;
    }

    /// <summary>
    /// The one one-shot timer of every window: <paramref name="action"/> runs on the
    /// window's thread after <paramref name="milliseconds"/>, once, and never in a window that has closed meanwhile;
    /// the timer is disposed either way.
    /// </summary>
    protected void After(int milliseconds, Action action)
    {
        // A timer's tick carries no execution context, as an await and BeginInvoke do: what a tool's run schedules here
        // runs as that run (ToolScope), and the doors ask it.
        var context = ExecutionContext.Capture();
        var timer = new System.Windows.Forms.Timer { Interval = Math.Max(1, milliseconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            if (!IsDisposed)
            {
                Carried(context, action);
            }
        };
        timer.Start();
    }

    /// <summary>Runs <paramref name="action"/> in the execution context captured where its timer was started (<see cref="After"/>, <see cref="WhenKeysAreUp"/>), so that the run of axKit Tools it belongs to goes with it.</summary>
    private static void Carried(ExecutionContext? context, Action action)
    {
        if (context is null)
        {
            action();
            return;
        }

        ExecutionContext.Run(context, state => ((Action)state!)(), action);
    }

    /// <summary>
    /// Shift+F10, the Applications key and a right click (docs/axFile/SPEC.md AF-D13): the menu bar's menu with the
    /// mnemonic <paramref name="letter"/>, opened as Alt and the letter open it, so that NVDA reads its first item; a
    /// context menu of its own would not read its first item the first time it opened, however it was shown. It waits
    /// until the keys that asked are up: F10 is itself the menu key, and with Shift down the letter is Shift and the
    /// letter; sent while they were held, Windows would only beep.
    /// </summary>
    protected void OpenBarMenu(char letter) => WhenKeysAreUp(() =>
    {
        // Alt, then the letter, as the user would press them: the bar in menu mode, then the menu's letter, which
        // opens it from the keyboard with its first item read. A mnemonic in the Alt message itself would open the first menu.
        PostMessage(Handle, WM_SYSCOMMAND, SC_KEYMENU, 0);
        PostMessage(Handle, WM_KEYDOWN, char.ToUpperInvariant(letter), 0);
        PostMessage(Handle, WM_KEYUP, char.ToUpperInvariant(letter), unchecked((nint)0xC0000001));
    });

    /// <summary>
    /// <paramref name="then"/> once the keys that asked for a menu are up (Shift, F10, the Applications key, Ctrl and
    /// the period key), or after three seconds at most, asked every 20 ms: <see cref="OpenBarMenu"/> and
    /// <see cref="ShowFieldMenu"/> both wait so. The run of axKit Tools the request belongs to goes with the timer
    /// (<see cref="After"/>): a menu then opens from posted keys, which are the user's, as every key in the menu is.
    /// </summary>
    private void WhenKeysAreUp(Action then)
    {
        var waited = 0;
        var context = ExecutionContext.Capture();
        var timer = new System.Windows.Forms.Timer { Interval = 20 };
        timer.Tick += (_, _) => Carried(context, () =>
        {
            waited += timer.Interval;
            // Ctrl and the period key too (BundleKeys.ContextMenu, AX-8.15): with Ctrl down the letter is no letter.
            if ((IsDown(VK_SHIFT) || IsDown(VK_F10) || IsDown(VK_APPS) || IsDown(VK_CONTROL) || IsDown(VK_OEM_PERIOD)) && waited < 3000)
            {
                return;
            }

            timer.Dispose();
            then();
        });
        timer.Start();
    }

    private static bool IsDown(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    private const int VK_SHIFT = 0x10;
    private const int VK_F10 = 0x79;
    private const int VK_APPS = 0x5D;
    private const int VK_CONTROL = 0x11;
    private const int VK_OEM_PERIOD = 0xBE;
    private const int WM_CONTEXTMENU = 0x007B;

    /// <summary>The menu of the focused text field of a notice, its first item selected, at the caret; false when the field has none of its own (TP-5.5: a form's field with its templates).</summary>
    private bool ShowFieldMenu()
    {
        if (Control.FromChildHandle(User32.GetFocus()) is not TextBoxBase { ContextMenuStrip: { } strip } box || box.FindForm() != this)
        {
            return false;
        }

        // Once the keys that asked are up, as OpenBarMenu waits: F10 is itself the menu key, and its release would close
        // a menu shown at once (the second NVDA pass of 2026-11-24 heard nothing open).
        WhenKeysAreUp(() =>
        {
            if (box.IsDisposed || !box.Focused)
            {
                return;
            }

            // Filled again from the templates as read now (the strip's Opening, which a native menu never raises), then
            // shown as Windows' own popup menu, which NVDA reads (NativeMenu): the strip shown itself was heard by none
            // of three NVDA passes.
            (strip.Tag as Action)?.Invoke();
            var caret = box.GetPositionFromCharIndex(Math.Min(box.SelectionStart, Math.Max(0, box.TextLength - 1)));
            var at = box.PointToScreen(new Point(Math.Max(0, caret.X), Math.Max(0, caret.Y) + box.Font.Height));
            InModalLoop(() => NativeMenu.Choose(this, strip.Items.OfType<ToolStripMenuItem>().ToList(), at));
        });
        return true;
    }

    /// <summary>Windows' own key for the context menu, which the windows' tables hold for their lists; <see cref="BundleKeys.ContextMenu"/> runs what it runs.</summary>
    private const Keys ContextMenuOfWindows = Keys.Shift | Keys.F10;

    // ---- the window ----

    /// <summary>
    /// A window <see cref="LeftOutOfScreenPictures"/> is left out of every picture of the screen from its first moment
    /// on Windows (AX-11.14), and the title says the door (AX-9.6); both again after a handle made afresh. A window
    /// Windows does not leave out still opens: one line in the log with Windows' error code alone, and
    /// <see cref="SeenInScreenPictures"/> said once at its opening.
    /// </summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        // First, before anything that can throw: WinForms catches an exception thrown here and opens the window all the
        // same, so a step before this one that threw would leave the window in every picture of the screen.
        if (LeftOutOfScreenPictures && !LeaveOutOfScreenPictures(Handle, out var error))
        {
            Log.Error($"The window could not be left out of pictures of the screen: Windows refused both display affinities, error {error}");
            SayAtStart(SeenInScreenPictures);
        }

        base.OnHandleCreated(e);
        TitleFollowsDoor();
    }

    /// <summary>What a window <see cref="LeftOutOfScreenPictures"/> says once at its opening when Windows refused to leave it out (AX-11.14); nothing is said when it worked.</summary>
    public const string SeenInScreenPictures = "This window can be seen in pictures of the screen: Windows refused to leave it out";

    /// <summary>
    /// Asks Windows to leave the window out of every picture of the screen (AX-11.14): <c>WDA_EXCLUDEFROMCAPTURE</c>, with
    /// which a picture shows what lies behind the window (Windows before version 2004 takes it as <c>WDA_MONITOR</c>, with
    /// which the window is black there), and <c>WDA_MONITOR</c> again only when Windows refused the first. False when
    /// Windows refused both, with Windows' error code in <paramref name="error"/>, a number alone; the window is then as
    /// it was. Declared here, next to its one file of use (the window base's), as <see cref="User32"/>'s rule says.
    /// </summary>
    private static bool LeaveOutOfScreenPictures(nint window, out int error)
    {
        // Security rule SR-86: axPass's and axClipboard's windows ask Windows to leave them out of pictures of the screen.
        if (SetWindowDisplayAffinity(window, ExcludeFromCapture) || SetWindowDisplayAffinity(window, MonitorOnly))
        {
            error = 0;
            return true;
        }

        error = Marshal.GetLastPInvokeError();
        return false;
    }

    /// <summary>Whether Windows leaves the window out of pictures of the screen, as Windows itself says (<c>GetWindowDisplayAffinity</c>, AX-11.14), never <see cref="LeftOutOfScreenPictures"/>: any affinity but none; false when Windows cannot say.</summary>
    private static bool WindowsLeavesOutOfScreenPictures(nint window) => GetWindowDisplayAffinity(window, out var affinity) && affinity != 0;

    private const uint MonitorOnly = 0x1;
    private const uint ExcludeFromCapture = 0x11;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(nint hWnd, uint affinity);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowDisplayAffinity(nint hWnd, out uint affinity);

    /// <summary>
    /// Whether Windows leaves the window out of every picture of the screen (AX-11.14: a screenshot, screen sharing, a
    /// recording): as the app's sensitivity says (<see cref="Sensitive"/>, <see cref="App.Sensitive"/>), so axPass's and
    /// axClipboard's windows are, unless a sensitive app's window says otherwise here, which axChatLocal's alone does (the
    /// maintainer's answer of 2026-12-14). NVDA reads the window as before: it reads through accessibility, not pictures.
    /// </summary>
    protected virtual bool LeftOutOfScreenPictures => Sensitive;

    /// <summary>
    /// A window shown again says its door in its title (AX-9.6) as it shows: a hidden window gets no hand-over of a
    /// switch, and one shown again without being activated anew (a hotkey window that is still its thread's active
    /// window, axChatCloud put away and brought back) would keep the state it had. A window hidden while its key test
    /// runs (a hotkey window's own hotkey) ends the test.
    /// </summary>
    protected override void OnVisibleChanged(EventArgs e)
    {
        if (Visible)
        {
            TitleFollowsDoor();
        }
        else
        {
            EndKeyTest();
        }

        base.OnVisibleChanged(e);
    }

    /// <summary>The theme onto the controls before the first paint (docs/axKit/theme.md TH-3.1).</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        PaintTheme(this);
        // AX-6.4: the menu bar opened (Alt, F10, a click on it) loses the charge of a question's list as a pick does:
        // the keys pressed in the menu never reach the list, so an Enter after Escape from the menu would answer.
        if (MainMenuStrip is { } bar)
        {
            bar.MenuActivate += (_, _) => LoseChargesOfAreas(this);
        }
    }

    /// <summary>The first showing: a settings file that could not be read is reported, then the update check runs when the setting says (AX-3.1).</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        AutomationChannel.StartIfRequested(this);
        StartMcp();
        StartUpWork();
    }

    /// <summary>
    /// What the automation channel reports for <c>state</c> (docs/axKit/automation.md): the title, the notice, the status
    /// bar's texts, and the place the focus is in with what is over it (docs/axKit/workflow-graph.md WG-1.2, WG-1.3).
    /// </summary>
    internal object AutomationState() => new
    {
        title = Title,
        notice = NoticeOpen ? Overlay.Shown?.Title : null,
        noticeText = NoticeOpen ? Overlay.Shown?.Text : null,
        process = Environment.ProcessId,
        // The title as Windows shows it, with the door's state of axKit Tools (AX-9.6): "axCalc (axKit Tools: read)".
        windowTitle = Text,
        // Whether the window is on view: false for a window put away by its close (axChatCloud FR-9.6).
        visible = Visible,
        // The view of a focused text without word wrap (AX-8.9): its first column and the whole characters between the
        // caret and its right edge, "view":{"first":1,"room":0}, the room -1 for a caret outside the view; null elsewhere.
        view = Control.FromChildHandle(User32.GetFocus()) is TextBoxBase text && EditKeys.View(text) is { } view ? new { first = view.First, room = view.Room } : null,
        // Whether Windows leaves the window out of pictures of the screen (AX-11.14), as Windows itself says, never the member.
        leftOutOfPictures = WindowsLeavesOutOfScreenPictures(Handle),
        // Between the fields no script expects side by side ("title","notice" and the status's end, "]}"), so that every
        // expectation reads as it did.
        place = PlaceNow(),
        over = OverId(),
        status = StatusTexts(),
    };

    /// <summary>
    /// The texts of the window's status bar, its labels in order: the one place that reads them, for Say the status
    /// (<see cref="SayStatus"/>), the automation channel and axKit Tools. Every kind of window puts a
    /// <see cref="StatusStrip"/> among its controls (<see cref="StatusLayout.Pair"/>); a window without one gives none.
    /// </summary>
    internal string[] StatusTexts() =>
        Controls.OfType<StatusStrip>().SelectMany(strip => strip.Items.Cast<ToolStripItem>()).Select(item => item.Text ?? string.Empty).ToArray();

    /// <summary>
    /// Say the status (AX-7.10, <see cref="BundleKeys.SayStatus"/>, F9, and Window, Say the status): the status bar's
    /// texts as one interrupting announcement of the window's own, as NVDA+End (NVDA+Shift+End in NVDA's laptop
    /// layout) would read them, on the notice while one shows. It depends on neither NVDA's key layout (in the laptop
    /// layout NVDA+End is the review cursor's end of line, "blank" on an empty field) nor NVDA's lookup of the status bar.
    /// </summary>
    protected internal void SayStatus() => Announce(StatusWords(StatusTexts()), true);

    /// <summary>What Say the status says when the window has no status bar, or one with no text.</summary>
    public const string NoStatus = "No status";

    /// <summary>"Claude: ready. C:\work": the status bar's texts in order, each without its own trailing full stop, parted by one so that they are heard as separate parts; <see cref="NoStatus"/> for none.</summary>
    public static string StatusWords(IEnumerable<string> texts)
    {
        var parts = texts.Select(text => text.Trim().TrimEnd('.').TrimEnd()).Where(text => text.Length > 0).ToList();
        return parts.Count == 0 ? NoStatus : string.Join(". ", parts);
    }

    private void StartUpWork()
    {
        if (_settingsError is { } error)
        {
            SettingsNotRead(error);
        }

        _startUpDone = true;
        foreach (var note in _startNotes)
        {
            StartNote(note);
        }

        _startNotes.Clear();

        // Never in a test run (docs/axKit/automation.md): a network call, and a logged error when it fails. Never in the
        // Store's copy, which the Microsoft Store keeps current and which asks GitHub only on Check for updates (AX-13.3).
        if (!BundleInfo.IsDevelopmentBuild && !AutomationChannel.Requested && !PackageIdentity.IsPackaged && BundleSettings.Read().CheckForUpdates)
        {
            CheckForUpdates(manual: false);
        }
    }

    /// <summary>
    /// What the window holds, for the bundle's Recently closed list (AX-9.4), read as it closes: the path of its file
    /// or folder; an empty text for an app that holds none, listed by its name alone (the default, so that a new app is
    /// in the list without a line of its own); null for a window that holds nothing to open again (an untitled text).
    /// </summary>
    protected virtual string? PathInHand => string.Empty;

    /// <summary>
    /// Whether the place the window holds now (<see cref="PathInHand"/>) was not named by the user's own hands: the start's
    /// place of a window a run through axKit Tools started, one such a start handed over, a place taken inside a run.
    /// False by default; a window that may hold such a place answers from its own mark, and a place the user opens
    /// himself afterwards is his (<see cref="KeepClosed"/>).
    /// </summary>
    protected virtual bool PathInHandNotNamedByUser => false;

    /// <summary>The window joins Recently closed, its place is saved, and the installed new version started, unless the window cancels its closing before calling here.</summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!e.Cancel)
        {
            if (PathInHand is { } held)
            {
                // A sensitive app by its name alone (MC-4.6): its path names what it holds.
                KeepClosed(RecentlyClosed.PathKept(Sensitive, held), PathInHandNotNamedByUser);
            }

            if (SavesWindowPlace)
            {
                SaveWindow();
            }

            StartInstalledVersion();
        }

        base.OnFormClosing(e);
    }

    /// <summary>
    /// The program whose window has the front now, as the log may name a program (<see cref="LogNames.Program(string?)"/>:
    /// its name only with Options, Developer, Detailed log on), for the log's lines of a window that lost the front and got it again (the maintainer's report of 2026-12-15: the window heard coming to the front again
    /// with nobody at the keyboard, and no line of any log to say what had taken it).
    /// </summary>
    private protected static string FrontProgram()
    {
        User32.GetWindowThreadProcessId(User32.GetForegroundWindow(), out var owner);
        if (owner == 0)
        {
            return "no window";
        }

        try
        {
            using var process = System.Diagnostics.Process.GetProcessById((int)owner);
            // AX-5.1a: the program's name only while Options, Developer, Detailed log is on.
            return LogNames.Program(process.ProcessName);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return "a program that has ended";
        }
    }

    protected override void OnActivated(EventArgs e)
    {
        Log.Info("Activated");
        _altCarriedOverUntil = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0 ? Environment.TickCount64 + AltCarriedOverMs : 0;
        base.OnActivated(e);
        // The title follows a change of the door made while the window was away (AX-9.6: a hand edit of the file, or a
        // hand-over this window did not take), first and on this thread: NVDA reads the title right after the switch,
        // and a read in a task would set it after that.
        TitleFollowsDoor();
        if (NoticeOpen)
        {
            // AX-6.4: the window is the active one again with a notice in it, which NVDA reads now: one that arrived
            // by itself holds its keys for a moment from here, as when it was shown (KeyHold, rule 3).
            Overlay.FocusCameBack();
        }

        SayWhatWaitedForActivation();
        PaintThemeIfChanged();
        EventLogger.FollowSettings(BundleSettings.DefaultPath);
        _refusalWords.FollowSettings(BundleSettings.DefaultPath);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    /// <summary>The window's client area as its UI Automation rectangle, so that NVDA+End (NVDA+Shift+End in NVDA's laptop layout) finds the status bar.</summary>
    protected override AccessibleObject CreateAccessibilityInstance() => new WindowAccessibleObject(this);

    protected override void WndProc(ref Message m)
    {
        // A loop of Windows' own takes messages without the count: the key's moment ends where it begins (UserMoment).
        if (m.Msg is WM_ENTERMENULOOP or WM_ENTERSIZEMOVE)
        {
            _userKey.EndInput();
        }

        // Alt alone and F10 open the menu bar through SC_KEYMENU; while a notice holds the keyboard they do nothing.
        // Alt+Space (the system menu, lParam is the space character) still works.
        if (m.Msg == WM_SYSCOMMAND && ((long)m.WParam & 0xFFF0) == SC_KEYMENU && ((long)m.LParam & 0xFFFF) == 0
            && (NoticeOpen || Environment.TickCount64 < _altCarriedOverUntil))
        {
            // The second case: the window came to the front while Alt was held, as Alt+F4 on another program leaves
            // it, and Alt's release would then open this window's menu bar. That Alt was pressed for the other window.
            _altCarriedOverUntil = 0;
            return;
        }

        // A "door" (AX-9.6) and a "said" (MC-7.5a) are every window's own, taken before an app's hand-over, which may
        // take every verb (axMedia).
        if (AppMessage.Receive(ref m) is { } handOver
            && (handOver.Verb == AppMessage.Door ? (Action)TitleFollowsDoor : handOver.Verb == AppMessage.Said ? SayHandedOver(handOver) : TakeHandOver(handOver)) is { } apply)
        {
            // Answered at once and applied after: the starting process waits on the answer, never on a read (AM-1.3).
            m.Result = 1;
            if (HandOverOpens(handOver.Verb))
            {
                // AX-7.11a: a second start's window is this one, coming up from out of sight; its opening before anything else.
                SoundOnOpening(throughMute: true);
            }

            BeginInvoke(() =>
            {
                if (!IsDisposed)
                {
                    apply();
                }
            });
            return;
        }

        base.WndProc(ref m);
    }

    /// <summary>
    /// Whether a hand-over this window takes opens it for the user (AX-7.11a): a second start handed it a path or a
    /// message and ended, and the window comes to the front for it while it is not in front, hidden or behind
    /// another. Not for what leaves it where it is (Add, End, a door, a said line), and not in a hotkey window, whose
    /// showing plays it itself (<see cref="HotkeyForm"/>).
    /// </summary>
    private bool HandOverOpens(string verb) =>
        this is not HotkeyForm
        && AppMessage.TakesFocus(verb) && !string.Equals(verb, AppMessage.End, StringComparison.Ordinal)
        && (!Visible || User32.GetForegroundWindow() != Handle);

    /// <summary>
    /// A "said" hand-over (<see cref="AppMessage.Said"/>): its one line said in this window, without interrupting, after
    /// the word this window puts before it (<see cref="McpRun.SaidInFront"/>): any program can send a window
    /// message, so the receiver, never the sender, marks the line as axKit Tools'; nothing for a message without one.
    /// </summary>
    private Action? SayHandedOver(HandOver message) =>
        message.Paths.Count == 1 && message.Paths[0].Trim().Length > 0 ? () => Announce(McpRun.SaidInFront(message.Paths[0]), false) : null;

    /// <summary>
    /// The keys of the whole window, which need no selection and no caret (AX-6.6a): the palette (F1 and Ctrl+Comma),
    /// F4, asking Claude, Ctrl+S and the app keys. They work from the window and from an open menu.
    /// </summary>
    private static bool IsWindowKey(Keys keyData) =>
        keyData is BundleKeys.CommandPalette or BundleKeys.CommandPaletteAlso or BundleKeys.Report or BundleKeys.AskClaude or BundleKeys.AskClaudeAlso or BundleKeys.Save
        || BundleKeys.AppOfLaunchKey(keyData) is not null;

    /// <summary>
    /// Help, Keyboard shortcuts (AX-7.2a): the app's own text, then every key of the window made from its command list
    /// as it stands (<see cref="KeyReference"/>), so that no key the window has is missing from what it reads. F1 is
    /// the palette, which gives the same lines with nothing typed.
    /// </summary>
    protected void ShowShortcuts() => ShowNotice(Notice.Plain("Keyboard shortcuts", ShortcutsText()).ByUser());

    /// <summary>The whole F1 text: <see cref="Shortcuts"/> and the section made from the commands; Ask about this window reads it too.</summary>
    protected internal string ShortcutsText() => (Shortcuts.TrimEnd('\r', '\n') + "\n\n" + KeyReference.Section(CommandRows().Commands)).ReplaceLineEndings("\r\n");

    /// <summary>A key of the whole window run (<see cref="IsWindowKey"/>): true when it was one.</summary>
    private bool RunWindowKey(Keys keyData)
    {
        if (IsWindowKey(keyData))
        {
            WriteKey(keyData, keyData == BundleKeys.AskClaudeAlso ? BundleKeys.AskClaude : keyData == BundleKeys.CommandPaletteAlso ? BundleKeys.CommandPalette : keyData);
        }

        switch (keyData)
        {
            case BundleKeys.CommandPalette:
            case BundleKeys.CommandPaletteAlso:
                ShowCommandPalette();
                return true;
            case BundleKeys.Report:
                ShowReport();
                return true;
            case BundleKeys.AskClaude:
            case BundleKeys.AskClaudeAlso:
                AskAboutThisWindow();
                return true;
            case BundleKeys.Save:
                SaveCommand();
                return true;
        }

        // AX-8.18 rule 6: Ctrl with a function key opens a standalone app, Ctrl+Shift with one an access layer, from
        // every window, as the axKit menu's Apps and Access layers do.
        if (BundleKeys.AppOfLaunchKey(keyData) is { } launched)
        {
            WindowMenu.Start(launched.Verb, null);
            return true;
        }

        return false;
    }

    /// <summary>
    /// AX-6.6a with an open drop-down (the maintainer, 2026-11-24: "ctrl+function does not work when focus is on menu
    /// of window"): WinForms hands the keys of an open drop-down to the drop-down, a window of its own whose keys never
    /// reach the form's <see cref="ProcessCmdKey"/> (which sees them only while the bar itself has them). This filter of
    /// the thread's messages sees a key before the drop-down does: a key of the whole window closes the menus and runs
    /// once they have closed, F9 says the status with the menu still open, and every other key goes on to the menu.
    /// One filter for the process, added with the first window.
    /// </summary>
    private sealed class MenuKeyFilter : IMessageFilter
    {
        private const int WmKeyDown = 0x0100;
        private const int WmSysKeyDown = 0x0104;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is not (WmKeyDown or WmSysKeyDown) || Control.FromHandle(m.HWnd) is not ToolStripDropDown dropDown || WindowOf(dropDown) is not { } form)
            {
                return false;
            }

            var keyData = (Keys)(int)m.WParam | Control.ModifierKeys;
            return form.TakeMenuKey(dropDown, keyData);
        }

        /// <summary>The axKit window whose menu bar the drop-down hangs from, through its owner items; null for any other.</summary>
        private static AxKitForm? WindowOf(ToolStripDropDown dropDown)
        {
            ToolStrip? strip = dropDown;
            while (strip is ToolStripDropDown { OwnerItem.Owner: { } owner })
            {
                strip = owner;
            }

            return strip?.FindForm() as AxKitForm;
        }
    }

    private static bool _menuKeyFilterAdded;

    /// <summary>The filter added once, from the first window's constructor.</summary>
    private static void AddMenuKeyFilter()
    {
        if (!_menuKeyFilterAdded)
        {
            _menuKeyFilterAdded = true;
            Application.AddMessageFilter(new MenuKeyFilter());
        }
    }

    /// <summary>A key pressed in an open drop-down of this window's bar: true when it was a key of the whole window and is taken.</summary>
    private bool TakeMenuKey(ToolStrip dropDown, Keys keyData)
    {
        if (keyData == BundleKeys.SayStatus)
        {
            SayStatus();
            return true;
        }

        if (!IsWindowKey(keyData))
        {
            return false;
        }

        CloseMenus(dropDown);
        BeginInvoke(() => AsUsersCommand(() => RunWindowKey(keyData)));
        return true;
    }

    /// <summary>Every open drop-down of the bar closed, from the one the key came to up to the top one, so that the menu mode ends.</summary>
    private static void CloseMenus(ToolStrip strip)
    {
        var top = strip as ToolStripDropDown;
        while (top?.OwnerItem?.Owner is ToolStripDropDown parent)
        {
            top = parent;
        }

        top?.Close(ToolStripDropDownCloseReason.Keyboard);
        if ((top?.OwnerItem?.Owner ?? strip) is MenuStrip bar)
        {
            // The bar itself left: its item no longer selected, so that the menu mode ends with the drop-down.
            foreach (ToolStripItem item in bar.Items)
            {
                if (item.Selected && item is ToolStripMenuItem menu)
                {
                    menu.HideDropDown();
                }
            }
        }
    }

    /// <summary>
    /// The common keys (AX-8.2): the text size keys and Say the status (F9, AX-7.10) work everywhere, a notice included; while a notice shows, its text
    /// takes the find keys (AX-7.2) and every other shortcut waits (not calling the base skips the menu shortcuts;
    /// Enter and Escape reach the notice's buttons through AcceptButton and CancelButton); F1 and Ctrl+Comma the
    /// palette, Ctrl+S saves; then the window's own keys. While the key is handled, in the same breath, the window
    /// knows which key of the user's it is handling (<see cref="_userKey"/>), so that a notice it shows knows whether
    /// it comes by itself (<see cref="ShowNotice"/>).
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // The rest of this key's message is the user's moment too: a control's own key event after this (a list's
        // Enter) shows a notice in the same breath (UserMoment).
        if (msg.Msg is User32.WM_KEYDOWN or WM_SYSKEYDOWN)
        {
            _userKey.MarkInput();
        }

        var message = msg;
        var handled = _userKey.Handle(keyData, () => ProcessUsersKey(ref message, keyData));
        msg = message;
        return handled;
    }

    /// <summary>
    /// The key of the user's whose handling runs now, synchronously, from <see cref="ProcessCmdKey"/>: the key
    /// dispatch of the window, its commands and the menu bar's keys in menu mode included; none at every other time
    /// (a click, a menu item chosen in an open drop-down, a timer, a post, the code after an await, a command run through
    /// axKit Tools or by the palette's Enter, which pass no key of the user's here), and none for the rest of a key's
    /// handling once a modal loop ran in it (<see cref="InModalLoop{T}"/>). A fact of the moment, not of the source: a
    /// notice shown while no key of the user's is handled comes by itself in place of a question not answered
    /// (<see cref="Notice.ReplacesUnanswered"/>).
    /// </summary>
    private readonly UserKeyMoment _userKey = new();

    /// <summary>
    /// Every modal loop of a window runs here: the Windows pickers (<see cref="ShowSystemDialog"/>), the shell's
    /// dialogs and menu, any other ShowDialog (<c>ModalLoopTests</c> reads the sources for them). From the loop's start
    /// on, no key of the user's is being handled, and from its end a notice the command shows after the dialog holds
    /// its keys for its moment though made <see cref="Notice.ByUser"/> (<see cref="UserKeyMoment.LoopEnded"/>): the
    /// Enter that closed the dialog, pressed twice, would answer it (Save as, then "Save as UTF-8?"; axFile's program
    /// picker, then its name).
    /// </summary>
    protected internal T InModalLoop<T>(Func<T> loop) => _userKey.ModalLoop(loop);

    /// <summary>
    /// Whether the focus is moving by Tab or Shift+Tab now, for the length of that move: WinForms calls
    /// <see cref="ProcessTabKey"/> only from its dialog keys, for Tab and Shift+Tab without Ctrl or Alt, and the
    /// control the move reaches has its Enter inside it. A form selects a field's value so (<see cref="FormControls"/>,
    /// AX-8.10 rule 2); a click, a command's move or a form's own check never passes here.
    /// </summary>
    internal bool MovingByTab { get; private set; }

    protected override bool ProcessTabKey(bool forward)
    {
        MovingByTab = true;
        try
        {
            return base.ProcessTabKey(forward);
        }
        finally
        {
            MovingByTab = false;
        }
    }

    /// <summary>The body of <see cref="ProcessCmdKey"/>, with <see cref="_userKey"/> set around it.</summary>
    private bool ProcessUsersKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case BundleKeys.LargerText:
            case BundleKeys.LargerTextNumpad:
                WriteKey(keyData, BundleKeys.LargerText);
                ChangeTextSize(1);
                return true;
            case BundleKeys.SmallerText:
            case BundleKeys.SmallerTextNumpad:
                WriteKey(keyData, BundleKeys.SmallerText);
                ChangeTextSize(-1);
                return true;
            case BundleKeys.SayStatus when FromHandle(msg.HWnd) is not ToolStrip:
                // AX-7.10: information and nothing else, so it works while a notice shows too, as the text size keys
                // do (the status is still true behind the notice); an open menu keeps the key.
                WriteKey(keyData, keyData);
                SayStatus();
                return true;
            case BundleKeys.ContextMenu when FromHandle(msg.HWnd) is not ToolStrip:
                // AX-8.15: what Shift+F10 does where the focus is. A command of the window on Shift+F10 (a list's
                // Context menu), never while a notice holds the window's commands; otherwise Windows' own request
                // for a context menu, to the focused control, as Windows makes it for Shift+F10: the control's
                // stand-in opens the bar's Context menu (ContextFromControl), a plain edit control shows its own
                // menu, and a control with neither does nothing. Posted, so the menu's loop starts after this key.
                if (NoticeOpen && ShowFieldMenu())
                {
                    return true;
                }

                if (NoticeOpen || !(ProcessWindowKey(ContextMenuOfWindows) || RunCommandKey(ContextMenuOfWindows)))
                {
                    var focus = User32.GetFocus();
                    User32.PostMessage(focus, WM_CONTEXTMENU, focus, -1);
                }

                return true;
        }

        // AX-8.13: the mode key, for the control the key is addressed to, in a notice too (a notice's field has the
        // modes); navigation mode's own keys reach the text first (AxKitTextBox.ProcessCmdKey, TakeNavigationKey).
        if (TextModeKey(FromHandle(msg.HWnd), keyData))
        {
            return true;
        }

        // AX-7.3 (2026-10-25, the user's ask): a paste into an editable text is said, since the edit control's own
        // paste makes no sound and NVDA says nothing. The edit control's keys, not the bundle's: the paste is the
        // control's, and axFile's list keeps Ctrl+V for files.
        if (keyData is (Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert)
            && Control.FromChildHandle(User32.GetFocus()) is TextBoxBase { ReadOnly: false, Enabled: true } box && box.FindForm() == this)
        {
            SayPasteAfter(box);
        }

        if (NoticeOpen)
        {
            if (Overlay.HasSearchableText)
            {
                switch (keyData)
                {
                    case BundleKeys.Find:
                        ShowFindInNotice();
                        return true;
                    case BundleKeys.FindNext:
                        FindInNotice(1);
                        return true;
                    case BundleKeys.FindPrevious:
                        FindInNotice(-1);
                        return true;
                }
            }

            if (keyData == BundleKeys.MainAction)
            {
                // AX-8.10 rule 3: the notice's main action, a form's Send or the main button, as Enter presses it.
                Overlay.PressMain();
                return true;
            }

            if (keyData == OverlayPanel.ReadText)
            {
                // AX-7.11: the notice's text on demand, a form's explanation among them, which is not said at opening.
                Overlay.SayText();
                return true;
            }

            // TP-5.5: a form field's own menu (its templates) opened by the window, at the caret, for Shift+F10 and the
            // Applications key: the key does not reach the field as a request for its menu while the notice holds it
            // (the NVDA pass of 2026-11-24 heard nothing open).
            if (keyData is ContextMenuOfWindows or Keys.Apps && ShowFieldMenu())
            {
                return true;
            }

            return false;
        }

        // In menu mode (Alt, a menu's name selected on the bar) WinForms routes the keys to the menu bar, whose
        // ProcessCmdKey hands them up to the window: they are the menu's (AX-6.6), or Right in axFile's list would
        // open the entry instead of moving to the next menu.
        if (FromHandle(msg.HWnd) is ToolStrip strip)
        {
            // AX-6.6a (the maintainer, 2026-11-23: "any hotkey that does not need a selection or caret should work when
            // focus is on the menu"): a key of the whole window works from an open menu too. The menu closes first and
            // the key runs once it has, so that nothing opens over a menu (a notice over an open menu would disable the
            // bar under it). F9 only says.
            if (keyData == BundleKeys.SayStatus)
            {
                SayStatus();
                return true;
            }

            if (IsWindowKey(keyData))
            {
                CloseMenus(strip);
                BeginInvoke(() => AsUsersCommand(() => RunWindowKey(keyData)));
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        if (RunWindowKey(keyData))
        {
            return true;
        }

        // The window's own keys first (a rename box's, a state's), then the keys of its command list (app-kit AK-2.3).
        if (ProcessWindowKey(keyData) || RunCommandKey(keyData))
        {
            return true;
        }

        if (keyData is BundleKeys.MainAction or BundleKeys.ReadInFull)
        {
            // AX-8.10 rule 3: no main action where the focus is (no command of the window took the key): the edge
            // sound and nothing else, never a line break in a text or a control's own meaning. AX-8.18 rule 5: F7
            // likewise, where the window has nothing of its own to read in full.
            EventDoor.Raise(EventKind.NoCommand, EventSound.Edge);
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---- the window's commands (docs/axKit/app-kit.md AK-2) ----

    private readonly List<Command> _commands = [];

    /// <summary>A command as an item of <paramref name="menu"/> showing its key, and its key handled with it (AK-2.3); the item, for a window that keeps it.</summary>
    protected ToolStripMenuItem Add(ToolStripMenuItem menu, Command command)
    {
        var item = Add(command);
        menu.DropDownItems.Add(item);
        return item;
    }

    /// <summary>
    /// A command with its key handled, and its item for a menu the window places itself (the first item of
    /// <see cref="CreateShowInMenu"/>, a context menu). One record placed in several menus (axProcess's Details in each
    /// view's menu) is one command: it is listed once.
    /// </summary>
    protected ToolStripMenuItem Add(Command command)
    {
        if (!_commands.Any(known => ReferenceEquals(known, command)))
        {
            _commands.Add(command);
        }

        // The item carries the command's mark, for axKit Tools, which read the menus (docs/axKit/app-kit.md AK-2.5).
        var item = Item(command.Label, () => Run(command), command.Key, command.Mark);
        if (command.Payload is { } payload)
        {
            CommandPalette.Carrying(item, payload);
        }

        if (command.Takes != TextTaken.None)
        {
            CommandPalette.TakingText(item, command.Takes);
        }

        if (command.Moves)
        {
            CommandPalette.Moving(item);
        }

        _commandItems.AddOrUpdate(item, command);
        return item;
    }

    /// <summary>
    /// The window's last actions for a report (docs/axKit/reports.md RP-4.1): every command run, by its name and
    /// never with what the user typed (<see cref="RecentActions.CommandText"/>): a command of the list by its key or
    /// its item (<c>Run</c>), any other menu item as it is picked, by the user, the palette, a script or axKit Tools
    /// (<see cref="WritePick"/>), and the keys of the whole window (<see cref="WriteKey"/>); what the window said; and
    /// the notices it showed; twenty at most.
    /// </summary>
    protected internal RecentActions Recent { get; } = new();

    /// <summary>The menu items made from a <see cref="Command"/>: <c>Run</c> writes them, so their pick is not written twice.</summary>
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ToolStripItem, Command> _commandItems = [];

    /// <summary>
    /// A menu item picked, from the one place every pick passes (<see cref="CommandPalette"/>'s <c>WritePicks</c>),
    /// written into <see cref="Recent"/> by its menus' names and its own: "Word wrap, Alt+Z", "Session, Open recent
    /// file, entry 2". An item of a <see cref="Command"/> is written by <c>Run</c> instead.
    /// </summary>
    internal void WritePick(ToolStripMenuItem item)
    {
        // A pick is the user's command (or the palette's or a script's): a notice its click shows is its first result
        // (UserMoment). A click made for axKit Tools, or any while a tool's run is on, is never the user's.
        _userKey.MarkPick(forTool: ClickedForToolCaller || _toolRun is not null);
        // AX-6.4: a pick loses the charge of a question's list, whichever area of the window shows it, before the
        // item's command runs: the list kept the focus, and the menu's keys never reached it.
        LoseChargesOfAreas(this);
        if (!_commandItems.TryGetValue(item, out _))
        {
            Recent.Add(RecentActionKind.Command, RecentActions.CommandText(item.Text ?? string.Empty, CommandPalette.MenusOf(item), CommandPalette.KeyTextOf(item)), DateTime.UtcNow);
        }
    }

    /// <summary>Every question area under <paramref name="parent"/> told that a menu item was picked (<see cref="ControlArea.MenuPicked"/>).</summary>
    private static void LoseChargesOfAreas(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is ControlArea area)
            {
                area.MenuPicked();
            }
            else
            {
                LoseChargesOfAreas(child);
            }
        }
    }

    /// <summary>
    /// A key of the whole window pressed (F1, the palette, F4, Ask about this window, Ctrl+S, an app's launch key, the
    /// text size keys, F9), written into <see cref="Recent"/> by the name of the menu item that shows the key
    /// (<paramref name="shown"/>, the key a further key stands for) and the key pressed; a launch key with no item by
    /// the app's title.
    /// </summary>
    private void WriteKey(Keys pressed, Keys shown)
    {
        var name = ItemShowing(MainMenuStrip?.Items, shown)?.Text ?? BundleKeys.AppOfLaunchKey(pressed)?.Title;
        if (name is not null)
        {
            Recent.Add(RecentActionKind.Command, RecentActions.CommandText(name, [], BundleKeys.Text(pressed)), DateTime.UtcNow);
        }

        static ToolStripMenuItem? ItemShowing(ToolStripItemCollection? items, Keys key)
        {
            foreach (var item in items?.OfType<ToolStripMenuItem>() ?? [])
            {
                if (CommandPalette.KeyOf(item) == key && !item.HasDropDownItems)
                {
                    return item;
                }

                if (item.HasDropDownItems && ItemShowing(item.DropDownItems, key) is { } found)
                {
                    return found;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Whether what the window says goes into <see cref="Recent"/> (RP-4.2). Not for the sensitive apps (axPass, axClipboard and
    /// axChatLocal, <see cref="App.Sensitive"/>), whose announcements may be a field's value, a clipboard entry or a
    /// model's reply, whatever the state of their door of axKit Tools; and not for the console
    /// windows, whose spoken replies and output are the user's conversation (<c>ConsoleForm</c>): those record their
    /// commands and notices alone.
    /// </summary>
    protected virtual bool RecordsAnnouncements => !Sensitive;

    /// <summary>Runs a command and records it: "Find, Ctrl+F", the label without its mnemonic and the key as the menu shows it.</summary>
    private void Run(Command command)
    {
        Recent.Add(RecentActionKind.Command, RecentActions.CommandText(command.Label, [], command.Key == Keys.None ? null : BundleKeys.Text(command.Key)), DateTime.UtcNow);
        command.Run();
    }

    /// <summary>
    /// The commands added as keys alone (<see cref="AddKey"/>), which are in <see cref="_commands"/> too: what tells a
    /// key with no menu item from a command's key when the window lists its commands as data (<see cref="CommandRows"/>).
    /// </summary>
    private readonly List<(Command Command, KeyKind Kind)> _keyOnly = [];

    /// <summary>
    /// A command that is a key and no menu item (Tab between a window's panes, a list's Enter), with what it does
    /// (<paramref name="kind"/>: it moves, it reads, or it acts, docs/axKit/mcp.md MC-7.0, *The catalogue*). A key that
    /// acts has a command of the window's menus that does the same, which the palette and axKit Tools have
    /// (<c>CommandMarkTests</c>, read off the sources); the command inventory writes the kind on the key's row.
    /// </summary>
    protected void AddKey(KeyKind kind, Command command)
    {
        _commands.Add(command);
        _keyOnly.Add((command, kind));
    }

    /// <summary>
    /// Whether a command added so far has the key: a shared piece that adds its keys after the app's own asks, so
    /// that it does not list a command on a key the app gave to another (axWorkflow's F5 runs, and the item
    /// window's Refresh would otherwise stand on it in the listing, where a "Refresh" of a script or of axKit Tools would
    /// start a run).
    /// </summary>
    protected bool KeyTaken(Keys key) => _commands.Any(command => command.Key == key);

    /// <summary>
    /// Whether a command added so far would take the key from a later one that acts where <paramref name="when"/>
    /// says: it has the key and acts anywhere, or acts in that very place (the same condition). The later command
    /// would never run, which is what <see cref="CommandProblems"/> names. A shared piece that adds its keys after
    /// the app's own leaves such a key to the app (axFile's own Enter, Delete and F2 in its folder list, on the
    /// item window's condition, framework FW-4.7).
    /// </summary>
    protected bool KeyTakenWhere(Keys key, Func<bool>? when) =>
        _commands.Any(command => command.Key == key && (command.When is null || command.When == when));

    /// <summary>
    /// What is wrong with the window's command list (app-kit AK-2.4), for the automated checks' <c>check commands</c>:
    /// a command that never runs because an earlier one has its key everywhere (no <see cref="Command.When"/>), and an
    /// entry without its mark. Empty when all is well.
    /// </summary>
    internal List<string> CommandProblems()
    {
        var problems = new List<string>();
        for (var i = 0; i < _commands.Count; i++)
        {
            var command = _commands[i];
            var key = command.Key;
            if (key == Keys.None)
            {
                continue;
            }

            // Every key is in the F1 text by construction (KeyReference, AX-7.2a), so the hand-written part may shrink
            // to what the commands do not say.
            var text = BundleKeys.Text(key).TrimEnd('.');

            // An earlier command takes the key everywhere, or wherever this one would act (the same condition): the
            // listing would name this command on a key that does the other (axWorkflow's Refresh on F5).
            if (_commands.Take(i).FirstOrDefault(earlier => earlier.Key == key && (earlier.When is null || earlier.When == command.When)) is { } shadow)
            {
                problems.Add($"{Plain(command.Label)} ({text}) never runs: {Plain(shadow.Label)} takes the key {(shadow.When is null ? "everywhere" : "wherever it would act")}");
            }
        }

        // Every entry of the built window states its mark (AK-2.5): asked of the menus as
        // they stand, the lists that fill themselves included, so an item made in a way the source tests do not see
        // is found here.
        if (MainMenuStrip is { } bar)
        {
            // An item withheld from axKit Tools (NeverForAxKitTools) has said what it is to them: never theirs.
            foreach (var entry in CommandPalette.Entries(bar).Where(entry => CommandPalette.ForAxKitTools(entry.Item) && !CommandPalette.StatesMark(entry.Item)))
            {
                problems.Add($"{entry.Name} ({entry.Menu}) states no mark: give it one where it is made, as a Command or with CommandPalette.Marked (docs/axKit/app-kit.md AK-2.5)");
            }
        }

        // Rule 1 (AX-7): every control the keyboard reaches has a name NVDA says, asked of the built window as it stands,
        // a notice's controls and the ones a window shows later included once they exist. A button or a check box
        // with its own text is named by it; a hidden control is reached by no key (a notice's field and check box are
        // named by each notice as it opens).
        foreach (var control in Unnamed(this))
        {
            problems.Add($"A {control.GetType().Name} ({control.Name}) has no accessible name: give it one where it is made (root CLAUDE.md rule 1)");
        }

        return problems;

        static string Plain(string label) => label.Replace("&", string.Empty, StringComparison.Ordinal).TrimEnd('.');

        static IEnumerable<Control> Unnamed(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                var named = !string.IsNullOrWhiteSpace(control.AccessibleName)
                    || (control is ButtonBase && !string.IsNullOrWhiteSpace(control.Text));
                if (!named && control.Visible && control.TabStop && control is TextBoxBase or ListBox or ComboBox or TreeView or ButtonBase)
                {
                    yield return control;
                }

                foreach (var inner in Unnamed(control))
                {
                    yield return inner;
                }
            }
        }
    }

    /// <summary>The first command with the key whose <see cref="Command.When"/> holds, run; true when there was one.</summary>
    private bool RunCommandKey(Keys keyData)
    {
        if (keyData == Keys.None)
        {
            return false;
        }

        foreach (var command in _commands)
        {
            if (command.Key == keyData && (command.When?.Invoke() ?? true))
            {
                Run(command);
                return true;
            }
        }

        return false;
    }

    /// <summary>Runs a command's task from the UI thread and turns an escaped exception into a notice rather than a crash: an exception out of an awaited task would otherwise be unobserved.</summary>
    protected internal async void Do(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.Error($"{AppName} command failed", ex);
            if (!IsDisposed)
            {
                Fail(ex.Message);
            }
        }
    }

    // ---- the window's place and the settings (AX-5, AX-7.6) ----

    /// <summary>
    /// Places the window's controls once its constructor has made them: the notice panel first, so that it covers the
    /// rest when it shows; <paramref name="body"/> in the window's own docking order (WinForms docks the last added
    /// first, so the status bar comes last in it); the menu bar last; then the text font and the window's saved place.
    /// A hidden window (HotkeyForm) places itself and adds its controls on its own; the console window adds its own,
    /// one by one, for the order of the name line and the field.
    /// </summary>
    protected void PlaceControls(MenuStrip menu, params Control[] body)
    {
        Controls.AddRange([Overlay, .. body, menu]);
        MainMenuStrip = menu;
        ApplyTextFont();
        RestoreWindow();
    }

    /// <summary>The window where it was last, when that place is still on a screen; <see cref="PlaceControls"/> calls it at the end of a window's constructor.</summary>
    protected void RestoreWindow()
    {
        if (Settings.Window is not { } placement)
        {
            return;
        }

        // Fitted into the screen it shares the most with, so a damaged or hand-edited place cannot put the
        // window where it is not found; on no screen at all, Windows places the window.
        var stored = new Rectangle(placement.X, placement.Y, placement.Width, placement.Height);
        if (WindowPlace.Fit(stored, [.. Screen.AllScreens.Select(s => s.WorkingArea)]) is not { } bounds)
        {
            return;
        }

        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        if (placement.Maximized)
        {
            WindowState = FormWindowState.Maximized;
        }
    }

    /// <summary>
    /// Whether the window's place and state are the user's to remember as it closes: true, but for a window whose
    /// place the user never saw (axChatCloud's hidden start, shown at a size of its own until it is first brought up,
    /// FR-9.6: saved, it would write "not maximized" into the settings every axChatCloud window reads).
    /// </summary>
    protected virtual bool SavesWindowPlace => true;

    /// <summary>The window's place and state into the settings file as it closes, and nothing else of the settings (AX-5.7), unless the window's load could not read the file (AX-5.3); a failure is logged, since a closing window has nothing left to say it in.</summary>
    private void SaveWindow()
    {
        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        var placement = new WindowPlacement
        {
            X = bounds.X,
            Y = bounds.Y,
            Width = bounds.Width,
            Height = bounds.Height,
            Maximized = WindowState == FormWindowState.Maximized,
        };
        Settings.ChangeIfRead(SettingsPath, _settingsError, settings => settings.Window = placement);
    }

    /// <summary>
    /// One change of the window's settings (AX-5.7): <paramref name="change"/> made on the window's own settings, which
    /// it reads from, and then on the settings file as it is now (<see cref="WindowSettings.Change"/>), so that the file
    /// gains exactly what this change touched and keeps everything another window wrote. The change sets only the
    /// members it is about, and a list whole from a copy of the window's own, never by an index: it runs twice. A
    /// window whose own load could not read the file writes nothing (<see cref="WindowSettings.ChangeIfRead"/>, AX-5.3:
    /// its lists are the defaults' and would take the place of the file's). A change that could not be written (that
    /// window's, or the file held, unreadable or read-only) is said once in the window's run (AX-5.9,
    /// <see cref="SettingsNotSaved"/>), and the window goes on with its own value; false then.
    /// </summary>
    protected bool ChangeSettings<T>(Action<T> change) where T : WindowSettings
    {
        // Settings are the user's: in a run through axKit Tools, allowed or not, nothing changes, in the window or the
        // file, and the door says so once (ToolDoor).
        if (ToolDoor.SettingsCheck() is not null)
        {
            return false;
        }

        change((T)Settings);
        if (Settings.ChangeIfRead(SettingsPath, _settingsError, settings => change((T)settings)))
        {
            return true;
        }

        if (!_notSavedSaid && Visible)
        {
            _notSavedSaid = true;
            SettingsNotSaved(SettingsFile.NotWritten);
        }

        return false;
    }

    /// <summary>
    /// <see cref="ChangeSettings{T}"/>, and whether the change stands in the window: false only when the settings door
    /// refused it (a run through axKit Tools, MC-7; the door has said why), so that what the window says follows (else
    /// "Added to Favorites" would be said beside the refusal). A change the file did not take
    /// stands in the window, as ChangeSettings says (AX-5.9). Every change of a window's settings goes through the
    /// action, never into the settings object before it (<c>SettingsChangeTests</c>).
    /// </summary>
    protected bool SettingsChanged<T>(Action<T> change) where T : WindowSettings => ChangeSettings(change) || !ToolDoor.SettingsClosed;

    /// <summary>
    /// A remembered path (a recent list, the last folder or file) kept as <see cref="ChangeSettings{T}"/> keeps a change,
    /// or, in a run through axKit Tools, left out without a word (a recent list is a setting, and the refusal would
    /// otherwise be said right after the user's own yes to an open). The one helper every recent list uses.
    /// </summary>
    protected void KeepRecent<T>(Action<T> change) where T : WindowSettings => KeepRecent(change, namedForTool: false);

    /// <summary>
    /// <see cref="KeepRecent{T}(Action{T})"/>, for a place that may not have been named by the user's own hands
    /// (<paramref name="namedForTool"/>: the place a window a run through axKit Tools started was started on, one such a
    /// start handed over, a folder set inside a run): then nothing is written (<see cref="ToolDoor.KeepsRecent"/>), and
    /// what the user opens himself afterwards is remembered as always. Whether a recent list is added to at all is the
    /// bundle's Keep recent files and folders (AX-5.12): each window's own call reads it
    /// (<see cref="BundleSettings.KeepsRecentLists()"/>) and passes it on, or makes no change of a list while it is off.
    /// </summary>
    protected void KeepRecent<T>(Action<T> change, bool namedForTool) where T : WindowSettings
    {
        // Security rule SR-21: No setting is changed through axKit Tools.
        if (ToolDoor.KeepsRecent(namedForTool))
        {
            ChangeSettings(change);
        }
    }

    /// <summary>
    /// A place the window held, into the bundle's Recently closed list (AX-9.4) as the window closes or takes another,
    /// under <see cref="KeepRecent{T}(Action{T}, bool)"/>'s rule (<see cref="ToolDoor.KeepsRecent"/>): nothing, and no
    /// word, in a run through axKit Tools, nor for a place the user's own hands did not name
    /// (<paramref name="namedForTool"/>, the mark of the place left, read before the new place's is set). The one way to
    /// Recently closed.
    /// </summary>
    protected void KeepClosed(string path, bool namedForTool)
    {
        // Security rule SR-21: No setting is changed through axKit Tools.
        if (ToolDoor.KeepsRecent(namedForTool))
        {
            RecentlyClosed.Remember(AppName, path);
        }
    }

    /// <summary>Whether this window has said that a change of its settings could not be written: once in its run.</summary>
    private bool _notSavedSaid;

    /// <summary>The settings file could not be written (AX-5.9), or a yes the user gave could not be written into the consent file (<see cref="Consent.NotKept"/>, AX-11.5a; the reports' consent too, from <see cref="ReportFlow"/>): a notice, unless the window says it another way (the console windows write a system line).</summary>
    protected internal virtual void SettingsNotSaved(string sentence) =>
        ShowNotice(Notice.Plain("Settings", sentence).ByItself());

    // ---- the ways out to the system (AX-7.2: the only separate windows) ----

    /// <summary>
    /// Whether one of the Windows dialogs (the folder, file and font pickers) is up. Its closing activates the window
    /// before the command that opened it has gone on, so a window that acts on activation (the editors' reload of a
    /// file changed on disk, axFile's read of the folder) waits while this is set (else "Reloaded" would be said in the
    /// middle of Save as).
    /// </summary>
    protected bool DialogShowing { get; private set; }

    /// <summary>
    /// Shows one of the Windows dialogs over this window, the only separate windows an app opens (AX-7.2), with
    /// <see cref="DialogShowing"/> set meanwhile, and puts the focus back where it was when the dialog closes, OK or
    /// cancel alike, one rule for every window. A dialog opened from a notice's button leaves the focus to the notice.
    /// A modal loop (<see cref="InModalLoop{T}"/>): what the command shows after it is no first result of the user's key.
    /// </summary>
    protected DialogResult ShowSystemDialog(CommonDialog dialog)
    {
        var before = FocusedControl();
        DialogShowing = true;
        try
        {
            return InModalLoop(() => dialog.ShowDialog(this));
        }
        finally
        {
            DialogShowing = false;
            if (before is { IsDisposed: false, Visible: true, Enabled: true })
            {
                before.Select();
            }
        }
    }

    /// <summary>The Windows folder picker, titled with <paramref name="description"/> and opened on <paramref name="start"/>: the folder chosen, or null.</summary>
    protected internal string? ChooseFolder(string description, string? start = null)
    {
        using var dialog = new FolderBrowserDialog { Description = description, UseDescriptionForTitle = true, ShowNewFolderButton = true };
        if (start is not null)
        {
            dialog.InitialDirectory = start;
        }

        return ShowSystemDialog(dialog) == DialogResult.OK && dialog.SelectedPath.Length > 0 ? dialog.SelectedPath : null;
    }

    /// <summary>The Windows file picker for a file that is there, titled with <paramref name="title"/>, with <paramref name="filter"/> and opened in <paramref name="start"/>: the file chosen, or null.</summary>
    protected internal string? ChooseFile(string title, string filter, string? start = null)
    {
        using var dialog = new OpenFileDialog { Title = title, Filter = filter, CheckFileExists = true };
        if (start is not null && Directory.Exists(start))
        {
            dialog.InitialDirectory = start;
        }

        return ShowSystemDialog(dialog) == DialogResult.OK && dialog.FileName.Length > 0 ? dialog.FileName : null;
    }

    /// <summary>A page in the default browser; a failure is a notice. Help, About, axKit on GitHub calls it for the repository page.</summary>
    protected internal void OpenUrl(string url)
    {
        // A run through axKit Tools the user was not asked about starts no program; the door says why (ToolDoor). The
        // shell opens a file's path or a file: address as well as a page: in any run through the tools such a one is
        // judged as every path a tool's run opens, and a sensitive app's file is refused, since Windows may give it to
        // that app.
        if (!(Uri.TryCreate(url, UriKind.Absolute, out var page) && page.Scheme is "http" or "https"))
        {
            var file = page is { IsFile: true } ? page.LocalPath : url;
            if (ToolDoor.PathCheck(file) is not null || ToolDoor.SensitiveFileCheck(file) is not null)
            {
                return;
            }
        }

        if (ToolDoor.Check(Door.StartProgram) is not null)
        {
            return;
        }

        try
        {
            // Outside call, program, Windows: opens a web page in the user's default browser through the Windows shell,
            // for the Help menu's links, the release page and links the user presses Enter on; axKit itself fetches
            // nothing.
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
        {
            Fail("The page could not be opened: " + ex.Message);
        }
    }

    /// <summary>
    /// The path in File Explorer: a folder opened, a file selected in its folder; with <paramref name="select"/> a folder
    /// is selected in its parent too (axFile's Show in File Explorer on an entry). A path that is gone is said as
    /// <paramref name="missing"/> and File Explorer is not started (AX-9.10).
    /// </summary>
    protected void OpenInExplorer(string path, bool select = false, string missing = FolderMissing)
    {
        // A run through axKit Tools the user was not asked about starts no program, and no run through the tools opens a
        // place no tool reaches; the door says why (ToolDoor).
        if (ToolDoor.PathCheck(path) is not null || SaidMissing(path, missing) || ToolDoor.Check(Door.StartProgram) is not null)
        {
            return;
        }

        var arguments = !select && Directory.Exists(path) ? $"\"{path}\"" : $"/select,\"{path}\"";
        try
        {
            // Outside call, program, Windows: opens File Explorer on a folder, or with a file selected, for Show in
            // File Explorer; Windows' own program by its full path.
            Process.Start(new ProcessStartInfo(SystemPrograms.Explorer, arguments) { UseShellExecute = false })?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Fail("File Explorer could not be started: " + ex.Message);
        }
    }

    /// <summary>Options → Developer → Open settings file: the app's settings file in a new axJSON window, as any JSON file; written first with the defaults only when there is none.</summary>
    private void OpenSettingsFile()
    {
        // Settings are the user's: their file is never opened through axKit Tools, allowed or not (ToolDoor).
        if (ToolDoor.SettingsCheck() is not null)
        {
            return;
        }

        if (!File.Exists(SettingsPath))
        {
            ChangeSettings<WindowSettings>(_ => { });
        }

        WindowMenu.Start(Dispatch.AxJSON, SettingsPath);
    }

    /// <summary>Help → Diagnostics → Copy diagnostics: the versions, the window's own lines and the end of the log, to the clipboard; a sensitive window's without the log's lines (<see cref="AxKit.Core.Reports.ReportPrivacy.LogLinesOf"/>, MC-4.6).</summary>
    private void CopyDiagnostics()
    {
        // Security rule SR-94: Copy diagnostics replaces the account's name.
        // Meant for a public bug report, so the account's name and paths, e-mail addresses and ids are replaced.
        var text = AxKit.Core.Reports.ReportPrivacy.Diagnostics(
        [
            $"{AppName}, axKit {BundleInfo.Version} on .NET {Environment.Version}, {Environment.OSVersion}",
            .. DiagnosticsLines,
            // AX-11.14: as Windows itself says, in every window.
            $"Left out of pictures of the screen: {(WindowsLeavesOutOfScreenPictures(Handle) ? "yes" : "no")}",
            $"Settings: {SettingsPath}",
            $"Log: {Log.FilePath}",
            string.Empty,
            .. AxKit.Core.Reports.ReportPrivacy.LogLinesOf(Sensitive, [Log.Tail(200)]),
        ]);
        CopyText(text, "Copied diagnostics");
    }

    /// <summary>
    /// The one way a window puts text on the clipboard: <paramref name="said"/> announced when it is there (null says
    /// nothing), and a clipboard another program holds for a moment reported through <see cref="Fail"/> rather than as a
    /// crash; false then.
    /// </summary>
    protected internal bool CopyText(string text, string? said)
    {
        try
        {
            AxClipboard.SetText(text);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException)
        {
            Fail("The clipboard could not be written: " + ex.Message);
            return false;
        }

        if (said is not null)
        {
            Announce(said, true);
        }

        return true;
    }
}

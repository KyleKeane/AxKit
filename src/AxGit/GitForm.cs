using AxGit.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxGit;

/// <summary>
/// axGIT's window (SPEC.md AG-2): a menu bar, one list, one read-only text for the details (a diff, a commit), and a
/// status bar with the branch. The window is a navigator, the bundle's item window (<see cref="ItemForm"/>;
/// docs/axKit/framework.md FW-4.10): the top level, the repository, holds three lists, Changes, Log and Branches,
/// and the window starts inside Changes; its second pane is a text. Space selects files, and staging, unstaging
/// and discarding act on the selected files. Every action is one git command run on a background task (AG-D6); the
/// result is one announcement, or a notice with git's whole answer. The list, its selection, the text pane with its
/// keys, find, the Context menu and a navigator's keys are the item window's; this class holds the repository, its
/// trust, the reads and the commands.
/// </summary>
public sealed partial class GitForm : ItemForm
{
    /// <summary>The three lists of the repository (AG-2.2); their names are the rows' keys at the top level.</summary>
    private enum View
    {
        Changes,
        Log,
        Branches,
    }

    /// <summary>The repository open and what git is run with in it (AG-1.6, <see cref="GitSession"/>): every run goes through it; null with no repository.</summary>
    private GitSession? _session;

    private readonly GitSettings _settings;
    private readonly string? _startPath;
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _recentItem = new("Open &recent repository");
    private readonly ToolStripMenuItem _listMenu = new("&List");
    private readonly ToolStripMenuItem _changeMenu = new("&Change");
    private readonly ToolStripMenuItem _commitMenu = new("C&ommit");
    private readonly ToolStripMenuItem _branchMenu = new("&Branch");

    /// <summary>The menu items that run git, disabled while a command runs and when git is missing (AG-5.4).</summary>
    private readonly List<ToolStripMenuItem> _gitItems = [];

    private string? _root;

    /// <summary>The level shown: one of the three lists, or null at the top, the repository.</summary>
    private View? _level = View.Changes;

    /// <summary>Which of the three lists has been read since it was last made stale by a commit, a switch or a fetch.</summary>
    private readonly bool[] _loaded = new bool[3];

    /// <summary>The row each list was left on, by its key (the file's path, the commit's hash, the branch's name), to come back to.</summary>
    private readonly string?[] _kept = new string?[3];

    private RepositoryStatus _repo = RepositoryStatus.Empty;
    private IReadOnlyList<Commit> _commits = [];
    private IReadOnlyList<Branch> _branches = [];

    private bool _gitMissing;

    public GitForm(string? path, GitSettings settings, string? settingsError)
        : base(AxGitApp.Name, settings, GitSettings.DefaultPath, settingsError)
    {
        _settings = settings;
        _startPath = path;
        SetTitle(null);

        // ---- menus and keys (AG-6.1, AG-6.2): one command list (docs/axKit/app-kit.md AK-2), each key from the tables ----
        // Repository is the thing worked on, in the standard order of a first menu (bundle AX-6): Open and the recent
        // repositories, then the slot the editors have Save in (Refresh here), then the extras, then Exit. The keys act
        // while a menu item is disabled: the command says what stops it.
        var repository = new ToolStripMenuItem("&Session");
        Add(repository, new Command("&Open repository...", AxGitKeys.OpenRepository, OpenRepositoryDialog) { Mark = CommandMark.Open });
        CommandPalette.RefreshedOnOpening(_recentItem, FillRecent);
        FillRecent();
        repository.DropDownItems.Add(_recentItem);
        repository.DropDownItems.Add(new ToolStripSeparator());
        // Refresh and Repository hooks run git, a program: act, asked first for axKit Tools (mcp.md MC-7.0, MC-D7).
        Git(Add(repository, new Command("Re&fresh", AxGitKeys.Refresh, () => Do(() => RefreshAsync(announce: true))) { Mark = CommandMark.Act }));
        repository.DropDownItems.Add(new ToolStripSeparator());
        // AG-1.6d: what the repository has that axGIT never runs, shown, saved, and handed to axTerminal on the user's word.
        Git(Add(repository, new Command("Repository &hooks", AxGitKeys.RepositoryHooks, () => Do(ShowHooksAsync)) { Mark = CommandMark.Act }));
        Git(Add(repository, new Command("Sa&ve repository hooks as text", Keys.None, () => Do(SaveHooksAsync)) { Mark = CommandMark.Act })); // Writes a file: asked first for axKit Tools (mcp.md MC-7).
        Add(repository, new Command("Open in ax&Terminal...", AxGitKeys.OpenInTerminal, OpenHookInTerminal) { Mark = CommandMark.Act });
        repository.DropDownItems.Add(new ToolStripSeparator());
        // Show current repository in ▸ File Explorer, axChatCloud, axTerminal, axFile: the way back to where the user came
        // from (AG-1.4). The base makes the submenu around its first item, so File Explorer is a key of the list and that item.
        var explorer = new Command("File &Explorer", Keys.None, ShowInExplorer) { Mark = CommandMark.Open };
        repository.DropDownItems.Add(CreateShowInMenu("Show current repository &in", Add(explorer), RepositoryOrSay, FolderMissing));
        repository.DropDownItems.Add(new ToolStripSeparator());
        repository.DropDownItems.Add(CreateExitItem());

        // Actions (AX-9.1): what axGIT does to the repository, the same wherever the focus is. Stage and Unstage act
        // on the selected files of Changes, or on the file you are on when none is selected (AG-3.2; Space selects,
        // bundle AX-8.16). Stage all and Unstage all have no key: Ctrl+Shift+A is the bundle's Deselect all, and
        // Ctrl+A then Stage does it.
        var actions = new ToolStripMenuItem();
        var stage = new Command("&Stage", AxGitKeys.Stage, () => Do(() => StageFilesAsync(stage: true))) { Mark = CommandMark.Act };
        var unstage = new Command("&Unstage", AxGitKeys.Unstage, () => Do(() => StageFilesAsync(stage: false))) { Mark = CommandMark.Act };
        Git(Add(actions, stage));
        Git(Add(actions, unstage));
        Git(Add(actions, new Command("Stage &all", Keys.None, () => Do(() => StageAllAsync(stage: true))) { Mark = CommandMark.Act }));
        Git(Add(actions, new Command("U&nstage all", Keys.None, () => Do(() => StageAllAsync(stage: false))) { Mark = CommandMark.Act }));
        Git(Add(actions, new Command("&Commit...", BundleKeys.MainAction, Commit) { Mark = CommandMark.Act }));
        actions.DropDownItems.Add(new ToolStripSeparator());
        Git(Add(actions, new Command("New &branch...", AxGitKeys.NewBranch, NewBranch) { Mark = CommandMark.Act }));
        Git(Add(actions, new Command("&Fetch", AxGitKeys.Fetch, () => Do(() => ToServerAsync(push: false, "Fetch", FetchAsync))) { Mark = CommandMark.Act }));
        Git(Add(actions, new Command("&Pull", AxGitKeys.Pull, () => Do(() => ToServerAsync(push: false, "Pull", PullAsync))) { Mark = CommandMark.Act }));
        Git(Add(actions, new Command("Pus&h", AxGitKeys.Push, () => Do(() => ToServerAsync(push: true, "Push", PushAsync))) { Mark = CommandMark.Act }));
        actions.DropDownItems.Add(new ToolStripSeparator());
        actions.DropDownItems.Add(Item("Select all &files", SelectAllRows, SelectionKeys.SelectAll, CommandMark.Change));
        actions.DropDownItems.Add(Item("&Deselect all", SelectNoRows, SelectionKeys.SelectNone, CommandMark.Change));

        // Navigation (AX-9.1): the three lists, each a jump from anywhere, and the way up to the repository.
        var navigation = new ToolStripMenuItem();
        // On Alt+1, 2 and 3 (bundle AX-8.14; AX-8.18 rule 3).
        Add(navigation, new Command("&Changes", AxGitKeys.ViewChanges, () => Do(() => ShowListAsync(View.Changes))) { Mark = CommandMark.Open });
        Add(navigation, new Command("&Log", AxGitKeys.ViewLog, () => Do(() => ShowListAsync(View.Log))) { Mark = CommandMark.Open });
        Add(navigation, new Command("&Branches", AxGitKeys.ViewBranches, () => Do(() => ShowListAsync(View.Branches))) { Mark = CommandMark.Open });
        navigation.DropDownItems.Add(new ToolStripSeparator());
        navigation.DropDownItems.Add(Item("&Up to the repository", UpLevel, ItemKeys.Up, CommandMark.Open));

        // Context (AX-9.11): what acts on the row you are on, by its kind. Enter, Delete and the selection keys are
        // the navigator's (the item window's commands, registered after these by PlaceControls); the menu items
        // for them here only show the keys, and state how far they reach: Switch to branch and Discard act, and so does
        // Show diff, which runs git, a program (mcp.md MC-D7).
        Git(Placed(_changeMenu, Item("Show &diff", OpenSelected, ItemKeys.Open, CommandMark.Act)));
        Git(Add(_changeMenu, stage));
        Git(Add(_changeMenu, unstage));
        Add(_changeMenu, new Command("&Open file in editor", AxGitKeys.OpenInEditor, OpenInEditor) { Mark = CommandMark.Open });
        Git(Placed(_changeMenu, Item("Disca&rd changes...", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act)));
        _changeMenu.DropDownItems.Add(new ToolStripSeparator());
        _changeMenu.DropDownItems.Add(Item("Se&lect or deselect", SelectRow, SelectionKeys.Select, CommandMark.Change));
        _changeMenu.DropDownItems.Add(Item("Select to &here", SelectToHere, SelectionKeys.SelectTo, CommandMark.Change));
        Git(Placed(_commitMenu, Item("&Show the commit", OpenSelected, ItemKeys.Open, CommandMark.Open)));
        Git(Placed(_branchMenu, Item("&Switch to branch", OpenSelected, ItemKeys.Open, CommandMark.Act)));
        _listMenu.DropDownItems.Add(Item("&Open", OpenSelected, ItemKeys.Open, CommandMark.Open));

        // Options, as the other windows' (AX-6): every setting in the submenu for what it is about.
        var options = new ToolStripMenuItem();
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Git &resources",
            [("&git-scm.com", "https://git-scm.com"), ("&Pro Git, the book", "https://git-scm.com/book/en/v2")]);

        // The list and the details (AG-2.1) are the item window's navigator and its text pane, with their keys:
        // the pane keys, find where the focus is (AG-2.4), the Context menu's keys.
        PlaceMenuBar(_menu, repository, actions, navigation, CreateContextMenu(MenuOf, _listMenu, _changeMenu, _commitMenu, _branchMenu), options, help);
        PlaceControls(_menu);
        Fill(select: null);
    }

    /// <summary>A menu item placed in its menu and given back, for <see cref="Git"/>.</summary>
    private static ToolStripMenuItem Placed(ToolStripMenuItem menu, ToolStripMenuItem item)
    {
        menu.DropDownItems.Add(item);
        return item;
    }

    // ---- what the navigator asks for (the item window, docs/axKit/framework.md FW-4.10) ----

    /// <summary>The second pane is a text: a file's diff, a commit.</summary>
    protected override SecondPane Pane => SecondPane.Text;

    /// <summary>Space selects files in Changes (AX-8.16): Stage, Unstage and Discard act on all the selected.</summary>
    protected override bool HasSelection => true;

    /// <summary>A changed file can be selected. A commit, a branch and a list cannot: nothing here acts on several of them.</summary>
    protected override bool CanSelectRow(ItemRow row) => row.Tag is ChangedFile;

    protected override string RowNoun => "file";

    /// <summary>The level by the repository and the list, not by the status bar's second part.</summary>
    protected override string LevelIdentity() => $"{_root}\n{_level}";

    /// <summary>
    /// A navigator's keys with no use here: nothing is renamed or undone, there is no second kind of new thing,
    /// and a row has nothing to read in full beyond its line. F2, Ctrl+Z, Ctrl+Shift+N and F7 are no commands of
    /// the window. Ctrl+N is New branch, axGIT's own.
    /// </summary>
    protected override IReadOnlyCollection<Keys> KeysWithoutUse => [ItemKeys.Rename, ItemKeys.Undo, ItemKeys.NewList, ItemKeys.ReadAll];

    protected override void NewItem() => NewBranch();

    /// <summary>
    /// The level shown: at the top the three lists, each with its count once it has been read; in a list its rows
    /// as last read from git. Without a repository there are no rows, and the list and the title say so. The
    /// title is "folder" and the repository's full path after the app's name; the status bar's second part is its path.
    /// </summary>
    protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel() =>
        _root is null
            ? ([], "No repository", null, string.Empty)
            : (LevelRows(), LevelName(_root), Opened.At(_root), _root);

    private IReadOnlyList<ItemRow> LevelRows() => _level switch
    {
        View.Changes => [.. _repo.Files.Select(file => new ItemRow(IsList: false, file.Path, file.Path, file.Label, file))],
        View.Log => [.. _commits.Select(commit => new ItemRow(IsList: false, commit.Hash, commit.Subject, commit.Label, commit))],
        View.Branches => [.. _branches.Select(branch => new ItemRow(IsList: false, branch.Name, branch.Name, branch.Label, branch))],
        _ => [TopRow(View.Changes), TopRow(View.Log), TopRow(View.Branches)],
    };

    /// <summary>A list as a row of the top level: "Changes, 3 files" once read, "Changes" before or when stale.</summary>
    private ItemRow TopRow(View view) => new(IsList: true, view.ToString(), view.ToString(), _loaded[(int)view] ? ListName(view) : view.ToString());

    private string LevelName(string root) =>
        _level is not { } view ? $"{PathName.Of(root)}, 3 lists"
        : _loaded[(int)view] ? ListName(view)
        : $"{view}, reading";

    private string ListName(View view) => view switch
    {
        View.Changes => _repo.ListName,
        View.Log => GitLog.ListName(_commits.Count),
        _ => GitBranches.ListName(_branches.Count),
    };

    /// <summary>
    /// Right and Enter on a list of the top level: the list is read through git off the UI thread, then shown and
    /// said once (<see cref="ShowListAsync"/>). The item window's own way in fills at once, so it is turned down
    /// with an empty reason, which says nothing: the app does the going in itself.
    /// </summary>
    protected override string? EntryRefused(ItemRow row)
    {
        if (Enum.TryParse<View>(row.Key, out var view))
        {
            Do(() => ShowListAsync(view));
        }

        return string.Empty;
    }

    /// <summary>Left and Backspace in a list: up to the repository, on the list left; at the top, and without a repository, nothing, the edge sound.</summary>
    protected override string? LeaveList()
    {
        if (_root is null || _level is not { } view)
        {
            return null;
        }

        _kept[(int)view] = SelectedKey();
        _level = null;
        return view.ToString();
    }

    /// <summary>
    /// Enter on a row of a list, the navigator's Open, by its kind (AG-3.3, AG-4.2, AG-5.2): a file's diff or a
    /// commit in the text pane, with the focus moved there; a branch switched to.
    /// </summary>
    protected override void OpenItem(ItemRow row)
    {
        switch (row.Tag)
        {
            case ChangedFile:
                Do(ShowDiffAsync);
                break;
            case AxGit.Core.Commit:
                Do(ShowCommitAsync);
                break;
            default:
                Do(SwitchBranchAsync);
                break;
        }
    }

    /// <summary>
    /// Delete, the navigator's key, by the kind of row (AG-3.4): the changes to a file are discarded after a
    /// question, and with files selected those of all of them after one question; a commit and a branch are not
    /// removed here, and a list of the top level is no thing to discard.
    /// </summary>
    protected override void DeleteRow(ItemRow row)
    {
        switch (row.Tag)
        {
            case ChangedFile:
                Discard();
                return;
            case AxGit.Core.Commit:
                Announce("A commit is not removed here", true);
                return;
            case Branch:
                Announce("A branch is not deleted here", true);
                return;
            default:
                Announce("A list: Right goes into it", true);
                return;
        }
    }

    /// <summary>The menu of the row you are on, whose items Context holds (AG-6.1, AX-9.11).</summary>
    private ToolStripMenuItem? MenuOf(ItemRow row) => row.Tag switch
    {
        ChangedFile => _changeMenu,
        AxGit.Core.Commit => _commitMenu,
        Branch => _branchMenu,
        _ => _listMenu,
    };

    /// <summary>The status bar's first part (AG-2.3): the command running, that git is missing, that no repository is open, or the branch and the counts.</summary>
    protected override string? StatusState =>
        Working is { } work ? work
        : _gitMissing ? "git was not found"
        : _root is null ? "No repository"
        // A repository whose status was never read (its settings hold one axGIT does not know, AG-1.6b; or git failed): no counts that were not read.
        : !_loaded[(int)View.Changes] ? "Status not read"
        : _repo.StatusText;

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    /// <summary>
    /// What an act command run through axKit Tools would act on (docs/axKit/mcp.md MC-7.3): the file, commit or branch you are
    /// on, and the selected files with it while there are any, so that the target changes when the selection does;
    /// with none in hand (an empty list, the top level) the item window's.
    /// </summary>
    protected override AxKit.Core.Mcp.RunTarget McpTarget()
    {
        var text = SelectedRow()?.Tag switch
        {
            ChangedFile file => file.Path,
            AxGit.Core.Commit commit => $"the commit {commit.Subject}, {commit.Hash}",
            Branch branch => $"the branch {branch.Name}",
            _ => string.Empty,
        };
        return text.Length == 0 ? base.McpTarget()
            : Selection.Count == 0 ? AxKit.Core.Mcp.RunTarget.Of(text)
            : new AxKit.Core.Mcp.RunTarget($"{text}, and {Selection.Count} selected", text + "\n" + string.Join("\n", Selection.Keys.Order(StringComparer.OrdinalIgnoreCase))) { Names = SelectedNames() };
    }

    /// <summary>Ctrl+S, the bundle's save key: nothing to save in a git window, and the keys that do something said (AG-6.2).</summary>
    protected override void SaveCommand() => Refuse($"Nothing to save here. {BundleKeys.Text(AxGitKeys.Stage).TrimEnd('.')} stages, {BundleKeys.Text(BundleKeys.MainAction)} commits");

    protected override string UpdateRestartText => $"closes {AxGitApp.Name}, installs it and starts it again on the same repository";

    protected override IEnumerable<string> DiagnosticsLines => [$"Repository: {_root ?? "(none)"}"];

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Do(() => StartAsync(_startPath));
    }

    /// <summary>The repository, for Recently closed (AX-9.4).</summary>
    protected override string? PathInHand => _root;

    // ---- the repository (AG-1.2) ----

    private async Task StartAsync(string? path)
    {
        // Bundle AX-11.5: Git runs nothing before the user's consent; Connect opens the repository.
        if (!HasConsent(ConsentTarget.Git, () => Do(() => StartAsync(path)), () =>
            {
                if (_root is null)
                {
                    SetNoRepository();
                }

                Refuse($"Not connected to Git. {BundleKeys.Text(AxGitKeys.OpenRepository)} opens a repository");
            }))
        {
            return;
        }

        var target = path;
        if (target is null)
        {
            // AX-9.5a: the remembered repositories are looked at only on a drive of this computer; when the last one
            // is on the network that is said, and Open recent repository opens it.
            target = _settings.RecentRepositories.FirstOrDefault(recent => LocalPaths.AtStart(recent, Directory.Exists, out _) is not null); // Not a path of the repository's: the user's own list of folders, on this computer only (AX-9.5a).
            LocalPaths.AtStart(_settings.RecentRepositories.FirstOrDefault(), Directory.Exists, out var notOpened); // Not a path of the repository's: the user's own list of folders, on this computer only (AX-9.5a).
            SayAtStart(notOpened);
        }

        if (target is null)
        {
            SetNoRepository();
            return;
        }

        // A path given (the command line, Open recent repository) is the user's own ask: looked at off the window's thread (AX-9.5a).
        if (!await Task.Run(() => Directory.Exists(target))) // Not a path of the repository's: the folder the user chose, before any repository is read.
        {
            // A recent repository on a share that is gone, listed without the check (AX-9.5): said, the open one kept.
            Fail($"{target} no longer exists.");
            return;
        }

        // AG-1.6: the repository that holds the folder is found by axKit's own code, off the window's thread, from
        // the .git entries' own attributes alone: no git runs in a folder before the user's answer.
        var root = await Task.Run(() => GitSession.RootOf(target));
        if (IsDisposed)
        {
            return;
        }

        if (root is null)
        {
            // AG-1.2: the notice names the folder; a repository already open stays.
            if (_root is null)
            {
                SetNoRepository();
            }

            ShowNotice(Notice.Plain("Not a git repository", $"{target} is not inside a git repository. Session, Open repository ({BundleKeys.Text(AxGitKeys.OpenRepository)}) takes another folder.").ByItself());
            return;
        }

        await OpenRepositoryAsync(root);
    }

    /// <summary>
    /// AG-1.6 (the maintainer's decision of 2026-11-30): a repository the user has not said to run git in is asked
    /// about once, before any git runs in it (<see cref="AskToRun"/>); one whose answer was kept, by its path and the
    /// identity of its .git, as an agreement in the consent file (<see cref="GitTrust.Trusts"/>, bundle AX-11.5a), opens
    /// at once. The identity and the agreement are read off the window's thread, at every opening: the repository may
    /// lie on a share (rule 3), and an answer is never kept by the window. One on another computer is not opened and
    /// nothing is asked (<see cref="GitSession.OnAnotherComputer"/>).
    /// </summary>
    private async Task OpenRepositoryAsync(string root)
    {
        var (identity, away, trusted) = await Task.Run(() =>
        {
            var identity = GitSession.IdentityOf(root);
            return (identity, GitSession.OnAnotherComputer(root), GitTrust.Trusts(AppPaths.ConsentFile, root, identity));
        });
        if (IsDisposed)
        {
            return;
        }

        if (away || identity is { Remote: true })
        {
            NotOpened($"{root}\n{GitTrust.OnAnotherComputer}", "it lies on another computer");
            return;
        }

        if (trusted)
        {
            await OpenAnsweredAsync(root, identity);
            return;
        }

        AskToRun(root, identity);
    }

    /// <summary>
    /// The question of AG-1.6, its words from the one table (<see cref="GitTrust.QuestionTitle"/>,
    /// <see cref="GitTrust.QuestionText"/>) after the folder: Trust, the answer the list starts on, opens
    /// the repository; Cancel opens nothing, and no git has run in it either way until then.
    /// </summary>
    private void AskToRun(string root, FolderIdentity? identity)
    {
        Log.Info("A repository not answered for yet: asked before git runs in it");
        ShowNotice(new Notice(GitTrust.QuestionTitle, $"{root}\n{GitTrust.QuestionText}",
        [
            new OverlayChoice("&Trust", () => Do(() => TrustAsync(root, identity)), IsDefault: true),
            new OverlayChoice("&Cancel", () => Announce("Not opened", true), IsCancel: true),
        ]).ByItself());
    }

    /// <summary>
    /// Trust: the answer kept in the consent file where the .git's identity lasts (a share, a FAT drive: asked again at
    /// the next opening), then the repository opened. An answer the file did not take is said (<see cref="Consent.NotKept"/>)
    /// and counts for this opening alone.
    /// </summary>
    private async Task TrustAsync(string root, FolderIdentity? identity)
    {
        var keptOrNotKeepable = identity is not { Lasting: true } || await Task.Run(() => GitTrust.Keep(AppPaths.ConsentFile, root, identity, BundleInfo.Version, DateTime.Now));
        if (IsDisposed)
        {
            return;
        }

        if (!keptOrNotKeepable)
        {
            SettingsNotSaved(Consent.NotKept);
        }

        Announce("Trusted", true);
        await OpenAnsweredAsync(root, identity);
    }

    /// <summary>
    /// The repository answered for: git asked, as the first git that runs in it, what it reads and which git folder
    /// it opens (<see cref="GitSession.OpenAsync"/>); then it becomes the window's and its lists are read. When git does
    /// not open it, git's own words say why, and nothing more runs in it.
    /// </summary>
    private async Task OpenAnsweredAsync(string root, FolderIdentity? identity)
    {
        if (!BeginWork("Working: opening…"))
        {
            return;
        }

        SetGitItems(false);
        UpdateStatusBar();
        var session = new GitSession(root);
        GitResult? opened = null;
        GitNotStartedException? notStarted = null;
        try
        {
            opened = await session.OpenAsync();
        }
        catch (GitNotFoundException)
        {
            // Said below, once the work is over.
        }
        catch (GitNotStartedException ex)
        {
            notStarted = ex;
        }
        finally
        {
            EndWork();
            if (!IsDisposed)
            {
                SetGitItems(true);
                UpdateStatusBar();
            }
        }

        if (IsDisposed)
        {
            return;
        }

        if (notStarted is not null)
        {
            // AG-1.5c: git is there and did not start, so the repository is not opened and git is not called missing.
            // A start axKit's own door refused is said by the run through axKit Tools itself.
            if (notStarted.ByAxKitTools)
            {
                Log.Info("A repository was not opened: git's start was refused in a run through axKit Tools");
            }
            else
            {
                NotOpened($"{root}\n{NotStartedWords(notStarted)}", "git did not start");
            }

            return;
        }

        if (opened is null)
        {
            GitMissing();
            return;
        }

        if (!session.Opened)
        {
            // The session's own refusal (on another computer, a git older than 2.44) in its words; else git's.
            if (opened.NotRun)
            {
                NotOpened($"{root}\n{opened.Error}", "the session refused it");
            }
            else
            {
                NotOpened($"git does not open {root}. Git said: {opened.FirstLine}", "git did not open it");
            }

            return;
        }

        // AG-1.6b: git opened it, but its settings hold one axGIT does not know. The window holds it, so that
        // Repository hooks shows them and Show current repository in axTerminal takes it there, and reads nothing:
        // every command says the same words until those settings are gone.
        if (opened.NotRun)
        {
            await BecomeAsync(root, session, read: false);
            Log.Info("A repository was not opened: its settings hold one axGIT does not know");
            ShowNotice(Notice.Plain("Repository not opened", opened.Error).ByItself());
            return;
        }

        await BecomeAsync(root, session);
    }

    /// <summary>"Repository not opened" with <paramref name="text"/>, the repository open before kept; <paramref name="why"/> for the log, without the path.</summary>
    private void NotOpened(string text, string why)
    {
        if (_root is null)
        {
            SetNoRepository();
        }

        Log.Info("A repository was not opened: " + why);
        ShowNotice(Notice.Plain("Repository not opened", text).ByItself());
    }

    /// <summary>The repository the window's, with the session git opened it in, and its lists read unless <paramref name="read"/> is false (a repository whose settings axGIT does not know).</summary>
    private async Task BecomeAsync(string root, GitSession session, bool read = true)
    {
        _session = session;
        _root = root;
        _hooks = null;
        _said.Clear();
        Array.Clear(_loaded);
        Array.Clear(_kept);
        _level = View.Changes;
        _repo = RepositoryStatus.Empty;
        _commits = [];
        _branches = [];
        // Another repository: nothing selected, and the text of the one before gone.
        Selection.Clear();
        TextPane.Clear();
        TextPane.AccessibleName = "Details";
        SetTitle(Opened.At(root));
        // Open recent's list, in the window and the file alike; nothing, and no word, in a run through axKit Tools
        // (KeepRecent).
        KeepRecent<GitSettings>(settings => settings.RememberRepository(root));
        Log.Info($"Opened {root}");
        if (read)
        {
            await RefreshAsync(announce: false);
        }
        else
        {
            // The repository's level, its three lists without counts: none was read, and going into one says why.
            _level = null;
            Fill(select: null);
            UpdateStatusBar();
        }
    }

    private void SetNoRepository()
    {
        _root = null;
        _session = null;
        _hooks = null;
        _repo = RepositoryStatus.Empty;
        _level = View.Changes;
        Array.Clear(_loaded);
        Fill(select: null);
    }

    /// <summary>Repository → Open repository… (Ctrl+O): the bundle's folder picker, one of the system's own windows; any folder inside a repository will do.</summary>
    private void OpenRepositoryDialog()
    {
        var chosen = ChooseFolder("Choose a folder inside the repository", _root);
        if (chosen is not null)
        {
            Do(() => StartAsync(chosen));
        }
    }

    /// <summary>Repository → Open recent repository (AG-6.1): the last ten, those that still exist, "1. name (path)" (AX-9.5).</summary>
    private void FillRecent() =>
        RecentMenu.FillFolders(_recentItem, _settings.RecentRepositories, "&No recent repositories", CommandMark.Open, target => Do(() => StartAsync(target)));

    /// <summary>Repository → Show current repository in → File Explorer (no key): the folder opened in File Explorer, one of the system's own windows.</summary>
    private void ShowInExplorer()
    {
        if (_root is null)
        {
            Refuse("No repository");
            return;
        }

        OpenInExplorer(_root);
    }

    /// <summary>Repository → Show current repository in → axChatCloud, axTerminal, axFile (AG-1.4): a new window of that app on the repository's folder.</summary>
    private string? RepositoryOrSay()
    {
        if (_root is null)
        {
            Refuse("No repository");
        }

        return _root;
    }

    /// <summary>Changes → Open file in editor (Ctrl+E): the selected file in axJSON for .json, axDown otherwise (AG-1.4).</summary>
    private void OpenInEditor()
    {
        if (_root is null)
        {
            Refuse("No repository");
            return;
        }

        if (CurrentFile() is not { } file)
        {
            Refuse("No file selected");
            return;
        }

        var path = Path.Combine(_root, file.Path.Replace('/', Path.DirectorySeparatorChar));
        WindowMenu.Start(Dispatch.EditorOf(path), path);
    }
}

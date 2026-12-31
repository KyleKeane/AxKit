using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// Every notice holds its answering keys unless the user's own command opened it (docs/axKit/SPEC.md AX-6.4), as the
/// question area's <c>hold:</c> does (<see cref="ControlAreaHoldTests"/>). Were a notice to hold only when its maker
/// remembered <see cref="Notice.ByItself"/>, a doubled Enter would confirm unheard each one whose maker forgot it: the
/// confirmation a command run through axKit Tools opens (axCalc's Clear history, axClipboard's clear, axProcess's End process,
/// axMCP's Remove, Restart now), the report an AI assistant drafted, a job's notices. Here, on the panel with the key
/// messages Windows sends, and on the sources: the table of every caller of <see cref="Notice.ByUser"/>.
/// </summary>
[Trait("Holds", "answers")]
public sealed partial class NoticeHoldTests : IDisposable
{
    /// <summary>A clock the test moves.</summary>
    private long _now = 100_000;

    /// <summary>How often a held press was heard.</summary>
    private int _heard;

    /// <summary>The texts of the buttons that ran, in order.</summary>
    private readonly List<string> _chosen = [];

    private readonly Form _window = new() { TopLevel = false };
    private readonly OverlayPanel _panel;

    public NoticeHoldTests()
    {
        _panel = new OverlayPanel(() => _now, () => _heard++);
        _panel.Chosen += choice => _chosen.Add(choice.Text);
        _window.Controls.Add(_panel);
    }

    public void Dispose() => _window.Dispose();

    /// <summary>The notice in the panel as the window base shows it.</summary>
    private void Show(Notice notice)
    {
        _panel.Populate(notice);
        _panel.Visible = true;
        _window.Visible = true;
        _window.AcceptButton = _panel.DefaultButton;
        _window.CancelButton = _panel.CancelButton;
        Assert.NotEqual(0, _panel.Body.Handle);
    }

    /// <summary>axCalc's question as its command makes it: nothing said about who opened it.</summary>
    private static Notice ClearHistory() => Notice.Ask("Clear the history?", "The 3 entries cannot be brought back.", "C&lear", () => { });

    /// <summary>
    /// What a maker says for a question whose default acts, so that <see cref="Notice.ByUser"/> marks it (as it would
    /// for every notice the user opens, should the maintainer answer so): the tests of the let-go hold use it.
    /// </summary>
    private const string Marked = "a test of the hold of a notice the user opened";

    /// <summary>
    /// A notice whose maker says nothing about who opened it holds, whoever opened it, and the held press is heard;
    /// otherwise Enter right after it came would clear the history.
    /// </summary>
    [Fact]
    public void A_notice_holds_its_keys_unless_its_maker_says_the_user_opened_it()
    {
        Show(ClearHistory());
        Assert.True(KeyMessages.Press(_panel.Body, Keys.Enter));
        Assert.Empty(_chosen);
        Assert.Equal(1, _heard);
        _now += KeyHold.DefaultMs;
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Equal(["C&lear"], _chosen);

        // ByItself holds as well, and the chime is all it adds.
        _chosen.Clear();
        Show(ClearHistory().ByItself());
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Empty(_chosen);

        // The first result of the user's own command takes its keys at once.
        _now += 60_000;
        Show(Notice.Plain("Variables", "x = 1").ByUser());
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Equal(["&Close"], _chosen);
        Assert.Equal(2, _heard);
    }

    /// <summary>
    /// The window base's rule (<see cref="Notice.AsShown"/>, which <c>AxKitForm.ShowNotice</c> asks first): a notice
    /// made <see cref="Notice.ByUser"/> holds after all where it cannot be the user's own command's first result:
    /// shown by a notice's button or after one closed, inside a command clicked through axKit Tools, or after a Windows
    /// dialog the command ran (<see cref="ModalLoopTests"/>).
    /// </summary>
    [Fact]
    public void A_notice_made_by_the_user_holds_after_an_answer_and_inside_a_run_through_axKit_Tools()
    {
        var mine = Notice.Plain("Keyboard shortcuts", "F1: the palette.").ByUser();
        Assert.True(Notice.AsShown(mine, followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true).OpenedByUser);
        Assert.False(Notice.AsShown(mine, followsAnswer: true, forToolCaller: false, afterModalLoop: false, userMoment: true).OpenedByUser);
        Assert.False(Notice.AsShown(mine, followsAnswer: false, forToolCaller: true, afterModalLoop: false, userMoment: true).OpenedByUser);
        Assert.False(Notice.AsShown(mine, followsAnswer: false, forToolCaller: false, afterModalLoop: true, userMoment: true).OpenedByUser);
        // Nothing makes a notice the user's that was not made so.
        Assert.False(Notice.AsShown(ClearHistory(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true).OpenedByUser);
        // The last word of its maker counts, and only ByUser makes it the user's.
        Assert.False(mine.ByItself().OpenedByUser);
        Assert.False(ClearHistory().ByUser(defaultLosesNothing: Marked).ByItself().OpenedByUser);

        var held = Notice.AsShown(mine, followsAnswer: false, forToolCaller: true, afterModalLoop: false, userMoment: true);
        Show(held);
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Empty(_chosen);
        Assert.Equal(1, _heard);

        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Notices.cs")).ReplaceLineEndings("\n");
        var show = window[window.IndexOf("protected internal void ShowNotice(Notice notice)", StringComparison.Ordinal)..];
        var first = show.IndexOf("notice = Notice.AsShown(notice, followsAnswer: _answeringNotice || _chaining, forToolCaller: ClickedForToolCaller, afterModalLoop: _userKey.LoopEnded, userMoment: UserMoment);", StringComparison.Ordinal);
        var populate = show.IndexOf("Overlay.Populate(notice);", StringComparison.Ordinal);
        Assert.True(first > 0 && populate > first, "ShowNotice asks Notice.AsShown before anything else uses the notice");
        Assert.Contains("_answeringNotice = true;", window, StringComparison.Ordinal);
    }

    /// <summary>
    /// A notice made <see cref="Notice.ByUser"/> that is shown while no key, menu pick or palette run of the user's is
    /// being handled (a flow reaches it after an await, a post, a timer, the end of an install) came by itself, whatever
    /// its maker said (docs/axKit/SPEC.md AX-6.4): it holds for the full moment, with the chime, as a notice made
    /// <see cref="Notice.ByItself"/>, even with no key down, so that a mark in the wrong place never takes the hold away.
    /// </summary>
    [Fact]
    public void A_notice_made_by_the_user_shown_outside_a_command_of_theirs_holds_for_the_full_moment()
    {
        var mine = ClearHistory().ByUser(defaultLosesNothing: Marked);
        var late = Notice.AsShown(mine, followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: false);
        Assert.False(late.OpenedByUser);
        Assert.True(late.Unprompted);
        // Inside the user's own command it stays the user's, and comes without the chime.
        var inMoment = Notice.AsShown(mine, followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true);
        Assert.True(inMoment.OpenedByUser);
        Assert.False(inMoment.Unprompted);

        // No key is down (the panel's keyboard here has none): a notice the user opened would answer at once; this one
        // holds Enter and Escape, each heard, until the moment has run out to the last millisecond.
        Show(late);
        KeyMessages.Press(_panel.Body, Keys.Enter);
        _now += KeyHold.DefaultMs - 1;
        KeyMessages.Press(_panel.Body, Keys.Escape);
        Assert.Empty(_chosen);
        Assert.Equal(2, _heard);
        _now += 1;
        KeyMessages.Press(_panel.Body, Keys.Enter);
        Assert.Equal(["C&lear"], _chosen);
    }

    /// <summary>
    /// A notice the user opened (the maintainer's decision of 2026-12-02, docs/axKit/SPEC.md AX-6.4): whichever key or
    /// menu item opened it, it takes Enter, Escape and Space as soon as the keys down as it was shown have been let go,
    /// with no timed wait. While the key or chord that opened it is still down (a menu item's Enter,
    /// Ctrl+Shift+Delete), its repeats answer nothing and say nothing, and another answering key is held and heard; the
    /// key up of the last of them ends it, and so does a fresh press of it (the key up went elsewhere). Were it held
    /// by time instead, a menu's Enter pressed twice would wait a second for nothing; were it not held at all, the
    /// menu's Enter held a moment too long would answer it unheard.
    /// </summary>
    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Space)]
    [InlineData(Keys.Control | Keys.Shift | Keys.Delete)]
    [InlineData(Keys.F1)]
    public void A_notice_the_user_opened_takes_its_keys_once_the_keys_are_let_go(Keys opener)
    {
        var mine = ClearHistory().ByUser(defaultLosesNothing: Marked);
        // The maker's word stands whatever key or menu item opened it, inside the user's command.
        Assert.True(Notice.AsShown(mine, followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: true).OpenedByUser);

        var down = OpenerKeys(opener);
        var (window, panel) = KeyboardPanel(down);
        using var owner = window;
        void ShowMine() => ShowIn(window, panel, mine);

        ShowMine();
        // The key that opened it, held: its repeats answer nothing and are not heard, a minute later as well.
        KeyMessages.Press(panel.Body, Keys.Enter, repeat: true);
        _now += 60_000;
        KeyMessages.Press(panel.Body, Keys.Enter, repeat: true);
        Assert.Empty(_chosen);
        Assert.Equal(0, _heard);

        // Shown again: another answering key while the opening keys are down is held and heard, Escape as Enter.
        ShowMine();
        var other = (opener & Keys.KeyCode) == Keys.Escape ? Keys.Enter : Keys.Escape;
        Assert.True(KeyMessages.Press(panel.Body, other));
        Assert.Empty(_chosen);
        Assert.Equal(1, _heard);

        // Every key let go, the last key up seen: Enter answers at once.
        down.Clear();
        KeyMessages.Release(panel.Body, opener & Keys.KeyCode);
        KeyMessages.Press(panel.Body, Keys.Enter);
        Assert.Equal(["C&lear"], _chosen);

        // Shown again with the keys down, and let go while the key up went to no control of the notice: the fresh
        // press answers.
        _chosen.Clear();
        down.UnionWith(OpenerKeys(opener));
        ShowMine();
        down.Clear();
        KeyMessages.Press(panel.Body, Keys.Escape);
        Assert.Equal(["&Cancel"], _chosen);
        Assert.Equal(1, _heard);
    }

    /// <summary>
    /// The hold until the keys are let go waits only for the keys that were down as the notice was shown, and never
    /// longer than a timed hold (docs/axKit/SPEC.md AX-6.4): a key whose up went to another window (Alt+Tab, a hotkey)
    /// stays down in the thread's reading of the keyboard, and would otherwise lock the notice, Escape included. A key
    /// pressed after the notice opened is not waited for; a repeat never answers, however late.
    /// </summary>
    [Fact]
    public void The_hold_until_the_keys_are_let_go_waits_for_the_opening_keys_and_a_moment_at_most()
    {
        var mine = ClearHistory().ByUser(defaultLosesNothing: Marked);
        var down = new HashSet<Keys> { Keys.Enter };
        var (window, panel) = KeyboardPanel(down);
        using var owner = window;

        // Enter opened it and its key up went elsewhere: it stays down in the keyboard. Escape is held and heard until
        // the moment a timed hold lasts has run out; then Escape closes the notice.
        ShowIn(window, panel, mine);
        KeyMessages.Press(panel.Body, Keys.Escape);
        _now += KeyHold.DefaultMs - 1;
        KeyMessages.Press(panel.Body, Keys.Escape);
        Assert.Empty(_chosen);
        Assert.Equal(2, _heard);
        _now += 1;
        // A repeat of the key that opened it answers nothing even now.
        KeyMessages.Press(panel.Body, Keys.Enter, repeat: true);
        Assert.Empty(_chosen);
        KeyMessages.Press(panel.Body, Keys.Escape);
        Assert.Equal(["&Cancel"], _chosen);

        // A key that went down after the notice opened (Shift, still held) is not waited for: Enter let go, the next
        // Escape answers.
        _chosen.Clear();
        _heard = 0;
        ShowIn(window, panel, mine);
        down.Add(Keys.ShiftKey);
        down.Remove(Keys.Enter);
        KeyMessages.Release(panel.Body, Keys.Enter);
        KeyMessages.Press(panel.Body, Keys.Escape);
        Assert.Equal(["&Cancel"], _chosen);
        Assert.Equal(0, _heard);

        // A chord let go one key at a time: held while any of its keys is down.
        _chosen.Clear();
        down.Clear();
        down.UnionWith(OpenerKeys(Keys.Control | Keys.Shift | Keys.Delete));
        ShowIn(window, panel, mine);
        down.Remove(Keys.Delete);
        KeyMessages.Release(panel.Body, Keys.Delete);
        down.Remove(Keys.ShiftKey);
        KeyMessages.Release(panel.Body, Keys.ShiftKey);
        KeyMessages.Press(panel.Body, Keys.Escape);
        Assert.Empty(_chosen);
        Assert.Equal(1, _heard);
        down.Remove(Keys.ControlKey);
        KeyMessages.Release(panel.Body, Keys.ControlKey);
        KeyMessages.Press(panel.Body, Keys.Escape);
        Assert.Equal(["&Cancel"], _chosen);
    }

    /// <summary>The keys down while <paramref name="opener"/> is held: its key and its modifiers' keys.</summary>
    private static HashSet<Keys> OpenerKeys(Keys opener)
    {
        var down = new HashSet<Keys> { opener & Keys.KeyCode };
        if ((opener & Keys.Control) != 0)
        {
            down.Add(Keys.ControlKey);
        }

        if ((opener & Keys.Shift) != 0)
        {
            down.Add(Keys.ShiftKey);
        }

        return down;
    }

    /// <summary>A panel of its own whose keyboard is <paramref name="down"/>, in a window of its own, with the test's clock, count and choices.</summary>
    private (Form Window, OverlayPanel Panel) KeyboardPanel(HashSet<Keys> down)
    {
        var window = new Form { TopLevel = false };
        var panel = new OverlayPanel(() => _now, () => _heard++, () => [.. down]);
        panel.Chosen += choice => _chosen.Add(choice.Text);
        window.Controls.Add(panel);
        return (window, panel);
    }

    /// <summary><paramref name="notice"/> in <paramref name="panel"/> as the window base shows it.</summary>
    private static void ShowIn(Form window, OverlayPanel panel, Notice notice)
    {
        panel.Populate(notice);
        panel.Visible = true;
        window.Visible = true;
        window.AcceptButton = panel.DefaultButton;
        window.CancelButton = panel.CancelButton;
        Assert.NotEqual(0, panel.Body.Handle);
    }

    /// <summary>
    /// A progress notice (a download with its Cancel) that another notice takes the place of is kept, so that the
    /// window base shows it again when that one is answered, with its bar where the work stands (docs/axKit/SPEC.md
    /// AX-6.4, the maintainer's answer of 2026-12-14). Only one on view is covered; a progress notice shown forgets it;
    /// a new progress notice starts its bar afresh. The window base takes it as the chain would end, and asks the
    /// notice's <see cref="Notice.StillWanted"/> first; every progress notice of the sources gives one, or it would
    /// come back after its work ended.
    /// </summary>
    [Fact]
    public void A_progress_notice_covered_by_another_comes_back_where_it_stood()
    {
        var download = new Notice("Updating to axKit 9.9.9", "The new version is downloaded.",
            [new OverlayChoice("&Cancel", IsDefault: true, IsCancel: true, StaysOpen: true)]) { Progress = true };
        Show(download);
        _panel.SetProgress(45);
        Show(Notice.Plain("Failed", "The disk is full.").ByItself());
        Assert.Same(download, _panel.Covered);
        Assert.Equal(45, _panel.Percent);
        // A second notice over the first keeps the progress notice it covered.
        Show(Notice.Plain("Keyboard shortcuts", "F1.").ByUser());
        Assert.Same(download, _panel.Covered);

        Assert.Same(download, _panel.TakeCovered());
        Assert.Null(_panel.Covered);
        Show(download);
        Assert.Equal(45, _panel.Percent);
        Assert.Equal("45 percent", OverlayPanel.StandsWords(_panel.Percent));

        // The progress notice shown again forgets it; a new one starts as a marquee.
        Show(Notice.Plain("Failed", "The disk is full."));
        Show(download);
        Assert.Null(_panel.Covered);
        Show(download with { Title = "Installing Git" });
        Assert.Equal(-1, _panel.Percent);

        // Not on view, nothing is covered: a progress notice whose chain had ended.
        _panel.Visible = false;
        _panel.Populate(Notice.Plain("Failed", "The disk is full."));
        Assert.Null(_panel.Covered);

        var root = SourceTexts.RepositoryRoot();
        var notices = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Notices.cs")).ReplaceLineEndings("\n");
        var close = notices[notices.IndexOf("protected internal void CloseNotice(Action? then)", StringComparison.Ordinal)..];
        var back = close.IndexOf("if (Overlay.TakeCovered() is { } covered && covered.StillWanted?.Invoke() != false)", StringComparison.Ordinal);
        var ended = close.IndexOf("OnNoticeClosed();", StringComparison.Ordinal);
        Assert.True(back > 0 && ended > back, "CloseNotice shows a covered progress notice again before the chain ends");
        var lacking = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(file =>
            {
                var lines = File.ReadAllLines(file);
                return Enumerable.Range(0, lines.Length)
                    .Where(i => lines[i].Trim() == "Progress = true,"
                        && !lines.Skip(i + 1).TakeWhile(line => !line.TrimStart().StartsWith('}')).Any(line => line.TrimStart().StartsWith("StillWanted = ", StringComparison.Ordinal)))
                    .Select(i => $"{Path.GetRelativePath(root, file)}:{i + 1}");
            })
            .ToList();
        Assert.True(lacking.Count == 0, "A progress notice without StillWanted comes back after its work ended: " + string.Join(", ", lacking));
    }

    /// <summary>
    /// A notice that comes by itself in place of a question the user has not answered runs that question's cancel
    /// first, as Escape would, and its text begins with the title it replaced. Not for a question the user's own key, a
    /// button or the action after one replaces, not for a notice the user opened, and not for one that only informs or
    /// shows progress, which its flow replaces with its result.
    /// </summary>
    [Fact]
    public void A_notice_that_comes_by_itself_over_an_unanswered_question_cancels_it_and_says_so()
    {
        var question = ClearHistory();
        Assert.True(Notice.ReplacesUnanswered(question, byItself: true));
        Assert.False(Notice.ReplacesUnanswered(question, byItself: false));
        Assert.False(Notice.ReplacesUnanswered(question.ByUser(defaultLosesNothing: Marked), byItself: true));
        // A question whose default acts stays held after ByUser (AX-6.4), and is replaced as one that came by itself.
        Assert.True(Notice.ReplacesUnanswered(question.ByUser(), byItself: true));
        Assert.False(Notice.ReplacesUnanswered(Notice.Plain("Installing Git", "This takes a minute.") with { Progress = true }, byItself: true));
        Assert.False(Notice.ReplacesUnanswered(new Notice("Downloading", "40%", [new OverlayChoice("&Cancel", IsDefault: true, IsCancel: true, StaysOpen: true)]), byItself: true));
        Assert.False(Notice.ReplacesUnanswered(null, byItself: true));

        var error = Notice.Plain("Failed", "The disk is full.").ByItself().Replacing(question);
        Assert.Equal("Replaces: Clear the history?\r\nThe disk is full.", error.Text);
        Assert.Equal("Replaces: Update.\r\nx", Notice.Plain("t", "x").Replacing(Notice.Plain("Update", string.Empty)).Text);

        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Notices.cs")).ReplaceLineEndings("\n");
        var show = window[window.IndexOf("protected internal void ShowNotice(Notice notice)", StringComparison.Ordinal)..];
        var asked = show.IndexOf("Notice.ReplacesUnanswered(shown, byItself: !_answeringNotice && !_chaining && _userKey.Current is null)", StringComparison.Ordinal);
        var cancelled = show.IndexOf("notice = Notice.InPlaceOf(shown, notice, byItself: true);", StringComparison.Ordinal);
        var populate = show.IndexOf("Overlay.Populate(notice);", StringComparison.Ordinal);
        Assert.True(asked > 0 && cancelled > asked && populate > cancelled, "ShowNotice cancels an unanswered question it replaces before the new notice is shown");
    }

    /// <summary>
    /// Every held question with a cancel and a second choice is cancelled when a notice comes by itself in its place,
    /// whatever its default: the request of a run through axKit Tools, whose default is its No, included. Run, as the window base runs
    /// it (<see cref="Notice.InPlaceOf"/>): what waits on the question hears its no at once, and nothing is run.
    /// </summary>
    [Fact]
    public async Task A_notice_by_itself_over_a_request_through_axKit_Tools_ends_its_wait_at_once()
    {
        var answer = new TaskCompletionSource<bool>();
        var request = new Notice("axWorkflow asks to run Next permission mode", "x",
        [
            new OverlayChoice(AxKit.Core.Mcp.McpRun.YesButton, () => answer.TrySetResult(true), StaysOpen: true),
            new OverlayChoice(AxKit.Core.Mcp.McpRun.NoButton, () => answer.TrySetResult(false), IsDefault: true, IsCancel: true),
        ]).ByItself();
        var failure = Notice.Plain("Failed", "The disk is full.").ByItself();
        Assert.True(Notice.ReplacesUnanswered(request, byItself: true));
        var shown = Notice.InPlaceOf(request, failure, byItself: true);
        Assert.True(answer.Task.IsCompletedSuccessfully);
        Assert.False(await answer.Task);
        Assert.StartsWith("Replaces: axWorkflow asks to run Next permission mode.", shown.Text, StringComparison.Ordinal);

        // Not a notice with one choice, not one the user's key replaces, and nothing is run then.
        var close = Notice.Plain("Keyboard shortcuts", "F1.");
        Assert.Same(failure, Notice.InPlaceOf(close, failure, byItself: true));
        var untouched = new TaskCompletionSource<bool>();
        var again = new Notice("Run it?", "x", [new OverlayChoice("&Yes"), new OverlayChoice("&No", () => untouched.TrySetResult(false), IsDefault: true, IsCancel: true)]);
        Assert.Same(failure, Notice.InPlaceOf(again, failure, byItself: false));
        Assert.False(untouched.Task.IsCompleted);
    }

    /// <summary>
    /// A run through axKit Tools types its text only into the notice its click showed, recorded as it was shown, never into one
    /// that came by itself after it, though that one has a field and stands when the run looks again after the messages
    /// already posted.
    /// </summary>
    [Fact]
    public void Only_the_notice_the_runs_click_showed_is_filled()
    {
        var clicked = new Notice("Go to line", "Line:", [OverlayChoice.Close]);
        var byItself = new Notice("Name the file", "Name:", [OverlayChoice.Close]).ByItself();
        Assert.Same(clicked, Notice.ShownForRun(clicked, clicked));
        Assert.Null(Notice.ShownForRun(byItself, clicked));
        Assert.Null(Notice.ShownForRun(byItself, null));
        Assert.Null(Notice.ShownForRun(null, clicked));
        // A notice equal to the click's but not the same one is not the click's.
        Assert.Null(Notice.ShownForRun(clicked with { }, clicked));

        var notices = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Notices.cs")).ReplaceLineEndings("\n");
        var populate = notices.IndexOf("Overlay.Populate(notice);", StringComparison.Ordinal);
        var recorded = notices.IndexOf("_runNotice = Overlay.Shown;", StringComparison.Ordinal);
        Assert.True(populate > 0 && recorded > populate, "ShowNotice records the notice a run's click showed, as it is shown");
    }

    /// <summary>The key dispatch is where the key is known: the window base sets it around the whole of its key handling, and the notice is asked with it.</summary>
    [Fact]
    public void The_window_base_knows_the_users_key_for_the_length_of_its_handling()
    {
        var window = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs")).ReplaceLineEndings("\n");
        var dispatch = window[window.IndexOf("protected override bool ProcessCmdKey(ref Message msg, Keys keyData)", StringComparison.Ordinal)..];
        dispatch = dispatch[..dispatch.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Contains("_userKey.Handle(keyData, () => ProcessUsersKey(ref message, keyData));", dispatch, StringComparison.Ordinal);
        // Handled nowhere else: no other place can say that a key of the user's is being handled (UserKeyMoment sets
        // it around the handling and gives back what it found; ModalLoopTests runs it).
        var forms = Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        Assert.Equal(1, forms.Sum(file => File.ReadAllText(file).Split("_userKey.Handle(").Length - 1));
        // A key of the whole window pressed in menu mode, on the bar or in an open drop-down, runs once the menus have
        // closed: posted, after its handling, with no key of the user's handled then (a menu's keys cannot be driven on
        // the run's desktop, so this is read here). Read over every partial file of the window base, so that a call in
        // another file is not missed: posted twice, as the user's command (AsUsersCommand: the notice it shows is the
        // user's, as the palette's run is), and run at once only inside the key's own handling.
        var partials = Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms"), "AxKitForm*.cs");
        Assert.True(partials.Length > 5, "the window base's partial files are read");
        var calls = partials.SelectMany(file => File.ReadAllLines(file)).Select(line => line.Trim())
            .Where(line => line.Contains("RunWindowKey(", StringComparison.Ordinal) && !line.StartsWith("private bool RunWindowKey(", StringComparison.Ordinal) && !line.StartsWith("//", StringComparison.Ordinal) && !line.StartsWith("///", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(2, calls.Count(line => line == "BeginInvoke(() => AsUsersCommand(() => RunWindowKey(keyData)));"));
        Assert.Equal(3, calls.Count);
        var body = window[window.IndexOf("private bool ProcessUsersKey(ref Message msg, Keys keyData)", StringComparison.Ordinal)..];
        body = body[..body.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Contains("if (RunWindowKey(keyData))", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The text a run through axKit Tools carries is typed into the notice that run opened and its default button run (MC-7.9):
    /// no key of the user's, so it passes the hold, which stays against the user's keys (the area's Fill does the same).
    /// The button's own checks still apply.
    /// </summary>
    [Fact]
    public void The_fill_of_a_run_through_axKit_Tools_passes_the_hold_and_the_users_keys_do_not()
    {
        var notice = new Notice("New folder", string.Empty,
        [
            new OverlayChoice("&Create", IsDefault: true),
            new OverlayChoice("&Cancel", IsCancel: true),
        ])
        {
            Input = new OverlayInput("Name:", "Name", string.Empty, "Type something first"),
        };
        Show(notice);
        KeyMessages.Press(_panel.Body, Keys.Escape);
        Assert.Empty(_chosen);

        var fill = typeof(OverlayPanel).GetMethod("Fill", BindingFlags.Instance | BindingFlags.NonPublic)!;
        fill.Invoke(_panel, [string.Empty]);
        // An empty required field keeps the notice, as for the user's Enter.
        Assert.Empty(_chosen);
        fill.Invoke(_panel, ["Notes"]);
        Assert.Equal(["&Create"], _chosen);
        Assert.Equal("Notes", _panel.InputText);

        var mcp = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        // Inside the tool's run, so that a command its answer chooses is asked at the gate as the tool's
        // (ToolsWithheldTests).
        Assert.Contains("InToolRun(client, state, () => Overlay.Fill(text));", mcp, StringComparison.Ordinal);
        // Only the notice shown inside the click, recorded there, is filled, on the second pass too (the rule itself is
        // run above, Only_the_notice_the_runs_click_showed_is_filled).
        Assert.Contains("Notice.ShownForRun(Overlay.Shown, _runNotice) is { Input: { } input }", mcp, StringComparison.Ordinal);
        Assert.DoesNotContain("Overlay.PressDefault();", mcp, StringComparison.Ordinal);
    }

    /// <summary>
    /// The callers allowed <see cref="Notice.ByUser"/> (and <c>AskText</c>'s and <c>ShowForm</c>'s <c>byUser: true</c>), by
    /// file, with how many and why: the first result of the user's own key or command, shown in the same breath: a help
    /// or a read-only text, the details of what is selected, an explanation chosen from a list, a field or a form the
    /// command opens, and the command's own confirmation. Never anything shown after an await, a post, a timer, a
    /// Windows dialog, an install, a job or a flow, and never what a program or an AI assistant asks: add a caller only
    /// when its notice cannot appear without the user's key for it. A question whose default answer is not the way out
    /// is left held by time by <see cref="Notice.ByUser"/> itself, whoever opened it ("held" below), unless its maker says
    /// why that default loses nothing (<see cref="A_question_the_user_opened_holds_unless_its_default_is_the_way_out"/>):
    /// the maintainer's decision of 2026-12-15, on the proposal of the reviews of 2026-12-14, beside his decision of
    /// 2026-12-02 for every other notice he opens. Whatever such a notice's button opens next holds all the same, and so does all of it when a
    /// run through axKit Tools opened it, or when it is shown at a moment that is not the user's (<see cref="Notice.AsShown"/>).
    /// </summary>
    private static readonly IReadOnlyDictionary<string, (int Calls, string Why)> OpenedByTheUser = new Dictionary<string, (int, string)>(StringComparer.OrdinalIgnoreCase)
    {
        [Path.Combine("src", "AxKit.Forms", "AxKitForm.cs")] = (10, "Help, User guide and Help, Sounds; the six About sections; Help, Keyboard shortcuts: read-only texts from the menus; Options, Word said before a question: its field"),
        [Path.Combine("src", "AxKit.Forms", "AxKitForm.Find.cs")] = (1, "the Find notice (Ctrl+F), typed into at once; what comes back after a find follows its button, and holds"),
        [Path.Combine("src", "AxKit.Forms", "AxKitForm.Palette.cs")] = (1, "the command palette (F1), typed into at once"),
        [Path.Combine("src", "AxKit.Forms", "AxKitForm.Mcp.cs")] = (2, "Explain, chosen from the list of an AI's request, and Read the details, chosen from the door question's list (Open this window to axKit Tools?): each its text, read after the list was heard"),
        [Path.Combine("src", "AxKit.Forms", "HotkeyForm.cs")] = (1, "Options, Hotkey: the field that takes the next key"),
        [Path.Combine("src", "AxKit.Forms", "ItemForm.Arrange.cs")] = (1, "Options, Filter: its field"),
        [Path.Combine("src", "AxKit.Forms", "ItemForm.Fields.cs")] = (4, "F2 on a field: the title's and a value's field, the list of a choice, a long text's box"),
        [Path.Combine("src", "AxKit.Forms", "ItemForm.Form.cs")] = (1, "Enter on an item: its form"),
        [Path.Combine("src", "AxKit.Forms", "ReportFlow.cs")] = (1, "F4's report form, which sends nothing until words are typed; an AI assistant's draft of it holds (M1)"),
        [Path.Combine("src", "AxKit.Forms", "TextEditorForm.Files.cs")] = (6, "Save as UTF-8, Ctrl+S's question when the encoding cannot hold the text; Save changes? for New, Open and a recent file, and its one ByUser (the window's closing asks it held: Windows or an update can close it); The file changed on disk (held)"),
        [Path.Combine("src", "AxKit.Forms", "AxKitToolsSetup.cs")] = (1, "axKit Tools can read this app, can control it, or Read or Control on for all apps: Let axKit Tools read?, its menu item's own question"),
        [Path.Combine("src", "AxKit.Forms", "ConsoleForm.Session.cs")] = (1, "Restart while a command runs (held)"),
        [Path.Combine("src", "AxKit.Forms", "TextEditorForm.Viewer.cs")] = (1, "Open in its program refused for a program, a script or a shortcut: the command's answer"),
        [Path.Combine("src", "AxChatCloud", "MainForm.Stream.cs")] = (1, "the answer that explains, chosen in the list or typed in the message field for a question of the stream"),
        [Path.Combine("src", "AxChatCloud", "MainForm.Ui.cs")] = (1, "Options, Words that keep a reply line silent: its field"),
        [Path.Combine("src", "AxChatCloud", "MainForm.NewSession.cs")] = (1, "Session, New session (held)"),
        [Path.Combine("src", "AxChatLocal", "ChatForm.cs")] = (1, "New conversation, Start a new conversation? (held)"),
        [Path.Combine("src", "AxWorkflow", "AutomateForm.Run.cs")] = (1, "the report of the last run (its command)"),
        [Path.Combine("src", "AxChatLocal", "ChatForm.Kept.cs")] = (2, "Remove this kept conversation? (Delete in Open a conversation's list), Keep it the default; Open it in place of this conversation? (held)"),
        [Path.Combine("src", "AxChatLocal", "ChatForm.Server.cs")] = (1, "Session, Block the server's traffic: the firewall rule's text, Add the rule now first (held: it starts Windows PowerShell with administrator rights), Copy the command"),
        [Path.Combine("src", "AxCalc", "CalcForm.cs")] = (3, "Variables as text; Clear the history? and Clear the variables? (held)"),
        [Path.Combine("src", "AxClipboard", "ClipForm.cs")] = (2, "Read in full; Clear the clipboard history? (held)"),
        [Path.Combine("src", "AxFile", "FileForm.Bookmarks.cs")] = (1, "Ctrl+B, the bookmarks: its field, typed into at once, as the command palette's"),
        [Path.Combine("src", "AxFile", "FileForm.Operations.cs")] = (3, "New folder's field, Move to folder's field; Undo's question before what the operation made is deleted (Cancel the default where it goes to the Recycle Bin, held where Delete is)"),
        [Path.Combine("src", "AxMCP", "MCPForm.cs")] = (4, "Add server's form, a resource template's address; Remove one server? and Remove several servers? (held)"),
        [Path.Combine("src", "AxPass", "PassForm.Commands.cs")] = (6, "Delete's four questions (Cancel the default), New entry's and New group's fields"),
        [Path.Combine("src", "AxProcess", "ProcessForm.cs")] = (6, "a service's and a startup program's details (Close the default), Remove's two questions of the startup programs (Cancel the default); a process's details are read first, and hold; End process? and End several processes? (held)"),
        [Path.Combine("src", "AxList", "TaskForm.cs")] = (2, "the kept fields and the fields of a list's items, read from a line of the detail pane"),
        [Path.Combine("src", "AxList", "TaskForm.Actions.cs")] = (2, "Run it? and Put it into axTerminal? (Cancel the default); an action's form holds: its button goes on to the action, which may run, open, move or write at once"),
        [Path.Combine("src", "AxList", "TaskForm.Commands.cs")] = (5, "New item, New list, New smart list: their fields; Move a list and Move items: their forms"),
        [Path.Combine("src", "AxList", "TaskForm.Conversion.cs")] = (1, "Enter on a list of the earlier format: Convert it?"),
        [Path.Combine("src", "AxList", "TaskForm.Approvals.cs")] = (3, "Approve or Decline this report and Options, Approval passphrase: their passphrase fields (the passphrase typed again follows a button, and holds)"),
        [Path.Combine("src", "AxList", "TaskForm.ManyFields.cs")] = (2, "Set fields and Clear fields: their forms"),
        [Path.Combine("src", "AxList", "TaskForm.History.cs")] = (1, "Options, Clear the history of changes in this list: Clear the history of changes of Home? (Cancel the default)"),
        [Path.Combine("src", "AxList", "TaskForm.Projects.cs")] = (2, "Add a project folder and Find in every list: their fields"),
        [Path.Combine("src", "AxList", "TaskForm.Query.cs")] = (1, "Query this list: its field"),
        [Path.Combine("src", "AxTemplate", "BrowserForm.cs")] = (1, "Delete: Archive it?, its command's own question; nothing is lost: the Archive folder keeps the file, and Ctrl+Z brings it back"),
        [Path.Combine("src", "AxTemplate", "LauncherForm.cs")] = (1, "Read in full"),
        [Path.Combine("src", "AxTerminal", "TerminalForm.NewShell.cs")] = (3, "Add a shell's form; Session, New session and Remove the shell in use? (held)"),
        [Path.Combine("src", "AxMedia", "MediaForm.Player.cs")] = (1, "Go to time: its field, a few digits and Enter typed at once"),
    };

    [GeneratedRegex(@"\.ByUser\(|\bbyUser:\s*true\b")]
    private static partial Regex ByUserCall();

    /// <summary>
    /// What a notice made after the user's command has passed shows by: an await and the continuation after it, a timer
    /// of the window base or a timer's tick, a task, a post (BeginInvoke, Post), a continuation. Read within the member
    /// alone; what reaches a helper from elsewhere is the window base's to catch (<see cref="Notice.AsShown"/>'s
    /// moment, <see cref="A_notice_made_by_the_user_shown_outside_a_command_of_theirs_holds_for_the_full_moment"/>).
    /// </summary>
    [GeneratedRegex(@"\bawait\b|\bAfter\(|\bDo\(async|\bPost\(|\bBeginInvoke\(|\bTask\.Run\(|\bContinueWith\(|\.Tick\s*\+=|\bElapsed\s*\+=")]
    private static partial Regex Later();

    /// <summary>The start of a statement that shows a notice: a line that begins with the call.</summary>
    [GeneratedRegex(@"(?m)^[ \t]*(?:_form\.)?(?:ShowNotice|AskText|ShowForm)\(")]
    private static partial Regex Shows();

    /// <summary>The first line of a member of a class, four spaces in: where the text that leads to a call begins.</summary>
    [GeneratedRegex(@"^    (?:(?:public|private|protected|internal|static|async|override|virtual|sealed|new|partial|readonly)\s+)+[^=;]*\(", RegexOptions.Multiline)]
    private static partial Regex MemberStart();

    /// <summary>
    /// Read off the sources: every <see cref="Notice.ByUser"/> and <c>byUser: true</c> stands only where the table
    /// above allows it, and in a member that shows it in the same breath: no await, timer, task or post before it in
    /// the member (a notice shown after the command's work is no first result, and holds).
    /// </summary>
    [Fact]
    public void Every_notice_holds_unless_its_caller_is_listed_as_the_users_own_command()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        var found = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.EndsWith("OverlayPanel.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = File.ReadAllText(file).ReplaceLineEndings("\n");
            foreach (Match call in ByUserCall().Matches(text))
            {
                var lineStart = text.LastIndexOf('\n', call.Index) + 1;
                var lineEnd = text.IndexOf('\n', call.Index);
                var line = text[lineStart..(lineEnd < 0 ? text.Length : lineEnd)].TrimStart();
                if (line.StartsWith("//", StringComparison.Ordinal) || (relative.EndsWith("AxKitForm.Notices.cs", StringComparison.OrdinalIgnoreCase) && line.Contains("(byUser ? ", StringComparison.Ordinal)))
                {
                    // A comment may name it; AskText's and ShowForm's own use is their callers' byUser: true, counted where they stand.
                    continue;
                }

                found[relative] = found.GetValueOrDefault(relative) + 1;
                // What leads to the statement that shows the notice: from the member's first line to the line the
                // statement starts on (the notice's own button actions, which run later, come after it).
                var member = MemberStart().Matches(text[..call.Index]).LastOrDefault();
                var memberStart = member?.Index ?? 0;
                var statement = Shows().Matches(text[memberStart..call.Index]).LastOrDefault();
                var before = text[memberStart..(statement is null ? call.Index : memberStart + statement.Index)];
                if (Later().Match(before) is { Success: true } later)
                {
                    offenders.Add($"{relative}:{text[..call.Index].Count(c => c == '\n') + 1} makes a notice the user's after {later.Value}: it is no first result of the command, and holds");
                }
            }
        }

        foreach (var (file, calls) in found)
        {
            if (!OpenedByTheUser.TryGetValue(file, out var allowed) || allowed.Calls != calls)
            {
                offenders.Add($"{file} makes {calls} notices the user's, and the table allows {(OpenedByTheUser.TryGetValue(file, out var known) ? known.Calls : 0)}");
            }
        }

        foreach (var (file, allowed) in OpenedByTheUser)
        {
            if (!found.ContainsKey(file))
            {
                offenders.Add($"{file} is listed for {allowed.Calls} notices the user opened and has none: take it off the list");
            }
        }

        Assert.True(offenders.Count == 0,
            "A notice holds its answering keys for a moment unless the user's own command opened it at once (AxKit.Core/KeyHold, SPEC AX-6.4): " + string.Join("; ", offenders));
    }

    /// <summary>
    /// A question made the user's (<see cref="Notice.ByUser"/>) is let go by the key's release only with the way out as
    /// its default answer; otherwise <see cref="Notice.ByUser"/> leaves it held by time (bundle AX-6.4): a question whose
    /// default is a button that is not the cancel, with no field to type into, unless its maker says why that default
    /// loses nothing; those makers are listed with their reasons. The maintainer's decision of 2026-12-15, on the proposal
    /// of the reviews of 2026-12-14, beside his decision of 2026-12-02 for every other notice he opens.
    /// </summary>
    [Fact]
    public void A_question_the_user_opened_holds_unless_its_default_is_the_way_out()
    {
        static void Nothing()
        {
        }

        // Built as the windows build them: whatever the source looks like, the notice as made decides.
        Assert.False(Notice.Ask("Clear the history?", "x", "C&lear", Nothing).ByUser().OpenedByUser);
        Assert.False(new Notice("New session", "x", [new OverlayChoice("&Start session", Nothing, IsDefault: true), new OverlayChoice("Cancel", IsCancel: true)]) { Custom = new Panel() }.ByUser().OpenedByUser);
        Assert.False(new Notice("Changed", "x", [new OverlayChoice("&Write over", Nothing, IsDefault: true), new OverlayChoice("&Reload", Nothing), new OverlayChoice("&Cancel", IsCancel: true)]).ByUser().OpenedByUser);
        Assert.True(Notice.Ask("Remove it?", "x", "&Remove", Nothing, cancelIsDefault: true).ByUser().OpenedByUser);
        Assert.True(Notice.Plain("Help", "x").ByUser().OpenedByUser);
        Assert.True(new Notice("Details", "x", [new OverlayChoice("&Stop", Nothing), OverlayChoice.Close]).ByUser().OpenedByUser);
        Assert.True((Notice.Ask("Find", "x", "&Find next", Nothing) with { Input = new OverlayInput("Find:", "Find", string.Empty, "Type") }).ByUser().OpenedByUser);
        Assert.True(Notice.Ask("Archive it?", "x", "&Archive", Nothing).ByUser(defaultLosesNothing: "the archive keeps it").OpenedByUser);
        // Held, it is no notice that came by itself: no chime.
        Assert.False(Notice.Ask("Clear the history?", "x", "C&lear", Nothing).ByUser().Unprompted);

        // Who may say that a default loses nothing, by file, with how many and why.
        var allowed = new Dictionary<string, (int Calls, string Why)>(StringComparer.OrdinalIgnoreCase)
        {
            [Path.Combine("src", "AxKit.Forms", "AxKitForm.Notices.cs")] = (1, "ShowForm with byUser: true: a form's button keeps what was typed in it (its callers are in the table above)"),
            [Path.Combine("src", "AxKit.Forms", "AxKitToolsSetup.cs")] = (1, "Let axKit Tools read?: its default, Turn on or Turn on only, sets only the switch the user's own menu item named, which turns it off the same way, and runs no program"),
            [Path.Combine("src", "AxKit.Forms", "ItemForm.Fields.cs")] = (2, "the list of a choice and a long text's box: Choose and Save set a field, and Undo takes it back"),
            [Path.Combine("src", "AxKit.Forms", "TextEditorForm.Files.cs")] = (2, "Save as UTF-8? and Save changes?: their default keeps the work"),
            [Path.Combine("src", "AxList", "TaskForm.Conversion.cs")] = (1, "Convert it?: a copy is kept, and Undo takes it back"),
            [Path.Combine("src", "AxTemplate", "BrowserForm.cs")] = (1, "Archive it?: the Archive folder keeps the file, and Undo brings it back"),
        };
        var root = SourceTexts.RepositoryRoot();
        var found = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            var calls = Regex.Matches(File.ReadAllText(file), @"\.ByUser\(defaultLosesNothing:").Count;
            if (calls > 0)
            {
                found[relative] = calls;
            }
        }

        Assert.Equal(allowed.Keys.Order(StringComparer.OrdinalIgnoreCase), found.Keys.Order(StringComparer.OrdinalIgnoreCase));
        Assert.All(allowed, pair => Assert.Equal(pair.Value.Calls, found[pair.Key]));
    }

    /// <summary>A notice's property says who opened it, and no caller can hand it a value worked out: it has no setter a caller can reach.</summary>
    [Fact]
    public void Who_opened_a_notice_is_never_a_value_worked_out()
    {
        var property = typeof(Notice).GetProperty(nameof(Notice.OpenedByUser))!;
        Assert.False(property.SetMethod?.IsPublic ?? false, "Notice.OpenedByUser can be set by a caller: the hold of a notice must not be a value worked out.");
        Assert.False(new Notice("t", "x", [OverlayChoice.Close]).OpenedByUser);
        Assert.False(Notice.Plain("t", "x").ByItself().OpenedByUser);
        Assert.True((Notice.Plain("t", "x").ByUser() with { Silent = true }).OpenedByUser);
    }
}

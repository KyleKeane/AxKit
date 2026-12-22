using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// A modal loop ends "opened by the user" (docs/axKit/SPEC.md AX-6.4). The window base knows which key of the user's it
/// handles and whether a modal loop ended since (<see cref="UserKeyMoment"/>). A Windows dialog inside the command
/// (Save as, a file picker) is a loop of its own: the user's keys inside it are the dialog's, and the notice the
/// command shows after it ("Save as UTF-8?", axFile's name for a program) is no first result of the command; were it
/// one, the Enter that closed the dialog, pressed twice, would answer it unheard. Every modal loop of a window goes
/// through the base's <c>InModalLoop</c>, which this file reads the sources for.
/// </summary>
[Trait("Holds", "answers")]
[Collection(nameof(ForegroundTaken))]
public sealed class ModalLoopTests
{
    /// <summary>The key of the moment is set for its handling, restored after it, and cleared by a loop inside it for the rest of the handling.</summary>
    [Fact]
    public void A_modal_loop_ends_the_users_key_for_the_rest_of_its_handling()
    {
        var moment = new UserKeyMoment();
        Assert.Null(moment.Current);
        Keys? insideLoop = Keys.None;
        Keys? afterLoop = Keys.None;
        moment.Handle(Keys.Control | Keys.Shift | Keys.S, () =>
        {
            Assert.Equal(Keys.Control | Keys.Shift | Keys.S, moment.Current);
            moment.ModalLoop(() =>
            {
                insideLoop = moment.Current;
                // A key the dialog's own loop hands the window (a nested dispatch): it restores what it found.
                moment.Handle(Keys.Enter, () => true);
                return true;
            });
            afterLoop = moment.Current;
            return true;
        });
        Assert.Null(insideLoop);
        Assert.Null(afterLoop);
        Assert.Null(moment.Current);
        // The loop's end is kept until the next key of the user's begins to be handled.
        Assert.True(moment.LoopEnded);
        moment.Handle(Keys.Enter, () =>
        {
            Assert.False(moment.LoopEnded);
            return true;
        });
        Assert.False(moment.LoopEnded);
    }

    /// <summary>
    /// The user's moment of a key or a menu pick (bundle AX-6.4) is the one message the window's thread is handling, on
    /// a real message loop: marked, it holds for that message alone; a post, a timer's tick and the continuation of an
    /// await after it are other messages and are not the user's; a modal loop ends it inside the loop and after it.
    /// A notice made ByUser and shown at any of those moments holds by time with the chime (NoticeHoldTests).
    /// </summary>
    [Fact]
    public void A_marked_key_is_the_users_for_its_own_message_alone()
    {
        var seen = new List<(string When, bool Users)>();
        var thread = new Thread(() =>
        {
            using var control = new Control();
            _ = control.Handle;
            var moment = new UserKeyMoment();

            async void AfterAnAwait()
            {
                moment.MarkInput();
                await Task.Delay(10);
                seen.Add(("after an await", moment.InInput));
                moment.MarkInput();
                seen.Add(("marked after the await", moment.InInput));
                moment.ModalLoop(() =>
                {
                    seen.Add(("inside a modal loop", moment.InInput));
                    moment.MarkInput();
                    seen.Add(("a key inside the loop", moment.InInput));
                    return true;
                });
                seen.Add(("after the modal loop", moment.InInput));
                Application.ExitThread();
            }

            moment.MarkInput();
            seen.Add(("marked", moment.InInput));
            control.BeginInvoke(() =>
            {
                seen.Add(("posted", moment.InInput));
                moment.MarkInput();
                var timer = new System.Windows.Forms.Timer { Interval = 10 };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    timer.Dispose();
                    seen.Add(("a timer's tick", moment.InInput));
                    AfterAnAwait();
                };
                timer.Start();
            });
            Application.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "the loop of the test ended");
        Assert.Equal(
        [
            ("marked", true),
            ("posted", false),
            ("a timer's tick", false),
            ("after an await", false),
            ("marked after the await", true),
            ("inside a modal loop", false),
            ("a key inside the loop", false),
            ("after the modal loop", false),
        ], seen);

        // The window base asks the moment as it shows a notice, marks it for a key (the window's own, and one a control
        // takes as its input before the window sees it) and for a menu pick, and leaves it out inside a modal loop.
        var notices = Read("src", "AxKit.Forms", "AxKitForm.Notices.cs");
        Assert.Contains("private bool UserMoment => _userKey.IsUsers(forTool: ClickedForToolCaller || _toolRun is not null);", notices, StringComparison.Ordinal);
        var preview = notices[notices.IndexOf("protected override bool ProcessKeyPreview(ref Message m)", StringComparison.Ordinal)..];
        Assert.Contains("_userKey.MarkInput();", preview[..preview.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        var window = Read("src", "AxKit.Forms", "AxKitForm.cs");
        var key = window[window.IndexOf("protected override bool ProcessCmdKey(ref Message msg, Keys keyData)", StringComparison.Ordinal)..];
        Assert.Contains("_userKey.MarkInput();", key[..key.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        var pick = window[window.IndexOf("internal void WritePick(ToolStripMenuItem item)", StringComparison.Ordinal)..];
        Assert.Contains("_userKey.MarkPick(forTool: ClickedForToolCaller || _toolRun is not null);", pick[..pick.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        // The count is the thread's first filter (the window base's constructor starts it), and a loop of Windows' own
        // that begins inside the user's message ends the moment.
        Assert.Contains("string? settingsError = null)\n    {\n        // The thread's first message filter: the count of the user's moment sees every message (UserKeyMoment).\n        MessageCount.Start();", window, StringComparison.Ordinal);
        Assert.Contains("void WndProc(ref Message m)\n    {\n        // A loop of Windows' own takes messages without the count: the key's moment ends where it begins (UserMoment).\n        if (m.Msg is WM_ENTERMENULOOP or WM_ENTERSIZEMOVE)\n        {\n            _userKey.EndInput();", window, StringComparison.Ordinal);
    }

    /// <summary>
    /// A click made through axKit Tools is never the user's moment (bundle AX-6.4, docs/axKit/mcp.md MC-7.9): its pick
    /// marks nothing, so a notice made ByUser later in the same message holds by time; while a tool's run is on, nothing
    /// is the user's, whatever was marked. The user's own pick is the user's; a loop of Windows' own ends it; a posted
    /// command of the user's (the palette's run, a window key pressed in a menu) is the user's for its length alone.
    /// </summary>
    [Fact]
    public void A_tools_click_is_never_the_users_moment()
    {
        var seen = new List<(string When, bool Users)>();
        Notice? afterToolsClick = null;
        var thread = new Thread(() =>
        {
            using var control = new Control();
            _ = control.Handle;
            var moment = new UserKeyMoment();
            control.BeginInvoke(() =>
            {
                // A tool's click, then in the same message a notice made ByUser.
                moment.MarkPick(forTool: true);
                seen.Add(("a tool's click", moment.IsUsers(forTool: false)));
                afterToolsClick = Notice.AsShown(Notice.Plain("Help", "x").ByUser(), followsAnswer: false, forToolCaller: false, afterModalLoop: false, userMoment: moment.IsUsers(forTool: false));
                control.BeginInvoke(() =>
                {
                    moment.MarkPick(forTool: false);
                    seen.Add(("the user's pick", moment.IsUsers(forTool: false)));
                    seen.Add(("the user's pick while a tool's run is on", moment.IsUsers(forTool: true)));
                    moment.EndInput();
                    seen.Add(("a loop of Windows' own began", moment.IsUsers(forTool: false)));
                    control.BeginInvoke(() =>
                    {
                        moment.AsCommand(() => seen.Add(("a posted command of the user's", moment.IsUsers(forTool: false))));
                        seen.Add(("after it", moment.IsUsers(forTool: false)));
                        Application.ExitThread();
                    });
                });
            });
            Application.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "the loop of the test ended");
        Assert.Equal(
        [
            ("a tool's click", false),
            ("the user's pick", true),
            ("the user's pick while a tool's run is on", false),
            ("a loop of Windows' own began", false),
            ("a posted command of the user's", true),
            ("after it", false),
        ], seen);
        Assert.NotNull(afterToolsClick);
        Assert.False(afterToolsClick.OpenedByUser);
        Assert.True(afterToolsClick.Unprompted);
    }

    /// <summary>
    /// Save as, then "Save as UTF-8?": Ctrl+Shift+S runs Save as, whose Windows dialog is a modal loop; the question
    /// the write asks after it, made <see cref="Notice.ByUser"/>, holds its keys as the window base shows it. The same
    /// question asked without a dialog in between, at once from a Ctrl key, is the user's: its keys wait only until the
    /// keys are let go.
    /// </summary>
    [Fact]
    public void Save_as_then_its_question_holds_its_keys()
    {
        var question = new Notice("Save as UTF-8?", "notes.txt is written in Windows-1252.",
            [new OverlayChoice("&Save as UTF-8", IsDefault: true), new OverlayChoice("&Cancel", IsCancel: true)]).ByUser(defaultLosesNothing: "Save as UTF-8 keeps every character");
        Assert.False(ShownAfter(Keys.Control | Keys.Shift | Keys.S, question, dialog: true).OpenedByUser);
        Assert.True(ShownAfter(Keys.Control | Keys.Shift | Keys.S, question, dialog: false).OpenedByUser);
        var editor = Read("src", "AxKit.Forms", "TextEditorForm.Files.cs");
        var saveAs = editor[editor.IndexOf("private void SaveAs(Action? then = null)", StringComparison.Ordinal)..];
        Assert.True(saveAs.IndexOf("ShowSystemDialog(dialog)", StringComparison.Ordinal) is var shown and > 0
            && saveAs.IndexOf("WriteFile(dialog.FileName", StringComparison.Ordinal) > shown, "Save as asks through ShowSystemDialog before it writes, and the write asks the question");
    }

    /// <summary>axFile's Add a program: the program picker, then the field for its name, which AskText shows as made by the user; it holds.</summary>
    [Fact]
    public void AxFiles_program_picker_then_its_name_field_holds_its_keys()
    {
        var name = Notice.Plain("Add a program", "The name the menu shows.").ByUser();
        Assert.False(ShownAfter(Keys.None, name, dialog: true).OpenedByUser);
        var programs = Read("src", "AxFile", "FileForm.Programs.cs");
        var add = programs[programs.IndexOf("private void AddProgram()", StringComparison.Ordinal)..];
        Assert.True(add.IndexOf("ShowSystemDialog(dialog)", StringComparison.Ordinal) is var shown and > 0
            && add.IndexOf("AskText(\"Add a program\"", StringComparison.Ordinal) > shown, "Add a program asks through ShowSystemDialog before its name field");
    }

    /// <summary>The window base's dialog goes through the loop, and the loop through the moment.</summary>
    [Fact]
    public void The_window_bases_dialogs_go_through_the_loop()
    {
        var window = Read("src", "AxKit.Forms", "AxKitForm.cs");
        var dialog = window[window.IndexOf("protected DialogResult ShowSystemDialog(CommonDialog dialog)", StringComparison.Ordinal)..];
        Assert.Contains("return InModalLoop(() => dialog.ShowDialog(this));", dialog[..dialog.IndexOf("\n    }\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.Contains("protected internal T InModalLoop<T>(Func<T> loop) => _userKey.ModalLoop(loop);", window, StringComparison.Ordinal);
    }

    /// <summary>
    /// The ways into a modal loop a window has: a Windows dialog, the shell's Open with and Properties, the shell's
    /// menu and a native popup menu, a message box, and the shell's Eject and Restore, which may show the shell's own
    /// dialog (left out of this list, a call of Eject outside the loop would pass unseen).
    /// </summary>
    private static readonly string[] Loops = [".ShowDialog(", "WindowsOpenWith.Show(", "Shell.Properties(", "Shell.ShowMenu(", "Shell.Eject(", "Shell.Undelete(", "NativeMenu.Choose(", "NativeMenu.Track(", "MessageBox.Show("];

    /// <summary>
    /// The calls that may enter a loop outside <c>InModalLoop</c>, one by one (a whole file let off would let a second
    /// call in it pass unseen): the file, the way in, how many such calls it holds, and why. The host's message boxes
    /// come before any window exists (the usage, the version, a start that failed, the background start's question);
    /// the shell's menu tracks its popup inside Shell.ShowMenu, which every caller runs inside the loop; Restore runs
    /// on the shell's own thread (FileOperations.OnShellThreadAsync), whose dialog the window's key moment, a thing of
    /// the window's thread, does not reach: the notice after it comes when the task ends, which no key of the user's is
    /// handling.
    /// </summary>
    private static readonly (string File, string Loop, int Calls, string Why)[] Outside =
    [
        (Path.Combine("src", "AxKit.Forms", "AppHost.cs"), "MessageBox.Show(", 6, "before any window exists"),
        (Path.Combine("src", "AxKit", "Program.cs"), "MessageBox.Show(", 2, "before any window exists"),
        (Path.Combine("src", "AxFile", "Shell.cs"), "NativeMenu.Track(", 1, "inside Shell.ShowMenu, which its callers run in the loop"),
        (Path.Combine("src", "AxFile", "FileForm.Operations.cs"), "Shell.Undelete(", 1, "on the shell's own thread, after which nothing is the key's first result"),
    ];

    /// <summary>Every modal loop of a window, in every partial file of every app, runs inside <c>InModalLoop</c>, on the line that enters it; each call outside it is one <see cref="Outside"/> counts.</summary>
    [Fact]
    public void Every_modal_loop_of_a_window_goes_through_the_base()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        var counted = new Dictionary<(string, string), int>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith("///", StringComparison.Ordinal)
                    || Loops.FirstOrDefault(loop => line.Contains(loop, StringComparison.Ordinal)) is not { } loop)
                {
                    continue;
                }

                if (line.Contains("InModalLoop(", StringComparison.Ordinal))
                {
                    continue;
                }

                if (Outside.Any(one => string.Equals(one.File, relative, StringComparison.OrdinalIgnoreCase) && one.Loop == loop))
                {
                    var key = (relative.ToUpperInvariant(), loop);
                    counted[key] = counted.GetValueOrDefault(key) + 1;
                    continue;
                }

                offenders.Add($"{relative}:{i + 1}");
            }
        }

        Assert.True(offenders.Count == 0, "A modal loop outside InModalLoop keeps the user's key as the opener of what follows it: " + string.Join(", ", offenders));
        foreach (var (file, loop, calls, why) in Outside)
        {
            Assert.True(counted.GetValueOrDefault((file.ToUpperInvariant(), loop)) == calls, $"{file} holds {calls} calls of {loop} outside the loop ({why}): a call more or less is to be looked at and counted here");
        }
    }

    /// <summary>axFile's Eject, which may show the shell's own dialog, runs inside the loop (FileForm.Browse.cs).</summary>
    [Fact]
    public void AxFiles_eject_runs_inside_the_loop()
    {
        var browse = Read("src", "AxFile", "FileForm.Browse.cs");
        Assert.Contains("InModalLoop(() => Shell.Eject(Handle, drive.Path))", browse, StringComparison.Ordinal);
    }

    /// <summary>
    /// A window closed while the Windows dialog its showing opened is still up does nothing more once the dialog
    /// returns: axChatCloud's first showing, with no folder, opens the folder picker, and went on with a window
    /// already disposed, an unhandled error in the log (found 2026-12-20).
    /// </summary>
    [Fact]
    public void AxChatClouds_showing_ends_when_the_window_closed_under_its_folder_picker()
    {
        var shown = SourceTexts.Member("src/AxChatCloud/MainForm.cs", "protected override void OnShown(EventArgs e)");
        var picker = shown.IndexOf("PickFolder(null)", StringComparison.Ordinal);
        var gone = shown.IndexOf("if (IsDisposed || Disposing)", StringComparison.Ordinal);
        Assert.True(picker >= 0 && gone > picker, "The window is asked whether it is gone right after the picker.");
        Assert.True(gone < shown.IndexOf("SetFolder(chosen);", StringComparison.Ordinal), "Nothing is set on a window that is gone.");
        Assert.True(gone < shown.IndexOf("_model.AddSystemLine(", StringComparison.Ordinal), "No line is added on a window that is gone.");
        Assert.True(gone < shown.IndexOf("StartClaude();", StringComparison.Ordinal), "Nothing is started from a window that is gone.");
    }

    /// <summary>A source file of the repository, its line ends as LF.</summary>
    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([SourceTexts.RepositoryRoot(), .. parts])).ReplaceLineEndings("\n");

    /// <summary>The notice as the window base shows it after the key's command ran, with or without a dialog in between (the same steps as AxKitForm's ShowSystemDialog and ShowNotice).</summary>
    private static Notice ShownAfter(Keys key, Notice notice, bool dialog)
    {
        var moment = new UserKeyMoment();
        Notice? shown = null;
        moment.Handle(key, () =>
        {
            if (dialog)
            {
                moment.ModalLoop(() => moment.Handle(Keys.Enter, () => true));
            }

            shown = Notice.AsShown(notice, followsAnswer: false, forToolCaller: false, afterModalLoop: moment.LoopEnded, userMoment: moment.Current is not null);
            return true;
        });
        return shown!;
    }
}

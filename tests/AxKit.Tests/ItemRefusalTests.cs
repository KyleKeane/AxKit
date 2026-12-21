using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The item window refuses in one way (root CLAUDE.md rule 13; the maintainer, 2026-11-25: Refuse is the one way every
/// window refuses): words said because the window will not do what the user's key asked go through the window base's
/// Refuse, the kind Refused raised by its sound and by its words, in every list window alike. Run for real on a
/// navigator made here (never shown, on a thread of its own, as <c>PassWindowTests</c> makes axPass's): Right on a list
/// an app keeps out with words (axMCP's remote server, axPass's groups of one name), Enter and Delete with nothing
/// selected, a command while work runs, F2 on a row that is not renamed, Space on a row that cannot be selected, and a
/// Shift key on such a row whose range reaches no row that can be (nothing moves; the maintainer's answer of
/// 2026-12-21). And a Shift key that moves onto a row that cannot be selected and selects nothing says the app's words
/// for it once, after the move and without interrupting, so that the screen reader reads the row first (AX-8.16). That
/// every refusal of the bundle says why is <c>RefusalWordsTests</c>'. Read off the sources: no
/// app gives the words and raises a kind itself, and no window has a "Nothing selected" of its own.
/// </summary>
[Trait("Holds", "events")]
public sealed partial class ItemRefusalTests
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private sealed class TestSettings : WindowSettings
    {
        public override bool Change(string path, Action<WindowSettings> change) => false;
    }

    /// <summary>A navigator of one level: a heading, a list, an item, a list kept out with words and one kept out with none.</summary>
    private sealed class TestNavigator : ItemForm
    {
        public const string RemoteWords = "Remote lists need a connection this version does not make";
        public const string ListWords = "Items are selected, not lists: Right goes into this one";
        public const string RenameWords = "Names here are the list's own";

        public TestNavigator()
            // A navigator app of the bundle's by its name, which the window base asks of Dispatch (not a sensitive one).
            : base(Dispatch.Of(Dispatch.AxTask).Name, new TestSettings(),Path.Combine(Path.GetTempPath(), "axkit-item-refusal-tests", "settings.json"), null)
        {
            var menu = new MenuStrip();
            menu.Items.Add(new ToolStripMenuItem(BarMenus[4]));
            PlaceControls(menu);
        }

        public List<ItemRow> Level { get; } =
        [
            new(false, "heading", "Heading", "Heading, heading", IsSection: true),
            new(true, "list", "Groceries", "Groceries, list"),
            new(false, "item", "Milk", "Milk"),
            new(true, "remote", "Remote", "Remote, list"),
            new(true, "asked", "Asked", "Asked, list"),
        ];

        public int Asked { get; private set; }

        public int Deleted { get; private set; }

        protected override string Shortcuts => string.Empty;

        protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel() => (Level, $"Test, {Level.Count} items", null, string.Empty);

        protected override void DeleteRow(ItemRow row) => Deleted++;

        protected override string? EntryRefused(ItemRow row)
        {
            switch (row.Key)
            {
                case "remote":
                    return RemoteWords;
                case "asked":
                    // The app asked something itself (axTask's conversion): the item window says nothing more.
                    Asked++;
                    return string.Empty;
                default:
                    return null;
            }
        }

        protected override string? RenameRefused(ItemRow row) => RenameWords;

        protected override bool HasSelection => true;

        protected override bool CanSelectRow(ItemRow row) => !row.IsList;

        protected override string? NothingToSelect(ItemRow? row) => row is { IsList: true } ? ListWords : null;

        public void ShowLevel(string? key) => Fill(key);

        public void PressRight() => Into();

        public void PressEnter() => OpenSelected();

        public void PressDelete() => WithRow(DeleteRow);

        public void PressF2() => RenameSelected();

        public void PressSpace() => SelectRow();

        public bool BeginReading() => BeginWork("Reading…");

        public void EndReading() => EndWork();

        public bool RefusedNow() => RefusedWhileWorking();

        public string NoRow() => NoRowSaid();

        public static string WorkingWords => WorkingSaid;

        public static string NothingHere => NothingToSelectHere;

        public int At => Navigator.SelectedIndex;

        public void EmptyTheLevel()
        {
            Level.Clear();
            Fill(null);
        }
    }

    /// <summary>A navigator made on a thread of its own, as a window's thread is, never shown; the kinds noted at the door on that thread handed to the test.</summary>
    private static void OnWindowThread(Action<TestNavigator, List<(EventKind Kind, int At)>> test)
    {
        var door = typeof(EventDoor).GetEvent("Noted", BindingFlags.Static | BindingFlags.NonPublic)!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var muted = EventDoor.Muted;
            var noted = new List<(EventKind, int)>();
            TestNavigator? window = null;
            var threadId = Environment.CurrentManagedThreadId;
            Action<EventKind> listen = kind =>
            {
                if (Environment.CurrentManagedThreadId == threadId)
                {
                    noted.Add((kind, window?.At ?? -1));
                }
            };
            EventDoor.Muted = true;
            door.GetAddMethod(nonPublic: true)!.Invoke(null, [listen]);
            try
            {
                using (window = new TestNavigator())
                {
                    // The window's own switch, on as a first start has it, whatever the user's bundle.json says.
                    SwitchOf(window).On = true;
                    window.ShowLevel("heading");
                    noted.Clear();
                    test(window, noted);
                }
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                door.GetRemoveMethod(nonPublic: true)!.Invoke(null, [listen]);
                EventDoor.Muted = muted;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    /// <summary>The window's own Say why a command is refused (AX-7.3c), which each window reads from bundle.json for itself.</summary>
    private static RefusalWords SwitchOf(TestNavigator window) =>
        (RefusalWords)typeof(AxKitForm).GetField("_refusalWords", Any)!.GetValue(window)!;

    /// <summary>What the window said, newest last: a window never shown keeps it for its first activation (the last four).</summary>
    private static List<(string Text, bool Interrupt)> Said(TestNavigator window) =>
        (List<(string Text, bool Interrupt)>)typeof(AxKitForm).GetField("_beforeActivation", Any)!.GetValue(window)!;

    /// <summary>Refused with its words: the kind Refused by its sound and again by its words, nothing else, and the words said last, interrupting.</summary>
    private static void AssertRefused(string what, TestNavigator window, List<(EventKind Kind, int At)> noted, string words)
    {
        Assert.True(noted.Select(e => e.Kind).SequenceEqual([EventKind.Refused, EventKind.Refused]),
            $"{what} was not refused by the window base's Refuse (the refused sound, then its words): it raised {string.Join(", ", noted.Select(e => EventPresenter.Id(e.Kind)))}.");
        Assert.Equal((words, true), Said(window)[^1]);
        noted.Clear();
    }

    private static Command CommandNamed(TestNavigator window, string label) =>
        ((List<Command>)typeof(AxKitForm).GetField("_commands", Any)!.GetValue(window)!).Single(command => command.Label == label);

    [Fact]
    public void Right_and_Enter_on_a_list_kept_out_with_words_are_refused_and_the_level_stays()
    {
        OnWindowThread((window, noted) =>
        {
            window.ShowLevel("remote");
            noted.Clear();
            window.PressRight();
            AssertRefused("Right on a list kept out with words", window, noted, TestNavigator.RemoteWords);
            window.PressEnter();
            AssertRefused("Enter on a list kept out with words", window, noted, TestNavigator.RemoteWords);
            Assert.Equal(3, window.At);

            // An empty reason: the app has asked something itself, and the item window says and raises nothing.
            window.ShowLevel("asked");
            noted.Clear();
            var said = Said(window).Count;
            window.PressRight();
            Assert.Equal(1, window.Asked);
            Assert.Empty(noted);
            Assert.Equal(said, Said(window).Count);
        });
    }

    [Fact]
    public void A_command_with_no_row_and_one_while_work_runs_are_refused()
    {
        OnWindowThread((window, noted) =>
        {
            Assert.True(window.BeginReading());
            noted.Clear();
            Assert.True(window.RefusedNow());
            AssertRefused("A command while work runs", window, noted, TestNavigator.WorkingWords);
            Assert.False(window.BeginReading());
            AssertRefused("A second piece of work while one runs", window, noted, TestNavigator.WorkingWords);
            window.EndReading();
            noted.Clear();

            window.PressF2();
            AssertRefused("F2 on a row that is not renamed", window, noted, TestNavigator.RenameWords);

            window.EmptyTheLevel();
            noted.Clear();
            window.PressDelete();
            AssertRefused("Delete with no row", window, noted, window.NoRow());
            Assert.Equal(0, window.Deleted);
            window.PressEnter();
            Assert.Equal(EventKind.Refused, Assert.Single(noted.Select(e => e.Kind).Distinct()));
        });
    }

    [Fact]
    public void Space_on_a_row_that_cannot_be_selected_is_refused_with_the_apps_words_or_the_item_windows_own()
    {
        OnWindowThread((window, noted) =>
        {
            window.ShowLevel("list");
            noted.Clear();
            window.PressSpace();
            AssertRefused("Space on a list", window, noted, TestNavigator.ListWords);

            // No words of the app's for a heading: the item window's own (AX-7.3c, every refusal says why).
            window.ShowLevel("heading");
            noted.Clear();
            window.PressSpace();
            AssertRefused("Space on a heading", window, noted, TestNavigator.NothingHere);
        });
    }

    /// <summary>
    /// Options, Say why a command is refused, off in the window (AX-7.3c): the refused sound alone is heard, the words are
    /// not spoken, and the record of what was said (the automation channel's, axKit Tools') still has them, marked as
    /// not spoken.
    /// </summary>
    [Fact]
    public void With_the_switch_off_a_refusal_is_its_sound_alone_and_the_record_keeps_why_as_not_spoken()
    {
        var raised = typeof(EventDoor).Assembly.GetType("AxKit.Forms.Announcer")!.GetEvent("Raised", BindingFlags.Static | BindingFlags.Public)!;
        OnWindowThread((window, noted) =>
        {
            var heard = new List<string>();
            var threadId = Environment.CurrentManagedThreadId;
            Action<string, bool> listen = (text, _) =>
            {
                if (Environment.CurrentManagedThreadId == threadId)
                {
                    heard.Add(text);
                }
            };
            raised.GetAddMethod()!.Invoke(null, [listen]);
            try
            {
                SwitchOf(window).On = false;
                window.PressF2();
                Assert.Equal([EventKind.Refused, EventKind.Refused], noted.Select(e => e.Kind));
                Assert.DoesNotContain(Said(window), s => s.Text == TestNavigator.RenameWords);
                Assert.Equal("Not spoken: " + TestNavigator.RenameWords, Assert.Single(heard));

                // On again: spoken, and recorded as it is said (the window never shown keeps it for its activation).
                SwitchOf(window).On = true;
                noted.Clear();
                window.PressF2();
                AssertRefused("F2 with the switch on again", window, noted, TestNavigator.RenameWords);
            }
            finally
            {
                raised.GetRemoveMethod()!.Invoke(null, [listen]);
            }
        });
    }

    [Fact]
    public void A_Shift_key_on_a_row_that_cannot_be_selected_and_reaches_none_is_refused_and_nothing_moves()
    {
        OnWindowThread((window, noted) =>
        {
            var down = CommandNamed(window, "Select to the next item");
            var up = CommandNamed(window, "Select to the previous item");

            // On the heading, whose next row is a list: no row of the range can be selected, so the key is refused as
            // Space is there, with the item window's own words where the app has none for a heading; nothing moves.
            down.Run();
            Assert.Equal(0, window.At);
            AssertRefused("Shift+Down on a heading before a list", window, noted, TestNavigator.NothingHere);

            // On the list, Shift+Up onto the heading: refused with the list's words, interrupting, and the row stays.
            window.ShowLevel("list");
            noted.Clear();
            up.Run();
            Assert.Equal(1, window.At);
            AssertRefused("Shift+Up on a list onto a heading", window, noted, TestNavigator.ListWords);
        });
    }

    [Fact]
    public void A_Shift_key_that_moves_onto_a_row_that_cannot_be_selected_says_the_apps_words_after_the_move_without_interrupting()
    {
        OnWindowThread((window, noted) =>
        {
            var down = CommandNamed(window, "Select to the next item");
            window.ShowLevel("list");
            noted.Clear();

            // From the list onto the item, which the range selects: its sound, and no words.
            var said = Said(window).Count;
            down.Run();
            Assert.Equal(2, window.At);
            Assert.Contains(noted, e => e.Kind == EventKind.RowSelected);
            Assert.DoesNotContain(noted, e => e.Kind is EventKind.Said or EventKind.Refused);
            Assert.Equal(said, Said(window).Count);

            // On onto the remote list: the range reaches the item, selected already, so nothing flips; the key moves as
            // always and the list's words follow the move, once and without interrupting.
            noted.Clear();
            down.Run();
            Assert.Equal(3, window.At);
            Assert.DoesNotContain(noted, e => e.Kind is EventKind.RowSelected or EventKind.RowDeselected or EventKind.Refused);
            var words = Assert.Single(noted, e => e.Kind == EventKind.Said);
            Assert.Equal(3, words.At);
            Assert.Equal((TestNavigator.ListWords, false), Said(window)[^1]);
        });
    }

    // ---- read off the sources ----

    private static IEnumerable<(string File, string[] Lines)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (!relative.Contains($"{separator}obj{separator}", StringComparison.Ordinal) && !relative.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
            {
                yield return (relative.Replace(separator, '/'), File.ReadAllLines(file));
            }
        }
    }

    /// <summary>A member's lines from its signature: to the end of its expression body (the first line ending in a semicolon), or to its closing brace.</summary>
    private static IEnumerable<string> MemberLines(string[] lines, int start)
    {
        var indent = lines[start][..(lines[start].Length - lines[start].TrimStart().Length)];
        var expression = lines[start].Contains("=>", StringComparison.Ordinal) || start + 1 >= lines.Length || lines[start + 1] != indent + "{";
        for (var i = start; i < lines.Length; i++)
        {
            yield return lines[i];
            if (expression ? lines[i].TrimEnd().EndsWith(';') : lines[i] == indent + "}")
            {
                yield break;
            }
        }
    }

    [GeneratedRegex(@"override (string\?|void) (EntryRefused|RenameRefused|RefusedName|NothingToSelect)\(")]
    private static partial Regex WordsGiver();

    /// <summary>Words said without the refused sound: the guard's words, a reason the app gave, "Working…", announced in place of refused.</summary>
    [GeneratedRegex(@"Announce\((why|refused|NoRowSaid\(\)|WorkingSaid|""Nothing selected""|""Working…"")\s*,")]
    private static partial Regex RefusalAnnounced();

    [Fact]
    public void No_app_raises_a_kind_where_it_only_gives_the_item_window_its_words()
    {
        var offenders = new List<string>();
        foreach (var (file, lines) in Sources())
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (WordsGiver().IsMatch(lines[i]) && MemberLines(lines, i).FirstOrDefault(line => line.Contains("EventDoor.", StringComparison.Ordinal)) is { } raised)
                {
                    offenders.Add($"{file}:{i + 1}: {raised.Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "An app raises a kind where it gives the item window words, which the item window refuses with (its sound would play twice, or the kind would differ from window to window): " + string.Join("; ", offenders));
    }

    [Fact]
    public void Nothing_selected_and_the_refusals_of_the_item_window_are_said_one_way()
    {
        var offenders = new List<string>();
        foreach (var (file, lines) in Sources())
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                // An app's own copy of the guard of a command with no row: it is the item window's RefuseNoRow.
                var ownGuard = !file.StartsWith("src/AxKit.Forms/ItemForm", StringComparison.Ordinal)
                    && (line.Contains("Refuse(\"Nothing selected\")", StringComparison.Ordinal) || Regex.IsMatch(line, @"Announce\([^;]*""Nothing selected"""));
                if (ownGuard || (file.StartsWith("src/AxKit.Forms/ItemForm", StringComparison.Ordinal) && RefusalAnnounced().IsMatch(line)))
                {
                    offenders.Add($"{file}:{i + 1}: {line.Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A refusal said without the refused sound, or a window's own \"Nothing selected\" (ItemForm.RefuseNoRow is the one): " + string.Join("; ", offenders));
    }

    [Fact]
    public void The_check_finds_a_refusal_said_without_its_sound()
    {
        Assert.Matches(RefusalAnnounced(), "            Announce(why, true);");
        Assert.Matches(RefusalAnnounced(), "        Announce(NoRowSaid(), true);");
        Assert.Matches(RefusalAnnounced(), "        Announce(\"Working…\", true);");
        Assert.DoesNotMatch(RefusalAnnounced(), "        Announce(\"Sorted by \" + SortNames[choice], true);");
        Assert.Matches(WordsGiver(), "    protected override void NothingToSelect(ItemRow? row)");
        Assert.Matches(WordsGiver(), "    protected override string? EntryRefused(ItemRow row)");
        string[] body = ["    protected override string? RenameRefused(ItemRow row)", "    {", "        EventDoor.Raise(EventKind.Refused);", "        return \"No\";", "    }"];
        Assert.Contains(MemberLines(body, 0), line => line.Contains("EventDoor.", StringComparison.Ordinal));
        string[] expression = ["    protected override string? NothingToSelect(ItemRow? row) => null;", "", "    private void Other() => EventDoor.Raise(EventKind.Edge);"];
        Assert.DoesNotContain(MemberLines(expression, 0), line => line.Contains("EventDoor.", StringComparison.Ordinal));
    }

    /// <summary>
    /// axPreview's Ctrl+E starts another window through <see cref="WindowMenu.StartKept"/>: a start refused or failed is
    /// said in the window, with the app's name alone, and the failed start's log line holds Windows' error number, never
    /// the exception's text, which names the program's path and its folder.
    /// </summary>
    [Fact]
    public void Edit_in_the_viewer_says_a_start_that_did_not_happen_and_the_log_names_no_path()
    {
        Assert.Equal("axDown did not start", (string)typeof(TextEditorForm).GetMethod("NotStarted", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [Dispatch.AxDown])!);
        var start = SourceTexts.Member("src/AxKit.Forms/TextEditorForm.Viewer.cs", "private void StartOrSay(");
        Assert.Contains("WindowMenu.StartKept(verb, [path])", start, StringComparison.Ordinal);
        Assert.Contains("Announce(NotStarted(verb), true);", start, StringComparison.Ordinal);
        var edit = SourceTexts.Member("src/AxKit.Forms/TextEditorForm.Viewer.cs", "private void OpenInEditor()");
        Assert.DoesNotContain("WindowMenu.Start(", edit, StringComparison.Ordinal);
        var kept = SourceTexts.Member("src/AxKit.Forms/WindowMenu.cs", "public static Process? StartKept(");
        Assert.Contains("Log.Error($\"axKit {verb} could not be started: Windows error {ex.NativeErrorCode}\");", kept, StringComparison.Ordinal);
        Assert.DoesNotContain(", ex);", kept, StringComparison.Ordinal);
    }
}

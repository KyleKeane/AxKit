using AxPass.Core;

namespace AxPass.Tests;

/// <summary>
/// Nothing of a database reaches the window after the lock (docs/axPass/SPEC.md PW-4.3). The window waits for
/// KeePassXC's tool and for a backup's copy in one way, <c>PassForm.Tool</c>, which gives the answer only while
/// the window is as it was when the work was asked for: not locked since, not unlocked again, not pointed at
/// another database. Written by hand in each place, the comparison would be missing in some (the unlock itself, the
/// new database). Read off the sources, as <see cref="KeePassCliTextsTests"/> reads them: no wait of the window goes
/// around that one way.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class PassWindowTests
{
    private static IEnumerable<(string File, int Number, string Line)> Lines()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxPass");
        foreach (var file in Directory.GetFiles(folder, "*.cs"))
        {
            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                if (!line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    yield return (Path.GetFileName(file), number, line);
                }
            }
        }
    }

    [Fact]
    public void The_window_starts_work_off_its_thread_in_one_place()
    {
        var starts = Lines().Where(line => line.Line.Contains("Task.Run(", StringComparison.Ordinal)).ToList();
        var one = Assert.Single(starts);
        Assert.Equal("PassForm.cs", one.File);
        Assert.Equal("var result = await Task.Run(work);", one.Line.Trim());

        string[] otherWays = ["ThreadPool.", "new Thread(", "Task.Factory", ".ContinueWith(", "BackgroundWorker", ".ConfigureAwait(false)"];
        var offenders = Lines().Where(line => otherWays.Any(way => line.Line.Contains(way, StringComparison.Ordinal))).Select(line => $"{line.File}:{line.Number}").ToList();
        Assert.True(offenders.Count == 0, "Work off the window's thread started another way than PassForm.Tool, which is what drops an answer that comes after a lock (PW-4.3): " + string.Join(", ", offenders));
    }

    [Fact]
    public void Every_run_of_the_tool_and_every_backup_is_waited_for_through_the_one_way()
    {
        var offenders = Lines()
            .Where(line => line.Line.Contains("KeePassCli.Run(", StringComparison.Ordinal) || line.Line.Contains("Backups.Make(", StringComparison.Ordinal))
            .Where(line => !line.Line.Contains("await Tool(() => ", StringComparison.Ordinal))
            .Select(line => $"{line.File}:{line.Number}: {line.Line.Trim()}")
            .ToList();
        Assert.True(offenders.Count == 0, "KeePassXC's tool run, or a backup made, outside PassForm.Tool: its answer could reach the window after a lock (PW-4.3): " + string.Join("; ", offenders));
    }

    // ---- What belongs to a database is forgotten in one place ----

    /// <summary>The window's fields that belong to the database open: each is set back by <c>PassForm.ForgetDatabaseState</c>.</summary>
    private static readonly string[] OfTheDatabase = ["_password", "_tree", "_group", "_backedUp", "_binOn", "_binSeen", "_entries", "_reading", "_undo"];

    /// <summary>The window's own fields, which outlive a database: the settings, the menus, the timers, which database, the counts, the work running.</summary>
    private static readonly string[] OfTheWindow = ["_settings", "_menu", "_groupMenu", "_entryMenu", "_fieldMenu", "_lockTimer", "_clipboardTimer", "_clipboardSequence", "_database", "_busy", "_toolAsked", "_unlock", "_unlocksAsked", "_locks"];

    private const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly;

    /// <summary>
    /// The item window's fields that hold what a database showed: the rows and their marks, the key of the row the
    /// selection was on, the detail shown, which level they were of and whether the detail was asked for; set back by
    /// the lock's filling of the empty level, and the selection's marks by <c>ForgetDatabase</c>.
    /// </summary>
    private static readonly string[] ItemFormOfTheDatabase = ["_rows", "_markRows", "_rowKey", "_shown", "_lines", "_detailStale", "_detailLast", "_selectionLevel", "_filterLevel", "_unfiltered", "_selectionMade"];

    /// <summary>The item window's own fields, which outlive a database: its controls, its menus, the filter typed and the order chosen, the work running, and whether the line "New item" is being placed.</summary>
    private static readonly string[] ItemFormOfTheWindow = ["_split", "_status", "_nameLabel", "_placeLabel", "_listMenu", "_rowMenu", "_fieldMenu", "_context", "_menuOf", "_filter", "_sortItems", "_sortChoice", "_working", "_reads", "_reading", "_placingNewItem"];

    private static List<string> FieldsOf(Type type) =>
        [.. type.GetFields(Own).Where(field => !field.Name.Contains('<', StringComparison.Ordinal)).Select(field => field.Name).Order(StringComparer.Ordinal)];

    /// <summary>Every field of the window, and of the item window under it, is placed: of the database, or of the window. A new field fails here until it is placed, and one of the database is forgotten with the rest.</summary>
    [Fact]
    public void Every_field_of_the_window_is_placed_as_the_databases_or_the_windows()
    {
        Assert.Equal(OfTheDatabase.Concat(OfTheWindow).Order(StringComparer.Ordinal), FieldsOf(typeof(AxPass.PassForm)));
        Assert.Equal(ItemFormOfTheDatabase.Concat(ItemFormOfTheWindow).Order(StringComparer.Ordinal), FieldsOf(typeof(AxKit.Forms.ItemForm)));
    }

    /// <summary>A real window made on a thread of its own, as a window's thread is, and never shown; its failure is the test's.</summary>
    private static void OnWindowThread(Action<AxPass.PassForm> test)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var window = new AxPass.PassForm(null, new PassSettings(), null);
                // The window's own Say why a command is refused (AX-7.3c), on as a first start has it, whatever the user's bundle.json says.
                ((AxKit.Core.Events.RefusalWords)typeof(AxKit.Forms.AxKitForm).GetField("_refusalWords", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(window)!).On = true;
                test(window);
            }
            catch (Exception ex)
            {
                failure = ex;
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

    /// <summary>
    /// The lock forgets the database whole, the item window's state included, run for real (never on an object that
    /// was not made): a window is made, given the state of an open database (its fields, a selected entry, the rows
    /// and an entry's detail shown), and locked; afterwards each field is what it is with none open, nothing is
    /// selected, and no row or detail of the database is held. Lock, opening another database and an unlock that is
    /// made all go through the one place.
    /// </summary>
    [Fact]
    public void Locking_a_window_forgets_every_part_of_the_database()
    {
        OnWindowThread(window =>
        {
            var type = typeof(AxPass.PassForm);
            var item = typeof(AxKit.Forms.ItemForm);
            void Set(Type owner, string name, object? value) => owner.GetField(name, Own)!.SetValue(window, value);
            object? Get(Type owner, string name) => owner.GetField(name, Own)!.GetValue(window);

            var undo = type.GetField("_undo", Own)!;
            var steps = Get(type, "_undo")!;
            var stepType = undo.FieldType.GetGenericArguments()[0];
            undo.FieldType.GetMethod("Add")!.Invoke(steps, [System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(stepType)]);
            Set(type, "_database", @"C:\nowhere\test.kdbx");
            Set(type, "_password", "test-master-1");
            Set(type, "_tree", PassTree.Parse("Email/\r\nEmail/Gmail\r\n"));
            Set(type, "_group", "Email");
            Set(type, "_backedUp", true);
            Set(type, "_binOn", true);
            Set(type, "_binSeen", "Recycle Bin");
            ((Dictionary<string, AxKit.Core.ItemDocument>)Get(type, "_entries")!)["Email/Gmail"] = AxKit.Core.ItemDocument.Of([]);
            ((HashSet<string>)Get(type, "_reading")!).Add("Email/Gmail");

            var gmail = new AxKit.Forms.ItemRow(IsList: false, "Email/Gmail", "Gmail", "Gmail");
            Set(item, "_rows", new List<AxKit.Forms.ItemRow> { gmail });
            Set(item, "_markRows", (IReadOnlyList<AxKit.Core.MarkRow>)[new AxKit.Core.MarkRow("Email/Gmail", "Gmail")]);
            Set(item, "_rowKey", "Email/Gmail");
            var line = new AxKit.Forms.ItemDetailLine("User name: someone");
            Set(item, "_shown", new AxKit.Forms.ItemDetail("Gmail", "Email/Gmail", null, [line]));
            Set(item, "_lines", new List<(int Field, AxKit.Forms.ItemDetailLine Line)> { (-1, line) });
            var selection = (AxKit.Forms.ListSelection)item.GetProperty("Selection", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(window)!;
            var marks = (AxKit.Core.Marks)typeof(AxKit.Forms.ListSelection).GetField("_marks", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(selection)!;
            marks.All([new AxKit.Core.MarkRow("Email/Gmail", "Gmail")]);
            Assert.Equal(1, selection.Count);

            // The one place alone: the database's fields and the selection (without its Selection.Clear the
            // selection stays here, tried; the lock's filling below would clear it again, and hid that).
            type.GetMethod("ForgetDatabase", Own)!.Invoke(window, ["a test"]);
            Assert.Equal(0, selection.Count);
            Assert.Null(Get(type, "_password"));

            // Then the lock as the user makes it, the window holding the database again.
            Set(type, "_password", "test-master-1");
            marks.All([new AxKit.Core.MarkRow("Email/Gmail", "Gmail")]);
            type.GetMethod("Lock", Own)!.Invoke(window, null);

            Assert.Null(Get(type, "_password"));
            Assert.Null(Get(type, "_tree"));
            Assert.Equal(string.Empty, Get(type, "_group"));
            Assert.Equal(false, Get(type, "_backedUp"));
            Assert.Equal(false, Get(type, "_binOn"));
            Assert.Null(Get(type, "_binSeen"));
            Assert.Empty((System.Collections.IEnumerable)Get(type, "_entries")!);
            Assert.Empty((System.Collections.IEnumerable)Get(type, "_reading")!);
            Assert.Empty((System.Collections.IEnumerable)Get(type, "_undo")!);
            Assert.Equal(0, selection.Count);
            Assert.DoesNotContain(gmail, (IEnumerable<AxKit.Forms.ItemRow>)Get(item, "_rows")!);
            Assert.Empty((IEnumerable<AxKit.Core.MarkRow>)Get(item, "_markRows")!);
            Assert.Null(Get(item, "_rowKey"));
            Assert.NotEqual("Gmail", ((AxKit.Forms.ItemDetail)Get(item, "_shown")!).Name);
            Assert.DoesNotContain((List<(int Field, AxKit.Forms.ItemDetailLine Line)>)Get(item, "_lines")!, one => one.Line == line);
        });
    }

    /// <summary>
    /// The lock closes the door to axKit Tools (PW-4.6), run for real: a window with its door open to reading and
    /// control, locked from an open database and locked again when it is locked already, has its door closed each time,
    /// so that after the next unlock no program reads the database without the user opening the door again.
    /// </summary>
    [Fact]
    public void Locking_a_window_closes_its_door_to_axKit_Tools()
    {
        OnWindowThread(window =>
        {
            var type = typeof(AxPass.PassForm);
            var door = typeof(AxKit.Forms.AxKitForm).GetField("_sensitiveDoor", Own)!;
            var lockNow = type.GetMethod("Lock", Own)!;
            Assert.True(AxKit.Core.Dispatch.Of(AxKit.Core.Dispatch.AxPass).Sensitive);

            door.SetValue(window, (int)AxKit.Core.Mcp.ToolsAccess.ReadAndControl);
            type.GetField("_database", Own)!.SetValue(window, @"C:\nowhere\test.kdbx");
            type.GetField("_password", Own)!.SetValue(window, "test-master-1");
            lockNow.Invoke(window, null);
            Assert.Equal((int)AxKit.Core.Mcp.ToolsAccess.None, door.GetValue(window));

            // Locked already: the door closes all the same.
            type.GetField("_database", Own)!.SetValue(window, null);
            door.SetValue(window, (int)AxKit.Core.Mcp.ToolsAccess.Read);
            lockNow.Invoke(window, null);
            Assert.Equal((int)AxKit.Core.Mcp.ToolsAccess.None, door.GetValue(window));
        });
    }

    /// <summary>
    /// Opening another database and an unlock forget the database in hand, and the door to axKit Tools closes with it
    /// (PW-4.6), run for real: a window with its door open, given a database and then sent through the one place,
    /// has its door closed.
    /// </summary>
    [Fact]
    public void Forgetting_the_database_closes_the_door_to_axKit_Tools()
    {
        OnWindowThread(window =>
        {
            var type = typeof(AxPass.PassForm);
            var door = typeof(AxKit.Forms.AxKitForm).GetField("_sensitiveDoor", Own)!;
            door.SetValue(window, (int)AxKit.Core.Mcp.ToolsAccess.ReadAndControl);
            type.GetField("_database", Own)!.SetValue(window, @"C:\nowhere\test.kdbx");
            type.GetField("_password", Own)!.SetValue(window, "test-master-1");
            var forget = type.GetMethod("ForgetDatabase", Own)!;
            // True while a door was open, for the caller to say "axKit Tools closed" once; false with none open.
            Assert.Equal(true, forget.Invoke(window, ["another database opened"]));
            Assert.Equal((int)AxKit.Core.Mcp.ToolsAccess.None, door.GetValue(window));
            Assert.Equal(false, forget.Invoke(window, ["another database opened"]));
        });
    }

    /// <summary>
    /// PW-4.6: an unlock and another database say "axKit Tools closed" once when they closed a door the user had opened,
    /// and only then: the unlock in its one announcement after the level, another database (opened or made) after its
    /// notice, each on what its own close answered. Nowhere else, and never by a lock, which says "Locked".
    /// </summary>
    [Fact]
    public void An_unlock_and_another_database_say_once_that_axKit_Tools_closed()
    {
        Assert.Contains(Lines(), line => line.Line.Contains("private const string ToolsClosed = \"axKit Tools closed\";", StringComparison.Ordinal));

        var unlock = Member("PassForm.cs", "private async Task UnlockAsync(string database, string password)");
        Assert.Contains("var doorClosed = ForgetDatabase(DatabaseUnlocked);", unlock, StringComparison.Ordinal);
        Assert.Contains("AnnounceLevel(doorClosed ? ToolsClosed : null);", unlock, StringComparison.Ordinal);

        var opened = Member("PassForm.Commands.cs", "private void OpenDatabase(string path)");
        Assert.Contains("var doorClosed = ForgetDatabase(OtherDatabase);", opened, StringComparison.Ordinal);
        Assert.True(opened.IndexOf("ShowUnlock(null);", StringComparison.Ordinal) < opened.IndexOf("SayToolsClosedAfterNotice();", StringComparison.Ordinal), "OpenDatabase says it after the unlock notice.");

        var made = Member("PassForm.Commands.cs", "private void NewDatabase()");
        Assert.Contains("var doorClosed = CloseSensitiveDoorFor(OtherDatabase);", made, StringComparison.Ordinal);
        // Its first notice is not ByUser (the picker lies between), so the order is read from the notice's statement: the
        // call stands after its end, the member's last "});", and not inside it, where its answers' lambdas are.
        const string said = "SayToolsClosedAfterNotice();";
        static bool SaidAfterFirstNotice(string body)
        {
            var notice = body.IndexOf("ShowNotice(", StringComparison.Ordinal);
            var end = body.LastIndexOf("});", StringComparison.Ordinal);
            return notice >= 0 && notice < end && end < body.IndexOf(said, StringComparison.Ordinal);
        }

        Assert.True(SaidAfterFirstNotice(made), "NewDatabase says it after its first notice.");
        // The check itself: the same member with the call moved above its notice, or into the notice's statement, fails it.
        var without = made.Replace(said, string.Empty, StringComparison.Ordinal);
        Assert.False(SaidAfterFirstNotice(said + without));
        Assert.False(SaidAfterFirstNotice(without.Insert(without.LastIndexOf("});", StringComparison.Ordinal), said)));

        var users = Lines().Where(line => line.Line.Contains("ToolsClosed", StringComparison.Ordinal) && !line.Line.Contains("private ", StringComparison.Ordinal)).Select(line => line.File).ToList();
        Assert.Equal(["PassForm.Commands.cs", "PassForm.Commands.cs", "PassForm.cs", "PassForm.cs"], users.Order(StringComparer.Ordinal));
        Assert.DoesNotContain("ToolsClosed", Member("PassForm.cs", "private void Lock()"), StringComparison.Ordinal);
    }

    /// <summary>The calls a member makes, in their order: each name written just before an opening bracket, the keywords left out.</summary>
    private static List<(string Name, int At)> Calls(string body) =>
        [.. System.Text.RegularExpressions.Regex.Matches(body, @"\b(\w+)\s*\(")
            .Where(call => call.Groups[1].Value is not ("if" or "while" or "for" or "foreach" or "switch" or "using" or "return" or "nameof" or "catch"))
            .Select(call => (call.Groups[1].Value, call.Index))];

    /// <summary>The body of a member of a file of the window, from its opening brace to its closing one, its comments left out.</summary>
    private static string Member(string file, string declaration) =>
        System.Text.RegularExpressions.Regex.Replace(SourceTexts.Member("src/AxPass/" + file, declaration, bodyOnly: true), @"//[^\n]*", string.Empty);

    /// <summary>
    /// The door closes first in every lock and wherever the database is forgotten: Ctrl+L and the idle lock through
    /// Lock, Windows' lock and the computer's sleep through LockFromWindows, which closes it whether or not a database is
    /// open, and ForgetDatabase, which another database and an unlock go through. Read by the order of the calls.
    /// </summary>
    [Fact]
    public void Every_lock_closes_the_door_first()
    {
        Assert.Equal("CloseSensitiveDoorFor", Calls(Member("PassForm.cs", "private void Lock()"))[0].Name);
        Assert.Equal("CloseSensitiveDoorFor", Calls(Member("PassForm.cs", "private bool ForgetDatabase(string cause)"))[0].Name);

        // Windows' lock: the door's close is the first call of the work posted to the window's thread, and comes before
        // the question whether a database is open.
        var fromWindows = Member("PassForm.cs", "private void LockFromWindows(string reason)");
        var calls = Calls(fromWindows);
        Assert.Equal(["BeginInvoke", "CloseSensitiveDoorFor"], calls.Take(2).Select(call => call.Name));
        Assert.True(calls[1].At < fromWindows.IndexOf("_password is not null", StringComparison.Ordinal), "LockFromWindows closes the door before it asks whether a database is open.");
        Assert.Contains(calls, call => call.Name == "Lock");

        // The idle lock is Lock itself.
        Assert.Contains(Calls(Member("PassForm.cs", "private void LockWhenIdle()")), call => call.Name == "Lock");

        // A new database made from an open window: the door closes before the first notice that names the new one.
        var made = Member("PassForm.Commands.cs", "private void NewDatabase()");
        var closed = made.IndexOf("CloseSensitiveDoorFor(OtherDatabase);", StringComparison.Ordinal);
        Assert.True(closed >= 0 && closed < made.IndexOf("ShowNotice(", StringComparison.Ordinal), "NewDatabase closes the door before its first notice.");

        // Each call of the one place names a cause of the code's own, a constant of the window.
        var callers = Lines().Select(line => System.Text.RegularExpressions.Regex.Match(line.Line, @"\bForgetDatabase\((\w+)\);")).Where(match => match.Success).Select(match => match.Groups[1].Value).ToList();
        Assert.Equal(["DatabaseLocked", "DatabaseUnlocked", "OtherDatabase"], callers.Order(StringComparer.Ordinal));
        foreach (var cause in callers)
        {
            Assert.Contains(Lines(), line => line.Line.Contains($"private const string {cause} = \"", StringComparison.Ordinal));
        }
    }

    // ---- The locks of Windows' events and of the idle minutes, the copied password, the crash report ----

    /// <summary>
    /// Security rule SR-89: which of Windows' events lock the database is <see cref="PassLocks"/>' (the switches of the
    /// session away, by every name Windows has, and the computer's sleep), and the window hands each event's name to it
    /// and locks through LockFromWindows, subscribed from its showing.
    /// </summary>
    [Fact]
    public void Windows_lock_a_switch_away_a_disconnect_and_sleep_lock_the_database()
    {
        const string rule = "Security rule SR-89: axPass locks its database when Windows locks, the user switches away or disconnects, and when the computer sleeps";
        // The switches that lock are the ones that close a sensitive window's door, named once in McpRun (and pinned
        // there by CommandPayloadTests); here, every name Windows has is taken as McpRun takes it, and the rule's own
        // sentence stands as the fixed points, by Windows' names: Windows locks, the user switches away or disconnects,
        // the user signs out; never the unlock.
        foreach (var name in Enum.GetNames<Microsoft.Win32.SessionSwitchReason>())
        {
            Assert.True(PassLocks.OfSessionSwitch(name) == (AxKit.Core.Mcp.McpRun.SessionSwitchCloses(name) is null ? null : "Windows locked"), $"{rule}: the session switch {name} is taken wrongly.");
        }

        Assert.NotNull(PassLocks.OfSessionSwitch(nameof(Microsoft.Win32.SessionSwitchReason.SessionLock)));
        Assert.NotNull(PassLocks.OfSessionSwitch(nameof(Microsoft.Win32.SessionSwitchReason.ConsoleDisconnect)));
        Assert.NotNull(PassLocks.OfSessionSwitch(nameof(Microsoft.Win32.SessionSwitchReason.RemoteDisconnect)));
        Assert.NotNull(PassLocks.OfSessionSwitch(nameof(Microsoft.Win32.SessionSwitchReason.SessionLogoff)));
        Assert.Null(PassLocks.OfSessionSwitch(nameof(Microsoft.Win32.SessionSwitchReason.SessionUnlock)));

        // The change of power that locks is the one that closes a sensitive window's door, named once in McpRun too.
        foreach (var name in Enum.GetNames<Microsoft.Win32.PowerModes>())
        {
            Assert.True(PassLocks.OfPowerMode(name) == AxKit.Core.Mcp.McpRun.PowerModeCloses(name), $"{rule}: the change of power {name} is taken wrongly.");
        }

        Assert.True(PassLocks.OfPowerMode(nameof(Microsoft.Win32.PowerModes.Suspend)) == "the computer went to sleep", rule + ": the computer's sleep does not lock.");
        Assert.Null(PassLocks.OfPowerMode(nameof(Microsoft.Win32.PowerModes.Resume)));
        Assert.Null(PassLocks.OfPowerMode(nameof(Microsoft.Win32.PowerModes.StatusChange)));

        var shown = Member("PassForm.cs", "protected override void OnShown(EventArgs e)");
        Assert.True(shown.Contains("Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch;", StringComparison.Ordinal) && shown.Contains("Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerModeChanged;", StringComparison.Ordinal), rule + ": the window does not listen to Windows' events from its showing.");
        var session = Member("PassForm.cs", "private void OnSessionSwitch(");
        Assert.True(session.Contains("PassLocks.OfSessionSwitch(e.Reason.ToString()) is { } reason", StringComparison.Ordinal) && session.Contains("LockFromWindows(reason);", StringComparison.Ordinal), rule + ": OnSessionSwitch does not lock by PassLocks.OfSessionSwitch.");
        var power = Member("PassForm.cs", "private void OnPowerModeChanged(");
        Assert.True(power.Contains("PassLocks.OfPowerMode(e.Mode.ToString()) is { } reason", StringComparison.Ordinal) && power.Contains("LockFromWindows(reason);", StringComparison.Ordinal), rule + ": OnPowerModeChanged does not lock by PassLocks.OfPowerMode.");
    }

    /// <summary>
    /// Security rule SR-90: the idle minutes are over at the minute the user chose and not a millisecond before, never
    /// for Lock after: never (0) nor while Windows does not say the idle time; the window asks every 30 seconds from its
    /// showing, with Windows' idle time and the setting, and locks.
    /// </summary>
    [Fact]
    public void The_database_locks_after_the_idle_minutes_the_user_chose()
    {
        const string rule = "Security rule SR-90: axPass locks its database after the idle minutes the user chose in Options (Lock after)";
        Assert.True(PassLocks.IdleOver(5 * 60_000, 5), rule + ": five idle minutes of five do not lock.");
        Assert.True(PassLocks.IdleOver(6 * 60_000, 5), rule + ": six idle minutes of five do not lock.");
        Assert.True(PassLocks.IdleOver(100_000L * 60_000, 100_000), rule + ": a long setting is counted wrongly.");
        Assert.False(PassLocks.IdleOver(5 * 60_000 - 1, 5), rule + ": the lock comes before the minutes are over.");
        Assert.False(PassLocks.IdleOver(long.MaxValue, 0), rule + ": Lock after: never locks.");
        Assert.False(PassLocks.IdleOver(-1, 5), rule + ": an idle time Windows did not say locks.");

        var idle = Member("PassForm.cs", "private void LockWhenIdle()");
        var asked = idle.IndexOf("PassLocks.IdleOver(User32.IdleMilliseconds(), _settings.LockMinutes)", StringComparison.Ordinal);
        Assert.True(asked >= 0 && Calls(idle).Any(call => call.Name == "Lock" && call.At > asked), rule + ": LockWhenIdle does not lock by PassLocks.IdleOver with Windows' idle time and the setting.");
        Assert.True(Lines().Any(line => line.File == "PassForm.cs" && line.Line.Trim() == "_lockTimer.Tick += (_, _) => LockWhenIdle();")
            && Member("PassForm.cs", "protected override void OnShown(EventArgs e)").Contains("_lockTimer.Start();", StringComparison.Ordinal), rule + ": the idle lock's timer is not asked from the window's showing.");
    }

    /// <summary>
    /// Security rule SR-84: a copied password leaves the clipboard 30 seconds later, at a lock and at the close, unless
    /// something else was copied meanwhile. The decisions are pure (the seconds, and whether the clipboard still holds the
    /// copy, by its sequence numbers); the real window, never shown, has its timer at those seconds and a lock clears
    /// what it holds; the wiring is read off the sources. The window is given a sequence number the clipboard does not
    /// have, so that nothing on the computer's clipboard is touched.
    /// </summary>
    [Fact]
    public void A_copied_password_leaves_the_clipboard_after_30_seconds_at_a_lock_and_at_the_close()
    {
        const string rule = "Security rule SR-84: A password axPass copies is taken off the clipboard after 30 seconds, at a lock and at the close, unless something else was copied meanwhile";
        Assert.True(PassLocks.ClipboardSeconds == 30, rule + ": the seconds are not 30.");
        Assert.True(AxKit.Forms.PrivateClipboard.StillHolds(7, 7), rule + ": the copy is not taken for still there.");
        Assert.False(AxKit.Forms.PrivateClipboard.StillHolds(7, 8), rule + ": a later copy is taken for axPass's.");

        OnWindowThread(window =>
        {
            var type = typeof(AxPass.PassForm);
            var timer = (System.Windows.Forms.Timer)type.GetField("_clipboardTimer", Own)!.GetValue(window)!;
            Assert.True(timer.Interval == 30_000, rule + ": the window's clipboard timer is not 30 seconds.");

            type.GetField("_database", Own)!.SetValue(window, @"C:\nowhere\test.kdbx");
            type.GetField("_password", Own)!.SetValue(window, "test-master-1");
            type.GetField("_clipboardSequence", Own)!.SetValue(window, (uint?)unchecked(AxKit.Forms.PrivateClipboard.Sequence + 0x40000000u));
            timer.Start();
            type.GetMethod("Lock", Own)!.Invoke(window, null);
            Assert.True(type.GetField("_clipboardSequence", Own)!.GetValue(window) is null && !timer.Enabled, rule + ": a lock does not clear the copied password.");
        });

        Assert.True(Lines().Any(line => line.File == "PassForm.cs" && line.Line.Trim() == "_clipboardTimer.Tick += (_, _) => ClearCopiedPassword();"), rule + ": the clipboard timer's tick does not clear it.");
        var copy = Member("PassForm.Commands.cs", "private void CopyPassword()");
        var copied = copy.IndexOf("_clipboardSequence = PrivateClipboard.Copy(", StringComparison.Ordinal);
        Assert.True(copied >= 0 && copy.IndexOf("_clipboardTimer.Start();", StringComparison.Ordinal) > copied, rule + ": a copy does not start the timer after it is on the clipboard.");
        Assert.True(Calls(Member("PassForm.cs", "protected override void OnFormClosing(FormClosingEventArgs e)")).Any(call => call.Name == "ClearCopiedPassword"), rule + ": the close does not clear it.");
        Assert.True(Member("PassForm.Commands.cs", "private void ClearCopiedPassword()").Contains("PrivateClipboard.ClearIfUnchanged(sequence);", StringComparison.Ordinal), rule + ": the clear does not ask whether the clipboard still holds the copy.");
        Assert.True(SourceTexts.Member("src/AxKit.Forms/PrivateClipboard.cs", "public static bool ClearIfUnchanged(uint sequence)", bodyOnly: true).Contains("if (!StillHolds(sequence, GetClipboardSequenceNumber()))", StringComparison.Ordinal), rule + ": ClearIfUnchanged does not ask StillHolds.");
    }

    /// <summary>
    /// The problems of axPass's entry point against security rule SR-85: its first statement asks the shared piece
    /// (<c>AxKit.Core/CrashReport</c>, moved there unchanged from this entry point), before anything of the window or the
    /// settings is made.
    /// </summary>
    private static List<string> NoHeapProblems(string source)
    {
        var run = System.Text.RegularExpressions.Regex.Replace(SourceTexts.MemberOfText(source.ReplaceLineEndings("\n"), "public static void Run(string[] args)", bodyOnly: true), @"//[^\n]*", string.Empty);
        var first = run.Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line.Length > 0 && line != "{");
        return first == "CrashReport.LeaveHeapOut();" ? [] : ["Run does not ask CrashReport.LeaveHeapOut() first"];
    }

    /// <summary>
    /// The problems of the shared piece: its one statement asks WerSetFlags with the flag that leaves the heap out, the
    /// flag is Windows' value, the call goes to kernel32.
    /// </summary>
    private static List<string> PieceProblems(string source)
    {
        source = source.ReplaceLineEndings("\n");
        var problems = new List<string>();
        var body = System.Text.RegularExpressions.Regex.Replace(SourceTexts.MemberOfText(source, "public static void LeaveHeapOut()", bodyOnly: true), @"//[^\n]*", string.Empty);
        if (!body.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && line != "{" && line != "}").SequenceEqual(["WerSetFlags(WerFaultReportingFlagNoHeap);"]))
        {
            problems.Add("LeaveHeapOut does not ask WerSetFlags(WerFaultReportingFlagNoHeap) alone");
        }

        if (!source.Contains("private const uint WerFaultReportingFlagNoHeap = 0x1;", StringComparison.Ordinal))
        {
            problems.Add("WerFaultReportingFlagNoHeap is not WER_FAULT_REPORTING_FLAG_NOHEAP, 0x1");
        }

        if (!System.Text.RegularExpressions.Regex.IsMatch(source, @"\[System\.Runtime\.InteropServices\.DllImport\(""kernel32\.dll""\)\]\n\s*private static extern int WerSetFlags\(uint flags\);"))
        {
            problems.Add("WerSetFlags is not kernel32's");
        }

        return problems;
    }

    [Fact]
    public void AxPass_asks_Windows_to_leave_its_heap_out_of_a_crash_report()
    {
        const string rule = "Security rule SR-85: axPass asks Windows to leave the heap out of its crash report";
        var problems = NoHeapProblems(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxPass", "AxPassApp.cs")))
            .Concat(PieceProblems(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Core", "CrashReport.cs")))).ToList();
        Assert.True(problems.Count == 0, rule + ": " + string.Join("; ", problems));

        // Planted: the call gone, the call after the window's start.
        Assert.Empty(NoHeapProblems("public static class A\n{\n    public static void Run(string[] args)\n    {\n        // why\n        CrashReport.LeaveHeapOut();\n        AppHost.Run(args);\n    }\n}\n"));
        Assert.Equal(["Run does not ask CrashReport.LeaveHeapOut() first"], NoHeapProblems("public static class A\n{\n    public static void Run(string[] args)\n    {\n        AppHost.Run(args);\n    }\n}\n"));
        Assert.Equal(["Run does not ask CrashReport.LeaveHeapOut() first"], NoHeapProblems("public static class A\n{\n    public static void Run(string[] args)\n    {\n        AppHost.Run(args);\n        CrashReport.LeaveHeapOut();\n    }\n}\n"));

        // Planted in the piece: another flag, another statement first, another library.
        const string piece = "public static class CrashReport\n{\n    public static void LeaveHeapOut()\n    {\n        // why\n        WerSetFlags(WerFaultReportingFlagNoHeap);\n    }\n\n    private const uint WerFaultReportingFlagNoHeap = 0x1;\n\n    [System.Runtime.InteropServices.DllImport(\"kernel32.dll\")]\n    private static extern int WerSetFlags(uint flags);\n}\n";
        Assert.Empty(PieceProblems(piece));
        Assert.Equal(["WerFaultReportingFlagNoHeap is not WER_FAULT_REPORTING_FLAG_NOHEAP, 0x1"], PieceProblems(piece.Replace("0x1;", "0x4;", StringComparison.Ordinal)));
        Assert.Equal(["LeaveHeapOut does not ask WerSetFlags(WerFaultReportingFlagNoHeap) alone"], PieceProblems(piece.Replace("        WerSetFlags(", "        Log.Info(\"a\");\n        WerSetFlags(", StringComparison.Ordinal)));
        Assert.Equal(["WerSetFlags is not kernel32's"], PieceProblems(piece.Replace("kernel32.dll", "wer.dll", StringComparison.Ordinal)));
    }

    // ---- What axKit Tools may do in the window, and what the log keeps (PW-4.6) ----

    /// <summary>The five menu lines that copy a user name or a password or open an entry's URL are never for axKit Tools; the Enter key's copy is a key alone, in no menu.</summary>
    [Fact]
    public void Every_copy_and_url_line_of_a_menu_is_never_for_axKit_Tools()
    {
        var lines = Lines().Where(line => line.File == "PassForm.cs").Where(line => line.Line.Contains(", CopyUserName", StringComparison.Ordinal) || line.Line.Contains(", CopyPassword", StringComparison.Ordinal) || line.Line.Contains(", OpenEntryUrl", StringComparison.Ordinal)).ToList();
        var menus = lines.Where(line => !line.Line.TrimStart().StartsWith("AddKey(", StringComparison.Ordinal)).ToList();
        Assert.Equal(5, menus.Count);
        Assert.All(menus, line => Assert.Contains("CommandPalette.NeverForAxKitTools(", line.Line, StringComparison.Ordinal));
        Assert.Single(lines, line => line.Line.TrimStart().StartsWith("AddKey(", StringComparison.Ordinal));

        // And in the menus the real window builds: every item that copies or opens the URL, in the menu bar and in
        // every menu the window holds, is never for axKit Tools.
        OnWindowThread(window =>
        {
            var roots = new List<System.Windows.Forms.ToolStripItem>();
            if (window.MainMenuStrip is { } bar)
            {
                roots.AddRange(bar.Items.Cast<System.Windows.Forms.ToolStripItem>());
            }

            foreach (var type in new[] { typeof(AxPass.PassForm), typeof(AxKit.Forms.ItemForm) })
            {
                foreach (var field in type.GetFields(Own))
                {
                    switch (field.GetValue(window))
                    {
                        case System.Windows.Forms.ToolStrip strip:
                            roots.AddRange(strip.Items.Cast<System.Windows.Forms.ToolStripItem>());
                            break;
                        case System.Windows.Forms.ToolStripItem one:
                            roots.Add(one);
                            break;
                    }
                }
            }

            var copies = new HashSet<System.Windows.Forms.ToolStripMenuItem>();
            void Walk(System.Windows.Forms.ToolStripItem item)
            {
                if (item is not System.Windows.Forms.ToolStripMenuItem menuItem)
                {
                    return;
                }

                var text = (menuItem.Text ?? string.Empty).Replace("&", string.Empty, StringComparison.Ordinal);
                if (text.StartsWith("Copy user name", StringComparison.Ordinal) || text.StartsWith("Copy password", StringComparison.Ordinal) || text.StartsWith("Open URL", StringComparison.Ordinal))
                {
                    copies.Add(menuItem);
                }

                foreach (System.Windows.Forms.ToolStripItem child in menuItem.DropDownItems)
                {
                    Walk(child);
                }
            }

            roots.ForEach(Walk);
            Assert.True(copies.Count >= 5, $"Only {copies.Count} items that copy or open the URL were found in the window's menus.");
            Assert.All(copies, item => Assert.False(AxKit.Forms.CommandPalette.ForAxKitTools(item), $"{item.Text} is for axKit Tools."));
        });
    }

    /// <summary>
    /// A password never stands on the tool's command line, which other programs of the user can read while the tool
    /// runs: it goes on the input alone. No call that builds the command line (<c>KeePassCli.On</c>, and the options
    /// and the rest of <c>Cli</c> and <c>Ran</c>) takes the master password or a new password.
    /// </summary>
    [Fact]
    public void No_password_is_put_on_the_tool_s_command_line()
    {
        string[] passwords = ["password", "_password", "typed", "first", "again"];
        var offenders = new List<string>();
        foreach (var (file, number, line) in Lines())
        {
            foreach (var call in new[] { "KeePassCli.On(", "await Cli(", "await Ran(" })
            {
                for (var at = line.IndexOf(call, StringComparison.Ordinal); at >= 0; at = line.IndexOf(call, at + 1, StringComparison.Ordinal))
                {
                    var arguments = Arguments(line, at + call.Length);
                    // Cli and Ran take the input fourth: the command line is the first three.
                    var commandLine = call == "KeePassCli.On(" ? arguments : arguments.Take(3).ToList();
                    if (commandLine.Any(argument => passwords.Any(password => System.Text.RegularExpressions.Regex.IsMatch(argument, $@"(?<![\w.]){password}\b"))))
                    {
                        offenders.Add($"{file}:{number}: {line.Trim()}");
                    }
                }
            }
        }

        Assert.True(offenders.Count == 0, "A password on the tool's command line: " + string.Join("; ", offenders));
        Assert.Contains(Lines(), line => line.Line.Contains("[password, .. input ?? []]", StringComparison.Ordinal));
    }

    /// <summary>The arguments of a call on one line, from just after its opening bracket, split at the commas of its own depth.</summary>
    private static List<string> Arguments(string line, int start)
    {
        var arguments = new List<string>();
        var depth = 0;
        var from = start;
        for (var i = start; i < line.Length; i++)
        {
            var c = line[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                if (depth == 0)
                {
                    arguments.Add(line[from..i]);
                    return arguments;
                }

                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                arguments.Add(line[from..i]);
                from = i + 1;
            }
        }

        arguments.Add(line[from..]);
        return arguments;
    }

    /// <summary>
    /// The log of axPass has fixed words and the tool's exit code, never the tool's own words (<c>CliResult.Why</c>),
    /// which can name an entry, a group or the database: no statement that writes the log takes them, the window base's
    /// <c>Fail</c> among them, which writes its message to the log as well as showing it.
    /// </summary>
    [Fact]
    public void The_log_never_takes_the_tool_s_words()
    {
        var offenders = new List<string>();
        foreach (var file in Lines().Select(line => line.File).Distinct())
        {
            var text = string.Join("\n", Lines().Where(line => line.File == file).Select(line => line.Line));
            foreach (System.Text.RegularExpressions.Match call in System.Text.RegularExpressions.Regex.Matches(text, @"\bLog\.\w+\(|(?<!void )\bFail\("))
            {
                var end = text.IndexOf(';', call.Index);
                var statement = text[call.Index..(end < 0 ? text.Length : end)];
                if (statement.Contains("Why", StringComparison.Ordinal))
                {
                    offenders.Add($"{file}: {statement.Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A statement that writes the log takes the tool's words: " + string.Join("; ", offenders));
        Assert.Contains(Lines(), line => line.Line.Contains("KeePassXC's tool ended with code {result.ExitCode}", StringComparison.Ordinal));
    }

    /// <summary>
    /// Undo and Move to a group change the database as Delete does, and a run of them through axKit Tools asks the user
    /// first: every item of either label, in every menu, is marked Act.
    /// </summary>
    [Fact]
    public void Undo_and_move_ask_the_user_before_a_tool_s_run()
    {
        foreach (var name in new[] { "\"&Undo\"", "\"Move to a gr&oup...\"" })
        {
            var items = Lines().Where(line => line.Line.Contains(name, StringComparison.Ordinal)).ToList();
            Assert.True(items.Count > 0, $"No command {name} in axPass's window.");
            Assert.All(items, item => Assert.True(item.Line.Contains("CommandMark.Act", StringComparison.Ordinal), $"{item.File}:{item.Number} makes {name} without the mark Act."));
        }
    }

    /// <summary>The three ways a database goes from the window each forget it whole, through the one place; the selection and a copied password with it.</summary>
    [Fact]
    public void Lock_another_database_and_an_unlock_forget_the_database_in_the_one_place()
    {
        var text = string.Join("\n", Lines().Select(line => line.Line));
        Assert.True(Lines().Count(line => System.Text.RegularExpressions.Regex.IsMatch(line.Line.Trim(), @"^(var doorClosed = )?ForgetDatabase\(\w+\);$")) >= 3, "Lock, OpenDatabase and the made unlock each call ForgetDatabase.");
        Assert.Contains("ForgetDatabaseState();\n        Selection.Clear();\n        ClearCopiedPassword();", text, StringComparison.Ordinal);
        Assert.DoesNotContain(Lines(), line => line.Line.Trim() == "_undo.Clear();" && !line.File.Equals("PassForm.cs", StringComparison.Ordinal));
    }

    // ---- A row of two or more entries of one name (PW-6.8) ----

    /// <summary>
    /// A row that stands for two or more entries of one name says so and acts on neither, run for real on a window
    /// never shown: an unlocked database (its fields given, never a real one) whose group Email holds Gmail three times
    /// and Work once. The row's words and the level's count; the detail pane's one line, with no field and no read
    /// started, also when the fields of the path were read before the others appeared; Space, F2, the copies, Open
    /// URL, Move to a group (at Ctrl+M and again at the group chosen), Delete, a change of a field and of the password
    /// (at Enter and again at the password typed), a rename and Ctrl+Z each refused with the refused sound, and none of
    /// them asks KeePassXC's tool for anything (<c>_toolAsked</c>, counted on the first line of <c>Ran</c> and of
    /// <c>ReadEntry</c>, so that this holds where KeePassXC is not installed too). A run through axKit Tools runs these
    /// same commands. Work, beside it, is an entry like any other, and is not renamed onto Gmail's title.
    /// </summary>
    [Fact]
    public void A_row_of_entries_of_one_name_says_so_and_every_command_on_it_is_refused()
    {
        var refusals = new List<AxKit.Core.Events.EventKind>();
        var noted = typeof(AxKit.Forms.EventDoor).GetEvent("Noted", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetAddMethod(nonPublic: true)!;
        var removeNoted = typeof(AxKit.Forms.EventDoor).GetEvent("Noted", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetRemoveMethod(nonPublic: true)!;
        var muted = AxKit.Forms.EventDoor.Muted;
        OnWindowThread(window =>
        {
            var windowThread = Environment.CurrentManagedThreadId;
            Action<AxKit.Core.Events.EventKind> listen = kind =>
            {
                if (Environment.CurrentManagedThreadId == windowThread && kind == AxKit.Core.Events.EventKind.Refused)
                {
                    refusals.Add(kind);
                }
            };
            var type = typeof(AxPass.PassForm);
            var item = typeof(AxKit.Forms.ItemForm);
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            void Set(string name, object? value) => type.GetField(name, Own)!.SetValue(window, value);
            object? Get(string name) => type.GetField(name, Own)!.GetValue(window);
            object? Call(string name, params object?[] arguments) => type.GetMethod(name, Any, arguments.Select(argument => argument!.GetType()).ToArray()) is { } method
                ? method.Invoke(window, arguments)
                : type.GetMethod(name, Any)!.Invoke(window, arguments);
            int Asked() => (int)type.GetField("_toolAsked", Own)!.GetValue(window)!;

            // Refused, with the refused sound (the door notes its sound and, from Refuse, its words too), and nothing asked of the tool.
            void Refused(string what, Action command)
            {
                refusals.Clear();
                var asked = Asked();
                command();
                Assert.True(refusals.Count > 0, $"{what} on the row of three entries named Gmail was not refused with the refused sound.");
                Assert.True(Asked() == asked, $"{what} asked KeePassXC's tool for something on the row of three entries named Gmail.");
            }

            AxKit.Forms.EventDoor.Muted = true;
            noted.Invoke(null, [listen]);
            try
            {
                Set("_database", @"C:\nowhere\test.kdbx");
                Set("_password", "test-master-1");
                Set("_tree", PassTree.Parse("Email/\r\nEmail/Gmail\r\nEmail/Gmail\r\nEmail/Gmail\r\nEmail/Work\r\n"));
                Set("_group", "Email");
                var show = "Title: Gmail\r\nUserName: sam\r\nPassword: PROTECTED\r\nURL: https://mail.example.com\r\nNotes: \r\n";
                // Read before the other two appeared (KeePassXC's own window): kept, and never shown on the row.
                ((Dictionary<string, AxKit.Core.ItemDocument>)Get("_entries")!)["Email/Gmail"] = EntryFields.Parse(show);
                item.GetMethod("Fill", Any, [typeof(string)])!.Invoke(window, ["Email/Gmail"]);

                var rows = (List<AxKit.Forms.ItemRow>)item.GetField("_rows", Any)!.GetValue(window)!;
                var gmail = rows.Single(row => row.Key == "Email/Gmail");
                var work = rows.Single(row => row.Key == "Email/Work");
                Assert.Equal(PassTwins.RowText("Gmail", 3), gmail.Label);
                Assert.Equal("Gmail, 3 entries of this name", gmail.Label);
                Assert.Equal("Work", work.Label);
                var level = type.GetMethod("ReadLevel", Own)!.Invoke(window, null)!;
                Assert.Equal("Email, 4 items", (string)level.GetType().GetField("Item2")!.GetValue(level)!);

                var askedBefore = Asked();
                var detail = (AxKit.Forms.ItemDetail)type.GetMethod("DetailOf", Own)!.Invoke(window, [gmail])!;
                Assert.Null(detail.Document);
                Assert.Null(detail.Source);
                Assert.Equal([PassTwins.Detail("Gmail", 3, "F5")], detail.Lines.Select(line => line.Label));
                Assert.True(Asked() == askedBefore, "The detail of the row of entries of one name started a read.");

                Assert.False((bool)type.GetMethod("CanSelectRow", Own)!.Invoke(window, [gmail])!);
                Assert.True((bool)type.GetMethod("CanSelectRow", Own)!.Invoke(window, [work])!);

                Refused("Space", () => item.GetMethod("SelectRow", Any)!.Invoke(window, null));
                // F2: the words are the app's, the refusal the item window's (its RenameSelected on the row you are on).
                Assert.Equal(PassTwins.Refused("Gmail", 3, "F5"), (string?)type.GetMethod("RenameRefused", Own)!.Invoke(window, [gmail]));
                Refused("F2", () => item.GetMethod("RenameSelected", Any)!.Invoke(window, null));
                Refused("Copy password", () => Call("CopyPassword"));
                Refused("Copy user name", () => Call("CopyUserName"));
                Refused("Open URL", () => Call("OpenEntryUrl"));
                Refused("Move to a group", () => Call("MoveEntry"));
                // The answer of a question asked while the row was one entry's: asked again where it is taken.
                Refused("The group chosen for Move to a group", () => Call("MoveTo", gmail.Tag, "Other"));
                Refused("Delete", () => type.GetMethod("DeleteRow", Own)!.Invoke(window, [gmail]));
                Refused("A rename", () => type.GetMethod("RenameItem", Own)!.Invoke(window, [gmail, "Gmail personal"]));
                var fields = EntryFields.Parse(show);
                Refused("A change of a field", () => type.GetMethod("SaveFields", Own)!.Invoke(window, [new AxKit.Forms.ItemDetail("Fields of Gmail", "Email/Gmail", fields, [], "Email/Gmail"), fields.WithValue(1, System.Text.Json.Nodes.JsonValue.Create("sam2")), "UserName: sam2", 1]));
                Refused("A change of the password", () => Assert.Equal(true, type.GetMethod("ChangeSpecial", Own)!.Invoke(window, [gmail, 2, fields.Fields[2]])));
                Refused("The password typed for it", () => Call("SetPassword", gmail.Tag, "test-entry-1"));
                Assert.False((bool)typeof(AxKit.Forms.AxKitForm).GetProperty("NoticeOpen", Any)!.GetValue(window)!, "A notice opened on the row of entries of one name.");

                // Ctrl+Z of a step that reaches Email/Gmail by its path (a rename kept before the others appeared): said once and passed over.
                var callType = type.GetNestedType("Call", System.Reflection.BindingFlags.NonPublic)!;
                var stepType = type.GetNestedType("Step", System.Reflection.BindingFlags.NonPublic)!;
                var calls = Array.CreateInstance(callType, 1);
                calls.SetValue(Activator.CreateInstance(callType, [KeePassCliTexts.Edit, new[] { KeePassCliTexts.TitleOption, "Old" }, new[] { "Email/Gmail" }]), 0);
                var undo = Get("_undo")!;
                undo.GetType().GetMethod("Add")!.Invoke(undo, [Activator.CreateInstance(stepType, ["Renamed Gmail", calls, "Email/Gmail", null])]);
                Refused("Ctrl+Z", () => Call("Undo"));
                Assert.Empty((System.Collections.IEnumerable)undo);

                // Work, beside it, is an entry like any other: selected, and given to a command.
                item.GetMethod("Fill", Any, [typeof(string)])!.Invoke(window, ["Email/Work"]);
                refusals.Clear();
                Assert.Equal(work.Tag, Call("SelectedEntry"));
                Assert.Empty(refusals);

                // Not renamed onto a title the group holds (the tool would take it without a word and make twins): F2's
                // box keeps open with New entry's words, and the Title field's rename asks nothing of the tool.
                var renameRefused = type.GetMethod("RefusedName", Own)!;
                Assert.Equal("There is an entry called Gmail here already", renameRefused.Invoke(window, [work, "Gmail"]));
                Assert.Null(renameRefused.Invoke(window, [work, "Work"]));
                Assert.Null(renameRefused.Invoke(window, [work, "Work personal"]));
                Assert.Equal("A name cannot hold a slash: KeePassXC's tool reads it as a group", renameRefused.Invoke(window, [work, "a/b"]));
                var asked = Asked();
                type.GetMethod("RenameItem", Own)!.Invoke(window, [work, "Gmail"]);
                Assert.True(Asked() == asked, "Work was renamed onto Gmail's title.");
            }
            finally
            {
                removeNoted.Invoke(null, [listen]);
                AxKit.Forms.EventDoor.Muted = muted;
            }
        });
    }

    /// <summary>
    /// The fields kept of an entry are never shown under another entry's row (PW-6.8), run for real on a window never
    /// shown: a listing taken in drops the fields of every path it holds more than once, and of every path the
    /// listing before it held more than once (one of the two renamed in KeePassXC and F5 pressed: what was kept may
    /// be the other's), and keeps the rest. Every listing the window takes in goes through that one way, and Ctrl+Z
    /// reads an entry again only after a listing read after its runs. And Ctrl+Z of a move into a group that holds
    /// an entry of the name now moves nothing, says so and passes the step over.
    /// </summary>
    [Fact]
    public void Kept_fields_and_moves_back_never_reach_another_entry_of_the_name()
    {
        var muted = AxKit.Forms.EventDoor.Muted;
        OnWindowThread(window =>
        {
            var type = typeof(AxPass.PassForm);
            void Set(string name, object? value) => type.GetField(name, Own)!.SetValue(window, value);
            object? Get(string name) => type.GetField(name, Own)!.GetValue(window);
            var entries = (Dictionary<string, AxKit.Core.ItemDocument>)Get("_entries")!;
            var takeTree = type.GetMethod("TakeTree", Own)!;
            var kept = AxKit.Core.ItemDocument.Of([]);
            AxKit.Forms.EventDoor.Muted = true;
            try
            {
                Set("_database", @"C:\nowhere\test.kdbx");
                Set("_password", "test-master-1");
                Set("_tree", PassTree.Parse("Email/\r\nEmail/Bank one\r\nEmail/Work\r\n"));
                entries["Email/Bank one"] = kept;
                entries["Email/Work"] = kept;

                // A second Bank one arrived: its kept fields go, Work's stay.
                takeTree.Invoke(window, [PassTree.Parse("Email/\r\nEmail/Bank one\r\nEmail/Bank one\r\nEmail/Work\r\n")]);
                Assert.False(entries.ContainsKey("Email/Bank one"));
                Assert.True(entries.ContainsKey("Email/Work"));

                // Fields under the shared path (read while it was shared, by a read that began before): one of the two
                // renamed in KeePassXC, F5: they go too, since they may be the other's.
                entries["Email/Bank one"] = kept;
                takeTree.Invoke(window, [PassTree.Parse("Email/\r\nEmail/Bank one\r\nEmail/Bank two\r\nEmail/Work\r\n")]);
                Assert.False(entries.ContainsKey("Email/Bank one"));
                Assert.True(entries.ContainsKey("Email/Work"));

                // One entry's path before and after: kept.
                entries["Email/Bank one"] = kept;
                takeTree.Invoke(window, [PassTree.Parse("Email/\r\nEmail/Bank one\r\nEmail/Bank two\r\nEmail/Work\r\n")]);
                Assert.True(entries.ContainsKey("Email/Bank one"));

                // Ctrl+Z of Move to a group (Bank one moved from Email to Other), with an entry called Bank one in Email now.
                Set("_tree", PassTree.Parse("Email/\r\nEmail/Bank one\r\nOther/\r\nOther/Bank one\r\n"));
                var callType = type.GetNestedType("Call", System.Reflection.BindingFlags.NonPublic)!;
                var stepType = type.GetNestedType("Step", System.Reflection.BindingFlags.NonPublic)!;
                var calls = Array.CreateInstance(callType, 1);
                calls.SetValue(Activator.CreateInstance(callType, [KeePassCliTexts.Move, Array.Empty<string>(), new[] { "Other/Bank one", "Email" }]), 0);
                var undo = Get("_undo")!;
                undo.GetType().GetMethod("Add")!.Invoke(undo, [Activator.CreateInstance(stepType, ["Moved Bank one to Other", calls, "Email/Bank one", null])]);
                var asked = (int)Get("_toolAsked")!;
                type.GetMethod("Undo", Own)!.Invoke(window, null);
                Assert.True((int)Get("_toolAsked")! == asked, "Ctrl+Z moved Bank one back into a group that holds a Bank one.");
                Assert.Empty((System.Collections.IEnumerable)undo);
                Assert.Equal("Not undone: Moved Bank one to Other. There is an entry called Bank one in Email already", PassTwins.NotMovedBack("Moved Bank one to Other", "Bank one", "Email"));
            }
            finally
            {
                AxKit.Forms.EventDoor.Muted = muted;
            }
        });

        // Every listing goes through TakeTree: the tree is set nowhere else but where the database is forgotten.
        var sets = Lines().Where(line => System.Text.RegularExpressions.Regex.IsMatch(line.Line, @"\b_tree\s*=[^=>]")).Select(line => $"{line.File}: {line.Line.Trim()}").ToList();
        Assert.Equal(["PassForm.cs: _tree = null;", "PassForm.cs: _tree = tree;"], sets.Order(StringComparer.Ordinal));
        Assert.Contains("_tree = tree;", Member("PassForm.cs", "private void TakeTree(PassTree tree)"), StringComparison.Ordinal);

        // Ctrl+Z reads the entry again only after a listing read after its runs, against that listing.
        var undoBody = Member("PassForm.Commands.cs", "protected override void Undo()");
        var relisted = undoBody.IndexOf("TakeTree(PassTree.Parse(relisted.Output));", StringComparison.Ordinal);
        var shown = undoBody.IndexOf("Cli(KeePassCliTexts.Show,", StringComparison.Ordinal);
        Assert.True(relisted >= 0 && shown > relisted, "Ctrl+Z reads the entry before the listing after its runs.");
    }

    // ---- A row of two or more groups of one name (PW-6.9) ----

    /// <summary>
    /// A row that stands for two or more groups of one name says so, is not entered and acts on neither, nor on
    /// anything in them, run for real on a window never shown: an unlocked database (its fields given, never a real one)
    /// with two groups Bank at the top (an entry Same in both, OnlyM and OnlyN in one each), two groups Outer/Bank, a
    /// group Other, an entry Solo, and two groups Old in the Recycle Bin. The row's words and the level's count; the
    /// detail pane's one line, with no read; Enter and Right not opening it; Space, F2, the copies, Open URL, Move to a
    /// group (the row as what is moved, the group as where to, at Ctrl+M's list and again at the group chosen), Delete
    /// (in the Recycle Bin too), New entry and New group there and at their answers, and every command on an entry in
    /// such a group (a change of a field and of the password, a rename, the password typed) refused with the refused
    /// sound; Ctrl+Z of a step whose runs reach into such a group said once and passed over; and none of them asks
    /// KeePassXC's tool for anything (<c>_toolAsked</c>). A level shown that becomes such a group is left for the one
    /// its row is in, and the fields kept of an entry in such a group are dropped. A run through axKit Tools runs these
    /// same commands.
    /// </summary>
    [Fact]
    public void A_row_of_groups_of_one_name_says_so_is_not_entered_and_every_command_on_it_is_refused()
    {
        var refusals = new List<AxKit.Core.Events.EventKind>();
        var noted = typeof(AxKit.Forms.EventDoor).GetEvent("Noted", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetAddMethod(nonPublic: true)!;
        var removeNoted = typeof(AxKit.Forms.EventDoor).GetEvent("Noted", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetRemoveMethod(nonPublic: true)!;
        var muted = AxKit.Forms.EventDoor.Muted;
        OnWindowThread(window =>
        {
            var windowThread = Environment.CurrentManagedThreadId;
            Action<AxKit.Core.Events.EventKind> listen = kind =>
            {
                if (Environment.CurrentManagedThreadId == windowThread && kind == AxKit.Core.Events.EventKind.Refused)
                {
                    refusals.Add(kind);
                }
            };
            var type = typeof(AxPass.PassForm);
            var item = typeof(AxKit.Forms.ItemForm);
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            void Set(string name, object? value) => type.GetField(name, Own)!.SetValue(window, value);
            object? Get(string name) => type.GetField(name, Own)!.GetValue(window);
            object? Call(string name, params object?[] arguments) => type.GetMethod(name, Any, arguments.Select(argument => argument!.GetType()).ToArray()) is { } method
                ? method.Invoke(window, arguments)
                : type.GetMethod(name, Any)!.Invoke(window, arguments);
            void Fill(string key) => item.GetMethod("Fill", Any, [typeof(string)])!.Invoke(window, [key]);
            List<AxKit.Forms.ItemRow> Rows() => (List<AxKit.Forms.ItemRow>)item.GetField("_rows", Any)!.GetValue(window)!;
            string LevelName()
            {
                var level = type.GetMethod("ReadLevel", Own)!.Invoke(window, null)!;
                return (string)level.GetType().GetField("Item2")!.GetValue(level)!;
            }
            int Asked() => (int)type.GetField("_toolAsked", Own)!.GetValue(window)!;

            // Refused, with the refused sound, and nothing asked of the tool.
            void Refused(string what, Action command)
            {
                refusals.Clear();
                var asked = Asked();
                command();
                Assert.True(refusals.Count > 0, $"{what} on the row of two groups named Bank was not refused with the refused sound.");
                Assert.True(Asked() == asked, $"{what} asked KeePassXC's tool for something on the row of two groups named Bank.");
            }

            // The words said last: a window never shown keeps what it says for its first activation (the last four).
            string LastSaid() => ((List<(string Text, bool Interrupt)>)typeof(AxKit.Forms.AxKitForm).GetField("_beforeActivation", Own)!.GetValue(window)!)[^1].Text;

            // Refused as above, and with the words of the two groups (not "Select an entry first" or another fallback).
            void RefusedSaying(string what, string words, Action command)
            {
                Refused(what, command);
                Assert.Equal(words, LastSaid());
            }

            const string Listing = "Outer/\r\nOuter/Bank/\r\nOuter/Bank/Same\r\nOuter/Bank/SubM/\r\nOuter/Bank/SubM/[empty]\r\nOuter/Bank/\r\nOuter/Bank/OnlyN\r\nOuter/Bank/SubN/\r\nOuter/Bank/SubN/[empty]\r\n"
                + "Bank/\r\nBank/Same\r\nBank/OnlyM\r\nBank/\r\nBank/Same\r\nBank/OnlyN\r\nOther/\r\nOther/Kept\r\nSolo\r\n"
                + "Recycle Bin/\r\nRecycle Bin/Old/\r\nRecycle Bin/Old/First\r\nRecycle Bin/Old/\r\nRecycle Bin/Old/Second\r\n";
            var show = "Title: OnlyN\r\nUserName: sam\r\nPassword: PROTECTED\r\nURL: https://mail.example.com\r\nNotes: \r\n";
            AxKit.Forms.EventDoor.Muted = true;
            noted.Invoke(null, [listen]);
            try
            {
                Set("_database", @"C:\nowhere\test.kdbx");
                Set("_password", "test-master-1");
                Set("_binOn", true);
                Set("_binSeen", KeePassCliTexts.RecycleBin);
                var entries = (Dictionary<string, AxKit.Core.ItemDocument>)Get("_entries")!;
                entries["Bank/OnlyN"] = EntryFields.Parse(show);
                entries["Solo"] = EntryFields.Parse(show);
                // Taken in as every listing is: the fields kept of an entry in a group of two go, Solo's stay.
                type.GetMethod("TakeTree", Own)!.Invoke(window, [PassTree.Parse(Listing)]);
                Assert.False(entries.ContainsKey("Bank/OnlyN"));
                Assert.True(entries.ContainsKey("Solo"));
                Set("_group", string.Empty);
                Fill("Bank/");

                var bank = Rows().Single(row => row.Key == "Bank/");
                Assert.Equal(PassTwins.GroupRowText("Bank", 2), bank.Label);
                Assert.Equal("Bank, 2 groups of this name", bank.Label);
                Assert.Equal("Other, group, 1 item", Rows().Single(row => row.Key == "Other/").Label);
                // Outer, the two Bank, Other, the Recycle Bin and Solo: one row, the two groups counted as two.
                Assert.Equal("test, 6 items", LevelName());
                Assert.DoesNotContain(Rows(), row => row.Key.StartsWith("Bank/", StringComparison.Ordinal) && row.Key != "Bank/");

                var askedBefore = Asked();
                var detail = (AxKit.Forms.ItemDetail)type.GetMethod("DetailOf", Own)!.Invoke(window, [bank])!;
                Assert.Null(detail.Document);
                Assert.Equal([PassTwins.GroupDetail("Bank", 2, "F5")], detail.Lines.Select(line => line.Label));
                Assert.True(Asked() == askedBefore, "The detail of the row of groups of one name started a read.");

                // Enter and Right: not opened, the level as it was.
                Refused("Right", () => item.GetMethod("Into", Any)!.Invoke(window, null));
                Refused("Enter", () => item.GetMethod("OpenSelected", Any)!.Invoke(window, null));
                Assert.Equal(string.Empty, Get("_group"));
                Assert.Equal(PassTwins.NotOpened("Bank", 2, "F5"), (string?)type.GetMethod("EntryRefused", Own)!.Invoke(window, [bank]));
                Assert.Null(type.GetMethod("EntryRefused", Own)!.Invoke(window, [Rows().Single(row => row.Key == "Other/")]));

                Refused("Space", () => item.GetMethod("SelectRow", Any)!.Invoke(window, null));
                Assert.Equal(PassTwins.GroupRefused("Bank", 2, "F5"), (string?)type.GetMethod("RenameRefused", Own)!.Invoke(window, [bank]));
                var notDone = PassTwins.GroupRefused("Bank", 2, "F5");
                RefusedSaying("F2", notDone, () => item.GetMethod("RenameSelected", Any)!.Invoke(window, null));
                RefusedSaying("Space", notDone, () => item.GetMethod("SelectRow", Any)!.Invoke(window, null));
                RefusedSaying("Copy password", notDone, () => Call("CopyPassword"));
                RefusedSaying("Copy user name", notDone, () => Call("CopyUserName"));
                RefusedSaying("Open URL", notDone, () => Call("OpenEntryUrl"));
                RefusedSaying("Move to a group", notDone, () => Call("MoveEntry"));
                RefusedSaying("Delete", notDone, () => type.GetMethod("DeleteRow", Own)!.Invoke(window, [bank]));
                RefusedSaying("Enter", PassTwins.NotOpened("Bank", 2, "F5"), () => item.GetMethod("OpenSelected", Any)!.Invoke(window, null));
                Assert.False((bool)typeof(AxKit.Forms.AxKitForm).GetProperty("NoticeOpen", Any)!.GetValue(window)!, "A notice opened on the row of groups of one name.");

                // Move to a group: such a group, and a group in one, is not offered; the group chosen is asked again.
                var solo = Rows().Single(row => row.Key == "Solo");
                Assert.Equal(["Outer", "Other"], (List<string>)Call("MoveChoices", solo.Tag)!);
                Refused("The group chosen for Move to a group", () => Call("MoveTo", solo.Tag, "Bank"));
                Refused("A group in such a group chosen for Move to a group", () => Call("MoveTo", solo.Tag, "Outer/Bank/SubN"));

                // Every command on an entry in such a group, asked where the answer is taken (the row is shown no more).
                var onlyN = PassTree.NodeOf("Bank/OnlyN", isGroup: false);
                var onlyRow = new AxKit.Forms.ItemRow(false, onlyN.Path, onlyN.Name, onlyN.Name, onlyN);
                var fields = EntryFields.Parse(show);
                Refused("The group chosen for an entry in such a group", () => Call("MoveTo", onlyN, "Other"));
                Refused("A rename of an entry in such a group", () => type.GetMethod("RenameItem", Own)!.Invoke(window, [onlyRow, "Renamed"]));
                Refused("A change of a field of an entry in such a group", () => type.GetMethod("SaveFields", Own)!.Invoke(window, [new AxKit.Forms.ItemDetail("Fields of OnlyN", onlyN.Path, fields, [], onlyN.Path), fields.WithValue(1, System.Text.Json.Nodes.JsonValue.Create("sam2")), "UserName: sam2", 1]));
                Refused("A change of the password of an entry in such a group", () => Assert.Equal(true, type.GetMethod("ChangeSpecial", Own)!.Invoke(window, [onlyRow, 2, fields.Fields[2]])));
                Refused("The password typed for an entry in such a group", () => Call("SetPassword", onlyN, "test-entry-1"));
                Assert.False((bool)type.GetMethod("CanSelectRow", Own)!.Invoke(window, [onlyRow])!);

                // An entry in such a group still shown (until the next Fill after a listing that made it so, an Undo's):
                // its detail is the group's one line, and no read reaches the tool.
                askedBefore = Asked();
                var inside = (AxKit.Forms.ItemDetail)type.GetMethod("DetailOf", Own)!.Invoke(window, [onlyRow])!;
                Assert.Null(inside.Document);
                Assert.Equal([PassTwins.GroupDetail("Bank", 2, "F5")], inside.Lines.Select(line => line.Label));
                Assert.True(Asked() == askedBefore, "The detail of an entry in a group of two started a read.");
                // ReadEntry itself starts none for such a path (where KeePassXC is installed it would have begun one by now).
                type.GetMethod("ReadEntry", Own)!.Invoke(window, [onlyN.Path]);
                Assert.DoesNotContain(onlyN.Path, (HashSet<string>)Get("_reading")!);

                // New entry and New group while the level is such a group (a listing taken in since): at the key.
                Set("_group", "Bank");
                Refused("New entry", () => Call("NewItem"));
                Refused("New group", () => Call("NewList"));
                Set("_group", "Outer/Bank/SubN");
                Refused("New entry in a group in such a group", () => Call("NewItem"));
                Assert.False((bool)typeof(AxKit.Forms.AxKitForm).GetProperty("NoticeOpen", Any)!.GetValue(window)!, "A notice opened for a new entry in a group of one name.");

                // A level shown that is, or lies in, such a group is left for the level its row is in.
                Fill("Bank/");
                Assert.Equal("Outer", Get("_group"));
                Assert.Contains(Rows(), row => row.Key == "Outer/Bank/" && row.Label == "Bank, 2 groups of this name");
                Assert.Equal("Outer, 2 items", LevelName());
                Set("_group", "Bank");
                Fill("Bank/");
                Assert.Equal(string.Empty, Get("_group"));

                // Ctrl+Z of a step whose run moves back into such a group, and of one that removes such a group: said once, passed over.
                var callType = type.GetNestedType("Call", System.Reflection.BindingFlags.NonPublic)!;
                var stepType = type.GetNestedType("Step", System.Reflection.BindingFlags.NonPublic)!;
                var undo = Get("_undo")!;
                void Step(string said, string command, string[] rest)
                {
                    var calls = Array.CreateInstance(callType, 1);
                    calls.SetValue(Activator.CreateInstance(callType, [command, Array.Empty<string>(), rest]), 0);
                    undo.GetType().GetMethod("Add")!.Invoke(undo, [Activator.CreateInstance(stepType, [said, calls, null, null])]);
                }

                Step("Moved Kept to Other", KeePassCliTexts.Move, ["Other/Kept", "Bank"]);
                Refused("Ctrl+Z of a move back into such a group", () => Call("Undo"));
                Assert.Empty((System.Collections.IEnumerable)undo);
                Step("Made Bank", KeePassCliTexts.RemoveGroup, ["Bank"]);
                Refused("Ctrl+Z of a group made, now one of two of its name", () => Call("Undo"));
                Step("Renamed OnlyN", KeePassCliTexts.Edit, ["Bank/OnlyN"]);
                Refused("Ctrl+Z of a change of an entry in such a group", () => Call("Undo"));
                Assert.Empty((System.Collections.IEnumerable)undo);

                // In the Recycle Bin: two groups Old, which rmdir would delete the first of for good.
                Set("_group", KeePassCliTexts.RecycleBin);
                Fill(PassTree.Join(KeePassCliTexts.RecycleBin, "Old") + "/");
                var old = Rows().Single(row => row.Key == PassTree.Join(KeePassCliTexts.RecycleBin, "Old") + "/");
                Assert.Equal("Old, 2 groups of this name", old.Label);
                Refused("Delete in the Recycle Bin", () => type.GetMethod("DeleteRow", Own)!.Invoke(window, [old]));
                Assert.False((bool)typeof(AxKit.Forms.AxKitForm).GetProperty("NoticeOpen", Any)!.GetValue(window)!, "A question opened to delete one of two groups of one name in the Recycle Bin.");

                // New entry and New group asked in Other, answered after a listing (F5's) shows a second group Other: refused at the answer.
                var overlay = (AxKit.Forms.OverlayPanel)typeof(AxKit.Forms.AxKitForm).GetProperty("Overlay", Any)!.GetValue(window)!;
                foreach (var (command, what) in new[] { ("NewItem", "New entry"), ("NewList", "New group") })
                {
                    type.GetMethod("TakeTree", Own)!.Invoke(window, [PassTree.Parse(Listing)]);
                    Set("_group", "Other");
                    Call(command);
                    Assert.True(overlay.Shown is not null, $"{what} asked nothing in a group of its own.");
                    var answer = overlay.Shown!.Choices.Single(choice => choice.IsDefault).Action!;
                    type.GetMethod("TakeTree", Own)!.Invoke(window, [PassTree.Parse(Listing + "Other/\r\nOther/[empty]\r\n")]);
                    RefusedSaying(what + " at its answer", PassTwins.GroupRefused("Other", 2, "F5"), answer);
                    typeof(AxKit.Forms.AxKitForm).GetMethod("CloseNotice", Any)!.Invoke(window, [null]);
                }
            }
            finally
            {
                removeNoted.Invoke(null, [listen]);
                AxKit.Forms.EventDoor.Muted = muted;
            }
        });
    }

    /// <summary>The count the one way compares is moved wherever the window's state changes hands: asked for and made unlocks, the locks, Windows' own lock, another database, the close.</summary>
    [Fact]
    public void The_count_moves_at_every_change_of_the_windows_state()
    {
        var moves = Lines().Count(line => line.Line.Trim() == "_unlock++;");
        Assert.True(moves >= 7, $"The unlock count is moved in {moves} places; an unlock asked for, an unlock made, Lock twice (locked and not), Windows' lock, another database and the close are seven.");
    }
}

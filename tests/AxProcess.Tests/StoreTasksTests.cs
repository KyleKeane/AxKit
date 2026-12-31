using AxKit.Core;
using AxProcess.Core;

namespace AxProcess.Tests;

/// <summary>
/// The Store apps' startup tasks in the Startup view (docs/axProcess/SPEC.md PR-5.9), from data alone: what would be
/// read of the registry is given to the pure code in the shapes Windows keeps (a plain name, a resource reference with
/// and without <c>/Resources/</c>, each state), for packages and tasks invented here, and the names Windows resolves
/// are given by a stand-in for <c>SHLoadIndirectString</c>. No test here reads or writes the registry; the change itself
/// is checked on a test run's stand-in by <c>tests/scripts/axProcess/07-store-app-startup.txt</c>.
/// </summary>
[Trait("Holds", "user-data")]
public sealed class StoreTasksTests
{
    private const string NotesFullName = "Contoso.Notes_2.1.0.0_x64__k3x9w2p0q1z7a";

    /// <summary>Five invented packages' tasks, one in each shape and state a user's packages have, the names resolved.</summary>
    private static readonly StoreTaskRead[] Found =
    [
        new("Contoso.Notes_k3x9w2p0q1z7a", "NotesAtSignIn", 0, "Contoso Notes", "Contoso Notes", true),
        new("Fabrikam.Chat_m4p8r6t2v0x9b", "ChatStartup", 2, "Fabrikam Chat", "Fabrikam Chat", true),
        new("Northwind.Sync_q7s5u3w1y9a2c", "Sync.Tasks.Background", 1, "Northwind Sync", "Northwind Sync", true),
        new("Tailspin.Player_h2j4l6n8p0r1d", "StartPlayerOnLogin", 0, "Player", "Tailspin Player", true),
        new("Adatum.Mail_w9y7a5c3e1g8f", "MailStartupId", 0, "Adatum Mail", "Adatum Mail", true),
    ];

    private static StartupEntry Task(string name, StoreTaskState state) =>
        new(name, string.Empty, StartupPlace.StoreApp, StoreTasks.IsOn(state), new StoreTask("Some.App_abc123", "AppStartup", state));

    [Theory]
    [InlineData(0, StoreTaskState.Off)]
    [InlineData(1, StoreTaskState.TurnedOff)]
    [InlineData(2, StoreTaskState.On)]
    [InlineData(3, StoreTaskState.OffByPolicy)]
    [InlineData(4, StoreTaskState.OnByPolicy)]
    [InlineData(5, StoreTaskState.Unknown)]
    [InlineData(-1, StoreTaskState.Unknown)]
    public void A_state_is_Windows_number_or_unknown(int value, StoreTaskState state) =>
        Assert.Equal(state, StoreTasks.StateOf(value));

    [Fact]
    public void A_value_of_another_kind_is_unknown_and_reads_as_off()
    {
        Assert.Equal(StoreTaskState.Unknown, StoreTasks.StateOf("2"));
        Assert.Equal(StoreTaskState.Unknown, StoreTasks.StateOf(2L));
        Assert.Equal(StoreTaskState.Unknown, StoreTasks.StateOf(new byte[] { 2, 0, 0, 0 }));
        Assert.Equal(StoreTaskState.Unknown, StoreTasks.StateOf(null));
        Assert.False(StoreTasks.IsOn(StoreTaskState.Unknown));
        Assert.True(StoreTasks.IsOn(StoreTaskState.OnByPolicy));
        Assert.False(StoreTasks.IsOn(StoreTaskState.OffByPolicy));
    }

    [Fact]
    public void The_tasks_read_are_rows_by_their_names_and_states()
    {
        Assert.Equal(
        [
            "Adatum Mail, disabled, Store app",
            "Contoso Notes, disabled, Store app",
            "Fabrikam Chat, enabled, Store app",
            "Northwind Sync, disabled, Store app",
            "Player, disabled, Store app",
        ],
            StoreTasks.Entries(Found).Select(entry => entry.Label).Order(StringComparer.Ordinal));

        var chat = StoreTasks.Entries(Found).Single(entry => entry.Name == "Fabrikam Chat");
        Assert.Equal(StartupPlace.StoreApp, chat.Place);
        Assert.True(chat.Enabled);
        Assert.Equal(string.Empty, chat.Command);
        Assert.Equal(new StoreTask("Fabrikam.Chat_m4p8r6t2v0x9b", "ChatStartup", StoreTaskState.On), chat.Task);
        Assert.Equal(@"StoreApp:Fabrikam.Chat_m4p8r6t2v0x9b\ChatStartup", chat.Key);
        Assert.Equal(["Package Fabrikam.Chat_m4p8r6t2v0x9b", "Task ChatStartup", "Set by its Store app", "Enabled"], chat.Details);
    }

    [Fact]
    public void A_row_is_named_by_its_task_then_its_package_then_the_packages_own_name()
    {
        var entries = StoreTasks.Entries(
        [
            new("A.Pkg_x1", "Start", 2, "Task name", "Package name", true),
            new("B.Pkg_x2", "Start", 2, null, "Package name B", true),
            new("C.Pkg_x3", "Start", 2, "  ", null, true),
            new("NoUnderscore", "Start", 2, null, null, true),
        ]);
        Assert.Equal(["Task name", "Package name B", "C.Pkg", "NoUnderscore"], entries.Select(entry => entry.Name));
    }

    [Fact]
    public void Tasks_that_would_read_alike_have_their_ids_after_the_name()
    {
        // axKit's own package declares three tasks; were their names not read, all three would be "axKit".
        var entries = StoreTasks.Entries(
        [
            new("axKit.axKit_abc", "AxOpen", 2, null, "axKit", true),
            new("axKit.axKit_abc", "AxClipboard", 1, null, "axKit", true),
            new("axKit.axKit_abc", "AxHelp", 2, "axKit axHelp", "axKit", true),
        ]);
        Assert.Equal(["axKit (AxOpen)", "axKit (AxClipboard)", "axKit axHelp"], entries.Select(entry => entry.Name));
        Assert.Equal(3, entries.Select(entry => entry.Key).Distinct().Count());
    }

    /// <summary>
    /// Only a task its package's manifest was read and declares is a row, and so ever switched: a key with a State
    /// that the manifest does not name is left out, and so is every key of a package whose manifest was not read (no
    /// full name in Schemas, no folder, a manifest past the limit or no XML: <see cref="StoreTaskRead.Declared"/> null).
    /// </summary>
    [Fact]
    public void A_task_the_manifest_does_not_declare_or_whose_manifest_was_not_read_is_left_out()
    {
        var entries = StoreTasks.Entries(
        [
            new("A.Pkg_x1", "Declared", 2, "A", "A", true),
            new("A.Pkg_x1", "NotATask", 2, null, "A", false),
            new("B.Pkg_x2", "NoManifest", 0, null, "B", null),
            new("C.Pkg_x3", "NoFullName", 2, null, null, null),
        ]);
        Assert.Equal(["A"], entries.Select(entry => entry.Name));
        Assert.Empty(StoreTasks.Entries([new("D.Pkg_x4", "Task", 2, "D", "D", null)]));
    }

    [Fact]
    public void The_Schemas_key_is_never_a_task_whatever_it_holds()
    {
        Assert.Equal(["ChatStartup", "Other"], StoreTasks.TaskKeys(["Schemas", "ChatStartup", "SCHEMAS", "Other"]));
    }

    [Fact]
    public void Without_a_full_name_or_a_manifest_read_no_task_is_a_row()
    {
        (string, object)[] tasks = [("ChatStartup", 2), ("Other", 1)];
        var manifest = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["ChatStartup"] = "Fabrikam Chat" };
        static string? None(string reference) => null;
        const string family = "Fabrikam.Chat_m4p8r6t2v0x9b";
        const string fullName = "Fabrikam.Chat_3.0.0.0_x64__m4p8r6t2v0x9b";

        // No full name in Schemas, or one that is none: the manifest is not looked at.
        Assert.Empty(StoreTasks.Entries(StoreTasks.ReadsOf(family, tasks, null, "Fabrikam Chat", manifest, None)));
        Assert.Empty(StoreTasks.Entries(StoreTasks.ReadsOf(family, tasks, @"..\..\Other", "Fabrikam Chat", manifest, None)));
        // No folder, a manifest past the limit, or one that is no XML: no manifest was read.
        Assert.Empty(StoreTasks.Entries(StoreTasks.ReadsOf(family, tasks, fullName, "Fabrikam Chat", null, None)));
        Assert.All(StoreTasks.ReadsOf(family, tasks, fullName, "Fabrikam Chat", null, None), read => Assert.Null(read.Declared));

        // Read: the task it declares is the one row, the other key is left out.
        var rows = StoreTasks.Entries(StoreTasks.ReadsOf(family, tasks, fullName, "Fabrikam Chat", manifest, None));
        Assert.Equal(["Fabrikam Chat, enabled, Store app"], rows.Select(entry => entry.Label));
    }

    [Fact]
    public void A_manifest_is_read_only_whole_from_a_full_path_and_within_its_limit()
    {
        Assert.Null(StoreTasks.ManifestOf(null));
        Assert.Null(StoreTasks.ManifestOf(string.Empty));
        Assert.Null(StoreTasks.ManifestOf(@"relative\pkg"));

        var folder = Path.Combine(Path.GetTempPath(), "axkit-startup-" + TempFolder.Run + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var file = Path.Combine(folder, "AppxManifest.xml");
            Assert.Null(StoreTasks.ManifestOf(folder));

            File.WriteAllText(file, """<Package><StartupTask TaskId="ChatStartup" DisplayName="Fabrikam Chat" /></Package>""");
            Assert.Equal("Fabrikam Chat", StoreTasks.ManifestOf(folder)!["ChatStartup"]);

            File.WriteAllText(file, "<Package><StartupTask TaskId=\"ChatStartup\"");
            Assert.Null(StoreTasks.ManifestOf(folder));

            var past = """<Package><StartupTask TaskId="ChatStartup" /><!--""" + new string('x', StoreTasks.ManifestLimit) + "--></Package>";
            File.WriteAllText(file, past);
            Assert.Null(StoreTasks.ManifestOf(folder));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void A_state_of_a_policy_and_an_unknown_state_read_so()
    {
        Assert.Equal("Northwind Sync, enabled by a policy, Store app", Task("Northwind Sync", StoreTaskState.OnByPolicy).Label);
        Assert.Equal("Northwind Sync, disabled by a policy, Store app", Task("Northwind Sync", StoreTaskState.OffByPolicy).Label);
        Assert.Equal("Northwind Sync, disabled, Store app", Task("Northwind Sync", StoreTaskState.Unknown).Label);
        Assert.Equal("Northwind Sync, disabled, Store app", Task("Northwind Sync", StoreTaskState.TurnedOff).Label);
        Assert.Equal("Enabled by a policy", Task("Northwind Sync", StoreTaskState.OnByPolicy).Details[^1]);
        Assert.Equal("Disabled: Windows keeps a state for it that axProcess does not know", Task("Northwind Sync", StoreTaskState.Unknown).Details[^1]);
    }

    [Fact]
    public void Store_rows_sort_among_the_others_by_name()
    {
        var sorted = StartupList.Sorted(
        [
            new StartupEntry("Zoom", "zoom.exe", StartupPlace.UserRunKey, true),
            Task("Fabrikam Chat", StoreTaskState.On),
            new StartupEntry("alpha", "a", StartupPlace.UserFolder, true),
        ]);
        Assert.Equal(["alpha", "Fabrikam Chat", "Zoom"], sorted.Select(entry => entry.Name));
    }

    // ---- names: the package maker's text ----

    [Fact]
    public void A_long_name_is_cut_and_shown_on_one_line()
    {
        var long1000 = string.Concat(Enumerable.Repeat("Word ", 200));
        var row = StoreTasks.Entries([new("Long.Name_x1", "Start", 2, long1000, null, true)]).Single();
        Assert.True(row.Name.Length <= StoreTasks.NameLimit + 1, $"{row.Name.Length} characters");
        Assert.EndsWith("Word…", row.Name, StringComparison.Ordinal);

        var unbroken = new string('x', 1000);
        Assert.Equal(new string('x', StoreTasks.NameLimit) + "…", StoreTasks.Shown(unbroken));

        // A line feed in a manifest's name would break the row, a sentence, a notice's title and the log line.
        var fed = StoreTasks.Entries([new("Fed.Name_x1", "Start", 2, "Notes\nTurn off every other app", null, true)]).Single();
        Assert.DoesNotContain('\n', fed.Name);
        Assert.Equal("Notes‹U+000A›Turn off every other app", fed.Name);
        Assert.DoesNotContain('\n', fed.Label);
        Assert.DoesNotContain('\n', StartupChange.Said(StartupAction.TurnOff, fed, new StartupResult(StartupOutcome.Done)));

        // The family and the task's id, key names, are shown the same way in the details.
        var odd = new StartupEntry("Odd", string.Empty, StartupPlace.StoreApp, true, new StoreTask("Odd\u202EPkg_x1", "Task\tOne", StoreTaskState.On));
        Assert.Equal("Package Odd‹U+202E›Pkg_x1", odd.Details[0]);
        Assert.Equal("Task Task‹U+0009›One", odd.Details[1]);
    }

    // ---- names Windows resolves ----

    [Fact]
    public void A_plain_name_is_itself_and_a_packages_resource_is_resolved()
    {
        var asked = new List<string>();
        string? Resolver(string reference)
        {
            asked.Add(reference);
            return reference.Contains("/Resources/AppName", StringComparison.Ordinal) ? "Notes" : null;
        }

        Assert.Equal("Contoso Notes", StoreTasks.DisplayName(" Contoso Notes ", NotesFullName, Resolver));
        Assert.Empty(asked);

        Assert.Equal("Notes", StoreTasks.DisplayName("ms-resource:AppName", NotesFullName, Resolver));
        Assert.Equal($"@{{{NotesFullName}?ms-resource://Contoso.Notes/Resources/AppName}}", asked[0]);

        // Windows' record of the packages holds the whole reference: resolved as it is.
        var whole = $"@{{{NotesFullName}?ms-resource://Contoso.Notes/Resources/AppName}}";
        Assert.Equal("Notes", StoreTasks.DisplayName(whole, NotesFullName, Resolver));

        // Nothing resolved: no name, and the row takes the next.
        Assert.Null(StoreTasks.DisplayName("ms-resource:Missing", NotesFullName, Resolver));
        Assert.Null(StoreTasks.DisplayName(null, NotesFullName, Resolver));
        Assert.Null(StoreTasks.DisplayName("  ", NotesFullName, Resolver));
    }

    [Theory]
    // A program's resource would load the program's file.
    [InlineData(@"@%SystemRoot%\system32\shell32.dll,-21787")]
    // A reference to another package than the one read.
    [InlineData("@{Other.App_1.0.0.0_x64__abc?ms-resource://Other.App/Resources/AppName}")]
    // A manifest's name that closes the reference and opens one into another package, or a program's file.
    [InlineData("ms-resource:AppName}@{Other.App_1.0.0.0_x64__abc?ms-resource://Other.App/Resources/AppName")]
    [InlineData(@"ms-resource:AppName}@C:\Windows\System32\shell32.dll,-21787")]
    [InlineData("ms-resource://Other.App/Resources/AppName")]
    [InlineData("ms-resource:App?Name")]
    [InlineData("ms-resource:App{Name")]
    [InlineData("ms-resource:App\nName")]
    [InlineData("ms-resource:")]
    // The record's whole reference with another reference inside it.
    [InlineData("@{Contoso.Notes_2.1.0.0_x64__k3x9w2p0q1z7a?ms-resource:AppName}@{Other.App_1.0.0.0_x64__abc?ms-resource://Other.App/Resources/AppName}")]
    [InlineData("@{Contoso.Notes_2.1.0.0_x64__k3x9w2p0q1z7a?ms-resource://Other.App/Resources/AppName}")]
    public void A_reference_outside_the_packages_own_resources_is_never_resolved(string raw)
    {
        var asked = new List<string>();
        string? Resolver(string reference)
        {
            asked.Add(reference);
            return "resolved";
        }

        Assert.Null(StoreTasks.DisplayName(raw, NotesFullName, Resolver));
        Assert.Empty(asked);

        // The row takes the next name: the package's.
        var row = StoreTasks.Entries([new("Contoso.Notes_k3x9w2p0q1z7a", "Start", 2, StoreTasks.DisplayName(raw, NotesFullName, Resolver), "Contoso Notes", true)]).Single();
        Assert.Equal("Contoso Notes", row.Name);
    }

    [Fact]
    public void A_resource_without_a_full_name_that_is_one_is_never_resolved()
    {
        var asked = new List<string>();
        string? Resolver(string reference)
        {
            asked.Add(reference);
            return "resolved";
        }

        Assert.Null(StoreTasks.DisplayName("ms-resource:AppName", null, Resolver));
        Assert.Null(StoreTasks.DisplayName("ms-resource:AppName", @"C:\Windows\evil.dll", Resolver));
        Assert.Empty(asked);
    }

    [Fact]
    public void A_manifests_resource_is_looked_for_where_Windows_keeps_it()
    {
        Assert.Equal(
            [$"@{{{NotesFullName}?ms-resource://Contoso.Notes/Resources/AppName}}", $"@{{{NotesFullName}?ms-resource://Contoso.Notes/AppName}}"],
            StoreTasks.References("ms-resource:AppName", NotesFullName));
        Assert.Equal(
            [$"@{{{NotesFullName}?ms-resource://Contoso.Notes/Resources/Notes/AppName}}", $"@{{{NotesFullName}?ms-resource://Contoso.Notes/Notes/AppName}}"],
            StoreTasks.References("ms-resource:Notes/AppName", NotesFullName));
        Assert.Equal(
            [$"@{{{NotesFullName}?ms-resource://Contoso.Notes/Strings/AppName}}"],
            StoreTasks.References("ms-resource:/Strings/AppName", NotesFullName));
        Assert.Equal(
            [$"@{{{NotesFullName}?ms-resource://Contoso.Notes/Resources/AppName}}"],
            StoreTasks.References("ms-resource://Contoso.Notes/Resources/AppName", NotesFullName));
        Assert.Empty(StoreTasks.References("ms-resource://Other.App/Resources/AppName", NotesFullName));
    }

    // ---- the manifest ----

    [Fact]
    public void The_manifests_startup_tasks_are_read_in_any_namespace()
    {
        const string manifest = """
            <?xml version="1.0" encoding="utf-8"?>
            <Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10" xmlns:desktop="http://schemas.microsoft.com/appx/manifest/desktop/windows10" xmlns:uap5="http://schemas.microsoft.com/appx/manifest/uap/windows10/5">
              <Properties><DisplayName>ms-resource:AppStoreName</DisplayName></Properties>
              <Applications>
                <Application Id="App">
                  <Extensions>
                    <desktop:Extension Category="windows.startupTask"><desktop:StartupTask TaskId="AxOpen" Enabled="true" DisplayName="axKit axOpen" /></desktop:Extension>
                    <uap5:Extension Category="windows.startupTask">
                      <uap5:StartupTask
                        TaskId="StartNotesOnLogin"
                        Enabled="false"
                        DisplayName="ms-resource:AppName" />
                    </uap5:Extension>
                    <desktop:Extension Category="windows.startupTask"><desktop:StartupTask TaskId="Nameless" Enabled="true" /></desktop:Extension>
                  </Extensions>
                </Application>
              </Applications>
            </Package>
            """;
        var tasks = StoreTasks.ManifestTasks(manifest);
        Assert.NotNull(tasks);
        Assert.Equal(3, tasks.Count);
        Assert.Equal("axKit axOpen", tasks["AxOpen"]);
        Assert.Equal("ms-resource:AppName", tasks["startnotesonlogin"]);
        Assert.Null(tasks["Nameless"]);
    }

    [Fact]
    public void A_manifest_with_a_DTD_or_that_is_no_XML_is_not_read()
    {
        Assert.Null(StoreTasks.ManifestTasks("""<?xml version="1.0"?><!DOCTYPE p [<!ENTITY e SYSTEM "file:///C:/Windows/win.ini">]><p>&e;</p>"""));
        Assert.Null(StoreTasks.ManifestTasks("not a manifest"));
        Assert.Empty(StoreTasks.ManifestTasks("<Package />")!);
    }

    // ---- Turn off, Turn on, Remove ----

    [Fact]
    public void Turn_off_writes_one_and_Turn_on_two_as_Task_Manager_does()
    {
        Assert.Equal(1, StoreTasks.Written(StartupAction.TurnOff));
        Assert.Equal(2, StoreTasks.Written(StartupAction.TurnOn));
        Assert.Equal(StoreTaskState.TurnedOff, StoreTasks.StateOf(StoreTasks.Written(StartupAction.TurnOff)));
        Assert.Equal(StoreTaskState.On, StoreTasks.StateOf(StoreTasks.Written(StartupAction.TurnOn)));
    }

    [Fact]
    public void What_is_refused_before_anything_is_tried()
    {
        // Remove, whatever the state: the entry is the app's own.
        foreach (var state in Enum.GetValues<StoreTaskState>())
        {
            Assert.Equal(StartupOutcome.AppsOwn, StartupChange.Refusal(StartupAction.Remove, Task("App", state), administrator: true));
        }

        // A policy's state, and one axProcess does not know: neither switch is tried.
        foreach (var action in new[] { StartupAction.TurnOff, StartupAction.TurnOn })
        {
            Assert.Equal(StartupOutcome.Policy, StartupChange.Refusal(action, Task("App", StoreTaskState.OnByPolicy), administrator: true));
            Assert.Equal(StartupOutcome.Policy, StartupChange.Refusal(action, Task("App", StoreTaskState.OffByPolicy), administrator: false));
            Assert.Equal(StartupOutcome.UnknownState, StartupChange.Refusal(action, Task("App", StoreTaskState.Unknown), administrator: false));
        }

        // The user's own states: only what is already so; a task off as installed is turned on.
        Assert.Null(StartupChange.Refusal(StartupAction.TurnOff, Task("App", StoreTaskState.On), administrator: false));
        Assert.Null(StartupChange.Refusal(StartupAction.TurnOn, Task("App", StoreTaskState.Off), administrator: false));
        Assert.Null(StartupChange.Refusal(StartupAction.TurnOn, Task("App", StoreTaskState.TurnedOff), administrator: false));
        Assert.Equal(StartupOutcome.Already, StartupChange.Refusal(StartupAction.TurnOff, Task("App", StoreTaskState.Off), administrator: false));
        Assert.Equal(StartupOutcome.Already, StartupChange.Refusal(StartupAction.TurnOn, Task("App", StoreTaskState.On), administrator: false));

        // The Store's refusals are the item window's kind, with the refused sound; the others of the list are not.
        Assert.True(StartupChange.IsRefusedKind(StartupOutcome.AppsOwn));
        Assert.True(StartupChange.IsRefusedKind(StartupOutcome.Policy));
        Assert.True(StartupChange.IsRefusedKind(StartupOutcome.UnknownState));
        Assert.False(StartupChange.IsRefusedKind(StartupOutcome.NeedsAdministrator));
        Assert.False(StartupChange.IsRefusedKind(StartupOutcome.Already));
    }

    [Fact]
    public void What_the_key_holds_at_the_write_decides_it()
    {
        // Gone with its key or its value: nothing is made.
        Assert.Equal(StartupOutcome.Gone, StoreTasks.Decide(StartupAction.TurnOff, null));
        // Changed meanwhile to a policy's state, or to one not known: left as it is.
        Assert.Equal(StartupOutcome.Policy, StoreTasks.Decide(StartupAction.TurnOff, 4));
        Assert.Equal(StartupOutcome.UnknownState, StoreTasks.Decide(StartupAction.TurnOn, 7));
        Assert.Equal(StartupOutcome.UnknownState, StoreTasks.Decide(StartupAction.TurnOn, "2"));
        // Already so.
        Assert.Equal(StartupOutcome.Already, StoreTasks.Decide(StartupAction.TurnOff, 1));
        Assert.Equal(StartupOutcome.Already, StoreTasks.Decide(StartupAction.TurnOn, 2));
        // Written.
        Assert.Null(StoreTasks.Decide(StartupAction.TurnOff, 2));
        Assert.Null(StoreTasks.Decide(StartupAction.TurnOn, 0));
        Assert.Null(StoreTasks.Decide(StartupAction.TurnOn, 1));
        Assert.Equal(StartupOutcome.AppsOwn, StoreTasks.Decide(StartupAction.Remove, 2));
    }

    [Fact]
    public void Every_outcome_has_its_one_sentence()
    {
        var chat = Task("Fabrikam Chat", StoreTaskState.On);
        static string Said(StartupAction action, StartupEntry entry, StartupOutcome outcome) => StartupChange.Said(action, entry, new StartupResult(outcome));

        Assert.Equal("Fabrikam Chat turned off: it no longer starts with Windows", Said(StartupAction.TurnOff, chat, StartupOutcome.Done));
        Assert.Equal("Fabrikam Chat turned on: it starts with Windows again", Said(StartupAction.TurnOn, chat, StartupOutcome.Done));
        Assert.Equal("Fabrikam Chat is already turned on", Said(StartupAction.TurnOn, chat, StartupOutcome.Already));
        Assert.Equal(
            "Fabrikam Chat is its Store app's own entry, which goes when the app is uninstalled: Turn off keeps it from starting with Windows",
            Said(StartupAction.Remove, chat, StartupOutcome.AppsOwn));
        Assert.Equal(
            "Fabrikam Chat is set by a policy of this computer, which axProcess does not change. Nothing changed",
            Said(StartupAction.TurnOff, chat, StartupOutcome.Policy));
        Assert.Equal(
            "Fabrikam Chat is in a state axProcess does not know, so it is left as it is. Settings, Apps, Startup changes it",
            Said(StartupAction.TurnOn, chat, StartupOutcome.UnknownState));
        Assert.Equal("Could not turn off Fabrikam Chat: access is denied. Nothing changed", Said(StartupAction.TurnOff, chat, StartupOutcome.Denied));
        Assert.Equal("Fabrikam Chat is no longer among the programs that start with Windows. Nothing changed", Said(StartupAction.TurnOff, chat, StartupOutcome.Gone));
    }

    [Fact]
    public void Several_not_removed_are_named_by_their_kind()
    {
        var computer = new StartupEntry("Updater", "C:\\Tools\\updater.exe", StartupPlace.MachineRunKey, true);
        var chat = Task("Fabrikam Chat", StoreTaskState.On);
        var notes = Task("Contoso Notes", StoreTaskState.Off);
        Assert.Equal(
            [
                "Not removed, since they are the whole computer's and need administrator rights: Updater",
                "Not removed, since they are their Store apps' own and go when the apps are uninstalled: Fabrikam Chat, Contoso Notes",
            ],
            StartupChange.NotRemovedLines([chat, computer, notes]));
        Assert.Equal(["Not removed, since they are the whole computer's and need administrator rights: Updater"], StartupChange.NotRemovedLines([computer]));
        Assert.Empty(StartupChange.NotRemovedLines([]));
    }

    [Fact]
    public void Only_a_keys_own_name_is_written_under()
    {
        Assert.True(StoreTasks.IsKeyName("ChatStartup"));
        Assert.True(StoreTasks.IsKeyName("Sync.Tasks.Background"));
        Assert.False(StoreTasks.IsKeyName(string.Empty));
        Assert.False(StoreTasks.IsKeyName(@"..\..\Run"));
        Assert.False(StoreTasks.IsKeyName(".."));
        Assert.True(StoreTasks.IsFullName(NotesFullName));
        Assert.False(StoreTasks.IsFullName("NoUnderscore"));
        Assert.False(StoreTasks.IsFullName("A_b}?x"));
        Assert.Equal("Contoso.Notes", StoreTasks.PackageNameOf("Contoso.Notes_k3x9w2p0q1z7a"));
    }

    // ---- the places ----

    [Fact]
    public void The_tasks_key_lies_where_Windows_keeps_it_below_a_stand_in()
    {
        // A stand-in's keys are Windows' own key paths below its User: the path of the tasks' key is the one
        // StartupTaskState reads for axKit's own package. No test asks for Windows' own places (PR-5.8).
        var run = StartupPlaces.For("0123456789AB", @"C:\run\home");
        const string user = @"Software\AxKit\Runs\0123456789AB\Startup\User\";
        Assert.Equal("HKEY_CURRENT_USER", run.StoreTasksKey.Hive.Name);
        Assert.Equal(user + StartupTaskState.SystemAppData, run.StoreTasksKey.Path);
        Assert.Equal(user + StartupTaskState.KeyOf("Fabrikam.Chat_m4p8r6t2v0x9b", "ChatStartup"), run.StoreTaskKeyOf(new StoreTask("Fabrikam.Chat_m4p8r6t2v0x9b", "ChatStartup", StoreTaskState.On)).Path);
        Assert.Equal("HKEY_CURRENT_USER", run.PackagesKey.Hive.Name);
        Assert.Equal(user + @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages", run.PackagesKey.Path);
        Assert.Equal(run.StoreTasksKey, run.RunKeyOf(StartupPlace.StoreApp));
    }
}

using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The Store's copy and its background apps (docs/axKit/SPEC.md AX-13.4a to AX-13.4c): which are started hidden as a
/// process starts, by the marker, the version, whether the process is a startup task's own start, and after an update
/// whether Windows holds an app's startup task as on.
/// </summary>
[Trait("Holds", "user-data")]
public class StoreFirstStartTests
{
    private static readonly Func<App, bool> On = _ => false;
    private static readonly Func<App, bool> Off = _ => true;

    /// <summary>Windows holds no startup task as on (or its state could not be read).</summary>
    private static readonly Func<App, bool> NoneOnInWindows = _ => false;

    [Fact]
    public void Only_the_Stores_copy_outside_a_test_run_starts_background_apps_itself()
    {
        Assert.True(StoreFirstStart.Applies(packaged: true, testRun: false));
        Assert.False(StoreFirstStart.Applies(packaged: false, testRun: false));
        Assert.False(StoreFirstStart.Applies(packaged: true, testRun: true));
    }

    [Fact]
    public void The_first_start_after_an_install_starts_every_background_app_of_both_kinds()
    {
        var verbs = StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: null, "5.11.0", On, NoneOnInWindows);

        Assert.Equal(Dispatch.Apps.Where(app => app.AtSignIn || app.InBackground).Select(app => app.Verb), verbs);
        Assert.Contains(Dispatch.AxOpen, verbs);
        Assert.Contains(Dispatch.AxTemplate, verbs);
    }

    [Fact]
    public void A_background_app_does_not_start_itself_again()
    {
        var verbs = StoreFirstStart.ToStart(Dispatch.AxOpen, startedHidden: true, marker: null, "5.11.0", On, NoneOnInWindows);

        Assert.DoesNotContain(Dispatch.AxOpen, verbs);
        Assert.Contains(Dispatch.AxClipboard, verbs);
        // axTemplate's own start is its browser, which starts the launcher itself.
        Assert.DoesNotContain(Dispatch.AxTemplate, StoreFirstStart.ToStart(Dispatch.AxTemplate, startedHidden: false, marker: null, "5.11.0", On, NoneOnInWindows));
    }

    [Fact]
    public void After_the_first_start_a_plain_start_of_the_same_version_starts_nothing()
    {
        Assert.Empty(StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "5.11.0", "5.11.0", On, _ => true));
        // A window app started with an option of that name is no startup task.
        Assert.Empty(StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: true, marker: "5.11.0", "5.11.0", On, _ => true));
    }

    [Fact]
    public void The_first_start_after_an_update_starts_the_app_without_a_startup_task_and_none_Windows_does_not_hold_on()
    {
        // The marker of an older version, and the empty marker earlier versions wrote.
        Assert.Equal([Dispatch.AxTemplate], StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "5.10.0", "5.11.0", On, NoneOnInWindows));
        Assert.Equal([Dispatch.AxTemplate], StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "", "5.11.0", On, NoneOnInWindows));
    }

    /// <summary>
    /// AX-13.4c (the maintainer's report of 2026-12-16: axOpen's hotkey gone after the Store's update): after an update,
    /// each app with a startup task that Windows holds as on is started too, and only those; never the app this
    /// process is.
    /// </summary>
    [Fact]
    public void The_first_start_after_an_update_starts_each_app_whose_startup_task_Windows_holds_on()
    {
        var verbs = StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "5.10.0", "5.11.0", On, app => app.Verb == Dispatch.AxOpen);
        Assert.Equal(Dispatch.Apps.Where(app => app.Verb == Dispatch.AxOpen || app.Verb == Dispatch.AxTemplate).Select(app => app.Verb), verbs);

        var all = StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "5.10.0", "5.11.0", On, _ => true);
        Assert.Equal(Dispatch.Apps.Where(app => app.AtSignIn || app.InBackground).Select(app => app.Verb), all);

        // The app that starts is never started again by itself, the update's first start being its own.
        var fromStart = StoreFirstStart.ToStart(Dispatch.AxOpen, startedHidden: true, marker: "5.10.0", "5.11.0", On, _ => true);
        Assert.DoesNotContain(Dispatch.AxOpen, fromStart);
        Assert.Contains(Dispatch.AxClipboard, fromStart);
        Assert.Contains(Dispatch.AxHelp, fromStart);
    }

    /// <summary>Windows' state is asked only at the first start after an update and only of the apps with a startup task: neither at the first start after the install nor at a sign-in.</summary>
    [Fact]
    public void Windows_state_is_asked_only_after_an_update_and_only_of_the_apps_with_a_startup_task()
    {
        var asked = new List<string>();
        bool Asked(App app)
        {
            asked.Add(app.Verb);
            return false;
        }

        StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: null, "5.11.0", On, Asked);
        StoreFirstStart.ToStart(Dispatch.AxClipboard, startedHidden: true, marker: "5.11.0", "5.11.0", On, Asked);
        StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "5.11.0", "5.11.0", On, Asked);
        Assert.Empty(asked);

        StoreFirstStart.ToStart(Dispatch.AxClipboard, startedHidden: false, marker: "5.10.0", "5.11.0", On, Asked);
        Assert.Equal(Dispatch.Apps.Where(app => app.AtSignIn && app.Verb != Dispatch.AxClipboard).Select(app => app.Verb), asked);
    }

    [Fact]
    public void A_startup_tasks_hidden_start_brings_the_app_without_one_along()
    {
        Assert.Equal([Dispatch.AxTemplate], StoreFirstStart.ToStart(Dispatch.AxClipboard, startedHidden: true, marker: "5.11.0", "5.11.0", On, _ => true));
        // Shown by its hotkey's own start or by the user: not the sign-in.
        Assert.Empty(StoreFirstStart.ToStart(Dispatch.AxClipboard, startedHidden: false, marker: "5.11.0", "5.11.0", On, _ => true));
    }

    [Fact]
    public void Its_own_setting_turned_off_keeps_it_from_starting_after_the_first_start()
    {
        Assert.Empty(StoreFirstStart.ToStart(Dispatch.AxClipboard, startedHidden: true, marker: "5.11.0", "5.11.0", Off, NoneOnInWindows));
        Assert.Empty(StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "5.10.0", "5.11.0", Off, NoneOnInWindows));
        // The setting is never asked of an app that has a startup task: Windows' own page decides for it.
        var asked = new List<string>();
        StoreFirstStart.ToStart(Dispatch.AxFile, startedHidden: false, marker: "5.10.0", "5.11.0", app => { asked.Add(app.Name); return false; }, _ => true);
        Assert.Equal(["axTemplate"], asked);
    }

    /// <summary>
    /// Windows' state of a startup task is read as on only from a DWORD of 2 (AX-13.4c): 0 and 1 are off, and so is
    /// anything else the undocumented place could hold, so that an app is never started on a value not understood.
    /// </summary>
    [Fact]
    public void A_startup_task_is_on_only_for_a_DWORD_of_two()
    {
        Assert.True(StartupTaskState.IsOn(2));
        Assert.False(StartupTaskState.IsOn(0));
        Assert.False(StartupTaskState.IsOn(1));
        Assert.False(StartupTaskState.IsOn(3));
        Assert.False(StartupTaskState.IsOn(-2));
        Assert.False(StartupTaskState.IsOn(null));
        Assert.False(StartupTaskState.IsOn("2"));
        Assert.False(StartupTaskState.IsOn(2L));
        Assert.False(StartupTaskState.IsOn(new byte[] { 2, 0, 0, 0 }));
        Assert.False(StartupTaskState.IsOn(new[] { "2" }));
    }

    [Fact]
    public void A_startup_tasks_state_is_read_under_the_package_family_and_the_tasks_id()
    {
        Assert.Equal(
            @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\axKit.axKit_abc\AxOpen",
            StartupTaskState.KeyOf("axKit.axKit_abc", "AxOpen"));
        // Outside a package, as a test process is, nothing is read and nothing is on; nor for an app without a task.
        Assert.Null(PackageIdentity.FamilyName);
        Assert.All(Dispatch.Apps, app => Assert.False(StartupTaskState.HoldsOn(app)));
    }

    [Fact]
    public void The_setting_is_off_only_when_the_file_says_so()
    {
        Assert.True(SignInStart.TurnedOff("{ \"hotkey\": \"Ctrl+Shift+Semicolon\", \"startWithWindows\": false }"));
        Assert.True(SignInStart.TurnedOff("{ \"StartWithWindows\": false }"));
        Assert.False(SignInStart.TurnedOff("{ \"startWithWindows\": true }"));
        Assert.False(SignInStart.TurnedOff("{ \"checkForUpdates\": false }"));
        Assert.False(SignInStart.TurnedOff(null));
        Assert.False(SignInStart.TurnedOff(""));
        Assert.False(SignInStart.TurnedOff("{ not json"));
        Assert.False(SignInStart.TurnedOff("[false]"));
    }

    [Fact]
    public void The_run_key_is_the_users_and_never_a_test_runs_or_the_Store_copys()
    {
        // Were a test run's window to apply it, with the setting off it would delete the user's own value.
        Assert.True(SignInStart.Applies(packaged: false, testRun: false));
        Assert.False(SignInStart.Applies(packaged: false, testRun: true));
        Assert.False(SignInStart.Applies(packaged: true, testRun: false));
        // And Apply asks it with the run's own answer, before it opens the key.
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Core", "SignInStart.cs"));
        var apply = source[source.IndexOf("public static void Apply(", StringComparison.Ordinal)..];
        var asked = apply.IndexOf("if (!Applies(PackageIdentity.IsPackaged, AutomationEnvironment.Requested)", StringComparison.Ordinal);
        Assert.InRange(asked, 0, apply.IndexOf("Registry.CurrentUser", StringComparison.Ordinal));
        // And the settings door with it: Start with Windows is never changed through axKit Tools (mcp.md MC-7).
        var door = apply.IndexOf("ToolDoor.SettingsCheck() is not null", StringComparison.Ordinal);
        Assert.InRange(door, 0, apply.IndexOf("Registry.CurrentUser", StringComparison.Ordinal));
    }

    [Fact]
    public void The_marker_is_kept_with_the_local_files_which_a_package_removes_with_itself()
    {
        Assert.EndsWith(Path.Combine("AxKit", "store-first-start.done"), StoreFirstStart.MarkerFile);
        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), StoreFirstStart.MarkerFile);
    }

    [Fact]
    public void An_app_in_the_background_without_an_entry_is_no_startup_task()
    {
        // The package's manifest gives a startup task to an app with AtSignIn, which needs an entry (AX-13.2).
        Assert.All(Dispatch.Apps.Where(app => app.InBackground), app => Assert.False(app.AtSignIn || app.StoreEntry));
    }
}

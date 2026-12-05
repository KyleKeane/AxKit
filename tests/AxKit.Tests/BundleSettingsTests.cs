using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The bundle's one update switch (docs/axKit/SPEC.md AX-3.1, 2026-11-24): on by default, off when any app of before had turned it off.</summary>
public sealed class BundleSettingsTests
{
    [Fact]
    public void Without_the_file_the_switch_follows_the_apps_of_before()
    {
        Assert.True(BundleSettings.FromApps([]));
        Assert.True(BundleSettings.FromApps([null, "{\"checkForUpdates\": true}", "{}"]));
        Assert.False(BundleSettings.FromApps(["{\"checkForUpdates\": true}", "{\"fontSize\": 12, \"checkForUpdates\": false}"]));
        // A file that does not read decides nothing.
        Assert.True(BundleSettings.FromApps(["not json", "[1, 2]"]));
    }

    /// <summary>
    /// The second look at the rename to axChatCloud, S3-1 (rule 8): every released user's update check is still in an
    /// app's own file, and one who refused it in axClaude has it in axClaude.json, while axChatCloud.json is there only
    /// once that window has started. So the files read are every app's under its name and under every name it had.
    /// </summary>
    [Fact]
    public void The_apps_files_of_before_include_the_former_names()
    {
        var names = BundleSettings.AppFileNames().ToList();
        Assert.Contains("axChatCloud", names);
        Assert.Contains("axClaude", names);
        Assert.Contains("axDescribe", names);
        foreach (var app in Dispatch.Apps)
        {
            Assert.Contains(app.Name, names);
            Assert.All(Dispatch.FormerNamesOf(app), former => Assert.Contains(former, names));
        }

        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void The_file_once_written_is_what_counts()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var path = Path.Combine(temp.Path, "bundle.json");
        Assert.False(BundleSettings.Read(path, () => ["{\"checkForUpdates\": false}"]).CheckForUpdates);

        // The first change of another switch writes the update check the apps of before gave.
        Assert.True(BundleSettings.Change(path, () => ["{\"checkForUpdates\": false}"], settings => settings.KeepEventLog = true));
        Assert.False(BundleSettings.Read(path, () => []).CheckForUpdates);

        Assert.True(BundleSettings.Change(path, () => [], settings => settings.CheckForUpdates = true));
        Assert.True(BundleSettings.Read(path, () => ["{\"checkForUpdates\": false}"]).CheckForUpdates);
    }

    [Fact]
    public void A_file_that_does_not_read_gives_no_update_check_for_that_run()
    {
        // Review, 2026-11-27: the default is on, so a damaged or held file brought back a check the user had turned off.
        using var temp = new TempFolder("bundle-settings-tests");
        var path = temp.File("bundle.json", "{ \"checkForUpdates\": false }");
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(BundleSettings.Read(path, () => []).CheckForUpdates);
        }

        var damaged = temp.File(Path.Combine("damaged", "bundle.json"), "{ not json");
        Assert.False(BundleSettings.Read(damaged, () => []).CheckForUpdates);

        // One value that does not read: the rest is the file's, and the check stays off, through a change of the other switch too.
        var partly = temp.File(Path.Combine("partly", "bundle.json"), "{ \"checkForUpdates\": \"no\", \"keepEventLog\": true }");
        var read = BundleSettings.Read(partly, () => []);
        Assert.False(read.CheckForUpdates);
        Assert.True(read.KeepEventLog);
        Assert.True(BundleSettings.Change(partly, () => [], settings => settings.KeepEventLog = false));
        Assert.False(BundleSettings.Read(partly, () => []).CheckForUpdates);

        // A file that reads is what it says.
        var whole = temp.File(Path.Combine("whole", "bundle.json"), "{ \"checkForUpdates\": true }");
        Assert.True(BundleSettings.Read(whole, () => []).CheckForUpdates);
    }
}

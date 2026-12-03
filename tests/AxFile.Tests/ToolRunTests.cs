using AxFile.Core;
using AxKit.Core;

namespace AxFile.Tests;

/// <summary>
/// axFile's file operations in a run through axKit Tools (docs/axKit/mcp.md MC-7; the second look at c48220bd, M2):
/// a rename, a delete, a move or a copy with a path in axKit's settings folder or its local folder is refused in a run
/// the user allowed as in one he was not asked about, with the settings sentence, and nothing changes; outside a run,
/// and for any other path in a run he allowed, it goes on. The settings folder is the test process's own
/// (<c>TestToolPaths</c>), never the user's.
/// </summary>
public sealed class ToolRunTests : IDisposable
{
    private readonly string _settings = Path.Combine(ToolPaths.Folders.SettingsFolder, "axfile-" + Guid.NewGuid().ToString("N"));
    private readonly TempFolder _folder = new("axfile-toolrun");

    public ToolRunTests() => Directory.CreateDirectory(_settings);

    public void Dispose()
    {
        _folder.Dispose();
        Directory.Delete(_settings, recursive: true);
    }

    private static T InRun<T>(ToolRunState state, Func<T> work) => ToolScope.Run(new ToolRun(state, "Claude", null), work);

    [Theory]
    [InlineData(ToolRunState.Allowed)]
    [InlineData(ToolRunState.Unasked)]
    public void A_rename_in_the_settings_folder_is_refused_in_every_run_and_goes_on_outside(ToolRunState state)
    {
        var file = Path.Combine(_settings, "axDown.json");
        File.WriteAllText(file, "{}");
        var refused = Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => FileOperations.Rename(file, "axDown.old")));
        Assert.Equal(ToolDoor.SettingsRefusal, refused.Message);
        Assert.True(File.Exists(file));

        // Outside a run, the user's own rename goes on.
        var renamed = FileOperations.Rename(file, "axDown.old");
        Assert.True(File.Exists(renamed));
        Assert.False(File.Exists(file));
    }

    [Theory]
    [InlineData(ToolRunState.Allowed)]
    [InlineData(ToolRunState.Unasked)]
    public async Task A_delete_a_move_and_a_copy_touching_the_settings_folder_are_refused_in_every_run(ToolRunState state)
    {
        var file = Path.Combine(_settings, "consent.json");
        File.WriteAllText(file, "{}");
        var mine = Path.Combine(_folder.Path, "mine.txt");
        File.WriteAllText(mine, "x");

        Assert.Equal(ToolDoor.SettingsRefusal, await InRun(state, () => FileOperations.DeleteToRecycleBinAsync([file])));
        Assert.Equal(ToolDoor.SettingsRefusal, await InRun(state, () => FileOperations.DeleteToRecycleBinAsync([mine, file])));
        // Out of the settings folder, and into it.
        Assert.Equal(ToolDoor.SettingsRefusal, await InRun(state, () => FileOperations.CopyOrMoveAsync([file], [Path.Combine(_folder.Path, "consent.json")], move: true)));
        Assert.Equal(ToolDoor.SettingsRefusal, await InRun(state, () => FileOperations.CopyOrMoveAsync([mine], [Path.Combine(_settings, "mine.txt")], move: false)));
        Assert.True(File.Exists(file));
        Assert.True(File.Exists(mine));
        Assert.False(File.Exists(Path.Combine(_settings, "mine.txt")));

        // The same door passes the user's own delete (not run here: it would reach the Recycle Bin).
        Assert.Null(ToolDoor.WriteCheck(file, [file]));
    }

    [Fact]
    public async Task An_allowed_run_still_copies_outside_axKits_folders()
    {
        var mine = Path.Combine(_folder.Path, "mine.txt");
        File.WriteAllText(mine, "x");
        var copy = Path.Combine(_folder.Path, "copy.txt");
        Assert.Null(await InRun(ToolRunState.Allowed, () => FileOperations.CopyOrMoveAsync([mine], [copy], move: false)));
        Assert.True(File.Exists(copy));
    }
}

using AxFile.Core;
using AxKit.Core;

namespace AxFile.Tests;

/// <summary>
/// axFile's file operations in a run through axKit Tools (docs/axKit/mcp.md MC-7; the second look at c48220bd, M2):
/// a rename, a delete, a move or a copy with a path in axKit's settings folder or its local folder is refused in a run
/// the user allowed as in one he was not asked about, with the words of the place's rule (<see cref="ToolPaths.Words"/>;
/// the look at 6da8155d, M1), and nothing changes; outside a run, and for any other path in a run he allowed, it goes
/// on. An entry there is neither opened nor previewed in a run either (the look at 6da8155d, M2). The settings folder
/// is the test process's own (<c>TestToolPaths</c>), never the user's.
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
        Assert.Equal(ToolPaths.Words(file, 0), refused.Message);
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

        Assert.Equal(ToolPaths.Words(file, 0), await InRun(state, () => FileOperations.DeleteToRecycleBinAsync([file])));
        Assert.Equal(ToolPaths.Words(file, 0), await InRun(state, () => FileOperations.DeleteToRecycleBinAsync([mine, file])));
        // Out of the settings folder, and into it.
        Assert.Equal(ToolPaths.Words(file, 0), await InRun(state, () => FileOperations.CopyOrMoveAsync([file], [Path.Combine(_folder.Path, "consent.json")], move: true)));
        var into = Path.Combine(_settings, "mine.txt");
        Assert.Equal(ToolPaths.Words(into, 0), await InRun(state, () => FileOperations.CopyOrMoveAsync([mine], [into], move: false)));
        Assert.True(File.Exists(file));
        Assert.True(File.Exists(mine));
        Assert.False(File.Exists(into));

        // The same door passes the user's own delete, carried out by the test's own delete in the shell's place (the
        // look at 1730bc60), never the user's Recycle Bin.
        FileOperations.DeleteInTests = paths =>
        {
            foreach (var path in paths)
            {
                File.Delete(path);
            }

            return null;
        };
        try
        {
            Assert.Null(await FileOperations.DeleteToRecycleBinAsync([file]));
            Assert.False(File.Exists(file));
            Assert.Equal(ToolDoor.Refusal(Door.WriteFile), await InRun(ToolRunState.Unasked, () => FileOperations.DeleteToRecycleBinAsync([mine])));
            Assert.True(File.Exists(mine));
        }
        finally
        {
            FileOperations.DeleteInTests = null;
        }
    }

    [Theory]
    [InlineData(ToolRunState.Allowed)]
    [InlineData(ToolRunState.Unasked)]
    public void A_compress_never_reads_a_place_no_tool_reaches(ToolRunState state)
    {
        // The look at 1730bc60, M1: the settings folder compressed into a zip, or a project with its .git folder, is
        // refused before anything is written, in the words of the place's rule; the user's own compress goes on.
        File.WriteAllText(Path.Combine(_settings, "consent.json"), "{}");
        var project = Directory.CreateDirectory(Path.Combine(_folder.Path, "project")).FullName;
        File.WriteAllText(Path.Combine(project, "notes.md"), "x");
        var git = Directory.CreateDirectory(Path.Combine(project, ".git")).FullName;
        File.WriteAllText(Path.Combine(git, "config"), "[core]");

        var refused = Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Archives.Compress([_settings], _folder.Path)));
        Assert.Equal(ToolPaths.Words(_settings, 0), refused.Message);
        refused = Assert.Throws<UnauthorizedAccessException>(() => InRun(state, () => Archives.Compress([project], _folder.Path)));
        Assert.Equal(ToolPaths.Words(git, 2), refused.Message);
        Assert.Empty(Directory.GetFiles(_folder.Path, "*.zip"));

        Assert.EndsWith("project.zip", Archives.Compress([project], _folder.Path), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(".git/config", ".git", 2)]
    [InlineData(".claude/settings.json", ".claude", 1)]
    [InlineData("CLAUDE.md", "CLAUDE.md", 4)]
    [InlineData("sub/.mcp.json", @"sub\.mcp.json", 3)]
    public void An_extract_never_plants_a_file_a_program_obeys(string entryName, string refusedPart, int rule)
    {
        // The look at 1730bc60, M1: every entry's destination is judged before anything is written, in an allowed run.
        var zip = Path.Combine(_folder.Path, "parts.zip");
        using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
        {
            archive.CreateEntry("readme.txt");
            archive.CreateEntry(entryName);
        }

        var refused = Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Allowed, () => Archives.Extract(zip, _folder.Path)));
        var landed = Path.Combine(_folder.Path, "parts", entryName.Replace('/', Path.DirectorySeparatorChar));
        Assert.Equal(ToolPaths.Words(landed, rule), refused.Message);
        Assert.Contains(refusedPart, refused.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(_folder.Path, "parts")));

        // The user's own extract writes it.
        Assert.True(File.Exists(Path.Combine(Archives.Extract(zip, _folder.Path), entryName.Replace('/', Path.DirectorySeparatorChar))));
    }

    [Fact]
    public void An_entry_in_the_settings_folder_is_neither_opened_nor_previewed_in_an_allowed_run()
    {
        // The look at 6da8155d, M2: Enter on a folder reads it (FolderListing.Read, which the window's ShowFolderAsync
        // asks first too), Enter on a file hands it to Windows after ToolDoor.PathCheck, Shift+Enter starts axPreview or
        // a new axFile on it (WindowMenu.Start, whose door is ToolDoor.AppStart).
        var file = Path.Combine(_settings, "consent.json");
        File.WriteAllText(file, "{}");
        var folder = Directory.CreateDirectory(Path.Combine(_settings, "inner")).FullName;

        var refused = Assert.Throws<UnauthorizedAccessException>(() => InRun(ToolRunState.Allowed, () => FolderListing.Read(folder, showHidden: true, showDotFiles: true)));
        Assert.Equal(ToolPaths.Words(folder, 0), refused.Message);
        Assert.Equal(ToolPaths.Words(file, 0), InRun(ToolRunState.Allowed, () => ToolDoor.PathCheck(file)));
        Assert.Equal(ToolPaths.Words(file, 0), InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(Dispatch.AxPreview, [file])));
        Assert.Equal(ToolPaths.Words(folder, 0), InRun(ToolRunState.Allowed, () => ToolDoor.AppStart(Dispatch.AxFile, [folder])));

        // Outside a run, the user opens his own settings folder.
        Assert.Empty(FolderListing.Read(folder, showHidden: true, showDotFiles: true).Entries);
        Assert.Null(ToolDoor.PathCheck(file));
        Assert.Null(ToolDoor.AppStart(Dispatch.AxPreview, [file]));
    }

    [Fact]
    public async Task An_allowed_run_still_copies_outside_axKits_folders()
    {
        var mine = Path.Combine(_folder.Path, "mine.txt");
        File.WriteAllText(mine, "x");
        var copy = Path.Combine(_folder.Path, "copy.txt");
        Assert.Null(await InRun(ToolRunState.Allowed, () => FileOperations.CopyOrMoveAsync([mine], [copy], move: false)));
        Assert.True(File.Exists(copy));
        Assert.Equal(2, InRun(ToolRunState.Allowed, () => FolderListing.Read(_folder.Path, showHidden: true, showDotFiles: true)).Entries.Count);
    }
}

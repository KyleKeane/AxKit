using AxFile.Core;

namespace AxFile.Tests;

/// <summary>Completion in the Go to folder field (docs/axFile/SPEC.md AF-3.3, AF-D12), over a temporary folder.</summary>
public sealed class PathCompletionTests : IDisposable
{
    private readonly TempFolder _folder = new("axfile-completion");

    public PathCompletionTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder.Path, "Documents", "inner"));
        Directory.CreateDirectory(Path.Combine(_folder.Path, "downloads"));
        File.WriteAllText(Path.Combine(_folder.Path, "draft10.txt"), "x");
        File.WriteAllText(Path.Combine(_folder.Path, "draft2.txt"), "x");
        File.WriteAllText(Path.Combine(_folder.Path, "notes.md"), "x");
        File.WriteAllText(Path.Combine(_folder.Path, ".dotfile"), "x");
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_typed_path_splits_at_its_last_backslash()
    {
        Assert.Equal((@"C:\Data\", "Pu"), PathCompletion.Split(@"C:\Data\Pu", null));
        Assert.Equal((@"C:\", string.Empty), PathCompletion.Split(@"C:\", null));
        Assert.Equal((@"C:\Data\", "x"), PathCompletion.Split(" \"C:/Data/x\" ", null));
    }

    [Fact]
    public void A_name_alone_or_a_relative_folder_is_in_the_folder_shown()
    {
        Assert.Equal((_folder.Path, "do"), PathCompletion.Split("do", _folder.Path));
        Assert.Equal((Path.Combine(_folder.Path, @"Documents\"), "in"), PathCompletion.Split(@"Documents\in", _folder.Path));
    }

    [Fact]
    public void An_empty_text_a_drive_letter_or_any_text_at_This_PC_completes_among_the_drives()
    {
        Assert.Equal((null, string.Empty), PathCompletion.Split(string.Empty, null));
        Assert.Equal((null, "C:"), PathCompletion.Split("C:", _folder.Path));
        Assert.Equal((null, "c"), PathCompletion.Split("c", FolderListing.ThisPC));
        Assert.Equal((null, @"x\y"), PathCompletion.Split(@"x\y", FolderListing.ThisPC));
    }

    [Fact]
    public void Environment_variables_are_expanded()
    {
        Environment.SetEnvironmentVariable("AXFILE_COMPLETION_TEST", _folder.Path);
        Assert.Equal((_folder.Path + "\\", "no"), PathCompletion.Split(@"%AXFILE_COMPLETION_TEST%\no", null));
    }

    [Fact]
    public void Candidates_start_with_the_text_folders_first_in_natural_order_a_folder_ending_in_a_backslash()
    {
        var found = PathCompletion.Candidates(_folder.Path, "D", showHidden: false, showDotFiles: false);

        Assert.Equal(
            [
                new Completion(Path.Combine(_folder.Path, @"Documents\"), "Documents, folder", "Documents"),
                new Completion(Path.Combine(_folder.Path, @"downloads\"), "downloads, folder", "downloads"),
                new Completion(Path.Combine(_folder.Path, "draft2.txt"), "draft2.txt", "draft2.txt"),
                new Completion(Path.Combine(_folder.Path, "draft10.txt"), "draft10.txt", "draft10.txt"),
            ],
            found);
    }

    [Fact]
    public void An_empty_start_lists_the_whole_folder_with_period_names_as_the_list_shows_them()
    {
        Assert.Equal(5, PathCompletion.Candidates(_folder.Path + "\\", string.Empty, showHidden: false, showDotFiles: false).Count);
        Assert.Equal(6, PathCompletion.Candidates(_folder.Path, string.Empty, showHidden: false, showDotFiles: true).Count);
        Assert.Equal(Path.Combine(_folder.Path, @"Documents\inner\"), PathCompletion.Candidates(Path.Combine(_folder.Path, "Documents"), "i", false, false).Single().Text);
    }

    [Fact]
    public void A_folder_that_cannot_be_read_has_no_candidates()
    {
        Assert.Empty(PathCompletion.Candidates(Path.Combine(_folder.Path, "missing"), string.Empty, false, false));
    }

    [Fact]
    public void A_completion_is_said_with_its_place()
    {
        Assert.Equal("Documents, folder, 2 of 5", PathCompletion.Spoken(new Completion(@"C:\Documents\", "Documents, folder"), 1, 5));
    }

    [Fact]
    public void A_bookmark_completion_says_bookmark_after_its_type_and_going_into_one_says_no_place()
    {
        var folder = new Completion(@"C:\Documents\", "Documents, folder", "Documents");
        Assert.Equal("Documents, folder, bookmark, 2 of 5", PathCompletion.Spoken(folder, 1, 5, bookmark: true));
        Assert.Equal("Documents, folder", PathCompletion.SpokenInto(folder));
        Assert.Equal("Documents, folder, bookmark", PathCompletion.SpokenInto(folder, bookmark: true));
        Assert.Equal("a.txt, bookmark", PathCompletion.SpokenInto(new Completion(@"C:\a.txt", "a.txt", "a.txt"), bookmark: true));
        // A completion whose name is not known says the word after its type all the same (AF-3.9, 2026-12-21).
        Assert.Equal("Documents, folder, bookmark", PathCompletion.SpokenInto(new Completion(@"C:\Documents\", "Documents, folder"), bookmark: true));
    }

    [Fact]
    public void An_empty_text_completes_among_the_drives_with_a_folder_shown()
    {
        // The level Alt+Left reaches from a drive's root (AF-3.3): never the folder shown.
        Assert.Equal((null, string.Empty), PathCompletion.Split(string.Empty, _folder.Path));
        Assert.Equal((null, string.Empty), PathCompletion.Split("  ", _folder.Path));
    }

    [Fact]
    public void Back_a_level_cuts_the_name_being_typed_back_to_its_folder()
    {
        Assert.Equal((@"C:\Work\sam\", "sam"), PathCompletion.BackALevel(@"C:\Work\sam\Doc"));
    }

    [Fact]
    public void Back_a_level_from_a_folder_ending_in_a_backslash_leaves_that_folder()
    {
        Assert.Equal((@"C:\Work\", "Work"), PathCompletion.BackALevel(@"C:\Work\sam\"));
        Assert.Equal((@"C:\", "C:"), PathCompletion.BackALevel(@"C:\Work\"));
        Assert.Equal((@"C:\", "C:"), PathCompletion.BackALevel(@"C:\Users"));
    }

    [Fact]
    public void Back_a_level_from_a_drives_root_is_the_empty_field_of_the_drives()
    {
        Assert.Equal((string.Empty, "Drives"), PathCompletion.BackALevel(@"C:\"));
        Assert.Equal((string.Empty, PathCompletion.DrivesWord), PathCompletion.BackALevel("C:"));
    }

    [Fact]
    public void Back_a_level_in_an_empty_field_is_nothing()
    {
        Assert.Null(PathCompletion.BackALevel(string.Empty));
        Assert.Null(PathCompletion.BackALevel("   "));
    }

    [Fact]
    public void Back_a_level_from_a_bare_name_is_the_empty_field()
    {
        Assert.Equal((string.Empty, "Drives"), PathCompletion.BackALevel("notes"));
    }

    [Fact]
    public void An_environment_variable_is_one_part_as_typed()
    {
        Assert.Equal((@"%USERPROFILE%\", "%USERPROFILE%"), PathCompletion.BackALevel(@"%USERPROFILE%\Downloads\"));
        Assert.Equal((@"%USERPROFILE%\", "%USERPROFILE%"), PathCompletion.BackALevel(@"%USERPROFILE%\Down"));
        Assert.Equal((string.Empty, "Drives"), PathCompletion.BackALevel(@"%USERPROFILE%\"));
    }

    [Fact]
    public void A_network_path_keeps_its_server_and_share_together()
    {
        Assert.Equal((@"\\server\share\", "share"), PathCompletion.BackALevel(@"\\server\share\folder\"));
        Assert.Equal((@"\\server\share\", "share"), PathCompletion.BackALevel(@"\\server\share\fo"));
        Assert.Equal((string.Empty, "Drives"), PathCompletion.BackALevel(@"\\server\share\"));
        Assert.Equal((string.Empty, "Drives"), PathCompletion.BackALevel(@"\\server\share"));
        Assert.Equal((string.Empty, "Drives"), PathCompletion.BackALevel(@"\\server\"));
        Assert.Equal((string.Empty, "Drives"), PathCompletion.BackALevel(@"\\"));
    }

    [Fact]
    public void Back_a_level_takes_forward_slashes_and_quotes_as_the_completion_does()
    {
        Assert.Equal((@"C:\Work\", "Work"), PathCompletion.BackALevel("\"C:/Work/sam/\""));
    }

    [Fact]
    public void Back_a_level_step_by_step_reaches_the_drives_and_stops()
    {
        var text = @"C:\Work\sam\Doc";
        var said = new List<string>();
        while (PathCompletion.BackALevel(text) is { } back)
        {
            said.Add(back.Said);
            text = back.Text;
        }

        Assert.Equal(["sam", "Work", "C:", "Drives"], said);
        Assert.Equal(string.Empty, text);
    }
}

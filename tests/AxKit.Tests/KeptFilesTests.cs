using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The pictures axKit writes by the time keep the newest few (<see cref="KeptFiles"/>): by the name's time stamp, only
/// files of the exact pattern directly in the folder, a failed delete skipped. Each test works in a folder of its own
/// under the temporary folder.
/// </summary>
public sealed class KeptFilesTests
{
    private static string Name(int index) => $"clipboard-20260101-{index:D6}.png";

    [Fact]
    public void The_newest_few_stay_by_the_time_stamp_and_the_older_ones_go()
    {
        using var temp = new TempFolder("kept-files-newest");
        for (var index = 0; index < KeptFiles.PicturesKept + 5; index++)
        {
            File.WriteAllText(Path.Combine(temp.Path, Name(index)), "x");
        }

        var failed = KeptFiles.KeepNewestClipboardPictures(temp.Path);

        Assert.Equal(0, failed);
        var left = Directory.GetFiles(temp.Path).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(KeptFiles.PicturesKept, left.Length);
        Assert.Equal(Name(5), left[0]);
        Assert.Equal(Name(KeptFiles.PicturesKept + 4), left[^1]);
    }

    [Fact]
    public void Fewer_than_the_few_are_all_kept()
    {
        using var temp = new TempFolder("kept-files-few");
        File.WriteAllText(Path.Combine(temp.Path, Name(1)), "x");

        KeptFiles.KeepNewestClipboardPictures(temp.Path);

        Assert.True(File.Exists(Path.Combine(temp.Path, Name(1))));
    }

    [Fact]
    public void Only_the_exact_name_is_ever_deleted()
    {
        using var temp = new TempFolder("kept-files-pattern");
        var others = new[] { "clipboard-20260101-000001.png.txt", "clipboard-20260101-000001.PNGX", "clipboard-notes.png", "my-clipboard-20260101-000001.png", "clipboard-20260101-0001.png", "0000.png", "a.txt" };
        foreach (var other in others)
        {
            File.WriteAllText(Path.Combine(temp.Path, other), "x");
        }

        // Enough real ones that the pruning is certainly at work.
        for (var index = 0; index < KeptFiles.PicturesKept + 3; index++)
        {
            File.WriteAllText(Path.Combine(temp.Path, Name(index + 10)), "x");
        }

        KeptFiles.KeepNewestClipboardPictures(temp.Path);

        foreach (var other in others)
        {
            Assert.True(File.Exists(Path.Combine(temp.Path, other)), other + " must stay");
        }

        Assert.False(File.Exists(Path.Combine(temp.Path, Name(10))));
    }

    [Fact]
    public void A_folder_of_that_name_and_a_file_in_a_folder_below_stay()
    {
        using var temp = new TempFolder("kept-files-below");
        var folderOfThatName = Path.Combine(temp.Path, "clipboard-20260101-000001.png");
        Directory.CreateDirectory(folderOfThatName);
        File.WriteAllText(Path.Combine(folderOfThatName, "inside.png"), "x");
        var below = Path.Combine(temp.Path, "below");
        Directory.CreateDirectory(below);
        for (var index = 0; index < KeptFiles.PicturesKept + 3; index++)
        {
            File.WriteAllText(Path.Combine(below, Name(index)), "x");
        }

        for (var index = 0; index < KeptFiles.PicturesKept + 3; index++)
        {
            File.WriteAllText(Path.Combine(temp.Path, Name(index + 100)), "x");
        }

        KeptFiles.KeepNewestClipboardPictures(temp.Path);

        Assert.True(Directory.Exists(folderOfThatName));
        Assert.True(File.Exists(Path.Combine(folderOfThatName, "inside.png")));
        Assert.Equal(KeptFiles.PicturesKept + 3, Directory.GetFiles(below).Length);
        Assert.Equal(KeptFiles.PicturesKept, Directory.GetFiles(temp.Path).Length);
    }

    [Fact]
    public void A_file_open_elsewhere_is_skipped_and_the_rest_still_go()
    {
        using var temp = new TempFolder("kept-files-locked");
        for (var index = 0; index < KeptFiles.PicturesKept + 3; index++)
        {
            File.WriteAllText(Path.Combine(temp.Path, Name(index)), "x");
        }

        int failed;
        using (new FileStream(Path.Combine(temp.Path, Name(0)), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            failed = KeptFiles.KeepNewestClipboardPictures(temp.Path);
            Assert.True(File.Exists(Path.Combine(temp.Path, Name(0))));
        }

        Assert.Equal(1, failed);
        Assert.False(File.Exists(Path.Combine(temp.Path, Name(1))));
        Assert.False(File.Exists(Path.Combine(temp.Path, Name(2))));

        // The next picture tries again.
        Assert.Equal(0, KeptFiles.KeepNewestClipboardPictures(temp.Path));
        Assert.False(File.Exists(Path.Combine(temp.Path, Name(0))));
    }

    [Fact]
    public void A_missing_folder_is_nothing_to_do()
    {
        using var temp = new TempFolder("kept-files-missing");
        Assert.Equal(0, KeptFiles.KeepNewestClipboardPictures(Path.Combine(temp.Path, "none")));
    }
}

using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The pictures axKit writes that are not kept for good (<see cref="KeptFiles"/>): axHelp's screenshots keep the newest
/// few (<see cref="KeptFiles.KeepNewest"/>); a picture read from the clipboard lives as long as the window that read it
/// (an open handle sharing reading alone, deleted as the window closes), and a window that starts deletes what no living
/// window holds. Each test works in a folder of its own under the temporary folder.
/// </summary>
public sealed class KeptFilesTests
{
    private static string Name(int index) => $"clipboard-20260101-{index:D6}.png";

    private static string Make(string folder, string name)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, "x");
        return path;
    }

    [Fact]
    public void The_newest_few_stay_by_the_time_stamp_and_the_older_ones_go()
    {
        using var temp = new TempFolder("kept-files-newest");
        for (var index = 0; index < KeptFiles.PicturesKept + 5; index++)
        {
            Make(temp.Path, Name(index));
        }

        var failed = KeptFiles.KeepNewest(temp.Path, "clipboard-*.png", KeptFiles.PicturesKept, KeptFiles.IsClipboardPicture);

        Assert.Equal(0, failed);
        Assert.Equal(KeptFiles.PicturesKept, Directory.GetFiles(temp.Path).Length);
    }

    [Fact]
    public void A_picture_a_window_holds_survives_the_sweep_and_a_free_one_goes()
    {
        using var temp = new TempFolder("kept-files-sweep");
        var held = Make(temp.Path, Name(1));
        var free = Make(temp.Path, Name(2));

        using (var hold = KeptFiles.HoldPicture(held))
        {
            Assert.NotNull(hold);
            Assert.Equal(1, KeptFiles.DeleteLeftPictures(temp.Path));
            Assert.True(File.Exists(held));
            Assert.False(File.Exists(free));

            // The held file can still be read, by another reader, while it is held.
            using var reader = new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read);
            Assert.Equal(1, reader.Length);
        }

        // The window ended badly: the handle is gone, and the next window's start deletes it.
        Assert.Equal(1, KeptFiles.DeleteLeftPictures(temp.Path));
        Assert.False(File.Exists(held));
    }

    [Fact]
    public void A_file_of_another_name_or_place_is_never_touched_by_the_sweep()
    {
        using var temp = new TempFolder("kept-files-pattern");
        var others = new[] { "clipboard-20260101-000001.png.txt", "clipboard-20260101-000001.PNGX", "clipboard-notes.png", "my-clipboard-20260101-000001.png", "clipboard-20260101-0001.png", "0000.png", "a.txt" };
        foreach (var other in others)
        {
            Make(temp.Path, other);
        }

        var folderOfThatName = Path.Combine(temp.Path, "clipboard-20260101-000009.png");
        Directory.CreateDirectory(folderOfThatName);
        Make(folderOfThatName, "inside.png");
        var below = Path.Combine(temp.Path, "below");
        Directory.CreateDirectory(below);
        Make(below, Name(3));
        Make(temp.Path, Name(4));

        Assert.Equal(1, KeptFiles.DeleteLeftPictures(temp.Path));

        foreach (var other in others)
        {
            Assert.True(File.Exists(Path.Combine(temp.Path, other)), other + " must stay");
        }

        Assert.True(File.Exists(Path.Combine(folderOfThatName, "inside.png")));
        Assert.True(File.Exists(Path.Combine(below, Name(3))));
        Assert.False(File.Exists(Path.Combine(temp.Path, Name(4))));
    }

    [Fact]
    public void Closing_closes_the_handles_and_deletes_the_held_pictures_only()
    {
        using var temp = new TempFolder("kept-files-release");
        var first = Make(temp.Path, Name(1));
        var second = Make(temp.Path, Name(2));
        var other = Make(temp.Path, Name(3));
        var held = new List<FileStream> { KeptFiles.HoldPicture(first)!, KeptFiles.HoldPicture(second)! };

        KeptFiles.ReleasePictures(held);

        Assert.False(File.Exists(first));
        Assert.False(File.Exists(second));
        Assert.True(File.Exists(other));
    }

    [Fact]
    public void A_delete_that_fails_is_skipped_and_the_sweep_takes_it_later()
    {
        using var temp = new TempFolder("kept-files-release-fails");
        var path = Make(temp.Path, Name(1));
        var held = new List<FileStream> { KeptFiles.HoldPicture(path)! };

        // Another handle that refuses a delete: this window's own is closed, the delete fails, nothing throws.
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            KeptFiles.ReleasePictures(held);
            Assert.True(File.Exists(path));
        }

        Assert.Equal(1, KeptFiles.DeleteLeftPictures(temp.Path));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void The_file_door_refusing_deletes_nothing()
    {
        using var temp = new TempFolder("kept-files-door");
        var path = Make(temp.Path, Name(1));
        var free = Make(temp.Path, Name(2));
        var held = new List<FileStream> { KeptFiles.HoldPicture(path)! };

        var swept = -1;
        ToolScope.Run(new ToolRun(ToolRunState.Unasked, "Claude", null), () =>
        {
            KeptFiles.ReleasePictures(held);
            swept = KeptFiles.DeleteLeftPictures(temp.Path);
            return 0;
        });

        Assert.Equal(0, swept);
        Assert.True(File.Exists(path));
        Assert.True(File.Exists(free));
    }

    [Fact]
    public void A_picture_is_known_by_its_folder_and_its_name()
    {
        using var temp = new TempFolder("kept-files-known");
        Assert.True(KeptFiles.IsClipboardPicturePath(Path.Combine(temp.Path, Name(1)), temp.Path));
        Assert.True(KeptFiles.IsClipboardPicturePath(Path.Combine(temp.Path, Name(1)), temp.Path + Path.DirectorySeparatorChar));
        Assert.False(KeptFiles.IsClipboardPicturePath(Path.Combine(temp.Path, "notes.png"), temp.Path));
        Assert.False(KeptFiles.IsClipboardPicturePath(Path.Combine(temp.Path, "below", Name(1)), temp.Path));
    }

    [Fact]
    public void A_missing_folder_is_nothing_to_do()
    {
        using var temp = new TempFolder("kept-files-missing");
        Assert.Equal(0, KeptFiles.DeleteLeftPictures(Path.Combine(temp.Path, "none")));
    }
}

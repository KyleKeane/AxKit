using System.Text;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>A file written whole or not at all (SafeFile).</summary>
[Trait("Holds", "user-data")]
public sealed class SafeFileTests : IDisposable
{
    private readonly TempFolder _temp = new("axkit-safefile");

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void A_new_file_is_written_and_nothing_else_is_left_beside_it()
    {
        var path = Path.Combine(_temp.Path, "notes.md");
        SafeFile.WriteAllText(path, "one");
        Assert.Equal("one", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(_temp.Path));
        // No byte order mark unless the encoding given has one.
        Assert.Equal((byte)'o', File.ReadAllBytes(path)[0]);
    }

    [Fact]
    public void An_existing_file_is_replaced_whole_and_keeps_its_creation_time()
    {
        var path = _temp.File("notes.md", "the old text, longer than the new");
        var created = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetCreationTimeUtc(path, created);
        SafeFile.WriteAllBytes(path, "new"u8.ToArray());
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(created, File.GetCreationTimeUtc(path));
        Assert.Equal([path], Directory.GetFiles(_temp.Path));
    }

    [Fact]
    public void An_encoding_s_mark_is_written_when_it_has_one()
    {
        var path = Path.Combine(_temp.Path, "marked.txt");
        SafeFile.WriteAllText(path, "a", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        Assert.Equal([0xEF, 0xBB, 0xBF, (byte)'a'], File.ReadAllBytes(path));
    }

    [Fact]
    public void A_write_that_cannot_be_made_leaves_the_old_file_and_no_temporary_one()
    {
        var path = _temp.File("locked.md", "old");
        // Another program holds the file open and lets nobody write it.
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Throws<IOException>(() => SafeFile.WriteAllText(path, "new"));
            Assert.Equal([path], Directory.GetFiles(_temp.Path));
        }

        Assert.Equal("old", File.ReadAllText(path));
    }

    [Fact]
    public void A_file_another_program_holds_open_for_writing_but_not_for_replacing_is_written_in_place_as_before()
    {
        var path = _temp.File("shared.md", "old");
        // Open with read and write shared but not delete: the swap is refused, a plain write is not.
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            SafeFile.WriteAllText(path, "new");
            Assert.Equal([path], Directory.GetFiles(_temp.Path));
        }

        Assert.Equal("new", File.ReadAllText(path));
    }

    /// <summary>
    /// A write in place empties the file first, so after a safe write that failed for lack of room, where Windows
    /// cannot say how much room there is, and where there is less room than the bytes, none is made: the save fails
    /// with the exception every caller handles.
    /// </summary>
    [Fact]
    public void The_write_in_place_is_refused_after_a_lack_of_room_and_where_the_bytes_have_none()
    {
        var full = new IOException("There is not enough space on the disk.", unchecked((int)0x80070070));
        var handleFull = new IOException("The disk is full.", unchecked((int)0x80070027));
        var quota = new IOException("The quota is spent.", unchecked((int)0x8007050F));
        var held = new IOException("In use.", unchecked((int)0x80070020));
        var denied = new UnauthorizedAccessException("Access denied.");

        Assert.False(SafeFile.MayWriteInPlace(full, long.MaxValue, 3));
        Assert.False(SafeFile.MayWriteInPlace(handleFull, long.MaxValue, 3));
        Assert.False(SafeFile.MayWriteInPlace(quota, long.MaxValue, 3));
        Assert.False(SafeFile.MayWriteInPlace(held, null, 3));
        Assert.False(SafeFile.MayWriteInPlace(held, 2, 3));
        Assert.True(SafeFile.MayWriteInPlace(held, 3, 3));
        Assert.True(SafeFile.MayWriteInPlace(denied, 1000, 3));
    }

    /// <summary>The folder Windows is asked about for its free room ends in a backslash, a share's too, and takes the long-path prefix at 260 characters or more.</summary>
    [Fact]
    public void The_free_room_is_asked_of_the_folder_with_its_backslash_and_the_long_path_prefix()
    {
        Assert.Equal(@"C:\notes\", SafeFile.FreeRoomPath(@"C:\notes\a.md"));
        Assert.Equal(@"C:\", SafeFile.FreeRoomPath(@"C:\a.md"));
        Assert.Equal(@"\\server\share\", SafeFile.FreeRoomPath(@"\\server\share\a.md"));
        var deep = @"C:\" + string.Join('\\', Enumerable.Repeat(new string('d', 50), 6));
        Assert.Equal(@"\\?\" + deep + @"\", SafeFile.FreeRoomPath(deep + @"\a.md"));
        var deepShare = @"\\server\share\" + string.Join('\\', Enumerable.Repeat(new string('d', 50), 6));
        Assert.Equal(@"\\?\UNC\server\share\" + deepShare[15..] + @"\", SafeFile.FreeRoomPath(deepShare + @"\a.md"));

        // Windows answers for a real folder of 260 characters or more, asked so.
        var longFolder = Path.Combine(_temp.Path, new string('l', 120), new string('m', 120));
        Directory.CreateDirectory(longFolder);
        Assert.True(longFolder.Length >= 260);
        Assert.NotNull(SafeFile.FreeRoomOnDisk(SafeFile.FreeRoomPath(Path.Combine(longFolder, "a.md"))));
    }

    /// <summary>
    /// The state Windows' error 1176 leaves (the old file gone, the new one whole beside its place): the new one is
    /// moved into its place once more; when that fails too, it is kept and the error names it.
    /// </summary>
    [Fact]
    public void A_new_file_whole_beside_a_target_that_is_gone_is_moved_into_place_or_kept_and_named()
    {
        var path = _temp.File("replaced.md", "the old text");
        FileStream? holding = null;
        var holdIt = false;
        try
        {
            SafeFile.PutInPlaceInTests = (temporary, target) =>
            {
                if (!string.Equals(target, path, StringComparison.OrdinalIgnoreCase))
                {
                    SafeFile.PutInPlace(temporary, target);
                    return;
                }

                File.Delete(target);
                if (holdIt)
                {
                    holding = new FileStream(temporary, FileMode.Open, FileAccess.Read, FileShare.Read);
                }

                throw new IOException("Unable to move the replacement file to the file to be replaced.", unchecked((int)0x80070498));
            };

            SafeFile.WriteAllText(path, "the new text");
            Assert.Equal("the new text", File.ReadAllText(path));
            Assert.Equal([path], Directory.GetFiles(_temp.Path));

            holdIt = true;
            var kept = Assert.Throws<IOException>(() => SafeFile.WriteAllText(path, "the newer text"));
            Assert.False(File.Exists(path));
            var temporary = Assert.Single(Directory.GetFiles(_temp.Path));
            Assert.Equal($"replaced.md is not there any more: its new text could not be put in its place and is kept in {temporary}", kept.Message);
            holding!.Dispose();
            Assert.Equal("the newer text", File.ReadAllText(temporary));
        }
        finally
        {
            SafeFile.PutInPlaceInTests = null;
            holding?.Dispose();
        }
    }

    /// <summary>
    /// The write in place itself: a name too long for the temporary file's ending makes the safe write fail, and the
    /// file is written in place where its folder has room for the bytes, and left as it was where it has not.
    /// </summary>
    [Fact]
    public void A_name_too_long_for_the_temporary_file_is_written_in_place_only_where_the_bytes_have_room()
    {
        var path = _temp.File(new string('n', 240) + ".md", "the old text");
        var folder = SafeFile.FreeRoomPath(path);
        var before = SafeFile.FreeRoom;
        try
        {
            SafeFile.FreeRoom = asked => string.Equals(asked, folder, StringComparison.OrdinalIgnoreCase) ? 5 : SafeFile.FreeRoomOnDisk(asked);
            var refused = Assert.Throws<IOException>(() => SafeFile.WriteAllText(path, "the new text"));
            Assert.Equal(unchecked((int)0x80070070), refused.HResult);
            Assert.Equal("the old text", File.ReadAllText(path));
            Assert.Equal([path], Directory.GetFiles(_temp.Path));

            SafeFile.FreeRoom = asked => string.Equals(asked, folder, StringComparison.OrdinalIgnoreCase) ? 12 : SafeFile.FreeRoomOnDisk(asked);
            SafeFile.WriteAllText(path, "the new text");
            Assert.Equal("the new text", File.ReadAllText(path));
            Assert.Equal([path], Directory.GetFiles(_temp.Path));
        }
        finally
        {
            SafeFile.FreeRoom = before;
        }
    }

    /// <summary>
    /// A save refused where Windows cannot say the folder's free room: the temporary file could not be made (a name
    /// too long for its ending), and Windows' sentence names the file saved, never the temporary one.
    /// </summary>
    [Fact]
    public void A_save_refused_where_the_free_room_is_not_known_names_the_file_saved()
    {
        var path = _temp.File(new string('r', 240) + ".md", "the old text");
        var folder = SafeFile.FreeRoomPath(path);
        var before = SafeFile.FreeRoom;
        try
        {
            SafeFile.FreeRoom = asked => string.Equals(asked, folder, StringComparison.OrdinalIgnoreCase) ? null : SafeFile.FreeRoomOnDisk(asked);
            var refused = Assert.ThrowsAny<IOException>(() => SafeFile.WriteAllText(path, "the new text"));
            Assert.Contains(Path.GetFileName(path), refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(".tmp", refused.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("the old text", File.ReadAllText(path));
            Assert.Equal([path], Directory.GetFiles(_temp.Path));
        }
        finally
        {
            SafeFile.FreeRoom = before;
        }
    }

    /// <summary>A failure's sentence that names the temporary file names the target in its place, of the same kind and with the same HRESULT; one that does not name it is left alone.</summary>
    [Fact]
    public void A_failure_of_the_temporary_file_is_told_of_the_target()
    {
        var target = @"C:\notes\a.md";
        var temporary = target + ".0123456789abcdef0123456789abcdef.tmp";
        var full = new IOException($"There is not enough space on the disk. : '{temporary}'", unchecked((int)0x80070070));

        var told = Assert.IsType<IOException>(SafeFile.OfTarget(full, temporary, target));
        Assert.Equal($"There is not enough space on the disk. : '{target}'", told.Message);
        Assert.Equal(full.HResult, told.HResult);
        Assert.IsType<UnauthorizedAccessException>(SafeFile.OfTarget(new UnauthorizedAccessException($"Access to the path '{temporary}' is denied."), temporary, target));
        Assert.IsType<DirectoryNotFoundException>(SafeFile.OfTarget(new DirectoryNotFoundException($"Could not find a part of the path '{temporary}'."), temporary, target));
        Assert.Null(SafeFile.OfTarget(new IOException("The process cannot access the file 'C:\\notes\\a.md'."), temporary, target));
    }

    [Theory]
    [InlineData("src/AxKit.Core/Mcp/McpClaudeCode.cs")]
    [InlineData("src/AxKit.Core/ClaudeCodeProgram.cs")]
    public void The_files_Claude_Code_is_started_with_are_never_written_in_place(string source)
    {
        // The configuration of axKit Tools and the settings of a question without hooks go through SafeFile, as every file
        // beside them does, never File.WriteAllText.
        var code = File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), source.Replace('/', Path.DirectorySeparatorChar)))
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal));
        Assert.DoesNotContain(code, line => System.Text.RegularExpressions.Regex.IsMatch(line, @"(?<!Safe)File\.(WriteAllText|WriteAllBytes|AppendAllText)\("));
        Assert.Contains(code, line => line.Contains("SafeFile.WriteAllText(", StringComparison.Ordinal));
    }
}

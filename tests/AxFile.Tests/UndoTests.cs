using System.Text;
using AxFile.Core;

namespace AxFile.Tests;

/// <summary>
/// Undo (docs/axFile/SPEC.md AF-4.14): the history, each operation's inverse over a temporary folder, and the Recycle
/// Bin's records; the delete's question and its line after (AF-4.3). The Recycle Bin itself is not exercised: the
/// test's own delete stands in for the shell's (<see cref="FileOperations.DeleteInTests"/>, in one collection with
/// every other test that sets it) and its own maximum for the registry's.
/// </summary>
[Collection(TestsOwnDelete.Name)]
public sealed class UndoTests : IDisposable
{
    private readonly TempFolder _folder = new("axfile-undo");

    public UndoTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder.Path, "docs"));
        File.WriteAllText(Path.Combine(_folder.Path, "notes.md"), "# Notes");
    }

    public void Dispose() => _folder.Dispose();

    private string In(string name) => Path.Combine(_folder.Path, name);

    [Fact]
    public void An_operation_knows_its_folder_its_entry_and_its_texts()
    {
        var rename = new Operation(OperationKind.Rename, [In("notes.md")], [In("todo.md")]);
        Assert.Equal(_folder.Path, rename.Folder);
        Assert.Equal("notes.md", rename.Select);
        Assert.Equal("Undone: renamed back to notes.md", rename.DoneText);

        var copy = new Operation(OperationKind.Copy, [@"C:\elsewhere\a.txt", @"C:\elsewhere\b.txt"], [In("a.txt"), In("b.txt")]);
        Assert.Equal(_folder.Path, copy.Folder);
        Assert.Null(copy.Select);
        Assert.Equal("Undone: 2 items sent to the Recycle Bin", copy.RemovedText(2));

        var delete = new Operation(OperationKind.Delete, [In("notes.md")], []);
        Assert.Equal("notes.md", delete.Select);
        Assert.Equal("Undone: notes.md restored", delete.DoneText);
        Assert.Equal("Undone: docs removed", new Operation(OperationKind.NewFolder, [], [In("docs")]).DoneText);
        Assert.Equal("Undone: moved back", new Operation(OperationKind.Move, [In("notes.md")], [Path.Combine(_folder.Path, "docs", "notes.md")], In("docs")).DoneText);
    }

    [Fact]
    public async Task A_rename_is_renamed_back_unless_the_entry_changed_or_the_old_name_is_taken()
    {
        var renamed = FileOperations.Rename(In("notes.md"), "todo.md");
        var operation = new Operation(OperationKind.Rename, [In("notes.md")], [renamed]);
        Assert.Null(FileOperations.CheckUndo(operation));
        Assert.Null(await FileOperations.UndoAsync(operation));
        Assert.True(File.Exists(In("notes.md")));
        Assert.False(File.Exists(renamed));

        Assert.Equal("Not undone: todo.md has changed", FileOperations.CheckUndo(operation));
        File.WriteAllText(renamed, "x");
        Assert.Equal("Not undone: notes.md is already here", FileOperations.CheckUndo(operation));
    }

    /// <summary>
    /// AF-4.14: the undo of a paste that copied, of a compress and of an extract removes what the operation made
    /// only as the operation left it: "Not undone: name has changed" for a copy edited since, and for a folder with
    /// a file changed, added or removed anywhere inside it.
    /// </summary>
    [Fact]
    public void A_copy_or_an_extracted_folder_changed_since_is_not_removed_by_undo()
    {
        var copy = In("notes - 2.md");
        File.Copy(In("notes.md"), copy);
        var pasted = new Operation(OperationKind.Copy, [In("notes.md")], [copy]).Stamped();
        Assert.Null(FileOperations.CheckUndo(pasted));
        File.AppendAllText(copy, "\nA line written since the paste.");
        Assert.Equal("Not undone: notes - 2.md has changed", FileOperations.CheckUndo(pasted));

        // The same size, written again later: changed all the same.
        var same = In("same.md");
        File.WriteAllText(same, "12345");
        var again = new Operation(OperationKind.Copy, [In("notes.md")], [same]).Stamped();
        File.WriteAllText(same, "54321");
        File.SetLastWriteTimeUtc(same, DateTime.UtcNow.AddMinutes(1));
        Assert.Equal("Not undone: same.md has changed", FileOperations.CheckUndo(again));

        var extracted = In("archive");
        Directory.CreateDirectory(Path.Combine(extracted, "inner"));
        File.WriteAllText(Path.Combine(extracted, "inner", "a.txt"), "a");
        File.WriteAllText(Path.Combine(extracted, "b.txt"), "b");
        var extract = new Operation(OperationKind.Extract, [], [extracted]).Stamped();
        Assert.Null(FileOperations.CheckUndo(extract));
        File.WriteAllText(Path.Combine(extracted, "inner", "new.txt"), string.Empty);
        Assert.Equal("Not undone: archive has changed", FileOperations.CheckUndo(extract));
        File.Delete(Path.Combine(extracted, "inner", "new.txt"));
        Assert.Null(FileOperations.CheckUndo(extract));
        File.WriteAllText(Path.Combine(extracted, "inner", "a.txt"), "changed");
        Assert.Equal("Not undone: archive has changed", FileOperations.CheckUndo(extract));

        // A move is put back whatever its entries hold: nothing of theirs is removed.
        Assert.Null(new Operation(OperationKind.Move, [In("x")], [copy]).Stamped().UndoQuestion);
    }

    /// <summary>
    /// AF-4.3: the question before a delete in each of its four answers, word for word: to the Recycle Bin; deleted for
    /// good, the drive having no bin or the entry being too large for it; or, where it is not known to fit, that the bin
    /// may not take it.
    /// </summary>
    [Theory]
    [InlineData(DeleteGoes.ToRecycleBin, false, false, "It goes to the Recycle Bin.")]
    [InlineData(DeleteGoes.ToRecycleBin, false, true, "It goes to the Recycle Bin with everything in it.")]
    [InlineData(DeleteGoes.ToRecycleBin, true, false, "They go to the Recycle Bin.")]
    [InlineData(DeleteGoes.ToRecycleBin, true, true, "They go to the Recycle Bin, the folders with everything in them.")]
    [InlineData(DeleteGoes.NoRecycleBin, false, false, "This drive has no Recycle Bin: it is deleted for good and cannot be brought back.")]
    [InlineData(DeleteGoes.NoRecycleBin, false, true, "This drive has no Recycle Bin: it is deleted for good with everything in it and cannot be brought back.")]
    [InlineData(DeleteGoes.NoRecycleBin, true, false, "This drive has no Recycle Bin: they are deleted for good and cannot be brought back.")]
    [InlineData(DeleteGoes.NoRecycleBin, true, true, "This drive has no Recycle Bin: they are deleted for good, the folders with everything in them, and cannot be brought back.")]
    [InlineData(DeleteGoes.TooLarge, false, false, "Too large for the Recycle Bin: it is deleted for good and cannot be brought back.")]
    [InlineData(DeleteGoes.TooLarge, false, true, "Too large for the Recycle Bin: it is deleted for good with everything in it and cannot be brought back.")]
    [InlineData(DeleteGoes.TooLarge, true, false, "Too large for the Recycle Bin: they are deleted for good and cannot be brought back.")]
    [InlineData(DeleteGoes.TooLarge, true, true, "Too large for the Recycle Bin: they are deleted for good, the folders with everything in them, and cannot be brought back.")]
    [InlineData(DeleteGoes.NotKnownToFit, false, false, "The Recycle Bin may not take it: it may be deleted for good and then cannot be brought back.")]
    [InlineData(DeleteGoes.NotKnownToFit, false, true, "The Recycle Bin may not take it: it may be deleted for good with everything in it and then cannot be brought back.")]
    [InlineData(DeleteGoes.NotKnownToFit, true, false, "The Recycle Bin may not take them: they may be deleted for good and then cannot be brought back.")]
    [InlineData(DeleteGoes.NotKnownToFit, true, true, "The Recycle Bin may not take them: they may be deleted for good, the folders with everything in them, and then cannot be brought back.")]
    public void The_question_before_a_delete_says_where_it_goes_in_its_own_words(DeleteGoes goes, bool several, bool anyFolder, string text)
    {
        Assert.Equal(text, FileOperations.DeleteText(goes, several, anyFolder));
    }

    /// <summary>AF-4.3: the question's title in each answer, and the drives that have no Recycle Bin.</summary>
    [Fact]
    public void The_delete_s_title_says_for_good_or_perhaps_for_good_and_a_share_has_no_bin()
    {
        Assert.Equal("Delete notes.md?", FileOperations.DeleteTitle(DeleteGoes.ToRecycleBin, "notes.md"));
        Assert.Equal("Delete notes.md for good?", FileOperations.DeleteTitle(DeleteGoes.NoRecycleBin, "notes.md"));
        Assert.Equal("Delete 3 items for good?", FileOperations.DeleteTitle(DeleteGoes.TooLarge, "3 items"));
        Assert.Equal("Delete notes.md, perhaps for good?", FileOperations.DeleteTitle(DeleteGoes.NotKnownToFit, "notes.md"));

        Assert.False(RecycleBin.Has(@"\\server\share\folder\notes.md"));
        Assert.False(RecycleBin.Has(string.Empty));
        // A drive of this computer answers without throwing, whatever it answers.
        _ = RecycleBin.Has(_folder.Path);
        Assert.Equal(DeleteGoes.NoRecycleBin, RecycleBin.Where([@"\\server\share\folder\notes.md"]));
        Assert.Equal(DeleteGoes.ToRecycleBin, RecycleBin.Where([]));
    }

    /// <summary>
    /// AF-4.14: an undo that removes what an operation made asks first where that is not known to go to the Recycle
    /// Bin, in the words of each answer, and after it says what the look in the bin found.
    /// </summary>
    [Fact]
    public void The_undo_of_a_copy_asks_in_the_words_of_each_answer_and_says_what_the_bin_holds()
    {
        var copy = new Operation(OperationKind.Copy, [@"C:\elsewhere\a.txt"], [In("a.txt")]);
        Assert.Equal(DeleteGoes.ToRecycleBin, copy.Goes);
        Assert.Null(copy.UndoQuestion);

        Assert.Equal(("Delete a.txt for good?", "Undo removes what this operation made, and this drive has no Recycle Bin: a.txt would be deleted for good and cannot be brought back."), (copy with { Goes = DeleteGoes.NoRecycleBin }).UndoQuestion);
        Assert.Equal(("Delete a.txt for good?", "Undo removes what this operation made, and it is too large for the Recycle Bin: a.txt would be deleted for good and cannot be brought back."), (copy with { Goes = DeleteGoes.TooLarge }).UndoQuestion);
        Assert.Equal(("Delete a.txt, perhaps for good?", "Undo removes what this operation made, and the Recycle Bin may not take it: a.txt may be deleted for good and then cannot be brought back."), (copy with { Goes = DeleteGoes.NotKnownToFit }).UndoQuestion);
        // A rename back deletes nothing, bin or not.
        Assert.Null((new Operation(OperationKind.Rename, [In("a")], [In("b")]) with { Goes = DeleteGoes.NoRecycleBin }).UndoQuestion);

        Assert.Equal("Undone: a.txt sent to the Recycle Bin", copy.RemovedText(1));
        Assert.Equal("Undone: a.txt deleted for good", copy.RemovedText(0));
        Assert.Equal("Undone: a.txt removed, perhaps for good: the Recycle Bin could not be read", copy.RemovedText(null));
        var three = new Operation(OperationKind.Extract, [], [In("a"), In("b"), In("c")]);
        Assert.Equal("Undone: 3 items removed, 1 of them for good", three.RemovedText(2));
        Assert.Equal("Undone: 3 items deleted for good", three.RemovedText(0));
        Assert.Equal("Undone: 3 items sent to the Recycle Bin", three.RemovedText(3));
    }

    /// <summary>AF-4.3: the line after a delete says what the look in the bin found, for one entry and for several.</summary>
    [Fact]
    public void The_line_after_a_delete_says_what_the_bin_holds()
    {
        Assert.Equal("Deleted notes.md", FileOperations.DeletedLine("notes.md", 1, 1));
        Assert.Equal("Deleted notes.md for good: it did not go to the Recycle Bin", FileOperations.DeletedLine("notes.md", 1, 0));
        Assert.Equal("Deleted notes.md, perhaps for good: the Recycle Bin could not be read", FileOperations.DeletedLine("notes.md", 1, null));
        Assert.Equal("Deleted 3 items", FileOperations.DeletedLine("3 items", 3, 3));
        Assert.Equal("Deleted 3 items for good: they did not go to the Recycle Bin", FileOperations.DeletedLine("3 items", 3, 0));
        Assert.Equal("Deleted 3 items, 1 of them for good: it did not go to the Recycle Bin", FileOperations.DeletedLine("3 items", 3, 2));
        Assert.Equal("Deleted 3 items, 2 of them for good: they did not go to the Recycle Bin", FileOperations.DeletedLine("3 items", 3, 1));
    }

    /// <summary>
    /// AF-4.3: the step for Ctrl+Z holds only what the look found in the bin, none when it found nothing, could not
    /// read the bin, or the drive has none; the line is said from the same.
    /// </summary>
    [Fact]
    public void The_step_after_a_delete_holds_only_what_the_bin_holds()
    {
        string[] paths = [In("a.txt"), In("b.txt"), In("c.txt")];

        var all = FileOperations.AfterDelete("3 items", paths, [In("c.txt"), In("a.txt"), In("b.txt")], driveHasBin: true);
        Assert.Equal(new FileOperations.DeleteSaid("Deleted 3 items", all.Step, 3), all);
        Assert.Equal(paths, all.Step);

        // Some: the step in the order of the delete, the case of the look not minded, nothing of another path.
        var some = FileOperations.AfterDelete("3 items", paths, [In("B.TXT"), In("elsewhere.txt")], driveHasBin: true);
        Assert.Equal("Deleted 3 items, 2 of them for good: they did not go to the Recycle Bin", some.Line);
        Assert.Equal([In("b.txt")], some.Step);
        Assert.Equal(1, some.InBin);

        var none = FileOperations.AfterDelete("a.txt", [In("a.txt")], [], driveHasBin: true);
        Assert.Equal("Deleted a.txt for good: it did not go to the Recycle Bin", none.Line);
        Assert.Empty(none.Step);
        Assert.Equal(0, none.InBin);

        var unread = FileOperations.AfterDelete("a.txt", [In("a.txt")], null, driveHasBin: true);
        Assert.Equal("Deleted a.txt, perhaps for good: the Recycle Bin could not be read", unread.Line);
        Assert.Empty(unread.Step);
        Assert.Null(unread.InBin);

        // No bin: nothing was looked for, and a look's answer is not taken.
        var noBin = FileOperations.AfterDelete("a.txt", [In("a.txt")], [In("a.txt")], driveHasBin: false);
        Assert.Equal("Deleted a.txt for good", noBin.Line);
        Assert.Empty(noBin.Step);
        Assert.Equal(0, noBin.InBin);
    }

    /// <summary>AF-4.3: Cancel is the default answer of every question before a delete but the Recycle Bin's.</summary>
    [Fact]
    public void Cancel_is_the_default_where_the_bin_is_not_known_to_take_it()
    {
        Assert.False(FileOperations.CancelIsDefault(DeleteGoes.ToRecycleBin));
        Assert.True(FileOperations.CancelIsDefault(DeleteGoes.NoRecycleBin));
        Assert.True(FileOperations.CancelIsDefault(DeleteGoes.TooLarge));
        Assert.True(FileOperations.CancelIsDefault(DeleteGoes.NotKnownToFit));
    }

    /// <summary>
    /// AF-4.3: a record of the bin counts as this delete's only between its start and its end, each with the slack,
    /// both ends included; a record before or after is another deletion, a record of another path another entry.
    /// </summary>
    [Fact]
    public void A_record_counts_as_this_delete_s_only_between_its_start_and_its_end()
    {
        string[] paths = [In("a.txt"), In("b.txt"), In("c.txt"), In("d.txt")];
        RecycleRecord[] records =
        [
            new(In("a.txt"), 99),
            new(In("b.txt"), 100),
            new(In("B.TXT"), 150),
            new(In("c.txt"), 200),
            new(In("d.txt"), 201),
            new(In("e.txt"), 150),
        ];
        Assert.Equal([In("b.txt"), In("c.txt")], RecycleBin.DeletedBetween(paths, records, 100, 200));
        // An older deletion of the path, and one dated later (a clock set back since), are not this one.
        Assert.Empty(RecycleBin.DeletedBetween([In("a.txt"), In("d.txt")], records, 100, 200));
        Assert.Empty(RecycleBin.DeletedBetween(paths, [], 0, long.MaxValue));
    }

    /// <summary>AF-4.3: an entry gone before the question is named, and nothing is asked.</summary>
    [Fact]
    public void The_first_entry_gone_before_the_question_is_found()
    {
        Assert.Null(FileOperations.FirstGone([In("notes.md"), In("docs")]));
        Assert.Equal(In("gone.md"), FileOperations.FirstGone([In("notes.md"), In("gone.md"), In("also-gone")]));
    }

    /// <summary>
    /// AF-4.3: a delete looks in the bin afterwards for what it deleted, between its own start and its end, and only on
    /// a drive with a bin; a delete the shell refused looks nothing up; a look that throws is a bin that could not be
    /// read, never a failed delete. The test's own delete and look stand in for the shell's, never the user's bin.
    /// </summary>
    [Fact]
    public async Task A_delete_looks_in_the_bin_afterwards_and_only_where_the_drive_has_one()
    {
        var paths = new[] { In("notes.md"), In("docs") };
        var started = DateTime.UtcNow.ToFileTimeUtc();
        long askedFrom = 0;
        long askedTo = 0;
        long deletedAt = 0;
        var looks = 0;
        FileOperations.DeleteInTests = deleting =>
        {
            File.Delete(deleting[0]);
            Directory.Delete(deleting[1]);
            deletedAt = DateTime.UtcNow.ToFileTimeUtc();
            return null;
        };
        try
        {
            var done = await FileOperations.DeleteAndLookAsync(paths, driveHasBin: true, (looked, from, to) =>
            {
                looks++;
                askedFrom = from;
                askedTo = to;
                return [looked[1]];
            });
            var ended = DateTime.UtcNow.ToFileTimeUtc();
            Assert.Null(done.Failed);
            Assert.Equal([In("docs")], done.InBin);
            // From before the start to after the end, by the slack of two seconds each.
            Assert.InRange(askedFrom, started - (2 * TimeSpan.TicksPerSecond), ended - (2 * TimeSpan.TicksPerSecond));
            Assert.InRange(askedTo, deletedAt + (2 * TimeSpan.TicksPerSecond), ended + (2 * TimeSpan.TicksPerSecond));
            Assert.InRange(deletedAt, askedFrom, askedTo);

            // No bin on the drive: nothing is looked for.
            Directory.CreateDirectory(In("docs"));
            File.WriteAllText(In("notes.md"), "# Notes");
            done = await FileOperations.DeleteAndLookAsync(paths, driveHasBin: false, (_, _, _) => throw new InvalidOperationException("looked"));
            Assert.Null(done.Failed);
            Assert.Empty(done.InBin!);

            // A bin that cannot be read: the look's null, or a look that throws what the shell's search can throw.
            foreach (var thrown in new Exception[] { new System.Runtime.InteropServices.COMException("bin"), new InvalidCastException("item"), new IOException("record"), new UnauthorizedAccessException("record") })
            {
                Directory.CreateDirectory(In("docs"));
                File.WriteAllText(In("notes.md"), "# Notes");
                done = await FileOperations.DeleteAndLookAsync(paths, driveHasBin: true, (_, _, _) => throw thrown);
                Assert.Equal(new FileOperations.DeleteDone(null, null), done);
            }

            Directory.CreateDirectory(In("docs"));
            File.WriteAllText(In("notes.md"), "# Notes");
            Assert.Null((await FileOperations.DeleteAndLookAsync(paths, driveHasBin: true, (_, _, _) => null)).InBin);

            // A delete the shell refused.
            FileOperations.DeleteInTests = _ => "The deletion failed";
            done = await FileOperations.DeleteAndLookAsync(paths, driveHasBin: true, (_, _, _) => throw new InvalidOperationException("looked"));
            Assert.Equal("The deletion failed", done.Failed);
            Assert.Null(done.InBin);
            Assert.Equal(1, looks);
        }
        finally
        {
            FileOperations.DeleteInTests = null;
        }
    }

    /// <summary>
    /// AF-4.3: too large only when each entry's plain length is over the maximum read as N x 1,048,576 bytes; to the
    /// bin when the rooms together are within N x 1,000,000; between the two readings, over only together, some over
    /// and some within, a size or the maximum not known: not known to fit; the sum never overflows.
    /// </summary>
    [Fact]
    public void A_delete_goes_to_the_bin_only_when_the_entries_together_fit_its_maximum()
    {
        // One megabyte: 1,000,000 bytes for the rooms together, 1,048,576 for a plain length to be too large.
        Assert.Equal(DeleteGoes.ToRecycleBin, RecycleBin.Decide([400_000, 600_000], [400_000, 600_000], 1));
        Assert.Equal(DeleteGoes.ToRecycleBin, RecycleBin.Decide([], [], 0));
        Assert.Equal(DeleteGoes.TooLarge, RecycleBin.Decide([1_052_672], [1_048_577], 1));
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([1_052_672], [1_048_576], 1));
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([1_000_001], [1_000_001], 1));
        Assert.Equal(DeleteGoes.ToRecycleBin, RecycleBin.Decide([1_000_000], [1_000_000], 1));
        Assert.Equal(DeleteGoes.TooLarge, RecycleBin.Decide([2_000_000, 3_000_000], [2_000_000, 3_000_000], 1));
        Assert.Equal(DeleteGoes.TooLarge, RecycleBin.Decide([long.MaxValue, long.MaxValue], [long.MaxValue, long.MaxValue], 30));
        // Each fits alone, not together; one over and one within: what Windows does is not known.
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([600_000, 600_000], [600_000, 600_000], 1));
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([2_000_000, 10], [2_000_000, 10], 1));
        // Rooms that added together would pass long.MaxValue: counted without overflowing.
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([long.MaxValue - 1, 2], [10, 2], int.MaxValue));
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([10, null], [10], 30));
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([1_052_672], [null], 1));
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([10], [10], null));
        Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Decide([], [], null));
    }

    /// <summary>AF-4.3: the maximum a registry value gives: a DWORD of megabytes; anything else, none.</summary>
    [Fact]
    public void The_bin_s_maximum_is_read_from_a_dword_of_megabytes_alone()
    {
        Assert.Equal(8500, RecycleBin.MaximumOf(8500));
        Assert.Equal(0, RecycleBin.MaximumOf(0));
        Assert.Equal(int.MaxValue, RecycleBin.MaximumOf(int.MaxValue));
        Assert.Null(RecycleBin.MaximumOf(-1));
        Assert.Null(RecycleBin.MaximumOf(8500L));
        Assert.Null(RecycleBin.MaximumOf("8500"));
        Assert.Null(RecycleBin.MaximumOf(new byte[] { 1, 2 }));
        Assert.Null(RecycleBin.MaximumOf(null));
    }

    /// <summary>
    /// AF-4.3: the answer before a delete on this computer's own drive, with the test's own bin maximum in place of the
    /// registry's: within it, to the bin; each entry's length over its larger reading, too large; between the two
    /// readings, over it only together, some over and some within, no maximum, a name too long for the bin: not known
    /// to fit. A copy's undo is weighed the same way.
    /// </summary>
    [BinFact]
    public void The_answer_before_a_delete_follows_the_bin_s_maximum()
    {
        // 600,000 bytes each: at most 664 KB on the disk with a cluster of up to 64 KB. 1,100,000: over both readings of
        // one megabyte. 1,040,000: over the smaller one, within the larger.
        File.WriteAllBytes(In("one.bin"), new byte[600_000]);
        File.WriteAllBytes(In("two.bin"), new byte[600_000]);
        File.WriteAllBytes(In("large.bin"), new byte[1_100_000]);
        File.WriteAllBytes(In("between.bin"), new byte[1_040_000]);
        try
        {
            RecycleBin.MaximumInTests = _ => 2;
            Assert.Equal(DeleteGoes.ToRecycleBin, RecycleBin.Where([In("one.bin"), In("two.bin"), In("docs")]));
            RecycleBin.MaximumInTests = _ => 1;
            Assert.Equal(DeleteGoes.ToRecycleBin, RecycleBin.Where([In("one.bin")]));
            Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Where([In("one.bin"), In("two.bin")]));
            Assert.Equal(DeleteGoes.TooLarge, RecycleBin.Where([In("large.bin")]));
            Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Where([In("between.bin")]));
            Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Where([In("large.bin"), In("notes.md")]));
            RecycleBin.MaximumInTests = _ => 0;
            Assert.Equal(DeleteGoes.TooLarge, RecycleBin.Where([In("one.bin"), In("two.bin")]));
            RecycleBin.MaximumInTests = _ => null;
            Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Where([In("notes.md")]));

            RecycleBin.MaximumInTests = _ => 1;
            var longName = In(new string('n', 177) + ".md");
            File.WriteAllText(longName, "x");
            Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Where([longName]));
            Assert.Equal(DeleteGoes.NotKnownToFit, RecycleBin.Where([In("gone.md")]));

            // Stamped weighs what a copy made for its undo.
            var copy = new Operation(OperationKind.Copy, [@"C:\elsewhere\large.bin"], [In("large.bin")]);
            RecycleBin.MaximumInTests = _ => 2;
            Assert.Equal(DeleteGoes.ToRecycleBin, copy.Stamped().Goes);
            RecycleBin.MaximumInTests = _ => 1;
            Assert.Equal(DeleteGoes.TooLarge, copy.Stamped().Goes);
            Assert.Equal("Delete large.bin for good?", copy.Stamped().UndoQuestion!.Value.Title);
            RecycleBin.MaximumInTests = _ => null;
            Assert.Equal(DeleteGoes.NotKnownToFit, copy.Stamped().Goes);
        }
        finally
        {
            RecycleBin.MaximumInTests = null;
        }
    }

    /// <summary>
    /// AF-4.3: a folder counts as nothing only when it is a link (a junction, a mounted volume, a symbolic link: the
    /// reparse-point attribute and a target); a reparse point without a target, a cloud provider's folder among them,
    /// is walked as a folder.
    /// </summary>
    [Fact]
    public void Only_a_link_is_not_gone_into()
    {
        Assert.True(RecycleBin.IsLink(FileAttributes.Directory | FileAttributes.ReparsePoint, @"D:\elsewhere"));
        Assert.False(RecycleBin.IsLink(FileAttributes.Directory | FileAttributes.ReparsePoint, null));
        Assert.False(RecycleBin.IsLink(FileAttributes.Directory | FileAttributes.ReparsePoint | FileAttributes.Offline | FileAttributes.ReadOnly, null));
        Assert.False(RecycleBin.IsLink(FileAttributes.Directory, null));
        Assert.False(RecycleBin.IsLink(FileAttributes.Directory, @"D:\elsewhere"));
    }

    /// <summary>
    /// AF-4.3: an entry's size is its files' lengths, each rounded up to the cluster, hidden ones too; a folder's count
    /// stops once over the limit; a path that would be too long in the bin (80 characters of the bin's own and the path
    /// below the entry's folder reaching 260) gives no size; the path below begins after a drive's root as after a folder.
    /// </summary>
    [Fact]
    public void An_entry_s_size_is_counted_by_clusters_and_stops_once_over_the_limit()
    {
        var folder = In("big");
        Directory.CreateDirectory(Path.Combine(folder, "inner"));
        File.WriteAllBytes(Path.Combine(folder, "a.bin"), new byte[1]);
        File.WriteAllBytes(Path.Combine(folder, "inner", "b.bin"), new byte[4097]);
        var hidden = Path.Combine(folder, "inner", "hidden.bin");
        File.WriteAllBytes(hidden, new byte[10]);
        File.SetAttributes(hidden, FileAttributes.Hidden);
        File.WriteAllBytes(Path.Combine(folder, "empty.bin"), []);

        // 4096 for a.bin, 8192 for b.bin, 4096 for the hidden one, nothing for the empty one; the plain length with 1.
        Assert.Equal(16384, RecycleBin.SizeUpTo(folder, long.MaxValue, 4096));
        Assert.Equal(4108, RecycleBin.SizeUpTo(folder, long.MaxValue, 1));
        Assert.Equal(8192, RecycleBin.SizeUpTo(Path.Combine(folder, "inner", "b.bin"), long.MaxValue, 4096));
        // Over a limit of 5000 after at most two files: the count stops there, over the limit and short of the whole.
        Assert.InRange(RecycleBin.SizeUpTo(folder, 5000, 4096)!.Value, 5001, 12288);
        Assert.Null(RecycleBin.SizeUpTo(In("not-there"), long.MaxValue, 4096));

        // A name of 179 characters: 80 and 179 is 259, within; one of 180 reaches 260.
        var within = In(new string('w', 176) + ".md");
        var over = In(new string('o', 177) + ".md");
        File.WriteAllText(within, "x");
        File.WriteAllText(over, "x");
        Assert.Equal(4096, RecycleBin.SizeUpTo(within, long.MaxValue, 4096));
        Assert.Null(RecycleBin.SizeUpTo(over, long.MaxValue, 4096));
        // Inside a folder, the path below the entry's own folder counts: "deep\" and a name of 175 is 180.
        var deep = In("deep");
        Directory.CreateDirectory(deep);
        File.WriteAllText(Path.Combine(deep, new string('d', 172) + ".md"), "x");
        Assert.Null(RecycleBin.SizeUpTo(deep, long.MaxValue, 4096));
        // The path below begins after the folder's backslash, which a drive's root already ends in.
        Assert.Equal(3, RecycleBin.Below(@"C:\notes.md"));
        Assert.Equal(9, RecycleBin.Below(@"C:\notes\a.md"));
        // A count cancelled ends with the cancellation, not a size.
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        Assert.Throws<OperationCanceledException>(() => RecycleBin.SizeUpTo(folder, long.MaxValue, 4096, cancelled.Token));
    }

    /// <summary>AF-4.13: a move into the folder the entries are in already is refused, however that folder is typed.</summary>
    [Fact]
    public void A_move_into_the_folder_the_entries_are_in_is_known()
    {
        var sources = new[] { In("notes.md"), In("docs") };
        Assert.True(FileOperations.AlreadyIn(sources, _folder.Path));
        Assert.True(FileOperations.AlreadyIn(sources, _folder.Path + "\\"));
        Assert.True(FileOperations.AlreadyIn(sources, Path.Combine(_folder.Path, ".")));
        Assert.True(FileOperations.AlreadyIn(sources, Path.Combine(_folder.Path, "docs", "..")));
        Assert.True(FileOperations.AlreadyIn(sources, _folder.Path.ToUpperInvariant()));
        Assert.False(FileOperations.AlreadyIn(sources, In("docs")));
        Assert.False(FileOperations.AlreadyIn([In("notes.md"), Path.Combine(In("docs"), "x.txt")], _folder.Path));
        Assert.False(FileOperations.AlreadyIn([], _folder.Path));
    }

    /// <summary>AF-4.13: the field opens on the folder shown, so Enter on it untouched is that folder, in a drive's root too.</summary>
    [Fact]
    public void The_folder_shown_typed_whole_is_the_folder_the_entries_are_in_at_a_drives_root_too()
    {
        Assert.True(FileOperations.AlreadyIn([@"C:\a.txt", @"C:\docs"], @"C:\"));
        Assert.True(FileOperations.AlreadyIn([@"D:\work space\a.txt"], @"D:\work space\"));
    }

    /// <summary>AF-4.13: a name typed after the field's opening text is a folder here, made new when there is none: in a drive's root and in a folder whose name has a space.</summary>
    [Fact]
    public void A_name_after_the_folder_shown_is_in_it()
    {
        Assert.True(FileOperations.InFolder(@"C:\new folder", @"C:\"));
        Assert.True(FileOperations.InFolder(@"D:\work space\new one", @"D:\work space"));
        Assert.True(FileOperations.InFolder(@"D:\work space\new one", @"D:\WORK SPACE\"));
        Assert.True(FileOperations.InFolder(In("bundle"), _folder.Path));
        Assert.False(FileOperations.InFolder(@"D:\work space\docs\new one", @"D:\work space"));
        Assert.False(FileOperations.InFolder(@"C:\", @"C:\"));
    }

    [Fact]
    public async Task A_new_folder_or_file_is_removed_while_still_empty()
    {
        var made = FileOperations.CreateFolder(_folder.Path, "new");
        var folder = new Operation(OperationKind.NewFolder, [], [made]);
        File.WriteAllText(Path.Combine(made, "x.txt"), "x");
        Assert.Equal("Not undone: new has files now", FileOperations.CheckUndo(folder));
        File.Delete(Path.Combine(made, "x.txt"));
        Assert.Null(FileOperations.CheckUndo(folder));
        Assert.Null(await FileOperations.UndoAsync(folder));
        Assert.False(Directory.Exists(made));

        var file = new Operation(OperationKind.NewFile, [], [FileOperations.CreateFile(_folder.Path)]);
        Assert.Null(FileOperations.CheckUndo(file));
        File.WriteAllText(file.After[0], "typed");
        Assert.Equal("Not undone: New file.txt has content now", FileOperations.CheckUndo(file));
        File.WriteAllText(file.After[0], string.Empty);
        Assert.Null(await FileOperations.UndoAsync(file));
        Assert.False(File.Exists(file.After[0]));
    }

    [Fact]
    public async Task A_move_into_a_new_folder_goes_back_and_the_folder_goes_when_empty()
    {
        var made = FileOperations.CreateFolder(_folder.Path, "bundle");
        var sources = new[] { In("notes.md") };
        var destinations = FileOperations.Destinations(sources, made);
        Assert.Null(await FileOperations.CopyOrMoveAsync(sources, destinations, move: true));
        var operation = new Operation(OperationKind.Move, sources, destinations, made);
        Assert.Null(FileOperations.CheckUndo(operation));
        Assert.Null(await FileOperations.UndoAsync(operation));
        Assert.True(File.Exists(In("notes.md")));
        Assert.False(Directory.Exists(made));
    }

    [Fact]
    public async Task A_change_of_case_only_is_renamed_back()
    {
        var renamed = FileOperations.Rename(In("notes.md"), "Notes.md");
        var operation = new Operation(OperationKind.Rename, [In("notes.md")], [renamed]);
        Assert.Null(FileOperations.CheckUndo(operation));
        Assert.Null(await FileOperations.UndoAsync(operation));
        Assert.Equal(["docs", "notes.md"], Directory.EnumerateFileSystemEntries(_folder.Path).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void A_folder_where_the_new_file_was_is_a_change()
    {
        var file = new Operation(OperationKind.NewFile, [], [FileOperations.CreateFile(_folder.Path)]);
        File.Delete(file.After[0]);
        Directory.CreateDirectory(file.After[0]);
        Assert.Equal("Not undone: New file.txt has changed", FileOperations.CheckUndo(file));
        var folder = new Operation(OperationKind.NewFolder, [], [In("made")]);
        File.WriteAllText(In("made"), "x");
        Assert.Equal("Not undone: made has changed", FileOperations.CheckUndo(folder));
    }

    [Fact]
    public void A_copy_whose_copies_are_gone_and_a_delete_whose_entry_is_back_are_not_undone()
    {
        Assert.Equal("Not undone: gone.txt has changed", FileOperations.CheckUndo(new Operation(OperationKind.Copy, [In("notes.md")], [In("gone.txt")])));
        Assert.Equal("Not undone: notes.md is already here", FileOperations.CheckUndo(new Operation(OperationKind.Delete, [In("notes.md")], [])));
        Assert.Null(FileOperations.CheckUndo(new Operation(OperationKind.Delete, [In("gone.txt")], [])));
    }

    [Fact]
    public void A_recycle_bin_record_gives_the_original_path_and_the_time()
    {
        var path = @"D:\Documents\notes.md";
        var chars = Encoding.Unicode.GetBytes(path + "\0");
        var bytes = new byte[24 + 4 + chars.Length];
        BitConverter.GetBytes(2L).CopyTo(bytes, 0);
        BitConverter.GetBytes(7L).CopyTo(bytes, 8);
        BitConverter.GetBytes(133_000_000_000_000_000L).CopyTo(bytes, 16);
        BitConverter.GetBytes(path.Length + 1).CopyTo(bytes, 24);
        chars.CopyTo(bytes, 28);
        Assert.Equal(new RecycleRecord(path, 133_000_000_000_000_000L), RecycleBin.Parse(bytes));

        // The older record without the length field: the path is a fixed field, read to its first null.
        var old = new byte[24 + 520];
        BitConverter.GetBytes(1L).CopyTo(old, 0);
        chars.CopyTo(old, 24);
        Assert.Equal(path, RecycleBin.Parse(old)!.OriginalPath);
        Assert.Null(RecycleBin.Parse(new byte[10]));
        Assert.Null(RecycleBin.ReadRecord(In("notes.md")));
        Assert.Null(RecycleBin.ReadRecord(In("$Rabc.md")));
    }
}

/// <summary>The tests that put their own delete in the shell's place (<see cref="FileOperations.DeleteInTests"/>, one for the whole process): run one after another.</summary>
[CollectionDefinition(Name)]
public sealed class TestsOwnDelete
{
    public const string Name = "The test's own delete";
}

/// <summary>A test of the answer before a delete on this computer's temporary folder, said as skipped where its drive has no Recycle Bin.</summary>
internal sealed class BinFactAttribute : FactAttribute
{
    public BinFactAttribute()
    {
        if (!RecycleBin.Has(Path.GetTempPath()))
        {
            Skip = "The temporary folder's drive has no Recycle Bin here: the answers before a delete were not weighed on this computer.";
        }
    }
}

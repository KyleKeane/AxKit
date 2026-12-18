namespace AxTask.Tests;

/// <summary>
/// The window's part of reading the level again as it comes to the front (docs/axTask/SPEC.md TK-4.5d), read from
/// its source: the hidden desktop of the window scripts never brings a window to the front a second time, so the
/// window's logic is held here and its hearing by tests/nvda-scripts/axTask-changed-by-another-program.txt. The
/// comparison and the words are <see cref="OutsideChangesTests"/>'. Held: the look reads the disk off the window's
/// thread and is taken only for the level as it was filled and while nothing holds the window; the picture is taken
/// with every fill, before the level is read; a write of the window's own that ends in no fill takes the picture again;
/// the line does not interrupt; no timer of its own and no watcher.
/// </summary>
[Trait("Holds", "ui-thread")]
public sealed class ReadAgainWindowTests
{
    private const string Window = "src/AxTask/TaskForm.ReadAgain.cs";

    private static string Source(string file) =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), file.Replace('/', Path.DirectorySeparatorChar))).ReplaceLineEndings("\n");

    [Fact]
    public void The_look_reads_the_disk_off_the_windows_thread_and_is_dropped_for_a_level_filled_again_or_held()
    {
        var look = SourceTexts.Member(Window, "private void LookAgain()");
        Assert.Contains("if (_lookScope is not { } scope || _picture is not { } before || _refillHeld || Working is not null)", look, StringComparison.Ordinal);
        Assert.Contains("await Task.Run(() => OutsideChanges.Take(scope));", look, StringComparison.Ordinal);
        Assert.Contains("OutsideChanges.Said(OutsideChanges.Compare(before, now)) is not { } said", look, StringComparison.Ordinal);

        var taken = SourceTexts.Member(Window, "private void TakeLookAgain(");
        Assert.Contains("if (IsDisposed || run != _lookRun || picture != _pictureRun || Busy || _refillHeld || Working is not null)", taken, StringComparison.Ordinal);
        // The place kept, the marks of the rows still there kept, and the line said without interrupting.
        Assert.Contains("Refill();", taken, StringComparison.Ordinal);
        Assert.Contains("Announce(said, false);", taken, StringComparison.Ordinal);
        Assert.DoesNotContain("Fill(", taken.Replace("Refill(", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.DoesNotContain("Select", taken, StringComparison.Ordinal);
    }

    [Fact]
    public void Coming_to_the_front_looks_only_while_nothing_holds_the_window_and_the_configuration_did_not_come_back()
    {
        var activated = SourceTexts.Member("src/AxTask/TaskForm.Commands.cs", "protected override void OnActivated(EventArgs e)", bodyOnly: true);
        var busy = activated.IndexOf("if (Busy)", StringComparison.Ordinal);
        var look = activated.IndexOf("LookAgain();", StringComparison.Ordinal);
        Assert.True(busy >= 0 && look > busy, activated);
        Assert.Contains("if (!ConfigurationCameBack())", activated, StringComparison.Ordinal);
        // Busy is a notice (a question, a form, a field's change) or a rename in place, in either pane.
        Assert.Contains("private bool Busy => NoticeOpen || Navigator.Renaming || DetailPane.Renaming;", Source("src/AxTask/TaskForm.Projects.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_fill_takes_the_picture_before_the_level_is_read()
    {
        var read = SourceTexts.Member("src/AxTask/TaskForm.cs", "protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel()", bodyOnly: true);
        var picture = read.IndexOf("TakePicture();", StringComparison.Ordinal);
        Assert.True(picture >= 0 && picture < read.IndexOf("if (_search is { } search)", StringComparison.Ordinal), read);
        // A list of the earlier format is shown as the top: the picture is the top's then.
        var again = read.IndexOf("TakePicture();", picture + 1, StringComparison.Ordinal);
        Assert.True(again > picture && again < read.IndexOf("name = ReadSections(rows, today);", StringComparison.Ordinal), read);
    }

    [Fact]
    public void A_write_of_the_windows_own_that_ends_in_no_fill_takes_the_picture_again()
    {
        var key = SourceTexts.Member("src/AxTask/TaskForm.Approvals.cs", "private async void MakeApprovalKey(");
        Assert.True(key.IndexOf("PictureAgain();", StringComparison.Ordinal) > key.IndexOf("OutsideReports.WriteKey(", StringComparison.Ordinal), key);
        var conversion = SourceTexts.Member("src/AxTask/TaskForm.Conversion.cs", "private void ConvertLists(");
        Assert.True(conversion.IndexOf("PictureAgain();", StringComparison.Ordinal) > conversion.IndexOf("ListConversion.RemoveCopies(copies);", StringComparison.Ordinal), conversion);
    }

    [Fact]
    public void The_look_has_no_timer_and_no_watcher_of_its_own()
    {
        var window = Source(Window);
        Assert.DoesNotContain("FileSystemWatcher", window, StringComparison.Ordinal);
        Assert.DoesNotContain("Timer", window, StringComparison.Ordinal);
        // The one wait is the window base's one-shot After, for the line to come after the screen reader's reading.
        Assert.Contains("After((int)wait, () => TakeLookAgain(run, picture, said));", window, StringComparison.Ordinal);
    }
}

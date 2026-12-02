using AxKit.Core;
using AxKit.Core.Ai;
using AxKit.Core.Mcp;
using AxKit.Core.Reports;

namespace AxKit.Tests;

/// <summary>
/// No read of a settings file in a window's mid-life resets what the window holds as loaded (R-62; the item "no settings
/// read in mid-life resets another window's changes", 2026-12-01). <see cref="SettingsFile.Load{T}"/> takes the file as
/// this window's view, against which its next save tells what it changed itself; a read after the settings object was
/// first made goes through <see cref="SettingsFile.Read{T}"/>, or a save writes the window's old values over another
/// window's changes. Each read that only looks is played here as "another window changes a setting, this one reads and
/// saves, the change survives"; the places that may load at all are held by <see cref="SettingsLoadPlacesTests"/>.
/// </summary>
public sealed class SettingsReadTests
{
    /// <summary>The reads of the bundle's own files that change nothing, each over the file at a path.</summary>
    public static TheoryData<string> Readers() =>
    [
        "SettingsFile.Read",
        "Consent.Read",
        "Consent.Problem",
        "RecentlyClosed.Read",
        "ReportWritten.Names",
        "AiFolderCheck.NewOrChanged",
        "McpAccess.Load",
        "McpAccess.Problem",
    ];

    private static void ReadBy(string reader, string path)
    {
        var folder = Path.GetDirectoryName(path)!;
        switch (reader)
        {
            case "SettingsFile.Read":
                SettingsFile.Read<SampleSettings>(path, out _, out _);
                break;
            case "Consent.Read":
                Consent.Read(path);
                break;
            case "Consent.Problem":
                Consent.Problem(path);
                break;
            case "RecentlyClosed.Read":
                RecentlyClosed.Read(path);
                break;
            case "ReportWritten.Names":
                ReportWritten.Names(path);
                break;
            case "AiFolderCheck.NewOrChanged":
                AiFolderCheck.NewOrChanged(folder, path, []);
                break;
            case "McpAccess.Load":
                McpAccess.Load(path, null);
                break;
            case "McpAccess.Problem":
                McpAccess.Problem(path, null);
                break;
            default:
                throw new ArgumentException("No such reader: " + reader);
        }
    }

    [Theory]
    [MemberData(nameof(Readers))]
    public void A_read_in_mid_life_keeps_another_windows_change(string reader)
    {
        using var temp = new TempFolder("axkit-settings-read");
        var path = Path.Combine(temp.Path, "sample.json");
        SettingsFile.Save(path, new SampleSettings { Name = "first", Size = 5 });
        var mine = SettingsFile.Load<SampleSettings>(path, out _);

        // Another window changes the name; this one reads the file in its mid-life, then saves a change of its own.
        var other = Path.Combine(temp.Path, "other.json");
        SettingsFile.Save(other, new SampleSettings { Name = "theirs", Size = 5 });
        File.WriteAllText(path, File.ReadAllText(other));
        ReadBy(reader, path);
        mine.Size = 9;
        SettingsFile.Save(path, mine);

        var now = SettingsFile.Read<SampleSettings>(path, out _, out _);
        Assert.Equal("theirs", now.Name);
        Assert.Equal(9, now.Size);
    }

    /// <summary>
    /// H1 of the second look at 1efae85d: a file that could not be opened at the window's load is never written in this
    /// run (R-51), and a read in the background that opens it later does not lift that, or the next save wrote the
    /// window's defaults over the whole file.
    /// </summary>
    [Fact]
    public void A_read_in_the_background_never_lifts_the_guard_of_a_file_not_read_at_load()
    {
        using var temp = new TempFolder("axkit-settings-read");
        var path = Path.Combine(temp.Path, "sample.json");
        File.WriteAllText(path, "{ \"name\": \"mine\", \"size\": 7 }");
        var before = File.ReadAllBytes(path);
        SampleSettings loaded;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            loaded = SettingsFile.Load<SampleSettings>(path, out var error);
            Assert.NotNull(error);
        }

        Assert.True(SettingsFile.PassedOver(path));
        var read = SettingsFile.Read<SampleSettings>(path, out var none, out var opened);
        Assert.True(opened);
        Assert.Null(none);
        Assert.Equal("mine", read.Name);
        Assert.True(SettingsFile.PassedOver(path));

        loaded.Size = 9;
        Assert.False(SettingsFile.Save(path, loaded));
        Assert.Equal(before, File.ReadAllBytes(path));

        // The window's own load lifts it, as before.
        SettingsFile.Load<SampleSettings>(path, out _);
        Assert.False(SettingsFile.PassedOver(path));
    }

    /// <summary>
    /// H1 of the second look at 3f36a19a (the look's P1): a read in a window's mid-life that finds the file held by
    /// another program for a moment (a scanner, a backup) marks nothing, so the window's next save writes the user's
    /// change; only the window's own load that could not open the file stops its saves.
    /// </summary>
    [Fact]
    public void A_failed_read_in_mid_life_never_stops_the_windows_saves()
    {
        using var temp = new TempFolder("axkit-settings-read");
        var path = Path.Combine(temp.Path, "sample.json");
        SettingsFile.Save(path, new SampleSettings { Name = "first", Size = 5 });
        var mine = SettingsFile.Load<SampleSettings>(path, out _);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            SettingsFile.Read<SampleSettings>(path, out var error, out var opened);
            Assert.False(opened);
            Assert.NotNull(error);
        }

        Assert.False(SettingsFile.PassedOver(path));
        Assert.Null(SettingsFile.PassedOverOnce(path));
        mine.Size = 9;
        Assert.True(SettingsFile.Save(path, mine));
        Assert.Equal(9, SettingsFile.Read<SampleSettings>(path, out _, out _).Size);
    }

    /// <summary>A save passed over because the file was not read at the window's load says so once in the run, not silence (the second look at 3f36a19a, H1).</summary>
    [Fact]
    public void A_save_passed_over_is_said_once()
    {
        using var temp = new TempFolder("axkit-settings-read");
        var path = Path.Combine(temp.Path, "sample.json");
        File.WriteAllText(path, "{ \"name\": \"mine\" }");
        SampleSettings loaded;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            loaded = SettingsFile.Load<SampleSettings>(path, out _);
        }

        Assert.False(SettingsFile.Save(path, loaded));
        Assert.Equal(SettingsFile.PassedOverSaid, SettingsFile.PassedOverOnce(path));
        Assert.Null(SettingsFile.PassedOverOnce(path));
    }

    /// <summary>A step a save runs on the window's settings inside the save's mutex, before they are written: what it changes is written and is the window's view after.</summary>
    [Fact]
    public void A_saves_first_step_runs_before_the_settings_are_taken()
    {
        using var temp = new TempFolder("axkit-settings-read");
        var path = Path.Combine(temp.Path, "sample.json");
        SettingsFile.Save(path, new SampleSettings { Name = "first", Items = ["a"] });
        var mine = SettingsFile.Load<SampleSettings>(path, out _);
        Assert.True(SettingsFile.Save(path, mine, first: own => own.Items = [.. own.Items, "b"]));
        Assert.Equal(["a", "b"], mine.Items);
        Assert.Equal(["a", "b"], SettingsFile.Read<SampleSettings>(path, out _, out _).Items);
    }
}

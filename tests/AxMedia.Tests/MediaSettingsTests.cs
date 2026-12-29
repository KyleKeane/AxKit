using AxMedia.Core;

namespace AxMedia.Tests;

/// <summary>The settings file (docs/axMedia/SPEC.md AM-7.1): defaults, the recent list, and nonsense sanitized.</summary>
public sealed class MediaSettingsTests
{
    [Fact]
    public void Defaults()
    {
        var settings = new MediaSettings();
        Assert.True(settings.SayEachFile);
        Assert.Equal(1, settings.Speed);
        Assert.Equal(15, settings.SeekSeconds);
        Assert.Empty(settings.Recent);
    }

    /// <summary>A file or folder added by command goes into the recent list; the newest first, once each and ten at most are AxKit.Tests' RecentPathsTests'.</summary>
    [Fact]
    public void A_remembered_path_goes_into_the_recent_list()
    {
        var settings = new MediaSettings();
        settings.Remember("C:\\m1");
        settings.Remember("C:\\m2");
        Assert.Equal(["C:\\m2", "C:\\m1"], settings.Recent);
    }

    /// <summary>The bundle's Keep recent files and folders (bundle AX-5.12): off, an add leaves Open recent as it is; on, it joins it. The file's member is one the bundle's clear empties.</summary>
    [Fact]
    public void A_path_added_while_the_recent_lists_are_off_is_not_kept()
    {
        var settings = new MediaSettings();
        settings.Remember("C:\\m1", kept: true);
        settings.Remember("C:\\m2", kept: false);
        Assert.Equal(["C:\\m1"], settings.Recent);
        Assert.Equal(1, AxKit.Core.RecentPaths.CountIn(System.Text.Json.JsonSerializer.Serialize(settings, AxKit.Core.SettingsFile.JsonOptions)));
    }

    [Fact]
    public void Nonsense_in_the_file_falls_back_and_a_round_trip_keeps_the_values()
    {
        var path = Path.Combine(Path.GetTempPath(), "axmedia-settings-" + TempFolder.Run + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, """{ "speed": 9, "seekSeconds": 0, "recent": ["", "C:\\x"], "fontSize": 500 }""");
        try
        {
            var settings = MediaSettings.Load(path, out var error);
            Assert.Null(error);
            Assert.Equal(3, settings.Speed);
            Assert.Equal(15, settings.SeekSeconds);
            Assert.Equal(["C:\\x"], settings.Recent);
            Assert.Equal(0, settings.FontSize);

            Assert.True(settings.Change(path, changed => ((MediaSettings)changed).Speed = 1.5));
            Assert.True(settings.Change(path, changed => ((MediaSettings)changed).SayEachFile = false));
            var loaded = MediaSettings.Load(path, out _);
            Assert.Equal(1.5, loaded.Speed);
            Assert.False(loaded.SayEachFile);
            Assert.Equal(["C:\\x"], loaded.Recent);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

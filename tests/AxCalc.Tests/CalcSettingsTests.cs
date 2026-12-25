using AxCalc.Core;

namespace AxCalc.Tests;

/// <summary>axCalc's settings file (docs/axCalc/SPEC.md AC-9.1): the defaults, the history and the variables kept or not.</summary>
public sealed class CalcSettingsTests : IDisposable
{
    private readonly TempFolder _folder = new("axcalc-tests");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_missing_file_gives_the_defaults()
    {
        var settings = CalcSettings.Load(Path.Combine(_folder.Path, "axCalc.json"), out var error);
        Assert.Null(error);
        Assert.True(settings.Degrees);
        // Bundle AX-5.12: a history is off at first (the maintainer's answer of 2026-12-25).
        Assert.False(settings.KeepHistory);
        Assert.False(new CalcSettings().KeepHistory);
        Assert.Empty(settings.History);
        Assert.Empty(settings.Variables);
    }

    [Fact]
    public void A_fresh_file_keeps_no_history_until_the_switch_is_turned_on()
    {
        // The window's way after an answer with the switch as it starts: nothing of the history reaches the file.
        var path = Path.Combine(_folder.Path, "axCalc.json");
        Assert.True(new CalcSettings().Change(path, changed => ((CalcSettings)changed).Keep([new CalcEntry("2+3", "5", 5)], [new("rate", 1.25)])));
        var loaded = CalcSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.False(loaded.KeepHistory);
        Assert.Empty(loaded.History);
        Assert.Empty(loaded.Variables);
        Assert.Contains("\"keepHistory\": false", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_that_holds_the_switch_on_keeps_it_on_and_its_history()
    {
        // An existing user's file, as every axCalc before 2026-12-25 wrote it with the switch on: on stays on, and the
        // history on the disk is kept through a change of something else (AX-5.12: only the default for a fresh setting changed).
        var path = Path.Combine(_folder.Path, "axCalc.json");
        File.WriteAllText(path, """
            {
              "degrees": true,
              "keepHistory": true,
              "history": [ { "expression": "6*7", "answer": "42", "value": 42 } ],
              "variables": { "rate": 2 }
            }
            """);
        var loaded = CalcSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(loaded.KeepHistory);
        Assert.Equal(["6*7 = 42"], loaded.History.Select(entry => entry.Label));

        Assert.True(loaded.Change(path, changed => ((CalcSettings)changed).Degrees = false));
        var again = CalcSettings.Load(path, out error);
        Assert.Null(error);
        Assert.True(again.KeepHistory);
        Assert.Equal(["6*7 = 42"], again.History.Select(entry => entry.Label));
        Assert.Equal(2, again.Variables["rate"]);
    }

    [Theory]
    [InlineData("\"yes\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("{ \"on\": false }")]
    public void A_switch_that_does_not_read_is_on_as_before_and_its_history_stays(string value)
    {
        // AC-9.1: only a missing member is the fresh default, off; a value present and no true or false read as on, as
        // the default read it before 2026-12-25, so that neither the load nor a change drops the history it kept.
        var path = Path.Combine(_folder.Path, "axCalc.json");
        File.WriteAllText(path, "{ \"keepHistory\": " + value + ", \"history\": [ { \"expression\": \"6*7\", \"answer\": \"42\", \"value\": 42 } ] }");
        var loaded = CalcSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(loaded.KeepHistory);
        Assert.Equal(["6*7 = 42"], loaded.History.Select(entry => entry.Label));

        Assert.True(loaded.Change(path, changed => ((CalcSettings)changed).Degrees = false));
        var again = CalcSettings.Load(path, out error);
        Assert.Null(error);
        Assert.True(again.KeepHistory);
        Assert.Equal(["6*7 = 42"], again.History.Select(entry => entry.Label));
        Assert.Contains("\"keepHistory\": true", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void The_history_and_the_variables_go_round_the_file()
    {
        // A folder that does not exist yet: a change makes it, as the first start does; the window's way, Keep in the change.
        var path = Path.Combine(_folder.Path, "AxKit", "axCalc.json");
        Assert.True(new CalcSettings().Change(path, changed =>
        {
            var settings = (CalcSettings)changed;
            settings.Degrees = false;
            settings.KeepHistory = true;
            settings.Keep([new CalcEntry("2+3", "5", 5), new CalcEntry("rate = 1.25", "1.25", 1.25, "rate")], [new("rate", 1.25)]);
        }));

        var loaded = CalcSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.False(loaded.Degrees);
        Assert.Equal(["2+3 = 5", "rate = 1.25"], loaded.History.Select(entry => entry.Label));
        Assert.Equal(1.25, loaded.Variables["rate"]);
    }

    [Fact]
    public void Keep_history_off_keeps_nothing_and_the_list_is_cut_to_its_limit()
    {
        var settings = new CalcSettings { KeepHistory = false };
        settings.Keep([new CalcEntry("1", "1", 1)], [new("x", 1)]);
        Assert.Empty(settings.History);
        Assert.Empty(settings.Variables);

        settings.KeepHistory = true;
        settings.Keep(Enumerable.Range(1, CalcSettings.MaxHistory + 20).Select(i => new CalcEntry(i.ToString(), i.ToString(), i)), []);
        Assert.Equal(CalcSettings.MaxHistory, settings.History.Count);
        Assert.Equal("21", settings.History[0].Expression);
    }

    [Fact]
    public void Nonsense_in_the_file_is_dropped_on_loading()
    {
        var path = Path.Combine(_folder.Path, "axCalc.json");
        File.WriteAllText(path, """
            {
              "keepHistory": true,
              "history": [ { "expression": "1+1", "answer": "2", "value": 2 }, { "expression": null, "answer": "3", "value": 3 } ],
              "variables": { "rate": 2, "pi": 3, "2x": 1 }
            }
            """);
        var settings = CalcSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Single(settings.History);
        Assert.Equal(["rate"], settings.Variables.Keys);
    }
}

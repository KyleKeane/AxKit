using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/owed.ps1</c> add, change and done, on a small <c>owed.json</c> of the test's own: one entry is written as
/// text with every other byte kept, and what the file's check refuses (a kind off the list, a script that is not
/// there, words that hold in none or in several entries) is refused first.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class OwedScriptTests
{
    private const string Head = "{\r\n  \"about\": \"A sentence.\",\r\n  \"owed\": [\r\n";
    private const string Tail = "  ]\r\n}\r\n";
    private const string One = "    \"hearing: the first sentence, said \\\"so\\\"\"";
    private const string Two = "    \"live: the second sentence\"";

    private static TempFolder Repository()
    {
        var repository = TrackingScriptRun.Repository("owed-script", "owed.ps1");
        repository.File("docs/axKit/owed.json", Head + One + ",\r\n" + Two + "\r\n" + Tail);
        return repository;
    }

    [Fact]
    public void Add_appends_one_entry_with_its_kind_and_keeps_every_other_byte()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "window", "-Words", "a window script of \"quotes\" and a back\\slash");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("owed: added window: a window script of \"quotes\" and a back\\slash (3 entries).", result.Printed, StringComparison.Ordinal);
        var added = "    \"window: a window script of \\\"quotes\\\" and a back\\\\slash\"";
        Assert.Equal(Head + One + ",\r\n" + Two + ",\r\n" + added + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    [Fact]
    public void Add_refuses_a_kind_off_the_list_a_script_that_is_not_there_and_an_entry_already_written()
    {
        using var repository = Repository();
        var before = TrackingScriptRun.Text(repository, "docs/axKit/owed.json");

        var kind = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "test", "-Words", "a sentence");
        Assert.Equal(1, kind.ExitCode);
        Assert.Contains("-Type must be hearing, live or window", kind.Printed, StringComparison.Ordinal);

        var script = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "hearing", "-Words", "a sentence (heard by tests/scripts/axX/none.txt)");
        Assert.Equal(1, script.ExitCode);
        Assert.Contains("names the script tests/scripts/axX/none.txt, which is not there", script.Printed, StringComparison.Ordinal);

        var twice = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "live", "-Words", "the second sentence");
        Assert.Equal(1, twice.ExitCode);
        Assert.Contains("an entry of these words is already there", twice.Printed, StringComparison.Ordinal);

        Assert.Equal(before, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    [Fact]
    public void Change_rewrites_the_one_entry_that_holds_the_words_and_keeps_its_kind_without_a_type()
    {
        using var repository = Repository();

        var result = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "SECOND", "-Words", "the second sentence, now longer");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("owed: changed live: the second sentence, now longer (2 entries).", result.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + One + ",\r\n    \"live: the second sentence, now longer\"\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }

    [Fact]
    public void Change_and_add_do_not_write_the_kind_a_second_time_when_the_words_start_with_it()
    {
        using var repository = Repository();

        var changed = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Find", "second", "-Words", "live: the second, once");
        Assert.Equal(0, changed.ExitCode);
        Assert.Contains("owed: changed live: the second, once (2 entries).", changed.Printed, StringComparison.Ordinal);

        var added = TrackingScriptRun.Run(repository, "owed.ps1", "add", "-Type", "window", "-Words", "window: a third, once");
        Assert.Equal(0, added.ExitCode);
        Assert.Contains("owed: added window: a third, once (3 entries).", added.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("live: live:", TrackingScriptRun.Text(repository, "docs/axKit/owed.json"), StringComparison.Ordinal);
        Assert.DoesNotContain("window: window:", TrackingScriptRun.Text(repository, "docs/axKit/owed.json"), StringComparison.Ordinal);
    }

    [Fact]
    public void Done_takes_out_the_one_entry_and_refuses_words_that_hold_in_none_or_in_several()
    {
        using var repository = Repository();

        var none = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "nothing like it");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("owed: no entry holds 'nothing like it'.", none.Printed, StringComparison.Ordinal);

        var several = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "sentence");
        Assert.Equal(1, several.ExitCode);
        Assert.Contains("owed: 2 entries hold 'sentence', say more of its words or give -Line:", several.Printed, StringComparison.Ordinal);
        Assert.Contains("  line 4: hearing: the first sentence", several.Printed, StringComparison.Ordinal);
        Assert.Contains("  line 5: live: the second sentence", several.Printed, StringComparison.Ordinal);

        var wrongLine = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "first", "-Line", "5");
        Assert.Equal(1, wrongLine.ExitCode);
        Assert.Contains("owed: no entry holds 'first' at line 5.", wrongLine.Printed, StringComparison.Ordinal);

        var byLine = TrackingScriptRun.Run(repository, "owed.ps1", "change", "-Line", "5", "-Words", "the second, by its line");
        Assert.Equal(0, byLine.ExitCode);
        Assert.Contains("owed: changed live: the second, by its line (2 entries).", byLine.Printed, StringComparison.Ordinal);

        var result = TrackingScriptRun.Run(repository, "owed.ps1", "done", "-Find", "first");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("owed: taken out, done hearing: the first sentence, said \"so\" (1 entries).", result.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + "    \"live: the second, by its line\"\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/owed.json"));
    }
}

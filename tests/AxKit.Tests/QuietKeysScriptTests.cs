using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// Runs one of the tracking tools (<c>tools/quiet-keys.ps1</c>, <c>tools/owed.ps1</c>, <c>tools/show.ps1</c>) by Windows
/// PowerShell on a copy of the repository the test made: the script and its helper, and the data files of its own.
/// </summary>
internal static class TrackingScriptRun
{
    /// <summary>A folder holding the tools the scripts need, ready for the test's own data files.</summary>
    public static TempFolder Repository(string prefix, params string[] tools)
    {
        var copy = new TempFolder(prefix);
        var source = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var tool in tools.Concat(["tracking-lines.ps1"]))
        {
            copy.File("tools/" + tool, File.ReadAllText(Path.Combine(source, tool)));
        }

        return copy;
    }

    public static ProcessResult Run(TempFolder repository, string script, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        var first = new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", script) };
        foreach (var argument in first.Concat(arguments).Concat(["-Repository", repository.Path]))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{script} did not end");
        return result;
    }

    public static string Text(TempFolder repository, string name) =>
        File.ReadAllText(Path.Combine(repository.Path, name.Replace('/', Path.DirectorySeparatorChar)));
}

/// <summary>
/// <c>tools/quiet-keys.ps1</c>, on a small map and a small file of its own: an entry is added, removed or reconciled
/// with the map as QuietKeysTests reads it, refused with that test's reasons, and every byte outside the entries stays.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class QuietKeysScriptTests
{
    private const string Graph = "{\r\n  \"nodes\": [\r\n"
        + "    {\"id\": \"axX.list|none\", \"edges\": [{\"action\": \"tab\", \"to\": \"axX.list|none\", \"kind\": \"\", \"said\": \"\"}, {\"action\": \"f6\", \"to\": \"axX.text|none\", \"kind\": \"\", \"said\": \"\"}]},\r\n"
        + "    {\"id\": \"axY.list|none\", \"edges\": [{\"action\": \"tab\", \"to\": \"axY.list|none\", \"kind\": \"\", \"said\": \"\"}, {\"action\": \"enter\", \"to\": \"axY.list|none\", \"kind\": \"Edge\", \"said\": \"\"}]}\r\n"
        + "  ]\r\n}\r\n";

    private const string Head = "{\r\n  \"format\": \"axkit-quiet-keys 1\",\r\n  \"keys\": [\r\n";
    private const string Tail = "  ]\r\n}\r\n";
    private const string Tab = "    {\"node\": \"axX.list|none\", \"action\": \"tab\", \"why\": \"screen reader says it\", \"note\": \"The focus moves in the same control and it is read.\"}";
    private const string Gone = "    {\"node\": \"axX.list|none\", \"action\": \"escape\", \"why\": \"left alone\", \"note\": \"There is nothing to give up here, so it is left.\"}";

    private static TempFolder Repository(string entries)
    {
        var repository = TrackingScriptRun.Repository("quiet-keys-script", "quiet-keys.ps1");
        repository.File("docs/axKit/workflow-graph.json", Graph);
        repository.File("docs/axKit/quiet-keys.json", Head + entries + Tail);
        return repository;
    }

    [Fact]
    public void Reconcile_takes_out_the_entry_that_is_no_quiet_edge_and_names_the_edge_the_file_lacks()
    {
        using var repository = Repository(Tab + ",\r\n" + Gone + "\r\n");

        var result = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "reconcile");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("quiet-keys: removed axX.list|none, escape: no longer a quiet edge of the map.", result.Printed, StringComparison.Ordinal);
        Assert.Contains("quiet-keys: MISSING axY.list|none, tab : give its reason", result.Printed, StringComparison.Ordinal);
        Assert.Contains("quiet-keys: 1 removed, 0 added, 1 still to give a reason (1 entries).", result.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + Tab + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/quiet-keys.json"));
    }

    [Fact]
    public void Writing_the_workflow_pages_reconciles_the_list_with_the_graph_and_a_check_writes_nothing()
    {
        // tools/workflows.ps1 is run after every write of the inventory, which writes the graph: the entry that is no
        // longer a quiet edge leaves by itself (2026-12-21: three taken out by hand after QuietKeysTests failed). The
        // runner is not built here (a dotnet that fails at once), and the reconciling does not wait on it.
        using var repository = Repository(Tab + ",\r\n" + Gone + "\r\n");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var name in new[] { "workflows.ps1", "run-folder.ps1" })
        {
            repository.File("tools/" + name, File.ReadAllText(Path.Combine(tools, name)));
        }

        repository.File("bin-stand-in/dotnet.cmd", "@exit /b 1\r\n");
        ProcessResult Workflows(bool check)
        {
            var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = repository.Path };
            start.Environment["PATH"] = Path.Combine(repository.Path, "bin-stand-in") + ";" + Environment.GetEnvironmentVariable("PATH");
            foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "workflows.ps1") }.Concat(check ? new[] { "-Check" } : Array.Empty<string>()))
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.False(result.TimedOut, "workflows.ps1 did not end");
            return result;
        }

        var checkRun = Workflows(check: true);
        Assert.DoesNotContain("quiet-keys:", checkRun.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + Tab + ",\r\n" + Gone + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/quiet-keys.json"));

        var writeRun = Workflows(check: false);
        Assert.Contains("quiet-keys: removed axX.list|none, escape: no longer a quiet edge of the map.", writeRun.Printed, StringComparison.Ordinal);
        Assert.Contains("quiet-keys: MISSING axY.list|none, tab : give its reason", writeRun.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + Tab + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/quiet-keys.json"));
    }

    [Fact]
    public void Reconcile_with_like_others_gives_the_reason_and_note_of_the_same_key_at_the_same_place_of_another_app()
    {
        using var repository = Repository(Tab + "\r\n");

        var result = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "reconcile", "-LikeOthers");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("quiet-keys: added axY.list|none, tab, the reason and note of axX.list|none.", result.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + Tab + ",\r\n" + Tab.Replace("axX", "axY", StringComparison.Ordinal) + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/quiet-keys.json"));
    }

    [Fact]
    public void Add_appends_one_entry_and_refuses_a_reason_off_the_list_a_poor_note_a_second_listing_and_an_edge_that_is_not_quiet()
    {
        using var repository = Repository(Tab + "\r\n");
        var note = "The focus moves in the same control and it is read.";

        var bad = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "add", "-Node", "axY.list|none", "-Action", "tab", "-Why", "because", "-Note", note);
        Assert.Equal(1, bad.ExitCode);
        Assert.Contains("the reason \"because\" is not of the list", bad.Printed, StringComparison.Ordinal);

        var poor = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "add", "-Node", "axY.list|none", "-Action", "tab", "-Why", "left alone", "-Note", "short");
        Assert.Contains("the note is not a sentence", poor.Printed, StringComparison.Ordinal);

        var twice = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "add", "-Node", "axX.list|none", "-Action", "tab", "-Why", "left alone", "-Note", note);
        Assert.Contains("Listed twice in quiet-keys.json: axX.list|none, tab", twice.Printed, StringComparison.Ordinal);

        var loud = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "add", "-Node", "axY.list|none", "-Action", "enter", "-Why", "left alone", "-Note", note);
        Assert.Contains("is no quiet edge of workflow-graph.json: axY.list|none, enter", loud.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + Tab + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/quiet-keys.json"));

        var good = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "add", "-Node", "axY.list|none", "-Action", "tab", "-Why", "left alone", "-Note", note);
        Assert.Equal(0, good.ExitCode);
        Assert.Contains("quiet-keys: added axY.list|none, tab, left alone (2 entries).", good.Printed, StringComparison.Ordinal);
        var added = "    {\"node\": \"axY.list|none\", \"action\": \"tab\", \"why\": \"left alone\", \"note\": \"" + note + "\"}";
        Assert.Equal(Head + Tab + ",\r\n" + added + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/quiet-keys.json"));
    }

    [Fact]
    public void Remove_takes_out_the_one_entry_and_refuses_one_that_is_not_listed()
    {
        using var repository = Repository(Tab + ",\r\n" + Gone + "\r\n");

        var none = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "remove", "-Node", "axY.list|none", "-Action", "tab");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("Not listed in quiet-keys.json: axY.list|none, tab", none.Printed, StringComparison.Ordinal);

        var result = TrackingScriptRun.Run(repository, "quiet-keys.ps1", "remove", "-Node", "axX.list|none", "-Action", "escape");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("quiet-keys: removed axX.list|none, escape (1 entries).", result.Printed, StringComparison.Ordinal);
        Assert.Equal(Head + Tab + "\r\n" + Tail, TrackingScriptRun.Text(repository, "docs/axKit/quiet-keys.json"));
    }
}

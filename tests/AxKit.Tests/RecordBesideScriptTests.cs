using AxAutomate.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// What the command line's <c>--bring-record</c> cannot bring is never a silent loss (<c>tools/AxAutomate/RecordRun.cs</c>
/// <c>Beside</c>; docs/axKit/user-workflows.md WF-6.8): when the checkout's record does not read, the run's own record
/// is copied whole to <c>%TEMP%\axkit-work</c>, the line names the copy, the exit code is 5 and the checkout's file is
/// left as it was. On a repository of the test's own, with the child's TEMP a folder of the test's own.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "workflows")]
[Collection(BuiltRunnerCollection.Name)]
public sealed class RecordBesideScriptTests(BuiltRunner runner)
{
    [Fact]
    public void A_record_that_does_not_read_is_left_as_it_was_and_the_runs_own_is_copied_beside()
    {
        using var repository = new TempFolder("record-beside");
        using var temp = new TempFolder("record-beside-temp");
        var (_, c2, _, _) = BringRepository.Make(repository.Path);
        BringRepository.Write(repository.Path, "docs/axKit/workflow-record.json", "half a record, as an edit left it {\n");
        var before = File.ReadAllBytes(BringRepository.RecordPath(repository.Path));
        var played = WorkflowRecord.Write(WorkflowRecord.With([], "Calculate", "Add", BringRepository.Script, WorkflowRecord.Desktop, new RecordedRun("passed", "6.0.0", c2, "2026-12-22")));
        var file = Path.Combine(temp.Path, "played.json");
        File.WriteAllText(file, played);

        var result = BringRepository.Bring(runner, repository.Path, temp.Path, file);
        Assert.Equal(5, result.ExitCode);
        Assert.Equal(before, File.ReadAllBytes(BringRepository.RecordPath(repository.Path)));
        var copy = Assert.Single(Directory.GetFiles(Path.Combine(temp.Path, "axkit-work"), $"workflow-record-{c2}-*.json"));
        Assert.Equal(played, File.ReadAllText(copy));
        Assert.Contains("Not brought:", result.Printed, StringComparison.Ordinal);
        Assert.Contains(Path.GetFileName(copy), result.Printed, StringComparison.Ordinal);
    }
}

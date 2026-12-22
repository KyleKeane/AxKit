using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>nvda-pass.ps1 -List</c>, on a copy of the script with scripts of the test's own: it prints what a pass would play,
/// each script with its class, and ends before anything is built, checked, spoken or taken, so that <c>-Class</c> and
/// <c>-Only</c> are tested without a pass (docs/axKit/automation.md section 3, "Two classes"). The pass itself is never
/// run here.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class NvdaPassListTests
{
    private static TempFolder Repository()
    {
        var repository = new TempFolder("nvda-pass-list");
        var root = SourceTexts.RepositoryRoot();
        repository.File("nvda-pass.ps1", File.ReadAllText(Path.Combine(root, "nvda-pass.ps1")));
        repository.File("tools/spoken-countdown.ps1", File.ReadAllText(Path.Combine(root, "tools", "spoken-countdown.ps1")));
        repository.File("tests/scripts/axOne/01-open.txt", "# Workflow: Open one\nstart one\n");
        repository.File("tests/scripts/axOne/message.txt", "What a script sends.\n");
        repository.File("tests/scripts/axTwo/01-open.txt", "# Workflow: Open two\nstart two\n");
        repository.File("tests/nvda-scripts/axOne-enter-twice.txt", "# Workflow: Enter twice\n# Class: refinement\n# Needs: the foreground.\nstart one\n");
        repository.File("tests/nvda-scripts/axOne-send.txt", "# Workflow: Send\n# Class: workflow\nstart one\n");
        repository.File("tests/nvda-scripts/axTwo-edge.txt", "# Workflow: Edge\n# Class: refinement\nstart two\n");
        return repository;
    }

    private static (int Code, string[] Lines) Run(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = repository.Path };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "nvda-pass.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "nvda-pass.ps1 -List did not end");
        return (result.ExitCode, result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n'));
    }

    [Fact]
    public void List_prints_every_script_with_its_class_and_starts_nothing()
    {
        using var repository = Repository();

        var (code, lines) = Run(repository, "-List");

        Assert.Equal(0, code);
        Assert.Equal(
            [
                @"axOne\01-open.txt: workflow",
                @"axTwo\01-open.txt: workflow",
                @"zz-nvda\axOne-enter-twice.txt: refinement",
                @"zz-nvda\axOne-send.txt: workflow",
                @"zz-nvda\axTwo-edge.txt: refinement",
                "5 script(s) a pass would play; nothing was started.",
            ],
            lines);
        // Nothing was gathered into a pass's folder of the repository's own.
        Assert.False(Directory.Exists(Path.Combine(repository.Path, "scripts")));
    }

    [Fact]
    public void A_class_keeps_its_scripts_alone_with_an_app_and_with_only()
    {
        using var repository = Repository();

        Assert.Equal(
            [@"zz-nvda\axOne-enter-twice.txt: refinement", @"zz-nvda\axTwo-edge.txt: refinement", "2 script(s) a pass would play; nothing was started."],
            Run(repository, "-Class", "refinement", "-List").Lines);
        Assert.Equal(
            [@"axOne\01-open.txt: workflow", @"zz-nvda\axOne-send.txt: workflow", "2 script(s) a pass would play; nothing was started."],
            Run(repository, "axOne", "-Class", "Workflow", "-List").Lines);
        Assert.Equal(
            [@"zz-nvda\axTwo-edge.txt: refinement", "1 script(s) a pass would play; nothing was started."],
            Run(repository, "-Class", "refinement", "-Only", "*edge*", "-List").Lines);
    }

    [Fact]
    public void A_word_that_is_no_class_is_refused_and_a_class_with_no_script_plays_nothing()
    {
        using var repository = Repository();

        var refused = Run(repository, "-Class", "polish", "-List");
        Assert.Equal(2, refused.Code);
        Assert.Equal(["Not started: polish is no class of the scripts heard with NVDA. The two are workflow and refinement."], refused.Lines);

        var none = Run(repository, "axTwo", "-Class", "refinement", "-Only", "01-*", "-List");
        Assert.Equal(1, none.Code);
        Assert.Equal(["No script of the class refinement matching 01-*."], none.Lines);
    }
}

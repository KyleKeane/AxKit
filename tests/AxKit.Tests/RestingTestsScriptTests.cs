using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/resting-tests.ps1</c>, run in a small repository of the test's own: a class in a file that goes rests, a class
/// that also stands in a file that stays does not, a project with no test that stays rests whole, a change of old code
/// lets nothing rest, and a list that lets every test rest is refused. It goes with the last of the old tests.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class RestingTestsScriptTests
{
    private const string Going = """{ "part": "axKit", "fate": "going", "step": 3, "next": "axEdit", "paths": ["src/Old/", "tests/AxOld.Tests/", "tests/AxKit.Tests/OldTests.cs"] }""";
    private const string Stays = """{ "part": "axKit", "fate": "kept", "paths": ["tests/AxKit.Tests/", "src/New/", "tools/", "docs/"], "why": "it is needed" }""";

    private static ProcessResult Start(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{program} {string.Join(' ', arguments)} did not end");
        return result;
    }

    private static TempFolder Repository(params string[] lines)
    {
        var repository = new TempFolder("resting-tests-script");
        foreach (var tool in new[] { "resting-tests.ps1", "files-of-6.ps1", "ordinal.ps1" })
        {
            repository.File("tools/" + tool, File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", tool)));
        }

        repository.File("src/Old/Window.cs", "old");
        repository.File("src/New/Row.cs", "new");
        repository.File("tests/AxOld.Tests/WindowTests.cs", "public sealed class WindowTests\n{\n    [Fact]\n}\n");
        repository.File("tests/AxKit.Tests/OldTests.cs", "public sealed class OldTests\n{\n    [Fact]\n}\npublic sealed class SharedTests\n{\n}\n");
        repository.File("tests/AxKit.Tests/NewTests.cs", "public sealed class NewTests\n{\n    [Fact]\n}\npublic sealed class SharedTests\n{\n}\n");
        repository.File("docs/axKit/files-of-6.json", $$"""
            { "prototype": "abc1234", "steps": [ { "step": 3, "words": "Clear", "done": false } ], "lines": [ {{string.Join(",\n", lines)}} ] }
            """);
        repository.File("docs/axKit/files-read.json", """{ "about": "The readings.", "files": [] }""");
        Assert.Equal(0, Start("git", "-C", repository.Path, "init", "--quiet").ExitCode);
        Assert.Equal(0, Start("git", "-C", repository.Path, "add", "--all").ExitCode);
        return repository;
    }

    private static ProcessResult Run(TempFolder repository, params string[] arguments) => Start(
        SystemPrograms.PowerShell,
        ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "resting-tests.ps1"), .. arguments]);

    [Fact]
    public void Only_what_judges_the_old_program_alone_rests()
    {
        using var repository = Repository(Going, Stays);

        Assert.Equal("AxKit", Run(repository, "-Projects").Output?.Trim());
        Assert.Equal("FullyQualifiedName!~.OldTests.", Run(repository, "-Filter", "AxKit").Output?.Trim());
    }

    [Fact]
    public void A_change_of_old_code_lets_nothing_rest()
    {
        using var repository = Repository(Going, Stays);

        Assert.Equal(1, Run(repository, "-Touched", "src/Old/Window.cs").ExitCode);
        Assert.Equal(1, Run(repository, "-Touched", "src/Old/Deleted.cs").ExitCode);
        Assert.Equal(0, Run(repository, "-Touched", "src/New/Row.cs").ExitCode);
        Assert.Equal(0, Run(repository, "-Touched", "docs/axKit/plan.md").ExitCode);
    }

    [Fact]
    public void A_list_that_lets_every_test_rest_is_refused()
    {
        using var repository = Repository(
            """{ "part": "axKit", "fate": "going", "step": 3, "next": "axEdit", "paths": ["src/", "tests/"] }""",
            """{ "part": "development", "fate": "kept", "paths": ["tools/", "docs/"], "why": "it is needed" }""");

        Assert.Equal(2, Run(repository, "-Projects").ExitCode);
    }
}

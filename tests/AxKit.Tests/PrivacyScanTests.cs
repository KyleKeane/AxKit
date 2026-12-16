using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The scan of a push's commits (<c>tools/privacy-scan.ps1</c>, the root CLAUDE.md rule 6), run by Windows PowerShell
/// on a repository of the test's own: what a commit adds is found although a later commit takes it out, a message is
/// read too, and a finding is named by its kind and never by its text. The addresses and paths below are put
/// together from pieces, so that this file holds none (<see cref="PrivacyTests"/>).
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "privacy")]
public sealed class PrivacyScanTests
{
    private static readonly string Address = "someone" + "@" + "example.org";
    private static readonly string AccountPath = "C:" + "\\Users\\" + "janedoe\\notes";

    private static ProcessResult Scan(string repository)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "privacy-scan.ps1"), "-Repository", repository })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
        Assert.False(result.TimedOut, "privacy-scan.ps1 did not end");
        return result;
    }

    /// <summary>git in the test's repository, with a name of the test's own for its commits.</summary>
    private static void Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository, "-c", "user.name=test", "-c", "user.email=test" }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
        Assert.True(!result.TimedOut && result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Output}");
    }

    /// <summary>One commit that writes the file with the text, under the message.</summary>
    private static void Commit(TempFolder repository, string file, string text, string message)
    {
        repository.File(file, text);
        Git(repository.Path, "add", file);
        Git(repository.Path, "commit", "-q", "-m", message);
    }

    private static TempFolder Repository()
    {
        var repository = new TempFolder("privacy-scan");
        Git(repository.Path, "init", "-q");
        Commit(repository, "a.txt", "plain\n", "The first commit");
        return repository;
    }

    [Fact]
    public void Commits_that_hold_nothing_pass_and_a_line_git_writes_with_an_address_is_no_finding()
    {
        using var repository = Repository();
        Commit(repository, "a.txt", "plain, and more\n", "A second commit\n\nCo-Authored-By: A Helper <" + Address + ">");

        var result = Scan(repository.Path);

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Contains("2 commit(s)", result.Output);
        Assert.Contains("nothing found", result.Output);
    }

    [Fact]
    public void An_address_one_commit_adds_is_found_although_the_next_takes_it_out_and_its_text_is_never_printed()
    {
        using var repository = Repository();
        Commit(repository, "a.txt", "write to " + Address + "\n", "Adds it");
        Commit(repository, "a.txt", "plain again\n", "Takes it out");

        var result = Scan(repository.Path);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("a.txt: an e-mail address", result.Output);
        Assert.DoesNotContain(Address, result.Output);
    }

    [Fact]
    public void A_message_and_each_kind_of_secret_are_named_by_kind()
    {
        using var repository = Repository();
        Commit(repository, "b.txt", "token " + "ghp" + "_" + new string('a', 30) + "\n", "A commit that says " + AccountPath);
        Commit(repository, "c.txt", "-----BEGIN " + "PRIVATE KEY-----\n", "A key");

        var result = Scan(repository.Path);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("its message: a path into a Windows account", result.Output);
        Assert.Contains("b.txt: a GitHub token", result.Output);
        Assert.Contains("c.txt: a private key", result.Output);
        Assert.DoesNotContain("janedoe", result.Output);
        Assert.DoesNotContain("ghp" + "_", result.Output);
    }
}

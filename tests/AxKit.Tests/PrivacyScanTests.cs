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

    private static ProcessResult Scan(string repository, string? script = null)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script ?? Path.Combine(SourceTexts.RepositoryRoot(), "tools", "privacy-scan.ps1"), "-Repository", repository })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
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

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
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

    private const string PatternsFile = "personal-data-patterns.json";

    /// <summary>
    /// The script with its list of patterns in a folder that holds nothing else of axKit, no <c>src</c> and no
    /// <c>tests</c>: its path. The list is the repository's, or the text given; null leaves it out.
    /// </summary>
    private static string ScriptAlone(TempFolder folder, string? patterns)
    {
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        folder.File("tools/privacy-scan.ps1", File.ReadAllText(Path.Combine(tools, "privacy-scan.ps1")));
        if (patterns is not null)
        {
            folder.File("tools/" + PatternsFile, patterns);
        }

        return Path.Combine(folder.Path, "tools", "privacy-scan.ps1");
    }

    private static string Patterns() => File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", PatternsFile));

    /// <summary>
    /// Every spelling the patterns took when they were read out of the code of the apps is still found with that code
    /// gone, each in a file of its own, and what they let pass still passes.
    /// </summary>
    [Fact]
    public void Each_spelling_of_each_kind_is_found_with_no_code_of_the_apps_there()
    {
        using var alone = new TempFolder("privacy-scan-alone");
        using var repository = Repository();
        var users = "Users";
        var run = new string('a', 30);
        (string Kind, string Text)[] planted =
        [
            ("an e-mail address", "some.one+tag" + "@" + "mail.example.co.uk"),
            ("a path into a Windows account", "D:\\" + users + "\\janedoe"),
            ("a path into a Windows account", "\"c:\\\\" + users + "\\\\janedoe\\\\x\""),
            ("a path into a Windows account", "C:/" + users.ToLowerInvariant() + "/janedoe/x"),
            ("a path into a Windows account", "/c/" + users + "/janedoe/x"),
            ("a path into a Windows account", "/mnt/c/" + users + "/janedoe/x"),
            ("a GitHub token", "gho" + "_" + run),
            ("a GitHub token", "ghu" + "_" + run),
            ("a GitHub token", "ghs" + "_" + run),
            ("a GitHub token", "ghr" + "_" + run),
            ("a GitHub token", "github" + "_pat_" + run + "_" + run),
            ("a private key", "-----BEGIN " + "RSA PRIVATE KEY-----"),
            ("a private key", "-----BEGIN " + "OPENSSH PRIVATE KEY-----"),
        ];
        for (var index = 0; index < planted.Length; index++)
        {
            repository.File($"planted-{index}.txt", planted[index].Text + "\n");
        }

        repository.File("passes.txt", "C:\\" + users + "\\<user>\\x, C:\\" + users + "\\Public\\x, ghp" + "_short, name" + "@" + "host\n");
        Git(repository.Path, "add", "-A");
        Git(repository.Path, "commit", "-q", "-m", "Plants each");

        var result = Scan(repository.Path, ScriptAlone(alone, Patterns()));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains($": {planted.Length} place(s)", result.Output);
        for (var index = 0; index < planted.Length; index++)
        {
            Assert.Contains($"planted-{index}.txt: {planted[index].Kind}", result.Output);
        }

        Assert.DoesNotContain("passes.txt", result.Output);
        Assert.DoesNotContain("janedoe", result.Output);
    }

    /// <summary>A list that is missing, empty, damaged or without one of the four kinds refuses, though nothing is there to find.</summary>
    [Theory]
    [InlineData(null, "it is not there")]
    [InlineData("", "it has no pattern for an e-mail address")]
    [InlineData("{ \"patterns\": [] }", "it has no pattern for an e-mail address")]
    [InlineData("{ \"patterns\": [", "it is not JSON")]
    public void A_list_of_patterns_that_is_not_there_or_empty_refuses(string? list, string why)
    {
        using var alone = new TempFolder("privacy-scan-alone");
        using var repository = Repository();

        var result = Scan(repository.Path, ScriptAlone(alone, list));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains($"({why}), so nothing can be checked", result.Output);
    }

    [Fact]
    public void A_list_that_lost_one_kind_or_holds_a_blank_or_broken_pattern_refuses()
    {
        using var repository = Repository();
        foreach (var (pattern, why) in new[] { (null, "it has no pattern for"), (" ", "it has no pattern for"), ("(", "does not read") })
        {
            using var alone = new TempFolder("privacy-scan-alone");
            var list = System.Text.Json.Nodes.JsonNode.Parse(Patterns())!;
            var rows = list["patterns"]!.AsArray();
            var key = rows.Single(row => (string?)row!["kind"] == "a private key")!;
            if (pattern is null)
            {
                rows.Remove(key);
            }
            else
            {
                key["pattern"] = pattern;
            }

            var result = Scan(repository.Path, ScriptAlone(alone, list.ToJsonString()));

            Assert.Equal(1, result.ExitCode);
            Assert.Contains(why, result.Output);
            Assert.Contains("a private key", result.Output);
            Assert.Contains("so nothing can be checked", result.Output);
        }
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

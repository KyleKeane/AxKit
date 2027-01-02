using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A long output kept in a file in place of <c>*&gt;</c> (<c>tools/to-file.ps1</c>), run by Windows PowerShell: every
/// stream of a script, its named options handed on as written, goes into the file as UTF-8 without a byte order mark,
/// redacted, with "exit N" as its last line; the console gets one line and the script ends with the command's exit code.
/// A program's error output and its exit code are kept the same way.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class ToFileScriptTests
{
    private static ProcessResult Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "to-file.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "to-file.ps1 did not end");
        return result;
    }

    [Fact]
    public void A_scripts_streams_and_options_reach_the_file_as_utf8_with_its_exit_code_last()
    {
        using var temp = new TempFolder("to-file-script");
        var script = temp.File("inner.ps1", "param([string]$Subject = '', [switch]$All)\nWrite-Output \"Subject=[$Subject] All=[$All]\"\nWrite-Error 'an error line'\nWrite-Host 'a host line'\nWrite-Output $env:USERPROFILE\nexit 3\n");
        var output = Path.Combine(temp.Path, "out", "run.txt");

        var result = Run(output, script, "-Subject", "a b", "-All");

        Assert.Equal(3, result.ExitCode);
        Assert.Contains(": 5 lines, the last one exit 3.", result.Printed, StringComparison.Ordinal);
        var bytes = File.ReadAllBytes(output);
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.NotEqual(0xFF, bytes[0]);
        var lines = System.Text.Encoding.UTF8.GetString(bytes).ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.Equal(["Subject=[a b] All=[True]", "an error line", "a host line", "%USERPROFILE%", "exit 3"], lines);
    }

    [Fact]
    public void A_programs_error_output_and_exit_code_are_kept_and_a_call_without_a_command_is_refused()
    {
        using var temp = new TempFolder("to-file-script");
        var output = Path.Combine(temp.Path, "git.txt");

        var result = Run(output, "git", "-C", temp.Path, "rev-parse", "--verify", "no-such-thing");

        Assert.NotEqual(0, result.ExitCode);
        var lines = File.ReadAllText(output).ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.Equal($"exit {result.ExitCode}", lines[^1]);
        Assert.True(lines.Length >= 2, string.Join("\n", lines));

        Assert.Equal(2, Run(output).ExitCode);
    }

    /// <summary>
    /// What a command prints reaches the file without a GitHub token or a private key (the phase's reading of
    /// 2026-12-22: "redacted" said, and a token passed). Each made-up secret is built here from parts, so that no file
    /// of the repository holds a string the privacy scan would take for a real one.
    /// </summary>
    [Fact]
    public void A_token_and_a_private_key_never_reach_the_file()
    {
        using var temp = new TempFolder("to-file-script");
        var classic = "gh" + "p_" + new string('A', 36);
        var oauth = "gh" + "o_" + new string('b', 36);
        var fine = "github" + "_pat_" + new string('C', 22) + "_" + new string('d', 59);
        var installation = "gh" + "s_" + new string('E', 36);
        var user = "gh" + "u_" + new string('f', 36);
        var refresh = "gh" + "r_" + new string('G', 36);
        var begin = "-----BEGIN " + "OPENSSH PRIVATE KEY-----";
        var end = "-----END " + "OPENSSH PRIVATE KEY-----";
        var body = new string('Q', 40);
        var lines = new[]
        {
            "classic " + classic + " here",
            "oauth=" + oauth,
            "fine " + fine,
            "app " + installation + " " + user + " " + refresh,
            begin,
            body,
            body,
            end,
            "after the key",
            "one line " + "-----BEGIN " + "RSA PRIVATE KEY-----" + body + "-----END " + "RSA PRIVATE KEY-----" + " then text",
        };
        var printed = temp.File("printed.txt", string.Join("\n", lines) + "\n");
        var script = temp.File("inner.ps1", "Get-Content -LiteralPath '" + printed + "'\n");
        var output = Path.Combine(temp.Path, "run.txt");

        Assert.Equal(0, Run(output, script).ExitCode);

        var kept = File.ReadAllText(output).ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.Equal(
            ["classic <token> here", "oauth=<token>", "fine <token>", "app <token> <token> <token>", "<private key>", "<private key>", "<private key>", "<private key>", "after the key", "one line <private key> then text", "exit 0"],
            kept);
        foreach (var secret in new[] { classic, oauth, fine, installation, user, refresh, body })
        {
            Assert.DoesNotContain(secret, string.Join("\n", kept), StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The token's and the key's patterns of tools/redact.ps1 are those of PrivacyTests, as written there, and
    /// PrivacyTests holds its own to tools/personal-data-patterns.json, the list tools/privacy-scan.ps1 reads: the
    /// redaction and the scan never come to disagree.
    /// </summary>
    [Fact]
    public void The_redaction_takes_the_privacy_scans_patterns_as_written()
    {
        var root = SourceTexts.RepositoryRoot();
        var tests = File.ReadAllLines(Path.Combine(root, "tests", "AxKit.Tests", "PrivacyTests.cs"));
        var redact = File.ReadAllText(Path.Combine(root, "tools", "redact.ps1"));
        foreach (var method in new[] { "GitHubToken", "PrivateKey" })
        {
            var at = Array.FindIndex(tests, line => line.Contains("Regex " + method + "()", StringComparison.Ordinal));
            Assert.True(at > 0, method);
            var match = System.Text.RegularExpressions.Regex.Match(tests[at - 1], "\\[GeneratedRegex\\(@\"((?:[^\"]|\"\")*)\"");
            Assert.True(match.Success, method);
            Assert.Contains("'" + match.Groups[1].Value.Replace("\"\"", "\"", StringComparison.Ordinal) + "'", redact, StringComparison.Ordinal);
        }
    }
}

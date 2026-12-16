using System.Collections;
using System.Diagnostics;
using AxKit.Core;
using AxKit.Core.Ai;

namespace AxKit.Tests;

/// <summary>
/// The environment of every Claude Code axKit starts (axChatCloud FR-1.3, ai-help.md AH-2.7, mcp.md MC-6.8): one rule
/// in <see cref="ClaudeCodeProgram"/>, and a check of the sources' text, file by file, that a file which starts
/// Claude Code names the rule. Changes this process's environment, so it runs in that collection.
/// </summary>
[Collection(nameof(ProcessEnvironment))]
[Trait("Holds", "access-layer")]
public sealed class ClaudeCodeStartTests
{
    [Fact]
    public void The_rule_drops_every_CLAUDE_variable_but_the_config_folder_whatever_the_case_of_its_name()
    {
        var current = new Hashtable
        {
            ["Path"] = @"C:\Windows",
            ["ANTHROPIC_MODEL"] = "a model",
            ["CLAUDECODE"] = "1",
            ["CLAUDE_CODE_ENTRYPOINT"] = "cli",
            ["claude_code_sse_port"] = "1234",
            ["Claude_Config_Dir"] = @"D:\claude-config",
            ["EMPTY"] = null,
        };

        var environment = ClaudeCodeProgram.ChildEnvironment(current);

        Assert.Equal(["ANTHROPIC_MODEL", "Claude_Config_Dir", "EMPTY", "Path"], environment.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(@"D:\claude-config", environment[ClaudeCodeProgram.ConfigDirVariable]);
        Assert.Equal(@"C:\Windows", environment["PATH"]);
        Assert.Equal(string.Empty, environment["EMPTY"]);
    }

    [Fact]
    public void A_start_gets_this_process_environment_without_its_CLAUDE_variables()
    {
        // Names of this test's own, so that no other test of the run meets them.
        var outer = "CLAUDE_AXKIT_TEST_" + Guid.NewGuid().ToString("N");
        var plain = "AXKIT_TEST_" + Guid.NewGuid().ToString("N");
        try
        {
            Environment.SetEnvironmentVariable(outer, "of an outer session");
            Environment.SetEnvironmentVariable(plain, "kept");

            var start = new ProcessStartInfo(@"C:\bin\claude.exe");
            start.Environment["LEFT_FROM_BEFORE"] = "gone";
            ClaudeCodeProgram.SetEnvironment(start);
            Assert.False(start.Environment.ContainsKey(outer));
            Assert.False(start.Environment.ContainsKey("LEFT_FROM_BEFORE"));
            Assert.Equal("kept", start.Environment[plain]);

            // AI help's question (AH-2.7) is started with it.
            var line = AiRequest.Line(@"C:\bin\claude.exe", @"C:\work\claude", [@"C:\work\claude"], null, null, @"C:\x\claude-no-hooks.json");
            var question = AiRequest.StartInfo(line, @"C:\work\claude");
            Assert.False(question.Environment.ContainsKey(outer));
            Assert.Equal("kept", question.Environment[plain]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(outer, null);
            Environment.SetEnvironmentVariable(plain, null);
        }
    }

    /// <summary>
    /// The comment every start of Claude Code carries (root rule 8, B-17), with its colon: the comment of the one
    /// place that runs every program (<c>ProcessRun</c>) and of the stand-in's server of questions go on after the name.
    /// </summary>
    private const string Marker = "Outside call, program, Claude Code:";

    /// <summary>What makes a command line for Claude Code.</summary>
    private static readonly string[] Lines = ["ClaudeCodeProgram.LineFor(", "ClaudeLauncher.BuildCommandLine(", "AiRequest.Line("];

    /// <summary>What gives a start the environment of the rule: the rule itself, or axChatCloud's, which is built on it.</summary>
    private static readonly string[] Givers = ["ClaudeCodeProgram.SetEnvironment(", "ClaudeCodeProgram.ChildEnvironment(", "ClaudeLauncher.BuildEnvironment("];

    /// <summary>The file that starts what it is handed, with the environment of its options; who calls <c>StreamHost.Start</c> is checked below.</summary>
    private static readonly string Handed = Path.Combine("src", "AxChatCloud.Core", "Streaming", "StreamHost.cs");

    [Fact]
    public void A_source_file_that_starts_Claude_Code_names_the_environment_rule()
    {
        var root = SourceTexts.RepositoryRoot();
        var starts = new List<string>();
        var offenders = new List<string>();
        // The apps and the developers' tools alike: the probe and the recorder start the real Claude Code too.
        var files = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "tools"), "*.cs", SearchOption.AllDirectories));
        foreach (var file in files)
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.Equals(Handed, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var all = File.ReadAllLines(file);
            // A comment may name a maker or a giver to say what is done elsewhere; a declaration is no call.
            var code = all.Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && !line.Contains(" static ", StringComparison.Ordinal)).ToList();
            var gives = code.Any(line => Givers.Any(giver => line.Contains(giver, StringComparison.Ordinal)));

            // A file that starts Claude Code: it carries the start's comment, or it makes the command line.
            if (all.Any(line => line.Contains(Marker, StringComparison.Ordinal)) || code.Any(line => Lines.Any(maker => line.Contains(maker, StringComparison.Ordinal))))
            {
                starts.Add(relative);
                if (!gives)
                {
                    offenders.Add(relative);
                }
            }

            // The stream's host is handed its environment: the caller must hand it axChatCloud's (Claude Code's questions
            // come on the stream itself, stream-mode.md SM-7.3, so no pipe is named in it).
            if (code.Any(line => line.Contains("StreamHost.Start(", StringComparison.Ordinal))
                && !code.Any(line => line.Contains("ClaudeLauncher.BuildEnvironment(", StringComparison.Ordinal)))
            {
                offenders.Add(relative + " (StreamHost.Start without ClaudeLauncher.BuildEnvironment(...))");
            }
        }

        // axChatCloud's launcher and its window, AI help's question, the registration of axKit Tools, the probe and the
        // recorder: the check reads them.
        Assert.True(starts.Count >= 6, "The check found only: " + string.Join(", ", starts));
        Assert.True(offenders.Count == 0, "These files start Claude Code and never give the start the environment of ClaudeCodeProgram.ChildEnvironment (ClaudeCodeProgram.SetEnvironment, or axChatCloud's ClaudeLauncher.BuildEnvironment): " + string.Join(", ", offenders));
    }
}

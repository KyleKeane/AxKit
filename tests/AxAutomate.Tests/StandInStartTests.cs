using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// No window script that is not live starts the real Claude Code (the second look at 07535342, Part 3; the item
/// "AxAutomate: a window script that starts the real Claude Code is marked live or uses the stand-in"): every start of
/// axClaude in a script whose <c># Needs:</c> line names none of <see cref="ScriptReader.LiveNeeds"/> gives the window
/// <c>--claude</c>, the stand-in (tools/AxAutomate/StandIn.cs) or a path where nothing is. Until 2026-12-01
/// tests/scripts/axGIT/02-other-windows.txt, a script any folder's run plays, started the real program on the user's
/// account. axHelp's window is not read here: it starts Claude Code only when its conversation is opened, which its
/// live scripts do.
/// </summary>
public sealed class StandInStartTests
{
    [Fact]
    public void No_script_that_is_not_live_starts_the_real_Claude_Code()
    {
        var root = SourceTexts.RepositoryRoot();
        var starts = 0;
        var real = new List<string>();
        foreach (var file in ScriptStarts.Files(root))
        {
            if (ScriptReader.IsLive(ScriptReader.NeedsOfFile(file)))
            {
                continue;
            }

            foreach (var start in ScriptStarts.Of(Path.GetRelativePath(root, file), File.ReadAllLines(file)).Where(StartsClaude))
            {
                starts++;
                if (!HasStandIn(start))
                {
                    real.Add(start.ToString());
                }
            }
        }

        Assert.True(starts > 0, "No script that is not live starts axClaude: the check reads nothing.");
        Assert.True(real.Count == 0, "These starts of axClaude in scripts that are not live would start the real Claude Code; give the window --claude {temp}\\claude.cmd, the stand-in, or mark the script live in its # Needs: line: " + string.Join(", ", real));
    }

    [Theory]
    // The line of axGIT's script 02 before the second look at 07535342: the real Claude Code.
    [InlineData("start claude {temp}\\repo --source screen -- --model haiku --effort low", false)]
    [InlineData("start claude {temp}\\repo --claude {temp}\\claude.cmd --source screen -- --model haiku", true)]
    [InlineData("iffound  launch claude {temp}\\a --source stream", false)]
    // A --claude after the bare -- is Claude Code's argument, not the window's.
    [InlineData("start claude {temp}\\a --source screen -- --claude x.cmd", false)]
    public void A_start_has_the_stand_in_only_by_the_windows_own_option(string line, bool standIn)
    {
        var start = ScriptStarts.Read(line)!;
        Assert.True(StartsClaude(start));
        Assert.Equal(standIn, HasStandIn(start));
    }

    private static bool StartsClaude(ScriptStarts.Start start) => start.App == "claude";

    private static bool HasStandIn(ScriptStarts.Start start) => ScriptStarts.Option(start, "--claude") is { Length: > 0 };
}

using AxWorkflow.Core;

namespace AxWorkflow.Tests;

/// <summary>
/// The rule of which scripts' windows the workflow graph may be crawled from, and the cleaning of a window's words
/// before the graph's file holds them (<see cref="CrawlRule"/>, docs/axKit/workflow-graph.md WG-2.1).
/// </summary>
public sealed class CrawlRuleTests
{
    /// <summary>A profile folder, built from parts so that the repository's privacy test does not take it for a real one.</summary>
    private static readonly string Profile = "C:\\" + "Users\\Someone";

    [Fact]
    public void The_runs_folder_and_the_profile_are_written_as_placeholders_in_every_spelling()
    {
        var temp = Profile + "\\AppData\\Local\\Temp\\axrun-7f3a";
        var forward = temp.Replace('\\', '/');
        var doubled = temp.Replace("\\", "\\\\");

        Assert.Equal("  → {temp}\\find.md (Text):", CrawlRule.Clean("  → " + temp + "\\find.md (Text):", temp, Profile));
        Assert.Equal("  · {temp}/find.md", CrawlRule.Clean("  · " + forward + "/find.md", temp, Profile));
        Assert.Equal("  {\"path\":\"{temp}\\\\find.md\"}", CrawlRule.Clean("  {\"path\":\"" + doubled + "\\\\find.md\"}", temp, Profile));
        Assert.Equal("  Opened {temp}\\FIND.MD", CrawlRule.Clean("  Opened " + temp.ToUpperInvariant() + "\\FIND.MD", temp, Profile));

        // The profile after the run's folder, which lies under it; also given with forward slashes or a closing separator.
        Assert.Equal("  {home}\\Documents and {temp}", CrawlRule.Clean("  " + Profile + "\\Documents and " + temp, temp, Profile));
        Assert.Equal("  {home}/Documents", CrawlRule.Clean("  " + Profile.Replace('\\', '/') + "/Documents", temp + "\\", Profile.Replace('\\', '/') + "/"));
        Assert.Equal("  {home}\\\\Desktop", CrawlRule.Clean("  " + Profile.ToLowerInvariant().Replace("\\", "\\\\") + "\\\\Desktop", temp, Profile));

        // Then the redaction, the second guard: another account's path, an e-mail address.
        var other = "D:\\" + "Users\\Other\\notes.md";
        Assert.Equal("  D:\\Users\\<user>\\notes.md for <email>", CrawlRule.Clean("  " + other + " for someone" + "@example.com", temp, Profile));

        // An empty folder replaces nothing.
        Assert.Equal("keys enter", CrawlRule.Clean("keys enter", "", ""));
    }

    [Fact]
    public void A_script_of_a_window_that_reads_the_computer_or_with_a_needs_line_is_never_crawled()
    {
        Assert.True(CrawlRule.MayCrawl("tests/scripts/axDown/04-x.txt", ""));
        Assert.True(CrawlRule.MayCrawl("tests\\scripts\\axFile\\01-x.txt", "  "));

        // Each folder whose window reads the computer or the user's session, in any case and either separator.
        foreach (var folder in new[] { "axClipboard", "axOpen", "axProcess", "axTerminal", "axMedia", "axterminal", "AXCLIPBOARD" })
        {
            Assert.False(CrawlRule.MayCrawl($"tests/scripts/{folder}/01-x.txt", ""), folder);
            Assert.False(CrawlRule.MayCrawl($"tests\\scripts\\{folder}\\01-x.txt", ""), folder);
        }

        // A needs line: a model's words, a program's output.
        Assert.False(CrawlRule.MayCrawl("tests/scripts/axDown/04-x.txt", "Claude Code installed and signed in."));

        // The NVDA tier's scripts, and a script played from outside tests/scripts.
        Assert.False(CrawlRule.MayCrawl("tests/nvda-scripts/axDown-notices.txt", ""));
        Assert.False(CrawlRule.MayCrawl("scratch/04-x.txt", ""));

        // A folder whose name only begins like one of them may.
        Assert.True(CrawlRule.MayCrawl("tests/scripts/axClipboardless/01-x.txt", ""));
    }
}

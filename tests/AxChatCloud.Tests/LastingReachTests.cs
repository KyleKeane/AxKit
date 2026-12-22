using System.Text;
using System.Text.Json;
using AxChatCloud.Core.Streaming;
using AxKit.Core;

namespace AxChatCloud.Tests;

/// <summary>
/// How far Claude Code's own lasting yes reaches, said in one plain sentence of the explanation (docs/axChatCloud/stream-mode.md
/// SM-7.4; the maintainer's answer of 2026-12-22): the sentence of each kind of suggestion, from the questions the
/// recordings of the real stream hold (tests/fixtures/streams, suggest-rule, suggest-mode and suggest-folder) and from
/// what the probe measured where no recording holds it; a kind or a rule not known here says so. Each sentence is
/// compared with the table's own words (<see cref="LastingReach"/>), never typed again.
/// </summary>
public sealed class LastingReachTests
{
    /// <summary>The question a recording's Claude Code asked, with what it suggested, as the stream brings it.</summary>
    private static StreamAsking Recorded(string fixture)
    {
        foreach (var record in File.ReadLines(Path.Combine(StreamReplay.FixturesFolder(), fixture + ".jsonl")))
        {
            using var document = JsonDocument.Parse(record);
            var root = document.RootElement;
            if (root.GetProperty("k").GetString() == "ask")
            {
                return Asking(root.GetProperty("tool").GetString()!, root.GetProperty("input").GetRawText(), root.GetProperty("suggestions").GetRawText());
            }
        }

        throw new InvalidOperationException($"The recording {fixture} holds no question.");
    }

    /// <summary>A tool call's question with what Claude Code suggests (<paramref name="suggestions"/>, a JSON list).</summary>
    private static StreamAsking Asking(string tool, string input, string suggestions) =>
        new(ClaudeCodeStream.ReadAsk(Encoding.UTF8.GetBytes("{\"tool_name\":" + JsonSerializer.Serialize(tool) + ",\"input\":" + input
            + ",\"tool_use_id\":\"call-1\",\"permission_suggestions\":" + suggestions + "}"))!);

    /// <summary>One suggestion of rules that allow, kept in <paramref name="place"/> (Claude Code's word for it).</summary>
    private static string Rules(string rules, string place = "session") =>
        "[{\"type\":\"addRules\",\"rules\":[" + rules + "],\"behavior\":\"allow\",\"destination\":\"" + place + "\"}]";

    [Fact]
    public void One_exact_command_is_said_as_that_command_alone()
    {
        // suggest-rule: Claude Code 2.1.334 suggested the PowerShell command git init, in the folder's local settings.
        var asking = Recorded("suggest-rule");
        Assert.True(asking.OffersLasting);
        Assert.Equal(
            LastingReach.Start + LastingReach.ExactStart + "PowerShell" + LastingReach.CommandWord + "git init" + LastingReach.Where(SuggestionPlace.LocalSettings) + LastingReach.Known,
            LastingReach.Sentence(asking.Ask.Suggestions));
    }

    [Fact]
    public void Accept_edits_is_said_with_the_file_commands_of_the_mode_and_a_hedged_end()
    {
        // Claude Code's own description of the mode also runs common file commands; nothing of axKit measured how far,
        // so the sentence names them and ends as a reach axKit cannot tell, never "anything else is asked as before".
        var asking = Recorded("suggest-mode");
        Assert.Equal(LastingReach.Start + LastingReach.Edits + LastingReach.Where(SuggestionPlace.Session) + LastingReach.NotKnownEnd, LastingReach.Sentence(asking.Ask.Suggestions));
        Assert.DoesNotContain(LastingReach.Known, LastingReach.Sentence(asking.Ask.Suggestions), StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_is_said_as_work_in_that_folder_beside_the_mode_in_their_order()
    {
        var asking = Recorded("suggest-folder");
        Assert.Equal(
            LastingReach.Start + LastingReach.Edits + LastingReach.Where(SuggestionPlace.Session) + LastingReach.Between
                + LastingReach.Folders + @"C:\work-other" + LastingReach.FoldersEnd + LastingReach.Where(SuggestionPlace.Session) + LastingReach.NotKnownEnd,
            LastingReach.Sentence(asking.Ask.Suggestions));
    }

    [Fact]
    public void Every_command_with_a_start_every_use_and_one_site_are_said_as_they_reach()
    {
        // The probe's case control-suggested-shell (2026-12-16): a Bash command's start, in the folder's local settings.
        var start = Asking("Bash", "{\"command\":\"git init\"}", Rules("{\"toolName\":\"Bash\",\"ruleContent\":\"git init:*\"}", "localSettings"));
        Assert.Equal(
            LastingReach.Start + LastingReach.PrefixStart + "Bash" + LastingReach.StartsWith + "git init" + LastingReach.Where(SuggestionPlace.LocalSettings) + LastingReach.Known,
            LastingReach.Sentence(start.Ask.Suggestions));

        var every = Asking("Bash", "{\"command\":\"x\"}", Rules("{\"toolName\":\"Bash\"}"));
        Assert.Equal(LastingReach.Start + LastingReach.EveryUse + "Bash" + LastingReach.Where(SuggestionPlace.Session) + LastingReach.Known, LastingReach.Sentence(every.Ask.Suggestions));

        // A web fetch's rule for its domain (measured 2026-12-16, stream-mode.md SM-7.4), kept for every folder.
        var site = Asking("WebFetch", "{\"url\":\"https://example.com/a\"}", Rules("{\"toolName\":\"WebFetch\",\"ruleContent\":\"domain:example.com\"}", "userSettings"));
        Assert.Equal(
            LastingReach.Start + LastingReach.EveryUse + "WebFetch" + LastingReach.OnSite + "example.com" + LastingReach.Where(SuggestionPlace.UserSettings) + LastingReach.Known,
            LastingReach.Sentence(site.Ask.Suggestions));

        // Two rules of one suggestion, in the project's settings.
        var two = Asking("Bash", "{\"command\":\"x\"}", Rules("{\"toolName\":\"Bash\",\"ruleContent\":\"npm test\"},{\"toolName\":\"Bash\",\"ruleContent\":\"npm run:*\"}", "projectSettings"));
        Assert.Equal(
            LastingReach.Start + LastingReach.ExactStart + "Bash" + LastingReach.CommandWord + "npm test" + LastingReach.And + LastingReach.PrefixStart + "Bash" + LastingReach.StartsWith + "npm run"
                + LastingReach.Where(SuggestionPlace.ProjectSettings) + LastingReach.Known,
            LastingReach.Sentence(two.Ask.Suggestions));
    }

    [Fact]
    public void A_mode_other_than_accept_edits_covers_nothing_beyond_the_call()
    {
        var plan = Asking("Write", "{\"file_path\":\"a.txt\",\"content\":\"x\"}", """[{"type":"setMode","mode":"plan","destination":"session"}]""");
        Assert.True(plan.OffersLasting);
        Assert.Equal(LastingReach.Start + LastingReach.ModeAlone + ClaudeCodeStream.ModeWords("plan") + LastingReach.Where(SuggestionPlace.Session) + LastingReach.Known, LastingReach.Sentence(plan.Ask.Suggestions));
    }

    [Theory]
    // A wildcard inside a command, a file pattern and a content of a tool no rule shape is known for: never a guess.
    [InlineData("Bash", "git * main")]
    [InlineData("Read", "./src/**")]
    [InlineData("Edit", "domain:")]
    [InlineData("Edit", "domain:x")]
    [InlineData("Bash", ":*")]
    public void A_rule_whose_reach_is_not_known_says_so_and_that_Claude_may_ask_again(string tool, string content)
    {
        var asking = Asking(tool, "{}", Rules("{\"toolName\":" + JsonSerializer.Serialize(tool) + ",\"ruleContent\":" + JsonSerializer.Serialize(content) + "}"));
        Assert.True(asking.OffersLasting);
        Assert.Equal(
            LastingReach.Start + LastingReach.RuleNotKnown + DisplayText.VisibleCommand(ClaudeCodeStream.RuleText(new AskRule(tool, content))) + LastingReach.Where(SuggestionPlace.Session) + LastingReach.NotKnownEnd,
            LastingReach.Sentence(asking.Ask.Suggestions));
    }

    [Fact]
    public void A_kind_the_table_does_not_know_says_so()
    {
        var unknown = new AskSuggestion(SuggestionKind.Unknown, SuggestionPlace.Session, string.Empty, [], [], "removeRules");
        Assert.Equal((LastingReach.KindNotKnown + LastingReach.Where(SuggestionPlace.Session), false), LastingReach.Part(unknown));
        var edits = new AskSuggestion(SuggestionKind.SetMode, SuggestionPlace.Session, ClaudeCodeStream.AcceptEditsMode, [], [], "setMode");
        Assert.Equal(
            LastingReach.Start + LastingReach.Edits + LastingReach.Where(SuggestionPlace.Session) + LastingReach.Between + LastingReach.KindNotKnown + LastingReach.Where(SuggestionPlace.Session) + LastingReach.NotKnownEnd,
            LastingReach.Sentence([edits, unknown]));
    }

    [Fact]
    public void A_hidden_character_in_a_command_is_written_out()
    {
        var command = "git init\u200B";
        var asking = Asking("Bash", "{}", Rules("{\"toolName\":\"Bash\",\"ruleContent\":" + JsonSerializer.Serialize(command) + "}"));
        var sentence = LastingReach.Sentence(asking.Ask.Suggestions);
        Assert.Contains(LastingReach.CommandWord + DisplayText.VisibleCommand(command) + LastingReach.Where(SuggestionPlace.Session), sentence, StringComparison.Ordinal);
        Assert.DoesNotContain("\u200B", sentence, StringComparison.Ordinal);
    }

    [Fact]
    public void The_explanation_says_the_reach_after_the_caution_and_the_rules_and_before_what_the_call_holds()
    {
        var asking = Recorded("suggest-rule");
        var text = asking.ExplainText;
        var sentence = LastingReach.Sentence(asking.Ask.Suggestions);
        Assert.StartsWith(AiCaution.ToolCall(StreamAsking.Who), text, StringComparison.Ordinal);
        var rules = text.IndexOf("\n- ", StringComparison.Ordinal);
        var reach = text.IndexOf("\n" + sentence + "\n", StringComparison.Ordinal);
        var holds = text.IndexOf("\nWhat the call holds:\n", StringComparison.Ordinal);
        Assert.True(rules > 0 && reach > rules && holds > reach, text);
        Assert.Single(text.Split('\n'), line => line.StartsWith(LastingReach.Start, StringComparison.Ordinal));
    }

    [Fact]
    public void No_reach_is_said_where_Claude_Code_offers_no_lasting_yes()
    {
        // The window's yes for the session says its own reach (SessionExplained); a plan has no fourth answer of the kind.
        var none = new StreamAsking(ClaudeCodeStream.ReadAsk(Encoding.UTF8.GetBytes("{\"tool_name\":\"Bash\",\"input\":{\"command\":\"x\"},\"tool_use_id\":\"call-1\"}"))!);
        Assert.False(none.OffersLasting);
        Assert.DoesNotContain(LastingReach.Start, none.ExplainText, StringComparison.Ordinal);

        // A hook's question offers none, whatever Claude Code suggested beside it: the suggestion, then who asks.
        var hook = Asking("Bash", "{\"command\":\"x\"}", Rules("{\"toolName\":\"Bash\"}") + ",\"decision_reason_type\":\"hook\",\"decision_reason\":\"why\"");
        Assert.False(hook.OffersLasting);
        Assert.DoesNotContain(LastingReach.Start, hook.ExplainText, StringComparison.Ordinal);
    }
}

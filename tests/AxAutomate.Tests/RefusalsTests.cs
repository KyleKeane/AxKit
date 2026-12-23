using AxAutomate.Core;
using AxKit.TestShared;

namespace AxAutomate.Tests;

/// <summary>
/// A refusal in a window script cannot pass by never matching (<see cref="Refusals"/>; docs/axKit/automation.md, "A
/// refused text the program can say"): every refused text of <c>tests/scripts</c> and <c>tests/nvda-scripts</c> is a
/// text the program can produce, its pieces found in the code's strings, the stand-ins', the recordings or the
/// script's own lines; what the rule cannot judge is listed here apart, never counted as passed.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class RefusalsTests
{
    [Fact]
    public void The_strings_of_the_code_are_read_with_their_escapes_and_an_interpolated_one_by_its_fixed_parts()
    {
        var source = """""
            // "a comment"
            /* "a block comment" */
            var a = "plain \"quoted\"\n";
            var b = @"verbatim ""quoted"" \n";
            var c = $"Line {line} of {count:N0}, {(x ? "yes" : "no")} left";
            var d = '"';
            var e = $@"{{braces}} and {name}";
            var f = '\'';
            var g = @"""";
            var h = "after";
            """"";
        var strings = Refusals.CodeStrings(source);
        Assert.Equal(["plain \"quoted\"\n", "verbatim \"quoted\" \\n", "Line ", " of ", ", ", "yes", "no", " left", "{braces} and ", "\"", "after"], strings.Select(found => found.Text));

        // The holes beside each fixed part: "Line " has one after it, " of " on both sides, " left" before it.
        Assert.Equal(new CodeString("Line ", false, true), strings[2]);
        Assert.Equal(new CodeString(" of ", true, true), strings[3]);
        Assert.Equal(new CodeString(" left", true, false), strings[7]);
        Assert.Equal(new CodeString("after", false, false), strings[^1]);
    }

    [Fact]
    public void A_raw_string_is_read_whole_and_a_raw_interpolated_one_by_its_parts()
    {
        var source = "var a = \"\"\"\n    raw \"quoted\" text\n    \"\"\";\nvar b = $$\"\"\"{\"json\": {{value}}}\"\"\";\nvar c = \"\";\nvar d = \"end\";";
        Assert.Equal(["\n    raw \"quoted\" text\n    ", "{\"json\": ", "}", "end"], Refusals.CodeStrings(source).Select(found => found.Text));
    }

    [Fact]
    public void A_refused_text_is_cut_at_the_joints_and_its_pieces_of_words_kept()
    {
        Assert.Equal(["Done", "claude", "Lighthouses"], Refusals.Pieces("Done. claude: Lighthouses"));
        Assert.Equal(["Line", "of"], Refusals.Pieces("Line 5 of 32"));
        Assert.Equal(["Settings"], Refusals.Pieces("\"notice\":\"Settings\""));
        Assert.Equal(["Word wrap"], Refusals.Pieces("\"label\": \"Word wrap\""));
        Assert.Equal(["Copied", "The quick"], Refusals.Pieces("Copied: The quick."));
        Assert.Equal(["ops"], Refusals.Pieces("\\\\ops\\\\\""));
        Assert.Equal(["Due date", "Options", "Sort by"], Refusals.Pieces("Due date, Options, Sort by"));

        // A sound's name is cut at its spaces: a window's opening sound is named by its kind, type and app.
        Assert.Equal(["WindowOpened Conversation axCalc"], Refusals.Pieces("WindowOpened Conversation axCalc"));
        Assert.Equal(["WindowOpened", "Conversation", "axCalc"], Refusals.Pieces("WindowOpened Conversation axCalc", sound: true));

        // No piece of words: a number, a mark, one typed character, a member's name with a number.
        Assert.Empty(Refusals.Pieces("9:00"));
        Assert.Empty(Refusals.Pieces("→"));
        Assert.Empty(Refusals.Pieces("o"));
        Assert.Empty(Refusals.Pieces("\"room\":-1}"));
    }

    [Fact]
    public void A_scripts_refusals_are_read_as_the_engine_plays_them()
    {
        string[] lines =
        [
            "# refuse said a comment",
            "start down",
            "refuse said ♪ Edge",
            "  iffound refuse text Not \\u0022here\\u0022",
            "refuse state {temp}\\notes.md*",
            "expect said Saved",
        ];
        var refused = Refusals.Of(lines);
        Assert.Equal([new Refused(3, "said", "♪ Edge"), new Refused(4, "text", "Not \"here\""), new Refused(5, "state", "\n\\notes.md*")], refused);
        Assert.Equal("Edge", Refusals.Words(refused[0]));
        Assert.Equal("Not \"here\"", Refusals.Words(refused[1]));

        // The script's own place: neither its comments nor its refusals.
        Assert.Equal("start down\nexpect said saved\n", Refusals.ScriptPlace(lines));
    }

    [Fact]
    public void A_refusal_is_judged_by_its_pieces_in_the_places()
    {
        var program = new ProgramPlaces("history cleared\nnot found\nclear the conversation\naxautomate\n", [new CodeString("ran", true, true), new CodeString("written again for", false, true)]);
        var script = "type kiwi\n";
        Assert.True(Refusals.Judge(new Refused(1, "said", "History cleared"), program, script).Found);
        Assert.True(Refusals.Judge(new Refused(1, "text", "Not found: kiwi"), program, script).Found);

        // Across the holes of an interpolated string, the text in each hole found by the same rule.
        Assert.True(Refusals.Judge(new Refused(1, "said", "axAutomate ran Clear the conversation"), program, script).Found);
        Assert.True(Refusals.Judge(new Refused(1, "said", "ran Clear the conversation"), program, script).Found);
        Assert.True(Refusals.Judge(new Refused(1, "said", "Written again for kiwi"), program, script).Found);
        Assert.False(Refusals.Judge(new Refused(1, "said", "axAutomate ran Clear the conversaton"), program, script).Found);
        Assert.False(Refusals.Judge(new Refused(1, "said", "kiwi Written again for kiwi"), program, script).Found);
        Assert.False(Refusals.Judge(new Refused(1, "said", "axAutomate rang Clear the conversation"), program, script).Found);

        var misspelt = Refusals.Judge(new Refused(1, "said", "History clered"), program, script);
        Assert.True(misspelt.Judged);
        Assert.False(misspelt.Found);
        Assert.Equal(["History clered"], misspelt.Missing);

        var number = Refusals.Judge(new Refused(1, "said", "! 4"), program, script);
        Assert.False(number.Judged);
        Assert.False(number.Found);
    }

    [Fact]
    public void A_refusal_found_only_across_the_holes_of_a_string_is_weaker()
    {
        var program = new ProgramPlaces("history cleared\nclear the conversation\naxautomate\n", [new CodeString("asks to use", true, true), new CodeString("ran", true, true)]);

        // A dead sentence that fits a live template: every piece only across holes, no piece of two words whole.
        var dead = Refusals.Judge(new Refused(1, "state", "asks to use axAutomate"), program, string.Empty);
        Assert.True(dead.Found);
        Assert.True(dead.Weak);

        // Found whole, or with a piece of two words whole beside the template: not weaker.
        Assert.False(Refusals.Judge(new Refused(1, "said", "History cleared"), program, string.Empty).Weak);
        Assert.False(Refusals.Judge(new Refused(1, "said", "axAutomate ran Clear the conversation"), program, string.Empty).Weak);
        Assert.False(Refusals.Judge(new Refused(1, "said", "History clered"), program, string.Empty).Weak);
    }

    [Fact]
    public void A_streamed_reply_is_put_together_from_its_pieces()
    {
        var recording = "data: {\"choices\":[{\"delta\":{\"content\":\" celestial\"}}]}\ndata: {\"choices\":[{\"delta\":{\"content\":\" objects\\n\"}}]}\n{\"type\":\"text_delta\",\"text\":\"Done \\\"here\\\"\"}";
        Assert.Equal(" celestial objects\nDone \"here\"", Refusals.Streamed(recording));
    }

    /// <summary>
    /// The refusals the rule cannot judge, by script and text (never by line: a line put in above one would break
    /// this list with nothing about the refusal changed), each with its kind: they are looked at by a person, never
    /// counted as passed. The list follows the scripts both ways.
    /// </summary>
    private static readonly Dictionary<string, string> Apart = new(StringComparer.Ordinal)
    {
        ["tests/nvda-scripts/axChatCloud-stream-jump-keys-no-letter.txt: spoken i"] = "one typed character: NVDA must not say the letter of the jump key the script pressed",
        ["tests/nvda-scripts/axChatCloud-stream-jump-keys-no-letter.txt: spoken l"] = "one typed character: NVDA must not say the letter of the jump key the script pressed",
        ["tests/nvda-scripts/axChatCloud-stream-jump-keys-no-letter.txt: spoken o"] = "one typed character: NVDA must not say the letter of the jump key the script pressed",
        ["tests/scripts/axDown/19-new-line-and-the-view.txt: state \"room\":-1}"] = "a JSON member's number: the room below the caret as the state gives it",
        ["tests/scripts/axFile/19-a-path-key-always-answers.txt: said ! \\p"] = "one typed character: the run's own folder p, whose path must be said once and not a second time",
        ["tests/scripts/axMedia/01-queue.txt: said →"] = "a mark alone: no focus move at all",
        ["tests/scripts/axMedia/03-playing.txt: said 1:05"] = "a number: a time of the track",
        ["tests/scripts/axMedia/03-playing.txt: said 9:00"] = "a number: a time of the track",
        ["tests/scripts/mcp/08-run-opens-a-question.txt: said ! 4"] = "a number: axCalc's result",
    };

    /// <summary>
    /// Refusals whose text no place the rule reads holds and that are true all the same, by script and text, each with
    /// its reason: the last resort, a list that may only shrink.
    /// </summary>
    private static readonly Dictionary<string, string> Excepted = new(StringComparer.Ordinal)
    {
        ["tests/scripts/axTerminal/14-screen-view.txt: text File  Edit  View  Help"] = "the menu bar of Windows' own edit (System32\\edit.exe), an outside program the script runs on the computer: no recording holds its screen",
        ["tests/scripts/axTerminal/14-screen-view.txt: text > edit notes.txt"] = "PowerShell's prompt, an outside program's words, before the command the script typed: the row of the prompt must not come again",
    };

    /// <summary>
    /// Refusals found only across the holes of a string (<see cref="RefusalJudgement.Weak"/>), by script and text, each
    /// with what is known of it: a dead sentence can pass this way, so each is read against what the window shows now
    /// and mended (an expectation of what the window does show, in a check) or kept with its reason. A list that may
    /// only shrink.
    /// </summary>
    private static readonly Dictionary<string, string> Weaker = new(StringComparer.Ordinal)
    {
        ["tests/scripts/mcp/03-run-asks-first.txt: said axAutomate ran Open"] = "live and true: the same script expects the same sentence for another command (axAutomate ran New folder) before it, so the template is one the window says; after the No, Open must not run",
    };

    [Fact]
    public void Every_refused_text_of_the_scripts_is_one_the_program_can_say()
    {
        var root = SourceTexts.RepositoryRoot();
        var program = Refusals.ReadPlaces(root);
        var missing = new List<string>();
        var apart = new HashSet<string>(StringComparer.Ordinal);
        var excepted = new HashSet<string>(StringComparer.Ordinal);
        var weaker = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Scripts(root))
        {
            var name = Path.GetRelativePath(root, file).Replace('\\', '/');
            var lines = File.ReadAllLines(file);
            var script = Refusals.ScriptPlace(lines);
            foreach (var refused in Refusals.Of(lines))
            {
                var judged = Refusals.Judge(refused, program, script);
                var key = $"{name}: {refused.Verb} {refused.Text}";
                if (!judged.Judged)
                {
                    apart.Add(key);
                }
                else if (!judged.Found)
                {
                    if (Excepted.ContainsKey(key))
                    {
                        excepted.Add(key);
                    }
                    else
                    {
                        missing.Add($"{name}:{refused.Line}: refuse {refused.Verb} {refused.Text} (no place holds: {string.Join(" | ", judged.Missing)})");
                    }
                }
                else if (judged.Weak)
                {
                    weaker.Add(key);
                }
            }
        }

        var unlistedWeak = weaker.Where(key => !Weaker.ContainsKey(key)).Order(StringComparer.Ordinal).ToList();
        Assert.True(unlistedWeak.Count == 0, "A refused text found only across the holes of a string, with no text of two words found whole: a sentence the program no longer says can pass this way. Read what the window shows now and expect that in a check, or list it in RefusalsTests.Weaker with its reason:\n" + string.Join("\n", unlistedWeak));
        var goneWeak = Weaker.Keys.Where(key => !weaker.Contains(key)).ToList();
        Assert.True(goneWeak.Count == 0, "Listed as weaker and no longer one: take it off RefusalsTests.Weaker, which only shrinks:\n" + string.Join("\n", goneWeak));

        Assert.True(missing.Count == 0, "A refused text no place of the program holds, so the line could never fail: write the sentence as the source has it now, or take the refusal out where the program no longer says it at all (docs/axKit/automation.md, \"A refused text the program can say\"):\n" + string.Join("\n", missing));
        var unlisted = apart.Where(key => !Apart.ContainsKey(key)).Order(StringComparer.Ordinal).ToList();
        Assert.True(unlisted.Count == 0, "A refusal the rule cannot judge (no piece of words in it: a number, a mark, one typed character, a JSON member alone), not listed apart: list it in RefusalsTests.Apart with its kind, or write it so that the rule can judge it:\n" + string.Join("\n", unlisted));
        var goneApart = Apart.Keys.Where(key => !apart.Contains(key)).ToList();
        Assert.True(goneApart.Count == 0, "Listed apart and no longer a refusal the rule cannot judge: take it off the list:\n" + string.Join("\n", goneApart));
        var goneExcepted = Excepted.Keys.Where(key => !excepted.Contains(key)).ToList();
        Assert.True(goneExcepted.Count == 0, "Excepted and no longer a refusal that no place holds: take it off the list, which only shrinks:\n" + string.Join("\n", goneExcepted));
    }

    /// <summary>A fault planted in a refusal of the repository is caught by the places as they are read: a word misspelt, a sentence of another app's, a sound no window plays.</summary>
    [Fact]
    public void A_misspelt_refusal_fails_against_the_repositorys_places()
    {
        var program = Refusals.ReadPlaces(SourceTexts.RepositoryRoot());
        Assert.True(Refusals.Judge(new Refused(1, "said", "History cleared"), program, string.Empty).Found);
        Assert.False(Refusals.Judge(new Refused(1, "said", "History clered"), program, string.Empty).Found);
        Assert.True(Refusals.Judge(new Refused(1, "said", "♪ Edge"), program, string.Empty).Found);
        Assert.False(Refusals.Judge(new Refused(1, "said", "♪ Egde"), program, string.Empty).Found);
        Assert.True(Refusals.Judge(new Refused(1, "commands", "End process tree"), program, string.Empty).Found);
        Assert.False(Refusals.Judge(new Refused(1, "commands", "New GitHub list"), program, string.Empty).Found);
    }

    [Fact]
    public void Each_entry_of_the_lists_says_why()
    {
        Assert.All(Apart.Concat(Excepted).Concat(Weaker), entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value), entry.Key));
    }

    /// <summary>Every window script and NVDA script of the repository.</summary>
    private static IEnumerable<string> Scripts(string root) =>
        new[] { "scripts", "nvda-scripts" }
            .Select(folder => Path.Combine(root, "tests", folder))
            .SelectMany(folder => Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal);
}

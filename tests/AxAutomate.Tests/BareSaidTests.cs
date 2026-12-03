using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// A bare <c>expect said</c> never matches a part of a line read before the last input step (the item "AxAutomate: a bare
/// expect said never matches an earlier line already read", 2026-12-01; <see cref="Window.ReadEarlier"/>): axChatLocal's script
/// 03 waited with "expect said Stopped" for the window's announcement, and took the conversation's line "stopped" that
/// Alt+2 had read three steps before, while the reply still ran. Beside the rule, a check over every script.
/// </summary>
public sealed class BareSaidTests
{
    private static readonly Event ReadLine = new(100, "focus", "stopped", false);

    [Fact]
    public void A_line_read_before_the_step_is_taken_only_whole_and_as_written()
    {
        // The snag: a part of the line, and the line in another case.
        Assert.True(Window.ReadEarlier(ReadLine, before: true, "Stopped"));
        Assert.True(Window.ReadEarlier(new Event(100, "focus", "ai: The reply was stopped here", false), before: true, "stopped"));
        Assert.True(Window.ReadEarlier(new Event(100, "value", "Done in a moment", false), before: true, "Done"));

        // The whole line as written, a line read since the step, an announcement, and a marked expectation are found as before.
        Assert.False(Window.ReadEarlier(ReadLine, before: true, "stopped"));
        Assert.False(Window.ReadEarlier(ReadLine, before: false, "Stopped"));
        Assert.False(Window.ReadEarlier(new Event(100, "say", "Stopped", true), before: true, "Stopped"));
        Assert.False(Window.ReadEarlier(ReadLine, before: true, "→ stopped"));
        Assert.False(Window.ReadEarlier(ReadLine, before: true, "! Stopped"));
    }

    /// <summary>
    /// Every bare expectation whose words stand in another case in an earlier <c>expect text</c> or <c>expect focus</c>
    /// line of its script (the signature of the snag: the window's own word, and a line that holds it) is one looked at
    /// and listed here with its reason, since only the rule above keeps the line read from answering it.
    /// </summary>
    /// <remarks>
    /// Keyed by the script and the expectation's words, not by its line: a line put in above one of these (a wait, a
    /// comment) broke this test twice on 2026-12-02 with nothing about the expectation changed.
    /// </remarks>
    private static readonly Dictionary<string, string> Looked = new(StringComparer.Ordinal)
    {
        ["tests/scripts/axClaude/02-conversation.txt: Done"] = "the announcement Done after a turn; the transcript's done line read before is not taken for it",
        ["tests/scripts/axClaude/04-headings.txt: Done"] = "the announcement Done after a turn; the transcript's done line read before is not taken for it",
        ["tests/scripts/axClaude/18-offered-command.txt: Not run"] = "the announcement Not run after the answer; the answer's row \"No, do not run it\" read before is not taken for it",
        ["tests/scripts/axTerminal/13-handed-command.txt: Sent"] = "the announcement Sent after Enter; the field's name \"... not sent ...\" read before is not taken for it",
    };

    [Fact]
    public void Every_bare_expectation_that_a_line_read_earlier_could_answer_is_looked_at()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "tests", "scripts"), "*.txt", SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(root, file).Replace('\\', '/');
            var read = new List<string>();
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var text = lines[i].Trim();
                while (text.StartsWith("iffound ", StringComparison.Ordinal))
                {
                    text = text[8..].TrimStart();
                }

                if (Bare(text) is { } words
                    && read.Any(line => line.Contains(words, StringComparison.OrdinalIgnoreCase) && !line.Contains(words, StringComparison.Ordinal)))
                {
                    if (!found.Contains($"{name}: {words}"))
                    {
                        found.Add($"{name}: {words}");
                    }
                }

                if (text.StartsWith("expect text ", StringComparison.Ordinal) || text.StartsWith("expect focus ", StringComparison.Ordinal))
                {
                    read.Add(text[(text.IndexOf(' ', 7) + 1)..]);
                }
            }
        }

        var unlooked = found.Where(line => !Looked.ContainsKey(line)).ToList();
        Assert.True(unlooked.Count == 0, "A bare expect said whose words a line read earlier holds in another case: write the window's own words with their mark (\"! Stopped\" for an interrupting announcement), or look at it and list it here with why it waits for the announcement: " + string.Join(", ", unlooked));
        var gone = Looked.Keys.Where(line => !found.Contains(line)).ToList();
        Assert.True(gone.Count == 0, "Listed and no longer found: take it off the list: " + string.Join(", ", gone));
    }

    /// <summary>
    /// L5 of the second look at 3f36a19a: an input step marks every window of the run (<see cref="Run.StepBegins"/>), not
    /// only the one it is sent to, so that a window used again later never has a part of what it read before taken; and
    /// each window fetches what it recorded before it marks. A window cannot be made without its process, so the code is read.
    /// </summary>
    [Fact]
    public void An_input_step_marks_every_window_of_the_run()
    {
        var root = SourceTexts.RepositoryRoot();
        var run = File.ReadAllText(Path.Combine(root, "src", "AxAutomate.Core", "Run.cs"));
        Assert.Contains("StepBegins(_windows);", run, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(run, @"\.StepBegins\(\)"));
        Assert.Contains("window.StepBegins();", run, StringComparison.Ordinal);
        var window = File.ReadAllText(Path.Combine(root, "src", "AxAutomate.Core", "Window.cs"));
        var marks = window[window.IndexOf("public void StepBegins()", StringComparison.Ordinal)..];
        Assert.True(marks.IndexOf("Fetch();", StringComparison.Ordinal) < marks.IndexOf("_stepFrom = _all.Count;", StringComparison.Ordinal));
        Run.StepBegins([]);
    }

    /// <summary>The words of a bare <c>expect said</c> or <c>try said</c> (no mark), null for any other line.</summary>
    private static string? Bare(string text)
    {
        foreach (var start in new[] { "expect said ", "try said " })
        {
            if (text.StartsWith(start, StringComparison.Ordinal))
            {
                var words = text[start.Length..];
                var (_, wanted) = Window.Wanted(words);
                return wanted == words && !words.StartsWith('♪') ? words : null;
            }
        }

        return null;
    }
}

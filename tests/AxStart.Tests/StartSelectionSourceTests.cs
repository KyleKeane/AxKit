using System.Text;
using System.Text.RegularExpressions;

namespace AxStart.Tests;

/// <summary>
/// The search field's key with the selection of the program in front (docs/axStart/SPEC.md AS-4.5; security record
/// SR-104), read from the window's sources, since no test can press a system-wide key: the selection is taken through the
/// one take, <c>SelectionInFront.Of</c>, and no other way anywhere in axStart's window (no key sent, no clipboard, no
/// second reader); never in a test run, never while the window shows, never from a window of axStart's own process; a
/// press while the read runs is passed over; a read that ends after the window was shown, closed or ended shows nothing;
/// nothing matching says the sentence alone; and no log call names the text taken.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed class StartSelectionSourceTests
{
    private static string Folder => Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxStart");

    private static string Source() => File.ReadAllText(Path.Combine(Folder, "StartForm.cs")).ReplaceLineEndings("\n");

    /// <summary>Every source of axStart's window, by its name.</summary>
    private static List<(string Name, string Text)> Sources() =>
        Directory.EnumerateFiles(Folder, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(path => (Path.GetFileName(path), File.ReadAllText(path).ReplaceLineEndings("\n")))
            .ToList();

    /// <summary>The body of the member that starts with <paramref name="start"/>, to its closing brace at four spaces.</summary>
    private static string Member(string source, string start)
    {
        var at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, start);
        var body = source[at..];
        return body[..body.IndexOf("\n    }\n", StringComparison.Ordinal)];
    }

    [Fact]
    public void The_selection_is_taken_through_the_one_take_alone_and_sends_no_key()
    {
        var sources = Sources();
        Assert.Contains(sources, source => source.Name == "StartForm.cs");
        foreach (var (name, text) in sources)
        {
            foreach (var never in new[] { "FocusedText", "KeySender", "SendKeys", "SendCtrl", "Clipboard", "TakeInHand" })
            {
                Assert.False(text.Contains(never, StringComparison.Ordinal), $"{name} names {never}");
            }
        }

        Assert.Equal(1, sources.Sum(source => Regex.Matches(source.Text, @"SelectionInFront\.Of\(").Count));
        var take = Member(Source(), "private async Task ShowWithSelectionAsync(nint front)");
        Assert.Contains("SelectionInFront.Of(front)", take, StringComparison.Ordinal);

        // Any failure of the read is no selection, and the window still comes up.
        Assert.Contains("catch (Exception ex)", take, StringComparison.Ordinal);
        Assert.True(take.IndexOf("SelectionInFront.Of(front)", StringComparison.Ordinal) < take.IndexOf("catch (Exception ex)", StringComparison.Ordinal));
    }

    /// <summary>A read that ends after the window was shown meanwhile, or closed by Quit or an update, shows nothing and leaves the field as the user left it.</summary>
    [Fact]
    public void A_read_that_ends_after_the_window_showed_or_closed_shows_nothing()
    {
        var take = Member(Source(), "private async Task ShowWithSelectionAsync(nint front)");
        var after = take[take.IndexOf("finally", StringComparison.Ordinal)..];
        var stop = after.IndexOf("if (IsDisposed || Visible)", StringComparison.Ordinal);
        var shown = after.IndexOf("ShowTaken(selection);", StringComparison.Ordinal);
        Assert.True(stop > 0 && shown > stop);
        Assert.Equal("return;", after[stop..].Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && line != "{").ElementAt(1));
    }

    [Fact]
    public void Nothing_is_taken_in_a_test_run_while_the_window_shows_or_from_axStart_itself()
    {
        var source = Source();
        var key = Member(source, "protected override bool OnHotkey()");
        var passed = key.IndexOf("if (_taking)", StringComparison.Ordinal);
        var chosen = key.IndexOf("WindowToTakeFrom()", StringComparison.Ordinal);
        var read = key.IndexOf("Do(() => ShowWithSelectionAsync(front));", StringComparison.Ordinal);
        Assert.True(passed >= 0 && chosen > passed && read > chosen);

        var window = Member(source, "private nint WindowToTakeFrom()");
        Assert.Contains("if (Visible || AutomationEnvironment.Requested)", window, StringComparison.Ordinal);
        Assert.Contains("owner == (uint)Environment.ProcessId ? 0 : front", window, StringComparison.Ordinal);
    }

    /// <summary>AS-3.2, AS-4.5 (the maintainer's decision of 2026-12-21): the list's line of no match is the constant alone, never made from the field's text.</summary>
    [Fact]
    public void Nothing_matching_says_the_sentence_alone()
    {
        var fill = Member(Source(), "private void Fill(string? keep)");
        Assert.Contains("ProgramMatch.NoMatch,", fill, StringComparison.Ordinal);
        Assert.All(Sources(), source => Assert.DoesNotContain("NoMatch(", source.Text, StringComparison.Ordinal));

        // A taken selection is said as typed text is, by the same path: no setting is changed to steer the speech.
        Assert.Contains("ShowWindowInFront(words, said: null);", Member(Source(), "private void ShowTaken(string? selection)"), StringComparison.Ordinal);
        Assert.DoesNotContain("SayFirstMatch =", Source(), StringComparison.Ordinal);
    }

    [Fact]
    public void No_log_call_names_the_text_taken()
    {
        var calls = Sources().SelectMany(source => LogCalls(source.Text).Select(call => (source.Name, call))).ToList();
        Assert.NotEmpty(calls);
        foreach (var (name, call) in calls)
        {
            Assert.False(NamesText(call), $"{name}: {call}");
        }
    }

    /// <summary>The reading of a log call's arguments, held to planted calls: a name in code or in an interpolation's hole counts, a word inside a plain text does not.</summary>
    [Fact]
    public void The_reading_of_a_log_call_tells_code_from_text()
    {
        Assert.True(NamesText("Log.Info(\"Taken: \" + selection);"));
        Assert.True(NamesText("Log.Info($\"Taken {words.Length}\");"));
        Assert.True(NamesText("Log.Info(\"x\" + _wordsAtStart);"));
        Assert.True(NamesText("Log.Info(SearchField.Text);"));
        Assert.True(NamesText("Log.Info(string.Join(\", \", taken.Selection));"));
        Assert.False(NamesText("Log.Info(\"The selection could not be read: \" + ex.GetType().Name);"));
        Assert.False(NamesText("Log.Info($\"Read {programs.Count} programs, no words\");"));
        Assert.False(NamesText("Log.Info(\"a \\\" selection \\\" quoted\");"));
    }

    /// <summary>Every log call of <paramref name="source"/>, from <c>Log.</c> to the end of its statement.</summary>
    private static IEnumerable<string> LogCalls(string source)
    {
        foreach (Match match in Regex.Matches(source, @"\bLog\.\w+\("))
        {
            var end = source.IndexOf(';', match.Index);
            yield return source[match.Index..(end < 0 ? source.Length : end + 1)];
        }
    }

    /// <summary>Whether a log call names the text taken: selection, words or the field's text in its code, outside a string's text.</summary>
    private static bool NamesText(string call) =>
        Regex.IsMatch(CodeOf(call), @"(?i)\w*(selection|words)\w*|SearchField\.Text");

    /// <summary>The code of <paramref name="line"/>: every string's text taken out, the holes of an interpolated one kept.</summary>
    private static string CodeOf(string line)
    {
        var code = new StringBuilder();
        var i = 0;
        while (i < line.Length)
        {
            if (line[i] != '"')
            {
                code.Append(line[i]);
                i++;
                continue;
            }

            var prefix = i > 0 ? line[i - 1] : ' ';
            var before = i > 1 ? line[i - 2] : ' ';
            var interpolated = prefix == '$' || (prefix == '@' && before == '$');
            var verbatim = prefix == '@' || (prefix == '$' && before == '@');
            i++;
            while (i < line.Length && line[i] != '"')
            {
                if (line[i] == '\\' && !verbatim)
                {
                    i += 2;
                    continue;
                }

                if (interpolated && line[i] == '{')
                {
                    if (i + 1 < line.Length && line[i + 1] == '{')
                    {
                        i += 2;
                        continue;
                    }

                    var close = line.IndexOf('}', i);
                    close = close < 0 ? line.Length : close;
                    code.Append(' ').Append(line[(i + 1)..close]).Append(' ');
                    i = close + 1;
                    continue;
                }

                i++;
            }

            code.Append(' ');
            i++;
        }

        return code.ToString();
    }
}

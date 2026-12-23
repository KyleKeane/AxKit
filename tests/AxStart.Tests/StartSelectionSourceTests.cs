using System.Text;
using System.Text.RegularExpressions;

namespace AxStart.Tests;

/// <summary>
/// The search field's key with the selection of the program in front (docs/axStart/SPEC.md AS-4.5; security record
/// SR-104), read from the window's sources, since no test can press a system-wide key: the selection is taken through the
/// launch sequence's take, <c>LaunchSelection.TakeAsync</c> over <c>SelectionInFront.Of</c>, and no other way anywhere in
/// axStart's window (no key sent, no clipboard, no second reader); the window it is taken from is the sequence's
/// (<c>LaunchSelection.FrontToTakeFrom</c>, whose refusals, a test run, a shown window and axStart's own process, are
/// <c>LaunchSequenceSourceTests</c>'); a press while the read runs is passed over; a read that ends after the window was
/// shown, closed or ended shows nothing; nothing matching says the sentence alone; and no log call names the text taken.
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

        // The read is the launch sequence's alone, the hotkey window's one call (its failure is no selection there,
        // LaunchSequenceSourceTests): no take of axStart's own.
        Assert.Equal(0, sources.Sum(source => Regex.Matches(source.Text, @"SelectionInFront\.Of\(").Count));
        Assert.Equal(0, sources.Sum(source => Regex.Matches(source.Text, @"LaunchSelection\.").Count(match => !IsInComment(source.Text, match.Index))));
        Assert.Contains("protected override bool OnHotkey() => ShowWithSelection(ProgramMatch.SearchFrom);", Source(), StringComparison.Ordinal);
        Assert.Contains("selection = await LaunchSelection.TakeAsync(front);", Member(Hotkey(), "protected bool TakeSelectionThen(Action<string> taken)"), StringComparison.Ordinal);
    }

    /// <summary>A read that ends after the window was shown meanwhile, or closed by Quit or an update, shows nothing and leaves the field as the user left it.</summary>
    [Fact]
    public void A_read_that_ends_after_the_window_showed_or_closed_shows_nothing()
    {
        var take = Member(Hotkey(), "protected bool TakeSelectionThen(Action<string> taken)");
        var after = take[take.IndexOf("finally", StringComparison.Ordinal)..];
        var stop = after.IndexOf("if (!IsDisposed)", StringComparison.Ordinal);
        var given = after.IndexOf("taken(selection);", StringComparison.Ordinal);
        Assert.True(stop > 0 && given > stop);
        var show = Hotkey()[Hotkey().IndexOf("protected bool ShowWithSelection(", StringComparison.Ordinal)..];
        var visible = show.IndexOf("if (!Visible)", StringComparison.Ordinal);
        Assert.True(visible > 0 && show.IndexOf("ShowTaken(", visible, StringComparison.Ordinal) > visible);
    }

    [Fact]
    public void Nothing_is_taken_in_a_test_run_while_the_window_shows_or_from_axStart_itself()
    {
        var key = Member(Hotkey(), "protected bool TakeSelectionThen(Action<string> taken)");
        var passed = key.IndexOf("if (_taking)", StringComparison.Ordinal);
        // The window's own visibility handed to the sequence's choice of the window, which refuses a shown window.
        var chosen = key.IndexOf("LaunchSelection.FrontToTakeFrom(Visible)", StringComparison.Ordinal);
        var read = key.IndexOf("Do(async () =>", StringComparison.Ordinal);
        Assert.True(passed >= 0 && chosen > passed && read > chosen);
        Assert.DoesNotContain("GetForegroundWindow", Source(), StringComparison.Ordinal);
    }

    /// <summary>The hotkey window's source, where the launch sequence's one call is (docs/axKit/framework.md FW-6.5).</summary>
    private static string Hotkey() => File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "HotkeyForm.cs")).ReplaceLineEndings("\n");

    /// <summary>Whether the place <paramref name="index"/> of <paramref name="text"/> is in a comment line.</summary>
    private static bool IsInComment(string text, int index) => text[(text.LastIndexOf('\n', index) + 1)..index].TrimStart().StartsWith("//", StringComparison.Ordinal);

    /// <summary>
    /// AS-4.5: a selection taken is not kept in the hidden window: every hide empties the field, but a start's, which
    /// keeps it for the showing again after a start that failed and empties it once the start went through.
    /// </summary>
    [Fact]
    public void The_field_is_emptied_as_the_window_hides()
    {
        var source = Source();
        var hidden = Member(source, "protected override void OnVisibleChanged(EventArgs e)");
        var check = hidden.IndexOf("if (!Visible && !_keepTextHidden && !IsDisposed && !Disposing)", StringComparison.Ordinal);
        Assert.True(check > 0 && hidden.IndexOf("SearchField.Clear();", check, StringComparison.Ordinal) > check);

        var start = Member(source, "private void StartSelected(bool administrator)");
        var kept = start.IndexOf("_keepTextHidden = true;", StringComparison.Ordinal);
        var hide = start.IndexOf("HideWindow(giveBack: false);", StringComparison.Ordinal);
        var ended = start.IndexOf("_keepTextHidden = false;", StringComparison.Ordinal);
        var failed = start.IndexOf("ShowWindowInFront(keepText: true);", StringComparison.Ordinal);
        var cleared = start.IndexOf("SearchField.Clear();", StringComparison.Ordinal);
        Assert.True(kept > 0 && hide > kept && ended > hide && failed > ended && cleared > failed);
        Assert.Single(Regex.Matches(source, @"_keepTextHidden = true;"));
    }

    /// <summary>
    /// AS-3.2, AS-4.5 (the maintainer's decision of 2026-12-21): the list's line of no match is the constant alone, never
    /// made from the field's text, and one property gives it, to the list and to a command on a match with none alike.
    /// </summary>
    [Fact]
    public void Nothing_matching_says_the_sentence_alone()
    {
        var form = Source();
        Assert.Contains("protected override string NothingSaid => _programs.Count == 0 ? ProgramMatch.Reading : ProgramMatch.NoMatch;", form, StringComparison.Ordinal);
        Assert.Contains("ShowMatches(_matches.Select(entry => entry.Name).ToList(), NothingSaid,", Member(form, "private void Fill(string? keep)"), StringComparison.Ordinal);
        Assert.Contains("private void SayFirstOrNothing() => Announce(NothingSaid, true);", form, StringComparison.Ordinal);
        Assert.All(Sources(), source => Assert.DoesNotContain("\"Reading the programs\"", source.Text, StringComparison.Ordinal));
        Assert.All(Sources(), source => Assert.DoesNotContain("NoMatch(", source.Text, StringComparison.Ordinal));

        // A taken selection is said as typed text is, by the same path: no setting is changed to steer the speech.
        Assert.Contains("ShowWindowInFront(words, said: null);", Member(Hotkey(), "protected void ShowTaken(string words)"), StringComparison.Ordinal);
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

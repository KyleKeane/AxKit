using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// Every list the user moves through is the bundle's <c>AxKit.Forms/AxKitList</c> (docs/axKit/SPEC.md AX-8.6), which has
/// type-to-find with Shift backwards and the edge earcon built in, so that a new app gets them by making the list and
/// nothing else. Read off the sources: a plain <c>ListBox</c> made in an app fails here, unless it is one of the lists
/// below that never take a typed letter, each with its reason.
/// </summary>
[Trait("Holds", "accessibility")]
public sealed class ListTests
{
    /// <summary>The plain list boxes allowed, by file, with why.</summary>
    private static readonly IReadOnlyDictionary<string, string> Allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // The lists under a field that keeps the caret (the hotkey windows' matches, the command palette's) are
        // the bundle's list too, in its mode for that (AxKitList.Field, framework FW-4.12).
        // The one exception: the control area's list (axChatCloud D33), whose letters are keys, never a search. On a
        // screen they are the screen's own keys (d to discard); on Claude's question every character typed but Space
        // reads the question again and none jumps to an answer, its number, y or n included (the maintainer's word of
        // 2026-11-26: "every key reads the question"), since the user who types there has lost the question, not
        // looked for an answer.
        [Path.Combine("src", "AxKit.Forms", "ControlArea.cs")] = "letters are keys: a screen's keys, an answer's key, or on Claude's question every key reads it again",
    };

    [Fact]
    public void Every_list_a_user_types_in_is_the_bundles_list()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || Allowed.ContainsKey(relative))
            {
                continue;
            }

            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                // "ListBox _list = new()", "ListBox list = new()", "ListBox Matches { get; } = new()", "new ListBox()",
                // "new CheckedListBox { … }": a plain list box made.
                if (Regex.IsMatch(line, @"\b(?:Checked)?ListBox\s+\w+\s*(?:\{\s*get;\s*\}\s*)?=\s*new\b|\bnew\s+(?:Checked)?ListBox\s*[({]"))
                {
                    offenders.Add($"{relative}:{number}: {line.Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A plain ListBox where the bundle's AxKitList belongs (type-to-find and the edge earcon, AX-8.6): " + string.Join("; ", offenders));
    }

    /// <summary>
    /// AX-7.14: the last word after a burst of arrows is the row the list rests on, in every list. Every class of the
    /// sources that is a list box (the bundle's list, the control area's two lists, which cannot derive from it) holds
    /// a <c>RestingRow</c> of its own, or derives from the bundle's list; a list class without one fails here.
    /// </summary>
    [Fact]
    public void Every_list_class_says_its_resting_row_after_a_burst()
    {
        var root = SourceTexts.RepositoryRoot();
        var classes = new List<string>();
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            foreach (Match match in Regex.Matches(text, @"class\s+(\w+)(?:\([^)]*\))?\s*:\s*(?:Checked)?ListBox\b"))
            {
                classes.Add(match.Groups[1].Value);
                // The class's own body, to the next class of the file: it makes its own RestingRow.
                var next = text.IndexOf(" class ", match.Index + match.Length, StringComparison.Ordinal);
                var body = next < 0 ? text[match.Index..] : text[match.Index..next];
                if (!body.Contains("new RestingRow(", StringComparison.Ordinal))
                {
                    offenders.Add($"{relative}: {match.Groups[1].Value}");
                }
            }
        }

        Assert.Equal(["AreaCheckedList", "AreaList", "AxKitList"], classes.Order(StringComparer.Ordinal));
        Assert.True(offenders.Count == 0, "A list without its resting row after a burst (RestingRow, AX-7.14): " + string.Join("; ", offenders));
    }

    /// <summary>
    /// AX-7.7a: in every list the current row is filled while the keyboard is in the list and outlined alone while it
    /// is elsewhere. Every class of the sources that is a list box draws its rows through <c>RowOutline</c> and draws
    /// its current row again as the focus comes and goes; one that draws its rows with no list box drawing them for it
    /// fits their height to the font as the list box did. A list class without them fails here.
    /// </summary>
    [Fact]
    public void Every_list_class_draws_its_current_row_by_the_one_rule()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            foreach (Match match in Regex.Matches(text, @"class\s+(\w+)(?:\([^)]*\))?\s*:\s*((?:Checked)?ListBox)\b"))
            {
                var next = text.IndexOf(" class ", match.Index + match.Length, StringComparison.Ordinal);
                var body = next < 0 ? text[match.Index..] : text[match.Index..next];
                var ownDrawing = match.Groups[2].Value == "CheckedListBox";
                var holds = Regex.IsMatch(body, @"protected override void OnDrawItem\(DrawItemEventArgs e\) => RowOutline\.Draw" + (ownDrawing ? "Own" : @"\(this"))
                    && Regex.IsMatch(body, @"base\.OnGotFocus\(e\);\s*RowOutline\.Redraw\(this\);")
                    && Regex.IsMatch(body, @"base\.OnLostFocus\(e\);\s*RowOutline\.Redraw\(this\);")
                    && (ownDrawing || (body.Contains("DrawMode = DrawMode.OwnerDrawFixed;", StringComparison.Ordinal)
                        && Regex.IsMatch(body, @"base\.OnHandleCreated\(e\);\s*RowOutline\.FitRows\(this\);")
                        && Regex.IsMatch(body, @"base\.OnFontChanged\(e\);\s*RowOutline\.FitRows\(this\);")));
                if (!holds)
                {
                    offenders.Add($"{relative}: {match.Groups[1].Value}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A list whose current row is not drawn by RowOutline (AX-7.7a): " + string.Join("; ", offenders));
    }

    /// <summary>
    /// AX-7.14, the held-up window: a key that waited for the window marks its burst, and at rest the list says its
    /// row in axKit's own words, which NVDA cannot drop as it drops the focus event of a row it already holds. The
    /// three places of it: the wait read where the key is the thread's last message (the resting row's own
    /// <c>KeyTaken</c>, which <c>KeyBegins</c> calls for the control area's lists and the bundle's list calls as the
    /// key arrives), and the row said after the focus event.
    /// </summary>
    [Fact]
    public void A_list_says_its_resting_row_itself_after_a_key_that_waited_for_the_window()
    {
        var root = SourceTexts.RepositoryRoot();
        var resting = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "RestingRow.cs"));
        Assert.Matches(@"var pressed = User32\.GetMessageTime\(\);\s*if \(KeyWait\.HeldUp\(pressed, Environment\.TickCount\)\)", resting);
        Assert.Matches(@"public void KeyBegins\(int message, nint key\)\s*\{\s*_inKey\+\+;\s*KeyTaken\(message, key\);", resting);
        Assert.Contains("EventDoor.SayOn(EventKind.Landed, _list, row, true);", resting, StringComparison.Ordinal);
        var list = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitList.cs"));
        Assert.Matches(@"Resting\.KeyTaken\(msg\.Msg, msg\.WParam\);\s*_userKey\+\+;\s*try\s*\{\s*return base\.PreProcessMessage", list);
    }

    /// <summary>
    /// AX-8.6: a key that meets an end of a list plays the edge sound and the list says the row it stays on, the one
    /// exception to "nothing speaks on a plain arrow key" (AX-7.3). Its places: the list's one way to an end with rows
    /// (<c>MeetEdge</c>: the sound, then the row at rest for a press, a mark for a repeat of a held key), the row said
    /// once when a held key is let go, the repeat read from the key's own message, and the resting row saying the
    /// words for an end as for a held-up key, one notification, with a line in the log for the held-up key alone.
    /// </summary>
    [Fact]
    public void A_key_at_an_end_of_a_list_says_the_row_after_the_edge_sound()
    {
        var root = SourceTexts.RepositoryRoot();
        var list = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitList.cs"));
        Assert.Matches(@"private void MeetEdge\(\)\s*\{\s*EventDoor\.Raise\(EventKind\.Edge\);\s*if \(_repeat\)\s*\{\s*_heldAtEdge = true;\s*\}\s*else\s*\{\s*Resting\.EdgeMet\(\);\s*\}\s*\}", list);
        Assert.Matches(@"SelectedIndex == Items\.Count - 1\)\)\s*\{\s*MeetEdge\(\);", list);
        Assert.Matches(@"protected override void OnKeyUp\(KeyEventArgs e\)\s*\{\s*base\.OnKeyUp\(e\);\s*if \(_heldAtEdge\)\s*\{\s*_heldAtEdge = false;\s*Resting\.EdgeMet\(\);", list);
        Assert.Matches(@"_repeat = AnswerKeys\.IsRepeat\(m\);\s*_userKey\+\+;\s*try\s*\{\s*base\.WndProc", list);
        // A list that holds nothing keeps the sound alone: the one other Edge of OnKeyDown is raised bare.
        Assert.Matches(@"if \(e\.KeyCode is Keys\.Up or Keys\.Down or Keys\.Home or Keys\.End\)\s*\{\s*EventDoor\.Raise\(EventKind\.Edge\);\s*\}\s*return;", list);

        var resting = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "RestingRow.cs"));
        Assert.Matches(@"public void EdgeMet\(\)\s*\{\s*_atEdge = true;\s*AtRest\(SendFocus\);", resting);
        Assert.Contains("if (!(heldUp || atEdge))", resting, StringComparison.Ordinal);
        Assert.Matches(@"if \(heldUp\)\s*\{\s*Log\.Info\(", resting);
        Assert.Single(Regex.Matches(resting, @"EventDoor\.SayOn\("));
    }

    /// <summary>
    /// AX-7.14, the quick run (the maintainer's choice of 2026-12-17): the list says its resting row itself once a
    /// run of keys is over, and never between two keys of it. Its places in the resting row: every key is counted by
    /// its own message time and stops the pause; the pause starts again at a rest only while a run is under way and
    /// neither a hold nor an edge said the row already (those end the run); and when the pause has passed the run is
    /// ended before the row is said, so it is said once. The pause is the run's own gap (<c>KeyRunTests</c>). A
    /// press counts once (the character message it brings is no second key), and a run whose last key moved no row,
    /// Space selecting it, is over unsaid: that key's own word is the last one.
    /// </summary>
    [Fact]
    public void A_list_says_its_resting_row_itself_once_a_quick_run_of_keys_is_over()
    {
        var resting = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "RestingRow.cs"));
        Assert.Matches(@"if \(message != CharMessage\)\s*\{\s*_run\.Key\(pressed\);\s*\}\s*_pause\.Stop\(\);", resting);
        Assert.Contains("private const int CharMessage = 0x0102;", resting, StringComparison.Ordinal);
        Assert.Contains("new() { Interval = KeyRun.GapMs }", resting, StringComparison.Ordinal);
        // A modifier is no key of the list's: Shift pressed before Down, and its repeats while held, change nothing
        // (the character message is asked first, since Ctrl+P's character has Shift's number).
        Assert.Matches(@"public void KeyTaken\(int message, nint key\)\s*\{\s*if \(message != CharMessage && KeyRun\.IsModifier\(\(int\)key\)\)\s*\{\s*return;\s*\}\s*_rowAtKey = _list\.SelectedIndex;", resting);
        var area = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "ControlArea.cs"));
        Assert.Equal(2, Regex.Matches(area, @"Resting\.KeyBegins\(m\.Msg, m\.WParam\);").Count);
        Assert.Matches(@"if \(!\(heldUp \|\| atEdge\)\)\s*\{\s*if \(!_run\.Ran\)\s*\{\s*return;\s*\}\s*if \(index == _rowAtKey\)\s*\{[^}]*_run\.Over\(\);\s*_pause\.Stop\(\);\s*return;\s*\}[^}]*StartPause\(\);\s*return;\s*\}", resting);
        Assert.Matches(@"private void StartPause\(\)\s*\{\s*_pause\.Stop\(\);\s*_pauseFrom = Environment\.TickCount;\s*_pause\.Start\(\);\s*\}", resting);
        // The words of a hold or an edge stop the pause and do not end the run: a key that follows within the gap
        // goes on with it, and its row is said when the keys have stopped (the pass with NVDA of 2026-12-19).
        Assert.Matches(@"return;\s*\}\s*(//[^\n]*\s*)+_pause\.Stop\(\);\s*if \(heldUp\)", resting);
        Assert.DoesNotMatch(@"_run\.Over\(\);\s*_pause\.Stop\(\);\s*if \(heldUp\)", resting);
        // A pause the window was not free to count is counted once more, and a key starts the count afresh; then the
        // run is ended before the row is said.
        Assert.Matches(@"private void RunOver\(\)\s*\{\s*_pause\.Stop\(\);\s*if \(!_run\.Ran\)\s*\{\s*return;\s*\}\s*if \(!_countedAgain && KeyRun\.PauseHeld\(_pauseFrom, Environment\.TickCount\)\)\s*\{\s*_countedAgain = true;\s*StartPause\(\);\s*return;\s*\}\s*_countedAgain = false;\s*_run\.Over\(\);", resting);
        Assert.Matches(@"_pause\.Stop\(\);\s*_countedAgain = false;\s*\}", resting);
    }
}

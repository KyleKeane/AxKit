namespace AxClaude.Tests;

/// <summary>
/// Claude Code's own texts are written in one place, <c>ClaudeCodeTexts</c> (root CLAUDE.md rule 12, repair R-28):
/// when Claude Code changes a word, that file is adjusted and nothing else. Read off the sources: one of the most
/// characteristic texts inside a string literal of any other file of axClaude's two source folders fails here.
/// Comments are not looked at, since they quote Claude's rows to explain the code: a line that starts with two
/// slashes is skipped, and on any other line only what stands between double quotes counts, up to a comment that
/// starts outside a string. A block comment or a raw string over several lines is not understood: each of its lines
/// is read as a line of code (the F1 text is such a string, and is allowed by name).
/// </summary>
public sealed class ClaudeCodeTextsTests
{
    /// <summary>The table, the one file allowed to hold the texts.</summary>
    private static readonly string Table = Path.Combine("src", "AxClaude.Core", "Transcript", "ClaudeCodeTexts.cs");

    /// <summary>The other files allowed to hold a watched text, with why.</summary>
    private static readonly IReadOnlyDictionary<string, string> Allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // The F1 text tells the user which lines c and p stop at, by the label as it stands in the conversation: words
        // for the user, matched against nothing. It is changed by hand should Claude Code ever rename the label.
        [Path.Combine("src", "AxClaude", "HelpText.cs")] = "help text for the user",
    };

    /// <summary>The texts watched: labels, prompt rows and hint rows that only Claude Code prints, never words of axKit's own.</summary>
    private static readonly string[] Watched =
    [
        "claude:", "you:", "tool:", "thinking:",
        "Enter selection", "Enter y/n", "Select with numbers", "Enter text for", "Enter a number to change", "Permission Required",
        "Any key to continue", "Press Enter to continue", "Esc to", "to cancel edit",
        "esc to interrupt", "shift+tab to cycle", "ctrl+o to", "to send now", "to manage",
        "Screen Reader Mode", "Feedback drafts", "Review your answers", ": Dismiss", "Don't ask again",
    ];

    [Fact]
    public void Claude_Codes_texts_are_written_in_the_table_alone()
    {
        var root = RepositoryRoot();
        var offenders = new List<string>();
        foreach (var folder in new[] { Path.Combine(root, "src", "AxClaude.Core"), Path.Combine(root, "src", "AxClaude") })
        {
            foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file);
                if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                    || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                    || relative.Equals(Table, StringComparison.OrdinalIgnoreCase) || Allowed.ContainsKey(relative))
                {
                    continue;
                }

                var number = 0;
                foreach (var line in File.ReadLines(file))
                {
                    number++;
                    foreach (var literal in StringLiterals(line))
                    {
                        foreach (var text in Watched)
                        {
                            if (literal.Contains(text, StringComparison.Ordinal))
                            {
                                offenders.Add($"{relative}:{number}: \"{text}\"");
                            }
                        }
                    }
                }
            }
        }

        Assert.True(offenders.Count == 0, "A text of Claude Code's outside ClaudeCodeTexts, where it belongs (rule 12): " + string.Join("; ", offenders));
    }

    /// <summary>The keys sent to Claude Code, the one table of them (rule 12).</summary>
    private static readonly string KeysTable = Path.Combine("src", "AxClaude.Core", "Transcript", "ClaudeCodeKeys.cs");

    /// <summary>
    /// What axClaude sends to Claude Code for a key is written in <c>ClaudeCodeKeys</c> alone: an escape or another
    /// control character written in a string of any other file of axClaude's two source folders fails here
    /// (2026-11-15: Up and Down were literals in the window's menu, and the same sequences in ScreenReader).
    /// </summary>
    [Fact]
    public void Claude_Codes_keys_are_written_in_their_table_alone()
    {
        var root = RepositoryRoot();
        var control = new System.Text.RegularExpressions.Regex(@"\\x[01][0-9a-fA-F]|\\u00[01][0-9a-fA-F]|\\e");
        var offenders = new List<string>();
        foreach (var folder in new[] { Path.Combine(root, "src", "AxClaude.Core"), Path.Combine(root, "src", "AxClaude") })
        {
            foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file);
                if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                    || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                    || relative.Equals(KeysTable, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var number = 0;
                foreach (var line in File.ReadLines(file))
                {
                    number++;
                    if (StringLiterals(line).Any(literal => control.IsMatch(literal)))
                    {
                        offenders.Add($"{relative}:{number}");
                    }
                }
            }
        }

        Assert.True(offenders.Count == 0, "A key sequence outside ClaudeCodeKeys, where it belongs (rule 12): " + string.Join("; ", offenders));
    }

    [Fact]
    public void The_shifted_arrows_are_xterms()
    {
        // FR-2.4: Claude, Send key, Shift+Up and Shift+Down; a hint row's ⇧↑ sends the same.
        Assert.Equal("\x1b[1;2A", AxClaude.Core.Transcript.ClaudeCodeKeys.ShiftUp);
        Assert.Equal("\x1b[1;2B", AxClaude.Core.Transcript.ClaudeCodeKeys.ShiftDown);
        Assert.Equal("\x1b[A", AxClaude.Core.Transcript.ClaudeCodeKeys.Up);
        Assert.Equal("\x1b[B", AxClaude.Core.Transcript.ClaudeCodeKeys.Down);
    }

    /// <summary>The list above is real:the table's file names every text watched, as a constant, inside a pattern or in an entry's comment.</summary>
    [Fact]
    public void Every_watched_text_is_in_the_table()
    {
        var table = File.ReadAllText(Path.Combine(RepositoryRoot(), Table));
        // A regex in the table writes "+" as "\+".
        var plain = table.Replace(@"\+", "+");
        Assert.All(Watched, text => Assert.Contains(text, plain));
    }

    /// <summary>
    /// Every entry of the table of slash commands' screens (D33; the eleventh review of 2026-11-30, M3) is found in its
    /// recording: a frame, cut as the window cuts them, after the command's Enter, whose screen or question title
    /// starts with the entry's, and which the rule counts as the command's own. The Enter is where the window sends
    /// it, once a frame shows the command whole on the prompt row; the screen counts only in a frame with output after
    /// that, as <c>MessageFlight</c> reads it, and never stands before it (L5 of the twelfth review of 2026-11-30:
    /// until then the screen was looked for after the chunk that holds the command's text alone). The command is
    /// compared without case.
    /// </summary>
    [Fact]
    public void Every_command_screen_is_found_in_its_recording()
    {
        foreach (var (command, title, recording) in AxClaude.Core.Transcript.ClaudeCodeTexts.CommandScreens)
        {
            var (columns, rows) = TestHelpers.FixtureSize(recording);
            var bytes = TestHelpers.Fixture(recording);
            var model = new AxClaude.Core.Transcript.SessionModel(columns, rows);
            var typed = System.Text.Encoding.UTF8.GetBytes(command);
            var sent = false;
            long? enter = null;
            string? found = null;
            long previous = -1;
            foreach (var (offset, length, ms) in TestHelpers.Chunks(recording))
            {
                if (previous >= 0 && ms - previous >= 100)
                {
                    model.EndFrame();
                }

                // The window's Enter goes once the last frame's end shows the command whole on the row.
                enter ??= sent && model.PromptHolds(command) ? (long?)model.Output : null;
                model.Feed(bytes.AsSpan(offset, length));
                sent |= bytes.AsSpan(offset, length).IndexOf(typed) >= 0;
                previous = ms;
                var shown = model.PendingScreen?.Title ?? model.PendingQuestion?.Title;
                var own = shown is not null && AxClaude.Core.Transcript.ClaudeCodeTexts.IsCommandScreen(command, shown);
                Assert.False(own && enter is null, $"{command}'s screen \"{shown}\" stands in {recording} before the command's Enter");
                if (own && model.FrameOutput > enter)
                {
                    found = shown;
                    break;
                }
            }

            Assert.True(enter is not null, $"a frame of {recording} shows {command} whole on the prompt row");
            Assert.True(found is not null && found.StartsWith(title, StringComparison.Ordinal), $"{command}'s screen \"{title}\" is in {recording} after its Enter");
            Assert.False(AxClaude.Core.Transcript.ClaudeCodeTexts.IsCommandScreen("/compact", found));
            Assert.True(AxClaude.Core.Transcript.ClaudeCodeTexts.IsCommandScreen(command.ToUpperInvariant(), found), "the command is compared without case");
        }
    }

    [Theory]
    [InlineData("var a = \"claude:\"; // \"tool:\"", "claude:")]
    [InlineData("    // text.StartsWith(\"claude:\")", "")]
    [InlineData("    /// <summary>The <c>\"you:\"</c> row.</summary>", "")]
    [InlineData("Find(@\"C:\\a\"\"b\", \"x\\\"y // z\") // \"no\"", "C:\\a\"\"b|x\\\"y // z")]
    [InlineData("var c = '\"'; var s = \"after\";", "after")]
    [InlineData("Is('\\'', '\\u00A0', \"after\")", "after")]
    public void String_literals_are_found_and_comments_left_out(string line, string expected)
    {
        Assert.Equal(expected, string.Join("|", StringLiterals(line)));
    }

    /// <summary>
    /// What stands between double quotes on one line of C#, escapes left as written: plain strings with backslash
    /// escapes, verbatim strings with doubled quotes, a quote as a character ('"') passed over; nothing of a line
    /// that is a comment, and nothing after a comment that starts outside a string.
    /// </summary>
    private static List<string> StringLiterals(string line)
    {
        var found = new List<string>();
        if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
        {
            return found;
        }

        var i = 0;
        while (i < line.Length)
        {
            var c = line[i];
            if (c == '/' && i + 1 < line.Length && line[i + 1] == '/')
            {
                break;
            }

            if (c == '\'')
            {
                // A character: 'x', '"', '\'' or ' ': past what it holds, then to its closing quote.
                i += i + 1 < line.Length && line[i + 1] == '\\' ? 3 : 2;
                while (i < line.Length && line[i] != '\'')
                {
                    i++;
                }

                i++;
                continue;
            }

            if (c != '"')
            {
                i++;
                continue;
            }

            var verbatim = i > 0 && (line[i - 1] == '@' || (line[i - 1] == '$' && i > 1 && line[i - 2] == '@'));
            var start = ++i;
            while (i < line.Length)
            {
                if (verbatim && line[i] == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    i += 2;
                    continue;
                }

                if (!verbatim && line[i] == '\\')
                {
                    i += 2;
                    continue;
                }

                if (line[i] == '"')
                {
                    break;
                }

                i++;
            }

            found.Add(line[start..Math.Min(i, line.Length)]);
            i++;
        }

        return found;
    }

    private static string RepositoryRoot() => SourceTexts.RepositoryRoot();
}

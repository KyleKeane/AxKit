namespace AxChatCloud.Tests;

/// <summary>
/// Claude Code's own texts are written in one place, <c>ClaudeCodeTexts</c> (root CLAUDE.md rule 12, repair R-28):
/// when Claude Code changes a word, that file is adjusted and nothing else. Read off the sources: one of the most
/// characteristic texts inside a string literal of any other file of axChatCloud's two source folders fails here.
/// Comments are not looked at, since they quote Claude's rows to explain the code: a line that starts with two
/// slashes is skipped, and on any other line only what stands between double quotes counts, up to a comment that
/// starts outside a string. A block comment or a raw string over several lines is not understood: each of its lines
/// is read as a line of code (the F1 text is such a string, and is allowed by name).
/// </summary>
public sealed class ClaudeCodeTextsTests
{
    /// <summary>The table, the one file allowed to hold the texts.</summary>
    private static readonly string Table = Path.Combine("src", "AxChatCloud.Core", "Transcript", "ClaudeCodeTexts.cs");

    /// <summary>The other files allowed to hold a watched text, with why.</summary>
    private static readonly IReadOnlyDictionary<string, string> Allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // The F1 text tells the user which lines c and p stop at, by the label as it stands in the conversation: words
        // for the user, matched against nothing. It is changed by hand should Claude Code ever rename the label.
        [Path.Combine("src", "AxChatCloud", "HelpText.cs")] = "help text for the user",
    };

    /// <summary>
    /// The texts watched: the labels and rows the conversation writes as Claude Code's, never words of axKit's own.
    /// The texts of Claude Code's screen (its prompt, hint and mode rows) went with the screen on 2026-12-04.
    /// </summary>
    private static readonly string[] Watched =
    [
        "claude:", "you:", "tool:", "Enter text for", "User answered Claude's questions",
    ];

    [Fact]
    public void Claude_Codes_texts_are_written_in_the_table_alone()
    {
        var root = RepositoryRoot();
        var offenders = new List<string>();
        foreach (var folder in new[] { Path.Combine(root, "src", "AxChatCloud.Core"), Path.Combine(root, "src", "AxChatCloud") })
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

    /// <summary>
    /// axChatCloud sends Claude Code no key: an escape or another control character written in a string of axChatCloud's two
    /// source folders fails here. Until 2026-12-04 the keys of Claude Code's screen had one table, ClaudeCodeKeys,
    /// the one file allowed (2026-11-15: Up and Down were literals in the window's menu); over the stream nothing is
    /// sent as a key, and the table went with the screen.
    /// </summary>
    [Fact]
    public void No_key_sequence_is_written_in_axChatClouds_sources()
    {
        var root = RepositoryRoot();
        var control = new System.Text.RegularExpressions.Regex(@"\\x[01][0-9a-fA-F]|\\u00[01][0-9a-fA-F]|\\e");
        var offenders = new List<string>();
        foreach (var folder in new[] { Path.Combine(root, "src", "AxChatCloud.Core"), Path.Combine(root, "src", "AxChatCloud") })
        {
            foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file);
                if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                    || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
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

        Assert.True(offenders.Count == 0, "A key sequence in axChatCloud's sources, which send Claude Code no key: " + string.Join("; ", offenders));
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

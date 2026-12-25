using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// An escape a test means to hold stays an escape (the inventory of the errors of 2026-12-23, kind 9: an edit wrote the
/// letter in place of the escape \u006e in a test's JSON, and the test went on passing while it tested a plain name).
/// Read off the sources, two checks. A line under a line comment that starts with the words of <see cref="Marker"/>
/// holds an escape as written: a backslash, then u and four hex digits, U and eight, or x and one to four; so a test
/// whose point is an escape says so on the line above, and is held to it. And no C# file under src or tests holds a
/// control character other than a tab or a line end as it is written, which is what an escape of one (\u001b) becomes
/// when an edit writes the character in its place. The planted test shows each shape found.
/// </summary>
[Trait("Holds", "procedure")]
public sealed class EscapeHeldTests
{
    /// <summary>The words that start the line comment above a line that must hold an escape.</summary>
    private const string Marker = "Written escape:";

    /// <summary>An escape as written in C# or in JSON: \u and four hex digits, \U and eight, \x and one to four.</summary>
    private static readonly Regex Escape = new(@"\\(?:u[0-9A-Fa-f]{4}|U[0-9A-Fa-f]{8}|x[0-9A-Fa-f]{1,4})", RegexOptions.CultureInvariant);

    /// <summary>The lines under the marker that hold no escape, as "file:line: the line"; a marker with no line under it counts as one.</summary>
    private static List<string> EscapesLost(IEnumerable<(string File, string[] Lines)> sources)
    {
        var found = new List<string>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].TrimStart().StartsWith("// " + Marker, StringComparison.Ordinal))
                {
                    continue;
                }

                if (i + 1 >= lines.Length || !Escape.IsMatch(lines[i + 1]))
                {
                    found.Add(i + 1 < lines.Length ? $"{file}:{i + 2}: {lines[i + 1].Trim()}" : $"{file}:{i + 1}: no line under the comment");
                }
            }
        }

        return found;
    }

    /// <summary>The lines that hold a control character as written (a tab and the line ends aside), as "file:line: U+00NN".</summary>
    private static List<string> ControlCharacters(IEnumerable<(string File, string[] Lines)> sources)
    {
        var found = new List<string>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (var c in lines[i])
                {
                    if ((c < ' ' && c != '\t') || c == '\u007f')
                    {
                        found.Add($"{file}:{i + 1}: U+{(int)c:X4}");
                        break;
                    }
                }
            }
        }

        return found;
    }

    [Fact]
    public void A_line_meant_to_hold_an_escape_holds_one()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = EscapesLost(WriteSites.Sources(root).Concat(WriteSites.Sources(root, "tests")));

        Assert.True(found.Count == 0, "A line under a comment \"" + Marker + "\" holds no escape as written: an edit may have written the character in its place (write the escape again, as \\u006e):\n" + string.Join("\n", found));
    }

    [Fact]
    public void No_source_holds_a_control_character_as_written()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = ControlCharacters(WriteSites.Sources(root).Concat(WriteSites.Sources(root, "tests")));

        Assert.True(found.Count == 0, "A source holds a control character as written, which is what an escape of one becomes when an edit writes the character (write it as an escape, \\u001b):\n" + string.Join("\n", found));
    }

    [Fact]
    public void A_lost_escape_and_a_written_control_character_are_found_and_kept_ones_are_not()
    {
        string[] lines =
        [
            "    // " + Marker + " a name written with an escape is the name it reads as.",
            "    [InlineData(\"\"\"{ \"name\": \"first\", \"name\": \"second\" }\"\"\", \"name\")]",
            "    // " + Marker + " the same, kept.",
            "    [InlineData(\"\"\"{ \"name\": \"first\", \"\\u006eame\": \"second\" }\"\"\", \"name\")]",
            "    // " + Marker + " ESC c, kept.",
            "    parser.Feed(\"\\u001bc\");",
            "    /// A summary that names the comment \"" + Marker + "\" asks nothing of the line under it.",
            "    var plain = 1;",
            "    parser.Feed(\"\u001bc\");",
            "    // " + Marker + " the last line of a file.",
        ];

        Assert.Equal(
            [
                "tests/Planted.cs:2: [InlineData(\"\"\"{ \"name\": \"first\", \"name\": \"second\" }\"\"\", \"name\")]",
                "tests/Planted.cs:10: no line under the comment",
            ],
            EscapesLost([("tests/Planted.cs", lines)]));
        Assert.Equal(["tests/Planted.cs:9: U+001B"], ControlCharacters([("tests/Planted.cs", lines)]));
    }
}

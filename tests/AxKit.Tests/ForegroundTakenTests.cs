using System.Text;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// Every test class that takes the foreground is in the collection <see cref="ForegroundTaken"/>, so that such classes
/// take turns. xUnit runs test classes side by side, and two windows activated at the same moment take the foreground
/// from each other: GitHub's build of 2026-12-21 failed on <see cref="ControlAreaKeyMessageTests"/> and
/// <see cref="NavigatorAddressTests"/>, each of which lost the focus within four seconds of the other, and passed when
/// run again. The mend put the classes of the day into the collection; this check puts the next one there, which would
/// otherwise fail a build some night, once in many runs. The sign of a class that takes the foreground is read from its
/// source, once, in <see cref="TakesTheForeground"/>.
/// </summary>
[Trait("Holds", "procedure")]
public sealed partial class ForegroundTakenTests
{
    /// <summary>The line a class that takes the foreground carries above its declaration.</summary>
    private const string Joined = "[Collection(nameof(ForegroundTaken))]";

    /// <summary>
    /// The sign, in code (never in a string or a comment, where the tests that read the sources quote such calls): a
    /// call that shows a top-level window activated or gives a window the front. <c>Application.Run</c> with a window
    /// (it shows the window, and Windows activates it), <c>Activate()</c>, <c>ShowDialog(</c>,
    /// <c>SetForegroundWindow(</c> and <c>SetActiveWindow(</c>. Left out, as too wide: <c>Application.Run()</c> without
    /// a window (a message loop shows nothing, as <see cref="ModalLoopTests"/> runs it), <c>Show()</c> (a method of
    /// many things that are no window, as the request waits of axKit and axChatCloud are), and a child form made
    /// visible (<c>TopLevel = false</c>, the notice tests'), which no activation reaches.
    /// </summary>
    [GeneratedRegex(@"\bApplication\.Run\(\s*[^\s)]|\.Activate\(\s*\)|\.ShowDialog\(|\bSetForegroundWindow\(|\bSetActiveWindow\(")]
    private static partial Regex TakesTheForeground();

    /// <summary>A type declared at the top of a file (file-scoped namespaces: at the line's start), its name.</summary>
    [GeneratedRegex(@"^(?:(?:public|internal|file|sealed|static|abstract|partial|readonly)\s+)*(?:class|record|struct)\s+(\w+)")]
    private static partial Regex TopLevelType();

    /// <summary>The line that joins the collection, by its name or by nameof.</summary>
    [GeneratedRegex(@"^\[Collection\((?:nameof\(ForegroundTaken\)|""ForegroundTaken"")\)\]")]
    private static partial Regex JoinsTheCollection();

    [Fact]
    public void Every_test_class_that_takes_the_foreground_is_in_the_collection_ForegroundTaken()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        var files = Directory.EnumerateFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{separator}bin{separator}", StringComparison.Ordinal) && !path.Contains($"{separator}obj{separator}", StringComparison.Ordinal))
            .Select(path => (File: Path.GetRelativePath(root, path).Replace(separator, '/'), Text: File.ReadAllText(path)))
            .ToList();

        var outside = NotJoined(files);
        Assert.True(outside.Count == 0, string.Join("\n", outside));
    }

    /// <summary>
    /// The reading on small sources: where the sign counts and where it does not. The sources are written a line to a
    /// plain string, never as a raw string over several lines, whose lines this check would read as this class's code.
    /// </summary>
    [Fact]
    public void The_sign_counts_in_code_alone_and_names_the_class_and_the_line_to_add()
    {
        var taker = string.Join("\n",
            "namespace AxKit.Tests;",
            string.Empty,
            "/// <summary>Its window is run with <c>Application.Run(window)</c>.</summary>",
            "[Trait(\"Holds\", \"answers\")]",
            "public sealed class TakerTests",
            "{",
            "    private static void Run(Form window)",
            "    {",
            "        // window.Activate();",
            "        Application.Run(window);",
            "    }",
            "}");
        var named = NotJoined([("tests/AxKit.Tests/TakerTests.cs", taker)]);
        Assert.Equal(
            ["TakerTests (tests/AxKit.Tests/TakerTests.cs:10, Application.Run(window);) takes the foreground and is not in the collection ForegroundTaken: add the line " + Joined + " above its declaration (tests/AxKit.Tests/TakerTests.cs:5)."],
            named);

        // In the collection, by nameof or by its name, the class is not named; nor is it where another part of it is.
        Assert.Empty(NotJoined([("a.cs", taker.Replace("[Trait(\"Holds\", \"answers\")]", "[Trait(\"Holds\", \"answers\")]\n" + Joined, StringComparison.Ordinal))]));
        Assert.Empty(NotJoined([("a.cs", taker.Replace("[Trait(\"Holds\", \"answers\")]", "[Collection(\"ForegroundTaken\")]", StringComparison.Ordinal))]));
        Assert.Empty(NotJoined(
        [
            ("a.cs", taker.Replace("public sealed class", "public sealed partial class", StringComparison.Ordinal)),
            ("b.cs", "namespace AxKit.Tests;\n\n" + Joined + "\npublic sealed partial class TakerTests;\n"),
        ]));

        // Each form of the sign counts.
        foreach (var call in new[] { "other.Activate();", "dialog.ShowDialog(this);", "SetForegroundWindow(handle);", "_ = SetActiveWindow(handle);", "Application.Run(new Form());" })
        {
            Assert.Single(NotJoined([("a.cs", "namespace AxKit.Tests;\n\npublic sealed class SomeTests\n{\n    void M()\n    {\n        " + call + "\n    }\n}\n")]));
        }

        // Quoted, commented, a loop without a window, a Show of something else, a method group, a later class: none counts.
        var reader = string.Join("\n",
            "namespace AxKit.Tests;",
            string.Empty,
            "public sealed class ReaderTests",
            "{",
            "    private static readonly string[] Makers = [\"MessageBox.Show\", \".ShowDialog(\", \"Application.Run(window)\"];",
            string.Empty,
            "    void M()",
            "    {",
            "        Assert.Contains(\"window.Activate();\", Source(), StringComparison.Ordinal); // other.Activate();",
            "        Assert.Contains(@\"SetForegroundWindow(\"\"x\"\")\", Source(), StringComparison.Ordinal);",
            "        var c = '\"'; var d = \"other.Activate()\";",
            "        Application.Run();",
            "        Assert.True(wait.Show());",
            "        Action a = behind.Activate;",
            "    }",
            "}");
        Assert.Empty(NotJoined([("a.cs", reader)]));
    }

    /// <summary>
    /// The classes, by their sources, that take the foreground and do not join the collection: one sentence each with
    /// the class, the line of its sign and the line to add above its declaration. A class's parts are taken together,
    /// in the one test project they are compiled in (the folder under tests).
    /// </summary>
    private static List<string> NotJoined(IReadOnlyList<(string File, string Text)> files)
    {
        var joined = new HashSet<(string Project, string Type)>();
        var declared = new Dictionary<(string Project, string Type), (string File, int Line)>();
        var signs = new List<(string Project, string Type, string File, int Line, string Code)>();
        foreach (var (file, text) in files)
        {
            var project = ProjectOf(file);
            var lines = text.ReplaceLineEndings("\n").Split('\n');
            string? type = null;
            for (var i = 0; i < lines.Length; i++)
            {
                var declaration = TopLevelType().Match(lines[i]);
                if (declaration.Success)
                {
                    type = declaration.Groups[1].Value;
                    declared.TryAdd((project, type), (file, i + 1));
                    for (var above = i - 1; above >= 0 && lines[above].StartsWith('['); above--)
                    {
                        if (JoinsTheCollection().IsMatch(lines[above]))
                        {
                            joined.Add((project, type));
                        }
                    }

                    continue;
                }

                if (type is not null && TakesTheForeground().IsMatch(CodeOf(lines[i])))
                {
                    signs.Add((project, type, file, i + 1, lines[i].Trim()));
                }
            }
        }

        return [.. signs
            .Where(sign => !joined.Contains((sign.Project, sign.Type)))
            .GroupBy(sign => (sign.Project, sign.Type))
            .Select(group => group.First())
            .Select(sign =>
            {
                var at = declared[(sign.Project, sign.Type)];
                return $"{sign.Type} ({sign.File}:{sign.Line}, {sign.Code}) takes the foreground and is not in the collection ForegroundTaken: add the line {Joined} above its declaration ({at.File}:{at.Line})."
                    + (sign.Project == "AxKit.Tests" ? string.Empty : $" {sign.Project} needs a [CollectionDefinition(nameof(ForegroundTaken))] of its own, as AxKit.Tests has in ControlAreaKeyMessageTests.cs: xUnit's collections are each test project's.");
            })];
    }

    /// <summary>The test project a file is compiled in: the folder under tests ("tests/AxKit.Tests/X.cs"); a file elsewhere stands as AxKit.Tests's.</summary>
    private static string ProjectOf(string file)
    {
        var parts = file.Split('/');
        return parts.Length > 2 && parts[0] == "tests" ? parts[1] : "AxKit.Tests";
    }

    /// <summary>
    /// A line's code: nothing of a line that is a comment, nothing after a comment that starts outside a string, and
    /// every string and character literal emptied (plain strings with backslash escapes, verbatim strings with doubled
    /// quotes, as <c>SourceTexts.StringLiterals</c> reads them). A raw string or a block comment over several lines is
    /// read as code on each of its lines.
    /// </summary>
    private static string CodeOf(string line)
    {
        if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        var code = new StringBuilder();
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
                // A character: past what it holds, then to its closing quote.
                i += i + 1 < line.Length && line[i + 1] == '\\' ? 3 : 2;
                while (i < line.Length && line[i] != '\'')
                {
                    i++;
                }

                i++;
                code.Append("''");
                continue;
            }

            if (c != '"')
            {
                code.Append(c);
                i++;
                continue;
            }

            var verbatim = i > 0 && (line[i - 1] == '@' || (line[i - 1] == '$' && i > 1 && line[i - 2] == '@'));
            i++;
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

            i++;
            code.Append("\"\"");
        }

        return code.ToString();
    }
}

using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The door through which programs reach axKit's windows is "axKit Tools" (docs/axKit/mcp.md), and who comes through it
/// is "an AI assistant" or "a program". Read off the sources: no line of code under src and no heading or sentence of
/// the current documents (every Markdown and JSON file under docs, the notes beside the code, and the root README.md,
/// PRIVACY.md, SECURITY.md and NOTICE.md) says "AI tool", but for the records kept as they were written and the short
/// list of quotations below, each with its reason. A sentence broken over two lines counts as one. The root CLAUDE.md
/// and CHANGELOG.md are not read: the changelog's released sections are history, and the root notes are not a document
/// a user reads.
/// </summary>
public class AxKitToolsWordsTests
{
    private static readonly Regex Words = new(@"\bAI\s+tools?\b", RegexOptions.IgnoreCase);

    /// <summary>The root documents a user reads, beside those under docs.</summary>
    private static readonly string[] RootDocuments = ["README.md", "PRIVACY.md", "SECURITY.md", "NOTICE.md"];

    /// <summary>The files that are records of what was, kept as they were written, each with its reason.</summary>
    private static readonly (string File, string Reason)[] Records =
    [
        ("docs/axKit/nvda-test-record.md", "the dated record of what each NVDA pass heard"),
        ("docs/axKit/workflow-record.json", "written by the runs of the checks, never by hand: the goals under their recorded titles"),
    ];

    /// <summary>The quotations that keep the words, by file and the text around them, each with its reason.</summary>
    private static readonly (string File, string Text, string Reason)[] Quotations =
    [
        ("docs/axKit/mcp.md", "axKit menu → AI tools →", "MC-2, the first design, not built as written and kept as it was written"),
        ("docs/axKit/mcp.md", "unchecked in the AI tools submenu", "MC-2, the first design, kept as it was written"),
        ("docs/axKit/mcp.md", "Let AI tools read and open axKit", "the name of a retired switch, quoted"),
        ("docs/axKit/mcp.md", "Let AI tools run commands", "the name of a retired switch, quoted"),
        ("docs/axKit/mcp.md", "an AI tool may draft", "the maintainer's request, in his words"),
        ("docs/axKit/user-workflows.md", "axHelp, the AI tools and", "the title of a priorities item, quoted"),
        ("docs/axKit/road-to-6.md", "its own logs, reports and AI tools", "the maintainer's decision of 2026-12-02, as he took it"),
        ("docs/axKit/road-to-6.md", "axTerminal, the AI tools, the report sender", "the maintainer's decision of 2026-12-02, as he took it"),
        ("docs/axKit/road-to-6.md", "the AI tools' pipe go", "the maintainer's decision of 2026-12-02, as he took it"),
        ("docs/axKit/road-to-6.md", "what the menus call \"AI tools\"", "the maintainer's decision of 2026-12-02, which names the words it retires"),
        ("docs/axKit/for-your-return.md", "AI tools are axKit Tools now", "the letter names the retired words it reports on"),
        ("docs/axKit/for-your-return.md", "AI tools are no longer asked about one by one", "the letter names the retired words it reports on"),
        ("docs/axKit/for-your-return.md", "the menu item Forget AI tools", "the name of a retired menu item, quoted"),
        ("docs/axKit/for-your-return.md", "About; Turn on AI tools)", "the name of a retired menu item, quoted"),
    ];

    [Fact]
    public void No_line_of_src_says_AI_tool()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !Regex.IsMatch(file, @"[\\/](bin|obj)[\\/]"))
            .SelectMany(file => File.ReadAllLines(file)
                .Select((line, index) => (line, index))
                .Where(pair => !pair.line.TrimStart().StartsWith("//", StringComparison.Ordinal) && Words.IsMatch(pair.line))
                .Select(pair => $"{Path.GetRelativePath(root, file)}:{pair.index + 1}: {pair.line.Trim()}"))
            .ToList();
        Assert.True(found.Count == 0, "A line of code says \"AI tool\": the door is axKit Tools, who comes through it an AI assistant or a program:\n" + string.Join("\n", found));
    }

    [Fact]
    public void No_current_document_says_AI_tool()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in CurrentDocuments(root))
        {
            var relative = Relative(root, file);
            var text = File.ReadAllText(file);
            foreach (Match match in Words.Matches(text))
            {
                var around = Around(text, match);
                if (Quotations.Any(quotation => quotation.File == relative && around.Contains(quotation.Text, StringComparison.Ordinal)))
                {
                    continue;
                }

                var line = text[..match.Index].Count(character => character == '\n') + 1;
                found.Add($"{relative}:{line}: {around}");
            }
        }

        Assert.True(found.Count == 0, "A document says \"AI tool\": the door is axKit Tools, who comes through it an AI assistant or a program:\n" + string.Join("\n", found));
    }

    [Fact]
    public void Every_exception_is_still_needed_and_says_why()
    {
        var root = SourceTexts.RepositoryRoot();
        var stale = Records
            .Where(record => !File.Exists(Path.Combine(root, record.File)) || !Words.IsMatch(File.ReadAllText(Path.Combine(root, record.File))))
            .Select(record => record.File)
            .Concat(Quotations
                .Where(quotation => !File.Exists(Path.Combine(root, quotation.File)) || !Quoted(File.ReadAllText(Path.Combine(root, quotation.File)), quotation.Text))
                .Select(quotation => $"{quotation.File}: {quotation.Text}"))
            .ToList();
        Assert.True(stale.Count == 0, "An exception no document needs any more; take it off the list:\n" + string.Join("\n", stale));
        Assert.All(Records, record => Assert.False(string.IsNullOrWhiteSpace(record.Reason), $"{record.File}: an exception without its reason"));
        Assert.All(Quotations, quotation => Assert.False(string.IsNullOrWhiteSpace(quotation.Reason), $"{quotation.File}: an exception without its reason"));
    }

    /// <summary>Every Markdown and JSON file under docs but the records, the notes beside the code under src, and the root documents.</summary>
    private static IEnumerable<string> CurrentDocuments(string root)
    {
        var docs = Directory.EnumerateFiles(Path.Combine(root, "docs"), "*.*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".md" or ".json")
            .Where(file => !Records.Any(record => record.File == Relative(root, file)));
        var notes = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.md", SearchOption.AllDirectories)
            .Where(file => !Regex.IsMatch(file, @"[\\/](bin|obj)[\\/]"));
        var rootDocuments = RootDocuments.Select(name => Path.Combine(root, name));
        return docs.Concat(notes).Concat(rootDocuments).OrderBy(file => file, StringComparer.Ordinal);
    }

    private static bool Quoted(string text, string quotation) =>
        Words.Matches(text).Any(match => Around(text, match).Contains(quotation, StringComparison.Ordinal));

    private static string Relative(string root, string file) => Path.GetRelativePath(root, file).Replace('\\', '/');

    /// <summary>The words around a match, on one line, for the message and for the quotations.</summary>
    private static string Around(string text, Match match)
    {
        var start = Math.Max(0, match.Index - 60);
        var end = Math.Min(text.Length, match.Index + match.Length + 60);
        return Regex.Replace(text[start..end], @"\s+", " ").Trim();
    }
}

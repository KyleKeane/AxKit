using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The hierarchy of goals (docs/axKit/taxonomy.json, written into docs/why/goals.md) was made in axKit's own words from
/// a private document that never enters the repository. The public pages hold none of the words that must never leave
/// that source: the hierarchy, the benchmark's data and every page of the site (docs/index.md and docs/why).
/// </summary>
[Trait("Holds", "documents")]
public sealed class PrivateSourceTests
{
    /// <summary>The files held: the hierarchy, the benchmark's data, the site's first page and every file of docs/why.</summary>
    private static IEnumerable<string> Held(string root) =>
        new[] { Path.Combine(root, "docs", "axKit", "taxonomy.json"), Path.Combine(root, "docs", "axKit", "benchmark.json"), Path.Combine(root, "docs", "index.md") }
            .Concat(Directory.GetFiles(Path.Combine(root, "docs", "why"), "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal));

    /// <summary>
    /// Here an at sign alone is tested; the private details of the source are held in a file outside the repository
    /// (<c>private-terms.txt</c> of the management repository beside it, one regular expression a line, a line starting
    /// with # a comment), checked when that file is there and passed over where it is not (GitHub's build, another
    /// computer).
    /// </summary>
    [Fact]
    public void The_public_pages_hold_none_of_the_words_that_never_leave_the_private_source()
    {
        var root = SourceTexts.RepositoryRoot();
        var patterns = new List<Regex> { new("@") };
        foreach (var line in PrivateTerms(root))
        {
            patterns.Add(new Regex(@"\b(" + line + @")\b", RegexOptions.IgnoreCase));
        }

        var problems = new List<string>();
        foreach (var file in Held(root))
        {
            Assert.True(File.Exists(file), $"{Path.GetRelativePath(root, file)} is missing.");
            var text = File.ReadAllText(file);
            // The count alone is said, never the word, so that a failing build prints nothing private.
            var count = patterns.Sum(pattern => pattern.Matches(text).Count);
            if (count > 0)
            {
                problems.Add($"{Path.GetRelativePath(root, file).Replace('\\', '/')}: {count} word(s) that must never leave the source");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// The private terms, read from <c>axkit-management/private-terms.txt</c> beside the repository or beside a folder
    /// above it (a worktree lies inside the checkout); none when no such file is there.
    /// </summary>
    private static IEnumerable<string> PrivateTerms(string root)
    {
        for (var folder = new DirectoryInfo(root); folder?.Parent is { } parent; folder = parent)
        {
            var file = Path.Combine(parent.FullName, "axkit-management", "private-terms.txt");
            if (File.Exists(file))
            {
                return File.ReadAllLines(file).Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')).ToList();
            }
        }

        return [];
    }
}

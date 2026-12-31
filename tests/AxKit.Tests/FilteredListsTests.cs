namespace AxKit.Tests;

/// <summary>
/// Every list that filters as the user types orders its matches through <c>AxKit.Core/TextMatch</c> (docs/axKit/SPEC.md
/// AX-10.3: the names that start with the first word, then those with a word that starts with it, then the rest).
/// Read off the sources: the closed list below names each such place and what it must call; a file that calls
/// <c>TextMatch.Rank</c> and is not in the list fails, so a new filtered list is added here, and one that orders its
/// own way fails at its first test. The exceptions are listed with their reason.
/// </summary>
[Trait("Holds", "plain-code")]
public sealed class FilteredListsTests
{
    /// <summary>The places that filter by typed words, by file: each must order through TextMatch.Rank.</summary>
    private static readonly string[] Ranked =
    [
        Path.Combine("src", "AxKit.Core", "Palette.cs"),
        Path.Combine("src", "AxOpen.Core", "ProgramMatch.cs"),
        Path.Combine("src", "AxClipboard.Core", "ClipHistory.cs"),
        Path.Combine("src", "AxFile.Core", "FileSettings.cs"),
        Path.Combine("src", "AxTemplate.Core", "TemplateMatch.cs"),
    ];

    /// <summary>Filters that keep their own order, each with why.</summary>
    private static readonly IReadOnlyDictionary<string, string> Exceptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [Path.Combine("src", "AxKit.Core", "ListArrange.cs")] = "the item window's Filter shows what passes in the list's own sort order; an item list never filters by typing (2026-12-20)",
        [Path.Combine("src", "AxList.Core", "Projects.cs")] = "axList's search across projects is asked for, not filtered as typed; its hits stay by place, list and title",
    };

    [Fact]
    public void Every_filtered_list_orders_through_TextMatch()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var file in Ranked)
        {
            Assert.Contains("TextMatch.Rank(", File.ReadAllText(Path.Combine(root, file)));
        }
    }

    [Fact]
    public void No_other_file_ranks_matches_on_its_own()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || relative.EndsWith("TextMatch.cs", StringComparison.Ordinal))
            {
                continue;
            }

            if (File.ReadAllText(file).Contains("TextMatch.Rank(", StringComparison.Ordinal) && !Ranked.Contains(relative, StringComparer.OrdinalIgnoreCase))
            {
                offenders.Add(relative);
            }
        }

        Assert.True(offenders.Count == 0, "A filtered list is added to FilteredListsTests.Ranked: " + string.Join(", ", offenders));
    }

    [Fact]
    public void The_exceptions_exist_and_do_not_use_TextMatch()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var (file, reason) in Exceptions)
        {
            Assert.NotEmpty(reason);
            Assert.DoesNotContain("TextMatch.Rank(", File.ReadAllText(Path.Combine(root, file)));
        }
    }
}

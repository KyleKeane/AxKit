using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Rule 11 of the root CLAUDE.md: the words that say an AI wrote or asks for something, and that it can be wrong, come
/// from AxKit.Core/AiCaution and are never written afresh. Read off the sources: no string of src but AiCaution's
/// says ", an AI", "can be wrong" or "extra sensitive" (the extra sensitive question's words, 2026-12-18).
/// </summary>
[Trait("Holds", "ai-caution")]
public class AiCautionWordsTests
{
    [Fact]
    public void The_caution_words_are_written_in_AiCaution_alone()
    {
        var root = SourceTexts.RepositoryRoot();
        var words = new Regex(@"""[^""\r\n]*(, an AI\b|can be wrong|[Ee]xtra sensitive)[^""\r\n]*""");
        var found = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !Regex.IsMatch(file, @"[\\/](bin|obj)[\\/]") && Path.GetFileName(file) != "AiCaution.cs")
            .SelectMany(file => File.ReadAllLines(file)
                .Select((line, index) => (line, index))
                .Where(pair => !pair.line.TrimStart().StartsWith("//", StringComparison.Ordinal) && words.IsMatch(pair.line))
                .Select(pair => $"{Path.GetRelativePath(root, file)}:{pair.index + 1}: {pair.line.Trim()}"))
            .ToList();
        Assert.True(found.Count == 0, "Caution words written outside AxKit.Core/AiCaution (rule 11: take them from there):\n" + string.Join("\n", found));
    }

    /// <summary>
    /// The extra sensitive question's words (the maintainer's decision of 2026-12-18; docs/axChatCloud/SPEC.md FR-14.6,
    /// FR-14.7): the title's start says it, the sentence of the text says it needs extra care, and the words of full
    /// permission say who asks, that it can be wrong, that nothing is checked, that a hook that asks is answered yes
    /// too, and whose act it is.
    /// </summary>
    [Fact]
    public void The_extra_sensitive_words_say_what_they_are_for()
    {
        Assert.Equal("Extra sensitive: ", AiCaution.ExtraSensitive);
        Assert.Equal("This is an extra sensitive operation: take extra care before you allow it.", AiCaution.ExtraCare);
        var full = AiCaution.FullPermission("Claude");
        Assert.Contains("Claude, an AI model,", full, StringComparison.Ordinal);
        Assert.Contains("It can be wrong, and axKit checks none of it.", full, StringComparison.Ordinal);
        Assert.Contains("without showing it to you", full, StringComparison.Ordinal);
        Assert.Contains("A hook or a setting that asks you before a call is answered yes too; only what a hook or a setting refuses stays refused.", full, StringComparison.Ordinal);
        Assert.Contains("Claude's own questions and its plans are still asked, and so is a call that names a place in axKit's own folders.", full, StringComparison.Ordinal);
        Assert.Contains("Each call allowed so is written into the conversation, and said unless you switch that off.", full, StringComparison.Ordinal);
        Assert.Contains("Giving full permission is your own act", full, StringComparison.Ordinal);
    }
}

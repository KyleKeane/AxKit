namespace AxTemplate.Tests;

/// <summary>
/// SPEC.md TP-4.3: the launcher asks <c>PasteTarget.GivesBack</c> with the marks it read as it came up, so that a
/// private copy is never put back as plain text, and its F1 text promises no more than that. The rule itself is
/// <c>AxKit.Core</c>'s, tested in tests/AxKit.Tests/PasteTargetTests.cs; this class keeps its name, since
/// docs/axKit/planted-faults.json names it as the holder of 'secrets' with this test.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class PasteTargetTests
{
    /// <summary>TP-4.3: the clipboard never gets a private copy back: a password copied as private would otherwise be put back as plain text, into Windows' clipboard history and axClipboard, past its owner's clearing.</summary>
    [Fact]
    public void The_clipboard_gets_back_a_plain_text_and_never_a_private_copy()
    {
        // The launcher asks the rule with the marks it read as it came up, and its F1 text promises no more than it.
        var root = SourceTexts.RepositoryRoot();
        var launcher = File.ReadAllText(Path.Combine(root, "src", "AxTemplate", "LauncherForm.cs"));
        Assert.Contains("PrivateClipboard.HoldsPrivateCopy(Handle)", launcher, StringComparison.Ordinal);
        Assert.Contains("PasteTarget.GivesBack(before, beforeWasPrivate, PrivateClipboard.Sequence == sequence)", launcher, StringComparison.Ordinal);
        var help = File.ReadAllText(Path.Combine(root, "src", "AxTemplate", "HelpText.cs"));
        Assert.Contains("a password copied as private are not put back", help, StringComparison.Ordinal);
        Assert.DoesNotContain("what you had copied is on the clipboard again afterwards", help, StringComparison.Ordinal);
    }
}

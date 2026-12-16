namespace AxKit.Tests;

/// <summary>
/// The conversation view's hold for the screen reader's Say all (axChatCloud FR-3.3): a selection message the view did
/// not send itself, while it has the focus, holds the output for four seconds. The view's own messages are never taken
/// for the reader's, the one the focus brings included: the text box puts the caret back as the focus arrives, and were
/// that taken for the reader's, every move into a conversation would hold the output (the NVDA pass of 2026-12-02 heard
/// a bookmark announced that k did not find).
/// </summary>
/// <remarks>
/// The behaviour itself needs a window that has the focus, and is held by the window scripts that move into a
/// conversation and read at once (axTerminal 04-text-notices-menu fails otherwise, also on the hidden desktop;
/// axChatCloud 04 and 07 with NVDA). A test here that showed a window on a desktop of its own was right alone and failed
/// three runs of ten beside the other tests (the thread could not be moved to its desktop, error 170), and refused
/// two pushes on 2026-12-02; so this one reads the source, as the tests of the other controls do.
/// </remarks>
[Trait("Holds", "accessibility")]
public sealed class TranscriptViewTests
{
    [Fact]
    public void The_selection_message_the_focus_brings_is_marked_as_the_views_own()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "TranscriptView.cs")).ReplaceLineEndings("\n");
        var arrives = source[source.IndexOf("protected override void OnGotFocus(EventArgs e)", StringComparison.Ordinal)..];
        var own = arrives.IndexOf("_applying = true;", StringComparison.Ordinal);
        var given = arrives.IndexOf("base.OnGotFocus(e);", StringComparison.Ordinal);
        var over = arrives.IndexOf("_applying = false;", StringComparison.Ordinal);
        Assert.True(own >= 0 && own < given && given < over, "TranscriptView.OnGotFocus calls the base while _applying is set, so that the caret the text box puts back is not taken for the reader's Say all.");

        // The hold is for a selection message that is not the view's own: the mark is asked where the message is taken.
        Assert.Contains("m.Msg == EM_SETSEL && !_applying && Focused", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// The view's letter keys never become a typed character (axChatCloud FR-5; the NVDA pass of 2026-12-06 heard
    /// "o" before "Output 1" on every jump): they are taken where a key is not yet a character, after the window's
    /// own commands. What NVDA says is held by tests/nvda-scripts/axChatCloud-stream-jump-keys-no-letter.txt.
    /// </summary>
    [Fact]
    public void The_letter_keys_are_taken_before_they_become_a_typed_character()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "TranscriptView.cs")).ReplaceLineEndings("\n");
        var start = source.IndexOf("protected override bool ProcessCmdKey(ref Message msg, Keys keyData)", StringComparison.Ordinal);
        Assert.True(start >= 0, "TranscriptView overrides ProcessCmdKey: a key taken only in OnKeyDown has its character made already.");
        var taken = source[start..source.IndexOf("private bool IsLetterCommand(Keys keyData)", StringComparison.Ordinal)];
        var window = taken.IndexOf("base.ProcessCmdKey(ref msg, keyData)", StringComparison.Ordinal);
        var asked = taken.IndexOf("IsLetterCommand(keyData)", StringComparison.Ordinal);
        var handled = taken.IndexOf("OnKeyDown(new KeyEventArgs(keyData));", StringComparison.Ordinal);
        Assert.True(window >= 0 && window < asked && asked < handled, "The window's commands first, then the view's letter keys, handled as OnKeyDown handles them.");

        // Every key OnKeyDown takes as a letter is asked for here: the bookmark key, the line number key, the quick keys.
        var letters = source[source.IndexOf("private bool IsLetterCommand(Keys keyData)", StringComparison.Ordinal)..source.IndexOf("protected override void OnKeyDown(KeyEventArgs e)", StringComparison.Ordinal)];
        Assert.Contains("_keys.BookmarkToggle", letters, StringComparison.Ordinal);
        Assert.Contains("_keys.LineNumber", letters, StringComparison.Ordinal);
        Assert.Contains("_keys.QuickKeys", letters, StringComparison.Ordinal);
    }
}

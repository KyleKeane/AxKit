namespace AxKit.Tests;

/// <summary>
/// The conversation view's hold for the screen reader's Say all (axChatCloud FR-3.3): a selection message the view did
/// not send itself, while it has the focus, holds the output for four seconds. The view's own messages are never
/// taken for the reader's, the one the focus brings included (the NVDA pass of 2026-12-02: since 23c507ae the text
/// box puts the caret back as the focus arrives, and every move into a conversation held the output, so a bookmark
/// was announced and k did not find it).
/// </summary>
/// <remarks>
/// The behaviour itself needs a window that has the focus, and is held by the window scripts that move into a
/// conversation and read at once (axTerminal 04-text-notices-menu fails without the fix, also on the hidden desktop;
/// axChatCloud 04 and 07 with NVDA). A test here that showed a window on a desktop of its own was right alone and failed
/// three runs of ten beside the other tests (the thread could not be moved to its desktop, error 170), and refused
/// two pushes on 2026-12-02; so this one reads the source, as the tests of the other controls do.
/// </remarks>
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
}

namespace AxTemplate.Tests;

/// <summary>
/// The launcher's keys that take the text in hand (docs/axTemplate/SPEC.md TP-4.9, TP-D11; security record SR-104),
/// read from the window's sources, since no test can press them: they send no key to the program and never write the
/// clipboard while taking; nothing is read from a sensitive app's window, nor from a field that says it is a password,
/// which is asked before any text; and a paste over the text in hand comes only after the one check of TP-4.10.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed class TakeInHandSourceTests
{
    private static string Source(string file) =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxTemplate", file)).ReplaceLineEndings("\n");

    /// <summary>The body of the member that starts with <paramref name="start"/>, to its closing brace at four spaces.</summary>
    private static string Member(string source, string start)
    {
        var at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, start);
        var body = source[at..];
        return body[..body.IndexOf("\n    }\n", StringComparison.Ordinal)];
    }

    [Fact]
    public void Taking_the_text_in_hand_sends_no_key_and_writes_no_clipboard()
    {
        var take = Member(Source("LauncherForm.cs"), "private async Task<Taken?> TakeInHandAsync()");
        foreach (var never in new[] { "KeySender", "TakeSelectionAsync", "SendCtrlC", "LeaveOnClipboard", "PrivateClipboard.Copy", "Clipboard.Set" })
        {
            Assert.DoesNotContain(never, take, StringComparison.Ordinal);
        }

        // A console, a sensitive app's window or one of axKit's whose app cannot be told: nothing read at all.
        var refused = take.IndexOf("SensitiveOrUntold(target)", StringComparison.Ordinal);
        Assert.True(refused > 0);
        Assert.True(refused < take.IndexOf("FocusedText.InHand", StringComparison.Ordinal));
        Assert.Contains("SensitiveWindow.AppOf(front)", Member(Source("LauncherForm.cs"), "private static bool SensitiveOrUntold("), StringComparison.Ordinal);
    }

    [Fact]
    public void A_password_field_is_told_before_any_text_is_read_and_nothing_is_selected_while_taking()
    {
        var inHand = Member(Source("FocusedText.cs"), "public static (string Text, Place Where)? InHand()");
        var password = inHand.IndexOf("GetCurrentPropertyValue(IsPasswordPropertyId) is not false", StringComparison.Ordinal);
        Assert.True(password > 0);
        Assert.True(password < inHand.IndexOf("GetText(", StringComparison.Ordinal));
        Assert.True(password < inHand.IndexOf("GetCurrentPattern(", StringComparison.Ordinal));
        Assert.DoesNotContain(".Select()", inHand, StringComparison.Ordinal);
    }

    [Fact]
    public void Replace_at_once_pastes_only_after_the_window_and_the_place_are_checked()
    {
        var replace = Member(Source("LauncherForm.cs"), "private async Task ReplaceAsync(Taken taken)");
        var paste = replace.IndexOf("await PasteAsync(", StringComparison.Ordinal);
        Assert.True(paste > 0);
        Assert.True(replace.IndexOf("GetForegroundWindow() != taken.Target", StringComparison.Ordinal) is var front && front > 0 && front < paste);
        Assert.True(replace.IndexOf("PlaceHolds(taken)", StringComparison.Ordinal) is var place && place > 0 && place < paste);
    }
}

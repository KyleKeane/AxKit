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

    /// <summary>
    /// TP-4.10 (the maintainer's word of 2026-12-20, "make [ just fail or replace text, no other outcome"): Replace at
    /// once never shows the launcher and says no words, and every way out before the paste is the one failure, the
    /// sound of nothing found raised at the door. The scripts' door does the same as the key.
    /// </summary>
    [Fact]
    public void Replace_at_once_replaces_or_plays_the_sound_of_nothing_found_and_never_shows_the_launcher()
    {
        var source = Source("LauncherForm.cs");
        var replace = Member(source, "private async Task ReplaceAsync(Taken taken)");
        var key = Member(source, "private async Task ReplaceAtOnceAsync()");
        foreach (var never in new[] { "ShowFor(", "ShowWindowInFront", "NotPutIn(", "Announce(", "ShowNotice(" })
        {
            Assert.DoesNotContain(never, replace, StringComparison.Ordinal);
            Assert.DoesNotContain(never, key, StringComparison.Ordinal);
        }

        var lines = replace.Split('\n').Select(line => line.Trim()).ToList();
        var returns = Enumerable.Range(0, lines.Count).Where(i => lines[i] == "return;").ToList();
        Assert.Equal(6, returns.Count);
        Assert.All(returns, i => Assert.StartsWith("NothingReplaced(\"", lines[i - 1], StringComparison.Ordinal));
        Assert.Contains("EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);", Member(source, "private static void NothingReplaced(string outcome)"), StringComparison.Ordinal);

        var request = Member(source, "private async Task TakeRequestAsync(string kind, string words)");
        var branch = request[request.IndexOf("if (kind == AxTemplateApp.ReplaceRequest)", StringComparison.Ordinal)..];
        branch = branch[..branch.IndexOf("return;", StringComparison.Ordinal)];
        Assert.Contains("await ReplaceAsync(taken);", branch, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowFor(", branch, StringComparison.Ordinal);
    }
}

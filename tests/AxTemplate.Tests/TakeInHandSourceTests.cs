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

    /// <summary>A source of the shared window project, where the launcher's take moved on its second use (axTask's Add a task, 2026-12-21).</summary>
    private static string FormsSource(string file) =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", file)).ReplaceLineEndings("\n");

    /// <summary>The body of the member that starts with <paramref name="start"/>, to its closing brace at four spaces.</summary>
    private static string Member(string source, string start)
    {
        var at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, start);
        var body = source[at..];
        return body[..body.IndexOf("\n    }\n", StringComparison.Ordinal)];
    }

    /// <summary>What a member that takes the text in hand, or starts the take, never names: a key sent to the program or a write of the clipboard.</summary>
    private static readonly string[] NeverWhileTaking = ["KeySender", "TakeSelectionAsync", "SendCtrlC", "LeaveOnClipboard", "PrivateClipboard.Copy", "Clipboard.Set"];

    [Fact]
    public void Taking_the_text_in_hand_sends_no_key_and_writes_no_clipboard()
    {
        var take = Member(Source("LauncherForm.cs"), "private async Task<Taken?> TakeInHandAsync(TextInHand.Taking taking)");
        foreach (var never in NeverWhileTaking)
        {
            Assert.DoesNotContain(never, take, StringComparison.Ordinal);
        }

        // The take is the launch sequence's, with its refusals (a console, a sensitive app's window or one of axKit's
        // whose app cannot be told: nothing read at all; FW-6.5): a window of this process in front is no take at all,
        // and nothing is read past LaunchSelection.
        var front = take.IndexOf("LaunchSelection.FrontToTakeFrom(shown: false)", StringComparison.Ordinal);
        var read = take.IndexOf("LaunchSelection.TakeInHandAsync(target, taking)", StringComparison.Ordinal);
        Assert.True(front > 0 && read > front);
        Assert.DoesNotContain("FocusedText.InHand", take, StringComparison.Ordinal);
        Assert.DoesNotContain("SensitiveOrUntold", Source("LauncherForm.cs"), StringComparison.Ordinal);
    }

    /// <summary>
    /// SR-104 for every app of the launch sequence (axTask's Add a task, docs/axTask/SPEC.md TK-10.2, and the launcher's
    /// own three keys among them): the shared take refuses a console and a sensitive or untold window of axKit's before
    /// it reads anything, sends no key, writes no clipboard, and takes every failure of its read for no selection; the
    /// selection alone is its plain form.
    /// </summary>
    [Fact]
    public void The_selection_of_the_program_in_front_is_refused_before_it_is_read_and_a_failure_is_no_selection()
    {
        var source = FormsSource("SelectionInFront.cs");
        Assert.Contains("public static string? Of(nint window) => InHand(window, TextInHand.Taking.SelectionAlone)?.Text;", source, StringComparison.Ordinal);
        var take = Member(source, "public static (string Text, FocusedText.Place Where)? InHand(nint window, TextInHand.Taking taking, int waitMs = ReadMs)");
        var consoleRefused = take.IndexOf("WindowInFront.LineBreaksOf(window) == LineBreaks.EachLineRuns", StringComparison.Ordinal);
        var sensitiveRefused = take.IndexOf("SensitiveOrUntold(window)", StringComparison.Ordinal);
        var read = take.IndexOf("FocusedText.InHand", StringComparison.Ordinal);
        Assert.True(consoleRefused > 0 && sensitiveRefused > 0 && read > 0);
        Assert.True(consoleRefused < read && sensitiveRefused < read);
        Assert.Contains("SensitiveWindow.AppOf(front)", source[source.IndexOf("private static bool SensitiveOrUntold(", StringComparison.Ordinal)..], StringComparison.Ordinal);
        Assert.Contains("FocusedText.InHand(taking)", take, StringComparison.Ordinal);
        foreach (var never in NeverWhileTaking)
        {
            Assert.DoesNotContain(never, take, StringComparison.Ordinal);
        }

        // Any failure of the read, an AggregateException from the wait included, is caught: the form opens empty.
        Assert.Contains("catch (Exception ex)", take, StringComparison.Ordinal);
        var tried = System.Text.RegularExpressions.Regex.Match(take, @"^\s*try\s*$", System.Text.RegularExpressions.RegexOptions.Multiline);
        Assert.True(tried.Success && tried.Index < read && read < take.IndexOf("catch (Exception ex)", StringComparison.Ordinal));
    }

    [Fact]
    public void A_password_field_is_told_before_any_text_is_read_and_nothing_is_selected_while_taking()
    {
        var inHand = Member(FormsSource("FocusedText.cs"), "public static (string Text, Place Where)? InHand(TextInHand.Taking taking)");
        var password = inHand.IndexOf("GetCurrentPropertyValue(IsPasswordPropertyId) is not false", StringComparison.Ordinal);
        Assert.True(password > 0);
        Assert.True(password < inHand.IndexOf("GetText(", StringComparison.Ordinal));
        Assert.True(password < inHand.IndexOf("GetCurrentPattern(", StringComparison.Ordinal));
        Assert.DoesNotContain(".Select()", inHand, StringComparison.Ordinal);
    }

    /// <summary>
    /// TP-4.9 (the maintainer's decision of 2026-12-20, "Merge, selection only"): the launcher's own key, the search,
    /// takes the selection alone through the same take as the other two keys, and the word at the caret is read only
    /// after the one decision that a key takes it and nothing is selected.
    /// </summary>
    [Fact]
    public void The_search_takes_the_selection_alone_through_the_same_take()
    {
        var source = Source("LauncherForm.cs");
        Assert.Contains("Do(SearchAsync);", Member(source, "protected override bool OnHotkey()"), StringComparison.Ordinal);
        var search = Member(source, "private async Task SearchAsync()");
        Assert.Contains("TakeInHandAsync(TextInHand.Taking.SelectionAlone)", search, StringComparison.Ordinal);
        Assert.DoesNotContain("SelectionOrWord", search, StringComparison.Ordinal);

        // The key and the search send no key and write no clipboard either, before the take or after it, and a press
        // while a read runs is passed over (the reader's findings of 2026-12-20).
        var key = Member(source, "protected override bool OnHotkey()");
        foreach (var never in NeverWhileTaking)
        {
            Assert.DoesNotContain(never, key, StringComparison.Ordinal);
            Assert.DoesNotContain(never, search, StringComparison.Ordinal);
        }

        Assert.True(key.IndexOf("if (_searching)", StringComparison.Ordinal) is var passed and >= 0 && passed < key.IndexOf("Do(SearchAsync);", StringComparison.Ordinal));
        var hidden = Member(source, "protected override void OnVisibleChanged(EventArgs e)");
        Assert.Contains("_taken = null;", hidden, StringComparison.Ordinal);
        Assert.Contains("SearchField.Clear();", hidden, StringComparison.Ordinal);

        var inHand = Member(FormsSource("FocusedText.cs"), "public static (string Text, Place Where)? InHand(TextInHand.Taking taking)");
        var decided = inHand.IndexOf("TextInHand.LooksForWord(taking, selected)", StringComparison.Ordinal);
        Assert.True(decided > 0);
        Assert.True(decided < inHand.IndexOf("TextInHand.WordAt(", StringComparison.Ordinal));
        Assert.True(decided < inHand.IndexOf("MoveEndpointByUnit(", StringComparison.Ordinal));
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
    /// once never shows the launcher, and every way out before the paste is the one failure, the sound of nothing found
    /// raised at the door and then why, in a fixed sentence, through the door's words from behind
    /// (<c>EventDoor.SayOrNotify</c>, the maintainer's decisions of 2026-12-21: a Windows notification from the hidden
    /// launcher), never the window's own Announce. The scripts' door does the same as the key.
    /// </summary>
    [Fact]
    public void Replace_at_once_replaces_or_fails_with_its_sound_and_its_words_and_never_shows_the_launcher()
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

        // Each way out names its sentence, a constant of the launcher's, never a text of the user's.
        Assert.All(returns, i => Assert.Matches("^NothingReplaced\\(\"[a-z, ]+\", [A-Z][A-Za-z]+\\);$", lines[i - 1]));
        var failed = Member(source, "private void NothingReplaced(string outcome, string words)");
        var sound = failed.IndexOf("EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);", StringComparison.Ordinal);
        var said = failed.IndexOf("EventDoor.SayOrNotify(EventKind.NothingFound, this, words);", StringComparison.Ordinal);
        Assert.True(sound > 0 && said > sound, "the sound of nothing found first, then the words through the door");
        Assert.DoesNotContain("Announce(", failed, StringComparison.Ordinal);

        var request = Member(source, "private async Task TakeRequestAsync(string kind, string words)");
        var branch = request[request.IndexOf("if (kind == AxTemplateApp.ReplaceRequest)", StringComparison.Ordinal)..];
        branch = branch[..branch.IndexOf("return;", StringComparison.Ordinal)];
        Assert.Contains("await ReplaceAsync(taken);", branch, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowFor(", branch, StringComparison.Ordinal);
    }
}

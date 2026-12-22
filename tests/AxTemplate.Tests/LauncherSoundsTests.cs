namespace AxTemplate.Tests;

/// <summary>
/// What the launcher's keys sound like where no window of axTemplate's is heard, read from the window's source, since no
/// test can paste into another program or press a hotkey: a template put in, by Enter in the launcher (SPEC.md TP-4.1)
/// or by Replace at once (TP-4.10), plays the sound of success the moment the paste key went out and never when nothing
/// was pasted (the maintainer's decision of 2026-12-21, "Yes, the same sound"); the search key pressed again while its
/// read runs (TP-4.9) is a press passed over, heard as the refused sound alone (his decision of the same day, "minimal
/// messages, never silence").
/// </summary>
[Trait("Holds", "events")]
public sealed class LauncherSoundsTests
{
    private static string Source() =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxTemplate", "LauncherForm.cs")).ReplaceLineEndings("\n");

    /// <summary>The body of the member that starts with <paramref name="start"/>, to its closing brace at four spaces.</summary>
    private static string Member(string source, string start, string end = "\n    }\n")
    {
        var at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, start);
        var body = source[at..];
        return body[..body.IndexOf(end, StringComparison.Ordinal)];
    }

    private const string Success = "() => EventDoor.Raise(EventKind.Succeeded)";

    [Fact]
    public void A_template_put_in_by_Enter_or_by_Replace_at_once_plays_the_sound_of_success_only_once_the_paste_was_sent()
    {
        var source = Source();
        // Both ways end in the one paste, each with the sound of success as what runs once the paste key went out.
        var putIn = Member(source, "private void PutIn(bool takeSelection, LineBreaks? breaks = null)", "\n    });\n");
        Assert.Contains(Success + ");", putIn[putIn.IndexOf("await PasteAsync(", StringComparison.Ordinal)..], StringComparison.Ordinal);
        var replace = Member(source, "private async Task ReplaceAsync(Taken taken)");
        // Replace at once's paste not made at the last moment is its one failure, with the check's own words.
        Assert.Contains(Success + ",\n            () => NothingReplaced(\"not put in, the paste was not made\", PlaceChanged));", replace[replace.IndexOf("await PasteAsync(", StringComparison.Ordinal)..], StringComparison.Ordinal);
        foreach (var body in new[] { putIn, replace })
        {
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(body, @"EventKind\.Succeeded"));
        }

        // The paste runs it after every way out that pastes nothing (a template that made no text, a clipboard that could
        // not be written), and after the one check of the last moment: the window still in front, then the paste key,
        // whose every key Windows took; never when that check fails.
        var paste = Member(source, "private async Task PasteAsync(");
        var ran = paste.IndexOf("sent?.Invoke();", StringComparison.Ordinal);
        var noText = paste.IndexOf("Log.Info(\"Nothing was pasted: the template made no text\");", StringComparison.Ordinal);
        Assert.True(noText > 0 && ran > noText);
        var clipboardFailed = paste.IndexOf("Log.Error(\"The clipboard could not be written: \"", StringComparison.Ordinal);
        Assert.True(clipboardFailed > 0 && ran > clipboardFailed);
        Assert.Equal("return;", paste[clipboardFailed..].Split('\n')[1].Trim());
        var check = paste.IndexOf("if (GetForegroundWindow() != target || !KeySender.SendCtrlV())", StringComparison.Ordinal);
        Assert.True(check > clipboardFailed && ran > check, "the clipboard written, then the window checked and the key sent, then the sound");
        var notMade = paste[check..ran];
        Assert.Contains("notSent();", notMade, StringComparison.Ordinal);
        Assert.Contains("return;", notMade, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(paste, @"KeySender\.SendCtrlV\("));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(paste, @"sent\?\.Invoke\(\)"));
    }

    /// <summary>The paste key says whether Windows took every key of it: SendInput's count against the keys given, and false when the door of axKit Tools sent none.</summary>
    [Fact]
    public void The_paste_key_says_whether_every_key_was_taken()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "KeySender.cs")).ReplaceLineEndings("\n");
        Assert.Contains("public static bool SendCtrlV() => Send(\"The paste's keys\",", source, StringComparison.Ordinal);
        var send = Member(source, "private static bool Send(string what, Input[] inputs)");
        var door = send.IndexOf("if (ToolDoor.Check(Door.SendToProgram) is not null)", StringComparison.Ordinal);
        var counted = send.IndexOf("if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length)", StringComparison.Ordinal);
        Assert.True(door > 0 && counted > door);
        Assert.Equal("return false;", send[door..counted].Split('\n').Select(line => line.Trim()).Single(line => line.StartsWith("return", StringComparison.Ordinal)));
        Assert.Equal("return false;", send[counted..].Split('\n').Select(line => line.Trim()).First(line => line.StartsWith("return", StringComparison.Ordinal)));
        Assert.EndsWith("return true;", send.TrimEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_search_key_pressed_while_its_read_runs_is_the_refused_sound_alone()
    {
        var key = Member(Source(), "protected override bool OnHotkey()");
        var passed = key[key.IndexOf("if (_searching)", StringComparison.Ordinal)..];
        passed = passed[..passed.IndexOf("return true;", StringComparison.Ordinal)];
        Assert.Contains("EventDoor.Raise(EventKind.Refused);", passed, StringComparison.Ordinal);
        foreach (var never in new[] { "Announce(", "SayOrNotify(", "ShowWindowInFront", "Do(" })
        {
            Assert.DoesNotContain(never, passed, StringComparison.Ordinal);
        }
    }
}

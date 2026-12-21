using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A background app's keys are registered before its window is made (docs/axStart/SPEC.md AS-1.1; the maintainer's
/// report of 2026-12-20: after a restart Ctrl+Shift+Space did nothing, since the key was registered only once the window
/// had its handle, about two seconds after the process started). Read in the sources: every window on the hotkey
/// window is made by a start that has read its settings and registered its keys first
/// (<c>HotkeyForm.RegisterAtStart</c>), and the window registers none as its handle is made, where it only takes them
/// over. What a press that came early is answered with is <c>HotkeyWindowTests</c>; that it is answered at all, a window
/// script's (tests/scripts/axStart/08-a-key-pressed-before-the-window.txt).
/// </summary>
[Trait("Holds", "keys")]
public sealed partial class HotkeyRegisteredFirstTests
{
    [Fact]
    public void The_window_registers_no_key_as_its_handle_is_made()
    {
        var created = WithoutComments(SourceTexts.Member("src/AxKit.Forms/HotkeyForm.cs", "protected override void OnHandleCreated(EventArgs e)", bodyOnly: true));

        foreach (var call in new[] { "RegisterKey(", "RegisterHotKey(", "Register(", ".Try(", "RegisterAtStart(" })
        {
            Assert.DoesNotContain(call, created, StringComparison.Ordinal);
        }

        // It takes over what the start registered.
        Assert.Contains("_keys = _startKeys ?? new KeyWindow();", created, StringComparison.Ordinal);
    }

    [Fact]
    public void The_start_marks_the_moment_the_apps_own_key_was_registered()
    {
        var start = WithoutComments(SourceTexts.Member("src/AxKit.Forms/HotkeyForm.cs", "public static void RegisterAtStart(", bodyOnly: true));

        var own = start.IndexOf("keys.Try(HotkeyId, settings.Key);", StringComparison.Ordinal);
        var mark = start.IndexOf("StartTimes.Mark(StartStage.Key);", StringComparison.Ordinal);
        Assert.True(own >= 0 && mark > own, "RegisterAtStart registers the app's own key, then marks the start's stage key");
    }

    [Fact]
    public void Every_hotkey_window_is_made_after_its_start_registered_its_keys()
    {
        var root = SourceTexts.RepositoryRoot();
        var sources = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(file => (File: file, Text: WithoutComments(File.ReadAllText(file).ReplaceLineEndings("\n"))))
            .ToList();
        var windows = sources.SelectMany(source => HotkeyWindowClass().Matches(source.Text).Select(match => match.Groups[1].Value)).ToList();
        Assert.Equal(["ClipForm", "HelpForm", "LauncherForm", "StartForm"], windows.Order(StringComparer.Ordinal));

        foreach (var window in windows)
        {
            var made = sources.Where(source => source.Text.Contains($"new {window}(", StringComparison.Ordinal)).ToList();
            Assert.True(made.Count == 1, $"{window} is made in one place, its app's start: {string.Join(", ", made.Select(source => source.File))}");
            var text = made[0].Text;
            var at = text.IndexOf($"new {window}(", StringComparison.Ordinal);
            var registered = text.LastIndexOf("HotkeyForm.RegisterAtStart(", at, StringComparison.Ordinal);
            var read = registered < 0 ? -1 : text.LastIndexOf(".Load(", registered, StringComparison.Ordinal);
            Assert.True(registered >= 0 && read >= 0, $"{window}'s start reads its settings, then registers its keys (HotkeyForm.RegisterAtStart), before it makes the window");
            Assert.DoesNotContain(".Load(", text[registered..at], StringComparison.Ordinal);
        }
    }

    /// <summary>The text with every line comment and doc comment taken out, so that a word in a comment counts for nothing.</summary>
    private static string WithoutComments(string text) => LineComment().Replace(text, string.Empty);

    [GeneratedRegex(@"//.*$", RegexOptions.Multiline)]
    private static partial Regex LineComment();

    [GeneratedRegex(@"class (\w+) : HotkeyForm\b")]
    private static partial Regex HotkeyWindowClass();
}

using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Tests;

/// <summary>
/// When a start plays the sound of a window opening (docs/axKit/SPEC.md AX-7.11a; <see cref="WindowOpening"/>): as
/// early as a window will show, and never for a start that shows nothing (one with --hidden, one that hands its paths
/// to an open window and ends). The rule is tested here; that the window base calls it, and only it, before the window
/// is made, is read off the sources, since a start cannot be run in a test.
/// </summary>
[Trait("Holds", "events")]
public sealed class WindowOpeningTests
{
    private static App AppOf(string verb) => Dispatch.OfVerb(verb)!;

    [Fact]
    public void A_plain_start_of_a_window_plays_it_before_the_window()
    {
        Assert.True(WindowOpening.AtStart(AppOf(Dispatch.AxDown), [], handsOver: false));
        Assert.True(WindowOpening.AtStart(AppOf(Dispatch.AxDown), ["notes.md"], handsOver: false));
        Assert.True(WindowOpening.AtStart(AppOf(Dispatch.AxTask), [], handsOver: false));
        Assert.True(WindowOpening.AtStart(AppOf(Dispatch.AxChatCloud), ["--hide-on-close"], handsOver: false));
        Assert.True(WindowOpening.AtStart(AppOf(Dispatch.AxMedia), ["--new", "song.mp3"], handsOver: false));

        // axTemplate's plain start is its browser; its test-run door --new makes a browser too.
        Assert.True(WindowOpening.AtStart(AppOf(Dispatch.AxTemplate), [], handsOver: false));
        Assert.True(WindowOpening.AtStart(AppOf(Dispatch.AxTemplate), ["--new", "words"], handsOver: false));
    }

    [Fact]
    public void A_start_that_shows_nothing_plays_nothing()
    {
        // At sign-in, and a conversation kept ready in the background.
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxChatCloud), ["--hidden"], handsOver: false));
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxTemplate), ["--hidden"], handsOver: false));
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxStart), ["--hidden"], handsOver: false));

        // A second start that hands its paths to the open window and ends: that window plays it as it comes up.
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxMedia), ["song.mp3"], handsOver: true));
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxPreview), ["notes.txt"], handsOver: true));
    }

    [Fact]
    public void A_hotkey_window_plays_it_where_its_one_copy_is_settled()
    {
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxStart), [], handsOver: false));
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxClip), [], handsOver: false));
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxHelp), [], handsOver: false));
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxTemplate), ["--launcher"], handsOver: false));
        Assert.False(WindowOpening.AtStart(AppOf(Dispatch.AxTemplate), ["--search", "words"], handsOver: false));
    }

    [Fact]
    public void Only_an_app_that_keeps_one_window_hands_over_and_only_with_a_path_and_no_new()
    {
        Assert.True(WindowOpening.MayHandOver(AppOf(Dispatch.AxMedia), ["song.mp3"]));
        Assert.True(WindowOpening.MayHandOver(AppOf(Dispatch.AxMedia), ["--add", "song.mp3"]));
        Assert.True(WindowOpening.MayHandOver(AppOf(Dispatch.AxPreview), ["notes.txt"]));
        Assert.False(WindowOpening.MayHandOver(AppOf(Dispatch.AxMedia), []));
        Assert.False(WindowOpening.MayHandOver(AppOf(Dispatch.AxMedia), ["--new", "song.mp3"]));
        Assert.False(WindowOpening.MayHandOver(AppOf(Dispatch.AxDown), ["notes.md"]));
        Assert.Equal(["axPreview", "axMedia"], Dispatch.Apps.Where(app => app.KeepsOneWindow).Select(app => app.Name));
    }

    /// <summary>Every app states its window's type, the one components.json gives it (ComponentsTests holds the two to each other).</summary>
    [Fact]
    public void Every_app_has_a_window_type()
    {
        Assert.All(Dispatch.Apps, app => Assert.NotNull(app.Window));
        Assert.Equal(["axStart", "axClip", "axHelp"], Dispatch.Apps.Where(app => app.Window == WindowType.Hotkey).Select(app => app.Name));
    }

    /// <summary>
    /// The window base plays the start's opening by the rule above and nowhere else: <c>AppHost.Run</c> asks
    /// <see cref="WindowOpening.AtStart"/> before it calls the app's window, and <c>AppHost.OneCopy</c> plays a hotkey
    /// window's only when its start is not hidden. A start that shows nothing so raises nothing.
    /// </summary>
    [Fact]
    public void The_window_base_raises_nothing_for_a_start_that_shows_nothing()
    {
        var host = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AppHost.cs")).ReplaceLineEndings("\n");
        var run = host.IndexOf("public static void Run(", StringComparison.Ordinal);
        var asked = host.IndexOf("OpeningAtStart(name, args);", run, StringComparison.Ordinal);
        var window = host.IndexOf("window(args)", run, StringComparison.Ordinal);
        Assert.True(run >= 0 && asked > run && window > asked, "AppHost.Run asks for the opening before it calls the app's window");
        Assert.Contains("if (WindowOpening.AtStart(app, args, handsOver))", host, StringComparison.Ordinal);
        Assert.Contains("if (!hidden)\n        {\n            PlayOpening(name, WindowType.Hotkey);", host, StringComparison.Ordinal);

        // The door's call at a start is made in these two places alone, through PlayOpening, each with the app's name
        // for its own figure.
        Assert.Equal(1, Count(host, "EventDoor.WindowOpenedAtStart("));
        Assert.Equal(1, Count(host, "PlayOpening(app.Name, app.Window, markPlayed)"));
        Assert.Equal(1, Count(host, "PlayOpening(name, WindowType.Hotkey)"));
        var forms = Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.EndsWith("AppHost.cs", StringComparison.Ordinal) && !file.EndsWith("EventDoor.cs", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file).Contains("WindowOpenedAtStart(", StringComparison.Ordinal))
            .ToList();
        Assert.Empty(forms);
    }

    [Fact]
    public void A_window_that_starts_an_app_plays_the_mark_and_tells_the_new_process_in_its_environment()
    {
        var root = SourceTexts.RepositoryRoot();
        var menu = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "WindowMenu.cs"));
        var host = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AppHost.cs"));

        // The one place that starts an app asks the same question the new process asks, plays the mark alone and says so
        // in the child's own environment; the child takes the word out of its environment at once and plays the figure alone.
        Assert.Contains("WindowOpening.AtStart(app, arguments, handsOver)", menu, StringComparison.Ordinal);
        Assert.Contains("EventDoor.WindowOpened(null, null);", menu, StringComparison.Ordinal);
        Assert.Contains("info.Environment[WindowOpening.MarkPlayedVariable] = \"1\";", menu, StringComparison.Ordinal);
        Assert.Contains("info.Environment.Remove(WindowOpening.MarkPlayedVariable);", menu, StringComparison.Ordinal);
        Assert.Contains("Environment.SetEnvironmentVariable(WindowOpening.MarkPlayedVariable, null);", host, StringComparison.Ordinal);
        Assert.True(menu.IndexOf("PlayMarkForStart(verb, arguments))", StringComparison.Ordinal) < menu.IndexOf("return Process.Start(info);", StringComparison.Ordinal), "the mark is played before the process exists");
    }

    [Fact]
    public void The_mark_is_played_only_where_the_new_process_will_play_its_figure()
    {
        var axCalc = Dispatch.Of(Dispatch.AxCalc);
        var axStart = Dispatch.Of(Dispatch.AxStart);

        // What the starter asks is what the new process asks: a window app plays, a hotkey app and a hidden start do not.
        Assert.True(WindowOpening.AtStart(axCalc, [], handsOver: false));
        Assert.False(WindowOpening.AtStart(axStart, [], handsOver: false));
        Assert.False(WindowOpening.AtStart(axCalc, [WindowOpening.Hidden], handsOver: false));
        Assert.False(WindowOpening.AtStart(axCalc, [], handsOver: true));
        Assert.Equal("AXKIT_OPENING_MARK_PLAYED", WindowOpening.MarkPlayedVariable);
    }

    private static int Count(string text, string what)
    {
        var count = 0;
        for (var at = text.IndexOf(what, StringComparison.Ordinal); at >= 0; at = text.IndexOf(what, at + what.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}

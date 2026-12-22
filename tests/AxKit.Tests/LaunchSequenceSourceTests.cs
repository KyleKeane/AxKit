using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The launch sequence (docs/axKit/framework.md FW-6.5; security record SR-104), read from the sources, since no test can
/// press a system-wide key nor take another program's selection: every app that starts with the selection of the program
/// in front goes through <c>AxKit.Forms/LaunchSelection</c> (the window in front noted, the one take read, the line made
/// by <c>LaunchText</c>) and puts the line in its first field through its one function; no app reads the selection
/// another way; the sequence refuses a shown window, a test run and a window of its own process, takes every failure for
/// no selection, and logs no text. axTemplate's launcher alone keeps a take of its own, named here with its reason.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed class LaunchSequenceSourceTests
{
    /// <summary>
    /// The apps of the launch sequence, the one list: each with the file whose start takes the selection, the calls of the
    /// sequence it makes there, the file of its one function that makes the line its own, and that function's call of
    /// <c>LaunchText.From</c>. A new app joins here and in its specification in the same change.
    /// </summary>
    private static readonly (string App, string Start, string[] Calls, string Cleaning, string CleaningCall)[] Apps =
    [
        ("axStart", "src/AxStart/StartForm.cs", ["LaunchSelection.FrontToTakeFrom(Visible)", "LaunchSelection.TakeAsync(front)", "ProgramMatch.SearchFrom(selection)"],
            "src/AxStart.Core/ProgramMatch.cs", "public static string SearchFrom(string? selection) => LaunchText.From(selection);"),
        ("axTask", "src/AxTask/AxTaskApp.cs", ["LaunchSelection.FrontToTakeFrom(shown: false)", "LaunchSelection.Take(back)"],
            "src/AxTask.Core/QuickTask.cs", "public static string TitleFrom(string? selection) => LaunchText.From(selection, ItemFiles.MaxStem);"),
    ];

    /// <summary>
    /// The one place that reads another program's text in hand its own way, and why: axTemplate's launcher, whose search
    /// keeps the text's place in its field for Put in to replace it there after its one check, and whose Replace at once
    /// and New template take the word at the caret too (docs/axTemplate/SPEC.md TP-4.9 to TP-4.11, SR-104).
    /// </summary>
    private const string OwnTake = "src/AxTemplate/LauncherForm.cs";

    private static string Root => SourceTexts.RepositoryRoot();

    private static string Read(string file) => File.ReadAllText(Path.Combine(Root, file.Replace('/', Path.DirectorySeparatorChar))).ReplaceLineEndings("\n");

    /// <summary>Every C# file of src by its path from the root, bin and obj left out, with its text, comment lines taken out.</summary>
    private static List<(string File, string Code)> Sources()
    {
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Root, path).Replace(separator, '/'))
            .Where(file => !file.Contains("/obj/", StringComparison.Ordinal) && !file.Contains("/bin/", StringComparison.Ordinal))
            .Select(file => (file, string.Join("\n", Read(file).Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)))))
            .ToList();
    }

    [Fact]
    public void Every_app_of_the_sequence_takes_through_it_and_makes_the_line_its_own_by_one_function()
    {
        foreach (var (app, start, calls, cleaning, cleaningCall) in Apps)
        {
            var text = Read(start);
            foreach (var call in calls)
            {
                Assert.True(text.Contains(call, StringComparison.Ordinal), $"{app}: {start} does not call {call}");
            }

            Assert.True(Read(cleaning).Contains(cleaningCall, StringComparison.Ordinal), $"{app}: {cleaning} does not make its line by LaunchText.From");
        }

        // Each app's first field comes up with the line selected whole, so that typing replaces it. axTask: the form in
        // its Title, selected exactly when a title was taken (TK-10.2).
        Assert.Contains("ItemDocument.TitleField, selectContents: quick.Title.Length > 0);", Read("src/AxTask/TaskForm.QuickAdd.cs"), StringComparison.Ordinal);

        // axStart: the words marked to be selected before the window shows, and selected whole as it shows (PrepareShowing)
        // or at once when it had the focus already (AS-4.5).
        var taken = SourceTexts.Member("src/AxStart/StartForm.cs", "private void ShowTaken(string? selection)");
        var marked = taken.IndexOf("_selectTaken = true;", StringComparison.Ordinal);
        var shown = taken.IndexOf("ShowWindowInFront(words, said: null);", StringComparison.Ordinal);
        Assert.True(marked > 0 && shown > marked && taken.IndexOf("SearchField.SelectAll();", shown, StringComparison.Ordinal) > shown);
        var showing = SourceTexts.Member("src/AxStart/StartForm.cs", "protected override void PrepareShowing(Rectangle area, bool keepText)");
        var asked = showing.IndexOf("if (_selectTaken)", StringComparison.Ordinal);
        Assert.True(asked > 0 && showing.IndexOf("SearchField.SelectAll();", asked, StringComparison.Ordinal) > asked);
    }

    [Fact]
    public void Only_the_apps_of_the_list_use_the_sequence_and_none_reads_the_selection_another_way()
    {
        var starts = Apps.Select(app => app.Start).ToHashSet(StringComparer.Ordinal);
        foreach (var (file, code) in Sources())
        {
            if (file == "src/AxKit.Forms/LaunchSelection.cs")
            {
                continue;
            }

            if (Regex.IsMatch(code, @"LaunchSelection\.(Take|TakeAsync|FrontToTakeFrom)\("))
            {
                Assert.True(starts.Contains(file), $"{file} uses the launch sequence and is not in its list: add the app to Apps and to its specification");
            }

            // The one take is the sequence's alone.
            Assert.False(Regex.IsMatch(code, @"SelectionInFront\.Of\("), $"{file} reads the selection past the launch sequence");
            if (file is "src/AxKit.Forms/SelectionInFront.cs" or "src/AxKit.Forms/FocusedText.cs" or OwnTake)
            {
                continue;
            }

            // No other reader of another program's text in hand, and no copy key to take it.
            foreach (var never in new[] { "FocusedText.InHand(", "FocusedText.SelectedText", "KeySender.SendCtrlC(" })
            {
                Assert.False(code.Contains(never, StringComparison.Ordinal), $"{file} takes the text in hand another way: {never}");
            }
        }
    }

    [Fact]
    public void The_window_taken_from_is_none_while_shown_in_a_test_run_or_of_this_process()
    {
        var front = SourceTexts.Member("src/AxKit.Forms/LaunchSelection.cs", "public static nint FrontToTakeFrom(bool shown)");
        var refused = front.IndexOf("if (shown || AutomationEnvironment.Requested)", StringComparison.Ordinal);
        var asked = front.IndexOf("User32.GetForegroundWindow()", StringComparison.Ordinal);
        Assert.True(refused > 0 && asked > refused);
        Assert.Contains("return owner == (uint)Environment.ProcessId ? 0 : front;", front, StringComparison.Ordinal);
    }

    [Fact]
    public void The_read_is_the_one_take_any_failure_is_no_selection_and_the_line_is_made_at_once()
    {
        foreach (var (signature, read) in new[]
        {
            ("public static async Task<string> TakeAsync(nint front)", "return LaunchText.From(await Task.Run(() => SelectionInFront.Of(front)));"),
            ("public static string Take(nint front)", "return LaunchText.From(SelectionInFront.Of(front));"),
        })
        {
            var take = SourceTexts.Member("src/AxKit.Forms/LaunchSelection.cs", signature);
            var none = take.IndexOf("if (front == 0)", StringComparison.Ordinal);
            var at = take.IndexOf(read, StringComparison.Ordinal);
            var caught = take.IndexOf("catch (Exception ex)", StringComparison.Ordinal);
            Assert.True(none > 0 && at > none && caught > at, signature);
            Assert.Contains("return string.Empty;", take[caught..], StringComparison.Ordinal);
        }
    }

    /// <summary>The sequence's log says that a read failed, by the exception's kind alone: every log call of the file is fixed words.</summary>
    [Fact]
    public void The_sequence_logs_no_text()
    {
        var calls = Regex.Matches(Read("src/AxKit.Forms/LaunchSelection.cs"), @"\bLog\.\w+\([^;]*;").Select(match => match.Value).ToList();
        Assert.NotEmpty(calls);
        Assert.All(calls, call => Assert.Matches(@"^Log\.Info\(""[^""]*""( \+ ex\.GetType\(\)\.Name)?\);$", call));
    }
}

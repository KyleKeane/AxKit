using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// What a hotkey window gives as a Windows notification (docs/axKit/SPEC.md AX-7.3e, <c>EventDoor.SayOrNotify</c>)
/// stays in Windows' notification centre with its time, so it is only ever a fixed sentence of the window's: never a
/// text the user had in hand, a template's name or text, a path, a reason Windows gave, or a sensitive app's name.
/// Every caller of the door's <c>SayOrNotify</c> in <c>src</c> is listed here with the argument a notification gives
/// (the third, or the fourth of the form whose window in front says other words), and each is held to this list of
/// constants. A new caller, or a new sentence, joins the list in the same commit, after it is checked to be fixed.
/// The rule nearest to it is <c>user-privacy</c> (docs/axKit/rules.json): what the user wrote or keeps private reaches
/// no record unasked, and the notification centre is one.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed class NotifiedWordsTests
{
    /// <summary>Each file that calls the door's <c>SayOrNotify</c>, with the arguments its notifications may give.</summary>
    private static readonly Dictionary<string, string[]> Allowed = new(StringComparer.Ordinal)
    {
        ["src/AxHelp/HelpForm.cs"] = ["Conversation.NotStarted", "ScreenshotWindow.Notified(refused)", "ScreenshotWindow.NotTaken"],
        ["src/AxKit.Forms/AiHelpFlow.cs"] = ["AiSettings.WorkingFolderNotMade"],
        ["src/AxStart/StartForm.cs"] = ["StartSettings.AddTaskNotStarted"],
        // NothingReplaced's words: held below to its callers' constants.
        ["src/AxTemplate/LauncherForm.cs"] = ["words"],
    };

    /// <summary>The constants axTemplate's NothingReplaced may be given, each a fixed sentence of LauncherForm's own.</summary>
    private static readonly string[] LauncherSentences = ["NoTextTaken", "NoMatchingTemplate", "SeveralMatch", "MakesNoText", "PlaceChanged"];

    [Fact]
    public void Every_notification_of_a_hotkey_window_is_a_fixed_sentence_of_the_list()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal) || relative == "src/AxKit.Forms/EventDoor.cs")
            {
                continue;
            }

            var source = File.ReadAllText(path);
            foreach (Match call in Regex.Matches(source, @"\bSayOrNotify\((?<arguments>[^;]*)\);"))
            {
                var arguments = Arguments(call.Groups["arguments"].Value);
                Assert.True(arguments.Count is 3 or 4, $"{relative}: SayOrNotify with {arguments.Count} arguments");
                if (!found.TryGetValue(relative, out var notified))
                {
                    found[relative] = notified = [];
                }

                notified.Add(arguments[^1]);
            }
        }

        Assert.Equal(Allowed.Keys.Order(StringComparer.Ordinal), found.Keys.Order(StringComparer.Ordinal));
        foreach (var (file, notified) in found)
        {
            foreach (var argument in notified)
            {
                Assert.True(Allowed[file].Contains(argument), $"{file}: a notification gives {argument}, which is not on the list of fixed sentences");
            }

            // The list stays current: every entry is still a caller's.
            foreach (var argument in Allowed[file])
            {
                Assert.Contains(argument, notified);
            }
        }
    }

    [Fact]
    public void The_launchers_notified_words_are_its_own_fixed_sentences()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxTemplate", "LauncherForm.cs"));
        // Its calls end in ");" (or "));" in a lambda's call); its definition opens a brace first and is not matched.
        var calls = Regex.Matches(source, @"\bNothingReplaced\((?<arguments>[^;{]*?)\)\)?;")
            .Select(call => Arguments(call.Groups["arguments"].Value))
            .ToList();
        Assert.NotEmpty(calls);
        foreach (var arguments in calls)
        {
            Assert.Equal(2, arguments.Count);
            Assert.Contains(arguments[1], LauncherSentences);
        }

        foreach (var name in LauncherSentences)
        {
            Assert.Matches($@"private const string {name} = ""[^""{{}}]+"";", source);
        }
    }

    /// <summary>The arguments of a call, split at the commas outside parentheses and quotes, each with its blanks collapsed.</summary>
    private static List<string> Arguments(string text)
    {
        var arguments = new List<string>();
        var depth = 0;
        var start = 0;
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            if (quoted)
            {
                quoted = text[i] != '"';
                continue;
            }

            switch (text[i])
            {
                case '"':
                    quoted = true;
                    break;
                case '(':
                    depth++;
                    break;
                case ')':
                    depth--;
                    break;
                case ',' when depth == 0:
                    arguments.Add(Collapse(text[start..i]));
                    start = i + 1;
                    break;
            }
        }

        arguments.Add(Collapse(text[start..]));
        return arguments;
    }

    private static string Collapse(string text) => Regex.Replace(text.Trim(), @"\s+", " ");
}

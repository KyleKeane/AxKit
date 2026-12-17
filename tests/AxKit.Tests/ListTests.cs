using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// Every list the user moves through is the bundle's <c>AxKit.Forms/AxKitList</c> (docs/axKit/SPEC.md AX-8.6), which has
/// type-to-find with Shift backwards and the edge earcon built in, so that a new app gets them by making the list and
/// nothing else. Read off the sources: a plain <c>ListBox</c> made in an app fails here, unless it is one of the lists
/// below that never take a typed letter, each with its reason.
/// </summary>
[Trait("Holds", "accessibility")]
public sealed class ListTests
{
    /// <summary>The plain list boxes allowed, by file, with why.</summary>
    private static readonly IReadOnlyDictionary<string, string> Allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // The lists under a field that keeps the caret (the hotkey windows' matches, the command palette's) are
        // the bundle's list too, in its mode for that (AxKitList.Field, framework FW-4.12).
        // The one exception: the control area's list (axChatCloud D33), whose letters are keys, never a search. On a
        // screen they are the screen's own keys (d to discard); on Claude's question every character typed but Space
        // reads the question again and none jumps to an answer, its number, y or n included (the maintainer's word of
        // 2026-11-26: "every key reads the question"), since the user who types there has lost the question, not
        // looked for an answer.
        [Path.Combine("src", "AxKit.Forms", "ControlArea.cs")] = "letters are keys: a screen's keys, an answer's key, or on Claude's question every key reads it again",
    };

    [Fact]
    public void Every_list_a_user_types_in_is_the_bundles_list()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || Allowed.ContainsKey(relative))
            {
                continue;
            }

            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                // "ListBox _list = new()", "ListBox list = new()", "ListBox Matches { get; } = new()", "new ListBox()",
                // "new CheckedListBox { … }": a plain list box made.
                if (Regex.IsMatch(line, @"\b(?:Checked)?ListBox\s+\w+\s*(?:\{\s*get;\s*\}\s*)?=\s*new\b|\bnew\s+(?:Checked)?ListBox\s*[({]"))
                {
                    offenders.Add($"{relative}:{number}: {line.Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A plain ListBox where the bundle's AxKitList belongs (type-to-find and the edge earcon, AX-8.6): " + string.Join("; ", offenders));
    }

    /// <summary>
    /// AX-7.14: the last word after a burst of arrows is the row the list rests on, in every list. Every class of the
    /// sources that is a list box (the bundle's list, the control area's two lists, which cannot derive from it) holds
    /// a <c>RestingRow</c> of its own, or derives from the bundle's list; a list class without one fails here.
    /// </summary>
    [Fact]
    public void Every_list_class_says_its_resting_row_after_a_burst()
    {
        var root = SourceTexts.RepositoryRoot();
        var classes = new List<string>();
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            foreach (Match match in Regex.Matches(text, @"class\s+(\w+)(?:\([^)]*\))?\s*:\s*(?:Checked)?ListBox\b"))
            {
                classes.Add(match.Groups[1].Value);
                // The class's own body, to the next class of the file: it makes its own RestingRow.
                var next = text.IndexOf(" class ", match.Index + match.Length, StringComparison.Ordinal);
                var body = next < 0 ? text[match.Index..] : text[match.Index..next];
                if (!body.Contains("new RestingRow(", StringComparison.Ordinal))
                {
                    offenders.Add($"{relative}: {match.Groups[1].Value}");
                }
            }
        }

        Assert.Equal(["AreaCheckedList", "AreaList", "AxKitList"], classes.Order(StringComparer.Ordinal));
        Assert.True(offenders.Count == 0, "A list without its resting row after a burst (RestingRow, AX-7.14): " + string.Join("; ", offenders));
    }

    /// <summary>
    /// AX-7.14, the held-up window: a key that waited for the window marks its burst, and at rest the list says its
    /// row in axKit's own words, which NVDA cannot drop as it drops the focus event of a row it already holds. The
    /// three places of it: the wait read where the key is the thread's last message (the resting row's own
    /// <c>KeyTaken</c>, which <c>KeyBegins</c> calls for the control area's lists and the bundle's list calls as the
    /// key arrives), and the row said after the focus event.
    /// </summary>
    [Fact]
    public void A_list_says_its_resting_row_itself_after_a_key_that_waited_for_the_window()
    {
        var root = SourceTexts.RepositoryRoot();
        var resting = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "RestingRow.cs"));
        Assert.Contains("KeyWait.HeldUp(User32.GetMessageTime(), Environment.TickCount)", resting, StringComparison.Ordinal);
        Assert.Matches(@"public void KeyBegins\(\)\s*\{\s*_inKey\+\+;\s*KeyTaken\(\);", resting);
        Assert.Contains("EventDoor.SayOn(EventKind.Landed, _list, row, true);", resting, StringComparison.Ordinal);
        var list = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitList.cs"));
        Assert.Matches(@"Resting\.KeyTaken\(\);\s*_userKey\+\+;\s*try\s*\{\s*return base\.PreProcessMessage", list);
    }
}

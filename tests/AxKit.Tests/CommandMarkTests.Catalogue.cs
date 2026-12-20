using System.Text.RegularExpressions;
using AxAutomate.Core;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The catalogue of what the user can do and what axKit Tools may do (docs/axKit/mcp.md MC-7.0, *The catalogue*; the
/// maintainer, 2026-12-20: what he can do and what the tools can do kept in parity, catalogued and held mechanically).
/// Read off the sources: every key with no menu item states its kind (moves, reads or acts), a key that acts has a menu
/// command of its window that does the same unless it stands in <see cref="ActsWithoutCommand"/> with why, and every
/// command withheld from axKit Tools names its reason from <see cref="WithheldReason"/>. And the inventory the window runs
/// write carries them: a row the tools may not run says why, a key alone says what it does.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed partial class CommandMarkTests
{
    /// <summary>
    /// The keys that act with no menu command of their window that does the same, by file and label as written (a
    /// literal without its quotes, or the expression), each with why it has none. Nothing here is reachable by axKit
    /// Tools: a key alone never is (<see cref="WithheldReason.KeyAlone"/>). A command added for one would be a new way
    /// in for the tools, which the maintainer decides.
    /// </summary>
    private static readonly (string File, string Label, string Why)[] ActsWithoutCommand =
    [
        ("CalcForm.cs", "Clear the field", "empties what the user typed in the field; Actions has no item for it, and a tool fills no window field (AC-6.3)"),
        ("ChatForm.cs", "Remove the kept conversation: Delete in Open a conversation's list", "a key of the list that stands in the field's place, on the conversation the list is on; no menu reaches a row of that list, and axChatLocal is a sensitive app"),
        ("FileForm.cs", "Go to the folder typed", "Enter in the address field, on what was typed there; Navigation, Go to folder... is the menu's way, a path a tool's run hands in (TakesPath)"),
        ("FileForm.cs", "Add to or remove from Bookmarks", "Ctrl+Space in the address field, on the place its text names (ToggleAddressBookmark); Context's item does the same to the entry in the list, and the bookmarks are a setting the tools never change"),
        ("ConsoleForm.Field.cs", "SendFieldName", "Ctrl+Enter in the field, through the field's hold (AX-6.4); the app's menu sends the same field by its own item (axChatCloud's Send, axTerminal's Run)"),
        ("ConversationForm.Signals.cs", "Background music on or off", "flips the setting the Options toggle holds (CreateMusicItem), a setting the tools never change"),
        ("ItemForm.Arrange.cs", "Clear the filter", "Options, Filter... with an empty field clears it as well"),
        ("ItemForm.Order.cs", "ItemKeys.Moves.First(move => move.Key == key).Name", "the moves of a row in its list; an app's menu items for them only show the keys (TaskForm.Order.cs)"),
        ("ItemForm.cs", "The next value of the field", "Right on a field of the detail pane, the field's next value; the field's form (Change...) sets any value"),
        ("ItemForm.cs", "The previous value of the field", "Left on a field of the detail pane, the field's previous value; the field's form (Change...) sets any value"),
        ("TextEditorForm.Viewer.cs", "Copy the detail's value", "Ctrl+C on a line of the viewer's details pane; the pane has no menu, and a copy writes the user's clipboard"),
        ("TextEditorForm.Viewer.cs", "Open the detail", "Enter on the Folder line of the viewer's details pane; Session, Show current file in opens the same folder"),
        ("MCPForm.cs", "Read the resource", "Enter on a resource, which may ask for its address; Context's Call, or fetch the prompt is the menu's way for tools and prompts"),
        ("PassForm.cs", "Unlock", "Enter on a locked window: the master password in a hidden field, which nothing of axKit Tools fills"),
        ("TaskForm.Actions.cs", "name", "the list's action keys; Context, Actions of this list runs each action by its name (RunActionNamed), withheld where its form has a hidden field"),
        ("TaskForm.cs", "Open the file in axJSON", "Enter on a file that does not read as an item; Context, Open in axJSON (OpenInAxJson) opens the same file"),
    ];

    /// <summary>The calls that bind a key with no menu item: the window base's, and the item window's forwarders.</summary>
    private static readonly Regex Binding = new(@"(?<![\w.])(AddKey|Shared|shared)\(", RegexOptions.Compiled);

    [Fact]
    public void Every_key_alone_states_its_kind()
    {
        var missing = new List<string>();
        var seen = 0;
        foreach (var (relative, text) in WindowFiles())
        {
            foreach (Match call in Binding.Matches(text))
            {
                var after = text[(call.Index + call.Length)..].TrimStart();
                var head = text[..call.Index].TrimEnd();
                // The declarations themselves, and the forwarders' parameter.
                if (head.EndsWith("void", StringComparison.Ordinal) || head.EndsWith("Command>", StringComparison.Ordinal) || after.StartsWith("KeyKind kind", StringComparison.Ordinal))
                {
                    continue;
                }

                seen++;
                if (!after.StartsWith("KeyKind.", StringComparison.Ordinal) && !after.StartsWith("kind,", StringComparison.Ordinal))
                {
                    missing.Add($"{relative}:{LineOf(text, call.Index)}");
                }
            }
        }

        Assert.True(missing.Count == 0, "A key with no menu item without its kind (AxKit.Core/KeyKind: moves, reads or acts): " + string.Join("; ", missing));
        Assert.True(seen >= 100, $"Only {seen} keys alone were found in the sources: the test has gone blind to how they are bound.");
    }

    [Fact]
    public void A_key_that_acts_has_a_command_of_its_window_that_does_the_same()
    {
        var files = WindowFiles().ToList();
        var without = new List<string>();
        var listed = new HashSet<(string, string)>();
        var acts = 0;
        foreach (var (relative, text) in files)
        {
            foreach (Match call in Binding.Matches(text))
            {
                var after = call.Index + call.Length;
                while (char.IsWhiteSpace(text[after]))
                {
                    after++;
                }

                if (string.CompareOrdinal(text, after, "KeyKind.Acts", 0, 12) != 0)
                {
                    continue;
                }

                acts++;
                var argument = text[(text.IndexOf(',', after) + 1)..].TrimStart();
                var file = Path.GetFileName(relative);
                // The window's own files, or, for a shared piece, every window's: an app's menu item shows the shared key.
                var folder = Path.GetDirectoryName(relative)!;
                var scope = files.Where(one => Path.GetFileName(folder) == "AxKit.Forms" || Path.GetDirectoryName(one.Relative) == folder).Select(one => one.Text).ToList();
                if (argument.StartsWith("new Command(", StringComparison.Ordinal))
                {
                    var arguments = Arguments(argument, "new Command(".Length - 1);
                    var label = arguments[0].Trim('"');
                    var run = Run(arguments[2]);
                    if (scope.Any(source => MenuRuns(source).Contains(run)))
                    {
                        continue;
                    }

                    if (ActsWithoutCommand.Any(one => one.File == file && one.Label == label))
                    {
                        listed.Add((file, label));
                        continue;
                    }

                    without.Add($"{relative}:{LineOf(text, call.Index)}: {label} ({arguments[2].Trim()})");
                }
                else
                {
                    // A command of the menu bound again on a further key: "_redo with { Key = ... }".
                    var name = Regex.Match(argument, @"^(\w+)\s+with\b").Groups[1].Value;
                    if (name.Length == 0 || !scope.Any(source => Regex.IsMatch(source, $@"\bAdd\(\w+,\s*{name}\)")))
                    {
                        without.Add($"{relative}:{LineOf(text, call.Index)}: {argument.Split('\n')[0].Trim()}");
                    }
                }
            }
        }

        Assert.True(without.Count == 0, "A key that acts with no menu command of its window that does the same (docs/axKit/mcp.md MC-7.0, the catalogue): give the window that command beside its neighbours, withheld unless a neighbour of its kind is reachable today, or put the key in ActsWithoutCommand with why. " + string.Join("; ", without));
        var stale = ActsWithoutCommand.Where(one => !listed.Contains((one.File, one.Label))).Select(one => $"{one.File}: {one.Label}").ToList();
        Assert.True(stale.Count == 0, "ActsWithoutCommand names a key that no longer acts alone (it has its command now, or is gone): take it off the list. " + string.Join("; ", stale));
        Assert.True(acts >= 20, $"Only {acts} keys that act were found in the sources: the test has gone blind to how they are bound.");
    }

    [Fact]
    public void Every_withheld_command_names_its_reason()
    {
        var names = Enum.GetNames<WithheldReason>().ToHashSet(StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.Ordinal);
        var wrong = new List<string>();
        foreach (var (relative, text) in SourceFiles())
        {
            foreach (Match call in Regex.Matches(text, @"\bNeverForAxKitTools\("))
            {
                if (text[..call.Index].TrimEnd().EndsWith("ToolStripMenuItem", StringComparison.Ordinal))
                {
                    continue;
                }

                var why = Arguments(text, call.Index + call.Length - 1)[^1];
                var member = Regex.Match(why, @"^WithheldReason\.(\w+)$");
                if (!member.Success || !names.Contains(member.Groups[1].Value))
                {
                    wrong.Add($"{relative}:{LineOf(text, call.Index)}: {why}");
                    continue;
                }

                used.Add(member.Groups[1].Value);
            }

            foreach (Match named in Regex.Matches(text, @"\bWithheldReason\.(\w+)"))
            {
                if (relative.EndsWith("CommandListing.cs", StringComparison.Ordinal))
                {
                    used.Add(named.Groups[1].Value);
                }
            }
        }

        Assert.True(wrong.Count == 0, "A command withheld from axKit Tools without its reason, one member of AxKit.Core/WithheldReason: " + string.Join("; ", wrong));
        var unused = names.Except(used).Order(StringComparer.Ordinal).ToList();
        Assert.True(unused.Count == 0, "A reason of WithheldReason that no withholding gives: take it off the list, which holds the code's reasons alone. " + string.Join(", ", unused));
    }

    [Fact]
    public void The_inventorys_rows_say_why_a_tool_may_not_run_them_and_what_a_key_alone_does()
    {
        var root = SourceTexts.RepositoryRoot();
        var inventory = CommandInventory.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "window-commands.json")));
        var reasons = Enum.GetValues<WithheldReason>().Select(CommandCatalogue.Id).ToHashSet(StringComparer.Ordinal);
        var kinds = Enum.GetValues<KeyKind>().Select(CommandCatalogue.Id).ToHashSet(StringComparer.Ordinal);
        var texts = Enum.GetValues<TextTaken>().Select(CommandCatalogue.Id).ToHashSet(StringComparer.Ordinal);
        var wrong = new List<string>();
        foreach (var app in inventory)
        {
            foreach (var row in app.Commands)
            {
                var name = $"{app.App}: {row.Label}{(row.Menu.Length > 0 ? ", " + row.Menu : string.Empty)}";
                if (row.Ai ? row.Withheld.Length > 0 : !reasons.Contains(row.Withheld))
                {
                    wrong.Add($"{name} has withheld \"{row.Withheld}\" with ai {row.Ai.ToString().ToLowerInvariant()}");
                }

                if (row.KeyOnly ? !kinds.Contains(row.KeyKind) : row.KeyKind.Length > 0)
                {
                    wrong.Add($"{name} has keyKind \"{row.KeyKind}\"");
                }

                if (!texts.Contains(row.Text))
                {
                    wrong.Add($"{name} has text \"{row.Text}\"");
                }
            }
        }

        Assert.True(wrong.Count == 0, "A row of docs/axKit/window-commands.json without the catalogue's words (a row the tools may not run names its reason, a key alone its kind): write the inventory anew with the runner's --inventory write (docs/axKit/automation.md). " + string.Join("; ", wrong));
    }

    /// <summary>Every source of <c>src</c>, by its path from the repository's root, with its text.</summary>
    private static IEnumerable<(string Relative, string Text)> SourceFiles()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (!relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                yield return (relative, File.ReadAllText(file).ReplaceLineEndings("\n"));
            }
        }
    }

    /// <summary>The sources of the window projects alone: a <c>.Core</c> project binds no key (it has no <c>Command</c>), and a method of its own may be named <c>Shared</c>.</summary>
    private static IEnumerable<(string Relative, string Text)> WindowFiles() =>
        SourceFiles().Where(source => !source.Relative.Split(Path.DirectorySeparatorChar)[1].EndsWith(".Core", StringComparison.Ordinal));

    /// <summary>What every menu command of a source runs, as <see cref="Run"/> writes it: a <c>new Command</c> that is not a key alone, an <c>Item(...)</c> and a <c>new ToolStripMenuItem(text, null, (_, _) =&gt; ...)</c>.</summary>
    private static HashSet<string> MenuRuns(string text)
    {
        var runs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (at, _) in Commands(text))
        {
            var before = text[..at].TrimEnd();
            if (Regex.IsMatch(before, @"(?:AddKey|Shared|shared)\(\s*(?:KeyKind\.\w+|kind)\s*,$"))
            {
                continue;
            }

            var arguments = Arguments(text, at + "new Command(".Length - 1);
            if (arguments.Count >= 3)
            {
                runs.Add(Run(arguments[2]));
            }
        }

        foreach (Match item in Regex.Matches(text, @"(?<![\w.])Item\("))
        {
            var arguments = Arguments(text, item.Index + item.Length - 1);
            if (arguments.Count >= 2)
            {
                runs.Add(Run(arguments[1]));
            }
        }

        foreach (Match item in Regex.Matches(text, @"new ToolStripMenuItem\("))
        {
            var arguments = Arguments(text, item.Index + item.Length - 1);
            if (arguments.Count >= 3)
            {
                runs.Add(Run(arguments[2]));
            }
        }

        return runs;
    }

    /// <summary>A run as compared: no white space, no lambda's head, and a call without arguments as its method's name ("() => Save()" and "Save" alike).</summary>
    private static string Run(string run)
    {
        var squeezed = string.Concat(run.Where(c => !char.IsWhiteSpace(c)));
        foreach (var head in new[] { "()=>", "(_,_)=>" })
        {
            if (squeezed.StartsWith(head, StringComparison.Ordinal))
            {
                squeezed = squeezed[head.Length..];
            }
        }

        return Regex.IsMatch(squeezed, @"^[A-Za-z_][\w.]*\(\)$") ? squeezed[..^2] : squeezed;
    }

    /// <summary>The arguments of the call whose opening bracket is at <paramref name="open"/>, split at its own commas, each trimmed; literals and inner brackets kept whole.</summary>
    private static List<string> Arguments(string text, int open)
    {
        var end = Closing(text, open, '(', ')');
        var arguments = new List<string>();
        var depth = 0;
        var start = open + 1;
        for (var i = open + 1; i < end; i++)
        {
            var c = text[i];
            if (c is '"' or '\'')
            {
                i++;
                while (i < end && text[i] != c)
                {
                    if (text[i] == '\\')
                    {
                        i++;
                    }

                    i++;
                }

                continue;
            }

            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                arguments.Add(text[start..i].Trim());
                start = i + 1;
            }
        }

        arguments.Add(text[start..end].Trim());
        return arguments;
    }
}

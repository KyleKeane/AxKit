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
        ("FileForm.cs", "Find", "Ctrl+F in the folder list opens the Find notice over the list's names; no menu holds it (the menus proposal's to place), and a tool reads the list whole (axkit_window_list)"),
        ("ItemForm.cs", "Find in the list", "Ctrl+F in the navigator opens the Find notice over the rows' names; no item window's menu holds it (the menus proposal's to place), and a tool reads the list whole (axkit_window_list)"),
        ("ItemForm.cs", "Find in the text", "Ctrl+F in an item window's text pane opens the Find notice over the text; no menu holds it, and a tool reads the text whole (axkit_window_text)"),
        ("FileForm.cs", "Find next", "F3 in the folder list moves to the next match, and opens the Find notice with its field when nothing was searched (FindInList); no menu holds it, and a tool reads the list whole (axkit_window_list)"),
        ("FileForm.cs", "Find previous", "Shift+F3 in the folder list, as Find next (FindInList); no menu holds it, and a tool reads the list whole (axkit_window_list)"),
        ("ItemForm.cs", "Find next", "F3 in the navigator moves to the next match, and opens the Find notice with its field when nothing was searched (FindInList); no item window's menu holds it, and a tool reads the list whole (axkit_window_list)"),
        ("ItemForm.cs", "Find previous", "Shift+F3 in the navigator, as Find next (FindInList); no item window's menu holds it, and a tool reads the list whole (axkit_window_list)"),
        ("ItemForm.cs", "Find next in the text", "F3 in an item window's text pane moves to the next match, and opens the Find notice with its field when nothing was searched (FindNext); no menu holds it, and a tool reads the text whole (axkit_window_text)"),
        ("ItemForm.cs", "Find previous in the text", "Shift+F3 in the text pane, as Find next in the text (FindNext); no menu holds it, and a tool reads the text whole (axkit_window_text)"),
        ("FileForm.cs", "Add to or remove from Bookmarks","Ctrl+Space in the address field, on the place its text names (ToggleAddressBookmark); Context's item does the same to the entry in the list, and the bookmarks are a setting the tools never change"),
        ("ConsoleForm.Field.cs", "SendFieldName", "Ctrl+Enter in the field, through the field's hold (AX-6.4); the app's menu sends the same field by its own item (axChatCloud's Send the message, axTerminal's Send the command, each named by SendFieldName)"),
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

    /// <summary>
    /// The keys of a shared piece that act, judged in one app, that the app has no menu command for, by app and label as
    /// the inventory lists the key, each with why. Mostly a key the app binds only to refuse it: its override of the
    /// command says why through the window base's Refuse, and nothing changes (axAutomate views its workflows, AU-6).
    /// The rest the app runs as its own menu command runs it under another method (Enter's form where the app gives
    /// none). Nothing here is reachable by axKit Tools: a key alone never is.
    /// </summary>
    private static readonly (string App, string Label, string Why)[] ActsWithoutCommandIn =
    [
        ("axAutomate", "Undo", "refused: Undo says \"Nothing to undo: nothing changes here\" (AutomateForm.Undo, AU-6)"),
        ("axAutomate", "New item", "refused with ViewOnly (AutomateForm.NewItem, AU-6)"),
        ("axAutomate", "New list", "refused with ViewOnly (AutomateForm.NewList, AU-6)"),
        ("axAutomate", "Rename", "refused with ViewOnly (AutomateForm.RenameRefused, AU-6)"),
        ("axAutomate", "Delete", "refused with ViewOnly (AutomateForm.DeleteRow, AU-6)"),
        ("axAutomate", "Change the field", "refused: the detail pane holds lines and no fields (AutomateForm.DetailOf gives no document), so Enter says the line's words (ItemForm.ChangeField)"),
        ("axAutomate", "Check the field", "refused: no field to check, \"Not a check: Enter changes the field\" (ItemForm.CheckField)"),
        ("axMCP", "New list", "says that servers are added with Ctrl+N at the top level, and nothing changes (MCPForm.NewList)"),
        ("axMCP", "Open", "no row has a form here (FormOf), so Enter runs OpenSelected, which Server's Start, or open and Item's Open its arguments run"),
        ("axMCP", "Change the field", "no row has a form here, so Enter runs ChangeField, which Field's Change... runs"),
        ("axMCP", "Check the field", "a boolean argument is a check; Field's Change... runs ChangeField, which checks it as Space does (CheckField)"),
        ("axMedia", "Open", "no row has a form here, so Enter runs OpenSelected, which plays a file (MediaForm.OpenItem) as File's Play does"),
        ("axPass", "Open", "no row has a form here, so Enter runs OpenSelected, which Group's Open and Entry's Open its fields run"),
        ("axPass", "Change the field", "no row has a form here, so Enter runs ChangeField, which Field's Change... runs"),
        ("axPass", "Check the field", "refused: no field of an entry is a check (EntryFields), \"Not a check: Enter changes the field\""),
        ("axProcess", "Open", "no row has a form here, so Enter runs OpenSelected, which Open and Details run"),
        ("axTemplate", "Check the field", "a template's apps are checks; Field's Change... opens the template's form, where the same check is set (withheld from axKit Tools as a template, TP-D7)"),
    ];

    [Fact]
    public void A_key_that_acts_has_a_command_of_its_window_that_does_the_same()
    {
        var files = WindowFiles().ToList();
        var inventory = CommandInventory.Read(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "window-commands.json")));
        var actsId = CommandCatalogue.Id(KeyKind.Acts);
        var without = new List<string>();
        var listed = new HashSet<(string, string)>();
        var listedIn = new HashSet<(string, string)>();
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
                var folder = Path.GetDirectoryName(relative)!;
                var shared = Path.GetFileName(folder) == "AxKit.Forms";
                var at = $"{relative}:{LineOf(text, call.Index)}";
                if (!argument.StartsWith("new Command(", StringComparison.Ordinal))
                {
                    // A command of the menu bound again on a further key: "_redo with { Key = ... }", in the same window type.
                    var name = Regex.Match(argument, @"^(\w+)\s+with\b").Groups[1].Value;
                    var own = files.Where(one => shared ? SamePiece(one.Relative, relative) : Path.GetDirectoryName(one.Relative) == folder);
                    if (name.Length == 0 || !own.Any(source => Regex.IsMatch(source.Text, $@"\bAdd\(\w+,\s*{name}\)")))
                    {
                        without.Add($"{at}: {argument.Split('\n')[0].Trim()}");
                    }

                    continue;
                }

                var arguments = Arguments(argument, "new Command(".Length - 1);
                var label = arguments[0].Trim('"');
                var run = Run(arguments[2]);
                var inList = ActsWithoutCommand.Any(one => one.File == file && one.Label == label);
                if (!shared)
                {
                    // An app's own key: its own folder's menus.
                    if (files.Where(one => Path.GetDirectoryName(one.Relative) == folder).Any(one => MenuRuns(one.Text).Contains(run)))
                    {
                        continue;
                    }

                    if (inList)
                    {
                        listed.Add((file, label));
                        continue;
                    }

                    without.Add($"{at}: {label} ({arguments[2].Trim()})");
                    continue;
                }

                // A key of a shared piece is judged in each app that binds it (the second reader's finding of 2026-12-20:
                // judged by any app's menu, axAutomate's refused keys passed as acting, and a new app's gap would have):
                // the apps whose inventory lists it as a key alone that acts, each by its own folder's menus and the
                // piece's own. Its label is a literal, so that the inventory's rows find it.
                if (!arguments[0].StartsWith('"'))
                {
                    if (inList)
                    {
                        listed.Add((file, label));
                    }
                    else
                    {
                        without.Add($"{at}: {label}: a key of a shared piece that acts is judged app by app by its label in the inventory; write the label as a literal, or put the key in ActsWithoutCommand with why");
                    }

                    continue;
                }

                var apps = inventory.Where(app => app.Commands.Any(row => row.KeyOnly && row.KeyKind == actsId && string.Equals(row.Label, label, StringComparison.OrdinalIgnoreCase))).Select(app => app.App).ToList();
                if (inList && apps.Count == 0)
                {
                    listed.Add((file, label));
                }

                foreach (var app in apps)
                {
                    var appFolder = Path.Combine("src", char.ToUpperInvariant(app[0]) + app[1..]) + Path.DirectorySeparatorChar;
                    var scope = files.Where(one => one.Relative.StartsWith(appFolder, StringComparison.Ordinal) || SamePiece(one.Relative, relative));
                    if (scope.Any(one => MenuRuns(one.Text).Contains(run)))
                    {
                        continue;
                    }

                    if (inList)
                    {
                        listed.Add((file, label));
                        continue;
                    }

                    if (ActsWithoutCommandIn.Any(one => one.App == app && one.Label == label))
                    {
                        listedIn.Add((app, label));
                        continue;
                    }

                    without.Add($"{app}: {label} ({at}, {arguments[2].Trim()})");
                }
            }
        }

        Assert.True(without.Count == 0, "A key that acts with no menu command of its window that does the same (docs/axKit/mcp.md MC-7.0, the catalogue): give the window that command beside its neighbours, withheld unless a neighbour of its kind is reachable today, or put the key in ActsWithoutCommand (or, for a shared key one app refuses or runs another way, ActsWithoutCommandIn) with why. " + string.Join("; ", without));
        var stale = ActsWithoutCommand.Where(one => !listed.Contains((one.File, one.Label))).Select(one => $"{one.File}: {one.Label}")
            .Concat(ActsWithoutCommandIn.Where(one => !listedIn.Contains((one.App, one.Label))).Select(one => $"{one.App}: {one.Label}")).ToList();
        Assert.True(stale.Count == 0, "ActsWithoutCommand or ActsWithoutCommandIn names a key that no longer acts alone (it has its command now, or is gone, or the inventory no longer lists it so): take it off the list. " + string.Join("; ", stale));
        Assert.True(acts >= 20, $"Only {acts} keys that act were found in the sources: the test has gone blind to how they are bound.");
    }

    /// <summary>Whether two sources of <c>AxKit.Forms</c> are parts of one window type's class ("ItemForm.cs" and "ItemForm.Arrange.cs").</summary>
    private static bool SamePiece(string one, string other) =>
        Path.GetFileName(Path.GetDirectoryName(one)) == "AxKit.Forms" && Path.GetDirectoryName(one) == Path.GetDirectoryName(other)
        && Path.GetFileName(one).Split('.')[0] == Path.GetFileName(other).Split('.')[0];

    /// <summary>
    /// The names of docs/axKit/mcp.md MC-7.9 (a command with its text), each with the commands it gives: by their plain
    /// label, in the app named or, with none, in any window (the shared pieces' commands are named so), and the kind of
    /// text each takes (<see cref="TextTaken"/>).
    /// </summary>
    private static readonly (string Named, string? App, string Label, TextTaken Kind)[] TextNames =
    [
        ("Find and Find first", null, "Find", TextTaken.Free),
        ("Find and Find first", null, "Find first", TextTaken.Free),
        ("Find and Find first", null, "Find in the list", TextTaken.Free),
        ("Find and Find first", null, "Find in the text", TextTaken.Free),
        ("axTask's Find in every list", "axTask", "Find in every list", TextTaken.Free),
        ("axTask's Query this list", "axTask", "Query this list", TextTaken.Free),
        ("a filter", null, "Filter", TextTaken.Free),
        ("the editors' Go to line", null, "Go to line", TextTaken.Free),
        ("Go to time", "axMedia", "Go to time", TextTaken.Free),
        ("an item's title or field", "axPass", "Change", TextTaken.Free),
        ("an item's title or field", "axMCP", "Change", TextTaken.Free),
        ("a new folder", "axFile", "New folder", TextTaken.Name),
        ("list, smart list, item", "axTask", "New list", TextTaken.Name),
        ("list, smart list, item", "axTask", "New smart list", TextTaken.Name),
        ("list, smart list, item", "axTask", "New item", TextTaken.Name),
        ("entry or group", "axPass", "New entry", TextTaken.Name),
        ("entry or group", "axPass", "New group", TextTaken.Name),
        ("axFile's Go to folder", "axFile", "Go to folder", TextTaken.Path),
        ("and Move to folder", "axFile", "Move to folder", TextTaken.Path),
        ("axTask's Add a project folder", "axTask", "Add a project folder", TextTaken.Path),
        ("axChatCloud's words that keep a reply line silent", "axChatCloud", "Words that keep a reply line silent", TextTaken.Free),
        ("the name of axFile's Add a program", "axFile", "Add a program to Open with", TextTaken.Name),
        ("the word said before a question", null, "Word said before a question", TextTaken.Free),
        ("axMCP's address of a resource to read", "axMCP", "Read the resource", TextTaken.Free),
    ];

    [Fact]
    public void Every_command_that_takes_a_text_is_named_in_MC_7_9_and_every_name_there_takes_one()
    {
        // The second reader's finding of 2026-12-20: the kinds were set by hand, incomplete, and no test held them.
        var root = SourceTexts.RepositoryRoot();
        var mcp = File.ReadAllText(Path.Combine(root, "docs", "axKit", "mcp.md")).ReplaceLineEndings("\n");
        var start = mcp.IndexOf("\n- MC-7.9 ", StringComparison.Ordinal);
        Assert.True(start >= 0, "docs/axKit/mcp.md has no MC-7.9.");
        var end = mcp.IndexOf("\n- MC-", start + 1, StringComparison.Ordinal);
        var section = Regex.Replace(mcp[start..(end < 0 ? mcp.Length : end)], @"\s+", " ");
        var wrong = new List<string>();
        foreach (var named in TextNames.Select(one => one.Named).Distinct(StringComparer.Ordinal).Where(named => !section.Contains(named, StringComparison.Ordinal)))
        {
            wrong.Add($"\"{named}\" is no longer in MC-7.9's text");
        }

        bool Names((string Named, string? App, string Label, TextTaken Kind) name, string app, string label) =>
            (name.App is null || string.Equals(name.App, app, StringComparison.OrdinalIgnoreCase)) && string.Equals(name.Label, CommandNames.Plain(label), StringComparison.OrdinalIgnoreCase);

        // Every command of src that states a text, by its label as written where it is made.
        var declared = TextDeclarations().ToList();
        Assert.True(declared.Count >= 20, $"Only {declared.Count} commands that take a text were found in the sources: the test has gone blind to how they say so.");
        foreach (var (app, label, kind, at) in declared)
        {
            var names = TextNames.Where(name => Names(name, app, label)).ToList();
            if (names.Count == 0)
            {
                wrong.Add($"{at}: {label} takes a text ({kind}) and MC-7.9 names no such command");
            }

            wrong.AddRange(names.Where(name => name.Kind != kind).Select(name => $"{at}: {label} takes {kind} where MC-7.9's \"{name.Named}\" gives {name.Kind}"));
        }

        wrong.AddRange(TextNames.Where(name => !declared.Any(one => Names(name, one.App, one.Label) && one.Kind == name.Kind))
            .Select(name => $"MC-7.9's \"{name.Named}\" names {name.Label}{(name.App is null ? string.Empty : " of " + name.App)}, and no such command states that it takes {name.Kind}"));

        // And the inventory as written: a row that takes a text is a command named there.
        var inventory = CommandInventory.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "window-commands.json")));
        foreach (var app in inventory)
        {
            foreach (var row in app.Commands.Where(row => row.Text.Length > 0))
            {
                if (!TextNames.Any(name => Names(name, app.App, row.Label) && CommandCatalogue.Id(name.Kind) == row.Text))
                {
                    wrong.Add($"the inventory's {app.App}: {row.Label}{(row.Menu.Length > 0 ? ", " + row.Menu : string.Empty)} takes \"{row.Text}\", which no name of MC-7.9 gives");
                }
            }
        }

        Assert.True(wrong.Count == 0, "The kind of text a command takes (Command.Text or TakesPath, CommandPalette.TakingText) and the names of docs/axKit/mcp.md MC-7.9 disagree: a command whose click opens a notice's field or a field of the control area states its kind, and is named there and in TextNames here; write the inventory anew after a change (the runner's --inventory write). " + string.Join("; ", wrong));
    }

    /// <summary>
    /// Every command of the window sources that states the text it takes: a <c>new Command</c> with <c>Text =</c> or
    /// <c>TakesPath = true</c>, and an item wrapped in <c>CommandPalette.TakingText</c>, each with its app (from its
    /// folder; the shared pieces' folder for theirs), its label and its kind.
    /// </summary>
    private static IEnumerable<(string App, string Label, TextTaken Kind, string At)> TextDeclarations()
    {
        foreach (var (relative, text) in WindowFiles())
        {
            var folder = relative.Split(Path.DirectorySeparatorChar)[1];
            var app = char.ToLowerInvariant(folder[0]) + folder[1..];
            foreach (Match stated in Regex.Matches(text, @"\bText\s*=\s*TextTaken\.(\w+)|\bTakesPath\s*=\s*true\b"))
            {
                var made = text.LastIndexOf("new Command(", stated.Index, StringComparison.Ordinal);
                var label = made < 0 ? string.Empty : Arguments(text, made + "new Command(".Length - 1)[0];
                var kind = stated.Groups[1].Success ? Enum.Parse<TextTaken>(stated.Groups[1].Value) : TextTaken.Path;
                yield return (app, label.Trim('"'), kind, $"{relative}:{LineOf(text, stated.Index)}");
            }

            foreach (Match wrapped in Regex.Matches(text, @"\bCommandPalette\.TakingText\("))
            {
                var arguments = Arguments(text, wrapped.Index + wrapped.Length - 1);
                // The window base's own call, which hands on a command's kind (AxKitForm.Add): the command states it.
                if (arguments[^1] == "command.Takes")
                {
                    continue;
                }

                var label = Regex.Match(arguments[0], "\"((?:[^\"\\\\]|\\\\.)*)\"").Groups[1].Value;
                var kind = Regex.Match(arguments[^1], @"^TextTaken\.(\w+)$") is { Success: true } literal ? Enum.Parse<TextTaken>(literal.Groups[1].Value) : TextTaken.None;
                yield return (app, label, kind, $"{relative}:{LineOf(text, wrapped.Index)}");
            }
        }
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

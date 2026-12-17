using System.Text.RegularExpressions;
using AxAutomate.Core;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The marks written in an app's own sources held to the command inventory (docs/axKit/mcp.md MC-7.0, *The list*): a
/// mark changed in the code fails here at the push, not only at the next window run that writes the inventory, so
/// that UnaskedCommandsTests never judges a mark the code no longer has. Only an app's own folder is read
/// (<c>src/&lt;Project&gt;</c> of <see cref="Dispatch.Apps"/>), never the shared pieces, which serve many apps; only a
/// label written as a string literal at the place its mark is written, in one of three forms (<c>new Command("...")</c>
/// with its <c>Mark</c>, <c>Item("...", ..., CommandMark.X)</c> and <c>CommandPalette.Marked(new ToolStripMenuItem("..."),
/// CommandMark.X)</c>, the last two on one line); and only a label that is one command of the app's sources and whose
/// menu rows in its inventory, by <see cref="MenuText.Plain"/>, have one mark. A label made at run time is passed over,
/// and so is a command marked open or act that no window run has listed (it asks either way); the count of the pairs
/// compared keeps the test from going blind. A command marked read or change with no menu row in the inventory fails:
/// the closed list of what a tool runs unasked is made from the inventory, and a command shown only in a state no
/// script lists was never judged (five such were found on 2026-12-16, one of them a copy to the clipboard).
/// </summary>
[Trait("Holds", "tools-door")]
public sealed partial class CommandMarkTests
{
    /// <summary>At least this many pairs are compared: 230 were on 2026-12-16, and a fall below this one says a form of writing a command is no longer read.</summary>
    private const int LeastPairs = 200;

    [Fact]
    public void An_apps_own_marks_are_the_inventorys()
    {
        var root = SourceTexts.RepositoryRoot();
        var inventory = CommandInventory.Read(File.ReadAllText(Path.Combine(root, "docs", "axKit", "window-commands.json")));
        var differ = new List<string>();
        var unlisted = new List<string>();
        var compared = 0;
        foreach (var app in Dispatch.Apps)
        {
            var folder = Path.Combine(root, "src", app.Project);
            if (!Directory.Exists(folder) || inventory.FirstOrDefault(one => one.App == app.Name) is not { } listed)
            {
                continue;
            }

            var marked = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .SelectMany(file => MarksWritten(File.ReadAllText(file)).Select(one => (one.Label, one.Mark, one.Withheld, File: Path.GetRelativePath(root, file))))
                .ToList();
            foreach (var group in marked.GroupBy(one => MenuText.Plain(one.Label)).Where(group => group.Count() == 1))
            {
                // One command in the sources, and menu rows of one mark in the inventory (a command added to two menus
                // is two rows); rows of two marks are two commands of one label, which the sources may make elsewhere.
                // A row of keys alone is passed over: it is often the shared window's key of the same label (the item
                // window's F2 Rename beside an app's own Rename item, which a run may never have listed).
                var marks = listed.Commands.Where(row => !row.KeyOnly && row.Label == group.Key).Select(row => row.Mark).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var written = group.Single();
                if (marks.Count == 0 && !written.Withheld && written.Mark is nameof(CommandMark.Read) or nameof(CommandMark.Change))
                {
                    // A menu item a tool may run without a question (CommandGate.AsksTool) that no window run has
                    // listed: the closed list of unasked commands is made from the inventory and so never judged it.
                    unlisted.Add($"{app.Name}: {group.Key} ({written.Mark.ToLowerInvariant()}, {written.File})");
                }

                if (marks.Count != 1)
                {
                    continue;
                }

                compared++;
                if (!string.Equals(marks[0], written.Mark, StringComparison.OrdinalIgnoreCase))
                {
                    differ.Add($"{written.File}: {written.Label} is marked {written.Mark.ToLowerInvariant()}, and {app.Name}'s rows in docs/axKit/window-commands.json say {marks[0]}");
                }
            }
        }

        Assert.True(unlisted.Count == 0, "A menu item marked read or change that no window run has listed, so nobody judged whether a tool may run it unasked: put a `check commands` step into a script of the app where the window offers it, write the inventory with the runner's --inventory write (docs/axKit/automation.md), and judge it in docs/axKit/unasked-commands.json; or withhold it (CommandPalette.NeverForAxKitTools) or mark it open or act. " + string.Join("; ", unlisted));
        Assert.True(differ.Count == 0, $"A mark the code changed and the inventory does not have yet: write the app's inventory anew with the runner's --inventory write (docs/axKit/automation.md), then judge the command in docs/axKit/unasked-commands.json if it now runs unasked ({compared} compared). " + string.Join("; ", differ));
        Assert.True(compared >= LeastPairs, $"Only {compared} commands of the apps' own sources were compared with the inventory, fewer than {LeastPairs}: the test has gone blind to a form of writing a command.");
    }

    /// <summary>
    /// The labels written as literals with their marks at the same place, in the three forms the summary names, and
    /// whether the command is withheld from axKit Tools on its line (<c>CommandPalette.NeverForAxKitTools</c>).
    /// </summary>
    private static IEnumerable<(string Label, string Mark, bool Withheld)> MarksWritten(string text)
    {
        const string Withholds = "NeverForAxKitTools(";
        foreach (var (at, span) in Commands(text))
        {
            var label = Regex.Match(span, "^new Command\\(\"((?:[^\"\\\\]|\\\\.)*)\"");
            var mark = Regex.Match(span, @"Mark = CommandMark\.(\w+)");
            if (label.Success && mark.Success)
            {
                var lineStart = text.LastIndexOf('\n', at) + 1;
                // A key with no menu item (AddKey) is never offered to axKit Tools (the inventory's ai is false for
                // a row of keys alone), so it counts as withheld here.
                var before = text[lineStart..at];
                yield return (label.Groups[1].Value, mark.Groups[1].Value, before.Contains(Withholds, StringComparison.Ordinal) || before.Contains("AddKey(", StringComparison.Ordinal));
            }
        }

        foreach (var line in text.Split('\n'))
        {
            var marks = Regex.Matches(line, @"CommandMark\.(\w+)");
            if (marks.Count != 1 || line.Contains("new Command(", StringComparison.Ordinal))
            {
                continue;
            }

            var label = Regex.Match(line, "(?:\\bItem|CommandPalette\\.Marked\\(new ToolStripMenuItem)\\(\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (label.Success)
            {
                yield return (label.Groups[1].Value, marks[0].Groups[1].Value, line.Contains(Withholds, StringComparison.Ordinal));
            }
        }
    }
}

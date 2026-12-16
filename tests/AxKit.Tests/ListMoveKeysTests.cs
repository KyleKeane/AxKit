using System.Text.RegularExpressions;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The moves are in every list of the item window (docs/axKit/SPEC.md AX-8.18, "The unit and its parent"): every
/// window on <c>ItemForm</c> has their keys in its table (the collision tests and the F1 text read it), and none
/// leaves them out (<c>KeysWithoutUse</c>), so that Alt+Up means the same in every list; a list whose order is not
/// the user's says why. Read off the sources, so that a new window on the item window is held too.
/// </summary>
[Trait("Holds", "keys")]
public sealed class ListMoveKeysTests
{
    /// <summary>Each item window's key table, by the folder of its window's source.</summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<(string Name, Keys Key)>> Tables =
        new Dictionary<string, IReadOnlyList<(string Name, Keys Key)>>(StringComparer.OrdinalIgnoreCase)
        {
            ["AxTask"] = AxTask.AxTaskKeys.All,
            ["AxPass"] = AxPass.AxPassKeys.All,
            ["AxMCP"] = AxMCP.AxMCPKeys.All,
            ["AxAutomate"] = AxAutomate.AxAutomateKeys.All,
            ["AxMedia"] = AxMedia.AxMediaKeys.All,
            ["AxProcess"] = AxProcess.AxProcessKeys.All,
            ["AxGit"] = AxGit.AxGitKeys.All,
            ["AxFile"] = AxFile.AxFileKeys.All,
            ["AxTemplate"] = AxTemplate.AxTemplateKeys.All,
        };

    /// <summary>The folders of src whose window derives from the item window.</summary>
    private static List<string> ItemWindowFolders()
    {
        var root = SourceTexts.RepositoryRoot();
        return [.. Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && Regex.IsMatch(File.ReadAllText(file), @"class\s+\w+\s*:\s*ItemForm\b"))
            .Select(file => Path.GetRelativePath(Path.Combine(root, "src"), file).Split(Path.DirectorySeparatorChar)[0])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)];
    }

    [Fact]
    public void Every_item_window_table_holds_the_moves_and_the_sections_edges()
    {
        var folders = ItemWindowFolders();
        Assert.Equal(folders, Tables.Keys.Order(StringComparer.OrdinalIgnoreCase));
        var missing = new List<string>();
        foreach (var folder in folders)
        {
            foreach (var (name, key) in ItemKeys.Moves)
            {
                if (!Tables[folder].Any(entry => entry.Key == key))
                {
                    missing.Add($"{folder}: {name}");
                }
            }
        }

        Assert.True(missing.Count == 0, "An item window's table without the moves of every list (AX-8.18): " + string.Join("; ", missing));
    }

    [Fact]
    public void No_item_window_leaves_the_moves_out()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        foreach (var folder in ItemWindowFolders())
        {
            foreach (var file in Directory.GetFiles(Path.Combine(root, "src", folder), "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                var at = text.IndexOf("KeysWithoutUse", StringComparison.Ordinal);
                var without = at < 0 ? string.Empty : text[at..Math.Min(text.Length, text.IndexOf(';', at) + 1)];
                if (Regex.IsMatch(without, @"ItemKeys\.(Move\w*|SectionFirstItem|SectionLastItem)\b"))
                {
                    offenders.Add(Path.GetRelativePath(root, file));
                }
            }
        }

        // axTemplate's table names what its browser has no use for in one list of its own.
        Assert.DoesNotContain(AxTemplate.AxTemplateKeys.WithoutUse, key => ItemKeys.Moves.Any(move => move.Key == key));
        Assert.True(offenders.Count == 0, "A move of every list left out of an item window (AX-8.18): " + string.Join("; ", offenders));
    }
}

using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// Every path under axKit's folders of AppData comes from <see cref="AppPaths"/> (docs/axKit/SPEC.md AX-5.1): its
/// members ask the run's home (<c>AppPaths.Home</c>), so that a test run's windows neither read nor write the user's
/// files (docs/axKit/automation.md), and a path built beside it, from Windows' folder and "AxKit" again, is the user's
/// own in a run too (the recordings folder and the Store's marker were, until the audit of 2026-12-23). The check reads
/// each statement of <c>src</c> that names one of Windows' folders (<c>Environment.SpecialFolder</c>, or the
/// environment's <c>APPDATA</c> and <c>LOCALAPPDATA</c>), from its line to the line that ends it, three lines at most,
/// and refuses one that holds the literal "AxKit" outside AppPaths.cs. What it cannot see: a folder kept in a variable
/// first and combined with "AxKit" in a later statement, and a path written whole as one literal.
/// </summary>
[Trait("Holds", "user-data")]
public sealed class AppPathsSourceTests
{
    private const string AppPathsFile = "src/AxKit.Core/AppPaths.cs";

    [Fact]
    public void A_path_under_axKits_folders_of_AppData_is_built_by_AppPaths_alone()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal) || relative == AppPathsFile)
            {
                continue;
            }

            found.AddRange(BuiltBeside(relative, File.ReadAllLines(file)));
        }

        Assert.True(found.Count == 0, "These lines build a path under axKit's folders of AppData themselves; take it from a member of AppPaths (add one there when none gives it), which gives a test run its own folder:\n" + string.Join("\n", found));
    }

    /// <summary>
    /// AX-5.11, the fresh start of 2026-12-30: no start moves an earlier folder of the user's content, and no code names
    /// the folder an earlier version kept for Claude, a folder beside axKit's own in Documents. The one move of a folder
    /// left is the bundle's own under AppData (AX-5.4).
    /// </summary>
    [Fact]
    public void No_start_moves_or_names_an_earlier_folder_of_the_users_content()
    {
        // Two members of AppPaths move a folder, the bundle's own and the one that does it, and a start calls the first alone.
        var moves = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), AppPathsFile.Replace('/', Path.DirectorySeparatorChar))), @"public static void (TakeOver\w*)\(");
        Assert.Equal(["TakeOverOldFolders", "TakeOverFolder"], moves.Select(move => move.Groups[1].Value));
        var calls = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit", "Program.cs")), @"AppPaths\.(TakeOver\w*)\(");
        Assert.Equal(["TakeOverOldFolders"], calls.Select(call => call.Groups[1].Value));
        foreach (var file in new[] { AppPathsFile, "src/AxKit.Core/Ai/AiSettings.cs" })
        {
            Assert.DoesNotContain("axKit Claude", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), file.Replace('/', Path.DirectorySeparatorChar))), StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void The_check_finds_a_folder_of_Windows_combined_with_AxKit_and_passes_over_the_rest()
    {
        string[] lines =
        [
            "    // Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), \"AxKit\") in a comment",
            "    var mine = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), \"AxKit\", \"recordings\");",
            "    var split = Path.Combine(",
            "        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),",
            "        \"AxKit\", \"x.json\");",
            "    var programs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), \"Programs\");",
            "    var next = \"AxKit\";",
            "    var named = Path.Combine(Environment.GetEnvironmentVariable(\"LOCALAPPDATA\")!, \"AxKit\");",
        ];

        Assert.Equal(["a.cs:2", "a.cs:4", "a.cs:8"], BuiltBeside("a.cs", lines).Select(entry => entry[..entry.IndexOf(": ", StringComparison.Ordinal)]));
    }

    /// <summary>
    /// The lines of one file that name a folder of Windows' application data in a statement that holds the literal
    /// "AxKit": "file:line: the line". A line that is a comment names nothing; the statement runs from the line to the
    /// first that holds a semicolon, three lines at most.
    /// </summary>
    private static List<string> BuiltBeside(string relative, string[] lines)
    {
        var found = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var code = CodeOf(line);
            if (!code.Contains("SpecialFolder.", StringComparison.Ordinal)
                && !code.Contains("\"APPDATA\"", StringComparison.Ordinal)
                && !code.Contains("\"LOCALAPPDATA\"", StringComparison.Ordinal))
            {
                continue;
            }

            for (var j = i; j < Math.Min(lines.Length, i + 3); j++)
            {
                if (SourceTexts.StringLiterals(lines[j]).Any(text => text == "AxKit" || text.StartsWith(@"AxKit\\", StringComparison.Ordinal) || text.StartsWith("AxKit/", StringComparison.Ordinal)))
                {
                    found.Add($"{relative}:{i + 1}: {line.Trim()}");
                    break;
                }

                if (CodeOf(lines[j]).Contains(';', StringComparison.Ordinal))
                {
                    break;
                }
            }
        }

        return found;
    }

    /// <summary>A line without its comment: nothing of a line that starts with two slashes or a star, and a line's end comment cut where two slashes stand outside its strings (roughly: after its last quote).</summary>
    private static string CodeOf(string line)
    {
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith('*'))
        {
            return string.Empty;
        }

        var lastQuote = line.LastIndexOf('"');
        var comment = line.IndexOf("//", lastQuote < 0 ? 0 : lastQuote, StringComparison.Ordinal);
        return comment < 0 ? line : line[..comment];
    }
}

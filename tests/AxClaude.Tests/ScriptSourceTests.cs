namespace AxClaude.Tests;

/// <summary>
/// Every window script that starts axClaude names the source it tests (docs/axClaude/stream-mode.md SM-9.1, the gate
/// G0 of docs/axChat/claude-code-source.md section 4, 2026-12-01): the default became the stream that day, and every
/// script that had named nothing went on testing the screen only because it was given <c>--source screen</c>. A script
/// that names nothing would change source again, silently, with the next default.
/// </summary>
public class ScriptSourceTests
{
    [Fact]
    public void Every_script_that_starts_axClaude_names_its_source()
    {
        var root = SourceTexts.RepositoryRoot();
        var unnamed = new List<string>();
        var starts = 0;
        foreach (var folder in new[] { Path.Combine(root, "tests", "scripts"), Path.Combine(root, "tests", "nvda-scripts") })
        {
            foreach (var file in Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories))
            {
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    var words = lines[i].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (words.Length < 2 || words[0] != "start" || words[1] != "claude")
                    {
                        continue;
                    }

                    starts++;
                    // The window's own options stand before a bare --; what follows it is Claude Code's.
                    var own = words.TakeWhile(word => word != "--").ToList();
                    var at = own.IndexOf("--source");
                    if (at < 0 || at + 1 >= own.Count || own[at + 1] is not ("screen" or "stream"))
                    {
                        unnamed.Add($"{Path.GetRelativePath(root, file)}:{i + 1}");
                    }
                }
            }
        }

        Assert.True(starts > 0, "No script starts axClaude: the check reads nothing.");
        Assert.True(unnamed.Count == 0, "These starts of axClaude name no source; add --source screen or --source stream before any --: " + string.Join(", ", unnamed));
    }
}

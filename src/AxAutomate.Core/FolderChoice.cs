namespace AxAutomate.Core;

/// <summary>A script a run passes over, and why, in words the run prints for it.</summary>
public sealed record PassedOver(string Script, string Why);

/// <summary>
/// Which scripts a run of a folder plays (docs/axKit/automation.md; the item "AxAutomate: a folder run of
/// tests/scripts/axJSON plays only four of its eight scripts", 2026-12-01): every script of the folder, the window
/// scripts and the workflow files, unless it is named as passed over, each with its reason, which the run prints one
/// line each. Until that day <c>--inventory write</c> and <c>rewrite</c> passed over every script with neither a
/// <c>check commands</c> nor a <c>do</c> step and said only how many, so that a run with <c>-Record</c> recorded four
/// of axJSON's eight scripts and looked whole. Two reasons are left: a live script without <c>--live</c>, and a
/// script <c>--ai-tools</c> does not cover. Tested in <c>FolderChoiceTests</c>.
/// </summary>
public static class FolderChoice
{
    /// <summary>Why a live script is passed over.</summary>
    public const string LiveWhy = "a live script (its # Needs: line names Claude Code signed in, the network or GitHub): it plays only with --live";

    /// <summary>Why a script <c>--ai-tools</c> does not cover is passed over (WF-9.2).</summary>
    public const string AiToolsWhy = "--ai-tools plays a script of one window, of an app the AI tools read, with a do step and no mcp step";

    /// <summary>The scripts of a folder, every window script and workflow file under it in name order; a file alone is itself.</summary>
    public static List<string> Scripts(string target) =>
        Directory.Exists(target)
            ? Directory.GetFiles(target, "*.txt", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(target, "*" + WorkflowFile.Extension, SearchOption.AllDirectories))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList()
            : [target];

    /// <summary>The scripts that play and those passed over, each once, in the scripts' order: none left out without its reason.</summary>
    public static (List<string> Playing, List<PassedOver> PassedOver) Choose(IReadOnlyList<string> scripts, bool live, bool aiTools)
    {
        var playing = new List<string>();
        var passed = new List<PassedOver>();
        foreach (var script in scripts)
        {
            var window = script.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);
            if (!live && window && ScriptReader.IsLive(ScriptReader.NeedsOfFile(script)))
            {
                passed.Add(new PassedOver(script, LiveWhy));
            }
            else if (aiTools && (!window || !AiToolsMode.Covers(File.ReadAllLines(script))))
            {
                passed.Add(new PassedOver(script, AiToolsWhy));
            }
            else
            {
                playing.Add(script);
            }
        }

        return (playing, passed);
    }

    /// <summary>The line the run prints for a script passed over: its name and why.</summary>
    public static string Line(string name, PassedOver passed) => $"Passed over: {name}, {passed.Why}.";
}

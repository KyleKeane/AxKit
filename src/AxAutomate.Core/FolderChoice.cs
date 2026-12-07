namespace AxAutomate.Core;

/// <summary>A script a run passes over, and why, in words the run prints for it.</summary>
public sealed record PassedOver(string Script, string Why);

/// <summary>
/// Which scripts a run of a folder plays (docs/axKit/automation.md): every script of the folder, the window scripts
/// and the workflow files, unless it is named as passed over, each with its reason, which the run prints one line
/// each. A run that passed scripts over and said only how many would record part of a folder with <c>-Record</c>
/// (once four of axJSON's eight scripts) and look whole. The one reason: a live script without <c>--live</c>. Tested in
/// <c>FolderChoiceTests</c>.
/// </summary>
public static class FolderChoice
{
    /// <summary>Why a live script is passed over.</summary>
    public const string LiveWhy = "a live script (its # Needs: line names Claude Code signed in, the network or GitHub): it plays only with --live";

    /// <summary>The scripts of a folder, every window script and workflow file under it in name order; a file alone is itself.</summary>
    public static List<string> Scripts(string target) =>
        Directory.Exists(target)
            ? Directory.GetFiles(target, "*.txt", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(target, "*" + WorkflowFile.Extension, SearchOption.AllDirectories))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList()
            : [target];

    /// <summary>The scripts that play and those passed over, each once, in the scripts' order: none left out without its reason.</summary>
    public static (List<string> Playing, List<PassedOver> PassedOver) Choose(IReadOnlyList<string> scripts, bool live)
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

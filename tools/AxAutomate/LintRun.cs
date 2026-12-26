using AxAutomate.Core;

namespace AxAutomate;

/// <summary>
/// The lint of the window scripts (<see cref="ScriptLint"/>): <c>AxAutomate --lint &lt;script or folder&gt; [...]
/// [--repository &lt;folder&gt;]</c>, which <c>tools/lint-scripts.ps1</c> runs. It plays nothing, takes no lock and
/// writes nothing. Each script named, and every <c>.txt</c> under each folder named, is read with the file names of its
/// folder; the command inventory and the goals' baseline come from the repository. One line a fault, then the last
/// line: <c>lint: clean, &lt;n&gt; scripts</c> or <c>lint: &lt;f&gt; faults in &lt;s&gt; of &lt;n&gt; scripts</c>. The exit
/// code is 0 when no script has a fault, 1 when one has, 2 when a path names nothing or a file that is no script.
/// </summary>
internal static class LintRun
{
    public static int Run(string repository, IReadOnlyList<string> targets, Action<string> say)
    {
        var files = new List<string>();
        foreach (var target in targets)
        {
            var full = Path.GetFullPath(target);
            if (Directory.Exists(full))
            {
                files.AddRange(Directory.GetFiles(full, "*" + ScriptReader.Extension, SearchOption.AllDirectories));
            }
            else if (File.Exists(full) && full.EndsWith(ScriptReader.Extension, StringComparison.OrdinalIgnoreCase))
            {
                files.Add(full);
            }
            else
            {
                // Named from the repository's root when inside it, so that the line holds no account's folder.
                say(File.Exists(full)
                    ? $"lint: {Named(repository, full)} is no window script: the lint reads the {ScriptReader.Extension} scripts of tests\\scripts and tests\\nvda-scripts."
                    : $"lint: {Named(repository, full)} is neither a script nor a folder.");
                return 2;
            }
        }

        // The inventory and the baseline, read as the coverage and the bounds read them; without one, its rule says nothing.
        var inventoryPath = Full(repository, InventoryRun.File);
        IReadOnlyList<InventoryApp> inventory = File.Exists(inventoryPath) ? CommandInventory.Read(File.ReadAllText(inventoryPath)) : [];
        if (inventory.Count == 0)
        {
            say($"lint: {InventoryRun.File} is missing or holds no app, so no do step is checked.");
        }

        var countsPath = Full(repository, BoundsRun.CountsFile);
        var baseline = File.Exists(countsPath) ? GoalCounts.Read(File.ReadAllText(countsPath)) : null;
        var scripts = files
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal)
            .Select(file => new LintScript(Named(repository, file), File.ReadAllLines(file), FolderOf(file)))
            .ToList();
        var faults = ScriptLint.Faults(scripts, inventory, baseline);
        foreach (var fault in faults)
        {
            say(fault.Say());
        }

        var faulty = faults.Select(fault => fault.Path).Distinct(StringComparer.Ordinal).Count();
        say(faults.Count == 0
            ? $"lint: clean, {scripts.Count} scripts"
            : $"lint: {faults.Count} faults in {faulty} of {scripts.Count} scripts");
        return faults.Count == 0 ? 0 : 1;
    }

    /// <summary>A script's path as the lint names it: from the repository's root with forward slashes when it is inside, else full.</summary>
    private static string Named(string repository, string file)
    {
        var relative = Path.GetRelativePath(repository, file);
        return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative) ? file : relative.Replace('\\', '/');
    }

    /// <summary>The file names of every script in the file's folder, its own included.</summary>
    private static IReadOnlyList<string> FolderOf(string file) =>
        [.. Directory.GetFiles(Path.GetDirectoryName(file)!, "*" + ScriptReader.Extension).Select(path => Path.GetFileName(path))];

    private static string Full(string repository, string path) =>
        Path.Combine(repository, path.Replace('/', Path.DirectorySeparatorChar));
}

using System.Text.Json;
using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>A command a tool of axKit Tools runs without a question, as the inventory lists it: the app, the command's canonical name and its mark (read or change).</summary>
public sealed record UnaskedRow(string App, string Name, string Mark);

/// <summary>
/// One judged entry of <c>docs/axKit/unasked-commands.json</c>: the command's canonical name, its mark, the apps it is
/// judged for (sorted), its kind (<see cref="UnaskedCommands.Kinds"/>) and why it may run unasked.
/// </summary>
public sealed record UnaskedCommand(string Name, string Mark, IReadOnlyList<string> Apps, string Kind, string Reason);

/// <summary>
/// The closed list of the commands a tool runs unasked (docs/axKit/mcp.md, "The rule", MC-7.0; the lock-down of
/// 2026-12-03): every command of the inventory (<see cref="CommandInventory"/>) that axKit Tools may run and that is
/// marked read or change runs without a question (<c>CommandGate.AsksTool</c>), so each one, app by app, is judged in
/// the list with its kind and reason: it views the window, Ctrl+Z undoes it, or it is harmless (hides or locks the
/// window). Pure; <c>tests/AxAutomate.Tests/UnaskedCommandsTests</c> holds the inventory to the list.
/// </summary>
public static class UnaskedCommands
{
    public const string Format = "axkit-unasked-commands 1";

    /// <summary>The kinds of a judged command, a closed list: it views the window, Ctrl+Z undoes it, or it hides or locks the window.</summary>
    public static readonly IReadOnlyList<string> Kinds = ["view", "undo", "harmless"];

    /// <summary>
    /// Every command the inventory says a tool runs unasked: a row axKit Tools may run (<c>ai</c>) marked read or change,
    /// by its canonical name in its app (<see cref="CommandNames.CanonicalOf"/>), a row of keys alone whose label a
    /// menu row has passed over, as <see cref="CommandMeanings"/> names them. In the order of the inventory.
    /// </summary>
    public static IReadOnlyList<UnaskedRow> Unasked(IReadOnlyList<InventoryApp> apps)
    {
        var found = new List<UnaskedRow>();
        foreach (var app in apps)
        {
            var rows = app.Commands.Where(row => !CommandInventory.PassedOver(app.Commands, row)).ToList();
            var names = rows.Select(row => new CommandName(row.Label, row.Menu)).ToList();
            for (var i = 0; i < rows.Count; i++)
            {
                var mark = rows[i].Mark;
                if (rows[i].Ai && (Same(mark, "read") || Same(mark, "change")))
                {
                    found.Add(new UnaskedRow(app.App, CommandNames.CanonicalOf(names, i), mark));
                }
            }
        }

        return found;
    }

    /// <summary>The list read: its format checked, each entry with its name, mark, apps, kind and reason; a fault throws <see cref="FormatException"/>.</summary>
    public static IReadOnlyList<UnaskedCommand> Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (JsonElements.GetString(root, "format") != Format)
        {
            throw new FormatException($"the list of unasked commands is not of the format {Format}");
        }

        if (!root.TryGetProperty("commands", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException("the list of unasked commands has no list of commands");
        }

        var commands = new List<UnaskedCommand>();
        foreach (var entry in list.EnumerateArray())
        {
            var apps = new List<string>();
            if (entry.TryGetProperty("apps", out var listed) && listed.ValueKind == JsonValueKind.Array)
            {
                apps.AddRange(listed.EnumerateArray().Select(app => app.GetString() ?? string.Empty));
            }

            commands.Add(new UnaskedCommand(
                JsonElements.GetString(entry, "name") ?? string.Empty,
                JsonElements.GetString(entry, "mark") ?? string.Empty,
                apps,
                JsonElements.GetString(entry, "kind") ?? string.Empty,
                JsonElements.GetString(entry, "reason") ?? string.Empty));
        }

        return commands;
    }

    /// <summary>
    /// What is wrong, one line each: a command that runs unasked in an app and has no entry for that app; an app of an
    /// entry where the command is gone or no longer runs unasked; a mark that is not the inventory's; an entry without
    /// its reason, of a kind not on the list, without apps or with its apps out of order; and a command listed twice
    /// for one app. Empty when the inventory and the list agree.
    /// </summary>
    public static IReadOnlyList<string> Problems(IReadOnlyList<UnaskedRow> found, IReadOnlyList<UnaskedCommand> listed)
    {
        var problems = new List<string>();
        foreach (var row in found)
        {
            var entry = listed.FirstOrDefault(command => Same(command.Name, row.Name) && command.Apps.Any(app => Same(app, row.App)));
            if (entry is null)
            {
                problems.Add($"{row.Name} in {row.App} runs unasked for axKit Tools and nobody judged it: "
                    + "add it to docs/axKit/unasked-commands.json with its kind and reason, or mark it open or act");
            }
            else if (!Same(entry.Mark, row.Mark))
            {
                problems.Add($"{row.Name} in {row.App} is marked {row.Mark} and listed as {entry.Mark} in docs/axKit/unasked-commands.json: "
                    + "judge it again under its new mark and write the mark there");
            }
        }

        foreach (var command in listed)
        {
            foreach (var app in command.Apps)
            {
                if (!found.Any(row => Same(row.Name, command.Name) && Same(row.App, app)))
                {
                    problems.Add($"{command.Name} is listed for {app} in docs/axKit/unasked-commands.json and no longer runs unasked there "
                        + "(gone, renamed, withheld from axKit Tools or marked open or act): take the app off its entry");
                }

                if (listed.Count(other => Same(other.Name, command.Name) && other.Apps.Any(one => Same(one, app))) > 1)
                {
                    problems.Add($"{command.Name} is listed more than once for {app}");
                }
            }

            if (string.IsNullOrWhiteSpace(command.Reason))
            {
                problems.Add($"{command.Name} is listed without its reason");
            }

            if (!Kinds.Contains(command.Kind.Trim()))
            {
                problems.Add($"{command.Name} is listed with the kind \"{command.Kind}\", which is none of {string.Join(", ", Kinds)}");
            }

            if (command.Apps.Count == 0)
            {
                problems.Add($"{command.Name} is listed without its apps");
            }
            else if (!command.Apps.SequenceEqual(command.Apps.Order(StringComparer.OrdinalIgnoreCase)))
            {
                problems.Add($"{command.Name} is listed with its apps out of order: {string.Join(", ", command.Apps.Order(StringComparer.OrdinalIgnoreCase))}");
            }
        }

        return problems.Distinct().ToList();
    }

    private static bool Same(string one, string other) => string.Equals(one.Trim(), other.Trim(), StringComparison.OrdinalIgnoreCase);
}

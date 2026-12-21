using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>What a section of a script is (docs/axKit/user-workflows.md WF-3): the setup before the first goal or check line, a goal, or a check.</summary>
public enum SectionKind { Setup, Goal, Check }

/// <summary>
/// A command a step runs, or names: how (<c>do Find</c>, <c>menu Larger text</c>, a chord <c>ctrl+f</c>), the app whose
/// window the step reaches (null when the script's lines do not say, <see cref="ScriptApps.ByLine"/>), and the rows of
/// that app it fits. One row is the command; several are a chord or a menu text that fits several commands of the
/// window, every one of them counted; none is a name or a text the app's rows do not hold, or a window not known.
/// </summary>
public sealed record StepCommand(string Through, string? App, IReadOnlyList<ListedCommand> Rows);

/// <summary>One step of a script: its line (from 1), its step word, its text as the script has it, and the commands it runs (none for most steps).</summary>
public sealed record CoveredStep(int Line, string Do, string Text, IReadOnlyList<StepCommand> Commands);

/// <summary>A section of a script with its steps in order: the setup (no title), a goal or a check, titled as the script titles it.</summary>
public sealed record CoveredSection(string Title, SectionKind Kind, IReadOnlyList<CoveredStep> Steps);

/// <summary>
/// One script as the coverage walks it: its folder under <c>tests/scripts</c> (an app's name, or "mcp"), its path from
/// the repository's root, its workflow's label, how many goals and checks it has (the goals as
/// <see cref="GoalCounts.Of"/> counts them, the checks as <see cref="ScriptReader.Goals"/> reads them), and its sections.
/// </summary>
public sealed record CoveredScript(string App, string Path, string Workflow, int Goals, int Checks, IReadOnlyList<CoveredSection> Sections);

/// <summary>
/// Which commands of the command inventory the scripts of <c>tests/scripts</c> reach (docs/axKit/local-help.md LH-3.2,
/// LH-3.3; <c>tools/coverage.ps1</c>), pure. <see cref="Walk"/> reads every script into one list, by app, script,
/// section and step, with each step's command when it has one: the list of the goals with their steps that LH-3.3 asks
/// for, kept nowhere yet. A step's command is found as the workflow pages find it (<see cref="Reference"/>), among the
/// rows of the app whose window the step reaches (<see cref="ScriptApps.ByLine"/>): a <c>do</c> by its name
/// (<see cref="CommandInventory.Resolve"/>), a <c>menu</c> by its text (<see cref="CommandInventory.MenuTextRows"/>),
/// and in a <c>keys</c>, <c>burst</c> or <c>quick</c> step each press with Ctrl, Alt or a function key
/// (<see cref="KeyChord.IsCommandChord"/>) by the rows that hold it (<see cref="CommandInventory.ChordRows"/>). A plain
/// key (Enter, a letter, an arrow), typed text, a window step and a call of axKit Tools run no row here. A chord or a
/// menu text that fits several rows counts every one of them, and the page counts such rows apart, so that its
/// number never claims more than it knows. <see cref="Page"/> prints the page, <see cref="Problems"/> says why it
/// cannot be made. Tested in <c>CoverageTests</c>.
/// </summary>
public static class Coverage
{
    /// <summary>The group of the keys with no menu item, in the list of the commands not reached.</summary>
    public const string NoMenu = "Keys with no menu item";

    /// <summary>The marks in the order the page names them; a mark of another word follows them.</summary>
    private static readonly string[] Marks = ["read", "open", "change", "act"];

    /// <summary>
    /// Every script walked, in the order given: its sections and steps, each step with the commands it runs.
    /// <paramref name="scripts"/> are the scripts of <see cref="GoalCounts.ScriptsFolder"/>, each path from the
    /// repository's root with forward slashes.
    /// </summary>
    public static IReadOnlyList<CoveredScript> Walk(IReadOnlyList<ReferenceScript> scripts, IReadOnlyList<InventoryApp> inventory)
    {
        var walked = new List<CoveredScript>();
        foreach (var script in scripts)
        {
            var path = script.Path.Replace('\\', '/');
            var workflow = ScriptReader.Parse(script.Lines, System.IO.Path.GetFileNameWithoutExtension(path), path);
            var apps = ScriptApps.ByLine(script.Lines);
            var steps = Flat(workflow.Steps).Select(step => Covered(step, script.Lines, apps, inventory)).ToList();

            // The setup first when the script has sections; a script with neither line is one goal (WF-3.3).
            var sections = new List<CoveredSection>();
            var setup = steps.Where(step => ScriptReader.GoalAt(workflow.Goals, step.Line) is null).ToList();
            if (setup.Count > 0)
            {
                sections.Add(new CoveredSection(string.Empty, SectionKind.Setup, setup));
            }

            sections.AddRange(workflow.Goals.Select(goal => new CoveredSection(goal.Title, goal.Check ? SectionKind.Check : SectionKind.Goal,
                [.. steps.Where(step => goal.FirstLine <= step.Line && step.Line <= goal.LastLine)])));
            walked.Add(new CoveredScript(GoalCounts.AppOf(path), path, workflow.Title,
                GoalCounts.Of(path, script.Lines, inventory).Count, workflow.Goals.Count(goal => goal.Check), sections));
        }

        return walked;
    }

    /// <summary>The steps in the order they stand, a step's <c>iffound</c> steps after it; notes left out.</summary>
    private static IEnumerable<WorkflowStep> Flat(IReadOnlyList<WorkflowStep> steps)
    {
        foreach (var step in steps.Where(step => !step.IsNote))
        {
            yield return step;
            foreach (var inner in Flat(step.Then).Concat(Flat(step.Otherwise)))
            {
                yield return inner;
            }
        }
    }

    private static CoveredStep Covered(WorkflowStep step, IReadOnlyList<string> lines, IReadOnlyList<string?> apps, IReadOnlyList<InventoryApp> inventory)
    {
        var app = step.Line >= 1 && step.Line <= apps.Count ? apps[step.Line - 1] : null;
        var text = step.Line >= 1 && step.Line <= lines.Count ? lines[step.Line - 1].Trim() : step.Do;
        var commands = new List<StepCommand>();
        switch (step.Do)
        {
            case "do":
                var name = step.Value("command");
                CommandInventory.Resolve(inventory, app, name, out var row);
                commands.Add(new StepCommand("do " + name, app, app is not null && row is not null ? [row] : []));
                break;
            case "menu":
                var item = step.Value("name");
                commands.Add(new StepCommand("menu " + item, app, CommandInventory.MenuTextRows(inventory, app, item)));
                break;
            case "keys" or "burst" or "quick" or "held":
                // A held key's own key with the keys pressed while it is down.
                foreach (var press in (step.Value("key") + " " + step.Value("keys")).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(KeyChord.IsCommandChord))
                {
                    // A chord no row holds is a control's own key (Ctrl+A in a field) or a notice's: no command.
                    var holding = CommandInventory.ChordRows(inventory, app, press);
                    if (app is null || holding.Count > 0)
                    {
                        commands.Add(new StepCommand(press, app, holding));
                    }
                }

                break;
        }

        return new CoveredStep(step.Line, step.Do, text, commands);
    }

    /// <summary>
    /// Why the page cannot be made, one line each: an app of the inventory with no script in its folder; a <c>do</c>
    /// step whose name the rows of its window's app do not find (where the app cannot be read, no app's rows find it
    /// once: WF-2.11's rule). A step whose app the inventory holds no row for is passed over, as the live check passes
    /// that app over. A <c>menu</c> step whose text no row answers is none: the inventory leaves out by design what
    /// such a step may choose (a numbered entry, a shell of the computer, WF-2.8) and holds a label that changes with
    /// the state in one state alone, so the page counts it apart. None when all is well.
    /// </summary>
    public static IReadOnlyList<string> Problems(IReadOnlyList<CoveredScript> walked, IReadOnlyList<InventoryApp> inventory)
    {
        var problems = new List<string>();
        foreach (var app in inventory.Where(app => app.Commands.Count > 0))
        {
            if (!walked.Any(script => Same(script.App, app.App)))
            {
                problems.Add($"{app.App} has commands in the inventory and no script in {GoalCounts.ScriptsFolder}/{app.App}.");
            }
        }

        foreach (var script in walked)
        {
            foreach (var step in script.Sections.SelectMany(section => section.Steps))
            {
                foreach (var command in step.Commands.Where(command => command.Rows.Count == 0))
                {
                    if (command.App is not null && !CommandInventory.Holds(inventory, command.App))
                    {
                        continue;
                    }

                    if (step.Do == "do" && command.App is null)
                    {
                        if (CommandInventory.Resolve(inventory, null, command.Through[3..], out _).Match != CommandMatch.Found)
                        {
                            problems.Add($"{script.Path}, line {step.Line}: {command.Through}: no app's rows find it once (the window's app cannot be read off the script).");
                        }
                    }
                    else if (step.Do == "do" && command.App is not null)
                    {
                        problems.Add($"{script.Path}, line {step.Line}: {command.Through}: no row of {command.App} in the inventory has that name once.");
                    }
                }
            }
        }

        return problems;
    }

    /// <summary>
    /// The page, every line ended by a line feed: a few lines of what it is; for every app of the inventory in the
    /// inventory's order (only <paramref name="onlyApp"/> when given) its scripts, goals and checks, its commands by
    /// mark and how many are never run for a tool, how many its scripts reach (in a goal; only by a chord or menu text
    /// several commands share; only from the scripts of another folder), and how many they do not, with
    /// <paramref name="unreached"/> each listed as the commands page writes a row, grouped by its first menu; then a
    /// line for the folders that are no app, the rows every app has and how many of them any app reaches, and the line
    /// for all apps. A row is reached in an app only by a step in that app's window. A row that stands the same in
    /// every app (the same line of the inventory, <see cref="CommandInventory"/>'s one line of 5.3) is counted in each
    /// app as any other row, and said apart.
    /// </summary>
    public static string Page(IReadOnlyList<CoveredScript> walked, IReadOnlyList<InventoryApp> inventory, string? onlyApp, bool unreached)
    {
        var apps = inventory.Where(app => app.Commands.Count > 0).ToList();
        var everyApp = EveryApp(apps);
        var lines = new List<string>
        {
            "# What the scripts reach of the command inventory",
            string.Empty,
            "Printed by tools/coverage.ps1 from the scripts of tests/scripts and docs/axKit/window-commands.json; kept nowhere.",
            "A command is reached when a step of a script runs it in that app's window, found as the workflow pages find a",
            "step's command: a do step by its name, a menu step by its text, a press with Ctrl, Alt or a function key by the",
            "row that holds it. A plain key, typed text, closing a window and a call of axKit Tools reach none here, and a row",
            "whose key is a text alone (a key that works only in the text, or only in the history) is reached only by its name.",
        };

        var reachedAnywhere = new HashSet<string>(StringComparer.Ordinal);
        var total = (Scripts: 0, Goals: 0, Checks: 0, Commands: 0, Reached: 0);
        foreach (var app in apps)
        {
            var counted = Counted(app, walked, inventory);
            foreach (var row in counted.Reached.Keys.Where(row => everyApp.Contains(CommandInventory.Line(row))))
            {
                reachedAnywhere.Add(CommandInventory.Line(row));
            }

            var own = walked.Where(script => Same(script.App, app.App)).ToList();
            total = (total.Scripts + own.Count, total.Goals + own.Sum(script => script.Goals), total.Checks + own.Sum(script => script.Checks),
                total.Commands + app.Commands.Count, total.Reached + counted.Reached.Count);
            if (onlyApp is null || Same(onlyApp, app.App))
            {
                lines.Add(string.Empty);
                lines.AddRange(AppLines(app, own, counted, everyApp, unreached));
            }
        }

        // The scripts of a folder that is no app of the inventory (axKit Tools' scripts): their steps count under the
        // app whose window they reach.
        var others = walked.Where(script => !apps.Any(app => Same(app.App, script.App))).GroupBy(script => script.App, StringComparer.OrdinalIgnoreCase);
        lines.Add(string.Empty);
        foreach (var folder in others.OrderBy(folder => folder.Key, StringComparer.OrdinalIgnoreCase))
        {
            var toolCalls = folder.SelectMany(script => script.Sections).SelectMany(section => section.Steps).Count(step => step.Do == "mcp call");
            lines.Add($"The folder {GoalCounts.ScriptsFolder}/{(folder.Key.Length > 0 ? folder.Key : "(none)")}: scripts {folder.Count()}, goals {folder.Sum(script => script.Goals)}, checks {folder.Sum(script => script.Checks)}; "
                + $"its steps count under the app whose window they reach; calls of axKit Tools, counted under no app: {toolCalls}.");
            total = (total.Scripts + folder.Count(), total.Goals + folder.Sum(script => script.Goals), total.Checks + folder.Sum(script => script.Checks), total.Commands, total.Reached);
        }

        lines.Add($"Rows that every app has: {everyApp.Count}, reached in at least one app: {reachedAnywhere.Count}.");
        lines.Add($"All apps: scripts {total.Scripts}, goals {total.Goals}, checks {total.Checks}, commands {total.Commands}, reached {total.Reached}, not reached {total.Commands - total.Reached}.");

        var problems = Problems(walked, inventory);
        if (problems.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("What the page cannot read:");
            lines.AddRange(problems.Select(problem => "- " + problem));
        }

        return string.Join("\n", lines) + "\n";
    }

    /// <summary>
    /// What the steps in an app's window reach of its rows: each row reached, with whether a step reached it alone
    /// (one row fitted), in a goal, and from a script of the app's own folder; how many of the steps of the app's own
    /// scripts name a command that no row holds, or press or name one in a window the lines do not say; and how many
    /// rows of keys alone were reached with their menu row.
    /// </summary>
    private sealed record AppCount(Dictionary<ListedCommand, (bool Alone, bool InGoal, bool FromOwn)> Reached, int NotFound, int NoWindow, int KeysAlone);

    private static AppCount Counted(InventoryApp app, IReadOnlyList<CoveredScript> walked, IReadOnlyList<InventoryApp> inventory)
    {
        var reached = new Dictionary<ListedCommand, (bool Alone, bool InGoal, bool FromOwn)>(ReferenceEqualityComparer.Instance);
        var held = new HashSet<ListedCommand>(app.Commands, ReferenceEqualityComparer.Instance);
        var notFound = 0;
        var noWindow = 0;
        foreach (var script in walked)
        {
            var own = Same(script.App, app.App);
            foreach (var section in script.Sections)
            {
                foreach (var command in section.Steps.SelectMany(step => step.Commands))
                {
                    if (own && command.Rows.Count == 0 && command.App is null)
                    {
                        noWindow++;
                    }
                    else if (own && command.Rows.Count == 0 && CommandInventory.Holds(inventory, command.App!))
                    {
                        notFound++;
                    }

                    if (command.App is null || !Same(command.App, app.App))
                    {
                        continue;
                    }

                    foreach (var row in command.Rows.Where(held.Contains))
                    {
                        Reach(reached, row, command.Rows.Count == 1, section.Kind == SectionKind.Goal, own);
                    }
                }
            }
        }

        // A row of keys alone whose label a menu row has is that menu row's command, listed while its item was not
        // offered (WF-2.11): the resolver passes it over, so it is reached with its menu row.
        var keysAlone = 0;
        foreach (var row in app.Commands.Where(row => CommandInventory.PassedOver(app.Commands, row) && !reached.ContainsKey(row)))
        {
            var menuRow = app.Commands.FirstOrDefault(other => !other.KeyOnly && reached.ContainsKey(other)
                && string.Equals(CommandNames.Plain(other.Label), CommandNames.Plain(row.Label), StringComparison.OrdinalIgnoreCase));
            if (menuRow is not null)
            {
                var how = reached[menuRow];
                Reach(reached, row, how.Alone, how.InGoal, how.FromOwn);
                keysAlone++;
            }
        }

        return new AppCount(reached, notFound, noWindow, keysAlone);
    }

    private static void Reach(Dictionary<ListedCommand, (bool Alone, bool InGoal, bool FromOwn)> reached, ListedCommand row, bool alone, bool inGoal, bool fromOwn)
    {
        (bool Alone, bool InGoal, bool FromOwn) was = reached.TryGetValue(row, out var before) ? before : (false, false, false);
        reached[row] = (was.Alone || alone, was.InGoal || inGoal, was.FromOwn || fromOwn);
    }

    private static List<string> AppLines(InventoryApp app, IReadOnlyList<CoveredScript> own, AppCount counted, IReadOnlySet<string> everyApp, bool unreached)
    {
        var rows = app.Commands;
        var bundle = rows.Count(row => everyApp.Contains(CommandInventory.Line(row)));
        var marks = Marks.Concat(rows.Select(row => row.Mark).Where(mark => !Marks.Contains(mark)).Distinct())
            .Select(mark => (Mark: mark, Count: rows.Count(row => row.Mark == mark)))
            .Where(mark => mark.Count > 0)
            .Select(mark => $"{(mark.Mark.Length > 0 ? mark.Mark : "no mark")} {mark.Count}");
        var reached = counted.Reached;
        var notReached = rows.Where(row => !reached.ContainsKey(row)).ToList();
        var lines = new List<string>
        {
            "## " + app.App,
            $"Scripts {own.Count}, goals {own.Sum(script => script.Goals)}, checks {own.Sum(script => script.Checks)}.",
            $"Commands {rows.Count}, {bundle} of them rows every app has: {string.Join(", ", marks)}; never run for a tool {rows.Count(row => !row.Ai)}.",
            $"Reached {reached.Count}, {reached.Keys.Count(row => everyApp.Contains(CommandInventory.Line(row)))} of them rows every app has; in a goal {reached.Values.Count(how => how.InGoal)}; "
                + $"only by a key or a menu text several commands share: {reached.Values.Count(how => !how.Alone)}; only from the scripts of another folder: {reached.Values.Count(how => !how.FromOwn)}"
                + (counted.KeysAlone > 0 ? $"; keys alone reached with the menu item of their name: {counted.KeysAlone}." : "."),
            $"Not reached {notReached.Count}, {notReached.Count(row => everyApp.Contains(CommandInventory.Line(row)))} of them rows every app has.",
        };

        if (counted.NotFound > 0 || counted.NoWindow > 0)
        {
            lines.Add($"Steps of its scripts not counted: a menu item or a command the inventory does not hold under that name {counted.NotFound} "
                + $"(a numbered entry, a name of this computer, a label that changes with the state); a command key or name in a window the script's lines do not name {counted.NoWindow}.");
        }

        if (unreached && notReached.Count > 0)
        {
            foreach (var group in notReached.GroupBy(FirstMenu, StringComparer.Ordinal))
            {
                lines.Add(string.Empty);
                lines.Add("### " + group.Key);
                lines.AddRange(group.Select(Reference.CommandLine));
            }
        }

        return lines;
    }

    /// <summary>A row's first menu, plain ("Navigation" of "Navigation, Next"), or <see cref="NoMenu"/> for a key with no menu item.</summary>
    private static string FirstMenu(ListedCommand row)
    {
        var plain = CommandNames.Plain(row.Menu);
        var comma = plain.IndexOf(", ", StringComparison.Ordinal);
        return row.KeyOnly || plain.Length == 0 ? NoMenu : comma < 0 ? plain : plain[..comma];
    }

    /// <summary>The rows, as their one line of the inventory, that every app of <paramref name="apps"/> has; none for fewer than two apps.</summary>
    public static IReadOnlySet<string> EveryApp(IReadOnlyList<InventoryApp> apps)
    {
        if (apps.Count < 2)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        var every = apps[0].Commands.Select(CommandInventory.Line).ToHashSet(StringComparer.Ordinal);
        foreach (var app in apps.Skip(1))
        {
            every.IntersectWith(app.Commands.Select(CommandInventory.Line));
        }

        return every;
    }

    /// <summary>The app of the inventory a name means: its own name in any case, or a verb of <see cref="Dispatch.Apps"/> ("calc"); null for none.</summary>
    public static string? AppNamed(IReadOnlyList<InventoryApp> inventory, string name)
    {
        var app = inventory.FirstOrDefault(known => Same(known.App, name.Trim()))?.App;
        return app ?? (Dispatch.OfVerb(name.Trim())?.Name is { } verb ? inventory.FirstOrDefault(known => Same(known.App, verb))?.App : null);
    }

    private static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
}

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>Goals of a window script placed under a task: the script's label, and the titles of its goals, or none for every goal of that script.</summary>
public sealed record TaxonomyPlacement(string Workflow, IReadOnlyList<string> Goals);

/// <summary>
/// One concrete thing done: its id, title, how far axKit gets (<see cref="Taxonomy.Reaches"/>), the ids of
/// <c>computer-tasks.json</c> it holds, the goals of the window scripts placed under it, and for a task reached in part
/// by another task's goals that task's id (empty for none), and for a task that a specification states, whole (stated)
/// or in part, and no window script walks, the section that states it (empty for none).
/// </summary>
public sealed record TaxonomyTask(string Id, string Title, string Reach, IReadOnlyList<string> ComputerTasks, IReadOnlyList<TaxonomyPlacement> Scripts, string Through, string Spec = "");

/// <summary>An aim in a person's words, with its tasks.</summary>
public sealed record TaxonomyGoal(string Id, string Title, IReadOnlyList<TaxonomyTask> Tasks);

/// <summary>A domain of a working life at a computer, with its goals.</summary>
public sealed record TaxonomyActivity(string Id, string Title, IReadOnlyList<TaxonomyGoal> Goals);

/// <summary>A way a goal is reached today, as the file names and describes it (<see cref="Taxonomy.WayIds"/>).</summary>
public sealed record TaxonomyWay(string Id, string Name, string What);

/// <summary>A rung of help: its id, its name, the row of the command inventory it is (label and menu; an empty menu matches any, an empty label is no row) and what it gives.</summary>
public sealed record TaxonomyRung(string Id, string Name, string Label, string Menu, string What);

/// <summary>A moment a person asks the system for help, with the rungs that answer it, from the lowest.</summary>
public sealed record TaxonomyMoment(string Id, string Question, IReadOnlyList<string> Rungs);

/// <summary>
/// A step of a script that names what no row of the inventory holds by design (a shell of the computer or a label with
/// axKit's version, left out on purpose; an action of the script's own list, the user's data): its app (the script's
/// folder), the step as the script writes it, and why, in words.
/// </summary>
public sealed record TaxonomyNamedStep(string App, string Step, string Why);

/// <summary>The file <c>docs/axKit/taxonomy.json</c> as read.</summary>
public sealed record TaxonomyFile(IReadOnlyList<TaxonomyWay> Ways, IReadOnlyList<TaxonomyRung> Rungs, IReadOnlyList<TaxonomyMoment> Moments, IReadOnlyList<TaxonomyActivity> Activities, IReadOnlyList<TaxonomyNamedStep> NamedSteps);

/// <summary>A step the walk does not match to a row of the inventory, as the script writes it, with its cause (an id of <see cref="Taxonomy.UnmatchedCauses"/>).</summary>
public sealed record UnmatchedStep(string Text, string Cause);

/// <summary>
/// A goal of a window script with its ways: its app (the script's folder), script, workflow's label and title; the
/// ways that reach it (ids of <see cref="Taxonomy.WayIds"/>, in that order); the lowest rung of help that needs no AI
/// and tells every step (an id of <see cref="Taxonomy.NoAiRungs"/>, empty for none); whether its steps stand on a
/// workflow page, which AI help reads (<paramref name="OnPage"/>: no way of its own, since AI help needs switching on,
/// Claude Code and the network, and its answers can be wrong); whether axHelp could run every step of it through axKit
/// Tools; how many of its steps run a command of the inventory; and the steps the walk does not match to a row of the
/// inventory (<paramref name="Unmatched"/>, each with its cause): a gap of the reading, never a fact about the person,
/// so such a goal gets no way and no rung, AI help's included.
/// </summary>
public sealed record GoalWays(string App, string Script, string Workflow, string Goal, IReadOnlyList<string> Ways, string Rung, bool OnPage, bool AxHelpRuns, int Commands, IReadOnlyList<UnmatchedStep> Unmatched);

/// <summary>An id taken out of the hierarchy for good, with why, and the id that took its place (empty for none); it is never used again.</summary>
public sealed record TaxonomyRetired(string Id, string Why, string ReplacedBy = "");

/// <summary>A workflow placed whole, with the number of goals it had when its placement was last confirmed.</summary>
public sealed record TaxonomyWhole(string Workflow, int Goals);

/// <summary>
/// The baseline <c>docs/axKit/taxonomy-baseline.json</c>: every id the hierarchy has ever had (a list that only grows),
/// the ids retired with why, and the goals' count of each workflow placed whole.
/// </summary>
public sealed record TaxonomyBaseline(IReadOnlyList<string> Ids, IReadOnlyList<TaxonomyRetired> Retired, IReadOnlyList<TaxonomyWhole> Whole);

/// <summary>
/// The tasks a person does at a computer as a hierarchy of activities, goals and tasks (<c>docs/axKit/taxonomy.json</c>),
/// every way to each goal computed from the goals' steps, and the help ladder; pure. <see cref="Read"/> reads the file,
/// <see cref="Problems"/> says why it does not hold (every computer task and every goal of the window scripts placed
/// once, ids unique and of their parent, each way, rung and reach from its closed list), <see cref="WaysOf"/> computes
/// each goal's ways from <see cref="Coverage.Walk"/>'s steps, the same reading as every other page of the scripts, and
/// <see cref="Page"/> writes <c>docs/why/goals.md</c>. <c>tools/taxonomy.ps1</c> runs it through the command line
/// (<c>AxAutomate --taxonomy</c>); tested in <c>TaxonomyTests</c>.
///
/// The ways, from a goal's steps (its <c># Goal:</c> section; window steps and calls of axKit Tools are no step of the
/// user's own): a step is a plain key (the arrows, Home, End, the page keys, Tab, Enter, Escape, Space, Backspace,
/// Delete, a typed text, closing the window), a command (a <c>do</c>, a <c>menu</c>, or a press with Ctrl, Alt or a
/// function key, with the inventory's rows <see cref="Coverage"/> found for it), a key of the place (a letter or a digit
/// pressed alone, or a chord no row of the window holds: a key of the field or the list), or unknown (a command whose
/// rows were not found). Navigation alone: every step is a plain key. A shortcut: no step unknown, and every command
/// has a key in one of its rows or the goal presses a key of the place. A menu: commands, no key of the place, nothing
/// unknown, and every command a row of the menu bar. The palette: the same as the menu, since every item of the menu bar
/// is an entry of the palette. axHelp step by step: every step is a command that a row open to axKit Tools holds, so
/// that axHelp could run each, in an app whose door the user opened (closed by default). That the goal stands on its
/// workflow page (<see cref="Reference"/>: a step of input), which Ask about this window and axHelp answer from, is no
/// way: it is <see cref="GoalWays.OnPage"/>.
///
/// The lowest rung that reaches a goal, by one rule: each step is told by a rung, and the goal's rung is the highest
/// its steps need. A plain key or a key of the place is told by no rung of the inventory: its rung is the keys of the
/// window alone (<c>keys</c>). A command that is an item of the menu bar is told by the menu bar; a command that is a key
/// with no menu item by the command palette, which lists those keys (the inventory's rows say which). A goal on no page
/// has no rung. A goal with a step the walk does not match to a row of the inventory has no way and no rung either, and
/// is counted in a class of its own (<see cref="GoalWays.Unmatched"/>), never as reached by AI help, each step with its
/// cause (<see cref="UnmatchedCauses"/>, the first that fits): in a window the script adopts (<c>adopt</c>), whose app
/// its lines do not name, so the walk asks no app's rows; a numbered entry of a list, which the inventory leaves out on
/// purpose (<see cref="CommandInventory.Kept"/>); a name the inventory leaves out on purpose or never holds (a shell of
/// the computer, a label with axKit's version, an action of the script's own list), as the file's <c>namedSteps</c>
/// list says; else a command the inventory does not list yet, which leaves the class when the
/// inventory is written again from the windows.
/// </summary>
public static class Taxonomy
{
    public const string Format = "axkit-taxonomy 1";

    /// <summary>The file's path from the repository's root.</summary>
    public const string FilePath = "docs/axKit/taxonomy.json";

    /// <summary>The page's path from the repository's root.</summary>
    public const string PagePath = "docs/why/goals.md";

    /// <summary>The closed list of the ways, in the page's order; the file's list is held to it.</summary>
    public static readonly IReadOnlyList<string> WayIds = ["navigation", "shortcut", "menu", "palette", "axhelp"];

    /// <summary>
    /// The closed list of how far axKit gets with a task, told apart by what shows it: reaches, a window script walks it;
    /// stated, a specification states it whole and no window script walks it yet; in part, a window script walks part
    /// of it, a specification states part of it, or another task's goals reach part of it; not yet. The first, the third
    /// and the last are <c>computer-tasks.json</c>'s.
    /// </summary>
    public static readonly IReadOnlyList<string> Reaches = ["reaches", "stated", "in part", "not yet"];

    /// <summary>
    /// The closed list of why a step is not matched to a row of the inventory, in the order the walk tells them apart
    /// (see the class's summary): adopted, numbered, named, inventory.
    /// </summary>
    public static readonly IReadOnlyList<string> UnmatchedCauses = ["adopted", "numbered", "named", "inventory"];

    /// <summary>The rungs that need no AI this code gives a goal as its lowest, from the lowest; each must be a rung of the file, in this order.</summary>
    public static readonly IReadOnlyList<string> NoAiRungs = ["keys", "menu", "palette"];

    /// <summary>The rungs of AI help, which the page counts apart; each must be a rung of the file.</summary>
    public static readonly IReadOnlyList<string> AiRungs = ["ask-window", "axhelp"];

    /// <summary>The baseline's path from the repository's root.</summary>
    public const string BaselinePath = "docs/axKit/taxonomy-baseline.json";

    public const string BaselineFormat = "axkit-taxonomy-baseline 1";

    /// <summary>
    /// The key of the rung with no row, the menu bar: Windows' own, which <c>AxKit.Forms/BundleKeys</c> names in its
    /// summary as one that needs no constant (Alt, with F10).
    /// </summary>
    public const string MenuBarKey = "Alt";

    private static readonly Regex Name = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant);

    /// <summary>The key names a goal's title never holds (WF-3.4: no key named).</summary>
    private static readonly Regex KeyName = new(@"\b(Ctrl|Alt|Shift|Enter|Escape|F[1-9]|F1[0-2])\b", RegexOptions.CultureInvariant);

    private enum StepKind { Plain, Command, PlaceKey, Unknown }

    private sealed record Classified(StepKind Kind, IReadOnlyList<ListedCommand> Rows, string Text = "", string Cause = "");

    // ---- the file ----

    /// <summary>The file read; null when it is not JSON of this format with its four lists.</summary>
    public static TaxonomyFile? Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Text(root, "format") != Format)
            {
                return null;
            }

            if (!HasArray(root, "ways", out var ways) || !HasArray(root, "rungs", out var rungs) || !HasArray(root, "moments", out var moments) || !HasArray(root, "activities", out var activities))
            {
                return null;
            }

            return new TaxonomyFile(
                [.. ways.EnumerateArray().Select(way => new TaxonomyWay(Text(way, "id"), Text(way, "name"), Text(way, "what")))],
                [.. rungs.EnumerateArray().Select(rung => new TaxonomyRung(Text(rung, "id"), Text(rung, "name"), Text(rung, "label"), Text(rung, "menu"), Text(rung, "what")))],
                [.. moments.EnumerateArray().Select(moment => new TaxonomyMoment(Text(moment, "id"), Text(moment, "question"), Texts(moment, "rungs")))],
                [.. activities.EnumerateArray().Select(activity => new TaxonomyActivity(Text(activity, "id"), Text(activity, "title"),
                    [.. Items(activity, "goals").Select(goal => new TaxonomyGoal(Text(goal, "id"), Text(goal, "title"),
                        [.. Items(goal, "tasks").Select(task => new TaxonomyTask(Text(task, "id"), Text(task, "title"), Text(task, "reach"), Texts(task, "computerTasks"),
                            [.. Items(task, "scripts").Select(placed => new TaxonomyPlacement(Text(placed, "workflow"), Texts(placed, "goals")))], Text(task, "through"), Text(task, "spec")))]))]))],
                [.. Items(root, "namedSteps").Select(named => new TaxonomyNamedStep(Text(named, "app"), Text(named, "step"), Text(named, "why")))]);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Every task of the file, in its order.</summary>
    public static IEnumerable<TaxonomyTask> Tasks(TaxonomyFile file) => file.Activities.SelectMany(activity => activity.Goals).SelectMany(goal => goal.Tasks);

    // ---- what the file must hold ----

    /// <summary>
    /// Why the file does not hold, one line each, none when it does: the ways not the closed list of the code; a rung or
    /// a moment without its id, name or words, twice, of a rung not in the list, or a rung whose row no app of the
    /// inventory has; an id not of its parent or twice; a title missing, or a goal's title that names a key; a reach not
    /// of the closed list, or not what the task's goals say; a task of <paramref name="computerTasks"/> placed never or
    /// twice, or an id that is none of them; a goal of the scripts placed never or twice, or a placement that names a
    /// script or a goal no script has.
    /// </summary>
    public static IReadOnlyList<string> Problems(TaxonomyFile file, IReadOnlyList<CoveredScript> walked, IReadOnlyList<string> computerTasks, IReadOnlyList<InventoryApp> inventory)
    {
        var problems = new List<string>();
        var ways = file.Ways.Select(way => way.Id).ToList();
        if (!ways.SequenceEqual(WayIds, StringComparer.Ordinal))
        {
            problems.Add($"ways are {string.Join(", ", ways)}; the code computes {string.Join(", ", WayIds)}, in that order.");
        }

        foreach (var way in file.Ways.Where(way => way.Name.Trim().Length == 0 || way.What.Trim().Length == 0))
        {
            problems.Add($"the way '{way.Id}' lacks its name or its words.");
        }

        var rungIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rung in file.Rungs)
        {
            if (!Name.IsMatch(rung.Id) || !rungIds.Add(rung.Id))
            {
                problems.Add($"the rung '{rung.Id}' is twice, or its id is not a name in lower case.");
            }

            if (rung.Name.Trim().Length == 0 || rung.What.Trim().Length == 0)
            {
                problems.Add($"the rung '{rung.Id}' lacks its name or its words.");
            }

            if (rung.Label.Length > 0 && !inventory.Any(app => app.Commands.Any(row => IsRow(row, rung))))
            {
                problems.Add($"the rung '{rung.Id}' is the row '{rung.Label}' of {(rung.Menu.Length > 0 ? $"the menu {rung.Menu}" : "any menu")}, which no app of the inventory has.");
            }
        }

        foreach (var id in NoAiRungs.Concat(AiRungs).Where(id => !rungIds.Contains(id)))
        {
            problems.Add($"the rung '{id}', which the code gives goals, is not in the file's rungs.");
        }

        var order = file.Rungs.Select(rung => rung.Id).ToList();
        if (!NoAiRungs.Where(order.Contains).SequenceEqual(order.Where(NoAiRungs.Contains), StringComparer.Ordinal))
        {
            problems.Add($"the rungs that need no AI stand out of the code's order: {string.Join(", ", NoAiRungs)}.");
        }

        var momentIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var moment in file.Moments)
        {
            if (!Name.IsMatch(moment.Id) || !momentIds.Add(moment.Id))
            {
                problems.Add($"the moment '{moment.Id}' is twice, or its id is not a name in lower case.");
            }

            if (moment.Question.Trim().Length == 0 || moment.Rungs.Count == 0)
            {
                problems.Add($"the moment '{moment.Id}' lacks its question or its rungs.");
            }

            foreach (var rung in moment.Rungs.Where(rung => !rungIds.Contains(rung)))
            {
                problems.Add($"the moment '{moment.Id}' names the rung '{rung}', which is none of the file's.");
            }

            if (moment.Rungs.Distinct(StringComparer.Ordinal).Count() != moment.Rungs.Count)
            {
                problems.Add($"the moment '{moment.Id}' names a rung twice.");
            }

            var places = moment.Rungs.Select(rung => order.IndexOf(rung)).ToList();
            if (places.Zip(places.Skip(1)).Any(pair => pair.First >= pair.Second))
            {
                problems.Add($"the moment '{moment.Id}' names its rungs out of the file's order: from the lowest, as the rungs list has them.");
            }
        }

        problems.AddRange(HierarchyProblems(file));
        problems.AddRange(ComputerTaskProblems(file, computerTasks));
        problems.AddRange(PlacementProblems(file, walked));
        problems.AddRange(NamedStepProblems(file, walked));
        return problems;
    }

    /// <summary>
    /// A named step without its app, step or why, or one that no goal of its app has unmatched as a command the inventory
    /// does not list (the walk matches it now, or no script has it): the list only names what stays unmatched.
    /// </summary>
    private static IEnumerable<string> NamedStepProblems(TaxonomyFile file, IReadOnlyList<CoveredScript> walked)
    {
        var unmatched = WaysOf(walked).SelectMany(goal => goal.Unmatched.Where(step => step.Cause == "inventory").Select(step => Key(goal.App, step.Text)))
            .ToHashSet(StringComparer.Ordinal);
        foreach (var named in file.NamedSteps)
        {
            if (named.App.Length == 0 || named.Step.Length == 0 || named.Why.Trim().Length == 0)
            {
                yield return $"the named step '{named.Step}' of '{named.App}' lacks its app, its step or its why.";
            }
            else if (!unmatched.Contains(Key(named.App, named.Step)))
            {
                yield return $"the named step '{named.Step}' of '{named.App}' is no step of that app the walk leaves unmatched as a command the inventory does not list: the walk matches it now, or no script has it.";
            }
        }
    }

    private static IEnumerable<string> HierarchyProblems(TaxonomyFile file)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var byId = Tasks(file).GroupBy(task => task.Id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        if (file.Activities.Count == 0)
        {
            yield return "the file has no activity.";
        }

        foreach (var activity in file.Activities)
        {
            if (!Name.IsMatch(activity.Id) || !ids.Add(activity.Id))
            {
                yield return $"the activity '{activity.Id}' is twice, or its id is not a name in lower case.";
            }

            if (activity.Title.Trim().Length == 0 || activity.Goals.Count == 0)
            {
                yield return $"the activity '{activity.Id}' lacks its title or its goals.";
            }

            foreach (var goal in activity.Goals)
            {
                if (!OfParent(goal.Id, activity.Id) || !ids.Add(goal.Id))
                {
                    yield return $"the goal '{goal.Id}' is twice, or its id is not '{activity.Id}.' and a name.";
                }

                if (goal.Title.Trim().Length == 0 || !char.IsUpper(goal.Title[0]) || goal.Tasks.Count == 0)
                {
                    yield return $"the goal '{goal.Id}' lacks its title, a capital at its start, or its tasks.";
                }

                if (KeyName.IsMatch(goal.Title))
                {
                    yield return $"the goal '{goal.Id}' names a key in its title: a goal says the aim, never the key (docs/axKit/user-workflows.md WF-3.4).";
                }

                foreach (var task in goal.Tasks)
                {
                    if (!OfParent(task.Id, goal.Id) || !ids.Add(task.Id))
                    {
                        yield return $"the task '{task.Id}' is twice, or its id is not '{goal.Id}.' and a name.";
                    }

                    if (task.Title.Trim().Length == 0)
                    {
                        yield return $"the task '{task.Id}' has no title.";
                    }

                    foreach (var line in ReachProblems(task, byId))
                    {
                        yield return line;
                    }
                }
            }
        }
    }

    private static IEnumerable<string> ReachProblems(TaxonomyTask task, IReadOnlyDictionary<string, TaxonomyTask> byId)
    {
        if (!Reaches.Contains(task.Reach, StringComparer.Ordinal))
        {
            yield return $"the task '{task.Id}' has the reach '{task.Reach}': {string.Join(", ", Reaches)}.";
            yield break;
        }

        var placed = task.Scripts.Count > 0;
        var through = task.Through.Length > 0;
        var spec = task.Spec.Length > 0;
        if (task.Reach == "not yet" && (placed || through || spec))
        {
            yield return $"the task '{task.Id}' is not reached yet and has goals of the scripts, a through or a spec.";
        }

        if (task.Reach == "reaches" && !placed && !through)
        {
            yield return $"the task '{task.Id}' is reached (reaches) and has neither goals of the scripts nor a through: a reached task is walked by a script.";
        }

        if (task.Reach == "in part" && !placed && !through && !spec)
        {
            yield return $"the task '{task.Id}' is reached (in part) and has neither goals of the scripts nor a through nor a spec: a task reached in part is walked in part by a script, stated in part by a specification, or reached in part by another task.";
        }

        if (task.Reach == "stated" && (!spec || placed || through))
        {
            yield return $"the task '{task.Id}' is stated and has no spec, or has goals of the scripts or a through: a stated task is stated whole by a specification and walked by no script.";
        }

        if ((placed ? 1 : 0) + (through ? 1 : 0) + (spec ? 1 : 0) > 1)
        {
            yield return $"the task '{task.Id}' has more than one of goals of the scripts, a through and a spec: one of them.";
        }

        if (spec && task.Reach == "reaches")
        {
            yield return $"the task '{task.Id}' reaches by a spec alone: a task a specification states whole and no script walks is stated.";
        }

        if (through && (!byId.TryGetValue(task.Through, out var other) || other.Scripts.Count == 0))
        {
            yield return $"the task '{task.Id}' goes through '{task.Through}', which is no task with goals of the scripts.";
        }
    }

    private static IEnumerable<string> ComputerTaskProblems(TaxonomyFile file, IReadOnlyList<string> computerTasks)
    {
        var known = new HashSet<string>(computerTasks, StringComparer.Ordinal);
        var placed = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var task in Tasks(file))
        {
            foreach (var id in task.ComputerTasks)
            {
                if (!known.Contains(id))
                {
                    yield return $"the task '{task.Id}' holds '{id}', which is no task of computer-tasks.json.";
                }

                if (!placed.TryGetValue(id, out var under))
                {
                    placed[id] = under = [];
                }

                under.Add(task.Id);
            }
        }

        foreach (var id in computerTasks)
        {
            if (!placed.TryGetValue(id, out var under))
            {
                yield return $"the task '{id}' of computer-tasks.json is placed under no task.";
            }
            else if (under.Count > 1)
            {
                yield return $"the task '{id}' of computer-tasks.json is placed {under.Count} times: {string.Join(", ", under)}.";
            }
        }
    }

    private static IEnumerable<string> PlacementProblems(TaxonomyFile file, IReadOnlyList<CoveredScript> walked)
    {
        var goals = ScriptGoals(walked);
        var byWorkflow = goals.GroupBy(goal => goal.Workflow, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Select(goal => goal.Goal).ToList(), StringComparer.Ordinal);
        var count = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var whole = new Dictionary<string, string>(StringComparer.Ordinal);
        var byGoal = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var task in Tasks(file))
        {
            foreach (var placed in task.Scripts)
            {
                if (!byWorkflow.TryGetValue(placed.Workflow, out var titles))
                {
                    yield return $"the task '{task.Id}' names the workflow '{placed.Workflow}', the label of no script of {GoalCounts.ScriptsFolder} that has a goal.";
                    continue;
                }

                if (placed.Goals.Count == 0)
                {
                    if (whole.TryGetValue(placed.Workflow, out var before) || byGoal.TryGetValue(placed.Workflow, out before))
                    {
                        yield return $"the task '{task.Id}' places the whole workflow '{placed.Workflow}', which '{before}' places as well: a workflow is placed whole once, or goal by goal.";
                    }

                    whole[placed.Workflow] = task.Id;
                }
                else
                {
                    if (whole.TryGetValue(placed.Workflow, out var before))
                    {
                        yield return $"the task '{task.Id}' places goals of the workflow '{placed.Workflow}', which '{before}' places whole: a workflow is placed whole once, or goal by goal.";
                    }

                    byGoal.TryAdd(placed.Workflow, task.Id);
                }

                foreach (var title in placed.Goals.Count == 0 ? titles : placed.Goals)
                {
                    if (!titles.Contains(title, StringComparer.Ordinal))
                    {
                        yield return $"the task '{task.Id}' names the goal '{title}' of '{placed.Workflow}', which that script does not have.";
                        continue;
                    }

                    var key = Key(placed.Workflow, title);
                    if (!count.TryGetValue(key, out var under))
                    {
                        count[key] = under = [];
                    }

                    under.Add(task.Id);
                }
            }
        }

        foreach (var goal in goals)
        {
            if (!count.TryGetValue(Key(goal.Workflow, goal.Goal), out var under))
            {
                yield return $"the goal '{goal.Goal}' of '{goal.Workflow}' ({goal.Script}) is placed under no task.";
            }
            else if (under.Count > 1)
            {
                yield return $"the goal '{goal.Goal}' of '{goal.Workflow}' is placed {under.Count} times: {string.Join(", ", under)}.";
            }
        }
    }

    /// <summary>Every goal of the scripts, as <see cref="GoalCounts.Of"/> counts them: a <c># Goal:</c> section, or a script with no section as one goal; never a check.</summary>
    private static List<(string App, string Script, string Workflow, string Goal, CoveredSection Section)> ScriptGoals(IReadOnlyList<CoveredScript> walked) =>
        [.. walked.SelectMany(script => script.Sections.Where(section => section.Kind == SectionKind.Goal)
            .Select(section => (script.App, script.Path, script.Workflow, section.Title, section)))];

    /// <summary>
    /// Where a task's reach is not what <c>computer-tasks.json</c> says of a task it holds (its <c>axKit.reach</c>), one
    /// line each; <paramref name="computerTasks"/> are the ids with their reach.
    /// </summary>
    public static IReadOnlyList<string> ReachDisagreements(TaxonomyFile file, IReadOnlyList<(string Id, string Reach)> computerTasks)
    {
        var reaches = computerTasks.GroupBy(task => task.Id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().Reach, StringComparer.Ordinal);
        return [.. Tasks(file).SelectMany(task => task.ComputerTasks
            .Where(id => reaches.TryGetValue(id, out var reach) && reach != task.Reach)
            .Select(id => $"the task '{task.Id}' is '{task.Reach}' and holds '{id}', which computer-tasks.json says is '{reaches[id]}': one of the two is wrong."))];
    }

    // ---- the baseline ----

    /// <summary>Every id of the hierarchy, activities, goals and tasks, in the file's order.</summary>
    public static IEnumerable<string> Ids(TaxonomyFile file) =>
        file.Activities.SelectMany(activity => new[] { activity.Id }.Concat(activity.Goals.SelectMany(goal => new[] { goal.Id }.Concat(goal.Tasks.Select(task => task.Id)))));

    /// <summary>Each workflow placed whole, with the goals it has now, by label.</summary>
    public static IReadOnlyList<TaxonomyWhole> WholeCounts(TaxonomyFile file, IReadOnlyList<CoveredScript> walked)
    {
        var counts = ScriptGoals(walked).GroupBy(goal => goal.Workflow, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        return [.. Tasks(file).SelectMany(task => task.Scripts).Where(placed => placed.Goals.Count == 0).Select(placed => placed.Workflow)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
            .Select(workflow => new TaxonomyWhole(workflow, counts.TryGetValue(workflow, out var count) ? count : 0))];
    }

    /// <summary>
    /// Why the file does not hold to the baseline, one line each: an id not in it (a new id is taken in by a write); an id
    /// of the baseline no longer in the file and not retired (an id is never renamed or dropped); a retired id in the
    /// file again, retired without why, or never in the baseline; a workflow placed whole whose goals are not as many as
    /// the baseline confirmed (a goal added to it joins its task only when <c>tools/taxonomy.ps1 -Confirm</c> confirms it), or a workflow the
    /// baseline holds as whole that is no longer placed so.
    /// </summary>
    public static IReadOnlyList<string> BaselineProblems(TaxonomyFile file, IReadOnlyList<CoveredScript> walked, TaxonomyBaseline baseline)
    {
        var problems = new List<string>();
        var known = new HashSet<string>(baseline.Ids, StringComparer.Ordinal);
        var present = new HashSet<string>(Ids(file), StringComparer.Ordinal);
        var retired = baseline.Retired.ToDictionary(item => item.Id, item => item.Why, StringComparer.Ordinal);
        foreach (var id in Ids(file).Where(id => !known.Contains(id)))
        {
            problems.Add($"the id '{id}' is not in the baseline ({BaselinePath}): run tools\\taxonomy.ps1 -Confirm, which takes a new id in; an id is never renamed.");
        }

        foreach (var id in baseline.Ids.Where(id => !present.Contains(id) && !retired.ContainsKey(id)))
        {
            problems.Add($"the id '{id}' of the baseline is in the file no more: an id is never renamed or dropped; put it back, or retire it in the baseline with why.");
        }

        foreach (var item in baseline.Retired)
        {
            if (present.Contains(item.Id))
            {
                problems.Add($"the id '{item.Id}' is retired and in the file again: a retired id is never used again.");
            }

            if (item.Why.Trim().Length == 0 || !known.Contains(item.Id))
            {
                problems.Add($"the retired id '{item.Id}' lacks its why, or was never in the baseline.");
            }

            if (item.ReplacedBy.Length > 0 && !present.Contains(item.ReplacedBy))
            {
                problems.Add($"the retired id '{item.Id}' is replaced by '{item.ReplacedBy}', which is no id of the file.");
            }
        }

        var confirmed = baseline.Whole.ToDictionary(whole => whole.Workflow, whole => whole.Goals, StringComparer.Ordinal);
        var now = WholeCounts(file, walked);
        foreach (var whole in now)
        {
            if (!confirmed.TryGetValue(whole.Workflow, out var count) || count != whole.Goals)
            {
                problems.Add($"the workflow '{whole.Workflow}', placed whole, has {whole.Goals} goals and the baseline {(confirmed.ContainsKey(whole.Workflow) ? count.ToString(CultureInfo.InvariantCulture) : "none")}: see that every goal of it belongs to the task it is placed under, then run tools\\taxonomy.ps1 -Confirm, which confirms it.");
            }
        }

        foreach (var workflow in confirmed.Keys.Where(workflow => !now.Any(whole => whole.Workflow == workflow)))
        {
            problems.Add($"the baseline holds the workflow '{workflow}' as placed whole, and it is so placed no more: run tools\\taxonomy.ps1 -Confirm.");
        }

        return problems;
    }

    /// <summary>The baseline a write leaves: every id of the file taken in (none dropped), the retired kept, the counts of the workflows placed whole confirmed.</summary>
    public static TaxonomyBaseline Grown(TaxonomyFile file, IReadOnlyList<CoveredScript> walked, TaxonomyBaseline baseline) =>
        new([.. baseline.Ids.Concat(Ids(file)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)], baseline.Retired, WholeCounts(file, walked));

    /// <summary>The baseline read; an empty one for null, and null when it is not JSON of its format.</summary>
    public static TaxonomyBaseline? ReadBaseline(string? json)
    {
        if (json is null)
        {
            return new TaxonomyBaseline([], [], []);
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Text(root, "format") != BaselineFormat)
            {
                return null;
            }

            return new TaxonomyBaseline(Texts(root, "ids"),
                [.. Items(root, "retired").Select(item => new TaxonomyRetired(Text(item, "id"), Text(item, "why"), Text(item, "replacedBy")))],
                [.. Items(root, "whole").Select(item => new TaxonomyWhole(Text(item, "workflow"), item.TryGetProperty("goals", out var goals) && goals.ValueKind == JsonValueKind.Number ? goals.GetInt32() : 0))]);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The baseline as written, one entry a line, every line ended by a line feed.</summary>
    public static string WriteBaseline(TaxonomyBaseline baseline)
    {
        var lines = new List<string>
        {
            "{",
            $"  \"format\": {Quote(BaselineFormat)},",
            "  \"about\": " + Quote("The ids of docs/axKit/taxonomy.json held stable: ids, every id the hierarchy has ever had, a list that only grows (tools/taxonomy.ps1 -Confirm takes a new one in, and nothing else writes this file); retired, an id taken out for good with why and, for a task merged into another, replacedBy, the id that holds it now, by hand, never used again; whole, each workflow placed whole with the number of its goals when its placement was last confirmed, so that a goal added to it is never placed without a word. An id is never renamed or reused. TaxonomyTests holds it.") + ",",
            "  \"ids\": [",
        };
        lines.AddRange(baseline.Ids.Select((id, index) => $"    {Quote(id)}{(index < baseline.Ids.Count - 1 ? "," : string.Empty)}"));
        lines.Add("  ],");
        lines.Add("  \"retired\": [");
        lines.AddRange(baseline.Retired.Select((item, index) => $"    {{ \"id\": {Quote(item.Id)}, \"why\": {Quote(item.Why)}{(item.ReplacedBy.Length > 0 ? $", \"replacedBy\": {Quote(item.ReplacedBy)}" : string.Empty)} }}{(index < baseline.Retired.Count - 1 ? "," : string.Empty)}"));
        lines.Add("  ],");
        lines.Add("  \"whole\": [");
        lines.AddRange(baseline.Whole.Select((item, index) => $"    {{ \"workflow\": {Quote(item.Workflow)}, \"goals\": {item.Goals.ToString(CultureInfo.InvariantCulture)} }}{(index < baseline.Whole.Count - 1 ? "," : string.Empty)}"));
        lines.Add("  ]");
        lines.Add("}");
        return string.Join("\n", lines) + "\n";
    }

    private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    // ---- the ways ----

    /// <summary>Every goal of the scripts with its ways and its lowest rung, in the walk's order (see the class's summary for the rules).</summary>
    /// <remarks><paramref name="named"/> is the file's <c>namedSteps</c>: a step it names, by app and text, has the cause <c>named</c> in place of <c>inventory</c>.</remarks>
    public static IReadOnlyList<GoalWays> WaysOf(IReadOnlyList<CoveredScript> walked, IReadOnlyList<TaxonomyNamedStep>? named = null)
    {
        var names = (named ?? []).Select(step => Key(step.App, step.Step)).ToHashSet(StringComparer.Ordinal);
        return [.. ScriptGoals(walked).Select(goal => Ways(goal.App, goal.Script, goal.Workflow, goal.Goal, goal.Section, names))];
    }

    private static GoalWays Ways(string app, string script, string workflow, string goal, CoveredSection section, HashSet<string> named)
    {
        var steps = new List<Classified>();
        var onPage = false;
        foreach (var step in section.Steps)
        {
            if (!ScriptReader.IsInput(step.Text))
            {
                continue;
            }

            onPage = true;
            if (step.Text.StartsWith("iffound ", StringComparison.Ordinal))
            {
                // What answers what may come is no step of the goal's own (WG-3.3).
                continue;
            }

            steps.AddRange(Classify(step));
        }

        var commands = steps.Where(step => step.Kind == StepKind.Command).ToList();
        var placeKey = steps.Any(step => step.Kind == StepKind.PlaceKey);
        var unknown = steps.Any(step => step.Kind == StepKind.Unknown);
        var navigation = steps.Count > 0 && steps.All(step => step.Kind == StepKind.Plain);
        var shortcut = (commands.Count > 0 || placeKey) && !unknown && commands.All(command => command.Rows.Any(HasKey));
        var menu = commands.Count > 0 && !placeKey && !unknown && commands.All(command => command.Rows.Any(OnMenu));
        var ways = new List<string>();
        if (navigation)
        {
            ways.Add("navigation");
        }

        if (shortcut)
        {
            ways.Add("shortcut");
        }

        if (menu)
        {
            ways.Add("menu");
            ways.Add("palette");
        }

        var runs = commands.Count > 0 && commands.Count == steps.Count && commands.All(command => command.Rows.Any(row => row.Ai));
        if (runs)
        {
            ways.Add("axhelp");
        }

        // Each step's rung, by its place in NoAiRungs; the goal's is the highest its steps need.
        var rung = string.Empty;
        if (onPage && !unknown)
        {
            var needed = steps.Select(step => step.Kind == StepKind.Command ? (step.Rows.Any(OnMenu) ? 1 : 2) : 0).DefaultIfEmpty(0).Max();
            rung = NoAiRungs[needed];
        }

        var unmatched = steps.Where(step => step.Kind == StepKind.Unknown)
            .Select(step => new UnmatchedStep(step.Text, step.Cause == "inventory" && named.Contains(Key(app, step.Text)) ? "named" : step.Cause))
            .DistinctBy(step => step.Text, StringComparer.Ordinal).ToList();
        return new GoalWays(app, script, workflow, goal, ways, rung, onPage, runs, commands.Count, unmatched);
    }

    /// <summary>A step of input as plain keys, commands, keys of the place and unknowns; window steps and calls of axKit Tools give none.</summary>
    private static IEnumerable<Classified> Classify(CoveredStep step)
    {
        switch (step.Do)
        {
            case "type" or "close":
                yield return new Classified(StepKind.Plain, []);
                break;
            case "do" or "menu":
                var rows = step.Commands.Count > 0 ? step.Commands[0].Rows : [];
                var known = step.Commands.Count > 0 && step.Commands[0].App is not null;
                var cause = !known ? "adopted"
                    : step.Do == "menu" && CommandInventory.IsNumberedEntry(step.Text[5..].Trim()) ? "numbered"
                    : "inventory";
                yield return new Classified(rows.Count > 0 ? StepKind.Command : StepKind.Unknown, rows, step.Text, cause);
                break;
            case "keys" or "burst" or "quick" or "held":
                foreach (var press in Presses(step))
                {
                    if (KeyChord.IsCommandChord(press))
                    {
                        var found = step.Commands.FirstOrDefault(command => string.Equals(command.Through, press, StringComparison.OrdinalIgnoreCase));
                        yield return found is null ? new Classified(StepKind.PlaceKey, [])
                            : found.Rows.Count > 0 ? new Classified(StepKind.Command, found.Rows)
                            : new Classified(StepKind.Unknown, [], $"{step.Do} {press}", found.App is null ? "adopted" : "inventory");
                    }
                    else
                    {
                        yield return new Classified(IsLetter(press) ? StepKind.PlaceKey : StepKind.Plain, []);
                    }
                }

                break;
        }
    }

    /// <summary>The presses of a keys step, as <see cref="GoalCounts"/> reads them: a quick step's pace and a held step's pace, repeats and word are none.</summary>
    private static IEnumerable<string> Presses(CoveredStep step)
    {
        var words = step.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToList();
        var skip = step.Do switch
        {
            "quick" => 1,
            "held" => words.FirstOrDefault() == HeldPlan.ResentWord ? 3 : 2,
            _ => 0,
        };
        return words.Skip(skip);
    }

    /// <summary>A letter or a digit pressed alone, with Shift or without: a key of the place it is pressed in.</summary>
    private static bool IsLetter(string press) =>
        KeyChord.Parse(press) is { } parsed && !parsed.Ctrl && !parsed.Alt && parsed.Code is (>= 65 and <= 90) or (>= 48 and <= 57);

    private static bool HasKey(ListedCommand row) => row.Key.Length > 0 || row.Also.Count > 0 || row.KeyText.Length > 0;

    private static bool OnMenu(ListedCommand row) => !row.KeyOnly && row.Menu.Length > 0;

    private static bool IsRow(ListedCommand row, TaxonomyRung rung) =>
        string.Equals(row.Label, rung.Label, StringComparison.Ordinal) && (rung.Menu.Length == 0 || string.Equals(row.Menu, rung.Menu, StringComparison.Ordinal));

    // ---- the page ----

    /// <summary>
    /// The page, <c>docs/why/goals.md</c>, every line ended by a line feed: what it is; the totals (activities, goals,
    /// tasks by reach, the computer tasks and the goals of the scripts placed, the goals by way and by lowest rung); the
    /// ways; the rungs, each with its key and the apps that have it, read from the inventory; the moments of asking for
    /// help with their rungs; then one heading per activity, one per goal, and per task a line with its reach and under it
    /// labelled lines: its goals of the scripts by way and by rung, its links to the benchmark's rows and to the goals'
    /// workflow pages, one a line.
    /// <paramref name="computerTasks"/> are the ids and titles of <c>computer-tasks.json</c>, which head the benchmark's
    /// rows; <paramref name="pages"/> the workflow pages (<see cref="Reference.Pages"/>), whose headings the links name.
    /// </summary>
    public static string Page(TaxonomyFile file, IReadOnlyList<CoveredScript> walked, IReadOnlyList<InventoryApp> inventory,
        IReadOnlyList<(string Id, string Title)> computerTasks, IReadOnlyList<ReferencePage> pages)
    {
        var placed = WaysOf(walked, file.NamedSteps);
        var ways = placed.GroupBy(goal => Key(goal.Workflow, goal.Goal), StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var anchors = Anchors(pages);
        var taskTitles = computerTasks.ToDictionary(task => task.Id, task => task.Title, StringComparer.Ordinal);
        var tasks = Tasks(file).ToList();
        var byId = tasks.GroupBy(task => task.Id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var wayNames = file.Ways.ToDictionary(way => way.Id, way => way.Name, StringComparer.Ordinal);
        var rungNames = file.Rungs.ToDictionary(rung => rung.Id, rung => rung.Name, StringComparer.Ordinal);

        var lines = new List<string>
        {
            "# The goals: what a person does at a computer, and every way axKit reaches each",
            string.Empty,
            "Written by `tools/taxonomy.ps1` from [`docs/axKit/taxonomy.json`](../axKit/taxonomy.json), the window scripts of `tests/scripts` and [the command inventory](../axKit/window-commands.json), never by hand.",
            string.Empty,
            "1. The tasks a person does at a computer stand here in three levels: an activity, the goals under it, and the tasks under a goal. Every task of [the list of computing tasks](tasks.md) and every goal of axKit's window scripts is placed once.",
            "2. A task's reach is told by what shows it: reaches, a window script walks it; stated, a specification of an app states it whole and no window script walks it yet; in part, a window script walks part of it, a specification states part of it, or another task's goals reach part of it; not yet otherwise.",
            "3. The ways to a goal are counted from the steps of its window script and the command inventory, never written by hand. A goal of a script is one the automated checks play as its page writes it.",
            "4. The help ladder is the order in which a person can ask axKit for help, from the lowest rung. Each goal of a script is counted at the lowest rung that needs no AI and tells every step it needs: a step's rung is the keys of the window alone for a plain key or a key of the place, the menu bar for a command on it, the command palette for a key with no menu item, and the goal's rung the highest its steps need. AI help is counted apart.",
            "5. Where a task is on [the benchmark](benchmark.md), its line links to its row there, which counts its keys, what is heard and the time.",
            string.Empty,
            "## The totals",
            string.Empty,
            $"- Activities: {file.Activities.Count}. Goals: {file.Activities.Sum(activity => activity.Goals.Count)}. Tasks: {tasks.Count}: {ReachCounts(tasks)}.",
            $"- Tasks of the list of computing tasks placed: {tasks.Sum(task => task.ComputerTasks.Count)}.",
            $"- Goals of the window scripts placed: {placed.Count}.",
            $"- By way, of those goals: {WayCounts(placed, wayNames)}.",
            $"- On a workflow page, which AI help reads: {placed.Count(goal => goal.OnPage)}. That is no way of its own: AI help is switched on by the user and needs Claude Code and the network today, and every answer of it carries the caution of the bundle's SPEC AX-11.12.",
            $"- By the lowest rung of help that needs no AI: {RungCounts(placed, rungNames)}.",
            $"- With a step the walk does not match to a row of the inventory: {placed.Count(goal => goal.Unmatched.Count > 0)}. A gap of the reading, not of the person: such a goal is given no way and no rung, AI help's included, and is named with its cause under \"{UnmatchedHeading}\" below.",
            $"- On no rung at all, without such a step: {placed.Count(goal => goal.Rung.Length == 0 && goal.Unmatched.Count == 0)}.",
            string.Empty,
            "## The ways",
            string.Empty,
        };
        lines.AddRange(file.Ways.Select(way => $"- {way.Name}: {way.What}"));

        lines.Add(string.Empty);
        lines.Add("## " + UnmatchedHeading);
        lines.Add(string.Empty);
        lines.Add("Each step by its cause, the first that fits, with how many goals have it and how it leaves this list. A goal with steps of two causes is under each.");
        var whys = file.NamedSteps.GroupBy(step => Key(step.App, step.Step), StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().Why, StringComparer.Ordinal);
        foreach (var cause in UnmatchedCauses)
        {
            var under = placed.Where(goal => goal.Unmatched.Any(step => step.Cause == cause)).ToList();
            if (under.Count == 0)
            {
                continue;
            }

            lines.Add(string.Empty);
            lines.Add($"### {CauseName(cause)}: {under.Count}");
            lines.Add(string.Empty);
            lines.Add(CauseLeaves(cause));
            lines.Add(string.Empty);
            lines.AddRange(under.Select(goal => $"- {goal.Goal} ({goal.App}, \"{goal.Workflow}\"): " + string.Join("; ", goal.Unmatched.Where(step => step.Cause == cause)
                .Select(step => $"`{step.Text}`" + (whys.TryGetValue(Key(goal.App, step.Text), out var why) ? $" ({why})" : string.Empty))) + "."));
        }

        lines.Add(string.Empty);
        lines.Add("## The rungs of help, from the lowest");
        lines.Add(string.Empty);
        var rungKeys = new Dictionary<string, string>(StringComparer.Ordinal);
        var number = 0;
        foreach (var rung in file.Rungs)
        {
            var (key, where) = RungPlace(rung, inventory);
            rungKeys[rung.Id] = key;
            lines.Add($"{++number}. {rung.Name}: {where} {rung.What}");
        }

        lines.Add(string.Empty);
        lines.Add("## The moments of asking for help");
        lines.Add(string.Empty);
        lines.Add("Each moment with the rungs that answer it today, from the lowest.");
        foreach (var moment in file.Moments)
        {
            lines.Add(string.Empty);
            lines.Add("### " + moment.Question);
            lines.Add(string.Empty);
            var step = 0;
            lines.AddRange(moment.Rungs.Select(id => $"{++step}. {(rungNames.TryGetValue(id, out var rungName) ? rungName : id)}{(rungKeys.TryGetValue(id, out var key) && key.Length > 0 ? $": {key}" : string.Empty)}."));
        }

        foreach (var activity in file.Activities)
        {
            var ofActivity = activity.Goals.SelectMany(goal => goal.Tasks).ToList();
            lines.Add(string.Empty);
            lines.Add("## " + activity.Title);
            lines.Add(string.Empty);
            lines.Add($"{Counted(activity.Goals.Count, "goal", "goals")}, {Counted(ofActivity.Count, "task", "tasks")}: {ReachCounts(ofActivity)}. Goals of the window scripts: {ofActivity.Sum(task => GoalsOf(task, walked).Count)}.");
            foreach (var goal in activity.Goals)
            {
                lines.Add(string.Empty);
                lines.Add("### " + goal.Title);
                lines.Add(string.Empty);
                foreach (var task in goal.Tasks)
                {
                    lines.AddRange(TaskLines(task, byId, walked, ways, anchors, taskTitles, wayNames, rungNames));
                }
            }
        }

        return string.Join("\n", lines) + "\n";
    }

    /// <summary>
    /// A task's lines, short for speech: its title, reach and how many goals of the scripts, then a labelled line each
    /// for the ways, the lowest rung and the benchmark's rows, and its goals one link a line.
    /// </summary>
    private static IEnumerable<string> TaskLines(TaxonomyTask task, IReadOnlyDictionary<string, TaxonomyTask> byId, IReadOnlyList<CoveredScript> walked,
        IReadOnlyDictionary<string, GoalWays> ways, IReadOnlyDictionary<string, string> anchors, IReadOnlyDictionary<string, string> taskTitles,
        IReadOnlyDictionary<string, string> wayNames, IReadOnlyDictionary<string, string> rungNames)
    {
        var head = new StringBuilder($"- {task.Title}: {task.Reach}");
        var source = task.Through.Length > 0 && byId.TryGetValue(task.Through, out var other) ? other : task;
        var goals = GoalsOf(source, walked).Where(ways.ContainsKey).Select(key => ways[key]).ToList();
        var own = ReferenceEquals(source, task);
        if (!own)
        {
            head.Append($", by the goals of \"{source.Title}\"");
        }

        if (task.Spec.Length > 0)
        {
            head.Append(task.Reach == "stated" ? $", as {task.Spec} states it whole; no window script walks it yet" : $", the part {task.Spec} states; no window script walks it yet");
        }

        head.Append('.');
        if (goals.Count > 0)
        {
            head.Append($" {Counted(goals.Count, "goal", "goals")} of the scripts.");
        }

        yield return head.ToString();
        if (goals.Count > 0)
        {
            yield return $"  - Ways: {WayCounts(goals, wayNames)}.";
            yield return $"  - Lowest rung: {RungCounts(goals, rungNames)}.";
        }

        if (task.ComputerTasks.Count > 0)
        {
            yield return "  - On the benchmark: " + string.Join("; ", task.ComputerTasks.Select(id =>
                taskTitles.TryGetValue(id, out var title) ? $"[{id}, {title}](benchmark.md#{Slug($"{id}: {title}")})" : id)) + ".";
        }

        if (own && goals.Count > 0)
        {
            yield return "  - Its goals:";
            foreach (var goal in goals)
            {
                yield return "    - " + (anchors.TryGetValue(Key(goal.Workflow, goal.Goal), out var link) ? $"[{goal.Goal}]({link})" : goal.Goal);
            }
        }
    }

    /// <summary>The keys of a task's goals of the scripts, by workflow and title, in the placements' order.</summary>
    private static List<string> GoalsOf(TaxonomyTask task, IReadOnlyList<CoveredScript> walked)
    {
        var keys = new List<string>();
        foreach (var placed in task.Scripts)
        {
            var titles = placed.Goals.Count > 0 ? placed.Goals
                : walked.Where(script => script.Workflow == placed.Workflow).SelectMany(script => script.Sections.Where(section => section.Kind == SectionKind.Goal).Select(section => section.Title)).ToList();
            keys.AddRange(titles.Select(title => Key(placed.Workflow, title)));
        }

        return keys;
    }

    /// <summary>A rung's key in words, and where it is: in how many apps of the inventory, under its own name or by the same key under another.</summary>
    private static (string Key, string Where) RungPlace(TaxonomyRung rung, IReadOnlyList<InventoryApp> inventory)
    {
        var apps = inventory.Where(app => app.Commands.Count > 0).ToList();
        if (rung.Label.Length == 0)
        {
            return rung.Id == "menu"
                ? (MenuBarKey, $"{MenuBarKey}, Windows' own key, in every window.")
                : (string.Empty, "no key and no menu item, in every window.");
        }

        var first = apps.SelectMany(app => app.Commands).FirstOrDefault(row => IsRow(row, rung));
        if (first is null)
        {
            return (string.Empty, "in no app of the inventory.");
        }

        var key = first.KeyText.Length > 0 ? first.KeyText : first.Key.Length > 0 ? Reference.Keys(first.Key) : string.Empty;
        var own = apps.Count(app => app.Commands.Any(row => IsRow(row, rung)));
        var standing = first.Key.Length == 0 ? 0 : apps.Count(app => !app.Commands.Any(row => IsRow(row, rung))
            && app.Commands.Any(row => row.Key == first.Key || row.Also.Contains(first.Key, StringComparer.Ordinal)));
        var place = first.KeyOnly || first.Menu.Length == 0 ? "a key with no menu item" : $"the {first.Menu} menu";
        var where = key.Length > 0 ? $"{key}, {place}" : $"no key; {place}";
        var count = $"in {own + standing} of {apps.Count} apps" + (standing > 0 ? $", in {standing} of them by its key under the app's own name for it." : ".");
        return (key.Length > 0 ? key : $"{first.Menu} menu", $"{where}, {count}");
    }

    private static string ReachCounts(IReadOnlyList<TaxonomyTask> tasks) =>
        string.Join(", ", Reaches.Select(reach => $"{reach} {tasks.Count(task => task.Reach == reach)}"));

    private static string WayCounts(IReadOnlyList<GoalWays> goals, IReadOnlyDictionary<string, string> names) =>
        string.Join(", ", WayIds.Select(id => $"{(names.TryGetValue(id, out var name) ? name : id)} {goals.Count(goal => goal.Ways.Contains(id))}"));

    private static string RungCounts(IReadOnlyList<GoalWays> goals, IReadOnlyDictionary<string, string> names)
    {
        var parts = NoAiRungs.Select(id => (Name: names.TryGetValue(id, out var name) ? name : id, Count: goals.Count(goal => goal.Rung == id)))
            .Where(part => part.Count > 0).Select(part => $"{part.Name} {part.Count}").ToList();
        var gap = goals.Count(goal => goal.Unmatched.Count > 0);
        if (gap > 0)
        {
            parts.Add($"a step the walk does not match to a row of the inventory {gap}");
        }

        var none = goals.Count(goal => goal.Rung.Length == 0 && goal.Unmatched.Count == 0);
        if (none > 0)
        {
            parts.Add($"no rung {none}");
        }

        return parts.Count > 0 ? string.Join(", ", parts) : "none";
    }

    /// <summary>The heading of the page's section of the goals with a step the walk does not match.</summary>
    public const string UnmatchedHeading = "Goals with a step the walk does not match to a row of the inventory";

    /// <summary>A cause of <see cref="UnmatchedCauses"/> in words.</summary>
    private static string CauseName(string cause) => cause switch
    {
        "adopted" => "In a window the script adopts",
        "numbered" => "A numbered entry of a list",
        "named" => "A name the inventory leaves out on purpose or never holds",
        _ => "A command the inventory does not list yet",
    };

    /// <summary>How a step of the cause leaves the list.</summary>
    private static string CauseLeaves(string cause) => cause switch
    {
        "adopted" => "The step is in a window the script takes over with `adopt` (a hand-over, a new window, another app's form), and the script's lines do not name that window's app, so the walk asks no app's rows. It leaves when the walk can read the adopted window's app from the script.",
        "numbered" => "The inventory leaves a numbered entry of a list out on purpose (`CommandInventory.Kept`): it is the user's data, never a command of the window. It stays.",
        "named" => "Named in the file's `namedSteps`, each with why: a shell of the computer or a label that holds axKit's version, which the inventory leaves out on purpose (`CommandInventory.Kept`), or an action of the script's own list, the user's data, which it never holds. It stays.",
        _ => "The window has the command, and the inventory, written from the windows themselves, does not hold it: the windows did not offer it in the state the inventory's run saw. It leaves once the inventory is written again from a run that reaches it (`AxAutomate --inventory write`).",
    };

    private static string Counted(int count, string one, string many) => count == 1 ? $"1 {one}" : $"{count.ToString(CultureInfo.InvariantCulture)} {many}";

    // ---- the links ----

    /// <summary>
    /// Each goal's link on its workflow page, by workflow and title, from the page as written (relative to
    /// <see cref="PagePath"/>): a goal's heading under its workflow's, and for a script with no goal line its
    /// workflow's heading, each anchor as GitHub makes it (<see cref="Slug"/>, a heading met again with -1, -2 after it).
    /// </summary>
    public static IReadOnlyDictionary<string, string> Anchors(IReadOnlyList<ReferencePage> pages)
    {
        var anchors = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var page in pages.Where(page => page.Path.StartsWith(Reference.PagesFolder + "/", StringComparison.Ordinal)))
        {
            var file = "../axKit/workflows/" + page.Path[(Reference.PagesFolder.Length + 1)..];
            var used = new Dictionary<string, int>(StringComparer.Ordinal);
            var workflow = string.Empty;
            foreach (var line in page.Text.Split('\n'))
            {
                var level = line.TakeWhile(character => character == '#').Count();
                if (level == 0 || level >= line.Length || line[level] != ' ')
                {
                    continue;
                }

                var heading = line[(level + 1)..].Trim();
                var slug = Slug(heading);
                var anchor = used.TryGetValue(slug, out var seen) ? $"{slug}-{seen}" : slug;
                used[slug] = seen + 1;
                if (level == 2)
                {
                    workflow = heading;
                    anchors.TryAdd(Key(workflow, workflow), $"{file}#{anchor}");
                }
                else if (level == 3 && workflow.Length > 0)
                {
                    anchors[Key(workflow, heading)] = $"{file}#{anchor}";
                }
            }
        }

        return anchors;
    }

    /// <summary>A heading's anchor as GitHub makes it: lower case, letters, digits, hyphens and underscores kept, a space a hyphen, everything else dropped.</summary>
    public static string Slug(string heading)
    {
        var slug = new StringBuilder();
        foreach (var character in heading.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character) || character is '-' or '_')
            {
                slug.Append(character);
            }
            else if (character == ' ')
            {
                slug.Append('-');
            }
        }

        return slug.ToString();
    }

    // ---- reading ----

    private static string Key(string workflow, string goal) => workflow + "\n" + goal;

    private static bool OfParent(string id, string parent) =>
        id.StartsWith(parent + ".", StringComparison.Ordinal) && Name.IsMatch(id[(parent.Length + 1)..]);

    private static bool HasArray(JsonElement element, string name, out JsonElement array) =>
        element.TryGetProperty(name, out array) && array.ValueKind == JsonValueKind.Array;

    private static IEnumerable<JsonElement> Items(JsonElement element, string name) =>
        HasArray(element, name, out var array) ? array.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object).ToList() : [];

    private static string Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;

    private static IReadOnlyList<string> Texts(JsonElement element, string name) =>
        HasArray(element, name, out var array) ? [.. array.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString() ?? string.Empty)] : [];
}

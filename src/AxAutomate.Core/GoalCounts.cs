using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>
/// One goal's own actions (docs/axKit/workflow-graph.md WG-3.3): its workflow's label, its title, its script's path from
/// the repository's root, the count, the counted actions in words, one entry an action, and the steps passed over as
/// the example's text, in words.
/// </summary>
public sealed record CountedGoal(string Workflow, string Goal, string Script, int Actions, IReadOnlyList<string> Steps, IReadOnlyList<string> Example,
    int Keys = 0, int Announcements = 0, int Words = 0)
{
    /// <summary>The goal's folder under <c>tests/scripts</c>, its app ("axDown"; "mcp" for the scripts of axKit Tools).</summary>
    public string App => GoalCounts.AppOf(Script);
}

/// <summary>
/// A goal as the committed baseline holds it (<c>docs/axKit/goal-counts.json</c>, WG-3.4): its workflow, title, script
/// and count, and beside the count what the benchmark reads (<c>docs/axKit/benchmark.json</c>): the keys pressed, the
/// announcements heard and their words.
/// </summary>
public sealed record GoalCount(string Workflow, string Goal, string Script, int Actions, int Keys = 0, int Announcements = 0, int Words = 0);

/// <summary>
/// The count of a goal's own actions (docs/axKit/workflow-graph.md WG-3.3, SPEC.md G7), pure, and the baseline of the
/// counts, <c>docs/axKit/goal-counts.json</c> (WG-3.4): read, written in its one order, what a write keeps of it, and
/// what the check names. Every <c># Goal:</c> section of a script is counted (a script without a goal line is one
/// goal), never a <c># Check:</c> section or the setup. The rule, in WG-3.3's words: a <c>keys</c> press is one action,
/// a <c>type</c> one, a <c>do</c> or a <c>menu</c> one when its command has a key and two when it has none (the palette:
/// F1, then its name typed with Enter), <c>close</c> one (Alt+F4), <c>template</c> one; <c>start</c>, <c>launch</c>,
/// <c>adopt</c>, <c>use</c> and <c>mcp call</c> are free (an app's own key, a window coming up, Claude's call); every
/// other step only prepares or looks, and a step after <c>iffound</c> answers what may come, so none of them counts.
/// Joined into one: a typed text and the Enter right after it (a typed name with its Enter), and a run of moves inside a
/// place (the arrows, Home, End, Page Up and Page Down, with Ctrl or Shift or neither) with the Enter right after it (a
/// choice in a list). The example: a goal whose first action is a <c>type</c> and in which a command comes after the
/// typing (a <c>do</c>, a <c>menu</c>, or a chord with Ctrl, Alt or a function key) types the example's text first;
/// those first steps, the typing and the typing keys between (Enter, Tab, Space, Backspace, Delete, letters and digits),
/// are not counted. The command line writes the file and prints the page (<c>tools/AxAutomate --bounds</c>, BoundsRun);
/// tested in <c>GoalCountsTests</c>.
/// Beside the actions, for the benchmark (<c>docs/axKit/benchmark.json</c>), the same counted steps give the keys
/// pressed: a press or a chord one, a typed text one a character, a command through the palette F1, its name's
/// characters and Enter, every other counted step one; what WG-3.3 does not count (the free steps, what prepares or
/// looks, a wait, the example) presses none, and a held key's repeats are no press. The announcements are the
/// goal's <c>expect said</c> lines after the example, a sound left out (a sound is no string), and the words theirs, split
/// at white space: what axKit's own window says, a lower bound of what a screen reader says.
/// </summary>
public static class GoalCounts
{
    public const string Format = "axkit-goal-counts 1";

    /// <summary>The most actions a goal may take (G7); the ideal is one fewer.</summary>
    public const int Bound = 4;

    /// <summary>The file's sentence about itself, so that nobody writes it by hand.</summary>
    public const string About = "The count of each goal's own actions (docs/axKit/workflow-graph.md WG-3.3), the baseline the check holds the scripts to: a goal may get shorter, never longer, and one within four actions never goes over them (WG-3.4). Written by tools/graph-check.ps1, which holds a count that grew; -Write takes it in, at the maintainer's word. Beside the actions, for the benchmark (docs/axKit/benchmark.json), never held: keys, the keys pressed in the counted steps (a press or chord one, a typed text one a character, a command through the palette F1, its name and Enter); announcements, the goal's expect said lines after the example, sounds left out; words, their words, a lower bound of what a screen reader says.";

    /// <summary>The folder of the scripts counted, from the repository's root.</summary>
    public const string ScriptsFolder = "tests/scripts";

    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The most characters of a typed text a step's words quote.</summary>
    private const int Quoted = 30;

    /// <summary>The keys that move inside a place: the user's own content, a line, an item, an answer.</summary>
    private static readonly HashSet<string> MoveKeys = new(StringComparer.Ordinal) { "up", "down", "left", "right", "home", "end", "pageup", "pagedown" };

    /// <summary>The keys that type, besides the letters and the digits.</summary>
    private static readonly HashSet<string> TypingKeys = new(StringComparer.Ordinal) { "enter", "tab", "space", "backspace", "delete" };

    /// <summary>The words that cost nothing: an app's own key, a window coming up, taken or left and come back to, Claude's call.</summary>
    private static readonly HashSet<string> FreeWords = new(StringComparer.Ordinal) { "start", "launch", "adopt", "use", "away", "mcp" };

    /// <summary>One step of a goal as the count sees it: what it is, its cost, its words, for a press its chord, and the keys it presses.</summary>
    private sealed record Act(ActKind Kind, int Cost, string Words, string Chord = "", int Keys = 1);

    private enum ActKind { Type, Press, Move, Typing, Command }

    /// <summary>
    /// The goals of one script counted (<paramref name="path"/> from the repository's root, with forward slashes): its
    /// goal sections in order, the checks left out. The inventory gives a <c>do</c> and a <c>menu</c> their key.
    /// </summary>
    public static IReadOnlyList<CountedGoal> Of(string path, IReadOnlyList<string> lines, IReadOnlyList<InventoryApp> inventory)
    {
        var workflow = ScriptReader.Parse(lines, System.IO.Path.GetFileNameWithoutExtension(path), path);
        var apps = ScriptApps.ByLine(lines);
        var goals = new List<CountedGoal>();
        foreach (var goal in workflow.Goals.Where(goal => !goal.Check))
        {
            var acts = new List<Act>();
            var actLines = new List<int>();
            for (var number = goal.FirstLine; number <= goal.LastLine && number <= lines.Count; number++)
            {
                foreach (var act in Acts(lines[number - 1], apps[number - 1], inventory))
                {
                    acts.Add(act);
                    actLines.Add(number);
                }
            }

            var example = ExampleLength(acts);
            var counted = Joined(acts.Skip(example).ToList());
            var heard = Heard(lines, example == 0 ? goal.FirstLine : actLines[example - 1] + 1, goal.LastLine);
            goals.Add(new CountedGoal(workflow.Title, goal.Title, path, counted.Sum(act => act.Cost),
                [.. counted.Select(act => act.Words)], [.. acts.Take(example).Select(act => act.Words)],
                counted.Sum(act => act.Keys), heard.Count, heard.Sum(text => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length)));
        }

        return goals;
    }

    /// <summary>
    /// The strings a goal expects to be said, from line <paramref name="first"/> to <paramref name="last"/>: each
    /// <c>expect said</c> line's text without its mark (<see cref="Reference.Heard"/>), a sound left out; never a
    /// <c>try said</c>, which may not come, nor a line after <c>iffound</c>.
    /// </summary>
    private static List<string> Heard(IReadOnlyList<string> lines, int first, int last)
    {
        const string Said = "expect said ";
        var heard = new List<string>();
        for (var number = first; number <= last && number <= lines.Count; number++)
        {
            var text = lines[number - 1].Trim();
            if (!text.StartsWith(Said, StringComparison.Ordinal))
            {
                continue;
            }

            var expected = ScriptLines.Filled(text[Said.Length..].Trim(), "{temp}");
            if (!expected.StartsWith('♪'))
            {
                heard.Add(Reference.Heard(expected));
            }
        }

        return heard;
    }

    /// <summary>What a script's line comes to: no act for a step that is free, prepares or looks, one act a press of a <c>keys</c> step.</summary>
    private static IEnumerable<Act> Acts(string line, string? app, IReadOnlyList<InventoryApp> inventory)
    {
        var text = line.Trim();
        if (text.Length == 0 || text.StartsWith('#') || text.StartsWith("iffound ", StringComparison.Ordinal) || !ScriptReader.IsInput(text))
        {
            yield break;
        }

        var space = text.IndexOf(' ');
        var word = space < 0 ? text : text[..space];
        var rest = space < 0 ? string.Empty : text[(space + 1)..].Trim();
        if (FreeWords.Contains(word))
        {
            yield break;
        }

        switch (word)
        {
            case "keys" or "burst" or "quick":
                // A quick step's pace is no press.
                foreach (var press in rest.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(word == "quick" ? 1 : 0))
                {
                    yield return Press(press, app, inventory);
                }

                break;
            case "held":
                // A key held down is one press however long it repeats, and so is each key pressed while it is down;
                // the word resent, the pace and the repeats are no press.
                var heldWords = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var press in heldWords.Skip(heldWords.FirstOrDefault() == HeldPlan.ResentWord ? 3 : 2))
                {
                    yield return Press(press, app, inventory);
                }

                break;
            case "type":
                // One key a character, each \uXXXX escape one character.
                yield return new Act(ActKind.Type, 1, $"Type \"{Cut(rest)}\"", Keys: ScriptLines.Filled(rest, "{temp}").Length);
                break;
            case "do":
                CommandInventory.Resolve(inventory, app, rest, out var row);
                yield return Command(rest, row);
                break;
            case "menu":
                yield return Command(rest, CommandInventory.OfMenuText(inventory, app, rest), menu: true);
                break;
            case "close":
                yield return new Act(ActKind.Command, 1, $"Close the window ({Reference.Keys("alt+f4")})");
                break;
            default:
                yield return new Act(ActKind.Command, 1, Cut(text));
                break;
        }
    }

    /// <summary>
    /// A command chosen by name: one action when its row has a key (a chord, or a key text such as "K in the
    /// conversation"), two through the palette when it has none (F1, then its name typed with Enter). A <c>do</c> whose name the inventory does not find is taken to have its key, since
    /// the step presses one; a <c>menu</c> step whose item has no row is taken to go through the palette.
    /// </summary>
    private static Act Command(string name, ListedCommand? row, bool menu = false)
    {
        var key = row is null ? string.Empty
            : row.Key.Length > 0 ? (row.KeyText.Length > 0 ? row.KeyText : Reference.Keys(row.Key))
            : row.Also.Count > 0 ? Reference.Keys(row.Also[0])
            : row.KeyText;
        if (key.Length > 0)
        {
            return new Act(ActKind.Command, 1, $"{name} ({key})");
        }

        // Through the palette the keys are F1, the label's characters (the step's text up to its first comma, the menus
        // after it, when no row holds it) and Enter.
        var label = row?.Label ?? name.Split(',')[0].Trim();
        return row is null && !menu ? new Act(ActKind.Command, 1, name) : new Act(ActKind.Command, 2, $"{name} (F1, its name and Enter: 2)", Keys: label.Length + 2);
    }

    private static Act Press(string press, string? app, IReadOnlyList<InventoryApp> inventory)
    {
        var words = Reference.Keys(press);
        var parsed = KeyChord.Parse(press);
        var parts = press.ToLowerInvariant().Split('+');
        var key = parts[^1];
        var ctrl = parts.Contains("ctrl");
        var alt = parts.Contains("alt");
        if (!alt && MoveKeys.Contains(key))
        {
            return new Act(ActKind.Move, 1, words, press);
        }

        if (!ctrl && !alt && (TypingKeys.Contains(key) || (key.Length == 1 && char.IsLetterOrDigit(key[0]))))
        {
            return new Act(ActKind.Typing, 1, words, press);
        }

        // The command a chord runs, when one row of the app holds it: "Ctrl+F (Find)".
        if (CommandInventory.OfChord(inventory, app, press) is { } row)
        {
            words += $" ({row.Label})";
        }

        return new Act(KeyChord.IsCommandChord(press) || parsed is null ? ActKind.Command : ActKind.Press, 1, words, press);
    }

    /// <summary>
    /// How many first acts are the example's text: when the first is a <c>type</c>, the run of typing and typing keys
    /// from the start, if a command comes after it; else none.
    /// </summary>
    private static int ExampleLength(IReadOnlyList<Act> acts)
    {
        if (acts.Count == 0 || acts[0].Kind != ActKind.Type)
        {
            return 0;
        }

        var length = 0;
        while (length < acts.Count && acts[length].Kind is ActKind.Type or ActKind.Typing)
        {
            length++;
        }

        return acts.Skip(length).Any(act => act.Kind == ActKind.Command) ? length : 0;
    }

    /// <summary>The acts with a typed text and its Enter joined, and a run of moves with the Enter after it.</summary>
    private static List<Act> Joined(IReadOnlyList<Act> acts)
    {
        var joined = new List<Act>();
        for (var i = 0; i < acts.Count; i++)
        {
            var act = acts[i];
            if (act.Kind == ActKind.Move)
            {
                var words = new List<string> { act.Words };
                while (i + 1 < acts.Count && acts[i + 1].Kind == ActKind.Move)
                {
                    words.Add(acts[++i].Words);
                }

                act = new Act(ActKind.Move, 1, words.Count == 1 ? act.Words : string.Join(", ", words) + " (one move)", Keys: words.Count);
            }

            if (act.Kind is ActKind.Type or ActKind.Move && i + 1 < acts.Count && IsEnter(acts[i + 1]))
            {
                // One action, and the Enter is still a key.
                act = act with { Words = act.Words + (act.Kind == ActKind.Type ? " and Enter" : ", Enter"), Keys = act.Keys + 1 };
                i++;
            }

            joined.Add(act);
        }

        return joined;
    }

    private static bool IsEnter(Act act) => act.Kind == ActKind.Typing && string.Equals(act.Chord, "enter", StringComparison.OrdinalIgnoreCase);

    private static string Cut(string text) => text.Length <= Quoted ? text : text[..Quoted] + "...";

    /// <summary>The folder of a script's path under <see cref="ScriptsFolder"/>: its app.</summary>
    public static string AppOf(string script)
    {
        var rest = script.StartsWith(ScriptsFolder + "/", StringComparison.Ordinal) ? script[(ScriptsFolder.Length + 1)..] : script;
        var slash = rest.IndexOf('/');
        return slash < 0 ? string.Empty : rest[..slash];
    }

    /// <summary>A goal's key in the baseline: its workflow's label and its title, as the workflow record knows a goal.</summary>
    private static string Key(string workflow, string goal) => workflow + "\n" + goal;

    /// <summary>
    /// What a write without <c>-Write</c> puts in the baseline: every goal counted, but a goal whose count grew keeps the
    /// count the baseline had, and a goal the baseline lacks is left out while it is over four, so that the check goes
    /// on naming both until the maintainer takes them in (WG-3.4). A goal whose count went to 0 keeps the count it had,
    /// and a goal no script has any more stays (<see cref="Lowered"/> names both): a check put inside a goal splits it,
    /// its count goes to 0, and the baseline would otherwise keep the 0.
    /// </summary>
    public static IReadOnlyList<GoalCount> Held(IReadOnlyList<CountedGoal> counted, IReadOnlyList<GoalCount> baseline)
    {
        var before = ByKey(baseline);
        var held = new List<GoalCount>();
        foreach (var goal in counted)
        {
            if (before.TryGetValue(Key(goal.Workflow, goal.Goal), out var was))
            {
                // The actions are held; the keys, the announcements and the words are written as they are now.
                held.Add(Entry(goal) with { Actions = goal.Actions == 0 && was.Actions > 0 ? was.Actions : Math.Min(goal.Actions, was.Actions) });
            }
            else if (goal.Actions <= Bound)
            {
                held.Add(Entry(goal));
            }
        }

        var now = counted.Select(goal => Key(goal.Workflow, goal.Goal)).ToHashSet(StringComparer.Ordinal);
        held.AddRange(baseline.Where(goal => !now.Contains(Key(goal.Workflow, goal.Goal))));
        return held;
    }

    /// <summary>
    /// What a write without <c>-Write</c> holds and the check names, one line a goal: a goal whose
    /// count went to 0 from more, and a goal of the baseline no script has any more. Both are what a <c># Check:</c> or
    /// <c># Goal:</c> line put inside a goal does (it splits the goal: its actions go to the new section, or its title
    /// changes); a goal renamed or removed on purpose goes into the baseline with <c>-Write</c>, at the maintainer's word.
    /// </summary>
    public static IReadOnlyList<string> Lowered(IReadOnlyList<CountedGoal> counted, IReadOnlyList<GoalCount> baseline)
    {
        var before = ByKey(baseline);
        var lines = new List<string>();
        foreach (var goal in counted)
        {
            if (goal.Actions == 0 && before.TryGetValue(Key(goal.Workflow, goal.Goal), out var was) && was.Actions > 0)
            {
                lines.Add($"{goal.App}, {goal.Workflow}, {goal.Goal} ({goal.Script}): no action of its own now; it took {was.Actions}. A # Check: or # Goal: line inside it splits it: put the check before or after the goal.");
            }
        }

        var now = counted.Select(goal => Key(goal.Workflow, goal.Goal)).ToHashSet(StringComparer.Ordinal);
        foreach (var goal in baseline.Where(goal => !now.Contains(Key(goal.Workflow, goal.Goal))))
        {
            lines.Add($"{AppOf(goal.Script)}, {goal.Workflow}, {goal.Goal} ({goal.Script}): no script has this goal now; it took {goal.Actions}. A line put inside it may have split it or changed its title.");
        }

        return lines;
    }

    /// <summary>Every goal as counted, for the baseline written with <c>-Write</c>.</summary>
    public static IReadOnlyList<GoalCount> Taken(IReadOnlyList<CountedGoal> counted) => [.. counted.Select(Entry)];

    /// <summary>
    /// What the check names against the baseline (WG-3.4), one line a goal: a goal within four that is over four now, a
    /// goal whose count grew, and a goal the baseline lacks that is over four.
    /// </summary>
    public static IReadOnlyList<string> Grown(IReadOnlyList<CountedGoal> counted, IReadOnlyList<GoalCount> baseline)
    {
        var before = ByKey(baseline);
        var lines = new List<string>();
        foreach (var goal in counted)
        {
            var name = $"{goal.App}, {goal.Workflow}, {goal.Goal} ({goal.Script})";
            if (!before.TryGetValue(Key(goal.Workflow, goal.Goal), out var was))
            {
                if (goal.Actions > Bound)
                {
                    lines.Add($"{name}: a new goal of {goal.Actions} actions, over four.");
                }
            }
            else if (goal.Actions > Bound && was.Actions <= Bound)
            {
                lines.Add($"{name}: {goal.Actions} actions, over four; it took {was.Actions}.");
            }
            else if (goal.Actions > was.Actions)
            {
                lines.Add($"{name}: {goal.Actions} actions; it took {was.Actions}.");
            }
        }

        return lines;
    }

    private static Dictionary<string, GoalCount> ByKey(IReadOnlyList<GoalCount> baseline)
    {
        var byKey = new Dictionary<string, GoalCount>(StringComparer.Ordinal);
        foreach (var goal in baseline)
        {
            byKey.TryAdd(Key(goal.Workflow, goal.Goal), goal);
        }

        return byKey;
    }

    private static GoalCount Entry(CountedGoal goal) => new(goal.Workflow, goal.Goal, goal.Script, goal.Actions, goal.Keys, goal.Announcements, goal.Words);

    /// <summary>The baseline read; null when it is not a file of this format.</summary>
    public static IReadOnlyList<GoalCount>? Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Text(root, "format") != Format
                || !root.TryGetProperty("goals", out var goals) || goals.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return
            [
                .. goals.EnumerateArray().Select(goal => new GoalCount(Text(goal, "workflow"), Text(goal, "goal"), Text(goal, "script"),
                    Number(goal, "actions"), Number(goal, "keys"), Number(goal, "announcements"), Number(goal, "words"))),
            ];
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The baseline in its one order: by script, ordinal, and a script's goals in its order; one goal a line, two spaces
    /// of indentation, line feeds, ending with one.
    /// </summary>
    public static string Write(IReadOnlyList<GoalCount> goals)
    {
        var text = new StringBuilder();
        text.Append("{\n  \"format\": ").Append(Quote(Format)).Append(",\n");
        text.Append("  \"about\": ").Append(Quote(About)).Append(",\n");
        text.Append("  \"goals\": [");
        var ordered = goals.Select((goal, index) => (goal, index)).OrderBy(entry => entry.goal.Script, StringComparer.Ordinal).ThenBy(entry => entry.index).Select(entry => entry.goal).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var goal = ordered[i];
            text.Append(i == 0 ? "\n" : ",\n").Append("    {\"workflow\": ").Append(Quote(goal.Workflow)).Append(", \"goal\": ").Append(Quote(goal.Goal))
                .Append(", \"script\": ").Append(Quote(goal.Script)).Append(", \"actions\": ").Append(goal.Actions)
                .Append(", \"keys\": ").Append(goal.Keys).Append(", \"announcements\": ").Append(goal.Announcements).Append(", \"words\": ").Append(goal.Words).Append('}');
        }

        text.Append(ordered.Count == 0 ? "]\n}\n" : "\n  ]\n}\n");
        return text.ToString();
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;

    private static int Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : 0;

    private static string Quote(string value) => JsonSerializer.Serialize(value, Plain);
}

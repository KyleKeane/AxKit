using System.Globalization;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>
/// One window script as the lint reads it: its path as the lint names it (from the repository's root with forward
/// slashes when it is in one, as <see cref="GoalCounts"/> and <see cref="Coverage"/> name a script), its lines, and the
/// file names of every script of its folder, its own included, for the numbers.
/// </summary>
public sealed record LintScript(string Path, IReadOnlyList<string> Lines, IReadOnlyList<string> Folder);

/// <summary>One fault the lint found: the script, the line (from 1), its kind (one of <see cref="ScriptLint.Kinds"/>) and what to do.</summary>
public sealed record LintFault(string Path, int Line, string Kind, string Text)
{
    /// <summary>The fault's one line: <c>tests/scripts/axCalc/01-basics.txt, line 12: step: ...</c>.</summary>
    public string Say() => $"{Path}, line {Line}: {Kind}: {Text}";
}

/// <summary>
/// The lint of the window scripts (tools/lint-scripts.ps1, the command line's <c>--lint</c>): it reads scripts and
/// plays nothing, one fault a line with its file and line, so that a script a builder wrote is found wrong before it is
/// played or brought. Every rule is one the tests or the runner already hold, called here and never written twice:
/// a step the runner does not know or would refuse before a run (<see cref="ScriptReader.Parse"/>'s problem,
/// <see cref="ScriptLines.Known"/>, <see cref="ScriptLines.BadNumber"/>, <see cref="ScriptLines.JoinedRefusal"/>); a
/// number another script of the folder has (the bring's rule, tools/bring.ps1: <c>NN-</c>, <c>NNb-</c> its own); a goal
/// with no input step (<c>GoalTests</c>, <see cref="ScriptReader.IsInput"/>), said as a check put inside a goal when a
/// check follows it, and a goal the baseline holds that the script splits or lost (<see cref="GoalCounts.Lowered"/>);
/// a section title twice in a script (<c>GoalTests</c>); a <c>do</c> step whose command its window's app does not
/// find (<see cref="Coverage.Problems"/>, WF-2.11); a start of axChatCloud without the stand-in's <c>--claude</c>
/// (<see cref="ScriptLines.ProgramOptions"/>) in a script whose needs line is not live (<see cref="ScriptReader.IsLive"/>),
/// which would start the real Claude Code; and, in a live script or an NVDA script, a key that answers a notice with
/// less than <see cref="NoticeWaitMs"/> of <c>wait</c> after the notice was seen (docs/axKit/working-process.md
/// section 10: a notice holds its answering keys for a moment, <c>AxKit.Core/KeyHold</c>). Tested in
/// <c>ScriptLintTests</c>.
/// </summary>
public static class ScriptLint
{
    /// <summary>A step the runner does not know, or would refuse before a run.</summary>
    public const string Step = "step";

    /// <summary>A number another script of the folder has.</summary>
    public const string Number = "number";

    /// <summary>A check line inside a goal: the goal before it has no step of its own, or the baseline's goal went to 0 or was lost.</summary>
    public const string CheckInGoal = "check in a goal";

    /// <summary>A goal with no input step and no check after it: what only looks is a check.</summary>
    public const string EmptyGoal = "goal without a step";

    /// <summary>A section title the script has twice.</summary>
    public const string Title = "title";

    /// <summary>A <c>do</c> step whose command the inventory does not find once in its window's app.</summary>
    public const string Do = "do";

    /// <summary>A start of the real Claude Code in a script that is not live.</summary>
    public const string Live = "live";

    /// <summary>A key that answers a notice too soon after it was seen, in a live or NVDA script.</summary>
    public const string NoticeWait = "notice wait";

    /// <summary>Every kind, in the order the lint looks.</summary>
    public static readonly IReadOnlyList<string> Kinds = [Step, Number, CheckInGoal, EmptyGoal, Title, Do, Live, NoticeWait];

    /// <summary>The least wait, in milliseconds, between a notice seen and the key that answers it, in a live or NVDA script.</summary>
    public const int NoticeWaitMs = 1100;

    /// <summary>The folder of the scripts played only with NVDA listening.</summary>
    public const string NvdaFolder = "nvda-scripts";

    /// <summary>A window script's number as its folder has it (tools/bring.ps1's Get-ScriptNumber): 19 of 19-name.txt, 3b of 03b-name.txt.</summary>
    private static readonly Regex Numbered = new(@"^0*(\d+)([a-z]?)-[^/\\]*\.txt$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>A line of <see cref="ScriptReader"/>'s problem: <c>line 4: iffound without a try before it</c>.</summary>
    private static readonly Regex ProblemLine = new(@"^line (\d+): (.*)$", RegexOptions.CultureInvariant);

    /// <summary>The rest of a line of <see cref="Coverage.Problems"/> about a step, after its path: <c>, line 3: do Fnid: ...</c>.</summary>
    private static readonly Regex StepProblem = new(@"^, line (\d+): (.*)$", RegexOptions.CultureInvariant);

    /// <summary>The keys that only move inside a notice or a list and never answer: the hold leaves them alone.</summary>
    private static readonly HashSet<string> MoveKeys = new(StringComparer.Ordinal) { "up", "down", "left", "right", "home", "end", "pageup", "pagedown", "tab" };

    /// <summary>
    /// Every fault of the scripts, script by script in the order given, each script's faults by kind in the order of
    /// <see cref="Kinds"/> and then by line. <paramref name="inventory"/> is the command inventory (empty: the
    /// <c>do</c> rule says nothing); <paramref name="baseline"/> the goals' counts of docs/axKit/goal-counts.json
    /// (null: only the rule of the goal without a step says a split).
    /// </summary>
    public static IReadOnlyList<LintFault> Faults(IReadOnlyList<LintScript> scripts, IReadOnlyList<InventoryApp> inventory, IReadOnlyList<GoalCount>? baseline)
    {
        var faults = new List<LintFault>();
        foreach (var script in scripts)
        {
            faults.AddRange(Of(script, inventory, baseline));
        }

        return faults;
    }

    /// <summary>The faults of one script (<see cref="Faults"/>).</summary>
    public static IReadOnlyList<LintFault> Of(LintScript script, IReadOnlyList<InventoryApp> inventory, IReadOnlyList<GoalCount>? baseline)
    {
        var workflow = ScriptReader.Parse(script.Lines, FileName(script.Path, withExtension: false), script.Path);
        var faults = new List<LintFault>();
        faults.AddRange(Steps(script, workflow));
        faults.AddRange(Numbers(script));
        faults.AddRange(Goals(script, workflow, inventory, baseline));
        faults.AddRange(Titles(script, workflow));
        faults.AddRange(DoSteps(script, inventory));
        faults.AddRange(RealClaude(script, workflow));
        faults.AddRange(NoticeWaits(script, workflow));
        return [.. faults.Select((fault, index) => (fault, index))
            .OrderBy(entry => Rank(entry.fault.Kind))
            .ThenBy(entry => entry.fault.Line)
            .ThenBy(entry => entry.index)
            .Select(entry => entry.fault)];
    }

    /// <summary>
    /// A step the runner does not know or would refuse before a run: the reader's problem (an <c>iffound</c> with no
    /// <c>try said</c> before it), an operation not in <see cref="ScriptLines.Known"/>, a number that is not one
    /// (<see cref="ScriptLines.BadNumber"/>), a <c>refuse commands</c> line that joins lines
    /// (<see cref="ScriptLines.JoinedRefusal"/>).
    /// </summary>
    private static IEnumerable<LintFault> Steps(LintScript script, Workflow workflow)
    {
        if (workflow.Problem is { } problem)
        {
            var found = ProblemLine.Match(problem);
            yield return found.Success
                ? new LintFault(script.Path, int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture), Step, found.Groups[2].Value + ".")
                : new LintFault(script.Path, 1, Step, problem + ".");
        }

        foreach (var step in Flat(workflow.Steps))
        {
            if (!ScriptLines.Known.Contains(step.Do))
            {
                var word = step.Do.Length == 0 ? LineText(script, step.Line) : step.Do;
                yield return new LintFault(script.Path, step.Line, Step,
                    $"\"{word}\" is no step the runner knows: the steps are listed in tools/AxAutomate/Program.cs's header.");
            }
        }

        for (var i = 0; i < script.Lines.Count; i++)
        {
            var text = script.Lines[i].Trim();
            if (text.Length == 0 || text.StartsWith('#'))
            {
                continue;
            }

            if ((ScriptLines.BadNumber(text) ?? ScriptLines.JoinedRefusal(text)) is { } refused)
            {
                yield return new LintFault(script.Path, i + 1, Step, Sentence(refused));
            }
        }
    }

    /// <summary>The script's number when another script of its folder has it too, said once a script with the next free number of the folder.</summary>
    private static IEnumerable<LintFault> Numbers(LintScript script)
    {
        var own = FileName(script.Path, withExtension: true);
        var number = NumberOf(own);
        if (number is null)
        {
            yield break;
        }

        var others = script.Folder
            .Where(name => !string.Equals(name, own, StringComparison.OrdinalIgnoreCase) && NumberOf(name) == number)
            .Order(StringComparer.Ordinal)
            .ToList();
        if (others.Count == 0)
        {
            yield break;
        }

        var highest = script.Folder.Select(NumberOf).Where(found => found is not null)
            .Select(found => int.Parse(string.Concat(found!.TakeWhile(char.IsDigit)), CultureInfo.InvariantCulture))
            .DefaultIfEmpty(0).Max();
        yield return new LintFault(script.Path, 1, Number,
            $"its number {number} is {string.Join(" and ", others)}'s too: give one of them a free number of the folder, {highest + 1} is the next.");
    }

    /// <summary>
    /// A goal with no input step (<c>GoalTests</c>' rule): said as a check put inside a goal when a check section
    /// follows it, else as a goal that only looks. With a baseline, a goal of it that the script now counts at no action
    /// or has no more (<see cref="GoalCounts.Lowered"/>), passed over where the first rule spoke already.
    /// </summary>
    private static IEnumerable<LintFault> Goals(LintScript script, Workflow workflow, IReadOnlyList<InventoryApp> inventory, IReadOnlyList<GoalCount>? baseline)
    {
        var said = new HashSet<string>(StringComparer.Ordinal);
        var goals = workflow.Goals;
        for (var k = 0; k < goals.Count; k++)
        {
            var goal = goals[k];
            if (!goal.Named || goal.Check || SectionLines(script, goal).Any(ScriptReader.IsInput))
            {
                continue;
            }

            said.Add(goal.Title);
            if (k + 1 < goals.Count && goals[k + 1].Check)
            {
                yield return new LintFault(script.Path, goal.FirstLine, CheckInGoal,
                    $"the goal \"{goal.Title}\" has no step of its own before the check of line {goals[k + 1].FirstLine}: a # Check: line inside a goal splits it; put the check before the goal or after its last step.");
            }
            else
            {
                yield return new LintFault(script.Path, goal.FirstLine, EmptyGoal,
                    $"the goal \"{goal.Title}\" holds no input step: a section that only looks is a # Check:.");
            }
        }

        if (baseline is null)
        {
            yield break;
        }

        var mine = baseline.Where(entry => entry.Script == script.Path).ToList();
        if (mine.Count == 0)
        {
            yield break;
        }

        foreach (var lowered in GoalCounts.Lowered(GoalCounts.Of(script.Path, script.Lines, inventory), mine))
        {
            var goal = goals.FirstOrDefault(candidate => candidate.Named && lowered.Contains(", " + candidate.Title + " (", StringComparison.Ordinal));
            if (goal is not null && said.Contains(goal.Title))
            {
                continue;
            }

            yield return new LintFault(script.Path, goal?.FirstLine ?? 1, CheckInGoal, lowered);
        }
    }

    /// <summary>A section title the script has twice, in any case (<c>GoalTests</c>): the workflow record knows a goal by its workflow's label and its title.</summary>
    private static IEnumerable<LintFault> Titles(LintScript script, Workflow workflow)
    {
        var first = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var goal in workflow.Goals.Where(goal => goal.Named))
        {
            if (first.TryGetValue(goal.Title, out var line))
            {
                yield return new LintFault(script.Path, goal.FirstLine, Title,
                    $"the title \"{goal.Title}\" is line {line}'s too: the workflow record knows a goal or check by its title, so each is the script's once.");
            }
            else
            {
                first[goal.Title] = goal.FirstLine;
            }
        }
    }

    /// <summary>A <c>do</c> step its window's app does not find once (<see cref="Coverage.Problems"/>, WF-2.11); nothing without an inventory.</summary>
    private static IEnumerable<LintFault> DoSteps(LintScript script, IReadOnlyList<InventoryApp> inventory)
    {
        if (inventory.Count == 0)
        {
            yield break;
        }

        var walked = Coverage.Walk([new ReferenceScript(script.Path, script.Lines)], inventory);
        foreach (var problem in Coverage.Problems(walked, inventory))
        {
            var found = problem.StartsWith(script.Path, StringComparison.Ordinal) ? StepProblem.Match(problem[script.Path.Length..]) : Match.Empty;
            if (found.Success)
            {
                yield return new LintFault(script.Path, int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture), Do,
                    found.Groups[2].Value + " Name a command as the window lists it (docs/axKit/window-commands.json), with its menus where two share a label.");
            }
        }
    }

    /// <summary>
    /// A <c>start</c> or <c>launch</c> of axChatCloud (its verb or a former one, <see cref="Dispatch.OfVerb"/>) whose
    /// options before a bare <c>--</c> name no program for it (<see cref="ScriptLines.ProgramOptions"/>, the stand-in's
    /// <c>--claude</c>), in a script whose needs line is not live: it would start the real Claude Code on the user's
    /// account, which only a live script may (docs/axKit/automation.md; the run's guard refuses it at run time).
    /// </summary>
    private static IEnumerable<LintFault> RealClaude(LintScript script, Workflow workflow)
    {
        if (ScriptReader.IsLive(workflow.Needs))
        {
            yield break;
        }

        for (var i = 0; i < script.Lines.Count; i++)
        {
            var words = Words(script.Lines[i]);
            if (words.Count < 2 || words[0] is not ("start" or "launch") || Dispatch.OfVerb(words[1])?.Verb != Dispatch.AxChatCloud)
            {
                continue;
            }

            var options = words.Skip(2).TakeWhile(word => word != "--");
            if (!options.Any(word => ScriptLines.ProgramOptions.Contains(word, StringComparer.OrdinalIgnoreCase)))
            {
                yield return new LintFault(script.Path, i + 1, Live,
                    $"\"{script.Lines[i].Trim()}\" starts the real Claude Code, and the script's # Needs: line names no live need: give the start {ScriptLines.ProgramOptions[0]} with the stand-in (as tests/scripts/axChatCloud/37-stream-turn.txt does), or a # Needs: line that names {ScriptReader.LiveNeeds[0]}.");
            }
        }
    }

    /// <summary>
    /// In a live script or an NVDA script: the first key that answers a notice, pressed with less than
    /// <see cref="NoticeWaitMs"/> of <c>wait</c> since the notice was first seen. A notice is seen by an
    /// <c>expect state</c> that names one (<c>"notice":"</c> with a text), first where an expectation since the last
    /// act already said its words, or by an <c>expect said</c>, <c>try said</c> or <c>expect spoken</c> of a question
    /// (its text ends with a question mark). The keys that move (the arrows, Home, End, Page Up, Page Down, Tab) leave
    /// it standing; Enter, Escape or Space answer and close it; a letter or a digit without Ctrl, and typed text, answer
    /// it and leave it heard; any other input step ends it. A notice the user opened with a command of their own (the
    /// last act before it a <c>do</c> or a <c>menu</c>) holds no key (<c>AxKit.Core/KeyHold</c>, rule 3) and is passed over.
    /// </summary>
    private static IEnumerable<LintFault> NoticeWaits(LintScript script, Workflow workflow)
    {
        var nvda = script.Path.Replace('\\', '/').Contains("/" + NvdaFolder + "/", StringComparison.OrdinalIgnoreCase)
            || script.Path.Replace('\\', '/').StartsWith(NvdaFolder + "/", StringComparison.OrdinalIgnoreCase)
            || Flat(workflow.Steps).Any(step => ScriptLines.NvdaOnly.Contains(step.Do));
        if (!nvda && !ScriptReader.IsLive(workflow.Needs))
        {
            yield break;
        }

        var lines = script.Lines.Select(Played).ToList();
        var seenOn = 0;
        var waited = 0;
        var heard = false;
        var ownCommand = false;
        var lastAct = (Line: 0, Word: string.Empty);
        for (var i = 0; i < lines.Count; i++)
        {
            var text = lines[i];
            if (text.Length == 0 || text.StartsWith('#'))
            {
                continue;
            }

            if (NoticeOf(text) is { } notice)
            {
                if (seenOn == 0)
                {
                    // The notice's first sighting: an earlier expectation since the last act that said its words, else this line.
                    seenOn = i + 1;
                    for (var back = i - 1; back >= lastAct.Line && notice.Length > 0; back--)
                    {
                        if (Expected(lines[back]) is { } said && said.Contains(notice, StringComparison.OrdinalIgnoreCase))
                        {
                            seenOn = back + 1;
                        }
                    }

                    waited = WaitsBetween(lines, seenOn, i);
                    heard = false;
                    ownCommand = lastAct.Word is "do" or "menu";
                }

                continue;
            }

            var words = Words(text);
            if (words[0] == "wait")
            {
                waited += words.Count > 1 && int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ms) ? ms : 0;
                continue;
            }

            if (!ScriptReader.IsInput(text))
            {
                continue;
            }

            var presses = Presses(words);
            if (presses is not null && presses.All(IsMove))
            {
                // Moving inside the notice: it still stands, and the wait goes on counting.
                continue;
            }

            var answers = words[0] == "type" || (presses is not null && presses.Any(Answers));
            if (answers && seenOn > 0 && !heard && !ownCommand && waited < NoticeWaitMs)
            {
                yield return new LintFault(script.Path, i + 1, NoticeWait,
                    $"\"{text}\" answers the notice seen on line {seenOn} after {waited} ms of wait: in a live or NVDA script \"wait {NoticeWaitMs}\" or more stands before the first key that answers a notice that arrived by itself, which holds its keys for a moment (AxKit.Core/KeyHold).");
            }

            // Enter, Escape or Space answer the notice and close it; a letter or a typed text leaves it heard; any other step ends it.
            heard = answers;
            if (!answers || (presses is not null && presses.Any(press => press.Split('+')[^1] is "enter" or "escape" or "space")))
            {
                seenOn = 0;
            }

            if (!answers)
            {
                // The last act that may have brought a notice: a key into a notice is none.
                lastAct = (i + 1, words[0]);
            }
        }
    }

    /// <summary>A line as the notice rule reads it: trimmed, after any <c>iffound</c>.</summary>
    private static string Played(string line)
    {
        var text = line.Trim();
        while (text.StartsWith("iffound ", StringComparison.Ordinal))
        {
            text = text[8..].TrimStart();
        }

        return text;
    }

    /// <summary>The waits of the lines after line <paramref name="from"/> (from 1) up to the index <paramref name="to"/>, in milliseconds.</summary>
    private static int WaitsBetween(IReadOnlyList<string> lines, int from, int to)
    {
        var sum = 0;
        for (var k = from; k < to; k++)
        {
            var words = Words(lines[k]);
            if (words[0] == "wait" && words.Count > 1 && int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ms))
            {
                sum += ms;
            }
        }

        return sum;
    }

    /// <summary>The text an <c>expect said</c>, <c>try said</c> or <c>expect spoken</c> line expects; null for any other line.</summary>
    private static string? Expected(string text)
    {
        foreach (var prefix in new[] { "expect said ", "try said ", "expect spoken " })
        {
            if (text.StartsWith(prefix, StringComparison.Ordinal))
            {
                return text[prefix.Length..].Trim();
            }
        }

        return null;
    }

    /// <summary>
    /// The words of a notice an expectation sees, or null when it sees none: an <c>expect state</c> naming one
    /// (<c>"notice":"</c> with a text, its words to the closing quote), or a question expected said or spoken (its
    /// words, ending with a question mark).
    /// </summary>
    private static string? NoticeOf(string text)
    {
        const string Notice = "\"notice\":\"";
        if (text.StartsWith("expect state ", StringComparison.Ordinal))
        {
            var at = text.IndexOf(Notice, StringComparison.Ordinal);
            if (at < 0 || at + Notice.Length >= text.Length || text[at + Notice.Length] == '"')
            {
                return null;
            }

            var words = text[(at + Notice.Length)..];
            var close = words.IndexOf('"');
            return close < 0 ? words : words[..close];
        }

        return Expected(text) is { } said && said.EndsWith('?') ? said : null;
    }

    /// <summary>The presses of a key step (<c>keys</c>, <c>burst</c>, <c>quick</c> after its pace, <c>held</c>'s key and the presses while it is down), lower case; null for any other step.</summary>
    private static List<string>? Presses(IReadOnlyList<string> words)
    {
        var rest = words.Skip(1).Select(word => word.ToLowerInvariant()).ToList();
        return words[0] switch
        {
            "keys" or "burst" => rest,
            "quick" => [.. rest.Skip(1)],
            "held" => [.. rest.Skip(rest.FirstOrDefault() == HeldPlan.ResentWord ? 3 : 2)],
            _ => null,
        };
    }

    private static bool IsMove(string press)
    {
        var parts = press.Split('+');
        return MoveKeys.Contains(parts[^1]) && !parts.Contains("alt");
    }

    /// <summary>Whether a press answers what a notice asks: Enter, Escape or Space with or without a modifier, a letter or a digit without Ctrl.</summary>
    private static bool Answers(string press)
    {
        var parts = press.Split('+');
        var key = parts[^1];
        return key is "enter" or "escape" or "space"
            || (key.Length == 1 && char.IsLetterOrDigit(key[0]) && !parts.Contains("ctrl"));
    }

    private static int Rank(string kind)
    {
        for (var i = 0; i < Kinds.Count; i++)
        {
            if (Kinds[i] == kind)
            {
                return i;
            }
        }

        return Kinds.Count;
    }

    /// <summary>The steps in the order they stand, an <c>iffound</c>'s steps after its <c>try said</c>; notes left out.</summary>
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

    private static IEnumerable<string> SectionLines(LintScript script, Goal goal) =>
        script.Lines.Skip(goal.FirstLine - 1).Take(goal.LastLine - goal.FirstLine + 1);

    private static string LineText(LintScript script, int line) =>
        line >= 1 && line <= script.Lines.Count ? script.Lines[line - 1].Trim() : string.Empty;

    /// <summary>A line's words, split at spaces, after any <c>iffound</c>; one empty word for an empty line.</summary>
    private static List<string> Words(string line)
    {
        var text = line.Trim();
        while (text.StartsWith("iffound ", StringComparison.Ordinal))
        {
            text = text[8..].TrimStart();
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        return words.Count == 0 ? [string.Empty] : words;
    }

    private static string? NumberOf(string name)
    {
        var found = Numbered.Match(name);
        return found.Success ? found.Groups[1].Value + found.Groups[2].Value.ToLowerInvariant() : null;
    }

    private static string FileName(string path, bool withExtension)
    {
        var name = path.Replace('\\', '/');
        name = name[(name.LastIndexOf('/') + 1)..];
        return withExtension ? name : System.IO.Path.GetFileNameWithoutExtension(name);
    }

    /// <summary>A refusal of the runner as a sentence of the lint: its first letter as it is, a full stop at its end.</summary>
    private static string Sentence(string text) => text.EndsWith('.') ? text : text + ".";
}

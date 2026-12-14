using AxKit.Core;

namespace AxChatCloud.Core.Transcript;

/// <summary>How many things run in the background now (SPEC.md FR-7.10): the shells, the agents and the other kinds.</summary>
public sealed record BackgroundCount(int Shells, int Agents, int Other = 0)
{
    public static readonly BackgroundCount None = new(0, 0);

    /// <summary>The one number: what the status bar says, what the sounds follow, how many tones the recurring chords add.</summary>
    public int Total => Shells + Agents + Other;
}

/// <summary>Which sound a change of the background work gets: one for a change, however many things changed.</summary>
public enum BackgroundSound
{
    None,

    /// <summary>Something arrived: the number rose, or one thing took another's place.</summary>
    Start,

    /// <summary>Something left: the number fell.</summary>
    Finish,
}

/// <summary>
/// The rules of axChatCloud's signals for background work (SPEC.md FR-7.10, the user's decisions of 2026-11-15): the one
/// number from what the model shows, the words of the status bar, which sound a change gets, the lines spoken when the
/// user asks for them, and the answer to "What runs in the background"; when the recurring chords play is
/// <see cref="BackgroundChords"/>. Pure: the window only wires it to the model, the sounds and the settings. The texts
/// read here are the model's own (<see cref="Streaming.StreamModel.Background"/>), with Claude Code's two words for a
/// kind from <see cref="ClaudeCodeTexts"/>.
/// </summary>
public static class BackgroundWork
{
    /// <summary>
    /// The one number, from the words of what runs ("1 shell", "1 shell, 2 agents", "1 task") and the agents named:
    /// <list type="bullet">
    /// <item>shells: what the words count as shells;</item>
    /// <item>agents: the larger of the agents named and the words' own count of agents, never their sum, since both
    /// count the same agents;</item>
    /// <item>other: what the words count under any other word, each added.</item>
    /// </list>
    /// A part of the words without a number counts nothing: the stream's model writes every kind with its number.
    /// </summary>
    /// <param name="counts"><see cref="Streaming.StreamModel.Background"/>: "1 shell", "1 shell, 2 agents" or null.</param>
    /// <param name="agentsShown">The agents of <see cref="Streaming.StreamModel.BackgroundAgents"/>.</param>
    public static BackgroundCount Count(string? counts, int agentsShown)
    {
        var shells = 0;
        var lineAgents = 0;
        var other = 0;
        var text = counts.AsSpan();
        // "1 shell, 2 agents": a number, then the kind's words up to the comma. No allocation: this runs for the status bar.
        while (text.Length > 0)
        {
            var comma = text.IndexOf(',');
            var part = (comma < 0 ? text : text[..comma]).Trim();
            text = comma < 0 ? default : text[(comma + 1)..];
            var digits = 0;
            while (digits < part.Length && char.IsAsciiDigit(part[digits]))
            {
                digits++;
            }

            if (digits == 0 || !int.TryParse(part[..digits], out var number))
            {
                continue;
            }

            var kind = part[digits..];
            if (kind.Contains(ClaudeCodeTexts.CountedShell, StringComparison.Ordinal))
            {
                shells += number;
            }
            else if (kind.Contains(ClaudeCodeTexts.CountedAgent, StringComparison.Ordinal))
            {
                lineAgents += number;
            }
            else
            {
                other += number;
            }
        }

        var agents = Math.Max(agentsShown, lineAgents);
        return shells == 0 && agents == 0 && other == 0
            ? BackgroundCount.None
            : new BackgroundCount(shells, agents, other);
    }

    /// <summary>
    /// The status bar's part (FR-10.2): "1 shell in the background" for one kind, "3 in the background: 1 shell,
    /// 2 agents" for several, null for none.
    /// </summary>
    public static string? Status(BackgroundCount count)
    {
        if (count.Total == 0)
        {
            return null;
        }

        var kinds = Kinds(count);
        return kinds.Count == 1 ? kinds[0] + " in the background" : $"{count.Total} in the background: {string.Join(", ", kinds)}";
    }

    /// <summary>"1 shell", "2 agents", "1 other task": the kinds that run, in that order.</summary>
    private static List<string> Kinds(BackgroundCount count)
    {
        var kinds = new List<string>(3);
        if (count.Shells > 0)
        {
            kinds.Add(Shells(count.Shells));
        }

        if (count.Agents > 0)
        {
            kinds.Add(Agents(count.Agents));
        }

        if (count.Other > 0)
        {
            kinds.Add(Others(count.Other));
        }

        return kinds;
    }

    private static string Shells(int number) => number == 1 ? "1 shell" : $"{number} shells";

    private static string Agents(int number) => number == 1 ? "1 agent" : $"{number} agents";

    private static string Others(int number) => number == 1 ? "1 other task" : $"{number} other tasks";

    /// <summary>
    /// The sound of a change (FR-7.10; the user's rule: what arrives rises, what leaves falls): the start sound when
    /// the number rose, the finish sound when it fell, one sound however much it changed; the start sound too when the
    /// number stayed and an agent took another's place; none when nothing changed.
    /// </summary>
    public static BackgroundSound Sound(BackgroundCount before, BackgroundCount after, BackgroundAgentChanges changes) =>
        after.Total > before.Total ? BackgroundSound.Start
        : after.Total < before.Total ? BackgroundSound.Finish
        : changes.Started.Count > 0 ? BackgroundSound.Start
        : BackgroundSound.None;

    /// <summary>
    /// What is said of a change when the user turned Say background work as it starts and ends on: one short line for
    /// each agent ("general-purpose started: Checking callers", "Checking callers finished"), the agents not named by
    /// their number ("1 agent started"), then the shells and the other kinds by theirs ("1 shell started", "2 shells
    /// finished"). Empty when nothing changed. Every description and type is text from the stream: each goes through
    /// <see cref="Shown"/>, as in <see cref="Said"/>.
    /// </summary>
    public static IReadOnlyList<string> ChangeLines(BackgroundCount before, BackgroundCount after, BackgroundAgentChanges changes)
    {
        var lines = new List<string>();
        foreach (var agent in changes.Started)
        {
            lines.Add(agent.Description.Length > 0 ? $"{Shown(agent.Type)} started: {Shown(agent.Description)}" : $"{Shown(agent.Type)} started");
        }

        foreach (var agent in changes.Finished)
        {
            lines.Add($"{Shown(agent.Description.Length > 0 ? agent.Description : agent.Type)} finished");
        }

        // The agents counted and not named.
        AddChange(lines, after.Agents - before.Agents - (changes.Started.Count - changes.Finished.Count), Agents);
        AddChange(lines, after.Shells - before.Shells, Shells);
        AddChange(lines, after.Other - before.Other, Others);
        return lines;
    }

    /// <summary>How the words of a change begin, once at the head of the notification (FR-7.10; the maintainer's direction of 2026-12-14: what is said of work in the background says background).</summary>
    public const string ChangeHead = "In the background: ";

    /// <summary>The words of a change as one notification: <see cref="ChangeHead"/>, then the lines joined by full stops ("In the background: 1 shell started. 2 agents finished"); null when nothing changed.</summary>
    public static string? ChangeSaid(IReadOnlyList<string> lines) => lines.Count == 0 ? null : ChangeHead + string.Join(". ", lines);

    private static void AddChange(List<string> lines, int difference, Func<int, string> words)
    {
        if (difference > 0)
        {
            lines.Add(words(difference) + " started");
        }
        else if (difference < 0)
        {
            lines.Add(words(-difference) + " finished");
        }
    }

    /// <summary>What says that nothing runs, for "What runs in the background".</summary>
    public const string Nothing = "Nothing runs in the background";

    /// <summary>
    /// The answer to "What runs in the background" (FR-7.10, on demand): the number and its kinds as the status bar
    /// says them, then each shell by its description ("shell: Run ping in background", a shell without one not
    /// named), then each agent's type and description, then the agents counted and not named. Every description and
    /// type is text from the stream, Claude's own words for a description: each goes through <see cref="Shown"/>.
    /// </summary>
    public static string Said(BackgroundCount count, IReadOnlyList<BackgroundAgent> agents, IReadOnlyList<string> shells)
    {
        if (count.Total == 0)
        {
            return Nothing;
        }

        var parts = new List<string> { Status(count)! };
        foreach (var shell in shells.Where(shell => shell.Length > 0))
        {
            parts.Add($"{ClaudeCodeTexts.CountedShell}: {Shown(shell)}");
        }

        foreach (var agent in agents)
        {
            parts.Add(agent.Description.Length > 0 ? $"{Shown(agent.Type)}: {Shown(agent.Description)}" : Shown(agent.Type));
        }

        var unnamed = count.Agents - agents.Count;
        if (unnamed > 0 && agents.Count > 0)
        {
            parts.Add(unnamed == 1 ? "1 more agent, not named" : $"{unnamed} more agents, not named");
        }

        return string.Join(". ", parts);
    }

    /// <summary>How many characters of a description from the stream "What runs in the background" and the words of a change say at most.</summary>
    public const int DescriptionLimit = 200;

    /// <summary>
    /// A description or a type from the stream as "What runs in the background" and the words of a change say it: at most
    /// <see cref="DescriptionLimit"/> characters, an ellipsis when cut, every character that is neither seen nor heard
    /// written as its code (<see cref="DisplayText.VisibleLine"/>), as a question's lines are.
    /// </summary>
    private static string Shown(string text) =>
        text.Length > DescriptionLimit ? DisplayText.VisibleLine(text[..DescriptionLimit].TrimEnd()) + "…" : DisplayText.VisibleLine(text);
}

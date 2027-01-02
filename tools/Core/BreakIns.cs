using Core.Laws;
using Core.Read;

namespace Core;

/// <summary>
/// The break-in test: each damage of break-ins.json is planted alone in a copy of the core, and the whole core is judged
/// again, with the undamaged core as the trusted one. A copy is the texts in memory, so that no file is ever touched.
/// </summary>
public static class BreakIns
{
    /// <summary>What came of one: whether its own law refused it, and what to say.</summary>
    public sealed record Outcome(BreakIn Of, bool Refused, string Says);

    public static List<Outcome> Run(Texts texts, Graph now, Tables tables)
    {
        var whole = Court.Hold(now, now, tables).Faults.Where(fault => !fault.Waits).Select(fault => (fault.Law, fault.Id)).ToHashSet();
        return [.. tables.BreakIns.AsParallel().AsOrdered().Select(one => Try(one, texts, now, whole))];
    }

    private static Outcome Try(BreakIn one, Texts texts, Graph was, HashSet<(string, string)> whole)
    {
        var (damaged, missing) = Changed(texts, one.Damages);
        if (damaged is null)
        {
            return new Outcome(one, false, $"not planted: {missing} has no longer what it damages; mend its row of break-ins.json");
        }

        try
        {
            var found = Found(damaged, was, whole);
            var own = found.FirstOrDefault(fault => fault.Law == one.Law);
            var others = found.Select(fault => fault.Law).Distinct().Where(law => law != one.Law).ToList();
            return own is not null ? new Outcome(one, true, $"refused, by {own.Law}: {own.Id} {own.Why}")
                : new Outcome(one, false, $"got through {one.Law}{(others.Count > 0 ? $" (refused by {string.Join(", ", others)}, which is not the law it must meet)" : "")}");
        }
        catch (Exception fault) when (fault is FormatException or System.Text.Json.JsonException or FileNotFoundException)
        {
            return new Outcome(one, false, $"stopped the reading, and no law said why: {fault.Message}");
        }
    }

    /// <summary>
    /// Each walk whole, in a copy: what does not hold then, by its law, a step that no break-in leaves out among it; empty
    /// where all holds.
    /// </summary>
    public static List<(Walk Of, List<string> Faults)> Walks(Texts texts, Graph now, Tables tables)
    {
        var whole = Court.Hold(now, now, tables).Faults.Where(fault => !fault.Waits).Select(fault => (fault.Law, fault.Id)).ToHashSet();
        return [.. tables.Walks.Select(walk =>
        {
            var walked = Walked(texts, walk);
            return (walk, (List<string>)
            [
                .. Found(walked, now, whole).Select(fault => $"{fault.Law}: {fault.Id}: {fault.Why}"),
                .. walked.Of(Tables.Map) == Suite.MapOf(walked) ? [] : new[] { "map.json is not as the rows of the apps give it" },
                .. walk.Steps.Where(step => !tables.LeftOut.Contains((walk.Id, step.Id))).Select(step => $"no break-in leaves out the step {step.Id}"),
            ]);
        })];
    }

    /// <summary>The copy in which every step of a walk is done.</summary>
    public static Texts Walked(Texts texts, Walk walk)
    {
        var (walked, missing) = Changed(texts, walk.Steps.SelectMany(step => step.Changes));
        return walked ?? throw new FormatException($"the walk {walk.Id} of break-ins.json cannot be done: {missing} has no longer what it changes");
    }

    private static List<Fault> Found(Texts texts, Graph was, HashSet<(string, string)> whole)
    {
        var tables = Tables.Of(texts);
        return [.. Court.Hold(Graph.Of(texts, tables.Kinds), was, tables).Faults.Where(fault => !fault.Waits && !whole.Contains((fault.Law, fault.Id)))];
    }

    /// <summary>The copy with all the changes in it, or the file in which one cannot be made.</summary>
    private static (Texts? Changed, string Missing) Changed(Texts texts, IEnumerable<Damage> damages)
    {
        foreach (var damage in damages)
        {
            if (Planted(texts, damage) is not { } next)
            {
                return (null, damage.File);
            }

            texts = next;
        }

        return (texts, "");
    }

    /// <summary>The copy with one damage in it, or null where it cannot be planted.</summary>
    private static Texts? Planted(Texts texts, Damage damage)
    {
        if (damage.Write is not null)
        {
            return texts.With(damage.File, damage.Write);
        }

        if (damage.Written)
        {
            return texts.With(damage.File, Suite.MapOf(texts));
        }

        if (!texts.Has(damage.File))
        {
            return null;
        }

        if (damage.Remove)
        {
            return texts.With(damage.File, null);
        }

        var text = texts.Of(damage.File);
        if (damage.Append is not null)
        {
            return texts.With(damage.File, text + damage.Append);
        }

        if (damage.LineHas.Count == 0)
        {
            return Put(texts, damage, text.IndexOf(damage.Find!, StringComparison.Ordinal));
        }

        // The first line that has all the words, and the text in it. With no text to find, the whole line goes.
        var start = 0;
        foreach (var line in text.Split('\n'))
        {
            if (damage.LineHas.All(words => line.Contains(words, StringComparison.Ordinal)))
            {
                if (damage.Find is null)
                {
                    return texts.With(damage.File, text.Remove(start, Math.Min(line.Length + 1, text.Length - start)));
                }

                if (line.IndexOf(damage.Find, StringComparison.Ordinal) is >= 0 and var at)
                {
                    return Put(texts, damage, start + at);
                }
            }

            start += line.Length + 1;
        }

        return null;
    }

    private static Texts? Put(Texts texts, Damage damage, int at)
    {
        var text = texts.Of(damage.File);
        return at < 0 ? null : texts.With(damage.File, text[..at] + damage.Put + text[(at + damage.Find!.Length)..]);
    }
}

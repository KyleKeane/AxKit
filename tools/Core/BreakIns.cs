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
        var damaged = texts;
        foreach (var damage in one.Damages)
        {
            if (Planted(damaged, damage) is not { } next)
            {
                return new Outcome(one, false, $"not planted: {damage.File} has no longer what it damages; mend its row of break-ins.json");
            }

            damaged = next;
        }

        try
        {
            var tables = Tables.Of(damaged);
            var court = Court.Hold(Graph.Of(damaged, tables.Kinds), was, tables);
            var found = court.Faults.Where(fault => !fault.Waits && !whole.Contains((fault.Law, fault.Id))).ToList();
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

    /// <summary>The copy with one damage in it, or null where it cannot be planted.</summary>
    private static Texts? Planted(Texts texts, Damage damage)
    {
        if (damage.Write is not null)
        {
            return texts.With(damage.File, damage.Write);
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

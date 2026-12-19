namespace AxKit.Core;

/// <summary>
/// The steps that turn a list's lines into new ones by removing and inserting lines alone (<see cref="ListPatch.Plan"/>):
/// the indexes in the old lines to remove, highest first, then for each index of the new lines whether its line is
/// inserted there (true) or is a line that stayed (false).
/// </summary>
public sealed record ListPatchPlan(IReadOnlyList<int> Removals, IReadOnlyList<bool> Inserted);

/// <summary>
/// A list changed in place from the keys of its lines before and after (docs/axKit/SPEC.md AX-7.14; the pass with NVDA
/// of 2026-12-18, where a row another program added made NVDA read the row the user was on a second time): the lines
/// whose keys went are removed and the lines whose keys came are inserted, and every line that stayed keeps its item,
/// so that the list's own selection is never set again. The window's side is <c>AxKit.Forms/AxKitList.Patch</c>, used
/// by the item window's <c>Refill</c>. Pure, tested.
/// </summary>
public static class ListPatch
{
    /// <summary>
    /// The steps from <paramref name="before"/> to <paramref name="after"/>, the keys compared ignoring case; null when
    /// removals and inserts alone cannot do it: a key that stays would change its place against another that stays (a
    /// new order), or a key is there twice in either list.
    /// </summary>
    public static ListPatchPlan? Plan(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var beforeKeys = new HashSet<string>(comparer);
        foreach (var key in before)
        {
            if (!beforeKeys.Add(key))
            {
                return null;
            }
        }

        var afterKeys = new HashSet<string>(comparer);
        foreach (var key in after)
        {
            if (!afterKeys.Add(key))
            {
                return null;
            }
        }

        // The keys that stay, in their order before and after: the same order, or no plan.
        var stayedBefore = before.Where(afterKeys.Contains).ToList();
        var stayedAfter = after.Where(beforeKeys.Contains).ToList();
        if (!stayedBefore.SequenceEqual(stayedAfter, comparer))
        {
            return null;
        }

        var removals = new List<int>();
        for (var i = before.Count - 1; i >= 0; i--)
        {
            if (!afterKeys.Contains(before[i]))
            {
                removals.Add(i);
            }
        }

        return new ListPatchPlan(removals, [.. after.Select(key => !beforeKeys.Contains(key))]);
    }
}

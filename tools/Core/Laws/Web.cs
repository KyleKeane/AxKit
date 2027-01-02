namespace Core.Laws;

/// <summary>A bare graph: how many nodes, and its edges as two lists of numbers. What a method walks, and what a proof is checked against.</summary>
public sealed class Web
{
    private readonly int[][] _out;

    public Web(int count, int[] from, int[] to)
    {
        Count = count;
        From = from;
        To = to;
        var out_ = new List<int>?[count];
        for (var edge = 0; edge < from.Length; edge++)
        {
            (out_[from[edge]] ??= []).Add(to[edge]);
        }

        _out = [.. out_.Select(list => list?.ToArray() ?? [])];
    }

    public int Count { get; }

    public int[] From { get; }

    public int[] To { get; }

    public int[] Next(int node) => _out[node];
}

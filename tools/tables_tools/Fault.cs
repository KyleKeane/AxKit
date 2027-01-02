namespace Tables;

/// <summary>What went wrong, in fixed words: its message is printed, so it never holds a part of a key or of an answer.</summary>
public sealed class Fault(string kind) : Exception(kind)
{
    /// <summary>Whether it is of a proposal that was not the one asked about: no answer was lost by it.</summary>
    public bool OfAnother { get; init; }
}

using System.Globalization;

namespace Tables;

/// <summary>The exact texts that are signed: lines joined by LF, no LF at the end.</summary>
public static class Signed
{
    /// <summary>The text of a yes. Each opened thing is "operation table:id"; the order they are given in does not matter.</summary>
    public static string Yes(string id, string proposal, string proposalDigest, string date, IEnumerable<string> opened) =>
        Lines(["axkit core yes 1", id, proposal, proposalDigest, date, .. opened.Order(StringComparer.Ordinal)]);

    /// <summary>The text of a mark: this file has this content. <paramref name="yes"/> is the yes's id, or null for none.</summary>
    public static string Mark(string path, string digest, int number, string? yes) =>
        Lines(["axkit core mark 1", path, digest, number.ToString(CultureInfo.InvariantCulture), yes ?? "-"]);

    // A part with a line end in it could pass for two parts, and one signature would then fit two different things.
    private static string Lines(string[] parts) =>
        parts.Any(part => part.AsSpan().ContainsAny('\r', '\n'))
            ? throw new Fault("a part of the signed text has a line end")
            : string.Join('\n', parts);
}

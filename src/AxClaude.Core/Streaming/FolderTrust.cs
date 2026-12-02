namespace AxClaude.Core.Streaming;

/// <summary>
/// The trust rule of the folders Claude Code works in over its stream (docs/axClaude/stream-mode.md SM-7.1; the
/// maintainer's decision CC-D5 of 2026-12-01, docs/axChatLocal/claude-code-source.md): Claude Code's own screen asks before
/// it works in a folder it has not seen, its stream does not, so the window asks; a "yes, I trust this folder" is
/// remembered for that folder, and the window asks again only for a folder not yet trusted, or one whose trust the user
/// forgot. The list is a list of folders' full paths, kept in the window's sealed settings (axClaude's <c>AppSettings.TrustedFolders</c>,
/// under the seal of AX-5.6, so that a folder written in by another program is not trusted). Pure, over a list handed
/// in and given back, so that the step M1 of claude-code-source.md moves it into AxKit.ClaudeCode unchanged; tested in
/// <c>FolderTrustTests</c>.
/// </summary>
public static class FolderTrust
{
    /// <summary>Whether the folder is on the list: one folder whatever its case and a separator at its end.</summary>
    public static bool IsTrusted(IReadOnlyList<string>? trusted, string folder) =>
        trusted is not null && trusted.Any(one => Same(one, folder));

    /// <summary>The list with the folder trusted, first, once; the others as they were.</summary>
    public static List<string> Trusted(IReadOnlyList<string>? trusted, string folder) =>
        [folder, .. (trusted ?? []).Where(one => !Same(one, folder))];

    /// <summary>The list without the folder.</summary>
    public static List<string> Forgotten(IReadOnlyList<string>? trusted, string folder) =>
        [.. (trusted ?? []).Where(one => !Same(one, folder))];

    /// <summary>A list read from a file put in order: full paths alone, each once; anything else is no folder trusted.</summary>
    public static List<string> Sound(IReadOnlyList<string>? trusted)
    {
        var sound = new List<string>();
        foreach (var one in trusted ?? [])
        {
            if (!string.IsNullOrWhiteSpace(one) && Path.IsPathFullyQualified(one) && !IsTrusted(sound, one))
            {
                sound.Add(one);
            }
        }

        return sound;
    }

    private static bool Same(string? one, string? other) =>
        string.Equals(one?.TrimEnd('\\', '/'), other?.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
}

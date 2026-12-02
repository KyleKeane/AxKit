namespace AxChatLocal.Core;

/// <summary>
/// The model after Go (SPEC.md CH-2.2): one listed is taken as it is; several are offered, starting on the dialect's
/// default or the first; none listed, the dialect's default, or none (a server of one model needs no name). Pure.
/// </summary>
public static class ModelChoice
{
    /// <summary>The model taken at once (null when several are offered), the models to offer (empty when none), and the one the offer starts on.</summary>
    public static (string? Taken, IReadOnlyList<string> Offered, int Start) Of(IReadOnlyList<string> listed, string dialectDefault)
    {
        if (listed.Count == 1)
        {
            return (listed[0], [], 0);
        }

        if (listed.Count == 0)
        {
            return (dialectDefault, [], 0);
        }

        var start = Math.Max(0, listed.ToList().FindIndex(model => string.Equals(model, dialectDefault, StringComparison.OrdinalIgnoreCase)));
        return (null, listed, start);
    }

    /// <summary>
    /// A model's id as said and shown: llama.cpp names a model by its file's path
    /// (<c>C:\models\qwen2.5-0.5b-instruct-q4_k_m.gguf</c>, the recording <c>models.http</c>), which is said by the
    /// file's name without <c>.gguf</c>; any other id as it is; "none" for none.
    /// </summary>
    public static string Shown(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return "none";
        }

        var name = id.Contains('\\') || id.Contains('/') ? id[(id.LastIndexOfAny(['\\', '/']) + 1)..] : id;
        if (name.EndsWith(".gguf", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^5];
        }

        return name.Length > 0 ? name : id;
    }
}

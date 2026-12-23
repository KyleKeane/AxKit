namespace AxChatLocal.Core;

/// <summary>
/// The model after Go (SPEC.md CH-2.2): one listed is taken as it is; several are offered, starting on the dialect's
/// default or the first; none listed, the dialect's default, or none (a server of one model needs no name). Pure.
/// </summary>
public static class ModelChoice
{
    /// <summary>What <see cref="Shown"/> says for no model.</summary>
    public const string NoModel = "none";

    /// <summary>The name of the list of models in the field's place (CH-2.2, CH-2.5): after a connection, and Session, Choose the model.</summary>
    public const string ListName = "Choose the model";

    /// <summary>Said while the server's model list is asked for (CH-2.5, CH-10.3): Session, Choose the model and Session, Models.</summary>
    public const string AskingWords = "Asking the server for its models";

    /// <summary>Who the caution names when no model is named (CH-6.1).</summary>
    public const string ServersModel = "the server's model";

    /// <summary>Who the caution names (CH-6.1): the model as said, or <see cref="ServersModel"/> when none is named.</summary>
    public static string CautionWho(string? id)
    {
        var shown = Shown(id);
        return shown == NoModel ? ServersModel : shown;
    }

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
    /// file's name without <c>.gguf</c>; any other id as it is; <see cref="NoModel"/> for none.
    /// </summary>
    public static string Shown(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NoModel;
        }

        var name = id.Contains('\\') || id.Contains('/') ? id[(id.LastIndexOfAny(['\\', '/']) + 1)..] : id;
        if (name.EndsWith(".gguf", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^5];
        }

        return name.Length > 0 ? name : id;
    }
}

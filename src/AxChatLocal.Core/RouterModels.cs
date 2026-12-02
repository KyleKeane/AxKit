using System.Text;
using System.Text.Json;

namespace AxChatLocal.Core;

/// <summary>Where a model of the router stands (the <c>status.value</c> of <c>GET /models</c>), with <see cref="Failed"/> for one whose last load ended with an error.</summary>
public enum ModelState
{
    Unloaded,
    Loading,
    Loaded,
    Sleeping,
    Failed,
    Other,
}

/// <summary>A model of the router: its name (the request's <c>model</c>) and where it stands.</summary>
public sealed record RouterModel(string Id, ModelState State);

/// <summary>
/// The model management of llama.cpp's router (SPEC.md CH-10.3; docs/axChatLocal/local-system.md section 4), the one place
/// of axChatLocal that knows its words (root rule 12): <c>GET /models</c>, each model's <c>id</c> and
/// <c>status.value</c> (<c>unloaded</c>, <c>loading</c>, <c>loaded</c>, <c>sleeping</c>; a failed load is
/// <c>unloaded</c> with <c>failed: true</c>); <c>POST /models/load</c> and <c>POST /models/unload</c> with
/// <c>{"model": ...}</c>, answering <c>{"success": true}</c> and loading on their own afterwards. Every rule is read off
/// the recordings of b12810 (tests/fixtures/chat/llama-router, their README). axKit never calls <c>POST /models</c>,
/// which downloads, or <c>DELETE /models</c> (local-system.md 9.1): only the three paths here are ever asked, each
/// with its one method (<see cref="RouterRun"/>, <c>RouterTests</c> reading the sources). Pure.
/// </summary>
public static class RouterModels
{
    /// <summary>The list of the router's models: read with GET only.</summary>
    public const string ListPath = "/models";

    public const string LoadPath = "/models/load";

    public const string UnloadPath = "/models/unload";

    /// <summary>The router's models in its order; null when the text is no model list.</summary>
    public static IReadOnlyList<RouterModel>? Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var models = new List<RouterModel>();
            foreach (var model in data.EnumerateArray())
            {
                if (model.ValueKind != JsonValueKind.Object || !model.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String || id.GetString() is not { Length: > 0 } name)
                {
                    continue;
                }

                models.Add(new RouterModel(name, StateOf(model)));
            }

            return models;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The body of a load or an unload.</summary>
    public static string Body(string model)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteString("model", model);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>Whether an answer to a load or an unload is the router's <c>{"success": true}</c>.</summary>
    public static bool Succeeded(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>The state of one model in a list, or null when the list does not hold it.</summary>
    public static ModelState? StateIn(IReadOnlyList<RouterModel> models, string id) =>
        models.FirstOrDefault(model => model.Id == id)?.State;

    /// <summary>A state as said: "loaded", "not loaded", "loading", "idle", "failed to load".</summary>
    public static string Words(ModelState state) => state switch
    {
        ModelState.Loaded => "loaded",
        ModelState.Loading => "loading",
        ModelState.Sleeping => "idle",
        ModelState.Failed => "failed to load",
        ModelState.Unloaded => "not loaded",
        _ => "state unknown",
    };

    /// <summary>A model as a row of Session, Models: its name as said (<see cref="ModelChoice.Shown"/>) and its state.</summary>
    public static string Row(RouterModel model) => $"{ModelChoice.Shown(model.Id)}, {Words(model.State)}";

    /// <summary>Whether a model takes Unload (one loaded, loading or idle) rather than Load.</summary>
    public static bool Unloads(ModelState state) => state is ModelState.Loaded or ModelState.Loading or ModelState.Sleeping;

    private static ModelState StateOf(JsonElement model)
    {
        if (!model.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.Object)
        {
            return ModelState.Other;
        }

        // A failed load leaves the model unloaded with "failed": true (models-failed.http); a model loading or loaded
        // again since is where it stands now.
        var failed = status.TryGetProperty("failed", out var mark) && mark.ValueKind == JsonValueKind.True;
        var value = status.TryGetProperty("value", out var given) && given.ValueKind == JsonValueKind.String ? given.GetString() : null;
        return value switch
        {
            "unloaded" => failed ? ModelState.Failed : ModelState.Unloaded,
            "loading" => ModelState.Loading,
            "loaded" => ModelState.Loaded,
            "sleeping" => ModelState.Sleeping,
            _ => ModelState.Other,
        };
    }
}

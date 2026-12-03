using System.Text;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>What the router's model list gave: the models, or the failure's words; the HTTP status for the log (0 when no answer came).</summary>
public sealed record RouterAnswer(IReadOnlyList<RouterModel>? Models, string? Failure, int Status);

/// <summary>
/// The requests of model management to llama.cpp's router (SPEC.md CH-10.3), through the HTTP client handed in, as
/// <see cref="ChatRun"/>'s: the model list, a load, an unload, the wait for a load or an unload to be done, and the
/// health of a server axChatLocal started. Each request is one of <see cref="RouterModels"/>' three paths with its one
/// method, or <c>GET /health</c>; nothing here can ask anything else (<c>RouterTests</c>), so <c>POST /models</c>,
/// which downloads, and <c>DELETE /models</c> are never sent. Every failure is an answer, never an exception. Nothing
/// here logs.
/// </summary>
public static class RouterRun
{
    /// <summary>How long one request may take.</summary>
    public const int RequestSeconds = 10;

    /// <summary>The path a server's health is asked at: answered without the key, 200 once it listens (health.http).</summary>
    public const string HealthPath = "/health";

    /// <summary>The router's models, within <see cref="RequestSeconds"/>; a server without model management (404) says so.</summary>
    public static async Task<RouterAnswer> ListAsync(HttpClient http, Uri address, string? key, CancellationToken stop)
    {
        var (status, body, failure) = await SendAsync(http, address, HttpMethod.Get, RouterModels.ListPath, key, null, stop).ConfigureAwait(false);
        if (failure is not null)
        {
            return new RouterAnswer(null, failure, status);
        }

        return RouterModels.Read(body) is { } models
            ? new RouterAnswer(models, null, status)
            : new RouterAnswer(null, ChatErrors.NoRouter, status);
    }

    /// <summary>A load (<paramref name="load"/>) or an unload of <paramref name="model"/>: null when the router took it, else the failure's words, the server's own where it gave some ("model is already running").</summary>
    public static async Task<(string? Failure, int Status)> ActAsync(HttpClient http, Uri address, string? key, string model, bool load, CancellationToken stop)
    {
        var path = load ? RouterModels.LoadPath : RouterModels.UnloadPath;
        var (status, body, failure) = await SendAsync(http, address, HttpMethod.Post, path, key, RouterModels.Body(model), stop).ConfigureAwait(false);
        if (failure is not null)
        {
            return (failure, status);
        }

        return (RouterModels.Succeeded(body) ? null : OpenAiChat.ErrorWords(body) ?? ChatErrors.Unreadable, status);
    }

    /// <summary>
    /// After a load or an unload the router took: the model list asked every <paramref name="pause"/> until the model is
    /// loaded or failed (a load) or no longer loaded (an unload), for <paramref name="limit"/> at most; the state it
    /// came to, or null when the time ran out, the list failed or the model is gone from it.
    /// </summary>
    public static async Task<ModelState?> WaitAsync(HttpClient http, Uri address, string? key, string model, bool load, TimeSpan pause, TimeSpan limit, CancellationToken stop)
    {
        var until = DateTime.UtcNow + limit;
        while (!stop.IsCancellationRequested)
        {
            var answer = await ListAsync(http, address, key, stop).ConfigureAwait(false);
            if (answer.Models is null || RouterModels.StateIn(answer.Models, model) is not { } state)
            {
                return null;
            }

            var done = load ? state is ModelState.Loaded or ModelState.Failed : !RouterModels.Unloads(state);
            if (done)
            {
                return state;
            }

            if (DateTime.UtcNow >= until)
            {
                return null;
            }

            try
            {
                await Task.Delay(pause, stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Whether the server at <paramref name="address"/> answers its health with 200; false for any other answer and for none.</summary>
    public static async Task<bool> HealthyAsync(HttpClient http, Uri address, CancellationToken stop)
    {
        var (status, _, failure) = await SendAsync(http, address, HttpMethod.Get, HealthPath, null, null, stop).ConfigureAwait(false);
        return failure is null && status == 200;
    }

    /// <summary>The one request of this class: a path of the router's or the health, its method, within <see cref="RequestSeconds"/>; the status, the body and the failure's words.</summary>
    private static async Task<(int Status, string Body, string? Failure)> SendAsync(HttpClient http, Uri address, HttpMethod method, string path, string? key, string? body, CancellationToken stop)
    {
        // A run through axKit Tools the user was not asked about reaches no network (ToolDoor): its words are the failure.
        if (ToolDoor.Check(Door.Network) is { } refused)
        {
            return (0, string.Empty, refused);
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(RequestSeconds));
        using var request = ChatRun.Request(method, AddressRule.Join(address, path), key);
        if (body is not null)
        {
            request.Content = new StringContent(body, new UTF8Encoding(false), "application/json");
        }

        try
        {
            // Outside call, network, Chat servers: the model management of llama.cpp's router at the connection's address (its model list, a load, an unload, Session, Models) or the health of the server axChatLocal started, on the user's command (CH-10).
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            var text = await ChatRun.ReadLimited(response, limit.Token).ConfigureAwait(false);
            var status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                return (status, text, null);
            }

            var words = OpenAiChat.ErrorWords(text);
            // A 404 of the list is a server without model management; of a load or an unload, a name the router does
            // not have (load-unknown.http).
            return (status, text, status != 404 || path == HealthPath ? ChatErrors.ForStatus(status, words, ChatRun.WaitSeconds(response))
                : method == HttpMethod.Get ? ChatErrors.NoRouter
                : ChatErrors.NoSuchModel);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            return (0, string.Empty, ChatErrors.NoAnswerIn(RequestSeconds));
        }
        catch (OperationCanceledException)
        {
            return (0, string.Empty, ChatErrors.Cancelled);
        }
        catch (HttpRequestException ex)
        {
            return (0, string.Empty, ChatRun.Unreachable(address, ex));
        }
        catch (IOException)
        {
            return (0, string.Empty, ChatErrors.AnswerBrokeOff);
        }
    }
}

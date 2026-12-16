using System.Text.RegularExpressions;
using AxChatLocal.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// The model management of llama.cpp's router (<see cref="RouterModels"/>, <see cref="RouterRun"/>; SPEC.md CH-10.3),
/// from the recordings of b12810 (tests/fixtures/chat/llama-router): the model list and its states, a load, an
/// unload, a load that fails, the wait; and the class check that axKit never asks the router for <c>POST /models</c>
/// (a download) or <c>DELETE /models</c> (local-system.md section 4 and 9.1).
/// </summary>
[Trait("Holds", "local-first")]
[Trait("Holds", "access-layer")]
public sealed class RouterTests
{
    private static readonly Uri Router = new("http://127.0.0.1:50123");

    private static IReadOnlyList<RouterModel> Models(string recording) => RouterModels.Read(Recording.Read(recording, "llama-router").BodyText)!;

    [Fact]
    public void The_list_names_the_files_of_the_folder_and_the_presets_sections()
    {
        Assert.Equal(
            [new RouterModel("broken", ModelState.Unloaded), new RouterModel("qwen-copy", ModelState.Unloaded), new RouterModel("qwen2.5-0.5b-instruct-q4_k_m", ModelState.Unloaded)],
            Models("models"));
    }

    [Theory]
    [InlineData("models-loading", ModelState.Loading)]
    [InlineData("models-loaded", ModelState.Loaded)]
    [InlineData("models-unloaded", ModelState.Unloaded)]
    [InlineData("models-startup", ModelState.Loaded)]
    public void The_state_of_a_model_is_read_from_its_status(string recording, ModelState state) =>
        Assert.Equal(state, RouterModels.StateIn(Models(recording), "qwen2.5-0.5b-instruct-q4_k_m"));

    [Fact]
    public void A_load_that_failed_leaves_the_model_failed_and_the_router_unloads_the_other()
    {
        var models = Models("models-failed");

        Assert.Equal(ModelState.Failed, RouterModels.StateIn(models, "broken"));
        // --models-max 1: the router unloaded the model loaded before to load this one.
        Assert.Equal(ModelState.Unloaded, RouterModels.StateIn(models, "qwen2.5-0.5b-instruct-q4_k_m"));
    }

    [Fact]
    public void A_section_of_the_preset_named_as_a_file_is_that_model_listed_once()
    {
        var models = Models("models-startup");

        Assert.Equal("qwen2.5-0.5b-instruct-q4_k_m", Assert.Single(models).Id);
    }

    [Fact]
    public void The_chat_lists_of_the_router_are_the_same_models()
    {
        Assert.Equal(["broken", "qwen-copy", "qwen2.5-0.5b-instruct-q4_k_m"], OpenAiChat.Models(Recording.Read("v1-models", "llama-router").BodyText));
    }

    [Fact]
    public void A_list_of_another_shape_gives_what_it_holds()
    {
        var models = RouterModels.Read("{\"data\":[{\"id\":\"a\",\"status\":{\"value\":\"downloading\"}},{\"id\":3},\"x\",{\"id\":\"b\"}]}");

        Assert.Equal([new RouterModel("a", ModelState.Other), new RouterModel("b", ModelState.Other)], models);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("{\"data\":{}}")]
    public void A_text_that_is_no_list_gives_none(string text) =>
        Assert.Null(RouterModels.Read(text));

    [Fact]
    public void A_row_says_the_model_and_its_state()
    {
        Assert.Equal("qwen2.5-0.5b-instruct-q4_k_m, not loaded", RouterModels.Row(new RouterModel("qwen2.5-0.5b-instruct-q4_k_m", ModelState.Unloaded)));
        Assert.Equal("broken, failed to load", RouterModels.Row(new RouterModel("broken", ModelState.Failed)));
        Assert.True(RouterModels.Unloads(ModelState.Loaded));
        Assert.False(RouterModels.Unloads(ModelState.Failed));
    }

    [Fact]
    public async Task The_list_is_asked_with_GET_and_the_key()
    {
        var (client, handler) = PlayingHandler.Router("models");

        var answer = await RouterRun.ListAsync(client, Router, "fixture-key-not-secret", CancellationToken.None);

        Assert.Null(answer.Failure);
        Assert.Equal(3, answer.Models!.Count);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("http://127.0.0.1:50123/models", request.Uri.AbsoluteUri);
        Assert.Equal("Bearer fixture-key-not-secret", request.Authorization);
    }

    [Fact]
    public async Task The_list_without_the_key_says_so()
    {
        var (client, _) = PlayingHandler.Router("models-no-key");

        var answer = await RouterRun.ListAsync(client, Router, null, CancellationToken.None);

        Assert.Equal("The key was not accepted. The server said: Invalid API Key", answer.Failure);
    }

    [Fact]
    public async Task A_server_without_model_management_says_so()
    {
        // The server of one model answers /models with its 404 (not-found.http is the same answer of b12810).
        var handler = new PlayingHandler((_, _) => Task.FromResult(Recording.Read("not-found").Answer()));

        var answer = await RouterRun.ListAsync(new HttpClient(handler), Router, null, CancellationToken.None);

        Assert.Equal(ChatErrors.NoRouter, answer.Failure);
    }

    [Fact]
    public async Task A_load_posts_the_models_name_and_the_router_takes_it()
    {
        var (client, handler) = PlayingHandler.Router("load");

        var (failure, status) = await RouterRun.ActAsync(client, Router, "k", "qwen2.5-0.5b-instruct-q4_k_m", load: true, CancellationToken.None);

        Assert.Null(failure);
        Assert.Equal(200, status);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("http://127.0.0.1:50123/models/load", request.Uri.AbsoluteUri);
        Assert.Equal("{\"model\":\"qwen2.5-0.5b-instruct-q4_k_m\"}", request.Body);
    }

    [Theory]
    [InlineData("load-again", true, "model is already running")]
    [InlineData("unload-not-loaded", false, "model is not running")]
    [InlineData("load-unknown", true, "The server has no model of that name")]
    public async Task A_load_or_unload_the_router_refuses_says_its_words(string recording, bool load, string words)
    {
        var (client, handler) = PlayingHandler.Router(recording);

        var (failure, _) = await RouterRun.ActAsync(client, Router, "k", "qwen2.5-0.5b-instruct-q4_k_m", load, CancellationToken.None);

        Assert.Contains(words, failure);
        Assert.EndsWith(load ? "/models/load" : "/models/unload", handler.Requests[0].Uri.AbsolutePath);
    }

    [Fact]
    public async Task The_wait_for_a_load_follows_the_list_until_the_model_is_loaded()
    {
        var (client, handler) = PlayingHandler.Router("models-loading", "models-loading", "models-loaded");

        var state = await RouterRun.WaitAsync(client, Router, "k", "qwen2.5-0.5b-instruct-q4_k_m", load: true, TimeSpan.Zero, TimeSpan.FromSeconds(30), CancellationToken.None);

        Assert.Equal(ModelState.Loaded, state);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task The_wait_for_a_load_that_fails_ends_failed()
    {
        var (client, _) = PlayingHandler.Router("models-failed");

        Assert.Equal(ModelState.Failed, await RouterRun.WaitAsync(client, Router, "k", "broken", load: true, TimeSpan.Zero, TimeSpan.FromSeconds(30), CancellationToken.None));
    }

    [Fact]
    public async Task The_wait_for_an_unload_ends_once_the_model_is_no_longer_loaded()
    {
        var (client, _) = PlayingHandler.Router("models-loaded", "models-unloaded");

        Assert.Equal(ModelState.Unloaded, await RouterRun.WaitAsync(client, Router, "k", "qwen2.5-0.5b-instruct-q4_k_m", load: false, TimeSpan.Zero, TimeSpan.FromSeconds(30), CancellationToken.None));
    }

    [Fact]
    public async Task The_wait_ends_when_its_time_is_out_or_the_model_is_gone()
    {
        var (client, _) = PlayingHandler.Router("models-loading");

        Assert.Null(await RouterRun.WaitAsync(client, Router, "k", "qwen2.5-0.5b-instruct-q4_k_m", load: true, TimeSpan.Zero, TimeSpan.Zero, CancellationToken.None));
        Assert.Null(await RouterRun.WaitAsync(client, Router, "k", "no-such-model", load: true, TimeSpan.Zero, TimeSpan.FromSeconds(30), CancellationToken.None));
    }

    [Fact]
    public async Task The_health_is_asked_without_the_key()
    {
        var (client, handler) = PlayingHandler.Router("health");

        Assert.True(await RouterRun.HealthyAsync(client, Router, CancellationToken.None));
        Assert.Equal("http://127.0.0.1:50123/health", handler.Requests[0].Uri.AbsoluteUri);
        Assert.Null(handler.Requests[0].Authorization);
    }

    [Fact]
    public async Task A_reply_through_the_router_names_the_model_in_the_request_and_reads_as_any_reply()
    {
        var conversation = new Conversation { Model = "qwen2.5-0.5b-instruct-q4_k_m" };
        conversation.AddMessage("Name one colour of the rainbow in one short sentence.");
        var (client, handler) = PlayingHandler.Router("reply");
        var events = new List<ChatEvent>();

        await ChatRun.ReplyAsync(client, Router, "k", OpenAiChat.RequestBody(conversation), events.Add, CancellationToken.None);

        Assert.Contains("\"model\":\"qwen2.5-0.5b-instruct-q4_k_m\"", handler.Requests[0].Body);
        Assert.Equal("The color of the rainbow is red.", string.Concat(events.Where(one => one.Kind == ChatEventKind.Text).Select(one => one.Text)));
        Assert.Equal(FinishReason.Ended, events[^1].Why);
    }

    [Fact]
    public async Task Every_request_of_model_management_is_one_of_the_four_and_none_downloads_or_removes()
    {
        // The class (local-system.md 9.1): every request this class can make, gathered from all its calls.
        var (client, handler) = PlayingHandler.Router("models", "load", "unload", "models-loaded", "models-unloaded", "health");
        await RouterRun.ListAsync(client, Router, "k", CancellationToken.None);
        await RouterRun.ActAsync(client, Router, "k", "m", load: true, CancellationToken.None);
        await RouterRun.ActAsync(client, Router, "k", "m", load: false, CancellationToken.None);
        await RouterRun.WaitAsync(client, Router, "k", "qwen2.5-0.5b-instruct-q4_k_m", load: false, TimeSpan.Zero, TimeSpan.FromSeconds(5), CancellationToken.None);
        await RouterRun.HealthyAsync(client, Router, CancellationToken.None);

        var asked = handler.Requests.Select(request => $"{request.Method} {request.Uri.AbsolutePath}").ToHashSet();

        Assert.Subset(new HashSet<string> { "GET /models", "POST /models/load", "POST /models/unload", "GET /health" }, asked);
    }

    [Fact]
    public void No_code_of_axKit_asks_for_POST_models_or_DELETE_models()
    {
        // The class check over the sources (local-system.md section 4, 9.1): no DELETE anywhere; every literal path of
        // the router's is one of RouterModels' three or the chat API's /v1/models, written in RouterModels or
        // OpenAiChat alone; and the list's path is sent with GET alone.
        var root = SourceTexts.RepositoryRoot();
        var sources = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .ToList();
        var problems = sources.SelectMany(file => PathProblems(Path.GetRelativePath(root, file), File.ReadAllLines(file))).ToList();

        Assert.Empty(problems);
    }

    [Fact]
    public void A_router_path_joined_from_pieces_or_written_without_its_slash_is_caught()
    {
        // A path can be joined from pieces or written without its first slash: every literal is looked at, not only
        // those that start with a slash.
        string[] planted =
        [
            "var load = \"models\" + \"/load\";",
            "var path = $\"{address}models/load\";",
            "var words = \"Asking the server for its models\";",
            "start.ArgumentList.Add(\"--models-dir\");",
            "told.TryGetProperty(\"models\", out var list);",
        ];

        var problems = PathProblems("src/AxChatLocal/ChatForm.cs", planted);

        Assert.Equal(["src/AxChatLocal/ChatForm.cs:1: the path models", "src/AxChatLocal/ChatForm.cs:2: the path {address}models/load"], problems);
        Assert.Single(PathProblems("src/AxChatLocal.Core/RouterModels.cs", ["var x = \"models/load\";"]));
        Assert.Empty(PathProblems("src/AxChatLocal.Core/RouterModels.cs", ["var x = \"/models/load\";"]));
    }

    /// <summary>The problems of one source: a DELETE; a literal that is or holds a path piece named models (any literal, since a path can be joined from pieces) other than the four allowed, or outside RouterModels and OpenAiChat; the list's path without GET.</summary>
    private static IEnumerable<string> PathProblems(string name, IReadOnlyList<string> lines)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var code = line.TrimStart().StartsWith("//", StringComparison.Ordinal) ? string.Empty : line;
            if (code.Contains("HttpMethod.Delete", StringComparison.Ordinal) || code.Contains("\"DELETE\"", StringComparison.Ordinal))
            {
                yield return $"{name}:{i + 1}: a DELETE request";
            }

            // "--models-dir" and the words "the models" hold no path piece.
            foreach (Match literal in Regex.Matches(code, "\"([^\"]*)\""))
            {
                var path = literal.Groups[1].Value;
                // A member of a JSON reply read by its name (axChatCloud's stream has a "models" member) is no path.
                if (!Regex.IsMatch(path, "(^|/|})models(/|\\?|$)") || code[..literal.Index].EndsWith("Property(", StringComparison.Ordinal))
                {
                    continue;
                }

                var allowed = path is "/models" or "/models/load" or "/models/unload" or "/v1/models";
                var home = Path.GetFileName(name) is "RouterModels.cs" or "OpenAiChat.cs";
                if (!allowed || !home)
                {
                    yield return $"{name}:{i + 1}: the path {path}";
                }
            }

            if (code.Contains("RouterModels.ListPath", StringComparison.Ordinal) && !code.Contains("HttpMethod.Get", StringComparison.Ordinal))
            {
                yield return $"{name}:{i + 1}: the list's path without GET";
            }
        }
    }
}

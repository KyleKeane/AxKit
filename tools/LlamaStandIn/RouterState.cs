// The router of llama.cpp's server as the window scripts' stand-ins play it (docs/axChatLocal/SPEC.md CH-9.2, CH-10.3):
// which recording of tests/fixtures/chat/llama-router (their README) answers a request, with the little state a load
// and an unload change. One instance per stand-in server: tools/AxAutomate's chat stand-in uses it for an address that
// starts with /router, and the stand-in of llama-server (Program.cs here) for every request. The recordings know three
// models, "broken", "qwen-copy" and "qwen2.5-0.5b-instruct-q4_k_m"; a load of the last is "loading" at the next look
// at the list and "loaded" after it, a load of "broken" fails, and an unload of a loaded model leaves it unloaded.

namespace LlamaStandIn;

public sealed class RouterState
{
    /// <summary>The model the recordings load and unload.</summary>
    public const string Model = "qwen2.5-0.5b-instruct-q4_k_m";

    /// <summary>The model whose load the recordings show failing.</summary>
    public const string Broken = "broken";

    private readonly object _gate = new();

    /// <summary>The recording the model list answers with now.</summary>
    private string _list = "models";

    /// <summary>The recording of a request (its method, its path without the stand-in's prefix, its body), or null for one the router has no answer for here.</summary>
    public string? Recording(string method, string path, string body)
    {
        lock (_gate)
        {
            switch (method, path.Split('?')[0])
            {
                case ("GET", "/health"):
                    return "health";
                case ("GET", "/v1/models"):
                    return "v1-models";
                case ("POST", "/v1/chat/completions"):
                    return "reply";
                case ("GET", "/models"):
                    var now = _list;
                    if (_list == "models-loading")
                    {
                        _list = "models-loaded";
                    }

                    return now;
                case ("POST", "/models/load"):
                    if (body.Contains($"\"{Broken}\"", StringComparison.Ordinal))
                    {
                        _list = "models-failed";
                        return "load-broken";
                    }

                    if (!body.Contains($"\"{Model}\"", StringComparison.Ordinal))
                    {
                        return "load-unknown";
                    }

                    if (_list is "models-loading" or "models-loaded")
                    {
                        return "load-again";
                    }

                    _list = "models-loading";
                    return "load";
                case ("POST", "/models/unload"):
                    if (_list is "models-loading" or "models-loaded" && body.Contains($"\"{Model}\"", StringComparison.Ordinal))
                    {
                        _list = "models-unloaded";
                        return "unload";
                    }

                    return "unload-not-loaded";
                default:
                    return null;
            }
        }
    }
}

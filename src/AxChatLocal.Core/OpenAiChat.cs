using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxChatLocal.Core;

/// <summary>
/// The OpenAI-compatible chat API, <c>openai-chat</c> (SPEC.md CH-3.1): the one place of axChatLocal that knows its words
/// (root CLAUDE.md rule 12), for llama.cpp's server and every server of the same kind. A request is a POST to
/// <see cref="ChatPath"/> with the conversation's turns as <c>messages</c>, <c>stream: true</c> and the usage asked
/// for; the answer is Server-Sent Events (<see cref="StreamLines"/>) of chunks whose <c>choices[0].delta</c> holds
/// <c>content</c> and, where a server gives it, <c>reasoning_content</c>, then a chunk with <c>finish_reason</c>, one
/// with <c>usage</c>, and <c>data: [DONE]</c>; the models are GET <see cref="ModelsPath"/>, <c>data[].id</c>; an
/// error is <c>{"error":{"message":...}}</c>. Every rule here is read off the recordings of llama.cpp b12810
/// (tests/fixtures/chat/openai-chat, their README) and tested from them. Pure: text in, axChatLocal's events out.
/// </summary>
public static class OpenAiChat
{
    /// <summary>The protocol's name in a dialect.</summary>
    public const string Name = "openai-chat";

    public const string ChatPath = "/v1/chat/completions";

    public const string ModelsPath = "/v1/models";

    /// <summary>The body of a chat request: the model when one is named, the turns, a stream, and the usage at its end.</summary>
    public static string RequestBody(Conversation conversation)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            if (conversation.Model.Length > 0)
            {
                json.WriteString("model", conversation.Model);
            }

            json.WriteStartArray("messages");
            foreach (var turn in conversation.ForRequest())
            {
                json.WriteStartObject();
                json.WriteString("role", turn.Role switch { Role.System => "system", Role.User => "user", _ => "assistant" });
                json.WriteString("content", turn.Text);
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteBoolean("stream", true);
            json.WriteStartObject("stream_options");
            json.WriteBoolean("include_usage", true);
            json.WriteEndObject();
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>
    /// One event of the stream read into axChatLocal's events, in order: the thinking and the words of the delta, a tool
    /// call asked for, why it finished, the usage; an <c>error</c> event or an error object as <see cref="ChatEventKind.Failed"/>
    /// with the server's words. A chunk that is no JSON, or holds nothing of these, gives none.
    /// </summary>
    public static IReadOnlyList<ChatEvent> Read(StreamEvent streamEvent)
    {
        if (streamEvent.Name == "error")
        {
            return [ChatEvent.Failure(ErrorWords(streamEvent.Data) ?? streamEvent.Data.Trim(), Overflow(streamEvent.Data))];
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(streamEvent.Data);
        }
        catch (JsonException)
        {
            return [];
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return [];
            }

            if (root.TryGetProperty("error", out _))
            {
                return [ChatEvent.Failure(ErrorWords(streamEvent.Data) ?? "The server sent an error without words", Overflow(streamEvent.Data))];
            }

            var events = new List<ChatEvent>();
            // Every element is looked at for its kind before a property of it is asked for: a chunk of another shape
            // ("choices":[1], a tool call that is a string) gives nothing of that part, never an exception, which
            // would end the reading and leave the reply without its end.
            if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0
                && choices[0] is { ValueKind: JsonValueKind.Object } choice)
            {
                if (choice.TryGetProperty("delta", out var delta) && delta.ValueKind == JsonValueKind.Object)
                {
                    if (Text(delta, "reasoning_content") is { Length: > 0 } thought)
                    {
                        events.Add(ChatEvent.Thought(thought));
                    }

                    if (Text(delta, "content") is { Length: > 0 } words)
                    {
                        events.Add(ChatEvent.Words(words));
                    }

                    if (delta.TryGetProperty("tool_calls", out var calls) && calls.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var call in calls.EnumerateArray())
                        {
                            if (call.ValueKind == JsonValueKind.Object && call.TryGetProperty("function", out var function) && Text(function, "name") is { Length: > 0 } name)
                            {
                                events.Add(new ChatEvent(ChatEventKind.ToolCallAsked, name, Text(function, "arguments") ?? string.Empty));
                            }
                        }
                    }
                }

                if (Text(choice, "finish_reason") is { Length: > 0 } finish)
                {
                    events.Add(ChatEvent.Ended(FinishOf(finish)));
                }
            }

            if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
            {
                events.Add(new ChatEvent(ChatEventKind.Usage, TokensIn: Number(usage, "prompt_tokens"), TokensOut: Number(usage, "completion_tokens")));
            }

            return events;
        }
    }

    /// <summary>
    /// A whole answer, for a server that answered a streamed request with one JSON object (<c>choices[0].message</c>):
    /// the same events as the stream would have given.
    /// </summary>
    public static IReadOnlyList<ChatEvent> ReadWhole(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array
                && choices.GetArrayLength() > 0 && choices[0].ValueKind == JsonValueKind.Object && choices[0].TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.Object)
            {
                // The message read as a delta, so that one rule reads both.
                var asChunk = $"{{\"choices\":[{{\"delta\":{message.GetRawText()},\"finish_reason\":{(choices[0].TryGetProperty("finish_reason", out var finish) ? finish.GetRawText() : "null")}}}]{(root.TryGetProperty("usage", out var usage) ? ",\"usage\":" + usage.GetRawText() : "")}}}";
                return Read(new StreamEvent(string.Empty, asChunk));
            }
        }
        catch (JsonException)
        {
        }

        return [ChatEvent.Failure(ErrorWords(json) ?? "The server's answer was no chat reply")];
    }

    /// <summary>The model list's ids in the server's order (<c>data[].id</c>); null when the text is no model list.</summary>
    public static IReadOnlyList<string>? Models(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return [.. data.EnumerateArray().Select(model => Text(model, "id")).OfType<string>().Where(id => id.Length > 0)];
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The server's own words in an error's body (<c>{"error":{"message":...}}</c>, <c>{"error":"..."}</c> or
    /// <c>{"message":...}</c>); null when the body holds none.
    /// </summary>
    public static string? ErrorWords(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (root.TryGetProperty("error", out var error))
            {
                return error.ValueKind == JsonValueKind.String ? Words(error.GetString())
                    : error.ValueKind == JsonValueKind.Object ? Words(Text(error, "message"))
                    : null;
            }

            return Words(Text(root, "message"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether an error's body says the conversation is longer than the model takes (CH-5.2), with the numbers it
    /// gives; null when it says something else. The forms, and no other (the words without a type or a code count
    /// only as a message's beginning, and a number past an int is none): llama.cpp b12810's <c>exceed_context_size_error</c> with
    /// <c>n_prompt_tokens</c> and <c>n_ctx</c> (<c>too-long.http</c>), its stream's error "Context size has been
    /// exceeded." (the context filled while the reply was written), and the OpenAI-compatible services' words, read
    /// from their documented messages and not from a recording: the code <c>context_length_exceeded</c>, "This model's
    /// maximum context length is N tokens. However, your messages resulted in M tokens" and vLLM's "... However, you
    /// requested M tokens (P in the messages, C in the completion)".
    /// </summary>
    public static ContextOverflow? Overflow(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var error = root.TryGetProperty("error", out var inner) && inner.ValueKind == JsonValueKind.Object ? inner : root;
            var message = (root.TryGetProperty("error", out var plain) && plain.ValueKind == JsonValueKind.String ? plain.GetString() : Text(error, "message")) ?? string.Empty;
            if (Text(error, "type") == "exceed_context_size_error")
            {
                return new ContextOverflow(Number(error, "n_prompt_tokens") is > 0 and var prompt ? prompt : Found(PromptWords, message), Number(error, "n_ctx") is > 0 and var context ? context : Found(ContextWords, message));
            }

            if (Text(error, "code") == "context_length_exceeded" || TooLongWords.IsMatch(message.Trim()))
            {
                return new ContextOverflow(Found(PromptWords, message), Found(ContextWords, message));
            }

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The words of a too-long conversation without a type or a code that says so, each a whole message's beginning as
    /// the servers write it (words that merely hold the phrase, a rate limit's, are no overflow, and taking them
    /// for one would offer to leave out exchanges for nothing): llama.cpp's "the request exceeds the available context size" and its stream's "Context size has been
    /// exceeded.", entire; vLLM's and OpenAI's "This model's maximum context length is N tokens."
    /// </summary>
    private static readonly Regex TooLongWords = new(
        @"^(the request exceeds the available context size|request \([0-9]+ tokens\) exceeds the available context size|this model's maximum context length is [0-9]+ tokens\.)|^context size has been exceeded\.?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The tokens of the request in the words: llama.cpp's "request (6029 tokens)", vLLM's "(8000 in the messages", OpenAI's "resulted in 9000 tokens". ASCII digits alone; a number past an int is none.</summary>
    private static readonly Regex PromptWords = new(
        @"request \(([0-9]+) tokens\)|\(([0-9]+) in the messages|resulted in ([0-9]+) tokens",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The tokens the model takes in the words: llama.cpp's "available context size (2048 tokens)", the services' "maximum context length is 8192 tokens". ASCII digits alone.</summary>
    private static readonly Regex ContextWords = new(
        @"available context size \(([0-9]+) tokens\)|maximum context length is ([0-9]+) tokens",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The first number a pattern's groups found in the words; 0 for none.</summary>
    private static int Found(Regex pattern, string words)
    {
        var match = pattern.Match(words);
        if (!match.Success)
        {
            return 0;
        }

        foreach (Group group in match.Groups.Values.Skip(1))
        {
            if (group.Success && int.TryParse(group.Value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number))
            {
                return number;
            }
        }

        return 0;
    }

    private static string? Words(string? text) => text?.Trim() is { Length: > 0 } words ? words : null;

    private static FinishReason FinishOf(string finish) => finish switch
    {
        "length" => FinishReason.Length,
        "content_filter" => FinishReason.Refused,
        "tool_calls" or "function_call" => FinishReason.ToolCall,
        _ => FinishReason.Ended,
    };

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : 0;
}

using System.Text.Json;
using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>The OpenAI-compatible protocol (<see cref="OpenAiChat"/>, SPEC.md CH-3.1), read off llama.cpp b12810's recordings.</summary>
public sealed class OpenAiChatTests
{
    /// <summary>A recording's stream read into axChatLocal's events, in its recorded pieces.</summary>
    internal static List<ChatEvent> EventsOf(string recording)
    {
        var lines = new StreamLines();
        return [.. Recording.Read(recording).Pieces.SelectMany(piece => lines.Feed(piece)).SelectMany(OpenAiChat.Read)];
    }

    private static string TextOf(IEnumerable<ChatEvent> events) =>
        string.Concat(events.Where(one => one.Kind == ChatEventKind.Text).Select(one => one.Text));

    [Fact]
    public void A_short_reply_is_its_words_the_end_and_the_usage()
    {
        var events = EventsOf("reply-short");

        Assert.Equal("Red, orange, and yellow are the primary colours of the rainbow.", TextOf(events));
        // The role's chunk has content null: no event.
        Assert.Equal(ChatEventKind.Text, events[0].Kind);
        Assert.Equal(ChatEvent.Ended(FinishReason.Ended), events[^2]);
        Assert.Equal(new ChatEvent(ChatEventKind.Usage, TokensIn: 30, TokensOut: 15), events[^1]);
    }

    [Fact]
    public void A_reply_of_lines_keeps_its_line_breaks_and_marks()
    {
        var text = TextOf(EventsOf("reply-lines"));

        Assert.StartsWith("## Heading in Markdown:\n### List of facts about lighthouses:\n- Lighthouses are towers", text, StringComparison.Ordinal);
        Assert.Equal(9, text.Split('\n').Length);
    }

    [Fact]
    public void The_length_limit_and_a_conversation_resent()
    {
        var cut = EventsOf("reply-length");
        Assert.Equal("The sea is a vast, deep body", TextOf(cut));
        Assert.Contains(ChatEvent.Ended(FinishReason.Length), cut);

        Assert.Equal("Three plus three is six.", TextOf(EventsOf("reply-turns")));
    }

    [Fact]
    public void Thinking_a_tool_call_and_a_refusal_in_the_documented_shape()
    {
        // Not recorded: Qwen2.5 0.5B gives no thinking and no tool call (tests/fixtures/chat/README.md); the lines are
        // the shape llama.cpp's server documents, the same chunk as the recorded ones with the member added.
        var thought = OpenAiChat.Read(new StreamEvent("", """{"choices":[{"finish_reason":null,"index":0,"delta":{"reasoning_content":"Let me think."}}]}"""));
        Assert.Equal([ChatEvent.Thought("Let me think.")], thought);

        var call = OpenAiChat.Read(new StreamEvent("", """{"choices":[{"finish_reason":"tool_calls","index":0,"delta":{"tool_calls":[{"index":0,"id":"c1","type":"function","function":{"name":"get_weather","arguments":"{\"city\":\"Oslo\"}"}}]}}]}"""));
        Assert.Equal([new ChatEvent(ChatEventKind.ToolCallAsked, "get_weather", "{\"city\":\"Oslo\"}"), ChatEvent.Ended(FinishReason.ToolCall)], call);

        Assert.Equal([ChatEvent.Ended(FinishReason.Refused)], OpenAiChat.Read(new StreamEvent("", """{"choices":[{"finish_reason":"content_filter","delta":{}}]}""")));
    }

    [Fact]
    public void An_error_inside_the_stream_and_a_chunk_that_is_no_json()
    {
        // CH-5.2: the context filled while the reply was written, an overflow without numbers (ContextShorteningTests).
        Assert.Equal([ChatEvent.Failure("Context size has been exceeded.", new ContextOverflow(0, 0))], OpenAiChat.Read(new StreamEvent("error", """{"code":500,"message":"Context size has been exceeded.","type":"server_error"}""")));
        Assert.Equal([ChatEvent.Failure("gone")], OpenAiChat.Read(new StreamEvent("", """{"error":{"message":"gone"}}""")));
        Assert.Empty(OpenAiChat.Read(new StreamEvent("", "not json")));
    }

    [Fact]
    public void The_model_list_is_the_ids_of_data()
    {
        var models = OpenAiChat.Models(Recording.Read("models").BodyText);
        Assert.Equal(["C:\\Temp\\axkit-tools\\models\\qwen2.5-0.5b-instruct-q4_k_m.gguf"], models);
        Assert.Null(OpenAiChat.Models("{\"error\":{}}"));
    }

    [Theory]
    [InlineData("models-no-key", 401, "Invalid API Key")]
    [InlineData("wrong-key", 401, "Invalid API Key")]
    [InlineData("loading", 503, "Loading model")]
    [InlineData("bad-request", 400, "Expected 'messages' to be an array")]
    [InlineData("not-found", 404, "File Not Found")]
    [InlineData("too-long", 400, "request (6029 tokens) exceeds the available context size (2048 tokens), try increasing it")]
    public void An_error_is_read_in_the_servers_own_words(string recording, int status, string words)
    {
        var answer = Recording.Read(recording);
        Assert.Equal(status, answer.Status);
        Assert.Equal(words, OpenAiChat.ErrorWords(answer.BodyText));
    }

    [Fact]
    public void The_request_holds_the_turns_a_stream_and_the_usage_and_a_model_only_when_named()
    {
        var conversation = new Conversation();
        conversation.AddMessage("What is two plus two?");
        conversation.AddReply("Two plus two is four.");
        conversation.AddMessage("And three plus three?");

        using var unnamed = JsonDocument.Parse(OpenAiChat.RequestBody(conversation));
        Assert.False(unnamed.RootElement.TryGetProperty("model", out _));
        Assert.True(unnamed.RootElement.GetProperty("stream").GetBoolean());
        Assert.True(unnamed.RootElement.GetProperty("stream_options").GetProperty("include_usage").GetBoolean());
        var messages = unnamed.RootElement.GetProperty("messages").EnumerateArray().Select(m => (m.GetProperty("role").GetString(), m.GetProperty("content").GetString())).ToList();
        Assert.Equal([("user", "What is two plus two?"), ("assistant", "Two plus two is four."), ("user", "And three plus three?")], messages);

        conversation.Model = "qwen";
        conversation.SystemPrompt = "Be brief.";
        using var named = JsonDocument.Parse(OpenAiChat.RequestBody(conversation));
        Assert.Equal("qwen", named.RootElement.GetProperty("model").GetString());
        Assert.Equal("system", named.RootElement.GetProperty("messages")[0].GetProperty("role").GetString());
    }

    [Fact]
    public void The_recorded_request_of_two_turns_is_the_one_axChatLocal_makes()
    {
        // The recorder sent tests/fixtures/chat/openai-chat/reply-turns.http.request.txt; axChatLocal's own body for the same
        // conversation holds the same messages in the same order.
        var recorded = File.ReadAllText(Path.Combine(Fixtures.Folder(), "chat", "openai-chat", "reply-turns.http.request.txt"));
        using var sent = JsonDocument.Parse(recorded[recorded.IndexOf('{')..]);
        var conversation = new Conversation { SystemPrompt = "You are a helpful assistant." };
        conversation.AddMessage("What is two plus two?");
        conversation.AddReply("Two plus two is four.");
        conversation.AddMessage("And three plus three?");
        using var ours = JsonDocument.Parse(OpenAiChat.RequestBody(conversation));

        Assert.Equal(sent.RootElement.GetProperty("messages").GetRawText(), ours.RootElement.GetProperty("messages").GetRawText());
    }

    [Fact]
    public void A_whole_answer_reads_as_the_stream_would()
    {
        var events = OpenAiChat.ReadWhole("""{"choices":[{"index":0,"message":{"role":"assistant","content":"Hello."},"finish_reason":"stop"}],"usage":{"prompt_tokens":3,"completion_tokens":2}}""");
        Assert.Equal([ChatEvent.Words("Hello."), ChatEvent.Ended(FinishReason.Ended), new ChatEvent(ChatEventKind.Usage, TokensIn: 3, TokensOut: 2)], events);
    }

    [Fact]
    public void A_tool_call_or_a_choice_that_is_no_object_gives_nothing_and_never_throws()
    {
        Assert.Empty(OpenAiChat.Read(new StreamEvent(string.Empty, "{\"choices\":[{\"delta\":{\"tool_calls\":[\"x\", 3]}}]}")));
        Assert.Equal([ChatEvent.Failure("The server's answer was no chat reply")], OpenAiChat.ReadWhole("{\"choices\":[7]}"));
        Assert.Equal([ChatEvent.Failure("The server's answer was no chat reply")], OpenAiChat.ReadWhole("{\"choices\":[{\"message\":\"words\"}]}"));
    }

    [Theory]
    [InlineData("""{"error":{"message":"Rate limit: maximum context length is 99999999999 tokens"}}""")]
    [InlineData("""{"error":{"message":"The limiter says the context size has been exceeded for this hour"}}""")]
    [InlineData("""{"error":{"message":"Your quota: maximum context length is 8192 tokens","type":"rate_limit_error"}}""")]
    public void Words_that_only_look_like_a_too_long_conversation_are_no_overflow(string body)
    {
        Assert.Null(OpenAiChat.Overflow(body));
    }

    [Fact]
    public void A_number_past_an_int_is_no_number()
    {
        Assert.Equal(new ContextOverflow(0, 8192), OpenAiChat.Overflow("""{"error":{"message":"This model's maximum context length is 8192 tokens. However, your messages resulted in 99999999999 tokens.","code":"context_length_exceeded"}}"""));
        Assert.Equal(new ContextOverflow(6029, 0), OpenAiChat.Overflow("""{"error":{"code":400,"message":"the request exceeds the available context size, try increasing it","type":"exceed_context_size_error","n_prompt_tokens":6029,"n_ctx":99999999999}}"""));
    }

    [Fact]
    public void The_streams_error_as_a_plain_string_is_read_only_as_llama_cpp_writes_it()
    {
        Assert.Equal(new ContextOverflow(0, 0), OpenAiChat.Overflow("""{"error":"Context size has been exceeded."}"""));
        Assert.Null(OpenAiChat.Overflow("""{"error":"Context size has been exceeded? No, a rate limit."}"""));
    }
}

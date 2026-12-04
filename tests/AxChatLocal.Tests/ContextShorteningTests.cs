using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>
/// The context's shortening (SPEC.md CH-5.2) and the connection's system prompt (CH-5.1): the server's words that say
/// the conversation is longer than the model takes, read from llama.cpp b12810's recording (<c>too-long.http</c>) and
/// its stream's error, and from the services' documented forms; the offer of how many of the oldest exchanges to
/// leave out; the exchanges marked, kept in the conversation shown and kept, and not sent; the system prompt first.
/// </summary>
public sealed class ContextShorteningTests
{
    private static Conversation Talk(params string[] texts)
    {
        var conversation = new Conversation();
        for (var i = 0; i < texts.Length; i++)
        {
            if (i % 2 == 0)
            {
                conversation.AddMessage(texts[i], i / 2 + 1);
            }
            else
            {
                conversation.AddReply(texts[i]);
            }
        }

        return conversation;
    }

    [Fact]
    public void The_recording_of_a_conversation_too_long_gives_the_servers_numbers()
    {
        var answer = Recording.Read("too-long");

        Assert.Equal(new ContextOverflow(6029, 2048), OpenAiChat.Overflow(answer.BodyText));
        Assert.Equal("the server counted 6029 tokens, and the model takes 2048", new ContextOverflow(6029, 2048).Said);
    }

    [Fact]
    public async Task A_refused_request_too_long_is_a_failure_that_carries_the_numbers()
    {
        var (client, _) = PlayingHandler.Playing("too-long");
        var events = new List<ChatEvent>();

        await ChatRun.ReplyAsync(client, new Uri("http://127.0.0.1:9931"), null, "{}", events.Add, CancellationToken.None);

        var failure = Assert.Single(events);
        Assert.Equal(ChatEventKind.Failed, failure.Kind);
        Assert.Equal("request (6029 tokens) exceeds the available context size (2048 tokens), try increasing it (the server's answer, code 400)", failure.Text);
        Assert.Equal(new ContextOverflow(6029, 2048), failure.Overflow);
    }

    [Theory]
    [InlineData("bad-request")]
    [InlineData("wrong-key")]
    [InlineData("loading")]
    [InlineData("not-found")]
    public void Every_other_error_of_the_recordings_is_no_overflow(string recording)
    {
        Assert.Null(OpenAiChat.Overflow(Recording.Read(recording).BodyText));
    }

    [Fact]
    public void The_streams_error_that_the_context_is_full_is_an_overflow_without_numbers()
    {
        var events = OpenAiChat.Read(new StreamEvent("error", """{"code":500,"message":"Context size has been exceeded.","type":"server_error"}"""));

        Assert.Equal(new ContextOverflow(0, 0), Assert.Single(events).Overflow);
        Assert.Equal("the server did not say by how much", new ContextOverflow(0, 0).Said);
    }

    [Theory]
    // The forms of the OpenAI-compatible services, written from their documented messages, not recorded.
    [InlineData("""{"error":{"message":"This model's maximum context length is 8192 tokens. However, your messages resulted in 9000 tokens. Please reduce the length of the messages.","type":"invalid_request_error","param":"messages","code":"context_length_exceeded"}}""", 9000, 8192)]
    [InlineData("""{"object":"error","message":"This model's maximum context length is 4096 tokens. However, you requested 5000 tokens (4500 in the messages, 500 in the completion). Please reduce the length of the messages or completion.","type":"BadRequestError","param":null,"code":400}""", 4500, 4096)]
    [InlineData("""{"error":{"message":"too long","code":"context_length_exceeded"}}""", 0, 0)]
    public void The_services_forms_are_read_with_the_numbers_they_give(string body, int prompt, int context)
    {
        Assert.Equal(new ContextOverflow(prompt, context), OpenAiChat.Overflow(body));
    }

    [Fact]
    public void As_few_of_the_oldest_exchanges_are_offered_as_leave_a_quarter_of_the_context_for_the_reply()
    {
        // Four exchanges of 100 characters each and a message of 100: 500 characters, said to be 2000 tokens, 4 a character.
        var conversation = Talk(new string('a', 50), new string('b', 50), new string('c', 50), new string('d', 50), new string('e', 50), new string('f', 50), new string('g', 50), new string('h', 50), new string('m', 100));

        // A context of 2048: three quarters is 1536 tokens, 384 characters: one exchange left out (400 left) is not enough, two (300) are.
        Assert.Equal(2, ContextShortening.Count(conversation.Turns, string.Empty, new ContextOverflow(2000, 2048)));
        // A context of 1024: 768 tokens, 192 characters: three left out (200 left) are not enough, four (100) are.
        Assert.Equal(4, ContextShortening.Count(conversation.Turns, string.Empty, new ContextOverflow(2000, 1024)));
        // Not enough even with all of them left out: none is offered.
        Assert.Equal(0, ContextShortening.Count(conversation.Turns, string.Empty, new ContextOverflow(20000, 2048)));
        // The system prompt is always sent: it counts and is never left out.
        Assert.Equal(3, ContextShortening.Count(conversation.Turns, new string('s', 100), new ContextOverflow(2400, 2048)));
    }

    [Fact]
    public void Without_the_servers_numbers_the_oldest_exchange_is_offered_and_with_none_nothing()
    {
        Assert.Equal(1, ContextShortening.Count(Talk("one", "two", "three").Turns, string.Empty, new ContextOverflow(0, 0)));
        Assert.Equal(0, ContextShortening.Count(Talk("only the message").Turns, string.Empty, new ContextOverflow(6029, 2048)));
    }

    [Fact]
    public void Exchanges_left_out_are_marked_kept_and_never_sent_again_nor_counted_again()
    {
        var conversation = Talk("first", "reply one", "second", "reply two", "third");
        conversation.SystemPrompt = "Answer briefly.";

        var marked = conversation.LeaveOutOldest(1);

        Assert.Equal([1], marked);
        Assert.Equal(5, conversation.Turns.Count);
        Assert.True(conversation.Turns[0].LeftOut && conversation.Turns[1].LeftOut);
        Assert.Equal(["Answer briefly.", "second", "reply two", "third"], conversation.ForRequest().Select(turn => turn.Text));
        var body = OpenAiChat.RequestBody(conversation);
        Assert.DoesNotContain("reply one", body, StringComparison.Ordinal);
        Assert.StartsWith("""{"messages":[{"role":"system","content":"Answer briefly."}""", body, StringComparison.Ordinal);

        // What is left out is counted no more; only the exchange still sent is offered.
        Assert.Equal(1, ContextShortening.Count(conversation.Turns, conversation.SystemPrompt, new ContextOverflow(0, 0)));
        Assert.Equal([2], conversation.LeaveOutOldest(5));
        Assert.Equal(0, ContextShortening.Count(conversation.Turns, conversation.SystemPrompt, new ContextOverflow(0, 0)));
    }

    [Fact]
    public void The_message_sent_again_takes_its_new_exchange_number()
    {
        var conversation = Talk("first", "reply one", "second");

        conversation.MessageSentAgain(4);

        Assert.Equal(4, conversation.Turns[^1].Exchange);
        conversation.AddReply("reply two");
        Assert.Equal(4, conversation.Turns[^1].Exchange);
    }

    [Fact]
    public void The_offer_says_how_many_are_left_out_and_how_many_sent()
    {
        var overflow = new ContextOverflow(6029, 2048);

        Assert.StartsWith("The conversation is longer than the model takes: the server counted 6029 tokens, and the model takes 2048. axChatLocal can send it again without the oldest exchange: 2 exchanges and your message would be sent.", ContextShortening.Offer(1, 3, overflow, systemPrompt: false));
        Assert.Contains("without the 3 oldest exchanges: your message alone would be sent", ContextShortening.Offer(3, 3, overflow, systemPrompt: false));
        Assert.Equal("&Send without the 2 oldest exchanges", ContextShortening.Verb(2));
        Assert.Equal("Exchanges 1, 2 and 4 are left out of what is sent from now on, so that the conversation fits the model; they stay here, marked not sent", ContextShortening.LeftOutLine([1, 2, 4]));
    }

    [Fact]
    public void The_conversation_shown_marks_the_exchanges_left_out()
    {
        var transcript = new ChatTranscript();
        transcript.Send("first", "the model");
        transcript.Take([ChatEvent.Words("reply one"), ChatEvent.Ended(FinishReason.Ended)]);
        transcript.Send("second", "the model");
        transcript.Take([ChatEvent.Words("reply two"), ChatEvent.Ended(FinishReason.Ended)]);

        transcript.MarkNotSent([1]);
        transcript.MarkNotSent([1]);

        var lines = transcript.Lines.Select(line => line.Text).ToList();
        Assert.Contains("# Input 1 (not sent)", lines);
        Assert.Contains("# Output 1 Reply from the model (not sent)", lines);
        Assert.Contains("# Input 2", lines);
        Assert.DoesNotContain("# Input 2 (not sent)", lines);
    }

    [Fact]
    public void A_kept_conversation_is_drawn_again_where_it_ended_with_its_marks()
    {
        var conversation = new Conversation();
        conversation.Load([new Turn(Role.User, "first", LeftOut: true), new Turn(Role.Assistant, "reply one", LeftOut: true), new Turn(Role.User, "second"), new Turn(Role.Assistant, "## Heading\nreply two"), new Turn(Role.User, "a message left without its reply")]);
        conversation.Number();
        var transcript = new ChatTranscript();

        transcript.Restore(conversation.Turns, "the model");

        Assert.Equal(4, conversation.Turns.Count);
        Assert.Equal([1, 1, 2, 2], conversation.Turns.Select(turn => turn.Exchange));
        Assert.False(transcript.Working);
        Assert.Equal(2, transcript.ExchangeCount);
        var lines = transcript.Lines.Select(line => line.Text).ToList();
        Assert.Contains("# Input 1 (not sent)", lines);
        Assert.Contains("you: second", lines);
        Assert.Contains("ai: Heading", lines);
        Assert.Contains("reply two", lines);
        Assert.DoesNotContain("you: a message left without its reply", lines);
    }

    [Fact]
    public void A_kept_conversation_loads_only_a_message_and_its_reply_in_turn()
    {
        var conversation = new Conversation { Model = "kept", SystemPrompt = "stays" };

        conversation.Load([new Turn(Role.Assistant, "a reply first"), new Turn(Role.User, "one"), new Turn(Role.User, "two"), new Turn(Role.Assistant, "reply")]);

        Assert.Equal(["one", "reply"], conversation.Turns.Select(turn => turn.Text));
        Assert.Equal(("kept", "stays"), (conversation.Model, conversation.SystemPrompt));
    }

    [Fact]
    public void A_connections_system_prompt_is_kept_with_it_and_one_too_long_is_dropped()
    {
        var kept = Connections.Sound(
        [
            new KeptConnection { Name = "Work", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931", SystemPrompt = "Answer in French." },
            new KeptConnection { Name = "Long", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9932", SystemPrompt = new string('x', Connections.MaxSystemPromptLength + 1) },
            new KeptConnection { Name = "None", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9933", SystemPrompt = null! },
        ]);

        Assert.Equal(["Answer in French.", "", ""], kept.Select(connection => connection.SystemPrompt));
        Assert.NotNull(Connections.SystemPromptProblem(new string('x', Connections.MaxSystemPromptLength + 1)));
        Assert.Null(Connections.SystemPromptProblem("Answer in French."));
    }

    [Fact]
    public void The_offer_says_the_system_prompt_is_always_sent_and_the_failure_names_it()
    {
        Assert.Contains("after the connection's system prompt, which is always sent", ContextShortening.Offer(1, 2, new ContextOverflow(3000, 2048), systemPrompt: true));
        Assert.DoesNotContain("system prompt", ContextShortening.Offer(1, 2, new ContextOverflow(3000, 2048), systemPrompt: false));
        Assert.Equal("The system prompt and the message are longer than the model takes: even without every earlier exchange. The system prompt is always sent: Session, Change a saved connection changes it", ContextShortening.NothingFits("Answer briefly.", exchangesSent: true));
        Assert.Equal("The message alone is longer than the model takes: nothing earlier is left to leave out", ContextShortening.NothingFits(string.Empty, exchangesSent: false));
    }

    [Fact]
    public void Nothing_is_offered_when_even_leaving_out_every_exchange_cannot_fit()
    {
        // A system prompt of 10000 characters alone is far over a context of 1000 tokens.
        var turns = new List<Turn>
        {
            new(Role.User, new string('a', 100), 1), new(Role.Assistant, new string('b', 100), 1),
            new(Role.User, new string('c', 100), 2), new(Role.Assistant, new string('d', 100), 2),
            new(Role.User, new string('e', 100), 3),
        };

        Assert.Equal(0, ContextShortening.Count(turns, new string('s', 10000), new ContextOverflow(5000, 1000)));
        // A message far longer than the context, with no system prompt: nothing fits either.
        Assert.Equal(0, ContextShortening.Count(turns, string.Empty, new ContextOverflow(50000, 1000)));
        // Leaving one out is enough: one is offered.
        Assert.Equal(1, ContextShortening.Count(turns, string.Empty, new ContextOverflow(1500, 1500)));
    }

    [Fact]
    public void Every_exchange_is_offered_when_that_fits_the_whole_context_but_not_three_quarters()
    {
        // An exchange of 200 characters and a message of 800, 1100 tokens of 1000. Without the exchange the message
        // is 880 tokens: over three quarters (750), under the whole context.
        List<Turn> turns = [new(Role.User, new string('a', 100), 1), new(Role.Assistant, new string('b', 100), 1), new(Role.User, new string('c', 800), 2)];
        var overflow = new ContextOverflow(1100, 1000);

        Assert.Equal(1, ContextShortening.Count(turns, string.Empty, overflow));
        Assert.True(ContextShortening.LittleRoom(turns, string.Empty, overflow, 1));
        Assert.Contains("the model will have little room to reply", ContextShortening.Offer(1, 1, overflow, systemPrompt: false, littleRoom: true));
        Assert.DoesNotContain("little room", ContextShortening.Offer(1, 1, overflow, systemPrompt: false));

        // Over the whole context even without every exchange: nothing is offered.
        Assert.Equal(0, ContextShortening.Count(turns, string.Empty, new ContextOverflow(1300, 1000)));
        // Under three quarters: room enough.
        List<Turn> room = [new(Role.User, new string('a', 400), 1), new(Role.Assistant, new string('b', 400), 1), new(Role.User, new string('c', 200), 2)];
        Assert.Equal(1, ContextShortening.Count(room, string.Empty, overflow));
        Assert.False(ContextShortening.LittleRoom(room, string.Empty, overflow, 1));
    }

    [Fact]
    public void Leaving_out_every_exchange_is_not_offered_when_the_rest_reaches_the_whole_context()
    {
        // An exchange of 200 characters and a message of 800, 1250 tokens of 1000: without the exchange the message is
        // exactly 1000 tokens, the whole context, which llama.cpp refuses (n_prompt_tokens must be under n_ctx).
        List<Turn> turns = [new(Role.User, new string('a', 100), 1), new(Role.Assistant, new string('b', 100), 1), new(Role.User, new string('c', 800), 2)];

        Assert.Equal(0, ContextShortening.Count(turns, string.Empty, new ContextOverflow(1250, 1000)));
        // One token under the whole context: offered, with little room.
        Assert.Equal(1, ContextShortening.Count(turns, string.Empty, new ContextOverflow(1249, 1000)));
        Assert.True(ContextShortening.LittleRoom(turns, string.Empty, new ContextOverflow(1249, 1000), 1));
    }
}

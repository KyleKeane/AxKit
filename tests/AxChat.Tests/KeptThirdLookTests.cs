using AxChat.Core;
using AxKit.Core;

namespace AxChat.Tests;

/// <summary>
/// What the second look at batch C4b found (commit b8e9c3ba; batch C4c): a reply never added to a conversation opened
/// while it came (M-a), "nothing fits" decided against the whole context (M-b), the close waits for the last keep
/// (M-c), and the Lows: no plain system prompt of batch C4 read or kept in a .bad copy (L-b), a blob without a purpose
/// written again with it where the window has it (L-c), the marks' key replaced only when DPAPI refused it (L-d).
/// </summary>
public sealed class KeptThirdLookTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    // ---- M-a: a reply belongs to the conversation it was asked in ----

    [Fact]
    public void A_reply_asked_before_a_kept_conversation_was_opened_is_not_its_own()
    {
        // The reviewer's sequence: a message sent, then a kept conversation opened in its place while the reply came,
        // then the reply's end. The window adds a reply only while its conversation is still the one shown.
        var conversation = new Conversation();
        conversation.AddMessage("Name three colours.", 1);
        var askedIn = conversation.Identity;

        conversation.Clear();
        conversation.Load([new Turn(Role.User, "kept question"), new Turn(Role.Assistant, "kept answer")]);

        Assert.False(conversation.IsStill(askedIn));
        Assert.Equal(["kept question", "kept answer"], conversation.Turns.Select(turn => turn.Text));

        // A load alone (no clear before it) is another conversation too, and so is a new one after Ctrl+N.
        var opened = conversation.Identity;
        conversation.Load([new Turn(Role.User, "kept question"), new Turn(Role.Assistant, "kept answer")]);
        Assert.False(conversation.IsStill(opened));
        var again = conversation.Identity;
        conversation.Clear();
        Assert.False(conversation.IsStill(again));

        // A reply in the same conversation is its own.
        conversation.AddMessage("one more", 1);
        var same = conversation.Identity;
        conversation.AddReply("an answer");
        Assert.True(conversation.IsStill(same));
    }

    // ---- M-c: the close waits for the last keep ----

    [Fact]
    public async Task The_keeping_steps_run_in_order_and_the_close_waits_for_the_last_for_a_bounded_time()
    {
        var steps = new KeepingSteps();
        var order = new List<int>();
        using var gate = new ManualResetEventSlim(false);

        var first = steps.Then(() =>
        {
            gate.Wait(TimeSpan.FromSeconds(10));
            order.Add(1);
            return null;
        });
        var second = steps.Then(() =>
        {
            order.Add(2);
            return "the second step's words";
        });

        // Still writing: the wait ends at its bound, false.
        Assert.False(steps.Settle(TimeSpan.FromMilliseconds(100)));
        gate.Set();
        Assert.True(steps.Settle(KeepingSteps.CloseWait));
        Assert.Equal([1, 2], order);
        Assert.Null(await first);
        Assert.Equal("the second step's words", await second);

        // A step that throws gives its words and the chain goes on.
        Assert.Equal("broken", await steps.Then(() => throw new IOException("broken")));
        Assert.Null(await steps.Then(() => null));
        Assert.True(steps.Settle(TimeSpan.Zero));
        Assert.Equal(TimeSpan.FromSeconds(2), KeepingSteps.CloseWait);
    }

    // ---- L-b: no plain system prompt of batch C4 read, kept or copied ----

    private const string FileOfC4 = """{ "connections": [ { "name": "c1", "dialect": "llama.cpp server", "address": "http://127.0.0.1:9931", "model": "", "systemPrompt": "SECRET-PLAIN-PROMPT" } ], "lastConnection": "c1" }""";

    [Fact]
    public void A_plain_system_prompt_is_not_read_and_is_gone_at_the_next_save()
    {
        var path = _temp.File("axChat.json", FileOfC4);

        var settings = ChatSettings.Load(path, out var error);

        Assert.Null(error);
        Assert.Equal(string.Empty, Assert.Single(settings.Connections).SystemPrompt);
        settings.Save(path);
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("SECRET", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"systemPrompt\"", text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("c1", Assert.Single(ChatSettings.Load(path, out _).Connections).Name);
    }

    [Fact]
    public void A_bad_copy_keeps_no_plain_system_prompt()
    {
        // The reviewer's probe: a value that does not read makes the bundle keep a .bad copy of the whole file.
        var path = _temp.File(Path.Combine("bad", "axChat.json"), FileOfC4.Replace("\"lastConnection\"", "\"modelsMax\": \"oops\", \"lastConnection\"", StringComparison.Ordinal));

        ChatSettings.Load(path, out var error);

        Assert.Contains(".bad", error, StringComparison.Ordinal);
        var copy = File.ReadAllText(path + ".bad");
        Assert.DoesNotContain("SECRET", copy, StringComparison.Ordinal);
        Assert.Contains("oops", copy, StringComparison.Ordinal);
        Assert.Contains("http://127.0.0.1:9931", copy, StringComparison.Ordinal);

        // A copy that is no JSON and names one is removed, and the error says so.
        var broken = _temp.File(Path.Combine("broken", "axChat.json"), "{ \"connections\": [ { \"systemPrompt\": \"SECRET-PLAIN-PROMPT\" ");
        ChatSettings.Load(broken, out var brokenError);
        Assert.False(File.Exists(broken + ".bad"));
        Assert.EndsWith(ChatSettings.BadCopyRemovedWords, brokenError, StringComparison.Ordinal);

        // A sealed prompt is no plain one: such a copy is left as it is.
        Assert.True(ChatSettings.PlainPromptsOutOfBadCopy(_temp.File(Path.Combine("sealed", "axChat.json"), "{}")));
        var sealedCopy = _temp.File(Path.Combine("sealed", "axChat.json.bad"), "{ \"connections\": [ { \"sealedSystemPrompt\": \"AQID\" } ] ");
        Assert.True(ChatSettings.PlainPromptsOutOfBadCopy(Path.Combine(_temp.Path, "sealed", "axChat.json")));
        Assert.True(File.Exists(sealedCopy));
    }

    // ---- L-c: a blob without its purpose is written again with it where it is read for use ----

    [Fact]
    public void A_kept_conversation_without_its_purpose_is_written_again_with_it_when_its_window_opens_it()
    {
        var name = "2026-11-30 1612 1.axchat";
        var conversation = new KeptConversation(new DateTime(2026, 11, 30, 16, 12, 0), string.Empty, "llama.cpp server", "qwen.gguf", [new Turn(Role.User, "q1"), new Turn(Role.Assistant, "a1")]);
        _temp.File(name, UserSecret.Protect(KeptConversations.ToJson(conversation)));

        // The list reads it as it is.
        Assert.NotNull(KeptConversations.Read(_temp.Path, name));
        Assert.NotNull(UserSecret.Unprotect(File.ReadAllText(Path.Combine(_temp.Path, name))));

        // Its window's opening writes it again for its purpose alone.
        Assert.Equal(["q1", "a1"], KeptConversations.ReadHeld(_temp.Path, name)!.Turns.Select(turn => turn.Text));
        var text = File.ReadAllText(Path.Combine(_temp.Path, name));
        Assert.Null(UserSecret.Unprotect(text));
        Assert.NotNull(UserSecret.Unprotect(text, KeptConversations.Purpose));
    }

    [Fact]
    public void A_key_without_its_purpose_is_written_again_with_it_when_it_is_read()
    {
        var address = new Uri("http://127.0.0.1:9931");
        File.WriteAllText(ChatKeys.FileFor(_temp.Path, address), UserSecret.Protect("old key"));

        Assert.Equal("old key", ChatKeys.Read(_temp.Path, address));

        var text = File.ReadAllText(ChatKeys.FileFor(_temp.Path, address));
        Assert.Null(UserSecret.Unprotect(text));
        Assert.Equal("old key", UserSecret.Unprotect(text, ChatKeys.Purpose));
    }

    // ---- L-d: the marks' key is replaced only when DPAPI refused it ----

    [Fact]
    public void The_marks_key_is_never_replaced_when_its_file_cannot_be_read()
    {
        var file = Path.Combine(_temp.Path, "keys", "axChat-server-mark.key");
        var made = HeldServer.Key(file)!;
        var before = File.ReadAllText(file);

        // Another program holds it so that it cannot be read, though it could be replaced: no key for now, and the
        // file is not touched (before L-d the key was made again and written over it).
        using (new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.Write | FileShare.Delete))
        {
            Assert.Null(HeldServer.Key(file));
        }

        Assert.Equal(before, File.ReadAllText(file));
        Assert.Equal(made, HeldServer.Key(file));
    }

    // ---- M-b: "nothing fits" only when the whole context cannot take the message ----

    [Fact]
    public void Every_exchange_is_offered_when_that_fits_the_whole_context_but_not_three_quarters()
    {
        // The reviewer's probe: an exchange of 200 characters and a message of 800, 1100 tokens of 1000. Without the
        // exchange the message is 880 tokens: over three quarters (750), under the whole context.
        List<Turn> turns = [new(Role.User, new string('a', 100), 1), new(Role.Assistant, new string('b', 100), 1), new(Role.User, new string('c', 800), 2)];
        var overflow = new ContextOverflow(1100, 1000);

        Assert.Equal(1, ContextShortening.Count(turns, string.Empty, overflow));
        Assert.True(ContextShortening.LittleRoom(turns, string.Empty, overflow, 1));
        Assert.Contains("the model will have little room to reply", ContextShortening.Offer(1, 1, overflow, systemPrompt: false, littleRoom: true));
        Assert.DoesNotContain("little room", ContextShortening.Offer(1, 1, overflow, systemPrompt: false));

        // Over the whole context even without every exchange: nothing is offered, as before.
        Assert.Equal(0, ContextShortening.Count(turns, string.Empty, new ContextOverflow(1300, 1000)));
        // Under three quarters: room enough, said as before.
        List<Turn> room = [new(Role.User, new string('a', 400), 1), new(Role.Assistant, new string('b', 400), 1), new(Role.User, new string('c', 200), 2)];
        Assert.Equal(1, ContextShortening.Count(room, string.Empty, overflow));
        Assert.False(ContextShortening.LittleRoom(room, string.Empty, overflow, 1));
    }
}

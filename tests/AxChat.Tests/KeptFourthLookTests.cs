using AxChat.Core;
using AxKit.Core;

namespace AxChat.Tests;

/// <summary>
/// What the second look at batch C4c found (commit 9c4700b6; batch C4d), in the pure code: "nothing fits" when the
/// prompt reaches the whole context, since llama.cpp refuses one that fills it (L1), and an old file written again on
/// opening keeps the time it was last written, so that its retention is not renewed (L2). The window's part (M1, no
/// connection taken while a reply is coming) is window script 03's last check.
/// </summary>
public sealed class KeptFourthLookTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    // ---- L1: a prompt that reaches the context size does not fit ----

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

    // ---- L2: a rewrite on opening keeps the file's last-write time ----

    [Fact]
    public void A_kept_conversation_written_again_on_opening_keeps_the_time_it_was_last_written()
    {
        var name = "2026-10-01 0900 1.axchat";
        var conversation = new KeptConversation(new DateTime(2026, 10, 1, 9, 0, 0), string.Empty, "llama.cpp server", "qwen.gguf", [new Turn(Role.User, "q1"), new Turn(Role.Assistant, "a1")]);
        _temp.File(name, UserSecret.Protect(KeptConversations.ToJson(conversation)));
        var path = Path.Combine(_temp.Path, name);
        var written = new DateTime(2026, 10, 1, 9, 5, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, written);

        Assert.NotNull(KeptConversations.ReadHeld(_temp.Path, name));

        // Written again for its purpose, and still as old as it was for Keep conversations for.
        Assert.NotNull(UserSecret.Unprotect(File.ReadAllText(path), KeptConversations.Purpose));
        Assert.Equal(written, File.GetLastWriteTimeUtc(path));
        Assert.Equal([name], KeptConversations.Expired([(name, File.GetLastWriteTimeUtc(path))], new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc), KeepFor.Month));
    }
}

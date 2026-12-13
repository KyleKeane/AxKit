using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text;
using AxChatCloud.Core.Hooks;
using AxChatCloud.Core.Streaming;
using AxKit.Core;

namespace AxChatCloud.Tests;

/// <summary>
/// The window's end of the questions' pipe (docs/axChatCloud/stream-mode.md SM-7.3), served on a pipe of the test's
/// own, with the window as a queue of the questions it was handed. What it must hold: nothing a client does frees the
/// pipe's name, which is in the environment of every program Claude Code starts; after any client the next question
/// is still served and its answer comes back; a name another program holds stops Claude Code at once.
/// </summary>
public sealed class AskChannelTests
{
    private const string Question = """{"tool_name":"Write","input":{"file_path":"a.txt","content":"hi"},"tool_use_id":"toolu_1"}""";

    private const string Answer = """{"behavior":"deny","message":"no"}""";

    /// <summary>How long a test looks for the name to come free: many times the channel's pause after a failure (50 ms).</summary>
    private const int HeldMs = 1000;

    /// <summary>
    /// The most a test waits for a step that happens at once. A step that works ends the wait, so only a failure
    /// takes this long. Not two seconds: every step of the channel comes through the thread pool, and with the
    /// processors busy a question reached the window after five seconds (measured 2026-12-13, 24 busy threads; on
    /// GitHub's runner, which builds and tests everything at once on 4 processors, two cases failed at two seconds).
    /// </summary>
    private const int AtOnceMs = 30_000;

    /// <summary>A name as the window makes one, the test's own: it carries the test process's id, and the test process serves the channel, so the relay's check of the server holds here as in a window.</summary>
    private static string NewName() => AskRelay.NewPipeName(UserPipe.User().Value);

    /// <summary>The window: what is posted runs on the pool, as a window's thread runs it, and is always taken.</summary>
    private static bool Post(Action action)
    {
        ThreadPool.QueueUserWorkItem(_ => action());
        return true;
    }

    /// <summary>
    /// Whether the name stayed held for <paramref name="ms"/>: another program tries all that time to make the first
    /// instance of a pipe of that name, as a program that wants to stand in for the window would, and never may.
    /// </summary>
    private static bool HeldFor(string name, int ms)
    {
        var until = Environment.TickCount64 + ms;
        while (Environment.TickCount64 < until)
        {
            try
            {
                using var taken = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                return false;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                // Held: the window's instance is there.
            }
        }

        return true;
    }

    /// <summary>
    /// A real question through the relay's own code, answered by the window at once: the channel still serves. The
    /// relay's own limit for reaching the window (<see cref="AskRelay.ConnectMs"/>) is the test's here, so that a busy
    /// computer is no failure; a failure says how far the relay came.
    /// </summary>
    private static void AskedAndAnswered(string name, BlockingCollection<AskRequest> asked)
    {
        var relay = Task.Run(() => AskRelay.Ask(Encoding.UTF8.GetBytes(Question), name, (pipe, server, _) => AskRelay.Connect(pipe, server, AtOnceMs)));
        if (!asked.TryTake(out var request, AtOnceMs))
        {
            Assert.Fail("The next question did not reach the window; the relay " + (relay.IsCompleted ? "ended without an answer" : "still waits"));
        }

        Assert.Equal(Question, Encoding.UTF8.GetString(request!.Question));
        request.Answer(Answer);
        Assert.True(relay.Wait(AtOnceMs), "The answer did not come back");
        Assert.Equal(Answer, Encoding.UTF8.GetString(relay.Result!));
    }

    [Fact]
    public void A_client_that_leaves_before_its_answer_frees_no_name_and_the_next_question_is_answered()
    {
        var name = NewName();
        var asked = new BlockingCollection<AskRequest>();
        var lost = 0;
        var channel = AskChannel.Start(name, Post, asked.Add, _ => Interlocked.Increment(ref lost), openFirst: true);
        try
        {
            // A frame that is no question, which the window answers no at once; the client is gone before the answer.
            using (var client = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs))
            {
                Assert.NotNull(client);
                HookFrame.Write(client, "{}"u8);
                Assert.True(asked.TryTake(out var request, AtOnceMs));
                client.Dispose();
                request!.Answer(ClaudeCodeStream.DenyAnswer(AskRelay.NotReadWords));
            }

            Assert.True(HeldFor(name, HeldMs), "The name came free after a client left before its answer");
            AskedAndAnswered(name, asked);
            // The relay took its answer and left: the instance serves the next question too.
            AskedAndAnswered(name, asked);
            Assert.Equal(0, lost);
        }
        finally
        {
            channel.Stop();
        }
    }

    public enum Leaving
    {
        AtOnce,
        HalfAFrame,
        Silent,
    }

    [Theory]
    [InlineData(Leaving.AtOnce)]
    [InlineData(Leaving.HalfAFrame)]
    [InlineData(Leaving.Silent)]
    public void A_client_that_sends_no_whole_frame_frees_no_name_and_the_next_question_is_answered(Leaving leaving)
    {
        var name = NewName();
        var asked = new BlockingCollection<AskRequest>();
        var lost = 0;
        var channel = AskChannel.Start(name, Post, asked.Add, _ => Interlocked.Increment(ref lost), openFirst: true);
        try
        {
            using (var client = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs))
            {
                Assert.NotNull(client);
                switch (leaving)
                {
                    case Leaving.AtOnce:
                        client.Dispose();
                        break;
                    case Leaving.HalfAFrame:
                        client.Write("100\n{\"tool"u8);
                        client.Flush();
                        client.Dispose();
                        break;
                    case Leaving.Silent:
                        // Connected and silent the whole time the name is tried, then gone.
                        break;
                }

                Assert.True(HeldFor(name, HeldMs), "The name came free after a client that sent no whole frame");
            }

            AskedAndAnswered(name, asked);
            Assert.Empty(asked);
            Assert.Equal(0, lost);
        }
        finally
        {
            channel.Stop();
        }
    }

    /// <summary>
    /// A client that connected and left before the channel began to wait for it leaves the instance closing, which
    /// .NET cannot disconnect: the instance is disconnected by Windows and kept, and serves the next client. The
    /// moment cannot be hit in the channel by a test; this is the step the channel takes there.
    /// </summary>
    [Fact]
    public async Task A_client_that_left_before_the_wait_leaves_the_instance_kept_for_the_next()
    {
        var name = NewName();
        using var pipe = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());
        using (var gone = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs))
        {
            Assert.NotNull(gone);
        }

        Assert.False(AskChannel.Listen(pipe, CancellationToken.None));
        var waited = Task.Run(() => AskChannel.Listen(pipe, CancellationToken.None));
        using var next = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs);
        Assert.NotNull(next);
        Assert.True(await waited.WaitAsync(TimeSpan.FromMilliseconds(AtOnceMs)));
    }

    /// <summary>
    /// A client that takes the first byte of its answer and then neither reads nor leaves holds the thread until the
    /// read's limit, never longer: the instance is let go and the next client is served on it.
    /// </summary>
    [Fact]
    public void A_client_that_does_not_take_its_answer_is_let_go_and_the_next_is_served()
    {
        var name = NewName();
        var asked = new BlockingCollection<AskRequest>();
        var channel = AskChannel.Start(name, Post, asked.Add, _ => { }, openFirst: true);
        try
        {
            using var slow = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs);
            Assert.NotNull(slow);
            HookFrame.Write(slow, Encoding.UTF8.GetBytes(Question));
            Assert.True(asked.TryTake(out var request, AtOnceMs));
            request!.Answer(Answer);
            Assert.NotEqual(-1, slow.ReadByte());

            // The next client waits for the instance (the channel's limit of 2 s, with room for a busy computer).
            using var next = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs);
            Assert.NotNull(next);
            HookFrame.Write(next, Encoding.UTF8.GetBytes(Question));
            Assert.True(asked.TryTake(out var second, AtOnceMs));
            second!.Answer(Answer);
            Assert.Equal(Answer, Encoding.UTF8.GetString(HookFrame.Read(next, out _)!));
        }
        finally
        {
            channel.Stop();
        }
    }

    /// <summary>Stop ends the wait on a client that does not take its answer: the thread ends and gives the name up.</summary>
    [Fact]
    public void Stop_ends_the_wait_on_a_client_that_does_not_take_its_answer()
    {
        var name = NewName();
        var asked = new BlockingCollection<AskRequest>();
        var channel = AskChannel.Start(name, Post, asked.Add, _ => { }, openFirst: true);
        try
        {
            using var slow = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs);
            Assert.NotNull(slow);
            HookFrame.Write(slow, Encoding.UTF8.GetBytes(Question));
            Assert.True(asked.TryTake(out var request, AtOnceMs));
            request!.Answer(Answer);
            // The answer was written: its first byte is here, the rest is never read.
            Assert.NotEqual(-1, slow.ReadByte());

            channel.Stop();
            Assert.False(HeldFor(name, AtOnceMs), "The thread did not end at Stop");
        }
        finally
        {
            channel.Stop();
        }
    }

    /// <summary>
    /// The name held by another program when the pipe is opened again, with a pipe of one instance (every instance
    /// busy) or of more (refused): Claude Code is stopped at once, once.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(NamedPipeServerStream.MaxAllowedServerInstances)]
    public void A_name_another_program_holds_when_the_pipe_is_opened_again_stops_Claude_Code_at_once(int instances)
    {
        var name = NewName();
        using var holder = new NamedPipeServerStream(name, PipeDirection.InOut, instances, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        var lost = 0;
        using var told = new ManualResetEventSlim();
        // The thread opens the pipe itself, as it opens it again after a failure, and finds the name held.
        var channel = AskChannel.Start(name, Post, _ => { }, _ =>
        {
            Interlocked.Increment(ref lost);
            told.Set();
        }, openFirst: false);
        try
        {
            Assert.True(told.Wait(AtOnceMs), "A held name was not said at once");
            // Nothing tries again: one call, and the holder's pipe is the one there.
            Thread.Sleep(200);
            Assert.Equal(1, lost);
        }
        finally
        {
            channel.Stop();
        }
    }
}

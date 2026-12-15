using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using AxChatCloud.Core.Hooks;
using AxChatCloud.Core.Streaming;
using AxKit.Core;
using Microsoft.Win32.SafeHandles;

namespace AxChatCloud.Tests;

/// <summary>
/// The window's end of the questions' pipe (docs/axChatCloud/stream-mode.md SM-7.3), served on a pipe of the test's
/// own, with the window as a queue of the questions it was handed. What it must hold: nothing a client does frees the
/// pipe's name, which is in the environment of every program Claude Code starts; after any client the next question
/// is still served and its answer comes back; a name another program holds stops Claude Code at once.
/// </summary>
public sealed class AskChannelTests
{
    internal const string Question = """{"tool_name":"Write","input":{"file_path":"a.txt","content":"hi"},"tool_use_id":"toolu_1"}""";

    internal const string Answer = """{"behavior":"deny","message":"no"}""";

    /// <summary>How long a test looks for the name to come free: many times the channel's pause after a failure (50 ms).</summary>
    private const int HeldMs = 1000;

    /// <summary>
    /// The most a test waits for a step that happens at once. A step that works ends the wait, so only a failure
    /// takes this long. Not two seconds: the test's stand-in for the window and the relay's own steps run on the
    /// thread pool, which a busy run of every test at once (GitHub's runner, 4 processors) keeps waiting.
    /// </summary>
    internal const int AtOnceMs = 30_000;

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
        using var pipe = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, UserPipe.Security());
        using (var gone = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs))
        {
            Assert.NotNull(gone);
        }

        Assert.False(AskChannel.Listen(pipe));
        var waited = Task.Run(() => AskChannel.Listen(pipe));
        using var next = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs);
        Assert.NotNull(next);
        Assert.True(await waited.WaitAsync(TimeSpan.FromMilliseconds(AtOnceMs)));
    }

    /// <summary>
    /// The window's own start of the pipe: its name carries this process, by its id and creation time, to which the
    /// relay holds the pipe, a question goes through the relay's check of the server, and the pipe's access list
    /// denies the network.
    /// </summary>
    [Fact]
    public void The_window_s_pipe_names_this_process_and_denies_the_network()
    {
        var asked = new BlockingCollection<AskRequest>();
        var channel = AskChannel.Start(Post, asked.Add, _ => { });
        Assert.NotNull(channel);
        try
        {
            Assert.True(HookFrame.TryParseVariable(channel!.VariableValue, AskRelay.PipePrefix, out var name, out var server));
            Assert.Equal((uint)Environment.ProcessId, server!.ProcessId);
            Assert.Equal(AskRelay.CreatedAt((uint)Environment.ProcessId), server.Created);
            using (var client = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs))
            {
                Assert.NotNull(client);
                var network = new SecurityIdentifier(WellKnownSidType.NetworkSid, null);
                var rules = client!.GetAccessControl().GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<PipeAccessRule>();
                Assert.Contains(rules, rule => rule.AccessControlType == AccessControlType.Deny && network.Equals(rule.IdentityReference));
            }

            AskedAndAnswered(name, asked);
        }
        finally
        {
            channel?.Stop();
        }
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
    /// Stop ends the wait for a client, a call on the pipe that Windows ends: the thread ends and gives the name up.
    /// The test stops the thread once it is marked as in its call, so that Windows' cancel ends the call, not the look
    /// at the token before it; without that cancel the thread waits on and the name stays held. It holds the
    /// behaviour, which an asynchronous wait under the token had as well (it passes on that code); the test of the
    /// unread write and the busy-pool test hold the change.
    /// </summary>
    [Fact]
    public void Stop_ends_the_wait_for_a_client()
    {
        var name = NewName();
        var channel = AskChannel.Start(name, Post, _ => { }, _ => { }, openFirst: true);
        try
        {
            Assert.True(SpinWait.SpinUntil(() => channel.InCall, AtOnceMs), "The thread did not begin to wait for a client");
            channel.Stop();
            Assert.False(HeldFor(name, AtOnceMs), "The thread did not end at Stop");
        }
        finally
        {
            channel.Stop();
        }
    }

    /// <summary>
    /// Stop ends the write of an answer many times the pipe's buffer to a client that reads none of it, a call on the
    /// pipe that Windows ends: the thread ends and gives the name up. The test stops the thread once it is marked as
    /// in its call and the first bytes of the answer have reached the client, so that the write has begun.
    /// </summary>
    [Fact]
    public void Stop_ends_the_write_of_an_answer_its_client_never_reads()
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
            request!.Answer("\"" + new string('x', 1_000_000) + "\"");
            Assert.True(SpinWait.SpinUntil(() => channel.InCall && Waiting(slow!) > 0, AtOnceMs), "The thread did not begin to write the answer");
            channel.Stop();
            Assert.False(HeldFor(name, AtOnceMs), "The thread did not end at Stop");
        }
        finally
        {
            channel.Stop();
        }
    }

    /// <summary>
    /// A client that sends its frame one byte at a time and never a whole one is dropped at the read's limit (here a
    /// short one of the test's own), and the next question is served on the same instance.
    /// </summary>
    [Fact]
    public void A_client_that_sends_a_byte_at_a_time_is_dropped_at_the_limit_and_the_next_question_is_answered()
    {
        var name = NewName();
        var asked = new BlockingCollection<AskRequest>();
        var channel = AskChannel.Start(name, Post, asked.Add, _ => { }, openFirst: true, readLimitMs: 1000);
        try
        {
            using (var trickle = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs))
            {
                Assert.NotNull(trickle);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var letGo = false;
                try
                {
                    // A length, then the body a byte at a time, some five seconds of it against the limit of one; the
                    // write fails once the channel has let the client go.
                    foreach (var one in "1000\n"u8.ToArray().Concat(Enumerable.Repeat((byte)'x', 999)))
                    {
                        trickle!.WriteByte(one);
                        trickle.Flush();
                        Thread.Sleep(5);
                        if (clock.ElapsedMilliseconds > AtOnceMs)
                        {
                            break;
                        }
                    }
                }
                catch (IOException)
                {
                    letGo = true;
                }

                Assert.True(letGo, $"The client was not let go while it sent ({clock.ElapsedMilliseconds} ms)");
            }

            AskedAndAnswered(name, asked);
            Assert.Empty(asked);
        }
        finally
        {
            channel.Stop();
        }
    }

    /// <summary>
    /// The read's limit holds while bytes keep coming: a read that takes a byte at a time from a client that has a
    /// megabyte waiting, never an empty pipe, ends at its limit with most of it unread. A limit looked at only when the
    /// pipe is empty would read it all.
    /// </summary>
    [Fact]
    public void The_read_s_limit_holds_while_bytes_keep_coming()
    {
        var name = NewName();
        const int Sent = 1_000_000;
        using var pipe = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 65_536, 65_536, UserPipe.Security());
        using var done = new ManualResetEventSlim();
        var client = new Thread(() =>
        {
            try
            {
                using var sender = UserPipe.Connect(name, PipeDirection.InOut, AtOnceMs);
                sender!.Write(new byte[Sent]);
                done.Wait(AtOnceMs);
            }
            catch (Exception)
            {
                // The server's end closed before all was read; never out of the thread, which would end the test process.
            }
        }) { IsBackground = true };
        client.Start();
        pipe.WaitForConnection();
        using var stop = new CancellationTokenSource();
        var read = new TimedPipeRead(pipe, stop.Token, Environment.TickCount64 + 100, 1);
        var count = 0;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            Assert.Throws<IOException>(() =>
            {
                while (count < Sent && read.ReadByte() >= 0)
                {
                    count++;
                }
            });
        }
        finally
        {
            done.Set();
            pipe.Dispose();
        }

        Assert.True(count < Sent, $"All {Sent} bytes were read, in {clock.ElapsedMilliseconds} ms, past the limit of 100 ms");
        Assert.True(client.Join(AtOnceMs), "The client did not end");
    }

    /// <summary>The bytes waiting at a pipe's end, without taking them.</summary>
    private static int Waiting(PipeStream pipe) => PeekNamedPipe(pipe.SafePipeHandle, 0, 0, 0, out var waiting, 0) ? waiting : 0;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool PeekNamedPipe(SafePipeHandle pipe, nint buffer, int size, nint read, out int available, nint leftThisMessage);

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

/// <summary>Tests that take the thread pool's threads for their length: run alone, after the others.</summary>
[CollectionDefinition(nameof(AskPoolTaken), DisableParallelization = true)]
public sealed class AskPoolTaken;

/// <summary>The questions' pipe in a process whose thread pool and processors are all busy.</summary>
[Collection(nameof(AskPoolTaken))]
public sealed class AskChannelStarvedTests
{
    /// <summary>
    /// The most a question and its answer may take here. On the pipe's own thread they took 30 to 49 ms under this
    /// load on the 7-processor computer, so the bound is a hundred times that: the pipe's thread is woken by Windows
    /// a few times (the client's connection, a look every 20 ms, the answer), and under the busiest run of every test
    /// at once each wake waits a few of the scheduler's turns, tens of milliseconds, never seconds. A way through the
    /// pool took 6.8 to 34 s under this load, and once 118 ms (2026-12-14), since the pool adds no thread while the
    /// processors are busy: the test catches a return to the pool most times, not every time.
    /// </summary>
    private const int ThroughMs = 5000;

    /// <summary>
    /// A question reaches the window and its answer comes back at once while every thread of the pool spins and every
    /// processor is busy: the channel waits for its client, reads the question and writes the answer on its own
    /// thread, never on the pool. Twice as many pieces of work as processors spin on the pool for the test's length,
    /// which keeps every processor of the computer busy for about a second when the test passes (up to 30 s when it
    /// fails), and other test processes of the run are slowed for that time. The window's posting runs the question
    /// on the pipe's thread, where the test answers it at once; the client is a thread of the test's own.
    /// </summary>
    [Fact]
    public void A_question_and_its_answer_go_through_while_the_thread_pool_and_the_processors_are_busy()
    {
        var name = AskRelay.NewPipeName(UserPipe.User().Value);
        var busy = 1;
        byte[]? answer = null;
        long tookMs = -1;
        string? failed = null;
        AskChannel? channel = null;
        try
        {
            for (var i = 0; i < 2 * Environment.ProcessorCount; i++)
            {
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    while (Volatile.Read(ref busy) == 1)
                    {
                    }
                });
            }

            // The spinning pieces have taken the pool's threads.
            Thread.Sleep(500);
            channel = AskChannel.Start(name, action =>
            {
                action();
                return true;
            }, request => request.Answer(AskChannelTests.Answer), _ => { }, openFirst: true);
            var client = new Thread(() =>
            {
                try
                {
                    using var pipe = UserPipe.Connect(name, PipeDirection.InOut, AskChannelTests.AtOnceMs);
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    HookFrame.Write(pipe!, Encoding.UTF8.GetBytes(AskChannelTests.Question));
                    answer = HookFrame.Read(pipe!, out _);
                    tookMs = clock.ElapsedMilliseconds;
                }
                catch (Exception ex)
                {
                    // Never out of the thread, which would end the test process: the assertions below say it.
                    failed = ex.GetType().Name;
                }
            }) { IsBackground = true };
            client.Start();
            Assert.True(client.Join(AskChannelTests.AtOnceMs), "The answer did not come back while the pool was busy");
            Assert.True(failed is null, "The client failed: " + failed);
        }
        finally
        {
            Volatile.Write(ref busy, 0);
            channel?.Stop();
        }

        Assert.Equal(AskChannelTests.Answer, Encoding.UTF8.GetString(answer!));
        Assert.True(tookMs <= ThroughMs, $"The question and its answer took {tookMs} ms while the pool was busy");
    }
}

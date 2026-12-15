using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using AxChatCloud.Core.Hooks;
using AxKit.Core;
using Microsoft.Win32.SafeHandles;

namespace AxChatCloud.Core.Streaming;

/// <summary>One question of Claude Code's that waits on the window's pipe for the user's answer.</summary>
public sealed class AskRequest(AskChannel source, byte[] question)
{
    private readonly ManualResetEventSlim _decided = new();
    private byte[]? _answer;

    /// <summary>The pipe the question came on: a question of a pipe the window has stopped is no longer the window's to ask.</summary>
    public AskChannel Source { get; } = source;

    /// <summary>The question as Claude Code wrote it for its permission tool.</summary>
    public byte[] Question { get; } = question;

    /// <summary>The answer the relay passes on to Claude Code; given once, on the window's thread.</summary>
    public void Answer(string json)
    {
        _answer = Encoding.UTF8.GetBytes(json);
        _decided.Set();
    }

    /// <summary>The pipe's thread waits here for the answer, however long the user takes; the wait is cancelled when the pipe is stopped.</summary>
    public byte[] Wait(CancellationToken stopped)
    {
        _decided.Wait(stopped);
        return _answer ?? [];
    }
}

/// <summary>
/// The window's end of the questions' pipe (docs/axChatCloud/stream-mode.md SM-7.3): one named pipe for one start of
/// Claude Code over its stream, <c>AxKit-ask-&lt;process id&gt;-&lt;creation time&gt;-&lt;user SID&gt;-&lt;random&gt;</c>
/// with this process's id and creation time, for the current user alone and never over the network; the relay writes
/// only to a pipe of that name that this very process serves (<see cref="AskRelay.Connect"/>). A connection is one question of <c>AxKit.exe ask</c>, which Claude Code started as its
/// permission tool: the question's frame in (<see cref="HookFrame"/>; what is no frame is dropped), and the answer's
/// frame out once the user has answered, however long that takes. Who connects is not asked beyond the pipe's access
/// list (the maintainer's decision of 2026-12-02, bundle AX-11.13): a question is put to the user, who answers it.
/// The pipe's name is in the environment of everything Claude Code starts, so a client can be any program of this
/// account: one instance holds the name for the life of its Claude Code, and nothing a client does gives it up
/// (<see cref="Serve"/>); a program that holds the name when the pipe is opened stops Claude Code at once.
/// The pipe is synchronous, and every wait of a question's way waits on the pipe's own thread, never on the thread
/// pool, so that a question reaches the window however busy the process is: the wait for a client and the answer's
/// write are calls on the pipe (<see cref="InWait"/>), the question's frame and the client's leaving are looked for
/// (<see cref="TimedPipeRead"/>). The thread never touches the window: it reads, posts the question through the
/// window's own posting (false when the window is gone), and waits for the answer to write. <see cref="Stop"/> ends
/// every wait, the calls on the pipe through Windows, and the pipe, and does not wait for the thread's end: at most it
/// waits for the instant between the thread's mark and the start or end of its call (<see cref="EndWait"/>). A
/// question that waited then gets no answer, which the relay turns into a no. An answer larger than the pipe's buffer
/// that its client does not read holds the write, and the instance, until Stop: every later question of that Claude
/// Code is then answered no by the relay. No exception leaves the thread.
/// </summary>
public sealed class AskChannel
{
    /// <summary>How long one connection may take to send its question's frame.</summary>
    private const int ReadLimitMs = 2000;

    /// <summary>The pipe's buffers: a question of the usual size is written and read whole.</summary>
    private const int BufferBytes = 65_536;

    /// <summary>After this many failures in a row the thread gives up; Claude Code's questions are then answered no by the relay.</summary>
    private const int MostFailures = 20;

    private readonly Func<Action, bool> _post;
    private readonly Action<AskRequest> _asked;
    private readonly Action<AskChannel> _lost;
    private readonly string _name;
    private readonly CancellationTokenSource _cancel = new();

    /// <summary>How long one connection may take to send its question's frame: <see cref="ReadLimitMs"/>, or a test's own.</summary>
    private readonly int _readLimitMs;

    /// <summary>The pipe's thread as <see cref="EndWait"/> reaches it: Windows' handle of it and its managed id, set as it starts.</summary>
    private nint _threadHandle;

    private int _threadId;

    /// <summary>1 while the pipe's thread is in a call on the pipe that waits (<see cref="InWait"/>), else 0.</summary>
    private int _inWait;

    private AskChannel(Func<Action, bool> post, Action<AskRequest> asked, Action<AskChannel> lost, string name, int readLimitMs)
    {
        _post = post;
        _asked = asked;
        _lost = lost;
        _name = name;
        _readLimitMs = readLimitMs;
        VariableValue = name;
    }

    /// <summary>The value of <see cref="AskRelay.Variable"/> for the environment of the Claude Code this pipe is for.</summary>
    public string VariableValue { get; }

    /// <summary>
    /// Opens a new pipe with a new name and serves it on a thread of its own. The pipe exists when
    /// this returns, so that the first question finds it. Null, with one line in the log, when it could not be
    /// opened. <paramref name="post"/> runs an action on the window's thread, false when the window is gone:
    /// <paramref name="asked"/> gets each question there, and <paramref name="lost"/> is called there once when the
    /// pipe gives up for good.
    /// </summary>
    public static AskChannel? Start(Func<Action, bool> post, Action<AskRequest> asked, Action<AskChannel> lost)
    {
        try
        {
            // The name carries this process, its id and creation time: the relay writes only to a pipe it serves. A
            // creation time Windows does not give is an InvalidOperationException, below.
            return Start(AskRelay.NewPipeName(UserPipe.User().Value), post, asked, lost, openFirst: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // The exception's type alone: its message would name the pipe.
            Log.Info("Stream: the questions' pipe was not opened (" + ex.GetType().Name + ")");
            return null;
        }
    }

    /// <summary>
    /// As above on the name given (the tests' own), throwing where the pipe is not opened. With
    /// <paramref name="openFirst"/> false the thread opens the pipe itself, as it opens it again after a failure;
    /// <paramref name="readLimitMs"/> is a test's own limit of a frame's read.
    /// </summary>
    internal static AskChannel Start(string name, Func<Action, bool> post, Action<AskRequest> asked, Action<AskChannel> lost, bool openFirst, int readLimitMs = ReadLimitMs)
    {
        var channel = new AskChannel(post, asked, lost, name, readLimitMs);
        var pipe = openFirst ? channel.Open() : null;
        // Unsafe: the pipe serves the session for its life, never as a run through axKit Tools (AxKit.Core/ToolScope).
        new Thread(() => channel.Serve(pipe)) { IsBackground = true, Name = "AxKit questions" }.UnsafeStart();
        return channel;
    }

    /// <summary>
    /// The pipe closes with its Claude Code: every wait of the thread is ended, it closes the pipe and ends. Called on
    /// the window's thread, which does not wait for the thread's end, only, at most, for the instant between its mark
    /// and the start or end of its call on the pipe (<see cref="EndWait"/>).
    /// </summary>
    public void Stop() => _cancel.Cancel();

    /// <summary>Whether the pipe's thread is marked as in a call on the pipe (<see cref="InWait"/>): for a test that stops it there.</summary>
    internal bool InCall => Volatile.Read(ref _inWait) == 1;

    private NamedPipeServerStream Open()
    {
        // Outside call, pipe, Claude Code questions: the window's own named pipe, which only this Windows account may
        // open, where "AxKit.exe ask", started by Claude Code as its permission tool, writes a question and reads the
        // user's answer.
        return NamedPipeServerStreamAcl.Create(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, BufferBytes, BufferBytes, UserPipe.Security());
    }

    /// <summary>
    /// The pipe's thread. One instance of the pipe serves every connection in turn, so that the name is held for the
    /// life of its Claude Code: nothing a client does gives the instance up (a client that leaves before its frame,
    /// before its answer or before the wait began, one that sends half a frame, too much or nothing, one that never
    /// reads; an answer larger than the pipe's buffer that is never read holds it until Stop). A name another program holds when the pipe is opened stops Claude Code at once
    /// (<see cref="TellLost"/>). Only a fault of the pipe itself gives the instance up, and the pipe is opened again
    /// after a pause, in which the name is free: a pipe another program makes under it then is not served by this
    /// process, and the relay writes nothing to it and answers no. Every wait ends at <see cref="Stop"/>.
    /// </summary>
    private void Serve(NamedPipeServerStream? first)
    {
        NamedPipeServerStream? pipe = first;
        var failures = 0;
        _threadHandle = OpenThread(ThreadTerminate, false, GetCurrentThreadId());
        _threadId = Environment.CurrentManagedThreadId;
        if (_threadHandle == 0)
        {
            // Stop then cannot end a wait for a client: the thread and the name stay until a client comes or the
            // process ends, and a client that comes after Stop is dropped, which the relay answers no. The error's
            // number alone.
            Log.Error($"Stream: the questions' pipe cannot be ended by Stop while it waits for a client (OpenThread error {Marshal.GetLastPInvokeError()})");
        }

        try
        {
            // Stop ends the call on the pipe the thread waits in, from the thread that stops; let go before the
            // thread's handle is closed, which waits for an end under way.
            using var stopping = _cancel.Token.Register(EndWait);
            while (!_cancel.IsCancellationRequested)
            {
                try
                {
                    pipe ??= Open();
                    var serving = pipe;
                    if (!InWait(() => Listen(serving)))
                    {
                        continue;
                    }

                    Take(pipe);
                    pipe.Disconnect();
                    failures = 0;
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException { HResult: AllInstancesBusy })
                {
                    // The name is held by another program as the pipe is opened again (a pipe of one instance answers
                    // that every instance is busy, one of more instances refuses): it was the window's own and random,
                    // so whoever holds it would answer Claude Code's questions in the window's place. Claude Code is
                    // stopped at once. The exception's type alone: its message would name the pipe.
                    Log.Error("Stream: the questions' pipe is held by another program (" + ex.GetType().Name + ")");
                    TellLost();
                    return;
                }
                catch (Exception ex) when (ex is IOException or InvalidOperationException or ObjectDisposedException)
                {
                    // A pipe that broke, which no client causes: this instance is given up.
                    pipe?.Dispose();
                    pipe = null;
                    if (++failures > MostFailures)
                    {
                        Log.Error($"Stream: the questions' pipe gave up after {failures} failures in a row ({ex.GetType().Name})");
                        TellLost();
                        return;
                    }

                    _cancel.Token.WaitHandle.WaitOne(Math.Min(2000, 50 * failures));
                }
            }
        }
        catch (Exception ex)
        {
            // The type and the place, never the message: it could quote what a question carried.
            Log.Error($"Stream: the questions' pipe ended on {ex.GetType().Name}\n{ex.StackTrace}");
            TellLost();
        }
        finally
        {
            pipe?.Dispose();
            CloseHandle(_threadHandle);
        }
    }

    /// <summary>
    /// One connection: the question's frame read within its time, the question posted to the window, and the answer
    /// written when it comes. The pipe's name is in the environment of everything Claude Code starts, so a command it
    /// runs can connect and put a question of its own to the user, as it could always start the relay itself with
    /// that environment (docs/axChatCloud/stream-mode.md SM-7.3): the question is the user's to answer, and a check
    /// that the other end is this same program file would prove nothing more.
    /// </summary>
    private void Take(NamedPipeServerStream pipe)
    {
        var question = HookFrame.Read(new TimedPipeRead(pipe, _cancel.Token, Environment.TickCount64 + _readLimitMs, BufferBytes), out var fault);
        if (question is null)
        {
            // No frame, a question over the limit, or a connection that broke or took too long: no answer.
            Log.Info($"Stream: the questions' pipe dropped a connection ({fault})");
            return;
        }

        var request = new AskRequest(this, question);
        if (!_post(() => _asked(request)))
        {
            // The window is gone: no answer, and the relay says no.
            return;
        }

        var answer = request.Wait(_cancel.Token);
        try
        {
            // A client that does not read an answer larger than the pipe's buffer holds the write, and the instance,
            // until Stop: every later question of this Claude Code finds no instance, and the relay answers it no.
            // The frame is made inside the mark, so a Stop that comes then waits that long (EndWait).
            InWait(() =>
            {
                HookFrame.Write(pipe, answer);
                return true;
            });
            // The relay reads its answer and then closes its end, which ends this read. A client that does neither is
            // let go at the read's limit or at Stop, and the disconnect drops what it left unread.
            new TimedPipeRead(pipe, _cancel.Token, Environment.TickCount64 + _readLimitMs, 1).ReadByte();
        }
        catch (IOException)
        {
            // The relay has gone, or did not take its answer in time: its Claude Code gets no answer, which the relay
            // turns into a no. The instance is kept and disconnected like any other, so that the name stays held.
        }
    }

    /// <summary>
    /// One call on the pipe that waits (the wait for a client, the answer's write), synchronous on the pipe's thread
    /// and ended by <see cref="Stop"/> through Windows (<see cref="EndWait"/>). The thread is marked as in the call
    /// before it looks at the token, and Stop cancels the token before it looks at the mark, so that either the
    /// thread sees the Stop and does not begin the call, or Stop finds it marked and ends the call.
    /// </summary>
    private bool InWait(Func<bool> call)
    {
        Interlocked.Exchange(ref _inWait, 1);
        try
        {
            _cancel.Token.ThrowIfCancellationRequested();
            return call();
        }
        finally
        {
            Volatile.Write(ref _inWait, 0);
        }
    }

    /// <summary>
    /// Stop's end of the call on the pipe the thread waits in (Windows' CancelSynchronousIo), which then ends with an
    /// exception the thread takes as its end; as <c>AxKit.Core/ProcessRun</c> ends its reads. A cancel that comes
    /// just as the thread begins or leaves the call finds nothing, so it is tried again until it lands or the thread
    /// is out of the call; while the thread is in no such call nothing is tried: it waits under the token, or looks at
    /// it before its next call. Never on the pipe's thread itself: a Stop before the thread registered calls this at
    /// once, there, and the thread sees the token before its first call.
    /// </summary>
    private void EndWait()
    {
        if (Environment.CurrentManagedThreadId == _threadId)
        {
            return;
        }

        var spin = default(SpinWait);
        while (Volatile.Read(ref _inWait) == 1 && !CancelSynchronousIo(_threadHandle))
        {
            if (Marshal.GetLastPInvokeError() != ErrorNotFound)
            {
                // The thread cannot be reached (no handle): trying again would not change that.
                return;
            }

            spin.SpinOnce();
        }
    }

    /// <summary>The error of a pipe opened under a name whose every instance is taken (ERROR_PIPE_BUSY): another program holds it.</summary>
    private const int AllInstancesBusy = unchecked((int)0x800700E7);

    /// <summary>The error of a pipe whose client connected and left before the wait for it began (ERROR_NO_DATA).</summary>
    private const int ClosingBeforeTheWait = unchecked((int)0x800700E8);

    /// <summary>
    /// Waits for the next client on the instance: true when one is connected. A client that connected and left
    /// before the wait began leaves the instance closing, which .NET cannot disconnect since it never saw it connected
    /// (ERROR_NO_DATA): Windows disconnects it, and the instance is kept, false. Any other fault throws.
    /// </summary>
    internal static bool Listen(NamedPipeServerStream pipe)
    {
        try
        {
            pipe.WaitForConnection();
            return true;
        }
        catch (IOException ex) when (ex.HResult == ClosingBeforeTheWait)
        {
            if (!DisconnectNamedPipe(pipe.SafePipeHandle))
            {
                throw;
            }

            return false;
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DisconnectNamedPipe(SafePipeHandle pipe);

    /// <summary>The access right CancelSynchronousIo needs on the thread's handle.</summary>
    private const int ThreadTerminate = 0x0001;

    /// <summary>CancelSynchronousIo's answer when the thread waits in no synchronous call.</summary>
    private const int ErrorNotFound = 1168;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenThread(int access, bool inheritHandle, int threadId);

    [DllImport("kernel32.dll")]
    private static extern int GetCurrentThreadId();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CancelSynchronousIo(nint thread);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    /// <summary>The window is told, on its thread, that this pipe serves no more; nothing when the window is gone or the pipe was stopped.</summary>
    private void TellLost()
    {
        if (_cancel.IsCancellationRequested)
        {
            return;
        }

        _post(() => _lost(this));
    }
}

/// <summary>
/// A pipe as <see cref="HookFrame.Read"/> reads it, within a time: the pipe is looked at without taking anything from
/// it (PeekNamedPipe) until bytes are in it, which are then read at once, so that the thread never waits in a read of
/// a client that sends nothing or stops half way, a wait nothing could end on a synchronous pipe. At the time's end
/// or at Stop the read ends as a broken stream does (an <see cref="IOException"/>); a client that has left, with
/// nothing of it left in the pipe, ends it as a stream's end does. The looks wait on the reading thread, never on the
/// thread pool. What the pipe holds is taken in pieces of the buffer's size and handed on from there, since the
/// frame's reader asks for its header a byte at a time. For the pipe of Claude Code's questions (<see cref="AskChannel"/>).
/// </summary>
internal sealed class TimedPipeRead(PipeStream pipe, CancellationToken stopped, long untilTick, int bufferBytes) : Stream
{
    /// <summary>How long the thread waits between two looks at a pipe that holds nothing yet.</summary>
    private const int LookMs = 20;

    private readonly byte[] _taken = new byte[bufferBytes];
    private int _next;
    private int _end;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_next == _end)
        {
            _end = Take();
            _next = 0;
        }

        var given = Math.Min(count, _end - _next);
        Array.Copy(_taken, _next, buffer, offset, given);
        _next += given;
        return given;
    }

    /// <summary>
    /// What the pipe holds, up to the buffer's size, once it holds something; 0 when the client has left and nothing
    /// is left. The clock is looked at before every look at the pipe, so that a client that keeps bytes coming cannot
    /// carry the read past its time.
    /// </summary>
    private int Take()
    {
        while (true)
        {
            if (stopped.IsCancellationRequested)
            {
                throw new IOException("The pipe was stopped.");
            }

            var left = untilTick - Environment.TickCount64;
            if (left <= 0)
            {
                throw new IOException("The frame was not sent in time.");
            }

            if (!PeekNamedPipe(pipe.SafePipeHandle, 0, 0, 0, out var waiting, 0))
            {
                // The client has left, and nothing it wrote is left: the stream's end.
                return 0;
            }

            if (waiting > 0)
            {
                // The bytes are there: the read gives them at once.
                return pipe.Read(_taken, 0, Math.Min(waiting, _taken.Length));
            }

            stopped.WaitHandle.WaitOne((int)Math.Min(left, LookMs));
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool PeekNamedPipe(SafePipeHandle pipe, nint buffer, int size, nint read, out int available, nint leftThisMessage);

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

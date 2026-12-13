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
/// The thread never touches the window: it reads, posts the question through the window's own posting (false when
/// the window is gone), and waits for the answer to write. <see cref="Stop"/> ends every wait and the pipe at once
/// and never waits for the thread; a question that waited then gets no answer, which the relay turns into a no. Not
/// ended by it: the write of an answer larger than the pipe's buffer to a client that never reads, which holds the
/// thread, and the name, until that client leaves. No exception leaves the thread.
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

    private AskChannel(Func<Action, bool> post, Action<AskRequest> asked, Action<AskChannel> lost, string name)
    {
        _post = post;
        _asked = asked;
        _lost = lost;
        _name = name;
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
    /// <paramref name="openFirst"/> false the thread opens the pipe itself, as it opens it again after a failure.
    /// </summary>
    internal static AskChannel Start(string name, Func<Action, bool> post, Action<AskRequest> asked, Action<AskChannel> lost, bool openFirst)
    {
        var channel = new AskChannel(post, asked, lost, name);
        var pipe = openFirst ? channel.Open() : null;
        // Unsafe: the pipe serves the session for its life, never as a run through axKit Tools (AxKit.Core/ToolScope).
        new Thread(() => channel.Serve(pipe)) { IsBackground = true, Name = "AxKit questions" }.UnsafeStart();
        return channel;
    }

    /// <summary>The pipe closes with its Claude Code: every wait of the thread is cancelled, it closes the pipe and ends. Called on the window's thread, which never waits for it.</summary>
    public void Stop() => _cancel.Cancel();

    private NamedPipeServerStream Open()
    {
        // Outside call, pipe, Claude Code questions: the window's own named pipe, which only this Windows account may
        // open, where "AxKit.exe ask", started by Claude Code as its permission tool, writes a question and reads the
        // user's answer.
        return NamedPipeServerStreamAcl.Create(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, BufferBytes, BufferBytes, UserPipe.Security());
    }

    /// <summary>
    /// The pipe's thread. One instance of the pipe serves every connection in turn, so that the name is held for the
    /// life of its Claude Code: nothing a client does gives the instance up (a client that leaves before its frame,
    /// before its answer or before the wait began, one that sends half a frame, too much or nothing, one that never
    /// reads). A name another program holds when the pipe is opened stops Claude Code at once
    /// (<see cref="TellLost"/>). Only a fault of the pipe itself gives the instance up, and the pipe is opened again
    /// after a pause, in which the name is free: a pipe another program makes under it then is not served by this
    /// process, and the relay writes nothing to it and answers no. Every wait and read is under the token
    /// <see cref="Stop"/> cancels.
    /// </summary>
    private void Serve(NamedPipeServerStream? first)
    {
        NamedPipeServerStream? pipe = first;
        var failures = 0;
        try
        {
            while (!_cancel.IsCancellationRequested)
            {
                try
                {
                    pipe ??= Open();
                    if (!Listen(pipe, _cancel.Token))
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
        byte[]? question;
        using (var limit = CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token))
        {
            limit.CancelAfter(ReadLimitMs);
            question = HookFrame.Read(new TimedPipeRead(pipe, limit.Token, BufferBytes), out var fault);
            if (question is null)
            {
                // No frame, a question over the limit, or a connection that broke or took too long: no answer.
                Log.Info($"Stream: the questions' pipe dropped a connection ({fault})");
                return;
            }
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
            HookFrame.Write(pipe, answer);
            // The relay reads its answer and then closes its end, which ends this read. A client that does neither is
            // let go at the read's limit or at Stop, and the disconnect drops what it left unread.
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token);
            limit.CancelAfter(ReadLimitMs);
            new TimedPipeRead(pipe, limit.Token, 1).ReadByte();
        }
        catch (IOException)
        {
            // The relay has gone, or did not take its answer in time: its Claude Code gets no answer, which the relay
            // turns into a no. The instance is kept and disconnected like any other, so that the name stays held.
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
    internal static bool Listen(NamedPipeServerStream pipe, CancellationToken stopped)
    {
        try
        {
            pipe.WaitForConnectionAsync(stopped).GetAwaiter().GetResult();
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
/// A pipe as <see cref="HookFrame.Read"/> reads it, every read under a token: a client that connects and sends
/// nothing, or stops half way, holds the pipe only until the token is cancelled, and the read then ends as a
/// broken stream does. What the pipe holds is taken in pieces of the buffer's size and handed on from there:
/// the frame's reader asks for its header a byte at a time, and each read of this pipe is a round trip through
/// the thread pool, some seventy of them for one frame without the buffer. Measured on 2026-11-15 with every
/// processor busy: 4 to 5 s for one frame a byte at a time, 50 to 70 ms through the buffer. For the pipe of Claude
/// Code's questions (<see cref="AskChannel"/>).
/// </summary>
internal sealed class TimedPipeRead(PipeStream pipe, CancellationToken token, int bufferBytes) : Stream
{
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
            try
            {
                _end = pipe.ReadAsync(_taken.AsMemory(), token).AsTask().GetAwaiter().GetResult();
                _next = 0;
            }
            catch (OperationCanceledException)
            {
                throw new IOException("The frame was not sent in time.");
            }
        }

        var given = Math.Min(count, _end - _next);
        Array.Copy(_taken, _next, buffer, offset, given);
        _next += given;
        return given;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

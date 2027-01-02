using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Forms;

/// <summary>
/// A window's end of axKit Tools (docs/axKit/mcp.md MC-6.2 to MC-6.5): one pipe per window,
/// <c>AxKit-mcp-&lt;user SID&gt;-&lt;random&gt;</c>, for the current user alone and never over the network. A connection is
/// one request: the window reads one line, checks that its own app's door is open (<see cref="AxKitForm.ToolsDoor"/>),
/// and answers the line on its own thread: <c>hello</c> (the app and the title), <c>state</c>, <c>list</c>,
/// <c>text</c>, <c>commands</c>, <c>said</c>, or <c>run</c>, a command of the window's list run as its menu item would
/// while the app's control is on (MC-7), or <c>app</c>, a typed data tool of the window's app answered by its own code
/// (MC-8); nothing here types a key or answers a notice. A standard app's window serves its pipe from its first show;
/// a sensitive app's window (<see cref="App.Sensitive"/>) only while the user has its door open, started when the door
/// opens and stopped when it closes (<see cref="Stop"/>).
/// </summary>
internal sealed class McpChannel
{
    /// <summary>The start of every window's pipe name for this user: the broker lists the pipes by it.</summary>
    public static string Prefix => $"AxKit-mcp-{UserPipe.User().Value}-";

    /// <summary>The longest text a read gives (MC-3.5): 1 MB of characters.</summary>
    public const int MaxText = 1_000_000;

    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>A run's answer (MC-7.1) without the parts that do not apply.</summary>
    private static readonly JsonSerializerOptions RunAnswer = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    private readonly AxKitForm _form;
    // A test run's windows carry the run's mark, so that only the run's broker finds them (McpPipeName).
    private readonly string _name = Prefix + McpPipeName.Suffix(AppPaths.RunMark, Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)));

    /// <summary>What the window announced lately, the last 50, taken by <c>said</c>; recorded only from the first call answered while the access is on, so that nothing said before any access is handed over.</summary>
    private readonly Queue<(DateTime At, string Text)> _said = new();
    private readonly object _gate = new();
    private volatile bool _recording;

    /// <summary>What the window says while a run's answer waits for it (MC-7.1), null between runs; and when it last said something.</summary>
    private List<string>? _heard;
    private long _lastHeardTick;

    /// <summary>How long a request may wait for the window's thread before the call is refused: a busy or hung window never holds the pipe for good.</summary>
    private static readonly TimeSpan WindowWait = TimeSpan.FromSeconds(10);

    /// <summary>Stops the pipe for good (<see cref="Stop"/>): the wait for a connection ends, and the pipe's thread with it.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>When this pipe was started: a sensitive window's door opened then, and nothing it said before is handed over (security rule SR-34).</summary>
    private readonly DateTime _startedUtc = DateTime.UtcNow;

    private McpChannel(AxKitForm form)
    {
        _form = form;
        Announcer.Raised += Heard;
    }

    /// <summary>What the window says, kept for <c>said</c> and for a run's answer while the pipe answers calls.</summary>
    private void Heard(string text, bool _)
    {
        // Nothing said while a notice withheld from axKit Tools is open (About, Licence, its text read again), nor while
        // the window holds a place in axKit's own folders (MC-7.0a): what it says there is never handed over later.
        if (!_recording || _form.WithholdsFromAxKitTools || _form.OnAxKitPlaceAsWritten)
        {
            return;
        }

        lock (_gate)
        {
            if (_heard is { } heard)
            {
                heard.Add(text);
                _lastHeardTick = Environment.TickCount64;
            }

            _said.Enqueue((DateTime.UtcNow, text));
            while (_said.Count > 50)
            {
                _said.Dequeue();
            }
        }
    }

    /// <summary>
    /// Starts the window's pipe. The door is asked at each connection, so a standard app's pipe is there either way and
    /// answers nothing while its door is closed; a sensitive app's window calls this only as the user opens its door.
    /// </summary>
    public static McpChannel Start(AxKitForm form)
    {
        var channel = new McpChannel(form);
        var thread = new Thread(channel.Serve) { IsBackground = true, Name = "AxKit MCP" };
        thread.Start();
        return channel;
    }

    /// <summary>
    /// Stops the pipe for good, as a sensitive window's door closes: nothing more is kept of what the window says, what
    /// was kept is dropped, and the pipe is closed, so that no program finds the window any more. A request already
    /// read is answered by the door's state, which is closed by then.
    /// </summary>
    public void Stop()
    {
        Announcer.Raised -= Heard;
        DropSaid();
        _stop.Cancel();
    }

    /// <summary>
    /// What the window said is dropped and no more is kept until a call is answered again (security rule SR-34): as a door closes, as
    /// the pipe refuses the window for a place in axKit's own folders, and as the window comes to such a place
    /// (<c>AxKitForm.PlacesChanged</c>, MC-7.0a).
    /// </summary>
    public void DropSaid()
    {
        _recording = false;
        lock (_gate)
        {
            _said.Clear();
        }
    }

    /// <summary>How long one connection may take to send its request.</summary>
    private const int ReadLimitMs = 2000;

    /// <summary>
    /// The pipe's thread. One instance of the pipe serves every connection in turn for the window's life, so that the name is never free between two requests for another program to take; a
    /// connection that fails gives the instance up, and the pipe is made again after a pause.
    /// </summary>
    private void Serve()
    {
        NamedPipeServerStream? pipe = null;
        var failures = 0;
        try
        {
            while (!_form.IsDisposed && !_stop.IsCancellationRequested)
            {
                try
                {
                    // Outside call, pipe, axKit Tools: the window's own named pipe, which only this Windows account may open,
                    // where the MCP server asks the window what it shows while its app's door of axKit Tools is open.
                    pipe ??= NamedPipeServerStreamAcl.Create(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());
                    // Cancelled by Stop, as a sensitive window's door closes.
                    pipe.WaitForConnectionAsync(_stop.Token).GetAwaiter().GetResult();
                    failures = 0;
                    try
                    {
                        Answer(pipe);
                    }
                    catch (IOException)
                    {
                        // The client left before it sent a whole line or read its answer: the instance is kept and
                        // disconnected like any other, so that the name stays held.
                    }

                    pipe.Disconnect();
                }
                catch (OperationCanceledException) when (_stop.IsCancellationRequested)
                {
                    // The door closed (Stop): the pipe goes, and no program finds the window any more.
                    return;
                }
                catch (UnauthorizedAccessException ex)
                {
                    // The name taken by another program first: this window serves no pipe; the window goes on.
                    Log.Error("The pipe of axKit Tools was not opened: its name is held by another program", ex);
                    return;
                }
                catch (Exception ex)
                {
                    // Never out of this thread: an exception escaping a background thread ends the process, and the
                    // window with it (an editor's unsaved text). The pipe is made again after a pause.
                    if (ex is not (IOException or ObjectDisposedException))
                    {
                        Log.Error("The pipe of axKit Tools failed", ex);
                    }

                    pipe?.Dispose();
                    pipe = null;
                    if (_form.IsDisposed || _stop.IsCancellationRequested)
                    {
                        return;
                    }

                    if (++failures > 20)
                    {
                        // One line when the pipe gives up, a name another program holds (pipe busy) among the causes.
                        Log.Error($"The pipe of axKit Tools gave up after {failures} failures in a row ({ex.GetType().Name}): this window serves no pipe");
                        return;
                    }

                    Thread.Sleep(Math.Min(2000, 50 * failures));
                }
            }
        }
        finally
        {
            pipe?.Dispose();
        }
    }

    /// <summary>What a window that is not shown answers every request with, the broker's <c>hello</c> included (MC-6.2).</summary>
    internal const string HiddenWindow = "This window is hidden until its user brings it up. Nothing was read or done.";

    /// <summary>
    /// One connection: one request read within <see cref="ReadLimitMs"/> (otherwise a client that connects and sends
    /// nothing would hold the window's single instance for good), then the call's line in the log of axKit Tools (MC-6.6),
    /// and then the answer: every request but the broker's <c>hello</c>, a refusal too, with the program at the
    /// pipe's other end as Windows names it (<see cref="McpAudit.Asker"/>). The line comes before the answer, so that
    /// a client that never reads it cannot keep it out. The window writes it, since the window is what answers
    /// whoever connects; were the broker to write it, a program that connected to the pipe itself would leave no
    /// line. Who connects is not asked beyond the pipe's access list (MC-6.3): each app's door is the permission, the
    /// account's boundary is Windows', and a program of the same account at Medium integrity or above is outside the
    /// threat model (bundle AX-11.13).
    /// </summary>
    private void Answer(NamedPipeServerStream pipe)
    {
        using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
        using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true };
        string? line;
        try
        {
            // Security rule SR-31: A request on an axKit pipe is at most 64 KB.
            using var limit = new CancellationTokenSource(ReadLimitMs);
            line = UserPipe.ReadLine(reader, limit.Token);
        }
        catch (OperationCanceledException)
        {
            Log.Info("The pipe of axKit Tools let go of a connection that sent no request in time");
            return;
        }

        if (line is null)
        {
            return;
        }

        var space = line.IndexOf(' ');
        var verb = space < 0 ? line : line[..space];
        var argument = space < 0 ? string.Empty : line[(space + 1)..];
        var answer = AnswerTo(verb, argument);
        // Security rule SR-32: The log of axKit Tools writes a line for every call.
        // The line first: the window acted, whether or not the client reads the answer. A sensitive window's refusal
        // by its kind alone: its sentence can quote the title of the notice the window shows.
        if (verb != "hello")
        {
            var (client, tool, result) = McpAudit.OfRequest(verb, argument, answer, _form.Sensitive);
            McpAudit.Write(client, McpAudit.Asker(UserPipe.ClientOf(pipe)), tool, argument, result);
        }

        writer.WriteLine(answer);
        try
        {
            // The answer read before the instance is disconnected, which would drop what is unread.
            pipe.WaitForPipeDrain();
        }
        catch (IOException)
        {
            // The client read it and has gone already.
        }
    }

    /// <summary>
    /// The window's door read for this call (<see cref="AxKitForm.ToolsDoor"/>), here on the pipe's thread, the one
    /// place of the channel that reads it; when the window's title says another state (docs/axKit/SPEC.md AX-9.6), the
    /// window is asked to set its title again (<see cref="AxKitForm.TitleFollowsCall"/>, never below the door this
    /// call is answered by), posted, never waited for. A call that then goes to the window's thread
    /// (<see cref="OnWindow{T}"/>, a run, a field, a draft, an app's tool) is queued behind it there, so its answer
    /// goes out after the title is set; a call answered here alone (a closed door, a window put away) goes out at
    /// once, the title following a moment later.
    /// </summary>
    private ToolsAccess Door()
    {
        var door = _form.ToolsDoor;
        if (_form.TitleBehind(door))
        {
            try
            {
                _form.BeginInvoke(() => _form.TitleFollowsCall(door));
            }
            catch (InvalidOperationException)
            {
                // The window has closed, and its title with it.
            }
        }

        return door;
    }

    /// <summary>The answer to one request: the window's own door asked, a window that is not shown refused, then the request's own answer; never an exception.</summary>
    private string AnswerTo(string verb, string argument)
    {
        // Security rule SR-111: The door of axKit Tools is read at every request before anything of the window is read or done.
        if (Door() == ToolsAccess.None)
        {
            // Security rule SR-34: What a window said while its door was closed is never handed to a program later.
            // Nothing heard while the door is closed is kept for a later client.
            DropSaid();
            return JsonSerializer.Serialize(new { error = McpRun.Closed(_form.AppVerb) }, Plain);
        }

        try
        {
            // MC-7.0a: the places the window holds, judged in full here, on the pipe's thread, where the disk may be
            // asked (bundle rule 3), and the verdict handed to the window for the checks its thread makes; a window on a
            // place of axKit's own answers as a closed door does, the broker's hello too, and keeps nothing of what it
            // says. Inside the try, so that a judgement that fails is an answer that gives nothing, never a dropped pipe.
            var places = _form.HeldPlaces;
            var onPlace = McpRun.PlaceRefusal(_form.AppVerb, places, ToolDoor.IsAxKitPlace);
            _form.PlaceJudged(places, onPlace);
            if (onPlace is not null)
            {
                DropSaid();
                return JsonSerializer.Serialize(new { error = onPlace }, Plain);
            }

            _recording = true;
            // Security rule SR-110: A window that is not shown, or that its user put away, answers axKit Tools nothing.
            if (_form.PutAway)
            {
                // A window put away (hidden by its close, running on) is not an open window to axKit Tools: the broker's
                // hello gets this too, so axkit_windows leaves it out (docs/axKit/mcp.md MC-6.2).
                return JsonSerializer.Serialize(new { error = "This window is hidden: its user put it away and brings it back. Nothing was read or done." }, Plain);
            }

            // Security rule SR-110: A window that is not shown, or that its user put away, answers axKit Tools nothing.
            // A window that is not shown (a hotkey window running in the background: axOpen, axHelp, axTemplate's
            // launcher) is no open window to axKit Tools either (MC-6.2): the "Open axList?" question or a drafted
            // report opened in it would wait where nobody sees or hears them. Asked on the window's thread at the
            // moment of use, like the door, never read by the pipe's thread from the control's state itself.
            if (!OnWindow(() => _form.Visible))
            {
                return JsonSerializer.Serialize(new { error = HiddenWindow }, Plain);
            }

            return verb switch
            {
                "run" => Run(argument),
                "field" => FocusField(argument),
                "report" => DraftReport(argument),
                "open" => AskToOpen(argument),
                "start" => StartApp(argument),
                "app" => App(argument),
                // The reads too run as a tool's run: the commands' list opens the menus, whose opening handlers fill
                // them, and a handler that wrote would do so for a tool with no door.
                _ => OnWindow(() => _form.AsToolCall(ClientOf(argument), () => Execute(verb))),
            };
        }
        catch (OutcomeNotKnownException)
        {
            // The window took the request up and did not finish in time, or a run's command was posted already
            // (OnWindow): it may be done yet, so the client is told that it is not known, never that nothing was done.
            Log.Info("The pipe of axKit Tools gave up " + McpAudit.LogName(verb) + ": the window took it up and did not finish in time, and whether it was done is not known");
            return JsonSerializer.Serialize(new { error = McpTools.RequestNotKnown, notKnown = true }, Plain);
        }
        catch (TimeoutException)
        {
            // The window's thread was busy (a long read, a Windows dialog) and never took the request up: nothing was
            // done (OnWindow), and the client is told so in words it can act on.
            Log.Info("The pipe of axKit Tools gave up " + McpAudit.LogName(verb) + ": the window did not answer in time");
            return JsonSerializer.Serialize(new { error = "The window is busy and did not answer in time; nothing was done. Ask again in a moment." }, Plain);
        }
        catch (Exception ex)
        {
            // Whatever went wrong is the client's answer, never the end of the window's process. The log has the cause,
            // and the request by its name only when the window knows it: the first word is the client's own.
            Log.Error("The pipe of axKit Tools failed on " + McpAudit.LogName(verb), ex);
            return JsonSerializer.Serialize(new { error = $"The window could not answer {verb}: {ex.GetType().Name}. The cause is in the app's log under %LOCALAPPDATA%\\AxKit\\logs." }, Plain);
        }
    }


    /// <summary>
    /// Runs on the window's thread and waits at most <see cref="WindowWait"/>. A call the window's thread had not taken
    /// up by then is given up for good: it never runs later (a run posted to a busy window would otherwise run once the
    /// window was free, after its client had been told it failed, and a client that asked again would run the command
    /// twice), and the call is refused, nothing done (<see cref="TimeoutException"/>). A call taken up and still at
    /// work gets as long again; past that its outcome is not known (<see cref="OutcomeNotKnownException"/>), and so is
    /// that of any part given up after the request had <paramref name="begun"/> to act on the window (a run's command
    /// posted). The same flag as <see cref="App"/>'s, which both threads swap.
    /// </summary>
    private T OnWindow<T>(Func<T> read, bool begun = false)
    {
        // 0: waiting for the window's thread; 1: taken up there; 2: given up here, never to be carried out.
        var state = 0;
        var call = _form.BeginInvoke(new Func<object?>(() => Interlocked.CompareExchange(ref state, 1, 0) == 0 ? read() : null));
        if (!call.AsyncWaitHandle.WaitOne(WindowWait))
        {
            // Security rule SR-134: A request of a program that was given up is never carried out later.
            if (Interlocked.CompareExchange(ref state, 2, 0) == 0)
            {
                // Given up before the window took it: this part is never carried out.
                throw begun ? new OutcomeNotKnownException() : new TimeoutException("The window did not take the request up in time");
            }

            if (!call.AsyncWaitHandle.WaitOne(WindowWait))
            {
                // Taken up and still at work: it may yet be done.
                throw new OutcomeNotKnownException();
            }
        }

        return (T)_form.EndInvoke(call)!;
    }

    /// <summary>A request the window took up, or had begun to act on, and did not finish within <see cref="OnWindow{T}"/>'s wait: whether it was done is not known.</summary>
    private sealed class OutcomeNotKnownException : Exception
    {
    }

    private string Execute(string verb)
    {
        // The door asked again on the window's thread, as run, field, report and app ask it: a read that came as the
        // user closed a sensitive window's door is refused, never answered.
        if (_form.ClosedRefusal() is { } closed)
        {
            return JsonSerializer.Serialize(new { error = closed }, Plain);
        }

        // Security rule SR-110: A window that is not shown, or that its user put away, answers axKit Tools nothing.
        // A hotkey window hidden since the pipe asked is read no more.
        if (!_form.Visible)
        {
            return JsonSerializer.Serialize(new { error = HiddenWindow }, Plain);
        }

        object result = verb switch
        {
            "hello" => new { app = _form.AppName, title = _form.Title, handle = (long)_form.Handle, process = Environment.ProcessId },
            "state" => _form.McpState(),
            "list" => List(),
            "text" => Text(),
            // The palette's entries (docs/axKit/app-kit.md AK-2.5): what the user finds with F1, settings and recent
            // files included, each with its mark; what is withheld left out (AK-2.6): axKit Tools' own switches, the
            // palette itself, and the axKit and Window menus whole.
            "commands" => _form.ToolEntries().Select(entry => new
            {
                label = entry.Name,
                menu = entry.Menu,
                key = entry.Key,
                mark = CommandPalette.MarkOf(entry.Item).ToString().ToLowerInvariant(),
                @checked = entry.Item.CheckOnClick || entry.Checked ? entry.Checked : (bool?)null,
            }).ToArray(),
            "said" => Said(),
            _ => new { error = $"unknown request {verb}" },
        };
        return JsonSerializer.Serialize(result, Plain);
    }

    /// <summary>The client's name a read carries (the broker sends it with every request), <see cref="McpAudit.UnnamedClient"/> when there is none or it does not read.</summary>
    private static string ClientOf(string argument)
    {
        try
        {
            return McpProtocol.Text(System.Text.Json.Nodes.JsonNode.Parse(argument)?["client"]) ?? McpAudit.UnnamedClient;
        }
        catch (JsonException)
        {
            return McpAudit.UnnamedClient;
        }
    }

    /// <summary>What the text and list answers say while the window shows the user a notice or a question withheld from axKit Tools (<see cref="AxKitForm.WithholdsFromAxKitTools"/>).</summary>
    internal const string WithheldWords = "The window shows the user a notice or a question whose text is not given to axKit Tools.";

    private object List()
    {
        var focused = Control.FromChildHandle(User32.GetFocus());
        if ((focused is ListBox own && own.FindForm() == _form ? own : WindowReading.FirstVisibleList(_form)) is not { } list)
        {
            return new { error = "The window shows no list." };
        }

        // Security rule SR-106: What axKit Tools read of a window goes through one rule.
        // The one rule of what a tool may read (AxKitForm.ReadingForTools): a question that shows what a command would
        // send is named without it; behind a notice withheld from the tools, no list is read.
        if (_form.WithholdsFromAxKitTools && !ReferenceEquals(list, _form.WithheldRequestList))
        {
            return new { error = WithheldWords };
        }

        return new { name = _form.ReadingForTools(list).Name, items = list.Items.Cast<object>().Take(5000).Select(item => item.ToString()).ToArray(), selected = list.SelectedIndex, count = list.Items.Count };
    }

    /// <summary>
    /// MC-6.5: the window's main text (<see cref="AxKitForm.McpMainText"/>: the focused text, or the console window's
    /// view wherever the focus is), and, when the focus is in another text field, that field's name and caret line
    /// beside it, never its text.
    /// </summary>
    private object Text()
    {
        // Security rule SR-106: What axKit Tools read of a window goes through one rule.
        // A notice withheld from axKit Tools (About, Licence) is open: the window's text is the notice's or behind it.
        if (_form.WithholdsFromAxKitTools)
        {
            return new { error = WithheldWords };
        }

        var focused = Control.FromChildHandle(User32.GetFocus()) is TextBoxBase own && own.FindForm() == _form ? own : null;
        if (_form.McpMainText(focused) is not { } box)
        {
            return new { error = "The window shows no text." };
        }

        var field = focused is not null && !ReferenceEquals(focused, box)
            ? new { name = _form.ReadingForTools(focused).Name, caretLine = WindowReading.IsSecret(focused) ? 0 : WindowReading.LogicalLine(focused) }
            : null;
        return TextAnswer(box, field);
    }

    /// <summary>
    /// The text answer of the window's main text <paramref name="box"/>, with the other field in focus beside it
    /// (<paramref name="field"/>, its name and caret line, or null): the text up to <see cref="MaxText"/> and its caret
    /// line, or "protected" for a hidden field, whose text never leaves the window (security rule SR-81).
    /// </summary>
    internal static object TextAnswer(TextBoxBase box, object? field)
    {
        // Security rule SR-81: A hidden field's text (a password) is never read out to a program.
        // MC-4.3: a hidden field never leaves the window.
        if (WindowReading.IsSecret(box))
        {
            return new { name = box.AccessibleName, text = "protected", caretLine = 0, focused = field };
        }

        var text = box.Text;
        return new
        {
            name = box.AccessibleName,
            text = text.Length > MaxText ? text[..MaxText] : text,
            truncated = text.Length > MaxText,
            caretLine = WindowReading.LogicalLine(box),
            focused = field,
        };
    }

    private object Said()
    {
        // Security rule SR-34: What a window said while its door was closed is never handed to a program later.
        // Only what was said since the setting last changed, so that what a window heard while access was off is
        // never handed over, in any axKit process; in a sensitive window, only what was said since its door opened, which
        // is when this pipe started.
        var since = McpRun.SaidBound(_form.Sensitive, _startedUtc, () => McpAccess.ChangedAtUtc);
        lock (_gate)
        {
            var said = McpRun.SaidAfter(_said, since);
            _said.Clear();
            return said;
        }
    }

    /// <summary>How long a run's answer waits for what the window says (MC-7.1), and the quiet after the last words that ends the wait sooner.</summary>
    private const int RunListenMs = 2500;

    private const int RunQuietMs = 700;

    /// <summary>
    /// MC-7.1: <c>axkit_window_run</c>. The window checks and posts the command on its thread (<see cref="AxKitForm.McpRunCommand"/>);
    /// this thread then listens to what the window says until it has been quiet for a moment, at most
    /// <see cref="RunListenMs"/>, and reads whether a notice or a Windows dialog now waits for the user. The answer
    /// names what ran, or that the user is asked (an act, MC-7.3), what was said, and the question the window asks.
    /// </summary>
    private string Run(string argument)
    {
        var request = System.Text.Json.Nodes.JsonNode.Parse(argument);
        var name = McpProtocol.Text(request?["command"]);
        var menu = McpProtocol.Text(request?["menu"]);
        var text = McpProtocol.Text(request?["text"]);
        var client = McpProtocol.Text(request?["client"]) ?? McpAudit.UnnamedClient;
        lock (_gate)
        {
            _heard = [];
            _lastHeardTick = Environment.TickCount64;
        }

        try
        {
            // MC-7.6: the app's control read here, on the pipe's thread, so that the run never waits on the file on the
            // window's thread (bundle rule 3); the window refuses when it is off. The title, when it says another state,
            // reads the door there once more (Door).
            var allowed = Door() == ToolsAccess.ReadAndControl;
            var (error, label, asked, ticket) = OnWindow(() => _form.AsToolCall(client, () => _form.McpRunCommand(name, menu, client, allowed, text)));
            if (error is not null)
            {
                return JsonSerializer.Serialize(new { error }, RunAnswer);
            }

            var start = Environment.TickCount64;
            while (Environment.TickCount64 - start < RunListenMs && !_form.IsDisposed)
            {
                Thread.Sleep(100);
                lock (_gate)
                {
                    if (_heard!.Count > 0 && Environment.TickCount64 - _lastHeardTick >= RunQuietMs)
                    {
                        break;
                    }
                }
            }

            string[] said;
            lock (_gate)
            {
                said = [.. _heard!];
            }

            if (_form.IsDisposed)
            {
                // Nothing a sensitive window said, its door gone with it.
                return McpRun.GoneAnswer(label, said, _form.Sensitive).ToJsonString(RunAnswer);
            }

            // The second half asks the door again in the same call on the window's thread: a sensitive window's door
            // closed while this thread listened answers what came of the run with the refusal, and nothing heard or
            // shown; McpRun.RunAnswer shapes it. The command was posted, or the user asked, above: a window that does not
            // answer this in time leaves the run's outcome not known, whether or not it took this part up.
            (string? Closed, string? Notice, string? NoticeText, bool Dialog, bool? Ran, string? NotRun, string? TextNote) after;
            try
            {
                after = OnWindow(() => _form.McpAfterRun(ticket), begun: true);
            }
            catch (OutcomeNotKnownException)
            {
                // What the first half knew is kept: the label, and that the user is asked, or else that whether it ran is
                // not known (McpRun.RunAnswer's "unknown"); what the window said only from a standard window, since a
                // sensitive window's door was not asked again (the second half does that).
                Log.Info("The pipe of axKit Tools gave up the request run's second half: the window did not answer in time, and whether the command ran is not known");
                return McpRun.RunAnswer(label, asked, null, null, null, _form.Sensitive ? [] : said, null, null, false, null).ToJsonString(RunAnswer);
            }

            var (closed, notice, noticeText, dialog, ran, notRun, textNote) = after;
            return McpRun.RunAnswer(label, asked, ran, notRun, textNote, said, notice, noticeText, dialog, closed).ToJsonString(RunAnswer);
        }
        catch (InvalidOperationException) when (_form.IsDisposed)
        {
            return JsonSerializer.Serialize(new { closed = McpRun.WindowClosed }, RunAnswer);
        }
        finally
        {
            lock (_gate)
            {
                _heard = null;
            }
        }
    }

    /// <summary>
    /// MC-7.10: <c>axkit_window_field</c>, the focus put on a field of the form the window shows
    /// (<see cref="AxKitForm.McpFocusField"/>); the switch read here, off the window's thread, as for a run.
    /// </summary>
    private string FocusField(string argument)
    {
        var request = System.Text.Json.Nodes.JsonNode.Parse(argument);
        var field = McpProtocol.Text(request?["field"]);
        var select = request?["select"] is System.Text.Json.Nodes.JsonValue value && value.TryGetValue<bool>(out var yes) && yes;
        var client = McpProtocol.Text(request?["client"]) ?? McpAudit.UnnamedClient;
        var allowed = Door() == ToolsAccess.ReadAndControl;
        return JsonSerializer.Serialize(OnWindow(() => _form.AsToolCall(client, () => _form.McpFocusField(field, select, client, allowed))), Plain);
    }

    /// <summary>MC-9.11: <c>axkit_draft_report</c>, the report form opened with the AI assistant's draft (<see cref="AxKitForm.McpDraftReport"/>).</summary>
    private string DraftReport(string argument)
    {
        var request = System.Text.Json.Nodes.JsonNode.Parse(argument);
        var text = McpProtocol.Text(request?["text"]);
        var kind = McpProtocol.Text(request?["kind"]);
        var client = McpProtocol.Text(request?["client"]) ?? McpAudit.UnnamedClient;
        // A draft fills the window's report form, which is control, not a read; the switch read here, off the
        // window's thread, as for a run.
        var allowed = Door() == ToolsAccess.ReadAndControl;
        return JsonSerializer.Serialize(OnWindow(() => _form.AsToolCall(client, () => _form.McpDraftReport(text, kind, client, allowed))), Plain);
    }

    /// <summary>MC-6.5a: <c>axkit_open</c> of an app asked first, the question shown in this window (<see cref="AxKitForm.McpAskToOpen"/>).</summary>
    private string AskToOpen(string argument)
    {
        var request = System.Text.Json.Nodes.JsonNode.Parse(argument);
        var arguments = (request?["arguments"] as System.Text.Json.Nodes.JsonArray)?.Select(McpProtocol.Text).OfType<string>().ToList() ?? [];
        var client = McpProtocol.Text(request?["client"]) ?? McpAudit.UnnamedClient;
        if (OpenRefusal(arguments) is { } closed)
        {
            return JsonSerializer.Serialize(new { error = closed }, Plain);
        }

        return JsonSerializer.Serialize(OnWindow(() => _form.AsToolCall(client, () => _form.McpAskToOpen(arguments, client))), Plain);
    }

    /// <summary>
    /// MC-6.5: an app is opened through the tools only while the user lets axKit Tools read it, asked here on the pipe's
    /// thread, off the window's (bundle rule 3); the refusal names the app and its switch. Null when it may open, or
    /// when the arguments name no app, which the window's own check refuses in its words.
    /// </summary>
    private static string? OpenRefusal(IReadOnlyList<string> arguments) =>
        arguments.Count > 0 && Dispatch.OfVerb(arguments[0]) is { } app && (app.Sensitive || McpAccess.Of(app.Verb) == ToolsAccess.None)
            ? McpRun.Closed(app.Verb)
            : null;

    /// <summary>
    /// MC-6.5: <c>axkit_open</c> of an app that is not asked first, started by this window for the broker
    /// (<see cref="AxKitForm.McpStartApp"/>). The answer always says which of three things holds
    /// (<see cref="McpTools.StartOutcomeOf"/>), since the broker starts the app itself when this window did not: the
    /// app was started; it was not and will not be (an error: a refusal, or the request given up before the window's
    /// thread took it, as <see cref="OnWindow"/> gives one up); or the window took it up and is still at it
    /// (<c>notKnown</c>), where nobody starts it again. With the last two one answer, "nothing was done", and the
    /// broker's own wait as long as this one's, a window busy that long would start the app a moment after the broker
    /// had started it too.
    /// </summary>
    private string StartApp(string argument)
    {
        var request = System.Text.Json.Nodes.JsonNode.Parse(argument);
        var arguments = (request?["arguments"] as System.Text.Json.Nodes.JsonArray)?.Select(McpProtocol.Text).OfType<string>().ToList() ?? [];
        if (OpenRefusal(arguments) is { } closed)
        {
            return JsonSerializer.Serialize(new { error = closed }, Plain);
        }

        // 0: waiting for the window's thread; 1: taken up there; 2: given up here, never to be carried out.
        var state = 0;
        var client = McpProtocol.Text(request?["client"]) ?? McpAudit.UnnamedClient;
        var call = _form.BeginInvoke(new Func<object?>(() => Interlocked.CompareExchange(ref state, 1, 0) == 0 ? _form.AsToolCall(client, () => _form.McpStartApp(arguments)) : null));
        if (!call.AsyncWaitHandle.WaitOne(WindowWait))
        {
            // Security rule SR-134: A request of a program that was given up is never carried out later.
            if (Interlocked.CompareExchange(ref state, 2, 0) == 0)
            {
                Log.Info("A request through axKit Tools to open an app was given up: the window's thread did not take it up in time, and the window will not start the app");
                return JsonSerializer.Serialize(new { error = "The window is busy and did not answer in time; it did not open the app and will not." }, Plain);
            }

            if (!call.AsyncWaitHandle.WaitOne(WindowWait))
            {
                Log.Info("A request through axKit Tools to open an app was taken up by the window and has not ended in time: whether the app started is not known");
                return JsonSerializer.Serialize(new { error = McpTools.OpenNotKnown, notKnown = true }, Plain);
            }
        }

        return JsonSerializer.Serialize(_form.EndInvoke(call), Plain);
    }

    /// <summary>How long an app request may take in all: under the broker's 25 s wait, so that the client hears this answer.</summary>
    private static readonly TimeSpan AppWait = TimeSpan.FromSeconds(20);

    /// <summary>
    /// MC-8: a typed data tool of the window's app, answered by the window's own code on its thread
    /// (<see cref="AxKitForm.McpApp"/>). The switch is read here, off the window's thread, as for a run (MC-7.6); the
    /// window refuses a change while it is off. MC-8.5: a request the window's thread has not taken up within
    /// <see cref="WindowWait"/> is given up and never carried out later, so that a client told it failed may ask again
    /// without a second item; one taken up is waited for to <see cref="AppWait"/>, and past that the answer says its
    /// outcome is not known (<see cref="McpTools.RequestNotKnown"/> with <c>notKnown</c>, as every request's). An
    /// answer the window computes off its thread (a <see cref="Task{Object}"/>, such as a read of many folders, bundle
    /// rule 3) is awaited here, on the pipe's thread.
    /// </summary>
    private string App(string argument)
    {
        var request = System.Text.Json.Nodes.JsonNode.Parse(argument);
        var tool = McpProtocol.Text(request?["tool"]) ?? string.Empty;
        var arguments = request?["arguments"] as System.Text.Json.Nodes.JsonObject ?? [];
        var client = McpProtocol.Text(request?["client"]) ?? McpAudit.UnnamedClient;
        var allowed = Door() == ToolsAccess.ReadAndControl;
        var start = Environment.TickCount64;

        // 0: waiting for the window's thread; 1: taken up there; 2: given up here, never to be carried out.
        var state = 0;
        var call = _form.BeginInvoke(new Func<object?>(() => Interlocked.CompareExchange(ref state, 1, 0) == 0 ? _form.AsToolCall(client, () => _form.McpApp(tool, arguments, client, allowed)) : null));
        if (!call.AsyncWaitHandle.WaitOne(WindowWait))
        {
            // Security rule SR-134: A request of a program that was given up is never carried out later.
            if (Interlocked.CompareExchange(ref state, 2, 0) == 0)
            {
                return JsonSerializer.Serialize(new { error = "The window did not answer in time, and nothing was done: ask again in a moment." }, RunAnswer);
            }

            if (!call.AsyncWaitHandle.WaitOne(Remaining(start)))
            {
                // Taken up and still at work: it may yet be done, as OnWindow answers it (MC-6.3).
                return JsonSerializer.Serialize(new { error = McpTools.RequestNotKnown, notKnown = true }, RunAnswer);
            }
        }

        var answer = _form.EndInvoke(call);
        if (answer is Task<object> later)
        {
            if (!later.Wait(Remaining(start)))
            {
                return JsonSerializer.Serialize(new { error = "The window did not finish reading in time: ask again in a moment." }, RunAnswer);
            }

            answer = later.Result;
        }

        return JsonSerializer.Serialize(answer, RunAnswer);
    }

    private static TimeSpan Remaining(long start) => TimeSpan.FromMilliseconds(Math.Max(0, AppWait.TotalMilliseconds - (Environment.TickCount64 - start)));
}

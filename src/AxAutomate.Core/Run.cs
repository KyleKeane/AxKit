using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxAutomate.Core;

/// <summary>
/// The windows of one script, on the test desktop, each with its pipe; one step at a time (<see cref="Step"/>), as
/// <see cref="ScriptRunner"/> plays them. <paramref name="hosted"/>: the run lives inside a process that is not only
/// the run's, axAutomate's window (SPEC.md AU-5.3), so that what the end of the run ends (<see cref="Sweep"/>) is
/// found from the run's own processes and not from every child of this process, which may be the user's own windows,
/// and so that no window of a sensitive app becomes the run's (<see cref="Bind"/>, SPEC.md AU-6b.10).
/// </summary>
public sealed class Run(string exe, string temp, bool hosted = false)
{
    /// <summary>A desktop of the run's own: runs side by side never share one (a window closing in another run could activate one of this run's).</summary>
    private static readonly string DesktopName = $"axkit-tests-{Environment.ProcessId}";

    /// <summary>The NVDA tier: the user's own desktop, the foreground, real keyboard input, NVDA's speech.</summary>
    public static bool Nvda { get; set; }

    private readonly List<Window> _windows = [];
    private readonly nint _desktop = Nvda ? 0 : Native.CreateDesktopW(DesktopName, 0, 0, 0, 0x10000000, 0);
    private readonly Speech _speech = new();

    /// <summary>What NVDA said up to the last heard check's match (<see cref="Heard"/>).</summary>
    private List<string> _lastHeard = [];

    private readonly List<string> _allowed = [];
    private readonly string _home = Path.Combine(temp, ScriptLines.HomeFolder);
    private Window? _current;
    private bool _found;
    private Broker? _broker;

    /// <summary>The run's secret (security rule SR-35), handed to its windows alone.</summary>
    private readonly string _secret = Window.NewSecret();

    /// <summary>When the run began, and every process it started with its start time (<see cref="Family"/>).</summary>
    private readonly DateTime _began = DateTime.Now;

    private readonly Dictionary<int, DateTime> _started = [];

    /// <summary>
    /// Every process the run's family held before one of its steps, with its start time (<see cref="Remember"/>): a
    /// process whose starter has ended since, such as the hidden launcher of an axTemplate browser that a script closed,
    /// is no descendant of the runner any more at the end, and is still the run's for <see cref="Sweep"/>.
    /// </summary>
    private readonly Dictionary<int, DateTime> _seen = [];

    /// <summary>
    /// Whether the run may start the real Claude Code: a live script's run alone (its <c># Needs:</c> line,
    /// <see cref="ScriptReader.IsLive"/>; <see cref="PlayOptions.Live"/>). Otherwise every process the run starts gets
    /// the run's folder as <see cref="AutomationEnvironment.NoRealClaudeVariable"/>, Claude Code's launcher starts nothing
    /// outside it, and the step during which a refusal came fails.
    /// </summary>
    public bool RealClaude { get; init; }

    /// <summary>The longest a wait step sleeps in one piece: a stop asked is heard within it (AU-6b.4).</summary>
    internal const int WaitPieceMs = 100;

    /// <summary>Whether the run was asked to stop (the <c>stop</c> of <see cref="ScriptRunner.Play"/>); a wait asks it between its pieces.</summary>
    public Func<bool>? Stop { get; set; }

    /// <summary>Sleeps <paramref name="ms"/> in pieces of <see cref="WaitPieceMs"/> through <paramref name="sleep"/>, asking <paramref name="stop"/> before each; ends at once when it says true. Returns the milliseconds slept.</summary>
    public static int Wait(int ms, Func<bool>? stop, Action<int> sleep)
    {
        var slept = 0;
        while (slept < ms && stop?.Invoke() != true)
        {
            var piece = Math.Min(WaitPieceMs, ms - slept);
            sleep(piece);
            slept += piece;
        }

        return slept;
    }

    /// <summary>The run's folder as the guard over Claude Code names it; null for a live run.</summary>
    private string? StandInFolder => RealClaude ? null : temp;

    /// <summary>AxKit.exe with the arguments on the run's desktop, its id and start time kept for the end's sweep.</summary>
    private int Create(string arguments)
    {
        var id = Window.Create(exe, arguments, Nvda ? null : DesktopName, _home, _secret, StandInFolder);
        try
        {
            using var process = Process.GetProcessById(id);
            lock (_started)
            {
                _started[id] = process.StartTime;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Ended already: nothing of it to sweep.
        }

        return id;
    }

    public (bool Ok, string? Detail) Step(string line)
    {
        // Read before the step, which may close the window that started another process of the run.
        Remember();
        var result = StepOf(line);
        // The step fails when a window of this run refused something under the run's guard: the real Claude Code, an
        // installer, an update or its check (AutomationEnvironment.GuardRefusals).
        return result.Ok && GuardRefused() is { } refusal ? (false, refusal) : result;
    }

    /// <summary>The bytes of each of the run's logs looked at by <see cref="GuardRefused"/>, by path.</summary>
    private readonly Dictionary<string, long> _logsRead = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The first of <see cref="AutomationEnvironment.GuardRefusals"/> a log of the run's windows gained since the last
    /// look, or null: a window of a run that is not live would have started the real Claude Code, run an installer, or
    /// checked for or installed an update. Only what each log gained is read.
    /// </summary>
    private string? GuardRefused()
    {
        var logs = Path.Combine(_home, "AxKit", "logs");
        if (RealClaude || !Directory.Exists(logs))
        {
            return null;
        }

        string? refused = null;
        foreach (var file in Directory.GetFiles(logs, "*.log"))
        {
            try
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var end = stream.Length;
                var from = _logsRead.GetValueOrDefault(file);
                // A log begun again is shorter; a line cut at the last look is read whole by going back a little.
                from = from > end ? 0 : Math.Max(0, from - 1024);
                _logsRead[file] = end;
                stream.Position = from;
                var bytes = new byte[end - from];
                stream.ReadExactly(bytes);
                var gained = Encoding.UTF8.GetString(bytes);
                refused ??= AutomationEnvironment.GuardRefusals.FirstOrDefault(sentence => gained.Contains(sentence, StringComparison.Ordinal));
            }
            catch (IOException)
            {
                // A log being made: looked at the next time.
            }
        }

        return refused;
    }

    /// <summary>
    /// An input step begins: every window of the run fetches what it recorded until now and marks it as before the step
    /// (<see cref="Window.StepBegins"/>). A window that is gone or closing is passed over.
    /// </summary>
    public static void StepBegins(IEnumerable<Window> windows)
    {
        foreach (var window in windows)
        {
            try
            {
                window.StepBegins();
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ObjectDisposedException)
            {
                // Its pipe is gone: nothing of it is read after this step either.
            }
        }
    }

    private (bool Ok, string? Detail) StepOf(string line)
    {
        // What the window said until now came before this input step: a bare expect said after it never takes a part of
        // a line read then (Window.ReadEarlier). An iffound's step is marked by its own Step.
        // Every window of the run: a step on one may make another speak, and a later use of that one must not take a
        // part of what it read before this step.
        if (_current is not null && !line.StartsWith("iffound ", StringComparison.Ordinal) && ScriptReader.IsInput(line))
        {
            StepBegins(_windows);
        }

        var space = line.IndexOf(' ');
        var verb = space < 0 ? line : line[..space];
        var rest = space < 0 ? string.Empty : line[(space + 1)..];
        switch (verb)
        {
            // The engine's own hold, at the write itself and with the folder the run was really given: hosted, a step
            // whose path leaves that folder fails and writes nothing, whatever read the workflow before the run. The
            // path is the one ScriptLines.Written reads from the line, which the three steps below write at.
            // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
            case "mkdir" or "file" or "silence" when hosted && ScriptLines.Inside(temp, ScriptLines.Written(line)!) is null:
                return (false, "this step writes outside the run's folder: " + ScriptLines.Written(line));
            case "mkdir":
                Directory.CreateDirectory(Path.Combine(temp, ScriptLines.Written(line)!)); // Data written, workflow-runs: a step's file in the run's temporary folder.
                return (true, null);
            case "file":
                var path = Path.Combine(temp, ScriptLines.Written(line)!);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, workflow-runs: a step's file in the run's temporary folder.
                File.WriteAllText(path, ScriptLines.FileParts(rest).Text.Replace("\\n", "\r\n"), new UTF8Encoding(false)); // Data written, workflow-runs: a step's file in the run's temporary folder.
                return (true, null);
            case "silence":
                var parts = rest.Split(' ', 2);
                WriteSilence(Path.Combine(temp, ScriptLines.Written(line)!), Number(parts.Length > 1 ? parts[1] : string.Empty, line));
                return (true, null);
            case "run":
                return RunCommand(rest);
            case "start":
                if (RefusedStart(rest) is { } refusedStart)
                {
                    return (false, refusedStart);
                }

                return Bind(Window.Start(Create(rest), _secret), added: true);
            case "use":
                var number = Number(rest, line);
                return Bind(number >= 1 && number <= _windows.Count ? _windows[number - 1] : throw new ArgumentException($"there is no window {number}; the run has {_windows.Count}"), added: false);
            case "launch":
                if (RefusedStart(rest) is { } refusedLaunch)
                {
                    return (false, refusedLaunch);
                }

                if (Window.LaunchesHidden(rest))
                {
                    // A background app started hidden, as the sign-in, the installer and the build start it: it runs on
                    // with no window shown, and opens the run's pipe only when its hotkey or a second start first shows
                    // it, when `adopt` makes it the run's. Nothing is waited for, on either tier.
                    return (true, $"process {Create(rest)} runs on hidden");
                }

                var launched = Window.Launch(Create(rest));
                if (Nvda)
                {
                    // The open window took the hand-over and brought itself to the front: NVDA reads it first.
                    InFront();
                    Speech.WaitForQuiet(1500);
                }

                return launched;
            case "adopt":
                return Adopt();
            case "away":
                return Away();
            case "allow":
                _allowed.Add(rest.StartsWith("error ", StringComparison.Ordinal) ? rest[6..] : rest);
                return (true, null);
            case "wait":
                Wait(Number(rest, line), Stop, Thread.Sleep);
                return (true, null);
            case "said":
                return (true, string.Join(" | ", Current.TakeAll().Select(e => e.Spoken)));
            case "expect":
                return Expect(rest, 0);
            case "refuse":
                return Refuse(rest);
            case "try":
                var (found, seen) = Expect(rest, 15_000);
                _found = found;
                return (true, found ? "found: " + seen : "not found");
            case "iffound":
                return _found ? Step(rest) : (true, "skipped");
            case "text" or "list" or "commands" or "state" or "focus":
                var answer = Current.Send(verb);
                return (!answer.Contains("\"error\""), answer);
            case "mcp" when rest == "start":
                // The runner as an MCP client, after a start: the broker gets the run's variables (Broker).
                _broker?.Dispose();
                _broker = Broker.Start(exe, _secret, _home, StandInFolder);
                return (true, null);
            case "mcp" when rest.StartsWith("call ", StringComparison.Ordinal) && _broker is not null:
                var call = rest[5..].Trim();
                var gap = call.IndexOf(' ');
                return (true, _broker.Call(gap < 0 ? call : call[..gap], gap < 0 ? string.Empty : call[(gap + 1)..]));
            case "check" when rest == "commands":
                // The window's command list (docs/axKit/app-kit.md AK-2.4): every key in the F1 text, none shadowed.
                var problems = Current.Send("problems");
                // And its commands as data, kept for the run (WF-2.7); a window from before that request gives none.
                if (CommandListing.Read(Current.Send("commands data")) is { } listed)
                {
                    _snapshots.Add(listed);
                }

                return (problems.Contains("\"problems\":[]", StringComparison.Ordinal), problems);
            case "do":
                return Do(rest.Trim());
            case "template":
                return Template(rest);
            case "spoken":
                return (true, string.Join(" | ", _speech.TakeAll()));
            case "hold":
                return Arm(line, rest);
            case "keys" or "burst" or "quick":
                return Held(() => Press(verb, rest));
            case "walk":
                return Held(() => Walk(rest));
            case "held":
                return Held(() => KeyHeld(rest));
            case "type" when Nvda:
                Native.Type(rest, InFront);
                return (true, null);
            case "type" or "menu" or "close":
                var reply = Current.Send(line);
                return (!reply.Contains("\"error\""), reply.Contains("\"error\"") ? reply : null);
            default:
                return (false, $"unknown step {verb}");
        }
    }

    /// <summary>The steps that press keys, <c>keys</c>, <c>burst</c> and <c>quick</c>, on either tier; a hold armed before is <see cref="Held"/>'s.</summary>
    private (bool Ok, string? Detail) Press(string verb, string rest)
    {
        switch (verb)
        {
            case "keys" when Nvda:
                // Alt+F4 closes the window on purpose, as in the channel's branch below.
                if (rest.Contains("alt+f4", StringComparison.OrdinalIgnoreCase))
                {
                    Current.Closing();
                }

                var window = Current;
                var before = KeyDownsOf(window);
                _pressed = [];
                try
                {
                    Native.Keys(rest, InFront, _pressed);
                }
                catch (InvalidOperationException error)
                {
                    // A key Windows did not take (Native.NotTaken), or no window of the run in front: nothing more is sent.
                    return (false, error.Message);
                }
                finally
                {
                    RememberSent(window, before, _pressed.Count);
                }

                return (true, null);
            case "burst":
                // All the presses posted at once and none handled before the answer (the channel's press): the
                // window handles them one after another with no idle moment between, as a held arrow key's repeats
                // reach a window that is busy (docs/axKit/SPEC.md AX-7.14). On the NVDA tier too, the one input of
                // that tier that is not SendInput: a key sent that way is handled, and its row said, before the next
                // reaches the window, which is no burst (axStart 01 and axTask 22 failed so in every pass with NVDA
                // until 2026-12-13). NVDA hears what the window says after the burst and no key of it; the window
                // must be in front for that, as for every key of the tier.
                // Posted through the channel, which answers for each: no count of real keys to hold a later failure to.
                _sent = null;
                if (Nvda && !InFront())
                {
                    return (false, "no window of the run is in front; the burst was not sent");
                }

                var heard = Nvda ? Speech.LogLength() : 0;
                // Every press of the burst at the one moment it was posted, for expect last's timeline.
                var postedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                _pressed = [.. rest.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(press => new KeyPress(postedAt, press))];
                var burst = Current.Send("press " + rest);
                if (Nvda)
                {
                    Speech.SettleAfterKey(heard, 400);
                }

                return (!burst.Contains("\"error\""), burst.Contains("\"error\"") ? burst : null);
            case "quick":
                return Quick(rest);
            case "keys":
                // One press at a time: each goes to the control that has the focus after the one before.
                _pressed = [];
                foreach (var press in rest.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (press.Equals("alt+f4", StringComparison.OrdinalIgnoreCase))
                    {
                        Current.Closing();
                    }

                    _pressed.Add(new KeyPress(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), press));
                    var pressed = Current.Send("keys " + press);
                    if (pressed.Contains("\"error\""))
                    {
                        return (false, pressed);
                    }

                    Thread.Sleep(60);
                }

                return (true, null);
            default:
                return (false, $"unknown step {verb}");
        }
    }

    /// <summary>The hold the step <c>hold</c> armed for the next step that presses keys (<see cref="Held"/>); null when none is armed.</summary>
    private (int After, int For)? _armed;

    /// <summary>The hold of the key step running, kept so that the run's end resumes a thread still held (<see cref="Finish"/>).</summary>
    private ThreadHold? _holding;

    /// <summary>
    /// The step <c>hold &lt;after-ms&gt; &lt;for-ms&gt;</c> (docs/axKit/automation.md section 3, "A window held still"):
    /// armed for the next step that presses keys (<c>keys</c>, <c>burst</c>, <c>quick</c>, and so <c>do</c> by its key);
    /// a number missing or not one, or a hold over <see cref="ScriptLines.MaxHoldMs"/>, fails it.
    /// </summary>
    private (bool, string?) Arm(string line, string rest)
    {
        if (ScriptLines.BadNumber(line) is { } bad)
        {
            return (false, bad);
        }

        var numbers = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _armed = (int.Parse(numbers[0], System.Globalization.CultureInfo.InvariantCulture), int.Parse(numbers[1], System.Globalization.CultureInfo.InvariantCulture));
        return (true, null);
    }

    /// <summary>
    /// A key step, with the hold armed before it when there is one (<see cref="ThreadHold"/>): the current window's
    /// own thread is suspended at the hold's moment and resumed after its length, and the step returns only after the
    /// resume, which a <c>finally</c> makes sure of. The detail gives the hold's real times after the step's first key.
    /// </summary>
    private (bool Ok, string? Detail) Held(Func<(bool Ok, string? Detail)> press)
    {
        if (_armed is not { } armed)
        {
            return press();
        }

        _armed = null;
        var thread = Native.WindowThread(Nvda ? 0 : _desktop, Current.ProcessId);
        if (thread == 0)
        {
            return (false, "hold: the current window shows no window whose thread could be held; no key was pressed");
        }

        var hold = new ThreadHold(thread, armed.After, armed.For);
        _holding = hold;
        (bool Ok, string? Detail) result;
        try
        {
            hold.Begin();
            result = press();
        }
        finally
        {
            hold.End();
            _holding = null;
        }

        var detail = hold.Detail(_pressed.Count > 0 ? _pressed[0].At : hold.BeganAt);
        return (result.Ok && hold.Problem is null, result.Detail is null ? detail : result.Detail + "; " + detail);
    }

    private readonly List<WindowCommands> _snapshots = [];

    /// <summary>
    /// The keys of the last step that pressed any (<c>keys</c>, <c>burst</c>, <c>quick</c>, a <c>do</c> by its key),
    /// each with the moment it went (Unix milliseconds, the clock of NVDA's capture log): what <c>expect last</c>
    /// measures NVDA's speech from.
    /// </summary>
    private List<KeyPress> _pressed = [];

    /// <summary>
    /// The step <c>quick &lt;ms&gt; &lt;key&gt; ...</c>: the keys pressed one after another at a fixed pace, <c>ms</c>
    /// from one press to the next, as a person's fingers press them, never waiting for NVDA or the window (a held
    /// arrow repeats every 30 ms or so, quick taps come 100 to 150 ms apart). With NVDA each is a real key
    /// (<see cref="Native.Tap"/>, only while a window of the run is in front); on the run's desktop each is posted
    /// through the channel's <c>press</c>, one message at a time at the same pace. The step's detail gives each key's
    /// milliseconds after the first, which tell how well the pace was kept.
    /// </summary>
    private (bool, string?) Quick(string rest)
    {
        if (ScriptLines.BadNumber("quick " + rest) is { } bad)
        {
            return (false, bad);
        }

        var parts = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var pace = int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
        _pressed = [];
        var window = Current;
        var before = Nvda ? KeyDownsOf(window) : null;
        var clock = Stopwatch.StartNew();
        try
        {
            foreach (var press in parts[1..])
            {
                WaitUntil(clock, (long)_pressed.Count * pace);
                if (Nvda)
                {
                    if (!InFront())
                    {
                        return (false, $"no window of the run is in front; {_pressed.Count} of {parts.Length - 1} keys were sent");
                    }

                    try
                    {
                        _pressed.Add(new KeyPress(Native.Tap(press), press));
                    }
                    catch (InvalidOperationException error)
                    {
                        return (false, $"{error.Message}; {_pressed.Count} of {parts.Length - 1} keys were sent");
                    }

                    continue;
                }

                var at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var answer = window.Send("press " + press);
                if (answer.Contains("\"error\""))
                {
                    return (false, answer);
                }

                _pressed.Add(new KeyPress(at, press));
            }
        }
        finally
        {
            RememberSent(window, before, _pressed.Count);
        }

        return (true, "keys at " + string.Join(", ", _pressed.Select(key => "+" + (key.At - _pressed[0].At).ToString(System.Globalization.CultureInfo.InvariantCulture))) + " ms");
    }

    /// <summary>The key a step <c>held</c> holds down now, with the window it went to; null while none is (<see cref="LetGo"/>).</summary>
    private (Window Window, string Key)? _down;

    /// <summary>
    /// The step <c>held &lt;ms&gt; &lt;repeats&gt; &lt;key&gt; [&lt;press&gt; ...]</c> (docs/axKit/automation.md section 2,
    /// "held"; <see cref="HeldPlan"/>): one key held down, its key-downs <c>ms</c> apart with no key-up between (the
    /// press, then its repeats), then each press written after the key, a tap while the key is still down, and one pace
    /// later the key let go. With NVDA the key-downs are real (<see cref="Native.KeyDown"/>), and Windows marks every one
    /// after the first as a repeat itself; each goes only while a window of the run is in front, which is looked at and
    /// never taken while the key is down (taking it is an Alt key press, which would join the held key). On the run's own
    /// desktop the channel posts each key-down (<c>down</c>), the repeat's mark on every one after the first, and the
    /// key-up (<c>up</c>); a press while it is down is the channel's <c>press</c>; a key <see cref="HeldPlan.Resent"/>
    /// has a key-up posted after each key-down, so that none carries the mark, as NVDA passes a held key on in a text
    /// (with NVDA, the real NVDA does that, and the word changes nothing). Every path out of the step lets the key
    /// go (<see cref="LetGo"/> in its <c>finally</c>, and again in <see cref="Finish"/>). The detail gives the moments
    /// after the first key-down: the last key-down, each press while down and the key-up.
    /// </summary>
    private (bool, string?) KeyHeld(string rest)
    {
        if (ScriptLines.BadNumber("held " + rest) is { } bad)
        {
            return (false, bad);
        }

        var plan = HeldPlan.Parse(rest)!;
        var window = Current;
        if (Nvda && !InFront())
        {
            return (false, "no window of the run is in front; the key was not pressed");
        }

        var before = KeyDownsOf(window);
        _pressed = [];
        var sent = 0;
        var clock = Stopwatch.StartNew();
        _down = (window, plan.Key);
        try
        {
            for (var i = 0; i < plan.Downs; i++)
            {
                WaitUntil(clock, plan.DownAt(i));
                var at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (Nvda)
                {
                    if (!RunInFront())
                    {
                        return (false, $"another program came to the front; {sent} of {plan.Downs} key-downs were sent, and the key was let go");
                    }

                    if (PressRealKeyDown(plan.Key) is { } refused)
                    {
                        return (false, $"{refused}; {sent} of {plan.Downs} key-downs were sent");
                    }
                }
                else if (window.Send("down " + plan.Key) is var answer && answer.Contains("\"error\"", StringComparison.Ordinal))
                {
                    return (false, answer);
                }

                _pressed.Add(new KeyPress(at, plan.Key));
                sent++;

                // A key held as NVDA passes it on in a text (held resent): the key-up NVDA sends after each key-down,
                // posted by the channel, which takes the key out of its held keys, so that the next key-down goes
                // without the repeat's mark. With NVDA the real NVDA does it.
                if (!Nvda && plan.ResentUpAt(i) is { } upAt)
                {
                    WaitUntil(clock, upAt);
                    if (window.Send("up " + plan.Key) is var up && up.Contains("\"error\"", StringComparison.Ordinal))
                    {
                        return (false, up);
                    }
                }
            }

            for (var i = 0; i < plan.While.Count; i++)
            {
                var press = plan.While[i];
                WaitUntil(clock, plan.PressAt(i));
                if (Nvda)
                {
                    if (!RunInFront())
                    {
                        return (false, $"another program came to the front; {press} was not sent, and the key was let go");
                    }

                    try
                    {
                        _pressed.Add(new KeyPress(Native.Tap(press), press));
                    }
                    catch (InvalidOperationException error)
                    {
                        return (false, error.Message);
                    }
                }
                else
                {
                    var at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    var answer = window.Send("press " + press);
                    if (answer.Contains("\"error\"", StringComparison.Ordinal))
                    {
                        return (false, answer);
                    }

                    _pressed.Add(new KeyPress(at, press));
                }

                sent++;
            }

            WaitUntil(clock, plan.UpAt);
            var first = _pressed[0].At;
            var whileDown = _pressed.Skip(plan.Downs).Select(key => $", {key.Key} at {After(key.At, first)} ms");
            return (true, $"{plan.Downs} key-downs, the last at {After(_pressed[plan.Downs - 1].At, first)} ms{string.Concat(whileDown)}, let go at +{clock.ElapsedMilliseconds} ms");
        }
        finally
        {
            LetGo();
            RememberSent(window, before, sent);
        }

        static string After(long at, long from) => "+" + (at - from).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The real key a step <c>held</c> holds down now on the user's desktop (the NVDA tier), for <see cref="LetGoHeldKey"/>; null while none is. Read and written under <see cref="s_realKeyGate"/> alone.</summary>
    private static string? s_realKeyDown;

    /// <summary>Whether the runner is stopping (<see cref="LetGoHeldKey"/> ran): no real key goes down after it. Under <see cref="s_realKeyGate"/>.</summary>
    private static bool s_stopping;

    /// <summary>
    /// The one lock of a real held key: the note and its key-down (<see cref="PressRealKeyDown"/>) and the clearing and
    /// its key-up (<see cref="LetGoHeldKey"/>, <see cref="LetGo"/>) each happen whole, so that a stop on another thread
    /// can never fall between a note and its key-down and leave a key down after its key-up.
    /// </summary>
    private static readonly object s_realKeyGate = new();

    /// <summary>
    /// One real key-down of a held key, noted first, under the lock; none once the runner is stopping. Null when the key
    /// went down, else why it did not.
    /// </summary>
    private static string? PressRealKeyDown(string key)
    {
        lock (s_realKeyGate)
        {
            if (s_stopping)
            {
                return "the run is stopping; the key was not pressed";
            }

            s_realKeyDown = key;
            return Native.KeyDown(key) ? null : $"{Native.NotTaken} {key}";
        }
    }

    /// <summary>
    /// The runner is stopping: no real key goes down after this, and the real key a step <c>held</c> holds down is let
    /// go, if one is, under the lock: for the command line's handlers of Ctrl+C and of a normal end of the process, which
    /// run on another thread while the step may still be in its wait (any other end of the process is not promised a
    /// handler; automation.md section 2, "held"). A second key-up after the step's own does nothing.
    /// </summary>
    public static void LetGoHeldKey()
    {
        lock (s_realKeyGate)
        {
            s_stopping = true;
            if (s_realKeyDown is { } key)
            {
                s_realKeyDown = null;
                Native.KeyUp(key);
            }
        }
    }

    /// <summary>The NVDA tier: whether a window of the run is in front now, looked at alone (no window is asked, no foreground taken).</summary>
    private bool RunInFront()
    {
        var front = Native.ForegroundProcess();
        return _windows.Any(window => window.ProcessId == front);
    }

    /// <summary>
    /// The key a step <c>held</c> holds down let go, if one is: with NVDA a real key-up, whichever window is in front; on
    /// the run's own desktop the channel's <c>up</c>, to the window it went to, passed over when that window is gone.
    /// Called in the step's <c>finally</c> and again by <see cref="Finish"/>; a second call does nothing.
    /// </summary>
    private void LetGo()
    {
        if (_down is not { } down)
        {
            return;
        }

        _down = null;
        if (Nvda)
        {
            lock (s_realKeyGate)
            {
                s_realKeyDown = null;
                Native.KeyUp(down.Key);
            }

            return;
        }

        try
        {
            down.Window.Send("up " + down.Key);
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or ObjectDisposedException)
        {
            // The window is gone: nothing of it holds the key.
        }
    }

    /// <summary>
    /// The last step that pressed real keys with NVDA (<c>keys</c>, <c>quick</c>, <c>do</c> by its key, <c>held</c>):
    /// the window it pressed them in, that window's count of key-downs taken before the first (<see cref="KeysTaken"/>),
    /// how many keys it sent, and its line; null on the run's own desktop, after a step whose keys the channel posted,
    /// and when the window gave no count.
    /// </summary>
    private (Window Window, int Before, int Sent, int Line)? _sent;

    /// <summary>The number of the script's line being played, set by <see cref="ScriptRunner.Play"/> before each step: the line a sentence of <see cref="KeysTaken"/> names.</summary>
    public int LineNumber { get; set; }

    /// <summary>The NVDA tier: the count of key-downs the window's own loop has taken (the channel's <c>keydowns</c>); null on the run's own desktop, and when the window gives none.</summary>
    private static int? KeyDownsOf(Window window)
    {
        if (!Nvda || window.EndedByItself)
        {
            return null;
        }

        try
        {
            return KeysTaken.Count(window.Send(KeysTaken.Request));
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or ObjectDisposedException)
        {
            return null;
        }
    }

    /// <summary>A key step's keys kept for a later failure (<see cref="KeysNotTaken"/>): <paramref name="sent"/> keys after a count of <paramref name="before"/>.</summary>
    private void RememberSent(Window window, int? before, int sent) =>
        _sent = before is { } count ? (window, count, sent, LineNumber) : null;

    /// <summary>
    /// The NVDA tier, when a step fails or the script fails after its steps: the sentence that says the window took
    /// fewer of the last key step's keys than it sent ("The window took none of the 1 key sent by line 132."), from its
    /// count now; null on the run's own desktop, when every key arrived, and when the window gives no count. A fact added
    /// to the failure, never a failure itself: a key may rightly pass the window's loop by.
    /// </summary>
    public string? KeysNotTaken() =>
        _sent is { } sent && KeyDownsOf(sent.Window) is { } now ? KeysTaken.Sentence(sent.Sent, now - sent.Before, sent.Line) : null;

    /// <summary>How often a walk reads the focused text between two presses.</summary>
    private const int WalkReadMs = 20;

    /// <summary>
    /// The step <c>walk &lt;ms&gt; &lt;presses&gt; &lt;key&gt; ... [| &lt;start of a landing line&gt;]</c> (docs/axKit/automation.md
    /// section 2): the keys pressed in turn, one press every <c>ms</c>, <c>presses</c> times, in the focused text control,
    /// which is read (the channel's <c>text</c>) right before each press, right after it, and every
    /// <see cref="WalkReadMs"/> between, until one pace after the last; <see cref="CaretWalk"/> judges each press and
    /// holds the caret to its line between them, and counts what the window said meanwhile (its timeline, taken before
    /// each press; what it said before the walk is dropped). The step fails when a press did not move as it should or
    /// the caret moved with no key; its detail is the walk's numbers and each failure. On the run's own desktop each
    /// press goes through the channel's <c>keys</c>, handled before the read after it; with NVDA it is a real key
    /// (<see cref="Native.Tap"/>, only while a window of the run is in front), and the read after it waits until the
    /// window's count of key-downs taken (<see cref="KeysTaken"/>) changed, or without a count until the caret moved,
    /// <see cref="CaretWalk.KeyWaitMs"/> at most (<see cref="CaretWalk.Handled"/>), since a real key passes NVDA's hook
    /// and the system's input queue first; a change of the text alone never ends the wait.
    /// </summary>
    private (bool, string?) Walk(string rest)
    {
        if (ScriptLines.BadNumber("walk " + rest) is { } bad)
        {
            return (false, bad);
        }

        var plan = WalkPlan.Parse(rest)!;
        // A walk judges every press itself: the count of an earlier key step is no longer the last keys' fact.
        _sent = null;
        var walk = new CaretWalk(plan.Lands);
        var clock = Stopwatch.StartNew();
        _pressed = [];
        Current.TakeAll();
        if (ReadCaret(clock) is not { } before)
        {
            return (false, "walk: the focus is not in a text control");
        }

        walk.Saw(before);
        for (var i = 0; i <= plan.Presses; i++)
        {
            var due = (long)i * plan.Pace;
            while (clock.ElapsedMilliseconds < due)
            {
                Thread.Sleep((int)Math.Clamp(due - clock.ElapsedMilliseconds, 1, WalkReadMs));
                if (ReadCaret(clock) is not { } read)
                {
                    return (false, "walk: the focus left the text control; " + walk.Report(plan));
                }

                walk.Saw(read);
                before = read;
            }

            walk.Said(Current.TakeAll(), clock.ElapsedMilliseconds);
            if (i == plan.Presses)
            {
                // One pace after the last press, watched as the others were.
                break;
            }

            var key = plan.Keys[i % plan.Keys.Count];
            var at = clock.ElapsedMilliseconds;
            _pressed.Add(new KeyPress(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), key));
            WalkRead? after;
            if (Nvda)
            {
                if (!InFront())
                {
                    return (false, $"no window of the run is in front; {i} of {plan.Presses} presses were made; " + walk.Report(plan));
                }

                // The window's count of key-downs before the key and before each read after it: the read is judged
                // once the window has taken the key (CaretWalk.Handled), never on a change of the text alone.
                var takenBefore = KeyDownsOf(Current);
                int? takenNow;
                Native.Tap(key);
                do
                {
                    takenNow = takenBefore is null ? null : KeyDownsOf(Current);
                    after = ReadCaret(clock);
                }
                while (after is not null && !CaretWalk.Handled(takenBefore, takenNow, before, after, clock.ElapsedMilliseconds - at));
            }
            else
            {
                var answer = Current.Send("keys " + key);
                if (answer.Contains("\"error\"", StringComparison.Ordinal))
                {
                    return (false, answer);
                }

                after = ReadCaret(clock);
            }

            if (after is null)
            {
                return (false, "walk: the focus left the text control; " + walk.Report(plan));
            }

            walk.Pressed(key, at, before, after);
            walk.Saw(after);
            before = after;
        }

        return (walk.Failed == 0, walk.Report(plan));
    }

    /// <summary>
    /// The focused text control as the channel's <c>text</c> gives it, stamped with the walk's clock, and with the
    /// caret's line from <c>focus</c> when it is not among the last lines <c>text</c> gives; null when the focus is in no
    /// text control. Two requests then, each answered on the window's thread: a change of the text between them moves
    /// the caret's number and not its line.
    /// </summary>
    private WalkRead? ReadCaret(Stopwatch clock)
    {
        var read = WalkRead.Of(Current.Send("text"), clock.ElapsedMilliseconds);
        return read is { CaretText: null } ? read.WithFocus(Current.Send("focus")) : read;
    }

    /// <summary>Waits until the clock reads <paramref name="ms"/>: asleep while more than 20 ms are left, then yielding, since a sleep may last a tick of Windows' timer (about 15 ms) longer than asked.</summary>
    internal static void WaitUntil(Stopwatch clock, long ms)
    {
        while (clock.ElapsedMilliseconds < ms)
        {
            var left = ms - clock.ElapsedMilliseconds;
            if (left > 20)
            {
                Thread.Sleep((int)(left - 16));
            }
            else
            {
                Thread.Yield();
            }
        }
    }

    /// <summary>
    /// The listings the run saw (docs/axKit/user-workflows.md WF-2.7), in the order of its steps: the current window's
    /// whole listing at every <c>check commands</c> step, and at every <c>do</c> step whose name found a command a
    /// listing of that one row. They outlive the windows: <see cref="ScriptRunner.Play"/> hands them on in its result.
    /// </summary>
    public IReadOnlyList<WindowCommands> Snapshots => [.. _snapshots];

    /// <summary>
    /// The step <c>template</c> (docs/axTemplate/SPEC.md TP-6): the template of the run's home found by its name
    /// (<see cref="TemplateStep"/>), its lines typed where the window's focus is as <c>type</c> steps with Enter
    /// between them, then the Left keys that put the caret back at its mark. A name no template has fails the step
    /// with the name, and nothing is typed.
    /// </summary>
    private (bool, string?) Template(string rest)
    {
        var (typing, error) = TemplateStep.Of(rest, TemplateStep.Read(_home));
        if (typing is null)
        {
            return (false, error);
        }

        for (var i = 0; i < typing.Lines.Count; i++)
        {
            if (i > 0 && Step("keys enter") is (false, var enterFailed))
            {
                return (false, enterFailed);
            }

            if (typing.Lines[i].Length > 0 && Step("type " + typing.Lines[i]) is (false, var typeFailed))
            {
                return (false, typeFailed);
            }
        }

        return typing.LeftKeys > 0 ? Step("keys " + string.Join(" ", Enumerable.Repeat("left", typing.LeftKeys))) : (true, null);
    }

    /// <summary>
    /// The step <c>do &lt;name&gt;</c> (docs/axKit/user-workflows.md WF-4): the current window is asked for its
    /// commands as data at this moment, the name is resolved among them (<see cref="DoStep.Decide"/>), and the command
    /// is run the way a user runs it. Its key that acts now is pressed exactly as a <c>keys</c> step presses it on
    /// this tier (the channel's keys on the run's desktop; <c>SendInput</c> with NVDA, only while a window of the run
    /// is in front), with that step's wait. A command with no key as data runs by its menu item, the channel's
    /// <c>choose</c>, found by exactly its label and its menus. A passed step's detail says which: "key ctrl+f",
    /// "menu item". Everything else fails the step with nothing pressed: no listing, a notice, a name that finds no
    /// one command, and a key that does not act where the focus is, with the focused control named.
    /// </summary>
    private (bool, string?) Do(string name)
    {
        var window = Current;
        var listing = CommandListing.Read(window.Send("commands data"));
        var decision = DoStep.Decide(listing, name);
        if (listing is not null && decision.Row is { } row)
        {
            // WF-2.7: the one row the name came to, as the window listed it.
            _snapshots.Add(new WindowCommands(listing.App, listing.Notice, [row]));
        }

        switch (decision.Kind)
        {
            case DoKind.Press:
                var pressed = Step("keys " + decision.Chord);
                return pressed.Ok ? (true, decision.Detail) : pressed;
            case DoKind.Choose:
                var before = Nvda ? Speech.LogLength() : 0;
                var chosen = window.Send("choose " + new JsonObject { ["label"] = decision.Row!.Label, ["menu"] = decision.Row.Menu }.ToJsonString());
                if (chosen.Contains("\"error\""))
                {
                    return (false, chosen);
                }

                // The wait of a key press (WF-4.6): a moment on the run's desktop; with NVDA, until it starts to speak.
                if (Nvda)
                {
                    Speech.SettleAfterKey(before, 400);
                }
                else
                {
                    Thread.Sleep(60);
                }

                return (true, decision.Detail);
            case DoKind.NoAct:
                return (false, $"{decision.Detail}: {FocusName(window)}");
            default:
                return (false, decision.Detail);
        }
    }

    /// <summary>The accessible name of the control that has the focus in the window, for a step that says where the focus is; "no control" when none has it.</summary>
    private static string FocusName(Window window)
    {
        try
        {
            using var document = JsonDocument.Parse(window.Send("focus"));
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String
                && name.GetString() is { Length: > 0 } text
                    ? text
                    : "no control";
        }
        catch (JsonException)
        {
            return "no control";
        }
    }

    /// <summary>A step's number (milliseconds, a window's number); a step that holds none fails with its line said, as <see cref="ScriptLines.BadNumber"/> refuses it before a run.</summary>
    public static int Number(string text, string line) =>
        int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new ArgumentException($"\"{line}\" needs a whole number, not \"{text}\"");

    /// <summary>A command through Windows' cmd.exe, by its full path (security rule SR-45), in the run's folder; its output is the step's detail.</summary>
    private (bool, string?) RunCommand(string commandLine)
    {
        var start = new ProcessStartInfo(AxKit.Core.SystemPrograms.Cmd, "/d /s /c \"" + commandLine + "\"")
        {
            WorkingDirectory = temp,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        Window.GuardClaude(start.Environment, StandInFolder);
        // Outside call, program, Workflow commands: a workflow's run step, the command line it holds, through cmd.exe in the
        // run's own folder, waited for up to 60 s.
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(60_000))
        {
            process.Kill(entireProcessTree: true);
            return (false, "did not finish within 60 s");
        }

        var text = (output.Result + error.Result).Trim().Replace("\r\n", " / ");
        return (process.ExitCode == 0, $"exit {process.ExitCode}: {text[..Math.Min(text.Length, 300)]}");
    }

    /// <summary>
    /// A silent 8 kHz mono 16-bit WAV file, made over whatever file is at the path. In a run from axAutomate's window
    /// the path is inside the run's own folder, which the hold in <see cref="StepOf"/> keeps before this is reached
    /// (security rule SR-68): no file outside that folder is ever written over by it.
    /// </summary>
    private static void WriteSilence(string path, int milliseconds)
    {
        var samples = (int)(8000L * milliseconds / 1000);
        using var writer = new BinaryWriter(File.Create(path)); // Data written, workflow-runs: a step's file in the run's temporary folder.
        writer.Write("RIFF"u8);
        writer.Write(36 + samples * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(8000);
        writer.Write(16000);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(samples * 2);
        writer.Write(new byte[samples * 2]);
    }

    private Window Current => _current ?? throw new InvalidOperationException("no window started yet");

    // ---- for the workflow graph's crawl (GraphCrawl, docs/axKit/workflow-graph.md WG-2.2), which no script reaches ----

    /// <summary>One request to the current window's channel, its answer as it came ("places", "events", "goto &lt;id&gt;").</summary>
    public string Ask(string request) => Current.Send(request);

    /// <summary>Every event of the current window's timeline no expectation has taken, now taken.</summary>
    public List<Event> TakeEvents() => Current.TakeAll();

    /// <summary>Whether the current window's process has ended.</summary>
    public bool CurrentEnded => _current is null || _current.EndedByItself;

    /// <summary>
    /// The current window closed and, when it does not close within its time, ended, and left out of the run's end: so
    /// that a window of an app of one window at a time (axStart, axMedia) can be started afresh.
    /// </summary>
    public void EndCurrent()
    {
        if (_current is not { } window)
        {
            return;
        }

        _windows.Remove(window);
        _current = null;
        window.Dispose();
    }

    private (bool, string?) Expect(string rest, int timeoutMs)
    {
        var space = rest.IndexOf(' ');
        var what = space < 0 ? rest : rest[..space];
        var text = space < 0 ? string.Empty : rest[(space + 1)..];
        var window = Current;
        if (what == "closed")
        {
            return Current.WaitClosed(10_000) ? (true, null) : (false, "the window is still open after 10 s");
        }

        if (what == "mcp")
        {
            // A question waits on the user's answer in the window, a window's answer on its thread: up to 60 s, as said does.
            var waited = Stopwatch.StartNew();
            while (waited.ElapsedMilliseconds < 60_000)
            {
                if (_broker?.Take(text) is { } answer)
                {
                    return (true, answer.Length > 400 ? answer[..400] + " …" : answer);
                }

                Thread.Sleep(100);
            }

            return (false, $"no MCP answer holds it; pending: {_broker?.Pending()}");
        }

        if (what == "spoken")
        {
            var until = Stopwatch.StartNew();
            while (until.ElapsedMilliseconds < 15_000)
            {
                if (_speech.Take(text) is { } heard)
                {
                    return (true, string.Join(" | ", heard));
                }

                Thread.Sleep(100);
            }

            return (false, $"NVDA did not say it within 15 s; it said: {string.Join(" | ", _speech.Pending())}");
        }

        if (what == "last")
        {
            return ExpectLast(window);
        }

        if (what == "quiet")
        {
            Thread.Sleep(Number(text, "expect " + rest));
            var said = window.Pending().Where(e => e.Kind == "say").ToList();
            window.TakeAll();
            return said.Count > 0
                ? (false, "said: " + string.Join(" | ", said.Select(e => e.Spoken)))
                : (true, null);
        }

        var timeout = timeoutMs > 0 ? timeoutMs : what == "said" ? 60_000 : 10_000;
        var clock = Stopwatch.StartNew();
        string seen = string.Empty;
        while (clock.ElapsedMilliseconds < timeout)
        {
            if (what == "said")
            {
                if (window.Take(text) is { } taken)
                {
                    var detail = $"{clock.ElapsedMilliseconds} ms: {string.Join(" | ", taken.Events.Select(e => e.Spoken))}";
                    // Later in the announcement the last expectation matched: NVDA was heard for that one already.
                    return Nvda && !taken.Within ? Heard(taken.Events[^1], text, detail) : (true, detail);
                }

                seen = string.Join(" | ", window.Pending().Select(e => e.Spoken));
            }
            else if (what is "focus" or "state" or "list" or "text" or "commands")
            {
                var answer = window.Send(what);
                if (Matches(answer, text))
                {
                    return (true, answer);
                }

                seen = answer;
            }
            else
            {
                return (false, $"unknown expectation {what}");
            }

            Thread.Sleep(100);
        }

        // What NVDA said meanwhile tells where a key went when the window never answered it (a menu opened, NVDA's own
        // command, another program's hotkey).
        var meanwhile = Nvda ? $"; NVDA said meanwhile: {string.Join(" | ", _speech.Pending().Where(h => h != "[cancel]"))}" : string.Empty;
        return (false, $"not within {timeout / 1000} s; seen: {seen}{meanwhile}");
    }

    /// <summary>
    /// <c>expect last</c> (docs/axKit/SPEC.md AX-7.14): after a burst of keys, the window's own record of its last word
    /// (the channel's <c>last</c>: the row a list sent its focus for again, or the window's last announcement, whichever
    /// came later) names the row the list rests on, and came after the last key. Waited for up to 5 s; the window's
    /// timeline is taken, so that what the burst said is not matched by a later expectation. With NVDA, NVDA's own last
    /// word as well (<see cref="NvdaLast"/>), after <c>burst</c> and <c>quick</c> alike.
    /// </summary>
    private (bool, string?) ExpectLast(Window window)
    {
        var clock = Stopwatch.StartNew();
        var seen = string.Empty;
        var rests = false;
        while (clock.ElapsedMilliseconds < 5_000)
        {
            seen = window.Send("last");
            if (LastWord.Rests(seen))
            {
                rests = true;
                break;
            }

            Thread.Sleep(100);
        }

        var windowSaid = rests ? seen : "the last word is not the row the list rests on: " + seen;
        if (!Nvda)
        {
            if (rests)
            {
                window.TakeAll();
            }

            return (rests, windowSaid);
        }

        var (heard, measured) = NvdaLast(window);
        if (rests && heard)
        {
            window.TakeAll();
        }

        return (rests && heard, windowSaid + " || " + measured);
    }

    /// <summary>
    /// The NVDA half of <c>expect last</c> (docs/axKit/SPEC.md AX-7.14): once NVDA's capture log has gained no line for
    /// 1.5 s (10 s at most), NVDA's last word, the last thing it said after the last key of the step before, must name
    /// the row the window's list rests on and no other row of it (<see cref="HeardLast.Fault"/>; the rows are the
    /// channel's <c>list</c>), and NVDA must not have cut it off after starting it (<see cref="HeardLast.Cut"/>). The
    /// detail, passed or failed: the judgement, then the whole timeline from the first key of that step, every key and
    /// every line of the log with its milliseconds, the row the list rests on and NVDA's last word: the data a repair
    /// is chosen from, and on a pass the proof of how close it was. Kept in the run's output and report alone, never
    /// in a log of the apps.
    /// </summary>
    private (bool, string) NvdaLast(Window window)
    {
        if (_pressed.Count == 0)
        {
            return (false, "NVDA: no key was pressed before it to measure from");
        }

        Speech.WaitForQuiet(1500, 10_000);
        var lines = Speech.Since(_pressed[0].At);
        var (rows, resting) = ListRows(window.Send("list"));
        var fault = HeardLast.Fault(HeardLast.Utterance(lines, _pressed[^1].At)?.Text, resting, rows) ?? HeardLast.Cut(lines, _pressed[^1].At);
        var timeline = string.Join(string.Empty, HeardLast.Timeline(_pressed, lines, resting, rows).Select(line => Environment.NewLine + "    " + line));
        return (fault is null, "NVDA: " + (fault ?? "named the row the list rests on") + timeline);
    }

    /// <summary>The rows of the channel's <c>list</c> answer and the one it rests on (empty when none is selected or the answer is no list).</summary>
    private static (IReadOnlyList<string> Rows, string Resting) ListRows(string answer)
    {
        try
        {
            using var document = JsonDocument.Parse(answer);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
            {
                return ([], string.Empty);
            }

            var rows = items.EnumerateArray().Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() ?? string.Empty : string.Empty).ToList();
            var selected = root.TryGetProperty("selected", out var index) && index.ValueKind == JsonValueKind.Number ? index.GetInt32() : -1;
            return (rows, selected >= 0 && selected < rows.Count ? rows[selected] : string.Empty);
        }
        catch (JsonException)
        {
            return ([], string.Empty);
        }
    }

    /// <summary>
    /// A window activated, as the user's switching to it would, before any key or expectation of its own: a start, use
    /// or adopt. On the test desktop that is the window's own thread's activation, which is what makes it say what it
    /// kept for its first activation (AX-7.3); on the user's desktop (the NVDA tier) it is the foreground, and NVDA done
    /// reading the window, since NVDA reads a window that comes up whole and ignores the announcements of a window behind
    /// another program's (announcements were lost under the reading, and a script's second window said things NVDA never
    /// spoke, 2026-10-31).
    /// </summary>
    private void BringToFront(Window window)
    {
        // Security rule SR-116: Every right to the foreground axKit hands on goes to one process by its id.
        // Hosted, this process is the user's foreground app (the F5 just pressed): the right to take the foreground
        // is never handed to the run's windows there, since what they hand to the shell (Explorer, a browser, Open
        // with) lands on the user's own desktop and could take the focus from them. The activation on the run's desktop
        // needs no foreground right.
        if (!hosted || Nvda)
        {
            Native.AllowSetForegroundWindow(window.ProcessId);
        }

        window.Send("activate");
        if (Nvda)
        {
            var everBefore = _everInFront;
            var inFront = InFront(own: true);
            if (Front.StopsRun(inFront, everBefore, Native.ShownWindow(window.ProcessId) != 0))
            {
                // The first window of the whole run cannot come to the front: every script would fail the same way.
                Stopped = Front.CannotTake(Native.ForegroundProgram());
                throw new InvalidOperationException(Stopped);
            }

            var front = Native.ForegroundProcess();
            if (!inFront && _windows.Any(other => other.ProcessId != window.ProcessId && other.ProcessId == front))
            {
                // Another window of the run kept the foreground: the step fails here, where the cause is, and the
                // keys of the next steps never reach the wrong window.
                throw new InvalidOperationException(Front.AnotherOfTheRun);
            }

            Speech.WaitForQuiet(1500);
        }
    }

    /// <summary>
    /// The step <c>away</c> (bundle SPEC AX-7.15; docs/axKit/automation.md section 2): the current window left, as when
    /// another window comes in front of it (the channel's <c>leave</c>: a window of the channel's own is activated on
    /// its thread, so the window gets its deactivation and its control loses the focus, as at Alt+Tab away), then, <see cref="AwayMs"/>
    /// later, come back to as the user's switching to it would, by the one activation of a start, a use and an adopt
    /// (<see cref="BringToFront"/>), unless it shows no window then. A script then expects the focus where it was. The step fails when the window could
    /// not be left (a window put away, or one from before the request); a window that hides as it is left (a hotkey
    /// window, docs/axStart/SPEC.md AS-3.5) stays hidden, on either desktop and with NVDA too, since it is not brought back, which the script expects with <c>expect state</c>.
    /// </summary>
    private (bool Ok, string? Detail) Away()
    {
        var window = Current;
        // With NVDA the desktop is the user's, where a window of the window's own process taking the activation is not
        // another program in front (a hotkey window hides only for another program, AS-3.5, and only at its one
        // deactivation): the channel's own window is not made at all, and the runner takes the foreground straight from
        // the window for a window of its own process, as Alt+Tab to another program does. On the hidden desktop the
        // channel's window alone leaves it, as it always did.
        using var other = Front.LeavesToRunnersWindow(Nvda) ? new RunnerWindow() : null;
        if (other is not null)
        {
            if (window.Send("state").Contains("\"visible\":false", StringComparison.Ordinal) || other.Handle == 0)
            {
                return (false, "the window could not be left: it shows no window, or the runner's own window could not be made");
            }

            // The right to the foreground is the runner's own, given by its process id inside TakeForeground. Its Alt
            // press reaches the window under test as a key down alone, which opens no menu; the window then loses the front.
            Native.TakeForeground(other.Handle, Environment.ProcessId);
            if (!Front.LeftForRunner(Native.ForegroundProcess(), Environment.ProcessId))
            {
                return (false, "the window could not be left: the runner's own window did not get the foreground");
            }
        }
        else
        {
            var left = window.Send("leave");
            if (!left.Contains("\"ok\":true", StringComparison.Ordinal))
            {
                return (false, "the window could not be left: " + left);
            }
        }

        // What the leaving set going on the window's thread (a hotkey window's hide, a deactivation's own work) is
        // handled before the return, as a person away for a moment gives it the time.
        Thread.Sleep(AwayMs);
        // The window's own state says whether it shows (the channel's "visible", as a script's expect state reads it):
        // it holds on either desktop, where the windows of a process are listed for the user's desktop only.
        var hid = window.Send("state").Contains("\"visible\":false", StringComparison.Ordinal);
        if (!Front.BringsBackAfterAway(windowShows: !hid))
        {
            return (true, Front.AwayHidden);
        }

        BringToFront(window);
        return (true, $"left, and activated again {AwayMs} ms later");
    }

    /// <summary>How long the step <c>away</c> stays away: one fixed moment, the step's own, no measure of anything.</summary>
    public const int AwayMs = 300;

    /// <summary>The NVDA tier: whether a window of any script of this process's run has been in front yet (<see cref="Front.StopsRun"/>).</summary>
    private static bool _everInFront;

    /// <summary>
    /// The NVDA tier: why the whole run stops, null while it goes on. Set when the first window of the run could not
    /// be brought to the front (<see cref="Front.CannotTake"/>); the command line reads it after each script and runs
    /// no further one.
    /// </summary>
    public static string? Stopped { get; private set; }

    /// <summary>
    /// The NVDA tier: whether a window of this run is in front, bringing the current one back (up to 3 s) when another
    /// program's is, such as the user's own window after a test window closed, or the desktop as a pass begins: the
    /// window is asked first, and then the runner takes the foreground for it itself (<see cref="Front.At"/>).
    /// </summary>
    private bool InFront() => InFront(own: false);

    /// <summary>
    /// As <see cref="InFront()"/>; with <paramref name="own"/> (right after a start, a use or an adopt) the current
    /// window itself must be in front when it shows, and is brought there by the same moves when another window of
    /// the run is (<see cref="Front.Is"/>).
    /// </summary>
    private bool InFront(bool own)
    {
        for (var look = 0; look < Front.Looks; look++)
        {
            var front = Native.ForegroundProcess();
            var current = _current;
            var currentShows = own && current is not null && Native.ShownWindow(current.ProcessId) != 0;
            if (Front.Is(own, currentShows, current is not null && current.ProcessId == front, _windows.Any(window => window.ProcessId == front)))
            {
                _everInFront = true;
                return true;
            }

            if (_current is not null)
            {
                try
                {
                    switch (Front.At(look))
                    {
                        case FrontMove.Ask:
                            // Security rule SR-116: Every right to the foreground axKit hands on goes to one process by its id.
                            Native.AllowSetForegroundWindow(_current.ProcessId);
                            _current.Send("activate");
                            break;
                        case FrontMove.Take:
                            TakeFront(_current);
                            break;
                    }
                }
                catch (Exception error) when (error is IOException or InvalidOperationException or TimeoutException)
                {
                    // The current window has closed: nothing of the run to bring back.
                    return false;
                }
            }

            Thread.Sleep(100);
        }

        return false;
    }

    /// <summary>
    /// The NVDA tier: the runner takes the foreground for the window (<c>Native.TakeForeground</c>, one Alt key
    /// press), then the window activates itself as on any start, and says whether the Alt key's release left its menu
    /// bar active; if so, Escape leaves the menu, pressed only while that very window is in front, and the window is
    /// asked again (an open menu takes two). A window that shows nothing (hidden, put away) is left as it is.
    /// </summary>
    private static void TakeFront(Window window)
    {
        var handle = Native.ShownWindow(window.ProcessId);
        if (handle == 0)
        {
            return;
        }

        Native.TakeForeground(handle, window.ProcessId);
        var answer = window.Send("activate");
        for (var press = 0; press < 2 && Front.LeavesMenu(Native.ForegroundProcess() == window.ProcessId, answer.Contains("\"menu\":true", StringComparison.Ordinal)); press++)
        {
            Native.Keys("escape", () => Native.ForegroundProcess() == window.ProcessId);
            answer = window.Send("activate");
        }
    }

    /// <summary>
    /// The NVDA tier's second half of <c>expect said</c>: what the window announced, NVDA must speak too,
    /// within 5 s, so that every app script is an NVDA check when run with --nvda. By the kind of the event the
    /// expectation matched: an announcement must be heard with the expectation's words; a focus move by the control's
    /// name alone, since NVDA says the role and the value in its own words; a value or a sound is not speech of the
    /// window's and passes as it is (a value the script expects by its text would otherwise fail here).
    /// </summary>
    private (bool, string?) Heard(Event matched, string text, string detail)
    {
        string words;
        switch (matched.Kind)
        {
            case "say":
                words = Window.Wanted(text).Words;
                break;
            case "focus":
                var role = matched.Text.IndexOf(" (", StringComparison.Ordinal);
                words = role > 0 ? matched.Text[..role] : matched.Text;
                break;
            default:
                return (true, detail);
        }

        if (words.Trim().Length == 0)
        {
            return (true, detail);
        }

        // NVDA's order and the window's differ by a step now and then: a notice closing announces "Not found" and then
        // gives the focus back, and NVDA says the focus first. What the last check took is looked at again, so that two
        // neighbours may come in either order.
        var before = _lastHeard.FindIndex(line => line.Contains(words, StringComparison.OrdinalIgnoreCase));
        if (before >= 0)
        {
            // Spent: a repeated expectation must hear NVDA again.
            _lastHeard.RemoveAt(before);
            return (true, detail + " || NVDA: with the one before");
        }

        // Five seconds is the mark; ten more tell a slow NVDA from a silent one, the step failed all the same.
        var until = Stopwatch.StartNew();
        while (until.ElapsedMilliseconds < 15_000)
        {
            if (_speech.Take(words) is { } heard)
            {
                // What came before the match, for a neighbour said in the other order; the match itself is spent.
                _lastHeard = heard.Take(heard.Count - 1).Where(h => h != "[cancel]").ToList();
                var spoken = string.Join(" | ", heard.Where(h => h != "[cancel]"));
                return until.ElapsedMilliseconds <= 5_000
                    ? (true, detail + " || NVDA: " + spoken)
                    : (false, $"{detail} || NVDA spoke it only after {until.ElapsedMilliseconds / 1000} s: {spoken}");
            }

            Thread.Sleep(100);
        }

        return (false, $"{detail} || NVDA did not speak it within 15 s; it said: {string.Join(" | ", _speech.Pending())}");
    }

    private (bool, string?) Refuse(string rest)
    {
        // A line no reader checked (the command line plays a script's lines as they are) fails here, never passes.
        if (ScriptLines.JoinedRefusal("refuse " + rest) is { } joined)
        {
            return (false, joined);
        }

        var space = rest.IndexOf(' ');
        var text = rest[(space + 1)..];
        Thread.Sleep(2000);
        var verb = rest[..space];
        // Every kind judges what it read without the run's own paths (RunPaths): a word of the run's folder's name, or
        // of its home folder, in a title is no failure; the failure line says what was met, whole, as before.
        if (verb is "focus" or "state" or "list" or "text" or "commands")
        {
            var answer = Current.Send(verb);
            return Matches(answer, text, temp) ? (false, answer) : (true, null);
        }

        if (verb == "mcp")
        {
            // An answer that must not come (an axPass window listed): the answers waiting, none taken.
            return _broker?.Waiting(text, temp) is { } seen ? (false, seen) : (true, null);
        }

        if (rest.StartsWith("spoken", StringComparison.Ordinal))
        {
            // A typed character is said before the sentence its key brings, and the expectation of that sentence took
            // it along: a refused character is looked for there too, in what came before the last sentence matched.
            var heard = text.Length == 1 ? _lastHeard.Concat(_speech.Pending()) : _speech.Pending();
            var spoken = heard.FirstOrDefault(said => Speech.Holds(RunPaths.Judged(said, text, temp), text));
            return spoken is null ? (true, null) : (false, "NVDA said: " + spoken);
        }

        // Of the kind the mark names (Window.Wanted): a refused text never fails on a sound of the same name left over.
        var (fits, words) = Window.Wanted(text);
        var bad = Current.Pending().FirstOrDefault(e => fits(e) && !Current.StaleSound(e) && RunPaths.Judged(e.Spoken, words, temp).Contains(words, StringComparison.OrdinalIgnoreCase));
        if (bad is null && Current.WithinLast(text, temp))
        {
            return (false, "said later in the last announcement matched");
        }

        return bad is null ? (true, null) : (false, $"said at {bad.Ms} ms: {bad.Spoken}");
    }

    /// <summary>
    /// A JSON answer as plain text: every value, its escapes read, joined with " | ", the members as "name: value", so
    /// that a path with backslashes or quotes in it matches the text a script holds.
    /// </summary>
    private static string Flattened(string json)
    {
        try
        {
            var text = new StringBuilder();
            Flatten(JsonSerializer.Deserialize<JsonElement>(json), text);
            return text.ToString();
        }
        catch (JsonException)
        {
            return json;
        }

        static void Flatten(JsonElement element, StringBuilder text)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var member in element.EnumerateObject())
                    {
                        text.Append(member.Name).Append(": ");
                        Flatten(member.Value, text);
                    }

                    break;
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        Flatten(item, text);
                    }

                    break;
                case JsonValueKind.String:
                    text.Append(element.GetString()).Append(" | ");
                    break;
                default:
                    text.Append(element.ToString()).Append(" | ");
                    break;
            }
        }
    }

    /// <summary>
    /// Whether an answer holds the text: as sent, with its quote and backslash escapes read, or flattened to its values.
    /// One text, never split: a palette line's label with its menus ("Due date, Options, Sort by") is one line of the
    /// <c>commands</c> answer, and several lines joined (<c>"A, Context","B, Context"</c>) match only side by side in that
    /// order, which is why <see cref="ScriptLines.JoinedRefusal"/> refuses such a refusal. With
    /// <paramref name="runFolder"/> (a refusal), each of the three forms is judged without the run's own paths
    /// (<see cref="RunPaths.Judged"/>); an expectation gives none.
    /// </summary>
    public static bool Matches(string answer, string text, string? runFolder = null)
    {
        return Holds(answer)
            || Holds(answer.Replace("\\\"", "\"").Replace("\\\\", "\\"))
            || Holds(Flattened(answer));

        bool Holds(string form) => (runFolder is null ? form : RunPaths.Judged(form, text, runFolder)).Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The one place a window becomes the run's current window: <c>start</c>, <c>adopt</c> and <c>use</c> come through
    /// it, and the windows <c>Window.Start</c> and <c>Window.Attach</c> make go straight into it (<c>SensitiveStepsTests</c>
    /// reads this file for both). Hosted (axAutomate's window), a window whose app is sensitive, or that does not say
    /// its app, is refused here (<see cref="Refused"/>, the second hold of <see cref="SensitiveSteps"/>): the step fails
    /// with the refusal, "This workflow stops here: this step uses axPass, ...", a window new to the run is ended
    /// without being made the run's, and no step reaches it. <paramref name="added"/>:
    /// a window new to the run (a start, an adopt), which is added, waited for until it has its first focus and
    /// brought in front; otherwise one of the run's already (a use).
    /// </summary>
    private (bool Ok, string? Detail) Bind(Window window, bool added)
    {
        if (Refused(window) is { } refusal)
        {
            if (added)
            {
                window.End();
            }

            return (false, refusal);
        }

        _current = window;
        if (added)
        {
            _windows.Add(window);
            window.WaitForFocus();
            BringToFront(window);
            return (true, $"process {window.ProcessId}");
        }

        // A window that has already ended (a hidden one that another window asked to end, axChatCloud's script 90) is
        // made current without being brought to the front, whose pipe is gone, so that expect closed can follow; left
        // so, the end still fails the run as one by itself (Finish).
        if (!window.EndedByItself)
        {
            BringToFront(window);
        }

        return (true, null);
    }

    /// <summary>
    /// Hosted, why the window may not be the run's (<see cref="SensitiveSteps.OfWindow"/>, AU-6b.10), from its app as
    /// its channel's first answer names it (<see cref="Window.App"/>, never its title); null always on the command
    /// line, whose check runs play the sensitive apps' own scripts.
    /// </summary>
    private string? Refused(Window window) => hosted ? SensitiveSteps.OfWindow(window.App, Dispatch.Apps, Dispatch.Former) : null;

    /// <summary>
    /// Hosted, why a <c>start</c> or <c>launch</c> with these arguments may not start its process
    /// (<see cref="SensitiveSteps.OfStart"/>): they name a sensitive app by its verb or a file of its kind, which this
    /// asks before the process starts; what they do not name, <see cref="Bind"/> holds. Null always on the command line.
    /// </summary>
    private string? RefusedStart(string arguments) => hosted ? SensitiveSteps.OfStart(arguments, Dispatch.Apps, Dispatch.Former) : null;

    /// <summary>
    /// A window the app started (it inherits the run's automation variables): the newest axKit process with a pipe that
    /// is not one of the run's. Only a process of the run's own program file, by its full path, is given the run's
    /// secret; one whose file cannot be read is passed over as not the run's.
    /// </summary>
    private (bool, string?) Adopt()
    {
        var clock = Stopwatch.StartNew();
        var known = _windows.Select(window => window.ProcessId).ToHashSet();
        var name = Path.GetFileNameWithoutExtension(exe);
        while (clock.ElapsedMilliseconds < 15_000)
        {
            // Hosted, only a process the run's own windows started: never one of the user's own windows.
            var family = hosted ? Family() : null;
            foreach (var process in Process.GetProcessesByName(name).OrderByDescending(p => p.Id))
            {
                if (known.Contains(process.Id) || (family is not null && !family.Contains(process.Id)) || !IsRunProgram(process) || Window.Attach(process, _secret) is not { } window)
                {
                    continue;
                }

                return Bind(window, added: true);
            }

            Thread.Sleep(200);
        }

        return (false, "no new axKit window within 15 s");
    }

    /// <summary>Whether the process's own program file is the run's, by its full path (as <see cref="Sweep"/> asks); false when it cannot be read.</summary>
    private bool IsRunProgram(Process process)
    {
        try
        {
            return string.Equals(process.MainModule?.FileName, exe, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // Ended meanwhile, or not the user's to read: not the run's.
            return false;
        }
    }

    /// <summary>Every window's whole timeline, for the report.</summary>
    public string Timeline()
    {
        var text = new StringBuilder();
        foreach (var window in _windows)
        {
            text.AppendLine($"window {_windows.IndexOf(window) + 1} (process {window.ProcessId}):");
            foreach (var e in window.Everything())
            {
                text.AppendLine($"  {e.Ms,7} ms  {e.Spoken}");
            }
        }

        return text.ToString();
    }

    public string LastOfTimeline(int count)
    {
        if (_current is null)
        {
            return string.Empty;
        }

        var text = new StringBuilder("  the last of the timeline:\n");
        var all = _current.Everything();
        foreach (var e in all.Skip(Math.Max(0, all.Count - count)))
        {
            text.AppendLine($"  {e.Ms,7} ms  {e.Spoken}");
        }

        return text.ToString();
    }

    /// <summary>
    /// The processes the run may have made: the runner's descendants on the command line; hosted (axAutomate's window),
    /// the processes the run started itself, still the ones it started (their start times), with their descendants,
    /// never the window's other children, which are the user's own windows.
    /// </summary>
    private HashSet<int> Family()
    {
        if (!hosted)
        {
            return Native.Descendants(Environment.ProcessId);
        }

        var family = new HashSet<int>();
        KeyValuePair<int, DateTime>[] started;
        lock (_started)
        {
            started = [.. _started];
        }

        foreach (var (id, startedAt) in started)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                if (process.StartTime != startedAt)
                {
                    continue;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                continue;
            }

            family.Add(id);
            family.UnionWith(Native.Descendants(id));
        }

        return family;
    }

    /// <summary>
    /// The run's family as it is now kept with each process's start time (<see cref="_seen"/>), so that the end of the run
    /// still finds a process whose starter ended meanwhile. A number read again keeps the newer start time.
    /// </summary>
    private void Remember()
    {
        foreach (var (id, started) in StartTimes(Family()))
        {
            _seen[id] = started;
        }
    }

    /// <summary>
    /// The window closed during a run and the run did not end within its wait (a step waiting, a window that hangs
    /// without closing its pipe): every process the run started, still the one it started (its start time), ended with
    /// its process tree, from any thread, so that the run's thread, its pipes broken, reaches its end and the process
    /// can go. Never a process the run did not start. Returns how many it ended.
    /// </summary>
    public int Abandon()
    {
        KeyValuePair<int, DateTime>[] started;
        lock (_started)
        {
            started = [.. _started];
        }

        var ended = 0;
        foreach (var (id, startedAt) in started)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                if (process.HasExited || process.StartTime != startedAt)
                {
                    continue;
                }

                process.Kill(entireProcessTree: true);
                ended++;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Ended meanwhile, or not the user's to read: nothing of the run's.
            }
        }

        return ended;
    }

    /// <summary>What the end of the run ended besides its own windows (<see cref="Sweep"/>), one line each for the report; no failure.</summary>
    public List<string> Swept { get; } = [];

    /// <summary>Closes every window and says what went wrong outside the steps: a process that ended by itself, an ERROR in a log. A thread still held and a key still down are let go first.</summary>
    public List<string> Finish()
    {
        // A window's thread still held by the step hold is resumed before anything is asked of the windows: the key
        // step resumes it in its finally, and this is the second guard, so that no path leaves a window frozen.
        _holding?.End();
        _holding = null;
        // A key still held down by the step held is let go before anything else: the step lets it go in its finally,
        // and this is the second guard, so that no path leaves a key down on the keyboard.
        LetGo();
        var problems = new List<string>();
        var known = _windows.Select(window => window.ProcessId).ToHashSet();
        // The runner's descendants are read before its windows close: a window started by a window of the run is found
        // through its parent only while that parent lives. Each is kept with its start time, so that a number reused by
        // another process before the sweep is never taken for it.
        var family = StartTimes(Family());
        _broker?.Dispose();
        _broker = null;
        foreach (var window in _windows)
        {
            if (window.EndedByItself)
            {
                problems.Add($"window {_windows.IndexOf(window) + 1} (process {window.ProcessId}) ended by itself, exit code {window.ExitCode}");
            }

            window.Dispose();
        }

        _windows.Clear();
        Sweep(known, family);
        if (_desktop != 0)
        {
            Native.CloseDesktop(_desktop);
        }

        var logs = Path.Combine(_home, "AxKit", "logs");
        if (Directory.Exists(logs))
        {
            foreach (var file in Directory.GetFiles(logs, "*.log"))
            {
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    // A refusal under the run's guard (AutomationEnvironment.GuardRefusals) is never allowed.
                    if (!line.Contains(" ERROR ", StringComparison.Ordinal)
                        || (_allowed.Any(allowed => line.Contains(allowed, StringComparison.OrdinalIgnoreCase))
                            && !AutomationEnvironment.GuardRefusals.Any(sentence => line.Contains(sentence, StringComparison.Ordinal))))
                    {
                        continue;
                    }

                    // An exception's own lines follow its ERROR line without a time stamp: in the report, so that a
                    // crash can be read without the run's log, which goes with its folder.
                    var problem = new StringBuilder($"{Path.GetFileName(file)}: {line}");
                    for (var j = i + 1; j < lines.Length && j <= i + 8 && lines[j].Length > 0 && !char.IsDigit(lines[j][0]); j++)
                    {
                        problem.Append(" / ").Append(lines[j].Trim());
                    }

                    problems.Add(problem.ToString());
                }
            }
        }

        return problems;
    }

    /// <summary>
    /// Ends every process of the run's program file that the run made and does not know as a window: a window a window
    /// of the run started that the script never adopted, or one whose adopt failed (otherwise it would stay in front,
    /// and the scripts after it could not bring theirs up). A process counts as the run's only
    /// when its program file is the run's exe, by its full path, and it is a descendant of the runner (read before the
    /// windows closed and again now) or has a window on the run's own desktop: never by the name alone, so the user's
    /// own axKit, whatever its path, is never touched. A descendant read before any step counts too (<see cref="_seen"/>):
    /// a process whose starter a step closed has no parent of the run at the end, and with NVDA listening the run has no
    /// desktop of its own to find it on. Every number is checked against the start time read when it was
    /// found, and the process must have started at or after the runner itself, so a number reused meanwhile by another
    /// process is never ended. Each is ended with its process tree, one line in the report.
    /// </summary>
    private void Sweep(HashSet<int> known, Dictionary<int, DateTime> family)
    {
        var ours = new Dictionary<int, DateTime>(family);
        foreach (var (id, started) in StartTimes(Family()))
        {
            ours.TryAdd(id, started);
        }

        if (_desktop != 0)
        {
            foreach (var (id, started) in StartTimes(Native.DesktopProcesses(_desktop)))
            {
                ours.TryAdd(id, started);
            }
        }

        foreach (var (id, started) in _seen)
        {
            ours.TryAdd(id, started);
        }

        ours.Remove(Environment.ProcessId);
        DateTime runnerStarted;
        using (var runner = Process.GetCurrentProcess())
        {
            // Hosted, the window's process began long before the run: the run's own beginning is the bound.
            runnerStarted = hosted ? _began : runner.StartTime;
        }

        foreach (var id in ours.Keys.Where(id => !known.Contains(id)).Order())
        {
            Process process;
            try
            {
                process = Process.GetProcessById(id);
            }
            catch (ArgumentException)
            {
                continue;
            }

            using (process)
            {
                try
                {
                    if (process.HasExited
                        || process.StartTime != ours[id]
                        || process.StartTime < runnerStarted
                        || !IsRunProgram(process))
                    {
                        continue;
                    }

                    process.Kill(entireProcessTree: true);
                    Swept.Add($"ended process {id}, a process of the run's program not among its windows, with its process tree");
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    // Ended meanwhile, or not the user's to read: not the run's.
                }
            }
        }
    }

    /// <summary>
    /// The start time of each process that is still running, read now; a process that has ended or cannot be read is
    /// left out, and so is never ended.
    /// </summary>
    private static Dictionary<int, DateTime> StartTimes(IEnumerable<int> ids)
    {
        var times = new Dictionary<int, DateTime>();
        foreach (var id in ids)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                times[id] = process.StartTime;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Ended meanwhile, or not the user's to read.
            }
        }

        return times;
    }
}

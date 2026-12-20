using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The last word after a burst of arrows is the row the list rests on (docs/axKit/SPEC.md AX-7.14; the maintainer's
/// report of 2026-11-30: arrowing quickly through a question's answers he sometimes heard the one before the one he
/// landed on). The investigation found no cause in axKit's code: every move raised its events in order, ending on the
/// last row, and NVDA races with a busy window. So once the keys of a burst have all been handled, at the
/// first idle moment of the window's thread, the list says its resting row once more: a list the user moves in sends
/// the focus event for it again (NVDA drops a duplicate of what it said last, so nothing is said twice), and a list
/// said in axKit's own words (the hotkey windows' list under the field, the command palette) says its row then, once
/// per burst, in place of once per key. The focus event alone is not enough when the window was held up while the
/// keys came (measured on 2026-12-16): after a key that waited for the window (<see cref="KeyTaken"/>) a list the
/// user moves in says its row in axKit's own words as well. One piece for every list: <see cref="AxKitList"/> holds one, and so do the
/// control area's two lists (a question's answers), which cannot derive from it; <c>ListTests</c> holds every list
/// class of the bundle to it.
/// </summary>
public sealed class RestingRow
{
    private readonly ListBox _list;
    private readonly Action<int> _focusAgain;

    /// <summary>How deep the list is in handling a key message (its own window procedure).</summary>
    private int _inKey;

    /// <summary>What is to be done at the next idle moment; null when nothing waits.</summary>
    private Action? _waiting;

    /// <param name="list">The list whose resting row is said.</param>
    /// <param name="focusAgain">The list's own <c>AccessibilityNotifyClients(AccessibleEvents.Focus, index)</c>, which only the list itself may call.</param>
    public RestingRow(ListBox list, Action<int> focusAgain)
    {
        _list = list;
        _focusAgain = focusAgain;
        _pause.Tick += (_, _) => RunOver();
        list.Disposed += (_, _) => _pause.Dispose();
    }

    /// <summary>Whether the keys come as a quick run (<see cref="KeyRun"/>), by their own times.</summary>
    private readonly KeyRun _run = new();

    /// <summary>The pause after the last key of a quick run; when it passes without a key, the run is over (<see cref="RunOver"/>).</summary>
    private readonly System.Windows.Forms.Timer _pause = new() { Interval = KeyRun.GapMs };

    /// <summary>
    /// The rows the focus was sent again for, by the list's name and the row's words, for the automation channel's
    /// record (its <c>last</c>, which a window script's <c>expect last</c> reads); never anything else.
    /// </summary>
    public static event Action<string, string>? Rested;

    /// <summary>Whether a window message is a key's, which the list's window procedure counts (<see cref="KeyBegins"/>).</summary>
    public static bool IsKey(int message) => message is 0x0100 or CharMessage or 0x0104;

    /// <summary>The list's window procedure starts on a key message: a selection change until <see cref="KeyEnds"/> is the user's key.</summary>
    public void KeyBegins(int message, nint key)
    {
        _inKey++;
        KeyTaken(message, key);
    }

    /// <summary>Whether a key of this burst waited for the window's thread (<see cref="KeyTaken"/>); given up at rest.</summary>
    private bool _heldUp;

    /// <summary>The row the list was on as its last key message reached it (<see cref="KeyTaken"/>): at rest, the same row means that key moved nothing.</summary>
    private int _rowAtKey = -1;

    /// <summary>
    /// A key message reaches the list, called while that message is the one the thread took last: when the key waited
    /// for the window's thread (<see cref="KeyWait.HeldUp"/>, its message time against the clock now), the burst is
    /// marked, and at rest the list says its row in axKit's own words as well (<see cref="SendFocus"/>). Measured with
    /// NVDA on 2026-12-16 (the step <c>hold</c> of a window script): while the window is held up NVDA waits in its
    /// question about a row; when the window answers, NVDA says that row late, its own queued key presses cut the
    /// speech, and it drops the focus event of the resting row when that row is the one it already holds. Silence, or
    /// the word "selected" alone, where the resting row belongs. <paramref name="key"/> is the message's own (its
    /// WParam): a modifier pressed or held is no key of the list's and changes nothing here
    /// (<see cref="KeyRun.IsModifier"/>).
    /// </summary>
    public void KeyTaken(int message, nint key)
    {
        if (message != CharMessage && KeyRun.IsModifier((int)key))
        {
            return;
        }

        _rowAtKey = _list.SelectedIndex;
        var pressed = User32.GetMessageTime();
        if (KeyWait.HeldUp(pressed, Environment.TickCount))
        {
            _heldUp = true;
        }

        // A key of a run: the pause starts again when this key's row is at rest, so nothing is said inside the run.
        // A press counts once: the character message a letter's press brings with it carries the press's own time,
        // and counted too it would make a run of one typed letter, whose row would be said twice.
        if (message != CharMessage)
        {
            _run.Key(pressed);
        }

        _pause.Stop();
        _countedAgain = false;
    }

    /// <summary>The clock as the pause was last started (<see cref="StartPause"/>), for <see cref="RunOver"/>'s question whether the window was free to count it.</summary>
    private int _pauseFrom;

    /// <summary>The pause of this run was counted a second time, because the first count was held up (<see cref="RunOver"/>); once a run, so that a window that is always slow still says its row.</summary>
    private bool _countedAgain;

    /// <summary>The pause after a key of a quick run starts, or starts again.</summary>
    private void StartPause()
    {
        _pause.Stop();
        _pauseFrom = Environment.TickCount;
        _pause.Start();
    }

    /// <summary>WM_CHAR, the character a key press brought.</summary>
    private const int CharMessage = 0x0102;

    /// <summary>
    /// A quick run of keys is over (the maintainer's choice of 2026-12-17, "Say the row when keys stop"): the list
    /// says the row it rests on in axKit's own words, one notification, interrupting, once for the whole run and
    /// never between two of its keys. NVDA may have said that row already, and then it is heard twice, begun by NVDA
    /// and said again; it may also have said the row before it last, or nothing, and then these are the words that
    /// are right. A single key is no run and is left to the screen reader alone. A pause that was held up
    /// (<see cref="KeyRun.PauseHeld"/>) is counted once more before anything is said: its timer came late, so the
    /// window's thread was not free while it ran, and a key of the run can still be on its way. Heard with NVDA on
    /// 2026-12-19 (the step <c>hold</c> between two arrows and a third): the list said the row of the second arrow as
    /// its thread came back, 7 ms before the third arrow reached it, and those words were NVDA's last.
    /// </summary>
    private void RunOver()
    {
        _pause.Stop();
        if (!_run.Ran)
        {
            return;
        }

        if (!_countedAgain && KeyRun.PauseHeld(_pauseFrom, Environment.TickCount))
        {
            _countedAgain = true;
            StartPause();
            return;
        }

        _countedAgain = false;
        _run.Over();
        var index = _list.SelectedIndex;
        if (_list.IsDisposed || !_list.Focused || index < 0 || index >= _list.Items.Count)
        {
            return;
        }

        var row = _list.Items[index]?.ToString() ?? string.Empty;
        if (row.Length > 0)
        {
            SayRow(row);
        }
    }

    /// <summary>
    /// The row in axKit's own words, on the list itself, at the door: a row moved over is no action, so it is not
    /// among the window's recent actions, which its Announce would add it to (docs/axKit/reports.md RP-4.2). The one
    /// place the words are said, for a hold, an edge and the end of a run alike.
    /// </summary>
    private void SayRow(string row) => EventDoor.SayOn(EventKind.Landed, _list, row, true);

    /// <summary>Whether a key met an end of the list (<see cref="EdgeMet"/>); given up at rest.</summary>
    private bool _atEdge;

    /// <summary>
    /// A key met an end of the list and moved nothing (AX-8.6): at rest the list says the row it stays on, in axKit's
    /// own words, after the edge sound its caller raised. NVDA says nothing there by itself, since nothing changed,
    /// and it drops a focus event of the row it already holds, so the words are the only way the row is heard.
    /// </summary>
    public void EdgeMet()
    {
        _atEdge = true;
        AtRest(SendFocus);
    }

    /// <summary>The key message handled.</summary>
    public void KeyEnds() => _inKey--;

    /// <summary>The list's selection changed: on the user's key (or with <paramref name="keyed"/>, a key or a command's move the list counted itself), its resting row is sent again once the burst is over.</summary>
    public void SelectionChanged(bool keyed = false)
    {
        if (_inKey > 0 || keyed)
        {
            AtRest(SendFocus);
        }
    }

    /// <summary>
    /// <paramref name="act"/> done at the first idle moment of the window's thread, when every key of a burst has been
    /// handled; a second ask before then takes the first one's place, so that it is done once per burst.
    /// </summary>
    public void AtRest(Action act)
    {
        var first = _waiting is null;
        _waiting = act;
        if (first)
        {
            Application.Idle += OnIdle;
        }
    }

    private void OnIdle(object? sender, EventArgs e)
    {
        Application.Idle -= OnIdle;
        var act = _waiting;
        _waiting = null;
        if (!_list.IsDisposed)
        {
            act?.Invoke();
        }
    }

    /// <summary>
    /// The focus event sent again for the row the list rests on, while the list has the focus; and after a burst in
    /// which a key waited for the window (<see cref="KeyTaken"/>), the row said in axKit's own words too, one
    /// notification on the list, interrupting: NVDA cannot drop those as it drops the focus event of a row it already
    /// holds, so they are the last word. The log gets one line without content, so that a user's own log says how
    /// often their window is held up. The same words after a key that met an end of the list (<see cref="EdgeMet"/>).
    /// </summary>
    private void SendFocus()
    {
        var heldUp = _heldUp;
        var atEdge = _atEdge;
        _heldUp = false;
        _atEdge = false;
        var index = _list.SelectedIndex;
        if (!_list.Focused || index < 0 || index >= _list.Items.Count)
        {
            return;
        }

        var row = _list.Items[index]?.ToString() ?? string.Empty;
        _focusAgain(index);
        Rested?.Invoke(_list.AccessibleName ?? string.Empty, row);
        if (row.Length == 0)
        {
            return;
        }

        if (!(heldUp || atEdge))
        {
            if (!_run.Ran)
            {
                return;
            }

            if (index == _rowAtKey)
            {
                // The run's last key moved no row and changed the row's words instead (Space, which selects it): that
                // key has its own word ("Selected, 2 selected"), which the row said after it would cut off. The run
                // is over unsaid (found by axFile's first window script, 2026-12-18).
                _run.Over();
                _pause.Stop();
                return;
            }

            // The row is at rest after a key of a quick run: said when the run is over, not now (RunOver).
            StartPause();
            return;
        }

        // Said now, for the hold or the edge, and the pause stopped: a run that ends here needs no second saying. The
        // run itself is not ended: a key that follows within the run's gap goes on with it, and its row is said when
        // the keys have stopped. Ended here, such a key was a single one, left to the screen reader, and the words
        // said here for the row before it were the last ones heard (the pass with NVDA of 2026-12-19: three arrows
        // held up and a fourth 120 ms after the third).
        _pause.Stop();
        if (heldUp)
        {
            Log.Info("A list key waited for the window; the list said its resting row itself");
        }

        // One notification for both reasons, since two raised back to back are not both spoken (AX-7.3).
        SayRow(row);
    }
}

namespace AxKit.Forms;

/// <summary>
/// The last word after a burst of arrows is the row the list rests on (docs/axKit/SPEC.md AX-7.14; the maintainer's
/// report of 2026-11-30: arrowing quickly through a question's answers he sometimes heard the one before the one he
/// landed on). The investigation found no cause in axKit's code: every move raised its events in order, ending on the
/// last row, and NVDA likely races with a busy window. So once the keys of a burst have all been handled, at the
/// first idle moment of the window's thread, the list says its resting row once more: a list the user moves in sends
/// the focus event for it again (NVDA drops a duplicate of what it said last, so nothing is said twice), and a list
/// said in axKit's own words (the hotkey windows' list under the field, the command palette) says its row then, once
/// per burst, in place of once per key. One piece for every list: <see cref="AxKitList"/> holds one, and so do the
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
    }

    /// <summary>
    /// The rows the focus was sent again for, by the list's name and the row's words, for the automation channel's
    /// record (its <c>last</c>, which a window script's <c>expect last</c> reads); never anything else.
    /// </summary>
    public static event Action<string, string>? Rested;

    /// <summary>Whether a window message is a key's, which the list's window procedure counts (<see cref="KeyBegins"/>).</summary>
    public static bool IsKey(int message) => message is 0x0100 or 0x0102 or 0x0104;

    /// <summary>The list's window procedure starts on a key message: a selection change until <see cref="KeyEnds"/> is the user's key.</summary>
    public void KeyBegins() => _inKey++;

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

    /// <summary>The focus event sent again for the row the list rests on, while the list has the focus.</summary>
    private void SendFocus()
    {
        var index = _list.SelectedIndex;
        if (!_list.Focused || index < 0 || index >= _list.Items.Count)
        {
            return;
        }

        _focusAgain(index);
        Rested?.Invoke(_list.AccessibleName ?? string.Empty, _list.Items[index]?.ToString() ?? string.Empty);
    }
}

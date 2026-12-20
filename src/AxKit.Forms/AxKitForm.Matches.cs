namespace AxKit.Forms;

public abstract partial class AxKitForm
{
    // ---- a list of matches under a notice's field (AX-10.4): the command palette's, and axFile's bookmarks ----

    /// <summary>
    /// What a notice whose field filters a list under it gives the window (the command palette, AX-10.4; axFile's
    /// bookmarks, docs/axFile/SPEC.md AF-9.1): <paramref name="Fill"/>, the matches of the text typed now as the list's
    /// lines with the list's name ("Commands, 3"), a line that says nothing matches being no match;
    /// <paramref name="Count"/>, how many matches the list holds now; <paramref name="Spoken"/>, what the match at an
    /// index says; <paramref name="NoMatch"/>, what is said when nothing matches; and <paramref name="OtherKeys"/>, the
    /// field's further keys, asked after the moves (axFile's Delete on a bookmark), true when one was taken. The window
    /// keeps what its lines stand for itself, an index into the matches being an index into them.
    /// </summary>
    protected sealed record MatchList(
        Func<(IReadOnlyList<string> Lines, string Name)> Fill,
        Func<int> Count,
        Func<int, string> Spoken,
        Func<string> NoMatch,
        Func<Keys, bool>? OtherKeys = null);

    /// <summary>The pause after typing before the first match is said (AX-10.4, axStart's 300 ms).</summary>
    private readonly System.Windows.Forms.Timer _matchesSpeak = new() { Interval = 300 };

    /// <summary>The list of the last field made by <see cref="MatchesInput"/>; whether its notice is the one showing is <see cref="MatchesShow"/>.</summary>
    private MatchList? _matchList;

    /// <summary>How many times a list of matches was filled: a word that waits for the end of a burst is dropped when the list was filled again meanwhile.</summary>
    private int _matchFills;

    /// <summary>
    /// The field of a notice whose list of matches is <paramref name="list"/>, under the field and never the focus:
    /// typing fills the list again (<see cref="FillMatches"/>) and, after a pause, says the first match; Down, Up,
    /// Page Down, Page Up, Ctrl+Home and Ctrl+End move in the list from the field and say the match the list rests on.
    /// The notice shows it, and the window then calls <see cref="FillMatches"/> once for the list with nothing typed.
    /// </summary>
    protected OverlayInput MatchesInput(MatchList list, string label, string name, string listName)
    {
        _matchList = list;
        return new OverlayInput(label, name, string.Empty, string.Empty, Required: false, KeyHook: OnMatchKey, Changed: OnMatchTyped, ListName: listName);
    }

    /// <summary>
    /// Whether the notice showing is the one of the list of matches (its field's keys are <see cref="OnMatchKey"/>): a
    /// word that waits, for the pause after typing or for the end of a burst, is said only then, never over the notice
    /// a command it ran opened (otherwise a Down and an Enter in one burst would have "Filter..., 1 of 3" said over
    /// Filter's field).
    /// </summary>
    private bool MatchesShow() =>
        NoticeOpen && Overlay.Shown?.Input?.KeyHook is { } hook && hook.Equals((Func<Keys, bool>)OnMatchKey);

    /// <summary>The list under the field filled from the text typed now, the line at <paramref name="select"/> selected (the first by default).</summary>
    protected void FillMatches(int select = 0)
    {
        if (_matchList is not { } list)
        {
            return;
        }

        var (lines, name) = list.Fill();
        _matchFills++;
        Overlay.SetMatches(lines, name, select);
    }

    private void OnMatchTyped()
    {
        _matchesSpeak.Stop();
        FillMatches();
        // Said after the pause whether the field holds a text or not: Backspace to an empty field says the first match.
        _matchesSpeak.Start();
    }

    /// <summary>The first match and the count after the typing paused, or that nothing matches (AX-10.4).</summary>
    private void SayFirstMatch()
    {
        _matchesSpeak.Stop();
        if (!MatchesShow() || _matchList is not { } list)
        {
            return;
        }

        Announce(list.Count() > 0 ? list.Spoken(0) : list.NoMatch(), true);
    }

    /// <summary>Down, Up, Page Down, Page Up, Ctrl+Home and Ctrl+End in the field move through the matches (AX-10.4); the list's further keys after them.</summary>
    private bool OnMatchKey(Keys key)
    {
        if (_matchList is not { } list)
        {
            return false;
        }

        var index = Overlay.MatchIndex;
        int? target = key switch
        {
            CommandPalette.NextMatch => index + 1,
            CommandPalette.PreviousMatch => index - 1,
            BundleKeys.PageDown => index + Overlay.MatchPage,
            BundleKeys.PageUp => index - Overlay.MatchPage,
            CommandPalette.FirstMatch => 0,
            CommandPalette.LastMatch => list.Count() - 1,
            _ => null,
        };
        if (target is not { } wanted)
        {
            return list.OtherKeys?.Invoke(key) ?? false;
        }

        _matchesSpeak.Stop();
        // At an end nothing moves: the edge earcon, and then the match again, so that the last thing heard is the
        // position and not the typed text (AX-10.4); the list under the field does it, as the hotkey windows' does.
        // Said once the keys of a burst are handled, the match the list rests on, once per burst (AX-7.14); nothing
        // when the notice closed meanwhile, even with the notice of the command it ran open in its place, nor when
        // the list was filled again.
        Overlay.MoveMatch(wanted, list.Count());
        var fills = _matchFills;
        Overlay.MatchesAtRest(() =>
        {
            if (!MatchesShow() || !ReferenceEquals(list, _matchList) || fills != _matchFills)
            {
                return;
            }

            var on = Overlay.MatchIndex;
            Announce(on < 0 || on >= list.Count() ? list.NoMatch() : list.Spoken(on), true);
        });
        return true;
    }
}

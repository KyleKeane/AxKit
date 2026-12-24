namespace AxChatCloud.Core.Transcript;

/// <summary>
/// Whether what the control area shows plays its chime as it opens (FR-7.3). What Claude asks there
/// when the user did not cause it plays the notice chime, unless the window is in the background with the louder
/// alert on: the signal then plays the alert in its place. An offer (an AI assistant's request to run a command) has a
/// chime of its own and no signal, so its chime plays wherever the window is: what asks to run code must be known at
/// once anywhere. Under the notice's rule, an offer shown in the background with the alert on would make no sound at
/// all. What stays beside the reader plays it even when the user acted a moment ago, since its sound is all that is
/// heard of it (SPEC.md D33, Arrival; the maintainer's decision of 2026-12-23). Pure, so that the rule is tested without
/// a window.
/// </summary>
public static class AreaChime
{
    /// <summary>
    /// True when the chime plays: only for what the user did not cause (<paramref name="unprompted"/>) or what stays
    /// beside the reader (<paramref name="besideReader"/>), only with the chimes on; for an <paramref name="offer"/>
    /// then always, for anything else not while the louder alert is on and the window does not hold the focus.
    /// </summary>
    public static bool Plays(bool unprompted, bool besideReader, bool chimesOn, bool backgroundAlert, bool windowHasFocus, bool offer) =>
        (unprompted || besideReader) && chimesOn && (offer || !backgroundAlert || windowHasFocus);
}

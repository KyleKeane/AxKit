using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Mcp;

namespace AxKit.Forms;

public abstract partial class AxKitForm
{
    // ---- the command palette (AX-10): the window's menu commands by name, in a notice ----

    private IReadOnlyList<PaletteEntry> _paletteAll = [];
    private IReadOnlyList<PaletteEntry> _paletteShown = [];

    /// <summary>The list with nothing typed: the F1 text's lines, then every command, then the keys with no menu item (AX-10.2).</summary>
    private IReadOnlyList<PaletteEntry> _paletteHelp = [];

    /// <summary>The pause after typing in the palette before its first match is said (AX-10.4, axStart's 300 ms).</summary>
    private readonly System.Windows.Forms.Timer _paletteSpeak = new() { Interval = 300 };

    /// <summary>
    /// The palette as a notice, palette and help in one (F1 and Ctrl+Comma): one field, the list
    /// under it, Enter runs the selected command with the focus back where it was, Escape closes (AX-10.1, AX-10.4).
    /// With nothing typed the list is the F1 text's lines, the key rules first, then every command (AX-10.2). The
    /// entries are read from the menu bar now, before the notice disables it, so that what the palette offers is what
    /// the menus offer at this moment.
    /// </summary>
    protected void ShowCommandPalette()
    {
        if (NoticeOpen)
        {
            return;
        }

        // Never inside a run through axKit Tools: the palette's field chooses any command of the window, and its Run, pressed
        // by the fill of the tool's text, would click it as the palette's. Its menu item is withheld from the tools;
        // this holds for any other way in.
        // Security rule SR-10: No program runs the command palette.
        if (_toolRun is not null)
        {
            Refuse(McpRun.PaletteNotForTools);
            return;
        }

        // Commands only (AX-10.5, the maintainer's decision of 2026-11-23): no window adds entries of its own; the
        // lines of the keys' help are the bundle's, the same in every window.
        _paletteAll = [.. MenuLines(CommandOrigin.Palette)];
        _paletteHelp = Palette.WithNothingTyped(Shortcuts.ReplaceLineEndings("\n"), _paletteAll, KeyReference.AloneLines(CommandRows().Commands));
        _paletteShown = _paletteHelp;
        ShowNotice(new Notice(PaletteTitle, string.Empty,
        [
            new OverlayChoice("&Run", RunPaletteEntry, IsDefault: true, StaysOpen: true),
            new OverlayChoice("&Close", IsCancel: true),
        ])
        {
            Input = new OverlayInput("&Search commands:", "Search commands", string.Empty, string.Empty, Required: false,
                KeyHook: OnPaletteKey, Changed: OnPaletteTyped, ListName: "Commands"),
        }.ByUser());
        FillPalette();
    }

    /// <summary>
    /// Whether the notice showing is the palette (its field's keys are the palette's): a word of the palette that waits,
    /// for the pause after typing or for the end of a burst, is said only then, never over the notice a command it ran
    /// opened (otherwise a Down and an Enter in one burst would have "Filter..., 1 of 3" said over Filter's field).
    /// </summary>
    private bool PaletteShows() =>
        NoticeOpen && Overlay.Shown?.Input?.KeyHook is { } hook && hook.Equals((Func<Keys, bool>)OnPaletteKey);

    private void OnPaletteTyped()
    {
        _paletteSpeak.Stop();
        FillPalette();
        if (Overlay.InputText.Trim().Length > 0)
        {
            _paletteSpeak.Start();
        }
    }

    private void FillPalette()
    {
        var typed = Overlay.InputText.Trim().Length > 0;
        _paletteShown = typed ? Palette.Find(_paletteAll, Overlay.InputText) : _paletteHelp;
        var lines = _paletteShown.Count > 0 ? _paletteShown.Select(entry => entry.Text).ToList() : [Palette.NoMatch(Overlay.InputText)];
        Overlay.SetMatches(lines, $"{(typed ? "Commands" : "Keys and commands")}, {_paletteShown.Count}");
    }

    /// <summary>The first match and the count after the typing paused, or that nothing matches (AX-10.4).</summary>
    private void SayFirstPaletteMatch()
    {
        _paletteSpeak.Stop();
        if (!PaletteShows() || Overlay.InputText.Trim().Length == 0)
        {
            return;
        }

        Announce(_paletteShown.Count > 0 ? Palette.Spoken(_paletteShown[0], 0, _paletteShown.Count) : Palette.NoMatch(Overlay.InputText), true);
    }

    /// <summary>Down, Up, Page Down, Page Up, Ctrl+Home and Ctrl+End in the field move through the matches (AX-10.4).</summary>
    private bool OnPaletteKey(Keys key)
    {
        var index = Overlay.MatchIndex;
        int? target = key switch
        {
            CommandPalette.NextMatch => index + 1,
            CommandPalette.PreviousMatch => index - 1,
            BundleKeys.PageDown => index + Overlay.MatchPage,
            BundleKeys.PageUp => index - Overlay.MatchPage,
            CommandPalette.FirstMatch => 0,
            CommandPalette.LastMatch => _paletteShown.Count - 1,
            _ => null,
        };
        if (target is not { } wanted)
        {
            return false;
        }

        _paletteSpeak.Stop();
        // At an end nothing moves: the edge earcon, and then the match again, so that the last thing heard is the
        // position and not the typed text (AX-10.4); the list under the field does it, as the hotkey windows' does.
        // Said once the keys of a burst are handled, the match the list rests on, once per burst (AX-7.14); nothing
        // when the palette closed meanwhile, even with the notice of the command it ran open in its place.
        Overlay.MoveMatch(wanted, _paletteShown.Count);
        var palette = _paletteShown;
        Overlay.MatchesAtRest(() =>
        {
            if (!PaletteShows() || !ReferenceEquals(palette, _paletteShown))
            {
                return;
            }

            var on = Overlay.MatchIndex;
            Announce(on < 0 || on >= palette.Count ? Palette.NoMatch(Overlay.InputText) : Palette.Spoken(palette[on], on, palette.Count), true);
        });
        return true;
    }

    /// <summary>
    /// Enter: the palette closes, the focus goes back to the control it came from (the notice rule), and then the entry
    /// runs where the user was (AX-10.4). Posted, so the click runs after the press that chose it has ended: the run
    /// through axKit Tools that pressed it, if any (<see cref="_toolRun"/>), is taken here and carried with the post
    /// (<see cref="InToolRun"/>), so that the click is asked at the gate as that tool's (<see cref="ClickFor"/>). The
    /// flag holds for the run's own thread and time; a click posted, timed or awaited carries its runner as this one
    /// does, or it runs as nobody's.
    /// </summary>
    private void RunPaletteEntry()
    {
        _paletteSpeak.Stop();
        var index = Overlay.MatchIndex;
        if (index < 0 || index >= _paletteShown.Count)
        {
            Announce(Palette.NoMatch(Overlay.InputText), true);
            return;
        }

        var entry = _paletteShown[index];
        if (!entry.IsCommand)
        {
            // A line of the keys' help runs nothing: it is said again and the palette stays (AX-10.4).
            Announce(entry.Text, true);
            return;
        }

        var runner = _toolRun;
        var state = ToolScope.State is ToolRunState.Outside ? ToolRunState.Unasked : ToolScope.State;
        // A progress notice the palette covered comes back after the command has run where the user was, not before
        // it (AX-10.4): taken here, so that the palette's close does not show it again in front of the command.
        var covered = Overlay.TakeCovered();
        CloseNotice(null);
        BeginInvoke(() =>
        {
            if (runner is null)
            {
                AsUsersCommand(entry.Run);
            }
            else
            {
                InToolRun(runner, state, entry.Run);
            }

            BringBackCovered(covered);
        });
    }
}

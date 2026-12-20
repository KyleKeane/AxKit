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

    /// <summary>
    /// The palette as a notice, palette and help in one (F1 and Ctrl+Comma): one field, the list
    /// under it, Enter runs the selected command with the focus back where it was, Escape closes (AX-10.1, AX-10.4).
    /// With nothing typed the list is the F1 text's lines, the key rules first, then every command (AX-10.2). The
    /// entries are read from the menu bar now, before the notice disables it, so that what the palette offers is what
    /// the menus offer at this moment. The field and the list under it are the window's list of matches
    /// (<c>AxKitForm.Matches.cs</c>).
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
        var list = new MatchList(FillPalette, () => _paletteShown.Count, index => Palette.Spoken(_paletteShown[index], index, _paletteShown.Count), () => Palette.NoMatch(Overlay.InputText));
        ShowNotice(new Notice(PaletteTitle, string.Empty,
        [
            new OverlayChoice("&Run", RunPaletteEntry, IsDefault: true, StaysOpen: true),
            new OverlayChoice("&Close", IsCancel: true),
        ])
        {
            Input = MatchesInput(list, "&Search commands:", "Search commands", "Commands"),
        }.ByUser());
        FillMatches();
    }

    /// <summary>The palette's matches of the text typed now: the commands found, or with nothing typed the keys' help and every command (AX-10.2, AX-10.3).</summary>
    private (IReadOnlyList<string> Lines, string Name) FillPalette()
    {
        var typed = Overlay.InputText.Trim().Length > 0;
        _paletteShown = typed ? Palette.Find(_paletteAll, Overlay.InputText) : _paletteHelp;
        var lines = _paletteShown.Count > 0 ? _paletteShown.Select(entry => entry.Text).ToList() : [Palette.NoMatch(Overlay.InputText)];
        return (lines, $"{(typed ? "Commands" : "Keys and commands")}, {_paletteShown.Count}");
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
        _matchesSpeak.Stop();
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

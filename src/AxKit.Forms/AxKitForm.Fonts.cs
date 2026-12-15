using AxKit.Core;

namespace AxKit.Forms;

public abstract partial class AxKitForm
{
    // ---- the text font (AX-7.6): the Windows font unless the settings say otherwise, the size keys, the picker ----

    /// <summary>The font the window's controls and the notice have: the one <see cref="ApplyTextFont"/> put in place last.</summary>
    private Font? _textFont;

    /// <summary>
    /// Whether the window made <see cref="_textFont"/> (<see cref="TextFont"/>'s new font, the Windows font's new object
    /// included), and so disposes it once the next one is in place everywhere, or with the window
    /// (<see cref="Dispose(bool)"/>); the shared <see cref="Control.DefaultFont"/> is not the window's to dispose.
    /// </summary>
    private bool _madeTextFont;

    /// <summary>
    /// The text font from the settings: the Windows font unless a family, a size or bold is set; a family Windows does
    /// not have falls back to the Windows family at the set size. <c>Made</c>: a new font object the window owns.
    /// <see cref="SystemFonts.MessageBoxFont"/> is a new object at each ask: with no font in the settings it is the
    /// font the controls get, the window's own like any it made; otherwise it is read for its family and size and
    /// disposed here.
    /// </summary>
    private (Font Font, bool Made) TextFont()
    {
        if (Settings.FontFamily is null && Settings.FontSize <= 0 && !Settings.FontBold)
        {
            return SystemFonts.MessageBoxFont is { } windows ? (windows, true) : (DefaultFont, false);
        }

        using var system = SystemFonts.MessageBoxFont;
        var basis = system ?? DefaultFont;
        var size = Settings.FontSize > 0 ? Settings.FontSize : basis.SizeInPoints;
        var style = Settings.FontBold ? FontStyle.Bold : FontStyle.Regular;
        try
        {
            return (new Font(Settings.FontFamily ?? basis.FontFamily.Name, size, style), true);
        }
        catch (ArgumentException)
        {
            return (new Font(basis.FontFamily.Name, size, style), true);
        }
    }

    /// <summary>
    /// The settings' font onto the window's controls and the notice. The font before is disposed only after every
    /// control has the new one (a list's rename box moves with its list, a control of a notice with the notice's text):
    /// a disposed font a control still uses throws at its next paint.
    /// </summary>
    protected void ApplyTextFont()
    {
        var (font, made) = TextFont();
        ApplyFont(font);
        Overlay.SetTextFont(font);
        var before = _madeTextFont ? _textFont : null;
        _textFont = font;
        _madeTextFont = made;
        before?.Dispose();
    }

    /// <summary>The font the controls have now, put in place first when the window has not done so yet.</summary>
    private Font CurrentTextFont()
    {
        if (_textFont is null)
        {
            ApplyTextFont();
        }

        return _textFont!;
    }

    /// <summary>Ctrl+Plus and Ctrl+Minus (AX-8.2), Options → Text → Larger text and Smaller text: one point, between 6 and 72, kept in the settings and said.</summary>
    protected void ChangeTextSize(int delta)
    {
        var size = Math.Clamp((int)Math.Round(CurrentTextFont().SizeInPoints) + delta, 6, 72);
        ChangeSettings<WindowSettings>(settings => settings.FontSize = size);
        ApplyTextFont();
        Announce($"Text size {size}", true);
    }

    /// <summary>Options → Text → Windows text size: back to the Windows font, which follows the text size setting under Accessibility.</summary>
    protected void UseSystemFont()
    {
        ChangeSettings<WindowSettings>(settings =>
        {
            settings.FontFamily = null;
            settings.FontSize = 0;
            settings.FontBold = false;
        });
        ApplyTextFont();
        Announce("Windows text size", true);
    }

    /// <summary>
    /// The Windows font picker, one of the system's own windows; the choice is said. The font the picker hands back after
    /// OK is a new object it made: read for its family, size and bold, then disposed with the picker, never the window's
    /// own font it was handed.
    /// </summary>
    protected void ChooseFont()
    {
        var current = CurrentTextFont();
        string family;
        float size;
        bool bold;
        using (var dialog = new FontDialog
        {
            Font = current,
            ShowEffects = false,
            FontMustExist = true,
            MinSize = 6,
            MaxSize = 72,
        })
        {
            if (ShowSystemDialog(dialog) != DialogResult.OK)
            {
                return;
            }

            var chosen = dialog.Font;
            (family, size, bold) = (chosen.FontFamily.Name, chosen.SizeInPoints, chosen.Bold);
            if (!ReferenceEquals(chosen, current))
            {
                chosen.Dispose();
            }
        }

        ChangeSettings<WindowSettings>(settings =>
        {
            settings.FontFamily = family;
            settings.FontSize = size;
            settings.FontBold = bold;
        });
        ApplyTextFont();
        Announce($"Font {family} {Math.Round(size)} point", true);
    }

    /// <summary>The window's controls go first, then the wait for a held Enter's end, and the text font the window made, which no control uses any more.</summary>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _heldEnterWait.Dispose();
        }

        if (disposing && _madeTextFont)
        {
            _textFont?.Dispose();
            _textFont = null;
            _madeTextFont = false;
        }
    }
}

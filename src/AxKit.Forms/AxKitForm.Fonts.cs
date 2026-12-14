using AxKit.Core;

namespace AxKit.Forms;

public abstract partial class AxKitForm
{
    // ---- the text font (AX-7.6): the Windows font unless the settings say otherwise, the size keys, the picker ----

    private static Font SystemTextFont() => SystemFonts.MessageBoxFont ?? DefaultFont;

    /// <summary>The font the window's controls and the notice have: the one <see cref="ApplyTextFont"/> put in place last.</summary>
    private Font? _textFont;

    /// <summary>
    /// Whether the window made <see cref="_textFont"/> (<see cref="TextFont"/>'s new font), and so disposes it once the
    /// next one is in place everywhere, or with the window (<see cref="Dispose(bool)"/>); a system font object is not
    /// the window's to dispose.
    /// </summary>
    private bool _madeTextFont;

    /// <summary>
    /// The text font from the settings: the Windows font unless a family, a size or bold is set; a family Windows does
    /// not have falls back to the Windows family at the set size. <c>Made</c>: a new font the window made, not the
    /// system's.
    /// </summary>
    private (Font Font, bool Made) TextFont()
    {
        var system = SystemTextFont();
        if (Settings.FontFamily is null && Settings.FontSize <= 0 && !Settings.FontBold)
        {
            return (system, false);
        }

        var size = Settings.FontSize > 0 ? Settings.FontSize : system.SizeInPoints;
        var style = Settings.FontBold ? FontStyle.Bold : FontStyle.Regular;
        try
        {
            return (new Font(Settings.FontFamily ?? system.FontFamily.Name, size, style), true);
        }
        catch (ArgumentException)
        {
            return (new Font(system.FontFamily, size, style), true);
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

    /// <summary>The Windows font picker, one of the system's own windows; the choice is said.</summary>
    protected void ChooseFont()
    {
        using var dialog = new FontDialog
        {
            Font = CurrentTextFont(),
            ShowEffects = false,
            FontMustExist = true,
            MinSize = 6,
            MaxSize = 72,
        };
        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        var chosen = dialog.Font;
        ChangeSettings<WindowSettings>(settings =>
        {
            settings.FontFamily = chosen.FontFamily.Name;
            settings.FontSize = chosen.SizeInPoints;
            settings.FontBold = chosen.Bold;
        });
        ApplyTextFont();
        Announce($"Font {dialog.Font.FontFamily.Name} {Math.Round(dialog.Font.SizeInPoints)} point", true);
    }

    /// <summary>The window's controls go first, then the text font the window made, which no control uses any more.</summary>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _madeTextFont)
        {
            _textFont?.Dispose();
            _textFont = null;
            _madeTextFont = false;
        }
    }
}

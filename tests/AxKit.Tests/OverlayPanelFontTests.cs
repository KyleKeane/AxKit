using System.Drawing;
using System.Windows.Forms;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The notice's part of the text font (<see cref="OverlayPanel.SetTextFont"/>, docs/axKit/SPEC.md AX-7.6): the window
/// disposes the font before once every control has the new one, so a control of the window's own shown with the
/// text's font (axTask's list to choose from, a long text) takes the new one with the text; a control with a font of
/// its own keeps it. The panel stands in a form that is no window of its own, so nothing comes on screen.
/// </summary>
public sealed class OverlayPanelFontTests : IDisposable
{
    private readonly Form _window = new() { TopLevel = false };
    private readonly OverlayPanel _panel = new(() => 0, () => { });
    private readonly Font _first = new("Arial", 10);
    private readonly Font _second = new("Arial", 12);
    private readonly Font _own = new("Arial", 9);

    public OverlayPanelFontTests()
    {
        _window.Controls.Add(_panel);
        _panel.SetTextFont(_first);
    }

    public void Dispose()
    {
        _window.Dispose();
        _first.Dispose();
        _second.Dispose();
        _own.Dispose();
    }

    private void Show(Control custom) => _panel.Populate(new Notice("Change Priority", "Now Low.", [new OverlayChoice("&Cancel", IsCancel: true)]) { Custom = custom });

    [Fact]
    public void A_control_shown_with_the_texts_font_takes_the_new_one_with_the_text()
    {
        var list = new AxKitList { Font = _first };
        Show(list);

        _panel.SetTextFont(_second);

        Assert.Same(_second, _panel.Body.Font);
        Assert.Same(_second, list.Font);
    }

    [Fact]
    public void A_control_with_a_font_of_its_own_keeps_it()
    {
        var list = new AxKitList { Font = _own };
        Show(list);

        _panel.SetTextFont(_second);

        Assert.Same(_own, list.Font);
    }

    /// <summary>
    /// A control taken off the panel by another notice and shown again after the font changed meanwhile: shown with
    /// the text's font, it takes the text's font as it is now, never the one before, which the window has disposed by
    /// then; a control with a font of its own keeps it.
    /// </summary>
    [Fact]
    public void A_control_shown_again_after_a_font_change_takes_the_new_one()
    {
        var list = new AxKitList { Font = _first };
        var own = new AxKitList { Font = _own };
        Show(list);
        _panel.Populate(Notice.Plain("Error", "The disk is full."));
        _panel.SetTextFont(_second);
        Show(list);
        Assert.Same(_second, list.Font);

        Show(own);
        _panel.Populate(Notice.Plain("Error", "The disk is full."));
        _panel.SetTextFont(_first);
        Show(own);
        Assert.Same(_own, own.Font);
    }
}

using System.Windows.Forms;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// Security rule SR-120 (docs/axKit/security.json): a password typed into a notice's hidden field goes with the notice,
/// whichever way it closed, and a notice without a field never holds what was typed into the last one. The notice's
/// field is one control that every notice of a window shares (<see cref="OverlayPanel"/>), so a password left in it
/// would stay in memory until the next notice. Held on the panel itself, in a form that is no window of its own, so
/// that nothing comes on screen, as <c>OverlayPanelHoldTests</c> holds it; the window base closes a notice by putting
/// the panel away, which is what every way of closing it comes to.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class NoticePasswordGoesWithTheNoticeTests : IDisposable
{
    /// <summary>What the user typed into the field.</summary>
    private const string Typed = "typed into the field";

    private readonly Form _window = new() { TopLevel = false };
    private readonly OverlayPanel _panel;

    public NoticePasswordGoesWithTheNoticeTests()
    {
        _panel = new OverlayPanel(() => 100_000, () => { });
        _window.Controls.Add(_panel);
    }

    public void Dispose() => _window.Dispose();

    /// <summary>The notice in the panel as the window base shows it, the panel on view.</summary>
    private void Show(Notice notice)
    {
        _panel.Populate(notice);
        _panel.Visible = true;
        // No window of its own: it is parked, and nothing comes on screen.
        _window.Visible = true;
        Assert.NotEqual(0, _panel.Body.Handle);
    }

    private static Notice WithField(bool hidden) =>
        new Notice("Unlock", "The field asks one line.", [new OverlayChoice("&OK", IsDefault: true), new OverlayChoice("&Cancel", IsCancel: true)])
        {
            Input = new OverlayInput("Field", "Field", string.Empty, "Nothing typed", Hidden: hidden),
        };

    private static Notice WithoutField() => new("Done", "Nothing to type.", [new OverlayChoice("&OK", IsDefault: true, IsCancel: true)]);

    [Fact]
    public void A_password_typed_into_a_hidden_field_goes_as_the_notice_closes()
    {
        Show(WithField(hidden: true));
        _panel.SetInputText(Typed);
        Assert.Equal(Typed, _panel.InputText);

        _panel.Visible = false;
        Assert.Equal(string.Empty, _panel.InputText);
    }

    [Fact]
    public void A_notice_without_a_field_holds_nothing_typed_into_the_last_one()
    {
        foreach (var hidden in new[] { true, false })
        {
            Show(WithField(hidden));
            _panel.SetInputText(Typed);
            Assert.Equal(Typed, _panel.InputText);

            // The next notice comes in its place while the panel stays on view.
            Show(WithoutField());
            Assert.Equal(string.Empty, _panel.InputText);
        }
    }
}

using System.Drawing;
using System.Windows.Forms;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// Every menu of the bar is reachable at every width and text size (docs/axKit/SPEC.md AX-9.1; the maintainer's report
/// of 2026-12-16 from the Store's copy, "Menus were fewer" in axStart, whose window is a quarter of the screen wide): a
/// bar in one row leaves out the menus past its width, which neither Alt with their letter nor the arrows reach. The
/// bar the window base makes wraps (<see cref="AxKitForm.WrapMenuBar"/>); here, a bar of the eight menus in a window
/// narrower than they want, laid out without a window shown.
/// </summary>
public sealed class MenuBarLayoutTests
{
    /// <summary>A window <paramref name="width"/> wide inside, never shown, with the bar of the eight menus wrapped as the base wraps it and a field docked under it.</summary>
    private static (Form Window, MenuStrip Bar, TextBox Field) Window(int width, float? fontSize = null)
    {
        var bar = new MenuStrip();
        if (fontSize is { } size)
        {
            bar.Font = new Font(bar.Font.FontFamily, size);
        }

        bar.Items.AddRange([.. AxKitForm.BarMenus.Select(name => new ToolStripMenuItem(name))]);
        AxKitForm.WrapMenuBar(bar);
        var field = new TextBox { Dock = DockStyle.Top };
        var window = new Form { TopLevel = false, ClientSize = new Size(width, 400) };
        // Docked from the last control to the first, as the windows add them: the bar at the top, the field under it.
        window.Controls.AddRange([field, bar]);
        window.PerformLayout();
        return (window, bar, field);
    }

    [Theory]
    [InlineData(320, null)]
    [InlineData(480, null)]
    [InlineData(320, 18f)]
    [InlineData(480, 24f)]
    public void Every_menu_is_placed_in_a_window_narrower_than_the_bar(int width, float? fontSize)
    {
        var (window, bar, field) = Window(width, fontSize);
        using (window)
        {
            var left = bar.Items.Cast<ToolStripItem>().Where(item => item.Placement != ToolStripItemPlacement.Main).Select(item => item.Text);
            Assert.True(!left.Any(), "Menus not placed on the bar: " + string.Join(", ", left));
            // Every menu inside the bar as it stands, the field under its last row, and the height a window asks of the
            // bar before taking its width the one it has.
            Assert.All(bar.Items.Cast<ToolStripItem>(), item => Assert.True(bar.ClientRectangle.Contains(item.Bounds), $"{item.Text} at {item.Bounds} outside the bar {bar.ClientRectangle}"));
            Assert.True(field.Top >= bar.Bottom, $"The field at {field.Top} under a bar ending at {bar.Bottom}");
            Assert.Equal(bar.Height, AxKitForm.MenuBarHeightAt(bar, width));
        }
    }

    /// <summary>A bar too narrow for its menus has more than one row, and the height of a window that sizes itself from the bar follows the width.</summary>
    [Fact]
    public void A_narrow_bar_has_more_rows_and_its_height_follows_the_width()
    {
        var (window, bar, _) = Window(320);
        using (window)
        {
            var rows = bar.Items.Cast<ToolStripItem>().Select(item => item.Bounds.Top).Distinct().Count();
            Assert.True(rows > 1, $"One row at 320: {bar.Height}");
            Assert.True(AxKitForm.MenuBarHeightAt(bar, 320) > AxKitForm.MenuBarHeightAt(bar, 2000));
        }
    }

    /// <summary>
    /// Left and Right go through the eight in the bar's order, round from the last to the first, in rows as in one:
    /// the arrows of a bar in menu mode take <see cref="ToolStrip.GetNextItem"/>, which walks the items in their order.
    /// </summary>
    [Fact]
    public void Left_and_right_go_through_every_menu_in_order_on_a_bar_in_rows()
    {
        var (window, bar, _) = Window(320);
        using (window)
        {
            var items = bar.Items.Cast<ToolStripItem>().ToList();
            for (var i = 0; i < items.Count; i++)
            {
                Assert.Same(items[(i + 1) % items.Count], bar.GetNextItem(items[i], ArrowDirection.Right));
                Assert.Same(items[(i + items.Count - 1) % items.Count], bar.GetNextItem(items[i], ArrowDirection.Left));
            }
        }
    }
}

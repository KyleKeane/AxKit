using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AxKit.Core;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The bundle's list draws its rows (<see cref="RowOutline"/>, docs/axKit/SPEC.md AX-7.7a) and nothing NVDA reads of it
/// changed for that: the list box keeps its strings, a row's accessible name and the row's height are a plain list
/// box's, font by font; and a drawn row is filled with the keyboard in the list, outlined alone without it, read off
/// its pixels. The lists are never shown: a handle is made and nothing comes on screen.
/// </summary>
public sealed class RowOutlineTests
{
    private const int GWL_STYLE = -16;
    private const int LBS_OWNERDRAWFIXED = 0x0010;
    private const int LBS_HASSTRINGS = 0x0040;
    private const int LB_GETTEXT = 0x0189;
    private const int LB_GETTEXTLEN = 0x018A;

    private static readonly string[] Lines = ["Documents, folder", "notes.txt, 3 KB, selected", "A\ttab and & sign"];

    [Fact]
    public void The_list_keeps_its_strings_as_it_draws_its_rows()
    {
        using var list = Filled(new AxKitList());
        var style = GetWindowLong(list.Handle, GWL_STYLE);

        Assert.NotEqual(0, style & LBS_OWNERDRAWFIXED);
        Assert.NotEqual(0, style & LBS_HASSTRINGS);
        for (var i = 0; i < Lines.Length; i++)
        {
            Assert.Equal(Lines[i], NativeText(list, i));
        }
    }

    [Fact]
    public void A_rows_accessible_name_is_a_plain_list_boxs()
    {
        using var plain = Filled(new ListBox());
        using var list = Filled(new AxKitList());

        Assert.Equal(plain.AccessibilityObject.GetChildCount(), list.AccessibilityObject.GetChildCount());
        for (var i = 0; i < Lines.Length; i++)
        {
            Assert.Equal(plain.AccessibilityObject.GetChild(i)!.Name, list.AccessibilityObject.GetChild(i)!.Name);
            Assert.Equal(plain.AccessibilityObject.GetChild(i)!.State, list.AccessibilityObject.GetChild(i)!.State);
        }
    }

    [Theory]
    [InlineData("Segoe UI", 9f)]
    [InlineData("Segoe UI", 12f)]
    [InlineData("Segoe UI", 20f)]
    [InlineData("Segoe UI", 36f)]
    [InlineData("Arial", 10f)]
    [InlineData("Consolas", 16f)]
    public void A_row_is_as_high_as_a_plain_list_boxs_before_and_after_the_handle_and_at_a_change_of_font(string family, float size)
    {
        using var font = new Font(family, size);
        using var bigger = new Font(family, size * 2);
        using var plain = new ListBox { IntegralHeight = false, Font = font };
        using var list = new AxKitList { Font = font };

        Assert.Equal(plain.ItemHeight, list.ItemHeight);
        _ = plain.Handle;
        _ = list.Handle;
        Assert.Equal(plain.ItemHeight, list.ItemHeight);

        plain.Font = bigger;
        list.Font = bigger;
        Assert.Equal(plain.ItemHeight, list.ItemHeight);
    }

    [Fact]
    public void An_outlined_row_has_no_fill_and_a_filled_row_has()
    {
        using var font = new Font("Segoe UI", 20f);
        using var list = Filled(new AxKitList { Font = font });
        // Wide enough that the row's text ends well before its right side.
        var bounds = new Rectangle(0, 0, 1200, list.ItemHeight);
        var width = ListRowLook.OutlineWidth(bounds.Height);

        using var outlined = Drawn(list, bounds, RowLook.Outlined);
        // Inside the outline, past the text, the row is the list's own background; the bars are its text colour.
        Assert.Equal(list.BackColor.ToArgb(), outlined.GetPixel(bounds.Width - width - 2, bounds.Height / 2).ToArgb());
        Assert.Equal(list.ForeColor.ToArgb(), outlined.GetPixel(0, bounds.Height / 2).ToArgb());
        Assert.Equal(list.ForeColor.ToArgb(), outlined.GetPixel(bounds.Width / 2, 0).ToArgb());
        Assert.Equal(list.ForeColor.ToArgb(), outlined.GetPixel(bounds.Width - 1, bounds.Height / 2).ToArgb());
        Assert.Equal(list.ForeColor.ToArgb(), outlined.GetPixel(bounds.Width / 2, bounds.Height - 1).ToArgb());

        using var filled = Drawn(list, bounds, RowLook.Filled);
        Assert.Equal(SystemColors.Highlight.ToArgb(), filled.GetPixel(bounds.Width - width - 2, bounds.Height / 2).ToArgb());
        Assert.Equal(SystemColors.Highlight.ToArgb(), filled.GetPixel(0, bounds.Height / 2).ToArgb());

        using var plain = Drawn(list, bounds, RowLook.Plain);
        Assert.Equal(list.BackColor.ToArgb(), plain.GetPixel(0, bounds.Height / 2).ToArgb());
    }

    private static T Filled<T>(T list)
        where T : ListBox
    {
        list.Items.AddRange([.. Lines]);
        _ = list.Handle;
        list.SelectedIndex = 1;
        return list;
    }

    private static Bitmap Drawn(ListBox list, Rectangle bounds, RowLook look)
    {
        var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using var graphics = Graphics.FromImage(bitmap);
        var state = look == RowLook.Plain ? DrawItemState.None : DrawItemState.Selected;
        ThemePainter.DrawRow(list, new DrawItemEventArgs(graphics, list.Font, bounds, 1, state, list.ForeColor, list.BackColor), look);
        return bitmap;
    }

    private static string NativeText(ListBox list, int index)
    {
        var length = (int)SendMessage(list.Handle, LB_GETTEXTLEN, index, 0);
        var buffer = new char[length + 1];
        _ = SendMessage(list.Handle, LB_GETTEXT, index, buffer);
        return new string(buffer, 0, length);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint hwnd, int message, nint wParam, nint lParam);

    [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
    private static extern nint SendMessage(nint hwnd, int message, nint wParam, [Out] char[] lParam);
}

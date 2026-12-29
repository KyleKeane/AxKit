using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The form's list of checks (docs/axKit/SPEC.md AX-8.10 rule 19): each line says its
/// state, and Check all and Uncheck all set every line.
/// </summary>
public sealed class FormListsTests
{
    [Fact]
    public void A_check_list_says_each_state_and_checks_or_unchecks_them_all()
    {
        using var list = new FormCheckList([("axDown", false), ("axJSON", true)]);
        Assert.Equal(["axDown, not checked", "axJSON, checked"], list.Items.Cast<string>());
        list.SetAll(true);
        Assert.True(list.IsChecked(0) && list.IsChecked(1));
        Assert.Equal(["axDown, checked", "axJSON, checked"], list.Items.Cast<string>());
        list.SetAll(false);
        Assert.False(list.IsChecked(0) || list.IsChecked(1));
        Assert.True(list.SelectName("AXJSON"));
        Assert.Equal(1, list.SelectedIndex);
    }
}

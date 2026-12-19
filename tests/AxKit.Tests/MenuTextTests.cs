using AxKit.Core;

namespace AxKit.Tests;

/// <summary>A menu item's or a button's text as spoken (docs/axKit/SPEC.md AX-6.4, AX-10.2): no mnemonic marker, no trailing dots.</summary>
public sealed class MenuTextTests
{
    [Theory]
    [InlineData("Save &as...", "Save as")]
    [InlineData("&Font…", "Font")]
    [InlineData("Find && &replace", "Find & replace")]
    [InlineData("Update and &restart", "Update and restart")]
    [InlineData("Close", "Close")]
    public void The_text_without_its_marker_and_dots(string text, string expected)
    {
        Assert.Equal(expected, MenuText.Plain(text));
    }

    /// <summary>Context's first line while rows are selected (AX-8.16, AX-9.11), in each item app's noun.</summary>
    [Theory]
    [InlineData(1, "entry", "1 selected entry")]
    [InlineData(3, "entry", "3 selected entries")]
    [InlineData(2, "item", "2 selected items")]
    [InlineData(1, "item", "1 selected item")]
    [InlineData(2, "workflow", "2 selected workflows")]
    [InlineData(2, "server", "2 selected servers")]
    [InlineData(2, "file", "2 selected files")]
    [InlineData(2, "template", "2 selected templates")]
    [InlineData(2, "key", "2 selected keys")]
    public void Contexts_first_line_names_the_selected_rows(int count, string noun, string expected) =>
        Assert.Equal(expected, MenuText.Selected(count, noun));
}

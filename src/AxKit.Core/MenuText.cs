namespace AxKit.Core;

/// <summary>
/// The words of a menu item or a button as they are spoken or searched (docs/axKit/SPEC.md AX-6.4, AX-10.2): the
/// text without its mnemonic marker (a doubled ampersand stays one) and without a trailing ellipsis or full stop,
/// so that "Save &amp;as..." is "Save as". The palette's entries, a notice's key line and a menu choice's announcement
/// all read a text this way.
/// </summary>
public static class MenuText
{
    public static string Plain(string text) =>
        text.Replace("&&", "\0").Replace("&", string.Empty).Replace("\0", "&").TrimEnd('.', '…').Trim();

    /// <summary>A number with its noun, spoken: "1 item", "3 items" (the one plural rule).</summary>
    public static string Count(int count, string noun) => $"{count} {(count == 1 ? noun : noun + "s")}";

    /// <summary>
    /// Context's first line while rows are selected (docs/axKit/SPEC.md AX-8.16, AX-9.11): "1 selected entry", "3
    /// selected entries", "2 selected items"; a noun ending in a consonant and y takes "ies".
    /// </summary>
    public static string Selected(int count, string noun) =>
        $"{count} selected {(count == 1 ? noun : Plural(noun))}";

    private static string Plural(string noun) =>
        noun.Length > 1 && noun[^1] == 'y' && !"aeiou".Contains(noun[^2]) ? noun[..^1] + "ies" : noun + "s";

    /// <summary>
    /// What a check item says after it was chosen where no menu shows its new state (AX-10.2,
    /// docs/axKit/command-language.md CL-4.7): "Word wrap, checked", "Word wrap, not checked". The one place for the
    /// words: the command palette and the automation channel's choose both say it through the window base's
    /// <c>ClickFor</c>.
    /// </summary>
    public static string CheckSaid(string name, bool isChecked) => $"{name}, {(isChecked ? "checked" : "not checked")}";
}

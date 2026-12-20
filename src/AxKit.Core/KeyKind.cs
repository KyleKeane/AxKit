namespace AxKit.Core;

/// <summary>
/// What a key with no menu item does (<c>AxKit.Forms/AxKitForm.AddKey</c>), a closed list: every such key states one, so
/// that what the user can do at the keyboard and what a command of the menus does are held side by side (the maintainer,
/// 2026-12-20: everything the user can do is a command). A key that acts needs a command of its window that does the
/// same, which the palette and axKit Tools have; <c>CommandMarkTests</c> reads the sources for both rules. The inventory
/// writes it as <see cref="CommandCatalogue.Id(KeyKind)"/>.
/// </summary>
public enum KeyKind
{
    /// <summary>Moves the focus or the selection, or moves through the window's text, list or field; opens and changes nothing.</summary>
    Moves,

    /// <summary>Says something, or plays the edge sound; changes nothing.</summary>
    Reads,

    /// <summary>Changes something or opens something: a command of the window's menus does the same.</summary>
    Acts,
}

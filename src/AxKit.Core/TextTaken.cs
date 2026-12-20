namespace AxKit.Core;

/// <summary>
/// The text a command takes, a closed list: what its click opens a field for (a notice's field, a field of the
/// window's control area, axFile's address field), which a run through axKit Tools may fill with its text (mcp.md
/// MC-7.9). Data alone: it decides nothing at the gate; a command that takes a path is judged as one by its own
/// <c>Command.TakesPath</c> (MC-7.0). The inventory writes it as <see cref="CommandCatalogue.Id(TextTaken)"/>.
/// </summary>
public enum TextTaken
{
    /// <summary>No text: the command opens no field.</summary>
    None,

    /// <summary>A path, made full against the window's folder and judged as a place (axFile's Go to folder and Move to folder).</summary>
    Path,

    /// <summary>A name the command gives to something it makes or renames: a folder, a list, an item, an entry, a program.</summary>
    Name,

    /// <summary>Any other text: a search, a question, a line number, a time, a date, an address, a filter.</summary>
    Free,
}

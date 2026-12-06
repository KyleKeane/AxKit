using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The Options submenu every console window has (docs/axKit/framework.md step 11, second part, 2026-11-22; from
/// axChatCloud's and axTerminal's menus, which each built the same items over the same settings under their own
/// words): Sounds. The settings are the console's (<see cref="ConsoleSettings"/>); the words that name the program are
/// the app's. What happens when the program is done, the chimes and the music are the conversation window's since
/// 2026-12-05 (<c>ConversationForm.Signals.cs</c>), which axChatLocal places too.
/// </summary>
public abstract partial class ConsoleForm
{
    /// <summary>
    /// Options → Sounds: the chimes, the ticks for new lines, and the music while the program works with its key.
    /// The app gives the three labels, which say what its chimes and ticks are for ("&amp;Chimes: ready, sent,
    /// replying, done, question"), and the music's key from its table.
    /// </summary>
    protected ToolStripMenuItem CreateSoundsMenu(string chimes, string ticks, string music, Keys musicKey)
    {
        var sounds = new ToolStripMenuItem("&Sounds");
        sounds.DropDownItems.Add(CreateChimesItem(chimes));
        sounds.DropDownItems.Add(Toggle(ticks, ConsoleSettings.ClickOnNewLine, v => ChangeSettings<ConsoleSettings>(s => s.ClickOnNewLine = v)));
        // It starts or stops at once when toggled while the program works; the key anywhere flips the same item.
        sounds.DropDownItems.Add(CreateMusicItem(music, musicKey));
        return sounds;
    }
}

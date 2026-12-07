using AxChatCloud.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- Claude Code's own settings (FR-14): the table is Core's ClaudeCodeSettings (rule 12) ----

    /// <summary>Actions: Choose the model, Choose the effort (FR-14.3): the window's own list asks for the value, the choice sent as the command with it.</summary>
    private void AddClaudeCodeCommands(ToolStripMenuItem menu)
    {
        foreach (var setting in ClaudeCodeSettings.All)
        {
            menu.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem(setting.Name, null, (_, _) => SendClaudeCodeCommand(setting)), CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentText(setting.Target))); // Types a command into Claude Code; the question for a run through axKit Tools names it (MC-7.3a)
        }
    }

    /// <summary>
    /// A setting's slash command (FR-14.3): only into an idle Claude, so that it is no answer to a question and waits
    /// behind no turn. The window's own list asks for the value first (stream-mode.md SM-5.5).
    /// </summary>
    private void SendClaudeCodeCommand(ClaudeCodeSetting setting)
    {
        if (!ProcessRunning)
        {
            Refuse(ClaudeStopped);
            return;
        }

        if (!ClaudeIdle)
        {
            Refuse("Not sent: Claude is busy. Choose it again when Claude is done");
            return;
        }

        StreamChoose(setting);
    }
}

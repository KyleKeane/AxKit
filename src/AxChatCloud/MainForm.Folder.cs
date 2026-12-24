using AxKit.Core;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- project folder ----

    /// <summary>Session → Show current folder in (FR-8.2): the project folder, or "No project folder" said.</summary>
    private string? FolderOrSay()
    {
        if (_folder is null)
        {
            Refuse("No project folder");
        }

        return _folder;
    }

    /// <summary>Session → Show current folder in → File Explorer (FR-8.2): the folder in File Explorer, one of the system's own windows (D23); "Folder missing" is the base's (AX-9.10).</summary>
    private void ShowInExplorer()
    {
        if (_folder is null)
        {
            Refuse("No project folder");
            return;
        }

        OpenInExplorer(_folder);
    }

    /// <summary>What the bundle's folder picker (one of the few separate windows, D23; the console window's PickFolder) says it is for.</summary>
    protected override string FolderPickerText => "Choose the project folder for Claude";

    /// <summary>Makes the folder the project folder: the title and the status bar follow.</summary>
    protected override void SetFolder(string folder)
    {
        // The mark of the folder left behind, read before the new folder's is set: whether the user's own hands set the
        // new one, the same folder again included (the console window's mark, KeepRecent).
        var leftNotSetByUser = FolderNotSetByUser;
        MarkFolderSet();
        if (_folder is { } old && !string.Equals(old, folder, StringComparison.OrdinalIgnoreCase))
        {
            // AX-9.4: the folder left behind joins the bundle's Recently closed list, by its own mark (KeepClosed).
            KeepClosed(old, leftNotSetByUser);
        }

        _folder = folder;
        // FR-14.7: the menu's check of full permission is this folder's from now on, not the one left behind.
        if (_fullPermissionItem is { } item)
        {
            item.Checked = FullPermissionOn;
        }

        UpdateFolderUi();
    }

    /// <summary>Session → Open folder… (FR-8.3): the picker, then Claude restarts in the chosen folder.</summary>
    private void OpenFolder()
    {
        if (PickFolder(_folder) is { } folder)
        {
            SwitchFolder(folder);
        }
    }

    /// <summary>Session → Open folder in new window… (FR-8.3): the picker, then Claude in that folder in a window of its own; this session goes on.</summary>
    private void OpenFolderInNewWindow()
    {
        if (PickFolder(_folder) is { } folder)
        {
            OpenInNewWindow(folder);
        }
    }


    /// <summary>The project folder, for the bundle's Recently closed list (AX-9.4).</summary>
    protected override string? PathInHand => _folder;

    /// <summary>
    /// Claude again in another folder (Open folder, Open recent folder; the console window's SwitchFolder, which
    /// checks the folder, sets it and says "Folder name" first), with a system line. Another folder is another
    /// conversation (FR-8.3): the window is cleared, and the folder's conversation, when there is one, is read from
    /// its session file and shown as at the first start of the app (stream-mode.md SM-8.2).
    /// </summary>
    protected override void StartInFolder(string folder) =>
        Relaunch($"Project folder changed to {folder}", clearConversation: true);
}

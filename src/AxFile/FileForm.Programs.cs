using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using AxFile.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxFile;

/// <summary>axFile's window, the entry handed to other programs: the user's own programs (AF-4.11) and Windows' own ways with the entry (AF-4.7).</summary>
public sealed partial class FileForm
{
    // ---- the user's own programs (AF-4.11): a list in the settings, each run on the entries as its arguments ----

    /// <summary>
    /// Open with ▸ (AF-4.7, AF-4.11): Windows default and Choose a program…, then the user's own programs as
    /// "1. name (path)" with Add a program… and Remove a program ▸ under them; refilled each time it opens.
    /// </summary>
    private void FillOpenWith(ToolStripMenuItem menu)
    {
        menu.DropDownItems.Clear();
        // Windows' two open the entry in focus alone: unavailable while entries are marked, when Context acts on them
        // (bundle AX-8.16); the user's own programs below take the targets.
        var oneEntry = Selection.Count == 0;
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Windows &default", null, (_, _) => OpenSelectedWithWindows()) { Enabled = oneEntry }, CommandMark.Act));
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Choose a program...", null, (_, _) => OpenWith()) { Enabled = oneEntry }, CommandMark.Act));
        menu.DropDownItems.Add(new ToolStripSeparator());
        var programs = _settings.Programs;
        if (programs.Count == 0)
        {
            menu.DropDownItems.Add(new ToolStripMenuItem("&No programs of your own yet"));
        }

        for (var i = 0; i < programs.Count; i++)
        {
            var program = programs[i];
            menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem(AxKitWindows.Label(i, $"{program.Name} ({program.Path})"), null, (_, _) => RunProgram(program)), CommandMark.Act));
        }

    }

    /// <summary>
    /// Options' items for the user's own programs (AF-4.11): Add a program to Open with…, and Remove a program from
    /// Open with ▸ refilled as it opens; here, since under Open with ▸ it would be a menu three deep (AX-9.1).
    /// </summary>
    private ToolStripItem[] CreateProgramItems()
    {
        var remove = new ToolStripMenuItem("&Remove a program from Open with");
        CommandPalette.NoEntry(remove).DropDownOpening += (_, _) => FillRemovePrograms(remove);
        FillRemovePrograms(remove);
        return [CommandPalette.TakingText(CommandPalette.Marked(new ToolStripMenuItem("&Add a program to Open with...", null, (_, _) => AddProgram()), CommandMark.Change), TextTaken.Name), remove];
    }

    /// <summary>One item per program of the user's, or one that says there are none (AX-9.5).</summary>
    private void FillRemovePrograms(ToolStripMenuItem remove)
    {
        remove.DropDownItems.Clear();
        var programs = _settings.Programs;
        if (programs.Count == 0)
        {
            remove.DropDownItems.Add(new ToolStripMenuItem("&No programs of your own yet"));
        }

        for (var i = 0; i < programs.Count; i++)
        {
            var program = programs[i];
            remove.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem(AxKitWindows.Label(i, program.Name), null, (_, _) => RemoveProgram(program)), CommandMark.Change));
        }
    }

    /// <summary>Open with a custom program ▸ one program: run on the selected entries, or the current one, as its arguments; "Started <name>".</summary>
    private void RunProgram(UserProgram program)
    {
        // A run through axKit Tools the user was not asked about starts no program; the door says why (ToolDoor).
        if (ToolDoor.Check(Door.StartProgram) is not null)
        {
            return;
        }

        var targets = Targets();
        if (targets.Count == 0)
        {
            return;
        }

        var paths = targets.Select(target => target.Path).ToList();
        // No run through axKit Tools hands a program a place no tool reaches.
        if (paths.Any(path => ToolDoor.PathCheck(path) is not null))
        {
            return;
        }

        if (UserPrograms.RefusedTarget(program, paths) is { } refused)
        {
            // Security rule SR-47: A user's own batch program (axFile's Open with programs, an MCP server of axMCP) is refused any argument holding a character cmd.exe acts on.
            // cmd.exe would read the name's & or | as a command; the name is the danger, not the program.
            Failed($"{program.Name} not started", $"{System.IO.Path.GetFileName(refused)} has a character a batch file reads as a command (& | < > ^ % ! ( ) , ; = or a quote). Rename it, or use a program that is not a batch file.");
            return;
        }

        try
        {
            // Outside call, program, User programs: starts a program the user added to Open with on the selected
            // entries; the user's own program, by the path they gave, a script through Windows PowerShell.
            Process.Start(UserPrograms.StartInfo(program, paths))?.Dispose();
            Announce($"Started {program.Name}", true);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            Failed($"{program.Name} failed", ex.Message);
        }
    }

    /// <summary>
    /// Add a program…: the Windows file picker on programs and scripts, then the notice "Add a program" with the field
    /// "Name" holding the file's name; "Added <name>". A blank name is said and the notice stays, as every one-field
    /// notice does (the base's <c>AskText</c>).
    /// </summary>
    private void AddProgram()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Choose a program or script",
            Filter = "Programs and scripts (*.exe;*.cmd;*.bat;*.ps1;*.py)|*.exe;*.cmd;*.bat;*.ps1;*.py|All files (*.*)|*.*",
            CheckFileExists = true,
        };
        var chosen = ShowSystemDialog(dialog) == DialogResult.OK ? dialog.FileName : null;
        if (chosen is null)
        {
            return;
        }

        AskText("Add a program", $"The name the menu shows for {chosen}.", "Name:", "Name", UserPrograms.DefaultName(chosen), "&Add",
            typed =>
            {
                var name = typed.Trim();
                List<UserProgram> programs = [.. _settings.Programs, new UserProgram(name, chosen)];
                if (SettingsChanged<FileSettings>(settings => settings.Programs = [.. programs]))
                {
                    Announce($"Added {name}", true);
                }
            },
            // Not byUser (AX-6.4): the Windows picker lies between the user's command and this field.
            typed => typed.Trim().Length == 0 ? "Type a name" : null, emptyMessage: "Type a name");
    }

    /// <summary>Remove a program ▸ one program: taken off the list; "Removed <name>".</summary>
    private void RemoveProgram(UserProgram program)
    {
        List<UserProgram> programs = [.. _settings.Programs.Where(kept => kept != program)];
        if (SettingsChanged<FileSettings>(settings => settings.Programs = [.. programs]))
        {
            Announce($"Removed {program.Name}", true);
        }
    }

    // ---- Windows' own ways with the entry (AF-4.7): the system's dialogs and menu, like the folder picker (AX-7.2) ----

    /// <summary>Item → Open with → Choose a program…: the Windows dialog that picks a program for the file, and runs it.</summary>
    private void OpenWith()
    {
        if (!TryEntry(out var entry))
        {
            return;
        }

        if (entry.IsFolder)
        {
            Refuse("Not a file");
            return;
        }

        if (InModalLoop(() => WindowsOpenWith.Show(Handle, entry.Path)) is { } reason)
        {
            Failed("Open with failed", reason);
        }
    }

    /// <summary>Item → Properties (Alt+Enter): the Windows Properties sheet of the entry, a file or a folder.</summary>
    private void ShowProperties()
    {
        // The shell's sheet reads the entry: no run through axKit Tools shows one of a place no tool reaches.
        if (!TryEntry(out var entry) || ToolDoor.PathCheck(entry.Path) is not null)
        {
            return;
        }

        if (InModalLoop(() => Shell.Properties(Handle, entry.Path)) is { } reason)
        {
            Failed("Properties failed", reason);
        }
    }

    // Shift+F10, the Applications key and a right click in either list (AF-4.6, AF-D13) open the bar's Context menu,
    // as Alt and C open it (AX-9.11): the item window's keys.

    /// <summary>Context → Windows menu…: the shell's own menu for the entry, under it in the list, once Context has closed.</summary>
    private void ShowWindowsMenu()
    {
        // The shell's menu acts on the entry: no run through axKit Tools shows one of a place no tool reaches.
        if (!TryEntry(out var entry) || ToolDoor.PathCheck(entry.Path) is not null)
        {
            return;
        }

        var bounds = _list.GetItemRectangle(_list.SelectedIndex);
        var at = _list.PointToScreen(new Point(bounds.Left, bounds.Bottom));
        // Posted, so that Context has closed and the list has the focus back before the shell's menu takes over.
        BeginInvoke(() =>
        {
            if (IsDisposed)
            {
                return;
            }

            try
            {
                if (InModalLoop(() => Shell.ShowMenu(Handle, entry.Path, at)) is { } reason)
                {
                    Failed("Windows menu failed", reason);
                }
            }
            catch (Exception ex) when (ex is COMException or InvalidCastException or Win32Exception)
            {
                // The exception's type alone, never a path (AF-8.2).
                Log.Error($"The Windows menu failed ({ex.GetType().Name})");
                Failed("Windows menu failed", ex.Message);
            }
        });
    }
}

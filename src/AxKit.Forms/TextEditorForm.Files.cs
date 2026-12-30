using AxKit.Core;

namespace AxKit.Forms;

/// <summary>The editor shell, the file (AD-3, AD-4): the read and the showing, new, open, recent, save, save as, the check against the disk and the reload, the question before a change is lost, and the file in the other apps.</summary>
public sealed partial class TextEditorForm
{
    // ---- the document (AD-3): the read, then the showing ----

    /// <summary>
    /// The file read and shown, or an empty document; the history ends with it unless <paramref name="keepHistory"/>
    /// (a reload, AD-2.5). False, with a notice, when the window must keep what it has (<see cref="ReadDocument"/>).
    /// A failed read that answered true with the editor emptied would let a reload on coming back to the window
    /// leave an empty Untitled with "Reloaded" said over the error. With <paramref name="namedForTool"/> (the start's
    /// file of a window a run through axKit Tools started, or one such a start handed over) the file joins no recent list.
    /// </summary>
    private bool LoadDocument(string? path, bool keepHistory = false, bool namedForTool = false)
    {
        if (ReadDocument(path, keepHistory) is not var (document, writeTime, shown, page))
        {
            return false;
        }

        ShowDocument(shown, document, writeTime, keepHistory, page, namedForTool);
        return true;
    }

    /// <summary>
    /// The read (AD-3.7, AP-2.2): the document, its write time and its path for a file that exists and can be read;
    /// an empty document for no path (New), or, in an editor, for a path that does not exist yet, a new file under
    /// that name written by the first save. Null, with the notice shown, when the window keeps what it has: a file
    /// the app refuses (the viewer's kinds), one that cannot be read on a reload (AD-3.6) or in the viewer at all,
    /// and in the viewer a path that does not exist (AP-1.1; an empty window under the missing name would let Edit in
    /// axDown create the file). In an editor a file that cannot be read on an open is the
    /// notice and Untitled, so that Save cannot write the empty editor over it (AD-3.7). A viewer with renderers reads
    /// the file through the one that takes it (AP-7), and the page comes with the document.
    /// </summary>
    private (TextDocument Document, DateTime? WriteTime, string? Path, ViewerPage? Page)? ReadDocument(string? path, bool reloading)
    {
        if (path is null)
        {
            return (TextDocument.Empty(), null, null, null);
        }

        // In a run through axKit Tools a file no tool reaches is not read (Open recent, a file handed over, a reload):
        // the window keeps what it has, and the door says why (docs/axKit/mcp.md MC-7.0).
        if (ToolDoor.PathCheck(path) is not null)
        {
            return null;
        }

        if (!File.Exists(path))
        {
            if (!_app.ReadOnly)
            {
                return (TextDocument.Empty(), null, path, null);
            }

            Refused(Notice.Plain("File not found", $"{path} does not exist."));
            return null;
        }

        if (_app.Refuse is { } refuse && refuse(path) is { } refusal)
        {
            Refused(refusal);
            return null;
        }

        try
        {
            if (_app.Render is { } render)
            {
                var page = render(path);
                return (page.Document, File.GetLastWriteTimeUtc(path), path, page);
            }

            return (TextDocument.Read(path), File.GetLastWriteTimeUtc(path), path, null);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Fail($"{path} could not be {(reloading ? "reloaded" : "opened")}: {ex.Message}");
            if (reloading)
            {
                // The text stays (AD-3.6). What is on disk is not what the window holds: Save asks before writing over
                // it, and coming back to the window does not try this same file again.
                _lastWriteTime = null;
                _reloadFailed = WriteTimeOrNull(path);
                return null;
            }

            if (_app.ReadOnly)
            {
                // The viewer keeps what it showed (AP-2.2); on the first load that is Untitled, which needs its title.
                UpdateTitle();
                UpdateStatus();
                return null;
            }

            return (TextDocument.Empty(), null, null, null);
        }
    }

    /// <summary>A file the window will not show: the notice, and the title and status of what it keeps, which on the first load is Untitled.</summary>
    private void Refused(Notice notice)
    {
        UpdateTitle();
        UpdateStatus();
        ShowNotice(notice.ByItself());
    }

    /// <summary>The document into the editor under its path: the recent list and Recently closed, the history, the title and the status (AD-3, AD-4.1, AX-9.4).</summary>
    private void ShowDocument(string? path, TextDocument document, DateTime? writeTime, bool keepHistory, ViewerPage? page, bool namedForTool)
    {
        _page = page;
        if (_path is { } old && !string.Equals(old, path, StringComparison.OrdinalIgnoreCase) && !IsClipboardPicture(old))
        {
            // AX-9.4: the file left behind joins the bundle's Recently closed list, by its own mark (KeepClosed); a
            // clipboard's picture does not, it is gone with its window.
            KeepClosed(old, _pathNotNamedByUser);
        }

        // The mark of the file shown, for Recently closed: a reload keeps the file's; any other showing sets it, a file
        // the user's own hands did not name (namedForTool) or one opened in a run through axKit Tools.
        if (!keepHistory)
        {
            _pathNotNamedByUser = namedForTool || ToolDoor.SettingsClosed;
        }

        // A file opened in a run through axKit Tools joins no recent list: that list is a setting (MC-7; KeepRecent);
        // nor does a file the user's own hands did not name (namedForTool). The clipboard's picture joins none either:
        // nothing remembers it past its window, nor a file opened while Keep recent files and folders is off (AX-5.12).
        if (path is not null && !keepHistory && !IsClipboardPicture(path) && BundleSettings.KeepsRecentLists())
        {
            // AD-4.1: Open recent file, written at once so that another window of the app lists it too.
            KeepRecent<EditorSettings>(settings => settings.RememberFile(path), namedForTool);
        }

        _path = path;
        ShowKind();
        _document = document;
        _lastWriteTime = writeTime;
        _reloadFailed = null;
        _changeNoticed = null;
        _loading = true;
        _editor.Text = _document.Text;
        _editor.Select(0, 0);
        _editor.ClearUndo();
        _loading = false;
        _text = _editor.Text;
        if (!keepHistory)
        {
            _history.Clear();
            _runTimer.Stop();
        }

        _changed = false;
        UpdateTitle();
        UpdateStatus();
        ReadDetails();
        StartLaterPage(page);
        Log.Info(path is null ? "New document" : $"Opened {LogNames.File(path)}: {page?.Kind ?? "text"}, {_document.EncodingName}, {_document.LineEndingName}");
    }

    private void OnTextChanged(object? sender, EventArgs e)
    {
        // AD-2.9: a run of keys that changed the text says no line number.
        _textChangedInBurst = true;
        if (!_loading && !_replaying)
        {
            // AD-2.5: every change the user makes, as the text before and after it; a typed key says where it was typed.
            var after = _editor.Text;
            _history.Record(_text, after, _editor.SelectionStart, _typedAt);
            // A character typed over a selection reaches the EDIT control as two changes, the selection gone and then
            // the character: the second is the same key's, typed at the same place, so that both are one step.
            var selectionGone = _typedOverSelection && after.Length < _text.Length;
            _typedOverSelection = false;
            _text = after;
            if (!selectionGone)
            {
                _typedAt = -1;
            }

            _runTimer.Stop();
            _runTimer.Start();
            // The EDIT control's own undo buffer stays empty (AD-D1): the history is the one undo.
            _editor.ClearUndo();
        }

        if (!_loading && !_changed)
        {
            _changed = true;
            UpdateTitle();
        }

        ScheduleStatus();
    }

    private void NewDocument() => AskToSave(() => LoadDocument(null), byUser: true);

    /// <summary>Options, Clear recent files and folders (bundle AX-5.12) emptied the files: Open recent file's list emptied in this window's settings too.</summary>
    protected override void RecentListsCleared() => ChangeSettings<EditorSettings>(settings => settings.RecentFiles.Clear());

    /// <summary>File → Open recent file (AD-4.1): the last ten files opened or saved under a name, from the settings; one that no longer exists is left out, or, on a share listed without the check (AX-9.5), said when chosen rather than opened as a new file.</summary>
    private void FillRecentFiles() =>
        RecentMenu.Fill(_recentFilesItem, _settings.RecentFiles, File.Exists, Path.GetFileName, "&No recent files", CommandMark.Open, target => AskToSave(() =>
        {
            if (File.Exists(target))
            {
                LoadDocument(target);
            }
            else
            {
                Fail($"{target} no longer exists.");
            }
        }, byUser: true));

    /// <summary>File → Show current file in → File Explorer (AD-4.1): the file selected in File Explorer, one of the system's own windows (AX-7.2).</summary>
    private void ShowInExplorer()
    {
        if (_path is null)
        {
            Announce("No file yet", true);
            return;
        }

        OpenInExplorer(_path, missing: FileMissing);
    }

    /// <summary>File → Show current file in → axFile (AD-4.1): a new window of that app on the file (the folder with the file selected).</summary>
    private string? FileOrSay()
    {
        if (_path is null)
        {
            Announce("No file yet", true);
        }

        return _path;
    }

    private void OpenFile() => AskToSave(() =>
    {
        using var dialog = new OpenFileDialog { Filter = _app.FileFilter, CheckFileExists = true };
        if (_path is not null)
        {
            dialog.InitialDirectory = Path.GetDirectoryName(_path);
        }

        if (ShowSystemDialog(dialog) == DialogResult.OK)
        {
            LoadDocument(dialog.FileName);
        }
    }, byUser: true);

    /// <summary>Ctrl+S: into the file, after a name (AD-3.5) and, when the file changed behind the editor, a question (AD-3.6).</summary>
    private void Save(Action? then = null)
    {
        if (_path is null)
        {
            SaveAs(then);
            return;
        }

        if (ChangedOnDisk())
        {
            // Held by time all the same (Notice.ByUser, AX-6.4): its default, Write over, loses the other program's changes.
            ShowNotice(new Notice("The file changed on disk",
                $"{DocumentName} was {(_lastWriteTime is null && _reloadFailed is null ? "made" : "changed")} by another program since you opened it. Write over it, or reload it and lose your changes?",
                [
                    new OverlayChoice("&Write over", () => WriteFile(_path, then), IsDefault: true),
                    new OverlayChoice("&Reload and lose mine", () => Reload("Reloaded")),
                    new OverlayChoice("&Cancel", IsCancel: true),
                ]).ByUser());
            return;
        }

        WriteFile(_path, then);
    }

    /// <summary>
    /// AD-3.6, on activation: a file changed on disk is reloaded with the caret kept on its line and column when
    /// nothing is unsaved here, and said once otherwise, since Save will ask. Nothing is watched while the window
    /// stays active; the user leaves it to let another program (Claude) work and comes back.
    /// </summary>
    private void CheckDisk()
    {
        // A file that was not there when its path was opened and is there now was made by another program: it is
        // one changed on disk like any other (else Save would write over it unasked).
        if (_path is null || WriteTimeOrNull(_path) is not { } now || now == _lastWriteTime || now == _reloadFailed)
        {
            return;
        }

        if (_changed)
        {
            if (_changeNoticed != now)
            {
                _changeNoticed = now;
                Announce($"{DocumentName} changed on disk; Save will ask", false);
            }

            return;
        }

        Reload($"Reloaded, {DocumentName} changed on disk");
    }

    /// <summary>The file read again, the caret back on its line and column, <paramref name="announcement"/> said; one step of the history (AD-2.5).</summary>
    private void Reload(string announcement)
    {
        var before = _text;
        var (line, column, _) = Position();
        if (!LoadDocument(_path, keepHistory: true))
        {
            // The file cannot be read or shown now: the notice says so, and the text stays.
            return;
        }

        MoveTo(line, column);
        _history.Record(before, _text, _editor.SelectionStart, typedAt: -1);
        Announce(announcement, false);
    }

    private void SaveAs(Action? then = null)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = _app.FileFilter,
            FileName = DocumentName,
            DefaultExt = _path is null ? _app.DefaultExtension : Path.GetExtension(_path).TrimStart('.'),
            AddExtension = _path is null,
            OverwritePrompt = true,
        };
        if (_path is not null)
        {
            dialog.InitialDirectory = Path.GetDirectoryName(_path);
        }

        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        // The document is renamed once the write has succeeded (AD-3.5): with the new path taken first, a failed
        // write would leave the window under the old name with the new path.
        WriteFile(dialog.FileName, then, remember: true);
    }

    /// <summary>
    /// The text written to <paramref name="path"/>, which becomes the document's (and, with
    /// <paramref name="remember"/>, joins the recent files); false, with the error as a notice and nothing changed,
    /// when it cannot be written. A file read in a Windows code page that cannot hold a character of the text now
    /// is not written in it (AD-3.3a): the character would become a question mark without a word. The window asks
    /// once, Save as UTF-8 or Cancel, and writes nothing until the answer; after Save as UTF-8 the document is UTF-8,
    /// and the status bar says so.
    /// </summary>
    private bool WriteFile(string path, Action? then, bool remember = false, bool asUtf8 = false)
    {
        var text = _editor.Text;
        var document = _document;
        if (!document.Holds(text))
        {
            if (!asUtf8)
            {
                var first = document.FirstNotHeld(text);
                ShowNotice(new Notice("Save as UTF-8?",
                    $"{DocumentName} is written in {document.EncodingName}, which cannot hold every character of the text now"
                    + (first is { } found ? $": the first is {found.Character} in line {found.Line}" : string.Empty)
                    + ". Saved in it, each such character would become a question mark. Save as UTF-8 holds them all; Cancel writes nothing.",
                    [
                        new OverlayChoice("&Save as UTF-8", () => WriteFile(path, then, remember, asUtf8: true), IsDefault: true),
                        new OverlayChoice("&Cancel", IsCancel: true),
                    ]).ByUser(defaultLosesNothing: "Save as UTF-8 keeps every character"));
                return false;
            }

            document = document.AsUtf8();
        }

        try
        {
            document.Write(path, text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Fail($"{path} could not be saved: {ex.Message}");
            return false;
        }

        // A file saved in a run through axKit Tools joins no recent list: that list is a setting (MC-7; KeepRecent).
        if (remember)
        {
            // Open recent file only while Keep recent files and folders is on (AX-5.12).
            if (BundleSettings.KeepsRecentLists())
            {
                KeepRecent<EditorSettings>(settings => settings.RememberFile(path));
            }


            // The name the user gave is his own (Save as), but in a run through the tools (Recently closed).
            _pathNotNamedByUser = ToolDoor.SettingsClosed;
        }

        _document = document;
        _path = path;
        ShowKind();
        _lastWriteTime = File.GetLastWriteTimeUtc(path);
        _reloadFailed = null;
        _changeNoticed = null;
        _changed = false;
        UpdateTitle();
        UpdateStatus();
        Log.Info($"Saved {LogNames.File(path)}");
        Announce("Saved", true);
        then?.Invoke();
        return true;
    }

    /// <summary>
    /// Whether the file on disk is another than the one this window read or wrote (AD-3.6): its write time moved, or
    /// the window never read it, because the path named no file when it was opened or a reload failed, and a file
    /// is there now.
    /// </summary>
    private bool ChangedOnDisk() => _path is not null && WriteTimeOrNull(_path) is { } now && now != _lastWriteTime;

    /// <summary>The file's write time; null when no file is there or it cannot be asked.</summary>
    private static DateTime? WriteTimeOrNull(string path)
    {
        try
        {
            return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// AD-6.1: runs <paramref name="then"/> at once without changes, otherwise after Save or Don't save; Cancel runs
    /// <paramref name="cancelled"/>. The question holds its keys for a moment (bundle AX-6.4) unless
    /// <paramref name="byUser"/>: New, Open and a recent file ask it as the first result of the user's own command;
    /// the window's closing asks it held, since Windows or an update's restart can close the window.
    /// </summary>
    private void AskToSave(Action then, Action? cancelled = null, bool byUser = false)
    {
        if (!_changed)
        {
            then();
            return;
        }

        var question = new Notice($"Save changes to {DocumentName}?", string.Empty,
        [
            new OverlayChoice("&Save", () => Save(then), IsDefault: true),
            new OverlayChoice("&Don't save", then),
            new OverlayChoice("&Cancel", cancelled, IsCancel: true),
        ]);
        ShowNotice(byUser ? question.ByUser(defaultLosesNothing: "Save keeps the work") : question);
    }
}

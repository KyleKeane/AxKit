using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using AxFile.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxFile;

/// <summary>
/// The operations (SPEC.md AF-4), each one announcement or one notice: the folder, the rename in place, the delete,
/// the path, the clipboard, the last three on the selected entries when there are any (AF-3.7); and the ways out of
/// the window (AF-1.3, AF-3.2, AF-4.7, AF-4.9). Every operation that changes the disk runs through one of two
/// runners: <see cref="RunOperation"/> for one on a task with a running entry in the window's history, <see cref="RunAtOnceAsync"/>
/// for one that ends at once.
/// </summary>
public sealed partial class FileForm
{
    private const int ErrorNoAssociation = 1155;

    /// <summary>File Explorer's clipboard format beside the file list: a number saying whether the files were cut (move) or copied.</summary>
    private const string DropEffectFormat = "Preferred DropEffect";
    private const int DropEffectCopy = 1;
    private const int DropEffectMove = 2;

    /// <summary>How long an operation runs before "<doing>, please wait" is said (AF-4.5).</summary>
    private const int WaitNoticeMs = 1000;

    /// <summary>How often at most a zip's count is written into its line (AF-9.2).</summary>
    private const int ProgressMs = 250;

    /// <summary>Whether the rename box about to open selects the whole name, extension included: for a new file (AF-4.1).</summary>
    private bool _renameWholeName;

    /// <summary>Whether an undo is on its way: a second Ctrl+Z says so rather than racing it.</summary>
    private bool _undoing;

    /// <summary>
    /// The paths the operations still running are writing, and the ones they are moving away (AF-4.5): every
    /// operation runs on a thread of its own and several run at once, so a second paste chooses its names around the
    /// first's, and a cut whose files are already on their way is not pasted twice.
    /// </summary>
    private readonly HashSet<string> _inFlight = new(StringComparer.OrdinalIgnoreCase);

    // ---- the runners (AF-4.5): what every operation shares ----

    /// <summary>
    /// What an operation ended with: its line in the window's history ("Moved 3 items"), the operation for its undo and
    /// for Recent operations, the entry to select in the folder it ran in, and what is said when that differs from the
    /// line ("Pasted 3 items"); or why it failed, when the shell refused it (<see cref="Failure"/>).
    /// </summary>
    private sealed record Outcome(string Line, Operation? Operation, string? Select, string? Said = null, string? Failed = null)
    {
        public static Outcome Failure(string reason) => new(string.Empty, null, null, Failed: reason);
    }

    /// <summary>
    /// Runs one operation on a task (AF-4.5): its line in the window's history and the status bar from <paramref name="doing"/> until it ends
    /// (AF-9.2), <paramref name="busy"/>, the paths it writes or moves away, held in <see cref="_inFlight"/> meanwhile,
    /// "<waiting>, please wait" when it passes a second, its failure on the line and said (<see cref="FailAction"/>),
    /// and its result: the line done, then the folder it ran in read again with the result selected and the outcome
    /// said while that is still the folder shown, the outcome said alone otherwise (<see cref="ShowResultAsync"/>).
    /// The window waits for none of them.
    /// </summary>
    private void RunOperation(string folder, string doing, string waiting, string failTitle, IReadOnlyCollection<string> busy, Func<ActionEntry, Task<Outcome>> work) => Do(async () =>
    {
        // AF-3.4: the folder's watch waits while an operation of the window's own runs, which reads the folder itself.
        _operationsRunning++;
        try
        {
            var action = Begin(doing);
            _inFlight.UnionWith(busy);
            Outcome outcome;
            try
            {
                var task = work(action);
                if (await Task.WhenAny(task, Task.Delay(WaitNoticeMs)) != task)
                {
                    Announce($"{waiting}, please wait", true);
                }

                outcome = await task;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException)
            {
                outcome = Outcome.Failure(FileOperations.Message(ex));
            }
            finally
            {
                _inFlight.ExceptWith(busy);
            }

            if (outcome.Failed is { } reason)
            {
                FailAction(action, failTitle, reason);
                return;
            }

            End(action, outcome.Line, outcome.Operation);
            await ShowResultAsync(folder, outcome.Select, outcome.Said ?? outcome.Line);
        }
        finally
        {
            _operationsRunning--;
            PostWatchFreed();
        }
    });

    /// <summary>
    /// An operation that ends at once (a rename, a new folder or file; AF-4.5), <paramref name="work"/> on a task: its
    /// line recorded done, then the folder read again with the result selected and the outcome said (<see cref="ShowResultAsync"/>;
    /// without <paramref name="sayInView"/> the caller says its own once the result is in view); "Failed: …" when it
    /// throws. True when the result is in view.
    /// </summary>
    private async Task<bool> RunAtOnceAsync(string folder, string failTitle, Func<Outcome> work, bool sayInView = true)
    {
        // AF-3.4: the folder's watch waits while an operation of the window's own runs, which reads the folder itself.
        _operationsRunning++;
        try
        {
            Outcome outcome;
            try
            {
                outcome = await Task.Run(work);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Failed(failTitle, FileOperations.Message(ex));
                return false;
            }

            if (outcome.Operation is { } operation)
            {
                Record(outcome.Line, operation);
            }

            return await ShowResultAsync(folder, outcome.Select, outcome.Said ?? outcome.Line, sayInView);
        }
        finally
        {
            _operationsRunning--;
            PostWatchFreed();
        }
    }

    // ---- undo (AF-4.14) ----

    /// <summary>Actions → Undo (Ctrl+Z, AF-4.14), wherever the focus is but in the rename box: the newest operation of the window's history that can be taken back, one per press; "Nothing to undo" when none can.</summary>
    protected override void Undo()
    {
        if (_actions.Newest() is not { } entry)
        {
            Announce(_undoing ? "Undo is still running" : "Nothing to undo", true);
            return;
        }

        UndoAction(entry);
    }

    /// <summary>
    /// One operation of the window's history taken back (AF-4.14, AF-9.2) and the entry it touched selected in its folder:
    /// "Undone: …", the line reading ", undone" afterwards; "Not undone: <name> has changed" when something else moved
    /// the entry since, the line saying so and its operation dropped. A delete comes back through the shell's own
    /// Restore on the Recycle Bin's item; the other kinds are the file operations' inverses. An undo that fails (a zip
    /// open elsewhere) leaves the line as it was, to try again.
    /// </summary>
    private void UndoAction(ActionEntry entry, bool confirmed = false)
    {
        if (_undoing)
        {
            Announce("Undo is still running", true);
            return;
        }

        if (entry.Operation is not { } operation)
        {
            Refuse("Nothing to undo");
            return;
        }

        // An undo that removes what the operation made, where it is not known to go to the Recycle Bin (no bin, too
        // large, not known to fit), asks first in those words, Cancel the default (AF-4.14); what it did is said after.
        // Held by time all the same where Delete is the default (Notice.ByUser, AX-6.4): it loses what the operation made.
        if (!confirmed && operation.UndoQuestion is { } question)
        {
            ShowNotice(Notice.Ask(question.Title, question.Text, "&Delete", () => UndoAction(entry, confirmed: true), cancelIsDefault: FileOperations.CancelIsDefault(operation.Goes)).ByUser());
            return;
        }

        _undoing = true;
        Do(async () =>
        {
            try
            {
                if (await Task.Run(() => FileOperations.CheckUndo(operation)) is { } problem)
                {
                    // "Not undone: …": the line keeps the reason without the prefix.
                    _actions.NotUndone(entry, problem.StartsWith("Not undone: ", StringComparison.Ordinal) ? problem["Not undone: ".Length..] : problem);
                    UpdateStatusBar();
                    Announce(problem, true);
                    return;
                }

                // The Restore walks the whole Recycle Bin, so it runs on a shell thread of its own, as the other shell
                // operations do. What an operation made is deleted through the shell and looked for in the bin after,
                // so that the words say where it went (AF-4.14).
                var owner = Handle;
                FileOperations.DeleteSaid? removed = null;
                string? reason;
                if (operation.Kind == OperationKind.Delete)
                {
                    reason = await FileOperations.OnShellThreadAsync(() => Shell.Undelete(owner, operation.Before));
                }
                else if (operation.UndoRemoves)
                {
                    var hasBin = operation.Goes != DeleteGoes.NoRecycleBin;
                    var done = await FileOperations.DeleteAndLookAsync(operation.After, hasBin, Shell.InRecycleBin);
                    reason = done.Failed;
                    removed = FileOperations.AfterDelete(operation.What, operation.After, done.InBin, hasBin);
                }
                else
                {
                    reason = await FileOperations.UndoAsync(operation);
                }

                if (reason == Shell.NotInRecycleBin)
                {
                    // Emptied meanwhile: a retry can never succeed, so the line says so and Ctrl+Z moves on (AF-4.14).
                    _actions.NotUndone(entry, reason);
                    UpdateStatusBar();
                    Announce("Not undone: " + reason, true);
                    return;
                }

                if (reason is not null)
                {
                    Failed("Undo failed", reason);
                    return;
                }

                _actions.Undone(entry);
                UpdateStatusBar();
                // The undo's own words are what is heard, the folder's name among them when it is another (AF-4.14).
                if (await ShowFolderAsync(operation.Folder, operation.Select ?? CurrentEntry()?.Name, remember: false, announce: false))
                {
                    Announce(removed is { } said ? operation.RemovedText(said.InBin) : operation.DoneText, true);
                }
            }
            finally
            {
                _undoing = false;
                PostWatchFreed();
            }
        });
    }

    // ---- new entries (AF-4.1, AF-4.13) ----

    /// <summary>
    /// Item → New folder… (Ctrl+Shift+N, AF-4.1): the name in a notice, the folder made and selected, "Created <name>".
    /// A refused name (the name rules, a lookalike) is said and the notice stays, as every one-field notice does
    /// (the base's <c>AskText</c>).
    /// </summary>
    private void NewFolder()
    {
        if (!TryFolder(out var folder))
        {
            return;
        }

        AskText("New folder", string.Empty, "Name:", "Name", string.Empty, "&Create",
            typed =>
            {
                var name = typed.Trim();
                Do(() => RunAtOnceAsync(folder, "New folder failed", () =>
                    new Outcome($"Created {name}", new Operation(OperationKind.NewFolder, [], [FileOperations.CreateFolder(folder, name)]), name)));
            },
            typed => CheckNewName(typed.Trim()), emptyMessage: "Type a name", cancel: "C&ancel", byUser: true);
    }

    /// <summary>
    /// Item → New text file (Ctrl+T, AF-4.1): an empty "New file.txt" made and selected, and the
    /// rename box opened on it with the whole name selected, so that the name typed, extension included, replaces
    /// it; "Created <name>" when the box cannot open (the file hidden by the filter, the focus elsewhere). New Markdown
    /// file and New JSON file do the same with ".md" and ".json" (asked 2026-11-22).
    /// </summary>
    private void NewFile() => NewFile(".txt");

    private void NewFile(string extension)
    {
        if (!TryFolder(out var folder))
        {
            return;
        }

        Do(async () =>
        {
            var path = string.Empty;
            var inView = await RunAtOnceAsync(folder, "New file failed", () =>
            {
                path = FileOperations.CreateFile(folder, extension);
                var name = Path.GetFileName(path);
                return new Outcome($"Created {name}", new Operation(OperationKind.NewFile, [], [path]), name);
            }, sayInView: false);
            if (!inView)
            {
                return;
            }

            if (_list.Focused && string.Equals(CurrentEntry()?.Path, path, StringComparison.OrdinalIgnoreCase))
            {
                Rename(wholeName: true);
            }
            else
            {
                Announce($"Created {Path.GetFileName(path)}", true);
            }
        });
    }

    /// <summary>
    /// Item → Move to folder… (AF-4.13): the notice "Move to folder" with Go to folder's field and completion, folders
    /// alone (asked 2026-10-23), the field opening on the folder shown (2026-12-18); a folder that exists (a name here or a path) takes the selected entries, or
    /// the current one, and any other name is a new folder made here first; "Moved <what> into <name>", the folder
    /// selected when it is here.
    /// </summary>
    private void MoveIntoNewFolder()
    {
        if (!TryFolder(out var folder))
        {
            return;
        }

        var targets = Targets();
        if (targets.Count == 0)
        {
            return;
        }

        var what = FileOperations.What([.. targets.Select(target => target.Name)]);
        var sources = targets.Select(target => target.Path).ToList();
        ResetCompletion();
        ShowNotice(new Notice("Move to folder", $"{what} will move into the folder typed: the field starts in the folder shown; a name typed is a folder here, made new when there is none. Alt with Down and Up completes the folder from what is typed, Alt with Right goes into a completed folder and Alt with Left goes back a level.",
        [
            new OverlayChoice("&Move", () =>
            {
                var typed = Environment.ExpandEnvironmentVariables(Overlay.InputText.Trim().Trim('"')).Replace('/', '\\').TrimEnd('\\');
                if (typed.Length == 0)
                {
                    Announce("Type a name", true);
                    return;
                }

                // The path made whole, so that "." and ".." and a folder typed with them are the folders they name.
                // A drive typed alone ("D:") is its root, never the folder Windows last used on it. Made as axKit Tools
                // judge a tool's text (ToolPaths.Resolve, MC-7.0), against the folder shown.
                if (ToolPaths.Resolve(typed, folder) is not { } resolved)
                {
                    Announce("Not found: " + typed, true);
                    return;
                }

                var target = Path.TrimEndingDirectorySeparator(resolved);
                // In a run through axKit Tools the folder is judged where it is, whatever the text's spelling: a place
                // no tool reaches is refused, and the door says why.
                if (ToolDoor.PathCheck(target) is not null)
                {
                    return;
                }
                if (FileOperations.AlreadyIn(sources, target))
                {
                    // Every entry is in that folder already: a move there would rename each to "name - 2" (for "."
                    // and for the folder shown typed as a path among them).
                    Refuse("Already in this folder");
                    return;
                }

                var exists = Directory.Exists(target);
                // In a drive's root too: the folder shown ends in a backslash there, else a new folder's name would be "Not found".
                var here = FileOperations.InFolder(target, folder);
                var name = Path.GetFileName(target) is { Length: > 0 } leaf ? leaf : target;
                if (sources.Any(source => string.Equals(source, target, StringComparison.OrdinalIgnoreCase)
                    || target.StartsWith(source.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)))
                {
                    Refuse("Cannot move a folder into itself");
                    return;
                }

                if (!exists && !here)
                {
                    Announce("Not found: " + typed, true);
                    return;
                }

                if (!exists && CheckNewName(name) is { } problem)
                {
                    Announce(problem, true);
                    return;
                }

                // The notice stays open on a refusal above (StaysOpen), so that the text can be put right.
                CloseNotice(null);
                RunOperation(folder, $"Moving {what} into {name}", "Moving", "Move failed", sources, async _ =>
                {
                    var made = exists ? null : await Task.Run(() => FileOperations.CreateFolder(folder, name));
                    var into = made ?? target;
                    var destinations = await Task.Run(() => FileOperations.Destinations(sources, into));
                    return await FileOperations.CopyOrMoveAsync(sources, destinations, move: true) is { } reason
                        ? Outcome.Failure(reason)
                        : new Outcome($"Moved {what} into {name}", new Operation(OperationKind.Move, sources, destinations, made), here ? name : null);
                });
            }, IsDefault: true, StaysOpen: true),
            new OverlayChoice("&Cancel", IsCancel: true),
        ])
        {
            // The field opens as Go to folder's does, holding the folder shown with a backslash at its end, so that the
            // first Down lists the folders here and Alt+Left is the parent at once.
            Input = new OverlayInput("Folder:", "Folder", PathToComplete(), "Type a name", KeyHook: OnPathKey),
        }.ByUser());
    }

    /// <summary>Why a name typed for a new entry cannot be used (AF-4.1, AF-4.2): the name check, or an entry here that reads the same; null when it can.</summary>
    private string? CheckNewName(string name, Entry? self = null) =>
        FileOperations.CheckName(name) ?? (Lookalike(name, self) is { } twin ? $"Reads the same as {twin}, which is already here" : null);

    /// <summary>
    /// The entry of the folder whose name reads the same as <paramref name="name"/> without being it (AF-4.2), the
    /// entry being renamed left out; null when none. Every entry read is compared, the hidden ones too.
    /// </summary>
    private string? Lookalike(string name, Entry? self = null) =>
        FileOperations.Lookalike(name, _entries.Where(entry => entry != self).Select(entry => entry.Name));

    // ---- the rename in place (AF-4.2): a box over the entry, Enter renames, Escape or leaving the box keeps the name ----

    /// <summary>
    /// Item → Rename (F2): the box over the entry with its name, the part before the extension selected; the whole
    /// name for a folder, or when asked (a new file, AF-4.1). The box and its steps are the item window's
    /// (<see cref="ItemForm.RenameSelected"/>, AX-8.7: Enter takes a name that is not refused, an unchanged one
    /// says "Name unchanged", Escape or leaving the box keeps the name); axFile says how much of the name is
    /// selected, which names it refuses, and renames.
    /// </summary>
    private void Rename(bool wholeName = false)
    {
        if (NoFolderHere() || !TryEntry(out _))
        {
            return;
        }

        _renameWholeName = wholeName;
        RenameSelected();
        _renameWholeName = false;
    }

    /// <summary>A file's name before its extension is selected in the rename box; a folder's whole name, and a new file's (AF-4.1).</summary>
    protected override int RenameSelectionLength(ItemRow row) =>
        _renameWholeName || row.IsList ? row.Name.Length : Path.GetFileNameWithoutExtension(row.Name).Length;

    /// <summary>The name check, or an entry here that reads the same (AF-4.2); said with the box kept open.</summary>
    protected override string? RefusedName(ItemRow row, string name) => CheckNewName(name, row.Tag as Entry);

    /// <summary>The typed name applied: "Renamed to <name>", the entry selected under its new name.</summary>
    protected override void RenameTo(ItemRow row, string name)
    {
        if (row.Tag is not Entry entry || _folder is not { } folder)
        {
            return;
        }

        Do(() => RunAtOnceAsync(folder, "Rename failed", () =>
            new Outcome($"Renamed {entry.Name} to {name}", new Operation(OperationKind.Rename, [entry.Path], [FileOperations.Rename(entry.Path, name)]), name, $"Renamed to {name}")));
    }

    private void EndRename() => _list.EndRename();

    // ---- delete (AF-4.3) and the path (AF-4.4) ----

    /// <summary>What a delete still weighing its entries deletes ("notes", "3 items"); null when none weighs: a second Delete meanwhile is refused.</summary>
    private string? _weighing;

    /// <summary>
    /// Item → Delete… (Delete, AF-4.3): a question in the words of what can be told of where the entries go
    /// (<see cref="RecycleBin.Where"/>), then the shell deletes the selected entries, or the current one, in one
    /// operation, and the bin is looked in: "Deleted <name>" or "Deleted n items" with a Ctrl+Z step for what the bin
    /// holds, "… for good: it did not go to the Recycle Bin" for what it does not, the entry after them selected. A
    /// weighing longer than a second shows the notice "Checking the size of <name>", whose Cancel ends it.
    /// </summary>
    private void Delete()
    {
        if (!TryFolder(out var folder))
        {
            return;
        }

        if (_weighing is { } running)
        {
            Refuse($"Still checking the size of {running}");
            return;
        }

        var targets = Targets();
        if (targets.Count == 0)
        {
            return;
        }

        var next = NameAfter(targets);
        var one = targets.Count == 1 ? targets[0] : null;
        var what = FileOperations.What([.. targets.Select(target => target.Name)]);
        var paths = targets.Select(target => target.Path).ToList();
        var anyFolder = targets.Any(target => target.IsFolder);
        _weighing = what;
        Do(async () =>
        {
            // The count ends once, whichever comes first: its Cancel, a question that will not be asked found at the
            // second, or the count done (End). All of it runs on the window's thread, and the token source is disposed
            // in the finally only after the count's task has ended and End has run, so the Cancel's action, which acts
            // only while the count is not over, never touches it after its disposal.
            var cancel = new CancellationTokenSource();
            var over = false;
            var stopped = false;
            void End()
            {
                over = true;
                _weighing = null;
                // AF-3.4: a change the folder's watch held back while the delete weighed is read now.
                PostWatchFreed();
            }

            IReadOnlyList<OverlayChoice>? waiting = null;
            string? gone = null;
            var goes = DeleteGoes.NotKnownToFit;
            try
            {
                // Off the UI thread: an entry gone meanwhile, then the drive's bin and the entries' size (AF-4.3).
                var weighing = Task.Run(() =>
                {
                    var first = FileOperations.FirstGone(paths);
                    return (Gone: first, Goes: first is null ? RecycleBin.Where(paths, cancel.Token) : DeleteGoes.NoRecycleBin);
                });
                if (await Task.WhenAny(weighing, Task.Delay(WaitNoticeMs)) != weighing && !IsDisposed)
                {
                    if (DeleteNotAsked(folder, waitingShown: false) is { } why)
                    {
                        // The rule of the end, at the second: no silent count for a question that will not be asked.
                        End();
                        cancel.Cancel();
                        Announce($"Delete of {what} not asked: {why}", true);
                    }
                    else
                    {
                        // The notice is known by its list of buttons, which the copy shown again after a find in its
                        // text keeps; it holds the window's keys as every notice does.
                        waiting =
                        [
                            new OverlayChoice("&Cancel", () =>
                            {
                                if (over)
                                {
                                    return;
                                }

                                End();
                                cancel.Cancel();
                                Announce("Delete cancelled", true);
                            }, IsDefault: true, IsCancel: true),
                        ];
                        ShowNotice(new Notice($"Checking the size of {what}", "Cancel stops the count; nothing is deleted.", waiting) { StillWanted = () => !over });
                    }
                }

                (gone, goes) = await weighing;
            }
            catch (OperationCanceledException)
            {
                // Ended by the Cancel or at the second, and said there.
            }
            finally
            {
                stopped = over;
                if (!over)
                {
                    End();
                }

                cancel.Dispose();
            }

            if (stopped || IsDisposed)
            {
                return;
            }

            // Nothing of the user's is replaced: a notice he opened, a rename box, another folder shown.
            var waitingShown = waiting is not null && NoticeOpen && Overlay.Shown is { } shown && ReferenceEquals(shown.Choices, waiting);
            var notAsked = DeleteNotAsked(folder, waitingShown);
            if (notAsked is not null || gone is not null)
            {
                if (waitingShown)
                {
                    CloseNotice(null);
                }

                Announce(gone is not null ? $"{Path.GetFileName(gone)} is not there any more" : $"Delete of {what} not asked: {notAsked}", true);
                return;
            }

            ShowNotice(Notice.Ask(FileOperations.DeleteTitle(goes, what), FileOperations.DeleteText(goes, one is null, anyFolder), "&Delete", () => RunOperation(folder, $"Deleting {what}", "Deleting", "Delete failed", paths, async _ =>
            {
                // What the bin holds afterwards is what is said and what Ctrl+Z can bring back, whatever was told before.
                var hasBin = goes != DeleteGoes.NoRecycleBin;
                var done = await FileOperations.DeleteAndLookAsync(paths, hasBin, Shell.InRecycleBin);
                if (done.Failed is { } reason)
                {
                    return Outcome.Failure(reason);
                }

                var said = FileOperations.AfterDelete(what, paths, done.InBin, hasBin);
                return new Outcome(said.Line, said.Step.Count > 0 ? new Operation(OperationKind.Delete, said.Step, []) : null, next);
            }), cancelIsDefault: FileOperations.CancelIsDefault(goes)));
        });
    }

    /// <summary>
    /// Why a delete's question is not asked now (AF-4.3), in the words after "Delete of notes not asked: ": a notice
    /// of the user's open (not the count's own, <paramref name="waitingShown"/>), the rename box open, or another
    /// folder shown than <paramref name="folder"/>; null when it can be asked.
    /// </summary>
    private string? DeleteNotAsked(string folder, bool waitingShown) =>
        NoticeOpen && !waitingShown ? "another notice is open"
        : _list.Renaming ? "a rename is open"
        : !string.Equals(_folder, folder, StringComparison.OrdinalIgnoreCase) ? "another folder is shown"
        : null;

    /// <summary>The name to select once <paramref name="gone"/> are deleted: the first entry after the current one that stays, else the last one before it; null when none stays.</summary>
    private string? NameAfter(List<Entry> gone)
    {
        var index = _list.SelectedIndex;
        var shown = ShownEntries();
        for (var i = index + 1; i < shown.Count; i++)
        {
            if (!gone.Contains(shown[i]))
            {
                return shown[i].Name;
            }
        }

        for (var i = Math.Min(index, shown.Count - 1); i >= 0; i--)
        {
            if (!gone.Contains(shown[i]))
            {
                return shown[i].Name;
            }
        }

        return null;
    }

    /// <summary>Item → Copy path (Ctrl+Shift+C, AF-4.4): the full path of the entry, or of each selected entry on a line, to the clipboard; "Copied path" or "Copied n paths".</summary>
    private void CopyPath()
    {
        var targets = Targets();
        if (targets.Count == 0)
        {
            return;
        }

        CopyText(string.Join("\r\n", targets.Select(target => target.Path)), targets.Count == 1 ? "Copied path" : $"Copied {targets.Count} paths");
    }

    // ---- the clipboard (AF-4.8): the entries as files on it, in File Explorer's formats, and its files pasted into the folder ----

    /// <summary>Item → Cut or Copy (Ctrl+X, Ctrl+C): the selected entries, or the current one, on the clipboard as files, marked to move or to copy; "Cut <name>", "Copied n items".</summary>
    private void CopyOrCut(bool cut)
    {
        if (NoFolderHere())
        {
            return;
        }

        var targets = Targets();
        if (targets.Count == 0)
        {
            return;
        }

        var files = new StringCollection();
        files.AddRange(targets.Select(target => target.Path).ToArray());
        var data = new DataObject();
        data.SetFileDropList(files);
        // The paths as text too, one per line: a text field pastes them, where the files alone would give nothing;
        // File Explorer and Paste here take the files.
        data.SetText(string.Join("\r\n", targets.Select(target => target.Path)));
        data.SetData(DropEffectFormat, new MemoryStream(BitConverter.GetBytes(cut ? DropEffectMove : DropEffectCopy)));
        try
        {
            AxClipboard.SetDataObject(data, true);
        }
        catch (ExternalException ex)
        {
            Failed(cut ? "Cut failed" : "Copy failed", ex.Message);
            return;
        }

        Announce((cut ? "Cut " : "Copied ") + FileOperations.What([.. targets.Select(target => target.Name)]), true);
    }

    /// <summary>
    /// Item → Paste (Ctrl+V): the clipboard's files copied, or moved after a cut, into the folder shown
    /// by the shell; "Pasted <name>" or "Pasted n items", with "Pasting, please wait" when it takes longer than a
    /// second. A cut file still on its way from an earlier paste is left to it: "Already pasting" when they all are,
    /// "Pasted 2 items, 1 already pasting" when some are (AF-4.5).
    /// </summary>
    private void Paste()
    {
        if (!TryFolder(out var folder))
        {
            return;
        }

        List<string> paths;
        bool move;
        try
        {
            var data = AxClipboard.GetDataObject();
            if (data is null || !data.GetDataPresent(DataFormats.FileDrop))
            {
                Refuse("Nothing to paste");
                return;
            }

            paths = (data.GetData(DataFormats.FileDrop) as string[] ?? []).Where(path => path.Length > 0).ToList();
            move = data.GetData(DropEffectFormat) is Stream effect && (ReadDropEffect(effect) & DropEffectMove) != 0;
        }
        catch (ExternalException ex)
        {
            Failed("Paste failed", ex.Message);
            return;
        }

        var stillMoving = 0;
        if (move)
        {
            // A cut entry already in this folder has nowhere to go.
            paths.RemoveAll(path => string.Equals(Path.GetDirectoryName(path), folder, StringComparison.OrdinalIgnoreCase));
            if (paths.Count == 0)
            {
                Announce("Already in this folder", true);
                return;
            }

            // A cut whose files a paste is still moving (AF-4.5): a second paste would race the first.
            stillMoving = paths.RemoveAll(_inFlight.Contains);
            if (paths.Count == 0)
            {
                Announce("Already pasting", true);
                return;
            }
        }

        if (paths.Count == 0)
        {
            Refuse("Nothing to paste");
            return;
        }

        // The names are chosen first, on a task: a name already in the folder, or one a running paste is writing, becomes "name - 2" (AF-4.8, AF-4.5).
        var reserved = _inFlight.ToList();
        Do(async () =>
        {
            var destinations = await Task.Run(() => FileOperations.Destinations(paths, folder, reserved));
            var first = Path.GetFileName(destinations[0]);
            var what = FileOperations.What([.. destinations.Select(destination => Path.GetFileName(destination))]);
            var said = $"Pasted {what}" + (stillMoving > 0 ? $", {stillMoving} already pasting" : string.Empty);
            var busy = new List<string>(destinations);
            if (move)
            {
                busy.AddRange(paths);
            }

            // The shell gives no count, so the line waits as it is until the operation ends (AF-9.2).
            RunOperation(folder, (move ? "Moving " : "Copying ") + what, "Pasting", "Paste failed", busy, async _ =>
            {
                if (await FileOperations.CopyOrMoveAsync(paths, destinations, move) is { } reason)
                {
                    return Outcome.Failure(reason);
                }

                if (move)
                {
                    // The files are gone from where they were; a second paste would find nothing, as in File Explorer.
                    try
                    {
                        AxClipboard.Clear();
                    }
                    catch (ExternalException)
                    {
                        // Another program holds the clipboard for a moment; a second paste then finds the files gone, as File Explorer's does.
                    }
                }

                // A copy's undo removes the copies: each is kept as it is now, to refuse one changed since (AF-4.14).
                var operation = new Operation(move ? OperationKind.Move : OperationKind.Copy, paths, destinations);
                return new Outcome((move ? "Moved " : "Copied ") + what, move ? operation : await Task.Run(operation.Stamped), first, said);
            });
        });
    }

    private static int ReadDropEffect(Stream stream)
    {
        var bytes = new byte[4];
        stream.Position = 0;
        return stream.Read(bytes, 0, bytes.Length) == bytes.Length ? BitConverter.ToInt32(bytes, 0) : 0;
    }

    // ---- zip files (AF-4.12): the entries into a new zip, a zip into a new folder, nothing written over ----

    /// <summary>Item → Compress to zip: the selected entries, or the current one, into a new zip in the folder; "Compressed to <name>", the zip selected; "Compressing, please wait" after a second.</summary>
    private void Compress()
    {
        if (!TryFolder(out var folder))
        {
            return;
        }

        var targets = Targets();
        if (targets.Count == 0)
        {
            return;
        }

        var sources = targets.Select(target => target.Path).ToList();
        RunArchiveWork(folder, "Compressing", "Compress failed", progress => Archives.Compress(sources, folder, progress), "Compressed to", OperationKind.Compress);
    }

    /// <summary>Item → Extract here: the zip's contents into a new folder named after it, next to it; "Extracted to <name>", the folder selected; "Not a zip file" on anything else.</summary>
    private void Extract()
    {
        if (!TryFolder(out var folder) || !TryEntry(out var entry))
        {
            return;
        }

        if (entry.IsFolder || !Archives.IsZip(entry.Path))
        {
            Refuse("Not a zip file");
            return;
        }

        RunArchiveWork(folder, "Extracting", "Extract failed", progress => Archives.Extract(entry.Path, folder, progress), "Extracted to", OperationKind.Extract);
    }

    /// <summary>
    /// Runs a zip operation (<see cref="RunOperation"/>) with its count in its line in the status bar, "Compressing, 40
    /// of 120 files" (AF-9.2, at most a few times a second), then shows the folder with the result selected and says
    /// "<done> <name>", the line saying the same.
    /// </summary>
    private void RunArchiveWork(string folder, string doing, string failTitle, Func<Action<int, int>, string> work, string done, OperationKind kind) =>
        RunOperation(folder, doing, doing, failTitle, [], async action =>
        {
            var reported = Environment.TickCount64;
            var result = await Task.Run(() => work((count, total) =>
            {
                var now = Environment.TickCount64;
                if (count == total || now - reported >= ProgressMs)
                {
                    reported = now;
                    if (!IsDisposed)
                    {
                        BeginInvoke(() => Progress(action, $"{doing}, {count} of {total} files"));
                    }
                }
            }));
            var name = Path.GetFileName(result);
            // The undo removes the result: it is kept as it is now, to refuse one changed since (AF-4.14).
            return new Outcome($"{done} {name}", await Task.Run(new Operation(kind, [], [result]).Stamped), name);
        });

    // ---- the ways out (AF-1.3, AF-3.2, AF-4.9) ----

    /// <summary>Folder → Show current folder in → File Explorer (no key): the folder opened in File Explorer, one of the system's own windows; This PC as File Explorer's own This PC.</summary>
    private void ShowFolderInExplorer()
    {
        if (_folder is null)
        {
            Refuse("No folder");
            return;
        }

        // A run through axKit Tools the user was not asked about starts no program; the door says why (ToolDoor).
        if (ToolDoor.Check(Door.StartProgram) is not null)
        {
            return;
        }

        if (FolderListing.IsThisPC(_folder))
        {
            try
            {
                // Outside call, program, Windows: opens File Explorer on This PC when the user asks for the current
                // folder in File Explorer while at the drives level; Windows' own program by its full path.
                Process.Start(new ProcessStartInfo(SystemPrograms.Explorer, "shell:MyComputerFolder") { UseShellExecute = false })?.Dispose();
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                Fail("File Explorer could not be started: " + ex.Message);
            }

            return;
        }

        OpenInExplorer(_folder);
    }

    /// <summary>Item → Show in File Explorer (no key): File Explorer on the folder with the entry selected, a folder entry too; an entry gone meanwhile is said (AX-9.10).</summary>
    private void ShowItemInExplorer()
    {
        if (!TryEntry(out var entry))
        {
            return;
        }

        OpenInExplorer(entry.Path, select: true, missing: entry.IsFolder ? FolderMissing : FileMissing);
    }

    /// <summary>Folder → New window (Ctrl+N, AF-3.3): another axFile window on the folder shown, as File Explorer's Ctrl+N; without a folder, and at This PC, one that starts as this one did (AF-3.10).</summary>
    private void NewWindow() => WindowMenu.Start(Dispatch.AxFile, RealFolder);

    /// <summary>
    /// Context → Open with axKit apps or access layers → one app (AF-4.9): a new window of it on the entry, by what the app opens
    /// (<see cref="Dispatch.PathFor"/>): a file's app on the file, a folder's app on the folder or a file's folder,
    /// axFile on the folder or the file in its folder; "Not a file" for a folder given
    /// to an app of files.
    /// </summary>
    private void OpenInAxKit(App app)
    {
        if (!TryEntry(out var entry))
        {
            return;
        }

        if (Dispatch.PathFor(app, entry.Path, entry.IsFolder) is { } path)
        {
            WindowMenu.Start(app.Verb, path);
        }
        else
        {
            Refuse("Not a file");
        }
    }

    /// <summary>Item → Open with → Windows default (AF-4.7): the program Windows has for the entry, a folder in File Explorer, or the dialog that picks one.</summary>
    private void OpenSelectedWithWindows()
    {
        if (TryEntry(out var entry))
        {
            OpenWithWindows(entry);
        }
    }

    /// <summary>Enter on any other file (AF-3.2), and Open with Windows: the program Windows has for it; when there is none, the Windows dialog that picks one, as File Explorer does.</summary>
    private void OpenWithWindows(Entry entry)
    {
        // A run through axKit Tools the user was not asked about starts no program, and no run through the tools opens a
        // place no tool reaches, nor a sensitive app's file, which Windows may give to that app; the door says why
        // (ToolDoor).
        if (ToolDoor.PathCheck(entry.Path) is not null || ToolDoor.SensitiveFileCheck(entry.Path) is not null || ToolDoor.Check(Door.StartProgram) is not null)
        {
            return;
        }

        try
        {
            // Outside call, program, Windows: opens the selected file or folder with the program Windows has for it, as
            // Enter in File Explorer does (AF-3.2), through the Windows shell; when Windows has none, its Open with
            // dialog follows.
            Process.Start(new ProcessStartInfo(entry.Path) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorNoAssociation)
        {
            if (InModalLoop(() => WindowsOpenWith.Show(Handle, entry.Path)) is { } reason)
            {
                Failed("Open with failed", reason);
            }
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            Failed("Open failed", ex.Message);
        }
    }
}

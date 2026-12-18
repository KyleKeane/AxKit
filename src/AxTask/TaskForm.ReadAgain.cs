using AxTask.Core;

namespace AxTask;

/// <summary>
/// The level read again as the window comes to the front (SPEC.md TK-4.5d; the maintainer's answer of 2026-12-17,
/// "Read again, say when changed"): another program may have written into the lists while the window was behind. Each
/// fill takes a picture of what the level is read from (<see cref="AxTask.Core.OutsideChanges"/>: the files' names and
/// write times); each activation takes it again off the UI thread and, only when something came, changed or went, reads
/// the level again with the place kept (<see cref="AxKit.Forms.ItemForm.Refill"/>) and says one line, "List changed, 2
/// new". The window's own writes are never said: each ends in a fill, which takes the picture afresh, or takes it
/// afresh itself (<see cref="PictureAgain"/>). No timer and no watcher: the look happens at the activation alone.
/// </summary>
public sealed partial class TaskForm
{
    /// <summary>What the level shown was read from, and the picture of it taken at the window's last fill; null before the first.</summary>
    private LookScope? _lookScope;

    private LookPicture? _picture;

    /// <summary>The number of the latest picture: a look taken against an older one is dropped, since the level was filled again meanwhile.</summary>
    private int _pictureRun;

    /// <summary>The number of the latest look; an older one's result is dropped.</summary>
    private int _lookRun;

    /// <summary>
    /// How long after the window came to the front its line is said at the earliest, as the configuration's line back
    /// from axJSON is: the screen reader reads the window first, and the line does not interrupt it.
    /// </summary>
    private const int SaidAfterActivationMs = 500;

    /// <summary>What the level shown is read from: the files the search found, the top folder for the top and a smart list, or the list's folder.</summary>
    private LookScope ShownScope() =>
        _search is { } search ? new LookScope(LookKind.Files, TopFolder, [.. search.Hits.Select(hit => hit.Path)])
        : _smart is not null || AtTop ? new LookScope(LookKind.Top, TopFolder, [])
        : new LookScope(LookKind.List, _folder, []);

    /// <summary>The picture of the level shown, taken with its fill (<see cref="ReadLevel"/>) on the window's thread, as the fill reads.</summary>
    private void TakePicture()
    {
        _pictureRun++;
        _lookScope = ShownScope();
        _picture = OutsideChanges.Take(_lookScope);
    }

    /// <summary>
    /// The picture taken afresh after a write of the window's own that ends in no fill (the approval key beside the
    /// list, the copies of a conversion taken back), so that the next coming to the front does not say it.
    /// </summary>
    private void PictureAgain() => TakePicture();

    /// <summary>
    /// Coming to the front (from <see cref="OnActivated"/>): the level's picture taken again off the UI thread and
    /// compared with the fill's. Skipped while a fill is held for a notice (<c>_refillHeld</c>) or work runs; the caller
    /// has skipped it already while a notice, a question, a rename or a field's change is open. Skipped is not queued:
    /// the next coming to the front looks again.
    /// </summary>
    private void LookAgain()
    {
        if (_lookScope is not { } scope || _picture is not { } before || _refillHeld || Working is not null)
        {
            return;
        }

        var run = ++_lookRun;
        var picture = _pictureRun;
        var since = Environment.TickCount64;
        Do(async () =>
        {
            var now = await Task.Run(() => OutsideChanges.Take(scope));
            if (now is null || run != _lookRun || IsDisposed || OutsideChanges.Said(OutsideChanges.Compare(before, now)) is not { } said)
            {
                return;
            }

            var wait = SaidAfterActivationMs - (Environment.TickCount64 - since);
            if (wait > 0)
            {
                After((int)wait, () => TakeLookAgain(run, picture, said));
            }
            else
            {
                TakeLookAgain(run, picture, said);
            }
        });
    }

    /// <summary>
    /// What the look found, taken on the UI thread only while the window still shows the level as it was filled (no
    /// fill since, no newer look) and no hold has begun: the level read again with the place kept, the marks of the rows
    /// that are still there kept (<see cref="AxKit.Forms.ItemForm.Refill"/>), and the one line said without
    /// interrupting. Otherwise dropped.
    /// </summary>
    private void TakeLookAgain(int run, int picture, string said)
    {
        if (IsDisposed || run != _lookRun || picture != _pictureRun || Busy || _refillHeld || Working is not null)
        {
            return;
        }

        ReadSmartListAgain();
        Refill();
        Announce(said, false);
    }

    /// <summary>A smart list of the user's read again from its file, as F5 reads it (<see cref="BeforeRefresh"/>): its conditions may be what changed.</summary>
    private void ReadSmartListAgain()
    {
        if (_smart?.Path is { } filter && File.Exists(filter))
        {
            _smart = SmartList.Read(filter);
        }
    }
}

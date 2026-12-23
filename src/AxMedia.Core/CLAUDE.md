# AxMedia.Core, the pure code

Everything of axMedia that needs no window: the one seam to Windows' media stack, the queue, a folder's media files, the settings. Unit tested in `tests/AxMedia.Tests` over temporary folders; the player itself is checked by ear. The spec is `docs/axMedia/SPEC.md` ("SPEC.md" below); the window is `src/AxMedia`, with its own `CLAUDE.md`. The bundle rules are in the root `CLAUDE.md`. The rules of media files (`MediaFiles`: the extensions, the time format, the speed steps) and `NaturalOrder` are `AxKit.Core`'s, shared with axFile.

## Commands

```
.\test.ps1 AxMedia
```

## Where things are

- `MediaPlayer` and `PlayerState` (SPEC.md AM-4.2, AM-D5): Media Foundation through MFPlay (`mfplay.dll`: `MFPCreateMediaPlayer`, `IMFPMediaPlayer`, `IMFPMediaItem`, declared as COM interfaces in vtable order with `PreserveSig`), one file at a time into the window handle given at creation. `Play` makes the item synchronously (a file that cannot be opened throws with the reason), sets it, and `Started` fires when the engine reports it set and playing; `Ended` and `Failed` are the other events; `Position`, `Duration`, `Seek` (the position reached, clamped to the file), `Pause`, `Resume`, `Stop`, `SetRate` (kept only once the engine accepts it; a file that refuses it plays at 1 and `Rate` says so), `HasVideo`, `UpdateVideo`, `Dispose` (Shutdown). `Reason` turns an HRESULT into one line.
- `PlayQueue` (AM-3): the queued paths with `Playing` (the index playing or last played, -1 for none; `Set`, `Add`, `Select`, `MoveOn`, `Remove` keeping the index on its file, `Clear`; `OrderBy(name)` with `ByName`, AM-3.6: the queue itself put in the order of the files' names or back in the order added, each file keeping its number in the order of adding, the file playing staying the one playing, files added later taking their place by name; `Reorder`, AM-3.7: the user's own order from the item window's moves, which becomes the order added, refused while kept by name), `Lines(active)` (the names, the playing one marked "(playing)" while the player is active, or "Queue is empty"), `ListName` ("Queue, 12 items"), `IsFile`, `Information` ("03 Chapter 3.mp3, 3 of 12"), `PlaceText` (the status bar's "3 of 12, speed 1.25").
- `PlayerSaid` (AM-4, AM-6): the window's sentences of the player, each made here once and tested: `NothingPlaying`, `State` (the word, "Opening" too), `PositionOf` ("0:12 of 3:40"), `WhatIsPlaying` (F7), `StatusState` (the status bar's first part), `InformationOfPlaying` (what F8 adds for the file playing), `Playing`, `CannotPlay`, `Added`.
- `MediaFolder` (AM-1.1, AM-3.2, AM-D2): `Files` (a folder's media files in natural order, hidden and system ones left out), `Queue` (what a play of paths makes: one file with its folder's media files around it and its index, a folder from the first, several paths expanded), `Expand` (what an add appends: files as they are, folders as their media files).
- `MediaSettings` (AM-7.1): the settings file, on the bundle's `WindowSettings`, with `SayEachFile`, `Speed`, `SeekSeconds` and `Recent` (the files and folders added by command, ten).

## Gotchas already learned

- In a COM interface a C# `bool` marshals as a two-byte VARIANT_BOOL, not the four-byte BOOL MFPlay uses: the BOOL parameters are `int`.
- MFPlay's events arrive as a pointer to a header, on a thread of MFPlay's choosing (a worker thread was seen); only the header's first two fields (the type and the HRESULT) are read there, and everything else happens on the window's thread through the `post` action the window hands the player (its `BeginInvoke`), so the engine is only ever called from the thread that made it. Calling it from another thread fails with E_NOINTERFACE: Windows has no proxy for MFPlay's interfaces, and `SynchronizationContext.Current` was found not to be the WinForms one in an off-screen probe, which is why the window passes its own marshalling in.
- The `PROPVARIANT` for a position is `VT_I8` with the value in 100-nanosecond units, which is what `TimeSpan.Ticks` are.
- An event names the item it is about (the pointer right after the header, in the item-set, play and ended events alike); one about an item replaced by a quicker second `Play` is left alone, told by the interface pointer kept in `_itemPointer`, so that the old item's failure never skips the new file.

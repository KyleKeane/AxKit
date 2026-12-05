# The question flow and the message path

The rules the reviews of 2026-11-27 and 2026-11-28 set for the control area's answers, as they stand over Claude Code's stream (`MainForm.Area.cs`, `MainForm.Input.cs`; SPEC.md D33). Read it before changing the flow or the message path, and keep it current in the same commit.

The screen's half (a message typed onto Claude Code's prompt row and checked there, given back when the row did not take it, a draft left on the row, the answers typed a key at a time, the fourteen reviews of 2026-11-27 to 2026-11-30 that set those rules) went with the screen on 2026-12-04; git keeps it.

- Nothing the user did not hear is answered by a key (bundle rule 11). Every list and field that answers asks `StillAsked` first, with the model's number of what it was shown for (`StreamModel.Asked`, `StillAsks`; the wait keeps it for a typed answer): the next request is the model's at once while the old list still shows (script 62).
- Every list and field reaches the area through `AreaList` or `AreaField` alone, which hold it (`hold: true`, bundle AX-6.4; never work the hold out from `UserActed`, which decides the chime only) and wrap Enter, Escape and a key of its own in the caller's check (`StillAsked`, `OfferStillShown`).
- The message field's Enter is held back while what Claude waits on has not been put to the user yet (`FieldWaitsForQuestion`): a "2" typed for something Claude wrote, in the moment before a tool call's question settles into the area, would allow that call with nothing of it heard.
- An answer that goes back calls `MarkWaitOver`, so that the next request is asked anew even when it reads the same.
- A message is one line written whole (`StreamMessage`, stream-mode.md SM-5.1); a typed text that would not do over the stream what the user expects is said first and stays in the field (`StreamHolds`, `_keptMessage`).

# AxKit.Forms: gotchas of the Windows controls and NVDA

What the windows of the bundle learned about Windows Forms, the Win32 controls under them and NVDA, which holds for every
window and not for one app. They were written in axChatCloud's window notes, where they were found, and moved here word for
word; "the app" in them is axChatCloud, where each was met. Read this before
changing a control, a notice, a sound or an announcement of any window.

- `FindForm` is not a usable class name in a `Form`: it hides `Control.FindForm()`.
- `Control.Visible` is false for every child while the form itself is not shown, and `Button.PerformClick` does nothing then (`CanSelect` is false). The notice state is therefore a flag in the window base (`AxKitForm.NoticeOpen`), not the panel's `Visible`, and the off-screen probe reads each control's own state (`Control.GetState(States.Visible)` by reflection) and fires clicks through `OnClick`. The focus after a notice is the base's one rule (AX-6.5): the window only derives `KeepCaret` from the control the base remembered.
- The control area's lists are `ListBox` and `CheckedListBox`: NVDA announced a `ListView` in Details view as a table. An exception in an event handler of an off-screen probe opens WinForms' error dialog, which waits unseen and looks like a hang; run such probes inside a message loop (`Application.Run` with a timer) and suspect an exception first.
- A form's `AcceptButton` and `CancelButton` are the way to make Enter and Escape reach a notice's buttons from a read-only multi-line `TextBox` (`AcceptsReturn` off) and from the single-line field; Enter on a focused button presses that button, as in a real dialog. The window's own shortcuts and the menu's are skipped by returning from `ProcessCmdKey` without calling the base while a notice shows; Alt and F10 alone are `WM_SYSCOMMAND` `SC_KEYMENU` with a zero low word of `lParam`, swallowed in `WndProc`.
- Ctrl+Escape is a Windows system key (Start menu) and never reaches the app; Alt+Escape and Ctrl+Shift+Escape are taken too. The app's interrupt key is Ctrl+I, and plain Escape in the message field is a guard that only announces it (FR-2.3, D20).
- A `ToolStripStatusLabel` that does not fit the strip (or has `Spring`) is not exposed to UI Automation; `StatusLayout` gives both labels fixed widths when their texts do not fit.
- WinForms' `TextBoxBase.ScrollToCaret` (and every `Text` read) copies the whole edit-control text first: about 1 ms per call at 20 000 lines, on every frame while the message field has the focus. The view sends `EM_SCROLLCARET` itself. An edit near the top of a word-wrapped EDIT control re-wraps everything below it (0.7 s at 20 000 lines); streaming edits land at the bottom and cost nothing, so keep it that way and keep the transcript cap.
- `EM_SCROLLCARET` is ignored by an edit control that does not have the focus, so an off-screen probe cannot rely on it (nor can code that runs while the other control has the focus): scroll explicitly with `EM_LINESCROLL` against `EM_GETFIRSTVISIBLELINE`, as `EditKeys.Page` does. The native Page Down of a three-row field does nothing while the text fits it, which is why the field has the app's paging too.
- winmm `PlaySound` opens and closes the audio device on every call and backs up when called in quick succession: the ticks stuttered and were reported as clogged (1.2.1), and its `SND_NOSTOP` flag silenced them for good once the device never finished a sound (1.1.0). `Sounds` keeps one `waveOut` device open for the life of the process, prepares every sound's buffer once and plays it with a single `waveOutWrite`. A chime calls `waveOutReset` first (it replaces whatever plays); a tick is dropped while its own buffer is still queued (`WHDR_INQUEUE`), so a tick during a chime follows the chime and ticks never pile up. The wave data and the headers are pinned or unmanaged for the life of the process, since the device reads and writes them after the call returns. The working music (SPEC.md FR-7.9) loops as one buffer with `WHDR_BEGINLOOP | WHDR_ENDLOOP` and an endless `dwLoops`, set before each write (after `waveOutPrepareHeader`, which wants the flags clear), on a second device: on the chimes' device a chime's reset would cut it off and a tick would wait behind it for ever. The recurring chords of background work, 4.6 s each, have a third device for the same reasons, and are made at their first use off the UI thread (some tens of milliseconds each). All are one `Device` class inside `Sounds`; there is no second code path.
- UIA notifications raised back to back are not all spoken: NVDA read the first few of a burst of per-line notifications and dropped the rest. A whole message of Claude's arrives at once, so anything spoken per line must be joined into one notification per arrival (`Arrivals` in Core, SPEC.md D32).
- NVDA re-sends Enter in an editable text as a fresh press and release (measured 2026-12-15): its script for Enter there
  (`script_caret_newLine`, bound to Enter and the numeric keypad's Enter alone, never with Shift, Ctrl or Alt: read from
  NVDA's own files 2026-12-15; its caret scripts do the same with the arrows, Home, End, the page keys, Backspace and
  Delete in a text, so bit 30 is not to be relied on for those there either) traps each key-down the keyboard repeats and sends it on, so a
  held Enter reaches the window as twenty-five to thirty key-downs a second after the repeat delay, none with bit 30 ("the
  key was down already") and each with a key up before the next. Do not rely on bit 30 for Enter, Backspace or Delete
  in a text: ask `AnswerKeys.IsRepeat`, which also takes such a key within a second, or Windows' repeat delay and a
  margin when longer, of the same key's last key-down or key-up, with no other key-down and no typed character between, for the key still held
  (`HeldKeyRun`, fed by the thread's first message filter, `MessageCount`, at the message's own time), and where an
  Enter is taken `AnswerKeys.RepeatTaken`, with no sound. NVDA
  cancels its own speech at each of those key presses, so the words the first Enter brought are cut off while the key
  is held, and no window can stop that: each repeat taken puts off the window's one-shot wait
  (`AxKitForm.WaitForHeldEnter`, `HeldKeyRun.AfterMs`), and once the key is let go the window says the cut words again,
  or a notice its text, or plays the refused sound once (`HeldKeyRun.Ended`; the words given to the screen reader are
  noted where `EventDoor` gives them, `AxKitForm.NoteSaid`). In a list or on a button NVDA has no such script and the repeats
  come marked. The key ups between also ended a `ByUser` notice's wait for the keys to be let go: a re-sent Enter
  closed one until it was judged by time, and Escape pressed while Enter was held closed axTask's form under NVDA
  (script 35) until such a key-up was judged by time as well (below).
- Measured 2026-12-22, 05:16, on the maintainer's computer with NVDA running, his own finger, in a text
  (`tools/KeyProbe`; the file stays on his computer). Held Backspace, 5.4 s: 144 key-downs, none with bit 30, each
  followed by its key-up 2 to 12 ms later (middle 4 ms); the first gap between key-downs 521.5 ms, the 142 after it
  20.7 to 49.1 ms (middle 34.5). Held Enter, three holds: first gap 521.5, 520.8 and 522.9 ms, the gaps after 18.9 to
  51.5 ms (middle 33 to 35), each key-up 3 to 17 ms after its key-down (middle 8). `GetAsyncKeyState` read the key up
  in every gap, and Raw Input showed every make and break with no device (sent by a program) and a break before the
  real release each time: neither the message, the async state nor Raw Input says the key is held. Escape pressed
  while Enter was held came 0.7 ms after an Enter key-up, and no Enter key-down came after it (a second key ends the
  first key's repeat). So time is the only sign, and the times are Windows' own: the repeat delay
  (`SystemInformation.KeyboardDelay`, `SPI_GETKEYBOARDDELAY`, 0 to 3 for about 250 ms to 1 s; 1 there, and the first
  repeat came some 20 ms after it) and the repeat speed. The rule's time is the larger of a second (the time of
  before, `KeyHold.DefaultMs`) and the delay with one number of axKit's own, `HeldKeyRun.MarginMs` (100 ms):
  `HeldKeyRun.WindowMs`, the second on that computer and at every setting but 3, where it is 1.1 s. A key-down of the
  same key within it of the key's last key-down or key-up is a repeat (`AnswerKeys.IsRepeat`), and a notice's hold
  until the keys are let go counts a key whose key-up may be NVDA's (its last key-down unmarked, in a text, one judged
  by time: `AnswerKeys.UpMayBeResent`) as let go only once that time has passed since the key-up with no new key-down
  of it (`OverlayPanel`, `AnswerKeys.LetGoAfterMs`); a key-down of it within that time, wherever it goes, is the key
  still held (`OverlayPanel.StillHeldAfterResentUp`: after NVDA's key-up Windows may send the keyboard's next repeat
  unmarked to a list, a check box or a button of the notice, where nothing judges by time; the second reader's
  finding of 2026-12-22). A key whose last key-down was marked, or went to a list, a button or a menu, is let go at
  its key-up as before. What it costs without NVDA: a key pressed in a text that opened a notice the user asked for,
  let go before it repeated, holds that notice's keys until the cap of a second from the notice's showing ends the
  hold.
- The EDIT control's Ctrl+Up and Ctrl+Down scroll the view one row and leave the caret where it is, as Notepad's do; a screen reader hears nothing for them. `EditKeys.Move` gives them a meaning. From 2.4.0 it was Word's paragraph with the `p` key's blank-line rule (SPEC.md FR-2.1, §6.4), after a paragraph as a whole logical line and a step of one line keeping the column were tried and dropped; since 2026-11-30 (AX-8.19, the maintainer's rule: Ctrl+arrow the unit, Ctrl+Shift+arrow the parent) Ctrl+Up and Ctrl+Down go by logical line, the start of the line, which with word wrap on is what Up and Down are not, and the paragraph moved to Ctrl+Shift with the arrows; the selection by paragraph went.
- The EDIT control with word wrap off (`ES_AUTOHSCROLL`) scrolls the view by a large part of its width the first times the caret passes an edge, and has no setting for that step: the maintainer found it jarring (2026-11-30). `EditKeys.KeepView` scrolls it back after the control's own move, one character at a time (`notes/controls.md`). `EM_LINESCROLL`'s step across is a "character" the control works out when its font is set, not a pixel and not the font's `tmAveCharWidth`: for a proportional font it is `(cx/26+1)/2` over the width of a to z and A to Z (Segoe UI 9: 7, against an average width of 6), which a scroll taken in the average width overshoots until the caret stands outside the view (`NoWrapView.Unit`). While the caret is outside the view the control parks it near x = -20000, so `GetCaretPos` then says nothing of where it is.

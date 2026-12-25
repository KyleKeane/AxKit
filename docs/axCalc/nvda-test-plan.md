# axCalc NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App calc`. No files are needed. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axCalc/SPEC.md` (AC-n.m).

## 1. Start (AC-1, AC-2)

1. Start axCalc: NVDA reads "axCalc (axKit Tools: none) window", then "Expression, edit". Nothing else is spoken.
2. Shift+Tab: the history, a text since 2026-11-22: NVDA says "History" and that it is a read-only text, blank when empty, else the last line. Tab: the field again. F6 and Ctrl+Tab: the same two.
3. NVDA+End (NVDA+Shift+End in NVDA's laptop layout): the status bar: "No answer yet" (or "Answer …") and "Degrees, no variables".
4. Alt+F4 closes the window without a question.

## 2. Answers (AC-3, AC-6)

1. Type `1920*1080*4`, Enter: "8294400". The field is empty. Shift+Tab: the history's last line "1920*1080*4 = 8294400".
2. In the field, `*2`, Enter: "16588800". `-3`, Enter: "-3". `ans*2`, Enter: "-6".
3. `rate = 1.25`, Enter: "rate = 1.25". `400 * rate`, Enter: "500". NVDA+End (NVDA+Shift+End in NVDA's laptop layout): "Degrees, 1 variable".
4. `sqrt(-1)`, Enter: "Error: not a real number"; the field still holds `sqrt(-1)` (Shift+Home reads it). `(2+3`, Enter: "Error: missing closing parenthesis". `foo`, Enter: "Error: unknown name foo".
5. Ctrl+Delete with text: "Cleared". Ctrl+Delete again: "Empty". Enter on the empty field: "Type an expression".
   Type `3`, Escape: the edge sound, and the field still holds `3`; Ctrl+Delete.
6. F7: "Answer 500" (the last answer).
7. Up and Down in the field: the edit control's own; the field's text does not change to a history line.
8. `sin(30)`, Enter: "0.5". Options, Angles, Radians: "Radians"; `sin(pi/2)`, Enter: "1". Options, Angles, Degrees: "Degrees".

## 3. Other bases (AC-4)

1. `255`, Enter, then F8: "255, hex FF, binary 1111 1111, octal 377".
2. `2.5`, Enter, F8: "2.5 is not a whole number".
3. `255`, Enter; Session, Copy answer in, Hexadecimal: "Copied 0xFF"; paste into axDown: `0xFF`.

## 4. The history (AC-5)

1. Shift+Tab to the history; Up and Down: each line read alone, nothing else.
2. On `1920*1080*4 = 8294400`, Ctrl+Shift+C: "Copied 8294400". F8: that line's bases.
3. Enter: the focus in the field, which holds `1920*1080*4` with the caret at its end (NVDA reads the field and its text). Change it, Enter: the new answer.
4. In the history, Delete: nothing is removed and the line is as it was. Escape: back to the field.
4a. The history's letters (AC-5.7): a: the next answer, read; Shift+A: the one before; l: "Line N of M"; m: "Bookmark 1 added", and Up reads the bookmark's line; k: to the bookmark; m on it: "Bookmark 1 removed"; Backspace: "Back to" and the line before the jump.
5. Ctrl+F in the window: the Find notice; type `rate`, Enter: the caret on the line `rate = 1.25`, read; F3: the next match or the same again.
6. Ctrl+S: the Windows save dialog; save as `calc-test.txt`: "Saved calc-test.txt". Open the file in axDown: one line per entry.
7. Ctrl+Shift+Delete: the notice "Clear the history?" with "The N entries cannot be brought back."; Escape: nothing changes. Ctrl+Shift+Delete, wait a second, Enter: "History cleared"; Shift+Tab: the history, blank.
7a. A question whose default loses something holds for a moment however it was opened (bundle AX-6.4): with a few entries again, Actions, Clear history chosen with Enter, and Enter pressed again at once: the edge sound, and nothing is cleared. After a second, Escape: the notice closes and nothing changes. Ctrl+Shift+Delete and Enter at once: the edge sound, nothing cleared; Enter again after a second: "History cleared".
8. Session, Variables: the notice lists `rate = 1.25`; Escape at once closes it, with no wait and no sound (a notice you opened that loses nothing takes its keys once the keys that opened it are let go). Session, Clear variables, wait a second, Enter: "Variables cleared".

## 5. Kept between runs (AC-9)

0. With no `axCalc.json` (a fresh start): Options shows Keep history between runs unchecked (off at first, bundle AX-5.12); make an answer, close axCalc, start it again: the history is empty.
1. Options, Keep history between runs (checked). Make two answers, close axCalc, start it again: the history holds them; F7 says the last.
2. Options, Keep history between runs (unchecked), close and start again: the history is empty.

## 6. Text, notices, the Window, axKit and Help menus (AC-7)

1. Ctrl+Plus: "Text size 13" (or the next size); Ctrl+Minus back.
2. Help, Keyboard shortcuts: the notice; h moves by heading; Escape closes it. Help, User guide: this guide; Escape.
3. Alt+K: the axKit menu; Apps lists axCalc, with its key. Alt+H, About, Version names axCalc among the apps.
4. F1, type `bases`, Enter: the bases of the last answer are said. F1 with nothing typed: Down reads the rules of the
   keys line by line, Enter on one says it again and the palette stays; Escape. Ctrl+Comma opens the same palette.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. Alt, then Right along the bar: Session, Actions, Navigation, Context, Options, Window, axKit, Help; Alt, C: one item, "Nothing for the focus here yet".

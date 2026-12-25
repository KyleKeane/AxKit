# AxCalc.Core, the pure code

Everything of axCalc that needs no window. Unit tested in `tests/AxCalc.Tests`. The spec is `docs/axCalc/SPEC.md` ("SPEC.md" below); the window is `src/AxCalc`, with its own `CLAUDE.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\test.ps1 AxCalc
```

## Where things are

- `Calculator` and `Evaluation` (SPEC.md AC-3): the evaluator, a recursive descent parser over doubles with one method per level of the grammar (written out in the class comment, loosest first), the variables (case-insensitive names), the last answer (`Answer`, which `ans` and a leading operator continue from) and the angle unit (`Degrees`). `Evaluate` returns an `Evaluation` with the value, its text, the variable an assignment set and the error; `Spoken` is the announcement. The errors are a private exception inside the parser, turned into `Evaluation.Failed` with the message that follows "Error: ".
- `NumberText` (AC-3.7, AC-4): `Format` (plain digits for a whole number under 10^15, 15 significant digits otherwise, `-0` as `0`), `Bases` (the spoken line with hexadecimal and binary in groups of four) and `Code` (`0xFF`, `0b…`, `0o…` for the clipboard).
- `CalcEntry` (AC-5.1): one history line, the expression, the answer's text and value, and the variable's name for an assignment; `Label` is the line's text.
- `CalcTranscript` (AC-2.1; `CalcTranscriptTests`): the history's lines for the bundle's conversation window, on `AxKit.Core`'s `LineStore` without a console: `AddAnswer` and `Load` (an answer is a plain line), `RemoveOldestAnswer` (with the bookmark in front of it), `ClearAnswers` (answers and bookmarks; the app's system lines stay), `AddSystemLine` ("System: …" at the end), `Answers`. It holds lines alone; which entry a line is stays the window's.
- `CalcWords` (AC-2.3, AC-4, AC-5; `CalcWordsTests`): the sentences the window says in more than one place, each once: `NoAnswer`, `HistoryEmpty`, `LastAnswer`, `Angle` and the status bar's two parts (`Status`, the variables counted by `MenuText.Count`, `NoVariables` for none). The window calls them and never types them again.
- `CalcSettings` (AC-9.1): the settings file with the angle unit, Keep history (off at first since 2026-12-25, bundle AX-5.12; a file that names it on keeps it on, and a value no true or false reads as on through `KeepHistoryReader`, as it read before), the history (500 at most) and the variables; `Keep` takes the window's state, or nothing of it with Keep history off; `Sanitize` drops entries and variables a hand-edited file got wrong.

## Gotchas

- A trigonometric result is rounded at the 15th decimal place, so that sin(30°) is 0.5 and sin(180°) is 0 rather than 1.2E-16 (`Trig`); tan of an odd multiple of 90° is the error "not a real number".
- `2e3` is a number (2000) but `2e` is 2 followed by the unexpected name e: an exponent is read only when a digit follows the e and its sign. A dot with no digit on either side is "unexpected ." whatever follows (`.e5` too, which would otherwise be .NET's format exception, caught by no one); `1.` and `1.e2` are numbers.
- The executable runs with invariant globalization; every number is parsed and formatted with `CultureInfo.InvariantCulture` anyway, so that a decimal comma never appears.

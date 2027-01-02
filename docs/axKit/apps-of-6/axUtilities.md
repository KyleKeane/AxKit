# axUtilities

What was decided for axUtilities, the app of release 6 for utilities. Decided 2026-12-31 and 2027-01-01, not built. A
line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules are
those of `docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench before
the build.

## What it is

- **Takes the place of** axCalc, which is retired once Calculate is here. Calculate is the one utility of release 6.
  It is a simple placeholder, something to test the tooling with; the other functions of axCalc go with axCalc.
- **What a utility is** (the maintainer, 2026-12-31): a value in and a value out, touching no file, window, program,
  network or AI. A utility of the user's own is a recipe of building blocks that axKit provides, data and never code.
  It is written as one item of a list in axList that is made from a pattern; it is off until it is turned on in axAI,
  and off again when it changes. A workflow or an AI that calls a utility gains no power by it.
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): nothing. The answers are always forgotten when the window closes, and the switch that keeps them
  goes.
- **Leaves it**: an answer the user copies, to the clipboard.
- **The hold** (rule 6): nothing to hold; it opens no file.

## The window

- **Where it opens**: in the list of utilities, on Calculate, not in the field. Enter opens the box. A second start
  goes to the window that is open. It starts on nothing, and nothing of it is ready at sign-in (the assistant's).
- **What Calculate works out**: plus, minus, times, divided, brackets and percent. There are no names, no functions,
  no angles, no powers and no hexadecimal, binary or octal. Percent is always the hundredth part: 200 + 10% is 200.1,
  and 50% alone is 0.5.
- **The answer** is said and stands in the field, selected: a number starts anew, and a sign goes on from it. The box stays
  open, and Escape closes it. A mistake is said in words, and what was typed is still there.
- **How an answer is written**: with a point, whatever Windows' region says. A whole number under 10 to the 15th is
  written out; any other has at most 15 digits, so that 0.1 + 0.2 is 0.3.
- **Answers**, below Calculate, lists each sum with its answer, the newest first. Enter puts one back in the box, and
  Ctrl+C copies an answer. Delete on one answer does nothing and plays the edge sound; Clear answers, a command,
  clears them all (the assistant's).
- **The marks of a utility**: three, each listed and managed in one app: a hotkey in axSettings, a step of a workflow
  in axWorkflow, offered to an AI in axAI. A new utility starts as a step of a workflow alone
  (`src/AxKit.Core/Contracts/UtilityTable.cs`), and so does Calculate, which has no other mark. A hotkey of the user's
  own for a utility is not in release 6.
- **F9** says the last answer, how many answers there are, and whether programs may ask this window (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The menus** keep the strict order of the groups, with Exit always last. The app has no setting of its own.

## Built-in workflow

One: Work something out.

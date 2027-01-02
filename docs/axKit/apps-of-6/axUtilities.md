# axUtilities

What was decided for axUtilities, the app of release 6 for small helpers. Decided 2026-12-31 and 2027-01-01, not built. A
line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules are
those of `docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench before
the build.

## What it is

- **Takes the place of** axCalc, which is retired once Calculate is here. Calculate is the one helper of release 6. It is a
  simple placeholder, something to test the tooling with; the other functions of axCalc go with axCalc.
- **What a utility is** (the maintainer, 2026-12-31): a value in and a value out, touching no file, window, program, network
  or AI. A utility of the user's own is a recipe of building blocks that axKit provides, data and never code. A workflow
  or an AI that calls a utility gains no power by it.
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): nothing. The answers are always forgotten when the window closes, and the switch that keeps them goes.
- **Leaves it**: an answer the user copies, to the clipboard.
- **The hold** (rule 6): nothing to hold; it opens no file.

## The window

- **Where it opens**: in the list of helpers, on Calculate, not in the field. Enter opens the box.
- **What Calculate works out**: plus, minus, times, divided, brackets and percent. There are no names, no functions, no
  angles, no powers and no hexadecimal, binary or octal.
- **The answer** is said and stands in the field, selected: a number starts anew, and a sign goes on from it. The box stays
  open, and Escape closes it. A mistake is said in words, and what was typed is still there.
- **Answers**, below Calculate, lists each sum with its answer, the newest first. Enter puts one back in the box, and Ctrl+C
  copies an answer.
- **The marks of a utility**: three, each listed and managed in one app: a hotkey in axSettings, a step of a workflow in
  axWorkflow, offered to an AI in axAI. A new utility starts as a step of a workflow alone
  (`src/AxKit.Core/Contracts/UtilityTable.cs`). A hotkey of the user's own for a utility is not in release 6.
- **F9** says the last answer, how many answers there are, and whether programs may ask this window (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The menus** keep the strict order of the groups, with Exit always last. The app has no setting of its own.

## Built-in workflow

One: Work something out.

## Not settled

- Which marks Calculate has: the table says what every new utility starts with, and no row says it of Calculate. The
  maintainer also named the API as a way to reach a utility, and no mark of the table is for a program.

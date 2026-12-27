# How axKit is built to this

This page lists the choices behind axKit and the reason for each. Most of them are rules of the project that a
test or a check holds. The links lead to where each is written in full.

## Design for speech

1. axKit was not made accessible after it was built. It was designed for speech from the first line, by a person
   who uses it by speech all day.
2. Three choices come before all the others:
   - **Plain Windows controls.** Every window is made of the oldest and simplest parts Windows has: text fields,
     lists, menus, a status bar. Screen readers have read these reliably for decades. There is no web page inside
     the window and no custom-drawn control.
   - **Keyboard only.** Every action works without a mouse. This is not a mode. The program is meant to be used
     in no other way.
   - **One window.** A question, an error or a help text appears inside the window that asked. It never appears as
     a second window, which can hide behind the first or take the focus unexpectedly.

Written in: [the accessibility rules every app follows](../axKit/SPEC.md) (section AX-7 of the bundle's
specification).

## Consistency across apps

The largest hidden cost of using a computer by ear is learning each program. axKit aims to make that cost be paid
once.

- **Keys.** A key is either the same in every window or belongs to one window and is kept in that window's one
  table. A modifier carries a meaning: the same modifier does the same kind of thing wherever it is used. A test
  fails when two keys collide or a window lacks its table. [The map of the keys](../axKit/key-map.md).
- **Kinds of window.** Every app is one of a few kinds of window: a text editor, a conversation, a list of items
  with their fields, a search field that comes up over any program. An app does not build a window of its own.
  What is learned in the file manager works in the task list and the password list.
  [The framework](../axKit/framework.md).
- **Lists.** Every list behaves the same. Typing letters finds a row. Reaching either end plays the same sound.
  Wherever a list allows several rows to be selected, selection works the same way.
- **Questions and forms.** Questions, errors and forms are made from the same shared pieces in every app. A form
  has fixed steps, and nothing on a page changes because of another control on it.

## Speech and the reading position

- **Every action is answered.** A few words, at once: what happened, or why nothing happened. Silence after a
  keypress is treated as a fault.
- **Nothing is spoken unasked.** Moving through a list reads the row and no more. Details are on keys: there are
  keys that say where the user is, what is selected and what the status is, at any time.
- **Only the user moves the reading position.** Text may arrive, a list may change, a reply may finish. The
  reading position (the caret) stays where the user put it. It moves only on the user's own command.
- **The same event sounds the same.** Everything that reaches the user is one of a closed list of kinds of event:
  something succeeded, something failed, an edge was reached, a question arrived. A kind sounds the same in every
  app, each sound is chosen by ear, and no window may play a sound of its own. Some kinds have no sound yet.
  [The events](../axKit/events.md).

## Short paths and written workflows

- **Four actions.** No goal should take more than four actions, three where possible. The goals that still take
  more are counted, and a check fails if their number grows.
- **Actions are commands.** What a user can do in a window is a named command: in a menu, in a searchable list of
  commands (the palette), and often on a key. The list of each window's commands is kept as data and checked.
  Bringing every action into it is work in progress. [Every window's commands](../axKit/window-commands.md).
- **Workflows are data.** Each thing a user can do is written as a script: a task in the user's words, its goals,
  and the keys for each. The same script is the test and the source of the written page. The built-in help
  answers from those pages. More than eight hundred goals are held this way. [The workflows](../axKit/workflows.md).

## Testing

A blind developer cannot glance at a window to see that it still works, and should not have to go through every
app by hand after each change.

- **Window scripts.** Every workflow is played against the real window after a change to that window or to a
  piece it shares with others. The windows run out of sight, on a desktop of their own, so that a check never
  takes the keyboard from the person working. A release is refused until every changed window has passed.
- **A pass with the screen reader.** Before a release, the workflows are played again with NVDA running. What
  NVDA said is recorded and compared. Speech is part of what is tested.
- **A person only where a person is needed.** Whatever a script can hear, a script checks. The maintainer's ear
  is kept for what no script can judge: how a sound feels, and whether a change is pleasant to live with.

[The automated checks](../axKit/automation.md).

## Programs that axKit sits in front of

1. Some of axKit's apps are a front end for another program: an AI coding assistant, a command shell, a password
   manager.
2. Those programs change their output whenever their makers choose. Each change would otherwise be one more thing
   for the user to relearn.
3. So everything read from such a program, and everything sent to it, passes through one place in axKit for that
   program, tested against recordings.
4. When the program changes, that one place is adjusted. What the user hears and presses stays as it was.

## User control, network and AI

- **Local first.** Every standalone app keeps its full use with the network off. The few places where axKit
  itself contacts the network are listed publicly. [What axKit reaches outside](../axKit/outside-calls.md).
- **No AI inside.** axKit's own code holds no neural network and runs no AI model. AI reaches it only through
  optional access layers over programs the user installs: Claude Code, or a chat server the user runs or names. The
  user manages those programs and decides what they may do.
  [What is AI here, and what is not](https://github.com/KyleKeane/AxKit/blob/main/NOTICE.md).
- **AI is optional and labelled.** No feature depends on AI. Wherever text written by an AI is shown, or
  something an AI asked for could happen, axKit says in plain words who wrote it, that it can be wrong, and that
  acting on it is the user's own choice. Running a command an AI suggests is never the default answer.
- **Private by default.** A convenience that costs privacy is off until the user turns it on.

## Security, privacy and reasons

- **Rules with their reasons.** Each security and privacy rule is written as data, with its reason and the code and
  test that hold it. [The security record](../axKit/security.md).
- **Boundaries for AI assistants.** axKit Tools, through which an AI assistant can read a window and, with a second
  switch, run its commands, are closed for every app until the user opens one. A sensitive app, such as the password
  list, serves them only while the user has opened that one window. [axKit Tools](../axKit/mcp.md).
- **Data on the computer.** How the data axKit keeps on the computer is protected is the next part to be decided.
  What is kept, and where, is in
  [the privacy page](https://github.com/KyleKeane/AxKit/blob/main/PRIVACY.md).
- **Who stands behind it.** One person, in his own time, with his own resources, and no university or employer.
  [Independence and funding](https://github.com/KyleKeane/AxKit/blob/main/GOVERNANCE.md).

## Long-term maintenance

- **No dependencies.** axKit uses Windows and .NET and no third-party package. So little that it depends on can
  be withdrawn or change shape under it.
- **Plain code.** There is one obvious way to do each thing, so that the code can be read and changed with little
  in mind, by a person or by an AI assistant working for a person who cannot skim it.
- **Rules held by checks.** A rule that depends on someone remembering it will be broken. Each rule of the project
  names the test that holds it.

## Limits of axKit

1. axKit is a set of its own apps. It does not fix other people's software.
2. Most of the tasks of a working life happen in other people's software: mail, meetings, shared documents, the
   systems of a workplace.
3. For those tasks, [the goals](goals.md) show how little is reached so far.
4. What axKit can do is test the standard in public: a set of everyday tools in which each task is meant to have
   a short, written, tested path by ear, with the places where it falls short shown.
5. It is one person's tools, and far smaller than the software everyone has to use.
6. What holds here is evidence that the same can be asked of other software.

Next: [The agents who build axKit: the same model of disability, applied](agents.md).

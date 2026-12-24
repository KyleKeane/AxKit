# The measure: what a tool should show before it says accessible

The word accessible is often used for software that a screen reader can only operate. This page proposes what a
tool should show before it uses the word, and states how far axKit meets that proposal.

## Two different claims

- **Compatible with a screen reader**: the controls have names, the keyboard reaches them, and a screen reader
  can speak them. This is a claim about parts.
- **Accessible**: the things people need to do with the tool can be done, from start to end, by a person using a
  screen reader and a keyboard alone, in a time and with an effort that are fair compared with doing them by
  sight. This is a claim about tasks.

Many tools that claim the second have shown only the first.

## What a tool should show

A tool that uses the word accessible should be able to show eight things.

1. **The tasks, named.** A list of the whole activities its users do with it, in their words: "find last month's
   invoice", not "the search field is labelled". If the tool is one step in a longer job, the list says where the
   job comes from and where it goes next.
2. **A written path for each task.** The exact steps with a screen reader and a keyboard alone, from opening the
   tool to the finished result. If no such path exists, that is stated.
3. **The count.** How many steps, and roughly how long, compared with the same task done by sight. A path that
   exists and takes fifty times as long does not give access.
4. **More than one way.** People differ, and so do moments. A goal should be reachable through a menu, through a
   search of commands, through a direct key, and by moving through the window. If one way is broken, another
   still works.
5. **One grammar.** The same keys and the same kinds of controls mean the same things in every part of the tool.
   The differences that remain are listed, with a reason for each.
6. **Nothing silent.** Every change the user causes, and every change that happens by itself, is either spoken or
   available on request. The tool can always say where the user is and what is selected.
7. **Proof that is run again.** Tests play the written paths through a real screen reader and check what was
   spoken. The tests are played again whenever the tool changes. A path tested once by hand two years ago is not
   proof.
8. **The gaps, in public.** The tasks that cannot be done yet are listed beside the ones that can.

None of this needs new technology. It needs the maker to do once, in public, what every blind user of the tool
otherwise has to do alone: find out whether the job can be done.

## Why the measure is the whole workflow

1. A task is a sequence of steps, and it fails if one step fails.
2. Examples: a form with correct fields and an unlabelled submit button cannot be sent. A document that can be
   written and not exported is not finished. A program that works well inside and cannot be started from the
   keyboard cannot be used.
3. Therefore checking parts always overstates accessibility. Only the end-to-end path shows whether a person can
   take part.
4. The path also has to include the edges of the tool: starting it, opening the thing to work on, getting the
   result out and into the next tool.
5. Much of the friction in a working day is at these joins, where no single maker takes responsibility.

## How far axKit meets each point

1. **Tasks named.** Every workflow of every app is listed as a task in the user's words, with its goals under it:
   [the workflows](../axKit/workflows.md). Above the workflows is a hierarchy of the goals a person has at a
   computer, each task marked as reached, stated, reached in part, or not yet: [the goals](goals.md).
2. **Written paths.** The steps and keys of each goal are written from the same scripts that test them, so the
   page cannot differ from the program: [the workflow pages](../axKit/workflows.md).
3. **The count.** Met in part. The actions of every goal are counted. The aim is no more than four. A check fails
   if the number of goals over four grows. axKit does not yet time its tasks or compare them with the same task
   done by sight.
4. **More than one way.** Met in part. Actions are named commands in the menus and in a searchable palette, and
   many have a key. The list of each window's commands is kept as data and checked. Bringing every action into
   it, and writing down every way to each goal, is work in progress:
   [every window's commands](../axKit/window-commands.md).
5. **One grammar.** A key is either the same in every window or kept in one table per window. A test fails when
   two keys collide: [the map of the keys](../axKit/key-map.md). Every app is built on one of a few kinds of
   window, so that a list or a form is the same everywhere: [the framework](../axKit/framework.md).
6. **Nothing silent.** Every action gets a short spoken answer. Everything that reaches the user is one of a
   closed list of kinds of event, and a kind sounds the same in every app: [the events](../axKit/events.md).
7. **Proof that is run again.** Each workflow is a script that drives the real window. The scripts are run on the
   developer's computer after a change to that window. A release is refused until every changed window has
   passed twice: once without a screen reader, and once with the NVDA screen reader running and what it said
   recorded: [the automated checks](../axKit/automation.md).
8. **The gaps.** The changes that still need a check by ear are kept as data in the project.
   [The plan](../axKit/plan.md) says what is not built. [The goals](goals.md) says what is not reached.

axKit does not meet all of these points. Points 3 and 4 are met in part, and most of the tasks of the hierarchy are
not reached. Each point that is met is held by something that can be run.

Next: [The goals: what a person does at a computer](goals.md), and [How axKit is built to this](approach.md).

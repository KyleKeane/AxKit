# Rationale: why axKit was built

The case for axKit, as a list of statements. Each section builds on the ones before it.

## 1. Where disability occurs

1. The World Health Organization's classification (ICF) separates three levels. An impairment is a difference in
   the body. An activity limitation is a difficulty doing an action. A participation restriction is a problem
   taking part in a life situation.
2. Example: a person cannot see (impairment), so cannot read a screen by sight (activity limitation), so cannot
   submit a form that only works by sight (participation restriction).
3. The third level depends on the environment as well as the person. The same person can complete a task with one
   tool and not with another.
4. Software is part of the environment. A program either allows a task to be completed or prevents it.

[More on this](disability.md).

## 2. The cost is time

1. Sight takes in a screen in parallel: layout, emphasis and changes are available at once.
2. A screen reader presents a screen as one stream of synthetic speech, one item at a time.
3. This is a property of the screen reader, not of hearing. Human hearing separates sounds that arrive together
   and locates them in space. Current screen readers do not use this. Spatial audio could present more at once;
   it is not part of the tools in common use.
4. With current tools, a screen reader user therefore reaches each item in sequence and holds the layout in
   memory.
5. Every extra step, every change that is not announced and every return to an earlier item adds time.
6. The cost is largest wherever the eye would have jumped: to a place on the screen, to the one value that stands
   out, or to a change that nothing spoke. Some tasks cannot be done without help.

[More on this](one-channel.md). [The goals](goals.md).

## 3. Small costs add up to exclusion

1. One slow task does not exclude a person. Many slow tasks each day do: the work is abandoned or passed to a
   sighted person.
2. Much of the added time serves no purpose: an extra confirmation, a list that must be read again from the top,
   a key that means something different in one window, a change that is not announced.
3. Removing these costs is therefore the main work of accessibility, not a refinement.

## 4. Inconsistency is a cost

1. A sighted user can operate an unfamiliar program by looking at it.
2. A screen reader user must learn each program: where things are, which keys do what, what is said and when.
3. That learning is repeated for every program that behaves differently.
4. Consistent keys, lists, forms, messages and sounds across programs remove the repeated learning.

## 5. Compliance is not usability

1. Accessibility is usually checked against technical criteria, such as whether an image has a description and
   a button has a name.
2. Most web pages fail these criteria.
3. Passing them is not sufficient. Published studies found that the criteria cover about half of the problems
   blind users meet, and that automated tools detect only part of what the criteria cover.
4. The criteria test whether each part can be reached. They do not test whether a task can be completed.

[More on this](compliance.md).

## 6. What "accessible" should mean

A tool is accessible for a task when all of the following are shown:

1. The task is named. It is a whole activity, not a feature.
2. The way to do it with a screen reader and a keyboard alone is written down from start to end.
3. The steps are counted and compared with the same task done by sight.
4. What cannot be done is stated.
5. The path is tested through a screen reader, and tested again at each release.

A tool that has not shown this is compatible with a screen reader. That is a narrower claim than accessible.

[More on this](measure.md).

## 7. What axKit does

1. axKit exists to overcome the barriers that restrict a person's participation in work and life.
2. It does this through paths that are stable, deterministic, learnable and repeatable. Each path is captured as a
   workflow. Further help is available when the user asks for it, at increasing levels.
3. One set of rules for every window. A key has the same meaning in every window. Lists, questions, forms and
   errors behave the same in every window.
4. Every action is answered in a few words. Nothing else is spoken unless the user asks. The reading position
   moves only when the user moves it.
5. Actions are named commands, reachable from the menus and from a searchable list of commands, and often by a
   key. This is not yet complete for every action.
6. Each workflow is written as data: its goals and their steps. Automated checks run the steps against the real
   window after a change. A pass with the screen reader runs before a release.
7. The aim is that no goal takes more than four actions. Goals that take more are counted, and the count may not
   grow.
8. Where axKit sits in front of another program, what the user hears and presses stays the same when that
   program changes.
9. Every app that stands alone works without a network. axKit's own code holds no neural network. AI reaches it
   only through optional access layers over programs the user installs, is labelled as AI, and acts only when the
   user chooses.

[More on this](approach.md).

## 8. axKit is measured the same way

1. axKit does not yet reach most of the tasks on the list.
2. The list is public. Each task is marked as reached, reached in part, or not yet.
3. Any tool can publish the same list for itself.

## 9. Security, privacy and reasons in the open

1. A tool that reads a person's screen, files and passwords is trusted with all of them. Its limits should be
   written where anyone can read them.
2. Each security and privacy rule of axKit is written with its reason and with the test or check that holds it.
3. Everything axKit reaches outside its own process is listed, written from the code.
4. An access layer passes work to a program the user installs. That program, and what the user lets it do, stays
   the user's. axKit's own tools for AI assistants are closed for every app until the user opens one.
5. How the data axKit keeps on the computer is protected is the next part to be decided. It will be written the
   same way.
6. axKit is one person's project, built in his own time with his own resources, with no funding and no affiliation
   with any university or employer. Any future support will be stated with its scope and purpose.

[How this is done](approach.md#security-privacy-and-reasons).

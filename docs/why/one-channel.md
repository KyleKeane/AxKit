# One voice at a time: why the same screen costs more through a screen reader

## How sight and a screen reader present a screen

1. A sighted person takes in a screen at once: the layout, what is bold, what is red, where the list ends, the
   dialog that just opened in the middle. This takes a fraction of a second and no effort.
2. A screen reader turns the screen into speech: one synthetic voice, from one place, saying one item after
   another.
3. The user presses a key and hears one item, then presses again and hears the next.
4. The user builds the picture of the screen piece by piece and keeps it in memory.

## The cause is the presentation, not hearing

- The cost is not caused by a lack of skill. Expert screen reader users listen to synthetic speech at rates far
  above those of ordinary speech.
- The cost is not caused by hearing. Hearing separates sounds that arrive together: a listener can follow one
  voice among several. Hearing also locates sounds in space. Some blind people navigate by the echoes of their
  own clicks (see [the sources](sources.md)).
- The cost is caused by the presentation. A screen reader turns a two-dimensional layout into one voice with no
  position and no depth. The screen readers in common use all work this way.
- Spatial audio could present more of a screen at once. It is not part of the tools in common use.
- The costs listed below are therefore the costs of current tools.

## Costs in ordinary tasks

Because the screen arrives as one line of speech, a screen reader user pays costs that a sighted user does not
notice:

- **Scanning.** Finding the three urgent messages among fifty takes a glance by sight. Through a screen reader,
  each message is heard in turn, and the important ones must be remembered while the rest are read.
- **Looking again.** A sighted user rechecks a value by moving the eyes. A screen reader user must move back to
  it.
- **Noticing change.** A dialog, an error in red or a spinner is seen at once. If the program does not announce
  it, the listener does not receive it, and the program appears to have stopped.
- **Knowing what is not there.** A sighted user can see that a page has no search box. A screen reader user who
  cannot find one does not know whether it is missing, hidden, or not found yet. Researchers call this the
  problem of not knowing what you do not know. It costs time on tasks that were never possible.
- **Pictures.** A chart, a screen shared in a meeting, a scanned page or a photo of a receipt has nothing to speak
  when there is no text behind it.

## Where the difference is large

1. Reading straight through a text costs a listener little more than it costs a reader.
2. The large differences occur wherever the eye would have jumped: to a place on the screen, to the one value that
   stands out, or to a change that nothing spoke.
3. The tasks a person does at a computer, and how far axKit reaches each, are set out as
   [the goals](goals.md).

## Consequences

1. A task that takes many times as long is not available in practice, because no one has that many times as many
   hours.
2. Such a task is skipped, passed to a sighted colleague, or left half done.
3. Over a working life, this decides who can do which jobs.
4. Each step has a cost. An extra keypress costs a sighted user almost nothing. An extra step through speech is
   one more announcement to wait for and one more item to hold in mind. Short paths are therefore necessary.
5. Memory is the limited resource. Whatever the user must remember because the program will not say it again is
   a cost. A program should answer when asked where the user is, what is selected and what just happened.
6. Three features of axKit come from this: the aim that no goal takes more than four actions, keys that read the
   current state on demand, and an answer of a few words to every action. See
   [How axKit is built to this](approach.md).

Next: [Compliant is not the same as usable](compliance.md).

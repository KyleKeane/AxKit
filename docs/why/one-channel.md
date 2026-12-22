# One voice at a time: why the same screen costs more through a screen reader

## How sight and a screen reader present a screen

1. A sighted person takes in a screen at once: the layout, what is bold, what is red, where the list ends, the
   dialog that just opened in the middle. This takes a fraction of a second and no effort.
2. A screen reader turns the screen into speech: one synthetic voice, from one place, saying one item after
   another.
3. The user presses a key and hears one item, then presses again and hears the next.
4. The user builds the picture of the screen piece by piece and keeps it in memory.

## The cause is the presentation, not hearing

- The cost is not caused by a lack of skill. Expert screen reader users listen at 450 to 550 words a minute,
  by the figure of the task list's author.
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

## Estimates of the difference

1. A blind screen reader user listed the computing tasks of academic work: mail, meetings, documents, grading,
   data, code and forms.
2. For twenty of them the list says how the task is done by sight, how it is done with a screen reader, and an
   estimate of the difference. Another fifty are listed more briefly. [The whole list is here](tasks.md).
3. The numbers are estimates, drawn from published studies, user surveys, research on seeing and hearing, and
   experience. They are not laboratory measurements. They are for expert users on both sides.
4. Examples:
   - Finding the urgent messages in an inbox of fifty: 40 to 100 times slower.
   - Noticing and closing a dialog that opened without a word: 60 to 200 times slower, when it can be done at all.
   - Finding a document in a deep shared site: 30 to 100 times slower.
   - Reviewing the tracked changes in an edited document: 40 to 80 times slower.
   - Following what is on a screen someone shares in a meeting: not possible without help.
5. The estimates follow one pattern. Reading straight through a text costs a listener little more than it costs a
   reader.
6. The large differences occur wherever the eye would have jumped: to a place on the screen, to the one value that
   stands out, or to a change that nothing spoke.

## Consequences

1. A task that takes sixty times as long is not available in practice, because no one has sixty times as many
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

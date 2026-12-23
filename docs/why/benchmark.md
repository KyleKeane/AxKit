# The benchmark: how far a tool gets, and what it costs

Written by `tools/benchmark.ps1` from [`docs/axKit/benchmark.json`](../axKit/benchmark.json), [the tasks](../axKit/computer-tasks.json), [the counts of each goal](../axKit/goal-counts.json) and [the record of the window checks](../axKit/workflow-record.json), never by hand. The same rows for a program: [`benchmark.json`](benchmark.json).

1. The course is a fixed list of tasks: [a list of the computing tasks of academic work, by a blind screen reader user](tasks.md).
2. A run is one tool doing one task with the keyboard and a screen reader alone.
3. The result of a run is a level, from 0 (no path) to 5 (done by a person and timed). Where the path is written, its cost is counted: keys pressed, announcements heard, words heard, and a time estimated from those three.
4. axKit is the first entrant. It is measured from its own window scripts, the [workflows](../axKit/workflows.md) that are run against its windows.
5. Most rows say no path yet: axKit reaches 2 of the 73 tasks and 5 in part.

The three numbers of the estimate are confirmed by the maintainer. The six levels are a first proposal, not yet confirmed by him.

## The rules of a run

1. The tool is used with the keyboard and a screen reader alone.
2. No sight, no second person, and no AI acting for the user, unless the tool itself is that and says so.
3. The starting state of a run is named before it starts: what is open and which files are in place.
4. A task is finished when its result is there, not when the last key is pressed.
5. Counted: each key or chord pressed is one key, each character typed is one key, each string the tool says is one announcement, and the words of those strings are counted.
6. A part of the task that could not be done ends the run at the level reached.
7. A level of 5 is given only by a person's run, with the time it took recorded beside the estimate.

## The estimate of time

The formula: seconds = keys x secondsPerKey + announcements x secondsToTakeIn + words x 60 / wordsPerMinute.

- secondsPerKey: 0.28 seconds for each key pressed. The keystroke-level model's time for one key press by an average typist (Card, Moran and Newell, 1980, doi:10.1145/358886.358895).
- secondsToTakeIn: 1.35 seconds for each announcement. The same model's time for the mental step before an action, added once for each announcement heard.
- wordsPerMinute: 450 words a minute. The lower end of the listening rate of an expert screen reader user, 450 to 550 words a minute, as the tasks' source gives it.

- The keys, the announcements and the words of each goal are counted from its window script by `tools/AxAutomate`, never by hand. A wait, a step that only prepares or checks, and the sample text a goal types before its first command count no key.
- The words are a lower bound. The record of the window checks keeps results, not speech, so the words counted are those axKit's own window is expected to say. A screen reader adds the kind of control, the position in a list, and the rest of a sentence a script expects only the start of.
- The cost counted here comes from how current screen readers present a screen: one synthetic voice, one item at a time. See [One voice at a time](one-channel.md).

## The score

- Level 0, No path: 66 tasks. The task cannot be done with the tool by keyboard and speech alone.
- Level 1, A part: 5 tasks. A named part of the task can be done.
- Level 2, The whole task: 0 tasks. The tool's own specification states the task end to end.
- Level 3, Written and counted: 0 tasks. The path is written as goals, step by step, and its keys and words are counted.
- Level 4, Tested: 2 tasks. Every goal on the path passed its window script in the last recorded pass.
- Level 5, Done by a person: 0 tasks. A blind user did the whole task with a screen reader, and the time taken is recorded beside the estimate.

Runs by a person: none yet.

## A. Digital communications

14 tasks, 0 with a path.

### T01: Scanning the inbox for urgent messages

- Level: 0, No path.
- Path: none yet.
- By sight: 5 to 15 seconds.
- What is missing: No app of axKit does this task or a part of it yet.

### T02: Following the threads of a Teams channel

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T03: Following a shared screen in a video meeting

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T04: Finding and answering a dialog that was not announced

- Level: 0, No path.
- Path: none yet.
- By sight: 2 to 5 seconds.
- What is missing: No app of axKit does this task or a part of it yet.

### A.1.1: Extracting the action items of an e-mail thread

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.1.2: Managing e-mail attachments

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.1.3: Setting up e-mail rules and filters

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.1.4: Searching old e-mail

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.2.1: Keeping up with many channels

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.2.2: Reacting to a message

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.2.3: Searching a channel's history

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.3.1: Joining a meeting that fails to connect

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.3.2: Running a meeting's breakout rooms

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### A.3.3: Recording a meeting

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## B. Document management

9 tasks, 3 with a path.

### T07: Finding a half-remembered document

- Level: 1, A part.
- Path, for the part: Open a folder in axFile (axFile); then Show only the entries whose names contain a word (axFile). The part: Narrowing one folder's list to the names that contain a word the user remembers.
- Keys pressed: 14.
- Heard: 1 announcement, 7 words at the least.
- Estimated time: about 6 seconds.
- By sight: 30 to 60 seconds. The estimate for the part is 0.10 to 0.21 times that.
- What is missing: axFile filters one folder's list to the names that contain any part of a name the user types; it does not search across folders or by what a document is about.

### B.2.1: Organising research materials into folders

- Level: 4, Tested.
- Path: Open a folder in axFile (axFile); then Move selected files into a new folder (axFile).
- Keys pressed: 28.
- Heard: 3 announcements, 9 words at the least.
- Estimated time: about 13 seconds.
- What is missing: A timed run by a person (level 5).

### B.2.2: Acting on many files at once

- Level: 4, Tested.
- Path: Open a folder in axFile (axFile); then Compress selected files into one zip file (axFile).
- Keys pressed: 30.
- Heard: 1 announcement, 3 words at the least.
- Estimated time: about 10 seconds.
- What is missing: A timed run by a person (level 5).

### T05: Finding a document many folders down a SharePoint site

- Level: 0, No path.
- Path: none yet.
- By sight: about 30 seconds.
- What is missing: No app of axKit does this task or a part of it yet.

### T06: Comparing two versions of a document by its tracked changes

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### B.1.1: Setting who a file is shared with

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### B.1.2: Knowing whether files are in sync

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### B.1.3: Restoring an earlier version

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### B.2.3: Knowing that a backup finished

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## C. Academic writing

10 tasks, 1 with a path.

### C.1.3: Making accessible tables

- Level: 1, A part.
- Path, for the part: Open a file in axDown (axDown); then Put in a table and type into its first cell (axDown); then Move to a table (axDown). The part: Putting a table with its header line into a Markdown file and moving to it to hear its rows and columns.
- Keys pressed: 14.
- Heard: 2 announcements, 9 words at the least.
- Estimated time: about 8 seconds.
- What is missing: axDown puts in a Markdown table with its header line, and says a table's rows and columns when the caret reaches it; it does not check a table in a Word document.

### T08: Reading two-column papers in PDF

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T09: Understanding scientific figures and charts

- Level: 0, No path.
- Path: none yet.
- By sight: 5 to 15 seconds.
- What is missing: No app of axKit does this task or a part of it yet.

### T10: Understanding the equations in a paper

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### C.1.1: Formatting a paper for a journal

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### C.1.2: Following the co-authors' changes

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### C.2.1: Removing duplicate references

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### C.2.2: Annotating a PDF in a reference manager

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### C.3.1: Understanding a LaTeX error

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### C.3.2: Checking an equation as it is typeset

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## D. Teaching and course management

10 tasks, 2 with a path.

### T12: Reviewing students' video submissions

- Level: 1, A part.
- Path, for the part: Play a file with its folder around it (axMedia); then Play, pause and resume (axMedia); then Move forward, back and to a time (axMedia). The part: Listening to a submission: playing it, pausing it and moving through it. The goals play sound files; no goal plays a video.
- Keys pressed: 5.
- Heard: 7 announcements, 13 words at the least.
- Estimated time: about 13 seconds.
- What is missing: axMedia plays a video and its sound from the keyboard; nothing describes what the video shows, and it makes no transcript.

### T14: Making accessible PowerPoint presentations

- Level: 1, A part.
- Path, for the part: Read a PowerPoint presentation slide by slide (axPreview). The part: Checking what each slide of a presentation says.
- Keys pressed: 3.
- Heard: 1 announcement, 5 words at the least.
- Estimated time: about 3 seconds.
- What is missing: axPreview reads a PowerPoint file's text, each slide under a heading of its own, so what a slide says can be checked; it says nothing of where things sit on a slide or what a picture shows, and it makes no slides.

### T11: Working in the Blackboard Grade Center

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T13: Reviewing Turnitin similarity reports

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### D.1.1: Building a course's modules

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### D.1.2: Setting up an assignment

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### D.1.3: Keeping watch over discussion forums

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### D.2.1: Writing exam questions

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### D.2.2: Working out the final grades

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### D.2.3: Giving feedback by voice

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## E. Scheduling and administration

8 tasks, 0 with a path.

### T18: Making an expense claim with pictures of receipts

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T19: Filling in long forms on an HR portal

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T20: Reading a calendar to find a time

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### E.1.1: Fitting meetings around travel

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### E.1.2: Setting up a recurring meeting

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### E.2.1: Requesting leave

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### E.2.2: Keeping track of a grant's budget

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### E.2.3: Submitting an ethics application

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## F. Research supervision

3 tasks, 0 with a path.

### F.1.1: Following students' progress

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### F.1.2: Reviewing a thesis chapter

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### F.1.3: Writing letters of reference

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## G. Data analysis

11 tasks, 1 with a path.

### G.3.3: Using version control

- Level: 1, A part.
- Path, for the part: Run a command and read its output by headings (axTerminal). The part: Running a command in a shell and reading its output by headings; the goal's command is not a Git command.
- Keys pressed: 3.
- Heard: 3 announcements, 7 words at the least.
- Estimated time: about 6 seconds.
- What is missing: axTerminal runs Git in a shell and gives its commands and output as a transcript read line by line; nothing explains a merge conflict.

### T15: Seeing patterns in spreadsheet data

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T16: Reading the plots of statistical software

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### T17: Debugging code in an IDE

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### G.1.1: Cleaning data

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### G.1.2: Making a pivot table

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### G.1.3: Reading conditional formatting

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### G.2.1: Specifying a statistical model

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### G.2.2: Interpreting statistical output

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### G.3.1: Finding one's way around code

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### G.3.2: Reviewing code changes

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## H. Jupyter notebooks

3 tasks, 0 with a path.

### H.1.1: Moving between a notebook's cells

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### H.1.2: Reading a notebook's plots

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### H.1.3: Using a notebook's interactive widgets

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## I. Web and information access

5 tasks, 0 with a path.

### I.1.1: Searching the literature

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### I.1.2: Exporting citations

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### I.2.1: Getting past a CAPTCHA

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### I.2.2: Finding the error in a form

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

### I.2.3: Knowing that a page is still loading

- Level: 0, No path.
- Path: none yet.
- What is missing: No app of axKit does this task or a part of it yet.

## What axKit does that the list does not ask for

For each app, how many of its workflows have no goal on any task's path.

- axAutomate: 7 of 7 workflows.
- axCalc: 5 of 5 workflows.
- axChatCloud: 55 of 55 workflows.
- axChatLocal: 17 of 17 workflows.
- axClip: 6 of 6 workflows.
- axDown: 23 of 26 workflows.
- axFile: 17 of 19 workflows.
- axHelp: 4 of 4 workflows.
- axJSON: 6 of 6 workflows.
- axKit Tools: 16 of 16 workflows.
- axMCP: 4 of 4 workflows.
- axMedia: 7 of 9 workflows.
- axPass: 6 of 6 workflows.
- axPreview: 6 of 7 workflows.
- axProcess: 7 of 7 workflows.
- axStart: 9 of 9 workflows.
- axTask: 33 of 33 workflows.
- axTemplate: 7 of 7 workflows.
- axTerminal: 15 of 16 workflows.

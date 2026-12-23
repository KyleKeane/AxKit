# The tasks: a working life as the measure

Written by `tools/computer-tasks.ps1` from [`docs/axKit/computer-tasks.json`](../axKit/computer-tasks.json), never by hand.

This is a list of the computing tasks of academic work, by a blind screen reader user, 2026: for each, how it is done by sight, what a screen reader user must do and where that breaks, and the kinds of help that would close the gap.

The times are that author's estimates of how many times longer a task takes by screen reader than by sight, drawn from controlled studies, surveys of screen reader users, the cognitive science of seeing and hearing, accessibility audits and the experience of blind professionals; they are not measurements of axKit. Only the tasks told in depth carry one, and they come first in each category.

Each task ends with how far axKit reaches it today: reaches, when an app does the whole task as its specification states; in part, when an app does a named part; or not yet. Most are not yet: the list measures axKit from outside, and what it does not reach is the work still to do.

The places in axKit are a first reading of 2026-12-21, not yet confirmed by the maintainer.

## The counts

- 73 tasks in 9 categories: 20 told in depth and 53 in short.
- axKit reaches 2, reaches 5 in part, and does not reach 66 yet.
- 22 tasks hold content that must stay on the user's own computer.

## The kinds of help

Each task names the kinds of help that would close its gap:

- Summary: A language model reads a long or tangled text (a thread, a document, a report, code, an error) and says what matters in it, or answers a question about it.
- Search by meaning: A search over the user's own documents and messages that finds them by what they are about, not only by their exact words.
- Description of an image: A model that reads images says in words what a picture, a chart, a scan or the screen shows, and answers questions about it.
- Watching the screen: A model keeps watching the screen and says when something appears that the screen reader does not announce: a dialog, an error, a state.
- Acting for the user: An agent presses the keys and works the controls of a program on the user's word, where the screen reader cannot reach them.
- Speech to text: Speech in a recording or a meeting written down as text.
- Natural language to code or query: Plain words turned into a query, a rule, a calculation or code that the computer runs on the user's data.
- Reflowing a document: A document's layout (columns, a scan, tracked changes) turned into text in reading order that a screen reader reads straight through.

## A. Digital communications

14 tasks, 4 told in depth. axKit reaches 0, reaches 0 in part, and does not reach 14 yet.

### T01: Scanning the inbox for urgent messages

- Told in depth.
- By sight: The list of messages is seen at once, with sender, subject, time and the marks for unread, flagged and colour, so the urgent ones among 50 are found in 5 to 15 seconds.
- With a screen reader: Each message is heard one after another, 3 to 5 seconds each, and the whole list must be gone through while remembering which ones matter, which overloads working memory.
- How much slower: 40 to 100 times. About 10 seconds by sight against 7 to 15 minutes for 50 messages, several times a day.
- What closes it: summary, search by meaning and acting for the user, on the user's own computer only, since its content is private.
- In axKit: not yet.

### T02: Following the threads of a Teams channel

- Told in depth.
- By sight: Indentation, the senders' pictures, the times and the reactions show the shape of a whole thread at a glance.
- With a screen reader: Replies must be expanded one by one, a reply's parent is often unclear, and the focus moves unexpectedly among many regions, so the place is lost.
- How much slower: 30 to 80 times. A discussion read in 2 minutes by sight can take 20 to 60 minutes.
- What closes it: summary and search by meaning.
- In axKit: not yet.

### T03: Following a shared screen in a video meeting

- Told in depth.
- By sight: Everyone sees the slides, spreadsheet or document a colleague shares, and can follow it and ask about a part of it as it is talked through.
- With a screen reader: A shared screen arrives as video, which a screen reader cannot read at all; materials sent in advance help, but not when a screen is shared on the spot.
- How much slower: impossible. Without sighted help or a description, when the share was not announced.
- What closes it: description of an image and watching the screen, on the user's own computer only, since its content is private.
- In axKit: not yet.

### T04: Finding and answering a dialog that was not announced

- Told in depth.
- By sight: A dialog such as a cookie notice, a session timeout or a confirmation is seen at once over the darkened page and answered in 2 to 5 seconds.
- With a screen reader: Many dialogs neither take the focus nor announce themselves, so keys seem to do nothing with no reason given, and the dialog and its buttons have to be hunted for.
- How much slower: 60 to 200 times. About 3 seconds by sight against 3 to 10 minutes, when it can be done at all.
- What closes it: watching the screen and acting for the user, on the user's own computer only, since its content is private.
- In axKit: not yet.

### A.1.1: Extracting the action items of an e-mail thread

- In short, under Email management.
- By sight: The thread is scrolled and the requests and deadlines in it are picked out by eye.
- With a screen reader: The whole thread is read in order, a request buried in quoted text is easily missed, and keeping track of the commitments across a long thread overloads working memory.
- What closes it: summary, on the user's own computer only, since its content is private.
- In axKit: not yet.

### A.1.2: Managing e-mail attachments

- In short, under Email management.
- By sight: An attached picture, infographic or scanned page is understood as soon as it is opened.
- With a screen reader: An attachment that is an image, a scan or a photograph cannot be read at all.
- What closes it: description of an image and reflowing a document, on the user's own computer only, since its content is private.
- In axKit: not yet.

### A.1.3: Setting up e-mail rules and filters

- In short, under Email management.
- By sight: Inbox rules are built in a dialog of conditions and actions chosen from drop-down menus, and checked by eye.
- With a screen reader: The cascading drop-down menus and the condition builder of the rules dialog are hard to work through.
- What closes it: natural language to code or query.
- In axKit: not yet.

### A.1.4: Searching old e-mail

- In short, under Email management.
- By sight: Search results are skimmed quickly by eye, which forgives search words that only roughly match.
- With a screen reader: Results are heard one after another, and finding an old message depends on remembering the exact words in it.
- What closes it: search by meaning, on the user's own computer only, since its content is private.
- In axKit: not yet.

### A.2.1: Keeping up with many channels

- In short, under Instant messaging.
- By sight: The unread marks and previews of dozens of Teams channels are seen together.
- With a screen reader: Each channel must be visited in turn to check for new messages, which is far too slow in a busy team.
- What closes it: summary.
- In axKit: not yet.

### A.2.2: Reacting to a message

- In short, under Instant messaging.
- By sight: A reaction is added with one click on a small button beside the message.
- With a screen reader: Reactions are announced, but the small buttons that add one are hard to find.
- What closes it: acting for the user.
- In axKit: not yet.

### A.2.3: Searching a channel's history

- In short, under Instant messaging.
- By sight: Past messages are found by scanning the search results in their context.
- With a screen reader: Results are heard one after another, and the right keywords have to be remembered.
- What closes it: search by meaning.
- In axKit: not yet.

### A.3.1: Joining a meeting that fails to connect

- In short, under Video conferencing.
- By sight: When a call fails to connect, the error and the state of the meeting window are seen.
- With a screen reader: An error shown only on the screen may never be spoken.
- What closes it: watching the screen, on the user's own computer only, since its content is private.
- In axKit: not yet.

### A.3.2: Running a meeting's breakout rooms

- In short, under Video conferencing.
- By sight: The host picks participants and rooms from lists on the screen and keeps an eye on several rooms at once.
- With a screen reader: The breakout room controls are very hard to work through with a screen reader.
- What closes it: acting for the user.
- In axKit: not yet.

### A.3.3: Recording a meeting

- In short, under Video conferencing.
- By sight: Recording is started and stopped with buttons on the screen, and an indicator shows that it runs.
- With a screen reader: Whether a recording runs is shown only by a visual indicator.
- What closes it: description of an image.
- In axKit: not yet.

## B. Document management

9 tasks, 3 told in depth. axKit reaches 2, reaches 1 in part, and does not reach 6 yet.

### T05: Finding a document many folders down a SharePoint site

- Told in depth.
- By sight: Folder icons, indentation, breadcrumbs, recent shortcuts and the memory of where a document sat lead to a known document in about 30 seconds.
- With a screen reader: The site's tree is gone through one element at a time, the right library has to be confirmed on a separate page, and remembering where something sat on the screen is no help.
- How much slower: 30 to 100 times. About 30 seconds by sight against 5 to 15 minutes.
- What closes it: search by meaning, acting for the user and summary.
- In axKit: not yet.

### T06: Comparing two versions of a document by its tracked changes

- Told in depth.
- By sight: Word shows deletions, insertions and comments in colour and in the margin, so every change is seen in its context at once and accepted or rejected.
- With a screen reader: Changes are announced one at a time and often out of context, a deleted word and an inserted one with no sign of where they stand; the report cites research in which only 62 percent of blind participants completed basic tracked changes tasks.
- How much slower: 40 to 80 times. 20 changes reviewed in 10 minutes by sight; a heavily edited document can take 6 to 12 hours.
- What closes it: summary and reflowing a document.
- In axKit: not yet.

### T07: Finding a half-remembered document

- Told in depth.
- By sight: Recent files are browsed and the document recognised by a part of its title, its icon or its folder, about 50 files in 30 to 60 seconds.
- With a screen reader: File names are heard one after another, and a half-remembered document is found only by hearing them all or by guessing search words that may not be in its name.
- How much slower: 50 to 200 times. About a minute by sight against 10 to 30 minutes, or not found at all.
- What closes it: search by meaning, on the user's own computer only, since its content is private.
- In axKit: in part, with axFile. axFile filters one folder's list to the names that contain any part of a name the user types; it does not search across folders or by what a document is about.

### B.1.1: Setting who a file is shared with

- In short, under SharePoint and OneDrive.
- By sight: Permission levels, kinds of link and expiry dates are set with the small buttons and drop-down menus of a sharing dialog.
- With a screen reader: The sharing dialog's many small controls are slow and hard to work through.
- What closes it: natural language to code or query.
- In axKit: not yet.

### B.1.2: Knowing whether files are in sync

- In short, under SharePoint and OneDrive.
- By sight: OneDrive marks each file's icon with a green tick, blue arrows or a red error.
- With a screen reader: The sync marks are icons only and are not read at all.
- What closes it: description of an image.
- In axKit: not yet.

### B.1.3: Restoring an earlier version

- In short, under SharePoint and OneDrive.
- By sight: A list of versions with their times and editors is shown, and visual comparison tools show what changed.
- With a screen reader: The list of versions can be read, slowly, but comparing two of them depends on a visual comparison.
- What closes it: summary.
- In axKit: not yet.

### B.2.1: Organising research materials into folders

- In short, under Local file management.
- By sight: Files are dragged into folders by project, year or kind while the folder structure stays in view.
- With a screen reader: File trees are gone through one entry at a time, and drag and drop is not available.
- What closes it: acting for the user.
- In axKit: reaches, with axFile. axFile makes folders, narrows a folder's list to the names that contain a word, marks several entries or all that are shown, and moves them by cut and paste or into a new folder, all from the keyboard, and each operation can be undone with Ctrl+Z.

### B.2.2: Acting on many files at once

- In short, under Local file management.
- By sight: Several files are selected with a drag or a Shift-click and acted on together.
- With a screen reader: Each file must be selected by a command of its own.
- What closes it: acting for the user.
- In axKit: reaches, with axFile. axFile marks entries with Space, a run of them with Shift and the arrows, or every entry its name filter shows, and copies, moves or deletes the marked entries in one operation.

### B.2.3: Knowing that a backup finished

- In short, under Local file management.
- By sight: An icon by the clock or a notification shows whether a backup finished.
- With a screen reader: Those icons and banners are visual and are not read.
- What closes it: watching the screen, on the user's own computer only, since its content is private.
- In axKit: not yet.

## C. Academic writing

10 tasks, 3 told in depth. axKit reaches 0, reaches 1 in part, and does not reach 9 yet.

### T08: Reading two-column papers in PDF

- Told in depth.
- By sight: The eye runs down each column in turn and takes in the figures, the headings and the page's structure as it goes.
- With a screen reader: Speech often goes straight across both columns, a line of each at a time; figures cut into the text, an equation turns into symbols with no sense, and a scanned paper gives no text to read. Research puts the share of academic PDFs that are mostly inaccessible at about 75 percent.
- How much slower: 30 to 100 times, or impossible. The times are for an accessible PDF; an inaccessible one is impossible until it is converted.
- What closes it: reflowing a document and description of an image.
- In axKit: not yet.

### T09: Understanding scientific figures and charts

- Told in depth.
- By sight: A glance at a chart shows which values are larger, where the trend goes and what stands apart; a complex figure takes 5 to 15 seconds to understand.
- With a screen reader: A figure without a text alternative is heard only as an image or a figure number, and the alternatives that exist rarely give the detail academic reading needs.
- How much slower: 100 to 500 times, or impossible. The times are with a detailed description, which takes 5 to 30 minutes; without one it is impossible.
- What closes it: description of an image.
- In axKit: not yet.

### T10: Understanding the equations in a paper

- Told in depth.
- By sight: Fractions, exponents, subscripts and the reach of an integral are seen in their places, so an equation's structure is grasped at once.
- With a screen reader: Equations in a PDF are often pictures with no text, and where there is text it is read as a flat run of symbols that loses the structure; the LaTeX source would help but is rarely there.
- How much slower: 100 to 1000 times. About 10 seconds by sight against 15 to 60 minutes of decoding, when it can be done at all.
- What closes it: description of an image.
- In axKit: not yet.

### C.1.1: Formatting a paper for a journal

- In short, under Manuscript preparation.
- By sight: Fonts, margins, heading styles and the form of the references are checked against the journal's rules by looking.
- With a screen reader: Visual formatting cannot easily be checked by ear.
- What closes it: summary, on the user's own computer only, since its content is private.
- In axKit: not yet.

### C.1.2: Following the co-authors' changes

- In short, under Manuscript preparation.
- By sight: Each author's tracked changes show in a colour of their own, and the comments thread beside the text.
- With a screen reader: The mix of several authors' changes and threaded comments is hard to follow.
- What closes it: summary, on the user's own computer only, since its content is private.
- In axKit: not yet.

### C.1.3: Making accessible tables

- In short, under Manuscript preparation.
- By sight: How a table looks is checked directly by eye.
- With a screen reader: Whether a table has its header markup can only be checked by moving through the table and hearing how it reads.
- What closes it: summary, on the user's own computer only, since its content is private.
- In axKit: in part, with axDown. axDown puts in a Markdown table with its header line, and says a table's rows and columns when the caret reaches it; it does not check a table in a Word document.

### C.2.1: Removing duplicate references

- In short, under Reference management.
- By sight: Near-duplicate entries in a large library are spotted by scanning it.
- With a screen reader: Comparing entries by ear to find duplicates that differ a little is extremely slow.
- What closes it: natural language to code or query.
- In axKit: not yet.

### C.2.2: Annotating a PDF in a reference manager

- In short, under Reference management.
- By sight: Passages are highlighted and notes placed beside them on the page.
- With a screen reader: Annotating a PDF with a screen reader is limited, and the notes are placed by their position on the page.
- What closes it: summary.
- In axKit: not yet.

### C.3.1: Understanding a LaTeX error

- In short, under LaTeX authoring.
- By sight: The eye jumps to the line an error names and looks at the code around it.
- With a screen reader: The error's place is reached by moving through the file in order, and the messages are cryptic.
- What closes it: summary.
- In axKit: not yet.

### C.3.2: Checking an equation as it is typeset

- In short, under LaTeX authoring.
- By sight: Whether an equation came out as meant is checked by looking at the compiled result.
- With a screen reader: The compiled equation is a picture that cannot be checked by ear.
- What closes it: description of an image.
- In axKit: not yet.

## D. Teaching and course management

10 tasks, 4 told in depth. axKit reaches 0, reaches 2 in part, and does not reach 8 yet.

### T11: Working in the Blackboard Grade Center

- Told in depth.
- By sight: The grade grid shows every student and every assignment at once; grades are typed into its cells, and missing work or the spread of grades stands out.
- With a screen reader: Its mode for screen readers is turned on again in every session, and each grade is found by moving cell by cell to the right row and column, 30 to 60 seconds a lookup against 2 seconds by sight.
- How much slower: 30 to 60 times. The times are for each grade; over a whole session of grading they add up to 50 to 100 times.
- What closes it: natural language to code or query and acting for the user, on the user's own computer only, since its content is private.
- In axKit: not yet.

### T12: Reviewing students' video submissions

- Told in depth.
- By sight: The instructor watches a presentation and judges both what is said and what is shown: slides, demonstrations, code on the screen, body language.
- With a screen reader: The sound is accessible but nothing shown is, so the visual side of the work can neither be judged fairly nor given feedback.
- How much slower: impossible. For what the video shows, without sighted help or a description.
- What closes it: description of an image and speech to text, on the user's own computer only, since its content is private.
- In axKit: in part, with axMedia. axMedia plays a video and its sound from the keyboard; nothing describes what the video shows, and it makes no transcript.

### T13: Reviewing Turnitin similarity reports

- Told in depth.
- By sight: Matched passages are highlighted in colour; the instructor scans for large matches, opens a source beside the text and judges whether each is plagiarism or a proper citation.
- With a screen reader: The colour highlighting cannot be perceived, the side-by-side comparison with a source cannot be used, and the text-only mode does not let comments be read or written.
- How much slower: 50 to 100 times. About 10 minutes by sight against hours of workarounds, when it can be done at all.
- What closes it: summary and description of an image, on the user's own computer only, since its content is private.
- In axKit: not yet.

### T14: Making accessible PowerPoint presentations

- Told in depth.
- By sight: Slides are made by typing, dragging pictures in and arranging things, with the result always in view.
- With a screen reader: There is little feedback about what a slide holds, how its objects relate or whether a move worked, so the layout cannot be checked and must be trusted, at a high cognitive load.
- How much slower: 50 to 100 times. About 2 hours by sight against 10 hours or more, with the result still uncertain.
- What closes it: description of an image and acting for the user.
- In axKit: in part, with axPreview. axPreview reads a PowerPoint file's text, each slide under a heading of its own, so what a slide says can be checked; it says nothing of where things sit on a slide or what a picture shows, and it makes no slides.

### D.1.1: Building a course's modules

- In short, under Learning management system.
- By sight: A course is built by dragging content into modules, its organisation seen as a layout.
- With a screen reader: The course is built by moving through the content manager one item at a time.
- What closes it: acting for the user.
- In axKit: not yet.

### D.1.2: Setting up an assignment

- In short, under Learning management system.
- By sight: Dates, times, allowed kinds of file and grading options are spread over several tabs that are switched between freely.
- With a screen reader: Each tab and each section is gone through in order.
- What closes it: natural language to code or query.
- In axKit: not yet.

### D.1.3: Keeping watch over discussion forums

- In short, under Learning management system.
- By sight: New posts and how much each student takes part are marked visually, and a problem post is found by scanning.
- With a screen reader: Posts are heard one after another.
- What closes it: summary.
- In axKit: not yet.

### D.2.1: Writing exam questions

- In short, under Assessment.
- By sight: A question bank is browsed by topic and difficulty and questions are picked by eye.
- With a screen reader: The lists of questions are gone through in order.
- What closes it: natural language to code or query.
- In axKit: not yet.

### D.2.2: Working out the final grades

- In short, under Assessment.
- By sight: A look over the spreadsheet checks the weighting, the scores left out and the penalties for lateness.
- With a screen reader: The calculations are checked cell by cell.
- What closes it: natural language to code or query, on the user's own computer only, since its content is private.
- In axKit: not yet.

### D.2.3: Giving feedback by voice

- In short, under Assessment.
- By sight: Spoken feedback for a student is recorded with a recorder on the screen.
- With a screen reader: How well the recording controls work with a screen reader varies.
- What closes it: speech to text, on the user's own computer only, since its content is private.
- In axKit: not yet.

## E. Scheduling and administration

8 tasks, 3 told in depth. axKit reaches 0, reaches 0 in part, and does not reach 8 yet.

### T18: Making an expense claim with pictures of receipts

- Told in depth.
- By sight: Receipts are photographed and uploaded, amounts and categories typed in, and a glance confirms each picture is legible.
- With a screen reader: Whether a photograph is sharp, readable or even of the right receipt cannot be checked, and expense forms often have drop-down menus and date pickers that work badly with a screen reader.
- How much slower: 40 to 100 times. About 10 minutes by sight against 30 to 60 minutes, with the receipts' quality still unknown.
- What closes it: description of an image and acting for the user.
- In axKit: not yet.

### T19: Filling in long forms on an HR portal

- Told in depth.
- By sight: Labels are read, fields filled in and the pages followed by their progress marks, with required fields shown by an asterisk.
- With a screen reader: Date pickers may not work from the keyboard, the required marks and the progress may be visual only, sections appear unannounced, and the confirmation after sending may never be spoken.
- How much slower: 30 to 80 times, or impossible. The times are for an accessible form, 15 minutes by sight against 1 to 3 hours; it is impossible when a required field is not accessible.
- What closes it: acting for the user and description of an image.
- In axKit: not yet.

### T20: Reading a calendar to find a time

- Told in depth.
- By sight: The week is a grid of coloured blocks, so free and busy times and a double booking are seen at a glance.
- With a screen reader: Events are heard one after another, a free afternoon is found only by hearing every event of the day and noting the gaps, and there is no view of the whole week.
- How much slower: 30 to 60 times. About 30 seconds by sight against 5 to 15 minutes.
- What closes it: natural language to code or query and summary.
- In axKit: not yet.

### E.1.1: Fitting meetings around travel

- In short, under Calendar management.
- By sight: The gaps in the calendar around a trip are seen at once.
- With a screen reader: Each time slot has to be asked about in turn.
- What closes it: natural language to code or query.
- In axKit: not yet.

### E.1.2: Setting up a recurring meeting

- In short, under Calendar management.
- By sight: A pattern such as every other Monday except holidays is set in a visual dialog.
- With a screen reader: Going through the recurrence options is tedious.
- What closes it: natural language to code or query.
- In axKit: not yet.

### E.2.1: Requesting leave

- In short, under Administrative systems.
- By sight: Dates are picked from a calendar control, and the request's approval is followed by its status on the screen.
- With a screen reader: Calendar pickers are hard to use, and the approval status is visual.
- What closes it: acting for the user.
- In axKit: not yet.

### E.2.2: Keeping track of a grant's budget

- In short, under Administrative systems.
- By sight: A budget is a dashboard of spending charts that shows the balance and the categories at a glance.
- With a screen reader: Balances and categories shown as charts are not read.
- What closes it: description of an image and natural language to code or query.
- In axKit: not yet.

### E.2.3: Submitting an ethics application

- In short, under Administrative systems.
- By sight: A long form of several pages, with sections that depend on the kind of research, is filled in by following it on the screen.
- With a screen reader: The form's length and its conditional sections are hard to manage.
- What closes it: acting for the user, on the user's own computer only, since its content is private.
- In axKit: not yet.

## F. Research supervision

3 tasks, 0 told in depth. axKit reaches 0, reaches 0 in part, and does not reach 3 yet.

### F.1.1: Following students' progress

- In short, under PhD student management.
- By sight: Each student's progress against milestones, and the pattern across students, is seen in a dashboard or a spreadsheet.
- With a screen reader: Each student's record is reviewed in turn.
- What closes it: summary.
- In axKit: not yet.

### F.1.2: Reviewing a thesis chapter

- In short, under PhD student management.
- By sight: Tracked changes, PDF pages, figures and equations are all read by eye.
- With a screen reader: Every barrier of a document comes at once: tracked changes, reading a PDF, figures and equations.
- What closes it: summary, reflowing a document and description of an image, on the user's own computer only, since its content is private.
- In axKit: not yet.

### F.1.3: Writing letters of reference

- In short, under PhD student management.
- By sight: A letter is drafted from what a student achieved and sent through a reference portal.
- With a screen reader: Reference portals often have accessibility faults.
- What closes it: acting for the user, on the user's own computer only, since its content is private.
- In axKit: not yet.

## G. Data analysis

11 tasks, 3 told in depth. axKit reaches 0, reaches 1 in part, and does not reach 10 yet.

### T15: Seeing patterns in spreadsheet data

- Told in depth.
- By sight: Outliers, trends and empty cells stand out when a column is scanned, and conditional formatting marks patterns in colour.
- With a screen reader: Data is heard cell by cell, a trend is noticed only by holding dozens of values in mind, outliers are found only by systematic comparison, and conditional formatting is not perceived at all.
- How much slower: 100 to 300 times. About 30 seconds by sight against 30 to 90 minutes for the same confidence.
- What closes it: natural language to code or query and description of an image.
- In axKit: not yet.

### T16: Reading the plots of statistical software

- Told in depth.
- By sight: Distributions, correlations, the patterns of residuals and how well a model fits are seen at once in the plots.
- With a screen reader: The plots are images with no alternative, so regression lines, scatter patterns, the shapes of histograms and confidence intervals are lost, and results are read from the numbers alone.
- How much slower: 100 to 500 times, or impossible. The times are for the numbers, when they are accessible; what only the picture shows is impossible.
- What closes it: description of an image.
- In axKit: not yet.

### T17: Debugging code in an IDE

- Told in depth.
- By sight: Breakpoints are set, the code is stepped through and variables are watched as they change in the debugger, with indentation, colouring and red error marks helping.
- With a screen reader: Debugger panels stay hard to use even in the more accessible editors, variables can only be asked about one at a time, and the code's structure is heard as announced indentation.
- How much slower: 20 to 60 times. A 15 minute session by sight against 2 to 4 hours.
- What closes it: summary, natural language to code or query and acting for the user.
- In axKit: not yet.

### G.1.1: Cleaning data

- In short, under Spreadsheet work.
- By sight: Typos, missing values and inconsistent formats are found by scanning the columns.
- With a screen reader: Cells are gone through one by one.
- What closes it: natural language to code or query.
- In axKit: not yet.

### G.1.2: Making a pivot table

- In short, under Spreadsheet work.
- By sight: A pivot table is built by dragging fields into rows, columns and values, and the result is seen whole.
- With a screen reader: Building and reading a pivot table with a screen reader is hard.
- What closes it: natural language to code or query.
- In axKit: not yet.

### G.1.3: Reading conditional formatting

- In short, under Spreadsheet work.
- By sight: Colour marks the values that meet a condition.
- With a screen reader: The colour is not perceived at all.
- What closes it: description of an image.
- In axKit: not yet.

### G.2.1: Specifying a statistical model

- In short, under Statistical software.
- By sight: A model is specified in dialog boxes or in code.
- With a screen reader: The dialogs vary in how well they can be used; writing the model as code works better.
- What closes it: natural language to code or query.
- In axKit: not yet.

### G.2.2: Interpreting statistical output

- In short, under Statistical software.
- By sight: The tables and plots of the results are read by eye.
- With a screen reader: The tables can be read with effort; the plots need a description.
- What closes it: description of an image and summary.
- In axKit: not yet.

### G.3.1: Finding one's way around code

- In short, under Programming.
- By sight: Indentation, colouring and folded regions show the code's structure at a glance.
- With a screen reader: Indentation is announced level by level, but the overall structure is not.
- What closes it: summary.
- In axKit: not yet.

### G.3.2: Reviewing code changes

- In short, under Programming.
- By sight: Added lines in green and removed lines in red are compared side by side.
- With a screen reader: The changes are heard one after another.
- What closes it: summary.
- In axKit: not yet.

### G.3.3: Using version control

- In short, under Programming.
- By sight: Graphical Git tools draw the branches, the history and a merge conflict.
- With a screen reader: The visual tools are hard to use; Git on the command line works reasonably well.
- What closes it: summary.
- In axKit: in part, with axTerminal. axTerminal runs Git in a shell and gives its commands and output as a transcript read line by line; nothing explains a merge conflict.

## H. Jupyter notebooks

3 tasks, 0 told in depth. axKit reaches 0, reaches 0 in part, and does not reach 3 yet.

### H.1.1: Moving between a notebook's cells

- In short, under Jupyter notebooks.
- By sight: The alternating cells of code and text are seen by scrolling.
- With a screen reader: Newer versions make the move from one cell to the next easier, but it is still hard work.
- What closes it: summary.
- In axKit: not yet.

### H.1.2: Reading a notebook's plots

- In short, under Jupyter notebooks.
- By sight: Plots appear inside the notebook and are read at a glance.
- With a screen reader: The plots are images and are not read at all.
- What closes it: description of an image.
- In axKit: not yet.

### H.1.3: Using a notebook's interactive widgets

- In short, under Jupyter notebooks.
- By sight: Sliders and drop-down menus are moved to explore the data.
- With a screen reader: How well the widgets work with a screen reader varies.
- What closes it: acting for the user.
- In axKit: not yet.

## I. Web and information access

5 tasks, 0 told in depth. axKit reaches 0, reaches 0 in part, and does not reach 5 yet.

### I.1.1: Searching the literature

- In short, under Research databases.
- By sight: Filters are adjusted while the results are scanned.
- With a screen reader: Searching the databases' complex forms is possible but slow.
- What closes it: search by meaning.
- In axKit: not yet.

### I.1.2: Exporting citations

- In short, under Research databases.
- By sight: An export button is found and a format picked from a menu.
- With a screen reader: The export controls differ in every database, and some cannot be reached.
- What closes it: acting for the user.
- In axKit: not yet.

### I.2.1: Getting past a CAPTCHA

- In short, under Web navigation.
- By sight: A picture puzzle is solved by looking.
- With a screen reader: A visual CAPTCHA cannot be done at all and the audio ones are often poor: one of the most severe barriers there is.
- What closes it: description of an image and acting for the user.
- In axKit: not yet.

### I.2.2: Finding the error in a form

- In short, under Web navigation.
- By sight: Red text beside the wrong field shows at once what is wrong.
- With a screen reader: Error text that appears on the page may not be announced.
- What closes it: watching the screen, on the user's own computer only, since its content is private.
- In axKit: not yet.

### I.2.3: Knowing that a page is still loading

- In short, under Web navigation.
- By sight: A spinner or a progress bar shows that something is in progress.
- With a screen reader: Nothing is heard while a page loads.
- What closes it: watching the screen, on the user's own computer only, since its content is private.
- In axKit: not yet.

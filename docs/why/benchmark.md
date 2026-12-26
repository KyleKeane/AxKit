# The benchmark: how far a tool gets, and what it costs

Written by `tools/benchmark.ps1` from [`docs/axKit/benchmark.json`](../axKit/benchmark.json), [the hierarchy of goals](../axKit/taxonomy.json), [the counts of each goal](../axKit/goal-counts.json) and [the record of the window checks](../axKit/workflow-record.json), never by hand. The same rows for a program: [`benchmark.json`](benchmark.json).

1. The course is a fixed list of tasks: the tasks of [the goals a person has at a computer](goals.md), in axKit's own words.
2. A run is one tool doing one task with the keyboard and a screen reader alone.
3. The result of a run is a level, from 0 (no path) to 5 (done by a person and timed). Where the path is written, its cost is counted: keys pressed, announcements heard, words heard, and a time estimated from those three.
4. axKit is the first entrant. It is measured from its own window scripts, the [workflows](../axKit/workflows.md) that are run against its windows.
5. axKit reaches 108 of the 300 tasks and 12 in part; 7 have a path written as goals.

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
- wordsPerMinute: 450 words a minute. A listening rate of an expert screen reader user, confirmed by the maintainer.

- The keys, the announcements and the words of each goal are counted from its window script by `tools/AxAutomate`, never by hand. A wait, a step that only prepares or checks, and the sample text a goal types before its first command count no key.
- The words are a lower bound. The record of the window checks keeps results, not speech, so the words counted are those axKit's own window is expected to say. A screen reader adds the kind of control, the position in a list, and the rest of a sentence a script expects only the start of.
- The cost counted here comes from how current screen readers present a screen: one synthetic voice, one item at a time. See [One voice at a time](one-channel.md).

## The score

- Level 0, No path: 180 tasks. The task cannot be done with the tool by keyboard and speech alone.
- Level 1, A part: 12 tasks. A named part of the task can be done.
- Level 2, The whole task: 106 tasks. The tool's own specification states the task end to end.
- Level 3, Written and counted: 1 task. The path is written as goals, step by step, and its keys and words are counted.
- Level 4, Tested: 1 task. Every goal on the path passed its window script in the last recorded pass.
- Level 5, Done by a person: 0 tasks. A blind user did the whole task with a screen reader, and the time taken is recorded beside the estimate.

Runs by a person: none yet.

## Keep, find and organise files

33 tasks: 18 reached in whole or in part, 3 with a path.

### files.find.half-remembered: Find a file I remember only in part

- Level: 1, A part.
- Path, for the part: Open a folder in axFile (axFile); then Show only the entries whose names contain a word (axFile). The part: Narrowing one folder's list to the names that contain a word the user remembers.
- Keys pressed: 14.
- Heard: 1 announcement, 7 words at the least.
- Estimated time: about 6 seconds.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Find a file by its name or a part of it'.

### files.organise.folders: Make, move, rename, compress and delete files and folders

- Level: 4, Tested.
- Path: Open a folder in axFile (axFile); then Move selected files into a new folder (axFile).
- Keys pressed: 28.
- Heard: 3 announcements, 9 words at the least.
- Estimated time: about 13 seconds.
- What is missing: A timed run by a person (level 5).

### files.organise.many: Select several files and act on them at once

- Level: 3, Written and counted.
- Path: Open a folder in axFile (axFile); then Compress selected files into one zip file (axFile).
- Keys pressed: 30.
- Heard: 1 announcement, 3 words at the least.
- Estimated time: about 10 seconds.
- What is missing: A pass of every goal on the path in its last recorded run (level 4), and a timed run by a person (level 5).

### files.recover.bin: Undo the last delete, which brings the files back from the Recycle Bin to their folder

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.drives.copy: Copy files onto a USB stick

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.drives.eject: Eject a USB stick safely before pulling it out

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.drives.network: Open a shared folder of the network

- Level: 1, A part.
- Path: not written as goals yet.
- What is missing: The rest of the task: axFile's SPEC.md AF-3.11 states a part of it.

### files.browse.move: Open a folder and move through what it holds

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.browse.path: Go straight to a folder or a file by its path

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.browse.details: Hear the details of a folder or a file

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.browse.start: Start where I left off, in the list or the address field

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.browse.watch: Hear a folder change while I am in it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.find.by-name: Find a file by its name or a part of it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.organise.undo: Go back over what I did to files, and undo it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.bookmarks.keep: Bookmark folders and files and go to them

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.bookmarks.recent: Open a folder I used lately

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.open-with.hand-over: Read or play a file from the list of files

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### files.open-with.show: Show the file I work on among the files of its folder

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 15 tasks.

- files.search.name: Search every folder of a drive for a file by its name
- files.search.text: Search the files of a folder and its folders for a word inside them
- files.search.recent: List the files I changed in the last days
- files.recover.older: Restore a file deleted long ago from the Recycle Bin
- files.recover.empty: Empty the Recycle Bin
- files.drives.plug: Hear that a USB stick was plugged in, and open it
- files.archives.other: Unpack a 7z, rar or tar archive
- files.archives.password: Open an archive locked with a password
- files.find.by-content: Find a file by what it is about
- files.cloud.find: Find a document on a shared site of many folders
- files.cloud.share: Choose who may open a file
- files.cloud.sync: Know whether my files are in sync
- files.cloud.versions: Bring back an earlier version of a file
- files.backup.done: Know that a backup finished
- files.backup.restore: Bring a file back from a backup

## Read and write documents

40 tasks: 23 reached in whole or in part, 1 with a path.

### documents.format.tables: Make a table a reader can follow

- Level: 1, A part.
- Path, for the part: Open a file in axDown (axDown); then Put in a table and type into its first cell (axDown); then Move to a table (axDown). The part: Putting a table with its header line into a Markdown file and moving to it to hear its rows and columns.
- Keys pressed: 14.
- Heard: 2 announcements, 9 words at the least.
- Estimated time: about 8 seconds.
- What is missing: The rest of the task: a window script walks a part of it.

### documents.open.open: Open a text file, or start a new one

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.open.save: Save my changes, and keep them safe from another program's

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.read.text: Read a text by line, word, paragraph and page

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.read.structure: Move by headings, lists, links and tables

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.read.preview: Look at a file without changing it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.find.text: Find a word, and go to a line by its number

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.write.type: Type, undo and redo, and hear the new lines

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.write.lines: Add lines, and read the long ones

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.write.move: Move lines, sections and list items

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.write.copy: Select, copy and cut text, and hear what was taken

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.format.markdown: Make headings, bold and italic words, and lists

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.formats.office: Read a Word or an OpenDocument text

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.formats.zip: See what a zip file holds

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.formats.picture: Read the text in a picture

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.formats.other: Read what any other file holds

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.data.open: Open a data file

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.data.move: Move through a data file by its structure

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.data.format: Lay out and repair a data file

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.data.choose: Write a configuration by choosing its values

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.templates.put: Put a template in where I write

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.templates.find: Find a template and use it in any program

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### documents.templates.make: Make, rename and put away templates

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 17 tasks.

- documents.proof.spelling: Check the spelling of a document word by word
- documents.proof.grammar: Check the grammar and the style of a text
- documents.proof.count: Count the words and characters of a document
- documents.proof.replace: Replace a word everywhere it stands in a document
- documents.word.edit: Change a Word document and save it as Word again
- documents.word.comments: Read the comments of a document and answer them
- documents.word.footnotes: Add a footnote and read the footnotes
- documents.word.styles: Give a Word document headings by its styles
- documents.pdf-forms.fill: Fill in the fields of a PDF form and save it
- documents.pdf-forms.sign: Sign a PDF
- documents.format.journal: Lay out a paper as a journal asks
- documents.format.print: Print a document
- documents.format.pdf: Save a document as a PDF
- documents.formats.pdf: Read a paper laid out in two columns
- documents.formats.scan: Read a printed letter by scanning it
- documents.compare.tracked: Compare two versions by their tracked changes
- documents.compare.coauthors: Follow what each co-author changed

## Talk with people: mail, messages and meetings

27 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 27 tasks.

- communication.invites.answer: Accept or decline an invitation to a meeting
- communication.invites.send: Invite people to a meeting
- communication.junk.mark: Mark a message as junk
- communication.junk.check: Look through the junk folder for a message I need
- communication.junk.unsubscribe: Stop the mail of a list I no longer want
- communication.calls.voice: Make and answer a voice call on the computer
- communication.calls.texts: Send and read text messages of my phone
- communication.social.read: Read the posts of the people I follow
- communication.social.post: Write a post and answer one
- communication.mail.urgent: Pick out the urgent messages of a full inbox
- communication.mail.actions: Gather what a long thread asks of me
- communication.mail.search: Find an old message
- communication.write.send: Write and send a message
- communication.write.reply: Answer a message
- communication.write.attachments: Open and save what a message brings
- communication.write.rules: Sort incoming mail by rules
- communication.write.contacts: Keep my contacts
- communication.chat.threads: Follow a conversation with its replies
- communication.chat.channels: Keep up with many channels
- communication.chat.react: React to a message
- communication.chat.search: Find what a channel decided before
- communication.chat.send: Write in a channel
- communication.meet.join: Join a meeting, and hear why it did not connect
- communication.meet.shared-screen: Follow what a speaker shows on the screen
- communication.meet.breakouts: Run small groups in a meeting
- communication.meet.record: Record a meeting, and know it is recording
- communication.meet.speak: Turn my microphone on and off, and ask to speak

## Use the web and find information

18 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 18 tasks.

- web.browser.tabs: Open, move between and close tabs
- web.browser.sign-in: Sign in to a site, and stay signed in
- web.browser.cookies: Get past a banner that asks about cookies
- web.browser.history: Find a page I visited before
- web.everyday.maps: Find a place and the way there on a map
- web.everyday.video: Find and play a video on a video site
- web.everyday.travel: Book a train, a flight or a hotel
- web.everyday.news: Read the news
- web.pages.open: Open a web page and read it
- web.pages.move: Move through a page by its headings, links and regions
- web.pages.search: Search the web
- web.pages.download: Download a file
- web.pages.bookmark: Keep pages to come back to
- web.forms.captcha: Prove I am a person to a site
- web.forms.errors: Find which field of a form is wrong
- web.forms.loading: Know whether a page is still loading
- web.services.shop: Buy something
- web.services.bank: Pay a bill, or see an account

## Plan my time and my work

20 tasks: 9 reached in whole or in part, 0 with a path.

### time.lists.move: Move through my lists and the fields of their items

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.lists.organise: Make lists, group them and give them their fields

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.lists.items: Add items and change them

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.lists.many: Act on several items at once

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.lists.find: Find, narrow and sort items

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.capture.anywhere: Add a task from any program

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.review.due: Go through the items whose date has come

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.review.timeline: See what must be done before a date

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### time.projects.folders: Gather the lists of my project folders, and search them all

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 11 tasks.

- time.notes.write: Write a note and find it again later
- time.notes.sort: Sort my notes into topics
- time.zones.convert: Tell what time it is in another city
- time.zones.meeting: Find an hour that suits people in several time zones
- time.calendar.free: Find a free time in my calendar
- time.calendar.travel: Fit meetings around a journey
- time.calendar.recurring: Set up a meeting that comes back
- time.calendar.add: Add an event to my calendar
- time.calendar.remind: Be reminded before an event
- time.clock.timer: Set a timer or an alarm
- time.clock.now: Hear the time and the date

## Work with numbers and data

13 tasks: 4 reached in whole or in part, 0 with a path.

### numbers.calculate.expression: Calculate an expression, and go on from its answer

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### numbers.calculate.variables: Use variables, angles and earlier answers

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### numbers.calculate.history: Go back through my calculations, and hear an answer in other bases

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### numbers.query.list: Find the records of a list by their fields, and count them

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 9 tasks.

- numbers.calculate.convert: Convert units and currencies
- numbers.sheets.patterns: See the patterns in a table of figures
- numbers.sheets.clean: Clean up the data of a table
- numbers.sheets.pivot: Summarise a table by its groups
- numbers.sheets.formatting: Know what the colours of a table mean
- numbers.sheets.enter: Enter and read figures in a spreadsheet
- numbers.stats.plots: Understand a statistical plot
- numbers.stats.model: Set up a statistical model
- numbers.stats.output: Read what a statistics program printed

## Listen to and watch media

15 tasks: 2 reached in whole or in part, 0 with a path.

### media.play.queue: Build a play queue and put it in order

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### media.play.control: Play, pause, seek and change the speed

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 13 tasks.

- media.photos.import: Bring the photos of my phone onto the computer
- media.photos.sort: Sort photos into albums by date and place
- media.photos.share: Send a photo to someone
- media.music.browse: Find a song by its artist or album
- media.music.playlist: Make a playlist and play it
- media.sound.volume: Turn the volume up, down or off
- media.sound.device: Choose the headphones or speakers the sound comes from
- media.sound.microphone: Choose the microphone and test it
- media.listen.radio: Listen to the radio or a podcast
- media.see.photo: Hear what a photo shows
- media.see.video: Follow what a video shows
- media.record.voice: Record my voice
- media.record.transcribe: Turn a recording into text

## Program, and run commands

17 tasks: 10 reached in whole or in part, 1 with a path.

### programming.code.version: Keep versions of code

- Level: 1, A part.
- Path, for the part: Run a command and read its output by headings (axTerminal). The part: Running a command in a shell and reading its output by headings; the goal's command is not a Git command.
- Keys pressed: 3.
- Heard: 3 announcements, 7 words at the least.
- Estimated time: about 6 seconds.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Run a command and read its output'.

### programming.build.run: Build a project and hear its first error

- Level: 1, A part.
- Path: not written as goals yet.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Run a command and read its output'.

### programming.build.test: Run the tests and hear which failed

- Level: 1, A part.
- Path: not written as goals yet.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Run a command and read its output'.

### programming.build.packages: Add a package to a project, or update one

- Level: 1, A part.
- Path: not written as goals yet.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Run a command and read its output'.

### programming.inspect.search: Search the code of a project for a name

- Level: 1, A part.
- Path: not written as goals yet.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Run a command and read its output'.

### programming.inspect.logs: Read a long log and find its errors

- Level: 1, A part.
- Path: not written as goals yet.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Read, find and bookmark in the output'.

### programming.shell.run: Run a command and read its output

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### programming.shell.read: Read, find and bookmark in the output

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### programming.shell.shells: Choose my shell and my folder

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### programming.shell.fullscreen: Use a program that takes the whole screen

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 7 tasks.

- programming.code.navigate: Find my way around a program's code
- programming.code.review: Review a change to code
- programming.code.debug: Find why a program goes wrong
- programming.code.edit: Edit code in an editor that knows its language
- programming.notebooks.cells: Move from cell to cell
- programming.notebooks.plots: Understand the plots a notebook draws
- programming.notebooks.widgets: Use a notebook's controls

## Work with an AI assistant

17 tasks: 17 reached in whole or in part, 0 with a path.

### assistants.converse.turn: Send a message and hear the reply

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.converse.read: Read the conversation, and what the tools printed

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.converse.questions: Answer what the agent asks me

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.converse.session: Start, stop, clear and take up a conversation again

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.permissions.ask: Allow or refuse each thing the agent asks to do

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.permissions.wide: Give a wider permission for a while, and take it back

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.local.connect: Connect to a model, and choose it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.local.converse: Ask the model, and hear its reply

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.local.options: Choose how the replies are heard

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.help.window: Ask about the window I am in

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.help.anywhere: Ask from anywhere, with a picture of the screen

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.tools.door: Choose what an assistant may read and do

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.tools.read: Let an assistant read a window, a form or my tasks

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.tools.approve: Approve or refuse an assistant before it acts

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.servers.use: Start a server and call its tools

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.servers.own: Add and remove servers of my own

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### assistants.servers.find: Find, narrow and sort the servers

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

## Run my computer

24 tasks: 11 reached in whole or in part, 0 with a path.

### system.space.see: Hear how much room the disk has left

- Level: 1, A part.
- Path: not written as goals yet.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Hear the details of a folder or a file'.

### system.capture.screenshot: Take a screenshot and save it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.start.find: Find a program by a word of its name, and start it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.windows.open-app: Open an app of axKit from any of its windows

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.windows.recent: Open a file or a window I had lately

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.windows.close: Close a window

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.processes.end: Find a process and end it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.processes.services: Read the services of the computer

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.startup.choose: Turn a startup program off, on again, or remove it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.clipboard.history: Go back through what I copied, and paste it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### system.updates.check: Check for updates, and hear which version I have

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 13 tasks.

- system.connect.wifi: Join a Wi-Fi network
- system.connect.bluetooth: Pair a Bluetooth device
- system.connect.printer: Add a printer, and hear why a print did not come out
- system.power.battery: Hear how much battery is left
- system.power.sleep: Put the computer to sleep, restart it or shut it down
- system.programs.install: Install a program
- system.programs.uninstall: Uninstall a program
- system.space.free: Find what takes the most room, and clear it
- system.alerts.notifications: Read the notifications I missed, and clear them
- system.alerts.quiet: Silence notifications for a while
- system.capture.send: Send a screenshot to someone who helps me
- system.settings.display: Change what the screen shows
- system.notice.dialog: Find and answer a dialog that appeared unannounced

## Keep passwords and private things safe

9 tasks: 6 reached in whole or in part, 0 with a path.

### privacy.passwords.unlock: Open my password database, and choose when it locks

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### privacy.passwords.read: Find an entry and read its fields

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### privacy.passwords.change: Add, change and delete entries

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### privacy.passwords.backup: Make a backup of my passwords

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### privacy.door.sensitive: Open a private window to an assistant only while I need it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### privacy.sign.approve: Approve or decline an entry with my passphrase

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 3 tasks.

- privacy.accounts.codes: Type the code of my second factor when a site asks
- privacy.accounts.phishing: Tell a false message that wants my password from a real one
- privacy.accounts.recover: Get back into an account I am locked out of

## Teach and assess

11 tasks: 3 reached in whole or in part, 2 with a path.

### teaching.assess.videos: Review the videos students hand in

- Level: 1, A part.
- Path, for the part: Play a file with its folder around it (axMedia); then Play, pause and resume (axMedia); then Move forward, back and to a time (axMedia). The part: Listening to a submission: playing it, pausing it and moving through it. The goals play sound files; no goal plays a video.
- Keys pressed: 5.
- Heard: 7 announcements, 13 words at the least.
- Estimated time: about 13 seconds.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Play, pause, seek and change the speed'.

### teaching.slides.make: Make a presentation every student can follow

- Level: 1, A part.
- Path, for the part: Read a PowerPoint presentation slide by slide (axPreview). The part: Checking what each slide of a presentation says.
- Keys pressed: 3.
- Heard: 1 announcement, 5 words at the least.
- Estimated time: about 3 seconds.
- What is missing: The rest of the task: axKit reaches a part of it, through the goals of 'Read a presentation slide by slide'.

### teaching.slides.read: Read a presentation slide by slide

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 8 tasks.

- teaching.course.grades: Enter and look up grades in a course's grade book
- teaching.course.modules: Build the modules of a course
- teaching.course.assignment: Set up an assignment
- teaching.course.forums: Keep watch over a course's discussions
- teaching.assess.similarity: Review a report of matching text
- teaching.assess.questions: Write the questions of an exam
- teaching.assess.final: Work out final grades
- teaching.assess.voice: Give feedback by voice

## Do research and write it up

11 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 11 tasks.

- research.papers.figures: Understand a figure or a chart
- research.papers.equations: Understand an equation
- research.literature.search: Search a database of papers
- research.literature.export: Take the citations I found with me
- research.references.duplicates: Remove the references I have twice
- research.references.annotate: Keep notes on a paper beside its reference
- research.latex.errors: Understand why a document did not compile
- research.latex.equations: Check an equation as it will be printed
- research.supervise.progress: Follow how each student is getting on
- research.supervise.chapter: Review a chapter of a thesis
- research.supervise.letters: Write a letter of reference

## Handle forms and administration

5 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 5 tasks.

- admin.forms.portal: Fill in a long form of an employer's site
- admin.forms.leave: Ask for leave
- admin.forms.ethics: Send in an application for ethical review
- admin.money.expenses: Claim expenses with pictures of the receipts
- admin.money.budget: Keep track of what is left of a budget

## Automate repeated work

3 tasks: 3 reached in whole or in part, 0 with a path.

### automation.workflows.read: Browse the workflows, and read their steps

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### automation.workflows.run: Run workflows, and hear how they went

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### automation.actions.run: Run an action of a list on an item

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

## Learn and look things up

7 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 7 tasks.

- learning.books.ebook: Read an ebook by chapter and keep my place
- learning.books.daisy: Read a DAISY talking book
- learning.books.borrow: Borrow a book from a library for blind readers
- learning.words.dictionary: Look up what a word means
- learning.words.translate: Translate a text into my language
- learning.lookup.fact: Look up a fact
- learning.study.course: Take a course online

## Play games

3 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 3 tasks.

- games.play.cards: Play a card or board game against the computer
- games.play.words: Solve a word puzzle
- games.play.online: Play a game with friends online

## Look after my health online

4 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 4 tasks.

- health.portal.book: Book an appointment
- health.portal.results: Read my test results
- health.portal.message: Send a message to my doctor
- health.portal.prescription: Order a repeat prescription

## Look for work

4 tasks: 0 reached in whole or in part, 0 with a path.

Not reached yet, level 0: 4 tasks.

- jobs.apply.search: Search a job site for openings
- jobs.apply.cv: Write my CV and keep it up to date
- jobs.apply.form: Fill in an employer's application form and upload my CV
- jobs.apply.interview: Take an interview by video call

## Use the computer by ear and keyboard

19 tasks: 14 reached in whole or in part, 0 with a path.

### access.help.palette: Find a command by its name, and run it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.help.shortcuts: Read the keys of the window

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.help.guide: Read the guide of an app

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.help.sounds: Learn what each sound means

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.keys.test: Press a key and hear what it would do, with nothing done

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.where.status: Hear the status of the window

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.where.opened: Hear what kind of thing opened

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.edges.end: Hear the first and the last of a list or a text

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.keyboard.fast: Land on the item a fast run of arrows reaches

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.keyboard.caret: Come back to a field where I left it

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.look.size: Change the size of the text, and its font

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.look.theme: Change the colours

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.look.sounds: Turn the sounds of a text on and off

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

### access.settings.windows: Change a setting with two windows of an app open

- Level: 2, The whole task.
- Path: not written as goals yet.
- What is missing: A path written as goals, and its counts.

Not reached yet, level 0: 5 tasks.

- access.devices.braille: Read and write on a braille display
- access.devices.rate: Change the speech rate and the voice of my screen reader
- access.devices.magnifier: Enlarge part of the screen with a magnifier
- access.learn.practise: Practise a program's keys until I know them
- access.learn.tutorial: Follow a lesson in using a new program

## Workflows on no path yet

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
- axTask: 34 of 34 workflows.
- axTemplate: 7 of 7 workflows.
- axTerminal: 15 of 16 workflows.

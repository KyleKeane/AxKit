# axOpen

What was decided for axOpen, the app of release 6 that opens things. Decided 2026-12-31 and 2027-01-01, not built. A line
without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules are those of
`docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axOpen. Its key from any program is held by the one background process, which has no
  window (the maintainer, 2026-12-31). The recent files and the recent folders come after release 6, each its own
  list. Until then a recent file is found in the app that opened it (the maintainer, 2026-12-18). A bare `AxKit.exe`
  opens axOpen (the maintainer, 2026-12-31).
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its keys are in its settings.
- **Leaves it**: the program, file or folder the user picks, handed to Windows to open; a list, a conversation or a built-in
  workflow, to the app it belongs to.
- **The hold** (rule 6): nothing to hold; it opens no file to edit.

## The window

- **The whole of it**: Ctrl+Shift+Space, from any program, opens a search over all the programs, with a line that was
  selected already in the field. Typing says the best match and how many there are. The arrows move through them while
  the focus stays in the field. Enter opens the program, and Ctrl+Shift+Enter opens it as administrator. F8 says what
  a program is and where its file is, F5 reads the list of programs again, and Escape goes back to where the user was.
  axKit's apps are in the same list and say so.
- **The order of the matches** is by fit first: a name that starts with what was typed, then one with a word that
  does, then any other. Within each the program started most comes first, then it goes by name. With no match it says
  "No matching programs", for typed and for brought text alike (the maintainer, 2026-12-21).
- **Escape in the field** hides the window at once, whatever the field holds; it never clears the text first (the
  maintainer, 2026-10-22).
- **A program that does not start**: the window hides before the start, comes back with what was typed still there,
  and says why. A No to Windows' own question for administrator rights is no failure, and nothing is said. Windows
  reports that No as the error 1223.
- **An app of axKit as administrator**, which today's axOpen refuses, opens after a grave alert each time. It says that
  everything the app starts gets the same rights (bundle AX-11.20). It is done by the user's own key alone, never at a
  program's request.
- **Show in axFile** is Ctrl+E, as in axList and axSettings. Ctrl+O has no use here any more.
- **Two programs with the same name**: the row says the name, then the folder, only when two are alike. Any other row is the
  name alone, but that an app of axKit says it is one.
- **F9** says how many programs there are or how many were found, when the list was read, and whether programs may ask this
  window (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The menus** keep the strict order of the groups. This window has Hide in place of Exit, so Hide is the last line of
  Session (the assistant's reading).

## Tab in the search field

- **It goes from one search to the next**, and round. The kinds are never put into one list that has to be filtered (the
  maintainer, 2026-12-30):
  1. Programs, where it starts.
  2. Bookmarks, which are axFile's list of bookmarks, in the order the user gave them there.
  3. Lists, the names of axList's lists.
  4. Conversations, those of all AIs in one search.
  5. Workflows, those built into axKit alone, found by their words. The user's own never show here.
  6. Open windows, axKit's own.
- **Open windows**: Enter goes to the window. It has no menu command and no key of its own. A protected app's window
  shows the app's name alone, and so does a window with something encrypted unlocked in it (the latter the
  assistant's). Windows closed lately are left out. The one used last comes first (the assistant's): it is the order
  Windows keeps its windows in, so nothing is stored, and the first row is the window the user was in before. A
  minimized window is restored.
- **What was typed comes along** to the next place.
- **What may be a place of Tab**: only what is known from things that are not encrypted. More places may come where
  they fit.
- **What stays out of Tab**: axVault and axClipboard, which have their own keys from any program (the assistant's, told to
  the maintainer). The user's own workflows are on Ctrl+Shift+Comma, which is axWorkflow's (`axWorkflow.md`).
- **Encrypted conversations do not appear** here, and no row stands for them. An encrypted list does not appear either
  (the assistant's).
- **Nothing new is made here**: no row among the existing things makes one, and Ctrl+N says so. axOpen opens the app, and the
  user goes on there; or a workflow does it, as for a new conversation.
- **Shift+Enter passes the selected text on** where the thing can take it: a list takes it as an item, a conversation as a
  quote, a workflow as its variable for the selected text. On a program, a bookmark or an open window it does nothing and
  says so (the assistant's form). Ctrl+C only copies. Text selected in a window of a protected app is read only after a
  question that starts on No.
- **On a workflow** Enter and Shift+Enter do as in axWorkflow's own search, in all four cases (`axWorkflow.md`): on a
  workflow that uses the selected text while something is selected, Enter runs nothing and names Shift+Enter.
- **Each place is the window of its own app**, Open windows axOpen's, in a process of its own, shown where the last one was
  (the assistant's, told to the maintainer): axOpen never holds a title of a conversation, since axAI is a protected app and axOpen is not. That the
  change is quick, and that NVDA reads nothing extra, is tried on the bench first.

## What goes

The setting that turns off the spoken first match; changing the hotkey here, which is done in axSettings; and the spoken
warning of an automation key, which is axWorkflow's.

## Built-in workflows

All three:

1. Open any program from anywhere.
2. Go to another app of axKit.
3. Show where a program is on the disk.

## Windows' list of programs: what to know

- **Where the programs come from**: `shell:AppsFolder`, a name Microsoft does not promise. The way out is the Start
  menu's folders of shortcuts, which lose the Store's apps.
- **What kind of program an entry is**, its parsing name says. An exclamation mark is a Store app; a path, or the id
  of a known folder before a path, is a program with a file; anything else is an id the shell keeps to itself. The
  last kind has no file that can be told, so F8 names none and it does not start as administrator (the assistant's).

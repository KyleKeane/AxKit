<#
.SYNOPSIS
  Writes, notes and finishes an item of the priorities list (CLAUDE.md rule 9), so that an item is never written
  with a script made up for the occasion. It commits and pushes nothing: the next push of the code does (the
  pre-push hook, tools\sync-repos.ps1).

.DESCRIPTION
  The list is <parent>\axkit-management\priorities beside this repository, one JSON file per item. The forms:

  A list for a project's work (docs/axList/SPEC.md section 5a) has four fields more, plain fields of its list.json
  that this script knows by their titles: Order (a number, the item's place inside its release, lower first), Next
  step (a choice: Build, Measure, Design together, Your decision, Your hearing, Your step, Waits), Waits on (a link
  to the item that comes first) and Outcome (a choice set at closing: Built, Dropped, Not a fault, Merged). A list
  whose list.json has none of them is written exactly as before. A fifth, Stage, is a choice whose options, in their
  order in list.json, are the order of the work (the maintainer, 2026-12-25; "1 burn-down" to "7 after 6" on the
  priorities list): the script reads that order from the list and types none of it. Wherever a Stage is given, the
  words of one option name it, the option that is the words or else the one option that holds them (-Stage 3.a), and
  words that name none or several are refused with the options.

  Every form that writes (new, note, done, set, release, archive, ask, answered, from, and components -Write) takes
  the lists' one lock first and holds it to its end (tools\items.ps1 Enter-ListLock; the tooling plan of 2026-12-25),
  so that two writers take turns: a second writer says "Waiting: another writer of the lists holds their lock; ..."
  in one line and writes when the first ends, and is refused ("Not written: another writer of the lists held their
  lock for 120 seconds ...") when it is not freed in that time. from holds it through its trial and its run, so that
  nothing is written between the two. The forms that only read take no lock.

    new -Title <title> -App <app> -Priority <priority> -Where <where it is written> -Notes <notes>
        [-Release <release>] [-Component <name>] [-Order <number>] [-Stage <words>] [-Next <step>] [-WaitsOn <words of an item's title>]
        [-DoneWhen <when it is done>]
        writes a new item as the list's items are (docs/axList/forms-framework.md section 13): the link to the
        list's list.json, the Title, and each of the list's "item fields" with the value a new item starts with:
        Done not checked, Started, Tags and Due empty. The file is named from the title as axList
        names it (AxKit.Core ItemFiles.FileStem: a character Windows forbids becomes a space, no full stop at the
        end, 120 characters at most). Refused when a file of that name exists, and when the priority is not one of
        the list's (High, Normal, Low). -Order, -Stage, -Next and -WaitsOn set those fields, checked as set checks
        them, and are refused where the list has no such field. -DoneWhen (one line) is written as the last line of
        the Notes, "Done when: <it>", which later notes, put in front, never move; a line "Done when:" already in
        -Notes stands for it, and both together are refused. An item of a phase of 6 (-Release 6.1 to 6.5) needs its
        -Stage (where the list has the field), its -Component (where the list has the field) and its Done when,
        every one missing named in one refusal: "Not written: a new item of release 6.3 needs -Stage, -DoneWhen
        ...". A new item with a Stage and no -Order, where the list has Order, takes the stage's next free one (one
        more than the highest Order of its open items, 1 for the first) and says it: "Priorities list, new item,
        Order 4 of stage 3.a commands, menus and keys (its next free one): <title>".

        -NotesFile <file> takes the Notes from a file (read as UTF-8) in place of -Notes, for a text the guard's
        2500 characters of a command would not hold; both together, or a file that is not there, is a usage error
        (exit 2). A new item with two or more fields missing or outside their closed lists (Priority, Release,
        Component, Next, Stage) is refused once, naming every one of them, each closed one with its allowed values;
        one such field alone is refused with its own sentence. (set changes one field, so it has one to name.)

    note -Name <words of the title> -Text <text>   (or -TextFile <file>, read as UTF-8, in place of -Text; both, or a
        missing file, exit 2)
        puts the text, with the day and the time from the clock before it ("2026-12-19 14:05: ..."), in front of the
        item's Notes. No time is typed by hand.

    done -Name <words of the title> [-Outcome <outcome>]
        checks the item's Done. (A commit whose message says "Item done: <words>" does the same by itself, and
        writes the Outcome Built.) Refused while an ask of the maintainer's (below) is open for the item, with the open
        asks' sentences. Where the list has the field Outcome, -Outcome is required, one of its options ("Not
        written: say how the item ended with -Outcome <one of Built, Dropped, Not a fault, Merged>."), and is written
        with Done; where it has not, -Outcome is refused. The item's Done when comes first, so that what it promised
        is read as it closes: one line "Done when: <words>" for each such line of its Notes, above the line
        "Priorities list, marked done ...: <title>" (an item without one prints that line alone, as before). Then one
        line for each open item whose Waits on names this one: "Waited on it, now free: <title>", with its kind tag
        and its Next step where it has them ("Waited on it, now free (#build, Next step Waits): <title>"), so that its
        Next step is set from its kind (tools\items.ps1 Get-FreedLines; the commit's "Item done:" prints the same).
        An item tagged #gate, the close of a stage, is done only while tools\trace.ps1 -Gate <its Stage> passes, the
        gate item itself not counted: refused otherwise, with trace's faults one a line ("Not marked done: '<title>'
        is tagged #gate, and tools\trace.ps1 -Gate 2 locks says its stage may not close yet:"); the commit's "Item
        done:" of one is refused the same way.

    ask -Text <the sentence> [-Name <words of an item's title>] [-Kind <kind>] [-Command <line>]
        writes a step only the maintainer takes into the asks list, the folder "asks" beside the priorities
        (docs/axKit/working-process.md section 4): the sentence as its Title (what he does, starting with a verb),
        Asked today, Done not checked. -Name must name exactly one open item, matched and refused as for note, and the
        item's full title is stored in the ask's Item. -Kind is one of the asks list's kinds (Command, Decision,
        Hearing, Other): Command when -Command is given, Other otherwise; -Command (the exact line he runs) goes with
        the kind Command and that kind needs it. Where the priorities list has the field Next step, the item's Next
        step is set from the kind (Decision: Your decision; Hearing: Your hearing; Command and Other: Your step), and
        the line says so: "Asks list, new: <sentence> (for: <item>; its Next step: Your decision)".

    asks [-Summary]
        prints the open asks, the oldest first, one line each (how long ago it was asked, its kind, its sentence, its
        item), and an ask's command on a line of its own. It changes nothing. -Summary prints tools\session-start.ps1's
        one line instead, and ends with 1 while an ask is open.

    answered -Ask <words of the ask's sentence> -How <how it is known to be done> [-Next <step>]
        checks the open ask's Done and writes its Confirmed: today's date and the -How, which is required (what was
        seen: a session-start line that says ok, a file that is there, the maintainer's own word in the conversation;
        a step no longer needed is answered with -How 'not needed: <why>'). Where the priorities list has the field
        Next step, the ask's item follows: while other asks of it stay open, its Next step is the oldest one's ("Priorities
        list, Next step Your hearing: <title>"); when none does, -Next gives its new step, and without -Next a step of
        the maintainer's is emptied, said in one line ("Priorities list, no next step now: <title>. ..."). -Next is
        refused while other asks of the item stay open, and where the list has no Next step.

    set -Name <words of the title> -Field <key> -Value <value>
        sets one value of the item by its field's name, by the rules of axList's one way of changing an item
        (AxKit.Core ItemChange, docs/axList/forms-framework.md AF-15), in this script's words: the field is found by
        its title without regard to case; a level below a field is written after a full stop (Details.Link), and a
        full stop in a title is written twice. The value is checked against the field's type in list.json: a choice
        takes one of its options or empty, a date 2027-01-31 or empty, a date and time 2027-01-31T14:00 or empty, a
        check true or false, a number a number or empty, a text one line, a long text any text; a level below a field
        takes any text. A link takes the words of another item's title, as the item window's link box does
        (docs/axKit/item-apps.md section 4.2), and is written as the path from this item's file to that item's
        (IA-D3), or empty; words that name no item or several are refused as -Name's are, and for Waits on so are the
        item itself and a circle ("Waits on: a circle: A would wait on B, which waits on A."). The line says the other
        item's title. A field the list's items do not have is refused, with the fields they have. The Title is changed
        in axList, which renames the item's file with it. Done set to true is refused while an ask is open for the
        item, as done is, and where the list has Outcome and the item has none (done -Outcome closes it). Prints one
        line: "Priorities list, Priority High: <title>". -Field Outcome alone reaches a done item that archive moved
        into the Archive too (the sweep's "Done without an Outcome" is mended so; the line ends "(a done item, in the
        Archive)"); words that name only an archived item are refused for every other field and form, with its title.
        -Field Stage takes the words of one of its options (above); set -Name <words> -Stage <words> is its short way,
        refused beside -Field or -Value.

    release -Name <words of the title> -Release <release>
        the short way of set -Field Release -Value <release>: the item's Release, one of the options of the list's
        own Release field in its list.json (the maintainer's decision of 2026-12-02: each item says which release it
        belongs to, and axList shows a smart list per release). `new` takes -Release too.

    plan -Release <release> [-Stage <words>] [-Unit <unit tag>]
    plan -Stage <words> [-Unit <unit tag>]
    plan -Unit <unit tag>
        the open items of the release, of the stage, of the unit, or of those together, in the order of work: by Stage (the order of the
        field's options in list.json; those without one after), then Order (those without one after), then Priority
        (the list's first option first), then title. One line each: the place, its Stage, its Order, its Next step,
        its Priority (each where the list has the field), and, while it waits on an open item, "waits on" with the
        first words of that item's title. Then one line "Out of order: <what>: <title>" for each fault the checks of
        the order of work find among those items (tools\items.ps1 Get-OrderFaults): an open item without a Stage in a
        release that has stages (one of its open items holds a Stage); an open item whose Waits on names an open item
        of a later stage; a Next step Build while the item waited on is open; two open items of one stage with the
        same Order. Then "Next for the assistant:", the first of them whose Next step is Build or Measure and that
        waits on nothing open, and "Next for the maintainer:", every one whose Next step is Your decision, Your hearing
        or Your step (each where the list has Next step), and a last line with the counts (those without a Stage,
        without an Order, without a Next step, and the faults while there is one). It changes nothing. A form of its
        own, not list: list's two meanings hang on -Field and -Value already. -Unit <unit tag> (#unit-3a-7, the #
        may be left out) keeps the open items whose Tags hold that tag: one unit's items in order, which is what a
        builder's brief is written from; refused for words that are no unit tag, and where the list has no field Tags.

    plan -Check [-Release <release>] [-Stage <words>] [-Unit <unit tag>]
        the checks of the order of work alone, over the open items of the release, the stage, the unit, or with none
        of them every open item: one line "Out of order: ..." for each fault, then the last line, "order of work: ok"
        (", release 6.3" before the colon where one is named), or "order of work: 3 fault(s): ...", and then the exit
        code is 1, so that a release's sweep holds it. tools\session-start.ps1 prints that last line, over every open
        item, and is not failed by it. Where the list has the field Tags, a fifth check holds every open item of 6.1
        to 6.5 to the closed list of the plan's tags (tools\items.ps1 Get-TagFaults; sequencing pass one of
        2026-12-25): exactly one kind tag (#design, #table, #build, #rename, #measure, #decision, #hearing, #gate),
        exactly one of a unit tag #unit-<stage>-<n> of its own stage, #carried, or the kind #gate, and no tag
        outside the list (the flags #critical-path, #parallel, #solo, #carried, #trust, #private): "Out of order: No
        kind tag (...): <title>", "Out of order: Tag outside the closed list (#soon): <title>".

    list -Field <field> -Value <text>
        prints the titles of the open items whose field holds the text, without regard to case, each with its
        Priority in front (for example -Field Release -Value 6.0.0, or -Field App -Value axDown). It changes nothing.

    list -Field <a date field> [-Summary]
        without -Value, on a field the list's configuration types as a date (or a date and time): the open items that
        have a date in it, the earliest first, each with its date, the days left ("59 days", "today") or past ("3
        days past"), its Release and its Priority (each where the list has the field); the target dates of
        docs/axKit/road-to-6.md section 5, set with set -Field Due -Value 2027-01-31. -Summary prints
        tools\session-start.ps1's one line instead: "target dates: <title> 2027-01-31 (59 days); ...", the items past
        their date first (the earliest date first, so they are), each title shortened to 60 characters; it ends
        with "ok", or, while an item is past its date, with what to decide, and then the exit code is 1. Today's date
        is not past. No item with a date: "target dates: none set: ok"; a list whose configuration names no such
        field (Due taken out of view, forms-framework.md AF-11.3): "target dates: the list's items show no field Due
        (list.json, "item fields"): none set: ok". Where the list has a timeline (below) with its
        hours a day set, each dated item says its expected day too ("expected 2027-01-14, 17 days to spare", or "9 days
        late"), and the -Summary line marks every item late on the timeline ("late on the timeline by 9 days") and is
        then not ok, with what to decide: raise its priority, move its date, or cut what stands before it.

    timeline
        the open items in the order of work (axList's timeline, docs/axList/SPEC.md TK-4.13; AxList.Core Timeline, in
        this script's words, held to it by ItemScriptTests): by Priority, the list's first option first, those without one last, each
        group in the list's own order (its configuration's "order" and "new items", the others by title as axList
        sorts them). They are laid end to end from today: each takes its Estimate in hours (an item without one takes
        none, and is counted), each day holds the list's "hours a day" when it is one of its "days worked", nothing
        otherwise (the list's details in list.json, written by a person: empty and every day at first). Each line: the
        place, the title, the Priority, the estimate, and the day expected, "due 2027-01-31, expected 2027-01-14: 17
        days to spare" or "9 days late" for a dated item; without the hours a day, the hours of work before it. The
        last line is the sum, the count of items without an estimate and the two settings as they stand. No other
        number takes part. It changes nothing. The list needs an Estimate field, a number.

    archive
        moves every done item into the top folder's Archive, in a list of the same name (Archive\priorities, with a
        copy of list.json), where axList shows it among the archived and no list or smart list shows it; the sync of
        every push (tools\sync-repos.ps1) runs it before the lists are committed (the maintainer's ask of 2026-11-23).
        The links of the list's link fields follow the move, as axList's archive keeps them (AxList.Core
        Links.AfterMove): the links to a moved item, of the list and of the Archive, and the links a moved item holds.

    find -Words <words> [-Closed] [-App <app>] [-Tag <tag>] [-Only open|closed] [-Commits] [-Titles]
        finds the open items that hold every word, and with -Closed (or -Only closed) the closed ones too; without
        it the closed are counted on the last line alone ("2 open items hold these words, and 9 closed ones not
        listed: -Closed lists them."; 2026-12-22: a find with -Titles printed every closed item as well). An item
        holds a word in the Title, the Notes, the "Where it is written", the
        App or the Tags, taken together, without regard to case (a word is a run of characters without a blank,
        matched as plain text, never as a pattern). It reads the list and the list's own folder under Archive beside
        it (where "archive" moves the done items; an item of the list with its Done checked counts as closed), and
        changes nothing. -App and -Tag keep the items whose field holds the text; -Only keeps one of the two halves.
        Two lines for each item: "open" or "closed", then its App, Release, Priority and Tags where it has them, and
        its title; then the stretch of its Notes around the first word found there (200 characters, one line), or
        nothing when the words are only in the title. The open items first, then the closed, each half by title. The
        last line is the count ("3 open and 12 closed items hold these words." or "No item holds these words.").
        -Commits adds under each item the commits whose Item line names it (the short hash, the day, the subject,
        the newest first, ten at most): one read of git's log of this repository. -Titles prints the first of the
        two lines alone, no stretch of the Notes, for the title of an item whose words are common (forty items found
        are forty lines, not thousands of words of notes); the last line is the same, and -Commits still adds its
        lines. Exit code 0 when an item was found, 1 when none was, 2 when the lists are not beside the repository.

    query -Query <the query> [-List <folder>] [-Only open|closed]
        runs a query over a list of items (docs/axKit/item-query.md; AxKit.Core ItemQuery, in this script's words,
        held to it by ItemScriptTests): one line of text, its parts between semicolons: the conditions, each a
        field's title, a comparison and a value, joined all by and or all by or ("Release is 6.1 and Next step is
        Build"; before and after a date include the day itself, as axList's smart lists do); open or closed; by and the fields to order by ("by Order, Priority descending"); count, for the count
        alone. It reads the list (the priorities list, or the folder of item files -List names, with its list.json)
        and the list's own folder under Archive beside it, where the closed items are, with the items of the Archive
        itself whose "schema" names this list's list.json, each file once, and changes
        nothing. -Only is the same as writing open or closed in the query. One line for each item that matches:
        "open" or "closed", each field the query names with the item's value (the Title and a long text left out),
        then the title; the last line is the count ("3 items match: 2 open and 1 closed." or "No item matches."). A
        query that does not read is refused in one sentence, after "Not run: ", and the exit code is 1.

    from -EntriesFile <file.json>
        several of the forms above in one call, from a file written with the Write tool: an array of entries, each
        with "form" (new, note, done, set, release, ask or answered) and that form's options by their names
        ({"form": "note", "name": "history says its length", "text": "..."}; {"form": "done", "name": "...",
        "outcome": "Built"}; "order", "stage", "next", "waitsOn" and "doneWhen" for new, "next" for answered). An
        entry "new" of a phase of 6 ("release" 6.1 to 6.5) needs "stage" and "component" where the list has those
        fields, and its Done when, from "doneWhen" or from a line "Done when:" already in its "notes" (both are
        accepted, the second as the entries files of 2026-12-25 write it; both in one entry are refused); each one
        missing is named among the missing fields below. A long note with quotes, dollar signs
        and line breaks reaches the item as written, where a command line would need a script around it (the review
        of the sessions up to 2026-12-17: nine scripts of one day were written for that alone). Every entry is read
        before the first is written: an unknown form or option refuses the whole file, and so does a missing field,
        every one of every entry named in one refusal by the entry's own names ("entry 1 (new) lacks "app",
        "where""). A new item's text is "notes" and a note's "text": each form takes the other's name too. Then the
        whole file is tried on a copy of the lists (the list, the asks, the outside reports and the list's Archive)
        in a temporary folder, each entry as its own call in order: an entry refused there is printed with its
        refusal and nothing of the file is written. Only then does each run on the lists themselves and print its
        line (a refusal there, which the copy did not meet, stops the run and says which entry it was).

    components -From <file.json> [-List <folder>] [-Archive <folder>] [-Write]
    components -Check [-List <folder>] [-Archive <folder>]
        the field Component, a choice of the 24 names of the system's components (docs/axKit/plan.md, phase 2, lock 7),
        placed after App: the component of the system an item relates to, so that the items, the closed ones too, can
        be filtered by it (query -Query 'Component is item-window'). The first form adds the field to the list.json of
        the list and of the Archive beside it where it is missing, and writes each item's Component from the data (an
        "items" array of "file", "title", "component"), matched by file name and checked by title: a file whose title
        differs, or whose component is not one of the names, is listed and not written. Only that one member of an item
        is added or set, no other changes. A dry run unless -Write; it prints the counts (written, already the same, not
        in the data, in the data but not found). -Check names every item, open or archived, with no component or one
        not on the list, then "components: ok" or "components: N missing", the exit code 1 in the second case. Where
        a list has the field, new (-Component <name>) and the entries of from ("component") state it, refused without it
        or with a name that is not an option.

  The words name an item as a commit message's do (tools\items.ps1, which tools\item-of-commit.ps1 reads too): the
  items whose title holds them, without regard to case; they must name exactly one. Each form prints one line with
  the item's title and prints nothing else of the item (done and answered add a line for each other item they touch
  or name; find, list, plan, timeline and query print more: they are the forms that read). Where the lists are not beside the repository the script
  says so and ends with 1. Exit code 0 when the item was written, 1 when it was refused.

.EXAMPLE
  .\tools\item.ps1 new -Title 'axCalc: the history says its length' -App axCalc -Priority Low -Where 'docs/axCalc/SPEC.md AC-5' -Notes 'Small. Proposed Low: nothing waits on it.'
  .\tools\item.ps1 new -Title 'axCalc: the history is kept' -App axCalc -Priority Normal -Where 'docs/axCalc/SPEC.md AC-6' -Notes 'Small.' -Release 6.3 -Stage 3.a -Component app-logic -DoneWhen 'a closed and opened axCalc reads its history back'
  .\tools\item.ps1 note -Name 'history says its length' -Text 'The words are decided: "12 entries".'
  .\tools\item.ps1 done -Name 'history says its length' -Outcome Built
  .\tools\item.ps1 set -Name 'history says its length' -Field Due -Value 2027-01-31
  .\tools\item.ps1 set -Name 'history says its length' -Field 'Waits on' -Value 'history is kept'
  .\tools\item.ps1 plan -Release 6.1
  .\tools\item.ps1 plan -Release 6.3 -Stage 3.a
  .\tools\item.ps1 plan -Check -Release 6.3
  .\tools\item.ps1 plan -Unit '#unit-3a-7'
  .\tools\item.ps1 set -Name 'history says its length' -Stage 'settings store'
  .\tools\item.ps1 list -Field Due
  .\tools\item.ps1 timeline
  .\tools\item.ps1 find -Words 'history length' -App axCalc -Only closed -Commits
  .\tools\item.ps1 find -Words 'history length' -Closed
  .\tools\item.ps1 set -Name 'history says its length' -Field Outcome -Value Built
  .\tools\item.ps1 find -Words 'window focus' -Titles
  .\tools\item.ps1 query -Query 'Release is 6.1 and Next step is Build; open; by Order'
  .\tools\item.ps1 query -Query 'App is axList and Notes has query; count'
  .\tools\item.ps1 ask -Text 'Copy the proposed settings file over .claude\settings.json.' -Name 'history says its length' -Kind Other
  .\tools\item.ps1 answered -Ask 'proposed settings file' -How 'session-start says guard: installed: ok'

.ROLE
  Group: coordinator
  For: coordinator
  Why: the priorities list beside the repository is written by the coordinator alone
  Example: .\tools\item.ps1 find -Words 'history says its length'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidateSet('new', 'note', 'done', 'set', 'release', 'list', 'plan', 'timeline', 'archive', 'find', 'query', 'ask', 'asks', 'answered', 'from', 'components')][string]$Form,
    # The entries of the form "from".
    [string]$EntriesFile,
    [string]$Title,
    [string]$App,
    [string]$Priority,
    [string]$Release,
    [string]$Field,
    [string]$Value,
    [string]$Where,
    [string]$Notes,
    [string]$Name,
    [string]$Text,
    # A long text from a file in place of -Notes (new) or -Text (note): the file read as UTF-8.
    [string]$NotesFile,
    [string]$TextFile,
    # The asks of the maintainer: an ask's kind and command line, the words of an ask's sentence, how it is known done.
    [string]$Kind,
    [string]$Command,
    [string]$Ask,
    [string]$How,
    # A list for a project's work (docs/axList/SPEC.md section 5a): how an item ended, its next step, its place in
    # its release, the words of the title of the item it waits on, the words of its Stage.
    [string]$Outcome,
    [string]$Next,
    [string]$Order,
    [string]$WaitsOn,
    [string]$Stage,
    # plan's one unit: a unit tag of the plan's closed list (#unit-3a-7).
    [string]$Unit,
    # new's Done when: one line, written as the last line of the Notes.
    [string]$DoneWhen,
    [switch]$Summary,
    # The form "find": the words, the narrowing by Tag (App is the option above), one half of the record, the commits,
    # the first line of each item alone (-Titles; the variable is named apart from the locals $titles of new and ask,
    # which a switch of that name would take over).
    [string]$Words,
    [string]$Tag,
    [ValidateSet('open', 'closed')][string]$Only,
    # find lists the open items alone unless -Closed asks for the closed ones too.
    [switch]$Closed,
    [switch]$Commits,
    [Alias('Titles')][switch]$TitleLines,
    # The form "query": the query, and another folder of item files than the priorities list (-Only is find's above).
    [string]$Query,
    [string]$List,
    # Another list than the one beside the repository (the tests').
    [string]$Lists,
    # The forms "components" and "plan": the data file, the Archive's folder, -Write to write (a dry run without),
    # -Check (the components' check, or the checks of the order of work; an alias, as before: the script writes no page,
    # and plan's numeric sort is no page's order, tools\script-lint.ps1 rule 4); -Component is new's.
    [string]$From,
    [string]$Archive,
    [switch]$Write,
    [Alias('Check')][switch]$Checking,
    [string]$Component,
    # The code repository whose docs\axKit\approval-key.pub verifies an approval; this script's own by default (the tests' own).
    [string]$PinnedFrom
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'items.ps1')

function Refuse([string]$why) {
    Write-Host "Not written: $why"
    exit 1
}

if (-not $Lists) {
    . (Join-Path $PSScriptRoot 'siblings.ps1')
    $Lists = Join-Path (Get-BesideFolder 'axkit-management') 'priorities'
}

# A long text from a file (the guard refuses a command line over 2500 characters): -NotesFile for new, -TextFile for
# note, each in place of the words, read as UTF-8. A usage error ends with 2.
foreach ($fileOption in @(@('NotesFile', 'new', 'Notes'), @('TextFile', 'note', 'Text'))) {
    $fileGiven = "$((Get-Variable -Name $fileOption[0]).Value)"
    if (-not $fileGiven.Trim()) { continue }
    if ($Form -ne $fileOption[1]) { Write-Host "Not written: -$($fileOption[0]) goes with $($fileOption[1]) alone."; exit 2 }
    if ($PSBoundParameters.ContainsKey($fileOption[2])) { Write-Host "Not written: say the words with -$($fileOption[2]) or with -$($fileOption[0]), not both."; exit 2 }
    $filePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($fileGiven.Trim())
    if (-not (Test-Path -LiteralPath $filePath -PathType Leaf)) { Write-Host "Not written: -$($fileOption[0]) names a file that is not there: $filePath"; exit 2 }
    Set-Variable -Name $fileOption[2] -Value ([IO.File]::ReadAllText($filePath, (New-Object System.Text.UTF8Encoding($false))))
}

if ($Form -eq 'find' -and -not (Test-Path -LiteralPath $Lists)) {
    Write-Host 'Not found: the priorities list is not beside this repository (..\axkit-management\priorities). The lists are on the maintainer''s computer alone.'
    exit 2
}

if ($Form -eq 'query' -and -not $List -and -not (Test-Path -LiteralPath $Lists)) {
    Write-Host 'Not run: the priorities list is not beside this repository (..\axkit-management\priorities). The lists are on the maintainer''s computer alone.'
    exit 1
}

if (-not (Test-Path -LiteralPath $Lists) -and $Form -ne 'query' -and -not ($Form -eq 'components' -and $List)) {
    Refuse 'the priorities list is not beside this repository (..\axkit-management\priorities). The lists are on the maintainer''s computer alone.'
}

if ("$Unit".Trim() -and $Form -ne 'plan') { Refuse '-Unit goes with plan alone: plan -Unit <unit tag> prints one unit''s items in order.' }
if ("$DoneWhen".Trim() -and $Form -ne 'new') { Refuse '-DoneWhen goes with new alone (and "doneWhen" with an entry "new" of from): an item''s Done when is written as it is made, and changed in its Notes.' }

# The lists' one lock (tools\items.ps1 Enter-ListLock): a writing form runs again as a call of this script while it
# holds the lock, and frees it at the end whatever happens; the call, and the calls of from inside it, find the lock
# theirs already ($global:AxKitListLock, the name of the lock this thread holds) and take it no second time.
$writing = @('new', 'note', 'done', 'set', 'release', 'archive', 'ask', 'answered', 'from') -contains $Form -or ($Form -eq 'components' -and $Write)
if ($writing) {
    $lockFolder = if ($Form -eq 'components' -and $List) { $List } else { $Lists }
    $lockName = Get-ListLockName $lockFolder
    if ($global:AxKitListLock -ne $lockName) {
        $listLock = Enter-ListLock $lockFolder
        if ($null -eq $listLock) { Refuse 'another writer of the lists held their lock for 120 seconds, so nothing is written. A writer that does not end is a tools\item.ps1 or a commit hook still running: let it end, or end it, and run this again.' }
        $lockBefore = $global:AxKitListLock
        $global:AxKitListLock = $lockName
        $lockedExit = 1
        try {
            $global:LASTEXITCODE = 0
            & $PSCommandPath @PSBoundParameters
            $lockedExit = $LASTEXITCODE
        } finally {
            $global:AxKitListLock = $lockBefore
            Exit-ListLock $listLock
        }
        exit $lockedExit
    }
}

# Several forms from one file: each entry is checked, then run as a call of this script with its options by name.
if ($Form -eq 'from') {
    $shape = 'an array of entries, each with "form" (new, note, done, set, release, ask or answered) and that form''s options by their names.'
    if (-not $EntriesFile -or -not (Test-Path -LiteralPath $EntriesFile -PathType Leaf)) { Refuse "say the file with -EntriesFile <file.json>: $shape" }
    try {
        $entries = @((Get-Content -LiteralPath $EntriesFile -Raw -Encoding UTF8 | ConvertFrom-Json) | ForEach-Object { $_ })
    } catch {
        Refuse "the file does not read as JSON: $shape"
    }
    if ($entries.Count -eq 0) { Refuse "the file holds no entry: $shape" }
    $forms = 'new', 'note', 'done', 'set', 'release', 'ask', 'answered'
    $options = 'Title', 'App', 'Priority', 'Release', 'Field', 'Value', 'Where', 'Notes', 'Name', 'Text', 'Kind', 'Command', 'Ask', 'How', 'Outcome', 'Next', 'Order', 'WaitsOn', 'Stage', 'Component', 'DoneWhen'
    # An entry "new" of a phase of 6 needs these too where the list has the field (its configuration, read here).
    $fromConfig = Get-ListConfig $Lists
    $phaseFields = @(@('stage', 'Stage'), @('component', 'Component') | Where-Object {
        $wanted = $_[1]
        $null -ne $fromConfig -and @(@($fromConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq $wanted }).Count -gt 0
    } | ForEach-Object { $_[0] })
    # What each form needs, by the entry's own names (lower case, as the file writes them). A new item's text is
    # "notes" and a note's "text"; each takes the other's name too.
    $needs = @{ 'new' = @('title', 'app', 'priority', 'where', 'notes'); 'note' = @('name', 'text'); 'done' = @('name'); 'set' = @('name', 'field', 'value'); 'release' = @('name', 'release'); 'ask' = @('text'); 'answered' = @('ask', 'how') }
    $calls = @()
    $lacks = @()
    $at = 0
    foreach ($entry in $entries) {
        $at++
        if ($null -eq $entry -or $entry -isnot [pscustomobject]) { Refuse "entry $at is no object: $shape" }
        $entryForm = $forms | Where-Object { $_ -ieq "$($entry.form)" } | Select-Object -First 1
        if (-not $entryForm) { Refuse "entry $at has the form '$($entry.form)': $shape" }
        $named = @{}
        foreach ($member in $entry.PSObject.Properties) {
            if ($member.Name -ieq 'form') { continue }
            $option = $options | Where-Object { $_ -ieq $member.Name } | Select-Object -First 1
            if (-not $option) { Refuse "entry $at has '$($member.Name)', which is no option of this script ($($options -join ', '))." }
            if ($null -ne $member.Value -and $member.Value -isnot [string]) { Refuse "entry $at, '$($member.Name)': the value is a text in quotes." }
            $named[$option] = "$($member.Value)"
        }
        # The other form's name for the text.
        if ($entryForm -eq 'new' -and $named.ContainsKey('Text')) {
            if ($named.ContainsKey('Notes')) { Refuse "entry $at (new) has both ""notes"" and ""text"": a new item's text is ""notes""." }
            $named['Notes'] = $named['Text']
            $named.Remove('Text')
        }
        if ($entryForm -eq 'note' -and $named.ContainsKey('Notes')) {
            if ($named.ContainsKey('Text')) { Refuse "entry $at (note) has both ""text"" and ""notes"": a note's text is ""text""." }
            $named['Text'] = $named['Notes']
            $named.Remove('Notes')
        }
        # Every missing field of every entry, said together: a value may be empty only where the form empties with it.
        $missing = @($needs[$entryForm] | Where-Object {
            $key = $_
            $given = $named.Keys | Where-Object { $_ -ieq $key } | Select-Object -First 1
            if ($null -eq $given) { return $true }
            if ($key -eq 'value') { return $false }
            return -not "$($named[$given])".Trim()
        } | ForEach-Object { """$_""" })
        if ($entryForm -ne 'new' -and $named.ContainsKey('DoneWhen')) { Refuse "entry $at ($entryForm) has ""doneWhen"", which goes with an entry ""new"" alone." }
        # A phase of 6: its Stage and Component where the list has them, and its Done when, from "doneWhen" or from a
        # line "Done when:" already in its notes.
        if ($entryForm -eq 'new' -and (Test-PhaseRelease "$($named['Release'])")) {
            $missing += @($phaseFields | Where-Object { -not "$($named[$_])".Trim() } | ForEach-Object { """$_""" })
            $doneWhenGiven = [bool]"$($named['DoneWhen'])".Trim()
            $doneWhenNoted = @(Get-DoneWhenLines "$($named['Notes'])").Count -gt 0
            if ($doneWhenGiven -and $doneWhenNoted) { Refuse "entry $at (new) has both ""doneWhen"" and a line ""Done when:"" in its notes: say it once." }
            if (-not $doneWhenGiven -and -not $doneWhenNoted) { $missing += '"doneWhen" (or a line "Done when:" in its notes)' }
        }
        if ($missing.Count -gt 0) { $lacks += "entry $at ($entryForm) lacks $($missing -join ', ')" }
        $calls += , @($entryForm, $named)
    }
    if ($lacks.Count -gt 0) { Refuse "the file lacks fields, so nothing of it is: $($lacks -join '; ')." }

    # The whole file is tried first on a copy of the lists (the list, the asks and the outside reports beside it), each
    # entry as its own call in order, so that an entry refused for any reason leaves nothing of the file written.
    $trial = Join-Path ([IO.Path]::GetTempPath()) ('axkit-item-trial-' + [Guid]::NewGuid().ToString('N').Substring(0, 12))
    $refusedAt = 0
    $refusal = @()
    try {
        [void][IO.Directory]::CreateDirectory($trial)
        $parentOfLists = Split-Path $Lists -Parent
        $trialLists = Join-Path $trial (Split-Path $Lists -Leaf)
        Copy-Item -LiteralPath $Lists -Destination $trialLists -Recurse
        foreach ($beside in 'asks', 'outside-reports', ('Archive\' + (Split-Path $Lists -Leaf))) {
            $besideFolder = Join-Path $parentOfLists $beside
            if (-not (Test-Path -LiteralPath $besideFolder -PathType Container)) { continue }
            $copied = Join-Path $trial $beside
            [void][IO.Directory]::CreateDirectory((Split-Path $copied -Parent))
            Copy-Item -LiteralPath $besideFolder -Destination $copied -Recurse
        }
        $at = 0
        foreach ($call in $calls) {
            $at++
            $tried = $call[1].Clone()
            $tried['Lists'] = $trialLists
            $tried['PinnedFrom'] = if ($PinnedFrom) { $PinnedFrom } else { Split-Path $PSScriptRoot -Parent }
            $global:LASTEXITCODE = -1
            $said = @(& $PSCommandPath $call[0] @tried *>&1 | ForEach-Object { "$_" })
            if ($LASTEXITCODE -ne 0) { $refusedAt = $at; $refusal = $said; break }
        }
    } finally {
        if (Test-Path -LiteralPath $trial) { Remove-Item -LiteralPath $trial -Recurse -Force -ErrorAction SilentlyContinue }
    }
    if ($refusedAt -gt 0) {
        foreach ($line in $refusal) { Write-Host $line }
        Write-Host "Stopped at entry $refusedAt of $($calls.Count), tried first on a copy of the lists: nothing of the file is written."
        exit 1
    }

    $at = 0
    foreach ($call in $calls) {
        $at++
        $named = $call[1]
        $named['Lists'] = $Lists
        if ($PinnedFrom) { $named['PinnedFrom'] = $PinnedFrom }
        $global:LASTEXITCODE = -1
        & $PSCommandPath $call[0] @named
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Stopped at entry $at of $($calls.Count): the entries before it are written, this one and those after it are not."
            exit 1
        }
    }
    exit 0
}

# The done items archive moved out of the list: the list's own folder under the top folder's Archive.
function Get-ArchivedItems {
    $archived = Join-Path (Join-Path (Split-Path $Lists -Parent) 'Archive') (Split-Path $Lists -Leaf)
    if (-not (Test-Path -LiteralPath $archived -PathType Container)) { return @() }
    return @(Get-ListItems $archived)
}

# The one item the words name; none and several are refused, as a commit message's are. With $openOnly, among the items
# not done (an ask belongs to work still open). With $archiveToo, among the done items of the Archive as well (set
# -Field Outcome alone reaches those); without it, words that name only an archived item are refused with where it is.
function Get-NamedItem([string]$words, [bool]$openOnly = $false, [bool]$archiveToo = $false) {
    if (-not $words) { Refuse 'say which item with -Name <words of its title>.' }
    $pool = @(Get-ListItems $Lists)
    if ($openOnly) { $pool = @($pool | Where-Object { -not (Get-ItemValue $_.Document 'Done') }) }
    if ($archiveToo) { $pool += @(Get-ArchivedItems) }
    $found = @(Find-ListItems $pool $words)
    if ($found.Count -eq 0 -and -not $archiveToo -and -not $openOnly) {
        $archivedFound = @(Find-ListItems @(Get-ArchivedItems) $words)
        if ($archivedFound.Count -gt 0) { Refuse "'$words' names a done item in the Archive ($($archivedFound[0].Title)): set -Field Outcome alone reaches it there." }
    }
    if ($found.Count -eq 0) { Refuse ("no$(if ($openOnly) { ' open' }) item's title holds '$words'." + (Get-NearestTitles $pool $words)) }
    if ($found.Count -gt 1) { Refuse (Get-SeveralRefusal $found $words) }
    return $found[0]
}

# ---- components: the field Component of every item, open or archived (docs/axKit/plan.md, phase 2, lock 7) ----
# Written before the list's configuration is read, since it works on the list's folder and the Archive beside it, each
# with its own list.json, and adds the field to those.
if ($Form -eq 'components') {
    $componentNames = @('list', 'text', 'field', 'choice', 'form', 'notice', 'furniture', 'window-base', 'conversation-window', 'item-window', 'hotkey-window', 'events-and-sounds', 'settings-store', 'axkit-tools', 'local-ai-help', 'workflows-and-scripts', 'development-tools', 'checks-and-security', 'documents-and-site', 'release-and-store', 'outside-adapters', 'app-logic', 'new-apps', 'core-services')
    $mainFolder = if ($List) { $List } else { $Lists }
    $archiveFolder = if ($Archive) { $Archive } else { Join-Path (Join-Path (Split-Path $mainFolder -Parent) 'Archive') (Split-Path $mainFolder -Leaf) }
    $folders = @($mainFolder, $archiveFolder | Where-Object { Test-Path -LiteralPath $_ -PathType Container })
    if ($folders.Count -eq 0 -or $folders[0] -ne $mainFolder) { Refuse "the list folder $mainFolder is not there." }

    # The list.json of a folder with the field Component after App, in memory; $null where the folder has none that reads.
    function Get-ConfigWithComponent([string]$folder) {
        $config = Get-ListConfig $folder
        if ($null -eq $config) { return $null }
        $fields = @($config.'item fields')
        if (@($fields | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Component' }).Count -gt 0) { return $config }
        $newField = [pscustomobject][ordered]@{ title = 'Component'; type = 'choice'; value = ''; options = @($componentNames) }
        $at = $fields.Count
        for ($i = 0; $i -lt $fields.Count; $i++) { if ($null -ne $fields[$i] -and "$($fields[$i].title)" -ieq 'App') { $at = $i + 1; break } }
        $config.'item fields' = @($fields | Select-Object -First $at) + @($newField) + @($fields | Select-Object -Skip $at)
        return $config
    }

    if ($Checking) {
        $missing = 0
        foreach ($folder in $folders) {
            $config = Get-ListConfig $folder
            if ($null -eq $config) { Write-Host "components: $folder has no list.json that reads: passed over."; continue }
            $componentField = @(@($config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Component' }) | Select-Object -First 1
            $offered = @(if ($null -ne $componentField) { @($componentField.options) | ForEach-Object { "$_" } })
            foreach ($one in @(Get-ListItems $folder)) {
                $held = "$(Get-ItemValue $one.Document 'Component')".Trim()
                if (-not $held) { Write-Host "no component: $($one.Title)"; $missing++ }
                elseif (@($offered | Where-Object { $_ -ceq $held }).Count -eq 0) { Write-Host "not on the list: $($one.Title) ($held)"; $missing++ }
            }
        }
        if ($missing -eq 0) { Write-Host 'components: ok'; exit 0 }
        Write-Host "components: $missing missing"
        exit 1
    }

    if (-not $From -or -not (Test-Path -LiteralPath $From -PathType Leaf)) { Refuse 'say the data with -From <file.json> (items with "file", "title" and "component"), or -Check.' }
    try {
        $data = Get-Content -LiteralPath $From -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        Refuse 'the data does not read as JSON.'
    }
    $byFile = @{}
    foreach ($entry in @($data.items)) { if ($null -ne $entry -and "$($entry.file)") { $byFile["$($entry.file)".ToLowerInvariant()] = $entry } }
    if ($byFile.Count -eq 0) { Refuse 'the data holds no item (an "items" array of "file", "title" and "component").' }

    $written = 0; $same = 0; $notInData = 0; $differ = @(); $refused = @(); $seen = @{}
    foreach ($folder in $folders) {
        $config = Get-ConfigWithComponent $folder
        if ($null -eq $config) { Write-Host "$folder has no list.json that reads: passed over."; continue }
        $before = Get-ListConfig $folder
        $had = @(@($before.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Component' }).Count -gt 0
        if (-not $had) {
            if ($Write) { Save-ListItem (Join-Path $folder 'list.json') $config }
            Write-Host "$(if ($Write) { 'Field Component added' } else { 'Field Component would be added' }) to $(Join-Path $folder 'list.json')."
        }
        foreach ($one in @(Get-ListItems $folder)) {
            $itemFile = [IO.Path]::GetFileName($one.File)
            $entry = $byFile[$itemFile.ToLowerInvariant()]
            if ($null -eq $entry) { $notInData++; continue }
            $seen[$itemFile.ToLowerInvariant()] = $true
            if ($one.Title -cne "$($entry.title)") { $differ += "$itemFile (item: $($one.Title); data: $($entry.title))"; continue }
            $wanted = "$($entry.component)".Trim()
            $spelled = @($componentNames | Where-Object { $_ -ceq $wanted })
            if ($spelled.Count -ne 1) { $refused += "$itemFile ($wanted)"; continue }
            if ("$(Get-ItemValue $one.Document 'Component')" -ceq $spelled[0]) { $same++; continue }
            $written++
            if ($Write) { Save-ListItem $one.File (Set-ItemValue $one.Document 'Component' $spelled[0] $config) }
        }
    }
    $notFound = @($byFile.Keys | Where-Object { -not $seen.ContainsKey($_) }).Count
    foreach ($line in $differ) { Write-Host "title differs, not written: $line" }
    foreach ($line in $refused) { Write-Host "component not on the list, not written: $line" }
    Write-Host "Components, $(if ($Write) { 'written' } else { 'dry run, nothing written' }): $written $(if ($Write) { 'written' } else { 'to write' }), $same already the same, $notInData not in the data, $notFound in the data but not found, $($differ.Count) with another title, $($refused.Count) with a name not on the list."
    exit 0
}

if (Test-EarlierList $Lists) {
    Refuse 'the priorities list is written in axList''s earlier format, which the scripts no longer read. Open the list in axList and convert it (Enter on the list) first.'
}

# The list's configuration: the fields of its items, in their order (list.json, "item fields").
$listConfig = Get-ListConfig $Lists

$today = (Get-Date).ToString('yyyy-MM-dd')

# The given text as the field's type holds it (AxKit.Core ItemChange, in this script's words and with its words of
# refusal); it refuses and ends the script when the type does not hold it.
function Get-TypedValue($fieldOfList, [string]$given) {
    $spelled = "$($fieldOfList.title)"
    $trimmed = $given.Trim()
    $invariant = [Globalization.CultureInfo]::InvariantCulture
    switch ("$($fieldOfList.type)") {
        'check' {
            if ($trimmed -ieq 'true') { return $true }
            if ($trimmed -ieq 'false') { return $false }
            Refuse "${spelled}: Not true or false: $trimmed."
        }
        'number' {
            if (-not $trimmed) { return '' }
            $number = 0.0
            if ([double]::TryParse($trimmed, [Globalization.NumberStyles]::Float, $invariant, [ref]$number) -and -not [double]::IsNaN($number) -and -not [double]::IsInfinity($number)) {
                if ($number -eq [Math]::Floor($number) -and [Math]::Abs($number) -lt 1e15) { return [long]$number }
                return $number
            }
            Refuse "${spelled}: Not a number: $trimmed."
        }
        'date' {
            $day = [datetime]::MinValue
            if (-not $trimmed -or [datetime]::TryParseExact($trimmed, 'yyyy-MM-dd', $invariant, [Globalization.DateTimeStyles]::None, [ref]$day)) { return $trimmed }
            Refuse "${spelled}: Not a date: $trimmed. A date is written 2027-01-31, or empty for none."
        }
        'datetime' {
            $moment = [datetime]::MinValue
            if (-not $trimmed -or [datetime]::TryParseExact($trimmed, [string[]]@("yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss"), $invariant, [Globalization.DateTimeStyles]::None, [ref]$moment)) { return $trimmed }
            Refuse "${spelled}: Not a date and time: $trimmed. A date and time is written 2027-01-31T14:00, or empty for none."
        }
        'choice' {
            if (-not $trimmed) { return '' }
            $offered = @($fieldOfList.options | Where-Object { $null -ne $_ } | ForEach-Object { "$_" })
            $chosen = @($offered | Where-Object { $_ -ieq $trimmed })
            if ($chosen.Count -ge 1) { return $chosen[0] }
            if ($offered.Count -eq 0) { Refuse "${spelled}: This choice has no options: add them in axJSON." }
            Refuse "${spelled}: $trimmed is not one of its options: $($offered -join ', ')."
        }
        { $_ -in @('text', 'username', 'password', '') } {
            if ($given.Contains("`n") -or $given.Contains("`r")) { Refuse "${spelled}: A text field holds one line." }
            return $given
        }
        default { return $given }
    }
}

# ---- A list for a project's work (docs/axList/SPEC.md section 5a; the maintainer's decision of 2026-12-20): four
# plain fields of list.json, known by their titles. A list without them is written exactly as before. ----
$fieldOrder = 'Order'
$fieldNext = 'Next step'
$fieldWaits = 'Waits on'
$fieldOutcome = 'Outcome'
# The order of the work (the maintainer, 2026-12-25): a choice whose options, in their order, are the stages.
$fieldStage = 'Stage'

# The one option of the field Stage the words name: the option that is the words, case aside, or else the one option
# that holds them (-Stage 3.a names "3.a commands, menus and keys"); words that name none or several are refused.
function Get-StageOption($stageOfList, [string]$given) {
    $words = $given.Trim()
    $offered = @(@($stageOfList.options) | Where-Object { $null -ne $_ } | ForEach-Object { "$_" })
    $same = @($offered | Where-Object { $_ -ieq $words })
    if ($same.Count -ge 1) { return $same[0] }
    $holding = @($offered | Where-Object { $_.IndexOf($words, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
    if ($holding.Count -eq 1) { return $holding[0] }
    if ($holding.Count -eq 0) { Refuse "$($stageOfList.title): no option holds '$words'. Its options: $($offered -join '; ')." }
    Refuse "$($stageOfList.title): '$words' names $($holding.Count) of its options: $($holding -join '; '). Say more of one."
}

# A field of the list's configuration by its title, case aside; $null when the list's items have none.
function Get-ConfigField([string]$named) {
    if ($null -eq $listConfig) { return $null }
    return @($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq $named } | Select-Object -First 1
}

# A field the list must have for an option given; refused with the option's name when it has none.
function Get-NeededField([string]$named, [string]$option) {
    $found = Get-ConfigField $named
    if ($null -eq $found) { Refuse "the list's items have no field '$named' (list.json, ""item fields""), so -$option is not taken here." }
    return $found
}

# The item a link names among the items given, by its file; $null for one that is not there.
function Find-LinkedItem($pool, [string]$fromFile, $link) {
    $target = Resolve-ItemLink $fromFile $link
    if (-not $target) { return $null }
    return @($pool | Where-Object { $_.File -ieq $target }) | Select-Object -First 1
}

# A link field's value from the words of another item's title (the item window's link box takes the title,
# docs/axKit/item-apps.md section 4.2): the one item they name, written as the path from this item's file (IA-D3).
# For Waits on, the item itself and a circle of items waiting on each other are refused. Path is what is written,
# Said the words of the line.
function Get-LinkValue($fieldOfList, [string]$given, [string]$fromFile, [string]$fromTitle) {
    $spelled = "$($fieldOfList.title)"
    $words = $given.Trim()
    if (-not $words) { return [pscustomobject]@{ Path = ''; Said = 'empty' } }
    $pool = @(Get-ListItems $Lists)
    $found = @(Find-ListItems $pool $words)
    if ($found.Count -eq 0) { Refuse ("${spelled}: no item's title holds '$words'." + (Get-NearestTitles $pool $words)) }
    if ($found.Count -gt 1) { Refuse ("${spelled}: " + (Get-SeveralRefusal $found $words)) }
    $target = $found[0]
    if ($spelled -ieq $fieldWaits) {
        if ($target.File -ieq $fromFile) { Refuse "${spelled}: an item does not wait on itself." }
        # The items the chosen one waits on, link after link: reaching this item again would make a circle.
        $chain = @($target.Title)
        $seen = @{}
        $at = $target
        while ($null -ne $at) {
            $seen[$at.File.ToLowerInvariant()] = $true
            $further = Resolve-ItemLink $at.File (Get-ItemValue $at.Document $spelled)
            if (-not $further) { break }
            if ($further -ieq $fromFile) {
                Refuse "${spelled}: a circle: $fromTitle would wait on $($chain -join ', which waits on '), which waits on $fromTitle."
            }
            if ($seen.ContainsKey($further.ToLowerInvariant())) { break }
            $at = @($pool | Where-Object { $_.File -ieq $further }) | Select-Object -First 1
            if ($null -ne $at) { $chain += $at.Title }
        }
    }
    return [pscustomobject]@{ Path = (Get-LinkPath $fromFile $target.File); Said = $target.Title }
}

# Outside reports (docs/axKit/outside-reports.md OR-7.2): an item or a note that names a report is written only when the
# maintainer approved an entry of that report, with his passphrase, that names the item by its title; the approval is
# verified with the key pinned in this repository. Everything else of a report stays in the outside reports list.
. (Join-Path $PSScriptRoot 'approvals.ps1')
function Assert-ApprovedFromOutside([string]$itemTitle, [string[]]$texts) {
    $reports = @()
    foreach ($one in $texts) { $reports += @(Get-ReportNumbers $one) }
    if ($reports.Count -eq 0) { return }
    $repositoryRoot = if ($PinnedFrom) { $PinnedFrom } else { Split-Path $PSScriptRoot -Parent }
    $outsideList = Join-Path (Split-Path $Lists -Parent) 'outside-reports'
    $entries = @(Get-OutsideEntries $outsideList (Get-PinnedApprovalKey $repositoryRoot))
    foreach ($report in ($reports | Select-Object -Unique)) {
        if (-not (Test-ApprovedForItem $entries $report $itemTitle)) {
            Refuse "report $report is outside work: write its entry with tools\outside-report.ps1, and this item follows only once the maintainer has approved an entry that names '$itemTitle' (docs/axKit/outside-reports.md)."
        }
    }
}

# The release named, as the list's own Release field spells it; refused when the list has no such field or value.
function Get-ListRelease {
    $releaseField = @($listConfig.'item fields') | Where-Object { "$($_.title)" -ieq 'Release' } | Select-Object -First 1
    if ($null -eq $releaseField) { Refuse "the list's items have no field 'Release' (list.json, ""item fields"")." }
    $offered = @($releaseField.options)
    $spelled = @($offered | Where-Object { $_ -ieq "$Release".Trim() })
    if ($spelled.Count -ne 1) { Refuse "the release '$Release' is not one of the list's: $($offered -join ', ')." }
    return $spelled[0]
}

# The days from today to a target date, in words: "59 days", "1 day", "today", "3 days past".
function Get-DaysLeft([int]$days) {
    if ($days -eq 0) { return 'today' }
    $count = [Math]::Abs($days)
    $words = if ($count -eq 1) { '1 day' } else { "$count days" }
    if ($days -lt 0) { return "$words past" }
    return $words
}

# ---- The timeline (docs/axList/SPEC.md TK-4.13; the maintainer, 2026-12-03: "start adding time estimates to the items
# in the queue so we can have a sense of when things might push any deadlines past due") ----
# AxList.Core Timeline, in this script's words: ItemScriptTests lays one list by both and holds them to one result.
# Nothing is compared but the estimates, the two settings of the list and the dates: no margin, no weight, no threshold.

$invariantCulture = [Globalization.CultureInfo]::InvariantCulture
$weekDays = @('Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday')

# A number of hours as a value holds it, a number or a text; $null for anything else.
function Get-HoursValue($held) {
    $hours = [decimal]0
    if ($held -isnot [bool] -and [decimal]::TryParse((Get-PlainValue $held).Trim(), [Globalization.NumberStyles]::Float, $invariantCulture, [ref]$hours)) { return $hours }
    return $null
}

# "3 hours", "1 hour", "2.5 hours".
function Get-HoursText([decimal]$hours) {
    if ($hours -eq 1) { return '1 hour' }
    return $hours.ToString('0.############################', $invariantCulture) + ' hours'
}

# "17 days to spare", "1 day to spare", "no day to spare", "1 day late", "9 days late".
function Get-SpareText([int]$days) {
    if ($days -eq 0) { return 'no day to spare' }
    if ($days -eq 1) { return '1 day to spare' }
    if ($days -eq -1) { return '1 day late' }
    if ($days -gt 0) { return "$days days to spare" }
    return "$(-$days) days late"
}

# A detail of the list by its name, case aside (list.json, "details"); $null when it has none.
function Get-ListDetail([string]$named) {
    if ($null -eq $listConfig -or $null -eq $listConfig.details) { return $null }
    $member = @($listConfig.details.PSObject.Properties | Where-Object { $_.Name -ieq $named }) | Select-Object -First 1
    if ($null -eq $member) { return $null }
    return $member.Value
}

# Whether the list's items have an Estimate, a number field: such a list has a timeline.
function Test-ListTimeline {
    if ($null -eq $listConfig) { return $false }
    return @(@($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Estimate' -and "$($_.type)" -eq 'number' }).Count -gt 0
}

# The list's two settings: Hours (null while none is written), Days (the names, every day while none is written) and
# Problem, what of them does not read, the first refusal; with a problem there are no days.
function Get-TimelineSettings {
    $problem = $null
    $hours = $null
    $hoursHeld = Get-ListDetail 'hours a day'
    $hoursText = (Get-PlainValue $hoursHeld).Trim()
    if ($hoursText) {
        $read = Get-HoursValue $hoursHeld
        if ($null -ne $read -and $read -gt 0 -and $read -le 24) { $hours = $read }
        else { $problem = "Hours of work a day, for the timeline: $hoursText is not a number of hours above 0 and at most 24. Type the hours, such as 6 or 2.5, or empty for none" }
    }

    $days = $weekDays
    $daysText = Get-PlainValue (Get-ListDetail 'days worked')
    if ($daysText.Trim()) {
        $named = @()
        foreach ($part in $daysText.Split(',')) {
            $word = $part.Trim()
            $day = @($weekDays | Where-Object { $_ -ieq $word }) | Select-Object -First 1
            if (-not $day) {
                if (-not $problem) {
                    $what = if ($word) { $word } else { 'an empty name' }
                    $problem = "Days worked: $what is not a day of the week. Write the days with commas between them, such as Monday, Tuesday, Wednesday, or empty for every day"
                }
                $named = $weekDays
                break
            }
            $named += $day
        }
        $days = @($weekDays | Where-Object { $named -contains $_ })
    }

    return [pscustomobject]@{ Hours = $hours; Days = $days; Problem = $problem }
}

# The two settings as they stand, for a last line.
function Get-SettingsText($settings) {
    if ($settings.Problem) { return "the timeline's settings do not read: $($settings.Problem)" }
    $daysSaid = if ($settings.Days.Count -eq 7) { 'every day' } else { $settings.Days -join ', ' }
    $hoursSaid = if ($null -eq $settings.Hours) { 'none set, so no day is expected' } else { $settings.Hours.ToString('0.############################', $invariantCulture) }
    return "hours a day: $hoursSaid; days worked: $daysSaid (list.json, ""details"")"
}

# The comparer of axList's order of names (AxKit.Core NaturalOrder: Windows' own StrCmpLogicalW).
function Get-NaturalComparer {
    if (-not ('AxKitItemScript.NaturalOrder' -as [type])) {
        Add-Type -TypeDefinition @'
using System.Collections;
using System.Runtime.InteropServices;
namespace AxKitItemScript
{
    public sealed class NaturalOrder : IComparer
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int StrCmpLogicalW(string first, string second);

        public int Compare(object x, object y) { return StrCmpLogicalW(x as string ?? string.Empty, y as string ?? string.Empty); }
    }
}
'@
    }
    return New-Object AxKitItemScript.NaturalOrder
}

# The open items in the order of work: the list's own order (by name as axList sorts names, then the configuration's
# "order" and "new items", AxList.Core ListOrder), then by Priority, the first option first, those without one last.
# The places are sorted, never the objects (an array of PowerShell's objects may reach .NET as a copy).
function Get-OrderOfWork($open) {
    $items = [object[]]@($open)
    if ($items.Count -lt 2) { return $items }
    $names = [string[]]@($items | ForEach-Object { $one = $_.Title.Trim(); if ($one) { $one } else { [IO.Path]::GetFileNameWithoutExtension($_.File) } })
    $places = [int[]]@(0..($items.Count - 1))
    [Array]::Sort($names, $places, (Get-NaturalComparer))
    $byName = @($places | ForEach-Object { $items[$_] })

    $orderNames = @(@($listConfig.order) | Where-Object { $_ -is [string] })
    if ($orderNames.Count -gt 0) {
        $at = @{}
        foreach ($one in $orderNames) { if (-not $at.ContainsKey($one)) { $at[$one] = $at.Count } }
        $named = @($byName | Where-Object { $at.ContainsKey([IO.Path]::GetFileNameWithoutExtension($_.File)) })
        $others = @($byName | Where-Object { -not $at.ContainsKey([IO.Path]::GetFileNameWithoutExtension($_.File)) })
        if ($named.Count -gt 1) {
            $keys = [int[]]@($named | ForEach-Object { $at[[IO.Path]::GetFileNameWithoutExtension($_.File)] })
            $namedPlaces = [int[]]@(0..($named.Count - 1))
            [Array]::Sort($keys, $namedPlaces)
            $named = @($namedPlaces | ForEach-Object { $named[$_] })
        }
        $byName = if ("$($listConfig.'new items')" -ieq 'top') { @($others) + @($named) } else { @($named) + @($others) }
    }

    $priorityField = @($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Priority' -and "$($_.type)" -eq 'choice' } | Select-Object -First 1
    $options = @(if ($null -ne $priorityField) { @($priorityField.options) | ForEach-Object { "$_" } })
    $rankKeys = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt $byName.Count; $i++) {
        $held = "$(Get-ItemValue $byName[$i].Document 'Priority')"
        $rank = [int]::MaxValue
        for ($o = 0; $o -lt $options.Count; $o++) { if ($options[$o] -ieq $held) { $rank = $o; break } }
        $rankKeys.Add($rank.ToString('D10') + "`t" + $i.ToString('D10'))
    }
    $keys = $rankKeys.ToArray()
    $workPlaces = [int[]]@(0..($byName.Count - 1))
    [Array]::Sort($keys, $workPlaces, [StringComparer]::Ordinal)
    return [object[]]@($workPlaces | ForEach-Object { $byName[$_] })
}

# The open items laid end to end from today in the order of work, each with its estimate, the hours before it and
# through it, the items before it without an estimate, the day expected (with the hours a day set and the settings
# reading) and its Due; Spare is the days from the day expected to the date, below 0 late.
function Get-Timeline($settings) {
    $open = @(Get-ListItems $Lists | Where-Object { -not (Get-ItemValue $_.Document 'Done') })
    $ordered = Get-OrderOfWork $open
    $withDays = ($null -ne $settings.Hours) -and -not $settings.Problem
    $day0 = (Get-Date).Date
    $total = [decimal]0
    $without = 0
    $worked = [decimal]0
    $day = $day0.AddDays(-1)
    $started = $false
    $ended = $false
    $lastDay = [datetime]::MaxValue.Date
    $laid = New-Object System.Collections.Generic.List[object]
    foreach ($one in $ordered) {
        $before = $total
        $withoutBefore = $without
        $estimate = Get-HoursValue (Get-ItemValue $one.Document 'Estimate')
        if ($null -ne $estimate -and $estimate -ge 0) { $total += $estimate } else { $estimate = $null; $without++ }
        $expected = $null
        if ($withDays) {
            # The calendar's last day ends the days: more hours than fit before it have no day.
            while (-not $ended -and (-not $started -or $worked -lt $total)) {
                if ($day -ge $lastDay) { $ended = $true; break }
                $day = $day.AddDays(1)
                if ($settings.Days -contains $day.DayOfWeek.ToString()) { $worked += $settings.Hours }
                $started = $true
            }
            if ($started -and $worked -ge $total) { $expected = $day }
        }

        $held = Get-ItemValue $one.Document 'Due'
        $dueText = if ($held -is [datetime]) { $held.ToString('yyyy-MM-dd', $invariantCulture) } else { "$held".Trim() }
        if ($dueText.Length -gt 10) { $dueText = $dueText.Substring(0, 10) }
        $due = [datetime]::MinValue
        $hasDue = [datetime]::TryParseExact($dueText, 'yyyy-MM-dd', $invariantCulture, [Globalization.DateTimeStyles]::None, [ref]$due)
        $spare = $null
        if ($hasDue -and $null -ne $expected) { $spare = [int]($due.Date - $expected).TotalDays }
        $laid.Add([pscustomobject]@{ Item = $one; Estimate = $estimate; Before = $before; Through = $total; WithoutBefore = $withoutBefore; Expected = $expected; Due = $(if ($hasDue) { $due.Date } else { $null }); Spare = $spare })
    }
    return , $laid.ToArray()
}

# The words of a dated item's place: "expected 2027-01-14, 17 days to spare"; empty without a day expected.
function Get-ExpectedText($place) {
    if ($null -eq $place -or $null -eq $place.Expected) { return '' }
    $text = "expected $($place.Expected.ToString('yyyy-MM-dd', $invariantCulture))"
    if ($null -ne $place.Spare) { $text += ", $(Get-SpareText $place.Spare)" }
    return $text
}

# ---- query: a query over a list of items (docs/axKit/item-query.md; the maintainer, 2026-12-21: "a simple json in flat
# files query language"). AxKit.Core ItemQuery, in this script's words: ItemScriptTests runs both over one list and
# holds them to one result, refusals word for word. It changes nothing. A text is plain text, never a pattern. ----

function Stop-Query([string]$why) {
    Write-Host "Not run: $why"
    exit 1
}

function Test-QuerySame([string]$first, [string]$second) {
    return [string]::Equals($first, $second, [StringComparison]::OrdinalIgnoreCase)
}

function Test-QueryJoiner([string]$word) {
    return (Test-QuerySame $word 'and') -or (Test-QuerySame $word 'or')
}

function Test-QueryComparisonWord([string]$word) {
    foreach ($one in @('is', 'has', 'before', 'after', 'below', 'above')) { if (Test-QuerySame $word $one) { return $true } }
    return $false
}

# The text split at a character that stands outside double quotes; $null when a double quote is not closed.
function Get-QuerySplit([string]$line, [char]$separator) {
    $parts = New-Object System.Collections.Generic.List[string]
    $quoted = $false
    $start = 0
    for ($i = 0; $i -lt $line.Length; $i++) {
        if ($line[$i] -ceq [char]'"') { $quoted = -not $quoted }
        elseif ($line[$i] -ceq $separator -and -not $quoted) { $parts.Add($line.Substring($start, $i - $start)); $start = $i + 1 }
    }
    if ($quoted) { return $null }
    $parts.Add($line.Substring($start))
    return , $parts.ToArray()
}

# The words of a part: the runs between blanks outside double quotes, each quote kept in its word.
function Get-QueryWords([string]$part) {
    $found = New-Object System.Collections.Generic.List[string]
    $word = New-Object System.Text.StringBuilder
    $quoted = $false
    foreach ($character in $part.ToCharArray()) {
        if ($character -ceq [char]'"') { $quoted = -not $quoted }
        if (-not $quoted -and [char]::IsWhiteSpace($character)) {
            if ($word.Length -gt 0) { $found.Add($word.ToString()); [void]$word.Clear() }
            continue
        }
        [void]$word.Append($character)
    }
    if ($word.Length -gt 0) { $found.Add($word.ToString()) }
    return , $found.ToArray()
}

# The fields a query names (AxKit.Core ListConfig's reading of "item fields"): the Title, then each field of the list's
# configuration that is an object with a title, neither Title nor schema nor a second of its title; no type is text.
function Get-QueryFields($config) {
    $fields = @([pscustomobject]@{ Title = 'Title'; Type = 'text'; Options = @() })
    $entries = $config.PSObject.Properties['item fields']
    if ($null -eq $entries -or $entries.Value -isnot [array]) { return , $fields }
    foreach ($entry in $entries.Value) {
        if ($entry -isnot [pscustomobject]) { continue }
        $titleOf = $entry.PSObject.Properties['title']
        if ($null -eq $titleOf -or $titleOf.Value -isnot [string] -or -not $titleOf.Value.Trim()) { continue }
        $spelled = $titleOf.Value.Trim()
        if ((Test-QuerySame $spelled 'Title') -or (Test-QuerySame $spelled 'schema')) { continue }
        if (@($fields | Where-Object { Test-QuerySame $_.Title $spelled }).Count -gt 0) { continue }
        $typeOf = $entry.PSObject.Properties['type']
        $typeName = if ($null -ne $typeOf -and $typeOf.Value -is [string] -and $typeOf.Value.Trim()) { $typeOf.Value.Trim() } else { 'text' }
        $optionsOf = $entry.PSObject.Properties['options']
        $offered = @(if ($null -ne $optionsOf -and $optionsOf.Value -is [array]) { $optionsOf.Value | Where-Object { $_ -is [string] } })
        $fields += [pscustomobject]@{ Title = $spelled; Type = $typeName; Options = $offered }
    }
    return , $fields
}

function Get-QueryNoField([string]$named, $fields) {
    return "$named is not a field of this list; its fields: $(@($fields | ForEach-Object { $_.Title }) -join ', ')."
}

# A field's title as a query writes it: a full stop written twice, one blank between its words.
function Get-QueryTitleKey([string]$spelled) {
    return (Get-QueryWords $spelled.Replace('.', '..')) -join ' '
}

# The comparisons a type takes; $null as the type is a level below a field, compared as text.
function Get-QueryComparisons($typeName) {
    if ($typeName -ceq 'check') { return , @('Is') }
    if ($typeName -ceq 'choice') { return , @('Is', 'IsNot', 'IsEmpty', 'IsNotEmpty') }
    if ($typeName -ceq 'number') { return , @('Is', 'Below', 'Above', 'IsEmpty', 'IsNotEmpty') }
    if ($typeName -ceq 'date' -or $typeName -ceq 'datetime') { return , @('Is', 'Before', 'After', 'IsEmpty', 'IsNotEmpty') }
    if ($typeName -ceq 'longtext' -or $typeName -ceq 'link') { return , @('Has', 'HasNo', 'IsEmpty', 'IsNotEmpty') }
    if ($typeName -ceq 'password') { return , @() }
    return , @('Is', 'IsNot', 'Has', 'HasNo', 'IsEmpty', 'IsNotEmpty')
}

function Get-QuerySaid([string]$comparison) {
    switch ($comparison) {
        'Is' { return 'is' }
        'IsNot' { return 'is not' }
        'Has' { return 'has' }
        'HasNo' { return 'has no' }
        'Before' { return 'before' }
        'After' { return 'after' }
        'Below' { return 'below' }
        'Above' { return 'above' }
        'IsEmpty' { return 'is empty' }
    }
    return 'is not empty'
}

function Get-QueryTypeSaid($typeName) {
    if ($null -eq $typeName) { return 'a level below a field' }
    if ($typeName -ceq 'password') { return 'a password' }
    if (@('text', 'longtext', 'number', 'date', 'datetime', 'check', 'choice', 'link', 'username') -cnotcontains $typeName) { return 'a text' }
    if ($typeName -ceq 'longtext') { return 'a long text' }
    if ($typeName -ceq 'datetime') { return 'a date and time' }
    if ($typeName -ceq 'username') { return 'a user name' }
    return "a $typeName"
}

function Get-QueryTakesSaid($typeName) {
    if ($typeName -ceq 'check') { return 'is true and is false' }
    $said = @((Get-QueryComparisons $typeName) | ForEach-Object { Get-QuerySaid $_ })
    if ($said.Count -eq 0) { return 'nothing: it is never compared' }
    if ($said.Count -eq 1) { return $said[0] }
    return ($said[0..($said.Count - 2)] -join ', ') + ' and ' + $said[$said.Count - 1]
}

$queryDateRule = 'A date in a query is 2027-01-31, today, or +3 or -3 for days from today.'

# A date as a query writes it: 2027-01-31, today, or +3 and -3, days from today; $null for anything else.
function Get-QueryDate([string]$given, [datetime]$day0) {
    if (Test-QuerySame $given 'today') { return $day0 }
    $days = 0
    if ($given.Length -gt 1 -and ($given[0] -ceq [char]'+' -or $given[0] -ceq [char]'-') -and [int]::TryParse($given.Substring(1), [Globalization.NumberStyles]::None, $invariantCulture, [ref]$days) -and $days -le 36500) {
        if ($given[0] -ceq [char]'+') { return $day0.AddDays($days) }
        return $day0.AddDays(-$days)
    }
    $day = [datetime]::MinValue
    if ([datetime]::TryParseExact($given, 'yyyy-MM-dd', $invariantCulture, [Globalization.DateTimeStyles]::None, [ref]$day)) { return $day }
    return $null
}

# The comparison at a word and the value after it, checked against the field's type; refused in one sentence.
function Read-QueryCompared($partWords, [int]$at, $fieldOf, $levels, [datetime]$day0) {
    $below = @(if ($levels.Count -gt 1) { $levels[1..($levels.Count - 1)] })
    $key = $fieldOf.Title.Replace('.', '..')
    foreach ($level in $below) { $key += '.' + $level.Replace('.', '..') }
    $count = $partWords.Count
    $word1 = if ($at + 1 -lt $count) { $partWords[$at + 1] } else { '' }
    $word2 = if ($at + 2 -lt $count) { $partWords[$at + 2] } else { '' }
    $ends2 = ($at + 2 -ge $count) -or (Test-QueryJoiner $partWords[$at + 2])
    $ends3 = ($at + 3 -ge $count) -or (Test-QueryJoiner $partWords[$at + 3])
    if (Test-QuerySame $partWords[$at] 'is') {
        if ((Test-QuerySame $word1 'not') -and (Test-QuerySame $word2 'empty') -and $ends3) { $comparison = 'IsNotEmpty'; $valueAt = $at + 3 }
        elseif (Test-QuerySame $word1 'not') { $comparison = 'IsNot'; $valueAt = $at + 2 }
        elseif ((Test-QuerySame $word1 'empty') -and $ends2) { $comparison = 'IsEmpty'; $valueAt = $at + 2 }
        else { $comparison = 'Is'; $valueAt = $at + 1 }
    } elseif (Test-QuerySame $partWords[$at] 'has') {
        if (Test-QuerySame $word1 'no') { $comparison = 'HasNo'; $valueAt = $at + 2 } else { $comparison = 'Has'; $valueAt = $at + 1 }
    } else {
        $comparison = switch ($partWords[$at].ToLowerInvariant()) { 'before' { 'Before' } 'after' { 'After' } 'below' { 'Below' } default { 'Above' } }
        $valueAt = $at + 1
    }

    $after = $valueAt
    while ($after -lt $count -and -not (Test-QueryJoiner $partWords[$after])) { $after++ }
    $valueWords = @(if ($after -gt $valueAt) { $partWords[$valueAt..($after - 1)] })

    # A choice's option that starts with Not ("Outcome is Not a fault") is read whole first.
    if ($below.Count -eq 0 -and $fieldOf.Type -ceq 'choice' -and $comparison -eq 'IsNot') {
        $wholeWords = @(if ($after -gt $at + 1) { $partWords[($at + 1)..($after - 1)] })
        if (@($fieldOf.Options | Where-Object { Test-QuerySame $_ ($wholeWords -join ' ') }).Count -gt 0) { $comparison = 'Is'; $valueWords = $wholeWords }
    }

    $typeName = if ($below.Count -gt 0) { $null } else { $fieldOf.Type }
    if ((Get-QueryComparisons $typeName) -notcontains $comparison) { Stop-Query "$key is $(Get-QueryTypeSaid $typeName): it takes $(Get-QueryTakesSaid $typeName)." }
    $condition = [pscustomobject]@{ Key = $key; Field = $fieldOf; Levels = $below; Comparison = $comparison; Given = ''; Number = $null; Moment = $null; DayOnly = $false }
    if ($comparison -eq 'IsEmpty' -or $comparison -eq 'IsNotEmpty') { return [pscustomobject]@{ Condition = $condition; Next = $after } }

    if ($valueWords.Count -eq 0) { Stop-Query "$key $(Get-QuerySaid $comparison): the value is missing." }
    $first = $valueWords[0]
    if ($valueWords.Count -eq 1 -and $first.Length -ge 2 -and $first[0] -ceq [char]'"' -and $first[$first.Length - 1] -ceq [char]'"') {
        $given = $first.Substring(1, $first.Length - 2).Replace('""', '"')
        if ($given.Length -eq 0) { Stop-Query "${key}: the value is empty; for a field with no value write $key is empty." }
    } elseif (@($valueWords | Where-Object { $_.Contains('"') }).Count -gt 0) {
        Stop-Query "${key}: a value in double quotes stands alone, with a double quote inside it written twice."
    } else {
        $given = $valueWords -join ' '
    }

    if ($typeName -ceq 'check') {
        if (-not (Test-QuerySame $given 'true') -and -not (Test-QuerySame $given 'false')) { Stop-Query "${key}: Not true or false: $given." }
        $given = $given.ToLowerInvariant()
    } elseif ($typeName -ceq 'choice') {
        $option = @($fieldOf.Options | Where-Object { Test-QuerySame $_ $given.Trim() }) | Select-Object -First 1
        if ($null -eq $option) {
            if (@($fieldOf.Options).Count -eq 0) { Stop-Query "${key}: This choice has no options: add them in axJSON." }
            Stop-Query "${key}: $given is not one of its options: $(@($fieldOf.Options) -join ', ')."
        }
        $given = $option
    } elseif ($typeName -ceq 'number') {
        $read = 0.0
        if (-not [double]::TryParse($given, [Globalization.NumberStyles]::Float, $invariantCulture, [ref]$read) -or [double]::IsNaN($read) -or [double]::IsInfinity($read)) { Stop-Query "${key}: Not a number: $given." }
        $condition.Number = $read
    } elseif ($typeName -ceq 'date') {
        $day = Get-QueryDate $given $day0
        if ($null -eq $day) { Stop-Query "${key}: Not a date: $given. $queryDateRule" }
        $condition.Moment = $day
        $condition.DayOnly = $true
    } elseif ($typeName -ceq 'datetime') {
        $day = Get-QueryDate $given $day0
        $exact = [datetime]::MinValue
        if ($null -ne $day) { $condition.Moment = $day; $condition.DayOnly = $true }
        elseif ([datetime]::TryParseExact($given, "yyyy-MM-dd'T'HH:mm", $invariantCulture, [Globalization.DateTimeStyles]::None, [ref]$exact)) { $condition.Moment = $exact }
        else { Stop-Query "${key}: Not a date and time: $given. A date and time in a query is 2027-01-31T14:00, or a date. $queryDateRule" }
    }
    $condition.Given = $given
    return [pscustomobject]@{ Condition = $condition; Next = $after }
}

# The condition that starts at a word: its key is the words before the first comparison word after which they name a
# field; then the comparison and the value up to the next and or or.
function Read-QueryCondition($partWords, [int]$start, $fields, [datetime]$day0) {
    $end = $start
    while ($end -lt $partWords.Count -and -not ($end -gt $start -and (Test-QueryJoiner $partWords[$end]))) { $end++ }
    $firstComparison = -1
    for ($at = $start + 1; $at -lt $partWords.Count; $at++) {
        if (-not (Test-QueryComparisonWord $partWords[$at])) { continue }
        if ($firstComparison -lt 0) { $firstComparison = $at }
        $levels = Get-KeyLevels (@($partWords[$start..($at - 1)]) -join ' ')
        if ($null -eq $levels) { continue }
        $fieldOf = @($fields | Where-Object { Test-QuerySame ((Get-QueryWords $_.Title) -join ' ') $levels[0] }) | Select-Object -First 1
        if ($null -eq $fieldOf) { continue }
        return Read-QueryCompared $partWords $at $fieldOf $levels $day0
    }
    if ($firstComparison -ge 0) {
        $key = @($partWords[$start..($firstComparison - 1)]) -join ' '
        $levels = Get-KeyLevels $key
        if ($null -ne $levels) { Stop-Query (Get-QueryNoField $levels[0] $fields) }
        Stop-Query "${key}: A key is a field's title, with a full stop before each level below it; a full stop in a title is written twice."
    }
    Stop-Query "$(@($partWords[$start..($end - 1)]) -join ' '): no comparison in it; a condition is a field, a comparison and a value, such as Release is 6.1."
}

# The conditions of the part, joined all by and or all by or.
function Read-QueryConditions($partWords, $fields, [datetime]$day0) {
    $conditions = @()
    $joiner = $null
    $at = 0
    while ($true) {
        if (Test-QueryJoiner $partWords[$at]) { Stop-Query "A condition is missing before $($partWords[$at])." }
        $read = Read-QueryCondition $partWords $at $fields $day0
        $conditions += $read.Condition
        $at = $read.Next
        if ($at -ge $partWords.Count) { break }
        if ($null -ne $joiner -and -not (Test-QuerySame $joiner $partWords[$at])) { Stop-Query 'A query joins its conditions all with and or all with or, never both.' }
        $joiner = $partWords[$at].ToLowerInvariant()
        $at++
        if ($at -ge $partWords.Count) { Stop-Query "The query ends with ${joiner}: a condition is missing after it." }
    }
    return [pscustomobject]@{ Conditions = $conditions; Any = ($joiner -eq 'or') }
}

# The fields after by, with commas between them, each with descending after it or not.
function Read-QueryOrder([string]$rest, $fields) {
    $keys = @()
    foreach ($raw in $rest.Split(',')) {
        $keyWords = Get-QueryWords $raw
        if ($keyWords.Count -eq 0) { Stop-Query 'by: name the fields to order by, with commas between them, such as by Order, Title.' }
        $descending = $keyWords.Count -gt 1 -and (Test-QuerySame $keyWords[$keyWords.Count - 1] 'descending')
        $named = if ($descending) { @($keyWords[0..($keyWords.Count - 2)]) -join ' ' } else { $keyWords -join ' ' }
        $fieldOf = @($fields | Where-Object { Test-QuerySame (Get-QueryTitleKey $_.Title) $named }) | Select-Object -First 1
        if ($null -eq $fieldOf) { Stop-Query (Get-QueryNoField $named $fields) }
        if ($fieldOf.Type -ceq 'password') { Stop-Query "$($fieldOf.Title.Replace('.', '..')) is a password: it is never compared or ordered by." }
        $keys += [pscustomobject]@{ Field = $fieldOf; Descending = $descending }
    }
    return , $keys
}

# The query in a line of text, read against the list's fields; refused in one sentence.
function Read-Query([string]$line, $fields, [datetime]$day0) {
    if (-not $line.Trim()) { Stop-Query 'The query is empty: write a condition, such as Release is 6.1, or open for every open item.' }
    $parts = Get-QuerySplit $line ';'
    if ($null -eq $parts) { Stop-Query 'A double quote is not closed: a value in double quotes stands alone, with a double quote inside it written twice.' }
    $parsed = [pscustomobject]@{ Conditions = @(); Any = $false; Only = ''; Order = @(); CountOnly = $false }
    $conditionsSaid = $false
    $scopeSaid = $false
    $orderSaid = $false
    foreach ($raw in $parts) {
        $part = $raw.Trim()
        if ($part.Length -eq 0) { Stop-Query 'A part between semicolons is empty: write a part there, or take the semicolon away.' }
        $partWords = Get-QueryWords $part
        $first = $partWords[0]
        if ($partWords.Count -eq 1 -and ((Test-QuerySame $first 'open') -or (Test-QuerySame $first 'closed'))) {
            if ($scopeSaid) { Stop-Query 'The query says open or closed once.' }
            $scopeSaid = $true
            $parsed.Only = $first.ToLowerInvariant()
            continue
        }
        if ($partWords.Count -eq 1 -and (Test-QuerySame $first 'count')) {
            if ($parsed.CountOnly) { Stop-Query 'The query says count once.' }
            $parsed.CountOnly = $true
            continue
        }
        if (Test-QuerySame $first 'by') {
            if ($orderSaid) { Stop-Query 'The query says by once: name every field to order by in it, with commas between them.' }
            $orderSaid = $true
            $parsed.Order = Read-QueryOrder $part.Substring($first.Length) $fields
            continue
        }
        if ($conditionsSaid) { Stop-Query 'The query has one part of conditions: join them with and, or with or, in that one part.' }
        $conditionsSaid = $true
        $read = Read-QueryConditions $partWords $fields $day0
        $parsed.Conditions = $read.Conditions
        $parsed.Any = $read.Any
    }
    return $parsed
}

# The value a field or a level below it reads: the item's value, or the type's empty value where the file holds none.
function Get-QueryValueOf($fieldOf, $below, $document) {
    $member = $document.PSObject.Properties[$fieldOf.Title]
    if ($null -ne $member) { $node = $member.Value } elseif ($fieldOf.Type -ceq 'check') { $node = $false } else { $node = '' }
    foreach ($level in $below) {
        $inner = if ($node -is [pscustomobject]) { $node.PSObject.Properties[$level] } else { $null }
        $node = if ($null -ne $inner) { $inner.Value } else { $null }
    }
    return , $node
}

# A number as a value holds it: a JSON number, or a text that is one; $null for anything else.
function Get-QueryNumber($held) {
    if ($held -is [string]) {
        $read = 0.0
        if ([double]::TryParse($held.Trim(), [Globalization.NumberStyles]::Float, $invariantCulture, [ref]$read) -and -not [double]::IsNaN($read) -and -not [double]::IsInfinity($read)) { return $read }
        return $null
    }
    if ($held -is [int] -or $held -is [long] -or $held -is [decimal] -or $held -is [double]) { return [double]$held }
    return $null
}

# A date's day, or a date and time's moment (a date alone is its midnight); $null when the value is neither.
function Get-QueryMoment([string]$typeName, $held) {
    if ($held -isnot [string]) { return $null }
    $moment = [datetime]::MinValue
    if ($typeName -ceq 'datetime' -and [datetime]::TryParseExact($held, [string[]]@("yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss"), $invariantCulture, [Globalization.DateTimeStyles]::None, [ref]$moment)) { return $moment }
    if ([datetime]::TryParseExact($held, 'yyyy-MM-dd', $invariantCulture, [Globalization.DateTimeStyles]::None, [ref]$moment)) { return $moment }
    return $null
}

function Test-QueryHolds($condition, $document) {
    $node = Get-QueryValueOf $condition.Field $condition.Levels $document
    $plain = Get-PlainValue $node
    $typeName = if (@($condition.Levels).Count -gt 0) { 'text' } else { $condition.Field.Type }
    if ($condition.Comparison -eq 'IsEmpty') { return $plain.Trim().Length -eq 0 }
    if ($condition.Comparison -eq 'IsNotEmpty') { return $plain.Trim().Length -gt 0 }
    if ($typeName -ceq 'check') { return (($node -is [bool]) -and $node) -eq ($condition.Given -eq 'true') }
    if ($typeName -ceq 'number') {
        $held = Get-QueryNumber $node
        if ($null -eq $held) { return $false }
        if ($condition.Comparison -eq 'Below') { return $held -lt $condition.Number }
        if ($condition.Comparison -eq 'Above') { return $held -gt $condition.Number }
        return $held -eq $condition.Number
    }
    if ($typeName -ceq 'date' -or $typeName -ceq 'datetime') {
        $moment = Get-QueryMoment $typeName $node
        if ($null -eq $moment -or $null -eq $condition.Moment) { return $false }
        $compared = if ($condition.DayOnly) { $moment.Date.CompareTo($condition.Moment.Date) } else { $moment.CompareTo($condition.Moment) }
        # The day or the moment itself included, as the smart lists do (IQ-6.2).
        if ($condition.Comparison -eq 'Before') { return $compared -le 0 }
        if ($condition.Comparison -eq 'After') { return $compared -ge 0 }
        return $compared -eq 0
    }
    $holds = if ($condition.Comparison -eq 'Has' -or $condition.Comparison -eq 'HasNo') { $plain.IndexOf($condition.Given, [StringComparison]::OrdinalIgnoreCase) -ge 0 } else { Test-QuerySame $plain.Trim() $condition.Given.Trim() }
    if ($condition.Comparison -eq 'IsNot' -or $condition.Comparison -eq 'HasNo') { return -not $holds }
    return $holds
}

# What an item is ordered by for a field: Missing for an empty value or one not of the type; a Number, or Words.
function Get-QuerySortKey($fieldOf, $document) {
    $node = Get-QueryValueOf $fieldOf @() $document
    $plain = (Get-PlainValue $node).Trim()
    if ($fieldOf.Type -ceq 'check') { return [pscustomobject]@{ Missing = $false; Number = $(if ($node -is [bool] -and $node) { 1.0 } else { 0.0 }); Words = $null } }
    if ($fieldOf.Type -ceq 'choice') {
        if ($plain.Length -eq 0) { return [pscustomobject]@{ Missing = $true; Number = 0.0; Words = $null } }
        $offered = @($fieldOf.Options)
        $place = $offered.Count
        for ($o = 0; $o -lt $offered.Count; $o++) { if (Test-QuerySame $offered[$o] $plain) { $place = $o; break } }
        return [pscustomobject]@{ Missing = $false; Number = [double]$place; Words = $null }
    }
    if ($fieldOf.Type -ceq 'number') {
        $held = Get-QueryNumber $node
        return [pscustomobject]@{ Missing = ($null -eq $held); Number = $(if ($null -ne $held) { $held } else { 0.0 }); Words = $null }
    }
    if ($fieldOf.Type -ceq 'date' -or $fieldOf.Type -ceq 'datetime') {
        $moment = Get-QueryMoment $fieldOf.Type $node
        return [pscustomobject]@{ Missing = ($null -eq $moment); Number = $(if ($null -ne $moment) { [double]$moment.Ticks } else { 0.0 }); Words = $null }
    }
    return [pscustomobject]@{ Missing = ($plain.Length -eq 0); Number = 0.0; Words = $(if ($plain.Length -gt 0) { $plain } else { $null }) }
}

# The items of one folder: every .json file in it but list.json, a name that starts with a full stop and a hidden or
# system file; one that does not read as an item is counted and passed over. Closed: in an archive, or Done true.
function Read-QueryFolder([string]$folder, [bool]$closedAll) {
    $found = New-Object System.Collections.Generic.List[object]
    $notRead = 0
    foreach ($file in @(Get-ChildItem -LiteralPath $folder -Filter '*.json' -File -Force)) {
        if ((Test-QuerySame $file.Name 'list.json') -or $file.Name.StartsWith('.') -or ($file.Attributes -band ([IO.FileAttributes]::Hidden -bor [IO.FileAttributes]::System))) { continue }
        $document = $null
        try { $document = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json } catch { $document = $null }
        $schemaOf = if ($document -is [pscustomobject]) { @($document.PSObject.Properties | Where-Object { $_.Name -ceq 'schema' }) | Select-Object -First 1 } else { $null }
        if ($null -eq $schemaOf -or $schemaOf.Value -isnot [string] -or -not $schemaOf.Value.Trim()) { $notRead++; continue }
        $doneOf = $document.PSObject.Properties['Done']
        $isClosed = $closedAll -or ($null -ne $doneOf -and $doneOf.Value -is [bool] -and $doneOf.Value)
        $titleOf = $document.PSObject.Properties['Title']
        $shown = if ($null -ne $titleOf -and $titleOf.Value -is [string] -and $titleOf.Value.Trim()) { $titleOf.Value } else { $file.BaseName }
        $found.Add([pscustomobject]@{ Path = $file.FullName; Document = $document; Closed = $isClosed; Shown = $shown; Keys = @() })
    }
    return [pscustomobject]@{ Items = $found; NotRead = $notRead }
}

# The items of the Archive itself that are of one list (IQ-2.1, ItemQuery.ReadNaming): each kept, closed, when its
# "schema", a path from its own folder, names the list's list.json; a file that does not read, or names another, is of
# no list here and is neither read nor counted.
function Read-QueryNaming([string]$folder, [string]$configFile) {
    $found = New-Object System.Collections.Generic.List[object]
    $wantedConfig = [IO.Path]::GetFullPath($configFile)
    foreach ($file in @(Get-ChildItem -LiteralPath $folder -Filter '*.json' -File -Force)) {
        if ((Test-QuerySame $file.Name 'list.json') -or $file.Name.StartsWith('.') -or ($file.Attributes -band ([IO.FileAttributes]::Hidden -bor [IO.FileAttributes]::System))) { continue }
        $document = $null
        try { $document = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json } catch { $document = $null }
        $schemaOf = if ($document -is [pscustomobject]) { @($document.PSObject.Properties | Where-Object { $_.Name -ceq 'schema' }) | Select-Object -First 1 } else { $null }
        if ($null -eq $schemaOf -or $schemaOf.Value -isnot [string] -or -not $schemaOf.Value.Trim()) { continue }
        $relative = $schemaOf.Value.Trim().Replace('/', '\')
        if ([IO.Path]::IsPathRooted($relative) -or $relative.Contains(':')) { continue }
        $named = [IO.Path]::GetFullPath([IO.Path]::Combine($file.DirectoryName, $relative))
        if (-not $named.Equals($wantedConfig, [StringComparison]::OrdinalIgnoreCase)) { continue }
        $titleOf = $document.PSObject.Properties['Title']
        $shown = if ($null -ne $titleOf -and $titleOf.Value -is [string] -and $titleOf.Value.Trim()) { $titleOf.Value } else { $file.BaseName }
        $found.Add([pscustomobject]@{ Path = $file.FullName; Document = $document; Closed = $true; Shown = $shown; Keys = @() })
    }
    return $found
}

function Test-QueryArchive([string]$full) {
    $parent = [IO.Path]::GetDirectoryName($full)
    return (Test-QuerySame ([IO.Path]::GetFileName($full)) 'Archive') -or ($null -ne $parent -and (Test-QuerySame ([IO.Path]::GetFileName($parent)) 'Archive'))
}

function Compare-QueryItems($parsed, $first, $second, $natural) {
    if (@($parsed.Order).Count -eq 0 -and $first.Closed -ne $second.Closed) { if ($first.Closed) { return 1 } else { return -1 } }
    for ($k = 0; $k -lt @($parsed.Order).Count; $k++) {
        $one = $first.Keys[$k]
        $other = $second.Keys[$k]
        if ($one.Missing -ne $other.Missing) { if ($one.Missing) { return 1 } else { return -1 } }
        if ($one.Missing) { continue }
        $compared = if ($null -eq $one.Words) { $one.Number.CompareTo($other.Number) } else { $natural.Compare($one.Words, $other.Words) }
        if ($compared -ne 0) { if ($parsed.Order[$k].Descending) { return -$compared } else { return $compared } }
    }
    $byTitle = $natural.Compare($first.Shown, $second.Shown)
    if ($byTitle -ne 0) { return $byTitle }
    return [string]::Compare($first.Path, $second.Path, [StringComparison]::OrdinalIgnoreCase)
}

# An item's line: open or closed, each field the query names once with the item's value (the Title and a long text
# left out), then the title.
function Get-QueryLine($parsed, $one) {
    $parts = @($(if ($one.Closed) { 'closed' } else { 'open' }))
    $said = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $shownFields = @()
    foreach ($condition in $parsed.Conditions) { $shownFields += [pscustomobject]@{ Key = $condition.Key; Field = $condition.Field; Levels = @($condition.Levels) } }
    foreach ($orderKey in $parsed.Order) { $shownFields += [pscustomobject]@{ Key = $orderKey.Field.Title.Replace('.', '..'); Field = $orderKey.Field; Levels = @() } }
    foreach ($shownField in $shownFields) {
        if ((Test-QuerySame $shownField.Field.Title 'Title') -or (@($shownField.Levels).Count -eq 0 -and $shownField.Field.Type -ceq 'longtext') -or -not $said.Add($shownField.Key)) { continue }
        $plain = (Get-PlainValue (Get-QueryValueOf $shownField.Field $shownField.Levels $one.Document)).Replace("`r`n", ' ').Replace("`r", ' ').Replace("`n", ' ').Trim()
        $parts += "$($shownField.Key) $(if ($plain.Length -eq 0) { 'empty' } else { $plain })"
    }
    return "$($parts -join ', '): $($one.Shown)"
}

# The query run over the list's folder and its own folder under Archive, each file once; the lines it prints.
function Invoke-ItemQuery([string]$line, [string]$folder) {
    $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($folder)
    if ($full.Length -gt 3 -and ($full.EndsWith('\') -or $full.EndsWith('/'))) { $full = $full.Substring(0, $full.Length - 1) }
    if (-not (Test-Path -LiteralPath $full -PathType Container)) { Stop-Query 'The list''s folder is not there.' }
    if (-not (Test-Path -LiteralPath (Join-Path $full 'list.json') -PathType Leaf)) { Stop-Query 'The folder has no list.json, so the fields of its items are not known.' }
    $config = Get-ListConfig $full
    if ($null -eq $config -or $config -isnot [pscustomobject]) { Stop-Query 'The list''s list.json does not read as a list''s configuration (format axkit-list 2), so the fields of its items are not known.' }
    $parsed = Read-Query $line (Get-QueryFields $config) (Get-Date).Date

    $own = Read-QueryFolder $full (Test-QueryArchive $full)
    $every = New-Object System.Collections.Generic.List[object]
    $every.AddRange([object[]]$own.Items.ToArray())
    $notRead = $own.NotRead
    $parent = [IO.Path]::GetDirectoryName($full)
    if ($null -ne $parent -and -not (Test-QueryArchive $full)) {
        $archive = Join-Path (Join-Path $parent 'Archive') ([IO.Path]::GetFileName($full))
        if (Test-Path -LiteralPath $archive -PathType Container) {
            $closedHalf = Read-QueryFolder $archive $true
            $every.AddRange([object[]]$closedHalf.Items.ToArray())
            $notRead += $closedHalf.NotRead
        }
        # The Archive itself, where axList put an archived item before 2026-12-22: its items that name this list.
        $topArchive = Join-Path $parent 'Archive'
        if (Test-Path -LiteralPath $topArchive -PathType Container) {
            $named = @(Read-QueryNaming $topArchive (Join-Path $full 'list.json'))
            if ($named.Count -gt 0) { $every.AddRange([object[]]$named) }
        }
    }

    $matched = New-Object System.Collections.Generic.List[object]
    foreach ($one in $every) {
        if ($parsed.Only -eq 'open' -and $one.Closed) { continue }
        if ($parsed.Only -eq 'closed' -and -not $one.Closed) { continue }
        $conditions = @($parsed.Conditions)
        if ($conditions.Count -gt 0) {
            $held = @($conditions | ForEach-Object { Test-QueryHolds $_ $one.Document })
            if ($parsed.Any -and $held -notcontains $true) { continue }
            if (-not $parsed.Any -and $held -contains $false) { continue }
        }
        $one.Keys = @(@($parsed.Order) | ForEach-Object { Get-QuerySortKey $_.Field $one.Document })
        $matched.Add($one)
    }
    $natural = Get-NaturalComparer
    $matched.Sort([Comparison[object]] { param($x, $y) Compare-QueryItems $parsed $x $y $natural })

    $lines = New-Object System.Collections.Generic.List[string]
    if (-not $parsed.CountOnly) { foreach ($one in $matched) { $lines.Add((Get-QueryLine $parsed $one)) } }
    $open = @($matched | Where-Object { -not $_.Closed }).Count
    $countLine = if ($matched.Count -eq 0) { 'No item matches' } elseif ($matched.Count -eq 1) { "1 item matches: $open open and $($matched.Count - $open) closed" } else { "$($matched.Count) items match: $open open and $($matched.Count - $open) closed" }
    if ($notRead -eq 1) { $countLine += '; 1 file does not read as an item and is passed over' }
    elseif ($notRead -gt 1) { $countLine += "; $notRead files do not read as items and are passed over" }
    $lines.Add("$countLine.")
    return , $lines.ToArray()
}

if ($Form -eq 'query') {
    $queryLine = (@("$Query", "$Only") | Where-Object { "$_".Trim() }) -join '; '
    $queryFolder = if ($List) { $List } else { $Lists }
    foreach ($printed in (Invoke-ItemQuery $queryLine $queryFolder)) { Write-Host $printed }
    exit 0
}

if ($Form -eq 'timeline') {
    if ($null -eq $listConfig) { Refuse 'the list has no configuration that reads (list.json, format axkit-list 2), so the fields of its items are not known.' }
    if (-not (Test-ListTimeline)) { Refuse "the list's items have no Estimate field, a number (list.json, ""item fields""): add it there, and the timeline lays the items by it." }
    $settings = Get-TimelineSettings
    $laid = Get-Timeline $settings
    $hasPriority = @(Get-ItemFieldTitles $listConfig) -contains 'Priority'
    $place = 0
    foreach ($one in $laid) {
        $place++
        $parts = @()
        if ($hasPriority) {
            $priorityHeld = "$(Get-ItemValue $one.Item.Document 'Priority')".Trim()
            $parts += if ($priorityHeld) { $priorityHeld } else { 'no priority' }
        }
        $parts += if ($null -ne $one.Estimate) { Get-HoursText $one.Estimate } else { 'no estimate' }
        if ($null -eq $one.Expected) {
            $parts += if ($one.Before -eq 0) { 'no work before it' } else { "$(Get-HoursText $one.Before) of work before it" }
        } elseif ($null -ne $one.Due) {
            $parts += "due $($one.Due.ToString('yyyy-MM-dd', $invariantCulture)), expected $($one.Expected.ToString('yyyy-MM-dd', $invariantCulture)): $(Get-SpareText $one.Spare)"
        } else {
            $parts += "expected $($one.Expected.ToString('yyyy-MM-dd', $invariantCulture))"
        }
        Write-Host "$place. $($one.Item.Title): $($parts -join ', ')"
    }
    $sum = if ($laid.Count -gt 0) { $laid[$laid.Count - 1].Through } else { [decimal]0 }
    $unestimated = @($laid | Where-Object { $null -eq $_.Estimate }).Count
    $late = @($laid | Where-Object { $null -ne $_.Spare -and $_.Spare -lt 0 }).Count
    Write-Host "Priorities list, $($laid.Count) open item(s) in the order of work, $(Get-HoursText $sum) of work, $unestimated without an estimate, $late late on the timeline; $(Get-SettingsText $settings)"
    exit 0
}

if ($Form -eq 'new') {
    # Every missing option in one refusal, never one at a time.
    $lacking = @(@(@('Title', $Title), @('App', $App), @('Priority', $Priority), @('Where', $Where), @('Notes', $Notes)) | Where-Object { -not "$($_[1])".Trim() } | ForEach-Object { "-$($_[0])" })
    # The fields of a new item are the list's own, from its configuration (list.json, "item fields"): the item is
    # the link to that file, its Title, and each field with the value a new item starts with.
    if ($null -eq $listConfig -and $lacking.Count -gt 0) { Refuse "a new item needs $($lacking -join ', ')." }
    if ($null -eq $listConfig) { Refuse 'the list has no configuration that reads (list.json, format axkit-list 2), so the fields of a new item are not known.' }

    # Every field missing or outside its closed list, said together with each closed one's allowed values, never one
    # per try. With one such field alone the single refusals below say it as before.
    $closedOptions = {
        param([string]$named)
        $one = Get-ConfigField $named
        if ($null -eq $one) { return @() }
        return @(@($one.options) | Where-Object { $null -ne $_ } | ForEach-Object { "$_" })
    }
    $closedWrong = @()
    $priorityOffered = @(& $closedOptions 'Priority')
    if ("$Priority".Trim() -and $priorityOffered.Count -gt 0 -and @($priorityOffered | Where-Object { $_ -ieq "$Priority".Trim() }).Count -ne 1) { $closedWrong += "-Priority '$Priority' is not one of $($priorityOffered -join ', ')" }
    $releaseOffered = @(& $closedOptions 'Release')
    if ("$Release".Trim() -and $releaseOffered.Count -gt 0 -and @($releaseOffered | Where-Object { $_ -ieq "$Release".Trim() }).Count -ne 1) { $closedWrong += "-Release '$Release' is not one of $($releaseOffered -join ', ')" }
    $componentOffered = @(& $closedOptions 'Component')
    if ("$Component".Trim() -and $componentOffered.Count -gt 0 -and @($componentOffered | Where-Object { $_ -ieq "$Component".Trim() }).Count -ne 1) { $closedWrong += "-Component '$Component' is not one of $($componentOffered -join ', ')" }
    $nextOffered = @(& $closedOptions $fieldNext)
    if ("$Next".Trim() -and $nextOffered.Count -gt 0 -and @($nextOffered | Where-Object { $_ -ieq "$Next".Trim() }).Count -ne 1) { $closedWrong += "-Next '$Next' is not one of $($nextOffered -join ', ')" }
    $stageOffered = @(& $closedOptions $fieldStage)
    if ("$Stage".Trim() -and $stageOffered.Count -gt 0) {
        $stageWords = "$Stage".Trim()
        $stageSame = @($stageOffered | Where-Object { $_ -ieq $stageWords })
        $stageHolding = @($stageOffered | Where-Object { $_.IndexOf($stageWords, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
        if ($stageSame.Count -eq 0 -and $stageHolding.Count -ne 1) { $closedWrong += "-Stage '$Stage' $(if ($stageHolding.Count -eq 0) { 'names none of' } else { 'names several of' }) its options: $($stageOffered -join '; ')" }
    }
    if ($closedWrong.Count -gt 0 -and ($lacking.Count + $closedWrong.Count) -ge 2) {
        $said = @()
        if ($lacking.Count -gt 0) {
            $withValues = @($lacking | ForEach-Object {
                    $allowed = if ($_ -eq '-Priority' -and $priorityOffered.Count -gt 0) { " (one of $($priorityOffered -join ', '))" } else { '' }
                    "$_$allowed"
                })
            $said += "missing: $($withValues -join ', ')"
        }
        $said += "outside their lists: $($closedWrong -join '; ')"
        Refuse "a new item has fields missing and fields outside their closed lists, all named here ($($said -join '; '))."
    }
    if ($lacking.Count -gt 0) { Refuse "a new item needs $($lacking -join ', ')." }
    $titles = @(Get-ItemFieldTitles $listConfig)
    $componentOfList = Get-ConfigField 'Component'

    # Its Done when: -DoneWhen, one line, or a line "Done when:" already in the notes; not both.
    $doneWhenText = "$DoneWhen".Trim()
    if ($doneWhenText.Contains("`n") -or $doneWhenText.Contains("`r")) { Refuse '-DoneWhen is one line: when the item is done, in one sentence.' }
    $doneWhenNoted = @(Get-DoneWhenLines $Notes).Count -gt 0
    if ($doneWhenText -and $doneWhenNoted) { Refuse '-DoneWhen and a line "Done when:" in -Notes: say it once.' }

    # An item of a phase of 6 says its stage, its component and when it is done: every one missing in one refusal.
    if ("$Release".Trim()) {
        $releaseSpelled = Get-ListRelease
        if (Test-PhaseRelease $releaseSpelled) {
            $phaseLacking = @()
            if ($null -ne (Get-ConfigField $fieldStage) -and -not "$Stage".Trim()) { $phaseLacking += '-Stage' }
            if ($null -ne $componentOfList -and -not "$Component".Trim()) { $phaseLacking += '-Component' }
            if (-not $doneWhenText -and -not $doneWhenNoted) { $phaseLacking += '-DoneWhen' }
            if ($phaseLacking.Count -gt 0) {
                Refuse "a new item of release $releaseSpelled needs $($phaseLacking -join ', '): an item of a phase of 6 says its stage, its component and when it is done (a line ""Done when:"" in -Notes stands for -DoneWhen)."
            }
        }
    }

    Assert-ApprovedFromOutside $Title.Trim() @($Title, $Where, $Notes, $DoneWhen)
    $document = New-ListItem $Title.Trim() $listConfig

    # Where the list has the field Component, a new item states its component, one of the field's options.
    if ($null -ne $componentOfList) {
        if (-not "$Component".Trim()) { Refuse "a new item needs -Component, one of $(@($componentOfList.options) -join ', ')." }
        $document = Set-ItemValue $document "$($componentOfList.title)" (Get-TypedValue $componentOfList $Component) $listConfig
    } elseif ("$Component".Trim()) {
        Refuse "the list's items have no field 'Component' (list.json, ""item fields""), so -Component is not taken here."
    }

    $priorityField = @($listConfig.'item fields') | Where-Object { "$($_.title)" -ieq 'Priority' } | Select-Object -First 1
    $priorities = @($priorityField.options)
    $chosen = @($priorities | Where-Object { $_ -ieq $Priority })
    if ($chosen.Count -ne 1) { Refuse "the priority '$Priority' is not one of the list's: $($priorities -join ', ')." }

    # The Done when is the Notes' last line: later notes go in front of the Notes, so it stays a line of its own.
    $notesWritten = $Notes.Trim()
    if ($doneWhenText) { $notesWritten += "`nDone when: $doneWhenText" }
    $values = [ordered]@{ 'Priority' = $chosen[0]; 'App' = $App.Trim(); 'Where it is written' = $Where.Trim(); 'Notes' = $notesWritten }
    foreach ($key in $values.Keys) {
        if ($titles -notcontains $key) { Refuse "the list's items have no field '$key' (list.json, ""item fields"")." }
        $document = Set-ItemValue $document $key $values[$key] $listConfig
    }

    if ("$Release".Trim()) { $document = Set-ItemValue $document 'Release' (Get-ListRelease) $listConfig }

    $file = Join-Path $Lists ((Get-FileStem $Title) + '.json')
    if (Test-Path -LiteralPath $file) { Refuse "an item of that name exists: $([IO.Path]::GetFileName($file))." }

    # A list for a project's work: its place, its next step and the item it waits on, checked as set checks them.
    if ("$Order".Trim()) {
        $orderOfList = Get-NeededField $fieldOrder 'Order'
        $document = Set-ItemValue $document "$($orderOfList.title)" (Get-TypedValue $orderOfList $Order) $listConfig
    }
    $orderTaken = ''
    if ("$Stage".Trim()) {
        $stageOfList = Get-NeededField $fieldStage 'Stage'
        $stageSpelled = Get-StageOption $stageOfList $Stage
        $document = Set-ItemValue $document "$($stageOfList.title)" $stageSpelled $listConfig
        # No -Order: the stage's next free one, where the list has Order, said in the line.
        $orderOfList = Get-ConfigField $fieldOrder
        if (-not "$Order".Trim() -and $null -ne $orderOfList) {
            $nextFree = Get-NextFreeOrder @(Get-ListItems $Lists) $listConfig $stageSpelled
            $document = Set-ItemValue $document "$($orderOfList.title)" $nextFree $listConfig
            $orderTaken = ", $($orderOfList.title) $nextFree of stage $stageSpelled (its next free one)"
        }
    }
    if ("$Next".Trim()) {
        $nextOfList = Get-NeededField $fieldNext 'Next'
        $document = Set-ItemValue $document "$($nextOfList.title)" (Get-TypedValue $nextOfList $Next) $listConfig
    }
    if ("$WaitsOn".Trim()) {
        $waitsOfList = Get-NeededField $fieldWaits 'WaitsOn'
        $document = Set-ItemValue $document "$($waitsOfList.title)" (Get-LinkValue $waitsOfList $WaitsOn $file $Title.Trim()).Path $listConfig
    }

    Save-ListItem $file $document
    Write-Host "Priorities list, new item${orderTaken}: $($Title.Trim())"
    exit 0
}

if ($Form -eq 'list') {
    if (-not "$Field".Trim()) { Refuse 'a list needs -Field (and -Value, the text the field holds).' }
    # The target dates (docs/axKit/road-to-6.md section 5; the maintainer, 2026-12-02): a date field without -Value is
    # the open items by their date. Nothing is compared but the date and today's.
    $dateField = $null
    if ($null -ne $listConfig) {
        $dateField = @($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq "$Field".Trim() -and @('date', 'datetime') -contains "$($_.type)" } | Select-Object -First 1
    }
    # A field the configuration does not name is out of view (forms-framework.md AF-11.3; the maintainer's decision of
    # 2026-12-20 took the unused Due out of the priorities list's): no item shows a date in it, so none is set.
    if ($Summary -and -not $PSBoundParameters.ContainsKey('Value') -and $null -ne $listConfig -and $null -eq (Get-ConfigField "$Field".Trim())) {
        Write-Host "target dates: the list's items show no field $("$Field".Trim()) (list.json, ""item fields""): none set: ok"
        exit 0
    }
    if ($Summary -and ($null -eq $dateField -or $PSBoundParameters.ContainsKey('Value'))) {
        Write-Host "target dates: the list's items have no date field $("$Field".Trim()) (list.json, ""item fields""): add it there, or name the date field"
        exit 1
    }
    if ($null -ne $dateField -and -not $PSBoundParameters.ContainsKey('Value')) {
        $spelledDate = "$($dateField.title)"
        $titlesOfList = @(Get-ItemFieldTitles $listConfig)
        $day0 = (Get-Date).Date
        $dated = New-Object System.Collections.Generic.List[object]
        foreach ($one in @(Get-ListItems $Lists | Where-Object { -not (Get-ItemValue $_.Document 'Done') })) {
            $held = Get-ItemValue $one.Document $spelledDate
            # PowerShell 7 reads a date and a time as one; Windows PowerShell keeps the text, whose first ten letters are the day.
            $dayText = if ($held -is [datetime]) { $held.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) } else { "$held".Trim() }
            if ($dayText.Length -gt 10) { $dayText = $dayText.Substring(0, 10) }
            $day = [datetime]::MinValue
            if (-not [datetime]::TryParseExact($dayText, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$day)) { continue }
            $dated.Add([pscustomobject]@{ Item = $one; Date = $dayText; Days = [int]($day.Date - $day0).TotalDays })
        }

        # The earliest date first, then the title, in the characters' own order, so that two runs give one order.
        # The places are sorted, not the objects: an array of PowerShell's objects reaches .NET as a copy, which
        # Array.Sort would sort in their stead.
        $ordered = @($dated.ToArray())
        if ($ordered.Count -gt 1) {
            $keys = [string[]]@($ordered | ForEach-Object { $_.Date + "`t" + $_.Item.Title })
            $places = [int[]]@(0..($ordered.Count - 1))
            [Array]::Sort($keys, $places, [StringComparer]::OrdinalIgnoreCase)
            $ordered = @($places | ForEach-Object { $ordered[$_] })
        }

        # The timeline (TK-4.13): where the list has one and the date is its Due, each item's place on it, by its file.
        $placeOf = @{}
        $withDays = $false
        if ($spelledDate -ieq 'Due' -and (Test-ListTimeline)) {
            $timelineSettings = Get-TimelineSettings
            $withDays = ($null -ne $timelineSettings.Hours) -and -not $timelineSettings.Problem
            foreach ($laidOne in (Get-Timeline $timelineSettings)) { $placeOf[$laidOne.Item.File] = $laidOne }
        }
        $lateCount = @($ordered | Where-Object { $null -ne $placeOf[$_.Item.File] -and $null -ne $placeOf[$_.Item.File].Spare -and $placeOf[$_.Item.File].Spare -lt 0 }).Count

        $pastCount = @($ordered | Where-Object { $_.Days -lt 0 }).Count
        if ($Summary) {
            if ($ordered.Count -eq 0) {
                Write-Host 'target dates: none set: ok'
                exit 0
            }
            $named = @($ordered | ForEach-Object {
                $one = $_.Item.Title.Trim().TrimEnd('.')
                if ($one.Length -gt 60) { $one = $one.Substring(0, 57).TrimEnd() + '...' }
                $lateBy = $placeOf[$_.Item.File]
                $lateWords = ''
                if ($null -ne $lateBy -and $null -ne $lateBy.Spare -and $lateBy.Spare -lt 0) {
                    $lateWords = if ($lateBy.Spare -eq -1) { '; late on the timeline by 1 day' } else { "; late on the timeline by $(-$lateBy.Spare) days" }
                }
                "$one $($_.Date) ($(Get-DaysLeft $_.Days)$lateWords)"
            })
            if ($lateCount -gt 0) {
                Write-Host "target dates: $($named -join '; '): decide: raise its priority, move its date, or cut what stands before it (tools\item.ps1 timeline)"
                exit 1
            }
            if ($pastCount -gt 0) {
                Write-Host "target dates: $($named -join '; '): decide: raise its priority or move its date (tools\item.ps1 set)"
                exit 1
            }
            Write-Host "target dates: $($named -join '; '): ok"
            exit 0
        }

        foreach ($one in $ordered) {
            $parts = @("$($one.Date) ($(Get-DaysLeft $one.Days))")
            foreach ($shown in @('Release', 'Priority')) {
                if ($titlesOfList -notcontains $shown) { continue }
                $holds = "$(Get-ItemValue $one.Item.Document $shown)".Trim()
                $parts += if ($holds) { "$shown $holds" } else { "no $($shown.ToLowerInvariant())" }
            }
            $expectedWords = Get-ExpectedText $placeOf[$one.Item.File]
            if ($expectedWords) { $parts += $expectedWords }
            Write-Host "$($parts -join ', '): $($one.Item.Title)"
        }
        $lateSaid = if ($withDays) { ", $lateCount late on the timeline" } else { '' }
        Write-Host "Priorities list, $($ordered.Count) open item(s) with a $spelledDate date, $pastCount past$lateSaid"
        exit 0
    }

    $wanted = "$Value".Trim()
    $found = @(Get-ListItems $Lists | Where-Object { -not (Get-ItemValue $_.Document 'Done') } |
        Where-Object { "$(Get-ItemValue $_.Document $Field)".IndexOf($wanted, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
    foreach ($one in $found) { Write-Host "$(Get-ItemValue $one.Document 'Priority'): $($one.Title)" }
    Write-Host "Priorities list, $($found.Count) open item(s) with $Field holding '$wanted'"
    exit 0
}

# ---- plan: a release in the order of work (docs/axList/SPEC.md section 5a; the maintainer, 2026-12-20: "make these
# decisions into simple field assignments that will help enforce simple and clear next steps"; 2026-12-25: "a highly
# computational self-enforcing execution plan ... with clear sequence and accountability"). It changes nothing. ----
if ($Form -eq 'plan') {
    if ($null -eq $listConfig) { Refuse 'the list has no configuration that reads (list.json, format axkit-list 2), so the fields of its items are not known.' }
    $stageOfList = Get-StageField $listConfig
    $spelledStage = ''
    if ("$Stage".Trim()) {
        $stageOfList = Get-NeededField $fieldStage 'Stage'
        $spelledStage = Get-StageOption $stageOfList $Stage
    }
    # One unit: a unit tag of the plan's closed list (tools\items.ps1), the # before it written or not.
    $spelledUnit = ''
    if ("$Unit".Trim()) {
        $null = Get-NeededField 'Tags' 'Unit'
        $spelledUnit = "$Unit".Trim().ToLowerInvariant()
        if (-not $spelledUnit.StartsWith('#')) { $spelledUnit = '#' + $spelledUnit }
        if ($spelledUnit -notmatch '^#unit-[0-9a-z]+-[1-9][0-9]*$') { Refuse "-Unit: '$($Unit.Trim())' is no unit tag; a unit tag is #unit-<stage>-<n>, for example #unit-3a-7." }
    }
    if (-not "$Release".Trim() -and -not $spelledStage -and -not $spelledUnit -and -not $Checking) {
        if ($null -ne $stageOfList) { Refuse 'say which release with -Release <release>, or which stage with -Stage <words of it>.' }
        Refuse 'say which release with -Release <release>.'
    }
    $spelledRelease = if ("$Release".Trim()) { Get-ListRelease } else { '' }
    $orderOfList = Get-ConfigField $fieldOrder
    $nextOfList = Get-ConfigField $fieldNext
    $waitsOfList = Get-ConfigField $fieldWaits
    $priorityOfList = Get-ConfigField 'Priority'
    $priorities = @(if ($null -ne $priorityOfList) { @($priorityOfList.options) | ForEach-Object { "$_" } })
    $stageCount = if ($null -ne $stageOfList) { @($stageOfList.options).Count } else { 0 }
    # What the plan covers, in its lines' words: a release, a stage, a unit, some of them, or (-Check alone) every open item.
    $scopeParts = @()
    if ($spelledRelease) { $scopeParts += "release $spelledRelease" }
    if ($spelledStage) { $scopeParts += "stage $spelledStage" }
    if ($spelledUnit) { $scopeParts += "unit $spelledUnit" }
    $scope = $scopeParts -join ', '
    $scopeShort = if ($spelledRelease -and -not $spelledStage -and -not $spelledUnit) { $spelledRelease } elseif ($scope) { $scope } else { 'the open items' }

    $every = @(Get-ListItems $Lists)
    $inRelease = [object[]]@($every | Where-Object {
            -not (Get-ItemValue $_.Document 'Done') -and
            (-not $spelledRelease -or "$(Get-ItemValue $_.Document 'Release')".Trim() -ieq $spelledRelease) -and
            (-not $spelledStage -or (Get-FieldText $_.Document $stageOfList) -ieq $spelledStage) -and
            (-not $spelledUnit -or (Test-ItemTag $_.Document $spelledUnit))
        })

    # By name first, as axList sorts names (the last key, the title), then by Stage, the field's first option first,
    # those without one after, then by Order, those without one after, then by Priority, the first option first, those
    # without one last: each key a number, so the order is one.
    $names = [string[]]@($inRelease | ForEach-Object { $_.Title })
    $byName = [int[]]@(0..([Math]::Max(0, $inRelease.Count - 1)))
    if ($inRelease.Count -gt 1) { [Array]::Sort($names, $byName, (Get-NaturalComparer)) }
    $rows = @()
    $place = 0
    foreach ($at in @(if ($inRelease.Count -gt 0) { $byName })) {
        $one = $inRelease[$at]
        $orderHeld = if ($null -ne $orderOfList) { Get-HoursValue (Get-ItemValue $one.Document "$($orderOfList.title)") } else { $null }
        $priorityHeld = "$(Get-ItemValue $one.Document 'Priority')".Trim()
        $rank = $priorities.Count
        for ($o = 0; $o -lt $priorities.Count; $o++) { if ($priorities[$o] -ieq $priorityHeld) { $rank = $o; break } }
        $step = if ($null -ne $nextOfList) { "$(Get-ItemValue $one.Document "$($nextOfList.title)")".Trim() } else { '' }
        # The item it waits on, while that one is open; a link to an item that is not there is said as such.
        $awaited = $null
        $missing = $false
        if ($null -ne $waitsOfList) {
            $link = Get-ItemValue $one.Document "$($waitsOfList.title)"
            if ("$link".Trim()) {
                $awaited = Find-LinkedItem $every $one.File $link
                if ($null -eq $awaited) { $missing = $true }
                elseif (Get-ItemValue $awaited.Document 'Done') { $awaited = $null }
            }
        }
        # Its Stage: the place of its option, those without one (or with a value that is no option) after.
        $stageAt = if ($null -ne $stageOfList) { Get-StageRank $stageOfList $one.Document } else { -1 }
        $stageKey = if ($stageAt -ge 0) { $stageAt } else { $stageCount }
        $rows += [pscustomobject]@{ Item = $one; StageKey = $stageKey; StageHeld = $(if ($stageAt -ge 0) { "$(@($stageOfList.options)[$stageAt])" } else { '' }); HasOrder = [int]($null -ne $orderHeld); Order = $(if ($null -ne $orderHeld) { $orderHeld } else { [decimal]0 }); Rank = $rank; Name = $place; Priority = $priorityHeld; Step = $step; Awaited = $awaited; Missing = $missing }
        $place++
    }
    $sorted = @($rows | Sort-Object -Property @{ Expression = 'StageKey'; Ascending = $true }, @{ Expression = 'HasOrder'; Descending = $true }, @{ Expression = 'Order'; Ascending = $true }, @{ Expression = 'Rank'; Ascending = $true }, @{ Expression = 'Name'; Ascending = $true })

    # The checks of the order of work (tools\items.ps1 Get-OrderFaults), over the items of the plan in its order.
    $faults = @(Get-OrderFaults $every $listConfig @($sorted | ForEach-Object { $_.Item }))
    if ($Checking) {
        foreach ($fault in $faults) { Write-Host "Out of order: $fault" }
        $named = if ($scope) { ", $scope" } else { '' }
        if ($faults.Count -eq 0) {
            Write-Host "order of work${named}: ok"
            exit 0
        }
        Write-Host "order of work${named}: $($faults.Count) fault(s): tools\item.ps1 plan -Check names them, and tools\item.ps1 set mends each"
        exit 1
    }

    $place = 0
    foreach ($row in $sorted) {
        $place++
        $parts = @()
        if ($null -ne $stageOfList) { $parts += $(if ($row.StageHeld) { $row.StageHeld } else { 'no stage' }) }
        if ($null -ne $orderOfList) { $parts += $(if ($row.HasOrder) { "Order $(Get-PlainValue $row.Order)" } else { 'no order' }) }
        if ($null -ne $nextOfList) { $parts += $(if ($row.Step) { $row.Step } else { 'no next step' }) }
        if ($null -ne $priorityOfList) { $parts += $(if ($row.Priority) { $row.Priority } else { 'no priority' }) }
        if ($null -ne $row.Awaited) {
            $titleWords = @($row.Awaited.Title -split '\s+' | Where-Object { $_ })
            $first = ($titleWords | Select-Object -First 8) -join ' '
            if ($titleWords.Count -gt 8) { $first += ' ...' }
            $parts += "waits on $first"
        } elseif ($row.Missing) {
            $parts += 'waits on an item that is not there'
        }
        Write-Host "$place. $($parts -join ', '): $($row.Item.Title)"
    }
    foreach ($fault in $faults) { Write-Host "Out of order: $fault" }

    if ($null -ne $nextOfList) {
        # What is next for the assistant: a step of building or measuring that waits on nothing open.
        $ours = @($sorted | Where-Object { @('Build', 'Measure') -contains $_.Step -and $null -eq $_.Awaited -and -not $_.Missing }) | Select-Object -First 1
        Write-Host $(if ($null -ne $ours) { "Next for the assistant: $($ours.Step): $($ours.Item.Title)" } else { "Next for the assistant: none of $scopeShort is Build or Measure and free of an open item it waits on." })
        $his = @($sorted | Where-Object { Test-MaintainerStep $_.Step })
        Write-Host $(if ($his.Count -gt 0) { "Next for the maintainer: $(($his | ForEach-Object { "$($_.Step): $($_.Item.Title)" }) -join '; ')" } else { 'Next for the maintainer: none.' })
    }

    $counts = "Priorities list, ${scope}: $($sorted.Count) open item(s) in the order of work"
    if ($null -ne $stageOfList -and -not $spelledStage) { $counts += ", $(@($sorted | Where-Object { -not $_.StageHeld }).Count) without a Stage" }
    if ($null -ne $orderOfList) { $counts += ", $(@($sorted | Where-Object { -not $_.HasOrder }).Count) without an Order" }
    if ($null -ne $nextOfList) { $counts += ", $(@($sorted | Where-Object { -not $_.Step }).Count) without a Next step" }
    if ($faults.Count -gt 0) { $counts += ", $($faults.Count) out of order" }
    Write-Host $counts
    exit 0
}

# ---- find: the record of open and closed items, by words (the maintainer, 2026-12-20: the closed items are kept to
# be read when a bug report comes in). It changes nothing. A word is plain text, never a pattern: IndexOf, no -match. ----
if ($Form -eq 'find') {
    . (Join-Path $PSScriptRoot 'ordinal.ps1')
    $wanted = @("$Words" -split '\s+' | Where-Object { $_ })
    if ($wanted.Count -eq 0) {
        Write-Host 'Not found: say the words with -Words <words>.'
        exit 1
    }

    $archiveOfList = Join-Path (Join-Path (Split-Path $Lists -Parent) 'Archive') (Split-Path $Lists -Leaf)
    $everyItem = @(Get-ListItems $Lists)
    if (Test-Path -LiteralPath $archiveOfList) { $everyItem += @(Get-ListItems $archiveOfList) }

    $holdsText = {
        param([string]$haystack, [string]$needle)
        return $haystack.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -ge 0
    }

    $matching = New-Object System.Collections.Generic.List[object]
    foreach ($one in $everyItem) {
        $isDone = [bool](Get-ItemValue $one.Document 'Done')
        if ($Only -eq 'open' -and $isDone) { continue }
        if ($Only -eq 'closed' -and -not $isDone) { continue }
        $itemApp = "$(Get-ItemValue $one.Document 'App')"
        $itemTags = "$(Get-ItemValue $one.Document 'Tags')"
        $itemNotes = "$(Get-ItemValue $one.Document 'Notes')"
        $itemWhere = "$(Get-ItemValue $one.Document 'Where it is written')"
        if ("$App".Trim() -and -not (& $holdsText $itemApp "$App".Trim())) { continue }
        if ("$Tag".Trim() -and -not (& $holdsText $itemTags "$Tag".Trim())) { continue }
        $together = (@($one.Title, $itemNotes, $itemWhere, $itemApp, $itemTags)) -join "`n"
        $everyWord = $true
        foreach ($word in $wanted) { if (-not (& $holdsText $together $word)) { $everyWord = $false; break } }
        if (-not $everyWord) { continue }
        $matching.Add([pscustomobject]@{ Item = $one; Closed = $isDone; Notes = $itemNotes })
    }

    $ofHalf = @{}
    foreach ($half in @($true, $false)) {
        $ofHalf[$half] = @(Sort-Ordinal @($matching.ToArray() | Where-Object { $_.Closed -eq $half }) { $_.Item.Title })
    }
    $openFound = @($ofHalf[$false])
    $closedFound = @($ofHalf[$true])
    # The closed half is listed when -Closed or -Only closed asks for it; otherwise it is counted on the last line alone.
    $closedLeft = 0
    if (-not $Closed -and $Only -ne 'closed') {
        $closedLeft = $closedFound.Count
        $closedFound = @()
    }

    # The commits that name an item on an Item line, as the commit hook reads it: one read of the log, each Item line's
    # words resolved against every item as the hook resolves them.
    $commitsOf = @{}
    if ($Commits -and ($openFound.Count + $closedFound.Count) -gt 0) {
        $repositoryOfScript = Split-Path $PSScriptRoot -Parent
        $before = [Console]::OutputEncoding
        try {
            [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
            $log = @(& git -C $repositoryOfScript log --format='%x1e%h%x1f%ad%x1f%s%x1f%b' --date=short 2>$null)
        } finally {
            [Console]::OutputEncoding = $before
        }
        foreach ($record in (($log -join "`n") -split [string][char]0x1e)) {
            $fields = $record -split [string][char]0x1f, 4
            if ($fields.Count -lt 4) { continue }
            $named = @(Get-CommitItemLines ($fields[3] -split "\r?\n"))
            $reached = @{}
            foreach ($line in $named) {
                if ($line.Words -match '^none\b') { continue }
                foreach ($hit in @(Find-ListItems $everyItem $line.Words)) { $reached[$hit.File] = $true }
            }
            foreach ($file in $reached.Keys) {
                if (-not $commitsOf.ContainsKey($file)) { $commitsOf[$file] = New-Object System.Collections.Generic.List[string] }
                $commitsOf[$file].Add("$($fields[0].Trim()) $($fields[1]) $($fields[2])")
            }
        }
    }

    foreach ($found in @($openFound) + @($closedFound)) {
        $document = $found.Item.Document
        $head = @($(if ($found.Closed) { 'closed' } else { 'open' }))
        foreach ($shown in @(@('App', ''), @('Release', 'Release '), @('Priority', 'Priority '), @('Tags', 'Tags '))) {
            $held = "$(Get-ItemValue $document $shown[0])".Trim()
            if ($held) { $head += $(if ($shown[0] -eq 'App') { $held } else { "$($shown[1])$held" }) }
        }
        Write-Host "$($head -join ', '): $($found.Item.Title)"

        # The stretch of the Notes around the first word found there, on one line, 200 characters at most; none with -Titles.
        $flat = ($found.Notes -replace '\s+', ' ').Trim()
        $at = -1
        if (-not $TitleLines) {
            foreach ($word in $wanted) {
                $at = $flat.IndexOf($word, [StringComparison]::OrdinalIgnoreCase)
                if ($at -ge 0) { break }
            }
        }
        if ($at -ge 0) {
            $cutAt = [Math]::Max(0, [Math]::Min($at - 80, $flat.Length - 200))
            Write-Host "    $($flat.Substring($cutAt, [Math]::Min(200, $flat.Length - $cutAt)))"
        }

        if ($commitsOf.ContainsKey($found.Item.File)) {
            foreach ($commitLine in @($commitsOf[$found.Item.File] | Select-Object -First 10)) { Write-Host "    commit $commitLine" }
        }
    }

    if ($openFound.Count + $closedFound.Count -eq 0) {
        if ($closedLeft -gt 0) { Write-Host "No open item holds these words; $closedLeft closed item(s) do: -Closed lists them." }
        else { Write-Host 'No item holds these words.' }
        exit 1
    }
    if ($closedLeft -gt 0) { Write-Host "$($openFound.Count) open items hold these words, and $closedLeft closed ones not listed: -Closed lists them." }
    else { Write-Host "$($openFound.Count) open and $($closedFound.Count) closed items hold these words." }
    exit 0
}

if ($Form -eq 'archive') {
    # The top folder's Archive (axList's, docs/axKit/item-apps.md IA-D4), which axList leaves out of every list and
    # smart list, with a list of the same name as this one: the done items move there, with a copy of this list's
    # list.json, so that they still read as items, in axList's Archive and for tools\reports-check.ps1.
    $archivePath = Join-Path (Join-Path (Split-Path $Lists -Parent) 'Archive') (Split-Path $Lists -Leaf)
    $finished = @(Get-ListItems $Lists | Where-Object { Get-ItemValue $_.Document 'Done' })
    if ($finished.Count -eq 0) {
        Write-Host 'Priorities list, archived: no item is done'
        exit 0
    }

    New-Item -ItemType Directory -Force -Path $archivePath | Out-Null
    Copy-Item -LiteralPath (Join-Path $Lists 'list.json') -Destination (Join-Path $archivePath 'list.json') -Force
    # Where each done item goes: a name the Archive holds already, or one given to an item before it, gets " - 2", as
    # axList names a file (AxKit.Core ItemFiles.FreePath).
    $movedTo = @{}
    $taken = @{}
    foreach ($one in $finished) {
        $stem = [IO.Path]::GetFileNameWithoutExtension($one.File)
        $to = [IO.Path]::GetFullPath((Join-Path $archivePath "$stem.json"))
        $count = 2
        while ((Test-Path -LiteralPath $to) -or $taken.ContainsKey($to.ToLowerInvariant())) {
            $to = [IO.Path]::GetFullPath((Join-Path $archivePath "$stem - $count.json"))
            $count++
        }
        $taken[$to.ToLowerInvariant()] = $true
        $movedTo[$one.File.ToLowerInvariant()] = $to
    }

    # The links follow the move (IA-D3, as axList's archive keeps them, AxList.Core Links.AfterMove): every link of a
    # link field, in the list and in its Archive, that names a moved item, and every link a moved item holds, is
    # written again from where its item will be to where the other will be.
    $linkTitles = @(@($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.type)" -eq 'link' } | ForEach-Object { "$($_.title)" })
    if ($linkTitles.Count -gt 0) {
        $holders = @(Get-ListItems $Lists) + @(Get-ListItems $archivePath)
        foreach ($one in $holders) {
            $holderKey = $one.File.ToLowerInvariant()
            $holderAfter = if ($movedTo.ContainsKey($holderKey)) { $movedTo[$holderKey] } else { $one.File }
            $document = $one.Document
            $relinked = $false
            foreach ($linkTitle in $linkTitles) {
                $held = Get-ItemValue $document $linkTitle
                $target = Resolve-ItemLink $one.File $held
                if (-not $target) { continue }
                $targetAfter = if ($movedTo.ContainsKey($target.ToLowerInvariant())) { $movedTo[$target.ToLowerInvariant()] } else { $target }
                if ($targetAfter -eq $target -and $holderAfter -eq $one.File) { continue }
                $path = Get-LinkPath $holderAfter $targetAfter
                if ($path -cne $held) {
                    $document = Set-ItemValue $document $linkTitle $path $listConfig
                    $relinked = $true
                }
            }
            if ($relinked) { Save-ListItem $one.File $document }
        }
    }

    foreach ($one in $finished) {
        Move-Item -LiteralPath $one.File -Destination $movedTo[$one.File.ToLowerInvariant()]
    }

    Write-Host "Priorities list, archived: $($finished.Count) done item(s), into Archive\$(Split-Path $Lists -Leaf)"
    exit 0
}

# ---- The asks of the maintainer (docs/axKit/working-process.md section 4; his ask of 2026-12-03) ----
# A step only he takes (a command to run, a decision, a hearing) is written here before it is put to him, so that a
# request made while he is away is never lost in a scrolled reply, and an item is not done while one is open.

$asksFolder = Get-AsksFolder $Lists
$noAsksList = 'the asks list is not beside the priorities list (the folder asks, with its list.json): the coordinator makes it.'

# How long ago, in words: "today", "1 day", "4 days".
function Get-DaysText([int]$days) {
    if ($days -lt 0) { return 'no date' }
    if ($days -eq 0) { return 'today' }
    if ($days -eq 1) { return '1 day' }
    return "$days days"
}

if ($Form -eq 'ask') {
    if (-not "$Text".Trim()) { Refuse 'an ask needs -Text <what the maintainer does, one sentence that starts with a verb>.' }
    if (-not (Test-Path -LiteralPath $asksFolder)) { Refuse $noAsksList }
    $asksConfig = Get-ListConfig $asksFolder
    if ($null -eq $asksConfig) { Refuse 'the asks list has no configuration that reads (asks\list.json, format axkit-list 2), so the fields of an ask are not known.' }

    $kindField = @($asksConfig.'item fields') | Where-Object { "$($_.title)" -ieq 'Kind' } | Select-Object -First 1
    if ($null -eq $kindField) { Refuse "the asks list's items have no field 'Kind' (asks\list.json, ""item fields"")." }
    $kinds = @($kindField.options)
    $wantedKind = if ("$Kind".Trim()) { "$Kind".Trim() } elseif ("$Command".Trim()) { 'Command' } else { 'Other' }
    $spelledKind = @($kinds | Where-Object { $_ -ieq $wantedKind })
    if ($spelledKind.Count -ne 1) { Refuse "the kind '$wantedKind' is not one of the asks list's: $($kinds -join ', ')." }
    if ($spelledKind[0] -eq 'Command' -and -not "$Command".Trim()) { Refuse 'an ask of the kind Command needs -Command <the exact line he runs>.' }
    if ($spelledKind[0] -ne 'Command' -and "$Command".Trim()) { Refuse "-Command goes with the kind Command, not $($spelledKind[0])." }

    $forItem = ''
    $askedFor = $null
    if ("$Name".Trim()) {
        $askedFor = Get-NamedItem $Name.Trim() $true
        $forItem = $askedFor.Title
    }

    # A list for a project's work: the item's Next step becomes the maintainer's, by the ask's kind, so that it is
    # never kept by hand for his steps. Checked before anything is written.
    $nextOfList = Get-ConfigField $fieldNext
    $stepSpelled = ''
    if ($null -ne $askedFor -and $null -ne $nextOfList) {
        $stepSpelled = Get-TypedValue $nextOfList (Get-AskStep $spelledKind[0])
    }

    $sentence = $Text.Trim()
    $document = New-ListItem $sentence $asksConfig
    $titles = @(Get-ItemFieldTitles $asksConfig)
    $values = [ordered]@{ 'Item' = $forItem; 'Kind' = $spelledKind[0]; 'Command' = "$Command".Trim(); 'Asked' = $today }
    foreach ($key in $values.Keys) {
        if ($titles -notcontains $key) { Refuse "the asks list's items have no field '$key' (asks\list.json, ""item fields"")." }
        $document = Set-ItemValue $document $key $values[$key] $asksConfig
    }

    $file = Join-Path $asksFolder ((Get-FileStem $sentence) + '.json')
    if (Test-Path -LiteralPath $file) { Refuse "an ask of that sentence exists: $([IO.Path]::GetFileName($file))." }
    Save-ListItem $file $document
    if ($stepSpelled) {
        Save-ListItem $askedFor.File (Set-ItemValue $askedFor.Document "$($nextOfList.title)" $stepSpelled $listConfig)
        Write-Host "Asks list, new: $sentence (for: $forItem; its Next step: $stepSpelled)"
        exit 0
    }
    Write-Host "Asks list, new: $sentence (for: $(if ($forItem) { $forItem } else { 'no item' }))"
    exit 0
}

if ($Form -eq 'asks') {
    if (-not (Test-Path -LiteralPath $asksFolder)) {
        if ($Summary) {
            Write-Host 'asks of the maintainer: the asks list is not beside the priorities list: make the folder asks there, with its list.json'
            exit 1
        }
        Refuse $noAsksList
    }

    $open = @(Get-OpenAsks $Lists)
    if ($Summary) {
        if ($open.Count -eq 0) {
            Write-Host 'asks of the maintainer: none open: ok'
            exit 0
        }
        $shortened = @($open | ForEach-Object {
            $one = $_.Title.Trim().TrimEnd('.')
            if ($one.Length -gt 60) { $one.Substring(0, 57).TrimEnd() + '...' } else { $one }
        })
        $days = @($open | ForEach-Object { Get-AskDays $_ } | Measure-Object -Maximum).Maximum
        Write-Host "asks of the maintainer: $($open.Count) open, the oldest $(Get-DaysText ([int]$days)): $($shortened -join '; ')"
        exit 1
    }

    if ($open.Count -eq 0) {
        Write-Host 'Asks list: nothing is open.'
        exit 0
    }
    Write-Host "Asks list: $($open.Count) open, the oldest first."
    foreach ($one in $open) {
        $forItem = "$(Get-ItemValue $one.Document 'Item')".Trim()
        Write-Host "$(Get-DaysText (Get-AskDays $one)), $(Get-ItemValue $one.Document 'Kind'): $($one.Title) (for: $(if ($forItem) { $forItem } else { 'no item' }))"
        $line = "$(Get-ItemValue $one.Document 'Command')".Trim()
        if ($line) { Write-Host "    command: $line" }
    }
    exit 0
}

if ($Form -eq 'answered') {
    if (-not "$Ask".Trim()) { Refuse 'say which ask with -Ask <words of its sentence>.' }
    if (-not "$How".Trim()) { Refuse "an answer needs -How <how it is known to be done>: what was seen, such as a session-start line that says ok, a file that is there, or the maintainer's own word in the conversation; a step that is no longer needed is answered with -How 'not needed: <why>'." }
    if (-not (Test-Path -LiteralPath $asksFolder)) { Refuse $noAsksList }

    $open = @(Get-OpenAsks $Lists)
    $found = @(Find-ListItems $open $Ask.Trim())
    if ($found.Count -eq 0) { Refuse ("no open ask's sentence holds '$($Ask.Trim())'." + (Get-NearestTitles $open $Ask.Trim())) }
    if ($found.Count -gt 1) { Refuse (Get-SeveralRefusal $found $Ask.Trim() 'open asks' 'sentence') }

    # A list for a project's work: the ask's item follows its asks. While others stay open, its Next step is the
    # oldest one's; when none does, -Next gives the new one, or a step of the maintainer's is emptied. Checked before
    # anything is written.
    $nextOfList = Get-ConfigField $fieldNext
    if ("$Next".Trim() -and $null -eq $nextOfList) { $null = Get-NeededField $fieldNext 'Next' }
    $itemTitle = "$(Get-ItemValue $found[0].Document 'Item')".Trim()
    $askedFor = $null
    if ($itemTitle) { $askedFor = @(Get-ListItems $Lists | Where-Object { $_.Title.Trim() -ieq $itemTitle }) | Select-Object -First 1 }
    if ("$Next".Trim() -and $null -eq $askedFor) { Refuse "the ask names no item of the list, so -Next has no item to set." }
    $others = @($open | Where-Object { $_.File -ine $found[0].File -and "$(Get-ItemValue $_.Document 'Item')".Trim() -ieq $itemTitle })
    if ("$Next".Trim() -and $others.Count -gt 0) {
        Refuse "$($others.Count) other ask(s) of the item stay open, and its Next step follows them: -Next goes with the answer of the last."
    }
    $stepNow = $null
    if ($null -ne $askedFor -and $null -ne $nextOfList) {
        $stepHeld = "$(Get-ItemValue $askedFor.Document "$($nextOfList.title)")".Trim()
        if ($others.Count -gt 0) { $stepNow = Get-TypedValue $nextOfList (Get-AskStep "$(Get-ItemValue $others[0].Document 'Kind')") }
        elseif ("$Next".Trim()) { $stepNow = Get-TypedValue $nextOfList $Next }
        elseif (Test-MaintainerStep $stepHeld) { $stepNow = '' }
        if ($null -ne $stepNow -and $stepNow -ceq $stepHeld) { $stepNow = $null }
    }

    $asksConfig = Get-ListConfig $asksFolder
    $document = Set-ItemValue $found[0].Document 'Done' $true $asksConfig
    $document = Set-ItemValue $document 'Confirmed' "${today}: $($How.Trim())" $asksConfig
    Save-ListItem $found[0].File $document
    Write-Host "Asks list, answered: $($found[0].Title)"
    if ($null -ne $stepNow) {
        Save-ListItem $askedFor.File (Set-ItemValue $askedFor.Document "$($nextOfList.title)" $stepNow $listConfig)
        if ($stepNow) { Write-Host "Priorities list, $($nextOfList.title) ${stepNow}: $($askedFor.Title)" }
        else { Write-Host "Priorities list, no next step now: $($askedFor.Title). Give it one with tools\item.ps1 set -Field '$($nextOfList.title)'." }
    }
    exit 0
}

# set -Field Outcome reaches a done item in the Archive too, and only that field there: the sweep's "Done without an
# Outcome" is mended with this tool.
$outcomeOnly = $Form -eq 'set' -and "$Field".Trim() -ieq $fieldOutcome
$item = Get-NamedItem $Name $false $outcomeOnly

# A field the item's file does not hold yet is one of the item's all the same when the list's configuration names it
# (it is shown empty until it is given a value); a name neither has is refused.
function Assert-ItemField([string]$named) {
    if (-not (Test-ItemValue $item.Document $named) -and (@(Get-ItemFieldTitles $listConfig) -notcontains $named)) {
        Refuse "the item has no $named field: $($item.Title)"
    }
}

if ($Form -eq 'note') {
    if (-not "$Text".Trim()) { Refuse 'a note needs -Text.' }
    Assert-ApprovedFromOutside $item.Title @($Text)
    Assert-ItemField 'Notes'
    $sentence = $Text.Trim()
    if ($sentence -notmatch '[.?!)"]$') { $sentence += '.' }
    # The day and the time come from the clock, never typed (two notes of 2026-12-19 had a time typed by hand, both wrong).
    $moment = (Get-Date).ToString('yyyy-MM-dd HH:mm', [Globalization.CultureInfo]::InvariantCulture)
    $noted = ("${moment}: $sentence " + "$(Get-ItemValue $item.Document 'Notes')").TrimEnd()
    Save-ListItem $item.File (Set-ItemValue $item.Document 'Notes' $noted $listConfig)
    Write-Host "Priorities list, note of $today in front of the Notes: $($item.Title)"
    exit 0
}

# The item's document with one value set by its key (the set form), and the words of the line it prints.
function Set-ItemByKey($document, [string]$key, [string]$given) {
    $levels = Get-KeyLevels $key
    if ($null -eq $levels) { Refuse "${key}: A key is a field's title, with a full stop before each level below it; a full stop in a title is written twice." }
    if ($levels[0] -ieq 'Title') { Refuse 'the Title is changed in axList, which renames the item''s file with it.' }
    $fieldOfList = @($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq $levels[0] } | Select-Object -First 1
    if ($null -eq $fieldOfList) {
        $known = @('Title') + @(Get-ItemFieldTitles $listConfig)
        $missing = if ($levels[0]) { $levels[0] } else { 'A field without a title' }
        $hint = if ($levels.Count -gt 1) { ". A full stop in a field's title is written twice" } else { '' }
        Refuse "$missing is not a field of this item. Its fields: $($known -join ', ')$hint."
    }

    $spelledTitle = "$($fieldOfList.title)"
    $spelledKey = $spelledTitle.Replace('.', '..')
    for ($i = 1; $i -lt $levels.Count; $i++) { $spelledKey += '.' + $levels[$i].Replace('.', '..') }

    # A link takes the words of the other item's title and is written as the path to it (IA-D3).
    if ($levels.Count -eq 1 -and "$($fieldOfList.type)" -eq 'link') {
        $linked = Get-LinkValue $fieldOfList $given $item.File $item.Title
        return [pscustomobject]@{ Document = (Set-ItemValue $document $spelledTitle $linked.Path $listConfig); Key = $spelledKey; Said = $linked.Said; Typed = $linked.Path }
    }

    if ($levels.Count -eq 1) {
        # The Stage takes the words of one of its options, as new -Stage and plan -Stage do.
        if ($spelledTitle -ieq $fieldStage -and "$($fieldOfList.type)" -eq 'choice' -and $given.Trim()) { $given = Get-StageOption $fieldOfList $given }
        $typed = Get-TypedValue $fieldOfList $given
        $said = if ($typed -is [bool]) { "$typed".ToLowerInvariant() } elseif ("$typed" -eq '') { 'empty' } else { "$typed" }
        return [pscustomobject]@{ Document = (Set-ItemValue $document $spelledTitle $typed $listConfig); Key = $spelledKey; Said = $said; Typed = $typed }
    }

    # A level below a field: the field's value is an object of its own, or empty and made one; a missing level is made.
    $held = Get-ItemValue $document $spelledTitle
    if ($null -eq $held -or "$held" -eq '') { $held = [pscustomobject]@{} }
    elseif ($held -isnot [System.Management.Automation.PSCustomObject]) { Refuse "${spelledKey}: $spelledTitle holds a value, not fields of its own." }
    $at = $held
    for ($i = 1; $i -lt $levels.Count; $i++) {
        $member = @($at.PSObject.Properties | Where-Object { $_.Name -ieq $levels[$i] }) | Select-Object -First 1
        if ($i -eq $levels.Count - 1) {
            if ($null -ne $member) { $member.Value = $given } else { $at | Add-Member -NotePropertyName $levels[$i] -NotePropertyValue $given }
            break
        }
        if ($null -eq $member -or $null -eq $member.Value) {
            $inner = [pscustomobject]@{}
            if ($null -ne $member) { $member.Value = $inner } else { $at | Add-Member -NotePropertyName $levels[$i] -NotePropertyValue $inner }
            $at = $inner
        } elseif ($member.Value -is [System.Management.Automation.PSCustomObject]) {
            $at = $member.Value
        } else {
            Refuse "${spelledKey}: $($levels[$i]) holds a value, not fields of its own."
        }
    }
    $said = if ($given -eq '') { 'empty' } else { $given }
    return [pscustomobject]@{ Document = (Set-ItemValue $document $spelledTitle $held $listConfig); Key = $spelledKey; Said = $said; Typed = $given }
}

if ($Form -eq 'set' -or $Form -eq 'release') {
    if ($Form -eq 'release') { $setKey = 'Release'; $setTo = "$Release" } else { $setKey = "$Field"; $setTo = "$Value" }
    if ($null -eq $listConfig) { Refuse 'the list has no configuration that reads (list.json, format axkit-list 2), so the fields of the item are not known.' }
    if ($Form -eq 'release' -and -not $setTo.Trim()) { Refuse 'say which release with -Release <release>.' }
    # set -Stage <words> is the short way of set -Field Stage -Value <words>, as release is of -Field Release.
    $stageShort = $Form -eq 'set' -and $PSBoundParameters.ContainsKey('Stage')
    if ($stageShort -and ($PSBoundParameters.ContainsKey('Field') -or $PSBoundParameters.ContainsKey('Value'))) { Refuse 'say the Stage with -Stage <words> alone, or with -Field Stage -Value <words>, not both.' }
    if ($stageShort) { $setKey = "$((Get-NeededField $fieldStage 'Stage').title)"; $setTo = "$Stage" }
    if ($Form -eq 'set' -and -not $stageShort -and -not $PSBoundParameters.ContainsKey('Field')) { Refuse 'say which field with -Field <its title> and the value with -Value <value>.' }
    if ($Form -eq 'set' -and -not $stageShort -and -not $PSBoundParameters.ContainsKey('Value')) { Refuse 'say the value with -Value <value>; -Value '''' empties the field.' }
    Assert-ApprovedFromOutside $item.Title @($setTo)
    # Read before the change: Set-ItemValue changes the document it is given.
    $wasDone = [bool](Get-ItemValue $item.Document 'Done')
    $result = Set-ItemByKey $item.Document $setKey $setTo
    # No item is done while a step of the maintainer's is open for it: the same refusal as done's.
    if ($result.Key -ieq 'Done' -and $result.Typed -eq $true -and -not $wasDone) {
        $openSteps = Get-OpenStepsRefusal $Lists $item.Title
        if ($openSteps) {
            Write-Host $openSteps
            exit 1
        }
        # A list for a project's work closes an item with how it ended.
        $outcomeOfList = Get-ConfigField $fieldOutcome
        if ($null -ne $outcomeOfList -and -not "$(Get-ItemValue $item.Document "$($outcomeOfList.title)")".Trim()) {
            Refuse "an item of this list is closed with done -Outcome <one of $(@($outcomeOfList.options) -join ', ')>, which says how it ended."
        }
    }
    Save-ListItem $item.File $result.Document
    $inArchive = ''
    if ((Split-Path -Leaf (Split-Path -Parent (Split-Path -Parent $item.File))) -ieq 'Archive') { $inArchive = ' (a done item, in the Archive)' }
    Write-Host "Priorities list, $($result.Key) $($result.Said): $($item.Title)$inArchive"
    exit 0
}

# done
Assert-ItemField 'Done'
if (Get-ItemValue $item.Document 'Done') {
    Write-Host "Priorities list, already done: $($item.Title)"
    exit 0
}
# A list for a project's work closes an item with how it ended, one of the options of its Outcome.
$outcomeOfList = Get-ConfigField $fieldOutcome
$outcomeChosen = ''
if ("$Outcome".Trim()) {
    $outcomeOfList = Get-NeededField $fieldOutcome 'Outcome'
    $outcomeChosen = Get-TypedValue $outcomeOfList $Outcome
} elseif ($null -ne $outcomeOfList) {
    Refuse "say how the item ended with -Outcome <one of $(@($outcomeOfList.options) -join ', ')>."
}
# No item is done while a step of the maintainer's is open for it (the same refusal as the commit hook's Item done:).
$openSteps = Get-OpenStepsRefusal $Lists $item.Title
if ($openSteps) {
    Write-Host $openSteps
    exit 1
}
# A gate item closes its stage: only while tools\trace.ps1 -Gate passes (the same refusal as the commit hook's).
$gateRefusal = Get-GateRefusal $Lists $item $listConfig $PSScriptRoot
if ($gateRefusal) {
    Write-Host $gateRefusal
    exit 1
}
$document = Set-ItemValue $item.Document 'Done' $true $listConfig
if ($outcomeChosen) { $document = Set-ItemValue $document "$($outcomeOfList.title)" $outcomeChosen $listConfig }
Save-ListItem $item.File $document
# What the item promised, read as it closes: its Done when, above the line of its outcome.
foreach ($promised in @(Get-DoneWhenLines "$(Get-ItemValue $item.Document 'Notes')")) { Write-Host "Done when: $promised" }
Write-Host "Priorities list, marked done$(if ($outcomeChosen) { ", $($outcomeOfList.title) $outcomeChosen" }): $($item.Title)"

# The open items that waited on it, each in one line with its kind tag: nothing open stands before them now.
foreach ($freed in @(Get-FreedLines @(Get-ListItems $Lists) $listConfig $item.File)) { Write-Host $freed }
exit 0

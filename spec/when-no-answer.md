# When the register has no answer

A search of the register (`spec/decisions.json`) found nothing. Before the maintainer is asked, look in the places below,
in this order: it is also the quickest first. Each command runs as written from the top of the repository; put the words
of your question in place of the words of the example, which looks for what was decided about deleting and the Recycle Bin.

**A find is never a decision.** What to do with one stands under "What a find is", at the end.

## 1. The register again, in other words

- Other words for the same thing, two or three at a time: `.\tools\decisions.ps1 delete recycle bin`. Read the rows under
  "Not decided, ask or choose:" and under "Near:" too: an answer may stand in a row that asks something wider.
- By what it is about, in place of words: `.\tools\decisions.ps1 -Tags` lists the tags,
  `.\tools\decisions.ps1 -Tag app:file` prints the rows of one, and with `-State candidate` after it those that nobody
  confirmed.
- `.\tools\decisions.ps1 -Signposts` lists the general questions, each with the table or page that answers it. A table may
  answer what no row of the register asks.

It shows what was decided and written down. It cannot show a decision that nobody entered.

## 2. The last point of the old program

The tag `before-clean-point` is the last commit that holds the old program whole and the whole locked canon of release 6
together: the commit before the removal (`docs/axKit/plan.md`, step 3). There stand the code of every old app, its tests,
its window scripts, its `SPEC.md`, its user guide and its notes, beside the contract tables and the pages of release 6.
The coordinator makes the tag just before the removal. While git does not know it, nothing is removed yet: write `HEAD` in
its place.

- `.\tools\decisions.ps1 -Old recycle bin`: the lines of the old code and documents that hold all the words, 30 at most.
- `git grep -n -i -e 'recycle bin' --and -e 'undo' before-clean-point -- src docs tests`: every such line, with its file
  and number. A sentence broken over two lines is found only by words that stand on one of them.
- `git show before-clean-point:docs/axFile/SPEC.md`: one file whole, as it was.

It shows what the program did and what its specification said. It cannot show who wanted it so: the old program holds much
that nobody decided.

**The apps had other names.** The list of old names, each with the name that took its place, is `names` at the top of
`git show before-clean-point:tests/AxKit.Tests/former-name-allowed.json`. Two older ones are not in it: axKit was Axit
until 2026-11-05, and axChatLocal was axChat until 2026-12-02. Which app of release 6 takes the place of which old one
stands in the first lines of each page of `docs/axKit/apps-of-6`. Search for the old name as well as the present one.

## 3. The changelog at that point

`git grep -n -i -e '^## ' --or -e 'recycle bin' before-clean-point -- CHANGELOG.md` prints the headings of the releases and
the lines with the words: the heading above a line is the release it came in.

It shows when the user was told of a change, in the user's words. It seldom shows why, and it leaves out what was weighed
and not built.

## 4. The history of the commits

It begins on 2026-09-19. The messages are read in under a second and say why more often than the code does; the other two
searches read every change, and take up to half a minute.

1. By the words of the messages, all of them in one message:
   `git log before-clean-point --date=short --format='%h %ad %s' -i --all-match --grep='recycle' --grep='undo'`
2. By when a text came or went, capital letters as written:
   `git log before-clean-point --date=short --format='%h %ad %s' '-SRecycle Bin' -- src docs`.
   The last line is the commit that brought it. A text only moved inside one file is not shown.
3. By every changed line that fits a pattern, a line only reworded included:
   `git log before-clean-point --date=short --format='%h %ad %s' -i '-Grecycle bin.*undo' -- src docs`
4. By one file, through its renames:
   `git log before-clean-point --follow --date=short --format='%h %ad %s' --name-status -- src/AxList/TaskForm.cs`.
   It follows one file at a time, and loses it where a rename came with a great change; go on from there with the old name.

Then `git show <commit>` prints the message and the change. The quotes stand around the whole of `'-S...'` and `'-G...'`,
or PowerShell parts a text with a space in it.

It shows when, and often why. A message is mostly the assistant's own account: that the maintainer wished it holds only
where the message says so.

## 5. The items and the kept answers

Both are in the private repository `axkit-management` beside this one. This step is the coordinator's: an agent does it only
where its brief names it, and else says in its report that it was not done.

- `.\tools\item.ps1 find -Words 'recycle bin' -Closed`: the items of work, open and finished, with their notes.
- `git -C ..\axkit-management grep -n -i -e 'recycle bin' -- .process`: the working notes. The maintainer's answers are in
  the files with `answers`, `walk` or `sitting` in their names; a file with `draft` or `proposal` in its name is what was
  put to the maintainer, not what was answered.
- `git -C ..\axkit-management log --date=short --format='%h %ad %s' '-SRecycle Bin' -- .process`: notes deleted since.

It shows what was asked for, put off or answered, with the day. Of a talk it holds what somebody noted.

## 6. The conversation records

The last place and the slowest: the search takes about two minutes. They are a safe copy of every conversation with the agent program,
in the folder `axkit-conversation-records` of the local application data, on the maintainer's computer alone. It reaches
to the last time it was copied. This step too is the coordinator's, or an agent's whose brief names it.

**They are private.** No words of theirs go into a repository, a page, an item or a report. What was decided is put in new
words, with its day. No record is opened or printed whole: this search prints 300 characters around a find, of what the
maintainer typed, also while the assistant worked, and of the answers given in question forms.

```powershell
$words = 'recycle', 'bin'
$all = '(?is)^' + (-join ($words | ForEach-Object { '(?=.*?' + [regex]::Escape($_) + ')' }))
$seen = @{}
$found = foreach ($file in Get-ChildItem "$env:LOCALAPPDATA\axkit-conversation-records\*\*.jsonl") {
    foreach ($line in [IO.File]::ReadLines($file.FullName)) {
        if ($line -notmatch '"type":"user"|"queued_command"' -or $line -notmatch $all) { continue }
        $row = $line | ConvertFrom-Json
        $form = $row.toolUseResult
        $texts = @()
        if ($form.answers) {
            $texts = foreach ($one in $form.answers.PSObject.Properties) { "$($one.Name) ANSWER: $($one.Value) $($form.annotations.($one.Name).notes)" }
        } elseif ($row.attachment.origin.kind -eq 'human') {
            $texts = @($row.attachment.prompt)
        } elseif ($row.type -eq 'user' -and -not $form -and -not $row.isMeta -and -not $row.isCompactSummary -and $row.origin.kind -in $null, 'human') {
            $texts = if ($row.message.content -is [string]) { @($row.message.content) } else { @($row.message.content.text) }
        }
        foreach ($text in $texts) {
            if ($text -isnot [string] -or $seen[$text] -or $text -notmatch $all) { continue }
            $seen[$text] = 1
            $at = [Math]::Max(0, $text.ToLower().IndexOf($words[0].ToLower()) - 150)
            $row.timestamp.Substring(0, 10) + ' ' + $file.BaseName.Substring(0, 8) + ': ' + $text.Substring($at, [Math]::Min(300, $text.Length - $at))
        }
    }
}
$found | Sort-Object | Select-Object -Last 40
```

Each line is the day, the start of the record's name and the words; the newest 40 are shown, the newest last, and a later
word wins over an earlier one. An answer from a form follows its question, after "ANSWER:". Those answers are not in the
messages: they stand apart in each record, in the member `answers` of a tool's result, and an earlier search that read the
messages alone missed about 1,226 of them.

It cannot show an answer whose question and answer together lack one of the words: an answer "Yes" to a question in other
words, or the text of an option that was not chosen. Search again with fewer words.

## What a find is

- **Old code shows what was, not what was decided.** So do an old page, a changelog line and a commit's message.
- A find is a candidate, with its source (the file at the tag, the commit, the item, or "the conversation records") and its
  day.
- The maintainer's own later word wins, over every older word and over all code.
- It is brought to the maintainer as a question, with what was found, its source and its day, and is never taken as
  decided. The coordinator asks; an agent writes the find into its report.
- The answer goes into the register in the same turn, so that nobody searches for it again.
- **When nothing is found, that is said**, with what was searched: which of the six places, and which words. So the question
  is asked once, and well.

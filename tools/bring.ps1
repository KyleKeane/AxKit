<#
.SYNOPSIS
  A builder's work brought from its worktree to this checkout, staged and not committed, with every file the guard
  keeps for the maintainer or refuses to a subagent left out and named, and a conflict in a page or in a list both
  sides added to settled by itself.

.DESCRIPTION
  The coordinator gives work to builders, each in a worktree under .claude\worktrees\<name>. When a builder is done,
  the coordinator commits its work in the worktree and brings it here with git cherry-pick -n, by hand each time.
  The guard (tools\hooks\claude-guard.json) keeps some files for the maintainer (an ask: the hooks, the workflows,
  the commit and push tools, the guard's own test) and refuses some to a subagent (a deny: the changelog, the root
  CLAUDE.md), but its paths are written from {repo}, the main checkout, so a builder's edit of the same file inside
  its worktree was seen by nobody, and the cherry-pick would have carried it here (a builder edited two files under
  .github so, on 2026-12-18). This script makes the step a standing tool and closes that way in. Since that day the
  guard also judges a file under .claude\worktrees as the repository's own; this script stays the second lock, for
  what a command built at run time changed in a worktree, which the guard cannot read.

  <worktree> is the folder's name under .claude\worktrees of this checkout, or a full path; it must be one of the
  worktrees git names, and not this checkout. The checkout must be clean (exit 2 otherwise; -Look does not need it).
  The kept paths are read from the checkout's own tools\hooks\claude-guard.json at each run, never from a list in
  this script: every row that has paths, whose tools hold Edit and whose who is everyone or subagent, with its
  {repo}/ paths and its **/ paths. An ask row, or a deny row for everyone, makes its paths the maintainer's; a deny
  row for a subagent makes them the coordinator's own. If the table cannot be read, nothing is brought (exit 2).
  The kept paths, the notes' limit and a window script's number are read by functions of tools\hand-back-record.ps1,
  which this script dot-sources (nothing is brought without it, exit 2).

  A checkout that holds only the passes a run of the windows recorded (the record AxAutomate names, RecordRun.File in
  tools\AxAutomate\RecordRun.cs, read from that source: docs\axKit\workflow-record.json) is told, in place of the
  general refusal, the one commit that frees it, its body written in %TEMP%\axkit-work: .\tools\commit.ps1 -Subject
  'axKit: the window passes recorded' -BodyFile <that file> -ItemNone 'the window passes a run recorded' -Paths <the
  record> -By 'Claude <the model of this session>' (exit 2).

  The hand-back's gate (the tooling plan of 2026-12-25, section 2): before anything of the worktree is committed or
  brought, Test-HandBack of tools\hand-back-record.ps1 must find the worktree's hand-back record there
  (%TEMP%\axkit-work\hand-back\<worktree>.json, or in -HandBackFolder, this script's tests), its verdict ok, and its
  head and state the worktree's now. Else nothing is brought (exit 2): one line names the condition that failed (no
  record, does not read, refused, other head, state not read, stale state, other passed runs) with why, and one line the command that
  mends it, the hand-back run from the worktree's root (.\tools\hand-back.ps1 -Unit <unit> -Report <report>, the unit
  and the report of its record when it has them). -NoHandBack '<why>' passes the gate; the why is printed and kept in
  the bring's entry of the record of brings ("noHandBack"), and a -NoHandBack with no why is a usage error (exit 2).
  The record is trusted for the tests alone: the kept files, the notes' limit and the window scripts' numbers are
  judged here again, as below. A bring after -TakeBack meets the gate again with the worktree's head moved by the
  first bring's own commit, so it needs a new hand-back or -NoHandBack.

  The intake (the maintainer's words of 2026-12-27: the coordinator's protocols for taking in a contributor's work,
  light and tight): after the gate and before anything is staged, when the report of the worktree's hand-back record
  (refused, stale or ok) has a frictions file beside it (<report without .md>.frictions.jsonl, the flags and notes of
  tools\flag-friction.ps1), tools\intake.ps1 <unit> -Report <report> -Answered must find the coordinator's answer to
  each. Else nothing is brought (exit 2), each flag and note without an answer named, as intake.ps1 says it. A worktree
  with no record (a bring with -NoHandBack) has its unit found from the queue's record: of the entries of the list
  "builds" (..\axkit-management\builds beside the main checkout, or -Lists, this script's tests) that
  tools\assign.ps1 marked taken with this worktree, the one taken last; else from the unit file whose "worktree" field
  is this worktree (units\<unit>.json of the work folder, %TEMP%\axkit-work or -WorkFolder). The report is the unit
  file's "report" field when it has one, or else reports\<unit>.md in the work folder; a report
  with no frictions file meets nothing here. -NoHandBack does not pass it;
  -Unanswered '<why>' does, the why printed and kept in the bring's entry of the record of brings ("unanswered"); an
  -Unanswered with no why is a usage error (exit 2). -Look says whether the flags and notes are answered and refuses
  nothing.

  A commit of the worktree that holds a kept file is not brought at all (exit 1, each file named with its row): the
  coordinator settles that by hand. What the worktree has not committed is committed there, without the kept files
  (the item line is -Item, or none), and then git cherry-pick -n stages every commit since the common base here,
  uncommitted, one after the other. The kept files the worktree changed stay as they are there and are named, each
  with its row. A refusal after the worktree's files were staged (git add or git commit refused there, as the
  commit-msg hook refuses an item whose words are not found; a pick git stopped; a conflict not settled) leaves the
  worktree as the bring found it, "Left as the bring found it: ...": its index put back as it was (git read-tree of
  the tree written before the git add), and its HEAD back on the commit it stood on where the bring committed there
  (git reset --soft), never a file of it, so that its hand-back record still holds for the next bring (2026-12-26: a
  refused item left the files staged, and the next bring said "stale state"). The commit the bring made stays in
  git's objects, so the cherry-picks the refusal names still find it. -Look prints the same page as it would be and changes nothing, in the checkout or in the worktree; it
  also says whether the hand-back holds (and the command that mends it when it does not, refusing nothing), each file
  this checkout changed since the work's base (git diff --name-only <base> HEAD, marked "(the work changes it too)"
  where it does), and, for each other worktree git names that is not yet brought (the record of brings holds no entry
  of its name at the commit it stands on), the files it changes, committed or not, that this work changes too.

  Several builders work at once, so every bring after the first met conflicts in the same files, each settled by hand
  (2026-12-20). A conflict of five kinds is settled here, each file named in one line with how:
  - A list every builder adds an entry to (docs\axKit\owed.json, docs\axKit\quiet-keys.json, docs\axKit\planted-faults.json,
    docs\axKit\test-proofs.json, docs\axKit\developer-documents.json (a new page under docs\axKit is named there),
    whose entries are a line each, so that a builder's new check comes with its planted fault (the inventory of the
    errors of 2026-12-23: every entry was the coordinator's at the bring), and the Unreleased section
    of CHANGELOG.md): the three versions are compared entry by entry (an entry is a line; a JSON entry without its
    comma). What either side put in is kept, both where both put one in at one place, in the list's own order (at
    the end of a JSON list, the commit's after this checkout's; at the top of the changelog, the commit's first); an
    entry one side took out or changed goes when the other side left it alone; an entry already there is not put in
    twice; a JSON file must still read. When both sides changed or took out one entry differently, or one put an
    entry in among entries the other changed, or both changed the lines around the list, the file is not settled.
  - A generated page, one that tools\pages.ps1 -Written names (the one list of them): this checkout's version is
    taken and staged first, before pages.ps1 is asked anything (2026-12-22: a JSON page holding conflict marks made
    its run fail, and every file was then "not settled"); the pages are written again from the sources below, once
    nothing else is in conflict, or by the commit step's -Pages.
  - A document (a .md file) in conflict inside a paragraph written as one long line (a SPEC.md, a CLAUDE.md): the
    three versions are split into phrases after "; ", ", ", ". " and ": ", merged by git merge-file, and joined again,
    with this checkout's line ends and byte order mark. When the phrase merge conflicts too, the file is left as git
    left it and goes on to the question below ("Not merged phrase by phrase: <path>: <why>."). Never so a statement of
    the repository (PRIVACY.md, SECURITY.md, a LICENSE file), the root CLAUDE.md or a file the guard's table keeps:
    such a conflict is named, "Not settled: <path>: <why>, never merged phrase by phrase", and left as git left it.
  - Any other file: which files a script writes is known by tools\pages.ps1 alone, so it is asked by running it.
    It writes every page again from the sources as they now stand, the conflicts' marks left in place; a file it wrote
    over, without a mark, is a page, staged as written, with every other page the run changed (the staged result
    is then true, and the commit step's -Pages finds nothing to write). A file it did not write is kept by hand: then
    nothing of the run stays, since a page written from a file still in conflict is not true (each conflicted file
    gets its marks back, every other file the run changed is put back as staged). The run takes some minutes and is
    made only when such a conflict comes.
  - A file a run of the windows writes (docs\axKit\window-commands.json, the command inventory, and
    docs\axKit\workflow-graph.json, the graph written with it; tools\run-scripts.ps1 -Inventory write, never by hand
    and never by pages.ps1): this checkout's version is taken whole, before any page is written from it. Joining the
    text of two runs could give a file that reads and still holds rows no run of any code gave; this checkout's is
    what a run gave for the code here, and the rows of the work brought are given again by a run of its windows over
    the code as it now stands. That run is owed, and said at the end with its command: the apps whose part of the
    file the work changed (each element of a list of the file that has an "app", compared as JSON between the
    commit's version and the one before it) and the apps whose window scripts (tests\scripts\<app>) it changed.
  When every conflict of a commit is settled, git's note of the pick is let go (git cherry-pick --quit) and the next
  commit follows; the bring ends with no note of a pick left. A conflict not settled stops the bring as before: the
  files are named, each with why, the checkout is left as git left it (git cherry-pick --abort takes back all that
  was brought), and the later commits not yet brought are named with the command that brings them.

  When commits were brought, a builder's time is kept: one line of kind "builder" in the log of times
  (tools\time-log.ps1, printed by tools\times.ps1), from the making of the worktree (when git made its folder of
  .git\worktrees, the moment the agent was started in it) to the end of the bring, its "what" the -Item words or the
  worktree's name, "passed" when every conflict was settled here. It is written only where tools\time-log.ps1 and its
  two helpers are beside this script, inside a try: nothing of it changes the bring's answer.

  When commits were brought, the bring is also written down: one line in the record of brings, axkit-brought.json in
  git's common folder of this checkout (never a tracked file), with the worktree's name, the commit it stood on, the
  commit brought, the time and the -Item words, "settled" here or by hand (tools\bring-record.ps1, through
  tools\tracking-lines.ps1). git never sees a brought commit on main, since the bring stages it with cherry-pick -n;
  this record is how tools\session-start.ps1 tells the worktrees brought from those not yet brought. Written only where
  the two helpers are beside this script, inside a try: nothing of it changes the bring's answer.

  At the end of a bring that ends well, and of -Look, a section "What the commit will meet" says what to settle before
  tools\commit.ps1, a line for each thing it has to say and nothing when there is none (the night of 2026-12-21: four
  notes files split by hand after the commit's first test run, and two window scripts of one number in one folder):
  - each notes file the work brought changed, against the limit of NotesTests: "Notes over the limit: <path> is <n>
    bytes, at most <limit> (NotesTests): split it ..." or "Notes under the limit: <path> is <n> bytes, <left> left of
    <limit> (NotesTests).". The limit (NotesAtMost) and which files count are read from the test's own source,
    tests\AxKit.Tests\NotesTests.cs, never typed here; the bytes are counted without carriage returns, as the test
    counts them. When the source does not read, and the work changed a .md file, "Notes not measured: <why>".
  - with -Look: each changed line of the worktree that holds "Security rule SR-" or "Outside call," (commit.ps1's own
    marker), named with its file, and that commit.ps1 will ask for -SecondReader.
  - each window script the work added (tests\scripts\<app>\NN-*.txt, an NNb- one by its own number) whose number another
    script of its folder has: "Window scripts with one number in <folder>: <one> (brought) and <other> (here) both have
    <number>; renumber the one brought before the commit.".
  After a bring the files are measured as staged here; for -Look, as they stand in the worktree. Neither changes the
  exit code.

  -TakeBack takes the last bring of the worktree back out of this checkout, before it is committed (2026-12-23: a
  bring taken back by hand, thirteen files restored by name and its entry cut out of the record by hand). The bring
  is the record's last entry of that worktree; refused when the record has none, or when this checkout's last commit
  was made after the bring (it may hold the work: a person's git revert). Every file the worktree's work changed from
  the commit it stood on to the commit brought, and every generated page, that differs here from the last commit is
  put back as that commit has it (a file new in the bring is removed); any other change here is left and named; git's
  note of a pick goes; the entry goes from the record. With -Look it says the same and changes nothing.

  -Clear judges every worktree under .claude\worktrees against this checkout's HEAD (the maintainer's words of
  2026-12-22, and his answer of 2026-12-24: the tool removes the worktrees after its check, the branches stay his).
  First by the record of brings: a clean worktree the record holds at its head, whose bring is on origin/main (a
  commit there, not older than the bring, changes every file it carried, generated pages aside), is removable even
  where main changed its lines since ("brought: the record holds it at its head, its unit pushed"). Every other one
  is judged by its lines, never by git's count of commits ahead, which says nothing once a bring copied the content: for each file the
  worktree changed since its common base with HEAD, committed or not (the generated pages aside), every line it added
  (a line of the file as the worktree holds it that the base's file lacks) must be in HEAD's file, and a file it took
  out must be gone from HEAD too. A worktree that holds anything HEAD lacks, changes not committed among them, is
  kept and named with the count and the files; so is a locked one (a running agent's), the one the command runs in,
  and one whose folder is gone. Each is labelled by its bring's -Item words in the record of brings, else the brief
  of the folder of the briefs (..\axkit-management\.process, or -BriefFolder) that names it, else its first files.
  Without -Write nothing is removed: each would-be removal is named. With -Write each held worktree goes with git
  worktree remove (with --force where its changes not committed are all held, which git asks for then), and the
  branches it leaves are written as one block of "git branch -D <name>" lines into a file (-BranchFile, else a new one
  in %TEMP%\axkit-work), for the maintainer to run; no branch is deleted here (the guard's G6).

  Exit 0 when the work is brought (or nothing was to be), 1 when a commit holds a kept file, a conflict is not
  settled or git refused (-TakeBack: a commit after the bring; -Clear: a removal git refused), 2 on a usage error, a
  checkout not clean, a hand-back that does not hold or a flag or note not answered.

.EXAMPLE
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Look
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Item 'the page of what a change touches'
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Item 'the page of what a change touches' -NoHandBack 'started before the hand-back existed'
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Item 'the page of what a change touches' -Unanswered 'the flags are answered on the item already'
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -TakeBack -Look
  .\tools\bring.ps1 -Clear
  .\tools\bring.ps1 -Clear -Write

.ROLE
  Group: coordinator
  For: coordinator
  Why: it brings your work to main's checkout once your report and diff are read
  Example: .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Look
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)][string]$Worktree = '',
    [string]$Item = '',
    [switch]$Look,
    [switch]$TakeBack,
    [switch]$Clear,
    [switch]$Write,
    [string]$BranchFile = '',
    [string]$BriefFolder = '',
    [string]$NoHandBack = '',
    [string]$HandBackFolder = '',
    [string]$Unanswered = '',
    [string]$WorkFolder = '',
    [string]$Lists = ''
)

# From the first git call on, a line git writes as an error must not end the script (Windows PowerShell 5.1 turns
# it into a terminating error under Stop); every exit code is read instead.
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'hand-back-record.ps1') -PathType Leaf)) {
    Write-Host 'Nothing brought: tools\hand-back-record.ps1 is not beside this script, so neither the hand-back nor the kept paths can be read.'
    exit 2
}
. (Join-Path $PSScriptRoot 'hand-back-record.ps1')
$passedOver = $PSBoundParameters.ContainsKey('NoHandBack')
if ($passedOver -and -not $NoHandBack.Trim()) {
    Write-Host "Give the why with it: -NoHandBack '<why the work comes without its hand-back>'; it is kept in the record of brings."
    exit 2
}
$passedUnanswered = $PSBoundParameters.ContainsKey('Unanswered')
if ($passedUnanswered -and -not $Unanswered.Trim()) {
    Write-Host "Give the why with it: -Unanswered '<why the work comes with flags or notes not answered>'; it is kept in the record of brings."
    exit 2
}

# A path as git and the folder list write it, for comparing: forward slashes, no end slash, case aside.
function Format-FolderPath([string]$text) {
    return ($text -replace '\\', '/').TrimEnd('/').ToLowerInvariant()
}

# The guard's kept paths (ConvertTo-PathRegex, Test-KeptPath, Read-KeptEntries), the notes' limit as NotesTests has it
# (Read-NotesLimit, Test-NotesPath) and a window script's number (Get-ScriptNumber) are in tools\hand-back-record.ps1,
# dot-sourced at the top, with Test-HandBack, the hand-back's gate.

# The paths a worktree changed and has not committed, from git status; of a rename both names.
function Get-UncommittedPaths([string]$folder) {
    $paths = New-Object System.Collections.ArrayList
    $lines = @(& git -C $folder -c core.quotepath=false status --porcelain --untracked-files=all)
    foreach ($line in $lines) {
        $text = [string]$line
        if ($text.Length -lt 4) { continue }
        foreach ($name in ($text.Substring(3) -split ' -> ', 2)) {
            $clean = $name.Trim()
            if ($clean.Length -ge 2 -and $clean.StartsWith('"') -and $clean.EndsWith('"')) { $clean = $clean.Substring(1, $clean.Length - 2) }
            if ($clean -and -not $paths.Contains($clean)) { [void]$paths.Add($clean) }
        }
    }
    return $paths.ToArray()
}

function Stop-Bring([string]$sentence, [int]$code) {
    Write-Host $sentence
    exit $code
}

# The lists every builder adds an entry to, settled entry by entry when both sides changed them (the header says how):
# the path, the line that opens the list (a JSON list ends at the first line after it that is only a closing bracket,
# as tools\tracking-lines.ps1 reads it; the changelog's section at the next heading), and where a new entry goes
# (owed.ps1 and quiet-keys.ps1 add at the end, the changelog's newest line is its first).
$entryLists = @(
    [pscustomobject]@{ Path = 'docs/axKit/owed.json'; Open = '^\s*"owed":\s*\[\s*$'; Json = $true; NewestFirst = $false },
    [pscustomobject]@{ Path = 'docs/axKit/quiet-keys.json'; Open = '^\s*"keys":\s*\[\s*$'; Json = $true; NewestFirst = $false },
    [pscustomobject]@{ Path = 'docs/axKit/planted-faults.json'; Open = '^\s*"entries":\s*\[\s*$'; Json = $true; NewestFirst = $false },
    [pscustomobject]@{ Path = 'docs/axKit/test-proofs.json'; Open = '^\s*"entries":\s*\[\s*$'; Json = $true; NewestFirst = $false },
    [pscustomobject]@{ Path = 'docs/axKit/developer-documents.json'; Open = '^\s*"entries":\s*\[\s*$'; Json = $true; NewestFirst = $false },
    [pscustomobject]@{ Path = 'CHANGELOG.md'; Open = '^## Unreleased\s*$'; Json = $false; NewestFirst = $true }
)

# The paths git left unmerged in a folder, each with the object of its stages: 1 the common base, 2 this checkout's,
# 3 the commit being brought ('' for a stage that is not there).
function Get-UnmergedStages([string]$folder) {
    $byPath = [ordered]@{}
    foreach ($line in @(& git -C $folder -c core.quotepath=false ls-files -u)) {
        $text = [string]$line
        $tab = $text.IndexOf("`t")
        if ($tab -lt 0) { continue }
        $fields = $text.Substring(0, $tab) -split ' '
        $path = $text.Substring($tab + 1)
        if (-not $byPath.Contains($path)) { $byPath[$path] = [pscustomobject]@{ Path = $path; Base = ''; Ours = ''; Theirs = '' } }
        if ($fields[2] -eq '1') { $byPath[$path].Base = $fields[1] }
        elseif ($fields[2] -eq '2') { $byPath[$path].Ours = $fields[1] }
        elseif ($fields[2] -eq '3') { $byPath[$path].Theirs = $fields[1] }
    }
    return @($byPath.Values)
}

# The bytes of one object of git, as stored: read from git's output stream as bytes, never as text.
function Get-GitBytes([string]$folder, [string]$object) {
    $start = New-Object Diagnostics.ProcessStartInfo 'git'
    $start.Arguments = '-C "' + $folder + '" cat-file blob ' + $object
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.CreateNoWindow = $true
    $process = [Diagnostics.Process]::Start($start)
    $memory = New-Object IO.MemoryStream
    $process.StandardOutput.BaseStream.CopyTo($memory)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "git cat-file blob $object ended with exit code $($process.ExitCode)" }
    return , $memory.ToArray()
}

# A text's lines (without their ends) and whether it starts with a byte order mark.
function Split-TextLines([byte[]]$bytes) {
    $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $skip = 0
    if ($bom) { $skip = 3 }
    $text = (New-Object Text.UTF8Encoding($false)).GetString($bytes, $skip, $bytes.Length - $skip)
    return [pscustomobject]@{ Bom = $bom; Lines = [string[]]($text -split '\r?\n') }
}

# The lines from one place to the one before another, as an array (never PowerShell's range, which counts down).
function Get-LineSlice([string[]]$lines, [int]$from, [int]$to) {
    $slice = New-Object System.Collections.Generic.List[string]
    for ($n = $from; $n -lt $to; $n++) { $slice.Add($lines[$n]) }
    return , $slice.ToArray()
}

# A version of a list file in three parts: the lines up to the list's opening line, the entries (a JSON entry without
# its comma), the lines from the list's end on; $null when the list is not found.
function Get-ListParts([string[]]$lines, $list) {
    $open = -1
    for ($n = 0; $n -lt $lines.Length; $n++) { if ($lines[$n] -match $list.Open) { $open = $n; break } }
    if ($open -lt 0) { return $null }
    $close = -1
    for ($n = $open + 1; $n -lt $lines.Length; $n++) {
        if ($list.Json -and $lines[$n] -match '^\s*\]\s*,?\s*$') { $close = $n; break }
        if (-not $list.Json -and $lines[$n].StartsWith('## ')) { $close = $n; break }
    }
    if ($close -lt 0) {
        if ($list.Json) { return $null }
        $close = $lines.Length
    }
    $entries = Get-LineSlice $lines ($open + 1) $close
    if ($list.Json) { $entries = [string[]]@($entries | ForEach-Object { $_ -replace ',\s*$', '' }) }
    return [pscustomobject]@{ Head = (Get-LineSlice $lines 0 ($open + 1)); Entries = $entries; Tail = (Get-LineSlice $lines $close $lines.Length) }
}

# Of three versions of the lines outside a list: the one side's that changed them, either when both are alike; $null
# when both changed them, differently.
function Select-OneSide([string[]]$baseLines, [string[]]$ourLines, [string[]]$theirLines) {
    $baseText = $baseLines -join "`n"
    $ourText = $ourLines -join "`n"
    $theirText = $theirLines -join "`n"
    if ($ourText -ceq $theirText -or $theirText -ceq $baseText) { return , $ourLines }
    if ($ourText -ceq $baseText) { return , $theirLines }
    return $null
}

# One side's entries against the base's, by their longest common run (the lines alike at both ends set aside first):
# for each base entry whether the side kept it, and the side's own entries in each gap (gap n is before base entry n,
# the last gap after the last).
function Get-Alignment([string[]]$baseEntries, [string[]]$sideEntries) {
    $count = $baseEntries.Length
    $sideCount = $sideEntries.Length
    $kept = New-Object 'bool[]' $count
    $gaps = New-Object 'System.Collections.Generic.List[string][]' ($count + 1)
    for ($g = 0; $g -le $count; $g++) { $gaps[$g] = New-Object System.Collections.Generic.List[string] }
    $front = 0
    while ($front -lt $count -and $front -lt $sideCount -and $baseEntries[$front] -ceq $sideEntries[$front]) { $kept[$front] = $true; $front++ }
    $back = 0
    while ($back -lt ($count - $front) -and $back -lt ($sideCount - $front) -and $baseEntries[$count - 1 - $back] -ceq $sideEntries[$sideCount - 1 - $back]) {
        $kept[$count - 1 - $back] = $true
        $back++
    }
    $rows = $count - $front - $back
    $columns = $sideCount - $front - $back
    $longest = New-Object 'int[,]' ($rows + 1), ($columns + 1)
    for ($i = $rows - 1; $i -ge 0; $i--) {
        for ($j = $columns - 1; $j -ge 0; $j--) {
            if ($baseEntries[$front + $i] -ceq $sideEntries[$front + $j]) { $longest[$i, $j] = $longest[($i + 1), ($j + 1)] + 1 }
            else {
                $down = $longest[($i + 1), $j]
                $across = $longest[$i, ($j + 1)]
                $longest[$i, $j] = [Math]::Max($down, $across)
            }
        }
    }
    $i = 0
    $j = 0
    while ($i -lt $rows -and $j -lt $columns) {
        if ($baseEntries[$front + $i] -ceq $sideEntries[$front + $j]) { $kept[$front + $i] = $true; $i++; $j++ }
        elseif ($longest[($i + 1), $j] -ge $longest[$i, ($j + 1)]) { $i++ }
        else { $gaps[$front + $i].Add($sideEntries[$front + $j]); $j++ }
    }
    while ($j -lt $columns) { $gaps[$front + $rows].Add($sideEntries[$front + $j]); $j++ }
    return [pscustomobject]@{ Kept = $kept; Gaps = $gaps }
}

# The changes of one side, in order: each the base entries From up to To it took out (none when From equals To) and
# the gaps From to To its own entries are in.
function Get-Changes($alignment, [int]$count) {
    $changes = New-Object System.Collections.ArrayList
    $g = 0
    while ($g -le $count) {
        if ($g -lt $count -and -not $alignment.Kept[$g]) {
            $from = $g
            while ($g -lt $count -and -not $alignment.Kept[$g]) { $g++ }
            $to = $g
        } elseif ($alignment.Gaps[$g].Count -gt 0) {
            $from = $g
            $to = $g
        } else {
            $g++
            continue
        }
        $own = New-Object System.Collections.Generic.List[string]
        for ($n = $from; $n -le $to; $n++) { $own.AddRange($alignment.Gaps[$n]) }
        [void]$changes.Add([pscustomobject]@{ From = $from; To = $to; Text = ($own -join "`n") })
        $g = $to + 1
    }
    return , $changes.ToArray()
}

# The entries of both sides joined: an entry either side put in is kept, in the list's own order where both put one
# in at one place; an entry one side took out or changed goes, when the other left it alone; the same change on both
# sides is made once. Reason is set, and nothing joined, when both sides changed or took out one entry differently,
# or one side put an entry in among entries the other changed. An entry put in by the commit brought that is already
# there is not put in twice.
function Join-Entries([string[]]$baseEntries, [string[]]$ourEntries, [string[]]$theirEntries, [bool]$newestFirst) {
    $count = $baseEntries.Length
    $ours = Get-Alignment $baseEntries $ourEntries
    $theirs = Get-Alignment $baseEntries $theirEntries
    $ourChanges = Get-Changes $ours $count
    $theirChanges = Get-Changes $theirs $count
    $skipTheirs = New-Object 'bool[]' ($count + 1)
    foreach ($mine in $ourChanges) {
        foreach ($other in $theirChanges) {
            $inside = ($other.From -eq $other.To -and $mine.From -lt $other.From -and $other.From -lt $mine.To) -or
                ($mine.From -eq $mine.To -and $other.From -lt $mine.From -and $mine.From -lt $other.To)
            if ($inside) { return [pscustomobject]@{ Reason = 'one side put an entry in among entries the other side changed or took out.'; Entries = $null; Counts = '' } }
            $overlap = $mine.From -lt $other.To -and $other.From -lt $mine.To
            if (-not $overlap) { continue }
            if ($mine.From -eq $other.From -and $mine.To -eq $other.To -and $mine.Text -ceq $other.Text) {
                for ($n = $other.From; $n -le $other.To; $n++) { $skipTheirs[$n] = $true }
                continue
            }
            return [pscustomobject]@{ Reason = 'both sides changed or took out the same entry, differently.'; Entries = $null; Counts = '' }
        }
    }
    $joined = New-Object System.Collections.Generic.List[string]
    $fromTheirs = New-Object System.Collections.Generic.List[bool]
    for ($g = 0; $g -le $count; $g++) {
        $ourGap = @($ours.Gaps[$g] | ForEach-Object { [pscustomobject]@{ Text = $_; Theirs = $false } })
        $theirGap = @()
        if (-not $skipTheirs[$g]) { $theirGap = @($theirs.Gaps[$g] | ForEach-Object { [pscustomobject]@{ Text = $_; Theirs = $true } }) }
        $inOrder = $ourGap + $theirGap
        if ($newestFirst) { $inOrder = $theirGap + $ourGap }
        foreach ($one in $inOrder) { $joined.Add($one.Text); $fromTheirs.Add($one.Theirs) }
        if ($g -lt $count -and $ours.Kept[$g] -and $theirs.Kept[$g]) { $joined.Add($baseEntries[$g]); $fromTheirs.Add($false) }
    }
    # An entry the commit brought that this side holds already stays once.
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    for ($n = 0; $n -lt $joined.Count; $n++) { if (-not $fromTheirs[$n] -and $joined[$n].Trim()) { [void]$seen.Add($joined[$n]) } }
    $result = New-Object System.Collections.Generic.List[string]
    $newHere = @($ourEntries | Where-Object { $_.Trim() -and $baseEntries -cnotcontains $_ }).Count
    $newThere = 0
    for ($n = 0; $n -lt $joined.Count; $n++) {
        if ($fromTheirs[$n] -and $joined[$n].Trim()) {
            if (-not $seen.Add($joined[$n])) { continue }
            $newThere++
        }
        $result.Add($joined[$n])
    }
    $gone = @($baseEntries | Where-Object { $_.Trim() -and $result -cnotcontains $_ }).Count
    $counts = "$newHere new here, $newThere new from the work brought"
    if ($gone -gt 0) { $counts += ", $gone taken out" }
    return [pscustomobject]@{ Reason = ''; Entries = $result.ToArray(); Counts = $counts }
}

# One list file left unmerged, settled: the three versions read from git, joined (Join-Entries), the result written
# with this checkout's line ends and checked (a JSON file must read). Reason is set, and nothing written, when it
# cannot be settled so.
function New-Refusal([string]$why) {
    return [pscustomobject]@{ Reason = $why; Counts = '' }
}

function Merge-EntryFile($file, $list) {
    if (-not $file.Base -or -not $file.Ours -or -not $file.Theirs) { return (New-Refusal 'one side took the file out, or both made it.') }
    try {
        $baseText = Split-TextLines (Get-GitBytes $root $file.Base)
        $ourText = Split-TextLines (Get-GitBytes $root $file.Ours)
        $theirText = Split-TextLines (Get-GitBytes $root $file.Theirs)
    } catch { return (New-Refusal "its versions could not be read ($($_.Exception.Message)).") }
    $baseParts = Get-ListParts $baseText.Lines $list
    $ourParts = Get-ListParts $ourText.Lines $list
    $theirParts = Get-ListParts $theirText.Lines $list
    if ($null -eq $baseParts -or $null -eq $ourParts -or $null -eq $theirParts) { return (New-Refusal 'its list is not where it was in every version.') }
    $head = Select-OneSide $baseParts.Head $ourParts.Head $theirParts.Head
    $tail = Select-OneSide $baseParts.Tail $ourParts.Tail $theirParts.Tail
    if ($null -eq $head -or $null -eq $tail) { return (New-Refusal 'both sides changed the lines around the list, differently.') }
    $joined = Join-Entries $baseParts.Entries $ourParts.Entries $theirParts.Entries $list.NewestFirst
    if ($joined.Reason) { return (New-Refusal $joined.Reason) }
    $entries = @($joined.Entries)
    if ($list.Json) {
        $withCommas = New-Object System.Collections.Generic.List[string]
        for ($n = 0; $n -lt $entries.Count; $n++) {
            if ($n -lt $entries.Count - 1) { $withCommas.Add($entries[$n] + ',') } else { $withCommas.Add($entries[$n]) }
        }
        $entries = $withCommas.ToArray()
    }
    $full = Join-Path $root ($file.Path -replace '/', '\')
    $newline = "`n"
    if ((Test-Path -LiteralPath $full) -and [IO.File]::ReadAllText($full).Contains("`r`n")) { $newline = "`r`n" }
    $text = (@($head) + @($entries) + @($tail)) -join $newline
    if ($list.Json) {
        try { $null = $text | ConvertFrom-Json -ErrorAction Stop } catch { return (New-Refusal 'the joined list does not read as JSON.') }
    }
    $body = (New-Object Text.UTF8Encoding($false)).GetBytes($text)
    if ($ourText.Bom) { $body = [byte[]]@(0xEF, 0xBB, 0xBF) + $body }
    [IO.File]::WriteAllBytes($full, $body)
    return [pscustomobject]@{ Reason = ''; Counts = $joined.Counts }
}

# The files a run of the windows writes, settled by taking this checkout's version (the header says why), and the apps
# whose window runs are owed for them, gathered over every commit brought ('?' when the apps of a file could not be
# told).
$runWritten = @('docs/axKit/window-commands.json', 'docs/axKit/workflow-graph.json')
$owedApps = New-Object 'System.Collections.Generic.SortedSet[string]' ([StringComparer]::Ordinal)
$owedFiles = New-Object System.Collections.Generic.List[string]

# Each app's part of one version of such a file, as text: every element with an "app" of every list at the file's
# top (the inventory's apps; the graph's apps and nodes), as JSON. An empty table for no version; an error when it
# does not read.
function Get-AppParts([string]$object) {
    $parts = @{}
    if (-not $object) { return $parts }
    $text = (Split-TextLines (Get-GitBytes $root $object)).Lines -join "`n"
    $document = $text | ConvertFrom-Json -ErrorAction Stop
    foreach ($property in $document.PSObject.Properties) {
        foreach ($element in @($property.Value)) {
            if ($null -eq $element -or $element -is [string] -or $element -is [ValueType]) { continue }
            if (-not $element.PSObject.Properties['app']) { continue }
            $app = [string]$element.app
            if (-not $app) { continue }
            $part = $property.Name + ': ' + ($element | ConvertTo-Json -Depth 40 -Compress)
            if ($parts.ContainsKey($app)) { $parts[$app] += "`n" + $part } else { $parts[$app] = $part }
        }
    }
    return $parts
}

# One file a run of the windows writes, left unmerged: this checkout's version taken and staged, and the apps whose
# runs are owed added to the list. Reason is set, and nothing changed, when this checkout has no version of it.
function Use-OwnVersion($file, [string]$commit) {
    if (-not $file.Ours) { return (New-Refusal 'this checkout has no version of it, and a run of the windows writes it.') }
    try {
        $before = Get-AppParts $file.Base
        $after = Get-AppParts $file.Theirs
        foreach ($app in @(@($before.Keys) + @($after.Keys) | Select-Object -Unique)) {
            if ([string]$before[$app] -cne [string]$after[$app]) { [void]$owedApps.Add($app) }
        }
    } catch { [void]$owedApps.Add('?') }
    foreach ($path in @(& git -C $root -c core.quotepath=false diff-tree --no-commit-id --name-only -r $commit -- tests/scripts)) {
        $parts = ([string]$path).Trim() -split '/'
        if ($parts.Count -ge 4) { [void]$owedApps.Add($parts[2]) }
    }
    & git -C $root checkout --ours -- $file.Path
    if ($LASTEXITCODE -ne 0) { return (New-Refusal "git could not take this checkout's version (exit code $LASTEXITCODE).") }
    & git -C $root add -- $file.Path
    if (-not $owedFiles.Contains($file.Path)) { $owedFiles.Add($file.Path) }
    return [pscustomobject]@{ Reason = ''; Counts = '' }
}

# The window runs owed for the files settled so, in one line with the command that gives their rows again.
function Write-OwedRuns {
    if ($owedFiles.Count -eq 0) { return }
    $apps = @($owedApps | Where-Object { $_ -ne '?' })
    $folders = @($apps | Where-Object { Test-Path -LiteralPath (Join-Path $root "tests\scripts\$_") -PathType Container } | ForEach-Object { "tests\scripts\$_" })
    $which = if ($apps.Count -gt 0) { 'of ' + ($apps -join ', ') } else { 'of the work brought' }
    if ($owedApps.Contains('?')) { $which += ' (and of apps that could not be told: a version of the file does not read)' }
    $command = '.\tools\run-scripts.ps1 <the scripts of the work brought> -Inventory write'
    if ($folders.Count -gt 0 -and -not $owedApps.Contains('?')) { $command = '.\tools\run-scripts.ps1 ' + ($folders -join ' ') + ' -Inventory write' }
    Write-Host ("Owed: the window runs $which, since this checkout's " + ($owedFiles -join ' and ') + " was kept: $command, then .\tools\workflows.ps1, and commit what they write.")
}

# A builder's time, from the making of its worktree to the end of this bring, as one line of the log of times (the
# header says why). Only where the helpers are beside this script, and nothing here may change the bring's answer.
function Write-BuilderTime([bool]$passed) {
    try {
        $helpers = @('siblings.ps1', 'work-folders.ps1', 'time-log.ps1')
        foreach ($helper in $helpers) { if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $helper))) { return } }
        $gitFolder = [string](@(& git -C $wt rev-parse --absolute-git-dir 2>$null))[0]
        $started = $null
        if ($gitFolder -and (Test-Path -LiteralPath $gitFolder -PathType Container)) { $started = [IO.Directory]::GetCreationTime($gitFolder) }
        elseif (Test-Path -LiteralPath $wt -PathType Container) { $started = [IO.Directory]::GetCreationTime($wt) }
        if ($null -eq $started) { return }
        foreach ($helper in $helpers) { . (Join-Path $PSScriptRoot $helper) }
        $what = $name
        if ($Item.Trim()) { $what = $Item.Trim() }
        Write-TimeLine 'builder' $what $started $passed
    } catch { }
}

# The record of what was brought, one line in git's own folder of this checkout (the header says why). Only where
# its helpers are beside this script, and nothing here may change the bring's answer.
function Write-BroughtRecord([bool]$settledHere) {
    try {
        $helpers = @('tracking-lines.ps1', 'bring-record.ps1')
        foreach ($helper in $helpers) { if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $helper))) { return } }
        foreach ($helper in $helpers) { . (Join-Path $PSScriptRoot $helper) }
        Write-BroughtLine $root $name $base $wtHead $Item $settledHere $NoHandBack
        # The why of -Unanswered goes on the entry just written, as "unanswered", beside a "noHandBack".
        $why = ($Unanswered -replace '[\x00-\x1F]', ' ').Trim()
        if (-not $why) { return }
        $broughtText = Read-TrackingFile (Get-BroughtFile $root) '^\s*"brought":\s*\[\s*$'
        if ($null -eq $broughtText) { return }
        $kept = @(Get-TrackingEntries $broughtText | Where-Object { $_.Trim() })
        if ($kept.Count -eq 0) { return }
        $last = $kept[$kept.Count - 1].TrimEnd()
        if (-not $last.EndsWith('}')) { return }
        $kept[$kept.Count - 1] = $last.Substring(0, $last.Length - 1) + ', "unanswered": ' + (ConvertTo-JsonText $why) + '}'
        Save-TrackingFile $broughtText ([string[]]$kept)
    } catch { }
}

# The unit the queue gave this worktree: of the entries of the list "builds" that tools\assign.ps1 marked taken with a
# worktree of this name, the one taken last (an earlier unit's entry keeps its Taken by); '' for none. The list and its
# entries are read by the queue's own functions: tools\wave.ps1, dot-sourced in this function's scope as
# tools\assign.ps1 dot-sources it. '' where those scripts are not beside this one.
function Get-QueueUnit {
    foreach ($helper in @('wave.ps1', 'siblings.ps1', 'tracking-lines.ps1', 'bring-record.ps1', 'items.ps1', 'test-slot.ps1')) {
        if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $helper))) { return '' }
    }
    # wave.ps1 sets this for its own git calls; the bring's own calls keep what they had.
    $locksBefore = $env:GIT_OPTIONAL_LOCKS
    try {
        . (Join-Path $PSScriptRoot 'wave.ps1') -Lists $Lists
        $where = Get-BuildsFolder
        if (-not (Test-Path -LiteralPath $where -PathType Container)) { return '' }
        $found = ''
        $latest = [DateTimeOffset]::MinValue
        foreach ($entry in @(Get-ListItems $where)) {
            if ((Get-TreeName (Get-TakenTree $entry)) -ine $name) { continue }
            $unitThere = "$(Get-ItemValue $entry.Document 'Unit')".Trim()
            if (-not $unitThere) { continue }
            $when = Get-TakenTime (Get-ItemValue $entry.Document 'Taken at')
            if ($found -and ($null -eq $when -or $when -le $latest)) { continue }
            $found = $unitThere
            if ($null -ne $when) { $latest = $when }
        }
        return $found
    } catch {
        Write-Host "The queue's record of builds could not be read: $($_.Exception.Message)"
        return ''
    } finally {
        $env:GIT_OPTIONAL_LOCKS = $locksBefore
    }
}

# The intake (the maintainer's words of 2026-12-27): when the report of the worktree's hand-back record has a frictions
# file beside it, tools\intake.ps1 -Answered says whether the coordinator answered each flag and note. Ran is false
# when there is no record, no report or no frictions file; Ok, whether each has its answer; Lines, what it said.
function Test-Intake($gateSaid) {
    $none = [pscustomobject]@{ Ran = $false; Ok = $true; Lines = @() }
    $unitName = ''
    $reportFile = ''
    if ($null -ne $gateSaid.Record) {
        $unitName = [string]$gateSaid.Record.unit
        $reportFile = [string]$gateSaid.Record.report
    }
    if (-not $reportFile) {
        # No record (a bring with -NoHandBack): the queue's record names the unit this worktree took, else a unit file
        # whose "worktree" field names it; the unit file may name the report; else the report is at reports\<unit>.md of
        # the work folder.
        $work = if ($WorkFolder) { $WorkFolder } else { Join-Path ([IO.Path]::GetTempPath()) 'axkit-work' }
        if (-not $unitName) { $unitName = Get-QueueUnit }
        $unitFile = ''
        if ($unitName) { $unitFile = Join-Path $work ('units\' + $unitName + '.json') }
        else {
            $units = Join-Path $work 'units'
            if (Test-Path -LiteralPath $units -PathType Container) {
                foreach ($one in @(Get-ChildItem -LiteralPath $units -Filter '*.json' -File)) {
                    try { $unitRead = [IO.File]::ReadAllText($one.FullName) | ConvertFrom-Json } catch { continue }
                    $says = [string]$unitRead.worktree
                    if ($says -and ((Format-FolderPath $says) -eq $wtKey -or (Split-Path -Leaf $says) -ieq $name)) { $unitFile = $one.FullName; $unitName = [string]$unitRead.unit; break }
                }
            }
        }
        if ($unitFile -and (Test-Path -LiteralPath $unitFile -PathType Leaf)) {
            try { $unitRead = [IO.File]::ReadAllText($unitFile) | ConvertFrom-Json } catch { $unitRead = $null }
            if ($null -ne $unitRead) {
                if (-not $unitName) { $unitName = [string]$unitRead.unit }
                if ([string]$unitRead.report) { $reportFile = [string]$unitRead.report }
            }
        }
        if (-not $reportFile -and $unitName) { $reportFile = Join-Path $work ('reports\' + $unitName + '.md') }
        if (-not $reportFile) { return $none }
        if ($null -eq $gateSaid.Record) { $gateSaid = [pscustomobject]@{ Record = [pscustomobject]@{ unit = $unitName; report = $reportFile } } }
    }
    $reportStem = if ($reportFile.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase)) { $reportFile.Substring(0, $reportFile.Length - 3) } else { $reportFile }
    if (-not (Test-Path -LiteralPath ($reportStem + '.frictions.jsonl') -PathType Leaf)) { return $none }
    $intakeScript = Join-Path $PSScriptRoot 'intake.ps1'
    if (-not (Test-Path -LiteralPath $intakeScript -PathType Leaf)) {
        return [pscustomobject]@{ Ran = $true; Ok = $false; Lines = @('tools\intake.ps1 is not beside this script, so the flags and notes beside the report cannot be judged.') }
    }
    $unitWords = [string]$gateSaid.Record.unit
    if (-not $unitWords.Trim()) { $unitWords = '<unit>' }
    $shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    $said = @(& $shell -NoProfile -ExecutionPolicy Bypass -File $intakeScript $unitWords -Report $reportFile -Answered 2>&1 | ForEach-Object { "$_" })
    return [pscustomobject]@{ Ran = $true; Ok = ($LASTEXITCODE -eq 0); Lines = $said }
}

# What the commit step will meet, said before it: the notes files the work brought changed, each against the limit of
# NotesTests, and each window script it added whose number another script of its folder has. $changed and $added are
# the paths the work changed and added, $readFrom the folder whose files are measured (this checkout after a bring,
# the worktree for -Look). Nothing here changes the exit code; nothing is said when there is nothing to say.
function Write-CommitMeets([string[]]$changed, [string[]]$added, [string]$readFrom, [string[]]$secondReader = @()) {
    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($text in $secondReader) { $lines.Add($text) }
    try {
        $limit = Read-NotesLimit
        if ($limit.Why) {
            if (@($changed | Where-Object { $_ -like '*.md' }).Count -gt 0) { $lines.Add("Notes not measured: $($limit.Why); the limit is NotesTests' own.") }
        } else {
            foreach ($path in @(Sort-Ordinal @($changed | Where-Object { Test-NotesPath $_ $limit.Rules }))) {
                $full = Join-Path $readFrom ($path -replace '/', '\')
                if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { continue }
                $bytes = [IO.File]::ReadAllBytes($full)
                # Without carriage returns, as NotesTests measures: the same on a checkout with either line end.
                $length = $bytes.LongLength
                foreach ($byte in $bytes) { if ($byte -eq 13) { $length-- } }
                if ($length -gt $limit.AtMost) { $lines.Add("Notes over the limit: $path is $length bytes, at most $($limit.AtMost) (NotesTests): split it by kind into a notes folder under a short index before the commit.") }
                else { $lines.Add("Notes under the limit: $path is $length bytes, $($limit.AtMost - $length) left of $($limit.AtMost) (NotesTests).") }
            }
        }
    } catch { $lines.Add("Notes not measured: $($_.Exception.Message)") }
    try {
        $said = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
        foreach ($path in @(Sort-Ordinal @($added | Where-Object { Get-ScriptNumber $_ }))) {
            $number = Get-ScriptNumber $path
            $folder = $path.Substring(0, $path.LastIndexOf('/'))
            $leaf = $path.Substring($path.LastIndexOf('/') + 1)
            $names = @()
            $onDisk = Join-Path $root ($folder -replace '/', '\')
            if (Test-Path -LiteralPath $onDisk -PathType Container) { $names += @(Get-ChildItem -LiteralPath $onDisk -File | ForEach-Object { $_.Name }) }
            $names += @($added | Where-Object { $_.StartsWith($folder + '/', [StringComparison]::OrdinalIgnoreCase) -and $_.IndexOf('/', $folder.Length + 1) -lt 0 } | ForEach-Object { $_.Substring($folder.Length + 1) })
            foreach ($other in @(Sort-Ordinal @($names | Select-Object -Unique))) {
                if ($other -ieq $leaf -or (Get-ScriptNumber "$folder/$other") -ne $number) { continue }
                $pair = @(Sort-Ordinal @($leaf, $other))
                if (-not $said.Add($folder + '/' + ($pair -join '|'))) { continue }
                $whose = @($pair | ForEach-Object { if (@($added) -icontains "$folder/$_") { "$_ (brought)" } else { "$_ (here)" } })
                $lines.Add("Window scripts with one number in ${folder}: $($whose -join ' and ') both have $number; renumber the one brought before the commit.")
            }
        }
    } catch { $lines.Add("Window scripts not compared: $($_.Exception.Message)") }
    if ($lines.Count -eq 0) { return }
    Write-Host 'What the commit will meet:'
    foreach ($text in $lines) { Write-Host "  $text" }
}

# The lines of the worktree, changed since the work's base, that hold a security rule or an outside call, as commit.ps1
# reads them (its marker), each named with its file; and, when there are any, the line that says commit.ps1 will ask
# for -SecondReader. A new file not yet tracked counts in whole, as commit.ps1 counts it. Nothing when there is none.
function Get-SecondReaderLines([string]$folder, [string]$from) {
    $marker = '//\s*(Security rule SR-\d+:|Outside call, \w)'
    $found = New-Object System.Collections.Generic.List[string]
    $named = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $file = ''
    foreach ($text in @(& git -C $folder -c core.quotepath=false diff --no-color --no-ext-diff -U0 $from 2>$null)) {
        $one = [string]$text
        if ($one.StartsWith('diff --git ')) { $file = ''; continue }
        if ($one.StartsWith('+++ b/')) { $file = $one.Substring(6); continue }
        if ($one.StartsWith('+++ ') -or $one.StartsWith('--- ')) { continue }
        if ($one.StartsWith('--- a/')) { continue }
        if (($one.StartsWith('+') -or $one.StartsWith('-')) -and $file -and $one -cmatch $marker) {
            $shown = $one.Substring(1).Trim()
            $found.Add("${file}: " + $shown.Substring(0, [Math]::Min(120, $shown.Length)))
            [void]$named.Add($file)
        }
    }
    foreach ($path in @(Get-UncommittedAdded $folder)) {
        $whole = Join-Path $folder ($path -replace '/', '\')
        if ($named.Contains($path) -or -not (Test-Path -LiteralPath $whole -PathType Leaf)) { continue }
        $hit = @(Select-String -LiteralPath $whole -Pattern $marker -CaseSensitive | Select-Object -First 1)
        if ($hit.Count -gt 0) {
            $shown = ([string]$hit[0].Line).Trim()
            $found.Add("${path}: " + $shown.Substring(0, [Math]::Min(120, $shown.Length)))
        }
    }
    if ($found.Count -eq 0) { return @() }
    $result = New-Object System.Collections.Generic.List[string]
    $result.Add("$($found.Count) changed line(s) hold a security rule or an outside call; commit.ps1 will ask for -SecondReader '<who read it a second time>' (or 'none, <why>'):")
    foreach ($text in $found) { $result.Add("  $text") }
    return $result.ToArray()
}

# The files a run of the windows records its passes in, as AxAutomate has it (RecordRun.File in
# tools\AxAutomate\RecordRun.cs, the record tools\run-scripts.ps1 -Record and tools\window-passes.ps1 write), read from
# that source and never typed here; none when it does not read.
function Get-RunRecordFiles {
    $source = Join-Path $root 'tools\AxAutomate\RecordRun.cs'
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { return @() }
    $found = [regex]::Match([IO.File]::ReadAllText($source), 'public\s+const\s+string\s+File\s*=\s*"([^"]+)"')
    if (-not $found.Success) { return @() }
    return @($found.Groups[1].Value)
}

# The one command that mends a hand-back that does not hold, run from the worktree's root: the unit and the report of
# its record when it has them. A path under the temporary folder is written from $env:TEMP, so that no account's path
# is printed.
function Get-MendCommand($said) {
    $unitWords = '<unit>'
    $reportWords = '<report file>'
    if ($null -ne $said.Record) {
        if ([string]$said.Record.unit) { $unitWords = [string]$said.Record.unit }
        if ([string]$said.Record.report) {
            $reportWords = [string]$said.Record.report
            $temp = [IO.Path]::GetTempPath()
            if ($reportWords.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase)) { $reportWords = '$env:TEMP\' + $reportWords.Substring($temp.Length) }
            if ($reportWords -match '\s') { $reportWords = '"' + $reportWords + '"' }
        }
    }
    return ".\tools\hand-back.ps1 -Unit $unitWords -Report $reportWords"
}

# For -Look, what else touches the files of the work: each file this checkout changed since the work's base (git diff
# --name-only <base> HEAD), marked when the work changes it too; and, for each other worktree of git's not yet brought
# (the record of brings holds no entry of its name at the commit it stands on), the files it changes, committed or
# not, that this work changes too.
function Write-Overlaps([string[]]$workFiles) {
    $short = $base.Substring(0, [Math]::Min(8, $base.Length))
    $here = @(& git -C $root -c core.quotepath=false diff --name-only $base $checkoutHead | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    if ($here.Count -eq 0) { Write-Host "Changed here since the work's base ${short}: nothing." }
    else {
        Write-Host "Changed here since the work's base ${short}: $($here.Count) file(s)."
        foreach ($path in @(Sort-Ordinal $here)) {
            if (@($workFiles) -contains $path) { Write-Host "  $path (the work changes it too)" } else { Write-Host "  $path" }
        }
    }
    $brought = @()
    try {
        if ((Test-Path -LiteralPath (Join-Path $PSScriptRoot 'tracking-lines.ps1')) -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'bring-record.ps1'))) {
            . (Join-Path $PSScriptRoot 'tracking-lines.ps1')
            . (Join-Path $PSScriptRoot 'bring-record.ps1')
            $brought = @((Read-BroughtEntries $root).Entries)
        }
    } catch { $brought = @() }
    $trees = New-Object System.Collections.ArrayList
    $current = $null
    foreach ($text in @(& git -C $root worktree list --porcelain)) {
        $lineText = [string]$text
        if ($lineText.StartsWith('worktree ')) {
            $current = [pscustomobject]@{ Path = $lineText.Substring(9); Head = '' }
            [void]$trees.Add($current)
        } elseif ($null -ne $current -and $lineText.StartsWith('HEAD ')) {
            $current.Head = $lineText.Substring(5).Trim()
        }
    }
    $said = 0
    foreach ($tree in $trees) {
        $key = Format-FolderPath $tree.Path
        if ($key -eq $checkoutTop -or $key -eq $wtKey -or -not $tree.Head) { continue }
        $folder = $tree.Path -replace '/', '\'
        if (-not (Test-Path -LiteralPath $folder -PathType Container)) { continue }
        $treeName = Split-Path -Leaf $folder
        if (@($brought | Where-Object { $_.Worktree -ieq $treeName -and $_.Head -ieq $tree.Head }).Count -gt 0) { continue }
        $otherBase = [string](@(& git -C $root merge-base $checkoutHead $tree.Head 2>$null))[0]
        $theirs = @()
        if ($otherBase) { $theirs = @(& git -C $folder -c core.quotepath=false diff --name-only $otherBase $tree.Head | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ }) }
        $theirs += @(Get-UncommittedPaths $folder)
        $shared = @(Sort-Ordinal @($theirs | Where-Object { @($workFiles) -contains $_ } | Select-Object -Unique))
        if ($shared.Count -eq 0) { continue }
        if ($said -eq 0) { Write-Host 'Worktrees not yet brought that change files this work changes:' }
        $said++
        Write-Host "  ${treeName}: $($shared -join ', ')"
    }
    if ($said -eq 0) { Write-Host 'No worktree not yet brought changes a file this work changes.' }
}

# The paths a worktree added and has not committed, from git status: untracked, or staged as added.
function Get-UncommittedAdded([string]$folder) {
    $paths = New-Object System.Collections.ArrayList
    foreach ($line in @(& git -C $folder -c core.quotepath=false status --porcelain --untracked-files=all)) {
        $text = [string]$line
        if ($text.Length -lt 4) { continue }
        if (-not ($text.StartsWith('??') -or $text[0] -eq 'A')) { continue }
        $clean = $text.Substring(3).Trim()
        if ($clean.Length -ge 2 -and $clean.StartsWith('"') -and $clean.EndsWith('"')) { $clean = $clean.Substring(1, $clean.Length - 2) }
        if ($clean) { [void]$paths.Add($clean) }
    }
    return $paths.ToArray()
}

# The paths of this checkout that differ from what is staged, and those git does not track.
function Get-WorkingChanges {
    $changed = @(& git -C $root -c core.quotepath=false diff --name-only | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    $new = @(& git -C $root -c core.quotepath=false ls-files --others --exclude-standard | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    return [pscustomobject]@{ Changed = $changed; New = $new }
}

# The files left unmerged that are not lists, judged and settled by the one script that knows which files are
# written by a script, tools\pages.ps1: it writes every page again from the sources as they now stand, the
# conflicts' marks left in place. A file it wrote over, without a mark left, is a page, and is staged as written;
# a file it did not write is a file kept by hand, and then nothing it wrote stays: each conflicted file gets its
# marks back and every other file it changed is put back as staged. Ran says whether the script ran; NotSettled the
# lines that name what is not settled.
function Write-PagesOver($pendingFiles) {
    $pendingFiles = @($pendingFiles)
    $lines = @()
    $pagesScript = Join-Path $root 'tools\pages.ps1'
    if (-not (Test-Path -LiteralPath $pagesScript)) {
        foreach ($file in $pendingFiles) { $lines += "Not settled: $($file.Path): there is no tools\pages.ps1 to say whether a script writes it." }
        return [pscustomobject]@{ Ran = $false; NotSettled = $lines }
    }
    $markedBytes = @{}
    foreach ($file in $pendingFiles) {
        $full = Join-Path $root ($file.Path -replace '/', '\')
        if (-not $file.Base -or -not $file.Ours -or -not $file.Theirs) { $lines += "Not settled: $($file.Path): one side took the file out, or both made it." }
        elseif (Test-Path -LiteralPath $full -PathType Leaf) { $markedBytes[$file.Path] = [IO.File]::ReadAllBytes($full) }
        else { $lines += "Not settled: $($file.Path): left as git left it." }
    }
    if ($lines.Count -gt 0) {
        foreach ($file in $pendingFiles) { if (-not (@($lines) -match [regex]::Escape(": $($file.Path):"))) { $lines += "Not settled: $($file.Path): left as git left it." } }
        return [pscustomobject]@{ Ran = $false; NotSettled = $lines }
    }
    $pendingPaths = @($pendingFiles | ForEach-Object { $_.Path })
    $before = Get-WorkingChanges
    if ($pendingFiles.Count -gt 0) { Write-Host "Conflicts in $($pendingFiles.Count) file(s) that are no list: tools\pages.ps1 writes every page again now, which takes some minutes." }
    $shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    $said = @(& $shell -NoProfile -ExecutionPolicy Bypass -File $pagesScript 2>&1 | ForEach-Object { "$_" })
    $pagesCode = $LASTEXITCODE
    $after = Get-WorkingChanges
    $changedNow = @($after.Changed | Where-Object { $before.Changed -notcontains $_ -and $pendingPaths -notcontains $_ })
    $newNow = @($after.New | Where-Object { $before.New -notcontains $_ })
    foreach ($file in $pendingFiles) {
        $full = Join-Path $root ($file.Path -replace '/', '\')
        $written = $false
        if ($pagesCode -eq 0 -and (Test-Path -LiteralPath $full -PathType Leaf)) {
            $bytes = [IO.File]::ReadAllBytes($full)
            $text = (New-Object Text.UTF8Encoding($false)).GetString($bytes)
            $same = [Convert]::ToBase64String($bytes) -ceq [Convert]::ToBase64String($markedBytes[$file.Path])
            $written = (-not $same) -and ($text -notmatch '(?m)^(<<<<<<<|>>>>>>>) ')
        }
        if (-not $written) {
            if ($pagesCode -ne 0) { $lines += "Not settled: $($file.Path): tools\pages.ps1 failed, so it cannot say whether a script writes it." }
            else { $lines += "Not settled: $($file.Path): tools\pages.ps1 does not write it." }
        }
    }
    if ($pagesCode -ne 0 -and $pendingFiles.Count -eq 0) { $lines += 'The pages were not written again: tools\pages.ps1 failed.' }
    if ($lines.Count -gt 0) {
        # A page written from a file still in conflict is not true: every conflicted file gets its marks back, and
        # what else the script changed is put back as staged.
        foreach ($file in $pendingFiles) {
            $full = Join-Path $root ($file.Path -replace '/', '\')
            if (-not (@($lines) -match [regex]::Escape(": $($file.Path):"))) { $lines += "Not settled: $($file.Path): a page, but written from a file not settled; take either side, and the commit step's -Pages writes it again." }
            [IO.File]::WriteAllBytes($full, $markedBytes[$file.Path])
        }
        if ($changedNow.Count -gt 0) { & git -C $root checkout-index -f -q -- @changedNow }
        foreach ($path in $newNow) { Remove-Item -LiteralPath (Join-Path $root ($path -replace '/', '\')) -Force -ErrorAction SilentlyContinue }
        if ($pagesCode -ne 0) {
            Write-Host 'tools\pages.ps1 failed; its last lines:'
            foreach ($said_line in ($said | Select-Object -Last 6)) { Write-Host "  $said_line" }
        }
        return [pscustomobject]@{ Ran = $true; NotSettled = $lines }
    }
    $toStage = @($pendingPaths) + @($changedNow) + @($newNow)
    if ($toStage.Count -gt 0) { & git -C $root add -A -- @toStage }
    foreach ($path in $pendingPaths) { Write-Host "Settled: $path, written again by tools\pages.ps1 from what both sides give." }
    foreach ($path in @(Sort-Ordinal (@($changedNow) + @($newNow)))) { Write-Host "Written again by tools\pages.ps1 as well: $path." }
    return [pscustomobject]@{ Ran = $true; NotSettled = @() }
}

# The generated pages, as tools\pages.ps1 -Written names them (the one list of them), each a regular expression of a
# path from the repository's top: "*" any name within one folder. Asked once, when a conflict needs it; none when the
# script is not there or does not answer.
$pagePatterns = $null
function Get-PagePatterns {
    if ($null -ne $script:pagePatterns) { return $script:pagePatterns }
    $script:pagePatterns = @()
    $pagesScript = Join-Path $root 'tools\pages.ps1'
    if (-not (Test-Path -LiteralPath $pagesScript)) { return $script:pagePatterns }
    $shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    $said = @(& $shell -NoProfile -ExecutionPolicy Bypass -File $pagesScript -Written 2>$null | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    if ($LASTEXITCODE -ne 0) { return $script:pagePatterns }
    $script:pagePatterns = @($said | ForEach-Object { '^' + ([regex]::Escape($_) -replace '\\\*', '[^/]*') + '$' })
    return $script:pagePatterns
}

function Test-GeneratedPage([string]$path) {
    foreach ($pattern in @(Get-PagePatterns)) {
        if ([regex]::IsMatch($path, $pattern, [Text.RegularExpressions.RegexOptions]::IgnoreCase)) { return $true }
    }
    return $false
}

# A generated page in conflict: this checkout's version taken and staged, before anything is asked of pages.ps1 (a page
# with conflict marks, a JSON page above all, made pages.ps1 fail and every file "not settled", 2026-12-22). The pages
# are written again from the sources once every other conflict is settled, here or by the commit step's -Pages.
function Use-OwnPage($file) {
    if (-not $file.Ours) { return $false }
    & git -C $root checkout --ours -- $file.Path 2>$null | Out-Null
    if ($LASTEXITCODE -ne 0) { return $false }
    & git -C $root add -- $file.Path 2>$null | Out-Null
    return ($LASTEXITCODE -eq 0)
}

# Why a document is never merged phrase by phrase, or '' (the phase's reading of 2026-12-22): a statement of the
# repository to the world (PRIVACY.md, SECURITY.md, a LICENSE file, by name in any folder), the root CLAUDE.md, and
# any file the guard's table keeps (Test-KeptPath): a join of phrases no person read must never stand there.
function Get-StatementWhy([string]$path, $entries) {
    $leaf = ($path -split '/')[-1]
    if ($leaf -ieq 'PRIVACY.md' -or $leaf -ieq 'SECURITY.md' -or $leaf -ilike 'LICENSE*') { return 'a statement of the repository' }
    if ($path -ieq 'CLAUDE.md') { return 'the root CLAUDE.md' }
    $hit = Test-KeptPath $path $entries
    if ($hit) { return "a file the guard keeps, $($hit.Kind) ($($hit.Row))" }
    return ''
}

# A document in conflict inside a paragraph written as one long line (a SPEC.md, a CLAUDE.md): the three versions split
# into phrases after "; ", ", ", ". " and ": ", merged by git merge-file, joined again, with this checkout's line ends
# and byte order mark (2026-12-22: settled so by hand, phrase by phrase). True when the merge met no conflict and the
# file is written and staged: '' then; otherwise why not, with the file left as git left it.
function Merge-Phrases($file) {
    if (-not $file.Base -or -not $file.Ours -or -not $file.Theirs) { return 'one side took the file out, or both made it' }
    $mark = [string][char]1
    try {
        $versions = @($file.Ours, $file.Base, $file.Theirs | ForEach-Object { Split-TextLines (Get-GitBytes $root $_) })
    } catch { return 'its versions could not be read' }
    $texts = @($versions | ForEach-Object { $_.Lines -join "`n" })
    if (@($texts | Where-Object { $_.Contains($mark) }).Count -gt 0) { return 'it holds the character the split marks with' }
    $folder = Join-Path ([IO.Path]::GetTempPath()) ('axkit-bring-phrases-' + [Guid]::NewGuid().ToString('N').Substring(0, 12))
    [void][IO.Directory]::CreateDirectory($folder)
    try {
        $names = @('ours.md', 'base.md', 'theirs.md')
        $utf8 = New-Object Text.UTF8Encoding($false)
        for ($n = 0; $n -lt 3; $n++) {
            $split = [regex]::Replace($texts[$n], '([;,.:] )', ('$1' + $mark + "`n"))
            [IO.File]::WriteAllText((Join-Path $folder $names[$n]), $split, $utf8)
        }
        & git merge-file -q (Join-Path $folder 'ours.md') (Join-Path $folder 'base.md') (Join-Path $folder 'theirs.md') 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) { return 'both sides changed the same phrase' }
        $merged = [IO.File]::ReadAllText((Join-Path $folder 'ours.md'), $utf8).Replace($mark + "`n", '')
        if ($merged.Contains($mark)) { return 'the phrases did not join again' }
        $full = Join-Path $root ($file.Path -replace '/', '\')
        $own = [IO.File]::ReadAllBytes($full)
        if ((New-Object Text.UTF8Encoding($false)).GetString($own).Contains("`r`n")) { $merged = $merged.Replace("`n", "`r`n") }
        $body = $utf8.GetBytes($merged)
        if ($versions[0].Bom) { $body = [byte[]]@(0xEF, 0xBB, 0xBF) + $body }
        [IO.File]::WriteAllBytes($full, $body)
        & git -C $root add -- $file.Path | Out-Null
        if ($LASTEXITCODE -ne 0) { return "git add ended with exit code $LASTEXITCODE" }
        return ''
    } finally {
        Remove-Item -LiteralPath $folder -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# --- -Clear: the builders' worktrees under .claude\worktrees, each judged by its lines against this checkout, and
# those this checkout holds removed (with -Write). The header says how.

# A text's lines as a set: each line trimmed, blank lines left out.
function Get-LineSet([byte[]]$bytes) {
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    if ($null -ne $bytes) {
        foreach ($one in (Split-TextLines $bytes).Lines) {
            $trimmed = $one.Trim()
            if ($trimmed) { [void]$set.Add($trimmed) }
        }
    }
    return , $set
}

# The bytes of a file at a commit, or $null when the commit has no such file.
function Get-BlobBytes([string]$folder, [string]$commit, [string]$path) {
    & git -C $folder cat-file -e "${commit}:$path" 2>$null
    if ($LASTEXITCODE -ne 0) { return $null }
    $start = New-Object Diagnostics.ProcessStartInfo 'git'
    $start.Arguments = '-C "' + $folder + '" cat-file blob "' + $commit + ':' + $path + '"'
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.CreateNoWindow = $true
    $process = [Diagnostics.Process]::Start($start)
    $memory = New-Object IO.MemoryStream
    $process.StandardOutput.BaseStream.CopyTo($memory)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { return $null }
    return , $memory.ToArray()
}

# What a worktree holds that this checkout's HEAD lacks: for each file it changed since the common base, committed or
# not (the generated pages aside, which a commit writes again), every line it added (a line of the file as it stands
# in the worktree that the base's file lacks) that HEAD's file lacks, and a file it took out that HEAD still has. Never
# git's count of commits ahead: a bring copies the content and leaves the builder's commits behind (2026-12-22).
# Missing (the lines and files HEAD lacks, counted), Files (the paths that lack something), Dirty (it holds changes not
# committed), Changed (the paths it changed).
function Measure-WorktreeHeld([string]$folder, [string]$checkoutHead) {
    $wtHeadHere = [string](@(& git -C $folder rev-parse HEAD 2>$null))[0]
    $baseHere = [string](@(& git -C $root merge-base $checkoutHead $wtHeadHere 2>$null))[0]
    $committedHere = @()
    if ($baseHere) { $committedHere = @(& git -C $folder -c core.quotepath=false diff --name-only $baseHere $wtHeadHere | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ }) }
    $uncommittedHere = @(Get-UncommittedPaths $folder)
    $paths = @(@($committedHere) + @($uncommittedHere) | Select-Object -Unique)
    $missing = 0
    $files = New-Object System.Collections.Generic.List[string]
    foreach ($path in @(Sort-Ordinal $paths)) {
        if (Test-GeneratedPage $path) { continue }
        $onDisk = Join-Path $folder ($path -replace '/', '\')
        $mainBytes = Get-BlobBytes $root $checkoutHead $path
        if (-not (Test-Path -LiteralPath $onDisk -PathType Leaf)) {
            # Taken out in the worktree (or a folder): held when HEAD has no such file either.
            if ((Test-Path -LiteralPath $onDisk -PathType Container) -or $null -eq $mainBytes) { continue }
            $missing++
            $files.Add($path)
            continue
        }
        $wtBytes = [IO.File]::ReadAllBytes($onDisk)
        if ($null -ne $mainBytes -and [Convert]::ToBase64String($wtBytes) -ceq [Convert]::ToBase64String($mainBytes)) { continue }
        $baseBytes = $null
        if ($baseHere) { $baseBytes = Get-BlobBytes $root $baseHere $path }
        $baseSet = Get-LineSet $baseBytes
        $mainSet = Get-LineSet $mainBytes
        $lacking = 0
        foreach ($line in (Get-LineSet $wtBytes)) {
            if (-not $baseSet.Contains($line) -and -not $mainSet.Contains($line)) { $lacking++ }
        }
        if ($lacking -gt 0) {
            $missing += $lacking
            $files.Add($path)
        }
    }
    return [pscustomobject]@{ Missing = $missing; Files = $files.ToArray(); Dirty = ($uncommittedHere.Count -gt 0); Changed = $paths }
}

# A worktree's label: the -Item words of its bring in the record of brings, else a brief in the folder of the briefs
# that names the worktree, else the first files it changed.
function Get-WorktreeLabel([string]$worktreeName, $record, [string[]]$changed) {
    $brought = @($record | Where-Object { $_.Worktree -ieq $worktreeName -and $_.Item })
    if ($brought.Count -gt 0) { return "brought as: $($brought[-1].Item)" }
    if ($script:briefsFolder -and (Test-Path -LiteralPath $script:briefsFolder -PathType Container)) {
        foreach ($brief in @(Get-ChildItem -LiteralPath $script:briefsFolder -Filter 'brief-*.md' -File)) {
            if ([IO.File]::ReadAllText($brief.FullName).IndexOf($worktreeName, [StringComparison]::OrdinalIgnoreCase) -ge 0) { return "its brief: $($brief.Name)" }
        }
    }
    $first = @($changed | Select-Object -First 3)
    if ($first.Count -eq 0) { return 'no change of its own' }
    $more = ''
    if (@($changed).Count -gt 3) { $more = " and $(@($changed).Count - 3) more" }
    return 'changes ' + ($first -join ', ') + $more
}

if ($Clear) {
    if ($Worktree) { Stop-Bring 'Give -Clear alone: it judges every worktree under .claude\worktrees, never one named.' 2 }
    $checkoutHead = [string](@(& git -C $root rev-parse HEAD 2>$null))[0]
    if (-not $checkoutHead) { Stop-Bring 'Nothing cleared: this folder is no git repository.' 2 }
    $checkoutKey = Format-FolderPath ([string](@(& git -C $root rev-parse --show-toplevel))[0])
    $here = Format-FolderPath ((Get-Location).ProviderPath)
    # The record of brings and the folder of the briefs, each only where its helpers are beside this script.
    $record = @()
    try {
        if ((Test-Path -LiteralPath (Join-Path $PSScriptRoot 'tracking-lines.ps1')) -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'bring-record.ps1'))) {
            . (Join-Path $PSScriptRoot 'tracking-lines.ps1')
            . (Join-Path $PSScriptRoot 'bring-record.ps1')
            $record = @((Read-BroughtEntries $root).Entries)
        }
    } catch { $record = @() }
    $script:briefsFolder = ''
    if ($BriefFolder) { $script:briefsFolder = $BriefFolder }
    elseif (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'siblings.ps1')) {
        try { . (Join-Path $PSScriptRoot 'siblings.ps1'); $script:briefsFolder = Join-Path (Get-BesideFolder 'axkit-management') '.process' } catch { $script:briefsFolder = '' }
    }

    # Every worktree git names under .claude\worktrees, with its branch and whether it is locked.
    $trees = New-Object System.Collections.ArrayList
    $current = $null
    foreach ($text in @(& git -C $root worktree list --porcelain)) {
        $lineText = [string]$text
        if ($lineText.StartsWith('worktree ')) {
            $current = [pscustomobject]@{ Path = ($lineText.Substring(9) -replace '/', '\'); Branch = ''; Locked = $false }
            [void]$trees.Add($current)
        } elseif ($null -ne $current -and $lineText.StartsWith('branch refs/heads/')) {
            $current.Branch = $lineText.Substring('branch refs/heads/'.Length)
        } elseif ($null -ne $current -and ($lineText -eq 'locked' -or $lineText.StartsWith('locked '))) {
            $current.Locked = $true
        }
    }
    $removable = New-Object System.Collections.ArrayList
    $failed = 0
    $judged = 0
    foreach ($tree in $trees) {
        $key = Format-FolderPath $tree.Path
        if ($key -eq $checkoutKey -or $key -notmatch '/\.claude/worktrees/[^/]+$') { continue }
        $treeName = Split-Path -Leaf $tree.Path
        $judged++
        $branchWords = if ($tree.Branch) { "branch $($tree.Branch)" } else { 'no branch' }
        if (-not (Test-Path -LiteralPath $tree.Path -PathType Container)) {
            Write-Host "Kept: $treeName ($branchWords): git names it and its folder is not there; git worktree prune lets git forget it."
            continue
        }
        if ($tree.Locked) { Write-Host "Kept: $treeName ($branchWords): locked, a running agent's own."; continue }
        if ($here -eq $key -or $here.StartsWith($key + '/')) { Write-Host "Kept: $treeName ($branchWords): this command runs in it."; continue }
        # A worktree the record holds at its head, clean, its bring pushed: removable, whatever main changed since.
        $treeHead = [string](@(& git -C $tree.Path rev-parse HEAD 2>$null))[0]
        $bring = @($record | Where-Object { $_.Worktree -ieq $treeName -and $_.Head -ieq $treeHead }) | Select-Object -Last 1
        if ($null -ne $bring -and @(Get-UncommittedPaths $tree.Path).Count -eq 0) {
            $carried = @(& git -C $root -c core.quotepath=false diff --no-renames --name-only $bring.Stood $bring.Head 2>$null | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ -and -not (Test-GeneratedPage $_) })
            if (Test-BroughtPushed $root $bring.Stood $bring.Time $carried) {
                [void]$removable.Add([pscustomobject]@{ Name = $treeName; Path = $tree.Path; Branch = $tree.Branch; Dirty = $false; Label = (Get-WorktreeLabel $treeName $record $carried); Why = 'brought: the record holds it at its head, its unit pushed' })
                continue
            }
        }
        $held = Measure-WorktreeHeld $tree.Path $checkoutHead
        $label = Get-WorktreeLabel $treeName $record $held.Changed
        if ($held.Missing -gt 0) {
            $where = @($held.Files | Select-Object -First 3) -join ', '
            if ($held.Files.Count -gt 3) { $where += " and $($held.Files.Count - 3) more" }
            $notCommitted = ''
            if ($held.Dirty) { $notCommitted = ', changes not committed among them' }
            Write-Host "Kept: $treeName ($branchWords; $label): $($held.Missing) line(s) or file(s) this checkout lacks, in $where$notCommitted."
            continue
        }
        [void]$removable.Add([pscustomobject]@{ Name = $treeName; Path = $tree.Path; Branch = $tree.Branch; Dirty = $held.Dirty; Label = $label; Why = '' })
    }

    $branches = New-Object System.Collections.Generic.List[string]
    foreach ($tree in $removable) {
        $how = 'clean'
        if ($tree.Dirty) { $how = 'its changes not committed are all on this checkout' }
        $judgedBy = "this checkout holds every line of its work ($how)"
        if ($tree.Why) { $judgedBy = $tree.Why }
        if (-not $Write) {
            Write-Host "Would remove: $($tree.Name) ($($tree.Label)): $judgedBy."
            if ($tree.Branch) { $branches.Add($tree.Branch) }
            continue
        }
        # A worktree whose changes not committed are all held is removed with --force, which git asks for then; a
        # clean one without it.
        if ($tree.Dirty) { $said = @(& git -C $root worktree remove --force $tree.Path 2>&1 | ForEach-Object { "$_" }) }
        else { $said = @(& git -C $root worktree remove $tree.Path 2>&1 | ForEach-Object { "$_" }) }
        if ($LASTEXITCODE -ne 0) {
            $failed++
            Write-Host "Not removed: $($tree.Name): git worktree remove said: $(@($said | Select-Object -First 2) -join ' ')"
            continue
        }
        Write-Host "Removed: $($tree.Name) ($($tree.Label)): $judgedBy."
        if ($tree.Branch) { $branches.Add($tree.Branch) }
    }

    $lines = @($branches | ForEach-Object { "git branch -D $_" })
    if ($lines.Count -gt 0 -and $Write) {
        # The branches are the maintainer's to delete (the guard's G6; his answer of 2026-12-24): one block of lines in
        # a file, never run here.
        if (-not $BranchFile) { $BranchFile = Join-Path $env:TEMP ('axkit-work\branches-to-delete-' + (Get-Date).ToString('yyyyMMdd-HHmmss') + '.txt') }
        [IO.Directory]::CreateDirectory((Split-Path -Parent $BranchFile)) | Out-Null
        [IO.File]::WriteAllText($BranchFile, (($lines -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($false)))
        Write-Host "The branches of the worktrees removed, $($lines.Count), for the maintainer to delete: one line each in $BranchFile (git branch -D <name>), never run here."
    } elseif ($lines.Count -gt 0) {
        Write-Host "The branches the maintainer would delete after -Write, $($lines.Count): $($branches -join ', ')."
    }
    $verb = if ($Write) { 'removed' } else { 'would remove' }
    Write-Host "Worktrees under .claude\worktrees: $judged judged, $verb $($removable.Count - $failed), kept $($judged - $removable.Count)$(if ($failed -gt 0) { ", $failed not removed" })."
    if (-not $Write -and $removable.Count -gt 0) { Write-Host 'Nothing was removed: run again with -Write to remove them.' }
    if ($failed -gt 0) { exit 1 }
    exit 0
}

if (-not $Worktree) { Stop-Bring 'Give the worktree: .\tools\bring.ps1 <worktree> [-Look | -TakeBack], or .\tools\bring.ps1 -Clear [-Write].' 2 }

# --- The worktree named must be one of git's, and not this checkout.
$checkoutTop = ''
$line = @(& git -C $root rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0 -or $line.Count -eq 0) { Stop-Bring 'Nothing brought: this folder is no git repository.' 2 }
$checkoutTop = Format-FolderPath ([string]$line[0])

$candidate = $Worktree
if ($Worktree -notmatch '[\\/]') { $candidate = Join-Path (Join-Path $root '.claude\worktrees') $Worktree }
if (-not (Test-Path -LiteralPath $candidate -PathType Container)) { Stop-Bring "Nothing brought: $Worktree is no worktree of this checkout." 2 }
$line = @(& git -C $candidate rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0 -or $line.Count -eq 0) { Stop-Bring "Nothing brought: $Worktree is no worktree of this checkout." 2 }
$wt = [string]$line[0]
$listed = @(@(& git -C $root worktree list --porcelain) | Where-Object { ([string]$_).StartsWith('worktree ') } | ForEach-Object { Format-FolderPath (([string]$_).Substring(9)) })
$wtKey = Format-FolderPath $wt
if ($wtKey -eq $checkoutTop -or $listed -notcontains $wtKey) { Stop-Bring "Nothing brought: $Worktree is no worktree of this checkout." 2 }
$name = Split-Path -Leaf $wt

# --- The table of the guard, before anything else: the tool never runs without it.
$entries = @()
try { $entries = @(Read-KeptEntries (Join-Path $root 'tools\hooks\claude-guard.json')) }
catch { Stop-Bring "Nothing brought: the guard's table tools\hooks\claude-guard.json cannot be read or holds no row with paths ($($_.Exception.Message))." 2 }
if ($entries.Count -eq 0) { Stop-Bring "Nothing brought: the guard's table tools\hooks\claude-guard.json names no kept path." 2 }

# --- -TakeBack: the last bring of this worktree taken back out of the checkout (the header says how).
if ($TakeBack) {
    $helpers = @('tracking-lines.ps1', 'bring-record.ps1')
    foreach ($helper in $helpers) {
        if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $helper))) { Stop-Bring "Nothing taken back: tools\$helper is not beside this script, so the record of brings cannot be read." 2 }
    }
    foreach ($helper in $helpers) { . (Join-Path $PSScriptRoot $helper) }
    $recordFile = Get-BroughtFile $root
    $open = '^\s*"brought":\s*\[\s*$'
    $recordText = $null
    if ($recordFile -and (Test-Path -LiteralPath $recordFile)) { $recordText = Read-TrackingFile $recordFile $open }
    if ($null -eq $recordText) { Stop-Bring "Nothing taken back: the record of brings holds no bring of $name." 2 }
    $entryLines = @(Get-TrackingEntries $recordText | Where-Object { $_.Trim() })
    $last = -1
    $entry = $null
    for ($at = 0; $at -lt $entryLines.Count; $at++) {
        try { $one = ($entryLines[$at].Trim().TrimEnd(',')) | ConvertFrom-Json } catch { continue }
        if ([string]$one.worktree -ieq $name) { $last = $at; $entry = $one }
    }
    if ($last -lt 0) { Stop-Bring "Nothing taken back: the record of brings holds no bring of $name." 2 }
    $broughtAt = [DateTimeOffset]::Parse([string]$entry.time, [Globalization.CultureInfo]::InvariantCulture)
    # A commit made after the bring may hold its work: never undone here (git revert is a person's step).
    $headTime = [DateTimeOffset]::Parse([string](@(& git -C $root log -1 --format=%cI HEAD))[0], [Globalization.CultureInfo]::InvariantCulture)
    if ($headTime -gt $broughtAt) { Stop-Bring "Nothing taken back: this checkout's last commit was made after the bring of $name ($([string]$entry.time)), and may hold its work; take that back by hand." 1 }
    # The files of the bring: every file the worktree's work changed from the commit it stood on to the commit
    # brought, and the generated pages the bring wrote again; each is put back as HEAD has it where the checkout
    # changed it. Any other change of the checkout is left and named.
    $ofBring = @(& git -C $wt -c core.quotepath=false diff --name-only ([string]$entry.stood) ([string]$entry.head) | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    if ($LASTEXITCODE -ne 0) { Stop-Bring "Nothing taken back: git cannot compare the commits of the bring of $name ($([string]$entry.stood) and $([string]$entry.head))." 1 }
    $changedHere = @(@(& git -C $root -c core.quotepath=false diff --name-only HEAD) + @(& git -C $root -c core.quotepath=false ls-files --others --exclude-standard) | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ } | Select-Object -Unique)
    $toTake = @($changedHere | Where-Object { $ofBring -contains $_ -or (Test-GeneratedPage $_) })
    $leftHere = @($changedHere | Where-Object { $toTake -notcontains $_ })
    if ($toTake.Count -eq 0) {
        Write-Host "Nothing of the bring of $name differs from this checkout's last commit: nothing to take back."
    }
    foreach ($path in @(Sort-Ordinal $toTake)) {
        $inHead = Get-BlobBytes $root 'HEAD' $path
        if ($Look) {
            if ($null -eq $inHead) { Write-Host "Would take back: $path (new in the bring: removed)." } else { Write-Host "Would take back: $path (put back as the last commit has it)." }
            continue
        }
        & git -C $root reset -q -- ":(literal)$path" 2>$null | Out-Null
        if ($null -eq $inHead) {
            Remove-Item -LiteralPath (Join-Path $root ($path -replace '/', '\')) -Force -ErrorAction SilentlyContinue
            Write-Host "Taken back: $path (new in the bring: removed)."
        } else {
            & git -C $root checkout -q HEAD -- ":(literal)$path"
            if ($LASTEXITCODE -ne 0) { Write-Host "Not taken back: $path (git checkout said no)."; continue }
            Write-Host "Taken back: $path (put back as the last commit has it)."
        }
    }
    foreach ($path in @(Sort-Ordinal $leftHere)) { Write-Host "Left as it is: $path, changed here and no file of the bring." }
    if ($Look) {
        Write-Host "The record of brings would lose its entry of $name at $([string]$entry.head) ($([string]$entry.time)). Nothing was changed."
        exit 0
    }
    # No note of a pick is left behind, and the record loses the entry of this bring.
    $gitFolder = [string](@(& git -C $root rev-parse --absolute-git-dir))[0]
    if ($gitFolder -and ((Test-Path -LiteralPath (Join-Path $gitFolder 'CHERRY_PICK_HEAD')) -or (Test-Path -LiteralPath (Join-Path $gitFolder 'sequencer')))) {
        & git -C $root cherry-pick --quit
    }
    $kept = New-Object System.Collections.Generic.List[string]
    for ($at = 0; $at -lt $entryLines.Count; $at++) { if ($at -ne $last) { $kept.Add($entryLines[$at]) } }
    Save-TrackingFile $recordText ([string[]]$kept.ToArray())
    Write-Host "Taken out of the record of brings: the bring of $name at $([string]$entry.head) ($([string]$entry.time))."
    exit 0
}

# --- 1. The checkout is clean. A checkout that holds only the passes a run of the windows recorded is told the one
# commit that frees it.
if (-not $Look) {
    $own = @(& git -C $root status --porcelain)
    if ($own.Count -gt 0) {
        $ownPaths = @(Get-UncommittedPaths $root)
        $recordFiles = @(Get-RunRecordFiles)
        $notRecords = @($ownPaths | Where-Object { $recordFiles -notcontains $_ })
        if ($recordFiles.Count -gt 0 -and $ownPaths.Count -gt 0 -and $notRecords.Count -eq 0) {
            $bodyLeaf = 'bring-passes-body-' + (Get-Date).ToString('yyyyMMdd-HHmmss') + '.txt'
            $bodyFile = Join-Path ([IO.Path]::GetTempPath()) ('axkit-work\' + $bodyLeaf)
            [void][IO.Directory]::CreateDirectory((Split-Path -Parent $bodyFile))
            $bodyText = "The passes a run of the windows recorded in $($ownPaths -join ' and '), committed alone so that a builder's work may be brought after them.`n"
            [IO.File]::WriteAllText($bodyFile, $bodyText, (New-Object Text.UTF8Encoding($false)))
            Write-Host "Nothing brought: this checkout holds only the passes a run of the windows recorded ($($ownPaths -join ', ')). The one commit that frees it (its body written): .\tools\commit.ps1 -Subject 'axKit: the window passes recorded' -BodyFile `"`$env:TEMP\axkit-work\$bodyLeaf`" -ItemNone 'the window passes a run recorded' -Paths $($ownPaths -join ', ') -By 'Claude <the model of this session>'"
            exit 2
        }
        Stop-Bring "Nothing brought: this checkout holds $($own.Count) change(s) of its own. Commit them first." 2
    }
    # A bring that ended in conflicts, settled by hand and committed with commit.ps1, leaves git's note of a
    # cherry-pick in progress behind, and the next cherry-pick refuses (2026-12-20). The checkout is clean here, so
    # the note holds nothing: it is let go, which changes no file.
    $gitFolder = [string](@(& git -C $root rev-parse --absolute-git-dir))[0]
    if ($gitFolder -and ((Test-Path -LiteralPath (Join-Path $gitFolder 'CHERRY_PICK_HEAD')) -or (Test-Path -LiteralPath (Join-Path $gitFolder 'sequencer')))) {
        & git -C $root cherry-pick --quit
        Write-Host 'A cherry-pick settled earlier had left its note in git; let go (the checkout is clean).'
    }
}

# --- 1b. The hand-back's gate, before anything of the worktree is committed or brought: its record is there, ok, and
# of the worktree as it stands now (Test-HandBack). -NoHandBack '<why>' passes it, the why kept in the record of brings.
$gate = Test-HandBack $wt $HandBackFolder
if (-not $Look) {
    if ($gate.Ok -and $passedOver) {
        Write-Host "Hand-back: ok, its record holds this worktree's state; -NoHandBack was not needed, and its why is kept in the record of brings all the same: $($NoHandBack.Trim())"
    } elseif ($gate.Ok) {
        Write-Host "Hand-back: ok, its record holds this worktree's state (unit $([string]$gate.Record.unit)); its tests are taken from it, the kept files, the notes and the script numbers are judged here again."
    } elseif ($passedOver) {
        Write-Host "Hand-back passed over ($($gate.Condition)), by -NoHandBack: $($NoHandBack.Trim()). The why is kept in the record of brings."
    } else {
        Write-Host "Nothing brought: the hand-back of $name does not hold ($($gate.Condition)): $($gate.Why)."
        Write-Host "The one command that mends it, from the root of the worktree $name, as one background task: $(Get-MendCommand $gate)"
        exit 2
    }
}

# --- 1c. The intake, before anything is staged: each flag and note beside the report answered (tools\intake.ps1
# -Answered). -NoHandBack does not pass it; -Unanswered '<why>' does, the why kept in the record of brings.
$intake = Test-Intake $gate
if (-not $Look -and $intake.Ran) {
    if ($intake.Ok) {
        Write-Host 'Flags and notes: each has its answer (tools\intake.ps1).'
    } elseif ($passedUnanswered) {
        Write-Host "Flags and notes not all answered, passed by -Unanswered: $($Unanswered.Trim()). The why is kept in the record of brings."
    } else {
        Write-Host "Nothing brought: the flags and notes beside the report of $name are not all answered (tools\intake.ps1 -Answered):"
        foreach ($text in $intake.Lines) { Write-Host "  $text" }
        Write-Host "Answer each after reading the page of .\tools\intake.ps1 <unit>, or give -Unanswered '<why>', its why kept in the record of brings."
        exit 2
    }
}

# --- 2. The base.
$checkoutHead = [string](@(& git -C $root rev-parse HEAD))[0]
$wtHead = [string](@(& git -C $wt rev-parse HEAD))[0]
$base = [string](@(& git -C $root merge-base $checkoutHead $wtHead))[0]
if ($LASTEXITCODE -ne 0 -or -not $base) { Stop-Bring "Nothing brought: $name has no common base with this checkout." 2 }

# --- 3. What the worktree changed: committed, and not committed.
$committed = @(& git -C $wt -c core.quotepath=false diff --name-only $base HEAD | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
$uncommitted = @(Get-UncommittedPaths $wt)

# --- 5. A commit of the worktree that holds a kept file brings nothing.
$heldInCommit = @()
foreach ($path in $committed) {
    $hit = Test-KeptPath $path $entries
    if ($hit) { $heldInCommit += "A commit of the worktree holds a kept file: $path ($($hit.Row))" }
}
if ($heldInCommit.Count -gt 0) {
    foreach ($text in @(Sort-Ordinal $heldInCommit)) { Write-Host $text }
    Write-Host 'Nothing brought.'
    exit 1
}

$keptChanged = @()
$others = @()
foreach ($path in @(Sort-Ordinal $uncommitted)) {
    $hit = Test-KeptPath $path $entries
    if ($hit) { $keptChanged += [pscustomobject]@{ Path = $path; Row = $hit.Row; Kind = $hit.Kind } }
    else { $others += $path }
}

# The page of the end, in two forms: what was done, and what would be.
function Write-LeftOut([string]$folder) {
    foreach ($kept in $keptChanged) { Write-Host ("Left out, $($kept.Kind) ($($kept.Row)): $($kept.Path)") }
    if ($keptChanged.Count -gt 0) {
        Write-Host ("Read each with: git -C $folder diff -- <path>. The maintainer's wait for his yes (an ask on the item); the coordinator's own are made again by hand here.")
    }
    Write-Host 'Next: .\tools\touches.ps1 -Changed, then .\tools\commit.ps1 -All -Pages -Test <apps> -By ''Claude <the model of this session>''.'
}

# --- 6. -Look: the page as it would be, nothing written.
if ($Look) {
    $all = @(@($committed | Where-Object { -not (Test-KeptPath $_ $entries) }) + $others | Select-Object -Unique)
    if ($all.Count -gt 0) { Write-Host "From $name, $($all.Count) path(s) would be brought, staged and not committed here." }
    else { Write-Host "Nothing would be brought from $name." }
    if ($gate.Ok) { Write-Host "Hand-back: ok, its record holds this worktree's state (unit $([string]$gate.Record.unit))." }
    elseif ($passedOver) { Write-Host "Hand-back: does not hold ($($gate.Condition)): $($gate.Why); -NoHandBack would pass it, its why kept: $($NoHandBack.Trim())" }
    else { Write-Host "Hand-back: does not hold ($($gate.Condition)): $($gate.Why); a bring refuses it. The one command that mends it, from the root of the worktree ${name}: $(Get-MendCommand $gate)" }
    if ($intake.Ran -and $intake.Ok) { Write-Host 'Flags and notes: each has its answer (tools\intake.ps1).' }
    elseif ($intake.Ran) {
        Write-Host "Flags and notes: not all answered; a bring refuses it unless -Unanswered '<why>' is given:"
        foreach ($text in $intake.Lines) { Write-Host "  $text" }
    }
    Write-Overlaps @(@($committed) + @($uncommitted) | Select-Object -Unique)
    $addedThere = @(@(& git -C $wt -c core.quotepath=false diff --name-only --diff-filter=A $base HEAD | ForEach-Object { ([string]$_).Trim() }) + @(Get-UncommittedAdded $wt) |
        Where-Object { $_ -and -not (Test-KeptPath $_ $entries) } | Select-Object -Unique)
    Write-CommitMeets $all $addedThere $wt @(Get-SecondReaderLines $wt $base)
    Write-LeftOut $wt
    exit 0
}

# The worktree as the bring found it, kept before its files are staged: the commit it stood on and its index, written
# as a tree (git write-tree writes an object and changes nothing else; '' when the index cannot be written so, as with
# a conflict left in it).
$wtFound = [pscustomobject]@{ Head = $wtHead; Index = ([string](@(& git -C $wt write-tree 2>$null) | Select-Object -First 1)).Trim() }
if ($LASTEXITCODE -ne 0) { $wtFound.Index = '' }

# A refusal after the worktree's files were staged leaves the worktree as the bring found it (2026-12-26: an item's
# words not found left them staged, and the next bring said "stale state"): its index put back, and its HEAD back on
# the commit it stood on where the bring committed there; never its files, so that its hand-back record still holds.
# The commit the bring made stays in git's objects and the worktree's reflog: the cherry-picks name it.
$wtStaged = $false
function Restore-Worktree {
    if (-not $wtStaged) { return }
    $now = [string](@(& git -C $wt rev-parse HEAD) | Select-Object -First 1)
    if ($now.Trim() -ne $wtFound.Head) { & git -C $wt reset -q --soft $wtFound.Head }
    if ($wtFound.Index) { & git -C $wt read-tree $wtFound.Index } else { & git -C $wt reset -q }
    if ($LASTEXITCODE -eq 0) { Write-Host "Left as the bring found it: the worktree $name, its files unstaged again and none of them touched, so that its hand-back record still holds." }
    else { Write-Host "Not left as the bring found it: git could not put back the index of the worktree $name (exit code $LASTEXITCODE); its files are untouched." }
}

function Stop-BringRestored([string]$sentence, [int]$code) {
    Restore-Worktree
    Stop-Bring $sentence $code
}

# --- 7. What is not committed in the worktree, kept files aside, is committed there.
if ($others.Count -gt 0) {
    $itemLine = "Item: none, a builder's work on its way to the checkout"
    if ($Item.Trim()) { $itemLine = 'Item: ' + $Item.Trim() }
    $text = "axKit: a builder's work as it stood ($name)`n`n$itemLine`n"
    $file = Join-Path ([IO.Path]::GetTempPath()) ('axkit-bring-' + [Guid]::NewGuid().ToString('N') + '.txt')
    [IO.File]::WriteAllText($file, $text, (New-Object Text.UTF8Encoding($false)))
    try {
        $addArguments = @('.')
        $keepOut = @()
        foreach ($kept in $keptChanged) {
            $addArguments += ":(exclude,literal)$($kept.Path)"
            $keepOut += ":(literal)$($kept.Path)"
        }
        $wtStaged = $true
        & git -C $wt -c core.safecrlf=false add -- @addArguments
        if ($LASTEXITCODE -ne 0) { Stop-BringRestored "Nothing brought: git add in $name ended with exit code $LASTEXITCODE." 1 }
        # A kept file the builder had staged itself must not go in with the rest.
        if ($keepOut.Count -gt 0) { & git -C $wt reset -q HEAD -- @keepOut }
        & git -C $wt diff --cached --quiet
        if ($LASTEXITCODE -ne 0) {
            $said = @(& git -C $wt -c core.safecrlf=false commit -q -F $file 2>&1 | ForEach-Object { "$_" })
            $code = $LASTEXITCODE
            if ($code -ne 0) {
                foreach ($said_line in $said) { Write-Host $said_line }
                Stop-BringRestored "Nothing brought: git commit in $name ended with exit code $code." 1
            }
        }
    }
    finally {
        Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue
    }
    $wtHead = [string](@(& git -C $wt rev-parse HEAD))[0]
}

# --- 8. The commits since the base, one after the other, staged here and not committed; a conflict settled where
# the header says it may be.
$brought = 0
$commits = @(@(& git -C $wt rev-list --reverse "$base..$wtHead") | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
$pagesRunAt = -1
for ($at = 0; $at -lt $commits.Count; $at++) {
    $commit = $commits[$at]
    # A range of one commit, not the commit alone: git keeps its note of the pick only for a range, and that note is
    # what git cherry-pick --abort takes back when the bring stops.
    $said = @(& git -C $root cherry-pick -n "$commit~1..$commit" 2>&1 | ForEach-Object { "$_" })
    $code = $LASTEXITCODE
    if ($code -eq 0) { continue }
    $unmerged = @(Get-UnmergedStages $root)
    if ($unmerged.Count -eq 0) {
        foreach ($said_line in ($said | Select-Object -Last 8)) { Write-Host $said_line }
        Write-Host 'The checkout is left as git left it: settle the conflicts and commit with commit.ps1, or `git cherry-pick --abort`.'
        Restore-Worktree
        exit 1
    }
    $notSettled = @()
    $pending = @()
    foreach ($file in $unmerged) {
        if ($runWritten -icontains $file.Path) {
            $own = Use-OwnVersion $file $commit
            if ($own.Reason) { $notSettled += "Not settled: $($file.Path): $($own.Reason)"; continue }
            Write-Host "Settled: $($file.Path), this checkout's taken whole: a run of the windows writes it, never a join of its text."
            continue
        }
        $list = @($entryLists | Where-Object { $_.Path -ieq $file.Path })
        if ($list.Count -eq 0) { $pending += $file; continue }
        $merged = Merge-EntryFile $file $list[0]
        if ($merged.Reason) { $notSettled += "Not settled: $($file.Path): $($merged.Reason)"; continue }
        & git -C $root add -- $file.Path
        Write-Host "Settled: $($file.Path), the entries of both sides kept ($($merged.Counts))."
    }
    # The generated pages first, this checkout's taken; then a document merged phrase by phrase; what is left is asked
    # of tools\pages.ps1, which also writes the pages taken again once nothing else is in conflict.
    $pagesTaken = 0
    $left = @()
    foreach ($file in $pending) {
        if ((Test-GeneratedPage $file.Path) -and (Use-OwnPage $file)) {
            Write-Host "Settled: $($file.Path), a generated page: this checkout's taken, and the pages are written again from the sources (here, or by the commit step's -Pages)."
            $pagesTaken++
            continue
        }
        $statement = Get-StatementWhy $file.Path $entries
        if ($file.Path -like '*.md' -and $statement) {
            # No script writes such a file, so no run of the pages is asked: it is not settled, as git left it.
            $notSettled += "Not settled: $($file.Path): $statement, never merged phrase by phrase: left as git left it, for a person."
            continue
        } elseif ($file.Path -like '*.md') {
            $why = Merge-Phrases $file
            if (-not $why) {
                Write-Host "Settled: $($file.Path), merged phrase by phrase (the three versions split after '; ', ', ', '. ' and ': '): both sides changed one long line."
                continue
            }
            Write-Host "Not merged phrase by phrase: $($file.Path): $why."
        }
        $left += $file
    }
    $pending = $left
    if ($notSettled.Count -eq 0 -and $pending.Count -gt 0) {
        $written = Write-PagesOver $pending
        $notSettled += @($written.NotSettled)
        if ($written.Ran) { $pagesRunAt = $at }
    } elseif ($notSettled.Count -eq 0 -and $pagesTaken -gt 0) {
        # Only pages were in conflict, each settled: written again now, and a failure here stops nothing.
        $written = Write-PagesOver @()
        foreach ($text in @($written.NotSettled)) { Write-Host $text }
        if (@($written.NotSettled).Count -gt 0) { Write-Host 'The commit step''s -Pages writes the pages again and names what fails.' }
        if ($written.Ran) { $pagesRunAt = $at }
    } else {
        foreach ($file in $pending) { $notSettled += "Not settled: $($file.Path): left as git left it." }
    }
    if ($notSettled.Count -gt 0) {
        foreach ($text in $notSettled) { Write-Host $text }
        $later = $commits.Count - $at - 1
        if ($later -gt 0) {
            Write-Host "Not brought yet: the $later later commit(s) of $name. Once these are settled: git cherry-pick --quit, then git cherry-pick -n $commit..$wtHead."
        }
        Write-Host 'The rest is left as git left it: settle the files named and commit with commit.ps1, or `git cherry-pick --abort`, which takes back all that was brought.'
        Write-OwedRuns
        Write-BuilderTime $false
        Write-BroughtRecord $false
        Restore-Worktree
        exit 1
    }
    # Every conflict of this commit is settled: git's note of the pick goes, and the next commit follows.
    & git -C $root cherry-pick --quit
}

# The pages were written while a commit came after: they are written again from what all of them give.
if ($pagesRunAt -ge 0 -and $pagesRunAt -lt $commits.Count - 1) {
    $again = Write-PagesOver @()
    foreach ($text in @($again.NotSettled)) { Write-Host $text }
    if (@($again.NotSettled).Count -gt 0) { Write-Host 'The commit step''s -Pages writes the pages again and names what fails.' }
}
if ($commits.Count -gt 0) { $brought = @(& git -C $root diff --cached --name-only).Count }

# No note of a pick is left behind.
$gitFolder = [string](@(& git -C $root rev-parse --absolute-git-dir))[0]
if ($gitFolder -and ((Test-Path -LiteralPath (Join-Path $gitFolder 'CHERRY_PICK_HEAD')) -or (Test-Path -LiteralPath (Join-Path $gitFolder 'sequencer')))) {
    & git -C $root cherry-pick --quit
}

# --- 9. The page.
if ($brought -gt 0) { Write-Host "Brought from ${name}: $brought path(s), staged and not committed here." }
else { Write-Host "Nothing to bring from $name." }
Write-OwedRuns
if ($commits.Count -gt 0) {
    $changedThere = @(& git -C $wt -c core.quotepath=false diff --name-only $base $wtHead | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    $addedThere = @(& git -C $wt -c core.quotepath=false diff --name-only --diff-filter=A $base $wtHead | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    Write-CommitMeets $changedThere $addedThere $root
}
Write-LeftOut $wt
if ($commits.Count -gt 0) {
    Write-BuilderTime $true
    Write-BroughtRecord $true
}
exit 0

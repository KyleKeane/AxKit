<#
.SYNOPSIS
  Ties every commit to its item in the priorities list (CLAUDE.md rule 9), and does the list's bookkeeping from the
  commit message, so that an item is marked started and done by the commit that starts or finishes it and nobody has
  to remember to. git runs this for every commit through the commit-msg hook (tools/hooks/commit-msg).

.DESCRIPTION
  The commit message names its item on a line of its own:

      Item: <words of the item's title>          the commit works on that item
      Item done: <words of the item's title>     the commit finishes it
      Item: none, <the reason>                   upkeep that belongs to no item (a typo, a generated page)

  The words are matched against the items' titles without regard to case; they must name exactly one item. Several
  such lines may stand in one message. What the script then writes into the item's file, in the list
  <parent>\axkit-management\priorities beside this repository:

    Item:       Started gets today's date, when it is empty (written where the list's configuration has the field,
                when the item's file does not hold it yet);
    Item done:  Started as above, and Done is checked; refused while an ask of the maintainer's is open for the item
                (the asks list beside the priorities, tools\item.ps1 ask and answered), with the words of
                tools\item.ps1 done.

  A commit without such a line, a line that names no item or more than one, and "none" without a reason are refused,
  with what to write. Where the lists are not beside the repository (another person's clone, the build service), the
  script says nothing and allows every commit: the lists are the maintainer's own. A merge's commit ("Merge ...",
  only while git has a merge to commit: the hook asks for MERGE_HEAD and says so in the variable AXKIT_MERGING), the
  commits git writes itself (a revert, a fixup) and the release script's own commit ("Release 1.2.3") are allowed as
  they are. The hook runs only where it is installed and only for a commit made there: tools\push-check.ps1 asks
  every commit of a push that is no merge for its item line once more, with the same passes.

  The guard on the pinned approval key (below) asks git what the commit stages. The hook hands the commit's own
  index on in the variable AXKIT_COMMIT_INDEX (git's GIT_INDEX_FILE, a temporary index for "git commit -a" and "git
  commit -- <path>"), and the questions are asked of it.

  The order of work (the item "the commit hook holds the order of work"; sequencing pass one of 2026-12-25), asked of
  the same index, before anything is written. A commit that changes code under src (a file there that is not a note,
  .md) is refused, with the item that stands in its way, when an item it names

    waits on an open item (its Waits on), or
    holds a Stage later than the earliest stage that still holds an open item tagged #critical-path, and is not
    tagged #parallel.

  A commit of documents and data alone (nothing under src, or only notes there) is never refused for the order: the
  principle and the table come before the code (CLAUDE.md rule 14). And while an open item tagged #solo has a Started
  date, a commit that changes anything under src is refused unless it names that item or an item of its unit (a tag
  #unit-<stage>-<n> they share): "Item: none" included. Where the list has no such fields or tags, nothing is
  refused for order. The tags are tools\items.ps1's closed list.

  "Item done:" of an item tagged #gate, the close of a stage, is refused while tools\trace.ps1 -Gate <its Stage> fails,
  with its faults, as tools\item.ps1 done refuses it (tools\items.ps1 Get-GateRefusal). A done item's line is followed,
  as item.ps1 done's, by one line for each open item that waited on it, with its kind tag ("Waited on it, now free
  (#build, Next step Waits): <title>"). The writes take the lists' one lock (tools\items.ps1 Enter-ListLock), as every
  writer of the lists does; -Check writes nothing and takes none.

.EXAMPLE
  .\tools\item-of-commit.ps1 .git\COMMIT_EDITMSG
  .\tools\item-of-commit.ps1 message.txt -Lists C:\temp\priorities -Check     say what would happen, write nothing

.ROLE
  Group: helper
  For: scripts
  Example: .\tools\item-of-commit.ps1 .git\COMMIT_EDITMSG -Check
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)][string]$MessageFile,
    [string]$Lists,
    [switch]$Check,
    # The code repository whose docs\axKit\approval-key.pub verifies an approval; this script's own by default (the tests' own).
    [string]$PinnedFrom
)

$ErrorActionPreference = 'Stop'

if (-not $Lists) {
    . (Join-Path $PSScriptRoot 'siblings.ps1')
    $Lists = Join-Path (Get-BesideFolder 'axkit-management') 'priorities'
}

# No lists beside the repository: not the maintainer's computer. Every commit is allowed.
if (-not (Test-Path -LiteralPath $Lists)) {
    exit 0
}

# git writes the message as UTF-8, and the items are read as UTF-8 (items.ps1): read as ANSI, a title's word with any
# other letter than ASCII would never match.
$lines = @(Get-Content -LiteralPath $MessageFile -Encoding UTF8 | Where-Object { $_ -notmatch '^\s*#' })
$subject = ($lines | Where-Object { $_.Trim().Length -gt 0 } | Select-Object -First 1)
if (-not $subject) {
    exit 0
}

# What git writes itself is allowed as it is, and the release script's own commit, "Release 1.2.3", which is the
# whole bundle's and no one item's. A subject that starts "Merge " is git's own only while a merge is being committed:
# the hook asks git for MERGE_HEAD and says so in AXKIT_MERGING (otherwise the words alone would pass, typed by
# anyone). Without the hook (a test, a run by hand) nothing says so, and such a message needs its item line.
# tools\push-check.ps1 asks the same of every commit of a push that is no merge, with the same passes: a change
# to them here is made there too.
$merging = $env:AXKIT_MERGING -eq '1'
if ($subject -match '^(Revert "|fixup! |squash! |amend! )' -or $subject -match '^Release \d+\.\d+\.\d+$' -or ($merging -and $subject -match '^Merge ')) {
    exit 0
}

# The reading of the item lines is tools\items.ps1's (open-work.ps1 reads them the same way).
. (Join-Path $PSScriptRoot 'items.ps1')
$named = @(Get-CommitItemLines $lines)

function Refuse([string]$why) {
    Write-Host ''
    Write-Host "Commit refused: $why"
    Write-Host 'Every commit names its item of the priorities list on a line of its own (CLAUDE.md rule 9):'
    Write-Host '    Item: <words of the item''s title>         works on it; the item is marked started'
    Write-Host '    Item done: <words of the item''s title>    finishes it; the item is marked done'
    Write-Host '    Item: none, <the reason>                  upkeep that belongs to no item'
    Write-Host "The items are the files of $Lists."
    exit 1
}

if ($named.Count -eq 0) {
    Refuse 'the message names no item.'
}

# The items, and how words name one: tools\items.ps1 (dot-sourced above), which tools\item.ps1 reads the same way.
if (Test-EarlierList $Lists) {
    Refuse 'the priorities list is written in axTask''s earlier format, which the scripts no longer read. Open the list in axTask and convert it (Enter on the list), then commit again.'
}
# The lists' one lock, taken before the items are read so that nothing is written between the reading and the
# writing; the end of this process frees it in any case (a lock whose writer ended is taken as free).
$listLock = $null
if (-not $Check) {
    $listLock = Enter-ListLock $Lists
    if ($null -eq $listLock) {
        Write-Host ''
        Write-Host 'Commit refused: another writer of the lists held their lock for 120 seconds (a tools\item.ps1 or another commit still running). Let it end, then commit again.'
        exit 1
    }
}
$items = @(Get-ListItems $Lists)
$listConfig = Get-ListConfig $Lists

# Outside reports (docs/axKit/outside-reports.md OR-7.3, OR-6.3): a commit on an item whose Where it is written names a
# report needs the maintainer's approval of an entry of that report naming the item, verified with the key pinned in
# this repository; and a change of that key needs the old key's signature over the new one's fingerprint.
. (Join-Path $PSScriptRoot 'approvals.ps1')
$repositoryRoot = if ($PinnedFrom) { $PinnedFrom } else { Split-Path $PSScriptRoot -Parent }
$pinnedKey = Get-PinnedApprovalKey $repositoryRoot
$outsideEntries = @(Get-OutsideEntries (Join-Path (Split-Path $Lists -Parent) 'outside-reports') $pinnedKey)

$pinnedPath = 'docs/axKit/approval-key.pub'

# A question to git about what this commit stages. git gives a commit's hook the index the commit is made from in
# GIT_INDEX_FILE: for "git commit -a" and "git commit -- <path>" a temporary one, not .git/index. The hook drops
# git's variables and hands that one on as AXKIT_COMMIT_INDEX, and it is set here for the one call (were the
# questions asked of .git/index, a key replaced by such a commit would pass unseen). Run without the hook, the
# variable is not set and .git/index is asked. What git writes as an error must not end the hook under Stop (Windows
# PowerShell 5.1): the setting is this function's own, and an empty answer is the check.
function Get-StagedAnswer([string[]]$words) {
    $ErrorActionPreference = 'Continue'
    $before = $env:GIT_INDEX_FILE
    if ($env:AXKIT_COMMIT_INDEX) { $env:GIT_INDEX_FILE = $env:AXKIT_COMMIT_INDEX }
    try {
        return @(& git -C $repositoryRoot @words 2>$null)
    } finally {
        $env:GIT_INDEX_FILE = $before
    }
}

$keyStaged = "$(Get-StagedAnswer @('diff', '--cached', '--name-only', '--', $pinnedPath))".Trim()
if ($keyStaged) {
    # Asked with ls-tree and ls-files first, which print nothing for a missing path: git show writes an error for one
    # (the first pin has no key in HEAD), and Windows PowerShell would make that error stop the hook.
    $inHead = "$(& git -C $repositoryRoot ls-tree --name-only HEAD -- $pinnedPath)".Trim()
    $oldKey = if ($inHead) { Read-PinnedApprovalKeyText ((& git -C $repositoryRoot show "HEAD:$pinnedPath") -join "`n") } else { $null }
    if ($null -ne $oldKey) {
        $inIndex = "$(Get-StagedAnswer @('ls-files', '--', $pinnedPath))".Trim()
        $newKey = if ($inIndex) { Read-PinnedApprovalKeyText ((Get-StagedAnswer @('show', ":$pinnedPath")) -join "`n") } else { $null }
        $signed = @($lines | Where-Object { $_ -match '^\s*Approval key changed:\s*(\S+)\s*$' } | ForEach-Object { $Matches[1] })
        $ok = $null -ne $newKey -and $signed.Count -eq 1 -and (Test-ApprovalSignature (Get-ApprovalChangeText $newKey.Fingerprint) $signed[0] $oldKey)
        if (-not $ok) {
            Write-Host ''
            Write-Host "Commit refused: it changes or removes the pinned approval key ($pinnedPath), and its message has no line 'Approval key changed: <signature>' that the old key signed (axTask, Change the approval passphrase). docs/axKit/outside-reports.md OR-6.3."
            exit 1
        }
    }
}

# ---- The order of work, asked before anything is written ----
# What the commit changes under src, from its own index: everything there, and its code (every file but a note, .md).
$staged = @(Get-StagedAnswer @('-c', 'core.quotepath=false', 'diff', '--cached', '--name-only') | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
$underSrc = @($staged | Where-Object { $_.StartsWith('src/', [StringComparison]::OrdinalIgnoreCase) })
$srcCode = @($underSrc | Where-Object { $_ -notmatch '\.md$' })

function Get-ChangedText($paths) {
    $all = @($paths)
    $said = $all[0]
    if ($all.Count -gt 1) { $said += " and $($all.Count - 1) more" }
    return $said
}

function Stop-ForOrder([string]$why) {
    Write-Host ''
    Write-Host "Commit refused: $why"
    Write-Host 'A commit of documents and data alone (nothing under src but notes, .md) is never refused for the order of work: the principle and the table come before the code (CLAUDE.md rule 14). tools\item.ps1 plan -Stage <words of a stage> prints a stage in its order.'
    exit 1
}

if ($underSrc.Count -gt 0) {
    # The items the message names (words that name none or several are refused below, as before).
    $namedItems = @(foreach ($one in $named) {
            if ($one.Words -match '^none\b') { continue }
            $found = @(Find-ListItems $items $one.Words.TrimEnd('.'))
            if ($found.Count -eq 1) { $found[0] }
        })
    $openItems = @($items | Where-Object { -not [bool](Get-ItemValue $_.Document 'Done') })
    $stageField = Get-StageField $listConfig
    $waitsField = @(@($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Waits on' }) | Select-Object -First 1

    if ($srcCode.Count -gt 0) {
        # The earliest stage that still holds an open item tagged #critical-path, and those items, the lowest Order first.
        $critical = @($openItems | Where-Object { (Test-ItemTag $_.Document '#critical-path') -and (Get-StageRank $stageField $_.Document) -ge 0 })
        $earliest = -1
        foreach ($one in $critical) {
            $rank = Get-StageRank $stageField $one.Document
            if ($earliest -lt 0 -or $rank -lt $earliest) { $earliest = $rank }
        }
        $blockers = @()
        if ($earliest -ge 0) {
            . (Join-Path $PSScriptRoot 'ordinal.ps1')
            $invariant = [Globalization.CultureInfo]::InvariantCulture
            $keyed = foreach ($one in @($critical | Where-Object { (Get-StageRank $stageField $_.Document) -eq $earliest })) {
                $number = [decimal]0
                $orderKey = '1'
                if ([decimal]::TryParse((Get-PlainValue (Get-ItemValue $one.Document 'Order')).Trim(), [Globalization.NumberStyles]::Float, $invariant, [ref]$number)) { $orderKey = '0' + ($number + 100000000).ToString('000000000.0000', $invariant) }
                [pscustomobject]@{ Item = $one; Key = $orderKey + "`t" + $one.Title }
            }
            $blockers = @(Sort-Ordinal @($keyed) { $_.Key } | ForEach-Object { $_.Item })
        }

        foreach ($it in $namedItems) {
            # (1) It waits on an open item.
            if ($null -ne $waitsField) {
                $target = Resolve-ItemLink $it.File (Get-ItemValue $it.Document "$($waitsField.title)")
                $awaited = if ($target) { @($openItems | Where-Object { $_.File -ieq $target }) | Select-Object -First 1 } else { $null }
                if ($null -ne $awaited) {
                    Stop-ForOrder "it changes code under src ($(Get-ChangedText $srcCode)), and its item '$($it.Title)' waits on the open item '$($awaited.Title)'. Close that one first, or take the link away (tools\item.ps1 set -Field 'Waits on' -Value '') where it no longer holds."
                }
            }
            # (2) It runs ahead of the earliest stage that still holds an open item tagged #critical-path.
            $own = Get-StageRank $stageField $it.Document
            if ($earliest -ge 0 -and $own -gt $earliest -and -not (Test-ItemTag $it.Document '#parallel')) {
                $more = if ($blockers.Count -gt 1) { " (and $($blockers.Count - 1) more)" } else { '' }
                $ownName = Get-FieldText $it.Document $stageField
                $earliestName = "$(@($stageField.options)[$earliest])"
                Stop-ForOrder "it changes code under src ($(Get-ChangedText $srcCode)), and its item '$($it.Title)' is of stage $ownName, later than stage $earliestName, which still holds the open item tagged #critical-path '$($blockers[0].Title)'$more. Work that stage first, or tag the item #parallel where its files are disjoint from that stage's work."
            }
        }
    }

    # (3) While an open item tagged #solo is in hand, no other unit changes anything under src.
    foreach ($solo in @($openItems | Where-Object { (Test-ItemTag $_.Document '#solo') -and "$(Get-ItemValue $_.Document 'Started')".Trim() })) {
        $soloUnits = @(Get-UnitTags $solo.Document)
        $ofIt = @($namedItems | Where-Object {
                $other = $_
                $other.File -ieq $solo.File -or @(Get-UnitTags $other.Document | Where-Object { $soloUnits -contains $_ }).Count -gt 0
            })
        if ($ofIt.Count -gt 0) { continue }
        $unitSaid = if ($soloUnits.Count -gt 0) { "an item of its unit, $($soloUnits -join ', ')" } else { 'that item' }
        Write-Host ''
        Write-Host "Commit refused: it changes files under src ($(Get-ChangedText $underSrc)), and the open item '$($solo.Title)' tagged #solo is in hand (Started $("$(Get-ItemValue $solo.Document 'Started')".Trim())): while it is, no other unit changes anything under src. Name $unitSaid, or commit this when it is done."
        exit 1
    }
}

$today = (Get-Date).ToString('yyyy-MM-dd')
foreach ($one in $named) {
    if ($one.Words -match '^none\b[\s,:.-]*(.*)$') {
        if ($one.Done) { Refuse '"Item done: none" finishes nothing; write "Item: none, <the reason>".' }
        if ($Matches[1].Trim().Length -lt 3) { Refuse '"Item: none" needs its reason after a comma.' }
        continue
    }

    $words = $one.Words.TrimEnd('.')
    $found = @(Find-ListItems $items $words)
    if ($found.Count -eq 0) {
        Refuse ("no item's title holds '$words'. Write the item first (rule 9), or correct the words." + (Get-NearestTitles $items $words))
    }
    if ($found.Count -gt 1) {
        $titles = ($found | Select-Object -First 6 | ForEach-Object { '    ' + $_.Title }) -join "`n"
        Refuse "'$words' names $($found.Count) items; use more of the title:`n$titles"
    }

    $item = $found[0]
    $where = [string](Get-ItemValue $item.Document 'Where it is written')
    foreach ($report in @(Get-ReportNumbers $where)) {
        if (-not (Test-ApprovedForItem $outsideEntries $report $item.Title)) {
            Write-Host ''
            Write-Host "Commit refused: the item '$($item.Title)' comes from outside (report $report), and no entry of that report approved by the maintainer names it, or its approval no longer verifies. docs/axKit/outside-reports.md OR-7.3."
            exit 1
        }
    }
    # No item is done while a step of the maintainer's is open for it (the asks list beside the priorities,
    # docs/axKit/working-process.md section 4): the same refusal, in the same words, as tools\item.ps1 done.
    if ($one.Done -and -not (Get-ItemValue $item.Document 'Done')) {
        $openSteps = Get-OpenStepsRefusal $Lists $item.Title
        if ($openSteps) {
            Write-Host ''
            Write-Host "Commit refused. $openSteps"
            exit 1
        }
        # A gate item closes its stage only while tools\trace.ps1 -Gate passes: the same refusal as tools\item.ps1 done.
        $gateRefusal = Get-GateRefusal $Lists $item $listConfig $PSScriptRoot
        if ($gateRefusal) {
            Write-Host ''
            Write-Host "Commit refused. $gateRefusal"
            exit 1
        }
    }

    # The item is its values (docs/axTask/forms-framework.md section 13): Started is written where the list's
    # configuration has the field, when the file does not hold it yet; Done is checked for an item that holds it or
    # whose list names it (an item shows a field of its list as not done until it is given a value).
    $document = $item.Document
    $changed = $false
    if (-not "$(Get-ItemValue $document 'Started')") {
        $document = Set-ItemValue $document 'Started' $today $listConfig
        $changed = $true
    }
    $hasDone = (Test-ItemValue $document 'Done') -or (@(Get-ItemFieldTitles $listConfig) -contains 'Done')
    if ($one.Done -and $hasDone -and -not (Get-ItemValue $document 'Done')) {
        $document = Set-ItemValue $document 'Done' $true $listConfig
        # A list for a project's work (docs/axTask/SPEC.md section 5a) closes an item with how it ended: an item a
        # commit finishes was built, so the hook writes that where the list has the field and the item has none.
        $outcomeField = @($listConfig.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Outcome' } | Select-Object -First 1
        if ($null -ne $outcomeField -and @($outcomeField.options) -contains 'Built' -and -not "$(Get-ItemValue $document 'Outcome')".Trim()) {
            $document = Set-ItemValue $document 'Outcome' 'Built' $listConfig
        }
        $changed = $true
    }

    $what = if ($one.Done) { 'done' } else { 'started' }
    if ($Check) {
        Write-Host "Would mark ${what}: $($item.Title)$(if (-not $changed) { ' (already so)' })"
        continue
    }
    if ($changed) {
        Save-ListItem $item.File $document
        Write-Host "Priorities list, marked ${what}: $($item.Title)"
        # The open items that waited on it, each with its kind tag, as tools\item.ps1 done says them.
        if ($one.Done) { foreach ($freed in @(Get-FreedLines $items $listConfig $item.File)) { Write-Host $freed } }
    }
}

Exit-ListLock $listLock
exit 0

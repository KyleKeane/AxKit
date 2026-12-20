<#
.SYNOPSIS
  Writes, notes and finishes an item of the priorities list (CLAUDE.md rule 9), so that an item is never written
  with a script made up for the occasion. It commits and pushes nothing: the next push of the code does (the
  pre-push hook, tools\sync-repos.ps1).

.DESCRIPTION
  The list is <parent>\axkit-management\priorities beside this repository, one JSON file per item. The forms:

    new -Title <title> -App <app> -Priority <priority> -Where <where it is written> -Notes <notes>
        writes a new item as the list's items are (docs/axTask/forms-framework.md section 13): the link to the
        list's list.json, the Title, and each of the list's "item fields" with the value a new item starts with:
        Done not checked, Started, Tags and Due empty. The file is named from the title as axTask
        names it (AxKit.Core ItemFiles.FileStem: a character Windows forbids becomes a space, no full stop at the
        end, 120 characters at most). Refused when a file of that name exists, and when the priority is not one of
        the list's (High, Normal, Low).

    note -Name <words of the title> -Text <text>
        puts the text, with the day and the time from the clock before it ("2026-12-19 14:05: ..."), in front of the
        item's Notes. No time is typed by hand.

    done -Name <words of the title>
        checks the item's Done. (A commit whose message says "Item done: <words>" does the same by itself.) Refused
        while an ask of the maintainer's (below) is open for the item, with the open asks' sentences.

    ask -Text <the sentence> [-Name <words of an item's title>] [-Kind <kind>] [-Command <line>]
        writes a step only the maintainer takes into the asks list, the folder "asks" beside the priorities
        (docs/axKit/working-process.md section 4): the sentence as its Title (what he does, starting with a verb),
        Asked today, Done not checked. -Name must name exactly one open item, matched and refused as for note, and the
        item's full title is stored in the ask's Item. -Kind is one of the asks list's kinds (Command, Decision,
        Hearing, Other): Command when -Command is given, Other otherwise; -Command (the exact line he runs) goes with
        the kind Command and that kind needs it.

    asks [-Summary]
        prints the open asks, the oldest first, one line each (how long ago it was asked, its kind, its sentence, its
        item), and an ask's command on a line of its own. It changes nothing. -Summary prints tools\session-start.ps1's
        one line instead, and ends with 1 while an ask is open.

    answered -Ask <words of the ask's sentence> -How <how it is known to be done>
        checks the open ask's Done and writes its Confirmed: today's date and the -How, which is required (what was
        seen: a session-start line that says ok, a file that is there, the maintainer's own word in the conversation;
        a step no longer needed is answered with -How 'not needed: <why>').

    set -Name <words of the title> -Field <key> -Value <value>
        sets one value of the item by its field's name, by the rules of axTask's one way of changing an item
        (AxKit.Core ItemChange, docs/axTask/forms-framework.md AF-15), in this script's words: the field is found by
        its title without regard to case; a level below a field is written after a full stop (Details.Link), and a
        full stop in a title is written twice. The value is checked against the field's type in list.json: a choice
        takes one of its options or empty, a date 2027-01-31 or empty, a date and time 2027-01-31T14:00 or empty, a
        check true or false, a number a number or empty, a text one line, a long text and a link any text; a level
        below a field takes any text. A field the list's items do not have is refused, with the fields they have. The
        Title is changed in axTask, which renames the item's file with it. Done set to true is refused while an ask is
        open for the item, as done is. Prints one line: "Priorities list, Priority High: <title>".

    release -Name <words of the title> -Release <release>
        the short way of set -Field Release -Value <release>: the item's Release, one of the list's own (6.0.0, 6.1,
        6.2, 7.0, Later; the maintainer's decision of 2026-12-02: each item says which release it belongs to, and
        axTask shows a smart list per release). `new` takes -Release too.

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
        is not past. No item with a date: "target dates: none set: ok". Where the list has a timeline (below) with its
        hours a day set, each dated item says its expected day too ("expected 2027-01-14, 17 days to spare", or "9 days
        late"), and the -Summary line marks every item late on the timeline ("late on the timeline by 9 days") and is
        then not ok, with what to decide: raise its priority, move its date, or cut what stands before it.

    timeline
        the open items in the order of work (axTask's timeline, docs/axTask/SPEC.md TK-4.13; AxTask.Core Timeline, in
        this script's words, held to it by ItemScriptTests): by Priority, the list's first option first, those without one last, each
        group in the list's own order (its configuration's "order" and "new items", the others by title as axTask
        sorts them). They are laid end to end from today: each takes its Estimate in hours (an item without one takes
        none, and is counted), each day holds the list's "hours a day" when it is one of its "days worked", nothing
        otherwise (the list's details in list.json, written by a person: empty and every day at first). Each line: the
        place, the title, the Priority, the estimate, and the day expected, "due 2027-01-31, expected 2027-01-14: 17
        days to spare" or "9 days late" for a dated item; without the hours a day, the hours of work before it. The
        last line is the sum, the count of items without an estimate and the two settings as they stand. No other
        number takes part. It changes nothing. The list needs an Estimate field, a number.

    archive
        moves every done item into the top folder's Archive, in a list of the same name (Archive\priorities, with a
        copy of list.json), where axTask shows it among the archived and no list or smart list shows it; the sync of
        every push (tools\sync-repos.ps1) runs it before the lists are committed (the maintainer's ask of 2026-11-23).

    find -Words <words> [-App <app>] [-Tag <tag>] [-Only open|closed] [-Commits]
        finds the items, open and closed, that hold every word: in the Title, the Notes, the "Where it is written", the
        App or the Tags, taken together, without regard to case (a word is a run of characters without a blank,
        matched as plain text, never as a pattern). It reads the list and the list's own folder under Archive beside
        it (where "archive" moves the done items; an item of the list with its Done checked counts as closed), and
        changes nothing. -App and -Tag keep the items whose field holds the text; -Only keeps one of the two halves.
        Two lines for each item: "open" or "closed", then its App, Release, Priority and Tags where it has them, and
        its title; then the stretch of its Notes around the first word found there (200 characters, one line), or
        nothing when the words are only in the title. The open items first, then the closed, each half by title. The
        last line is the count ("3 open and 12 closed items hold these words." or "No item holds these words.").
        -Commits adds under each item the commits whose Item line names it (the short hash, the day, the subject,
        the newest first, ten at most): one read of git's log of this repository. Exit code 0 when an item was
        found, 1 when none was, 2 when the lists are not beside the repository.

    from -EntriesFile <file.json>
        several of the forms above in one call, from a file written with the Write tool: an array of entries, each
        with "form" (new, note, done, set, release, ask or answered) and that form's options by their names
        ({"form": "note", "name": "history says its length", "text": "..."}). A long note with quotes, dollar signs
        and line breaks reaches the item as written, where a command line would need a script around it (the review
        of the sessions up to 2026-12-17: nine scripts of one day were written for that alone). Every entry is read
        before the first is written: an unknown form or option refuses the whole file. Then each runs as its own
        call of this script and prints its line; the first refusal stops the run and says which entry it was, and
        the entries before it stay written.

  The words name an item as a commit message's do (tools\items.ps1, which tools\item-of-commit.ps1 reads too): the
  items whose title holds them, without regard to case; they must name exactly one. Each form prints one line with
  the item's title and prints nothing else of the item (find and list print more: they are the forms that read). Where the lists are not beside the repository the script
  says so and ends with 1. Exit code 0 when the item was written, 1 when it was refused.

.EXAMPLE
  .\tools\item.ps1 new -Title 'axCalc: the history says its length' -App axCalc -Priority Low -Where 'docs/axCalc/SPEC.md AC-5' -Notes 'Small. Proposed Low: nothing waits on it.'
  .\tools\item.ps1 note -Name 'history says its length' -Text 'The words are decided: "12 entries".'
  .\tools\item.ps1 done -Name 'history says its length'
  .\tools\item.ps1 set -Name 'history says its length' -Field Due -Value 2027-01-31
  .\tools\item.ps1 list -Field Due
  .\tools\item.ps1 timeline
  .\tools\item.ps1 find -Words 'history length' -App axCalc -Only closed -Commits
  .\tools\item.ps1 ask -Text 'Copy the proposed settings file over .claude\settings.json.' -Name 'history says its length' -Kind Other
  .\tools\item.ps1 answered -Ask 'proposed settings file' -How 'session-start says guard: installed: ok'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidateSet('new', 'note', 'done', 'set', 'release', 'list', 'timeline', 'archive', 'find', 'ask', 'asks', 'answered', 'from')][string]$Form,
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
    # The asks of the maintainer: an ask's kind and command line, the words of an ask's sentence, how it is known done.
    [string]$Kind,
    [string]$Command,
    [string]$Ask,
    [string]$How,
    [switch]$Summary,
    # The form "find": the words, the narrowing by Tag (App is the option above), one half of the record, the commits.
    [string]$Words,
    [string]$Tag,
    [ValidateSet('open', 'closed')][string]$Only,
    [switch]$Commits,
    # Another list than the one beside the repository (the tests').
    [string]$Lists,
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

if ($Form -eq 'find' -and -not (Test-Path -LiteralPath $Lists)) {
    Write-Host 'Not found: the priorities list is not beside this repository (..\axkit-management\priorities). The lists are on the maintainer''s computer alone.'
    exit 2
}

if (-not (Test-Path -LiteralPath $Lists)) {
    Refuse 'the priorities list is not beside this repository (..\axkit-management\priorities). The lists are on the maintainer''s computer alone.'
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
    $options = 'Title', 'App', 'Priority', 'Release', 'Field', 'Value', 'Where', 'Notes', 'Name', 'Text', 'Kind', 'Command', 'Ask', 'How'
    $calls = @()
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
        $calls += , @($entryForm, $named)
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

# The file name a title gives: AxKit.Core ItemFiles.FileStem, in this script's words.
function Get-FileStem([string]$of) {
    $invalid = [IO.Path]::GetInvalidFileNameChars()
    $chars = $of.Trim().ToCharArray() | ForEach-Object { if ($invalid -contains $_ -or [char]::IsControl($_)) { ' ' } else { $_ } }
    $stem = ((-join $chars) -split ' ' | Where-Object { $_ }) -join ' '
    $stem = $stem.TrimEnd('.', ' ')
    if ($stem.Length -gt 120) { $stem = $stem.Substring(0, 120).TrimEnd('.', ' ') }
    $devices = @('CON', 'PRN', 'AUX', 'NUL') + (1..9 | ForEach-Object { "COM$_"; "LPT$_" })
    if ($devices -contains $stem.Split('.')[0].TrimEnd()) { $stem = '_' + $stem }
    if ($stem.Length -eq 0) { return 'Untitled' }
    return $stem
}

# The one item the words name; none and several are refused, as a commit message's are. With $openOnly, among the items
# not done (an ask belongs to work still open).
function Get-NamedItem([string]$words, [bool]$openOnly = $false) {
    if (-not $words) { Refuse 'say which item with -Name <words of its title>.' }
    $pool = @(Get-ListItems $Lists)
    if ($openOnly) { $pool = @($pool | Where-Object { -not (Get-ItemValue $_.Document 'Done') }) }
    $found = @(Find-ListItems $pool $words)
    if ($found.Count -eq 0) { Refuse ("no$(if ($openOnly) { ' open' }) item's title holds '$words'." + (Get-NearestTitles $pool $words)) }
    if ($found.Count -gt 1) {
        $titles = ($found | Select-Object -First 6 | ForEach-Object { '    ' + $_.Title }) -join "`n"
        Refuse "'$words' names $($found.Count) items; use more of the title:`n$titles"
    }
    return $found[0]
}

if (Test-EarlierList $Lists) {
    Refuse 'the priorities list is written in axTask''s earlier format, which the scripts no longer read. Open the list in axTask and convert it (Enter on the list) first.'
}

# The list's configuration: the fields of its items, in their order (list.json, "item fields").
$listConfig = Get-ListConfig $Lists

$today = (Get-Date).ToString('yyyy-MM-dd')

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

# ---- The timeline (docs/axTask/SPEC.md TK-4.13; the maintainer, 2026-12-03: "start adding time estimates to the items
# in the queue so we can have a sense of when things might push any deadlines past due") ----
# AxTask.Core Timeline, in this script's words: ItemScriptTests lays one list by both and holds them to one result.
# Nothing is compared but the estimates, the two settings of the list and the dates: no margin, no weight, no threshold.

$invariantCulture = [Globalization.CultureInfo]::InvariantCulture
$weekDays = @('Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday')

# A value as a text: a text itself, a number as written (AxKit.Core FieldTypes.PlainText, in this script's words).
function Get-PlainValue($held) {
    if ($null -eq $held) { return '' }
    if ($held -is [string]) { return $held }
    if ($held -is [bool]) { return "$held".ToLowerInvariant() }
    if ($held -is [System.IConvertible]) { return ([System.IConvertible]$held).ToString($invariantCulture) }
    return "$held"
}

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

# The comparer of axTask's order of names (AxKit.Core NaturalOrder: Windows' own StrCmpLogicalW).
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

# The open items in the order of work: the list's own order (by name as axTask sorts names, then the configuration's
# "order" and "new items", AxTask.Core ListOrder), then by Priority, the first option first, those without one last.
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
    foreach ($needed in @(@('Title', $Title), @('App', $App), @('Priority', $Priority), @('Where', $Where), @('Notes', $Notes))) {
        if (-not "$($needed[1])".Trim()) { Refuse "a new item needs -$($needed[0])." }
    }

    # The fields of a new item are the list's own, from its configuration (list.json, "item fields"): the item is
    # the link to that file, its Title, and each field with the value a new item starts with.
    if ($null -eq $listConfig) { Refuse 'the list has no configuration that reads (list.json, format axkit-list 2), so the fields of a new item are not known.' }
    $titles = @(Get-ItemFieldTitles $listConfig)

    Assert-ApprovedFromOutside $Title.Trim() @($Title, $Where, $Notes)
    $document = New-ListItem $Title.Trim() $listConfig

    $priorityField = @($listConfig.'item fields') | Where-Object { "$($_.title)" -ieq 'Priority' } | Select-Object -First 1
    $priorities = @($priorityField.options)
    $chosen = @($priorities | Where-Object { $_ -ieq $Priority })
    if ($chosen.Count -ne 1) { Refuse "the priority '$Priority' is not one of the list's: $($priorities -join ', ')." }

    $values = [ordered]@{ 'Priority' = $chosen[0]; 'App' = $App.Trim(); 'Where it is written' = $Where.Trim(); 'Notes' = $Notes.Trim() }
    foreach ($key in $values.Keys) {
        if ($titles -notcontains $key) { Refuse "the list's items have no field '$key' (list.json, ""item fields"")." }
        $document = Set-ItemValue $document $key $values[$key] $listConfig
    }

    if ("$Release".Trim()) { $document = Set-ItemValue $document 'Release' (Get-ListRelease) $listConfig }

    $file = Join-Path $Lists ((Get-FileStem $Title) + '.json')
    if (Test-Path -LiteralPath $file) { Refuse "an item of that name exists: $([IO.Path]::GetFileName($file))." }
    Save-ListItem $file $document
    Write-Host "Priorities list, new item: $($Title.Trim())"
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
        $closed = [bool](Get-ItemValue $one.Document 'Done')
        if ($Only -eq 'open' -and $closed) { continue }
        if ($Only -eq 'closed' -and -not $closed) { continue }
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
        $matching.Add([pscustomobject]@{ Item = $one; Closed = $closed; Notes = $itemNotes })
    }

    $ofHalf = @{}
    foreach ($half in @($true, $false)) {
        $ofHalf[$half] = @(Sort-Ordinal @($matching.ToArray() | Where-Object { $_.Closed -eq $half }) { $_.Item.Title })
    }
    $openFound = @($ofHalf[$false])
    $closedFound = @($ofHalf[$true])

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

        # The stretch of the Notes around the first word found there, on one line, 200 characters at most.
        $flat = ($found.Notes -replace '\s+', ' ').Trim()
        $at = -1
        foreach ($word in $wanted) {
            $at = $flat.IndexOf($word, [StringComparison]::OrdinalIgnoreCase)
            if ($at -ge 0) { break }
        }
        if ($at -ge 0) {
            $from = [Math]::Max(0, [Math]::Min($at - 80, $flat.Length - 200))
            Write-Host "    $($flat.Substring($from, [Math]::Min(200, $flat.Length - $from)))"
        }

        if ($commitsOf.ContainsKey($found.Item.File)) {
            foreach ($commitLine in @($commitsOf[$found.Item.File] | Select-Object -First 10)) { Write-Host "    commit $commitLine" }
        }
    }

    if ($openFound.Count + $closedFound.Count -eq 0) {
        Write-Host 'No item holds these words.'
        exit 1
    }
    Write-Host "$($openFound.Count) open and $($closedFound.Count) closed items hold these words."
    exit 0
}

if ($Form -eq 'archive') {
    # The top folder's Archive (axTask's, docs/axKit/item-apps.md IA-D4), which axTask leaves out of every list and
    # smart list, with a list of the same name as this one: the done items move there, with a copy of this list's
    # list.json, so that they still read as items, in axTask's Archive and for tools\reports-check.ps1.
    $archive = Join-Path (Join-Path (Split-Path $Lists -Parent) 'Archive') (Split-Path $Lists -Leaf)
    $finished = @(Get-ListItems $Lists | Where-Object { Get-ItemValue $_.Document 'Done' })
    if ($finished.Count -eq 0) {
        Write-Host 'Priorities list, archived: no item is done'
        exit 0
    }

    New-Item -ItemType Directory -Force -Path $archive | Out-Null
    Copy-Item -LiteralPath (Join-Path $Lists 'list.json') -Destination (Join-Path $archive 'list.json') -Force
    foreach ($one in $finished) {
        # A name the Archive holds already gets " - 2", as axTask names a file (AxKit.Core ItemFiles.FreePath).
        $stem = [IO.Path]::GetFileNameWithoutExtension($one.File)
        $to = Join-Path $archive "$stem.json"
        $count = 2
        while (Test-Path -LiteralPath $to) {
            $to = Join-Path $archive "$stem - $count.json"
            $count++
        }

        Move-Item -LiteralPath $one.File -Destination $to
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
    if ("$Name".Trim()) { $forItem = (Get-NamedItem $Name.Trim() $true).Title }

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
    if ($found.Count -gt 1) {
        $sentences = ($found | Select-Object -First 6 | ForEach-Object { '    ' + $_.Title }) -join "`n"
        Refuse "'$($Ask.Trim())' names $($found.Count) open asks; use more of the sentence:`n$sentences"
    }

    $asksConfig = Get-ListConfig $asksFolder
    $document = Set-ItemValue $found[0].Document 'Done' $true $asksConfig
    $document = Set-ItemValue $document 'Confirmed' "${today}: $($How.Trim())" $asksConfig
    Save-ListItem $found[0].File $document
    Write-Host "Asks list, answered: $($found[0].Title)"
    exit 0
}

$item = Get-NamedItem $Name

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

# The levels a key names, the field's title first: Details.Link gives Details and Link, v1..2 gives v1.2; $null for
# a key with an empty level (AxKit.Core ItemChange.Levels, in this script's words).
function Get-KeyLevels([string]$key) {
    $levels = New-Object System.Collections.Generic.List[string]
    $level = New-Object System.Text.StringBuilder
    for ($i = 0; $i -lt $key.Length; $i++) {
        if ($key[$i] -ne '.') { [void]$level.Append($key[$i]); continue }
        if ($i + 1 -lt $key.Length -and $key[$i + 1] -eq '.') { [void]$level.Append('.'); $i++; continue }
        $levels.Add($level.ToString())
        [void]$level.Clear()
    }
    $levels.Add($level.ToString())
    if ($levels.Count -gt 1 -and @($levels | Where-Object { $_.Length -eq 0 }).Count -gt 0) { return $null }
    return , $levels.ToArray()
}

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

# The item's document with one value set by its key (the set form), and the words of the line it prints.
function Set-ItemByKey($document, [string]$key, [string]$given) {
    $levels = Get-KeyLevels $key
    if ($null -eq $levels) { Refuse "${key}: A key is a field's title, with a full stop before each level below it; a full stop in a title is written twice." }
    if ($levels[0] -ieq 'Title') { Refuse 'the Title is changed in axTask, which renames the item''s file with it.' }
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

    if ($levels.Count -eq 1) {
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
    if ($Form -eq 'set' -and -not $PSBoundParameters.ContainsKey('Field')) { Refuse 'say which field with -Field <its title> and the value with -Value <value>.' }
    if ($Form -eq 'set' -and -not $PSBoundParameters.ContainsKey('Value')) { Refuse 'say the value with -Value <value>; -Value '''' empties the field.' }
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
    }
    Save-ListItem $item.File $result.Document
    Write-Host "Priorities list, $($result.Key) $($result.Said): $($item.Title)"
    exit 0
}

# done
Assert-ItemField 'Done'
if (Get-ItemValue $item.Document 'Done') {
    Write-Host "Priorities list, already done: $($item.Title)"
    exit 0
}
# No item is done while a step of the maintainer's is open for it (the same refusal as the commit hook's Item done:).
$openSteps = Get-OpenStepsRefusal $Lists $item.Title
if ($openSteps) {
    Write-Host $openSteps
    exit 1
}
Save-ListItem $item.File (Set-ItemValue $item.Document 'Done' $true $listConfig)
Write-Host "Priorities list, marked done: $($item.Title)"
exit 0

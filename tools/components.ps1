<#
.SYNOPSIS
Prints the page of the canonical pieces every window is made of, the types of window and which app is which; or
checks docs\axKit\components.json (-Check).

.DESCRIPTION
The source is docs\axKit\components.json (docs\axKit\framework.md FW-7.3; the maintainer, 2026-11-22: "a similar
document to the key mappings that holds a collection of ui interface components so that read-only text, editable
text, selectable list, and forms are all becoming canonical components that are used to compose anything further").
The page is for reading, printed to the output stream: each component with what it is, what is built into it, what
it says and its sound when the focus enters it; each type of window with its panes; each app with its type today and
the type it is to be.

The script also holds the file to itself, in both ways it runs: every pane of a window type and every type an app
names is one the file defines; every class it names is in the file it names. What the sources must hold beyond that
(an app's window derives from its type's class, every app of the bundle is listed once) is
tests\AxKit.Tests\ComponentsTests.cs.

-Members <type> prints what one window type gives an app, read from the sources of its class (base for the window
base under every type; conversation, editor, navigator, hotkey): what an app must write, what it may write in place
of a default and what it may use, each member with the first sentence of its summary. It is the page to read before
an app is built or changed on a type, in place of the class's files. -Check also fails on a member an app can reach
that has no summary.

Nothing is written to disk. -Check prints no page: it exits with 1 when the file does not hold, a line for each
thing to correct, and otherwise says the counts in one line. tools\pages.ps1 runs -Check, and so test.ps1 and
build.yml. The script stays ASCII.
#>
[CmdletBinding()]
param([switch]$Check, [string]$Members = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $PSScriptRoot 'ordinal.ps1')
$sourcePath = Join-Path $root 'docs\axKit\components.json'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json

$problems = New-Object System.Collections.Generic.List[string]
$componentIds = @($data.components | ForEach-Object { $_.id })
$typeIds = @($data.'window types' | ForEach-Object { $_.id })

# Every class the file names is declared in the file it names.
foreach ($entry in @($data.components) + @($data.'window types')) {
    $file = Join-Path $root ($entry.file -replace '/', '\')
    if (-not (Test-Path -LiteralPath $file)) {
        $problems.Add("'$($entry.id)': there is no file $($entry.file).")
    }
    elseif ([IO.File]::ReadAllText($file) -notmatch ("class " + [regex]::Escape($entry.class) + "\b")) {
        $problems.Add("'$($entry.id)': $($entry.file) declares no class $($entry.class).")
    }
}

foreach ($type in $data.'window types') {
    foreach ($pane in $type.panes) {
        if ($componentIds -notcontains $pane) { $problems.Add("The window type '$($type.id)' names the pane '$pane', which is no component of the file.") }
    }
}

foreach ($app in $data.apps) {
    foreach ($named in @($app.type, $app.'to be')) {
        if ($named -and ($typeIds -notcontains $named)) { $problems.Add("$($app.app) names the type '$named', which is no window type of the file.") }
    }

    if (-not $app.'to be') { $problems.Add("$($app.app) does not say which type it is to be.") }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "components: $_" }
    Write-Host "docs/axKit/components.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

# ---- what a class gives the app built on it, read from its sources (-Members, and counted by -Check) ----

# A class's files: <Class>.cs and its partial files <Class>.<Part>.cs beside it, in the order of their names.
function Get-ClassFiles([string]$ClassName, [string]$FirstFile) {
    $folder = Split-Path -Parent (Join-Path $root ($FirstFile -replace '/', '\'))
    return @(Sort-Ordinal @(Get-ChildItem -LiteralPath $folder -Filter "$ClassName*.cs" | Where-Object { $_.Name -eq "$ClassName.cs" -or $_.Name -like "$ClassName.*.cs" }) { $_.Name })
}

# The first sentence of a member's summary, its tags taken out; empty when it has none.
function Get-FirstSentence([string[]]$DocLines) {
    $all = ($DocLines | ForEach-Object { $_.Trim() -replace '^///\s?', '' }) -join ' '
    $found = [regex]::Match($all, '<summary>(.*?)</summary>', 'Singleline')
    if (-not $found.Success) { return '' }
    $text = $found.Groups[1].Value
    $text = [regex]::Replace($text, '<(?:see|paramref|typeparamref)\s+(?:cref|name|langword)="([^"]+)"\s*/>', '$1')
    $text = [regex]::Replace($text, '</?[a-zA-Z][^>]*>', '')
    $text = $text.Replace('&lt;', '<').Replace('&gt;', '>').Replace('&amp;', '&')
    $text = ([regex]::Replace($text, '\s+', ' ')).Trim()
    $sentence = [regex]::Match($text, '^(.*?\.)(?=\s+[A-Z"(]|\s*$)')
    if ($sentence.Success) { return $sentence.Groups[1].Value }
    return $text
}

# Every member of the class an app can reach: what it must write (abstract), what it may write (virtual, with a
# default) and what it may use (the rest of the protected members). One object each: Kind, Name, Signature, Says.
function Get-ClassMembers([string]$ClassName, [string]$FirstFile) {
    $found = New-Object System.Collections.Generic.List[object]
    foreach ($file in (Get-ClassFiles $ClassName $FirstFile)) {
        $doc = New-Object System.Collections.Generic.List[string]
        foreach ($line in [IO.File]::ReadAllLines($file.FullName)) {
            if ($line -match '^\s*///') { $doc.Add($line); continue }
            if ($line -match '^\s*\[') { continue }
            $member = [regex]::Match($line, '^    protected (?:internal )?((?:abstract |virtual |static |async |override |sealed |new |readonly |const )*)(.+)$')
            if ($member.Success) {
                $signature = ([regex]::Replace($member.Groups[2].Value, '\s*(=>|\{|;|= ).*$', '')).Trim()
                # Parameters that go on in the lines below are cut short here.
                if ($signature.Contains('(') -and -not $signature.Contains(')')) { $signature = $signature.TrimEnd(',', ' ') + ', ...)' }
                $named = [regex]::Match($signature, '(\w+)(?:<[\w, ]+>)?\(')
                if (-not $named.Success) { $named = [regex]::Match($signature, '(\w+)$') }
                $how = $member.Groups[1].Value
                $kind = if ($how -match 'override') { 'written here' } elseif ($how -match 'abstract') { 'must write' } elseif ($how -match 'virtual') { 'may write' } else { 'may use' }
                $says = Get-FirstSentence $doc.ToArray()
                # A constructor says what it is by being one.
                if (-not $says -and $signature.StartsWith($ClassName + '(')) { $says = 'The constructor: what the app''s window passes on as it is made.' }
                $found.Add([pscustomobject]@{ Kind = $kind; Name = $named.Groups[1].Value; Signature = $signature; Says = $says; Class = $ClassName })
            }
            $doc.Clear()
        }
    }
    return @(Sort-Ordinal @($found | ForEach-Object { $_ }) { "{0}`t{1}" -f $_.Name, $_.Signature })
}

# The classes an app builds on: the window base, then each window type with the class over it where it has one.
$bases = New-Object System.Collections.Generic.List[object]
$bases.Add([pscustomobject]@{ Id = 'base'; Title = 'The window base, under every type'; Classes = @('AxKitForm'); File = 'src/AxKit.Forms/AxKitForm.cs' })
foreach ($type in $data.'window types') {
    $classes = @($type.class)
    if ($type.'with a program') { $classes += $type.'with a program' }
    $bases.Add([pscustomobject]@{ Id = $type.id; Title = $type.title; Classes = $classes; File = $type.file })
}

# Every member an app can reach says what it is in a summary: the page of -Members is made of those sentences.
$reachable = 0
if ($Check) {
    foreach ($one in $bases) {
        foreach ($className in $one.Classes) {
            foreach ($member in @(Get-ClassMembers $className $one.File | Where-Object { $_.Kind -ne 'written here' })) {
                $reachable++
                if (-not $member.Says) { $problems.Add("$className has no summary at '$($member.Signature)': an app can reach it, so it says what it is (/// <summary>).") }
            }
        }
    }
    if ($problems.Count -gt 0) {
        $problems | ForEach-Object { Write-Host "components: $_" }
        Write-Host "The window types' members do not all say what they are: $($problems.Count) line(s) above to correct."
        exit 1
    }
}

if ($Members) {
    $asked =@($bases | Where-Object { $_.Id -eq $Members })
    if ($asked.Count -eq 0) {
        Write-Host "No window type '$Members'. The types: $(@($bases | ForEach-Object { $_.Id }) -join ', ')."
        exit 1
    }
    $page = New-Object System.Collections.Generic.List[string]
    $page.Add("# $($asked[0].Title): what it gives an app")
    $page.Add('')
    $page.Add("Printed by ``tools/components.ps1 -Members $Members`` from the sources: every protected member of the class, with the")
    $page.Add('first sentence of its summary. What an app must write, what it may write in place of a default, and what it may')
    $page.Add('use. The whole summary, and the reasons, are at the member in its file. A type an app sets up with a record in place')
    $page.Add('of deriving from it (the editor, with `EditorApp`) has few members here.')
    $baseMust = @(Get-ClassMembers $bases[0].Classes[0] $bases[0].File | Where-Object { $_.Kind -eq 'must write' })
    $written = New-Object System.Collections.Generic.List[string]
    $over = if ($asked[0].Classes.Count -gt 1) { $asked[0].Classes[1] } else { '' }
    $overWritten = if ($over) { @(Get-ClassMembers $over $asked[0].File | Where-Object { $_.Kind -eq 'written here' } | ForEach-Object { $_.Name }) } else { @() }
    foreach ($className in $asked[0].Classes) {
        if ($className -eq $over) { $over = '' }
        $all = @(Get-ClassMembers $className $asked[0].File)
        $page.Add('')
        $page.Add("## ``$className`` ($(@(Get-ClassFiles $className $asked[0].File | ForEach-Object { $_.Name }) -join ', '))")
        if ($asked[0].Id -ne 'base') {
            # What the window base asks for and this class, or the one under it, has not written: the app's to write.
            $all | Where-Object { $_.Kind -eq 'written here' } | ForEach-Object { $written.Add($_.Name) }
            $left = @($baseMust | Where-Object { $written -notcontains $_.Name })
            if ($left.Count -gt 0) {
                $page.Add('')
                $page.Add("### An app must write, asked by the window base ($($left.Count))")
                $page.Add('')
                foreach ($one in $left) { $page.Add("- ``$($one.Signature)``: $($one.Says)") }
            }
        }
        foreach ($kind in 'must write', 'may write', 'may use') {
            $ofKind = @($all | Where-Object { $_.Kind -eq $kind })
            if ($ofKind.Count -eq 0) { continue }
            $page.Add('')
            $page.Add("### An app $kind ($($ofKind.Count))")
            $page.Add('')
            foreach ($one in $ofKind) {
                $says = if ($one.Says) { $one.Says } else { 'No summary.' }
                # What the class over this one (the window over a program) has written is no longer the app's.
                if ($kind -eq 'must write' -and $over -and $overWritten -contains $one.Name) { $says += " Written by ``$over``, for an app on it." }
                $page.Add("- ``$($one.Signature)``: $says")
            }
        }
    }
    Write-Output $page
    exit 0
}

$soundOf = @{
    'list-entered'  = 'three quick beeps up, then four quick beeps going down'
    'text-entered'  = 'three quick beeps up, then one low long tone'
    'field-entered' = 'three quick beeps up, then one long tone'
    'form-entered'  = 'three quick beeps up, then beeps and tones together'
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The components and the window types')
$lines.Add('')
$lines.Add('Printed by `tools/components.ps1` from `docs/axKit/components.json`. The design is')
$lines.Add('`docs/axKit/framework.md`: every window of axKit is one of a few types, and each type is made only of the')
$lines.Add('pieces below. Learn a piece once and it works the same wherever it appears.')
$lines.Add('')
$lines.Add('## The components')
foreach ($component in $data.components) {
    $lines.Add('')
    $lines.Add("### $($component.title)")
    $lines.Add('')
    $lines.Add("- What: $($component.what)")
    $lines.Add("- Built into it: $($component.'built in')")
    if ($component.selection) { $lines.Add("- Selecting: $($component.selection)") }
    $lines.Add("- Its sound: $($soundOf[$component.'entry event']) (the kind of event ``$($component.'entry event')``, SPEC AX-7.11). It plays whenever the focus enters it from outside; moving inside it is silent. Then: $($component.says)")
    $lines.Add("- Its keys, by family (``docs/axKit/key-groups.md``): $($component.keys -join ', ').")
    $lines.Add("- The code: ``$($component.class)``, ``$($component.file)``.")
}

$lines.Add('')
$lines.Add('## The window types')
foreach ($type in $data.'window types') {
    $made = @($type.panes | ForEach-Object { $id = $_; ($data.components | Where-Object { $_.id -eq $id }).title.ToLowerInvariant() })
    # An app is on the type of its window, and one with a second whole window (axTemplate's launcher) on that
    # window's type too, said as its second.
    $here = @($data.apps | ForEach-Object {
            $second = $_.PSObject.Properties['second type']
            if ($_.type -eq $type.id) { $_.app }
            elseif ($second -and $second.Value -eq $type.id) { "$($_.app) (its second window)" }
        })
    $coming = @($data.apps | Where-Object { $_.type -ne $type.id -and $_.'to be' -eq $type.id } | ForEach-Object { $_.app })
    $lines.Add('')
    $lines.Add("### $($type.title)")
    $lines.Add('')
    $lines.Add("- What: $($type.what)")
    $lines.Add("- Made of: $($made -join '; ').")
    $lines.Add("- Moving: $($type.moving)")
    $lines.Add('- Apps on it: ' + $(if ($here.Count -gt 0) { ($here -join ', ') + '.' } else { 'none yet.' }))
    if ($coming.Count -gt 0) { $lines.Add("- To move onto it: $($coming -join ', ').") }
    $lines.Add("- The code: ``$($type.class)``, ``$($type.file)``.")
    # A type whose window stands over a program has a second class, which adds the program to the first.
    $programClass = $type.'with a program'
    if ($programClass) { $lines.Add("- Over a program in a console: ``$programClass``, which derives from it.") }
}

$owed = @($data.apps | Where-Object { -not $_.type })
$lines.Add('')
$lines.Add('## The apps')
$lines.Add('')
$lines.Add("$($data.apps.Count) apps: $($data.apps.Count - $owed.Count) on a type, $($owed.Count) with a window of their own still to move.")
$lines.Add('')
$lines.Add('| App | Type today | To be | Note |')
$lines.Add('|---|---|---|---|')
foreach ($app in $data.apps) {
    $today = if ($app.type) { $app.type } else { 'a window of its own' }
    $secondType = $app.PSObject.Properties['second type']
    if ($secondType -and $secondType.Value) { $today = "$today, and $($secondType.Value) for its second window" }
    $lines.Add("| $($app.app) | $today | $($app.'to be') | $($app.note) |")
}

$summary = "$($data.components.Count) components, $($data.'window types'.Count) window types, $($data.apps.Count) apps, $($owed.Count) still to move"
if ($Check) {
    Write-Host "docs/axKit/components.json holds: $summary; $reachable members an app can reach, each with its summary."
    exit 0
}

Write-Output $lines
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0

<#
.SYNOPSIS
Prints the page of the canonical pieces every window is made of, the types of window and which app is which; or
checks docs\axKit\components.json (-Check).

.DESCRIPTION
The source is docs\axKit\components.json (docs\axKit\framework.md FW-7.3; the maintainer, 2026-11-22: "a similar
document to the key mappings that holds a collection of ui interface components so that read-only text, editable
text, selectable list, and forms are all becoming canonical components that are used to compose anything further").
The page is for reading, printed to the output stream: each component with what it is, what is built into it, what
it says and its sound when the focus enters it, in the plain words docs\axKit\families.json gives that sound (rule 13);
each type of window with its panes; each app with its type, the one Dispatch.Apps gives its window, and its note.

The script also holds the file to itself, in both ways it runs: every pane of a window type and every type an app
names is one the file defines, and every app names one; every class it names is in the file it names; every
component names an entry event, each a kind of families.json with one sound in plain words. What the sources must
hold beyond that (an app's type is the one of Dispatch.Apps, its window derives from its type's class, every app of
the bundle is listed once) is tests\AxKit.Tests\ComponentsTests.cs.

-Members <type> prints what one window type gives an app, read from the sources of its class (base for the window
base under every type; conversation, editor, navigator, hotkey), the type named by its id or by one of its classes
(navigator or ItemForm): what an app must write, what it may write in place
of a default and what it may use, each member with the first sentence of its summary. It is the page to read before
an app is built or changed on a type, in place of the class's files. -Check also fails on a member an app can reach
that has no summary.

-Overrides <type> or <type>.<member> says the reverse: for each member of the type's class that an app must write or
may replace, which apps replace it (the app's name, the file and line of the override, and whether the override's body
holds base.<Name>: "calls base", or "replaces base"; nothing is said for an abstract member), and "no app" for a member
none replaces. An override counts wherever it stands in a class under src\Ax<Name> that derives, directly or through
another class, from the type's class (for base, every app counts). The last line counts the members: all, replaced by
some app, replaced by none. A name the type does not have is refused with the type's replaceable members (exit 1).

-Shape prints the measured shape of the code, numbers and names only, no judgement: lines per project of src, the twelve
largest files, each window type with its class, files, lines, the members an app must write and may replace and two
lists (those no app replaces, those every app on the type replaces), and each app with its type, its chain of classes
from its window class up to Form and how many members it replaces.

-Json prints the same measurement as one line of JSON in place of the page (tools\measure.ps1 reads it; the pages stay
as they are): projects (name, files, lines), types (id, classes, files, lines, the members an app must write and may
replace, those no app replaces, those every app on the type replaces, the apps on it), apps (type, depth of the
longest chain, members replaced, lines of the app's window project) and newApp (for each window type, the members a new
app must write: asked by the window base and by the type itself, and the smallest app on the type with its window's
lines).

Both are read with regular expressions over the sources, not a parser. What they cannot see: an override in a class
nested in another class is counted for the nested class, found by the indent of its closing brace, so an oddly
indented file is misread; two members of one name
with different parameters (they are one), a base class named in a file other than the one that declares the class's
first part (the declaration holding the base list is the one read), a base call written in some way other than
base.<Name>, and a window class made in code other than a class declaration. -Check makes both pages in memory for
every type and fails with the type and the error when one cannot be made.

Nothing is written to disk. -Check prints no page: it exits with 1 when the file does not hold, a line for each
thing to correct, and otherwise says the counts in one line. tools\pages.ps1 runs -Check, and so test.ps1 and
build.yml. The script stays ASCII.

.EXAMPLE
  .\tools\components.ps1 -Overrides navigator
  .\tools\components.ps1 -Overrides base.OnNoticeOpened

.EXAMPLE
  .\tools\components.ps1 -Shape

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\components.ps1 -Members navigator
#>
[CmdletBinding()]
param([switch]$Check, [string]$Members = '', [string]$Overrides = '', [switch]$Shape, [switch]$Json)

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
    if (-not $app.type) { $problems.Add("$($app.app) names no window type: every app is on one (FW-7.1), the type Dispatch.Apps gives its window.") }
    elseif ($typeIds -notcontains $app.type) { $problems.Add("$($app.app) names the type '$($app.type)', which is no window type of the file.") }
    $second = $app.PSObject.Properties['second type']
    if ($second -and $second.Value -and ($typeIds -notcontains $second.Value)) { $problems.Add("$($app.app) names the second type '$($second.Value)', which is no window type of the file.") }
}

# Each component's sound, in the plain words of docs\axKit\families.json (rule 13: the one description of the kinds
# and their sounds): the kind of each entry event, its sound, and that sound's words.
$familiesPath = Join-Path $root 'docs\axKit\families.json'
$families = [IO.File]::ReadAllText($familiesPath, [Text.Encoding]::UTF8) | ConvertFrom-Json
$soundsOfKind = @{}
foreach ($family in @($families.events)) { foreach ($kind in @($family.members)) { if ($kind.id) { $soundsOfKind["$($kind.id)"] = @($kind.sounds | Where-Object { $_ }) } } }
$plainOfSound = @{}
foreach ($family in @($families.sounds)) { foreach ($sound in @($family.members)) { if ($sound.id -and $sound.plain) { $plainOfSound["$($sound.id)"] = "$($sound.plain)" } } }
foreach ($component in $data.components) {
    $kinds = @($component.'entry events' | Where-Object { $_ })
    if ($kinds.Count -eq 0) { $problems.Add("The component '$($component.id)' names no entry event (FW-3.8: a component cannot exist without one).") }
    foreach ($kind in $kinds) {
        if (-not $soundsOfKind.ContainsKey($kind)) { $problems.Add("The component '$($component.id)' names the entry event '$kind', which is no kind of docs/axKit/families.json.") }
        elseif ($soundsOfKind[$kind].Count -ne 1 -or -not $plainOfSound.ContainsKey("$($soundsOfKind[$kind][0])")) { $problems.Add("The component '$($component.id)': its entry event '$kind' has no one sound with plain words in docs/axKit/families.json.") }
    }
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
$memberCache = @{}
function Get-ClassMembers([string]$ClassName, [string]$FirstFile) {
    if ($memberCache.ContainsKey($ClassName)) { return $memberCache[$ClassName] }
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
    $sorted = @(Sort-Ordinal @($found | ForEach-Object { $_ }) { "{0}`t{1}" -f $_.Name, $_.Signature })
    $memberCache[$ClassName] = $sorted
    return $sorted
}

# The classes an app builds on: the window base, then each window type with the class over it where it has one.
$bases = New-Object System.Collections.Generic.List[object]
$bases.Add([pscustomobject]@{ Id = 'base'; Title = 'The window base, under every type'; Classes = @('AxKitForm'); File = 'src/AxKit.Forms/AxKitForm.cs' })
foreach ($type in $data.'window types') {
    $classes = @($type.class)
    if ($type.'with a program') { $classes += $type.'with a program' }
    $bases.Add([pscustomobject]@{ Id = $type.id; Title = $type.title; Classes = $classes; File = $type.file })
}

# ---- who replaces what, and the shape of the code (-Overrides, -Shape, and made in memory by -Check) ----

# Every .cs file of src read once (bin and obj left out); the classes and what they derive from; every override.
$sourceFiles = New-Object System.Collections.Generic.List[object]
$linesOfPath = @{}
$classBase = @{}
$projectClasses = @{}
$replacedByName = @{}
$replaceableCache = @{}
$appOfFolder = @{}
foreach ($one in $data.apps) { $appOfFolder['Ax' + $one.app.Substring(2)] = $one.app }

function Read-Sources {
    if ($sourceFiles.Count -gt 0) { return }
    $classPattern = '^\s*(?:(?:public|internal|private|protected|sealed|abstract|partial|static)\s+)*class\s+(\w+)(?:<[^>]*>)?(?:\([^)]*\))?(?:\s*:\s*([\w.]+))?'
    $overridePattern = '^\s*(?:(?:public|protected|internal|private)\s+)+(?:sealed\s+)?override\s+[^={;]*?\b(\w+)\s*(?:\(|=>|\{|$)'
    foreach ($dir in (Get-ChildItem -LiteralPath (Join-Path $root 'src') -Directory)) {
        $projectClasses[$dir.Name] = @{}
        foreach ($file in @(Get-ChildItem -LiteralPath $dir.FullName -Filter '*.cs' -Recurse -File)) {
            $inside = $file.FullName.Substring($dir.FullName.Length)
            if ($inside -match '\\(bin|obj)\\') { continue }
            $text = [IO.File]::ReadAllLines($file.FullName)
            $rel = 'src/' + $dir.Name + ($inside -replace '\\', '/')
            $sourceFiles.Add([pscustomobject]@{ Project = $dir.Name; Rel = $rel; Lines = $text.Count })
            $linesOfPath[$file.FullName] = $text.Count
            $current = ''
            $open = New-Object System.Collections.Generic.List[object]
            for ($i = 0; $i -lt $text.Count; $i++) {
                $line = $text[$i]
                if ($line -match '^\s*//') { continue }
                # A class closes with a brace at the indent of its declaration.
                if ($open.Count -gt 0 -and $line.TrimEnd() -match '^\s*\}$' -and ($line.Length - $line.TrimStart().Length) -eq $open[$open.Count - 1].Indent) {
                    $open.RemoveAt($open.Count - 1)
                    $current = if ($open.Count -gt 0) { $open[$open.Count - 1].Name } else { '' }
                    continue
                }
                $declared = [regex]::Match($line, $classPattern)
                if ($declared.Success) {
                    $current = $declared.Groups[1].Value
                    $open.Add([pscustomobject]@{ Name = $current; Indent = ($line.Length - $line.TrimStart().Length) })
                    $projectClasses[$dir.Name][$current] = $true
                    if ($declared.Groups[2].Success) { $classBase[$current] = $declared.Groups[2].Value.Split('.')[-1] }
                    continue
                }
                $over = [regex]::Match($line, $overridePattern)
                if (-not ($over.Success -and $current)) { continue }
                $name = $over.Groups[1].Value
                $indent = $line.Length - $line.TrimStart().Length
                $calls = $false
                $last = [Math]::Min($text.Count - 1, $i + 400)
                for ($k = $i; $k -le $last; $k++) {
                    $body = $text[$k]
                    $bodyText = $body.Trim()
                    if ($k -gt $i -and $bodyText -ne '' -and ($body.Length - $body.TrimStart().Length) -le $indent -and $bodyText -notmatch '^[{}]') { break }
                    if ($body -match ('\bbase\.' + [regex]::Escape($name) + '\b')) { $calls = $true; break }
                }
                if (-not $replacedByName.ContainsKey($name)) { $replacedByName[$name] = New-Object System.Collections.Generic.List[object] }
                $replacedByName[$name].Add([pscustomobject]@{ Project = $dir.Name; Class = $current; Rel = $rel; Line = $i + 1; CallsBase = $calls })
            }
        }
    }
}

# Whether a class derives from another, directly or through the classes between.
function Test-Derives([string]$ClassName, [string]$Target) {
    $step = $ClassName
    for ($n = 0; $n -lt 20; $n++) {
        if (-not $classBase.ContainsKey($step)) { return $false }
        $step = $classBase[$step]
        if ($step -eq $Target) { return $true }
    }
    return $false
}

# A class's chain up to the first class the sources do not declare (Form): "MainForm > ConsoleForm > ... > Form".
function Get-Chain([string]$ClassName) {
    $names = @($ClassName)
    $step = $ClassName
    for ($n = 0; $n -lt 20; $n++) {
        if (-not $classBase.ContainsKey($step)) { break }
        $step = $classBase[$step]
        $names += $step
    }
    return $names -join ' > '
}

# For a window type: the members of its classes an app must write or may replace, each with the apps that replace it
# (App, Rel, Line, CallsBase). One object each: Class, Name, Kind, Signature, WrittenByOver, Replacers.
function Get-ReplaceableMembers($Entry) {
    if ($replaceableCache.ContainsKey($Entry.Id)) { return $replaceableCache[$Entry.Id] }
    Read-Sources
    $out = New-Object System.Collections.Generic.List[object]
    $upper = if ($Entry.Classes.Count -gt 1) { $Entry.Classes[1] } else { '' }
    $upperWrites = if ($upper) { @(Get-ClassMembers $upper $Entry.File | Where-Object { $_.Kind -eq 'written here' } | ForEach-Object { $_.Name }) } else { @() }
    foreach ($className in $Entry.Classes) {
        foreach ($one in @(Get-ClassMembers $className $Entry.File | Where-Object { $_.Kind -eq 'must write' -or $_.Kind -eq 'may write' })) {
            $by = New-Object System.Collections.Generic.List[object]
            if ($replacedByName.ContainsKey($one.Name)) {
                foreach ($found in $replacedByName[$one.Name]) {
                    if ($appOfFolder.ContainsKey($found.Project) -and (Test-Derives $found.Class $className)) {
                        $by.Add([pscustomobject]@{ App = $appOfFolder[$found.Project]; Rel = $found.Rel; Line = $found.Line; CallsBase = $found.CallsBase })
                    }
                }
            }
            $sortedBy = @(Sort-Ordinal @($by | ForEach-Object { $_ }) { "{0}`t{1}`t{2:D7}" -f $_.App, $_.Rel, $_.Line })
            $out.Add([pscustomobject]@{
                    Class = $className; Name = $one.Name; Kind = $one.Kind; Signature = $one.Signature
                    WrittenByOver = ($one.Kind -eq 'must write' -and $upper -and $className -ne $upper -and ($upperWrites -contains $one.Name))
                    Replacers = $sortedBy
                })
        }
    }
    $result = $out.ToArray()
    $replaceableCache[$Entry.Id] = $result
    return $result
}

# The page of -Overrides: "<type>" or "<type>.<member>". Throws a sentence when the type or the member is none.
function Get-OverridesPage([string]$Asked) {
    $typeId = $Asked
    $memberName = ''
    $dot = $Asked.IndexOf('.')
    if ($dot -ge 0) { $typeId = $Asked.Substring(0, $dot); $memberName = $Asked.Substring($dot + 1) }
    $entry = @($bases | Where-Object { $_.Id -eq $typeId })
    if ($entry.Count -eq 0) { throw "No window type '$typeId'. The types: $(@($bases | ForEach-Object { $_.Id }) -join ', ')." }
    $all = @(Get-ReplaceableMembers $entry[0])
    $chosen = $all
    if ($memberName) {
        $chosen = @($all | Where-Object { $_.Name -eq $memberName })
        if ($chosen.Count -eq 0) {
            throw "The window type '$typeId' has no replaceable member '$memberName'. Its replaceable members: $(@($all | ForEach-Object { $_.Name } | Select-Object -Unique) -join ', ')."
        }
    }
    $page = New-Object System.Collections.Generic.List[string]
    $page.Add("# Who replaces the members of $($entry[0].Title)")
    $page.Add('')
    $page.Add("Printed by ``tools/components.ps1 -Overrides $Asked`` from the sources: each member an app must write or may")
    $page.Add('replace, and the apps whose window class (a class under their folder that derives from the type''s class) has an')
    $page.Add('override of it, with the file and line and whether the override''s body holds a call of the base.')
    $replacedCount = 0
    foreach ($one in $chosen) {
        $page.Add('')
        $note = if ($one.WrittenByOver) { ", written by $($entry[0].Classes[1]) for an app on it" } else { '' }
        $page.Add("## ``$($one.Name)`` ($($one.Kind)$note), $($one.Class)")
        $page.Add('')
        if ($one.Replacers.Count -eq 0) { $page.Add('- no app') }
        else {
            $replacedCount++
            foreach ($by in $one.Replacers) {
                $base = if ($one.Kind -eq 'must write') { '' } elseif ($by.CallsBase) { ', calls base' } else { ', replaces base' }
                $page.Add("- $($by.App): $($by.Rel):$($by.Line)$base")
            }
        }
    }
    $page.Add('')
    $page.Add("$($chosen.Count) member(s): $replacedCount replaced by some app, $($chosen.Count - $replacedCount) by none.")
    return , $page
}

# The page of -Shape: measured numbers and names, no judgement.
function Get-ShapePage {
    Read-Sources
    $page = New-Object System.Collections.Generic.List[string]
    $page.Add('# The shape of the code')
    $page.Add('')
    $page.Add('Printed by `tools/components.ps1 -Shape`, measured from the sources (.cs files of src, bin and obj left out).')
    $page.Add('')
    $page.Add('## Projects')
    $page.Add('')
    $byProject = @($sourceFiles | Group-Object Project | ForEach-Object {
            [pscustomobject]@{ Name = $_.Name; Files = $_.Count; Lines = [int]($_.Group | Measure-Object Lines -Sum).Sum }
        })
    foreach ($one in (Sort-Ordinal $byProject { "{0:D7}`t{1}" -f (9999999 - $_.Lines), $_.Name })) {
        $page.Add("- $($one.Name): $($one.Files) files, $($one.Lines) lines")
    }
    $page.Add('')
    $page.Add("Sum: $($byProject.Count) projects, $(($byProject | Measure-Object Files -Sum).Sum) files, $(($byProject | Measure-Object Lines -Sum).Sum) lines.")
    $page.Add('')
    $page.Add('## The twelve largest files')
    $page.Add('')
    foreach ($one in @(Sort-Ordinal @($sourceFiles | ForEach-Object { $_ }) { "{0:D7}`t{1}" -f (9999999 - $_.Lines), $_.Rel } | Select-Object -First 12)) {
        $page.Add("- $($one.Rel): $($one.Lines) lines")
    }
    $page.Add('')
    $page.Add('## The window types')
    $replacedBy = @{}
    foreach ($entry in $bases) {
        $all = @(Get-ReplaceableMembers $entry)
        $files = @($entry.Classes | ForEach-Object { Get-ClassFiles $_ $entry.File })
        $fileLines = 0
        foreach ($one in $files) { $fileLines += $linesOfPath[$one.FullName] }
        $mustCount = @($all | Where-Object { $_.Kind -eq 'must write' }).Count
        $mayCount = @($all | Where-Object { $_.Kind -eq 'may write' }).Count
        $onType = @($data.apps | Where-Object {
                $second = $_.PSObject.Properties['second type']
                $entry.Id -eq 'base' -or $_.type -eq $entry.Id -or ($second -and $second.Value -eq $entry.Id)
            } | ForEach-Object { $_.app })
        $page.Add('')
        $page.Add("### $($entry.Id): $($entry.Classes -join ' + ')")
        $page.Add('')
        $page.Add("- $($files.Count) files, $fileLines lines; an app must write $mustCount members and may replace $mayCount.")
        $none = @($all | Where-Object { $_.Replacers.Count -eq 0 } | ForEach-Object { $_.Name })
        $everyOne = @($all | Where-Object {
                $apps = @($_.Replacers | ForEach-Object { $_.App })
                $onType.Count -gt 0 -and @($onType | Where-Object { $apps -notcontains $_ }).Count -eq 0
            } | ForEach-Object { $_.Name })
        $page.Add("- Replaceable members no app replaces ($($none.Count)): $(if ($none.Count) { $none -join ', ' } else { 'none' })")
        $page.Add("- Replaced by every one of the $($onType.Count) apps on the type ($($everyOne.Count)): $(if ($everyOne.Count) { $everyOne -join ', ' } else { 'none' })")
        foreach ($one in $all) {
            foreach ($by in $one.Replacers) {
                $key = "$($entry.Id)/$($one.Class).$($one.Name)"
                if (-not $replacedBy.ContainsKey($by.App)) { $replacedBy[$by.App] = @{} }
                $replacedBy[$by.App][$key] = $true
            }
        }
    }
    $page.Add('')
    $page.Add('## The apps')
    $page.Add('')
    foreach ($app in $data.apps) {
        $folder = 'Ax' + $app.app.Substring(2)
        $classes = @($projectClasses.Keys | Where-Object { $_ -ieq $folder } | ForEach-Object { $projectClasses[$_].Keys })
        $windows = @($classes | Where-Object { Test-Derives $_ 'AxKitForm' })
        $leaves = @($windows | Where-Object { $mine = $_; @($windows | Where-Object { $classBase[$_] -eq $mine }).Count -eq 0 })
        $chains = if ($leaves.Count -gt 0) { (@(Sort-Ordinal $leaves | ForEach-Object { Get-Chain $_ }) -join '; ') } else { 'no window class of its own' }
        $typeText = if ($app.type) { $app.type } else { 'none' }
        $second = $app.PSObject.Properties['second type']
        if ($second -and $second.Value) { $typeText += " and $($second.Value)" }
        $count = if ($replacedBy.ContainsKey($app.app)) { $replacedBy[$app.app].Count } else { 0 }
        $page.Add("- $($app.app): $typeText; $chains; replaces $count members.")
    }
    return , $page
}

# The shape as data (-Json): the numbers of -Shape, and what a new app of each type must write itself.
function Get-ShapeData {
    Read-Sources
    $projects = @($sourceFiles | Group-Object Project | ForEach-Object {
            [pscustomobject]@{ name = $_.Name; files = $_.Count; lines = [int]($_.Group | Measure-Object Lines -Sum).Sum }
        })
    $projects = @(Sort-Ordinal $projects { $_.name })
    $replacedBy = @{}
    $types = New-Object System.Collections.Generic.List[object]
    $newApp = New-Object System.Collections.Generic.List[object]
    $windowLines = @{}
    foreach ($app in $data.apps) {
        $folder = 'Ax' + $app.app.Substring(2)
        $windowLines[$app.app] = [int](@($sourceFiles | Where-Object { $_.Project -ieq $folder }) | Measure-Object Lines -Sum).Sum
    }
    $baseMust = @(Get-ClassMembers $bases[0].Classes[0] $bases[0].File | Where-Object { $_.Kind -eq 'must write' })
    foreach ($entry in $bases) {
        $all = @(Get-ReplaceableMembers $entry)
        $files = @($entry.Classes | ForEach-Object { Get-ClassFiles $_ $entry.File })
        $fileLines = 0
        foreach ($one in $files) { $fileLines += $linesOfPath[$one.FullName] }
        $onType = @($data.apps | Where-Object {
                $second = $_.PSObject.Properties['second type']
                $entry.Id -eq 'base' -or $_.type -eq $entry.Id -or ($second -and $second.Value -eq $entry.Id)
            } | ForEach-Object { $_.app })
        $none = @($all | Where-Object { $_.Replacers.Count -eq 0 } | ForEach-Object { $_.Name })
        $everyOne = @($all | Where-Object {
                $apps = @($_.Replacers | ForEach-Object { $_.App })
                $onType.Count -gt 0 -and @($onType | Where-Object { $apps -notcontains $_ }).Count -eq 0
            } | ForEach-Object { $_.Name })
        $must = @($all | Where-Object { $_.Kind -eq 'must write' } | ForEach-Object { $_.Name })
        $may = @($all | Where-Object { $_.Kind -eq 'may write' } | ForEach-Object { $_.Name })
        $types.Add([pscustomobject]@{
                id = $entry.Id; classes = @($entry.Classes); files = $files.Count; lines = $fileLines
                mustWrite = $must; mayReplace = $may; replacedByNoApp = $none; replacedByEveryApp = $everyOne; apps = $onType
            })
        foreach ($one in $all) {
            foreach ($by in $one.Replacers) {
                if (-not $replacedBy.ContainsKey($by.App)) { $replacedBy[$by.App] = @{} }
                $replacedBy[$by.App]["$($entry.Id)/$($one.Class).$($one.Name)"] = $true
            }
        }
        if ($entry.Id -eq 'base') { continue }
        # What a new app of the type writes: what the window base asks for that the type's classes have not written,
        # and what the type's own classes ask for that the class over them has not written.
        $written = @($entry.Classes | ForEach-Object { Get-ClassMembers $_ $entry.File } | Where-Object { $_.Kind -eq 'written here' } | ForEach-Object { $_.Name })
        $fromBase = @($baseMust | Where-Object { $written -notcontains $_.Name } | ForEach-Object { $_.Name })
        $fromType = @($all | Where-Object { $_.Kind -eq 'must write' -and -not $_.WrittenByOver } | ForEach-Object { $_.Name })
        $smallest = $null
        foreach ($name in $onType) {
            if ($null -eq $smallest -or $windowLines[$name] -lt $windowLines[$smallest]) { $smallest = $name }
        }
        $newApp.Add([pscustomobject]@{
                type = $entry.Id; askedByWindowBase = @(Sort-Ordinal $fromBase); askedByType = @(Sort-Ordinal $fromType)
                smallestApp = $smallest; smallestAppWindowLines = $(if ($smallest) { $windowLines[$smallest] } else { $null })
            })
    }
    $appRows = New-Object System.Collections.Generic.List[object]
    foreach ($app in $data.apps) {
        $folder = 'Ax' + $app.app.Substring(2)
        $classes = @($projectClasses.Keys | Where-Object { $_ -ieq $folder } | ForEach-Object { $projectClasses[$_].Keys })
        $windows = @($classes | Where-Object { Test-Derives $_ 'AxKitForm' })
        $leaves = @($windows | Where-Object { $mine = $_; @($windows | Where-Object { $classBase[$_] -eq $mine }).Count -eq 0 })
        $depth = 0
        foreach ($leaf in $leaves) {
            $steps = @((Get-Chain $leaf) -split ' > ').Count - 1
            if ($steps -gt $depth) { $depth = $steps }
        }
        $second = $app.PSObject.Properties['second type']
        $appRows.Add([pscustomobject]@{
                app = $app.app; type = $(if ($app.type) { $app.type } else { 'none' })
                secondType = $(if ($second -and $second.Value) { $second.Value } else { $null })
                chainDepth = $depth; membersReplaced = $(if ($replacedBy.ContainsKey($app.app)) { $replacedBy[$app.app].Count } else { 0 })
                windowLines = $windowLines[$app.app]
            })
    }
    return [pscustomobject]@{ projects = $projects; types = $types.ToArray(); apps = $appRows.ToArray(); newApp = $newApp.ToArray() }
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

    # The pages of -Overrides and -Shape are made in memory, for every type.
    foreach ($one in $bases) {
        try { $null = Get-OverridesPage $one.Id }
        catch { $problems.Add("-Overrides $($one.Id) cannot be made: $($_.Exception.Message)") }
    }
    try { $null = Get-ShapePage }
    catch { $problems.Add("-Shape cannot be made: $($_.Exception.Message)") }
    try { $null = Get-ShapeData }
    catch { $problems.Add("-Json cannot be made: $($_.Exception.Message)") }
    if ($problems.Count -gt 0) {
        $problems | ForEach-Object { Write-Host "components: $_" }
        Write-Host "The pages of -Overrides and -Shape cannot all be made: $($problems.Count) line(s) above to correct."
        exit 1
    }
}

if ($Overrides) {
    try { $overridesPage = Get-OverridesPage $Overrides }
    catch {
        Write-Host $_.Exception.Message
        exit 1
    }
    Write-Output $overridesPage
    exit 0
}

if ($Json) {
    Write-Output (ConvertTo-Json -InputObject (Get-ShapeData) -Depth 6 -Compress)
    exit 0
}

if ($Shape) {
    Write-Output (Get-ShapePage)
    exit 0
}

if ($Members) {
    # A type by its id (navigator) or by its class (ItemForm), which is how a brief or a note names it (2026-12-23: a
    # brief named the class, and the builder stood on the refusal).
    $asked =@($bases | Where-Object { $_.Id -eq $Members -or @($_.Classes) -contains $Members })
    if ($asked.Count -eq 0) {
        Write-Host "No window type '$Members'. The types: $(@($bases | ForEach-Object { "$($_.Id) ($(@($_.Classes) -join ', '))" }) -join ', ')."
        exit 1
    }
    $page = New-Object System.Collections.Generic.List[string]
    $page.Add("# $($asked[0].Title): what it gives an app")
    $page.Add('')
    $page.Add("Printed by ``tools/components.ps1 -Members $($asked[0].Id)`` from the sources: every protected member of the class, with the")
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
    $kinds = @($component.'entry events')
    $heard = @($kinds | ForEach-Object { "the kind of event ``$_``: $($plainOfSound["$($soundsOfKind[$_][0])"])" })
    $soundText = if ($kinds.Count -eq 1) { $heard[0] } else { "by what holds the focus in it, " + ($heard -join ' Or ') }
    $lines.Add("- Its sound (SPEC AX-7.11), $soundText It plays whenever the focus enters it from outside; moving inside it is silent. Then: $($component.says)")
    $lines.Add("- Its keys, by family (``docs/axKit/key-groups.md``): $($component.keys -join ', ').")
    $lines.Add("- The code: ``$($component.class)``, ``$($component.file)``.")
    $lines.Add("- Its host: $(if ($component.host) { $component.host } else { 'none named' }), the app whose window scripts check the piece itself.")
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
    $lines.Add('')
    $lines.Add("### $($type.title)")
    $lines.Add('')
    $lines.Add("- What: $($type.what)")
    $lines.Add("- Made of: $($made -join '; ').")
    $lines.Add("- Moving: $($type.moving)")
    $lines.Add('- Apps on it: ' + $(if ($here.Count -gt 0) { ($here -join ', ') + '.' } else { 'none yet.' }))
    $lines.Add("- The code: ``$($type.class)``, ``$($type.file)``.")
    $lines.Add("- Its host: $(if ($type.host) { $type.host } else { 'none named' }), the app whose window scripts check the type itself.")
    # A type whose window stands over a program has a second class, which adds the program to the first.
    $programClass = $type.'with a program'
    if ($programClass) { $lines.Add("- Over a program in a console: ``$programClass``, which derives from it.") }
}

$lines.Add('')
$lines.Add('## The apps')
$lines.Add('')
$lines.Add("$($data.apps.Count) apps, each on a window type: the type is the one ``Dispatch.Apps`` gives the app's window (``src/AxKit.Core/Dispatch.cs``, its ``Window``), held to the file by ``ComponentsTests``. The note says what the app's window holds beyond its type and what stays the app's own.")
$lines.Add('')
$lines.Add('| App | Type | Note |')
$lines.Add('|---|---|---|')
foreach ($app in $data.apps) {
    $typeText = $app.type
    $secondType = $app.PSObject.Properties['second type']
    if ($secondType -and $secondType.Value) { $typeText = "$typeText, and $($secondType.Value) for its second window" }
    $lines.Add("| $($app.app) | $typeText | $($app.note) |")
}

$summary = "$($data.components.Count) components, $($data.'window types'.Count) window types, $($data.apps.Count) apps"
if ($Check) {
    Write-Host "docs/axKit/components.json holds: $summary; $reachable members an app can reach, each with its summary."
    exit 0
}

Write-Output $lines
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0

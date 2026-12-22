<#
.SYNOPSIS
Writes docs\axKit\apps.md, the one list of the bundle's apps with where each one's code, tests, documents and checks
are; or checks that the page is current (-Check).

.DESCRIPTION
The apps are Dispatch.Apps in src\AxKit.Core\Dispatch.cs, the one source (tools\apps.ps1 reads it). A list also
written by hand in other documents, and counts such as "the nine apps", would stay behind as apps are added. The
page gives, for each app in the windows' order: its name and what it is, its command, its group, what it opens, the
program an access layer works through, whether it starts at sign-in and has a Start menu entry in the Store's copy,
and the folders that exist for it: the window's code, the pure code, the tests, the documents and the automated
scripts with their count; and the run.ps1 line that builds and starts it.

A document that needs the apps points to this page; it does not repeat the list. -Check writes nothing and exits with
1 when the page on disk is not what the sources give; then run the script without -Check and commit the page.
test.ps1 and build.yml run the check.

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\apps-page.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\apps.ps1')
$documentPath = Join-Path $root 'docs\axKit\apps.md'
$apps = @(Get-AxKitApps $root)

$groupNames = @{ GettingAround = 'getting around'; Documents = 'documents and media'; Tools = 'tools'; Programs = 'programs'; Ai = 'AI'; Utilities = 'utilities' }
$opens = @{ Nothing = 'nothing'; Folders = 'a folder'; Files = 'a file'; FilesAndFolders = 'a file or a folder' }
$dataClasses = @{ Secret = 'secret'; Personal = 'personal'; UserContent = 'user content'; Settings = 'settings'; NothingPersonal = 'nothing personal' }

function Existing([string]$relative) { if (Test-Path -LiteralPath (Join-Path $root $relative)) { '`' + $relative.Replace('\', '/') + '`' } }

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The apps')
$lines.Add('')
$lines.Add('Written by `tools/apps-page.ps1` from `Dispatch.Apps` (`src/AxKit.Core/Dispatch.cs`); never edit it by hand.')
$lines.Add("axKit has $($apps.Count) apps, in the order every list of the windows shows them. A document that needs the apps")
$lines.Add('points here. The shared pieces every app stands on are `src/AxKit.Core` (pure code) and `src/AxKit.Forms` (the')
$lines.Add('window base and the shared controls), with their notes in each folder''s `CLAUDE.md`; the executable is `src/AxKit`.')
$lines.Add('A new app is made with `tools/new-app.ps1` (`docs/axKit/adding-an-app.md`).')
$lines.Add('The keys here are the defaults; a user''s own `app-keys.json` may give an app another key or none (SPEC AX-8.18 rule 6).')
$lines.Add('Each app''s Data line is its row of the table of each app''s kind of data (`Dispatch.App.Data`): the class of what its')
$lines.Add('window holds (secret, personal, user content, settings or nothing personal), then what that is. An app is sensitive')
$lines.Add('exactly when its class is secret (`PrivateWindowsTests`).')

# The app keys (SPEC AX-8.18 rule 6, AxKit.Core/AppLaunchKeys, whose rule this is and whose test, AppLaunchKeysTests,
# holds this page to it): each group of a kind takes one block of four function keys, Ctrl for an app, Ctrl+Shift for
# an access layer; within the block the apps in their order, past a key kept free (AppLaunchKeys.KeptFree, the same
# chords here).
$keptFree = @('ctrl+shift+f2')
$keyOf = @{}
foreach ($layerKind in @($false, $true)) {
    $block = -1; $place = 0; $last = ''
    foreach ($app in @($apps | Where-Object { [bool]$_.AccessLayerFor -eq $layerKind })) {
        if ($app.Group -ne $last) { $block++; $place = 0; $last = $app.Group }
        $place++
        $number = $block * 4 + $place
        while ($place -le 4 -and $keptFree -contains ($(if ($layerKind) { 'ctrl+shift+f' } else { 'ctrl+f' }) + $number)) { $place++; $number = $block * 4 + $place }
        if ($place -le 4 -and $number -le 12) { $keyOf[$app.Name] = $(if ($layerKind) { 'Ctrl+Shift+F' } else { 'Ctrl+F' }) + $number }
    }
}

$lastGroup = ''
foreach ($app in $apps) {
    if ($app.Group -ne $lastGroup) {
        $lastGroup = $app.Group
        $lines.Add('')
        $lines.Add('## ' + $(if ($app.AccessLayerFor) { 'Access layers: ' } else { 'Apps: ' }) + $groupNames[$app.Group])
    }

    $lines.Add('')
    $lines.Add("### $($app.Name)")
    $lines.Add('')
    $what = if ($app.Description.StartsWith($app.Name + ', ')) { $app.Description.Substring($app.Name.Length + 2) } else { $app.Description }
    $lines.Add("- What: $what.")
    if ($app.AccessLayerFor) { $lines.Add("- Access layer for: $($app.AccessLayerFor), which must be installed; the app reaches the network only through it.") }
    # The app's row of the table of each app's kind of data (Dispatch.App.Data): the class, then what its window holds.
    if ($app.DataClass) { $lines.Add("- Data: $($dataClasses[$app.DataClass]): $($app.DataWhat).") }
    # The one field that makes an app sensitive (Dispatch.App.Holds, docs/axKit/mcp.md MC-4.6).
    if ($app.Holds) { $lines.Add("- Sensitive: $($app.Holds) Its door of axKit Tools is opened only in its window, by the user, with Session, Open this window to axKit Tools, until that window closes or hides; never by a file, by the actions for all apps or by a tool.") }
    else { $lines.Add('- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.') }
    $facts = @("command ``axkit $($app.Verb)``", "opens $($opens[$app.Opens])")
    if ($keyOf.ContainsKey($app.Name)) { $facts = @("key $($keyOf[$app.Name]) in every axKit window") + $facts }
    if ($app.AtSignIn) { $facts += 'runs in the background from sign-in' }
    if ($app.InBackground) { $facts += 'one of its windows runs in the background from sign-in' }
    if ($app.StoreEntry) { $facts += 'has a Start menu entry in the Store''s copy' }
    $lines.Add('- ' + ($facts -join '; ') + '.')
    $code = @((Existing "src\$($app.Project)"), (Existing "src\$($app.Project).Core")) | Where-Object { $_ }
    $lines.Add('- Code: ' + ($code -join ' (the window), ') + $(if ($code.Count -gt 1) { ' (pure code)' } else { ' (the window; its pure code is in `src/AxKit.Core`)' }) + '; notes in each folder''s `CLAUDE.md`.')
    $tests = Existing "tests\$($app.Project).Tests"
    $lines.Add('- Tests: ' + $(if ($tests) { $tests } else { '`tests/AxKit.Tests`' }) + '.')
    $docs = Join-Path $root "docs\$($app.Name)"
    if (Test-Path -LiteralPath $docs) {
        # Sorted by the characters' own order, case aside, and never by a culture's rules: Windows PowerShell and
        # PowerShell 7 order a hyphen and a full stop differently, and a page written on a developer's computer would
        # then be stale in the build on GitHub.
        $sorted = [string[]]@(Get-ChildItem -LiteralPath $docs -Filter *.md | ForEach-Object { $_.Name })
        [Array]::Sort($sorted, [StringComparer]::OrdinalIgnoreCase)
        $names = @($sorted | ForEach-Object { '`' + $_ + '`' })
        $lines.Add("- Documents: ``docs/$($app.Name)/`` ($($names -join ', ')).")
    }

    $scripts = Join-Path $root "tests\scripts\$($app.Name)"
    if (Test-Path -LiteralPath $scripts) {
        $count = @(Get-ChildItem -LiteralPath $scripts -Filter *.txt).Count
        $lines.Add("- Automated checks: ``tests/scripts/$($app.Name)/``, $count script$(if ($count -ne 1) { 's' }) (their workflows are in ``docs/axKit/workflows/$($app.Name).md``).")
    }

    $lines.Add("- Run from the sources: ``run.ps1 -App $($app.Verb)``.")
}

$text = ($lines -join "`r`n") + "`r`n"
if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/apps.md is not what the sources give: run tools\apps-page.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/apps.md is current: $($apps.Count) apps."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/apps.md: $($apps.Count) apps."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0

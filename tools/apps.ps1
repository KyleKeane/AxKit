<#
.SYNOPSIS
  The apps of the bundle, read off Dispatch.Apps in src\AxKit.Core\Dispatch.cs, or, once that file is gone, off the
  contract table of the apps, src\AxKit.Core\Contracts\AppTable.cs, for the scripts that run before a build or without
  one: run.ps1, tools\make-icon.ps1 and tools\new-app.ps1 (docs/axKit/app-kit.md AK-4.1).

.DESCRIPTION
  Dot-source it, then call Get-AxKitApps with the repository's root. Each app is an object with Name (as shown,
  "axJSON"), Verb ("json"), Constant (its constant's name, "AxJSON"), Project ("AxJSON"), Group, Opens (Nothing, Folders, Files, FilesAndFolders), Description,
  AccessLayerFor (the program an access layer works through, empty for a standalone app), Holds (what a sensitive app's
  window holds, empty for a standard app), DataClass and DataWhat (its row of the table of each app's kind of data,
  Dispatch.App.Data: Secret, Personal, UserContent, Settings or NothingPersonal, and what the window holds), AtSignIn, StoreEntry and
  Icon (Letters, Rgb), in the order of Dispatch.Apps. tools\apps-page.ps1 writes docs\axKit\apps.md from it. It reads the lines as Dispatch.cs writes them: each entry starts
  with new("name", Constant, "Project", AppGroup.X, Opens.Y on a line of its own, and its Icon = new("Ab", r, g, b)
  follows before the next entry. The installer runs without the source and reads the same list from the program,
  AxKit.exe apps.

  While Dispatch.cs is there it alone is read. Without it each row of AppTable gives Name, Verb (the app's word, "file"
  for axFile), Constant and Project ("AxFile"); the table says nothing of the other members, which are then empty and
  the Icon $null. A planned app (AppTable.Planned) is no app of the program and is never given. The table is read where it stands and copied into no file, so that no copy can go stale; a row that
  does not read in this form stops the script (AppsScriptTests holds the list to AppTable.Rows). Where neither file is
  there, Get-AxKitApps stops, and Get-AxKitAppsFile, which gives the file the apps are read from, gives ''.

.EXAMPLE
  . .\tools\apps.ps1; Get-AxKitApps . | Format-Table Name, Verb, Project

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\apps.ps1; Get-AxKitApps . | Format-Table Name, Verb, Project
#>

# The file the apps are read from, from the repository's root, or '' where neither is there.
function Get-AxKitAppsFile([string]$Root) {
    foreach ($name in 'src\AxKit.Core\Dispatch.cs', 'src\AxKit.Core\Contracts\AppTable.cs') {
        if (Test-Path -LiteralPath (Join-Path $Root $name) -PathType Leaf) { return $name }
    }
    return ''
}

# The apps of AppTable.Rows, each with what the table says of it.
function Read-AppTable([string]$File) {
    $text = [System.IO.File]::ReadAllText($File)
    $start = $text.IndexOf('public static readonly IReadOnlyList<AppRow> Rows =')
    if ($start -lt 0) { throw "AppTable.Rows was not found in $File." }
    $end = $text.IndexOf('];', $start)
    if ($end -lt 0) { throw "The end of AppTable.Rows was not found in $File." }
    $block = $text.Substring($start, $end - $start)
    $entries = [regex]::Matches($block, '(?m)^\s*new\(AppId\.\w+, "ax(?<rest>[A-Z]\w*)", ')
    # Every row, however it is written, so that one of another form is never left out unseen.
    $rows = [regex]::Matches($block, '\bnew(?:\s+AppRow)?\s*\(').Count
    if ($entries.Count -eq 0 -or $entries.Count -ne $rows) { throw "$($entries.Count) of the $rows rows of AppTable.Rows read in $File." }
    foreach ($entry in $entries) {
        $rest = $entry.Groups['rest'].Value
        [pscustomobject]@{
            Name = "ax$rest"; Verb = $rest.ToLowerInvariant(); Constant = "Ax$rest"; Project = "Ax$rest"
            Group = ''; Opens = ''; Description = ''; AccessLayerFor = ''; Holds = ''; DataClass = ''; DataWhat = ''
            AtSignIn = $false; InBackground = $false; StoreEntry = $false; Icon = $null
        }
    }
}

function Get-AxKitApps([string]$Root) {
    $name = Get-AxKitAppsFile $Root
    if (-not $name) { throw 'No list of the apps: neither src\AxKit.Core\Dispatch.cs nor src\AxKit.Core\Contracts\AppTable.cs is there.' }
    $file = (Resolve-Path -LiteralPath (Join-Path $Root $name)).ProviderPath
    if ($name -like '*AppTable.cs') { return @(Read-AppTable $file) }
    $text = [System.IO.File]::ReadAllText($file)

    # The verbs are constants: public const string AxJSON = "json";
    $verbs = @{}
    foreach ($match in [regex]::Matches($text, 'public const string (\w+) = "([^"]*)";')) {
        $verbs[$match.Groups[1].Value] = $match.Groups[2].Value
    }

    $start = $text.IndexOf('public static readonly IReadOnlyList<App> Apps =')
    if ($start -lt 0) { throw "Dispatch.Apps was not found in $file." }
    $end = $text.IndexOf('];', $start)
    $block = $text.Substring($start, $end - $start)
    $entries = [regex]::Matches($block, '(?m)^\s*new\("(?<name>[^"]+)", (?<verb>\w+), "(?<project>\w+)", AppGroup\.(?<group>\w+), Opens\.(?<opens>\w+)')
    if ($entries.Count -eq 0) { throw "No app was found in Dispatch.Apps in $file." }

    for ($i = 0; $i -lt $entries.Count; $i++) {
        $entry = $entries[$i]
        $next = if ($i + 1 -lt $entries.Count) { $entries[$i + 1].Index } else { $block.Length }
        $body = $block.Substring($entry.Index, $next - $entry.Index)
        $icon = [regex]::Match($body, 'Icon = new\("(?<letters>[^"]+)", (?<r>\d+), (?<g>\d+), (?<b>\d+)\)')
        $description = [regex]::Match($body, 'Description = "(?<text>[^"]*)"')
        $layer = [regex]::Match($body, 'AccessLayerFor = "(?<text>[^"]*)"')
        $holds = [regex]::Match($body, 'Holds = "(?<text>[^"]*)"')
        $data = [regex]::Match($body, 'Data = new\(DataClass\.(?<class>\w+), "(?<what>[^"]*)"\)')
        $constant = $entry.Groups['verb'].Value
        if (-not $verbs.ContainsKey($constant)) { throw "The verb constant $constant of $($entry.Groups['name'].Value) was not found in $file." }
        [pscustomobject]@{
            Name = $entry.Groups['name'].Value
            Verb = $verbs[$constant]
            Constant = $constant
            Project = $entry.Groups['project'].Value
            Group = $entry.Groups['group'].Value
            Opens = $entry.Groups['opens'].Value
            Description = if ($description.Success) { $description.Groups['text'].Value } else { '' }
            AccessLayerFor = if ($layer.Success) { $layer.Groups['text'].Value } else { '' }
            Holds = if ($holds.Success) { $holds.Groups['text'].Value } else { '' }
            DataClass = if ($data.Success) { $data.Groups['class'].Value } else { '' }
            DataWhat = if ($data.Success) { $data.Groups['what'].Value } else { '' }
            AtSignIn = $body -match 'AtSignIn = true'
            InBackground = $body -match 'InBackground = true'
            StoreEntry = $body -match 'StoreEntry = true'
            Icon = if ($icon.Success) {
                [pscustomobject]@{ Letters = $icon.Groups['letters'].Value; Rgb = @([int]$icon.Groups['r'].Value, [int]$icon.Groups['g'].Value, [int]$icon.Groups['b'].Value) }
            } else { $null }
        }
    }
}

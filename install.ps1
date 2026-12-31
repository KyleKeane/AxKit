<#
.SYNOPSIS
  Installs axKit for the current user, or removes it with -Uninstall. No administrator rights are needed.

.DESCRIPTION
  Run it from the folder that holds AxKit.exe: the extracted zip, or publish\win-x64 after publish.ps1.
  axKit is one program with several apps inside (docs/axKit/SPEC.md AX-2). It copies axKit to
  %LOCALAPPDATA%\Programs\AxKit and creates the ways to start each app, all from the list of apps that AxKit.exe apps
  prints (Dispatch.Apps; $apps below):
    - a Start menu entry per app, "axKit axChatCloud", "axKit axDown" and so on (type axKit in the Start menu to list them),
    - one submenu in File Explorer's right-click menu, "Open with axKit", on folders (and on a folder's background) and
      on files, listing the apps that open what was right-clicked: axChatCloud, axTerminal and axFile on folders,
      axDown, axFile and axRead on every file, axJSON on .json files, axMedia on sound and video files; and axDown
      under Windows' own "Open with" for .md, .markdown and .txt, axJSON for .json, axMedia for the sound and video
      kinds, axRead for .txt, .md, .markdown, .log and .json, so that the user can make an app the default program
      for a kind in Settings, Default apps,
    - axOpen, the program launcher, axClipboard, the clipboard history, axHelp and the launcher of axTemplate, your
      templates behind Ctrl+Shift+Right bracket, running in the background from sign-in (a value
      under the user's Run key that each writes itself): the copies that run from the installed folder are stopped
      before an install or a removal, and started again, hidden, after an install; a copy that runs from another
      folder (a build from the source) is left alone and named,
    - a console command for every app of that list, by the app's name (axChatCloud, axDown, axFile and so on; the list
      is the program's, never written here by hand), and axKit, each in the app's own case since 5.6.0, so that a
      screen reader says the name as it is (axKit alone takes a folder or a file and picks the app: a folder
      opens axChatCloud, a file axDown, a .json file axJSON, a sound or video file axMedia): one-line shims in
      %USERPROFILE%\.local\bin, put on the user's PATH when it is not there yet (Claude Code's installer uses the same
      folder; a removal leaves the PATH, since the folder may hold other programs' commands).
  It also lists axKit in Settings, Apps (Add or remove programs), whose Uninstall runs install.cmd -Uninstall.
  -Uninstall removes all of that and says in one sentence what it left and where: the settings in %APPDATA%\AxKit, the
  logs and what axKit keeps for itself in %LOCALAPPDATA%\AxKit, and what the user made in Documents\axKit (AX-5.11).
  -Uninstall -RemoveSettings removes those two AppData folders as well, by a fixed list of the two paths built from
  Windows' own roots (Get-DataFolders), and refuses any other path; Documents\axKit is never removed (AX-2.1a).
  An installation of Axit, the bundle's name up to 4.0.0, or of axClaude 1.x, from before the bundle, is removed
  completely first (AX-2.6). What Axit kept in %APPDATA%\Axit and %LOCALAPPDATA%\Axit moves into the AxKit folders the
  first time an app starts (AX-5.4); axClaude 1.x's settings file stays in %APPDATA%\AxClaude, and nothing reads it.
  What axKit itself installed under the names apps had before is removed too, from one list ($renamed), and a background
  copy started under one of them is stopped with today's ($oldBackground).

.EXAMPLE
  .\install.ps1                 # install or update
  .\install.ps1 -Uninstall      # remove
  .\install.ps1 -Uninstall -RemoveSettings  # remove, and the settings and logs folders under AppData with it
  .\install.ps1 -NoContextMenu  # install without the File Explorer entries
  .\install.ps1 -NoStartMenu    # install without the Start menu entries

  install.cmd, next to this script, runs it with the execution policy bypassed: double-click it, or install.cmd -Uninstall.
  Downloaded on its own from the releases page, install.cmd fetches the latest release and runs this script from it.

  The apps' own Update (the axKit menu) runs the downloaded version's copy of this script as
    install.ps1 -InPlace -LogFile <file>
  while the app keeps running (AX-2.8): the new files are written over the old ones, what earlier versions left goes
  (their File Explorer entries, Axit's and axClaude 1.x's folders and entries, files this version does not ship), and the
  running AxKit.exe is renamed AxKit.old.exe first, since a running program file can be renamed but not overwritten;
  the app then starts the new version itself, and the next start removes the old file. Copies before 2.3.0 call
    install.ps1 -WaitForProcess <pid> [-Start <folder> [-ContinueConversation]] [-StartFile <file>] -LogFile <file>
  after they have closed; those parameters stay (AX-2.7), which is also how axClaude 1.7.0 becomes axKit.

.ROLE
  Group: release
  For: coordinator
  Example: .\install.ps1 -NoContextMenu
#>
[CmdletBinding()]
param(
    [switch]$Uninstall,
    [switch]$RemoveSettings,
    [switch]$NoContextMenu,
    [switch]$NoStartMenu,
    [switch]$InPlace,
    [int]$WaitForProcess,
    [string]$Start,
    [switch]$ContinueConversation,
    [string]$StartFile,
    [string]$LogFile
)

$ErrorActionPreference = 'Stop'

function Say([string]$text) {
    Write-Host $text
    if ($LogFile) {
        try { Add-Content -Path $LogFile -Value "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $(Get-LoggedText $text)" -Encoding utf8 } catch { }
    }
}

# A path as the log may name it (docs/axKit/SPEC.md AX-5.1a, as AxKit.Core/LogNames writes the apps' logs): the last
# part's kind and the length of its name, never the folders, which name the account.
function Get-PathWords([string]$path) {
    $name = ($path.Trim().TrimEnd('\', '/') -split '[\\/]')[-1]
    if (-not $name -or $name -match ':$') { return "a drive's top folder" }
    if ($name -match '(\.[^.]+)$') { return "a $($Matches[1].ToLowerInvariant()) file, its name $($name.Length) characters" }
    return "a file, its name $($name.Length) characters"
}

# What update.log holds of a line (AX-5.1a): axKit's program folder by that name, every other full path by
# Get-PathWords; the profile folder and the Program Files folders are taken whole first, so that a folder name with a
# space leaves no word behind (a path in quotes goes to its closing quote of the same kind). The console keeps the line
# as it is.
function Get-LoggedText([string]$text) {
    $logged = [regex]::Replace($text, [regex]::Escape((Join-Path $env:LOCALAPPDATA 'Programs\AxKit')), "axKit's program folder", 'IgnoreCase')
    # The longest first, where one holds another; each becomes a word without spaces, given back before the words.
    $folders = @(${env:ProgramFiles(x86)}, $env:ProgramFiles, $env:USERPROFILE) | Where-Object { $_ -and $_.Length -gt 3 }
    $tokens = @{}
    $n = 0
    foreach ($folder in $folders) {
        $n++
        $token = "<f$n>"
        $logged = [regex]::Replace($logged, [regex]::Escape($folder.TrimEnd('\')), [IO.Path]::GetPathRoot($folder) + $token, 'IgnoreCase')
        $tokens[$token] = ($folder.TrimEnd('\') -split '\\')[-1]
    }

    $restore = {
        param([string]$found)
        foreach ($key in $tokens.Keys) { $found = $found.Replace($key, $tokens[$key]) }
        $found
    }
    $pathStart = '(?:\\\\\?\\UNC\\[^\\/\s''"<>|*?:]{1,255}\\|(?:\\\\\?\\)?(?<![A-Za-z0-9])[A-Za-z]:[\\/]|\\\\[^\\/\s''"<>|*?:]{1,255}\\)'
    # A quote followed by a letter or a digit is the path's own (a folder named John's).
    $quoted = '(?<q>[''"])(?<p>' + $pathStart + '(?:(?!\k<q>(?![A-Za-z0-9]))[^\r\n]){0,1000})\k<q>(?![A-Za-z0-9])'
    $plain = $pathStart + '(?:<f\d>|[^\s''"<>|*?:]){0,1000}'
    $logged = [regex]::Replace($logged, $quoted, [Text.RegularExpressions.MatchEvaluator] {
        param($match)
        $match.Groups['q'].Value + (Get-PathWords (& $restore $match.Groups['p'].Value)) + $match.Groups['q'].Value
    })
    [regex]::Replace($logged, $plain, [Text.RegularExpressions.MatchEvaluator] {
        param($match)
        # A sentence's stop or comma right after a path is the sentence's.
        $found = $match.Value.TrimEnd('.', ',', ';', ')')
        (Get-PathWords (& $restore $found)) + $match.Value.Substring($found.Length)
    })
}

# Any error that nothing below handles is said and logged: the updater runs this script without a window, so the
# log is the only place it would show.
trap {
    # Where it failed, so that the log and the app's notice say which step it was, not the message alone.
    $where = if ($_.InvocationInfo -and $_.InvocationInfo.ScriptLineNumber) { " (install.ps1 line $($_.InvocationInfo.ScriptLineNumber): $($_.InvocationInfo.Line.Trim()))" } else { '' }
    # An uninstall says what it failed at in its own words.
    $what = if ($Uninstall) { 'removed' } else { 'installed' }
    Say "axKit was not ${what}: $($_.Exception.Message)$where"
    exit 1
}

# The removal of the settings goes with the removal of axKit alone: never with an install, an update or on its own.
if ($RemoveSettings -and -not $Uninstall) {
    Say "-RemoveSettings goes with -Uninstall (install.cmd -Uninstall -RemoveSettings); nothing was changed."
    exit 1
}

if ($WaitForProcess) {
    Say "Waiting for the app (process $WaitForProcess) to close..."
    try { Wait-Process -Id $WaitForProcess -Timeout 120 -ErrorAction Stop } catch { }
    if (Get-Process -Id $WaitForProcess -ErrorAction SilentlyContinue) {
        Say "The app is still running after two minutes. The update was not installed; start it from the axKit menu again."
        exit 1
    }
}

$source = Split-Path -Parent $MyInvocation.MyCommand.Path
$target = Join-Path $env:LOCALAPPDATA 'Programs\AxKit'
$exe = Join-Path $target 'AxKit.exe'
$bin = Join-Path $env:USERPROFILE '.local\bin'
$programs = [Environment]::GetFolderPath('Programs')
$classes = 'HKCU:\Software\Classes'
# The entry in Settings, Apps (Add or remove programs) for this user; its Uninstall runs install.cmd -Uninstall.
$appsKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\AxKit'

# The apps (AX-2), from the program itself: AxKit.exe apps prints Dispatch.Apps (src/AxKit.Core/Dispatch.cs) as JSON,
# so a new app of the bundle needs nothing here (docs/axKit/app-kit.md AK-4.1). The installation keeps that listing as
# apps.json, which an uninstall reads when the program next to it cannot be run. Per app: Name, which gives the Start
# menu entry "axKit <Name>", the console command <name> and the ProgID AxKit.<Name>. Verb: what AxKit.exe takes. Icon:
# the file the Start menu entry and the File Explorer entries show, <Project>.ico. Opens: what the app opens from
# File Explorer's "Open with axKit" submenu (AX-2.3): 'folders' (a folder, and a folder's background), 'files', or
# both. Types: the file types a files entry is shown on; every file when absent. OpenWith: the file types the app is
# registered as a program for, under Windows' own "Open with" and in Settings, Default apps (B-9), with the TypeName
# that Windows shows for them.
$listingFile = 'apps.json'

# The first line of every installation's log, before any step that can fail: what is installed on what, for a report
# when something goes wrong.
if (-not $Uninstall) {
    $newExe = Join-Path $source 'AxKit.exe'
    $newVersion = if (Test-Path -LiteralPath $newExe) { (Get-Item -LiteralPath $newExe).VersionInfo.FileVersion } else { 'with no AxKit.exe beside install.ps1' }
    Say "Installing axKit $newVersion$(if ($InPlace) { ' in place, the app running' }) on Windows $([Environment]::OSVersion.Version), PowerShell $($PSVersionTable.PSVersion)"
    # What the installation changes and what axKit sends, said before anything is changed (the code signing service's
    # rule that system changes come with a warning and a privacy statement is shown at installation).
    Say "It installs for your Windows account only, without administrator rights: the program in $target, Start menu entries, console commands in $bin (added to your PATH), File Explorer's Open with axKit and Open with entries, axOpen and axClipboard at sign-in, and an entry in Settings, Apps that uninstalls all of it."
    Say "Privacy: axKit collects nothing and has no telemetry. On its own it only asks GitHub for the latest release when a window starts; Options, General, Check for updates at start turns that off. PRIVACY.md beside the program says everything axKit contacts and when."
    Say "axKit is a set of personal tools, shared as they are under the GNU AGPL 3: not a product or a service, with no support and no warranty. Keep backups of what matters. NOTICE.md beside the program has the licence and the reminders."
}

function Get-AppListing {
    $program = Join-Path $source 'AxKit.exe'
    $json = $null
    $reason = $null
    if (Test-Path -LiteralPath $program) {
        # Through a process with its output redirected: the program has no console of its own, so & would neither
        # wait for it nor catch what it writes. What went wrong is kept for the message: otherwise a failed update
        # would say only that the list could not be read.
        try {
            $start = New-Object System.Diagnostics.ProcessStartInfo $program
            $start.Arguments = 'apps'
            $start.UseShellExecute = $false
            $start.RedirectStandardOutput = $true
            $start.RedirectStandardError = $true
            $start.CreateNoWindow = $true
            $start.WorkingDirectory = $source
            $process = [System.Diagnostics.Process]::Start($start)
            $errors = $process.StandardError.ReadToEndAsync()
            $json = $process.StandardOutput.ReadToEnd()
            if (-not $process.WaitForExit(30000)) {
                $reason = 'it did not end within 30 seconds'
                $json = $null
            } elseif ($process.ExitCode -ne 0) {
                $reason = "it ended with exit code $($process.ExitCode)"
                if ($errors.Result.Trim()) { $reason += ": $($errors.Result.Trim())" }
                $json = $null
            } elseif (-not $json -or -not $json.Trim().StartsWith('[')) {
                $reason = "it ended without the list (it wrote $(if ($json) { $json.Length } else { 0 }) characters)"
                $json = $null
            }
        } catch {
            # Windows refused to start the new program (3.7.4 on one machine: "An Application Control policy has blocked
            # this file", Smart App Control): installing it would leave a program that cannot start, so nothing is
            # changed and the running version stays. An uninstall goes on with apps.json, which it only reads.
            if (-not $Uninstall) {
                throw "Windows will not run the new AxKit.exe ($($_.Exception.Message)), so nothing was changed and this version stays. On Windows 11 this is most often Smart App Control, which blocks a program that is not code-signed"
            }
            $reason = "it could not be run: $($_.Exception.Message)"
            $json = $null
        }
    } else {
        $reason = 'it is not there'
    }
    $saved = Join-Path $source $listingFile
    if (-not $json -and (Test-Path -LiteralPath $saved)) {
        Say "AxKit.exe apps did not answer ($reason); the list of apps is read from $listingFile instead."
        $json = Get-Content -LiteralPath $saved -Raw
    }
    if (-not $json) { throw "the list of apps could not be read from $program (AxKit.exe apps): $reason, and there is no $listingFile beside it" }
    return $json
}
$listingJson = Get-AppListing
$apps = @()
foreach ($entry in ($listingJson | ConvertFrom-Json)) {
    $iconFile = "$($entry.project).ico"
    # Title is the name as the user meets it, "axChatCloud, access layer for Claude Code" (AX-11.2); AccessLayer puts the app
    # after the standalone apps in File Explorer's submenu (AX-11.3).
    $app = @{ Name = $entry.name; Project = $entry.project; Title = $(if ($entry.title) { $entry.title } else { $entry.name }); AccessLayer = [bool]$entry.accessLayer
        Verb = $entry.verb; Description = $entry.description; Opens = @($entry.explorer)
        Icon = if (Test-Path -LiteralPath (Join-Path $source $iconFile)) { Join-Path $target $iconFile } else { $exe } }
    if (@($entry.types).Count -gt 0) { $app.Types = @($entry.types) }
    if (@($entry.openWith).Count -gt 0) { $app.OpenWith = @($entry.openWith); $app.TypeName = $entry.typeName }
    $apps += $app
}
# The places that follow from the name.
foreach ($app in $apps) {
    $app.Start = Join-Path $programs "axKit $($app.Title).lnk"
    # In the app's own case (axDown.cmd): what the user hears in a folder listing; Windows finds it typed any way.
    $app.Shim = Join-Path $bin ($app.Name + '.cmd')
    $app.ProgId = "AxKit.$($app.Name)"
    # Windows' Open with lists one program per program file, so an app with file types has a hard link of AxKit.exe
    # under its own name for its ProgID; started so, the program hands its arguments to AxKit.exe (src/AxKit/Program.cs).
    $app.Link = Join-Path $target "$($app.Name).exe"
}
$linkNames = @($apps | Where-Object { $_.OpenWith } | ForEach-Object { Split-Path -Leaf $_.Link })

# File Explorer's "Open with axKit" submenu (AX-2.3): on folders, on a folder's background and on files, each listing
# the apps whose Opens says so, in the order of their names. The registry shows an app only where it belongs, so
# no app has to check the path it is given.
$menus = @(
    @{ Key = "$classes\Directory\shell\AxKit"; Opens = 'folders'; Argument = '%1' },
    @{ Key = "$classes\Directory\Background\shell\AxKit"; Opens = 'folders'; Argument = '%V' },
    @{ Key = "$classes\*\shell\AxKit"; Opens = 'files'; Argument = '%1' }
)

# What the bundle's earlier names put on the machine (AX-2.6), all of it removed by an install or an uninstall: Axit,
# the bundle's name up to 4.0.0 (B-16), with the Start menu entries by title (4.0.0) and by name (before; Windows
# minds no capitals, so "Axit AxClaude" of 2.x is among them); and axClaude 1.x, the first app alone, with one entry
# per app in File Explorer's menus (up to 2.13.0). Every name here is written out as it was, never made from today's
# apps, whose names have changed since.
$earlier = @(
    @{ Name = 'Axit'; Target = Join-Path $env:LOCALAPPDATA 'Programs\Axit'; Exe = 'Axit.exe'
        AppsKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Axit'
        StartMenu = @('axClaude', 'axClaude, access layer for Claude Code', 'axTerminal', 'axTerminal, access layer for your shell',
            'axGIT', 'axGIT, access layer for Git', 'axPass', 'axPass, access layer for KeePassXC', 'axFile', 'axDown', 'axJSON',
            'axPreview', 'axMedia', 'axTask', 'axStart', 'axClip', 'axCalc', 'axProcess' | ForEach-Object { Join-Path $programs "Axit $_.lnk" })
        MenuKeys = @("$classes\Directory\shell\Axit", "$classes\Directory\Background\shell\Axit", "$classes\*\shell\Axit")
        ProgIds = @('Axit.axDown', 'Axit.axJSON', 'Axit.axPreview', 'Axit.axMedia', 'Axit.axPass')
        Shims = @(Join-Path $bin 'axit.cmd'); RunValues = @('Axit axStart', 'Axit axClip') },
    @{ Name = 'axClaude'; Target = Join-Path $env:LOCALAPPDATA 'Programs\AxClaude'; Exe = 'AxClaude.exe'
        AppsKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\AxClaude'
        StartMenu = @(Join-Path $programs 'AxClaude.lnk')
        MenuKeys = @("$classes\Directory\shell\AxClaude", "$classes\Directory\Background\shell\AxClaude",
            "$classes\Directory\shell\AxGit", "$classes\Directory\Background\shell\AxGit",
            "$classes\Directory\shell\AxTerminal", "$classes\Directory\Background\shell\AxTerminal", "$classes\*\shell\AxDown")
        ProgIds = @(); Shims = @(); RunValues = @() }
)
# What axKit itself put on the machine under the five names apps had before 2026-12-30 (axOpen, axList, axWorkflow,
# axClipboard and axRead since), under axClaude (axChatCloud since 6.0.0) and under axDescribe
# (merged into axHelp in 5.7.0): removed as the earlier names' places are, never started and never read.
$renamed = @{
    StartMenu = @('axStart', 'axTask', 'axAutomate', 'axClip', 'axPreview', 'axClaude', 'axClaude, access layer for Claude Code',
        'axDescribe', 'axDescribe, access layer for Claude Code' | ForEach-Object { Join-Path $programs "axKit $_.lnk" })
    Shims = @('axStart', 'axTask', 'axAutomate', 'axClip', 'axPreview', 'axClaude', 'axDescribe' | ForEach-Object { Join-Path $bin "$_.cmd" })
    ProgIds = @('AxKit.axPreview')
    RunValues = @('AxKit axStart', 'AxKit axClip', 'AxKit axDescribe')
}
# The Open with values of the earlier ProgIDs, inside the file types' own keys (Remove-OldOpenWith): each ProgID and the
# types it was registered for. axPreview had five types of its own up to 3.7.1 and every file since.
$oldOpenWith = @(
    @{ ProgId = 'Axit.axDown'; Types = @('.md', '.markdown', '.txt') },
    @{ ProgId = 'Axit.axJSON'; Types = @('.json') },
    @{ ProgId = 'Axit.axPreview'; Types = @('*', '.txt', '.md', '.markdown', '.log', '.json') },
    @{ ProgId = 'Axit.axMedia'; Types = @('.mp3', '.wav', '.wma', '.m4a', '.m4b', '.aac', '.flac', '.ogg', '.opus', '.aiff', '.mp4', '.m4v', '.mov', '.avi', '.wmv', '.mkv', '.webm') },
    @{ ProgId = 'Axit.axPass'; Types = @('.kdbx') },
    @{ ProgId = 'AxKit.axPreview'; Types = @('*') }
)
# Everything but the folder that an earlier name left: its Apps entry, Start menu entries, File Explorer keys, ProgIDs
# and console commands, as paths and registry paths; and the sign-in values, by their names under the Run key.
$earlierPlaces = @($earlier | ForEach-Object { $_.AppsKey; $_.StartMenu; $_.MenuKeys; $_.Shims; @($_.ProgIds | ForEach-Object { "$classes\$_" }) })
$earlierPlaces += @($renamed.StartMenu) + @($renamed.Shims) + @($renamed.ProgIds | ForEach-Object { "$classes\$_" })
$earlierRunValues = @($earlier | ForEach-Object { $_.RunValues }) + @($renamed.RunValues)
# The apps that left the bundle, and what an earlier version put on the machine for each: its Start menu entry, by its
# title and by its name, and its console command. They go with the earlier names' places, at an update, an install
# over an installation and a removal, so that no entry stays that starts nothing. File Explorer's entries are made
# again from nothing at every install, and the app's icon goes with the files this version does not ship. axGIT left
# with 6.1 (docs/axKit/plan.md, "Still to come"); the row goes when the app is back.
$leftApps = @(@{ Name = 'axGIT'; Title = 'axGIT, access layer for Git' })
$earlierPlaces += @($leftApps | ForEach-Object { Join-Path $programs "axKit $($_.Title).lnk"; Join-Path $programs "axKit $($_.Name).lnk"; Join-Path $bin ($_.Name + '.cmd') })

# A ProgID's values taken out of the file types' Open with keys.
function Remove-OpenWithValues([string]$progId, [string[]]$extensions) {
    foreach ($extension in $extensions) {
        $key = "$classes\$extension\OpenWithProgids"
        if ((Test-Path -LiteralPath $key) -and (Get-ItemProperty -LiteralPath $key).PSObject.Properties[$progId]) {
            Remove-ItemProperty -LiteralPath $key -Name $progId
        }
    }
}
function Remove-OldOpenWith {
    foreach ($old in $oldOpenWith) { Remove-OpenWithValues $old.ProgId $old.Types }
}

# Everything an installation puts on the machine, this version's and the earlier names', so that one removal clears
# all of them. The Open with values live inside the file types' own keys and are removed one by one
# (Remove-Installation).
$places = @($target, $appsKey) + @($menus | ForEach-Object { $_.Key }) +
    @($apps | Where-Object { $_.OpenWith } | ForEach-Object { "$classes\$($_.ProgId)" }) +
    @($apps | ForEach-Object { $_.Start }) + @(Join-Path $bin 'axKit.cmd') + @($apps | ForEach-Object { $_.Shim }) +
    @($earlier | ForEach-Object { $_.Target }) + $earlierPlaces

function Get-Version([string]$path) {
    (Get-Item $path).VersionInfo.FileVersion -replace '^(\d+\.\d+\.\d+).*', '$1'
}

# axOpen and axClipboard run in the background from sign-in (docs/axOpen/SPEC.md AS-1.3, AS-1.5; docs/axClipboard/SPEC.md
# CP-1.2): they are the apps that would always be running here, so they are stopped before anything is changed and
# started again, hidden, afterwards. Their processes are told by their verbs; axOpen holds nothing unsaved, and
# axClipboard's history, in memory only, ends with it. One table, the verb, the name, the settings file and what is said.
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$background = @(
    @{ Verb = 'open'; Name = 'axOpen'; Settings = 'axOpen.json'; What = 'the launcher'; Started = 'axOpen, the launcher, runs in the background: Ctrl+Shift+Space, or the hotkey you chose, brings up its search field' },
    @{ Verb = 'clipboard'; Name = 'axClipboard'; Settings = 'axClipboard.json'; What = 'the clipboard history'; Started = 'axClipboard, the clipboard history, runs in the background: Ctrl+Shift+Comma, or the hotkey you chose, brings it up' },
    @{ Verb = 'help'; Name = 'axHelp'; Settings = 'axHelp.json'; What = 'the conversation with Claude'; Started = 'axHelp runs in the background: Ctrl+Shift+Semicolon brings up your conversation with Claude, Ctrl+Shift+Apostrophe (the quote key) puts a picture of the screen into it' },
    # axTemplate's launcher (docs/axTemplate/SPEC.md TP-1.2): the one of its two windows that runs in the background,
    # told by its arguments (Words), since the plain verb is its browser, a window like any other. It is started
    # after every installation and update as the others are (the maintainer's word of 2026-11-23: its hotkey is on
    # for everyone), unless its Start with Windows was turned off.
    @{ Verb = 'template'; Words = 'template\s+--(hidden|launcher)'; Name = 'axTemplate'; Settings = 'axTemplate.json'; What = "the templates' launcher"; Started = "axTemplate's launcher runs in the background: Ctrl+Shift+Right bracket, or the hotkey you chose, brings up your templates" }
)
# The background apps under the names and verbs they had before, which hold today's hotkeys until they end: stopped as
# today's are, by the same bounds, and never started.
$oldBackground = @(
    @{ Verb = 'start'; Name = 'axStart'; What = 'the former launcher' },
    @{ Verb = 'clip'; Name = 'axClip'; What = 'the former clipboard history' },
    @{ Verb = 'describe'; Name = 'axDescribe'; What = 'the former screen description' }
)
function Stop-Background {
    # Only the copies this installation replaces: the ones that run from the installed folder, or from an earlier
    # name's folder (an Axit.exe from sign-in holds its folder and its hotkey). Were every AxKit.exe with a background
    # verb ended, whatever folder it ran from, a copy built from the source, or one unpacked elsewhere, would go with
    # it. Such a copy is left alone and named, since it keeps its hotkey from the one started below.
    $replaced = @($target) + @($earlier | ForEach-Object { $_.Target })
    foreach ($app in $background + $oldBackground) {
        $words = if ($app.Words) { $app.Words } else { $app.Verb }
        $found = @(Get-CimInstance Win32_Process -Filter "Name = 'AxKit.exe' OR Name = 'Axit.exe'" -ErrorAction SilentlyContinue |
            Where-Object { $_.CommandLine -match ('^"?[^"]*\\(AxKit|Axit)[^"\\]*\.exe"?\s+' + $words + '(\s|$)') })
        $running = @($found | Where-Object { $_.ExecutablePath -and ($replaced -contains (Split-Path -Parent $_.ExecutablePath)) })
        foreach ($process in $running) {
            try { Stop-Process -Id $process.ProcessId -Force -ErrorAction Stop; Wait-Process -Id $process.ProcessId -Timeout 10 -ErrorAction SilentlyContinue } catch { }
        }
        if ($running) { Say "Stopped $($app.Name), $($app.What), for the installation" }
        if ($found.Count -gt $running.Count) { Say "A copy of $($app.Name) from another folder is running and was left alone: it keeps its hotkey until it is closed." }
    }
}

function Start-Background {
    foreach ($app in $background) {
        # Not when the user turned Start with Windows off in the app's settings.
        $settingsFile = Join-Path $env:APPDATA "AxKit\$($app.Settings)"
        if (Test-Path -LiteralPath $settingsFile) {
            try { if ((Get-Content -LiteralPath $settingsFile -Raw | ConvertFrom-Json).startWithWindows -eq $false) { continue } } catch { }
        }
        # A background app that does not start is said, not a failed installation: the files are in place by now.
        try {
            Start-Process -FilePath $exe -ArgumentList @($app.Verb, '--hidden') -WorkingDirectory $target -ErrorAction Stop
            Say $app.Started
        } catch {
            Say "$($app.Name) could not be started again: $($_.Exception.Message)"
        }
    }
}

function Test-Running {
    $names = @('AxKit') + @($earlier | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_.Exe) }) + @($linkNames | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_) })
    $exes = @($exe) + @($earlier | ForEach-Object { Join-Path $_.Target $_.Exe })
    [bool](Get-Process -Name $names -ErrorAction SilentlyContinue | Where-Object { $exes -contains $_.Path -or ($_.Path -and (Split-Path -Parent $_.Path) -eq $target) })
}

# An app's Open with link (AX-2.3), made again on every install so that it is the AxKit.exe just written: one still
# running is the old program file and is renamed aside as the program file is, for the next start to remove.
function Set-OpenWithLink($app) {
    if (Test-Path -LiteralPath $app.Link) {
        try { Remove-Item -LiteralPath $app.Link -Force -ErrorAction Stop }
        catch {
            $aside = Join-Path $target ("$($app.Name).old." + (Get-Date -Format 'HHmmss') + '.exe')
            Move-Item -LiteralPath $app.Link -Destination $aside -Force
        }
    }
    try {
        New-Item -ItemType HardLink -Path $app.Link -Target $exe -ErrorAction Stop | Out-Null
        return $app.Link
    } catch {
        # A drive without hard links: the ProgID names AxKit.exe, and Windows' Open with lists only one of these apps.
        return $exe
    }
}

# Removes everything an installation put on the machine, whatever version made it. The settings and the logs stay.
# Windows can hold the executable for a moment after the app exits, so a folder is tried again for a few seconds.
# Registry paths go through -LiteralPath: the file keys have a * in them, which PowerShell would otherwise expand.
function Remove-Installation {
    foreach ($folder in @($target) + @($earlier | ForEach-Object { $_.Target })) {
        for ($attempt = 1; Test-Path -LiteralPath $folder; $attempt++) {
            try { Remove-Item -LiteralPath $folder -Recurse -Force }
            catch {
                if ($attempt -ge 10) { throw }
                Start-Sleep -Seconds 1
            }
        }
    }
    foreach ($item in $places) {
        if (Test-Path -LiteralPath $item) { Remove-Item -LiteralPath $item -Recurse -Force }
    }
    foreach ($value in @($background | ForEach-Object { "AxKit $($_.Name)" }) + $earlierRunValues) {
        if ((Test-Path -LiteralPath $runKey) -and (Get-ItemProperty -LiteralPath $runKey).PSObject.Properties[$value]) {
            Remove-ItemProperty -LiteralPath $runKey -Name $value
        }
    }
    foreach ($app in ($apps | Where-Object { $_.OpenWith })) {
        Remove-OpenWithValues $app.ProgId $app.OpenWith
    }
    Remove-OldOpenWith
}

# The two folders axKit keeps for itself under AppData (SPEC AX-2.1a, AX-5.1): the settings in the roaming one, the
# logs and what axKit keeps of its own in the local one, as AppPaths.SettingsFolder and AppPaths.LocalFolder name them.
# A fixed list of two paths built from Windows' own two roots, never from a setting or an argument. A root that is not
# a full path is refused (an empty answer would make the path relative to whatever folder the script runs in), and so
# is a folder that is Documents\axKit, inside it or around it: that folder holds what the user made (AX-5.11) and is
# never removed. Where Documents\axKit is itself a link (a junction or a symbolic link), the folder it leads to is
# held the same way. Throws the reason; the caller says that nothing was changed.
function Get-DataFolders([string]$roaming, [string]$local, [string]$userFolder) {
    $folders = @()
    foreach ($root in @($roaming, $local)) {
        $full = (-not [string]::IsNullOrWhiteSpace($root)) -and ($root -match '^([A-Za-z]:\\|\\\\[^\\]+\\[^\\]+)') -and
            ($root -notmatch '(^|\\)\.\.?(\\|$)') -and
            (-not [string]::Equals($root.TrimEnd('\'), [IO.Path]::GetPathRoot($root).TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase))
        if (-not $full) { throw "the AppData folder '$root' is not a full path below a drive" }
        $folders += [IO.Path]::Combine($root.TrimEnd('\'), 'AxKit')
    }
    $kept = @($userFolder)
    if (Test-Path -LiteralPath $userFolder) {
        $item = Get-Item -LiteralPath $userFolder -Force
        if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
            # Windows PowerShell 5.1 gives a link's target as written, which for a symbolic link can be relative.
            foreach ($leadsTo in @($item.Target | Where-Object { $_ })) {
                $kept += [IO.Path]::GetFullPath([IO.Path]::Combine((Split-Path -Parent $userFolder), $leadsTo))
            }
        }
    }
    foreach ($folder in $folders) {
        $inner = $folder + '\'
        foreach ($place in $kept) {
            $user = $place.TrimEnd('\') + '\'
            if ($inner.StartsWith($user, [StringComparison]::OrdinalIgnoreCase)) { throw "$folder is or is inside $place, which is never removed" }
            if ($user.StartsWith($inner, [StringComparison]::OrdinalIgnoreCase)) { throw "$folder holds $place, which is never removed" }
        }
    }
    return $folders
}

# Removes one folder of Get-DataFolders' list, and nothing else: a path that is not exactly one of the list is refused,
# and so is a folder that is itself a link (a junction or a symbolic link would lead the removal into another folder).
# The removal is .NET's, after every link inside is removed as a link, never followed. A folder that is not there
# counts as removed. Says why when it does not remove it; $true when the folder is gone.
function Remove-DataFolder([string]$folder, [string[]]$allowed) {
    if (-not ($allowed | Where-Object { [string]::Equals($_, $folder, [StringComparison]::OrdinalIgnoreCase) })) {
        Say "$folder is not one of axKit's two folders under AppData, so it was not removed."
        return $false
    }
    if (-not [IO.Directory]::Exists($folder)) { return $true }
    if (([IO.File]::GetAttributes($folder) -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
        Say "$folder is a link to another folder, so it was not removed."
        return $false
    }
    try {
        # .NET Framework's removal removes a junction met inside without following it, but then counts it as a
        # failure and leaves the folder (it asks for a volume's mount point first; measured 2026-12-25): so every link
        # inside is removed first, as a link alone, and the walk never goes into one.
        $pending = New-Object System.Collections.Stack
        $pending.Push($folder)
        while ($pending.Count -gt 0) {
            foreach ($entry in [IO.Directory]::GetDirectories($pending.Pop())) {
                if (([IO.File]::GetAttributes($entry) -band [IO.FileAttributes]::ReparsePoint) -ne 0) { [IO.Directory]::Delete($entry, $false) }
                else { $pending.Push($entry) }
            }
        }
        [IO.Directory]::Delete($folder, $true)
        return $true
    } catch {
        # The removal goes file by file, so one that fails part way has removed some of the folder already.
        $reason = if ($_.Exception.InnerException) { $_.Exception.InnerException.Message } else { $_.Exception.Message }
        if (-not [IO.Directory]::Exists($folder)) { return $true }
        Say "$folder was not removed whole; part of it stays: $reason"
        return $false
    }
}

# The one sentence an uninstall ends with (AX-2.1a, the maintainer's answer of 2026-12-25): what it left and where,
# and the settings folders it removed when -RemoveSettings asked for them.
function Get-UninstallSentence([string[]]$left, [string[]]$removed, [string]$userFolder) {
    $sentence = 'axKit was removed'
    if ($removed.Count -gt 0) { $sentence += ', with ' + ($removed -join ' and ') }
    if ($left.Count -gt 0) { return "$sentence; it left your settings and logs in $($left -join ' and '), and what you made in $userFolder." }
    return "$sentence; it left what you made in $userFolder."
}

if ($Uninstall) {
    # Windows' own folders, asked as AppPaths asks them (UserFolder, SettingsFolder, LocalFolder). A plain uninstall
    # only names the two AppData folders; with -RemoveSettings their list is checked before anything is stopped or
    # removed, and a list that does not build stops the uninstall with nothing changed.
    $documents = [Environment]::GetFolderPath('MyDocuments', 'DoNotVerify')
    if (-not $documents) { $documents = [IO.Path]::Combine([Environment]::GetFolderPath('UserProfile', 'DoNotVerify'), 'Documents') }
    $userFolder = [IO.Path]::Combine($documents, 'axKit')
    $roamingRoot = [Environment]::GetFolderPath('ApplicationData', 'DoNotVerify')
    $localRoot = [Environment]::GetFolderPath('LocalApplicationData', 'DoNotVerify')
    $dataFolders = @([IO.Path]::Combine($roamingRoot, 'AxKit'), [IO.Path]::Combine($localRoot, 'AxKit'))
    if ($RemoveSettings) {
        try { $dataFolders = @(Get-DataFolders $roamingRoot $localRoot $userFolder) }
        catch {
            Say "$($_.Exception.Message): nothing was changed."
            exit 1
        }
    }

    # A running app holds its folder: then nothing is removed, so the Apps entry and install.cmd stay to try again.
    Stop-Background
    if (Test-Running) {
        Say "axKit is still running, so nothing was removed. Close it and uninstall again."
        exit 1
    }
    # The settings and the logs are held by any running copy, wherever it runs from (a build from the source too):
    # with -RemoveSettings, no AxKit.exe may run at all, or the removal would stop part way.
    if ($RemoveSettings) {
        $running = @(Get-Process -Name (@('AxKit') + @($linkNames | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_) })) -ErrorAction SilentlyContinue)
        if ($running.Count -gt 0) {
            Say "axKit is still running$(if ($running[0].Path) { ' from ' + (Split-Path -Parent $running[0].Path) }), so nothing was removed. Close every axKit window and uninstall again."
            exit 1
        }
    }

    Remove-Installation
    $removed = @()
    if ($RemoveSettings) {
        $removed = @($dataFolders | Where-Object { Remove-DataFolder $_ $dataFolders })
    }
    $left = @($dataFolders | Where-Object { $removed -notcontains $_ })
    Say (Get-UninstallSentence $left $removed $userFolder)
    if ($RemoveSettings -and $left.Count -gt 0) { exit 1 }
    exit 0
}

$sourceExe = Join-Path $source 'AxKit.exe'
if (-not (Test-Path -LiteralPath $sourceExe)) {
    Say "AxKit.exe was not found next to this script in $source."
    exit 1
}
Stop-Background
$sameFolder = [string]::Equals((Resolve-Path $source).Path.TrimEnd('\'), $target.TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)
if (-not $sameFolder) {
    # A previous installation, of axKit, of Axit or of axClaude 1.x, is removed completely first, so nothing of it
    # stays behind; then this one is installed fresh. The older updaters come here too, after the running app has closed.
    # In place (-InPlace, the apps' own update) the app keeps running: the files are written over the old ones, the
    # running program file is renamed, since it can be renamed but not overwritten or deleted, and what earlier
    # versions left goes afterwards, so that an update leaves the machine as a fresh install would.
    $found = @($places | Where-Object { Test-Path -LiteralPath $_ })
    if ($found -and -not $InPlace) {
        if (Test-Running) {
            Say "axKit is still running, so nothing was changed. Close it and run this again."
            exit 1
        }

        $what = 'what is left of an earlier installation'
        foreach ($program in @(@{ Name = 'axKit'; Path = $exe }) + @($earlier | ForEach-Object { @{ Name = $_.Name; Path = Join-Path $_.Target $_.Exe } })) {
            if (Test-Path -LiteralPath $program.Path) { $what = "$($program.Name) " + (Get-Version $program.Path); break }
        }
        Say "Removing $what before installing..."
        Remove-Installation
    }

    New-Item -ItemType Directory -Force $target | Out-Null
    $files = @('AxKit.exe', 'README.md', 'LICENSE', 'NOTICE.md', 'PRIVACY.md', 'THIRD-PARTY-NOTICES.md', 'install.ps1', 'install.cmd', $listingFile) + @($apps | ForEach-Object { Split-Path -Leaf $_.Icon }) | Select-Object -Unique
    foreach ($name in $files) {
        $file = Join-Path $source $name
        if (-not (Test-Path -LiteralPath $file)) { continue }
        $destination = Join-Path $target $name
        if ($InPlace -and $name -eq 'AxKit.exe' -and (Test-Path -LiteralPath $destination)) {
            $old = Join-Path $target 'AxKit.old.exe'
            if (Test-Path -LiteralPath $old) { try { Remove-Item -LiteralPath $old -Force } catch { } }
            if (Test-Path -LiteralPath $old) { $old = Join-Path $target ('AxKit.old.' + (Get-Date -Format 'HHmmss') + '.exe') }
            Move-Item -LiteralPath $destination -Destination $old -Force
            Say "Moved the running program file aside as $(Split-Path -Leaf $old); the next start removes it."
        }
        Copy-Item -LiteralPath $file -Destination $target -Force
    }

    if ($InPlace) {
        # What earlier names and versions left and this one does not write again: their folders, Apps entries, Start
        # menu entries, console commands, ProgIDs, File Explorer keys and sign-in values, and files in the folder this
        # version does not ship (the program file moved aside goes at the next start).
        foreach ($item in @($earlier | ForEach-Object { $_.Target }) + $earlierPlaces) {
            if (Test-Path -LiteralPath $item) { try { Remove-Item -LiteralPath $item -Recurse -Force } catch { } }
        }
        foreach ($value in $earlierRunValues) {
            if ((Test-Path -LiteralPath $runKey) -and (Get-ItemProperty -LiteralPath $runKey).PSObject.Properties[$value]) { Remove-ItemProperty -LiteralPath $runKey -Name $value }
        }
        Remove-OldOpenWith
        foreach ($stale in Get-ChildItem -LiteralPath $target -File | Where-Object { $files -notcontains $_.Name -and $linkNames -notcontains $_.Name -and $_.Name -notlike '*.old*.exe' }) {
            try { Remove-Item -LiteralPath $stale.FullName -Force } catch { }
        }
    }
}

# The list of apps this installation was made from, for an uninstall that cannot run the program (Get-AppListing).
[System.IO.File]::WriteAllText((Join-Path $target $listingFile), $listingJson)

# Files extracted from a downloaded zip carry the "downloaded from the internet" mark, which makes SmartScreen warn
# about an unknown publisher on every start. The installed copies lose the mark, so the warning does not come back.
try { Get-ChildItem $target -File | Unblock-File -ErrorAction Stop } catch { }

New-Item -ItemType Directory -Force $bin | Out-Null
Set-Content -Path (Join-Path $bin 'axKit.cmd') -Value @('@echo off', "`"$exe`" %*") -Encoding ascii
foreach ($app in $apps) {
    Set-Content -Path $app.Shim -Value @('@echo off', "`"$exe`" $($app.Verb) %*") -Encoding ascii
}

# The commands work in a console only when their folder is on the PATH. Claude Code's installer puts it there; without
# Claude Code (docs/axKit/SPEC.md G6) this install does, in the user's PATH, which needs no rights. The registry value
# is read as it is stored (unexpanded) and written back as an expandable string, so that an entry like
# %USERPROFILE%\... stays one; [Environment]::SetEnvironmentVariable would expand them all into a plain string. The
# removal leaves the PATH as it is: the folder may hold other programs' commands.
$environment = Get-Item -LiteralPath 'HKCU:\Environment'
$userPath = [string]$environment.GetValue('Path', '', 'DoNotExpandEnvironmentNames')
$onPath = @([Environment]::ExpandEnvironmentVariables($userPath) -split ';' | ForEach-Object { $_.Trim().TrimEnd('\') })
if ($onPath -notcontains $bin.TrimEnd('\')) {
    $entry = '%USERPROFILE%\.local\bin'
    $newPath = if ($userPath.Trim()) { $userPath.TrimEnd(';') + ';' + $entry } else { $entry }
    Set-ItemProperty -LiteralPath 'HKCU:\Environment' -Name 'Path' -Value $newPath -Type ExpandString
    # Running programs (Explorer, so that a console opened from the Start menu from now on has the folder) learn of
    # the change from the settings-change message, which [Environment]::SetEnvironmentVariable sends after any write,
    # the removal of a value that does not exist included: that is this line's whole effect.
    [Environment]::SetEnvironmentVariable('AXKIT_PATH_CHANGED', $null, 'User')
    Say "Added $entry to your PATH: a console opened from now on finds the axKit commands."
}

if (-not $NoStartMenu) {
    $shell = New-Object -ComObject WScript.Shell
    foreach ($app in $apps) {
        # Removed first: a file written over one of the same name keeps the old one's capitals, and the shortcut's
        # name is what the Start menu shows and NVDA reads ("axKit axChatCloud", once "axKit AxClaude").
        Remove-Item -LiteralPath $app.Start -ErrorAction SilentlyContinue
        $link = $shell.CreateShortcut($app.Start)
        $link.TargetPath = $exe
        $link.Arguments = $app.Verb
        $link.WorkingDirectory = $target
        $link.Description = $app.Description
        $link.IconLocation = "$($app.Icon),0"
        $link.Save()
    }
}

if (-not $NoContextMenu) {
    # A static cascading menu (Windows 7 and later): the submenu's key has its name in MUIVerb and an empty
    # SubCommands, and the entries are verbs under its shell subkey. AppliesTo keeps an entry to the file types it
    # names (Advanced Query Syntax, as Windows' own verbs do). The entries of earlier versions go first, on every
    # path through here, the in-place update's included.
    foreach ($key in @($earlier | ForEach-Object { $_.MenuKeys })) {
        if (Test-Path -LiteralPath $key) { Remove-Item -LiteralPath $key -Recurse -Force }
    }

    foreach ($menu in $menus) {
        New-Item -Path $menu.Key -Force | Out-Null
        # The entries made again from nothing: New-Item -Force keeps an existing key's children, and the in-place update,
        # which removes no installation, would otherwise leave an earlier version's entries beside the new ones (their
        # names gained an order number in 4.0.0, so every app would have shown twice).
        Remove-Item -LiteralPath (Join-Path $menu.Key 'shell') -Recurse -Force -ErrorAction SilentlyContinue
        Set-ItemProperty -LiteralPath $menu.Key -Name 'MUIVerb' -Value 'Open with axKit'
        Set-ItemProperty -LiteralPath $menu.Key -Name 'Icon' -Value "`"$exe`",0"
        Set-ItemProperty -LiteralPath $menu.Key -Name 'SubCommands' -Value ''
        # File Explorer orders the entries by their keys' names: "1 axFile" for a standalone app, "2 axChatCloud" for an
        # access layer, so the access layers come last, after a separator (AX-11.3; ECF_SEPARATORBEFORE, 0x20).
        $here = @($apps | Where-Object { $_.Opens -contains $menu.Opens })
        $firstLayer = @($here | Where-Object { $_.AccessLayer } | Sort-Object { $_.Name }) | Select-Object -First 1
        foreach ($app in $here) {
            $key = Join-Path $menu.Key "shell\$(if ($app.AccessLayer) { '2' } else { '1' }) $($app.Name)"
            New-Item -Path (Join-Path $key 'command') -Force | Out-Null
            Set-ItemProperty -LiteralPath $key -Name 'MUIVerb' -Value $app.Title
            if ($firstLayer -and $app.Name -eq $firstLayer.Name) {
                New-ItemProperty -LiteralPath $key -Name 'CommandFlags' -Value 0x20 -PropertyType DWord -Force | Out-Null
            }
            Set-ItemProperty -LiteralPath $key -Name 'Icon' -Value "`"$($app.Icon)`",0"
            if ($app.Types) {
                Set-ItemProperty -LiteralPath $key -Name 'AppliesTo' -Value (($app.Types | ForEach-Object { "System.FileExtension:=`"$_`"" }) -join ' OR ')
            }
            Set-ItemProperty -LiteralPath (Join-Path $key 'command') -Name '(default)' -Value "`"$exe`" $($app.Verb) `"$($menu.Argument)`""
        }
    }

    # The ProgID that Open with and Default apps know an app by (AX-2.3, B-9): the user makes it the default, never
    # this script. The type * is every file (HKCU\Software\Classes\*\OpenWithProgids).
    Remove-OldOpenWith
    foreach ($app in ($apps | Where-Object { $_.OpenWith })) {
        $program = Set-OpenWithLink $app
        $progIdKey = "$classes\$($app.ProgId)"
        New-Item -Path $progIdKey -Force | Out-Null
        Set-ItemProperty -LiteralPath $progIdKey -Name '(default)' -Value $app.TypeName
        Set-ItemProperty -LiteralPath $progIdKey -Name 'FriendlyTypeName' -Value $app.TypeName
        New-Item -Path (Join-Path $progIdKey 'DefaultIcon') -Force | Out-Null
        Set-ItemProperty -LiteralPath (Join-Path $progIdKey 'DefaultIcon') -Name '(default)' -Value $app.Icon
        New-Item -Path (Join-Path $progIdKey 'Application') -Force | Out-Null
        Set-ItemProperty -LiteralPath (Join-Path $progIdKey 'Application') -Name 'ApplicationName' -Value $app.Title
        Set-ItemProperty -LiteralPath (Join-Path $progIdKey 'Application') -Name 'ApplicationIcon' -Value $app.Icon
        New-Item -Path (Join-Path $progIdKey 'shell\open\command') -Force | Out-Null
        Set-ItemProperty -LiteralPath (Join-Path $progIdKey 'shell\open\command') -Name '(default)' -Value "`"$program`" $($app.Verb) `"%1`""
        foreach ($extension in $app.OpenWith) {
            $openWith = "$classes\$extension\OpenWithProgids"
            # Made only when missing: New-Item -Force on an existing key empties it, which took the other programs'
            # values of the type with it, and axDown's when axPreview came next (up to 3.7.1; measured 2026-10-24).
            if (-not (Test-Path -LiteralPath $openWith)) { New-Item -Path $openWith -Force | Out-Null }
            New-ItemProperty -LiteralPath $openWith -Name $app.ProgId -Value ([byte[]]@()) -PropertyType None -Force | Out-Null
        }
    }
}

New-Item -Path $appsKey -Force | Out-Null
$uninstallCmd = Join-Path $target 'install.cmd'
$appsUninstall = if (Test-Path -LiteralPath $uninstallCmd) { "`"$uninstallCmd`" -Uninstall" }
    else { "`"$(Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe')`" -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $target 'install.ps1')`" -Uninstall" }
$entries = [ordered]@{
    DisplayName = 'axKit'
    DisplayVersion = (Get-Version $exe)
    Publisher = 'Dr. Kyle Keane'
    DisplayIcon = "`"$exe`",0"
    InstallLocation = $target
    UninstallString = $appsUninstall
    URLInfoAbout = 'https://github.com/KyleKeane/AxKit'
}
foreach ($name in $entries.Keys) { Set-ItemProperty -LiteralPath $appsKey -Name $name -Value $entries[$name] }
foreach ($name in 'NoModify', 'NoRepair') { New-ItemProperty -LiteralPath $appsKey -Name $name -Value 1 -PropertyType DWord -Force | Out-Null }
New-ItemProperty -LiteralPath $appsKey -Name 'EstimatedSize' -Value ([int]((Get-Item $exe).Length / 1KB)) -PropertyType DWord -Force | Out-Null

$names = @($apps | ForEach-Object { $_.Name })
Say "Installed axKit to $target"
Say "Settings, Apps: axKit, with Uninstall"
if (-not $NoStartMenu) { Say "Start menu: $(($names | ForEach-Object { "axKit $_" }) -join ', ') (press the Windows key and type axKit to list them)" }
if (-not $NoContextMenu) {
    $onFolders = @($apps | Where-Object { $_.Opens -contains 'folders' } | ForEach-Object { $_.Name }) -join ', '
    $onFiles = @($apps | Where-Object { $_.Opens -contains 'files' } | ForEach-Object { if ($_.Types) { "$($_.Name) on $($_.Types -join ', ')" } else { "$($_.Name) on every file" } }) -join ', '
    $openWith = @($apps | Where-Object { $_.OpenWith } | ForEach-Object { "$($_.Name) for $(if ($_.OpenWith -contains '*') { 'every file' } else { $_.OpenWith -join ', ' })" }) -join '; '
    Say "File Explorer: Open with axKit in the right-click menu: $onFolders on folders; $onFiles. Under Open with: $openWith"
}
Say "Console: $($names -join ', '), each taking a folder or file, or axKit <folder or file> (shims in $bin)"
if (-not (($env:Path -split ';') -contains $bin)) {
    Say "Note: $bin is not on PATH in this console. Open a new console, or add it, before using the commands."
}

Start-Background

if ($Start) {
    # axChatCloud's present verb, from the listing (its project's name is the lasting one; the verb changed in the rename).
    $chatCloud = $apps | Where-Object { $_.Project -eq 'AxChatCloud' } | Select-Object -First 1
    $arguments = @($chatCloud.Verb, "`"$Start`"")
    if ($ContinueConversation) { $arguments += @('--', '--continue') }
    Say "Starting $($chatCloud.Name) on $Start"
    Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $target
}

if ($StartFile) {
    Say "Starting axDown on $StartFile"
    Start-Process -FilePath $exe -ArgumentList @('down', "`"$StartFile`"") -WorkingDirectory $target
}

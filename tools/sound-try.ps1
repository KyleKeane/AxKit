<#
.SYNOPSIS
Plays candidate sounds for the maintainer's ear: lists a file of candidates, or plays the ones numbered.

.DESCRIPTION
A sound is given to a kind of event only by the maintainer's ear (root CLAUDE.md rule 13; docs\axKit\events.md).
This is how candidates reach it: a text file with one candidate on a line,

  name; what it is in a few words; the call

where the call is one of AxKit.Core's WaveTone makers with its numbers in the maker's own order, the parts of a
pair or a group joined by colons:

  octave; a low note leaping an octave; Notes 0.45 392:30 783.99:55
  bell; one small high bell; Pings 0.35 0.2 0:1568:1:0.15
  pop; a tiny mouth pop; Pop 0.3 700 300 0.006 0.030

The makers: Notes, Pings, Pop, Tick, Knock, Flat (with the word buzzy at its end for the buzzer's tone), Strikes
and Swoops. A line that starts with # is a remark. A sound axKit has already can stand in the file beside the
candidates, so that a new one is heard next to it.

With -File alone the candidates are listed with their numbers and lengths and nothing is played. With -Play the
numbered ones are played on this computer's speakers, in that order, each to its end and half a second apart: only
at the maintainer's word, since he hears it over his screen reader. The line of the one he picks is built into the
table of sounds number for number, and gives the same samples, since the player makes each sound with WaveTone
itself (tools\SoundTry).

With -Say and three texts, each candidate is heard in its place among spoken words, as a sound before a row of a
list is (the maintainer's ask of 2026-12-19): Windows' own voice says the candidate's name, then the first text,
then the sound plays and the voice says the second text at once, then the third. The voice is Windows', not the
screen reader's, and in a window the sound's end lies under the first word: near enough to choose by.

The player is built into a scratch folder under %TEMP%\axkit-work, never beside a running axKit; -NoBuild plays
with the build already there, for the second candidate and the ones after it.

.EXAMPLE
  .\tools\sound-try.ps1 -File C:\work\favorite.txt
  .\tools\sound-try.ps1 -File C:\work\favorite.txt -Play 2 -NoBuild
  .\tools\sound-try.ps1 -File C:\work\favorite.txt -Play 1, 3 -NoBuild
  .\tools\sound-try.ps1 -File C:\work\favorite.txt -Play 1, 2 -NoBuild -Say 'folder one', 'folder two, favorite', 'folder three'
#>
param(
    [Parameter(Mandatory = $true)][string]$File,
    [int[]]$Play = @(),
    [switch]$NoBuild,
    [string[]]$Say = @()
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $File)) { Write-Host "No file of candidates at the path given."; exit 2 }

$scratch = Join-Path $env:TEMP 'axkit-work\sound-try'
$player = Join-Path $scratch 'SoundTry.exe'
if (-not $NoBuild -or -not (Test-Path -LiteralPath $player)) {
    & dotnet build (Join-Path $PSScriptRoot 'SoundTry') -c Release -o $scratch --nologo -v q | Where-Object { $_ -match ' error ' } | ForEach-Object { "$_" }
    $built = $LASTEXITCODE
    & dotnet build-server shutdown | Out-Null
    if ($built -ne 0 -or -not (Test-Path -LiteralPath $player)) { Write-Host 'The player did not build.'; exit 2 }
}

$candidates = (Resolve-Path -LiteralPath $File).Path
if ($Say.Count -eq 0 -or $Play.Count -eq 0) {
    $numbers = @($Play | ForEach-Object { "$_" })
    & $player $candidates @numbers
    exit $LASTEXITCODE
}

if ($Say.Count -ne 3) { Write-Host '-Say takes three texts: the words before the sound, the words the sound comes before, the words after.'; exit 2 }

# Each candidate among spoken words. Its name is the player's own listing's: "2: two bells. two quick bells. 200 ms."
$names = @{}
foreach ($line in @(& $player $candidates)) {
    if ("$line" -match '^(\d+): ([^.]+)\.') { $names[[int]$Matches[1]] = $Matches[2] }
}

Add-Type -AssemblyName System.Speech
$voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
$voice.Rate = 2
try {
    foreach ($number in $Play) {
        if (-not $names.ContainsKey($number)) { Write-Host "No candidate $number in the file."; exit 2 }
        $voice.Speak($names[$number] + '.')
        Start-Sleep -Milliseconds 500
        $voice.Speak($Say[0])
        & $player $candidates "$number"
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        $voice.Speak($Say[1])
        $voice.Speak($Say[2])
        Start-Sleep -Milliseconds 900
    }
}
finally { $voice.Dispose() }
exit 0

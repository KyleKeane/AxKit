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

The player is built into a scratch folder under %TEMP%\axkit-work, never beside a running axKit; -NoBuild plays
with the build already there, for the second candidate and the ones after it.

.EXAMPLE
  .\tools\sound-try.ps1 -File C:\work\favorite.txt
  .\tools\sound-try.ps1 -File C:\work\favorite.txt -Play 2 -NoBuild
  .\tools\sound-try.ps1 -File C:\work\favorite.txt -Play 1, 3 -NoBuild
#>
param(
    [Parameter(Mandatory = $true)][string]$File,
    [int[]]$Play = @(),
    [switch]$NoBuild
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

$numbers = @($Play | ForEach-Object { "$_" })
& $player (Resolve-Path -LiteralPath $File).Path @numbers
exit $LASTEXITCODE

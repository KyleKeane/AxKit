<#
.SYNOPSIS
  Records one sentence in Windows' own voice into a small WAV file that axKit carries as a sound of its own.

.DESCRIPTION
  A key whose work is not built yet says what it will do with a recorded voice (docs/axStart/SPEC.md AS-4.4; the
  maintainer's ask of 2026-12-20: "no can you just play a stnrhesized speech wab file on thoe keypresses?"), since NVDA
  does not speak a program that is not in front. This makes such a recording once, from the sentence given: SAPI's
  default voice (the one tools\spoken-countdown.ps1 speaks with) speaks it into a file, 11,025 samples a second,
  16 bits, one channel, a few tens of kilobytes. The file holds the voice saying those words and nothing else: SAPI
  writes the wave's format and its samples alone, no name, no path and no time.

  The recordings live in src\AxKit.Core\Audio\Spoken, embedded by AxKit.Core.csproj and read by
  AxKit.Core\Audio\SpokenSounds; a kind of event plays one through the door (docs\axKit\events.md). The script says
  which voice spoke and how large the file is; it changes nothing else. It stays ASCII.

    -Sentence  the words, as they are to be heard
    -Path      the WAV file to write; an existing one is replaced

.EXAMPLE
  .\tools\spoken-sound.ps1 -Sentence 'This will soon run an automation' -Path src\AxKit.Core\Audio\Spoken\automation-soon.wav

.ROLE
  Group: make
  For: coordinator
  Example: .\tools\spoken-sound.ps1 -Sentence 'This will soon run an automation' -Path src\AxKit.Core\Audio\Spoken\automation-soon.wav
#>
param(
    [Parameter(Mandatory = $true)][string]$Sentence,
    [Parameter(Mandatory = $true)][string]$Path
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Sentence)) {
    Write-Host 'spoken-sound: no sentence was given.'
    exit 1
}

$full = [IO.Path]::GetFullPath((Join-Path (Get-Location) $Path))
if ([IO.Path]::GetExtension($full) -ne '.wav') {
    Write-Host 'spoken-sound: the file must end in .wav.'
    exit 1
}

$folder = Split-Path -Parent $full
if (-not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Path $folder | Out-Null }

try {
    $voice = New-Object -ComObject SAPI.SpVoice
    $stream = New-Object -ComObject SAPI.SpFileStream
} catch {
    Write-Host "spoken-sound: Windows' speech is not on this computer: $($_.Exception.Message)"
    exit 1
}

# SpeechAudioFormatType 10 is SAFT11kHz16BitMono; SpeechStreamFileMode 3 is SSFMCreateForWrite.
$stream.Format.Type = 10
$stream.Open($full, 3, $false)
try {
    $voice.AudioOutputStream = $stream
    # SAPI's flag 0 speaks the sentence whole before Speak returns.
    [void]$voice.Speak($Sentence, 0)
} finally {
    $stream.Close()
}

$bytes = [IO.File]::ReadAllBytes($full)
$name = $voice.Voice.GetDescription()
Write-Host "spoken-sound: '$Sentence' in the voice $name, $($bytes.Length) bytes, $full"

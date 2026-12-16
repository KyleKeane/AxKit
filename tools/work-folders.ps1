<#
.SYNOPSIS
  Where the work's own files are kept on any computer: the working notes and the run outputs. One way, for every
  script and every document.

.DESCRIPTION
  Dot-source it after tools\siblings.ps1.

  Get-NotesFolder    the folder ".process" of the management repository beside the code: the handoff (HANDOFF.md),
                     the briefs, the review ledger and the batch log. Its name starts with a full stop so that axTask
                     shows no list for it. tools\sync-repos.ps1 commits and pushes that repository at every push of
                     the code, so the notes are on GitHub, private, and a new computer has them with its clone.
                     Nothing with a secret, and no run output, is put there.
  Get-OutputsFolder  %TEMP%\axkit-work: the outputs of runs, scratch builds and helper scripts. Nothing there is
                     kept; it is made again by tools\new-computer.ps1 and may be emptied at any time.

  Until 2026-12-16 both were one folder with a fixed path on the development computer's drive, which no script made
  and which a new computer did not have. The script stays ASCII.
#>

function Get-NotesFolder { return (Join-Path (Get-BesideFolder 'axkit-management') '.process') }

function Get-OutputsFolder { return (Join-Path ([IO.Path]::GetTempPath()) 'axkit-work') }

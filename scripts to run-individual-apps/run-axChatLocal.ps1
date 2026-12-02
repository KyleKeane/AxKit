<#
.SYNOPSIS
  Builds axKit and starts axChatLocal: run.ps1 with -App chatlocal. Every other argument goes through unchanged.

.EXAMPLE
  & '.\scripts to run-individual-apps\run-axChatLocal.ps1'                          # build and start axChatLocal
  & '.\scripts to run-individual-apps\run-axChatLocal.ps1' -NoBuild                 # without building
#>
& "$PSScriptRoot\..\run.ps1" -App chatlocal @args
exit $LASTEXITCODE

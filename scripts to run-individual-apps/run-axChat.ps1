<#
.SYNOPSIS
  Builds axKit and starts axChat: run.ps1 with -App chat. Every other argument goes through unchanged.

.EXAMPLE
  & '.\scripts to run-individual-apps\run-axChat.ps1'                          # build and start axChat
  & '.\scripts to run-individual-apps\run-axChat.ps1' -NoBuild                 # without building
#>
& "$PSScriptRoot\..\run.ps1" -App chat @args
exit $LASTEXITCODE

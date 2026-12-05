<#
.SYNOPSIS
  Builds axKit and starts axChatCloud: run.ps1 with -App chatcloud. Every other argument goes through unchanged.

.EXAMPLE
  & '.\scripts to run-individual-apps\run-axChatCloud.ps1'                       # the current folder
  & '.\scripts to run-individual-apps\run-axChatCloud.ps1' C:\src\myproject -New # a new conversation in that folder
  & '.\scripts to run-individual-apps\run-axChatCloud.ps1' -NoBuild              # skip the build
#>
& "$PSScriptRoot\..\run.ps1" -App chatcloud @args
exit $LASTEXITCODE

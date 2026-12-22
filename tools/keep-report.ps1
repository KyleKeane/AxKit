<#
.SYNOPSIS
  Keeps a copy of a long run's report in the work folder, through tools\redact.ps1, under a name with the day, the time
  and the part, before the next run writes over the report.

.DESCRIPTION
  Dot-source it. nvda-pass.ps1 calls it at the end of every pass, with parts or without: a pass writes
  %TEMP%\axkit-nvda\report.md, and the next pass, or the next part of the same pass, writes over it. Until 2026-12-22
  the report was copied by hand after each part (the night of 2026-12-21, a pass in three parts).

  Get-KeptReportName -Prefix <word> -At <time> [-Part <n> -Of <m>]
      The name of the copy: "nvda-report-20261222-0315-part2of3.md"; without a part, "nvda-report-20261222-0315.md".
  Save-KeptReport -Report <path> -Since <time> -Name <name> [-Folder <path>]
      Copies the report, each line through tools\redact.ps1 (the profile folder as %USERPROFILE%, the account's name
      as <user>, an e-mail address as <email>), into the folder, the work folder %TEMP%\axkit-work
      (tools\work-folders.ps1) unless another is given, and returns the line to print, with the copy's path redacted
      too. A report not written since -Since is not copied: it is an earlier run's, left where this run wrote none.

  The copy is written as UTF-8 without a byte order mark; a copy of the same name, made in the same minute, is
  written over. The script stays ASCII.

.EXAMPLE
  . .\tools\keep-report.ps1
  Save-KeptReport -Report $report -Since $started -Name (Get-KeptReportName -Prefix 'nvda-report' -At (Get-Date) -Part 2 -Of 3)

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\keep-report.ps1
#>

. (Join-Path $PSScriptRoot 'work-folders.ps1')

function Get-KeptReportName([string]$Prefix, [datetime]$At, [int]$Part = 0, [int]$Of = 0) {
    $name = $Prefix + '-' + $At.ToString('yyyyMMdd-HHmm', [Globalization.CultureInfo]::InvariantCulture)
    if ($Part -gt 0) { $name += "-part${Part}of$Of" }
    return $name + '.md'
}

function Save-KeptReport([string]$Report, [datetime]$Since, [string]$Name, [string]$Folder = (Get-OutputsFolder)) {
    $redact = Join-Path $PSScriptRoot 'redact.ps1'
    if (-not (Test-Path -LiteralPath $Report) -or (Get-Item -LiteralPath $Report).LastWriteTime -lt $Since) {
        return 'No report kept: this run wrote none.'
    }
    if (-not (Test-Path -LiteralPath $Folder)) { New-Item -ItemType Directory -Force -Path $Folder | Out-Null }
    $target = Join-Path $Folder $Name
    $lines = [string[]]@([IO.File]::ReadAllLines($Report, [Text.Encoding]::UTF8) | & $redact)
    [IO.File]::WriteAllLines($target, $lines, (New-Object System.Text.UTF8Encoding($false)))
    return 'Report kept: ' + ($target | & $redact)
}

<#
.SYNOPSIS
  Starts the writer of the core: makes the keys that sign.

.DESCRIPTION
  The writer is the program beside this script (Tables.csproj), and everything it knows stands there. This builds it when
  its sources are others than those it was last built from, hands the arguments and the standard input on, and gives its
  exit code: 0 done, 1 refused, 2 wrong call, 3 broken, a program that does not build among it. The sources of the last
  build, each with its time and its length, stand in bin\built-from.txt. The script stays ASCII.

  The hook that records the maintainer's yes does not go through here: it starts the installed program itself, since
  this script and the sources beside it are files of the repository and could be changed.

.EXAMPLE
  .\tools\tables_tools\core.ps1 help    print the verbs

.ROLE
  Group: helper
  For: scripts
  Example: .\tools\tables_tools\core.ps1 help
#>
$ErrorActionPreference = 'Continue'

if ($args.Count -gt 0 -and $args[0] -eq 'yes-hook') {
    [Console]::Error.WriteLine('The hook starts the installed program itself.')
    exit 2
}

$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$program = Join-Path $PSScriptRoot 'bin\Release\net10.0\Tables.exe'
$builtFrom = Join-Path $PSScriptRoot 'bin\built-from.txt'

$sources = @(Get-ChildItem -LiteralPath $PSScriptRoot -Recurse -File | Where-Object {
        $_.Extension -in '.cs', '.csproj' -and $_.FullName.Substring($PSScriptRoot.Length) -notmatch '^\\(bin|obj)\\'
    })
$sources += @(Get-Item -Path (Join-Path $root 'Directory.Build.*'), (Join-Path $root 'global.json'))
$now = @($sources | ForEach-Object { "$($_.FullName) $($_.LastWriteTimeUtc.Ticks) $($_.Length)" }) -join "`n"

if (-not (Test-Path -LiteralPath $program) -or -not (Test-Path -LiteralPath $builtFrom) -or [IO.File]::ReadAllText($builtFrom) -cne $now) {
    # Outside call, program, dotnet: builds the writer, which references nothing, and asks for no package.
    $said = @($null | & dotnet build (Join-Path $PSScriptRoot 'Tables.csproj') -c Release -v q --nologo --disable-build-servers)
    if ($LASTEXITCODE -ne 0) {
        foreach ($line in $said) { [Console]::Error.WriteLine($line) }
        [Console]::Error.WriteLine('The writer of the core did not run: it does not build.')
        exit 3
    }
    [IO.File]::WriteAllText($builtFrom, $now)
}
# Outside call, program, the writer of the core: reads and writes its own folder of the user's local data.
& $program @args
exit $LASTEXITCODE

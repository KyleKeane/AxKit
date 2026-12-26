<#
.SYNOPSIS
  The build configuration of a script's build: Test for what the tests and the window scripts play, Release for what
  ships; and the publish scan for the Test build's marker. One way, for every script that builds.

.DESCRIPTION
  Dot-source it. Get-BuildKind 'play' gives the configuration the tests, the window scripts and their runner are built
  in (Test); Get-BuildKind 'ship' the one publish.ps1 builds (Release). Both are read from docs\axKit\test-build.json,
  the closed list of the Test build (docs/axKit/SPEC.md AX-11.17): Release's settings plus one compile symbol, under
  which the window scripts' switches alone are taken, so that the program that ships has none of them. Every script
  that builds for the tests or the window scripts asks Get-BuildKind, never a configuration typed in; NoTestDoorTests
  holds them to it.

  Find-TestBuildMarker <files> gives the files among those named whose bytes hold the marker's name (the json's
  "marker", a member compiled only under the symbol): publish.ps1 asks it of every published assembly and of every
  assembly its build compiled, before it packs anything, and refuses when it gives one. A file that is not there is
  passed over. Get-TestBuildAssemblies gives the file names of the assemblies of the projects that define the symbol
  (the json's "defined"), which publish.ps1 requires among the assemblies it searched, so that a scan of the wrong
  folder never passes. Get-TestAloneScripts gives the window scripts that start a window with a switch of the Test
  build (the json's "testAlone", paths from the repository's root): the pass with NVDA, which plays the published
  Release, leaves each out.

  Until 2026-12-26 every script built and tested in Release, the very build that ships. The script stays ASCII.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\build-kind.ps1
#>

# The table, beside the repository's other tables; read once per call, since a dot-sourcing script may run for hours.
$buildKindTable = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\axKit\test-build.json'

function Read-BuildKindTable {
    $table = Get-Content -LiteralPath $buildKindTable -Raw -Encoding UTF8 | ConvertFrom-Json
    if (-not "$($table.play)" -or -not "$($table.ship)" -or -not "$($table.marker)") {
        throw "docs\axKit\test-build.json has no play, ship or marker."
    }
    return $table
}

function Get-BuildKind([ValidateSet('play', 'ship')][string]$For) {
    $table = Read-BuildKindTable
    if ($For -eq 'ship') { return "$($table.ship)" }
    return "$($table.play)"
}

function Get-TestBuildAssemblies {
    foreach ($project in @((Read-BuildKindTable).defined)) {
        [IO.Path]::GetFileNameWithoutExtension("$($project.file)") + '.dll'
    }
}

function Get-TestAloneScripts {
    foreach ($script in @((Read-BuildKindTable).testAlone)) {
        if ("$script") { "$script" }
    }
}

function Find-TestBuildMarker([string[]]$Files) {
    $marker = "$((Read-BuildKindTable).marker)"
    # Latin-1 maps every byte to one character, so an ASCII name is found at any place in any file.
    $latin = [Text.Encoding]::GetEncoding(28591)
    foreach ($file in $Files) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { continue }
        $text = $latin.GetString([IO.File]::ReadAllBytes($file))
        if ($text.IndexOf($marker, [StringComparison]::Ordinal) -ge 0) { $file }
    }
}

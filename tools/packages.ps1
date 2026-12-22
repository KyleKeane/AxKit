<#
.SYNOPSIS
  The allowed list of packages, tests/packages-allowed.json: every package id and version the test projects' lock
  files hold, direct and transitive. -Write writes it from the lock files; -Check says whether they agree; -Resolved
  asks MSBuild what it resolves and holds that to the list as well.

.DESCRIPTION
  The hard blocks (docs/axKit/working-process.md, section 3): nothing comes into the build that is not on the list.
  axKit's apps take no package (Directory.Build.targets refuses one, AXKIT001); the test projects take three, written
  once in tests/Directory.Build.props, and their lock files (packages.lock.json, restored in locked mode everywhere)
  pin those and everything they bring. The allowed list is the one page a person reads to see all of it, and the
  check that a lock file was not changed on its own: a wanted update is dotnet restore AxKit.sln --force-evaluate,
  then this script with -Write, both in one commit (docs/axKit/commands.md).

  -Check reads the lock files and the list, no network and no build, and names each package that came (in a lock
  file, not on the list), went (on the list, in no lock file) or changed (another version); tools\pages.ps1 -Check runs
  it, so test.ps1, the push check and GitHub's build do. -Resolved, for the push check alone since it takes a restore:
  dotnet restore AxKit.sln (locked mode, from the packages already on the computer), then dotnet list AxKit.sln
  package --include-transitive --format json, compared with the list in the same way, so that what MSBuild resolves
  and what the lock files say are held to be the same thing.

  Exit code 0 when they agree (or the list was written), 1 when not, 2 when something could not be read or run. The
  script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\packages.ps1 -Check
  .\tools\packages.ps1 -Write
  .\tools\packages.ps1 -Resolved

.ROLE
  Group: check
  For: coordinator, scripts
  Example: .\tools\packages.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Write, [switch]$Check, [switch]$Resolved)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
. (Join-Path $root 'tools\ordinal.ps1')
$listFile = Join-Path $root 'tests\packages-allowed.json'

# Every package of every lock file under tests, the projects' own entries left out: id, version and where it is.
function Get-LockedPackages {
    $packages = New-Object System.Collections.Generic.List[object]
    $locks = @(Get-ChildItem -Path (Join-Path $root 'tests') -Filter 'packages.lock.json' -Recurse -File |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    foreach ($lock in (Sort-Ordinal $locks { $_.FullName })) {
        $name = $lock.FullName.Substring($root.Length + 1).Replace('\', '/')
        $content = [IO.File]::ReadAllText($lock.FullName) | ConvertFrom-Json
        foreach ($framework in $content.dependencies.PSObject.Properties) {
            foreach ($package in $framework.Value.PSObject.Properties) {
                if ("$($package.Value.type)" -eq 'Project') { continue }
                $packages.Add([pscustomobject]@{ Id = $package.Name; Version = "$($package.Value.resolved)"; From = $name })
            }
        }
    }
    return , $packages.ToArray()
}

# The list's packages, each id and version once.
function Get-AllowedPackages {
    if (-not (Test-Path -LiteralPath $listFile)) { return $null }
    $content = [IO.File]::ReadAllText($listFile) | ConvertFrom-Json
    return , @($content.packages | ForEach-Object { [pscustomobject]@{ Id = "$($_.id)"; Version = "$($_.version)"; From = 'tests/packages-allowed.json' } })
}

# Each id with its versions, as "id version" keys, for comparing two sets.
function Get-Keys($packages) {
    $keys = @{}
    foreach ($package in $packages) {
        $key = "$($package.Id) $($package.Version)".ToLowerInvariant()
        if (-not $keys.ContainsKey($key)) { $keys[$key] = $package }
    }
    return $keys
}

# What came, went or changed between the list and another set; one line each, in the ids' order, added to $lines.
function Compare-Packages($allowed, $other, [string]$where, $lines) {
    $allowedKeys = Get-Keys $allowed
    $otherKeys = Get-Keys $other
    $allowedIds = @{}
    foreach ($package in $allowed) { $allowedIds[$package.Id.ToLowerInvariant()] = $package.Version }
    $otherIds = @{}
    foreach ($package in $other) { $otherIds[$package.Id.ToLowerInvariant()] = $package.Version }
    foreach ($key in (Sort-Ordinal @($otherKeys.Keys))) {
        if ($allowedKeys.ContainsKey($key)) { continue }
        $package = $otherKeys[$key]
        if ($allowedIds.ContainsKey($package.Id.ToLowerInvariant())) {
            $lines.Add("Packages: changed: $($package.Id) is $($package.Version) in $($package.From), $($allowedIds[$package.Id.ToLowerInvariant()]) on the allowed list.")
        } else {
            $lines.Add("Packages: came: $($package.Id) $($package.Version) in $($package.From) is not on the allowed list.")
        }
    }
    foreach ($key in (Sort-Ordinal @($allowedKeys.Keys))) {
        if ($otherKeys.ContainsKey($key)) { continue }
        $package = $allowedKeys[$key]
        if (-not $otherIds.ContainsKey($package.Id.ToLowerInvariant())) {
            $lines.Add("Packages: went: $($package.Id) $($package.Version) is on the allowed list and in none of $where.")
        }
    }
}

if (-not ($Write -or $Check -or $Resolved)) {
    Write-Host 'Give -Write, -Check or -Resolved (the script''s header says what each does).'
    exit 2
}

try {
    $locked = Get-LockedPackages
} catch {
    Write-Host "Packages: a lock file under tests could not be read: $($_.Exception.Message)"
    exit 2
}

if ($Write) {
    $sorted = @(Sort-Ordinal @((Get-Keys $locked).Values) { "{0}`t{1}" -f $_.Id, $_.Version })
    $out = New-Object System.Text.StringBuilder
    [void]$out.Append("{`r`n")
    [void]$out.Append("  `"about`": `"Every package of the test projects' lock files, direct and transitive, as tools/packages.ps1 -Write wrote it. A package or a version not on this list fails the quick checks and the push check; a wanted update is dotnet restore AxKit.sln --force-evaluate, then tools/packages.ps1 -Write, in one commit.`",`r`n")
    [void]$out.Append("  `"packages`": [`r`n")
    for ($p = 0; $p -lt $sorted.Count; $p++) {
        $comma = if ($p -lt $sorted.Count - 1) { ',' } else { '' }
        [void]$out.Append("    { `"id`": `"$($sorted[$p].Id)`", `"version`": `"$($sorted[$p].Version)`" }$comma`r`n")
    }
    [void]$out.Append("  ]`r`n}`r`n")
    [IO.File]::WriteAllText($listFile, $out.ToString(), (New-Object System.Text.UTF8Encoding $false))
    Write-Host "Packages: tests/packages-allowed.json written, $($sorted.Count) packages."
    exit 0
}

try {
    $allowed = Get-AllowedPackages
} catch {
    Write-Host "Packages: tests/packages-allowed.json could not be read: $($_.Exception.Message)"
    exit 2
}
if ($null -eq $allowed) {
    Write-Host 'Packages: tests/packages-allowed.json is missing: run tools\packages.ps1 -Write and commit it.'
    exit 1
}

$differences = New-Object System.Collections.Generic.List[string]
if ($Check) {
    Compare-Packages $allowed $locked 'the lock files' $differences
}

if ($Resolved) {
    $solution = Join-Path $root 'AxKit.sln'
    # Outside call, program, dotnet: restores the solution in locked mode, from the packages already on this computer
    # (nuget.org alone, nuget.config), so that MSBuild can say what it resolves.
    $null = & dotnet restore $solution --nologo -v q 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'Packages: dotnet restore AxKit.sln failed (a lock file that does not match its project, or AXKIT001): run it by itself to read why.'
        exit 1
    }
    # Outside call, program, dotnet: lists every package MSBuild resolved for every project, direct and transitive.
    $listed = (& dotnet list $solution package --include-transitive --format json 2>$null) -join "`n"
    if ($LASTEXITCODE -ne 0 -or -not $listed.Trim()) {
        Write-Host 'Packages: dotnet list AxKit.sln package could not be run.'
        exit 2
    }
    $report = $listed | ConvertFrom-Json
    $resolvedPackages = New-Object System.Collections.Generic.List[object]
    foreach ($project in @($report.projects)) {
        $name = "$($project.path)".Replace($root + '\', '').Replace('\', '/')
        foreach ($framework in @($project.frameworks)) {
            foreach ($package in @($framework.topLevelPackages) + @($framework.transitivePackages)) {
                if (-not $package) { continue }
                $resolvedPackages.Add([pscustomobject]@{ Id = "$($package.id)"; Version = "$($package.resolvedVersion)"; From = $name })
            }
        }
    }
    Compare-Packages $allowed $resolvedPackages.ToArray() 'the resolved projects' $differences
}

if ($differences.Count -gt 0) {
    $differences | ForEach-Object { Write-Host $_ }
    Write-Host 'Packages: the lock files, the allowed list and what MSBuild resolves must agree: an update is dotnet restore AxKit.sln --force-evaluate, then tools\packages.ps1 -Write, in one commit; a change nobody asked for is put back.'
    exit 1
}
Write-Host "Packages: $($allowed.Count) on the allowed list, the lock files and what was checked agree."
exit 0

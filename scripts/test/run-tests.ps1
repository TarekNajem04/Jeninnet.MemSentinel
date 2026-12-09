#requires -Version 7
<#
.SYNOPSIS
  Runs the test suite project-by-project, skipping Windows-only projects off Windows.
.DESCRIPTION
  `dotnet test` on the whole solution fails on Linux/macOS runners because the
  Desktop test project targets netX-windows (WPF/WinForms cannot execute off
  Windows; its testhost is a Windows binary). This runner discovers every
  *.Tests.csproj under tests/, skips projects whose target framework or
  WPF/WinForms properties are Windows-only when the host is not Windows, and
  runs the rest with identical arguments. Skipped projects are listed so CI logs
  stay explicit. Any executed project failure fails the run.

  Detection is data-driven (target framework / UseWPF / UseWindowsForms), so a
  future platform-specific test project is skipped the same way without edits.
.PARAMETER Configuration
  Build configuration passed to `dotnet test`. Defaults to Release (CI value).
.PARAMETER NoBuild
  Passes --no-build (CI builds once, then tests the binaries).
.PARAMETER NoRestore
  Passes --no-restore.
.PARAMETER Settings
  Optional .runsettings path (coverage.opencover.runsettings in SonarCloud,
  coverage.runsettings in the CI coverage leg). Omitted for plain runs.
.PARAMETER Collect
  Optional data collector (CI uses 'XPlat Code Coverage').
.PARAMETER Trx
  Emits one uniquely named .trx log per executed project into ResultsDirectory.
.PARAMETER BlameHangTimeout
  Optional hang guard passed as --blame-hang-timeout (for example '5m').
.PARAMETER ResultsDirectory
  Directory for trx logs and coverage output. Defaults to TestResults.
.PARAMETER ExcludeWindowsOnly
  Forces Windows-only projects to be skipped even on Windows, reproducing the
  Linux/macOS CI legs from a Windows machine.
.PARAMETER RepositoryRoot
  Repository root. Defaults to two levels above this script.
.EXAMPLE
  pwsh scripts/test/run-tests.ps1 -Configuration Release
.EXAMPLE
  pwsh scripts/test/run-tests.ps1 -Configuration Release -NoBuild -Settings tests/coverage.runsettings -Collect 'XPlat Code Coverage' -Trx -ResultsDirectory TestResults/ubuntu-latest
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [switch]$NoBuild,
    [switch]$NoRestore,
    [string]$Settings = '',
    [string]$Collect = '',
    [switch]$Trx,
    [string]$BlameHangTimeout = '',
    [string]$ResultsDirectory = 'TestResults',
    [switch]$ExcludeWindowsOnly,
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Test-IsWindowsOnlyProject {
    param([string]$ProjectPath)

    $text = [System.IO.File]::ReadAllText($ProjectPath)
    $reasons = [System.Collections.Generic.List[string]]::new()

    $tfmMatch = [regex]::Match($text, '<TargetFrameworks?>([^<]*)</TargetFrameworks?>')
    if($tfmMatch.Success -and $tfmMatch.Groups[1].Value -match '-windows') {
        $reasons.Add('targets ' + $tfmMatch.Groups[1].Value.Trim())
    }

    foreach($prop in @('UseWPF', 'UseWindowsForms')) {
        if($text -match ('<' + $prop + '>\s*true\s*</' + $prop + '>')) {
            $reasons.Add($prop + ' enabled')
        }
    }

    # Return the list itself (,-wrapped): an empty list would otherwise
    # enumerate to $null at the call site and break StrictMode .Count access.
    return ,$reasons
}

$testsRoot = Join-Path $RepositoryRoot 'tests'
$projects = Get-ChildItem -LiteralPath $testsRoot -Recurse -File -Filter '*.Tests.csproj' |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
    Sort-Object FullName

if($projects.Count -eq 0) {
    throw "No test projects found under $testsRoot."
}

$skipWindowsOnly = (-not $IsWindows) -or $ExcludeWindowsOnly
$failed = [System.Collections.Generic.List[string]]::new()
$passed = 0
$skipped = 0

foreach($project in $projects) {
    $reasons = Test-IsWindowsOnlyProject -ProjectPath $project.FullName
    if($reasons.Count -gt 0 -and $skipWindowsOnly) {
        $skipped++
        Write-Host ("SKIP " + $project.Name + ' (Windows-only: ' + ($reasons -join '; ') + ')')
        continue
    }

    $dotnetArgs = @('test', $project.FullName, '--configuration', $Configuration)
    if($NoBuild) { $dotnetArgs += '--no-build' }
    if($NoRestore) { $dotnetArgs += '--no-restore' }
    if($Settings -ne '') { $dotnetArgs += @('--settings', $Settings) }
    if($Collect -ne '') { $dotnetArgs += @('--collect', $Collect) }
    if($Trx) { $dotnetArgs += @('--logger', ('trx;LogFileName=' + [System.IO.Path]::GetFileNameWithoutExtension($project.Name) + '.trx')) }
    if($BlameHangTimeout -ne '') { $dotnetArgs += @('--blame-hang-timeout', $BlameHangTimeout) }
    $dotnetArgs += @('--results-directory', $ResultsDirectory)

    Write-Host ('RUN  dotnet ' + ($dotnetArgs -join ' '))
    & dotnet $dotnetArgs
    if($LASTEXITCODE -ne 0) {
        $failed.Add($project.Name)
        Write-Host ('FAIL ' + $project.Name + " (exit $LASTEXITCODE)")
    }
    else {
        $passed++
        Write-Host ('PASS ' + $project.Name)
    }
}

Write-Host "----------------------------------------"
Write-Host "Passed: $passed  Skipped: $skipped  Failed: $($failed.Count)  Total: $($projects.Count)"
if($failed.Count -gt 0) {
    Write-Host ('Failures: ' + ($failed -join ', '))
    exit 1
}

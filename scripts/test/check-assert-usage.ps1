#requires -Version 7
<#
.SYNOPSIS
  Verifies that no test file uses assertion APIs outside Jeninnet.Assertions.
.DESCRIPTION
  Scans tests/**/*.cs for textual occurrences of `Assert.` (MSTest static asserts,
  CollectionAssert, StringAssert, or any other foreign assertion API). Every match
  fails the check: tests must use only Should() from our Jeninnet.Assertions library.
  MSTest remains the runner (attributes, TestContext, test host); it must not be used
  for assertions. Analyzer tests are excluded because they embed C# snippets as analyzer
  inputs, not assertions executed by the test runner.
.PARAMETER RepositoryRoot
  Repository root. Defaults to two levels above this script.
.EXAMPLE
  pwsh scripts/test/check-assert-usage.ps1
#>
[CmdletBinding()]
param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$excludedPathPatterns = @(
    '[\\/](bin|obj)[\\/]',
    '[\\/]Jeninnet\.MemSentinel\.Analyzers\.Tests[\\/]'
)

$failures = [System.Collections.Generic.List[string]]::new()
$scanned = 0

$testsRoot = Join-Path $RepositoryRoot 'tests'
if(Test-Path -LiteralPath $testsRoot) {
    foreach($file in Get-ChildItem -LiteralPath $testsRoot -Recurse -File -Filter '*.cs') {
        $relative = [System.IO.Path]::GetRelativePath($RepositoryRoot, $file.FullName).Replace('\', '/')
        if($excludedPathPatterns | Where-Object { $relative -match $_ }) {
            continue
        }

        $scanned++
        $text = [System.IO.File]::ReadAllText($file.FullName)
        $count = [regex]::Matches($text, '\bAssert\.').Count
        if($count -gt 0) {
            $failures.Add("$relative ($count call(s)). Use Should() from Jeninnet.Assertions.")
        }
    }
}

if($failures.Count -gt 0) {
    foreach($failure in $failures) {
        Write-Host "FAIL: $failure"
    }

    Write-Host "ERROR: Foreign assertion usage check failed with $($failures.Count) file(s)."
    exit 1
}

Write-Host "Assertion policy OK: $scanned file(s) scanned, no Assert. usage outside Jeninnet.Assertions."
exit 0

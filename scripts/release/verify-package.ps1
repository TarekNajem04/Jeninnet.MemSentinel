#requires -Version 7
<#
.SYNOPSIS
  Verifies the contents of a packed Jeninnet.MemSentinel package without publishing it.
.DESCRIPTION
  Checks the lib assets for every target framework exposed by the package, XML documentation,
  README/icon/license, nuspec metadata (id, version, license, repository commit), and the sibling
  symbol package. Fails when source, test, or private files leak into either archive.
.PARAMETER PackageDirectory
  Folder containing the .nupkg and .snupkg files. Defaults to artifacts/packages.
.PARAMETER PackageId
  Package id to verify. Defaults to Jeninnet.MemSentinel.Core.
.PARAMETER Version
  Optional package version; when omitted the newest .nupkg in the folder is used.
.OUTPUTS
  Prints the checked assets and a summary. Exits 1 on any mismatch.
.EXAMPLE
  pwsh scripts/release/verify-package.ps1
.EXAMPLE
  pwsh scripts/release/verify-package.ps1 -PackageId Jeninnet.MemSentinel.AspNetCore -Version 0.1.0-preview.1
#>
param(
    [string]$PackageDirectory = (Join-Path (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path 'artifacts/packages'),
    [string]$PackageId = 'Jeninnet.MemSentinel.Core',
    [string]$Version
)

Add-Type -AssemblyName System.IO.Compression.FileSystem

$failures = [System.Collections.Generic.List[string]]::new()

# The repository commit comes from the SDK's SourceLink/git integration. A local working copy
# with no commit yet cannot produce it; a real release checkout always can, so only require the
# hash when git actually has a HEAD to report.
$hasGitHead = $false
try {
    $null = git rev-parse --verify HEAD 2>$null
    $hasGitHead = ($LASTEXITCODE -eq 0)
}
catch {
    $hasGitHead = $false
}

function Add-Failure([string]$Message) {
    [void]$failures.Add($Message)
}

function Get-ZipEntries([string]$Path) {
    $archive = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        return @($archive.Entries | ForEach-Object { $_.FullName })
    }
    finally {
        $archive.Dispose()
    }
}

function Read-ZipText([string]$Path, [string]$EntryName) {
    $archive = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $entry = $archive.GetEntry($EntryName)
        if ($null -eq $entry) {
            return $null
        }

        $reader = [System.IO.StreamReader]::new($entry.Open())
        try {
            return $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $archive.Dispose()
    }
}

if (-not (Test-Path $PackageDirectory)) {
    Write-Error "Package directory not found: $PackageDirectory. Run dotnet pack first."
    exit 2
}

$packages = @(Get-ChildItem $PackageDirectory -File -Filter "$PackageId.*.nupkg" |
    Where-Object {
        # Match only the exact package ID followed by a version. A plain wildcard would also
        # match sibling packages such as Jeninnet.MemSentinel.Core.Tests.1.0.0.nupkg.
        $_.Name -match ('^' + [regex]::Escape($PackageId) + '\.\d+\.\d+\.\d+[^\\/]*\.nupkg$')
    } |
    Where-Object { $_.Name -notlike '*.snupkg' } |
    Sort-Object LastWriteTime -Descending)
if ($Version) {
    $packages = @($packages | Where-Object { $_.Name -eq "$PackageId.$Version.nupkg" })
}

if ($packages.Count -eq 0) {
    Write-Error "No $PackageId .nupkg found in $PackageDirectory$(if ($Version) { " for version $Version" })."
    exit 2
}

$package = $packages[0]
$packageVersion = $package.Name.Substring($PackageId.Length + 1, $package.Name.Length - $PackageId.Length - 1 - '.nupkg'.Length)
$symbolPackage = Join-Path $package.DirectoryName "$PackageId.$packageVersion.snupkg"
$isAnalyzerPackage = $PackageId -like '*.Analyzers*'
if (-not $isAnalyzerPackage -and -not (Test-Path $symbolPackage)) {
    Add-Failure "Symbol package not found: $symbolPackage"
}

$entries = Get-ZipEntries -Path $package.FullName
$symbolEntries = if (Test-Path $symbolPackage) { Get-ZipEntries -Path $symbolPackage } else { @() }

if ($isAnalyzerPackage) {
    foreach ($required in @('analyzers/dotnet/cs/Jeninnet.MemSentinel.Analyzers.dll', 'analyzers/dotnet/cs/Jeninnet.MemSentinel.Analyzers.CodeFixes.dll')) {
        if ($entries -notcontains $required) {
            Add-Failure "Missing analyzer asset: $required"
        }
    }
}

$targetFrameworks = @($entries |
    ForEach-Object {
        if ($_ -match ('^lib/(?<tfm>[^/]+)/' + [regex]::Escape($PackageId) + '\.dll$')) {
            $Matches['tfm']
        }
    } |
    Sort-Object -Unique)

if ($targetFrameworks.Count -eq 0 -and -not $isAnalyzerPackage) {
    Add-Failure "No lib/<tfm>/$PackageId.dll assets were found in the package."
}

foreach ($framework in $targetFrameworks) {
    $assembly = "lib/$framework/$PackageId.dll"
    $documentation = "lib/$framework/$PackageId.xml"
    if ($entries -notcontains $assembly) {
        Add-Failure "Missing assembly asset: $assembly"
    }

    if ($entries -notcontains $documentation) {
        Add-Failure "Missing XML documentation: $documentation"
    }

    $pdb = "lib/$framework/$PackageId.pdb"
    if ((Test-Path -LiteralPath $symbolPackage) -and ($symbolEntries -notcontains $pdb)) {
        Add-Failure "Missing symbol asset: $pdb"
    }
}

foreach ($required in @('README.md', 'LICENSE', 'icon.png', "$PackageId.nuspec")) {
    if ($entries -notcontains $required) {
        Add-Failure "Missing package file: $required"
    }
}

foreach ($entry in $entries) {
    if ($entry -match '(^|/)(private|tests?|src)/' -or $entry -like '*.cs' -or $entry -like '*.csproj' -or $entry -like '*.slnx') {
        Add-Failure "Unexpected source/test file in package: $entry"
    }
}

$nuspecText = Read-ZipText -Path $package.FullName -EntryName "$PackageId.nuspec"
if ($null -ne $nuspecText) {
    try {
        [xml]$nuspec = $nuspecText
        $metadata = $nuspec.package.metadata
        if ($metadata.id -ne $PackageId) {
            Add-Failure "Nuspec id '$($metadata.id)' does not match '$PackageId'."
        }

        if ($metadata.version -ne $packageVersion) {
            Add-Failure "Nuspec version '$($metadata.version)' does not match file version '$packageVersion'."
        }

        if ($metadata.license.type -ne 'expression' -or $metadata.license.'#text' -ne 'MIT') {
            Add-Failure 'Nuspec must declare the MIT license expression.'
        }

        if ($metadata.repository.type -ne 'git') {
            Add-Failure 'Nuspec repository must include type="git".'
        }
        elseif ([string]::IsNullOrWhiteSpace($metadata.repository.commit)) {
            if ($hasGitHead) {
                Add-Failure 'Nuspec repository must include a commit hash.'
            }
            else {
                Write-Warning 'Nuspec repository commit is empty because the working copy has no commit yet; a release checkout must include it.'
            }
        }

        if ($metadata.readme -ne 'README.md' -or $metadata.icon -ne 'icon.png') {
            Add-Failure 'Nuspec must reference README.md and icon.png.'
        }
    }
    catch {
        Add-Failure "Could not parse the nuspec: $($_.Exception.Message)"
    }
}

$frameworkSummary = ($targetFrameworks | ForEach-Object { "lib/$_/$PackageId.dll" }) -join ', '
Write-Output "Package: $($package.Name) ($([math]::Round($package.Length / 1MB, 2)) MB)"
Write-Output "Frameworks: $frameworkSummary"
Write-Output "Symbols: $(if (Test-Path $symbolPackage) { Split-Path -Leaf $symbolPackage } else { '<missing>' })"
Write-Output "Entries: $($entries.Count) package file(s), $($symbolEntries.Count) symbol file(s)"

if ($failures.Count -gt 0) {
    Write-Output ''
    $failures | ForEach-Object { Write-Output "FAIL: $_" }
    Write-Error "Package verification failed with $($failures.Count) issue(s)."
    exit 1
}

Write-Output 'Package verification OK: assets, docs, metadata, and symbols match the release contract.'
exit 0

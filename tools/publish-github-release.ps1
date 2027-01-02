<#
.SYNOPSIS
Publishes verified Native Compiler Platform release distributions to a GitHub Release.

.DESCRIPTION
Runs tools\Checks\check-distributions.ps1 -VerifyHashes across all six host distributions before
creating/updating the GitHub Release or uploading any asset. Never uploads unchecked executables.

.EXAMPLE
.\tools\publish-github-release.ps1 -Tag v0.1.0-preview.1 -InstallersDir "$env:OPTIMAX_PUBLISH_DRIVE\Software\DevTools" -Clobber
.\tools\publish-github-release.ps1 -Tag v0.1.0-preview.1 -InstallersDir installers -DryRun
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$Tag,
    [string]$Repo = 'optimax/NativeCompilerPlatform',
    [string]$InstallersDir = '',
    [string]$Title = '',
    [string]$NotesFile = '',
    [switch]$Prerelease,
    [switch]$Clobber,
    [string]$GhPath = '',
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if ($InstallersDir -eq '') {
    $InstallersDir = Join-Path $root 'installers'
} elseif (-not [IO.Path]::IsPathRooted($InstallersDir)) {
    $InstallersDir = Join-Path $root $InstallersDir
}

if (-not (Test-Path -LiteralPath $InstallersDir -PathType Container)) {
    throw "Installers directory not found: $InstallersDir"
}

$checkScript = Join-Path $root 'tools\Checks\check-distributions.ps1'
if (-not (Test-Path -LiteralPath $checkScript -PathType Leaf)) {
    throw "Pre-deployment distribution check script not found: $checkScript"
}

Write-Output "Running mandatory pre-deployment distribution check on $InstallersDir..."
& powershell -NoProfile -ExecutionPolicy Bypass -File $checkScript -InstallersDir $InstallersDir -VerifyHashes
if ($LASTEXITCODE -ne 0) {
    throw "Pre-deployment distribution check failed (exit $LASTEXITCODE). GitHub release upload aborted."
}

$assets = @(Get-ChildItem -LiteralPath $InstallersDir -File | Where-Object {
    ($_.Name -like 'ncp-dist*' -and $_.Extension -ne '.wsb') -or $_.Name -eq 'SHA256SUMS.txt'
} | Sort-Object Name)

if ($assets.Count -ne 21) {
    throw "Expected 21 release assets (20 packages + SHA256SUMS.txt), found $($assets.Count) in $InstallersDir."
}

if ($DryRun) {
    Write-Output "DryRun: pre-deployment check passed. Would publish $($assets.Count) assets to $Repo release $Tag."
    foreach ($a in $assets) { Write-Output "  $($a.Name)" }
    exit 0
}

if ($GhPath -eq '') {
    $cmd = Get-Command gh -ErrorAction SilentlyContinue
    if ($cmd) {
        $GhPath = $cmd.Source
    } else {
        $pluginGh = Join-Path $env:USERPROFILE '.gemini\config\plugins\github\skills\github\scripts\gh.cmd'
        if (Test-Path -LiteralPath $pluginGh -PathType Leaf) {
            $GhPath = $pluginGh
        }
    }
}
if (-not $GhPath -or -not (Test-Path -LiteralPath $GhPath -PathType Leaf)) {
    throw 'GitHub CLI (gh) not found. Install gh on PATH or pass -GhPath.'
}

if ($NotesFile -ne '' -and -not [IO.Path]::IsPathRooted($NotesFile)) {
    $NotesFile = Join-Path $root $NotesFile
}

& $GhPath release view $Tag --repo $Repo *> $null
$releaseExists = ($LASTEXITCODE -eq 0)

if (-not $releaseExists) {
    $createArgs = @('release', 'create', $Tag, '--repo', $Repo)
    if ($Title -ne '') { $createArgs += @('--title', $Title) }
    if ($NotesFile -ne '') { $createArgs += @('--notes-file', $NotesFile) }
    if ($Prerelease) { $createArgs += '--prerelease' }
    Write-Output "Creating GitHub release $Tag in $Repo..."
    & $GhPath @createArgs
    if ($LASTEXITCODE -ne 0) {
        throw "gh release create failed (exit $LASTEXITCODE)."
    }
} elseif ($Title -ne '' -or $NotesFile -ne '') {
    $editArgs = @('release', 'edit', $Tag, '--repo', $Repo)
    if ($Title -ne '') { $editArgs += @('--title', $Title) }
    if ($NotesFile -ne '') { $editArgs += @('--notes-file', $NotesFile) }
    Write-Output "Updating GitHub release metadata for $Tag in $Repo..."
    & $GhPath @editArgs
    if ($LASTEXITCODE -ne 0) {
        throw "gh release edit failed (exit $LASTEXITCODE)."
    }
}

$uploadArgs = @('release', 'upload', $Tag, '--repo', $Repo)
if ($Clobber) { $uploadArgs += '--clobber' }
foreach ($a in $assets) { $uploadArgs += $a.FullName }

Write-Output "Uploading $($assets.Count) verified release assets to $Repo ($Tag)..."
& $GhPath @uploadArgs
if ($LASTEXITCODE -ne 0) {
    throw "gh release upload failed (exit $LASTEXITCODE)."
}

Write-Output "Published $($assets.Count) verified release assets to $Repo ($Tag)."

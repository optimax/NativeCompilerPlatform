<#
.SYNOPSIS
Pre-deployment verification check for all six Native Compiler Platform host distributions.

.DESCRIPTION
Verifies that a release directory contains all six host distributions (win-x64, win-arm64,
linux-x64, linux-arm64, macos-arm64, macos-x64), all 20 expected installer/archive/symbol
packages, SHA256SUMS.txt covering every package, and that every distribution archive contains
the three native compilers (ncs, npas, ncp), shared platform/core libraries, and License.txt.

Pass -VerifyHashes to also recompute and check every SHA-256 hash in SHA256SUMS.txt.
Pass -Platforms to check a specific subset (for single-host staging such as build.bat); when
omitted, all six distributions are required.
Pass -SkipChecksums only for single-host staging flows that do not generate SHA256SUMS.txt.

.EXAMPLE
.\tools\Checks\check-distributions.ps1 -InstallersDir installers -VerifyHashes
.\tools\Checks\check-distributions.ps1 -InstallersDir O:\www\nativecompiler.org\downloads -VerifyHashes
.\tools\Checks\check-distributions.ps1 -InstallersDir installers -Platforms win-x64 -SkipChecksums
#>
param(
    [string]$InstallersDir = '',
    [string[]]$Platforms = @(),
    [switch]$VerifyHashes,
    [switch]$SkipChecksums
)

$ErrorActionPreference = 'Stop'
if ($SkipChecksums -and $VerifyHashes) {
    Write-Output 'FAIL: -SkipChecksums cannot be combined with -VerifyHashes.'
    exit 1
}

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if ($InstallersDir -eq '') {
    $InstallersDir = Join-Path $root 'installers'
} elseif (-not [IO.Path]::IsPathRooted($InstallersDir)) {
    $InstallersDir = Join-Path $root $InstallersDir
}

if (-not (Test-Path -LiteralPath $InstallersDir -PathType Container)) {
    Write-Output "FAIL: Installers directory not found: $InstallersDir"
    exit 1
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$winTar = Join-Path $env:SystemRoot 'System32\tar.exe'

$distributions = @(
    @{
        Name     = 'win-x64'
        Archive  = 'ncp-dist.zip'
        Packages = @('ncp-dist.zip', 'ncp-dist.msi', 'ncp-dist-symbols.zip')
        Required = @(
            'bin/ncs.exe',
            'bin/npas.exe',
            'bin/ncp.exe',
            'bin/NativeCore.dll',
            'bin/NativeCompiler.Platform.dll',
            'bin/win-x86/NativeCore.nlib',
            'License.txt'
        )
    },
    @{
        Name     = 'win-arm64'
        Archive  = 'ncp-dist-win-arm64.zip'
        Packages = @('ncp-dist-win-arm64.zip', 'ncp-dist-win-arm64.msi', 'ncp-dist-win-arm64-symbols.zip')
        Required = @(
            'bin/ncs.exe',
            'bin/npas.exe',
            'bin/ncp.exe',
            'bin/NativeCore.dll',
            'bin/NativeCompiler.Platform.dll',
            'License.txt'
        )
    },
    @{
        Name     = 'linux-x64'
        Archive  = 'ncp-dist-linux-x64.tar.gz'
        Packages = @('ncp-dist-linux-x64.tar.gz', 'ncp-dist-linux-x64.deb', 'ncp-dist-linux-x64.rpm', 'ncp-dist-linux-x64-symbols.tar.gz')
        Required = @(
            'bin/ncs',
            'bin/npas',
            'bin/ncp',
            'bin/libNativeCore.so',
            'bin/libNativeCompiler.Platform.so',
            'License.txt'
        )
    },
    @{
        Name     = 'linux-arm64'
        Archive  = 'ncp-dist-linux-arm64.tar.gz'
        Packages = @('ncp-dist-linux-arm64.tar.gz', 'ncp-dist-linux-arm64.deb', 'ncp-dist-linux-arm64.rpm', 'ncp-dist-linux-arm64-symbols.tar.gz')
        Required = @(
            'bin/ncs',
            'bin/npas',
            'bin/ncp',
            'bin/libNativeCore.so',
            'bin/libNativeCompiler.Platform.so',
            'License.txt'
        )
    },
    @{
        Name     = 'macos-arm64'
        Archive  = 'ncp-dist-macos-arm64.tar.gz'
        Packages = @('ncp-dist-macos-arm64.tar.gz', 'ncp-dist-macos-arm64.pkg', 'ncp-dist-macos-arm64-symbols.tar.gz')
        Required = @(
            'bin/ncs',
            'bin/npas',
            'bin/ncp',
            'bin/libNativeCore.dylib',
            'bin/libNativeCompiler.Platform.dylib',
            'License.txt'
        )
    },
    @{
        Name     = 'macos-x64'
        Archive  = 'ncp-dist-macos-x64.tar.gz'
        Packages = @('ncp-dist-macos-x64.tar.gz', 'ncp-dist-macos-x64.pkg', 'ncp-dist-macos-x64-symbols.tar.gz')
        Required = @(
            'bin/ncs',
            'bin/npas',
            'bin/ncp',
            'bin/libNativeCore.dylib',
            'bin/libNativeCompiler.Platform.dylib',
            'License.txt'
        )
    }
)

function Get-ArchiveRelativePaths([string]$ArchivePath) {
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    if ($ArchivePath -like '*.zip') {
        $zip = [IO.Compression.ZipFile]::OpenRead($ArchivePath)
        try {
            foreach ($entry in $zip.Entries) {
                $norm = $entry.FullName.Replace('\', '/').TrimStart('./')
                $slash = $norm.IndexOf('/')
                if ($slash -ge 0 -and $slash + 1 -lt $norm.Length) {
                    [void]$set.Add($norm.Substring($slash + 1))
                }
                [void]$set.Add($norm)
            }
        } finally {
            $zip.Dispose()
        }
    } elseif ($ArchivePath -like '*.tar.gz') {
        if (-not (Test-Path -LiteralPath $winTar)) {
            throw "Windows tar.exe not found at $winTar"
        }
        $lines = & $winTar -tzf $ArchivePath 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "tar -tzf failed for $ArchivePath (exit $LASTEXITCODE): $lines"
        }
        foreach ($line in $lines) {
            $norm = ([string]$line).Replace('\', '/').Trim().TrimStart('./')
            if ($norm.Length -eq 0) { continue }
            $slash = $norm.IndexOf('/')
            if ($slash -ge 0 -and $slash + 1 -lt $norm.Length) {
                [void]$set.Add($norm.Substring($slash + 1))
            }
            [void]$set.Add($norm)
        }
    } else {
        throw "Unsupported archive format: $ArchivePath"
    }
    return $set
}

$validPlatforms = @($distributions | ForEach-Object { $_.Name })
$selectedNames = @()
foreach ($entry in $Platforms) {
    foreach ($part in ($entry -split ',')) {
        $p = $part.Trim().ToLowerInvariant()
        if ($p.Length -gt 0) {
            if ($validPlatforms -notcontains $p) {
                Write-Output "FAIL: unsupported platform '$p'. Expected one of: $($validPlatforms -join ', ')"
                exit 1
            }
            if ($selectedNames -notcontains $p) { $selectedNames += $p }
        }
    }
}
if ($selectedNames.Count -eq 0) {
    $selectedNames = $validPlatforms
}
$selectedDistributions = @($distributions | Where-Object { $selectedNames -contains $_.Name })

$failures = New-Object 'System.Collections.Generic.List[string]'
$distPresent = 0
$expectedPackages = New-Object 'System.Collections.Generic.List[string]'

Write-Output "Checking $($selectedDistributions.Count) Native Compiler Platform distribution(s) in: $InstallersDir"

foreach ($dist in $selectedDistributions) {
    $name = $dist.Name
    $distOk = $true
    $missingPkgs = @()
    foreach ($pkg in $dist.Packages) {
        $expectedPackages.Add($pkg)
        $pkgPath = Join-Path $InstallersDir $pkg
        if (-not (Test-Path -LiteralPath $pkgPath -PathType Leaf)) {
            $missingPkgs += $pkg
            $failures.Add("[$name] missing package: $pkg")
            $distOk = $false
        } elseif ((Get-Item -LiteralPath $pkgPath).Length -le 0) {
            $failures.Add("[$name] empty package: $pkg")
            $distOk = $false
        }
    }

    $archivePath = Join-Path $InstallersDir $dist.Archive
    $missingEntries = @()
    if (Test-Path -LiteralPath $archivePath -PathType Leaf) {
        $distPresent++
        $entries = Get-ArchiveRelativePaths -ArchivePath $archivePath
        foreach ($req in $dist.Required) {
            if (-not $entries.Contains($req)) {
                $missingEntries += $req
                $failures.Add("[$name] $($dist.Archive) missing required entry: $req")
                $distOk = $false
            }
        }
    }

    if ($distOk) {
        Write-Output "  PASS [$name] ($($dist.Packages.Count) packages; ncs, npas, ncp, runtime, License.txt present)"
    } else {
        $detail = @()
        if ($missingPkgs.Count -gt 0) { $detail += "missing packages: $($missingPkgs -join ', ')" }
        if ($missingEntries.Count -gt 0) { $detail += "missing in $($dist.Archive): $($missingEntries -join ', ')" }
        Write-Output "  FAIL [$name] ($($detail -join '; '))"
    }
}

if ($distPresent -ne $selectedDistributions.Count) {
    $failures.Add("Expected $($selectedDistributions.Count) distribution(s), found $distPresent")
}

# Verify SHA256SUMS.txt exists and covers all expected packages unless -SkipChecksums is set.
if (-not $SkipChecksums) {
    $sumsPath = Join-Path $InstallersDir 'SHA256SUMS.txt'
    $sumMap = @{}
    if (-not (Test-Path -LiteralPath $sumsPath -PathType Leaf)) {
        $failures.Add('Missing SHA256SUMS.txt')
        Write-Output '  FAIL [SHA256SUMS.txt] missing'
    } else {
        foreach ($line in (Get-Content -LiteralPath $sumsPath)) {
            if ($line -match '^([0-9a-fA-F]{64})\s+(.+)$') {
                $sumMap[$Matches[2].Trim()] = $Matches[1].ToLowerInvariant()
            }
        }
        $missingSums = @()
        foreach ($pkg in $expectedPackages) {
            if (-not $sumMap.ContainsKey($pkg)) {
                $missingSums += $pkg
                $failures.Add("[SHA256SUMS.txt] missing checksum entry for $pkg")
            }
        }
        if ($missingSums.Count -eq 0) {
            Write-Output "  PASS [SHA256SUMS.txt] covers all $($expectedPackages.Count) expected package(s)"
        } else {
            Write-Output "  FAIL [SHA256SUMS.txt] missing entries: $($missingSums -join ', ')"
        }

        if ($VerifyHashes -and $sumMap.Count -gt 0) {
            $hashOk = 0
            $hashBad = 0
            foreach ($entry in ($sumMap.GetEnumerator() | Sort-Object Name)) {
                $p = Join-Path $InstallersDir $entry.Key
                if (-not (Test-Path -LiteralPath $p -PathType Leaf)) {
                    $failures.Add("[SHA256] file listed in SHA256SUMS.txt not found: $($entry.Key)")
                    $hashBad++
                    continue
                }
                $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash.ToLowerInvariant()
                if ($actual -eq $entry.Value) {
                    $hashOk++
                } else {
                    $failures.Add("[SHA256] mismatch for $($entry.Key): expected $($entry.Value), actual $actual")
                    $hashBad++
                }
            }
            if ($hashBad -eq 0) {
                Write-Output "  PASS [SHA256] verified $hashOk/$($sumMap.Count) file hashes"
            } else {
                Write-Output "  FAIL [SHA256] $hashOk OK, $hashBad FAILED"
            }
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Output "FAIL: pre-deployment distribution check failed ($($failures.Count) issue(s) across $distPresent/$($selectedDistributions.Count) distribution(s))."
    exit 1
}

$sumNote = if ($SkipChecksums) { 'checksums skipped' } else { '+ SHA256SUMS.txt' }
Write-Output "PASS: all $($selectedDistributions.Count) distribution(s) ($($expectedPackages.Count) packages $sumNote) contain ncs, npas, and ncp."
exit 0

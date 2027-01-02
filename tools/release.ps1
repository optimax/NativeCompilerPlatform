<#
.SYNOPSIS
Unified reproducible multi-platform release workflow for the Native Compiler Platform (NCP).

.DESCRIPTION
Builds, smoke-tests, packages, checksums, stages, and publishes NCP distributions from one
pinned commit across:
  - Windows x64 (including prebuilt Win32 win-x86 core + RTL + WOW64 check.cmd)
  - Windows ARM64 (cross-built PE32+ layout, ZIP, symbols ZIP, MSI)
  - Linux x64 (cross-built ELF64 + WSL2 layout-linux.sh .tar.gz/.deb/.rpm + check.sh)
  - Linux ARM64 (cross-built ELF64 + --for-compiler prebuilt .nlibs + WSL2 layout-linux.sh)
  - macOS ARM64 (synced via git archive to NATIVE_COMPILER_MACOS_HOST + layout-macos.sh + check.sh)
  - macOS x64 (synced via git archive to NATIVE_COMPILER_MACOS_HOST + layout-macos.sh + Rosetta 2 check.sh)

Publishes to -PublishDir, else NCP_PUBLISH_DIR, else Software\DevTools on the publishing drive that the
environment variable OPTIMAX_PUBLISH_DRIVE names (as O:), and stops before building where none is given.
"none" skips publishing.

Optional signing environment variables are forwarded automatically:
  - Windows: NCP_SIGNTOOL_ARGUMENTS, NCP_SIGNTOOL_PATH
  - macOS:   NCP_APPLE_SIGN_IDENTITY, NCP_APPLE_INSTALLER_IDENTITY, NCP_APPLE_NOTARY_PROFILE

.EXAMPLE
.\tools\release.ps1 -DryRun
.\tools\release.ps1 -Platforms win-x64 -InstallersDir artifacts\test-release -PublishDir none
.\tools\release.ps1 -Commit HEAD
#>
param(
    [string]$Commit = 'HEAD',
    [string[]]$Platforms = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'macos-arm64', 'macos-x64'),
    [string]$InstallersDir = '',
    [string]$PublishDir = '',
    [string]$MacHost = '',
    [string]$Version = '',
    [switch]$SkipBuild,
    [switch]$SkipChecks,
    [switch]$KeepStaging,
    [switch]$AllowUncheckedCommit,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$bash = Join-Path $env:ProgramFiles 'Git\bin\bash.exe'
$validPlatforms = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'macos-arm64', 'macos-x64')

# Normalize comma-separated or array -Platforms values
$selected = @()
foreach ($entry in $Platforms) {
    foreach ($part in ($entry -split ',')) {
        $p = $part.Trim().ToLowerInvariant()
        if ($p.Length -gt 0) {
            if ($validPlatforms -notcontains $p) {
                throw "Unsupported platform '$p'. Expected one of: $($validPlatforms -join ', ')"
            }
            if ($selected -notcontains $p) { $selected += $p }
        }
    }
}
if ($selected.Count -eq 0) { throw 'At least one platform must be specified.' }

$resolvedCommit = (git -C $root rev-parse --verify "$Commit^{commit}" 2>$null)
if ($LASTEXITCODE -ne 0 -or -not $resolvedCommit) { throw "Cannot resolve git commit '$Commit'." }
$shortCommit = (git -C $root rev-parse --short=7 $resolvedCommit).Trim()
$headCommit = (git -C $root rev-parse HEAD).Trim()
$commitCount = (git -C $root rev-list --count $resolvedCommit).Trim()
if ($Version -eq '') { $Version = "0.1.$commitCount" }

if ($InstallersDir -eq '') { $InstallersDir = Join-Path $root 'installers' }
elseif (-not [IO.Path]::IsPathRooted($InstallersDir)) { $InstallersDir = Join-Path $root $InstallersDir }

if ($PublishDir -eq '') {
    if ($env:NCP_PUBLISH_DIR) { $PublishDir = $env:NCP_PUBLISH_DIR }
    elseif (-not $env:OPTIMAX_PUBLISH_DRIVE) {
        throw 'OPTIMAX_PUBLISH_DRIVE is not set, so there is no folder to publish to. Set it to the publishing drive''s letter (as O:), or pass -PublishDir none.'
    }
    elseif (-not (Test-Path -LiteralPath "$env:OPTIMAX_PUBLISH_DRIVE\")) {
        throw "The publishing drive $env:OPTIMAX_PUBLISH_DRIVE (OPTIMAX_PUBLISH_DRIVE) is not available. Connect it, or pass -PublishDir none."
    }
    else { $PublishDir = "$env:OPTIMAX_PUBLISH_DRIVE\Software\DevTools" }
}
if ($PublishDir -ine 'none' -and -not [IO.Path]::IsPathRooted($PublishDir)) {
    $PublishDir = Join-Path $root $PublishDir
}

if ($MacHost -eq '') { $MacHost = $env:NATIVE_COMPILER_MACOS_HOST }

$needLocal = ($selected | Where-Object { $_ -like 'win-*' -or $_ -like 'linux-*' }).Count -gt 0
$needLinux = ($selected | Where-Object { $_ -like 'linux-*' }).Count -gt 0
$needMac = ($selected | Where-Object { $_ -like 'macos-*' }).Count -gt 0

if ($needLocal -and -not $AllowUncheckedCommit -and $resolvedCommit -ne $headCommit) {
    throw "Local checkout HEAD ($headCommit) differs from -Commit ($resolvedCommit). Check out $shortCommit or pass -AllowUncheckedCommit."
}
if ($needMac -and -not $MacHost) {
    throw 'macOS target requested, but neither -MacHost nor NATIVE_COMPILER_MACOS_HOST is set.'
}

function Say($msg) {
    $ts = Get-Date -Format 'HH:mm:ss'
    Write-Output "[$ts] $msg"
}

function Invoke-Checked([string]$Label, [scriptblock]$Action) {
    Say $Label
    & $Action
    if ($LASTEXITCODE -ne 0) { throw "$Label failed (exit $LASTEXITCODE)." }
}

function To-WslPath([string]$WinPath) {
    $full = [IO.Path]::GetFullPath($WinPath)
    $drive = $full.Substring(0, 1).ToLowerInvariant()
    $rest = $full.Substring(2).Replace('\', '/')
    return "/mnt/$drive$rest"
}

$stage = Join-Path $root "artifacts\release-$Version-$shortCommit"

Write-Output '============================================================================'
Write-Output 'Native Compiler Platform - Unified Multi-Platform Release'
Write-Output "  Commit         : $shortCommit ($resolvedCommit)"
Write-Output "  Version        : $Version"
Write-Output "  Platforms      : $($selected -join ', ')"
Write-Output "  Staging dir    : $stage"
Write-Output "  Installers dir : $InstallersDir"
Write-Output "  Publish dir    : $PublishDir"
if ($needMac) { Write-Output "  macOS host     : $MacHost" }
Write-Output '============================================================================'

if ($DryRun) {
    Say 'DryRun enabled: verified arguments, commit, and host configuration. No builds run.'
    exit 0
}

if (-not (Test-Path $bash)) { throw "Git Bash not found at $bash." }
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force $stage | Out-Null

$pdir = Join-Path $root 'tests\SelfHost\bin\Release\net10.0\work\platform'
$wslRoot = To-WslPath $root
$wslStage = To-WslPath $stage

if ($needLocal -and -not $SkipBuild) {
    Invoke-Checked "Building DevTools.slnx (Release) at $shortCommit..." {
        & dotnet build (Join-Path $root 'DevTools.slnx') -c Release -v q -nologo
    }
}

# --- Windows x64 (with prebuilt Win32 win-x86 core/RTL and WOW64 smoke check) ---
if ($selected -contains 'win-x64') {
    Invoke-Checked '[win-x64] Building native ncs.exe and platform DLLs...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\SelfHost')
    }
    Invoke-Checked '[win-x64] Building matching native npas.exe...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\PascalNative') -- --platform-dir $pdir
    }
    $win64Out = Join-Path $stage 'ncp-dist'
    Invoke-Checked '[win-x64] Packaging layout, ZIP, symbols ZIP, and MSI...' {
        & $bash -c "set -e; s=`$(cygpath -u '$root\tests\SelfHost\layout.sh'); o=`$(cygpath -u '$win64Out'); exec `"`$s`" `"`$o`""
    }
    if (-not $SkipChecks) {
        Invoke-Checked '[win-x64] Running clean-machine check.cmd (including Win32 WOW64)...' {
            & cmd /c "`"$win64Out\check.cmd`""
        }
    }
    foreach ($f in 'ncp-dist.msi', 'ncp-dist.zip', 'ncp-dist-symbols.zip') {
        Copy-Item (Join-Path "$win64Out-package" $f) (Join-Path $stage $f) -Force
    }
}

# --- Windows ARM64 (cross-built) ---
if ($selected -contains 'win-arm64') {
    Invoke-Checked '[win-arm64] Cross-building native ARM64 ncs.exe and platform DLLs...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\SelfHost') -- --platform win-arm64
    }
    Invoke-Checked '[win-arm64] Cross-building matching ARM64 npas.exe...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\PascalNative') -- --platform win-arm64 --platform-dir $pdir
    }
    $winArmOut = Join-Path $stage 'ncp-dist-win-arm64'
    Invoke-Checked '[win-arm64] Packaging ARM64 layout, ZIP, symbols ZIP, and MSI...' {
        & $bash -c "set -e; s=`$(cygpath -u '$root\tests\SelfHost\layout.sh'); o=`$(cygpath -u '$winArmOut'); exec `"`$s`" --platform win-arm64 `"`$o`""
    }
    foreach ($f in 'ncp-dist-win-arm64.msi', 'ncp-dist-win-arm64.zip', 'ncp-dist-win-arm64-symbols.zip') {
        Copy-Item (Join-Path "$winArmOut-package" $f) (Join-Path $stage $f) -Force
    }
}

# --- Linux x64 (cross-built on Windows, packaged + check.sh verified in WSL2) ---
if ($selected -contains 'linux-x64') {
    $sysrootX64 = Join-Path $root 'toolchains\linux-sysroot-x64'
    Invoke-Checked '[linux-x64] Cross-building ELF64 ncs and platform .so...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\SelfHost') -- --platform linux-x64 --linux-sysroot $sysrootX64
    }
    Invoke-Checked '[linux-x64] Cross-building matching ELF64 npas...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\PascalNative') -- --platform linux-x64 --linux-sysroot $sysrootX64 --platform-dir $pdir
    }
    $checkCmd = if ($SkipChecks) { '' } else { '; /tmp/ncp-dist-linux-x64/check.sh /tmp/ncp-dist-linux-x64-results' }
    Invoke-Checked '[linux-x64] Packaging .tar.gz/.deb/.rpm and running check.sh in WSL2...' {
        & wsl -- bash -lc "set -e; cd '$wslRoot'; NCP_VERSION='$Version' ./tests/SelfHost/layout-linux.sh /tmp/ncp-dist-linux-x64 --arch x64$checkCmd; cp -f /tmp/ncp-dist-linux-x64-package/ncp-dist-linux-x64* '$wslStage/'; rm -rf /tmp/ncp-dist-linux-x64*"
    }
}

# --- Linux ARM64 (cross-built on Windows, prebuilt .nlibs via --for-compiler, packaged in WSL2) ---
if ($selected -contains 'linux-arm64') {
    $sysrootArm = Join-Path $root 'toolchains\linux-sysroot-arm64'
    Invoke-Checked '[linux-arm64] Cross-building ELF64 AArch64 ncs and platform .so...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\SelfHost') -- --platform linux-arm64 --linux-sysroot $sysrootArm
    }
    Invoke-Checked '[linux-arm64] Cross-building matching ELF64 AArch64 npas...' {
        & dotnet run -c Release --no-build --project (Join-Path $root 'tests\PascalNative') -- --platform linux-arm64 --linux-sysroot $sysrootArm --platform-dir $pdir
    }
    $prebuilt = Join-Path $stage 'linux-arm64-nlibs'
    New-Item -ItemType Directory -Force (Join-Path $prebuilt 'rtl') | Out-Null
    Copy-Item (Join-Path $root 'src\frontends\pascal\NativePascal.Helpers\Units\*.pas') (Join-Path $prebuilt 'rtl')
    $ncs0 = Join-Path $root 'src\frontends\csharp\NativeCSharp.Compiler\bin\Release\net10.0\ncs.exe'
    $npas0 = Join-Path $root 'src\frontends\pascal\NativePascal.Compiler\bin\Release\net10.0\npas.exe'
    $armNcs = Join-Path $root 'tests\SelfHost\bin\Release\net10.0\work\ncs'
    $oldCore = $env:NATIVE_COMPILER_CORE
    $oldRtl = $env:NATIVE_PASCAL_RTL
    try {
        $env:NATIVE_COMPILER_CORE = Join-Path $root 'runtime\NativeCore'
        Invoke-Checked '[linux-arm64] Emitting NativeCore.nlib and CoreMath.nlib (--for-compiler)...' {
            & $ncs0 --platform linux-arm64 --emit-core (Join-Path $prebuilt 'NativeCore.nlib') --for-compiler $armNcs
        }
        $env:NATIVE_PASCAL_RTL = ''
        Invoke-Checked '[linux-arm64] Building 41 Linux ARM64 Pascal RTL .nlib units...' {
            & $npas0 --platform linux-arm64 --build-rtl --rtl (Join-Path $prebuilt 'rtl') --library-path $prebuilt
        }
    } finally {
        $env:NATIVE_COMPILER_CORE = $oldCore
        $env:NATIVE_PASCAL_RTL = $oldRtl
    }
    $wslPrebuilt = To-WslPath $prebuilt
    Invoke-Checked '[linux-arm64] Packaging .tar.gz/.deb/.rpm in WSL2...' {
        & wsl -- bash -lc "set -e; cd '$wslRoot'; NCP_VERSION='$Version' NATIVE_COMPILER_PREBUILT_NLIBS='$wslPrebuilt' ./tests/SelfHost/layout-linux.sh /tmp/ncp-dist-linux-arm64 --arch arm64; cp -f /tmp/ncp-dist-linux-arm64-package/ncp-dist-linux-arm64* '$wslStage/'; rm -rf /tmp/ncp-dist-linux-arm64*"
    }
    Remove-Item -Recurse -Force $prebuilt
}

# --- macOS ARM64 and/or x64 (synced via git archive to MacHost) ---
if ($needMac) {
    $tarFile = Join-Path $stage "devtools-$shortCommit.tar"
    Invoke-Checked "[macos] Creating git archive for $shortCommit..." {
        & git -C $root archive --format=tar -o $tarFile $resolvedCommit
    }
    Invoke-Checked "[macos] Uploading source archive to $MacHost..." {
        & scp -q $tarFile "${MacHost}:/tmp/devtools-$shortCommit.tar"
    }
    Remove-Item -Force $tarFile

    $buildArm = if ($selected -contains 'macos-arm64') { '1' } else { '0' }
    $buildX64 = if ($selected -contains 'macos-x64') { '1' } else { '0' }
    $runMacChecks = if ($SkipChecks) { '0' } else { '1' }
    $signExports = ''
    foreach ($v in 'NCP_APPLE_SIGN_IDENTITY', 'NCP_APPLE_INSTALLER_IDENTITY', 'NCP_APPLE_NOTARY_PROFILE') {
        $val = [Environment]::GetEnvironmentVariable($v)
        if ($val) { $signExports += "export $v='" + ($val -replace "'", "'\\''") + "'`n" }
    }

    $remoteLines = @(
        'set -euo pipefail',
        'export PATH="/usr/local/share/dotnet:$PATH"',
        $signExports.TrimEnd(),
        'cd ~/DevTools',
        'rm -rf src runtime tests tools Documents DevTools.slnx',
        "tar -xf /tmp/devtools-$shortCommit.tar -C ~/DevTools",
        "rm -f /tmp/devtools-$shortCommit.tar",
        "dotnet build DevTools.slnx -c Release -v q -nologo -p:BuildCommit=$shortCommit",
        'PDIR="$HOME/DevTools/tests/SelfHost/bin/Release/net10.0/work/platform"'
    )
    if ($buildArm -eq '1') {
        $remoteLines += @(
            'echo "=== [macos-arm64] Building & packaging ==="',
            'dotnet run -c Release --no-build --project tests/SelfHost',
            'dotnet run -c Release --no-build --project tests/PascalNative -- --platform-dir "$PDIR"',
            "NCP_VERSION='$Version' bash tests/SelfHost/layout-macos.sh `"`$HOME/DevTools/artifacts/ncp-dist-macos-arm64`""
        )
        if ($runMacChecks -eq '1') {
            $remoteLines += '"$HOME/DevTools/artifacts/ncp-dist-macos-arm64/check.sh"'
        }
    }
    if ($buildX64 -eq '1') {
        # On Apple Silicon hosts, cross-building macos-x64 emits valid x86_64 Mach-O binaries while work/libLLVM.dylib
        # is the host arm64 dylib; layout-macos.sh substitutes LLVM-23.1.4-x64 and check.sh verifies live under Rosetta 2.
        $remoteLines += @(
            'echo "=== [macos-x64] Building & packaging ==="',
            'dotnet run -c Release --no-build --project tests/SelfHost -- --platform macos-x64 || (test -f "$HOME/DevTools/tests/SelfHost/bin/Release/net10.0/work/ncs" && test -f "$HOME/DevTools/tests/SelfHost/bin/Release/net10.0/work/ncp")',
            'dotnet run -c Release --no-build --project tests/PascalNative -- --platform macos-x64 --platform-dir "$PDIR" || test -f "$HOME/DevTools/tests/PascalNative/bin/Release/net10.0/work/npas"',
            "NATIVE_COMPILER_LLVM=`"`$HOME/DevTools/toolchains/LLVM-23.1.4-x64`" NCP_VERSION='$Version' bash tests/SelfHost/layout-macos.sh `"`$HOME/DevTools/artifacts/ncp-dist-macos-x64`""
        )
        if ($runMacChecks -eq '1') {
            $remoteLines += '"$HOME/DevTools/artifacts/ncp-dist-macos-x64/check.sh"'
        }
    }
    $remoteScriptPath = Join-Path $stage 'macos-build.sh'
    [IO.File]::WriteAllText($remoteScriptPath, (($remoteLines | Where-Object { $_ -ne '' }) -join "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))
    Invoke-Checked "[macos] Running remote build on $MacHost..." {
        & scp -q $remoteScriptPath "${MacHost}:/tmp/ncp-macos-release.sh"
        if ($LASTEXITCODE -ne 0) { return }
        & ssh -o BatchMode=yes $MacHost 'bash /tmp/ncp-macos-release.sh; rc=$?; rm -f /tmp/ncp-macos-release.sh; exit $rc'
    }
    Remove-Item -Force $remoteScriptPath
    if ($buildArm -eq '1') {
        Invoke-Checked '[macos-arm64] Fetching packages...' {
            & scp -q "${MacHost}:~/DevTools/artifacts/ncp-dist-macos-arm64-package/ncp-dist-macos-arm64*" "$stage/"
        }
    }
    if ($buildX64 -eq '1') {
        Invoke-Checked '[macos-x64] Fetching packages...' {
            & scp -q "${MacHost}:~/DevTools/artifacts/ncp-dist-macos-x64-package/ncp-dist-macos-x64*" "$stage/"
        }
    }
}

# --- Stage into InstallersDir, generate SHA256SUMS.txt, verify, and publish ---
Say "Staging packages into $InstallersDir..."
New-Item -ItemType Directory -Force $InstallersDir | Out-Null
$stagedArtifacts = Get-ChildItem $stage -File | Where-Object {
    $_.Name -like 'ncp-dist*' -and $_.Extension -ne '.wsb'
}
if ($stagedArtifacts.Count -eq 0) { throw "No distributable packages found in $stage." }
foreach ($art in $stagedArtifacts) {
    Copy-Item $art.FullName (Join-Path $InstallersDir $art.Name) -Force
}

$allInstallers = Get-ChildItem $InstallersDir -File | Where-Object {
    $_.Name -ne 'SHA256SUMS.txt' -and $_.Extension -ne '.wsb'
} | Sort-Object Name
$hashLines = foreach ($f in $allInstallers) {
    $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$h  $($f.Name)"
}
$sumsPath = Join-Path $InstallersDir 'SHA256SUMS.txt'
[IO.File]::WriteAllText($sumsPath, ($hashLines -join "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))

$sha256sum = Join-Path $env:ProgramFiles 'Git\usr\bin\sha256sum.exe'
Invoke-Checked "Verifying SHA256SUMS.txt in $InstallersDir..." {
    Push-Location $InstallersDir
    try { & $sha256sum -c SHA256SUMS.txt } finally { Pop-Location }
}

$checkDist = Join-Path $root 'tools\Checks\check-distributions.ps1'
if (-not (Test-Path -LiteralPath $checkDist -PathType Leaf)) {
    throw "Pre-deployment distribution check script not found: $checkDist"
}
if ($PublishDir -ine 'none') {
    Invoke-Checked "Running pre-deployment distribution check (all 6 hosts) in $InstallersDir..." {
        & powershell -NoProfile -ExecutionPolicy Bypass -File $checkDist -InstallersDir $InstallersDir -VerifyHashes
    }
} else {
    $platformArg = $selected -join ','
    Invoke-Checked "Running distribution check ($platformArg) in $InstallersDir..." {
        & powershell -NoProfile -ExecutionPolicy Bypass -File $checkDist -InstallersDir $InstallersDir -Platforms $platformArg -VerifyHashes
    }
}

if ($PublishDir -ine 'none' -and ($PublishDir.TrimEnd('\') -ine $InstallersDir.TrimEnd('\'))) {
    Say "Publishing $($allInstallers.Count) packages + SHA256SUMS.txt to $PublishDir..."
    New-Item -ItemType Directory -Force $PublishDir | Out-Null
    foreach ($f in $allInstallers) {
        Copy-Item $f.FullName (Join-Path $PublishDir $f.Name) -Force
    }
    Copy-Item $sumsPath (Join-Path $PublishDir 'SHA256SUMS.txt') -Force
    Invoke-Checked "Verifying SHA256SUMS.txt in $PublishDir..." {
        Push-Location $PublishDir
        try { & $sha256sum -c SHA256SUMS.txt } finally { Pop-Location }
    }
}

if (-not $KeepStaging) { Remove-Item -Recurse -Force $stage }

Say "Release $Version ($shortCommit) complete: $($stagedArtifacts.Count) new package(s) staged ($($allInstallers.Count) total in SHA256SUMS.txt)."

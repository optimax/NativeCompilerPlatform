<#
.SYNOPSIS
Publishes nativecompiler.org and forum.nativecompiler.org (WASP) to Web1 (O:\www by default).

.DESCRIPTION
1. Syncs website\nativecompiler.org\ to -SiteTarget (default O:\www\nativecompiler.org), preserving
   existing files inside downloads\ unless -InstallersDir is provided.
2. When -InstallersDir is provided (e.g., installers\ or X:\My Drive\Software\DevTools), always
   runs tools\Checks\check-distributions.ps1 -VerifyHashes across all six host distributions before
   copying any files, then copies ncp-dist* packages and SHA256SUMS.txt into <SiteTarget>\downloads\.
3. Syncs website\forum.nativecompiler.org\ to -ForumTarget (default O:\www\forum.nativecompiler.org)
   and copies WebLingoForum from -WebLingoForumDir (default D:\PROJECTS\WebLingo\Examples.wasp\WebLingoForum)
   into <ForumTarget>\base\, replacing base\setup\weblingo.config with the forum's setup\weblingo.config
   while preserving <ForumTarget>\data\ and <ForumTarget>\secrets\.

.EXAMPLE
.\website\publish-website.ps1
.\website\publish-website.ps1 -InstallersDir "X:\My Drive\Software\DevTools"
#>
param(
    [string]$SiteTarget = 'O:\www\nativecompiler.org',
    [string]$ForumTarget = 'O:\www\forum.nativecompiler.org',
    [string]$WebLingoForumDir = 'D:\PROJECTS\WebLingo\Examples.wasp\WebLingoForum',
    [string]$InstallersDir = '',
    [switch]$SkipSite,
    [switch]$SkipForum
)

$ErrorActionPreference = 'Stop'
$scriptDir = $PSScriptRoot
$siteSrc = Join-Path $scriptDir 'nativecompiler.org'
$forumSrc = Join-Path $scriptDir 'forum.nativecompiler.org'

function Copy-Tree([string]$Source, [string]$Destination, [string[]]$PreserveDirs = @()) {
    New-Item -ItemType Directory -Force $Destination | Out-Null
    $args = @($Source, $Destination, '/E', '/NFL', '/NDL', '/NJH', '/NJS', '/NP')
    if ($PreserveDirs.Count -gt 0) {
        $args += '/XD'
        $args += $PreserveDirs
    }
    & robocopy @args | Out-Null
    if ($LASTEXITCODE -ge 8) {
        throw "robocopy failed ($Source -> $Destination, exit $LASTEXITCODE)."
    }
}

if (-not $SkipSite) {
    if ($InstallersDir -ne '') {
        if (-not (Test-Path $InstallersDir)) {
            throw "InstallersDir not found: $InstallersDir"
        }
        $checkScript = Join-Path (Split-Path $scriptDir -Parent) 'tools\Checks\check-distributions.ps1'
        if (-not (Test-Path $checkScript)) {
            throw "Pre-deployment distribution check script not found: $checkScript"
        }
        Write-Output "Running mandatory pre-deployment distribution check on $InstallersDir..."
        & powershell -NoProfile -ExecutionPolicy Bypass -File $checkScript -InstallersDir $InstallersDir -VerifyHashes
        if ($LASTEXITCODE -ne 0) {
            throw "Pre-deployment distribution check failed (exit $LASTEXITCODE). Deployment aborted."
        }
    }

    Write-Output "Publishing static site -> $SiteTarget"
    Copy-Tree -Source $siteSrc -Destination $SiteTarget

    if ($InstallersDir -ne '') {
        $dlDir = Join-Path $SiteTarget 'downloads'
        New-Item -ItemType Directory -Force $dlDir | Out-Null
        $pkgs = Get-ChildItem -Path $InstallersDir -File | Where-Object {
            $_.Name -like 'ncp-dist*' -or $_.Name -eq 'SHA256SUMS.txt'
        }
        foreach ($f in $pkgs) {
            Copy-Item -Force $f.FullName (Join-Path $dlDir $f.Name)
        }
        Write-Output "Copied $($pkgs.Count) installer/checksum files into $dlDir"
    }
}

if (-not $SkipForum) {
    if (-not (Test-Path $WebLingoForumDir)) {
        throw "WebLingoForum base not found at $WebLingoForumDir (pass -WebLingoForumDir)."
    }
    Write-Output "Publishing WASP forum -> $ForumTarget"
    $liveSmtpUser = $null
    $destWaspCfg = Join-Path $ForumTarget 'site\wasp.config'
    if (Test-Path $destWaspCfg) {
        try {
            $parsed = Get-Content $destWaspCfg -Raw | ConvertFrom-Json
            if ($parsed.mail.default.user -and $parsed.mail.default.user -ne 'SET-BREVO-SMTP-LOGIN') {
                $liveSmtpUser = $parsed.mail.default.user
            }
        } catch { }
    }

    $baseDest = Join-Path $ForumTarget 'base'
    Copy-Tree -Source $WebLingoForumDir -Destination $baseDest
    Copy-Tree -Source $forumSrc -Destination $ForumTarget -PreserveDirs @('data', 'secrets')

    # Restore an already-configured Brevo SMTP login in live wasp.config when source has the placeholder.
    if ($liveSmtpUser -and (Test-Path $destWaspCfg)) {
        $rawCfg = Get-Content $destWaspCfg -Raw
        if ($rawCfg -match 'SET-BREVO-SMTP-LOGIN') {
            Set-Content -Path $destWaspCfg -Value $rawCfg.Replace('SET-BREVO-SMTP-LOGIN', $liveSmtpUser) -NoNewline
        }
    }

    # Ensure WebLingo Forum's base\setup\weblingo.config points two levels up to secrets\forum-database.txt.
    $baseSetupCfg = Join-Path $baseDest 'setup\weblingo.config'
    if (Test-Path (Split-Path $baseSetupCfg)) {
        Set-Content -Path $baseSetupCfg -Value '{ "databases": { "forum": { "file": "../../secrets/forum-database.txt" } } }' -NoNewline
    }

    # Ensure data\uploads and data\logs folders exist without disturbing existing contents.
    New-Item -ItemType Directory -Force (Join-Path $ForumTarget 'data\uploads') | Out-Null
    New-Item -ItemType Directory -Force (Join-Path $ForumTarget 'data\logs') | Out-Null
}

Write-Output 'Done publishing Native Compiler Platform website and WASP forum.'

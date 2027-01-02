<#
.SYNOPSIS
Stages nativecompiler.org and forum.nativecompiler.org (WASP) on the publishing drive and, with -Live, copies them to the live sites.

.DESCRIPTION
The publishing drive is the one the environment variable OPTIMAX_PUBLISH_DRIVE names (as O:). The script stops where it is not set.

1. Staging, in Software\DevTools on that drive:
   - website\nativecompiler.org\ into nativecompiler.org\
   - WebLingoForum.Base from -WebLingoForumDir into forum.nativecompiler.org\base\, with the forum's own
     base\setup\weblingo.config, and website\forum.nativecompiler.org\ into forum.nativecompiler.org\
   The staging folders hold no secrets, no forum data and no installers.
2. With -Live only, from staging to the live sites, -SiteTarget and -ForumTarget (default www\<site> on that drive):
   - Files in the live downloads\ stay as they are unless -InstallersDir is given.
   - The live forum's data\, secrets\ and the SMTP login in site\wasp.config stay as they are.
   - With -InstallersDir, tools\Checks\check-distributions.ps1 -VerifyHashes runs first, before any file is copied, across
     all six host distributions, and then ncp-dist* packages and SHA256SUMS.txt go into the live downloads\.

.EXAMPLE
.\website\publish-website.ps1
.\website\publish-website.ps1 -Live
.\website\publish-website.ps1 -Live -InstallersDir "$env:OPTIMAX_PUBLISH_DRIVE\Software\DevTools"
#>
param(
    [string]$SiteTarget = '',
    [string]$ForumTarget = '',
    [string]$WebLingoForumDir = 'D:\PROJECTS\WebLingo\Examples.wasp\WebLingoForum.Base',
    [string]$InstallersDir = '',
    [switch]$SkipSite,
    [switch]$SkipForum,
    [switch]$Live
)

$ErrorActionPreference = 'Stop'
$scriptDir = $PSScriptRoot
$siteSrc = Join-Path $scriptDir 'nativecompiler.org'
$forumSrc = Join-Path $scriptDir 'forum.nativecompiler.org'

$drive = $env:OPTIMAX_PUBLISH_DRIVE
if (-not $drive) {
    throw 'OPTIMAX_PUBLISH_DRIVE is not set, so there is no folder to publish to. Set it to the publishing drive''s letter (as O:).'
}
if (-not (Test-Path -LiteralPath "$drive\")) { throw "The publishing drive $drive (OPTIMAX_PUBLISH_DRIVE) is not available." }
if (-not $Live -and ($InstallersDir -ne '' -or $SiteTarget -ne '' -or $ForumTarget -ne '')) {
    throw '-InstallersDir, -SiteTarget and -ForumTarget are about the live sites: pass -Live with them.'
}
$siteStage = "$drive\Software\DevTools\nativecompiler.org"
$forumStage = "$drive\Software\DevTools\forum.nativecompiler.org"
if ($SiteTarget -eq '') { $SiteTarget = "$drive\www\nativecompiler.org" }
if ($ForumTarget -eq '') { $ForumTarget = "$drive\www\forum.nativecompiler.org" }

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

# --- Checks, before any file is copied ---
if (-not $SkipForum -and -not (Test-Path $WebLingoForumDir)) {
    throw "WebLingoForum base not found at $WebLingoForumDir (pass -WebLingoForumDir)."
}
if (-not $SkipSite -and $InstallersDir -ne '') {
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

# --- Staging ---
if (-not $SkipSite) {
    Write-Output "Staging static site -> $siteStage"
    Copy-Tree -Source $siteSrc -Destination $siteStage
}
if (-not $SkipForum) {
    Write-Output "Staging WASP forum -> $forumStage"
    $baseStage = Join-Path $forumStage 'base'
    Copy-Tree -Source $WebLingoForumDir -Destination $baseStage
    Copy-Tree -Source $forumSrc -Destination $forumStage -PreserveDirs @('data', 'secrets')

    # base\setup\weblingo.config points two levels up to secrets\forum-database.txt.
    $baseSetupCfg = Join-Path $baseStage 'setup\weblingo.config'
    if (Test-Path (Split-Path $baseSetupCfg)) {
        Set-Content -Path $baseSetupCfg -Value '{ "databases": { "forum": { "file": "../../secrets/forum-database.txt" } } }' -NoNewline
    }
}

if (-not $Live) {
    Write-Output 'Done staging. The live sites were not touched: pass -Live to copy staging to them.'
    exit 0
}

# --- From staging to the live sites ---
if (-not $SkipSite) {
    Write-Output "Publishing static site -> $SiteTarget"
    Copy-Tree -Source $siteStage -Destination $SiteTarget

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

    Copy-Tree -Source $forumStage -Destination $ForumTarget -PreserveDirs @((Join-Path $forumStage 'data'), (Join-Path $forumStage 'secrets'))

    # Restore an already-configured Brevo SMTP login in live wasp.config when staging has the placeholder.
    if ($liveSmtpUser -and (Test-Path $destWaspCfg)) {
        $rawCfg = Get-Content $destWaspCfg -Raw
        if ($rawCfg -match 'SET-BREVO-SMTP-LOGIN') {
            Set-Content -Path $destWaspCfg -Value $rawCfg.Replace('SET-BREVO-SMTP-LOGIN', $liveSmtpUser) -NoNewline
        }
    }

    # Ensure data\uploads and data\logs folders exist without disturbing existing contents.
    New-Item -ItemType Directory -Force (Join-Path $ForumTarget 'data\uploads') | Out-Null
    New-Item -ItemType Directory -Force (Join-Path $ForumTarget 'data\logs') | Out-Null
}

Write-Output 'Done publishing Native Compiler Platform website and WASP forum.'

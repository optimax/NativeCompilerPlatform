<#
.SYNOPSIS
Checks IIS W3C log fields for nativecompiler.org and forum.nativecompiler.org and sets up a GoAccess scheduled task.

.DESCRIPTION
1. Inspects IIS log settings and the latest #Fields: header for nativecompiler.org (W3SVC37) and
   forum.nativecompiler.org (W3SVC38).
2. With -CheckOnly, prints the current settings and exits without changing anything.
3. Otherwise enables any missing required W3C fields (if any) without disturbing existing custom fields
   such as CF-Connecting-IP, copies run-goaccess.ps1 to -InstallDir (default G:\WWW\_analytics), registers
   a scheduled task that refreshes the HTML reports every -IntervalMinutes (default 30), and runs one
   initial report build.

.EXAMPLE
.\setup-goaccess.ps1 -CheckOnly
.\setup-goaccess.ps1
#>
param(
    [string[]]$SiteNames = @('nativecompiler.org', 'forum.nativecompiler.org'),
    [string]$InstallDir = 'G:\WWW\_analytics',
    [string]$TaskName = 'NCP-Analytics-GoAccess',
    [int]$IntervalMinutes = 30,
    [int]$Days = 90,
    [switch]$CheckOnly,
    [switch]$SkipInitialRun
)

$ErrorActionPreference = 'Stop'
Import-Module WebAdministration

# Core W3C fields needed by GoAccess (all already enabled on Web1 W3SVC37 and W3SVC38).
$requiredHeaders = @(
    'date', 'time', 'c-ip', 'cs-method', 'cs-uri-stem', 'cs-uri-query',
    'sc-status', 'sc-bytes', 'time-taken', 'cs(User-Agent)', 'cs(Referer)'
)
$headerToFlag = @{
    'date'           = 'Date'
    'time'           = 'Time'
    'c-ip'           = 'ClientIP'
    'cs-method'      = 'Method'
    'cs-uri-stem'    = 'UriStem'
    'cs-uri-query'   = 'UriQuery'
    'sc-status'      = 'HttpStatus'
    'sc-bytes'       = 'BytesSent'
    'time-taken'     = 'TimeTaken'
    'cs(User-Agent)' = 'UserAgent'
    'cs(Referer)'    = 'Referer'
}

Write-Output '=== IIS Log Settings on this server ==='
$sitesToUpdate = @()
foreach ($name in $SiteNames) {
    $site = Get-Website -Name $name -ErrorAction SilentlyContinue
    if (-not $site) {
        Write-Warning "IIS site '$name' not found."
        continue
    }
    $lf = $site.logFile
    $dir = Join-Path ([Environment]::ExpandEnvironmentVariables($lf.directory)) "W3SVC$($site.id)"
    $latest = Get-ChildItem -Path $dir -Filter 'u_ex*.log' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    $fieldsHeader = if ($latest) {
        (Get-Content -Path $latest.FullName -TotalCount 40 | Where-Object { $_ -like '#Fields:*' } | Select-Object -Last 1)
    } else {
        ''
    }
    $presentCols = if ($fieldsHeader) { ($fieldsHeader -replace '^#Fields:\s*', '').Trim() -split '\s+' } else { @() }
    $missingHeaders = @($requiredHeaders | Where-Object { $presentCols -notcontains $_ })
    $missingFlags = @($missingHeaders | ForEach-Object { $headerToFlag[$_] })

    Write-Output "Site            : $name (Id=$($site.id), State=$($site.state))"
    Write-Output "  Format/Period : $($lf.logFormat) / $($lf.period)"
    Write-Output "  Log directory : $dir"
    Write-Output "  Latest log    : $(if ($latest) { $latest.Name } else { '(none)' })"
    Write-Output "  Latest header : $(if ($fieldsHeader) { $fieldsHeader } else { '(none)' })"
    Write-Output "  Missing fields: $(if ($missingHeaders.Count -eq 0) { '(none - ready for GoAccess)' } else { $missingHeaders -join ', ' })"
    Write-Output ''

    if ($missingFlags.Count -gt 0) {
        $currentFlags = @($lf.logExtFileFlags.ToString() -split ',\s*' | Where-Object { $_ -ne '' })
        $sitesToUpdate += [PSCustomObject]@{
            Name = $name
            MergedFlags = (($currentFlags + $missingFlags) | Select-Object -Unique) -join ','
        }
    }
}

Write-Output '=== GoAccess availability ==='
$native = (Get-Command goaccess -ErrorAction SilentlyContinue).Source
$cygwin = if (Test-Path 'C:\cygwin64\bin\goaccess.exe') { 'C:\cygwin64\bin\goaccess.exe' } else { '' }
$wsl = ''
if (Get-Command wsl.exe -ErrorAction SilentlyContinue) {
    & wsl.exe sh -c 'command -v goaccess >/dev/null 2>&1'
    if ($LASTEXITCODE -eq 0) { $wsl = 'wsl.exe goaccess' }
}
Write-Output "  PATH   : $(if ($native) { $native } else { '(not found)' })"
Write-Output "  Cygwin : $(if ($cygwin) { $cygwin } else { '(not found)' })"
Write-Output "  WSL    : $(if ($wsl)    { $wsl }    else { '(not found)' })"

if ($CheckOnly) {
    Write-Output "`nCheckOnly complete; no changes were made."
    exit 0
}

foreach ($u in $sitesToUpdate) {
    Write-Output "Enabling missing IIS W3C log fields on '$($u.Name)'..."
    Set-ItemProperty -Path "IIS:\Sites\$($u.Name)" -Name logFile.logExtFileFlags -Value $u.MergedFlags
}

New-Item -ItemType Directory -Force $InstallDir | Out-Null
$runnerSrc = Join-Path $PSScriptRoot 'run-goaccess.ps1'
$runnerDst = Join-Path $InstallDir 'run-goaccess.ps1'
if ([IO.Path]::GetFullPath($runnerSrc) -ine [IO.Path]::GetFullPath($runnerDst)) {
    Copy-Item -Force $runnerSrc $runnerDst
}

$psArgs = "-NoProfile -ExecutionPolicy Bypass -File `"$runnerDst`" -OutputDir `"$InstallDir`" -Days $Days"
$action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $psArgs
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) `
    -RepetitionInterval (New-TimeSpan -Minutes $IntervalMinutes) `
    -RepetitionDuration (New-TimeSpan -Days 3650)
$principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfOnBatteries -StartWhenAvailable

Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger `
    -Principal $principal -Settings $settings -Force | Out-Null
Write-Output "Registered scheduled task '$TaskName' (every $IntervalMinutes min -> $InstallDir)."

if (-not $SkipInitialRun) {
    Write-Output 'Running initial GoAccess report generation...'
    & $runnerDst -OutputDir $InstallDir -Days $Days
}

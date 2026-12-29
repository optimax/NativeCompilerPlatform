<#
.SYNOPSIS
Generates GoAccess HTML analytics reports for nativecompiler.org and forum.nativecompiler.org from IIS W3C logs.

.DESCRIPTION
Reads each site's IIS W3C log files (both u_ex*.log and u_ex*_x.log), parses each file's #Fields: header by
column name, resolves real visitor IP from CF-Connecting-IP (falling back to c-ip), decodes IIS '+' spaces in
User-Agent so GoAccess identifies browsers and operating systems accurately, and writes standalone interactive
HTML dashboards into -OutputDir (default G:\WWW\_analytics, outside both public site roots).

Works either directly on Web1 (auto-discovering W3SVC<id> folders from IIS WebAdministration) or from another
machine with mapped drives by passing -LogDirs (e.g., P:\inetpub\logs\LogFiles\W3SVC37 and W3SVC38).

.EXAMPLE
.\run-goaccess.ps1
.\run-goaccess.ps1 -OutputDir O:\WWW\_analytics -LogDirs @{
    'nativecompiler.org'       = 'P:\inetpub\logs\LogFiles\W3SVC37'
    'forum.nativecompiler.org' = 'P:\inetpub\logs\LogFiles\W3SVC38'
}
#>
param(
    [string[]]$SiteNames = @('nativecompiler.org', 'forum.nativecompiler.org'),
    [hashtable]$LogDirs = @{},
    [string]$OutputDir = 'G:\WWW\_analytics',
    [int]$Days = 90,
    [ValidateSet('Auto', 'Native', 'Cygwin', 'WSL')]
    [string]$Runner = 'Auto',
    [string]$CygwinGoAccess = 'C:\cygwin64\bin\goaccess.exe',
    [switch]$IncludeCrawlers,
    [switch]$IncludeLoopback
)

$ErrorActionPreference = 'Stop'

function Resolve-GoAccessRunner {
    param([string]$Preferred, [string]$CygwinPath)
    if ($Preferred -eq 'Native' -or $Preferred -eq 'Auto') {
        $cmd = Get-Command goaccess -ErrorAction SilentlyContinue
        if ($cmd) { return @{ Kind = 'Native'; Exe = $cmd.Source } }
        if ($Preferred -eq 'Native') { throw 'goaccess was not found on PATH.' }
    }
    if ($Preferred -eq 'Cygwin' -or $Preferred -eq 'Auto') {
        if (Test-Path $CygwinPath) { return @{ Kind = 'Cygwin'; Exe = $CygwinPath } }
        if ($Preferred -eq 'Cygwin') { throw "Cygwin goaccess not found at $CygwinPath." }
    }
    if ($Preferred -eq 'WSL' -or $Preferred -eq 'Auto') {
        $wsl = Get-Command wsl.exe -ErrorAction SilentlyContinue
        if ($wsl) {
            & wsl.exe sh -c 'command -v goaccess >/dev/null 2>&1'
            if ($LASTEXITCODE -eq 0) { return @{ Kind = 'WSL'; Exe = $wsl.Source } }
        }
        if ($Preferred -eq 'WSL') { throw 'goaccess was not found inside WSL.' }
    }
    throw "GoAccess not found. Install via Cygwin (setup-x86_64.exe -q -P goaccess -> $CygwinPath) or WSL (sudo apt install goaccess)."
}

function Convert-ToRunnerPath {
    param([string]$WinPath, [string]$Kind)
    $full = [IO.Path]::GetFullPath($WinPath)
    if ($Kind -eq 'Native') { return $full }
    if ($full -match '^([A-Za-z]):\\(.*)$') {
        $drive = $Matches[1].ToLowerInvariant()
        $rest = $Matches[2] -replace '\\', '/'
        if ($Kind -eq 'Cygwin') { return "/cygdrive/$drive/$rest" }
        if ($Kind -eq 'WSL')    { return "/mnt/$drive/$rest" }
    }
    throw "Cannot convert path '$WinPath' for $Kind runner."
}

function Resolve-SiteLogDirectories {
    param([string[]]$Names, [hashtable]$Explicit)
    $result = [ordered]@{}
    if ($Explicit.Count -gt 0) {
        foreach ($k in $Explicit.Keys) { $result[$k] = $Explicit[$k] }
        return $result
    }
    Import-Module WebAdministration
    foreach ($name in $Names) {
        $site = Get-Website -Name $name -ErrorAction SilentlyContinue
        if (-not $site) {
            Write-Warning "IIS site '$name' not found; skipping."
            continue
        }
        $logRoot = [Environment]::ExpandEnvironmentVariables($site.logFile.directory)
        $result[$name] = Join-Path $logRoot "W3SVC$($site.id)"
    }
    return $result
}

function Export-NormalizedIisLogs {
    param(
        [IO.FileInfo[]]$LogFiles,
        [string]$DestinationPath,
        [bool]$KeepLoopback
    )
    $written = 0
    $writer = New-Object IO.StreamWriter($DestinationPath, $false, (New-Object Text.UTF8Encoding($false)))
    try {
        foreach ($lf in $LogFiles) {
            $idx = @{}
            $fs = [IO.File]::Open($lf.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
            $sr = New-Object IO.StreamReader($fs)
            try {
                while ($null -ne ($line = $sr.ReadLine())) {
                    if ($line.Length -eq 0) { continue }
                    if ($line[0] -eq '#') {
                        if ($line.StartsWith('#Fields:')) {
                            $idx = @{}
                            $cols = ($line.Substring(8).Trim()) -split '\s+'
                            for ($i = 0; $i -lt $cols.Count; $i++) { $idx[$cols[$i]] = $i }
                        }
                        continue
                    }
                    if ($idx.Count -eq 0) { continue }
                    $parts = $line -split ' '
                    if ($parts.Count -lt $idx.Count) { continue }

                    $d = if ($idx.ContainsKey('date')) { $parts[$idx['date']] } else { '-' }
                    $t = if ($idx.ContainsKey('time')) { $parts[$idx['time']] } else { '-' }
                    $cfIp = if ($idx.ContainsKey('CF-Connecting-IP')) { $parts[$idx['CF-Connecting-IP']] } else { '-' }
                    $cIp  = if ($idx.ContainsKey('c-ip')) { $parts[$idx['c-ip']] } else { '-' }
                    $ip = if ($cfIp -and $cfIp -ne '-') { $cfIp } else { $cIp }
                    if (-not $KeepLoopback -and ($ip -eq '127.0.0.1' -or $ip -eq '::1')) { continue }

                    $m   = if ($idx.ContainsKey('cs-method'))     { $parts[$idx['cs-method']] }     else { '-' }
                    $u   = if ($idx.ContainsKey('cs-uri-stem'))   { $parts[$idx['cs-uri-stem']] }   else { '-' }
                    $q   = if ($idx.ContainsKey('cs-uri-query'))  { $parts[$idx['cs-uri-query']] }  else { '-' }
                    $uri = if ($q -and $q -ne '-') { "$u?$q" } else { $u }
                    $s   = if ($idx.ContainsKey('sc-status'))     { $parts[$idx['sc-status']] }     else { '0' }
                    $b   = if ($idx.ContainsKey('sc-bytes'))      { $parts[$idx['sc-bytes']] }      else { '0' }
                    $l   = if ($idx.ContainsKey('time-taken'))    { $parts[$idx['time-taken']] }    else { '0' }
                    $ua  = if ($idx.ContainsKey('cs(User-Agent)')) { ($parts[$idx['cs(User-Agent)']] -replace '\+', ' ') } else { '-' }
                    $ref = if ($idx.ContainsKey('cs(Referer)'))   { $parts[$idx['cs(Referer)']] }   else { '-' }

                    # Guard against quotes/newlines breaking the quoted GoAccess format.
                    $ua  = $ua  -replace '["\r\n\t]', ' '
                    $ref = $ref -replace '["\r\n\t]', ' '
                    $writer.WriteLine("$d $t $ip $m $uri $s $b $l `"$ua`" `"$ref`"")
                    $written++
                }
            } finally {
                $sr.Dispose()
                $fs.Dispose()
            }
        }
    } finally {
        $writer.Dispose()
    }
    return $written
}

$runnerInfo = Resolve-GoAccessRunner -Preferred $Runner -CygwinPath $CygwinGoAccess
$siteMap = Resolve-SiteLogDirectories -Names $SiteNames -Explicit $LogDirs
New-Item -ItemType Directory -Force $OutputDir | Out-Null
$cutoff = (Get-Date).AddDays(-$Days)
$canonicalFormat = '%d %t %h %m %U %s %b %L "%u" "%R"'

foreach ($siteName in $siteMap.Keys) {
    $siteLogDir = $siteMap[$siteName]
    if (-not (Test-Path $siteLogDir)) {
        Write-Warning "Log directory '$siteLogDir' not found for '$siteName'; skipping."
        continue
    }

    $logs = @(Get-ChildItem -Path $siteLogDir -Filter 'u_ex*.log' -File |
        Where-Object { $_.LastWriteTime -ge $cutoff -and $_.Length -gt 0 } |
        Sort-Object Name)
    if ($logs.Count -eq 0) {
        Write-Warning "No IIS logs found in '$siteLogDir' within the last $Days days."
        continue
    }

    $safeName = ($siteName -replace '[^A-Za-z0-9._-]', '_')
    $outFile = Join-Path $OutputDir "$safeName-report.html"
    # Stage temp files on local %TEMP% so WSL/Cygwin runners can access them even when OutputDir is a mapped drive.
    $workDir = Join-Path ([IO.Path]::GetTempPath()) "ncp-goaccess-$PID"
    New-Item -ItemType Directory -Force $workDir | Out-Null
    $tmpFile = Join-Path $workDir "$safeName-report.tmp.html"
    $mergedLog = Join-Path $workDir "$safeName-merged.tmp.log"
    $cfgFile = Join-Path $workDir "$safeName-goaccess.conf"

    try {
        $count = Export-NormalizedIisLogs -LogFiles $logs -DestinationPath $mergedLog -KeepLoopback ([bool]$IncludeLoopback)
        if ($count -eq 0) {
            Write-Warning "No non-loopback entries found for '$siteName' in '$siteLogDir'."
            continue
        }

        $cfgLines = @(
            "log-format $canonicalFormat",
            'date-format %Y-%m-%d',
            'time-format %H:%M:%S',
            "html-report-title $siteName (last $Days days)",
            'ignore-panel KEYPHRASES'
        )
        if (-not $IncludeCrawlers) { $cfgLines += 'ignore-crawlers true' }
        [IO.File]::WriteAllText($cfgFile, ($cfgLines -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))

        $outArg = Convert-ToRunnerPath -WinPath $tmpFile -Kind $runnerInfo.Kind
        $cfgArg = Convert-ToRunnerPath -WinPath $cfgFile -Kind $runnerInfo.Kind
        $goArgs = @('-', '--no-global-config', '-p', $cfgArg, '-o', $outArg, '--no-progress')

        # Stream the normalized log on stdin ('-') so GoAccess works identically in TTY and non-TTY sessions.
        $psi = New-Object Diagnostics.ProcessStartInfo
        $psi.FileName = $runnerInfo.Exe
        $psi.UseShellExecute = $false
        $psi.RedirectStandardInput = $true
        $psi.RedirectStandardError = $true
        $psi.RedirectStandardOutput = $true
        $argList = if ($runnerInfo.Kind -eq 'WSL') { @('goaccess') + $goArgs } else { $goArgs }
        $psi.Arguments = ($argList | ForEach-Object { if ($_ -match '\s') { "`"$_`"" } else { $_ } }) -join ' '
        $proc = [Diagnostics.Process]::Start($psi)
        $srcFs = [IO.File]::OpenRead($mergedLog)
        try {
            $srcFs.CopyTo($proc.StandardInput.BaseStream)
        } finally {
            $srcFs.Dispose()
            $proc.StandardInput.Close()
        }
        $stderr = $proc.StandardError.ReadToEnd()
        $stdout = $proc.StandardOutput.ReadToEnd()
        $proc.WaitForExit()
        if ($proc.ExitCode -ne 0) {
            throw "GoAccess failed for '$siteName' (exit $($proc.ExitCode)): $stderr $stdout"
        }
        $destTmp = "$outFile.tmp"
        Copy-Item -Force $tmpFile $destTmp
        Move-Item -Force $destTmp $outFile
        Write-Output "Updated $outFile ($count entries from $($logs.Count) log file(s) in $siteLogDir)."
    } finally {
        Remove-Item -Recurse -Force $workDir -ErrorAction SilentlyContinue
    }
}

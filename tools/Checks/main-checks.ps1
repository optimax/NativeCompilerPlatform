# main-checks.ps1 - main's checks, tiered (the user, 2026-11-12), on the checkout this script is in.
# Each landing: of the solution in Release, NativeExecution, ParserNative and the gap reports (parser-gap.sh by Git's bash), tests\SelfHost
# (Stage 1) and tests\PascalNative, those that what it changed could affect (landing-checks.ps1; the user, 2026-12-29). The landing is the
# commits since -Since, by default since origin/main, what is not pushed yet. -All runs the whole tier, -List only shows the choice.
# SelfHost --stage2 only with -Stage2, or when the commits since a given -Since change the compiler itself (src\core, src\frontends; not runtime\NativeCore),
# or with -Stage2Only: the daily run after 3 am on main as it is then (the build, then --stage2, to stage2.log).
# Each step's line goes to the log; it stops where the build or SelfHost fails. A Stage 2 run's date, commit and result go to stage2-last.txt.
# -SelfHostOnly: the build and SelfHost Stage 1 only, where the tier's other steps passed on the same code (a fix of SelfHost's own check).
# Run it from PowerShell, not from Git's bash (README.md).
param([switch]$Stage2, [switch]$Stage2Only, [switch]$SelfHostOnly, [switch]$All, [switch]$List, [string]$Since = '')
. (Join-Path $PSScriptRoot 'landing-checks.ps1')
. (Join-Path $PSScriptRoot 'limit-processors.ps1')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$out = Join-Path $root 'artifacts\m10-measure\main'
$bash = Join-Path $env:ProgramFiles 'Git\bin\bash.exe'
New-Item -ItemType Directory -Force $out | Out-Null
New-Item -ItemType Directory -Force (Join-Path $root 'artifacts\logs') | Out-Null
$log = Join-Path $out $(if ($Stage2Only) { 'stage2.log' } else { 'main-checks.log' })
function Finish([int]$code) { Exit-ProcessorLimit; Say 'done'; exit $code }
function Say($text) { $line = (Get-Date -Format 'HH:mm:ss') + ' ' + $text; Add-Content -Path $log -Value $line; Write-Output $line }
function Last($file, $pattern) { $m = Select-String -Path $file -Pattern $pattern | Select-Object -Last 1; if ($m) { $m.Line.Substring(0, [Math]::Min(220, $m.Line.Length)) } else { '' } }
# A harness that died leaves its log of the exceptions thrown and the tests begun and ended beside its executable (the root implementation.md's
# trap "Process terminated."): moved beside the step's output, before the next run starts a log of its own, and named in the step's line.
function Left($folder, $name) {
    $left = Join-Path $folder 'exceptions-seen.log'
    if (-not (Test-Path $left)) { return '' }
    Move-Item -Force $left (Join-Path $out "$name-exceptions-seen.log")
    " (it died: its log of the exceptions thrown and the tests begun is $name-exceptions-seen.log)"
}
Set-Location $root
$head = git log --oneline -1
$base = if ($Since -ne '') { $Since } else { 'origin/main' }
$checks = if ($Stage2Only) { @('build') }
    elseif ($SelfHostOnly) { 'build', 'SelfHost' }
    elseif ($All) { @('build') + $LandingTier }
    else { @(Get-LandingChecks (Get-LandingFiles $base)) }
# PascalNative links npas against the platform SelfHost built: where SelfHost is not chosen, the one it built before serves only if nothing
# since that commit could affect SelfHost (platform-last.txt, written as SelfHost passes); else SelfHost runs too, to build it.
$platformDir = Join-Path $root 'tests\SelfHost\bin\Release\net10.0\work\platform'
$platformLast = Join-Path $out 'platform-last.txt'
if ($checks -contains 'PascalNative' -and $checks -notcontains 'SelfHost') {
    $built = if (Test-Path $platformLast) { Get-Content $platformLast -TotalCount 1 } else { '' }
    $stands = $built -ne '' -and (Test-Path (Join-Path $platformDir 'NativeCompiler.Platform.nlib'))
    if ($stands) { try { $stands = @(Get-LandingChecks (Get-LandingFiles $built)) -notcontains 'SelfHost' } catch { $stands = $false } }
    if (-not $stands) { $checks += 'SelfHost' }
}
$run = @(@('build') + $LandingTier | Where-Object { $checks -contains $_ })
$chosen = if ($run.Count -eq 0) { 'nothing' } else { $run -join ', ' }
$left = @($LandingSuites | Where-Object { $checks -contains $_ })
if ($List) {
    "since ${base}: $chosen"
    if ($left.Count -gt 0) { "the task's own: $($left -join ', ')" }
    exit 0
}
Say "main at $head"
if (-not $Stage2Only -and -not $SelfHostOnly -and -not $All) { Say "the changes since $base could affect: $chosen" }
if ($left.Count -gt 0) { Say "not run here, but the changes could affect them too: $($left -join ', ')" }
if (-not $Stage2Only -and -not $Stage2 -and $Since -ne '') {
    $changed = @(git diff --name-only "$Since" HEAD -- src/core src/frontends)
    if ($changed.Count -gt 0) { $Stage2 = $true; Say "the compiler changed since ${Since}: $($changed.Count) files under src, so Stage 2 runs too" }
    else { Say "the compiler is unchanged since ${Since}: Stage 1 only" }
}
if ($run.Count -eq 0 -and -not $Stage2) { Finish 0 }
Say "everything runs on $(Enter-ProcessorLimit)"
$t = [Diagnostics.Stopwatch]::StartNew()
& dotnet build DevTools.slnx -c Release -v q -nologo *> (Join-Path $out 'mc-build.txt')
$rc = $LASTEXITCODE
Say ("build: exit $rc, $([int]$t.Elapsed.TotalSeconds) s; " + ((Select-String -Path (Join-Path $out 'mc-build.txt') -Pattern 'Warning\(s\)|Error\(s\)' | ForEach-Object { $_.Line.Trim() }) -join ' '))
if ($rc -ne 0) { Finish 1 }
if ($run -contains 'NativeExecution') {
    $t.Restart()
    & "$root\tests\NativeExecution\bin\Release\net10.0\NativeExecution.exe" *> (Join-Path $out 'mc-ne.txt')
    Say ("NativeExecution: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + (Get-Content (Join-Path $out 'mc-ne.txt') -Tail 1) + (Left "$root\tests\NativeExecution\bin\Release\net10.0" 'mc-ne'))
}
if ($run -contains 'ParserGap') {
    $t.Restart()
    & $bash "$($PSScriptRoot -replace '\\', '/')/parser-gap.sh" ($root -replace '\\', '/') *> (Join-Path $out 'mc-parser.txt')
    Say ("ParserNative and gap reports: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + ((Select-String -Path (Join-Path $out 'mc-parser.txt') -Pattern '^check' | ForEach-Object { $_.Line.Substring(0, [Math]::Min(150, $_.Line.Length)) }) -join '; '))
}
if ($run -contains 'SelfHost') {
    $t.Restart()
    & dotnet run -c Release --no-build --project tests\SelfHost *> (Join-Path $out 'mc-selfhost.txt')
    $rc = $LASTEXITCODE
    Say ("SelfHost: exit $rc, $([int]$t.Elapsed.TotalSeconds) s; " + (Last (Join-Path $out 'mc-selfhost.txt') '^(PASS|FAIL)'))
    if ($rc -ne 0) { Remove-Item $platformLast -ErrorAction SilentlyContinue; Finish 1 }
    Set-Content -Path $platformLast -Value (git rev-parse HEAD)
}
if ($run -contains 'PascalNative') {
    $t.Restart()
    & dotnet run -c Release --no-build --project tests\PascalNative -- --platform-dir $platformDir *> (Join-Path $out 'mc-pascalnative.txt')
    Say ("PascalNative: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + (Last (Join-Path $out 'mc-pascalnative.txt') '^(PASS|FAIL)'))
}
if ($Stage2 -or $Stage2Only) {
    $t.Restart()
    & dotnet run -c Release --no-build --project tests\SelfHost -- --stage2 *> (Join-Path $out 'mc-stage2.txt')
    $rc = $LASTEXITCODE
    $result = Last (Join-Path $out 'mc-stage2.txt') '^(PASS|FAIL)'
    Say ("SelfHost --stage2: exit $rc, $([int]$t.Elapsed.TotalSeconds) s; " + $result)
    Set-Content -Path (Join-Path $out 'stage2-last.txt') -Value ((Get-Date -Format 'yyyy-MM-dd HH:mm') + " exit $rc at $head; $result")
}
Finish 0

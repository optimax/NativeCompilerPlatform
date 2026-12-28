# main-checks.ps1 - main's checks, tiered (the user, 2026-11-12), on the checkout this script is in.
# Each landing: the solution in Release, NativeExecution, ParserNative and the gap reports (parser-gap.sh by Git's bash), tests\PascalNative,
# tests\SelfHost (Stage 1).
# SelfHost --stage2 only with -Stage2, or when the commits since -Since change the compiler itself (src\core, src\frontends; not runtime\NativeCore),
# or with -Stage2Only: the daily run after 3 am on main as it is then (the build, then --stage2, to stage2.log).
# Each step's line goes to the log; it stops where the build or SelfHost fails. A Stage 2 run's date, commit and result go to stage2-last.txt.
# -SelfHostOnly: the build and SelfHost Stage 1 only, where the tier's other steps passed on the same code (a fix of SelfHost's own check).
# Run it from PowerShell, not from Git's bash (README.md).
param([switch]$Stage2, [switch]$Stage2Only, [switch]$SelfHostOnly, [string]$Since = '')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$out = Join-Path $root 'artifacts\m10-measure\main'
$bash = Join-Path $env:ProgramFiles 'Git\bin\bash.exe'
New-Item -ItemType Directory -Force $out | Out-Null
New-Item -ItemType Directory -Force (Join-Path $root 'artifacts\logs') | Out-Null
$log = Join-Path $out $(if ($Stage2Only) { 'stage2.log' } else { 'main-checks.log' })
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
Say "main at $head"
if (-not $Stage2Only -and -not $Stage2 -and $Since -ne '') {
    $changed = @(git diff --name-only "$Since" HEAD -- src/core src/frontends)
    if ($changed.Count -gt 0) { $Stage2 = $true; Say "the compiler changed since ${Since}: $($changed.Count) files under src, so Stage 2 runs too" }
    else { Say "the compiler is unchanged since ${Since}: Stage 1 only" }
}
$t = [Diagnostics.Stopwatch]::StartNew()
& dotnet build DevTools.slnx -c Release -v q -nologo *> (Join-Path $out 'mc-build.txt')
$rc = $LASTEXITCODE
Say ("build: exit $rc, $([int]$t.Elapsed.TotalSeconds) s; " + ((Select-String -Path (Join-Path $out 'mc-build.txt') -Pattern 'Warning\(s\)|Error\(s\)' | ForEach-Object { $_.Line.Trim() }) -join ' '))
if ($rc -ne 0) { Say 'done'; exit 1 }
if (-not $Stage2Only -and -not $SelfHostOnly) {
    $t.Restart()
    & "$root\tests\NativeExecution\bin\Release\net10.0\NativeExecution.exe" *> (Join-Path $out 'mc-ne.txt')
    Say ("NativeExecution: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + (Get-Content (Join-Path $out 'mc-ne.txt') -Tail 1) + (Left "$root\tests\NativeExecution\bin\Release\net10.0" 'mc-ne'))
    $t.Restart()
    & $bash "$($PSScriptRoot -replace '\\', '/')/parser-gap.sh" ($root -replace '\\', '/') *> (Join-Path $out 'mc-parser.txt')
    Say ("ParserNative and gap reports: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + ((Select-String -Path (Join-Path $out 'mc-parser.txt') -Pattern '^check' | ForEach-Object { $_.Line.Substring(0, [Math]::Min(150, $_.Line.Length)) }) -join '; '))
}
if (-not $Stage2Only) {
    $t.Restart()
    & dotnet run -c Release --no-build --project tests\SelfHost *> (Join-Path $out 'mc-selfhost.txt')
    $rc = $LASTEXITCODE
    Say ("SelfHost: exit $rc, $([int]$t.Elapsed.TotalSeconds) s; " + (Last (Join-Path $out 'mc-selfhost.txt') '^(PASS|FAIL)'))
    if ($rc -ne 0) { Say 'done'; exit 1 }
}
if (-not $Stage2Only -and -not $SelfHostOnly) {
    $t.Restart()
    $platformDir = Join-Path $root 'tests\SelfHost\bin\Release\net10.0\work\platform'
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
Say 'done'

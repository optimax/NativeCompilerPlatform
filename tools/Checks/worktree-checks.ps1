# worktree-checks.ps1 [-Root <checkout>] [-Out <output folder>] [-Since <commit>] [-All] - a landing line's or a task's full check, as main's
# Stage 1 tier runs it and more, of which it runs those that the branch's changes could affect (landing-checks.ps1; the user, 2026-12-29): the
# commits since -Since, by default since the branch left main. -All runs every one: the solution in Release, the seven suites, NativeExecution joined, the core's DLL at -O2 by the checkout's own ncs and
# NativeExecution against it, the three Pascal suites, PascalNative (npas built natively), ParserNative and the gap reports of the parser
# and the compiler (parser-gap.sh by Git's bash), and SelfHost Stage 1. -Root defaults to the checkout this script is in, -Out to <Root>\artifacts\checks. Each step's line goes
# to <Out>\checks.log. A worktree needs junctions for upstream\roslyn and upstream\runtime first (README.md). Run it from PowerShell.
param([string]$Root = '', [string]$Out = '', [string]$Since = '', [switch]$All)
. (Join-Path $PSScriptRoot 'landing-checks.ps1')
. (Join-Path $PSScriptRoot 'limit-processors.ps1')
if ($Root -eq '') { $Root = Join-Path $PSScriptRoot '..\..' }
$Root = (Resolve-Path $Root).Path
if ($Out -eq '') { $Out = Join-Path $Root 'artifacts\checks' }
$bash = Join-Path $env:ProgramFiles 'Git\bin\bash.exe'
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
New-Item -ItemType Directory -Force (Join-Path $Root 'artifacts\logs') | Out-Null
$log = Join-Path $Out 'checks.log'
Set-Content -Path $log -Value ''
function Finish([int]$code) { Exit-ProcessorLimit; Say 'done'; exit $code }
function Say($text) { $line = (Get-Date -Format 'HH:mm:ss') + ' ' + $text; Add-Content -Path $log -Value $line; Write-Output $line }
# A harness that died leaves its log of the exceptions thrown and the tests begun and ended beside its executable (the root implementation.md's
# trap "Process terminated."): moved beside the step's output, before the next run starts a log of its own, and named in the step's line.
function Left($folder, $name) {
    $left = Join-Path $folder 'exceptions-seen.log'
    if (-not (Test-Path $left)) { return '' }
    Move-Item -Force $left (Join-Path $Out "$name-exceptions-seen.log")
    " (it died: its log of the exceptions thrown and the tests begun is $name-exceptions-seen.log)"
}
Set-Location $Root
Say "branch at $(git log --oneline -1)"
if ($Since -eq '') { $Since = git merge-base main HEAD }
$run = if ($All) { @('build') + $LandingTier + $LandingSuites } else { @(Get-LandingChecks (Get-LandingFiles $Since)) }
if (-not $All) { Say "the changes since $Since could affect: $(if ($run.Count -eq 0) { 'nothing' } else { $run -join ', ' })" }
if ($run -contains 'PlatformDrivers') { Say 'PlatformDrivers is not run here: run it by itself' }
if ($run.Count -eq 0) { Finish 0 }
Say "everything runs on $(Enter-ProcessorLimit)"
$t = [Diagnostics.Stopwatch]::StartNew()
& dotnet build DevTools.slnx -c Release -v q -nologo *> (Join-Path $Out 'build.txt')
$rc = $LASTEXITCODE
Say ("build: exit $rc, $([int]$t.Elapsed.TotalSeconds) s; " + ((Select-String -Path (Join-Path $Out 'build.txt') -Pattern 'Warning\(s\)|Error\(s\)' | ForEach-Object { $_.Line.Trim() }) -join ' '))
if ($rc -ne 0) { Finish 1 }
foreach ($suite in 'CaesarParser', 'CExecution', 'CNative', 'IRVerifier', 'FrontendContract', 'RuntimeOwnership', 'Exceptions', 'Helpers', 'Generics', 'Modules') {
    if ($run -notcontains $suite) { continue }
    $t.Restart()
    & dotnet run -c Release --no-build --project "tests\$suite" *> (Join-Path $Out "$suite.txt")
    Say ("${suite}: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + (Get-Content (Join-Path $Out "$suite.txt") -Tail 1))
}
if ($run -contains 'NativeExecution') {
    $t.Restart()
    & "$Root\tests\NativeExecution\bin\Release\net10.0\NativeExecution.exe" *> (Join-Path $Out 'ne-joined.txt')
    Say ("NativeExecution joined: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + (Get-Content (Join-Path $Out 'ne-joined.txt') -Tail 1) + (Left "$Root\tests\NativeExecution\bin\Release\net10.0" 'ne-joined'))
    $t.Restart()
    $core = Join-Path $Out 'coredll'
    New-Item -ItemType Directory -Force $core | Out-Null
    & "$Root\src\frontends\csharp\NativeCSharp.Compiler\bin\Release\net10.0\ncs.exe" --emit-core-dll "$core\NativeCore.dll" *> (Join-Path $Out 'coredll.txt')
    Say ("core DLL -O2: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; $((Get-Item "$core\NativeCore.dll" -ErrorAction SilentlyContinue).Length) bytes")
    $t.Restart()
    & "$Root\tests\NativeExecution\bin\Release\net10.0\NativeExecution.exe" --shared-core $core *> (Join-Path $Out 'ne-shared.txt')
    Say ("NativeExecution shared: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + (Get-Content (Join-Path $Out 'ne-shared.txt') -Tail 1) + (Left "$Root\tests\NativeExecution\bin\Release\net10.0" 'ne-shared'))
}
foreach ($suite in 'PascalParser', 'PascalSemantics', 'PascalExecution') {
    if ($run -notcontains $suite) { continue }
    $t.Restart()
    & dotnet run -c Release --no-build --project "tests\$suite" *> (Join-Path $Out "$suite.txt")
    Say ("${suite}: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + (Get-Content (Join-Path $Out "$suite.txt") -Tail 1) + (Left "$Root\tests\$suite\bin\Release\net10.0" $suite))
}
if ($run -contains 'ParserGap') {
    $t.Restart()
    & $bash "$($PSScriptRoot -replace '\\', '/')/parser-gap.sh" ($Root -replace '\\', '/') *> (Join-Path $Out 'parser-gap.txt')
    Say ("ParserNative and gap reports: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + ((Select-String -Path (Join-Path $Out 'parser-gap.txt') -Pattern '^check' | ForEach-Object { $_.Line.Substring(0, [Math]::Min(150, $_.Line.Length)) }) -join '; '))
}
if ($run -contains 'SelfHost') {
    $t.Restart()
    & dotnet run -c Release --no-build --project tests\SelfHost *> (Join-Path $Out 'selfhost.txt')
    $rc = $LASTEXITCODE
    $m = Select-String -Path (Join-Path $Out 'selfhost.txt') -Pattern '^(PASS|FAIL)' | Select-Object -Last 1
    Say ("SelfHost: exit $rc, $([int]$t.Elapsed.TotalSeconds) s; " + $(if ($m) { $m.Line.Substring(0, [Math]::Min(220, $m.Line.Length)) } else { (Get-Content (Join-Path $Out 'selfhost.txt') -Tail 2) -join ' ' }))
}
if ($run -contains 'PascalNative') {
    $t.Restart()
    $platformDir = Join-Path $Root 'tests\SelfHost\bin\Release\net10.0\work\platform'
    if ($run -contains 'SelfHost' -and $rc -eq 0 -and (Test-Path (Join-Path $platformDir 'NativeCompiler.Platform.nlib'))) {
        & dotnet run -c Release --no-build --project tests\PascalNative -- --platform-dir $platformDir *> (Join-Path $Out 'PascalNative.txt')
    } else {
        & dotnet run -c Release --no-build --project tests\PascalNative *> (Join-Path $Out 'PascalNative.txt')
    }
    $m = Select-String -Path (Join-Path $Out 'PascalNative.txt') -Pattern '^(PASS|FAIL)' | Select-Object -Last 1
    Say ("PascalNative: exit $LASTEXITCODE, $([int]$t.Elapsed.TotalSeconds) s; " + $(if ($m) { $m.Line.Substring(0, [Math]::Min(220, $m.Line.Length)) } else { (Get-Content (Join-Path $Out 'PascalNative.txt') -Tail 2) -join ' ' }))
}
Finish 0

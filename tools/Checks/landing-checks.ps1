# landing-checks.ps1 - which checks a change could affect (the user, 2026-12-29: a test that could not possibly have been affected by a task
# is not run). main-checks.ps1 and worktree-checks.ps1 dot-source it; main-checks.ps1 -List shows the choice for a landing and runs nothing.
# $LandingRules is the table: a changed file takes the first rule whose pattern its path (with /) matches, and the landing the union. A file
# no rule names takes every check, so a new part of the tree is checked whole until it gets a rule. README.md says why each rule is so.

# The order the scripts run them in. "build" is DevTools.slnx in Release, which every other check needs. "Tier" is what main-checks.ps1 runs
# itself; the rest are the suites a task runs (worktree-checks.ps1 runs them too, but for PlatformDrivers).
$LandingTier = 'NativeExecution', 'ParserGap', 'SelfHost', 'PascalNative'
$LandingSuites = 'CaesarParser', 'CExecution', 'CNative', 'IRVerifier', 'FrontendContract', 'RuntimeOwnership', 'Exceptions', 'Helpers', 'Generics', 'Modules',
    'PascalParser', 'PascalSemantics', 'PascalExecution', 'PlatformDrivers'
$LandingPlatform = 'CExecution', 'CNative', 'FrontendContract', 'RuntimeOwnership', 'Exceptions', 'Generics', 'Modules', 'PascalExecution', 'PlatformDrivers'
$LandingPascal = 'PascalNative', 'FrontendContract', 'PascalSemantics', 'PascalExecution', 'PlatformDrivers'
$LandingCsharp = $LandingTier + 'CNative', 'FrontendContract', 'Modules', 'PlatformDrivers'

$LandingRules = @(
    # Documents, the website and what only packages: no build, no check (AGENTS.md, section 7).
    @{ Match = '\.md$|^Documents/|^website/|^\.github/|^Archives/|^LICENSE$|^\.gitignore$'; Checks = @() }
    @{ Match = '^build\.bat$|^tools/(release|export-public)\.ps1$|^tools/fetch-toolchains\.sh$|^tests/SelfHost/(layout[^/]*\.sh$|clean-machine/|installer/)'; Checks = @() }
    # The platform: every compiler and every program is built by it.
    @{ Match = '^src/core/NativeCompiler\.Helpers/'; Checks = @('build') + $LandingTier + $LandingPlatform + 'Helpers' }
    @{ Match = '^src/core/NativeCompiler\.HNIR/'; Checks = @('build') + $LandingTier + $LandingPlatform + 'IRVerifier', 'PascalSemantics' }
    @{ Match = '^src/core/NativeCompiler\.(FrontendContract|Modules)/'; Checks = @('build') + $LandingTier + $LandingPlatform + 'PascalSemantics' }
    @{ Match = '^src/core/'; Checks = @('build') + $LandingTier + $LandingPlatform }
    # C#: its frontend also builds npas natively (PascalNative) and the native core.
    @{ Match = '^src/frontends/csharp/NativeCSharp\.Compiler/'; Checks = 'build', 'ParserGap', 'SelfHost', 'FrontendContract', 'PlatformDrivers' }
    @{ Match = '^src/frontends/csharp/NativeCSharp\.Helpers/'; Checks = @('build') + $LandingCsharp + 'Helpers' }
    @{ Match = '^src/frontends/csharp/'; Checks = @('build') + $LandingCsharp }
    # The core and the math library: in every C# program, in npas, and what Pascal's run-time library copies or calls.
    @{ Match = '^runtime/'; Checks = @('build') + $LandingCsharp + 'PascalSemantics', 'PascalExecution', 'CExecution' }
    # Pascal: nothing of it is in ncs or in a C# program.
    @{ Match = '^src/frontends/pascal/NativePascal\.Parser/'; Checks = @('build', 'PascalParser') + $LandingPascal }
    @{ Match = '^src/frontends/pascal/'; Checks = @('build') + $LandingPascal }
    # C: nothing of the other languages references it.
    @{ Match = '^src/frontends/c/NativeC\.Parser/'; Checks = 'build', 'CaesarParser', 'CExecution', 'CNative' }
    @{ Match = '^src/frontends/c/'; Checks = 'build', 'CExecution', 'CNative' }
    # ncp: SelfHost builds its native launcher.
    @{ Match = '^src/NativeCompiler\.Compiler/'; Checks = 'build', 'SelfHost', 'FrontendContract', 'PlatformDrivers' }
    # The checks themselves, and what several of them share.
    @{ Match = '^tests/NativeExecution/ExceptionsSeen\.cs$'; Checks = 'build', 'NativeExecution', 'PascalExecution' }
    @{ Match = '^tests/(ParserNative|Parser)/'; Checks = 'build', 'ParserGap' }
    @{ Match = '^tests/(NativeExecution|SelfHost|PascalNative|IRVerifier|FrontendContract|RuntimeOwnership|Exceptions|Helpers|Generics|Modules|PascalParser|PascalSemantics|PascalExecution|PlatformDrivers|CaesarParser|CExecution|CNative)/'; Checks = 'build', '$1' }
    # How much of the machine the harnesses take, not what they check.
    @{ Match = '^tests/(ProcessorLimit\.cs|Directory\.Build\.props)$'; Checks = , 'build' }
    @{ Match = '^tests/Binder(Native)?/'; Checks = , 'build' }
    @{ Match = '^tools/RoslynDependencyAudit/reports/'; Checks = @() }
    @{ Match = '^tools/FrontendGapReport/(?!(ExtractedParser|RuntimeLibrary|CompilerSources)\.cs$)'; Checks = 'build', 'ParserGap' }
    @{ Match = '^tools/(FrontendGapReport|RoslynDependencyAudit)/'; Checks = 'build', 'ParserGap', 'SelfHost' }
    @{ Match = '^tools/Checks/parser-gap\.sh$'; Checks = 'build', 'ParserGap' }
    @{ Match = '^tools/Checks/'; Checks = @() }
    # A generator or a measuring tool: what it writes is checked where it is committed.
    @{ Match = '^tools/.*\.(cs|csproj)$'; Checks = , 'build' }
    @{ Match = '^tools/'; Checks = @() }
    # The icon resource is linked into the native ncs and npas; the .ico into the SDK's launchers.
    @{ Match = '^Graphics/NCP\.res$'; Checks = 'build', 'SelfHost', 'PascalNative' }
    @{ Match = '^Graphics/NCP\.ico$'; Checks = , 'build' }
    @{ Match = '^Graphics/'; Checks = @() }
    @{ Match = '^upstream/core-math'; Checks = @() }
    @{ Match = '^DevTools\.slnx$'; Checks = , 'build' }
)

# The checks the files could affect, in the order they run: 'build' first.
function Get-LandingChecks([string[]]$Changed) {
    $chosen = @{}
    foreach ($file in $Changed) {
        $rule = $null
        foreach ($r in $LandingRules) { if ($file -match $r.Match) { $rule = $r; break } }
        $names = if ($null -eq $rule) { @('build') + $LandingTier + $LandingSuites } else { $rule.Checks }
        $folder = if ($file -match '^tests/([^/]+)/') { $Matches[1] } else { '' }
        foreach ($name in $names) { $chosen[$name.Replace('$1', $folder)] = $true }
    }
    @(@('build') + $LandingTier + $LandingSuites | Where-Object { $chosen.ContainsKey($_) })
}

# The files the commits since $Base changed; a renamed one under both its names. Throws where git does not know $Base.
function Get-LandingFiles([string]$Base) {
    $changed = @(git diff --name-only --no-renames $Base HEAD --)
    if ($LASTEXITCODE -ne 0) { throw "git does not know the commit '$Base'" }
    $changed
}

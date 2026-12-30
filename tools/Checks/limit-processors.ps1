# limit-processors.ps1 - keeps this PowerShell, and all it starts, within 40% of the machine's logical processors (the user, 2026-12-29;
# AGENTS.md, section 1, "Sharing the Machine"). The check scripts use it; for a command of your own:
#   . tools\Checks\limit-processors.ps1; Enter-ProcessorLimit; dotnet build DevTools.slnx -c Release
# The limit is the process's affinity, which what it starts inherits (tests\ProcessorLimit.cs says more), so it holds for the sum of what
# runs at once. A compiler or MSBuild server left running from another shell would not have it, and one started here would keep it, so
# builds under the limit use none.
$ProcessorLimitVariables = @{ MSBUILDDISABLENODEREUSE = '1'; UseSharedCompilation = 'false'; DOTNET_CLI_USE_MSBUILD_SERVER = '0' }

function Enter-ProcessorLimit {
    $self = [Diagnostics.Process]::GetCurrentProcess()
    $script:ProcessorLimitBefore = @{ Affinity = $self.ProcessorAffinity; Variables = @{} }
    $total = (Get-CimInstance Win32_ComputerSystem).NumberOfLogicalProcessors
    $most = [Math]::Max(1, [Math]::Floor([Math]::Min($total, 64) * 2 / 5))
    # The highest-numbered of the processors this process may run on; within a limit already, no fewer.
    $mine = $self.ProcessorAffinity.ToInt64()
    $kept = [long]0
    $count = 0
    for ($i = 63; $i -ge 0 -and $count -lt $most; $i--) {
        $bit = [long]1 -shl $i
        if ($mine -band $bit) { $kept = $kept -bor $bit; $count++ }
    }
    $self.ProcessorAffinity = [IntPtr]$kept
    foreach ($name in $ProcessorLimitVariables.Keys) {
        $script:ProcessorLimitBefore.Variables[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $ProcessorLimitVariables[$name])
    }
    "$count of $total logical processors"
}

# Gives the shell back what it had, for a script run in a shell that goes on.
function Exit-ProcessorLimit {
    if ($null -eq $script:ProcessorLimitBefore) { return }
    [Diagnostics.Process]::GetCurrentProcess().ProcessorAffinity = $script:ProcessorLimitBefore.Affinity
    foreach ($name in $script:ProcessorLimitBefore.Variables.Keys) {
        [Environment]::SetEnvironmentVariable($name, $script:ProcessorLimitBefore.Variables[$name])
    }
    $script:ProcessorLimitBefore = $null
}

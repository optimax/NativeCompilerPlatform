# Safely removes a worktree or scratch folder under artifacts\ without following junctions/reparse points
# into the main checkout's toolchains, upstream\roslyn, or upstream\runtime.
#
# Steps enforced for every target path:
#   1. Walk the tree without following reparse points and remove every junction via `cmd /c rmdir`
#      (refusing to invoke `rmdir` on any path that is not a reparse point).
#   2. Re-scan without following reparse points and abort if any reparse point remains.
#   3. Remove the registered git worktree (`git worktree remove --force`) or folder, and optionally
#      delete the worktree's branch (`-DeleteBranch`, with `-ForceBranch` for `-D`).
#
# Usage:
#   & D:\PROJECTS\DevTools\tools\Checks\remove-worktree.ps1 -Path D:\PROJECTS\DevTools\artifacts\<name> [-DeleteBranch] [-ForceBranch]
param(
    [Parameter(Mandatory = $true)][string]$Path,
    [switch]$DeleteBranch,
    [switch]$ForceBranch
)

$ErrorActionPreference = 'Stop'

$commonGit = (git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir 2>$null).Trim()
if ($commonGit) {
    $repoRoot = [System.IO.Path]::GetFullPath((Join-Path $commonGit '..'))
} else {
    $repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
}
$artifactsRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot 'artifacts'))
$target = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')

if (-not ($target.StartsWith($artifactsRoot + '\', [System.StringComparison]::OrdinalIgnoreCase))) {
    [Console]::Error.WriteLine("Refusing to remove path outside '$artifactsRoot': '$target'")
    exit 2
}

if (-not (Test-Path -LiteralPath $target)) {
    [Console]::Error.WriteLine("Path does not exist: '$target'")
    exit 1
}

function Get-ReparsePoints([string]$rootDir) {
    $found = New-Object System.Collections.Generic.List[string]
    $rootAttr = [System.IO.File]::GetAttributes($rootDir)
    if (($rootAttr -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        $found.Add($rootDir)
        return $found
    }
    if (($rootAttr -band [System.IO.FileAttributes]::Directory) -eq 0) {
        return $found
    }
    $stack = New-Object System.Collections.Generic.Stack[string]
    $stack.Push($rootDir)
    while ($stack.Count -gt 0) {
        $cur = $stack.Pop()
        $dirs = $null
        try {
            $dirs = [System.IO.Directory]::GetDirectories($cur)
        } catch {
            continue
        }
        foreach ($d in $dirs) {
            try {
                $attr = [System.IO.File]::GetAttributes($d)
            } catch {
                continue
            }
            if (($attr -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                $found.Add($d)
            } else {
                $stack.Push($d)
            }
        }
    }
    return $found
}

function Remove-JunctionOnly([string]$junctionPath) {
    $attr = [System.IO.File]::GetAttributes($junctionPath)
    if (($attr -band [System.IO.FileAttributes]::ReparsePoint) -eq 0) {
        throw "Refusing to remove non-reparse-point path as junction: '$junctionPath'"
    }
    cmd /c rmdir "$junctionPath"
    if ($LASTEXITCODE -ne 0 -or (Test-Path -LiteralPath $junctionPath)) {
        throw "Failed to remove junction '$junctionPath' (exit $LASTEXITCODE)"
    }
}

# Detect if target is a single file (e.g. a loose report file in artifacts\)
$targetAttr = [System.IO.File]::GetAttributes($target)
if (($targetAttr -band [System.IO.FileAttributes]::Directory) -eq 0) {
    if (($targetAttr -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "Refusing to delete file reparse point unexpectedly: '$target'"
    }
    Remove-Item -LiteralPath $target -Force
    Write-Host "Removed file: $target"
    exit 0
}

# Step 1: Discover and remove every reparse point / junction without following them.
$reparsePoints = Get-ReparsePoints $target
foreach ($rp in $reparsePoints) {
    Remove-JunctionOnly $rp
    Write-Host "  unlinked junction: $rp"
}

# If the target itself was a junction, it is already gone.
if (-not (Test-Path -LiteralPath $target)) {
    Write-Host "Removed junction root: $target"
    exit 0
}

# Step 2: Re-scan and confirm ZERO reparse points remain before any recursive removal.
$remaining = Get-ReparsePoints $target
if ($remaining.Count -gt 0) {
    Write-Error "Aborting: $($remaining.Count) reparse point(s) remain under '$target': $($remaining -join ', ')"
    exit 1
}

# Step 3: Check whether $target is a registered git worktree and capture its branch.
$isWorktree = $false
$branchName = $null
$porcelain = git -C $repoRoot worktree list --porcelain
$curWt = $null
$curBranch = $null
foreach ($line in $porcelain) {
    if ($line -like 'worktree *') {
        $curWt = [System.IO.Path]::GetFullPath($line.Substring(9).Trim()).TrimEnd('\', '/')
        $curBranch = $null
    } elseif ($line -like 'branch refs/heads/*') {
        $curBranch = $line.Substring('branch refs/heads/'.Length).Trim()
    } elseif ($line -eq '') {
        if ($curWt -and $curWt.Equals($target, [System.StringComparison]::OrdinalIgnoreCase)) {
            $isWorktree = $true
            $branchName = $curBranch
            break
        }
        $curWt = $null
        $curBranch = $null
    }
}
if (-not $isWorktree -and $curWt -and $curWt.Equals($target, [System.StringComparison]::OrdinalIgnoreCase)) {
    $isWorktree = $true
    $branchName = $curBranch
}

if ($isWorktree) {
    git -C $repoRoot worktree remove --force "$target"
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "git worktree remove returned $LASTEXITCODE for '$target'; pruning and removing remaining directory after reparse-point check."
        git -C $repoRoot worktree prune
    }
}

if (Test-Path -LiteralPath $target) {
    $remainingAfter = Get-ReparsePoints $target
    if ($remainingAfter.Count -gt 0) {
        Write-Error "Aborting: reparse point(s) found before final directory removal: $($remainingAfter -join ', ')"
        exit 1
    }
    cmd /c rd /s /q "$target"
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
}

if ($isWorktree) {
    git -C $repoRoot worktree prune
}

if ($DeleteBranch -and $branchName -and ($branchName -ne 'main')) {
    $flag = if ($ForceBranch) { '-D' } else { '-d' }
    git -C $repoRoot branch $flag $branchName
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to delete branch '$branchName' with git branch $flag"
        exit $LASTEXITCODE
    }
    Write-Host "Removed worktree and branch '$branchName': $target"
} else {
    Write-Host "Removed: $target"
}

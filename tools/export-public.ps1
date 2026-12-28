<#
.SYNOPSIS
Exports a clean NativeCompilerPlatform public repository tree from a DevTools commit.

.DESCRIPTION
Archives a pinned DevTools commit (default: HEAD) into an isolated staging directory with
no internal agent workflow files (AGENTS.md, CLAUDE.md, MEMORY.md, HANDOFF*.md, TO-DO*.md,
DONE*.md, or per-component HANDOFF.md files) and no private DevTools git history.

Optionally initializes a fresh single-commit git repository (-InitGit) and verifies that
the exported tree builds in Release mode and passes core no-LLVM conformance checks (-Verify).

.EXAMPLE
.\tools\export-public.ps1 -Verify
.\tools\export-public.ps1 -Commit HEAD -OutputDir artifacts\NativeCompilerPlatform -InitGit -Verify
#>
param(
    [string]$Commit = 'HEAD',
    [string]$OutputDir = '',
    [string]$CommitMessage = 'Initial public export of Native Compiler Platform (0.1 preview)',
    [switch]$InitGit,
    [switch]$Verify,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$winTar = Join-Path $env:SystemRoot 'System32\tar.exe'
if (-not (Test-Path $winTar)) { throw "Windows tar.exe not found at $winTar" }

$resolvedCommit = (git -C $root rev-parse --verify "$Commit^{commit}" 2>$null)
if ($LASTEXITCODE -ne 0 -or -not $resolvedCommit) {
    throw "Cannot resolve git commit '$Commit'."
}
$shortCommit = (git -C $root rev-parse --short=9 $resolvedCommit).Trim()

if ($OutputDir -eq '') {
    $OutputDir = Join-Path $root 'artifacts\NativeCompilerPlatform'
} elseif (-not [IO.Path]::IsPathRooted($OutputDir)) {
    $OutputDir = Join-Path $root $OutputDir
}

if (Test-Path $OutputDir) {
    if (-not $Force) {
        throw "Output directory already exists: $OutputDir (pass -Force to replace it)."
    }
    Remove-Item -Recurse -Force $OutputDir
}
New-Item -ItemType Directory -Force $OutputDir | Out-Null

$tmpTar = Join-Path ([IO.Path]::GetTempPath()) "ncp-public-export-$shortCommit-$PID.tar"
try {
    & git -C $root archive --format=tar --output=$tmpTar $resolvedCommit
    if ($LASTEXITCODE -ne 0) { throw "git archive failed (exit $LASTEXITCODE)." }

    & $winTar -xf $tmpTar -C $OutputDir
    if ($LASTEXITCODE -ne 0) { throw "tar extraction failed (exit $LASTEXITCODE)." }
} finally {
    if (Test-Path $tmpTar) { Remove-Item -Force $tmpTar }
}

# Remove internal agent and operational files from the exported tree.
$rootExcludes = @(
    'AGENTS.md',
    'CLAUDE.md',
    'MEMORY.md',
    'HANDOFF.md',
    'HANDOFF-PAS.md',
    'TO-DO.md',
    'TO-DO-PAS.md',
    'DONE.md',
    'DONE-PAS.md'
)
$removed = 0
foreach ($name in $rootExcludes) {
    $p = Join-Path $OutputDir $name
    if (Test-Path $p) {
        Remove-Item -Force $p
        $removed++
    }
}

$nestedHandoffs = Get-ChildItem -Path $OutputDir -Recurse -File -Filter 'HANDOFF*.md'
foreach ($f in $nestedHandoffs) {
    Remove-Item -Force $f.FullName
    $removed++
}

# Sanity-check that zero forbidden internal agent files remain anywhere in the export.
$forbiddenPatterns = @('AGENTS.md', 'CLAUDE.md', 'MEMORY.md', '*HANDOFF*.md', 'TO-DO*.md', 'DONE*.md')
$leaked = @()
foreach ($pat in $forbiddenPatterns) {
    $leaked += Get-ChildItem -Path $OutputDir -Recurse -File -Filter $pat
}
if ($leaked.Count -gt 0) {
    $list = ($leaked | ForEach-Object { $_.FullName }) -join '; '
    throw "Internal agent files still present in export: $list"
}

$allFiles = @(Get-ChildItem -Path $OutputDir -Recurse -File)
$totalMb = [Math]::Round((($allFiles | Measure-Object -Property Length -Sum).Sum / 1MB), 2)
Write-Output "Exported $shortCommit -> $OutputDir ($($allFiles.Count) files, $totalMb MB; removed $removed internal files)"

if ($InitGit) {
    & git -C $OutputDir init -q -b main
    if ($LASTEXITCODE -ne 0) { throw "git init failed." }

    $gitName = (& git -C $root config user.name).Trim()
    $gitEmail = (& git -C $root config user.email).Trim()
    if (-not $gitName) { $gitName = 'Native Compiler Platform' }
    if (-not $gitEmail) { $gitEmail = 'noreply@nativecompiler.org' }

    $submodules = @(& git -C $root ls-tree -r $resolvedCommit | Where-Object { $_ -match '^160000 commit ' })
    $subFile = Join-Path ([IO.Path]::GetTempPath()) "ncp-submodules-$shortCommit-$PID.txt"
    $pyFile = Join-Path ([IO.Path]::GetTempPath()) "ncp-fastimport-$shortCommit-$PID.py"
    try {
        [IO.File]::WriteAllLines($subFile, $submodules)
        $pyScript = @'
import os, subprocess, sys, time
from pathlib import Path

out_dir = Path(sys.argv[1])
sub_file = Path(sys.argv[2])
name, email, message = sys.argv[3], sys.argv[4], sys.argv[5]
ts = int(time.time())

proc = subprocess.Popen(
    ['git', '-C', str(out_dir), 'fast-import', '--quiet'],
    stdin=subprocess.PIPE,
)
w = proc.stdin
msg_bytes = message.encode('utf-8')
w.write(b'commit refs/heads/main\n')
w.write(f'committer {name} <{email}> {ts} +0000\n'.encode('utf-8'))
w.write(f'data {len(msg_bytes)}\n'.encode('utf-8'))
w.write(msg_bytes + b'\n')

for root_dir, dirs, files in os.walk(out_dir):
    dirs[:] = sorted(d for d in dirs if d != '.git')
    for fname in sorted(files):
        fpath = Path(root_dir) / fname
        rel = fpath.relative_to(out_dir).as_posix()
        mode = b'100755' if rel.endswith('.sh') else b'100644'
        data = fpath.read_bytes()
        if rel.endswith('.bat') or rel.endswith('.cmd'):
            data = data.replace(b'\r\n', b'\n')
        w.write(b'M ' + mode + b' inline ' + rel.encode('utf-8') + b'\n')
        w.write(f'data {len(data)}\n'.encode('utf-8'))
        w.write(data + b'\n')

for line in sub_file.read_text(encoding='utf-8').splitlines():
    line = line.strip()
    if not line:
        continue
    left, rel = line.split('\t', 1)
    sha = left.split()[2]
    w.write(f'M 160000 {sha} {rel}\n'.encode('utf-8'))

w.write(b'done\n')
w.close()
sys.exit(proc.wait())
'@
        [IO.File]::WriteAllText($pyFile, $pyScript, [Text.UTF8Encoding]::new($false))
        & python $pyFile $OutputDir $subFile $gitName $gitEmail $CommitMessage
        if ($LASTEXITCODE -ne 0) { throw "git fast-import failed (exit $LASTEXITCODE)." }
    } finally {
        if (Test-Path $subFile) { Remove-Item -Force $subFile }
        if (Test-Path $pyFile) { Remove-Item -Force $pyFile }
    }

    & git -C $OutputDir -c core.autocrlf=false -c core.longpaths=true reset --mixed -q HEAD
    if ($LASTEXITCODE -ne 0) { throw "git reset --mixed failed." }
    $dirty = & git -C $OutputDir -c core.autocrlf=false -c core.longpaths=true status --porcelain --ignore-submodules=all
    if ($dirty) { throw "Exported repository working tree is not clean after fast-import." }
    Write-Output "Initialized clean single-commit git repository in $OutputDir ($($submodules.Count) submodule gitlinks preserved)"
}

if ($Verify) {
    Push-Location $OutputDir
    try {
        Write-Output '[verify] dotnet build DevTools.slnx -c Release'
        & dotnet build DevTools.slnx -c Release -v q -nologo
        if ($LASTEXITCODE -ne 0) { throw "Exported build failed (exit $LASTEXITCODE)." }

        Write-Output '[verify] decision_inventory.py --check'
        & python tools/DecisionInventory/decision_inventory.py --check
        if ($LASTEXITCODE -ne 0) { throw "decision_inventory.py --check failed." }

        Write-Output '[verify] AsterSyntax/generate.py --check'
        & python tools/AsterSyntax/generate.py --check
        if ($LASTEXITCODE -ne 0) { throw "AsterSyntax/generate.py --check failed." }

        foreach ($suite in 'IRVerifier', 'Helpers', 'Modules', 'PascalParser') {
            Write-Output "[verify] tests/$suite"
            & dotnet run -c Release --no-build --project "tests\$suite"
            if ($LASTEXITCODE -ne 0) { throw "tests/$suite failed (exit $LASTEXITCODE)." }
        }
        Write-Output 'PASS: exported NativeCompilerPlatform tree verified cleanly.'
    } finally {
        Pop-Location
    }
}

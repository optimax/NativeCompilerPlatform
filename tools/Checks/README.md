# Checks

The scripts that run main's checks and a landing line's full check (TO-DO "Tools: Main's Checks and a Worktree's Checks as Scripts in the Repository"). Run them from PowerShell, not from Git's bash: under Git's bash, NativeExecution's checks of a program's console output fail on its encoding.

```powershell
& D:\PROJECTS\DevTools\tools\Checks\main-checks.ps1 -Stage2
& D:\PROJECTS\DevTools\tools\Checks\worktree-checks.ps1 -Root D:\PROJECTS\DevTools\artifacts\<worktree> -Out D:\PROJECTS\DevTools\artifacts\m10-measure\<name>
```

Each script finds the checkout from its own location, runs `dotnet` in it, writes each step's output to a file of its own, and adds one line a step to a log: the time, the step, its exit code, its seconds and its verdict (the last line of the suite, or the `PASS:`/`FAIL:` line). A script stops where the build fails, and `main-checks.ps1` also where SelfHost fails. NativeExecution or PascalExecution that died (a fail-fast that names no exception: the root `implementation.md`'s trap "Process terminated.") leaves its log of the exceptions thrown and the tests begun and ended beside its executable, `exceptions-seen.log`; the script moves it beside the step's output as `<step>-exceptions-seen.log` (`ne-joined`, `ne-shared`, `mc-ne`, `PascalExecution`) and says so in the step's line. A step takes minutes, so run the scripts in the background and read the log.

## main-checks.ps1

Main's checks, tiered (`implementation.md`, section 8; user decisions of 2026-11-12 and 2026-12-13), on the checkout it is in, which is `main`'s:

- every landing: the solution in Release, `tests\NativeExecution` (its executable, so that it runs what the build made), `parser-gap.sh` (`tests\ParserNative` and the gap reports of the parser and of the compiler, by `tools\FrontendGapReport`), `tests\SelfHost` (Stage 1, shared-platform default: `NativeCore.dll` + `NativeCompiler.Platform.dll` + thin `ncs.exe`), and `tests\PascalNative -- --platform-dir <SelfHost\work\platform>` (thin `npas.exe` linked against `SelfHost`'s `NativeCore.dll` and `NativeCompiler.Platform.dll`, checked to import `LLVM-C.dll` only in `NativeCompiler.Platform.dll` and to build a program as Stage 0 does); a landing is pushed once this tier passes;
- `-Stage2`: also `tests\SelfHost --stage2`, after a landing that changes the compiler itself in `src\core` or `src\frontends`, and before a milestone or an ABI freeze (a Stage 2 failure is bisected and fixed as a task of its own);
- `-Since <commit>`: `--stage2` too if the commits since `<commit>` change `src\core` or `src\frontends`;
- `-Stage2Only`: the build and `--stage2` alone, the daily run after 3 am on `main` as it is then, logged to `stage2.log`;
- `-SelfHostOnly`: the build and SelfHost Stage 1 alone, where the tier's other steps passed on the same code.

The log is `artifacts\m10-measure\main\main-checks.log`; each step's output is beside it (`mc-build.txt`, `mc-ne.txt`, `mc-parser.txt`, `mc-pascalnative.txt`, `mc-selfhost.txt`, `mc-stage2.txt`), and a Stage 2 run's date, commit and result go to `stage2-last.txt`. The gap reports rewrite `tools\RoslynDependencyAudit\reports`; main's checks commit them as they wrote them.

## worktree-checks.ps1

A landing line's or a task's full check, more than main's Stage 1 tier: the solution in Release, the suites `tests\IRVerifier`, `FrontendContract`, `RuntimeOwnership`, `Exceptions`, `Helpers`, `Generics` and `Modules`, NativeExecution joined, the core's DLL at -O2 by the checkout's own `ncs` (`--emit-core-dll`) and NativeExecution against it (`--shared-core`), `tests\PascalParser`, `PascalSemantics` and `PascalExecution`, `parser-gap.sh`, `tests\SelfHost` (Stage 1, shared-platform default), and `tests\PascalNative` (reusing `SelfHost`'s `work\platform` when built, else standalone). PascalNative's own checks run, not `tests\PascalExecution --compiler` through the native `npas`, which the Pascal line runs.

- `-Root`: the checkout, by default the one the script is in. A worktree's own copy checks the worktree; `main`'s copy checks any worktree it is given, one made before the scripts came too.
- `-Out`: the folder of the log (`checks.log`) and the steps' outputs, by default `<Root>\artifacts\checks`.

A worktree under `artifacts` needs, before the check, what `tests\SelfHost`, `tests\ParserNative` and `tools\FrontendGapReport` read from the main checkout's submodules: its empty `upstream\roslyn` and `upstream\runtime` made junctions to the main checkout's (`cmd /c rmdir` the empty folder, then `New-Item -ItemType Junction`). `ExtractedParser.Load` maps the Roslyn extraction's paths through the junction (the root `implementation.md`, the trap "The Roslyn extraction belongs to the checkout that made it"); a change that makes the compiler reach a Roslyn member it did not reach before needs `run-compiler-audit.sh` in the main checkout first (the trap "The Roslyn extraction follows what the compiler reaches"). Git in such a worktree wants `-c diff.ignoreSubmodules=all`. The gap reports rewrite the worktree's `tools\RoslynDependencyAudit\reports`; restore them (`git restore tools/RoslynDependencyAudit/reports`) before a rebase.

## parser-gap.sh

`parser-gap.sh <root>`: builds `tests\ParserNative` and `tools\FrontendGapReport`, then runs ParserNative, the gap report of the parser and the gap report of the compiler (`--compiler`), each to `artifacts\logs\check-<name>.log`, with a line `check <name> rc=<exit> <seconds>s: <its last line>` each. It stops at a gap report that fails and exits with the number that failed. Both scripts run it by Git's bash (`Program Files\Git\bin\bash.exe`).

## remove-worktree.ps1

Safely removes a worktree, scratch folder, or loose file under `artifacts\` without following junctions into the main checkout's `toolchains`, `upstream\roslyn`, or `upstream\runtime`:

```powershell
& D:\PROJECTS\DevTools\tools\Checks\remove-worktree.ps1 -Path D:\PROJECTS\DevTools\artifacts\<name> [-DeleteBranch] [-ForceBranch]
```

Always use `remove-worktree.ps1` rather than `Remove-Item -Recurse`, `rm -rf`, Explorer, or bare `git worktree remove`: it walks the target without following reparse points, unlinks only verified reparse points via `cmd /c rmdir`, re-scans to confirm zero reparse points remain, and only then removes the worktree or folder (and optionally deletes its branch).

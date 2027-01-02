# Checks

The scripts that run main's checks and a landing line's full check (TO-DO "Tools: Main's Checks and a Worktree's Checks as Scripts in the Repository"). Run them from PowerShell, not from Git's bash: under Git's bash, NativeExecution's checks of a program's console output fail on its encoding.

```powershell
& D:\PROJECTS\DevTools\tools\Checks\main-checks.ps1 -Stage2
& D:\PROJECTS\DevTools\tools\Checks\worktree-checks.ps1 -Root D:\PROJECTS\DevTools\artifacts\<worktree> -Out D:\PROJECTS\DevTools\artifacts\m10-measure\<name>
```

Each script finds the checkout from its own location, runs `dotnet` in it, writes each step's output to a file of its own, and adds one line a step to a log: the time, the step, its exit code, its seconds and its verdict (the last line of the suite, or the `PASS:`/`FAIL:` line). A script stops where the build fails, and `main-checks.ps1` also where SelfHost fails. NativeExecution or PascalExecution that died (a fail-fast that names no exception: the root `implementation.md`'s trap "Process terminated.") leaves its log of the exceptions thrown and the tests begun and ended beside its executable, `exceptions-seen.log`; the script moves it beside the step's output as `<step>-exceptions-seen.log` (`ne-joined`, `ne-shared`, `mc-ne`, `PascalExecution`) and says so in the step's line. A step takes minutes, so run the scripts in the background and read the log.

## limit-processors.ps1

Keeps a PowerShell, and all it starts, within 40% of the machine's logical processors (the root `implementation.md`, section 3, "At most 40% of the processors"). `main-checks.ps1` and `worktree-checks.ps1` enter the limit before the build, log how many processors it leaves, and give the shell back what it had at their end. For a command of your own:

```powershell
. tools\Checks\limit-processors.ps1; Enter-ProcessorLimit
dotnet build DevTools.slnx -c Release
```

## landing-checks.ps1

Which checks a change could affect (the user, 2026-12-29: "If a test could not possibly have been affected by a task, it should not be run"; `AGENTS.md`, section 7). It holds the table `$LandingRules`, which `main-checks.ps1` and `worktree-checks.ps1` read: a changed file takes the first rule its path matches, and a landing the checks of all its files. What the table says, and why:

| Changed | Of main's tier | The task's own suites |
|---|---|---|
| `src\core` | all: the platform builds every compiler and every program | `CExecution`, `CNative`, `FrontendContract`, `RuntimeOwnership`, `Exceptions`, `Generics`, `Modules`, `PascalExecution`, `PlatformDrivers`; also `IRVerifier` (HNIR), `PascalSemantics` (HNIR, the frontend contract, the modules), `Helpers` (the platform's helpers) |
| `src\frontends\csharp`: the frontend and its helpers | all: it builds the core, `ncs` and, natively, `npas` and `nc` | `CNative`, `FrontendContract`, `Modules`, `PlatformDrivers`; `Helpers` for the helpers |
| `src\frontends\csharp\NativeCSharp.Compiler` | the gap reports and SelfHost, which read its source | `FrontendContract`, `PlatformDrivers` |
| `runtime` | all: the core is in every C# program and in `npas` | the C# frontend's, `PascalSemantics` (which compares the Unicode tables), `PascalExecution` and `CExecution` (whose math is CoreMath's) |
| `src\frontends\pascal` | PascalNative: nothing of Pascal is in `ncs` or in a C# program | `FrontendContract`, `PascalSemantics`, `PascalExecution`, `PlatformDrivers`; `PascalParser` for Aster |
| `src\frontends\c` | nothing: no other language's project references C's | `CExecution`, `CNative`; `CaesarParser` for Caesar |
| `src\NativeCompiler.Compiler` | SelfHost, which builds the native `ncp` | `FrontendContract`, `PlatformDrivers` |
| `tests\<suite>` | that suite, where it is of the tier | that suite |
| `tools\RoslynDependencyAudit`, and the files of `tools\FrontendGapReport` that load the extraction | the gap reports and SelfHost, which compile the extraction through them; the gap reports alone for the rest of the tool | |
| `Graphics\NCP.res` | SelfHost and PascalNative, which link it | |
| other C# under `tools`, `DevTools.slnx` | the build | |
| documents, the website, packaging scripts, `tools\Checks` | nothing; a script is verified by running it | |
| anything else: the submodules and their pins, a new folder | all | all |

No check runs for every code change; the build does for every change of what it compiles. A new project or folder is checked whole until it gets a rule: give it one in the same change, and correct a rule when a project's references change.

## main-checks.ps1

Main's checks, tiered (`implementation.md`, section 8; user decisions of 2026-11-12, 2026-12-13 and 2026-12-29), on the checkout it is in, which is `main`'s:

- every landing, those of the following that its changes could affect (`landing-checks.ps1`): the solution in Release, `tests\NativeExecution` (its executable, so that it runs what the build made), `parser-gap.sh` (`tests\ParserNative` and the gap reports of the parser and of the compiler, by `tools\FrontendGapReport`), `tests\SelfHost` (Stage 1, shared-platform default: `NativeCore.dll` + `NativeCompiler.Platform.dll` + thin `ncs.exe`), and `tests\PascalNative -- --platform-dir <SelfHost\work\platform>` (thin `npas.exe` linked against `SelfHost`'s `NativeCore.dll` and `NativeCompiler.Platform.dll`, checked to import `LLVM-C.dll` only in `NativeCompiler.Platform.dll` and to build a program as Stage 0 does); a landing is pushed once this tier passes;
- `-Stage2`: also `tests\SelfHost --stage2`, after a landing that changes the compiler itself in `src\core` or `src\frontends`, and before a milestone or an ABI freeze (a Stage 2 failure is bisected and fixed as a task of its own);
- the landing is the commits since `-Since <commit>`, by default since `origin/main`: what is not pushed yet. The log names the checks chosen, and the task's own suites that the changes could affect too, which the script does not run. PascalNative links against the platform SelfHost built; where SelfHost is not chosen and none built since the last change that could affect it is there (`platform-last.txt`), SelfHost runs too;
- `-List`: only shows the choice, and runs nothing; `-All`: the whole tier, whatever changed;
- `-Since <commit>`: also `--stage2` if the commits since `<commit>` change `src\core` or `src\frontends`;
- `-Stage2Only`: the build and `--stage2` alone, the daily run after 3 am on `main` as it is then, logged to `stage2.log`;
- `-SelfHostOnly`: the build and SelfHost Stage 1 alone, where the tier's other steps passed on the same code.

The log is `artifacts\m10-measure\main\main-checks.log`; each step's output is beside it (`mc-build.txt`, `mc-ne.txt`, `mc-parser.txt`, `mc-pascalnative.txt`, `mc-selfhost.txt`, `mc-stage2.txt`), and a Stage 2 run's date, commit and result go to `stage2-last.txt`. The gap reports rewrite `tools\RoslynDependencyAudit\reports`; main's checks commit them as they wrote them.

## worktree-checks.ps1

A landing line's or a task's full check, more than main's Stage 1 tier, of which it runs what the branch's changes could affect (`landing-checks.ps1`): the solution in Release, the suites `tests\CaesarParser`, `CExecution`, `CNative`, `IRVerifier`, `FrontendContract`, `RuntimeOwnership`, `Exceptions`, `Helpers`, `Generics` and `Modules`, NativeExecution joined, the core's DLL at -O2 by the checkout's own `ncs` (`--emit-core-dll`) and NativeExecution against it (`--shared-core`), `tests\PascalParser`, `PascalSemantics` and `PascalExecution`, `parser-gap.sh`, `tests\SelfHost` (Stage 1, shared-platform default), and `tests\PascalNative` (reusing `SelfHost`'s `work\platform` when built, else standalone). PascalNative's own checks run, not `tests\PascalExecution --compiler` through the native `npas`, which the Pascal line runs.

- `-Root`: the checkout, by default the one the script is in. A worktree's own copy checks the worktree; `main`'s copy checks any worktree it is given, one made before the scripts came too.
- `-Out`: the folder of the log (`checks.log`) and the steps' outputs, by default `<Root>\artifacts\checks`.
- `-Since`: the commit the changes are counted from, by default where the branch left `main`; `-All`: every check, whatever changed. PlatformDrivers is never among them: the log says when to run it.

A worktree under `artifacts` needs, before the check, what `tests\SelfHost`, `tests\ParserNative` and `tools\FrontendGapReport` read from the main checkout's submodules: its empty `upstream\roslyn` and `upstream\runtime` made junctions to the main checkout's (`cmd /c rmdir` the empty folder, then `New-Item -ItemType Junction`). `ExtractedParser.Load` maps the Roslyn extraction's paths through the junction (the root `implementation.md`, the trap "The Roslyn extraction belongs to the checkout that made it"); a change that makes the compiler reach a Roslyn member it did not reach before needs `run-compiler-audit.sh` in the main checkout first (the trap "The Roslyn extraction follows what the compiler reaches"). Git in such a worktree wants `-c diff.ignoreSubmodules=all`. The gap reports rewrite the worktree's `tools\RoslynDependencyAudit\reports`; restore them (`git restore tools/RoslynDependencyAudit/reports`) before a rebase.

## parser-gap.sh

`parser-gap.sh <root>`: builds `tests\ParserNative` and `tools\FrontendGapReport`, then runs ParserNative, the gap report of the parser and the gap report of the compiler (`--compiler`), each to `artifacts\logs\check-<name>.log`, with a line `check <name> rc=<exit> <seconds>s: <its last line>` each. It stops at a gap report that fails and exits with the number that failed. Both scripts run it by Git's bash (`Program Files\Git\bin\bash.exe`).

## remove-worktree.ps1

Safely removes a worktree, scratch folder, or loose file under `artifacts\` without following junctions into the main checkout's `toolchains`, `upstream\roslyn`, or `upstream\runtime`:

```powershell
& D:\PROJECTS\DevTools\tools\Checks\remove-worktree.ps1 -Path D:\PROJECTS\DevTools\artifacts\<name> [-DeleteBranch] [-ForceBranch]
```

Always use `remove-worktree.ps1` rather than `Remove-Item -Recurse`, `rm -rf`, Explorer, or bare `git worktree remove`: it walks the target without following reparse points, unlinks only verified reparse points via `cmd /c rmdir`, re-scans to confirm zero reparse points remain, and only then removes the worktree or folder (and optionally deletes its branch).

## check-distributions.ps1

Mandatory pre-deployment release gate that verifies all six host distributions (`win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `macos-arm64`, `macos-x64`), all 20 installer/archive/symbol packages, `SHA256SUMS.txt` coverage (and SHA-256 digests with `-VerifyHashes`), and that every distribution archive contains `ncs`, `npas`, `ncp`, `NativeCore`, `NativeCompiler.Platform`, and `License.txt` (plus the prebuilt `win-x86` core in `win-x64`). Pass `-Platforms <list>` (and `-SkipChecksums` when no `SHA256SUMS.txt` is generated) only for single-host staging flows; when `-Platforms` is omitted, all six distributions are required. Invoked automatically before deploying executables by `tools\release.ps1` (all six hosts + `-VerifyHashes` before publishing to `$PublishDir`, or `-Platforms $selected` when `-PublishDir none`), `build.bat` (`-Platforms win-x64 -SkipChecksums` before copying to `%PUBLISH_DIR%`), `website\publish-website.ps1` (all six hosts + `-VerifyHashes` with `-Live -InstallersDir`, before copying anything), and `tools\publish-github-release.ps1` (all six hosts + `-VerifyHashes` before creating or uploading a GitHub Release).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File `
  D:\PROJECTS\DevTools\tools\Checks\check-distributions.ps1 `
  -InstallersDir D:\PROJECTS\DevTools\installers -VerifyHashes
```

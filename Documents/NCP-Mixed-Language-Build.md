# How `ncp` Compiles Mixed C# and Native Pascal Projects

**Status:** Implemented (`0.1`, Option A thin native dispatcher approved 2026-12-29)

This document describes the end-to-end technical pipeline that `ncp` (`ncp.exe` on Windows, `ncp` on Linux and macOS) executes when invoked on a mixed-language project containing both Native C# (`.cs`) and Native Pascal (`.pas`, `.dpr`, `.dpk`) source files, optionally alongside precompiled `.nlib` libraries.

## 1. Architecture and Binary Linkage

Native `ncp` is a thin multi-language driver compiled from `src/NativeCompiler.Compiler/NativeNcp.cs` plus a two-line synthetic entry point (`Ncp.Main`). It dynamically imports only the shared compiler platform and runtime libraries — `NativeCompiler.Platform` and `NativeCore` — together with standard OS libraries. It links neither Roslyn, nor Aster, nor `LLVM-C` directly.

| Component | Role in a mixed build |
|---|---|
| `ncp` (`src/NativeCompiler.Compiler/NativeNcp.cs`) | Thin native entry point (~6.6 MB on Windows x64); parses CLI flags, orchestrates mixed builds via `PlatformTool`, runs `.nlib`-only links in-process, and dispatches language compilation and query steps to sibling `ncs` and `npas`. |
| `NativeCompiler.Platform` (`Tool.cs`, `MixedTool.cs`) | Strictly frontend-free shared platform library holding `Tool.Read`, `PlatformTool.Main`, `PlatformTool.BuildMixed`, `NlibReader`, `NlibJoin`, generic specialization, LNIR lifetime lowering, LLVM 23.1.4 backend, and linker drivers (`lld-link`, `ld.lld`, `ld64.lld`). |
| `ncs` (`src/frontends/csharp/NativeCSharp.Compiler`) | Sibling Native C# compiler (Roslyn 5.9.0 frontend); executes C# compilation steps and owns the `bin/NativeCore.nlib` compiler-identity contract (`NC0003`). |
| `npas` (`src/frontends/pascal/NativePascal.Compiler`) | Sibling Native Pascal compiler (Aster parser + Delphi 13 frontend); executes Pascal compilation steps plus `--classify-sources` and `--show-nlib-view` queries. |

At startup, `NativeNcp.Run(args, AppContext.BaseDirectory)` registers two sibling-backed language tools with `PlatformTool.Main` (`src/core/NativeCompiler.Platform/MixedTool.cs`):

- `CSharpSiblingTool` handling `.cs`
- `PascalSiblingTool` handling `.pas`, `.dpr`, and `.dpk`

Both tools implement `ILanguageTool`, `IMixedLanguageTool`, and `IExternalBuildTool` (`src/core/NativeCompiler.Platform/Tool.cs`). Because all CLI parsing, option validation, error reporting, and multi-language orchestration live in `NativeCompiler.Platform`, native `ncp` shares the exact same rules and diagnostics (`NCP1005`, `NCP1011`, exit codes `0`, `1`, and `2`) as Stage 0 in-process `ncp`.

## 2. Pipeline Overview

```text
ncp [options] <files: .cs, .pas/.dpr/.dpk, .nlib>
  |
  +-> 1. Tool.Read (in-process, NativeCompiler.Platform)
  |        Expand @response.rsp; parse platform, C#, and Pascal options;
  |        route positional inputs into .nlib, .cs, and Pascal buckets.
  |
  +-> 2. ClassifySources
  |        C#     -> CandidateTarget (in-process)
  |        Pascal -> sibling `npas --classify-sources` (Aster parser):
  |                  - 1 program/library/package -> ExplicitTarget (1st)
  |                  - units only -> LibraryOnly (topologically sorted)
  |                  - >1 root -> NCP1005 conflict
  |
  +-> 3. Target Selection & Single Banner
  |        ExplicitTarget wins if present; else CandidateTarget (C#).
  |        Print `ncp` version banner once; create %TEMP%\ncp-<guid>\.
  |
  +-> 4. Phase A: Compile Library Language to Temp .nlib(s)
  |        - Pascal library: for each sorted unit U.pas, spawn
  |            npas --no-banner --emit-nlib <tmp>/U.nlib ... U.pas
  |        - C# library: compile all .cs together via
  |            ncs  --no-banner --emit-nlib <tmp>/<First>.nlib ... *.cs
  |          then check NlibReader/EntryPointOf in-process (NCP1005 if dup)
  |
  +-> 5. Phase B: Target Compilation & NlibJoin Link
  |        Spawn target sibling (ncs or npas) with --no-banner, user flags,
  |        all user + temp .nlib files, cross-language library folders,
  |        and target sources -> NlibJoin -> LLVM 23.1.4 -> native binary.
  |
  +-> 6. Cleanup & Exit
           Delete %TEMP%\ncp-<guid>\ and propagate exit code.
```

## 3. Step-by-Step Execution

### Step 1 — Command-Line Parsing and Extension Routing (In-Process)

`PlatformTool.Main` calls `Tool.Read(args, languages)` inside `NativeCompiler.Platform`:

1. **Response-file expansion:** every `@file.rsp` argument is expanded recursively, ignoring blank lines and `#` comments.
2. **Shared platform options:** `-o`/`--out`, `-O0`/`-O2`, `-g`/`--debug`/`--no-debug`, `--debug-static-names`, `-d`/`--define`, `-l`/`--library`, `--reference [NAME=]<file.nlib>`, `--library-path`, `--emit-nlib`, `--nlib-version`, `--target`, `--platform`, `--macos-version`, `--macos-sdk`, `--linux-sysroot`, `--shared-core`, `--emit-hnir`, `--emit-lnir`, `--listings-without-spans`, `--partitions`, `--stack`, `--subsystem`, `--win32res`, `--win32-manifest`, `--keep-object`, `--map`, `--trace`, `--timings`, `--progress`, `--regions`/`--no-regions`, `--repeat`, and internal `--no-banner` are parsed into `ToolCommandLine`. Default debug info is resolved immediately (`true` at `-O0`, `false` at `-O2`, unless overridden).
3. **Language-specific options:** options not recognized by the platform are offered in registration order to `CSharpSiblingTool.Option` (`-r`/`--reference` metadata, `--nowarn`, `--nullable`, `--resource`, `--first-use`, `--declare`, `--emit-module`, `--module`, `--core`, `--emit-core`, `--for-compiler`, `--emit-core-dll`) and `PascalSiblingTool.Option` (`-D`, `-U`/`--unit-path`, `-I`/`--include-path`, `-R`/`--resource-path`, `-E`/`--output-folder`, `--rtl`, `--rtl-sources`, `--build-rtl`, `--past-unit-errors`, including Delphi joined forms like `-DDEBUG` or `-Uunits;lib`). Unknown flags fail immediately with exit code `2`.
4. **Standalone commands and info flags:** `--help` prints unified platform, C#, and Pascal options; `--version` prints the two-line `ncp` identification banner; `--show-nlib` prints the `.nlib` manifest, sections, declarations, C# view (read directly from `Nlib.View`), and Pascal view (read from `Nlib.View` or queried via sibling `npas --show-nlib-view` for C#-to-Pascal unit projection); `--emit-core`, `--emit-core-dll`, and `--build-rtl` forward directly to sibling `ncs` or `npas`.
5. **Input bucketing:** `PascalSiblingTool.Command` merges Pascal `-D` symbols into `line.Defines` and non-`.nlib` `--reference` entries into `line.Libraries`. Positional arguments are then routed by extension:
   - `.nlib` files are appended to `line.Libraries`.
   - `.cs` files go into the Native C# bucket.
   - `.pas`, `.dpr`, and `.dpk` files go into the Native Pascal bucket.
   - Any unrecognized extension fails with `NCP1011` (exit `1`).

If no source buckets are populated and `.nlib` inputs were provided, `PlatformTool.Main` links directly **in-process** through `LibraryOnlyTool` without spawning `ncs` or `npas`. If only one source bucket is populated, `PlatformTool.Main` forwards cross-language library folders and dispatches directly to that language's sibling. When two or more source buckets are populated, `PlatformTool.BuildMixed` takes over.

### Step 2 — Mixed-Source Validation and Classification

`PlatformTool.BuildMixed` enforces mixed-build invariants before launching any compilation:

1. **Incompatible options rejected (`NCP1011`):** `--emit-nlib`, `--target library`, and language-specific emit options (`--emit-module`) cannot produce a single library from multiple languages and are refused with exit code `1`.
2. **Input existence checks:** every source file and every explicit `.nlib` reference is verified on disk up front.
3. **Language source classification (`IMixedLanguageTool.ClassifySources`):**
   - **Native C# (`CSharpSiblingTool`):** returns `SourceRole.CandidateTarget` with all `.cs` files in command-line order, because C# files do not declare syntactically at the top whether they define `Main` / top-level statements or only library types.
   - **Native Pascal (`PascalSiblingTool`):** invokes sibling `npas --classify-sources [-d ...] [-D ...] [-I ...] <pascal files>` (`src/frontends/pascal/NativePascal.Compiler/Program.cs`). Sibling `npas` reads each file with Pascal's ANSI/UTF-8 encoding rules (`SourceEncoding.ReadText`) and parses it using the full **Aster** parser with the active `-d`/`-D` defines and `-I` include paths:
     - Every `program`, `library`, or `package` syntax root is recorded as a root. If more than one root is found, `npas` emits a `conflict=` line and `ncp` fails with `NCP1005`.
     - If **one root** is found, `npas` emits `role=ExplicitTarget` with the root file first, followed by the remaining units.
     - If **only units** are found, `npas` builds a unit dependency graph from both `interface uses` and `implementation uses` clauses and performs a depth-first topological sort so every dependency appears before any unit that uses it, emitting `role=LibraryOnly` and `source=<path>` lines in build order.

### Step 3 — Target-Language Selection

`PlatformTool.BuildMixed` determines which language drives the final link:

- **One `ExplicitTarget` (a Pascal `program`, `library`, or `package`):** Pascal is selected as the **target language**; Native C# becomes the **library language**.
- **No `ExplicitTarget` and one `CandidateTarget` (Pascal contributed only `unit` files):** Native C# is selected as the **target language**; Native Pascal becomes the **library language**.
- **Zero targets or multiple conflicting targets:** refused with `NCP1005` or `NCP1011`.

`BuildMixed` checks `TargetOf` on the target's first source (via a lightweight comment-aware keyword check in `NativeNcp.StartsWithKeyword` for Pascal `library`/`unit`) to record whether the final target expects an executable entry point (`targetIsExecutable`). It then prints `Tool.Version("ncp", "Native Compiler Platform")` **once** (unless `--no-banner` was specified) and creates a temporary staging directory `%TEMP%\ncp-<guid>\`.

### Step 4 — Phase A: Compiling the Library Language to Temporary `.nlib` Modules

`BuildMixed` constructs a `stepLine` (`StepCommandLine`) for each library-language compilation step, forwarding `-O0`/`-O2`, `-g`/`--no-debug`, `--debug-static-names`, `-d`, `--platform`, `--macos-version`, `--macos-sdk`, `--linux-sysroot`, `--nlib-version`, `--timings`, `--progress`, `--regions`/`--no-regions`, user `.nlib` references, previously generated temporary `.nlib` files, user `--library-path` folders, and cross-language library folders (`AppendCrossFolders`).

Each step calls `Tool.Build(stepLine, libraryTool, printBanner: false)`. After validating option combinations, `Tool.Build` sees `IExternalBuildTool` and calls `ExecuteBuild`, which serializes all `ToolCommandLine` flags plus the language's own options, adds `--no-banner` (so the sibling suppresses its own version banner), and launches the sibling via `NativeCore`'s `Process.Start` (`CreateProcessW` on Windows, `posix_spawn` on Linux and macOS).

- **Scenario A — C# program + Pascal units (`CompileUnitsSeparately == true`):**
  - Each topologically sorted Pascal unit `U.pas` compiles individually to a unique temporary `.nlib` (`<tempDir>\U.nlib`, or `<tempDir>\u<n>\U.nlib` on basename collision) via sibling `npas --no-banner ... --emit-nlib <tempDir>\U.nlib ... U.pas`.
  - Each emitted `.nlib` is appended to `generated` immediately so subsequent units in the sorted list bind against it via `-l <tempDir>\U.nlib`.
  - Sibling `npas` resolves the Pascal RTL automatically from `bin/rtl` (or `bin/rtl/<platform>` for non-`win-x64` targets).

- **Scenario B — Pascal program/DLL + C# library (`CompileUnitsSeparately == false`):**
  - All `.cs` files compile together as one compilation unit into `<tempDir>\<FirstCs>.nlib` via sibling `ncs --no-banner ... --emit-nlib <tempDir>\<FirstCs>.nlib --library-path NativePascal=<rtl> ... <all .cs files>`.
  - Because sibling `ncs` runs Roslyn and `CSharpFrontend`, `NativeCoreLibrary.CompilerIdentity` hashes `[ncs, NativeCompiler.Platform, NativeCore]`, matching the distribution's prebuilt `bin/NativeCore.nlib`, `bin/CoreMath.nlib`, and `bin/win-x86/NativeCore.nlib` identically with `NC0003` staleness verification preserved intact.
  - Once sibling `ncs` succeeds, `ncp` opens `<tempDir>\<FirstCs>.nlib` **in-process** with `NlibReader` (`Tool.EntryPointOf`). If `targetIsExecutable` is true and the C# `.nlib` also contains an entry point (`Main` or top-level statements), `ncp` immediately fails with `NCP1005: more than one entry point`.

### Step 5 — Phase B: Final Target Compilation and `NlibJoin` Linking

`BuildMixed` builds `targetLine` (`CloneForTarget`) carrying:

- All user output and linking options (`-o`, `--target`, `--shared-core`, `--subsystem`, `--win32res`, `--win32-manifest`, `--stack`, `--partitions`, `--emit-hnir`, `--emit-lnir`, `--listings-without-spans`, `--keep-object`, `--map`, `--trace`, `--repeat`, `-O0`/`-O2`, `-g`/`--no-debug`, `--platform`, etc.).
- All user `.nlib` libraries plus every temporary `.nlib` produced in Phase A.
- Cross-language runtime library folders from `IMixedLanguageTool.CrossLanguageLibraryFolders()`:
  - When C# is the target, `PascalSiblingTool` supplies `NativePascal=<rtl>` (from `--rtl`, `bin/rtl`, or `NATIVE_PASCAL_RTL`), which `Tool.LibraryFolders` automatically resolves to the target platform subfolder (for example `bin/rtl/win-x86`, `bin/rtl/linux-x64`, or `bin/rtl/macos-arm64`) so C# resolves transitive Pascal RTL dependencies such as `System.nlib` under the `NativePascal` root namespace.
  - When Pascal is the target, `CSharpSiblingTool` supplies `--core`'s directory (if given) alongside `bin/` so Pascal resolves `NativeCore.nlib` and `CoreMath.nlib`.
- The target language's `OrderedSources` (so when `-o` is omitted, the default output filename always derives from the target root regardless of command-line argument order — e.g. `ncp BaseUnit.pas App.cs` produces `App.exe`, and `ncp CalcLib.cs GeoUnit.pas PasApp.dpr` produces `PasApp.exe`).

`Tool.Build(targetLine, targetTool, printBanner: false)` invokes the target sibling (`ncs --no-banner ...` or `npas --no-banner ...`). Inside that sibling:

1. The target frontend compiles the target sources against all `.nlib` public declarations.
2. `NativeCompiler.Platform`'s `NlibJoin` joins the target HNIR module with every `.nlib`'s HNIR code, resolving transitive dependencies by content hash, merging Pascal unit `initialization`/`finalization` hooks, and unifying cross-language RTTI, vtables, and `Exception` hierarchy descriptors.
3. Generic specialization, LNIR lifetime lowering, LLVM 23.1.4 code generation, and native linking (`lld-link`, `ld.lld`, or `ld64.lld`) emit the final standalone executable or DLL (and optional `.pdb` / `.dSYM` / `.map` / `.hnir`).

Because Phase A and Phase B use the exact same `.nlib` + `NlibJoin` pipeline as manual two-command compilation, the resulting HNIR listings and final binaries are byte-for-byte identical (apart from link timestamps/GUIDs) to running `npas --emit-nlib` + `ncs -l` (or `ncs --emit-nlib` + `npas -l`).

### Step 6 — Output Streaming, Error Propagation, and Cleanup

- Each sibling's stdout and stderr are captured together (avoiding pipe deadlocks on both .NET and `NativeCore`) and forwarded verbatim to `ncp`'s stdout and stderr.
- If a sibling binary is missing beside `ncp`, `ncp` reports `ncp: error: Could not find sibling compiler '<path>'.` and exits with code `1`.
- Any non-zero exit code from a library or target step aborts immediately and is returned as `ncp`'s exit code.
- The `finally` block in `PlatformTool.BuildMixed` recursively deletes `%TEMP%\ncp-<guid>\`.

## 4. Concrete Examples

### C# Program Calling Multiple Pascal Units

```powershell
ncp TopUnit.pas BaseUnit.pas App.cs -O2 -o App.exe
```

1. `ncp` invokes `npas --classify-sources TopUnit.pas BaseUnit.pas` -> `LibraryOnly`, sorted as `[BaseUnit.pas, TopUnit.pas]`.
2. C# (`App.cs`) is chosen as target; `ncp` prints its banner once.
3. `ncp` invokes `npas --no-banner -O2 --no-debug --emit-nlib <tmp>\BaseUnit.nlib BaseUnit.pas`.
4. `ncp` invokes `npas --no-banner -O2 --no-debug -l <tmp>\BaseUnit.nlib --emit-nlib <tmp>\TopUnit.nlib TopUnit.pas`.
5. `ncp` invokes `ncs --no-banner -O2 --no-debug -l <tmp>\BaseUnit.nlib -l <tmp>\TopUnit.nlib --library-path NativePascal=<bin>\rtl -o App.exe App.cs`.
6. `<tmp>` is deleted; `App.exe` is ready to run.

### Pascal Program Calling a C# Library (Plus Prebuilt `.nlib`)

```powershell
ncp CalcLib.cs GeoUnit.nlib PasApp.dpr -O2 -g -o PasApp.exe
```

1. `GeoUnit.nlib` is routed to `line.Libraries`.
2. `ncp` invokes `npas --classify-sources PasApp.dpr` -> `ExplicitTarget`, `[PasApp.dpr]`.
3. Pascal (`PasApp.dpr`) is chosen as target; C# (`CalcLib.cs`) is the library language.
4. `ncp` invokes `ncs --no-banner -O2 -g -l GeoUnit.nlib --library-path NativePascal=<bin>\rtl --emit-nlib <tmp>\CalcLib.nlib CalcLib.cs`.
5. `ncp` verifies in-process via `NlibReader` that `<tmp>\CalcLib.nlib` defines no entry point.
6. `ncp` invokes `npas --no-banner -O2 -g -l GeoUnit.nlib -l <tmp>\CalcLib.nlib -o PasApp.exe PasApp.dpr`.
7. `<tmp>` is deleted; `PasApp.exe` and `PasApp.pdb` are written.

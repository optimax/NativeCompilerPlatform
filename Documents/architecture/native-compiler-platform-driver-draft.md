# The Native Compiler Platform's Driver v1 — Draft

**Status:** Draft for the user and the Pascal line (TO-DO "Platform: One Language-Neutral Driver", 2026-11-12), built in part (below). It changes `npas`'s driver and the Pascal frontend's joining, so each slice marked **npas** in section 4 is agreed with the Pascal line before it is coded. It was written from the source of `claude/across-declarations` (171d684f), which carries slices 1 and 2 of "Modules: Pascal and C# Across .nlib" ("Across" below, whose design and slices are in `pascal-csharp-across-draft.md`, section 4). The line numbers are from that commit.

**Built:** slices 1 through 10 whole, and the platform's parts of slices 3, 4 and 5; the Pascal parts of slices 4 and 5 but for `UnitLibrary.Read` taking an `NlibLibrary` (the Pascal line's 960678ff, in `main` at ccce90e9: `PascalFrontend` words the library set's refusals and the join's conflicts through `ILibraryWording`, and hands its units' code to the platform's join as `FrontendResult.Join`); slice 6's two halves' platform parts, its Pascal half with "Across" slice 4 (9404a772) and its C# half with "Across" slice 6 (`NativeCoreFolders`, f7f7d992); and slice 3's Pascal part, `npas` on `Tool` with a `PascalTool` (the Pascal line's 9c6be80a, in `main` at b13d38bc: `npas`'s `Main` is `Tool.Main(args, new PascalTool())`, with the platform's options beside its own, and `PascalTool`'s library folders the folder beside `npas`, the run-time library's and the core's cache folder, `NativeCoreFolders.Cache`, so slice 6's registrations are built too). **Approved (2026-12-04):** question 13 answered `(b)` — default packaging (`tests\SelfHost\layout.sh`, the MSI installer, `tests\SelfHost` Stage 1 and `--stage2`, and `tests\PascalNative`) uses shared-platform DLLs (`NativeCore.dll` + `NativeCompiler.Platform.dll` + thin `ncs.exe` and `npas.exe`), with `--single-module` kept as an opt-in switch. How each built part departs from this text:

Slices 1 and 2 (in `main` since 8513ce49), under the recommended answers, which stand until the user answers. The Pascal line agreed to slice 1 on the condition that PascalNative runs in its checks. Since slice 1, `src\core\NativeCompiler.Driver`, which this document names as it was, is `src\core\NativeCompiler.Platform`. Slice 3's platform part (in `main` since cd3514c0): `Tool`, `ILanguageTool`, `BuildRequest`, `BuildTarget` and `BuildOptions` as section 2.3 sketches them, with these differences. `BuildRequest` takes its libraries as paths and returns a `DriverResult`, whose messages are formatted text; `BuildDiagnostic`, `BuildResult` and `LibraryReference` in the request wait for slice 4. `ILanguageTool` also has `EmitOption` and `Emitted` (C#'s `--emit-module`, which the platform's messages name and which needs no toolchain), `TargetOf` (the sources' target, which the platform never overrides), `DefaultOutput` (npas's `-E`), `LibraryNotFound` (F2613's words) and `Frontend()` (one frontend per build, for `--repeat`); its view writes to a `TextWriter`. The toolchain is checked only where a build links, as `npas` did. `ncs` runs on `Tool` with `CSharpTool`. `npas` is unchanged and reaches the platform through `BuildExecutable` until the Pascal line moves it. Slice 4's platform part (in `main` since cd3514c0): `NlibLibrary` and `LibrarySet` in `Modules` (each file read whole once, its sections checked against their hashes when asked for), `ILibraryWording` and `FrontendOptions.ReadLibraries` in the contract, the set read by `Tool` before the language prepares the build and by `Driver.Build` where the request has none. The differences: the neutral checks are the file found and read, the container (format, HNIR format, ABI, truncation, damage), the platform's capabilities (the target's) and twins, names compared ignoring case; the dependencies' hashes and the language ID stay each language's checks. `ILibraryWording` has one member, `Refused(LibraryRefusal)`. `FrontendOptions.Libraries` stays the paths, beside `ReadLibraries`, until `UnitLibrary.Read` takes an `NlibLibrary`. Meanwhile a frontend without `ILibraryWording` finds its libraries' problems itself, by path, and `NlibReader.Open` serves it the set read on the build's thread (`LibrarySet.Serve`, a thread-static), so that npas reads each library once with no change. Slice 5's platform part (in `main` since ea5a584a and c8f64d23): the `join` stage as section 4 has it, in a region of its own, its conflicts worded through `ILibraryWording.Conflicting`, else NCP1009 (`src\core\NativeCompiler.Platform\implementation.md`, "The join, a stage of its own"). Slice 7 (in `main` since 8c1ed1aa, under the recommended answers to questions 11 and 12): each C# module's lowering is made complete code alone, the core's, a library's and the program's with its `--module` files' (which stay a C# path), and the platform's join joins the program's code with the core's, then the libraries'. The differences: `NlibJoin` joins the module's tables too (the initializers that may run on first use, the value methods, the interfaces arrays and values implement, the failures' classes), each entry once; the core's and the libraries' initializers run before the program's, where C#'s own join ran the core's last; a program built against a library lists its definitions, and the merged program functions' tests, in another order than a build of all the sources, so NativeExecution compares those listings up to order (`tests\NativeExecution\ListingOrder.cs`, which only reorders); a C# `.nlib` written before is refused, to be built again, since its code was not complete. Question 12's answer asks nothing of this slice. Slice 8 (under the recommended answers to questions 8, 9 and 12): a `.nlib` whose code has an entry point (`Module.EntryPoint != null`) is a program's `.nlib` (no format change; `ncs --emit-nlib` preserves C#'s entry point, startup wrapper, resources and `UnhandledHandler`, and `npas --emit-nlib` writes a Pascal `program` with its entry point, initializers, finalizers and `.nlib` dependencies, stripping definitions owned by `.nlib` units); `--show-nlib` prints `kind          a program (entry <name>)` where the code has an entry point; both `ncs` and `npas` link an executable from `.nlib` files alone (`BuildRequest.Frontend == null`, skipping `Prepare` and the frontend stage), validating manifest dependencies and hashes (`NCP1009`), refusing zero or multiple entry points (`NCP1005`), ordering non-program parts by `NlibJoin.InitializationOrder`, promoting `Counted` on interfaces implemented by joined value types or arrays, and checking every module against the platform (`FrontendHost.Check`). `tests\PlatformDrivers` (in `DevTools.slnx`) verifies both C# program + Pascal unit and Pascal program + C# library scenarios through `ncs` and `npas` at `-O0` and `-O2`, asserting byte-for-byte identical HNIR listings, executables (apart from `LinkStamps.Of`), outputs and exit codes, plus error cases. One command for mixed sources (`ncp`, TO-DO "Platform: One Command for Mixed Sources", answer (c)): `PlatformTool` and `IMixedLanguageTool` (`src\core\NativeCompiler.Platform\MixedTool.cs`, language-neutral, referencing no frontend) route `.cs`, `.pas`/`.dpr`/`.dpk`, and `.nlib` inputs by extension, run single-language and `.nlib`-only builds directly, and compile mixed-source builds by emitting each library language's sources to complete `.nlib`s joined by `NlibJoin` ("Across" decision 6(a)); `src\NativeCompiler.Compiler` (`ncp.exe`, outside `src\core`) registers `CSharpTool` and `PascalTool`, keeping `ncs` without Aster and `npas` without Roslyn, verified in `tests\PlatformDrivers`, `tests\FrontendContract` (section 104), and `tests\PascalNative`.

Slice 9 (with "Across" slice 9): `npas` supports `--target library` (for `unit` sources, writing `<name>.dll`, `<name>.nlib` with `Image` and `LayoutHash`, `<name>.lib`, and `<name>.exports` against `NativeCore.dll`) and `--shared-core <folder>` (for Pascal executables and library DLLs linking against `NativeCore.dll` and C# or Pascal library DLLs, auto-discovering a pre-built core DLL folder beside `npas` or in `NativeCore.cache` when omitted, and reporting missing core files or `NCP1008` when none exists). `PascalTool.TargetOf` maps `library` to `BuildTarget.Dll`, `unit` to `BuildTarget.Library`, and `program` to `BuildTarget.Executable`. `BackendImage.Library` exports `__nc_library_stop` (called by clients via `$stopLibraries` at exit) so Pascal library DLL finalization sections and dynamic hook unregistrations run cleanly on shutdown. Verified in `tests\PlatformDrivers` (section 6), `tests\FrontendContract` (section 111), `tests\Modules`, `tests\PascalSemantics`, and `tests\PascalExecution`.

The user's requirement (2026-11-12): "Eventually there is only one language-neutral module (dll?) that both ncs and npas load and rely on. ncs and npas are just thin front ends. Everything should converge on language-neutral core." Also: "The official name for the core is Native Compiler Platform."

## 0. In short

- **Most of the build is shared already.** Both drivers call `NativeCompiler.Driver.Driver.BuildExecutable`. It runs the frontend through the contract, then pruning, specialization, the lifetime lowering, the backend and the link. The rest is not shared and sits in three places:
  - in each frontend: reading and checking `.nlib`s, joining them, and the core's or the run-time library's `.nlib`s;
  - in each command line: options, response files, regions, the cache of the core's DLL, and the output;
  - in the C#-only fields of the neutral `DriverOptions` and `FrontendOptions`.
- **Proposal.** `NativeCompiler.Driver` is renamed `NativeCompiler.Platform` (a rename, not a second project). It becomes the one library both drivers reference besides their own frontend.
  - It takes a build request: a frontend with its sources (or no frontend), HNIR modules, `.nlib`s of any language, and neutral options. It gives an executable, a DLL or a `.nlib`, with diagnostics.
  - Into it move: reading `.nlib`s and checking them for what does not depend on the language; the join (`NlibJoin`); finding runtime `.nlib`s by their dependencies' hashes; the shared command line (response files, common options, regions, `--repeat`, timings, output, exit codes); and the neutral part of `--show-nlib`'s listing.
  - Each language keeps its frontend, its options, its own view of `.nlib`s, the maker of its runtime library (the C# core lowered from source, Pascal's `--build-rtl`) and the wording of its refusals.
- **Native builds.** The platform references no frontend. Each driver references the platform and its own frontend. So a natively built `npas` stays without Roslyn and a natively built `ncs` without Aster, as today, since SelfHost and PascalNative gather their sources by following `ProjectReference`s.
- **Slices.** There are ten (section 4), each landable with its checks. The first four need nothing more from "Across". Slices 5 to 7 and 9 go with "Across" slices 3, 4, 6 and 9. Slice 8 is the check that the same inputs give the same executable through either driver. Slice 10 is a later decision on a single native DLL.

## 1. Inventory

### 1.1 What is shared already

`src\core\NativeCompiler.Driver\Driver.cs` (446 lines) is language-neutral in its stages. Both `ncs` and `npas` call it:

| Stage | Where | What it does |
|---|---|---|
| The large stack | `Driver.OnLargeStack` (127) | The build runs on a 256 MB thread. Natively it runs on the program's own stack, linked with `--stack`. |
| The frontend | `Build` (223) | `FrontendHost.Compile`: checks the contract and capabilities, then verifies the module. `--emit-nlib` and `--emit-module` end the build here. Refusals: NCP1005 (no entry point, a DLL with `--shared-core`) and NCP1008 (a DLL library without the core's DLL). |
| Pruning | 271 | `Pruning.Prune`. Its roots are the program functions with `--shared-core`, plus the library's own functions for `--target library`. |
| Specialization | 284 | `Specializer.Specialize` (every table for the core whole or a library), then verification (NCP2001). |
| The lifetime lowering | 300 | `LifetimeLowering.Lower`, then verification (NCP1007). |
| The backend | 318 | `Backend.EmitObjects`. The image kind is chosen here (executable, client, library or core). It reads the libraries' export lists, checking their `# abi N layout H` line, and writes this build's own export list. Partitions are chosen at 321: one, or above 40,000 functions one per processor from 2 to 16. |
| The link | 375 | `Linker.LinkExecutable`, `LinkDll` or `LinkLibrary`, with the core's import library and the libraries' import libraries. The core's DLL and the libraries' DLLs are copied beside the result (387). |
| Regions | `DriverOptions.Stage` | Each stage runs where the caller puts it, and hands the next stage the module as HNIR bytes. |
| Listings and messages | `WriteListing` (405), `Format` (426) | HNIR and LNIR listings. Messages have the form `file(line,column): severity code: message`. |

The `.nlib` container itself is shared too: `NativeCompiler.Modules`' `NlibReader` checks the header, format 4, the HNIR format, the ABI version, every hash and the identity. So is the HNIR-level join, `NlibJoin`, which slice 1 of "Across" moved there. The joining itself is not yet shared (1.2).

### 1.2 What each driver does itself

The files: `ncs` is `src\frontends\csharp\NativeCSharp.Compiler\Program.cs` (465 lines), with what it calls in `NativeCSharp.Frontend`. `npas` is `src\frontends\pascal\NativePascal.Compiler\Program.cs` (322 lines), with what it calls in `NativePascal.Frontend`.

| Concern | `ncs` | `npas` | Differs? Why |
|---|---|---|---|
| **Reading and checking `.nlib`s** | `NativeLibraries.Read` (NativeLibraries.cs:131), inside `CSharpFrontend.Compile` (133). It refuses another language's library ("which Native C# does not bind yet", NC0003). It requires the core as a dependency. It checks each dependency's declarations hash against the libraries read before it, and the metadata references by name. Then it reads the C# view and the C# lowering. `IsDll` in Program.cs decides whether the core's DLL is needed. | `UnitLibrary.Read` (UnitLibrary.cs:221), inside `PascalFrontend.Compile` (~80). It refuses another language's library (F2048) and needs the Pascal view and lowering sections. The module name comes from `--reference NAME=`. Two units of one name from one module give F2048. `CheckLibraries` gives F2051 against the units bound, by declarations hash or source hash. A missing file gives F2613, in Program.cs. | **Differs.** The container checks are `NlibReader`'s in both. The dependency rule is the same in spirit (declarations hashes) but written twice, with different wording: DCC's codes for Pascal, NC0003 for C#. C# also checks metadata references. Each binds by its own view, which stays per language (decision 5 (a) of "Across"). |
| **Joining** | In the frontend, before the module exists (CSharpFrontend.cs:218-236). The libraries' `LoweredTrees`, the `--module` files, the program and then the core are concatenated. After that comes the whole-program synthesis: counted interfaces, generic initializers, anonymous structs, the core's selection (`NativeCore.For`, 262), the `$entry` wrapper (317), first-use initialization and raised failures. Conflicts are not detected; a duplicate surfaces as a verifier error. | In the Pascal lowering: `Lowerer.JoinLibraries` (Lowerer.Libraries.cs:391) calls `NlibJoin.Join`. The whole program's functions (`$GetInterface`, `$free`, `$comunknown`, `$DispatchMessage`) are merged by `MergeTests`. A conflict gives F2051. The libraries' initializers run first. A unit that shares its name with another keeps a prefixed copy. | **Differs.** A C# `.nlib`'s code is not yet complete platform code: joining it needs its C# lowering section (initializers by type, first-use data, the core classes used). "Across" slice 6 makes it joinable. A Pascal unit's code nearly is, and "Across" slice 3 completes it. |
| **Pruning, specialization, lifetime lowering** | `Driver.Build`. `--first-use` sets `InitializeOnFirstUse`. `--shared-core` and `--target library` choose the pruning roots. | `Driver.Build` with defaults only. | **Shared.** Only options differ. |
| **Backend** | `Driver.Build`, with `--partitions`, `--target`, `--shared-core`, `--trace` and `--keep-object`. | `Driver.Build`, with `--trace` and `--keep-object`. Partitions use the driver's default. | **Shared.** `npas` lacks options, not code. |
| **Link** | `Driver.Build`: an executable, a library DLL (`--target library`), a DLL any program loads (`--target dll`), the core's DLL (`--emit-core-dll`); `--stack`. | `Driver.Build`: an executable, or a DLL any program loads when the first source starts with `library` (`Npas.IsLibrary`); `--stack`. | **Shared.** The target is chosen differently: by option in C#, by the source's first word in Pascal, as Delphi chooses it. |
| **The core's and the RTL's `.nlib`s** | `NativeCoreLibrary.For` (NativeCoreLibrary.cs:77) looks in four places, in order: the `.nlib` named by `--core`; `NativeCore.nlib` beside the compiler; the cache folder's `<key>.nlib`, where the folder is `NATIVE_COMPILER_CORE_CACHE`'s or `runtime\NativeCore.cache`, the key is the compiler, the references, the source and the defines, and 16 are kept; or the core lowered from `runtime\NativeCore` (`NATIVE_COMPILER_CORE`) by Roslyn. Without one of these the build is refused (NC0003). `--emit-core` writes it. | `PascalCompilation.RuntimeNlib` (PascalCompilation.cs:556). The folder is `--rtl`, `NATIVE_PASCAL_RTL`, `rtl` beside `npas`, or the source tree's `Units`. Each unit's `.nlib` lies beside its source (`--build-rtl`, in `RuntimeLibraryOrder`). It is used where it was written from that source and its dependencies match; otherwise the unit is compiled from source without a word. `--rtl-sources` forces the sources. | **Differs, by nature.** Each is found and validated by its own binder (Roslyn's metadata references, Aster's sources). Only a frontend of that language can make one. A *mixed* program needs the other language's runtime `.nlib`s, which only that language can make (section 2.4, item 4). |
| **Caches** | The core's `.nlib` cache, as above. The core's DLL cache: `<key>-dll` folders, 4 kept, listed in `NativeCore.dlls` (`DefaultSharedCore`, `KeepLatestCoreDlls`, Program.cs:368-404). | None. The RTL's `.nlib`s lie beside its sources. | **Differs.** Only C# has a cache. The keep-the-latest-N and key-hashing code is generic. |
| **`--target library`** | `DriverOptions.TargetLibrary`. It writes the `.nlib` beside the DLL (`FrontendOptions.LibraryImage`) and the export list with its versions, and it needs `SharedCore` (NCP1008). | Same, through `Tool` and `PascalFrontend` (slice 9): a Pascal `unit` builds a library DLL against `NativeCore.dll` with `.nlib`, `.lib` and `.exports` beside it. | **Shared.** |
| **`--shared-core`** | `DriverOptions.SharedCore`. A library DLL, or a program using one, defaults to the core's DLL in the cache, built there once at -O2. `Driver` hard-codes `NativeCore.nlib`, `.exports`, `.lib` and `.dll` in that folder. | Same, through `Tool` and `PascalFrontend` (slice 9): links against `NativeCore.dll` and any C# or Pascal library DLLs, auto-discovering a pre-built core DLL folder beside `npas` or in the core's cache when omitted. | **Shared** (only `ncs` builds `NativeCore.dll` on demand). |
| **Partitions** | `--partitions <n>`. | Driver's default only. | **Differs** only in the option. |
| **Response files** | `@file`: one argument per line, trimmed; empty lines and `#` lines skipped; nested (`Expand`, Program.cs:406). | The same code, copied (`Expand`, Program.cs:305). | **The same**, written twice. |
| **Options** | `-o`, `-O0/-O2`, `-r` (metadata), `-d`, `--nowarn`, `--nullable`, `--resource`, `--first-use`, `--declare`, `--emit-module`, `--module`, `--emit-nlib`, `--nlib-version`, `-l`, `--show-nlib`, `--core`, `--emit-core`, `--emit-core-dll`, `--shared-core`, `--target`, `--emit-hnir`, `--emit-lnir`, `--listings-without-spans`, `--partitions`, `--stack`, `--keep-object`, `--trace`, `--timings`, `--regions`, `--no-regions`, `--repeat`. | `-o`, `-O0/-O2`, `-d/-D`, `-U`, `-I`, `-E` (also joined, as in `-Uunits`), `--emit-nlib`, `--nlib-version`, `-l`, `--reference [NAME=]file.nlib`, `--show-nlib`, `--rtl`, `--rtl-sources`, `--build-rtl`, `--emit-hnir`, `--emit-lnir`, `--listings-without-spans`, `--stack`, `--keep-object`, `--trace`, `--timings`. | **About half are common.** They are written twice, with the same meaning. `--reference` means a metadata file in `ncs` but a `.nlib` with its module's name in `npas` (question 3). |
| **Diagnostics' output** | `DriverResult.Messages` go to stdout, formatted by `Driver.Format`. The tool's own errors are `ncs: error: …` on stdout. A wrong command line goes to stderr with `(ncs --help for the options)` and exit code 2. `--emit-core` formats its own diagnostics (`path(@offset): …`). Exit codes are 0, 1 and 2. | The same: stdout, `npas: error: …`, stderr with exit code 2. F2613 is printed by the driver itself. Exit codes are 0, 1 and 2. | **The same**, except for the prefix. |
| **Regions** | On by default natively. Each stage runs in a region of its own (`NativeRegions` from `NativeCSharp.Helpers`, through `DriverOptions.Stage`). `--no-regions`, `--repeat <n>`, and the memory committed is printed (`NativeDiagnostics`). | None: a native `npas` keeps every stage's objects until it exits. | **Differs.** Regions were built for Roslyn in `ncs` (M10). `npas` never asked for them. |
| **Timings** | `--timings` prints `ncs: frontend 1.2 s, …`. | The same code, with the `npas:` prefix. | **The same.** |
| **Output path** | `-o`, else the first source's name with `.exe`, or `.dll` for `--target library` and `dll`. | `-o`, else the first source's name with `.exe` or `.dll`, in its own folder or in `-E`'s. | **Differs** only by `-E`, which is Delphi's. |
| **Checks before the build** | `lld-link` always. The core's source must be readable where it is here. Every reference, module, library and `--core` file must exist. The output folder is created. | `lld-link`, except for `--emit-nlib`. Every library must exist (F2613). The output folder is created. | **Mostly the same.** `ncs` checks for the toolchain even when writing a `.nlib`. |
| **`--show-nlib`** | Prints the manifest (with a `references` line), the sections, the declarations' listing, then the C# view's documents. | Prints the manifest (no `references` line), the sections, the declarations' listing, then the Pascal view. | **The neutral part is the same** except for that line. The views are per language. |
| **Module name** | The output's file name without its extension, or the `--emit-nlib` file's. | The same. | **The same.** |

### 1.3 Commands besides a build

- `ncs --emit-core <file.nlib>` writes the core's `.nlib` for the given defines and references (`CSharpFrontend.EmitCore`).
- `ncs --emit-core-dll <file.dll>` builds the core whole as a DLL (`Driver.BuildCoreLibrary`, `WholeCore`), then its `.nlib`.
- `npas --build-rtl` writes each run-time unit's `.nlib` beside its source. It does this through `Driver.BuildExecutable` with `EmitNlib`, once per unit, in `RuntimeLibraryOrder`.

These make a language's runtime library, so they stay with the language (2.5). In the platform they become one shape: a "command" that a language's tool may run instead of a build.

### 1.4 Where a language leaks into the neutral projects today

- **`DriverOptions`** has C#-only fields: `References`, `NoWarn`, `Nullable`, `EmitModule`, `Modules` and `Core`. `WholeCore` means "the C# core whole". `InitializeOnFirstUse` is C#'s order, though as an HNIR flag (`Module.InitializeOnFirstUse`) it is neutral.
- **`FrontendOptions`** (Contract.cs) has the same C# fields, plus `LibraryImage`, which only C# fills.
- **`Driver.Build`** names the core's files in the `SharedCore` folder (`NativeCore.nlib`, `.exports`, `.lib`, `.dll`; lines 230, 347, 373 and 387), and its messages mention `--shared-core`.
- **`ResourceFiles`** (`.resx`, read for C#'s `ResourceManager`) is in the driver project. Only `ncs` uses it. Module resources are HNIR's, so it can stay neutral.
- **Regions:** `NativeRegions` and `NativeDiagnostics` live in `NativeCSharp.Helpers`. That is the helper library of the language the compilers are written in, not of a source language (section 3.4).

## 2. The library: `NativeCompiler.Platform`

### 2.1 The name and the project

**`src\core\NativeCompiler.Platform`, namespace `NativeCompiler.Platform`, renamed from `NativeCompiler.Driver` with its history kept (`git mv`).** The reasons:

- The user named the core "Native Compiler Platform". The prefix decided in the Plan's §16, item 21 is `NativeCompiler`, and the Plan's §10 already lists a `NativeCompiler.Platform` project, as a proposal.
- `NativeCompiler.Driver` already is the language-neutral pipeline both drivers call. A second project above it would split one concern in two. It would also leave the checks (13 projects, 38 calls of `Driver.BuildExecutable` or `BuildCoreLibrary`) on the old path while the drivers took the new one. The `Driver` project could not call the new one either, since that would be a cycle.
- The classes keep their names. `Driver` is "the platform's driver", as both drivers' comments call it, and `DriverOptions` and `DriverResult` stay while the checks move over. The rename touches `DevTools.slnx` and 13 project files. It also touches the `using`s of 15 source files and the documents that name the project: the root `implementation.md`, the project's `implementation.md` and `HANDOFF.md`, the Plan, the NCS User Manual and PascalNative's `implementation.md`. All of it is mechanical.

The pipeline's other projects (`FrontendContract`, `HNIR`, `LNIR`, `Generics`, `LLVM`, `Linker`, `Modules`) stay separate assemblies beneath it. On the CLR the platform is several assemblies with one entry project. Natively, each driver compiles them all into one module, as today. Making that one module a single native DLL is slice 10, a decision for later.

### 2.2 What it references

`FrontendContract`, `HNIR`, `LNIR`, `Generics`, `LLVM` (with `Toolchain`), `Linker` and `Modules`. Today `Modules` comes in through the frontends; the platform will read `.nlib`s itself, so it references it directly. `NativeCSharp.Helpers` is added for regions (question 5). The platform never references a frontend, Roslyn or Aster (section 3).

### 2.3 Its API (a sketch, not frozen)

```csharp
namespace NativeCompiler.Platform;

/// <summary>What a build makes.</summary>
public enum BuildTarget
{
    Executable,    // an .exe (the default)
    Library,       // a library as a DLL, with its .nlib, export list and import library beside it (--target library)
    Dll,           // a DLL that any program loads, the core joined (--target dll; npas's `library`)
    Nlib,          // the module written as a .nlib, nothing linked (--emit-nlib)
    RuntimeImage,  // a runtime's .nlib whole as a DLL (ncs --emit-core-dll; DriverOptions.WholeCore today)
}

/// <summary>A .nlib given to a build, with the module it is named by (--reference NAME=file.nlib); null: its manifest's name.</summary>
public sealed record LibraryReference(string Path, string? Module = null);

/// <summary>A build: a frontend and its sources (or none), HNIR modules, .nlibs of any language, and neutral options.</summary>
public sealed record BuildRequest
{
    public required string Output { get; init; }
    public string? Name { get; init; }                                     // default: Output's file name without its extension
    public BuildTarget Target { get; init; }
    public ILanguageFrontend? Frontend { get; init; }                      // null: no sources; the program is a module's or a .nlib's
    public SourceModule? Sources { get; init; }
    public ImmutableArray<Module> Modules { get; init; } = [];             // HNIR modules as they are (the checks' pass-through frontends today)
    public ImmutableArray<LibraryReference> Libraries { get; init; } = []; // in the order given
    public ImmutableArray<string> LibraryFolders { get; init; } = [];      // where runtime .nlibs are found (2.4, item 4)
    public ImmutableArray<string> Defines { get; init; } = [];
    public string? NlibVersion { get; init; }
    public string? SharedCore { get; init; }                               // the runtime's DLL folder (--shared-core)
    public BuildOptions Options { get; init; } = new();
}

public sealed record BuildOptions
{
    public bool Optimize { get; init; } = true;
    public int? Partitions { get; init; }
    public long? StackSize { get; init; }
    public bool KeepObject { get; init; }
    public bool Trace { get; init; }
    public bool InitializeOnFirstUse { get; init; }
    public bool KeepUnreachable { get; init; }
    public string? EmitHnir { get; init; }
    public string? EmitLnir { get; init; }
    public bool ListingsWithoutSpans { get; init; }
    public Action<string, Action>? Stage { get; init; }                    // where each stage runs (regions)
}

/// <summary>A diagnostic, with its text as the drivers print it: file(line,column): severity code: message.</summary>
public sealed record BuildDiagnostic(string Code, Severity Severity, string Message, SourceSpan? Span, string Text);

public sealed record BuildResult(bool Succeeded, ImmutableArray<BuildDiagnostic> Diagnostics)
{
    public ImmutableArray<(string Stage, TimeSpan Time)> Timings { get; init; } = [];
    public ImmutableArray<string> Written { get; init; } = [];              // the files the build wrote
}

public static class Driver
{
    public static BuildResult Build(BuildRequest request);
    // Kept while the checks move over, then a wrapper of Build:
    public static DriverResult BuildExecutable(ILanguageFrontend frontend, SourceModule sources, string path, DriverOptions? options = null);
}
```

The shared command line. A driver's `Main` becomes `Tool.Main(args, new PascalTool())`:

```csharp
/// <summary>What one language adds to the platform's command line: ncs's or npas's options, commands and view.</summary>
public interface ILanguageTool
{
    string Name { get; }               // "ncs", "npas": the messages' prefix
    string Title { get; }              // the help's first line
    string Usage { get; }              // "<source.cs>...", "<program.dpr | unit.pas>..."
    string OptionsHelp { get; }        // the language's options, listed in the help with the platform's
    bool RegionsByDefault { get; }

    /// <summary>Takes one of the language's options; false where the argument is not one. value() reads the next argument.</summary>
    bool Option(string argument, Func<string> value);

    /// <summary>A command run instead of a build (ncs --emit-core and --emit-core-dll, npas --build-rtl): its exit code; null: build.</summary>
    int? Command(ToolOutput output);

    /// <summary>
    /// The request completed by the language: its frontend, made from its options; the target where the sources choose it
    /// (npas's `library`); the default runtime DLL (ncs's cache). Null, with why written to output, where the build cannot start.
    /// </summary>
    BuildRequest? Prepare(BuildRequest request, ToolOutput output);

    /// <summary>The language's view of a .nlib for --show-nlib, after the platform's listing; null where it has none of this language.</summary>
    string? View(NlibReader reader);
}

public static class Tool
{
    /// <summary>
    /// The whole command line: response files, the platform's options and then the language's, --help, --show-nlib,
    /// commands, checks before the build, regions and --repeat, the build, its messages and timings. Returns 0 built,
    /// 1 failed, 2 a wrong command line.
    /// </summary>
    public static int Main(string[] args, ILanguageTool language);
}
```

The platform's own options are those both drivers have, plus those `npas` gains:

- in both today: `-o`, `-O0/-O2`, `-d`, `-l`, `--emit-nlib`, `--nlib-version`, `--show-nlib`, `--emit-hnir`, `--emit-lnir`, `--listings-without-spans`, `--stack`, `--keep-object`, `--trace`, `--timings`, `@file`, `-h`;
- `--reference [NAME=]file.nlib`, and a `.nlib` after a language's own spelling of it (`ncs`'s `-r`; question 3);
- gained by `npas`: `--target`, `--shared-core`, `--partitions`, `--regions`, `--no-regions`, `--repeat` and `--library-path`;
- debug information (`Documents\architecture\native-debug-info-v1-draft.md`, section 3): `-g`, `--debug` and `--no-debug`, and `--debug-static-names <dotted|cpp>`, how the PDB names a static variable: `dotted`, the default, its HNIR name (`Program.s_count`), or `cpp`, a C++ name (`Program::s_count`) for Visual Studio's C++ expression evaluator. `npas` reads `--debug-static-names` on its own command line until it moves onto `Tool`; its `-g` is the debug draft's part 7.

`ncs` keeps `-r` (metadata; with a `.nlib`, the platform's, as `--reference`), `--nowarn`, `--nullable`, `--resource`, `--first-use`, `--declare`, `--emit-module`, `--module`, `--core`, `--emit-core` and `--emit-core-dll`. `npas` keeps `-D`, `-U`, `-I`, `-E` with their joined forms, `--rtl`, `--rtl-sources` and `--build-rtl`.

### 2.4 What moves into it

1. **The command line** (2.3, `Tool`), from both `Program.cs` files:
   - `Expand` (response files), the common options and the common lines of the help;
   - the checks before a build (the toolchain, the output folder, missing files);
   - the region per stage and `--repeat`, which move from `ncs`;
   - printing the messages and timings with the tool's prefix, and the exit codes;
   - `--show-nlib`'s manifest, sections and declarations;
   - the cache's helpers (a folder from a variable, keeping the latest N, a key from hashes), used by C#'s core caches through the platform.
2. **The library set.** Each given `.nlib` is read once by the platform (`NlibReader`) into an `NlibLibrary`: its path, its module name, manifest, declarations, its code read when needed, and its sections by owner. The platform checks what is neutral:
   - the container, format, HNIR format and ABI (`NlibReader`, as now);
   - two libraries of one name from one module;
   - that each dependency the build names has the declarations hash the library names.

   The frontend gets the libraries already read (`FrontendOptions.Libraries`) and binds by its own view, or later by the neutral declarations. A language that cannot bind a library refuses it with its own code until "Across" slices 4 and 6.
3. **The join.** It is a stage of its own, `join`, between the frontend and pruning, in a region of its own like every other stage. The frontend's result lists the libraries' code to join (`FrontendResult.Join`, as `NlibJoinPart`s with their initializers and prefixes) and the whole program's functions to merge. The platform runs `NlibJoin.Join`. A conflict comes back to the frontend for its wording (F2051 in Pascal). With no frontend, as in a build from `.nlib`s only, the platform joins in the order given. Pascal's `Lowerer.JoinLibraries` moves here. C#'s join moves here once C#'s `.nlib`s are joinable ("Across" slice 6, slice 7 here).
4. **Runtime `.nlib`s.** A library's dependency that the build does not name is looked for by its name and declarations hash. The search goes through the build's libraries, then `--library-path` and `NATIVE_COMPILER_LIBRARIES`, then the folders each language's tool registers. The platform reads only the manifests of the `.nlib`s in those folders. This is how `npas` finds the C# core's `.nlib` that a C# library was built against, and how `ncs` finds Pascal's `System.nlib` that a Pascal unit was built against: only as files already built. Neither driver can make the other language's runtime library (question 7). The language that has its frontend still finds or makes its own runtime library as now: `NativeCoreLibrary` lowers the core where it must, and Aster compiles an RTL unit whose `.nlib` is stale. It then hands that `.nlib` to the platform like any other library.
5. **The pipeline**, as it is (1.1). It gains the `RuntimeImage` and `Library` targets as `BuildTarget`s, and the core's file names become those of the runtime image's `.nlib` (`<name>.nlib`, `.exports`, `.lib`, `.dll`).

### 2.5 What stays with each language

- **The frontend:** `CSharpFrontend` with Roslyn, `PascalFrontend` with Aster. A frontend's options become its own properties, as `PascalFrontend` already has `UnitPaths`, `IncludePaths`, `RuntimeLibraryFolder`, `RuntimeLibraryNlibs` and `ModuleNames`. C#'s fields move out of `DriverOptions` and `FrontendOptions` into `CSharpFrontend`: `References`, `NoWarn`, `Nullable`, `EmitModule`, `Modules`, `Core` and `Declarations`.
- **Its view of `.nlib`s:** the C# view (the sources with `throw null` bodies), the Pascal view (the interface text), and later each one's view generated from the neutral declarations ("Across" slices 4 and 6). Its lowering section stays its own.
- **Its runtime library's maker:** C#'s `NativeCoreLibrary` (the core lowered from source, its cache key, `--emit-core`, `--emit-core-dll`) and Pascal's RTL (`RuntimeLibrary.Folder`, `RuntimeLibraryOrder`, `--build-rtl`, `RuntimeNlib`'s check against the source).
- **The words:** DCC's F2048, F2051 and F2613 for Pascal, NC0003 for C#. A language that has no wording for a problem gets the platform's NCP wording.
- **Its options and help lines** (2.3), and what decides the target from the source (`Npas.IsLibrary`).

A driver's own code shrinks to its options, its commands, its view and its words. `ncs`'s `Program.cs` goes from 465 lines to about 200. `npas`'s goes from 322 lines to about 150.

### 2.6 The frontend contract's changes

- `FrontendOptions`:
  - loses the C# fields (2.5);
  - `Libraries` becomes `ImmutableArray<NlibLibrary>`, read by the platform;
  - keeps `Defines`, `Library`, `EmitNlib`, `NlibVersion`, `LibraryImage`, `LowerDespiteErrors` and the platform's capabilities.
- `FrontendResult` gains `Join` (the parts to join after the module) and `WholeProgram` (the functions to merge). Empty means the frontend joined its libraries itself, which is C# until slice 7.
- `FrontendDescriptor` gains the targets the frontend can build (`Library` and `RuntimeImage` need `LibraryImage` support). The platform refuses a target the frontend lacks with an NCP code, rather than failing in the backend.
- An optional interface, `ILibraryWording`, gives a frontend's words for a library problem (not found, unreadable, another language's, a twin, a dependency mismatch, a join conflict). It is tested with `is`. Default interface members are avoided, since the platform is compiled natively and C#'s are not lowered for every case.
- Another optional interface, `IDocumentReading`, gives the text of a source file the frontend found itself (a Pascal unit on the unit path, an include file) as the frontend read it, so that the lines and columns of the driver's messages and listings count the characters the frontend's spans count; without it the driver reads the file as UTF-8 (TO-DO "Platform: The Driver Reads a Unit's Text as Its Frontend Read It"; npas reads a file without a byte-order mark that is not valid UTF-8 in the ANSI code page).
- `FrontendContract` then references `Modules` (for `NlibLibrary` and `NlibJoinPart`). `Modules` references only `HNIR`, so this makes no cycle. The HNIR module contract's version does not change. `frontend-contract-v1-draft.md` records the new members.

## 3. Native builds

### 3.1 The rule

```text
ncs  = NativeCSharp.Compiler  ──► NativeCompiler.Platform ──► FrontendContract, HNIR, LNIR, Generics, LLVM, Linker, Modules
          └──► NativeCSharp.Frontend ──► Roslyn (extracted natively), NativeCSharp.Helpers (bound, not compiled)
npas = NativePascal.Compiler  ──► NativeCompiler.Platform ──► (the same)
          └──► NativePascal.Frontend ──► NativePascal.Parser (Aster), NativePascal.Helpers (RuntimeLibrary)
```

The platform loads frontends; it never names one. A driver hands its frontend to the platform (`BuildRequest.Frontend`), and the platform calls it through `ILanguageFrontend` (`FrontendHost`), as `Driver` does now. No neutral project references `NativeCSharp.Frontend`, `NativePascal.*`, Roslyn or Aster. The Plan's §10 already requires this of `src\core` ("must not reference Roslyn or any frontend").

### 3.2 Why native builds stay apart

- **SelfHost** builds `ncs` from `CompilerSources.Load` (tools\FrontendGapReport\CompilerSources.cs:15). It follows `NativeCSharp.Compiler.csproj`'s `ProjectReference`s and leaves `NativeCSharp.Helpers` out. With the rename it gathers `NativeCompiler.Platform` instead of `NativeCompiler.Driver`, and nothing of Pascal.
- **PascalNative** builds `npas` from `Sources` (tests\PascalNative\Program.cs:114). It follows `NativePascal.Compiler.csproj`'s `ProjectReference`s and finds 95 files of 11 projects. With the rename it gathers the platform and nothing of Roslyn or the C# frontend. If the platform references `NativeCSharp.Helpers` (question 5), PascalNative leaves that project out as SelfHost does. The C# frontend binds its members from the referenced assembly natively.
- So **a native `npas` has the platform and Aster, and a native `ncs` has the platform and Roslyn.** A mixed program needs neither frontend of the other language. Its code comes as complete platform code in `.nlib`s, joined by the platform (decision 6 (a) of "Across").

### 3.3 Where each driver's language-specific code sits

| | `ncs` | `npas` |
|---|---|---|
| The tool | `src\frontends\csharp\NativeCSharp.Compiler\Program.cs`: `CSharpTool : ILanguageTool` (C#'s options, `--emit-core`, `--emit-core-dll`, the default core DLL from the cache, the C# view) | `src\frontends\pascal\NativePascal.Compiler\Program.cs`: `PascalTool : ILanguageTool` (DCC's options and joined forms, `--build-rtl`, `IsLibrary`, the Pascal view, F2613) |
| The frontend | `NativeCSharp.Frontend` (Roslyn): binding, lowering, its `.nlib` view, the core's `.nlib` and caches | `NativePascal.Frontend` (Aster): binding, lowering, its `.nlib` view, the RTL's `.nlib`s |
| Its words | NC codes (`ILibraryWording`) | F2048, F2051, F2613 (`ILibraryWording`) |

### 3.4 Guards

- PascalNative states that its sources hold no project named `NativeCSharp.Frontend` and no file under the Roslyn extraction. SelfHost states that its sources hold no `NativePascal.*` project. Both print their projects already; the slice adds the assertion.
- A check (in `tests\FrontendContract`, which needs no build of either compiler) walks `NativeCompiler.Platform.csproj`'s `ProjectReference`s. It fails where it reaches a frontend.
- `llvm-readobj --coff-imports` stays as it is in both: Windows' libraries and `LLVM-C.dll` only.

### 3.5 Not proposed now

- **A neutral tool that loads frontends by name** (the user's follow-up TO-DO "Platform: One Command for Mixed Sources", answer (c), 2026-11-12): built first as a third executable `ncp` (`src\NativeCompiler.Compiler`, outside `src\core`) registering `CSharpTool` and `PascalTool` with `PlatformTool` (`src\core\NativeCompiler.Platform\MixedTool.cs`), while `ncs` stays without Aster and `npas` stays without Roslyn; its command line becomes a thin executable loading frontend DLLs on demand once slice 10 (question 13) is decided.
- **The platform as one native DLL** is slice 10: the user's "(dll?)".

## 4. Slices

Each slice lands with its checks: the Release build with 0 warnings, the seven quick suites, the three Pascal suites, NativeExecution joined and shared, and SelfHost Stage 1. A change to the compiler's source in `src` also brings `--stage2`, as main's testing policy says. A slice that changes the platform changes the source of both native compilers, so **every slice touches SelfHost and PascalNative**. The table marks those where the risk to them is more than recompiling.

Two marks:

- **npas**: the slice changes `npas`'s driver or the Pascal frontend, so it is agreed with the Pascal line first. As with "Across" slice 2, the Pascal line makes the Pascal part after the platform part is in `main`. The platform part keeps the old path working until then, so there is no flag day.
- **SelfHost+**: the slice changes what Stage 2 compares (the compiler's listings or its C# lowering), so it needs `--stage2` before it lands, not only after.

| # | Slice | Done when | npas | SelfHost+ | With |
|---|---|---|---|---|---|
| 1 | **The project's name.** `NativeCompiler.Driver` is renamed `NativeCompiler.Platform`, namespace included. `DevTools.slnx`, 13 project files, 15 `using`s and the documents that name it follow (2.1). No behavior changes. | Every suite unchanged. SelfHost Stage 1 and PascalNative pass, their source lists naming the platform. The guards of 3.4 are added. | yes: the project reference and `using` in `NativePascal.Compiler` | no | — |
| 2 | **Language options to the frontends.** `DriverOptions` and `FrontendOptions` keep only neutral fields. C#'s become `CSharpFrontend`'s properties (2.5). `ncs` and the checks set them there. | Every suite unchanged, with the checks' `new DriverOptions { References = … }` moved mechanically. The FrontendContract checks are updated. | no: the Pascal frontend reads none of them | no | — |
| 3 | **The shared command line.** `Tool` and `ILanguageTool` (2.3). `ncs` and `npas` become thin. `npas` gains `--partitions`, `--target dll` (beside its `library`), `--repeat` and `--regions`, with regions off by default for `npas` (question 6). `--target dll` must agree with a `.dpr` that starts with `library`, or report the conflict, not override it (the Pascal line, 2026-11-12). `--show-nlib`'s neutral part is shared, so `npas` prints `references` too. | NativeExecution's `ncs` command lines and PascalExecution's `npas` command lines unchanged. New checks: `npas` takes the shared options, and both drivers give the same help lines for them. PascalNative's `npas --help` and its program are unchanged. | **yes** (its `Program.cs`) | no | — |
| 4 | **The library set.** The platform reads each `.nlib` once into an `NlibLibrary` and makes the neutral checks (2.4, item 2). `NativeLibraries.Read` and `UnitLibrary.Read` take it instead of a path, and keep their own views and words (`ILibraryWording`). | Every refusal's text unchanged in both suites (NC0003, F2048, F2051, F2613). Modules' checks are added for the neutral ones. A `.nlib` is read once per build (counted in a check). | **yes** (`UnitLibrary.Read`, `PascalFrontend.Compile`) | no | — |
| 5 | **The join as the platform's stage.** `FrontendResult.Join` and `WholeProgram`. The `join` stage runs in its own region. Pascal's `Lowerer.JoinLibraries` moves to the platform, its conflicts worded F2051 by Pascal. C# keeps joining in its frontend (its `Join` empty). | PascalExecution's `.nlib` checks unchanged, including F2051, prefixed units and the RTL's `.nlib`s. The HNIR listings of a Pascal program with units as `.nlib`s are equal before and after, byte for byte without spans. | **yes** (the Pascal lowering) | no | "Across" 3, which makes a Pascal unit's code complete platform code |
| 6 | **Runtime `.nlib`s found by the platform** (2.4, item 4). This is `--library-path`, `NATIVE_COMPILER_LIBRARIES`, and each tool's registered folders. Its Pascal half (`ncs` finding RTL units' `.nlib`s) lands with "Across" slice 4. Its C# half (`npas` finding the core's `.nlib`) lands with slice 6. The cache helpers become shared. | A C# program using a Pascal unit builds through `ncs` with the RTL's `.nlib`s found by hash. A missing one is refused with its name, its hash and how to build it (`npas --build-rtl`, `ncs --emit-core`). Both suites unchanged. | **yes** (the RTL's folder registered by `PascalTool`, which waits for slice 3's Pascal part: `pascal-csharp-across-draft.md`, section 8.11, item 1) | no | "Across" 4, then 6 |
| 7 | **C#'s join on `NlibJoin`.** A C# library's `.nlib` and the core become complete platform code. The whole-program synthesis (counted interfaces, generic initializers, first use, `$entry`, the core's selection) is split into per-module lowering in the code and whole-program functions merged at the join. `--module` and `--emit-module` move onto `.nlib`s or stay as a C# path (question 11). | The specialized HNIR listing of every NativeExecution program equals the old join's, byte for byte without spans, or each difference is explained in the slice. NativeExecution joined and shared, and SelfHost `--stage2`. | no | **yes** | "Across" 6 (its platform half) |
| 8 | **Programs as `.nlib`s, and the same executable through either driver.** A `.nlib` whose code has an entry point is a program's (question 12). Both drivers build from `.nlib`s alone, with no sources: the frontend is not called and the platform joins in the order given. | A new check project, `tests\PlatformDrivers`. It references both compilers and runs `Ncs.Main` and `Npas.Main` in-process, as PascalExecution runs `Npas.Main`. It builds the same `.nlib`s (a Pascal program, a C# library, a Pascal unit, and the core's and the RTL's `.nlib`s; then a C# program with a Pascal unit) through `ncs` and `npas`, into files of one name in two folders, at -O0 and -O2. The two executables must be equal byte for byte, apart from the PE header's `TimeDateStamp` (question 9). Their HNIR listings must be equal, and their outputs and exit codes too. PascalNative and SelfHost run the same with the native `npas` and the native `ncs` against Stage 0's result. Both suites unchanged. | **yes** (PascalNative's added check) | no | slices 6 and 7 |
| 9 | **`npas --target library` and `--shared-core`** (**built**). These are the platform's options since slice 3. The Pascal frontend now supports `LibraryImage` and client images against `NativeCore.dll` and library DLLs, with `__nc_library_stop` running library finalizers at shutdown. | "Across" slice 9's checks: a Pascal client of a C# library's DLL, a C# client of a Pascal library DLL, and a Pascal client of a Pascal library DLL (`tests\PlatformDrivers` section 6, `tests\FrontendContract` section 111). | **yes** | no | "Across" 9 |
| 10 | **The platform as one native DLL** (**built; approved (b), 2026-12-04**, question 13). `NativeCompiler.Platform` and the pipeline's projects are built natively as a library DLL (`ncs --target library` makes `NativeCompiler.Platform.dll` with its `.nlib`). Native `ncs` and `npas` link against it, each a client of the core's DLL (`--shared-core`). Default packaging (`layout.sh`, MSI installer, `SelfHost` Stage 1 and `--stage2`, and `PascalNative`) uses shared-platform DLLs, with `--single-module` kept as opt-in. | SelfHost (Stage 1 and Stage 2 fixed point across all three images), PascalNative, and `layout.sh` + clean-machine `check.cmd` + MSI pass. | **yes** (PascalNative's build) | **yes** | slice 8, M11's gate (passed) |

Slices 1 and 2 needed nothing more, and are in `main` since 8513ce49. The status at the top says where each other slice stands.

### 4.1 Slice 10 measurements: single-module vs `--shared-platform`

Slice 10 builds `NativeCompiler.Platform` and its seven core pipeline projects (`FrontendContract`, `HNIR`, `Modules`, `LNIR`, `Generics`, `LLVM`, `Linker`; 82 files) once as `NativeCompiler.Platform.dll` + `NativeCompiler.Platform.nlib` (`--target library --shared-core`), and links both thin `ncs.exe` (Roslyn, `System.Reflection.Metadata`, `NativeCSharp.Frontend`, `NativeCSharp.Compiler`) and thin `npas.exe` (`NativePascal.Parser`, `NativePascal.Frontend`, `NativePascal.Compiler`, `NativePascal.Helpers`; 139 files) against that single `NativeCompiler.Platform.dll` and `NativeCore.dll`. To make compilers work cleanly across the DLL boundary, slice 10 adds multi-image region management in `NativeCore.dll` (each image registers its `__nc_region_image` record — descriptor bounds, reference map bounds, static tables, and thread-local scanner — with `NativeCore.dll` at startup, and Library/Client images keep `.ncdesc` markers and descriptors writable so `lld-link` merges `.ncdesc$a`/`$m`/`$z` into one section even when `EmitFixups` patches imported pointers), public-surface export filtering for library DLLs (keeping internal types unexported and trimming `NativeCompiler.Platform.dll` to ~9,949 exports), imported-DLL function stubbing and external initializer skipping in `Pruning`, and shared-platform runners in `tests\SelfHost` (Stage 1 and `--stage2`) and `tests\PascalNative` (plus `library-regions` in `tests\NativeExecution`). Following the user's approval of question 13 option `(b)` on **2026-12-04**, shared-platform is now the default for `tests\SelfHost` (Stage 1 and `--stage2`), `tests\PascalNative`, `tests\SelfHost\layout.sh`, and the MSI installer, while `--single-module` remains an explicit opt-in switch (and `--shared-platform` is accepted as a no-op alias). In `tests\SelfHost --stage2`, Stage 1 and Stage 2 rebuild all three images (`NativeCore.dll`, `NativeCompiler.Platform.dll`, and 4-module thin `ncs.exe`) natively, achieving byte-for-byte identical platform and compiler HNIR listings across Stages 0, 1, and 2 and byte-for-byte identical Stage 2 and Stage 3 binaries (apart from `LinkStamps.Of`) for all three images (`19,713,536` B `NativeCore.dll`, `36,643,840` B `NativeCompiler.Platform.dll`, `145,537,536` B `ncs.exe` at `-O0` with PDBs). `tests\SelfHost\layout.sh` packages `bin\NativeCore.dll` (15.22 MB), `bin\NativeCompiler.Platform.dll` (24.00 MB), `bin\LLVM-C.dll` (70.74 MB), thin `bin\ncs.exe` (94.86 MB), and thin `bin\npas.exe` (33.83 MB) into the 144.0 MB ZIP and 119.8 MB MSI (0 PDBs) and archives all four PDBs (`ncs.pdb`, `npas.pdb`, `NativeCompiler.Platform.pdb`, `NativeCore.pdb`) in `<name>-symbols.zip` (85.1 MB), passing all 18 clean-machine `check.cmd` checks with `PATH` restricted to Windows system folders.

Measured side by side on the same Windows x64 machine and commit (HNIR format 42, Release `-O2`, default PDBs):

| Artifact | Single-module binary | Single-module PDB | Shared-platform binary | Shared-platform PDB | Delta (binary) |
|---|---|---|---|---|---|
| `NativeCore.dll` (whole core) | — | — | 15.19 MB (15,927,808 B) | 24.48 MB (25,669,632 B) | +15.19 MB |
| `NativeCompiler.Platform.dll` (9,945 exports; `.nlib` 8.41 MB) | — | — | 23.69 MB (24,845,824 B) | 62.90 MB (65,953,792 B) | +23.69 MB |
| `ncs.exe` | 120.48 MB (126,331,392 B) | 329.00 MB (344,977,408 B) | 94.76 MB (99,367,424 B) | 324.38 MB (340,135,936 B) | -25.71 MB (-21.3%) |
| `npas.exe` | 56.34 MB (59,080,192 B) | 127.40 MB (133,591,040 B) | 33.10 MB (34,711,552 B) | 97.60 MB (102,338,560 B) | -23.24 MB (-41.2%) |
| **Combined (`ncs` + `npas` + shared DLLs)** | **176.82 MB (185,411,584 B)** | **456.40 MB (478,568,448 B)** | **166.75 MB (174,852,608 B)** | **509.36 MB (534,097,920 B)** | **-10.07 MB (-5.7%)** |

Build times (Stage 0 building native `-O2` images from scratch) and native compiler run times:

| Measurement | Single-module | Shared-platform | Delta |
|---|---|---|---|
| Build `NativeCore.dll` (+ `.nlib`) | — | 79.8 s (75.6 s in PascalNative) | one-time |
| Build `NativeCompiler.Platform.dll` (+ `.nlib`) | — | 41.8 s (54.5 s in PascalNative) | one-time |
| Build `ncs.exe` | 244 s | 228.7 s | -15.3 s (-6.3%) |
| Build `npas.exe` | 107 s | 51.9 s (52.5 s in PascalNative) | -55.1 s (-51.5%) |
| **Cold full build (all images for `ncs` + `npas`)** | **351 s** | **402.2 s** | **+51.2 s (+14.6%)** |
| **Incremental rebuild of both frontends (reusing DLLs)** | **351 s** | **280.6 s** | **-70.4 s (-20.1%)** |
| Native `ncs` compiles SelfHost program at `-O0` / `-O2` | 30.03 s / 8.32 s | 38.55 s / 7.35 s | +28% / -12% |
| Native `ncs` compiles `System.Reflection.Metadata` (230 files) | 33 s (2,548 MB peak) | 35 s (2,566 MB peak) | +6% |
| Native `ncs --repeat 3` SelfHost program at `-O2` | 18.1 s (552 MB peak) | 18.5 s (571 MB peak) | +2% |
| Native `ncs --repeat 3` `System.Reflection.Metadata` | 26 s (1,029 MB peak; 156k–160k refs cleared) | 33 s (1,050 MB peak; 156k–160k refs cleared) | +27% |
| Native `npas` compiles PascalNative program at `-O0` / `-O2` | 1.7 s / 2.5 s | 1.94 s / 2.59 s | +14% / +4% |

Import tables (`llvm-readobj --coff-imports`):

| Image | Imported DLLs |
|---|---|
| Single-module `ncs.exe` | `advapi32.dll`, `icu.dll`, `kernel32.dll`, `llvm-c.dll`, `ntdll.dll`, `ole32.dll`, `user32.dll` |
| Single-module `npas.exe` | `advapi32.dll`, `icu.dll`, `kernel32.dll`, `llvm-c.dll`, `ntdll.dll`, `ole32.dll`, `user32.dll` |
| Shared `NativeCore.dll` | `advapi32.dll`, `bcrypt.dll`, `crypt32.dll`, `icu.dll`, `kernel32.dll`, `ntdll.dll`, `ole32.dll`, `secur32.dll`, `shell32.dll`, `user32.dll`, `ws2_32.dll` |
| Shared `NativeCompiler.Platform.dll` | `kernel32.dll`, `llvm-c.dll`, `nativecore.dll`, `ntdll.dll` |
| Shared `ncs.exe` (client) | `kernel32.dll`, `nativecompiler.platform.dll`, `nativecore.dll`, `ntdll.dll` |
| Shared `npas.exe` (client) | `kernel32.dll`, `nativecompiler.platform.dll`, `nativecore.dll`, `ntdll.dll` |

All parity checks pass on both `SelfHost --shared-platform` and standalone `PascalNative --shared-platform`: byte-for-byte identical `.hnir` and `.specialized.hnir` listings against Stage 0 at `-O0` and `-O2`, byte-for-byte identical `System.Reflection.Metadata.nmod` across `--repeat 3` and `--repeat 3 --no-regions` with committed memory returning cleanly across builds (`305–327 MB` and `413–429 MB`), and clean `--regions --repeat 2` runs on shared-platform `npas.exe`. Notice also that only `NativeCompiler.Platform.dll` imports `llvm-c.dll` in shared-platform mode; neither thin frontend executable imports LLVM directly.

## 5. Risks and open questions

Each question below has a recommendation. The recommended answer is assumed until it is answered.

1. **The name.**
   - (a) Rename `NativeCompiler.Driver` to `NativeCompiler.Platform`, keeping the classes' names.
   - (b) Add `NativeCompiler.Platform` above `NativeCompiler.Driver`. The checks would stay on the old path, and the join could not go into `Driver` without a cycle.
   - (c) Keep `NativeCompiler.Driver` as it is.

   **Recommendation: (a).** It is one mechanical slice, and the name is the user's.
2. **Who makes the Pascal parts.** `npas`'s `Program.cs` and the Pascal frontend are the Pascal line's files.

   **Recommendation:** split as "Across" slice 2 was. The platform part (with an adapter that keeps `npas` as it is) comes first, by the C# line. The Pascal part follows, by the Pascal line, once the platform part is in `main`.
3. **`--reference`.** It means a metadata file in `ncs` (`-r`, as in csc) and a `.nlib` with its module's name in `npas` (`[NAME=]file.nlib`). "Modules: Units of One Name From Two Modules" already plans `ncs --reference NAME=path.nlib`.

   **Recommendation:** in both drivers, `--reference` with a value ending in `.nlib` is the platform's library reference. Any other value is the language's, which in `ncs` is metadata, as now. `-r` stays C#'s alias.

   **The user's answer (2026-11-12):** `-r` does the same as `--reference` for a `.nlib`: the value decides. One that ends in `.nlib` is the platform's; any other is the language's, in `ncs` a metadata file, as now. The platform decides so for `--reference` and for every spelling of it a language declares (`ILanguageTool.ReferenceAliases`; `ncs`: `-r`), with `NAME=` before the file or not.
4. **`-d` and `-D`.** `npas` takes `-D` and `-DSYM` as DCC does, and `ncs` takes `-d`.

   **Recommendation:** the platform's option is `-d`/`--define`. `-D` and the joined forms stay `npas`'s own. No option of either driver changes its meaning. The Pascal line confirmed (2026-11-12) that `npas` takes `-d`, `-D` and `--define` alike, and that only the joined `-DSYM` is its own. It also confirmed that DCC's codes (F2048, F2051, F2613 and the E codes) keep their texts.
5. **Regions in the platform.** The runner of a region per stage uses `NativeRegions` and `NativeDiagnostics` from `NativeCSharp.Helpers` (namespace `System`). That is the helper library of the language both compilers are written in.
   - (a) The platform references `NativeCSharp.Helpers`. It references nothing beyond the class library and nothing of Roslyn. PascalNative leaves its source out, as SelfHost does.
   - (b) Move the helpers into a platform-named library. Every C# program binds `NativeCSharp.Helpers.dll` by default, and the core's cache key names it, so this means churn everywhere.
   - (c) Keep the runner in each driver, with `DriverOptions.Stage` as the hook.

   **Recommendation: (a).** Coded so in slice 3: the platform references `NativeCSharp.Helpers`, which `tests\FrontendContract`'s guard allows by name, and PascalNative leaves its source out.

   **Overridden by the goals** (the user, 2026-11-15: the goals win over earlier answers; the root `implementation.md`, section 4). `Documents\DevTools-Project-Goals.md` says no project of the platform references a frontend.
   - `NativeRegions` and `NativeDiagnostics` move into a project under `src\core`, with the churn (b) names.
   - The guard's exemption and PascalNative's leaving out of `NativeCSharp.Helpers` go.
   - The work is TO-DO "Platform: The Frontend Contract's Version, Capabilities and Target".

   **Built so:** the two classes are `src\core\NativeCompiler.Helpers`'s, the platform's helper library, which the platform references; the C# frontend binds `NativeCompiler.Helpers.dll` beside `NativeCSharp.Helpers.dll`, and PascalNative and SelfHost leave the new project's source out (`Documents\architecture\frontend-contract-v1-draft.md`, section 10).
6. **Regions for `npas` by default.** Freeing a region clears every reference to its objects from outside it, statics included. Any static cache in Aster or the Pascal frontend that is filled during a stage would be cleared to null: harmless for one build, a failure with `--repeat`. Also, with a stage runner every stage hands on HNIR bytes. That costs a write and a read per stage, on the CLR too, where `ncs` already pays it.

   **Recommendation:** both drivers can use regions. `npas` keeps them off by default until PascalNative passes with `--regions` and `--repeat 3` and the Pascal line agrees, then turns them on. The handoff's cost is measured in slice 3 on PascalExecution.
7. **The other language's runtime library.** A Pascal program that uses a C# library needs the C# core's `.nlib`, which only Roslyn makes. A C# program that uses a Pascal unit needs the RTL's `.nlib`s, which only Aster makes.

   **Recommendation:**
   - Each driver uses the other language's runtime `.nlib`s as files already built. It finds them by name and declarations hash (2.4, item 4) and accepts one whose container format, HNIR format, ABI and declarations hash match, whichever compiler build made it. The C# cache's "compiler" dependency governs only reuse within that cache.
   - The layouts gain these files. SelfHost's `layout.sh` and the clean-machine test already put `NativeCore.nlib` beside `ncs`; they add the RTL's `.nlib`s under `rtl\`. PascalNative's work folder adds `NativeCore.nlib`.
   - A missing file is refused, naming the command that builds it.
8. **The wording of neutral refusals.**

   **Recommendation:** the platform finds the problem and the language words it (`ILibraryWording`), so that `npas` keeps DCC's codes, which its checks and users rely on, and `ncs` keeps NC0003. A build with no frontend uses NCP codes. The new codes are allocated in the slice that first needs them (NCP1009 onward; the slice checks the free range).
9. **Byte-for-byte equality.** `lld-link` is not given `/Brepro`, so two links of the same objects differ in the PE header's `TimeDateStamp`. The image's name comes from the output's file name, so the two builds go into two folders under one file name, as PascalNative already does.
   - (a) The check zeroes `TimeDateStamp` before comparing.
   - (b) The linker gets `/Brepro` for every build. All outputs become deterministic, but every executable changes.

   **Recommendation: (a)** now. (b) is a separate decision.

   **Answered (a)** (the user, 2026-11-15: two builds differ in their timestamp). The linker gets no `/Brepro`, and the goals' deterministic rebuilds leave out the timestamps the link writes. SelfHost compares its stages' executables the same way (TO-DO "Platform: Reproducible Executables and the Core's Cache Keyed by Content").
10. **Rules of a mixed join.** `TObject` is rebased onto `System.Object` where a program joins C# ("Across" decision 1 (a)), and Pascal's `Exception` and C#'s `System.Exception` are one class (decision 4 (a)). These are rules of the join. If they lived in a frontend, the other driver could not build the mixed program.

    **Recommendation:** they are the platform's, written against HNIR. They are keyed by the parts' language IDs from their manifests and applied by `NlibJoin`. They are agreed with the Pascal line in "Across" slices 5 and 8.
11. **C#'s whole-program synthesis.** C# needs every part at once for its `$entry`, first-use initializers, counted interfaces and the core's selection. This is the largest piece, slice 7, and it changes what Stage 2 compares. `--module` and `--emit-module` (Stage 2's C# lowering files, "precompiled core, format 3") either move onto `.nlib`s or stay a C#-only path.

    **Recommendation:** do it with "Across" slice 6. Keep the `LoweredTrees` path until the new join's listings equal the old ones on all of NativeExecution, then remove it. Move `--module` onto `.nlib`s in the same slice only if Stage 2 passes with it; otherwise leave it for its own slice.
12. **What makes a `.nlib` a program's.**
    - (a) Its code has an entry point (`Module.EntryPoint`). No format change.
    - (b) A manifest field, `.nlib` format 3.1.

    **Recommendation: (a).** `--show-nlib` says "a program" where the code has an entry point.
13. **One native DLL for the platform** (the user's "(dll?)"). It needs both compilers built as clients of the core's DLL, with Roslyn's code among them, and a platform library DLL behind the ABI gate. That gate (M11) has passed, and slice 10 (section 4.1) proves and measures the split end to end. With two frontends (`ncs` + `npas`), the shared-platform layout cuts combined binary size by 10.07 MB (-5.7%: 176.82 MB to 166.75 MB, with each additional frontend saving another ~23–25 MB), cuts incremental `npas.exe` rebuild time in half (107 s to 51.9 s), and isolates `llvm-c.dll` inside `NativeCompiler.Platform.dll` alone; the trade-offs are a +14.6% slower cold full build (402.2 s vs 351 s, because whole `NativeCore.dll` takes ~80 s), +52.96 MB larger combined PDBs, ~6–27% slower heavy Roslyn/SRM repeated runs across the DLL boundary, and shipping two extra version-gated DLLs (`NativeCore.dll` and `NativeCompiler.Platform.dll`) alongside the executables.
    - (a) Keep single-module executables as the default packaging (for `layout.sh`, installer, and `--stage2`), keeping `--shared-platform` available on `tests\SelfHost` and `tests\PascalNative` (and ready if a third frontend or `ncp` plugin loading makes shared DLLs pay off more).
    - (b) Switch the default distribution packaging (`layout.sh` and installer) to shared-platform DLLs (`NativeCore.dll` + `NativeCompiler.Platform.dll` + thin `ncs.exe` + thin `npas.exe`).

    **Answered (b) (the user, 2026-12-04):** default packaging (`tests\SelfHost\layout.sh`, the WiX MSI installer, `tests\SelfHost` Stage 1 and `--stage2`, and `tests\PascalNative`) is switched to shared-platform DLLs (`NativeCore.dll` + `NativeCompiler.Platform.dll` + thin `ncs.exe` + thin `npas.exe`), with `LLVM-C.dll` imported exclusively by `NativeCompiler.Platform.dll` and all four PDBs archived in `<name>-symbols.zip`. `--single-module` remains an explicit opt-in switch on `tests\SelfHost` and `tests\PascalNative` (`--shared-platform` is accepted as a no-op alias), `tests\SelfHost` writes `work\platform\platform-context.txt` so `tests\PascalNative --platform-dir <dir>` links thin `npas.exe` against the exact same `NativeCore.dll` and `NativeCompiler.Platform.dll`, and `NativeCoreLibrary.Compiler()` hashes `NativeCompiler.Platform.dll` and `NativeCore.dll` beside a native `ncs.exe` so the core cache tracks shared-platform DLL content too.
14. **The checks' churn.** There are 38 calls of the driver in 13 projects, many with C#'s options.

    **Recommendation:** keep `Driver.BuildExecutable(frontend, sources, path, DriverOptions)` through slices 1 to 6, as a wrapper of `Driver.Build` from slice 3. Move C#'s options mechanically in slice 2. Change no check's expectations in slices 1 to 5.
15. **`InitializeOnFirstUse` in a mixed program.** It is one flag per module today. A C# library joined into a Pascal program would need C#'s first-use order for its types and Delphi's unit order for the units.

    **Recommendation:** keep the module's flag for one-language programs. In "Across" slice 4, make the choice each part's, kept by the join. HNIR already lists `FirstUseInitializers` apart from `Initializers`: each part's first-use initializers stay first-use, and its others run at the start, in the join's order. The module-wide flag is then not needed for a mixed program. The platform's `--first-use` stays C#'s option.

    **As built:** one flag per module, `Module.InitializeOnFirstUse` (`src\core\NativeCompiler.HNIR\Model.cs`), the build's choice, which `NlibJoin` keeps; it is false in a Pascal build, which has no `--first-use`, so a C# part's `FirstUseInitializers` run at the start there (`pascal-csharp-across-draft.md`, section 8.5).
16. **The cost of Stage 2.** Every slice changes the compiler's source, so each landing brings SelfHost `--stage2` under main's testing policy.

    **Recommendation:** land slices 1 and 2 together, in one landing, and slices 4 and 5 together, to halve the Stage 2 runs.

# NativeCompiler.Compiler (`ncp`) — Implementation

`ncp.exe`, the Native Compiler Platform's combined command line (TO-DO "Platform: One Command for Mixed Sources", user decision (c), 2026-11-12): a single executable that registers both Native C# (`CSharpTool`, `.cs`) and Native Pascal (`PascalTool`, `.pas`, `.dpr`, `.dpk`) with the platform's `PlatformTool` (`src\core\NativeCompiler.Platform\MixedTool.cs`), while `.nlib` inputs (positional, `-l`, `--reference`, or `-r`) go to the platform.

## Architecture Boundary

- This project lives at `src\NativeCompiler.Compiler`, outside `src\core`, so `src\core\NativeCompiler.Platform` stays strictly frontend-free (`tests\FrontendContract` section 5).
- `NativeCSharp.Compiler` (`ncs`) references neither `NativePascal.*` nor Aster; `NativePascal.Compiler` (`npas`) references neither `NativeCSharp.*` nor Roslyn (`tests\PascalNative` and `tests\FrontendContract`).
- All multi-language orchestration lives in `PlatformTool` (`src\core\NativeCompiler.Platform\MixedTool.cs`) behind `ILanguageTool` and `IMixedLanguageTool`, so when the platform becomes a native DLL with frontends loaded as DLLs on demand (the driver draft's slice 10, question 13, part (b) of answer (c)), `ncp`'s command line keeps its design without rewrite.

## Mixed-Source Build Rules

- **Extension routing:** `.cs` -> Native C#; `.pas`, `.dpr`, `.dpk` -> Native Pascal; `.nlib` -> platform library/program input. Any other extension is refused with `NCP1011`.
- **Single-language and `.nlib`-only builds:** inputs of one language dispatch directly to that language's tool (ordering a Pascal `program`/`library` first if present); `.nlib`-only builds link directly through `Driver.Build` with `Frontend = null` (slice 8).
- **Mixed-source target selection:** each language classifies its sources via `IMixedLanguageTool.ClassifySources`. A Pascal `program`, `library`, or `package` is an `ExplicitTarget` (more than one is `NCP1005`); Pascal `unit` files are `LibraryOnly` (topologically ordered by their `uses` clauses); C# sources are `CandidateTarget`. When Pascal declares a root, Pascal is the target language and C# compiles first to a complete `.nlib` (refused with `NCP1005` if it also defines an entry point when building an executable); when Pascal contributes only units, C# is the target language and each Pascal unit compiles first to its `.nlib` in dependency order.
- **Joining ("Across" decision 6(a)):** each library language compiles to complete `.nlib` files in a temporary folder cleaned up after the build, and the target language compiles against them so `NlibJoin` joins all parts, producing byte-for-byte identical HNIR listings and executables (apart from PE `LinkStamps`) as the two-command flow (`npas --emit-nlib` + `ncs -l`, or `ncs --emit-nlib` + `npas -l`).
- **Unsupported mixed targets:** `--emit-nlib`, `--target library`, and language-specific emit options (`--emit-module`) are refused on mixed-language sources with `NCP1011`.
- **Runtime folder forwarding:** `--rtl` (as module `NativePascal`) and `--core`'s folder are forwarded between language steps via `IMixedLanguageTool.CrossLanguageLibraryFolders` so mixed builds resolve RTL and core `.nlib` dependencies automatically.

## Native Distribution Architecture (Option A, approved 2026-12-29)

- **Thin native dispatcher (`NativeNcp.cs`):** native `ncp` (built by `tests\SelfHost` alongside thin `ncs` against the shared `NativeCompiler.Platform` and `NativeCore` libraries) links neither Roslyn nor Aster and imports neither `LLVM-C` nor any C runtime. It reuses `PlatformTool.Main` for CLI parsing, `--help`, `--version`, `.nlib`-only linking, and mixed-source orchestration, while implementing `IExternalBuildTool` (`src\core\NativeCompiler.Platform\Tool.cs`) to dispatch C# and Pascal compilation steps to sibling `ncs` and `npas` binaries beside `ncp` (passing internal `--no-banner` so the `ncp` identification banner prints once).
- **Exact Pascal queries without linking Aster:** `PascalSiblingTool` invokes sibling `npas --classify-sources` (using Aster for exact `program`/`library`/`unit` classification and topological `uses` ordering under `-D`/`-I`) and `npas --show-nlib-view` (for Pascal's generated C#-to-Pascal view during `--show-nlib`).
- **`NativeCore.nlib` compiler-identity preservation:** because sibling `ncs` executes all C# steps, `NativeCoreLibrary.CompilerIdentity` matches `bin\NativeCore.nlib`, `bin\CoreMath.nlib`, and `bin\win-x86\NativeCore.nlib` untouched on clean machines (`NC0003` stays strict) without duplicating frontends (~6.6 MB native `ncp.exe` vs ~130 MB monolithic).

## Build

`dotnet build DevTools.slnx -c Release` builds Stage 0 `ncp.exe` and copies `rtl\*.nlib` from `NativePascal.Compiler`. `tests\SelfHost` compiles thin native `ncp` (`NativeNcp.cs` + synthetic `ncp-entry.g.cs`) for all six host targets (`win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `macos-arm64`, `macos-x64`), checks import isolation and Stage 2/3 reproducibility, and `layout.sh`, `layout-linux.sh`, and `layout-macos.sh` package `ncp` into `bin/` (with `/usr/bin/ncp` symlinks in `.deb`/`.rpm` and symbols in `-symbols.*`).

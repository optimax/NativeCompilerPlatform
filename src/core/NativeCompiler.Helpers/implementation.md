# NativeCompiler.Helpers — Implementation

The platform's helper library: the C# declarations of what HNIR gives the compilers themselves, regions and the counts their leak and memory checks read. The platform's stage runner and command line use them (`NativeCompiler.Platform`'s `Tool`), and so do the checks and Native C# programs. The state is in this folder's `HANDOFF.md`.

It holds what was in the C# frontend's `NativeCSharp.Helpers` until TO-DO "Platform: The Frontend Contract's Version, Capabilities and Target": the goals say that no project of the platform references a project under `src\frontends`, and the platform needs regions (`Documents\architecture\native-compiler-platform-driver-draft.md`, question 5; `Documents\architecture\frontend-contract-v1-draft.md`, section 10).

## Rules

- **Namespace `System`,** as before the move, so a program or the compiler's source that calls `NativeRegions.New()` or `NativeDiagnostics.LiveObjects()` changes nothing but the assembly it binds.
- **References nothing** beyond the class library: the platform references it, and so do the compilers' sources in Stage 0.
- **Bound, not compiled, natively.** The C# frontend binds `NativeCompiler.Helpers.dll` as metadata beside `NativeCSharp.Helpers.dll` (`CSharpFrontend.ReferencesOf`, whose helpers the core's cache key hashes) and lowers the two classes' methods itself, matched by this assembly's name (`CSharpFrontend.PlatformHelpers`); it never compiles their bodies. So the native builds of the compilers leave this project's source out (SelfHost's `CompilerSources`, PascalNative's `Sources`), and a native `ncs` finds the DLL beside itself (SelfHost's `Equip`, `tests\SelfHost\layout.sh`), where natively an assembly's location is the executable's. `ncs`'s trimmed build copies it as it is (`NativeCSharp.Compiler.csproj`'s `CopyHelpersUntrimmed`).
- **Diagnostics.** `NativeDiagnostics.LiveObjects()` returns the count of reference-counted objects alive natively (the frontend lowers it to HNIR `LiveObjects`), and 0 in Stage 0, where the CLR counts nothing of the kind; a leak check that expects 0 agrees in both stages. `NativeDiagnostics.CommittedBytes()` is the memory the process has committed: natively the frontend lowers it to `SystemValueKind.Committed`, in Stage 0 it is the CLR process's private bytes.
- **Regions** (`NativeRegions`; TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)", `Documents/architecture/compiler-ownership-v1-draft.md`): `New`, `Current`, `Use`, `Free`, `Hold` and `Release`, which the frontend lowers to HNIR `RegionCall`; `Hold` and `Release` bracket the work another thread does in a region, which its `Free` waits for, and the core's `Thread` and thread pool call them (TO-DO "Runtime: Regions Across Threads"). In Stage 0 there are no regions: `New` and `Current` give 0, `Use`, `Hold` and `Release` do nothing and `Free` clears nothing.

## Checks

No suite of its own. NativeExecution's leak checks (`NativeDiagnostics.LiveObjects()`) and regions programs bind it natively and on the CLR; `tests\FrontendContract` checks that the platform reaches it and no frontend's project; SelfHost builds `ncs`, whose stages run in its regions.

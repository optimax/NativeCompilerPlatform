# Changelog

All notable user-facing changes to the Native Compiler Platform (NCP) are recorded here. Architectural decision history lives in `Documents/decisions/CHANGELOG.md`.

## 0.1 Technical Preview (2026-12-28)

First public technical preview of the Native Compiler Platform (`ncs`, `npas`, and `ncp`). See [Documents/Release-Notes-0.1.md](Documents/Release-Notes-0.1.md) for installation instructions, SHA-256 verification, and OS trust guidance (Windows SmartScreen and macOS Gatekeeper).

### Highlights

- **Native C# (`ncs`):** Ahead-of-time C# 14 compiler reusing Roslyn 5.9.0 over LLVM 23.1.4 with explicit `Free`/`using` for classes, reference-counted strings/arrays/delegates/boxes/tasks, `--trace` use-after-free detection, `async`/`await`, LINQ, regex, generic math, CORE-MATH transcendentals, and byte-identical Stage 1/2/3 self-hosting.
- **Native Pascal (`npas`):** Ahead-of-time Delphi 13–dialect compiler via Aster over the same shared platform library (`NativeCompiler.Platform`), including multi-file partial units/classes/methods, 67 Windows RTL/`Winapi.*` units, and 41 POSIX RTL units.
- **Mixed-language driver (`ncp`) & `.nlib` interop:** Compile C# and Pascal sources together or consume `.nlib` libraries and shared libraries (`.dll`/`.dylib`/`.so`) across languages in both directions, including generics and cross-image exceptions.
- **Target coverage:** Windows (`win-x64`, `win-x86` cross-target verified under WOW64, and `win-arm64` **preview**), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31).
- **Native interop & debugging:** Target C-ABI struct-by-value lowering (`[LibraryImport]`, `[DllImport]`, `[UnmanagedCallersOnly]`, `delegate* unmanaged<...>`), complete `NativeLibrary` API across Windows/Linux/macOS, and native debug symbols (CodeView PDB + embedded `NativeCompiler.natvis` verified interactively in Visual Studio 2026, `.dSYM` on macOS, embedded/split DWARF v4 on Linux).

### Preview Caveats

- **Pre-1.0 ABI:** Object ABI (v9), HNIR (format 44), and `.nlib` (format 7.0) are **not frozen** until `1.0` GA; rebuild `.nlib` libraries when upgrading between `0.x` previews.
- **Unsigned / ad-hoc-signed preview installers:** Windows `.msi`/`.exe` are unsigned and macOS `.pkg`/`.tar.gz` are ad-hoc signed (`-`) in `0.1`; see [Documents/Release-Notes-0.1.md](Documents/Release-Notes-0.1.md#os-trust-and-security-guidance-01-preview) for SmartScreen and Gatekeeper instructions.
- **Platform & workflow limits:** `win-arm64` is labeled **preview** (cross-compiled and binary-verified, not yet tested on Windows ARM64 hardware); `musl` Linux is unsupported; builds use the CLI and `@response.rsp` files (no `.csproj`/`.dproj` MSBuild integration yet).
